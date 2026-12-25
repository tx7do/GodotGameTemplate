#!/usr/bin/env python3
"""生成服务器版 games.json（部署清单）并按"资源先、清单最后"的顺序落盘。

用法:
  python tools/deploy.py                  # dry-run：只打印将生成的清单
  python tools/deploy.py --apply          # 实际写 ServerOutput/games.json
  python tools/deploy.py --apply --min-app-version 1.0.0 --maintenance
  python tools/deploy.py --apply --sign-key tools/signing/private.pem

流程约定:
  1. 先把每个游戏的 PCK 导出到 ServerOutput/pcks/<id>.pck（编辑器导出或 ci 出包）
  2. 跑本脚本生成清单（逐 PCK 计算 md5/size，version=UTC 时间戳）
  3. 上传时先传 PCK，最后传 games.json（清单存在 = 完整可加载）
"""
import argparse
import hashlib
import json
import sys
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SERVER_OUTPUT = ROOT / "ServerOutput"
PCKS_DIR = SERVER_OUTPUT / "pcks"
DEFINITION = ROOT / "game" / "configs" / "games.json"


def md5_of(path: Path) -> str:
    h = hashlib.md5()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def try_sign(registry: dict, key_path: Path) -> str | None:
    """用 cryptography 库做 RSA-SHA256 签名（可选依赖；缺失则提示改用编辑器菜单签名）。"""
    try:
        from cryptography.hazmat.primitives import hashes, serialization
        from cryptography.hazmat.primitives.asymmetric import padding
    except ImportError:
        print("[deploy] 未安装 cryptography（pip install cryptography），跳过签名；"
              "可改用编辑器菜单「签名：签名服务器清单」")
        return None
    key = serialization.load_pem_private_key(key_path.read_bytes(), password=None)
    payload = json.dumps(registry, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
    sig = key.sign(payload, padding.PKCS1v15(), hashes.SHA256())
    import base64
    return base64.b64encode(sig).decode("ascii")


def main() -> int:
    ap = argparse.ArgumentParser(description="生成服务器版 games.json")
    ap.add_argument("--apply", action="store_true", help="实际写入（默认 dry-run）")
    ap.add_argument("--min-app-version", default="", help="最低 App 版本门禁（空=不启用）")
    ap.add_argument("--maintenance", action="store_true", help="停服维护开关")
    ap.add_argument("--app-update-url", default="", help="强更跳转地址")
    ap.add_argument("--crypto-key", default="", help="清单级密钥（密钥下发第二级）")
    ap.add_argument("--sign-key", type=Path, help="RSA 私钥 PEM，签名清单")
    args = ap.parse_args()

    definition = json.loads(DEFINITION.read_text(encoding="utf-8"))
    games_out = []
    missing = []
    for game in definition.get("games", []):
        gid = game["id"]
        pck = PCKS_DIR / f"{gid}.pck"
        if pck.exists():
            games_out.append({
                "id": gid,
                "name": game.get("name", gid),
                "version": game.get("version", "1.0.0"),
                "scene": game["scene"],
                "pck": pck.name,
                "md5": md5_of(pck),
                "size": pck.stat().st_size,
            })
        else:
            games_out.append({**game, "pck": "", "md5": "", "size": 0})
            missing.append(gid)

    registry = {
        "version": datetime.now(timezone.utc).strftime("%Y%m%d%H%M%S"),
        "min_app_version": args.min_app_version,
        "maintenance": args.maintenance,
        "crypto_key": args.crypto_key or None,
        "signature": None,
        "app_update_url": args.app_update_url or None,
        "games": games_out,
    }
    if args.sign_key:
        if not args.sign_key.exists():
            print(f"[deploy] 私钥不存在: {args.sign_key}")
            return 2
        registry["signature"] = try_sign(registry, args.sign_key)

    print(json.dumps(registry, ensure_ascii=False, indent=2))
    if missing:
        print(f"[deploy] 警告：{len(missing)} 个游戏没有 PCK（将以无 md5 形态下发=本地直连）: {missing}")
    if args.apply:
        SERVER_OUTPUT.mkdir(exist_ok=True)
        out = SERVER_OUTPUT / "games.json"
        out.write_text(json.dumps(registry, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"[deploy] 已写入 {out}（上线时最后上传清单，先传 PCK）")
    else:
        print("[deploy] dry-run：加 --apply 实际写入")
    return 0


if __name__ == "__main__":
    sys.exit(main())
