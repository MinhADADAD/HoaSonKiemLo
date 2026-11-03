#!/usr/bin/env bash
# Chạy toàn bộ test (hệ cũ + 34 phép kiểm hệ 5 Nhịp) ngoài Unity. Cần mono + mcs (Linux, macOS hoặc WSL trên Windows).
# Trong Unity, các test này tự chạy mỗi lần build (Build-StS.cmd / Build-va-QA.cmd) và menu "Hoa Son/Run regression tests".
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; HERE="$ROOT/Tools/sim-beat"; OUT="${TMPDIR:-/tmp}/hoason-sim"; mkdir -p "$OUT"
python3 - "$ROOT" "$HERE" <<'P'
import re,sys
root,here=sys.argv[1],sys.argv[2]
def strip_method(s,sig):
    i=s.find(sig)
    if i<0:return s
    j=s.index('{',i);d=0;k=j
    while True:
        if s[k]=='{':d+=1
        elif s[k]=='}':
            d-=1
            if d==0:break
        k+=1
    return s[:i]+s[k+1:]
s=open(root+'/Assets/Editor/BuildGame.cs',encoding='utf-8').read()
s=re.sub(r'using UnityEditor[^\n]*\n','',s);s=re.sub(r'\[MenuItem\([^\]]*\)\]','',s)
s=strip_method(s,'public static void Build()');s=strip_method(s,'public static void BuildMenu()')
open(here+'/t/BuildGameT.cs','w',encoding='utf-8').write(s.replace('public static class BuildGame','public static class BuildGameT'))
for f in ['BalanceTests','CombatUpgradeTests','CardTests']:open(here+'/t/'+f+'.cs','w',encoding='utf-8').write(open(root+'/Assets/Editor/'+f+'.cs',encoding='utf-8').read())
P
mcs -langversion:7.2 -target:library -nowarn:0618,0414,0219,0169 -out:"$OUT/core.dll" "$HERE/UnityStub.cs" "$ROOT"/Assets/Scripts/Core/*.cs
mcs -langversion:7.2 -nowarn:0618,0414,0219,0169 -out:"$OUT/tests.exe" -r:"$OUT/core.dll" "$HERE"/t/*.cs
cd "$OUT" && mono tests.exe "$ROOT/Assets/Resources" 2>&1 | grep -E "5-beat checks|FAILED|ALL TESTS PASSED|Exception"
