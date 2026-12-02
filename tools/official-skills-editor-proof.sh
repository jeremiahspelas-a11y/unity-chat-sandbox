#!/usr/bin/env bash
set -euo pipefail
cd /work
export HOME=/root PATH="/root/.local/bin:$PATH"
OUT=/work/artifacts/official-skills
mkdir -p "$OUT"
EDITOR=/opt/unity/Editor/Unity
LIC=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
PID="" ACQUIRED=0
cleanup(){
  if [ -n "$PID" ]; then kill "$PID" 2>/dev/null || true; wait "$PID" 2>/dev/null || true; fi
  if [ "$ACQUIRED" = 1 ]; then "$LIC" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/license-return.log 2>&1 || true; fi
}
trap cleanup EXIT
# Official upstream skills are already installed by the host step.
test -f .agents/skills/unity-pipeline/SKILL.md
test -f .claude/skills/unity-cli/SKILL.md
curl -fsSL https://unity.com/install.sh | bash >/tmp/cli-install.log 2>&1
unity --version >/tmp/cli-version.log 2>&1
unity pipeline install --project-path /work >/tmp/pipeline-install.log 2>&1
python3 - <<'PY' > "$OUT/pipeline-version.txt"
import json
print(json.load(open('Packages/manifest.json'))['dependencies']['com.unity.pipeline'])
PY
"$LIC" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/license.log 2>&1
ACQUIRED=1
test -s "$HOME/.local/share/unity3d/Unity/Unity_lic.ulf"
# Official integration-advanced guidance: persistent batch, no -quit; direct command probe
# instead of assuming status registration works for headless Editors.
"$EDITOR" -batchmode -nographics -projectPath /work -logFile /tmp/live-editor.log &
PID=$!
ready=0
for i in $(seq 1 36); do
  if ! kill -0 "$PID" 2>/dev/null; then break; fi
  if timeout 12 unity command editor status --project-path /work --format json >/tmp/editor-probe.json 2>&1; then ready=1; break; fi
  sleep 5
done
if [ "$ready" != 1 ]; then
  unity pipeline editors --format json >/tmp/editors.json 2>&1 || true
  unity status --project-path /work --format json >/tmp/status.json 2>&1 || true
  # Export only bounded diagnostic identifiers, never raw logs or discovery tokens.
  python3 - <<'PY' > "$OUT/diagnostics.txt"
import pathlib,re
for p in ['/tmp/editor-probe.json','/tmp/editors.json','/tmp/status.json','/tmp/live-editor.log']:
 s=pathlib.Path(p).read_text(errors='replace') if pathlib.Path(p).exists() else ''
 print(pathlib.Path(p).name, sorted(set(re.findall(r'\b(?:STATUS_[A-Z_]+|EDITOR_[A-Z_]+|PIPELINE_[A-Z_]+|CS\d{4}|UPM_[A-Z_]+)\b',s))))
 print('compile_error_count',len(re.findall(r'error CS\d{4}',s)), 'safe_mode_mentioned', 'safe mode' in s.lower(), 'license_error_mentioned', bool(re.search(r'no valid unity editor license|licen[cs]e activation failed',s,re.I)))
PY
  echo 'FAIL: persistent Editor direct command not ready' > "$OUT/result.txt"
  exit 1
fi
echo 'PASS: project-targeted Editor command answered' > "$OUT/result.txt"
unity command editor set_auto_tick --enabled true --project-path /work >/tmp/autotick.log 2>&1
unity command script run --file AgentScripts/OfficialNativeBuilder.cs --dry-run --project-path /work >/tmp/dry-run.log 2>&1
unity command script run --file AgentScripts/OfficialNativeBuilder.cs --entry OfficialNativeBuilder.All --project-path /work >/tmp/builder.log 2>&1
test -s Assets/NativeAssetLab/TimberDoorWall.prefab
grep -q 'NATIVE_UNITY_ASSET_AUTHORED' /tmp/live-editor.log
echo 'PASS: official script run authored a native Unity prefab inside connected Editor' >> "$OUT/result.txt"
