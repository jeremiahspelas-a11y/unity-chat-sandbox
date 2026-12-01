#!/usr/bin/env bash
set -euo pipefail
# Run as the Codespace user, not root. No credentials or license contents are printed or committed.
export PATH="$HOME/.local/bin:$PATH"
# Fit the active terminal window to the current desktop, if wmctrl is available.
if command -v wmctrl >/dev/null 2>&1 && [ -n "${DISPLAY:-}" ]; then
  wmctrl -r :ACTIVE: -b add,maximized_vert,maximized_horz || true
fi
if ! command -v unity >/dev/null 2>&1; then
  echo "Installing official Unity CLI..."
  curl -fsSL https://unity.com/install.sh | bash
fi
echo "Checking CLI version..."
unity --version
echo "Checking sign-in status..."
if unity auth status; then
  echo "Unity account is signed in. Run unity license status next."
else
  echo "Starting Unity browser sign-in. Use the official Unity sign-in page."
  unity auth login
  echo "Sign-in finished. Run unity license status next."
fi
# Personal license terms must be accepted by the user separately.
# A CLI entitlement may not generate a legacy ULF file; do not assume GameCI readiness.
