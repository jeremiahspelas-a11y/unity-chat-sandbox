#!/usr/bin/env bash
# Allowlisted Unity operations for the sandbox: prepare scene, EditMode tests, PlayMode tests, WebGL build.
# Runs identically inside the GameCI container on GitHub runners and on a local licensed Editor.
#   UNITY_BIN       Editor binary (default: /opt/unity/Editor/Unity as in unityci/editor images)
#   PROJECT         Project path (default: cwd)   OUT  Output dir (default: $PROJECT/artifacts)
#   OPERATIONS      Comma list from: test,build (default: test,build)
#   UNITY_EMAIL / UNITY_PASSWORD  If set and no licence is present, acquire a Unity Personal ULF with the
#                   Editor's bundled Unity Licensing Client (--activate-ulf) and return it on exit.
# Never prints credentials or licence contents.
set -uo pipefail
UNITY_BIN="${UNITY_BIN:-/opt/unity/Editor/Unity}"
PROJECT="${PROJECT:-$PWD}"; OUT="${OUT:-$PROJECT/artifacts}"; OPERATIONS="${OPERATIONS:-test,build}"
EDITOR_DIR="$(dirname "$(readlink -f "$UNITY_BIN")")"
LIC_CLIENT="$EDITOR_DIR/Data/Resources/Licensing/Client/Unity.Licensing.Client"
ULF="$HOME/.local/share/unity3d/Unity/Unity_lic.ulf"
mkdir -p "$OUT/logs"
STATUS=success; NOTES=(); ACQUIRED=0
note() { NOTES+=("$1"); echo "[unity-run] $1"; }

return_licence() {
  if [ "$ACQUIRED" = 1 ]; then
    if "$LIC_CLIENT" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" > "$OUT/logs/licence-return.log" 2>&1
    then echo "[unity-run] licence returned"; else echo "[unity-run] WARNING: licence return failed (see licence-return.log)"; fi
    sed -i -E 's/[A-Za-z0-9+\/=_-]{40,}/<redacted>/g' "$OUT/logs/licence-return.log"
  fi
}
trap return_licence EXIT

if [ ! -s "$ULF" ] && [ -n "${UNITY_EMAIL:-}" ] && [ -n "${UNITY_PASSWORD:-}" ]; then
  echo "[unity-run] acquiring Unity Personal ULF with bundled licensing client ($("$LIC_CLIENT" --version 2>/dev/null | head -1))"
  "$LIC_CLIENT" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" > "$OUT/logs/licence-activate.log" 2>&1
  rc=$?
  sed -i -E 's/[A-Za-z0-9+\/=_-]{40,}/<redacted>/g' "$OUT/logs/licence-activate.log"
  grep -viE 'password|token|serial|<DeveloperData|<Value' "$OUT/logs/licence-activate.log" | tail -20
  if [ $rc -ne 0 ] || [ ! -s "$ULF" ]; then
    note "licence activation failed (exit $rc)"; STATUS=failure
  else ACQUIRED=1; note "licence acquired (ULF $(wc -c < "$ULF") bytes)"; fi
fi

declare -A RC
run_unity() { # name, args...
  local name=$1; shift; local t0=$(date +%s)
  "$UNITY_BIN" -batchmode -nographics -projectPath "$PROJECT" -logFile "$OUT/logs/$name.log" "$@"
  RC[$name]=$?; echo "[unity-run] $name exit=${RC[$name]} seconds=$(( $(date +%s)-t0 ))"
  grep -E 'error CS|No valid Unity Editor license|UNITY_SANDBOX_' "$OUT/logs/$name.log" | sort -u | head -20
}

if [ "$STATUS" = success ]; then
  { command -v python3 >/dev/null && python3 "$PROJECT/ci/fetch-cc0.py" "$PROJECT/Assets/ThirdPartyCC0"; } || [ -s "$PROJECT/Assets/ThirdPartyCC0/LICENSES.json" ] || note "CC0 maps not fetched (terrain uses flat layers)"
  bash "$PROJECT/ci/farm-source/prepare.sh" || { STATUS=failure; note "original farm mesh export failed"; }
fi

if [ "$STATUS" = success ]; then
  run_unity native-setup -executeMethod UnityNativeSetup.PrepareProject
  [ "${RC[native-setup]}" = 0 ] || { STATUS=failure; note "URP/sample setup failed"; }
  run_unity prepare-scene -quit -executeMethod SandboxBuild.PrepareScene
  [ "${RC[prepare-scene]}" = 0 ] || { STATUS=failure; note "scene preparation failed"; }
fi
if [ "$STATUS" = success ] && [[ ",$OPERATIONS," == *,test,* ]]; then
  run_unity editmode-tests -runTests -testPlatform EditMode -testResults "$OUT/editmode-results.xml"
  run_unity native-farm-prep -executeMethod FarmProductionPass.PrepareForTestsCli
  run_unity playmode-tests -runTests -testPlatform PlayMode -testResults "$OUT/playmode-results.xml"
  [ "${RC[editmode-tests]}" = 0 ] && [ "${RC[playmode-tests]}" = 0 ] || { STATUS=failure; note "tests failed"; }
fi
if [ "$STATUS" = success ] && [[ ",$OPERATIONS," == *,build,* ]]; then
  # The Progressive Lightmapper renders Meta passes: bake with a (virtual) graphics device, not -nographics.
  if command -v xvfb-run >/dev/null; then
    t0=$(date +%s); xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY_BIN" -batchmode -force-glcore -projectPath "$PROJECT" -logFile "$OUT/logs/webgl-build.log" -quit -executeMethod SandboxBuild.Build -customBuildPath "$OUT/webgl"
    RC[webgl-build]=$?; echo "[unity-run] webgl-build (xvfb/glcore) exit=${RC[webgl-build]} seconds=$(( $(date +%s)-t0 ))"
  else
    run_unity webgl-build -quit -executeMethod SandboxBuild.Build -customBuildPath "$OUT/webgl"
  fi
  if [ "${RC[webgl-build]}" = 0 ] && ls "$OUT"/webgl/Build/*.wasm* >/dev/null 2>&1 && [ -s "$OUT/webgl/index.html" ]
  then note "webgl build ok ($(du -sb "$OUT/webgl" | cut -f1) bytes)"; else STATUS=failure; note "webgl build failed"; fi
fi

printf '%s\n' "$STATUS" > "$OUT/status.txt"; printf '%s\n' "${NOTES[@]}" > "$OUT/notes.txt"
command -v python3 >/dev/null && python3 "$(dirname "$0")/summarize.py" "$OUT"
[ "$STATUS" = success ]
