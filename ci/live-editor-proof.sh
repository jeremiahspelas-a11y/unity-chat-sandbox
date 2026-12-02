#!/usr/bin/env bash
set -euo pipefail
mkdir -p /work/artifacts/live-editor
OUT=/work/artifacts/live-editor
export HOME=/root
export PATH="$HOME/.local/bin:$PATH"
EDITOR=/opt/unity/Editor/Unity
LIC=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
EDITOR_PID=""
ACQUIRED=0
cleanup() {
  if [ -n "$EDITOR_PID" ]; then kill "$EDITOR_PID" 2>/dev/null || true; wait "$EDITOR_PID" 2>/dev/null || true; fi
  if [ "$ACQUIRED" = 1 ]; then
    "$LIC" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/dev/null 2>&1 || true
  fi
}
trap cleanup EXIT
cd /work
curl -fsSL https://unity.com/install.sh | bash
unity --version | tee "$OUT/cli-version.txt"
# Service-account credentials, if configured, are consumed by the CLI; never print auth JSON.
if [ -n "${UNITY_SERVICE_ACCOUNT_ID:-}" ] && [ -n "${UNITY_SERVICE_ACCOUNT_SECRET:-}" ]; then
  unity auth status >/dev/null 2>&1 || true
fi
# Try the official installer even without CLI auth, to determine whether this environment requires it.
# Do not publish install output: it may contain authentication information.
if ! timeout 180 unity pipeline install --project-path /work > /tmp/unity-pipeline-install.log 2>&1; then
  printf '%s\n' 'Official Pipeline installation did not succeed. CLI sign-in or package access may be required.' > "$OUT/status.txt"
  exit 1
fi
python3 - <<'PY'
import json
d=json.load(open('Packages/manifest.json'))
assert 'com.unity.pipeline' in d['dependencies'], 'Pipeline not in manifest'
print('Pipeline declared:',d['dependencies']['com.unity.pipeline'])
PY
test -n "$UNITY_EMAIL" && test -n "$UNITY_PASSWORD"
"$LIC" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/unity-license.log 2>&1
ACQUIRED=1
test -s "$HOME/.local/share/unity3d/Unity/Unity_lic.ulf"
# A running editor, not a separate executeMethod process for each command.
# Use a local virtual display when available; no network port or token is exposed.
if command -v xvfb-run >/dev/null; then
  xvfb-run -a "$EDITOR" -projectPath /work -logFile /tmp/unity-live-editor.log &
else
  "$EDITOR" -batchmode -nographics -projectPath /work -logFile /tmp/unity-live-editor.log &
fi
EDITOR_PID=$!
if ! timeout 360 unity status --until-ready --project-path /work > /tmp/unity-pipeline-ready.log 2>&1; then
  printf '%s\n' 'Editor launched but Pipeline readiness not verified.' > "$OUT/status.txt"
  exit 1
fi
# Run a native authoring function INSIDE the already-running Editor via the official command.
# No raw CLI auth/session/token files are exported.
if ! timeout 120 unity command script eval --project-path /work --code 'return NativeWallAuthoring.Build().name;' > /tmp/unity-pipeline-eval.log 2>&1; then
  printf '%s\n' 'Pipeline ready, native Editor command failed.' > "$OUT/status.txt"
  exit 1
fi
test -s Assets/NativeAssetLab/TimberDoorWall.prefab
grep -q 'NATIVE_UNITY_ASSET_AUTHORED' /tmp/unity-live-editor.log
printf '%s\n' 'PASS: Official Unity Pipeline controlled running Editor and authored persistent native prefab.' > "$OUT/status.txt"
cp Packages/manifest.json "$OUT/resolved-manifest.json"
