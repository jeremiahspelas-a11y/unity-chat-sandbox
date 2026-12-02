#!/usr/bin/env bash
# Launch the actual Unity Editor in the user's existing PRIVATE Codespace desktop.
# No CI, Pages, paid resources, external tunnel, credential collection or public ports.
set -euo pipefail
VERSION=6000.3.29f1
REV=39078d2935c2853bc17048a6ca8273ad75e38134
REPO=https://github.com/jeremiahspelas-a11y/unity-chat-sandbox.git
export DISPLAY="${DISPLAY:-:1}"
export PATH="$HOME/.local/bin:$PATH"
export LIBGL_ALWAYS_SOFTWARE=1
ROOT="${HOME}/unity-phone-studio"
LOG="$ROOT/diagnostics"
mkdir -p "$LOG"
stage(){ printf '\n=== %s ===\n' "$*"; }
trap 'printf "\nSetup stopped at line %s. Review the last error above; no build or payment was submitted.\n" "$LINENO" >&2' ERR
stage "Desktop and resources"
test "$(uname -m)" = x86_64 || { echo "Need x86-64 Linux for this pinned Editor"; exit 1; }
if ! command -v xdpyinfo >/dev/null || ! command -v glxinfo >/dev/null; then
  sudo apt-get update -qq
  sudo apt-get install -y mesa-utils x11-utils libgl1-mesa-dri libgtk-3-0 libnss3 libgbm1 libsecret-1-0 libasound2 dbus-x11 xdg-utils
fi
xdpyinfo > "$LOG/display.txt" || { echo "No reachable desktop. Open private port 6080 in your existing Codespace first."; exit 1; }
glxinfo -B | tee "$LOG/graphics.txt"
free -h
df -h "$ROOT"
stage "Official Unity CLI"
if ! command -v unity >/dev/null; then
  curl -fsSL https://unity.com/install.sh -o "$LOG/unity-cli-installer.sh"
  bash "$LOG/unity-cli-installer.sh"
fi
command -v unity
unity --version
stage "Install exact Editor only if absent"
if ! unity editors -i | grep -F "$VERSION"; then
  avail=$(df -Pk "$ROOT" | awk 'NR==2 {print $4}')
  if [ "$avail" -lt 14680064 ]; then echo "Less than 14 GiB available; stopping before large installation. Do not purchase storage automatically."; exit 1; fi
  unity install "$VERSION"
fi
stage "Open the already tested cottage source, in a separate checkout"
if [ ! -d "$ROOT/cottage/.git" ]; then
  git init -q "$ROOT/cottage"
  git -C "$ROOT/cottage" remote add origin "$REPO"
  git -C "$ROOT/cottage" fetch --depth 1 origin "$REV"
  git -C "$ROOT/cottage" checkout --detach "$REV"
fi
test "$(git -C "$ROOT/cottage" rev-parse HEAD)" = "$REV" || { echo "Existing cottage checkout has different work; preserving it."; exit 1; }
PROJECT="$ROOT/cottage/UnityOnly"
test -f "$PROJECT/Assets/Editor/CottageStudio.cs"
stage "Verify a local Unity license"
if ! unity license status; then
  printf '%s\n' 'Unity needs your own account sign-in. The browser opens inside the private desktop.'
  unity auth login
  printf '%s\n' 'Read the Unity Personal license terms at https://unity.com/legal/editor-terms-of-service and confirm you are eligible.'
  read -r -p 'Type ACCEPT to activate Unity Personal, or anything else to stop: ' consent </dev/tty
  [ "$consent" = ACCEPT ] || exit 1
  unity license activate --personal --accept-eula
  unity license status
fi
stage "Install Unity Pipeline in this isolated checkout"
unity pipeline install --project-path "$PROJECT"
stage "Open the actual graphical Editor (not batch mode)"
unity open "$PROJECT"
if [ -n "${CODESPACE_NAME:-}" ] && [ -n "${GITHUB_CODESPACES_PORT_FORWARDING_DOMAIN:-}" ]; then
  printf '\nPrivate desktop URL (requires your GitHub session): https://%s-6080.%s/\n' "$CODESPACE_NAME" "$GITHUB_CODESPACES_PORT_FORWARDING_DOMAIN"
fi
stage "Verify connected Editor and generate the native scene"
if unity status --until-ready --project-path "$PROJECT" --timeout 180; then
  unity command editor status --project-path "$PROJECT"
  unity command script eval 'CottageStudio.Generate(); return UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().name;' --project-path "$PROJECT"
  test -s "$PROJECT/Assets/CottageStudioGenerated/Cottage.unity"
  test -s "$PROJECT/Assets/CottageStudioGenerated/Cottage.prefab"
  printf '\nNative cottage scene and prefab exist. Inspect the Scene view in the private desktop.\n'
else
  echo "Editor readiness not verified. Inspect the real Unity window and local Editor log before retrying."
  unity pipeline editors || true
  exit 1
fi
