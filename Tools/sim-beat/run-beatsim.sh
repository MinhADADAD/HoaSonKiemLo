#!/usr/bin/env bash
# Giả lập cân bằng hệ 5 Nhịp: bot chơi bộ bài khởi đầu, chưa có vật phẩm. Dùng: ./run-beatsim.sh [số trận mỗi loại, mặc định 300]
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; HERE="$ROOT/Tools/sim-beat"; OUT="${TMPDIR:-/tmp}/hoason-sim"; mkdir -p "$OUT"
mcs -langversion:7.2 -target:library -nowarn:0618,0414,0219,0169 -out:"$OUT/core.dll" "$HERE/UnityStub.cs" "$ROOT"/Assets/Scripts/Core/*.cs
mcs -langversion:7.2 -nowarn:0618,0414,0219,0169 -out:"$OUT/BeatSim.exe" -r:"$OUT/core.dll" "$HERE/BeatSim.cs"
cd "$OUT" && mono BeatSim.exe "$ROOT/Assets/Resources" "${1:-300}"
