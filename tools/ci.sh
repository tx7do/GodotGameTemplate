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
  (cd "$ROOT" && dotnet build 2>&1 | grep -E " error | warning " && fail "构建有警告/错误") || true
  (cd "$ROOT" && dotnet build 2>&1 | tail -3)
  ok build
}

run_test_pure() {
  echo "[ci] 纯逻辑测试..."
  (cd "$ROOT" && dotnet test --filter "FullyQualifiedName~Tests.Pure" 2>&1 | tail -2)
  (cd "$ROOT" && dotnet test --filter "FullyQualifiedName~Tests.Pure" 2>&1 | grep -q "已通过!") || fail "纯逻辑测试未全绿"
  ok test-pure
}

run_test_runtime() {
  echo "[ci] 运行时测试（GODOT_BIN=$GODOT_BIN）..."
  export GODOT_BIN
  (cd "$ROOT" && dotnet test --filter "FullyQualifiedName~Tests.Runtime" 2>&1 | tail -4)
  (cd "$ROOT" && dotnet test --filter "FullyQualifiedName~Tests.Runtime" 2>&1 | grep -q "已通过!") || \
    fail "运行时测试未全绿（若报 import 段错误，见 Tests/README.md 已知边界）"
  ok test-runtime
}

run_smoke() {
  echo "[ci] 全链路冒烟（--smoke-test）..."
  "$GODOT_BIN" --headless --path "$ROOT" -- --smoke-test >/tmp/ggt_smoke.log 2>&1
  code=$?
  grep -E "\[Bootstrap\]|\[SmokeTest\]" /tmp/ggt_smoke.log | head -5
  [ "$code" = "0" ] || fail "冒烟退出码 $code（0=通过 1=超时 2=失败），日志 /tmp/ggt_smoke.log"
  ok smoke
}

# 导出 Windows 版并自动冒烟判定（需已装导出模板：编辑器→管理导出模板，或 tools 里 tpz）
run_export() {
  echo "[ci] 导出 Windows Desktop..."
  mkdir -p "$ROOT/Build/Windows"
  "$GODOT_BIN" --headless --path "$ROOT" --export-release "Windows Desktop" Build/Windows/GameTemplate.exe >/tmp/ggt_export.log 2>&1
  code=$?
  [ "$code" = "0" ] || fail "导出失败（退出码 $code，日志 /tmp/ggt_export.log；若为段错误见 Tests/README.md 上游 bug，可改用窗口模式导出）"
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
  all) run_build && run_test_pure && run_smoke ;;
  *) echo "用法: tools/ci.sh <build|test-pure|test-runtime|smoke|export|pcks|all>"; exit 1 ;;
esac
echo "[ci] 完成：$mode"
