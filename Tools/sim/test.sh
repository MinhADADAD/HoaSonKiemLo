cd /home/claude/hs && python3 - <<'P'
import re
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
s=open('Assets/Editor/BuildGame.cs',encoding='utf-8').read()
s=re.sub(r'using UnityEditor[^\n]*\n','',s);s=re.sub(r'\[MenuItem\([^\]]*\)\]','',s)
s=strip_method(s,'public static void Build()');s=strip_method(s,'public static void BuildMenu()')
open('sim/t/BuildGameT.cs','w',encoding='utf-8').write(s.replace('public static class BuildGame','public static class BuildGameT'))
for f in ['BalanceTests','CombatUpgradeTests','CardTests']:open('sim/t/'+f+'.cs','w',encoding='utf-8').write(open('Assets/Editor/'+f+'.cs',encoding='utf-8').read())
P
mcs -langversion:7.2 -target:library -out:/tmp/core.dll sim/UnityStub.cs Assets/Scripts/Core/*.cs 2>&1 | grep -v warning
mcs -langversion:7.2 -out:/tmp/tests.exe -r:/tmp/core.dll sim/t/*.cs 2>&1 | grep -v warning
cd /tmp && rm -rf /tmp/hst && mkdir -p /tmp/hst/proj && mono tests.exe /home/claude/hs/Assets/Resources 2>&1 | grep -m3 "FAILED\|PASSED\|Exception"
