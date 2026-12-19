#!/usr/bin/env python3
"""出包冒烟：跑导出的游戏 exe（--smoke-test 退出码协议）并判定。

用法:
  python tools/player_smoke.py --exe Build/Windows/game.exe [--timeout 180]

退出码协议（与 game/common/Debug/SmokeTest.cs 约定一致）:
  0 = 通过（进入游戏场景）
  1 = 超时
  2 = 失败
"""
import argparse
import subprocess
import sys
from pathlib import Path


def main() -> int:
    ap = argparse.ArgumentParser(description="出包冒烟判定")
    ap.add_argument("--exe", type=Path, required=True, help="导出的游戏 exe 路径")
    ap.add_argument("--timeout", type=int, default=180, help="等待秒数（默认 180）")
    args = ap.parse_args()

    exe = args.exe.resolve()
    if not exe.exists():
        print(f"✗ 找不到 {exe}")
        return 2

    print(f"[smoke] 运行 {exe}")
    proc = subprocess.run(
        # `--` 之后才是用户参数（OS.get_cmdline_user_args）；不带分隔符会被引擎吞掉
        [str(exe), "--", "--smoke-test"],
        timeout=args.timeout,
        capture_output=True,
        text=True,
    )
    for line in (proc.stdout or "").splitlines():
        if "Bootstrap" in line or "SmokeTest" in line:
            print(f"  {line.strip()}")

    code = proc.returncode
    verdict = {0: "通过 ✓", 1: "超时 ✗", 2: "失败 ✗"}.get(code, f"未知退出码 ✗")
    print(f"[smoke] 退出码 {code}：{verdict}")
    return code if code in (0, 1, 2) else 2


if __name__ == "__main__":
    try:
        sys.exit(main())
    except subprocess.TimeoutExpired:
        print("[smoke] 等待超时 ✗（游戏未在时限内写退出码）")
        sys.exit(1)
