#!/usr/bin/env bash
# Quét chữ tiếng Anh: chơi tự động nhiều ván ở chế độ English, in mọi chuỗi còn sót tiếng Việt. Dùng: ./run-locscan.sh [số ván, mặc định 40]
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; HERE="$ROOT/Tools/sim-beat"; OUT="${TMPDIR:-/tmp}/hoason-sim"; mkdir -p "$OUT"
mcs -langversion:7.2 -target:library -nowarn:0618,0414,0219,0169 -out:"$OUT/core.dll" "$HERE/UnityStub.cs" "$ROOT"/Assets/Scripts/Core/*.cs
mcs -langversion:7.2 -nowarn:0618,0414,0219,0169 -out:"$OUT/LocScan.exe" -r:"$OUT/core.dll" "$HERE/LocScan.cs"
cd "$OUT" && mono LocScan.exe "$ROOT/Assets/Resources" "${1:-40}" ${2:+"$2"}
