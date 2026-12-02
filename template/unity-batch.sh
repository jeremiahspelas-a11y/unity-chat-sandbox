#!/usr/bin/env bash
# Generic Unity batch runner (reusable template). Runs inside a unityci/editor image.
# Acquires a Unity Personal ULF with the Editor's bundled Licensing Client from UNITY_EMAIL/UNITY_PASSWORD,
# runs EditMode/PlayMode tests and an optional build method, writes $OUT/summary.json, returns the licence on exit.
#   PROJECT (default .)  OUT (default $PROJECT/artifacts)  OPERATIONS (test,build)
#   PRE_METHOD   optional -executeMethod run before tests (e.g. scene generation / pipeline setup)
#   BUILD_METHOD -executeMethod for the build (receives -customBuildPath "$OUT/build")
# Never prints credentials or licence contents.
set -uo pipefail
UNITY_BIN="${UNITY_BIN:-/opt/unity/Editor/Unity}"; PROJECT="${PROJECT:-$PWD}"; OUT="${OUT:-$PROJECT/artifacts}"
OPERATIONS="${OPERATIONS:-test,build}"; PRE_METHOD="${PRE_METHOD:-}"; BUILD_METHOD="${BUILD_METHOD:-}"
LIC="$(dirname "$(readlink -f "$UNITY_BIN")")/Data/Resources/Licensing/Client/Unity.Licensing.Client"
ULF="$HOME/.local/share/unity3d/Unity/Unity_lic.ulf"; mkdir -p "$OUT/logs"; STATUS=success; ACQ=0; NOTES=()
note() { NOTES+=("$1"); echo "[unity-batch] $1"; }
redact() { sed -i -E 's/[A-Za-z0-9+\/=_-]{40,}/<redacted>/g' "$1"; }
finish() { [ "$ACQ" = 1 ] && { "$LIC" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" > "$OUT/logs/licence-return.log" 2>&1 && echo "[unity-batch] licence returned"; redact "$OUT/logs/licence-return.log"; }; }
trap finish EXIT
if [ ! -s "$ULF" ] && [ -n "${UNITY_EMAIL:-}" ] && [ -n "${UNITY_PASSWORD:-}" ]; then
  "$LIC" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" > "$OUT/logs/licence-activate.log" 2>&1; rc=$?; redact "$OUT/logs/licence-activate.log"
  if [ $rc -eq 0 ] && [ -s "$ULF" ]; then ACQ=1; note "licence acquired"; else note "licence activation failed ($rc)"; STATUS=failure; fi
fi
run() { local n=$1; shift; local t=$(date +%s); "$UNITY_BIN" -batchmode -nographics -projectPath "$PROJECT" -logFile "$OUT/logs/$n.log" "$@"; local rc=$?
        echo "[unity-batch] $n exit=$rc seconds=$(( $(date +%s)-t ))"; grep -E 'error CS' "$OUT/logs/$n.log" | sort -u | head -20; return $rc; }
[ "$STATUS" = success ] && [ -n "$PRE_METHOD" ] && { run pre -quit -executeMethod "$PRE_METHOD" || { STATUS=failure; note "pre method failed"; }; }
if [ "$STATUS" = success ] && [[ ",$OPERATIONS," == *,test,* ]]; then
  run editmode-tests -runTests -testPlatform EditMode -testResults "$OUT/editmode-results.xml" || { STATUS=failure; note "EditMode tests failed"; }
  run playmode-tests -runTests -testPlatform PlayMode -testResults "$OUT/playmode-results.xml" || { STATUS=failure; note "PlayMode tests failed"; }
fi
if [ "$STATUS" = success ] && [[ ",$OPERATIONS," == *,build,* ]] && [ -n "$BUILD_METHOD" ]; then
  run build -quit -executeMethod "$BUILD_METHOD" -customBuildPath "$OUT/build" || { STATUS=failure; note "build failed"; }
fi
printf '%s\n' "$STATUS" > "$OUT/status.txt"; printf '%s\n' "${NOTES[@]}" > "$OUT/notes.txt"
[ "$STATUS" = success ]
