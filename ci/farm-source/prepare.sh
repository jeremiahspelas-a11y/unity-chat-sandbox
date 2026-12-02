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
node "$SRC/site-recipe.test.mjs"
node "$SRC/historical-materials.test.mjs"
node "$SRC/export.mjs" "$ROOT/Assets/FarmGenerated/source.json"

# Khronos sample asset (Microsoft / Frank Galligan, CC0). Track fetched bytes and provenance.
LANTERN="$ROOT/Assets/FarmGenerated/Lantern.glb"
fetch https://raw.githubusercontent.com/KhronosGroup/glTF-Sample-Assets/main/Models/Lantern/glTF-Binary/Lantern.glb "$LANTERN.tmp"
python3 - "$LANTERN.tmp" <<'PY'
import sys,struct,os
p=sys.argv[1]
with open(p,'rb') as f: magic,version,length=struct.unpack('<4sII',f.read(12))
assert magic==b'glTF' and version==2 and length==os.path.getsize(p), 'Invalid GLB'
PY
mv "$LANTERN.tmp" "$LANTERN"
mkdir -p "$ROOT/artifacts"
sha256sum "$LANTERN" | awk '{print $1}' > "$ROOT/artifacts/lantern-source-sha256.txt"
