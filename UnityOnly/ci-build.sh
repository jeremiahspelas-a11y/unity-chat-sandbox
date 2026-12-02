#!/usr/bin/env bash
set -euo pipefail
export HOME=/root
PROJECT=/work/UnityOnly
OUT=/work/artifacts
EDITOR=/opt/unity/Editor/Unity
LIC=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
mkdir -p "$OUT"
cleanup(){ "$LIC" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/return.log 2>&1 || true; }
"$LIC" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/tmp/license.log 2>&1
trap cleanup EXIT
"$EDITOR" -batchmode -nographics -quit -projectPath "$PROJECT" -executeMethod CottageStudio.Build -customBuildPath "$OUT/webgl" -logFile "$OUT/editor.log"
grep 'COTTAGE_NATIVE_AUTHORED' "$OUT/editor.log"
test -s "$PROJECT/Assets/CottageStudioGenerated/Cottage.prefab"
test -s "$OUT/webgl/index.html"
ls "$OUT"/webgl/Build/*.wasm* >/dev/null
