#!/usr/bin/env python3
"""本地热更服务器 CLI（编辑器「本地热更服务器」窗口的等价物）。

用法:
  python tools/serve_hotupdate.py [--port 8080] [--root ServerOutput]

serve 部署产物目录；客户端 dev 环境默认连 http://127.0.0.1:8080。
只绑定 127.0.0.1（本机与模拟器验证用）。
"""
import argparse
import functools
import http.server
import sys
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def main() -> int:
    ap = argparse.ArgumentParser(description="本地热更服务器")
    ap.add_argument("--port", type=int, default=8080)
    ap.add_argument("--root", type=Path, default=ROOT / "ServerOutput")
    args = ap.parse_args()

    root = args.root.resolve()
    root.mkdir(parents=True, exist_ok=True)

    handler = functools.partial(http.server.SimpleHTTPRequestHandler, directory=str(root))
    server = http.server.ThreadingHTTPServer(("127.0.0.1", args.port), handler)

    print(f"[serve] http://127.0.0.1:{args.port}/  ←  {root}")
    print("[serve] Ctrl+C 停止")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print(f"\n[{datetime.now():%H:%M:%S}] 已停止")
    return 0


if __name__ == "__main__":
    sys.exit(main())
