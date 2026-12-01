#!/usr/bin/env bash
set -euo pipefail
sudo install -d /etc/apt/keyrings
curl -fsSL https://hub.unity3d.com/linux/keys/public | sudo gpg --batch --yes --dearmor -o /etc/apt/keyrings/unityhub.gpg
sudo tee /etc/apt/sources.list.d/unityhub.sources >/dev/null <<'EOF'
Types: deb
URIs: https://hub.unity3d.com/linux/repos/deb
Suites: stable
Components: main
Signed-By: /etc/apt/keyrings/unityhub.gpg
EOF
sudo apt-get update
sudo env DEBIAN_FRONTEND=noninteractive apt-get install -y unityhub dbus-x11 xdg-utils
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
curl -fsSL https://dl.google.com/linux/direct/google-chrome-stable_current_amd64.deb -o "$tmp/chrome.deb"
chmod 755 "$tmp"
sudo env DEBIAN_FRONTEND=noninteractive apt-get install -y "$tmp/chrome.deb"
xdg-settings set default-web-browser google-chrome.desktop || true
printf '\nSetup complete. In the Codespaces terminal, run unityhub. Keep port 6080 private. Do not install the Editor for license setup.\n'
