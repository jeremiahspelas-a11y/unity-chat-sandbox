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
  python3 /work/ci/live-editor-diagnostics.py "$OUT" /tmp/unity-live-editor.log /tmp/unity-pipeline-ready.log /tmp/unity-pipeline-install.log /tmp/unity-pipeline-eval.log /tmp/unity-editor-register.log /tmp/unity-pipeline-editors.log || true
  if [ -n "$EDITOR_PID" ]; then kill "$EDITOR_PID" 2>/dev/null || true; wait "$EDITOR_PID" 2>/dev/null || true; fi
  if [ "$ACQUIRED" = 1 ]; then
    "$LIC" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/dev/null 2>&1 || true
  fi
}
trap cleanup EXIT
cd /work
curl -fsSL https://unity.com/install.sh | bash
unity --version | tee "$OUT/cli-version.txt"
# Register the preinstalled GameCI Editor using the official CLI.
if unity editors add /opt/unity >/tmp/unity-editor-register.log 2>&1 || unity editors add /opt/unity/Editor/Unity >>/tmp/unity-editor-register.log 2>&1; then
  echo registered > "$OUT/editor-registration.txt"
else
  echo registration_failed > "$OUT/editor-registration.txt"
fi
unity editors --installed > /tmp/unity-editors-list.log 2>&1 || true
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
# One real Editor, no quit flag. Keep logs private; export only classified failure counts.
"$EDITOR" -batchmode -nographics -accept-apiupdate -buildTarget WebGL -projectPath /work -logFile /tmp/unity-live-editor.log &
EDITOR_PID=$!
ready=0
for attempt in $(seq 1 20); do
  if ! kill -0 "$EDITOR_PID" 2>/dev/null; then
    echo 'Editor exited before Pipeline readiness.' > "$OUT/status.txt"; exit 1
  fi
  if timeout 20 unity status --until-ready --timeout 15 --project-path /work > /tmp/unity-pipeline-ready.log 2>&1; then ready=1; break; fi
  python3 /work/ci/live-editor-diagnostics.py "$OUT" /tmp/unity-live-editor.log /tmp/unity-pipeline-ready.log || true
  sleep 8
done
unity pipeline editors > /tmp/unity-pipeline-editors.log 2>&1 || true
if [ "$ready" != 1 ]; then
  echo 'Editor alive but Pipeline readiness not verified. See diagnostic categories.' > "$OUT/status.txt"; exit 1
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
