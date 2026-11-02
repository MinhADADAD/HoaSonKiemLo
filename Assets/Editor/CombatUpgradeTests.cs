using System;
using System.Linq;
using HoaSon;
using UnityEngine;
public static class CombatUpgradeTests {
    static int passed;
    static void Check(bool ok,string name){if(!ok)throw new Exception("Upgrade test failed: "+name);passed++;Debug.Log("PASS UPGRADE: "+name);}
    static CombatEngine Make(GameData d,string enemy="bandit") {
        var r=new Run{rng=721,hp=80};
        r.deck=new[]{"truc","gat","tan","truc","dieu","thoai","gat","diem","hoanh"}.Select(x=>new Card(x)).ToList();
        return new CombatEngine(d,r,CombatEngine.Start(d,r,new[]{enemy,"guard"}));
    }
    public static void Run() {
        passed=0;var d=GameData.Load();var b=Make(d);
        var order=b.s.hand.ToArray();int hp=b.s.hp,qi=b.s.qi,time=b.s.enemies[0].countdown;
        b.Select(3);b.Select(0);b.Select(2);b.Undo();b.Cancel();
        Check(b.s.hand.SequenceEqual(order),"undo/cancel preserve exact hand order and card instances");
        Check(b.s.hp==hp&&b.s.qi==qi&&b.s.enemies[0].countdown==time,"editing chain costs no resources or beats");
        Check(!b.Undo(),"undo empty chain is harmless");
        b.Select(0);var ui=new CombatReadout();string state=JsonUtility.ToJson(b.s),run=JsonUtility.ToJson(b.run);
        ui.Refresh(b,0);for(int i=0;i<200;i++)ui.Refresh(b,0);
        Check(ui.Simulations==1,"200 unchanged refreshes reuse one simulation");
        Check(state==JsonUtility.ToJson(b.s)&&run==JsonUtility.ToJson(b.run),"preview does not alter live combat, RNG or saved run");
        var predicted=b.Clone();predicted.Execute(0);b.Execute(0);
        Check(JsonUtility.ToJson(predicted.s)==JsonUtility.ToJson(b.s),"preview matches live resolution with two enemies");
        ui.Refresh(b,0);Check(ui.Summary=="","executed chain clears preview");
        b=Make(d);b.Select(0);ui.Refresh(b,0);int count=ui.Simulations;ui.Refresh(b,1);
        Check(ui.Simulations==count+1,"target switch refreshes preview");
        b.Yi(6);b.Empower("Nhất Niệm");ui.Refresh(b,1);
        Check(ui.Simulations==count+2,"empower invalidates preview");
        b=Make(d);b.Yi(6);Check(!b.Empower("invalid")&&b.s.heart==1,"unknown empowerment does not consume heart");
        b=Make(d);b.s.hand.Clear();b.s.hand.Add(new Card("truc"));b.s.enemies[0].hp=1;b.s.enemies[0].countdown=1;b.Select(0);
        ui.Refresh(b,0);Check(ui.Outcomes[0]=="Sẽ hạ mục tiêu","lethal hit preempts enemy intent");
        b=Make(d,"poison");b.s.hand.Clear();b.s.hand.Add(new Card("diem"));b.s.enemies[0].posture=1;b.s.enemies[0].countdown=1;b.Select(0);
        ui.Refresh(b,0);Check(ui.Outcomes[0].StartsWith("Chưa ra đòn")&&ui.Summary.Contains("Độc 0"),"breaking poison delays and cancels poison application");
        b=Make(d);b.s.hand.Clear();b.s.hand.Add(new Card("dieu"));b.s.enemies[0].countdown=1;b.Select(0);ui.Refresh(b,0);
        Check(ui.Outcomes[0].StartsWith("SẼ HÀNH ĐỘNG"),"due enemy action is reported");
        count=ui.Simulations;b.run.potions[3]=1;b.Potion(3);ui.Refresh(b,0);
        Check(ui.Simulations==count+1,"potion with pending chain refreshes forecast");
        b.Cancel();b.Select(0);b.Swap();b.Select(0);var selected=b.s.chain[0];b.Undo();
        Check(b.s.hand.Contains(selected)&&b.s.chain.Count==0,"swap resets undo history");
        Check(CombatReadout.Intent(new Enemy{hp=20,kind="area",damage=12}).Contains("không thể Né"),"area attack never suggests dodge");
        Debug.Log("Combat upgrade checks passed: "+passed);
    }
}
