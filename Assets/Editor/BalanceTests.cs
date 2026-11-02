using System;
using System.IO;
using System.Linq;
using HoaSon;
using UnityEngine;
public static class BalanceTests
{
    static int passed;
    static void Check(bool ok,string message){if(!ok)throw new Exception("Balance test failed: "+message);passed++;Debug.Log("PASS BALANCE: "+message);}
    static CombatEngine Make(GameData d,string id="boss1",string level="normal")
    {
        var r=new Run{rng=923,balance=level=="legacy"?null:d.balance.profiles.First(p=>p.id==level).Copy()};
        r.deck=new[]{"tan","truc","gat","diem","thoai","dieu","hoanh","hoi","bo","thuong","tan","truc"}.Select(x=>new Card(x)).ToList();
        return new CombatEngine(d,r,CombatEngine.Start(d,r,new[]{id}));
    }
    static void Due(CombatEngine b){b.s.block=1000;b.s.enemies[0].countdown=1;b.Advance(1);}
    public static void Run()
    {
        passed=0;var d=GameData.Load();var b=Make(d,"boss5","hard");var e=b.s.enemies[0];
        Check(e.hp==184&&e.damage==19,"hard spawn HP and final declared damage scaled once");
        Due(b);Due(b);Due(b);Check(e.damage==19,"intent cycle does not compound damage multipliers");
        e.hp=30;Due(b);Check(e.kind=="final"&&e.damage==33&&e.countdown==3,"hard final attack retains three-beat warning and scaled damage");
        b.Break(e,999);Check(e.kind=="recover"&&e.damage==0&&e.amount==0,"break clears cancelled finisher payload");
        int hp=b.s.hp;e.countdown=1;b.s.block=0;b.Advance(1);Check(b.s.hp==hp&&b.s.injury==0,"cancelled finisher cannot hit or injure later");
        b=Make(d);e=b.s.enemies[0];b.s.history.AddRange(new[]{"Thủ","Phản","Thủ"});b.s.namedActions=3;Due(b);
        Check(e.kind=="poison"&&e.damage==0&&e.amount==2,"adaptive poison does not inherit old direct damage");
        b.Break(e,999);hp=b.s.hp;e.countdown=1;b.s.block=0;b.Advance(1);
        Check(b.s.hp==hp&&b.s.poison==0,"interrupted adaptive poison has neither damage nor stacks");
        b=Make(d);e=b.s.enemies[0];b.s.history.AddRange(new[]{"Công","Thủ","Công"});b.s.namedActions=3;Due(b);
        Check(e.adaptation.StartsWith("Đọc nhóm"),"repeated group still triggers adaptation");
        Due(b);Check(e.adaptation=="","one normal intent after adaptation");
        Due(b);Check(e.adaptation=="","unchanged history cannot retrigger adaptation");
        b.s.namedActions++;Due(b);Check(e.adaptation=="","one new named move is insufficient");
        b.s.namedActions++;Due(b);Check(e.adaptation.StartsWith("Đọc nhóm"),"two fresh named moves permit renewed adaptation");
        b=Make(d,"bandit");b.s.history.AddRange(new[]{"Công","Công","Công"});b.s.namedActions=10;Due(b);
        Check(b.s.enemies[0].adaptation=="","normal enemy never uses adaptation");
        b=Make(d,"boss1","legacy");b.s.history.AddRange(new[]{"Công","Công","Công"});Due(b);Due(b);
        Check(b.s.enemies[0].adaptation!="","old save retains original adaptation frequency");
        b=Make(d,"boss1","easy");Check(b.s.enemies[0].hp==72&&b.s.enemies[0].damage==8,"training (easy) health and damage");
        b=Make(d);b.s.chain.Add(new Card("tan"));b.s.chain.Add(new Card("truc"));
        var c=b.Clone();Check(JsonUtility.ToJson(c.s)==JsonUtility.ToJson(b.s),"typed clone equals complete serialized state");
        c.s.hand[0].upgraded=true;c.s.enemies[0].hp=1;c.s.history.Add("Khí");c.s.draw.Clear();
        Check(!b.s.hand[0].upgraded&&b.s.enemies[0].hp==100&&b.s.history.Count==0&&b.s.draw.Count>0,"clone owns mutable cards enemies and lists");
        c=b.Clone();c.Execute(0);b.Execute(0);Check(JsonUtility.ToJson(c.s)==JsonUtility.ToJson(b.s),"new rules preview exactly matches execution");
        b=Make(d,"boss5");e=b.s.enemies[0];e.kind="final";e.damage=30;e.amount=1;e.countdown=5;
        for(int i=0;i<2;i++){b.s.chain.Add(new Card("gat"));b.s.chain.Add(new Card("diem"));b.Execute(0);}
        Check(e.kind=="recover"&&e.damage==0&&e.amount==0,"two-step counter clears finisher payload");
        var folder=Path.GetFullPath("work/balance-save-tests");var j=new Journey(d,folder);j.difficulty="hard";j.New(711);
        var saved=JsonUtility.ToJson(j.run);var reload=new Journey(d,folder);reload.difficulty="easy";
        Check(reload.Load()&&reload.run.balance.id=="hard"&&JsonUtility.ToJson(reload.run)==saved,"continue preserves snapshot regardless of menu difficulty");
        d.balance.profiles.First(p=>p.id=="hard").enemyHp=1.5f;
        Check(j.run.balance.enemyHp==1.15f,"active run is independent of edited configuration");
        j.run.balance=null;j.Save();Check(reload.Load()&&reload.run.balance==null,"legacy save migrates without assigning new rules");
        Check(Make(d,"boss1","legacy").s.enemies[0].hp==100,"legacy HP remains baseline");
        Debug.Log("Balance checks passed: "+passed);
    }
}
