#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
SRC="$ROOT/ci/farm-source"
CACHE="$ROOT/Library/farm-tools"
mkdir -p "$CACHE" "$SRC/node_modules/three" "$ROOT/Assets/FarmGenerated"
fetch() { if command -v curl >/dev/null; then curl -fL --retry 3 "$1" -o "$2"; else wget -q "$1" -O "$2"; fi; }
if ! command -v node >/dev/null; then
 if [ ! -x "$CACHE/node/bin/node" ]; then
  fetch https://nodejs.org/dist/v22.16.0/node-v22.16.0-linux-x64.tar.xz "$CACHE/node.tar.xz"
  mkdir -p "$CACHE/node"; tar -xJf "$CACHE/node.tar.xz" -C "$CACHE/node" --strip-components=1
 fi
 export PATH="$CACHE/node/bin:$PATH"
fi
if [ ! -f "$SRC/node_modules/three/package.json" ]; then
 fetch https://registry.npmjs.org/three/-/three-0.170.0.tgz "$CACHE/three.tgz"
 tar -xzf "$CACHE/three.tgz" --strip-components=1 -C "$SRC/node_modules/three"
fi
node "$SRC/roof-orientation.test.mjs"
node "$SRC/export.mjs" "$ROOT/Assets/FarmGenerated/source.json"

python3 "$SRC/fetch-materials.py" "$ROOT/Assets/FarmGenerated/ImportedPBR" "$CACHE/pbr"
mkdir -p "$ROOT/artifacts"
cp "$ROOT/Assets/FarmGenerated/ImportedPBR/material-provenance.json" "$ROOT/artifacts/material-provenance.json"
