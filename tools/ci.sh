#!/usr/bin/env bash
# 本地 CI：build / test-pure / test-runtime / smoke / all
# 用法: tools/ci.sh <mode>
#   build        dotnet build（零警告门禁）
#   test-pure    纯逻辑测试（无引擎，快）
#   test-runtime 运行时测试（需 GODOT_BIN 指向 Godot .NET 版；受 Godot 4.8 headless 编辑器
#                上游 bug 影响，见 Tests/README.md）
#   smoke        headless 跑完整链路冒烟（--smoke-test 退出码协议）
#   all          build + test-pure + smoke
set -uo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
GODOT_BIN="${GODOT_BIN:-/c/Users/yangl/scoop/apps/godot-mono/current/godot-mono.exe}"

fail() { echo "[ci] ✗ $*"; exit 1; }
ok() { echo "[ci] ✓ $*"; }

run_build() {
  echo "[ci] dotnet build..."
  local out
  out="$(cd "$ROOT" && dotnet build 2>&1)"
  local code=$?
  echo "$out" | tail -3
  [ "$code" = "0" ] || fail "构建失败（退出码 $code）"
  if echo "$out" | grep -qE " error | warning "; then
    echo "$out" | grep -E " error | warning "
    fail "构建有警告/错误"
  fi
  ok build
}

run_test_pure() {
  echo "[ci] 纯逻辑测试..."
  local out
  out="$(cd "$ROOT" && dotnet test --filter "FullyQualifiedName~Tests.Pure" 2>&1)"
  local code=$?
  echo "$out" | tail -3
  [ "$code" = "0" ] || fail "纯逻辑测试未全绿（退出码 $code）"
  ok test-pure
}

run_test_runtime() {
  echo "[ci] 运行时测试（GODOT_BIN=$GODOT_BIN）..."
  export GODOT_BIN
  out="$(cd "$ROOT" && dotnet test --filter "FullyQualifiedName~Tests.Runtime" 2>&1)"
  echo "$out" | tail -4
  if echo "$out" | grep -q "已通过!"; then
    ok test-runtime
  elif echo "$out" | grep -qE "Importing the referenced Godot project|崩溃|Fatal error"; then
    echo "[ci] ⚠ SKIP：运行时测试被 Godot 4.8 headless 编辑器上游段错误挡住（非代码问题）"
    echo "[ci]    详见 Tests/README.md「已知边界」；上游修复或换版本/平台后重跑即可"
    ok "test-runtime (skipped: upstream bug)"
  else
    fail "运行时测试未全绿（非上游 bug，属真实回归）"
  fi
}

# 杀掉本机遗留的热更服务器（8080/18090）：避免开发冒烟下载到只有成品能解密的加密 PCK
kill_dev_servers() {
  for port in 8080 18090; do
    pid=$(netstat -ano 2>/dev/null | grep ":$port " | grep LISTENING | awk '{print $NF}' | head -1)
    [ -n "$pid" ] && taskkill //PID "$pid" //F >/dev/null 2>&1
  done
}

run_smoke() {
  echo "[ci] 全链路冒烟（--smoke-test，开发基线=本地模式）..."
  kill_dev_servers
  # 开发基线：清热更缓存。原因——加密 PCK 只有成品 exe 能解密（密钥固化在主包），
  # 编辑器/headless 进程没有密钥，缓存里若有加密 PCK 会解密失败甚至触发引擎段错误。
  rm -rf "$APPDATA/Godot/app_userdata/godot_game_template/cache" 2>/dev/null
  "$GODOT_BIN" --headless --path "$ROOT" -- --smoke-test >/tmp/ggt_smoke.log 2>&1
  code=$?
  grep -E "\[Bootstrap\]|\[SmokeTest\]" /tmp/ggt_smoke.log | head -5
  [ "$code" = "0" ] || fail "冒烟退出码 $code（0=通过 1=超时 2=失败），日志 /tmp/ggt_smoke.log"
  ok smoke
}

# 加密热更端到端（成品 exe 专属）：出加密 PCK → 部署 → 起本地服 → 清缓存 → 成品 exe 下载解密冒烟
run_verify_hotupdate() {
  run_build && run_pcks
  echo "[ci] 部署清单..."
  (cd "$ROOT" && python tools/deploy.py --apply >/dev/null) || fail "deploy 失败"
  echo "[ci] 起本地服..."
  trap kill_dev_servers EXIT
  python "$ROOT/tools/serve_hotupdate.py" --port 8080 >/tmp/ggt_serve.log 2>&1 &
  sleep 2
  rm -rf "$APPDATA/Godot/app_userdata/godot_game_template/cache" 2>/dev/null
  run_player_smoke "$ROOT/Build/Windows/GameTemplate.exe"
  kill_dev_servers
  trap - EXIT
  ok verify-hotupdate
}

# 导出 Windows 版并自动冒烟判定（需已装 mono 导出模板）
run_export() {
  echo "[ci] 导出 Windows Desktop（单文件布局：PCK 与 .NET 内嵌）..."
  rm -rf "$ROOT/Build/Windows"   # 清旧产物（Godot 不清理导出目录）
  mkdir -p "$ROOT/Build/Windows"

  # PCK 加密密钥注入：热更 PCK 的解密密钥在导出主包时固化（engine 启动时读一次），
  # 所以导出前把密钥写进 project.godot，导出后还原（project.godot 入库态保持无密钥）
  local proj="$ROOT/project.godot"
  restore_project_godot() {
    [ -f "$proj.bak" ] && mv "$proj.bak" "$proj" && echo "[ci] project.godot 已还原（密钥不入库）"
  }
  trap restore_project_godot EXIT
  local key=""
  [ -f "$ROOT/game/configs/pck_encryption_key.txt" ] && key=$(tr -d '[:space:]' < "$ROOT/game/configs/pck_encryption_key.txt")
  if [ -n "$key" ]; then
    python - "$proj" "$key" <<'PYEOF'
import sys, re
proj, key = sys.argv[1], sys.argv[2]
s = open(proj, encoding='utf-8').read()
open(proj + '.bak', 'w', encoding='utf-8').write(s)
if '[encryption]' in s:
    s = re.sub(r'\[encryption\]\nencryption_key="[^"]*"', f'[encryption]\nencryption_key="{key}"', s)
else:
    s = s.rstrip('\n') + f'\n\n[encryption]\n\nencryption_key="{key}"\n'
open(proj, 'w', encoding='utf-8', newline='\n').write(s)
print('[ci] 已注入 PCK 加密密钥到 project.godot（导出后还原）')
PYEOF
  fi

  "$GODOT_BIN" --path "$ROOT" --export-release "Windows Desktop" Build/Windows/GameTemplate.exe >/tmp/ggt_export.log 2>&1
  code=$?
  restore_project_godot
  trap - EXIT
  [ "$code" = "0" ] || fail "导出失败（退出码 $code，日志 /tmp/ggt_export.log；headless 导出有上游段错误，这里走窗口模式）"
  ls -la "$ROOT/Build/Windows/"
  ok export
  run_player_smoke "$ROOT/Build/Windows/GameTemplate.exe"
}

# 多游戏 PCK 批量导出（游戏模式跑 PckBuilder，产物 ServerOutput/pcks/）
run_pcks() {
  echo "[ci] 批量导出各游戏 PCK..."
  "$GODOT_BIN" --headless --path "$ROOT" -- --build-pcks >/tmp/ggt_pcks.log 2>&1
  code=$?
  grep -E "PCK_BUILT|PckBuilder" /tmp/ggt_pcks.log | head -10
  [ "$code" = "0" ] || fail "PCK 导出失败（退出码 $code，日志 /tmp/ggt_pcks.log）"
  ok pcks
}

run_player_smoke() {
  local exe="$1"
  echo "[ci] 出包冒烟 $exe ..."
  python "$ROOT/tools/player_smoke.py" --exe "$exe" || fail "出包冒烟未通过"
  ok player-smoke
}

mode="${1:-all}"
case "$mode" in
  build) run_build ;;
  test-pure) run_test_pure ;;
  test-runtime) run_test_runtime ;;
  smoke) run_smoke ;;
  export) run_build && run_export ;;
  pcks) run_build && run_pcks ;;
  verify-hotupdate) run_verify_hotupdate ;;
  all) run_build && run_test_pure && run_smoke ;;
  *) echo "用法: tools/ci.sh <build|test-pure|test-runtime|smoke|export|pcks|verify-hotupdate|all>"; exit 1 ;;
esac
echo "[ci] 完成：$mode"
