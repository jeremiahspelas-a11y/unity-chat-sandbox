#!/usr/bin/env bash
# Start the existing private diagnostic worker independently of the browser terminal.
set -euo pipefail
umask 077
repo=${1:-}
issue=${2:-}
if [[ ! $repo =~ ^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$ || ! $issue =~ ^[1-9][0-9]*$ ]]; then echo "Expected private repository and issue number."; exit 2; fi
root="${HOME}/.local/state/unity-private-bridge"
mkdir -p "$root"
if [[ -z ${CODESPACE_NAME:-} ]]; then echo 'Not inside a Codespace.'; exit 2; fi
if ! command -v gh >/dev/null || ! command -v setsid >/dev/null || ! command -v flock >/dev/null; then echo 'Required GitHub CLI or Linux process utilities are missing.'; exit 3; fi
# An optional narrowly scoped Codespaces secret; never print or change credentials.
if [[ -n ${UNITY_BRIDGE_TOKEN:-} ]]; then export GH_TOKEN="$UNITY_BRIDGE_TOKEN"; fi
if ! private=$(gh api "repos/$repo" --jq '.private' 2>/dev/null) || [[ "$private" != true ]]; then
  echo 'BLOCKED: current GitHub credential cannot access the private mailbox.'
  echo 'No reinstall, public fallback or permission change attempted.'
  exit 4
fi
if ! gh api "repos/$repo/issues/$issue" --jq '.state' 2>/dev/null | grep -qx open; then echo 'BLOCKED: private issue unavailable.'; exit 5; fi
script="$root/worker.py"
log="$root/worker.log"
lock="$root/worker.lock"
# Only the pinned reviewed worker, not a mutable branch URL.
if ! curl -fsSL --max-time 30 https://raw.githubusercontent.com/jeremiahspelas-a11y/unity-chat-sandbox/011a0efdbfa9d9874b3476bbaa95c1dacabe92bc/tools/private-codespace-bridge.py -o "$script.tmp"; then echo 'Worker download failed.'; exit 6; fi
mv "$script.tmp" "$script"
python3 -m py_compile "$script"
if ! flock -n "$lock" true; then echo 'Worker already running; check private issue for live status.'; exit 0; fi
: > "$log"
# setsid plus redirected stdin/out/err avoids the browser terminal lifecycle.
setsid -f flock -n "$lock" python3 -u "$script" "$repo" "$issue" </dev/null >>"$log" 2>&1
for ((i=0;i<30;i++)); do
  if grep -q 'Private diagnostic handshake posted' "$log"; then echo 'CONNECTED: live diagnostic posted to private issue.'; exit 0; fi
  if grep -q 'Bridge stopped:' "$log"; then echo 'BLOCKED: GitHub rejected the handshake or worker failed. No connection established.'; exit 7; fi
  sleep 2
done
echo 'UNVERIFIED: no confirmed handshake yet. Do not launch a second worker.'
exit 8
