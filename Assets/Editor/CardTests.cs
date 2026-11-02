using System;
using System.Linq;
using HoaSon;
using UnityEngine;
// One check per card mechanic (Tán Thức) plus representative imprints (Ấn) inside named moves.
public static class CardTests
{
    static int passed;
    static void Check(bool ok,string name){if(!ok)throw new Exception("Card test failed: "+name);passed++;Debug.Log("PASS CARD: "+name);}
    static CombatEngine Make(GameData d,params string[] enemies)
    {
        var r=new Run{rng=4242,hp=70};
        r.deck=new[]{"tan","truc","gat","diem","thoai","dieu","hoanh","hoi","bo","thuong","tan","truc"}.Select(x=>new Card(x)).ToList();
        var b=new CombatEngine(d,r,CombatEngine.Start(d,r,enemies.Length==0?new[]{"bandit"}:enemies));
        foreach(var e in b.s.enemies){e.countdown=9;e.block=0;e.dodge=0;}
        return b;
    }
    static void Play(CombatEngine b,params string[] cards){b.s.chain=cards.Select(id=>new Card(id)).ToList();b.Execute(0);}
    public static void Run()
    {
        passed=0;var d=GameData.Load();
        Check(d.cards.Length==23&&d.cards.Select(c=>c.keyword).Distinct().Count()==23,"23 cards with distinct keywords");
        Check(d.cards.Select(c=>c.imprint).Distinct().Count()>=22,"imprints are card-specific");
        var b=Make(d,"bandit","guard");int a=b.s.enemies[0].hp,g=b.s.enemies[1].hp;Play(b,"hoanh");
        Check(a-b.s.enemies[0].hp==2&&g-b.s.enemies[1].hp==2,"Hoành Trảm hits every enemy");
        b=Make(d);var e=b.s.enemies[0];e.block=10;a=e.hp;Play(b,"truc");
        Check(a-e.hp==4,"Trực Thứ ignores all block");
        b=Make(d);e=b.s.enemies[0];e.damage=9;Play(b,"diem");
        Check(e.damage==6,"Điểm Kiếm weakens the current intent by 3");
        b=Make(d);e=b.s.enemies[0];e.block=10;e.dodge=1;a=e.hp;Play(b,"thuong");
        Check(e.block==0&&e.dodge==0&&a-e.hp==3,"Thượng Khiêu strips block and dodge, then hits");
        b=Make(d);e=b.s.enemies[0];e.hp=8;Play(b,"ha");
        Check(e.hp==0,"Hạ Trảm doubles below 30% health");
        b=Make(d);Play(b,"hoi");
        Check(b.s.hand.Any(c=>c.id=="hoi")&&b.s.recallUsed,"Hồi Kiếm returns to hand");
        b=Make(d);e=b.s.enemies[0];e.flowers=1;a=e.hp;Play(b,"lientram");
        Check(a-e.hp==9,"Liên Hoàn Trảm: three hits, +1 each on a flowered foe");
        b=Make(d);e=b.s.enemies[0];Play(b,"maidiem");Check(e.flowers==1,"Mai Hoa Điểm seeds a flower");
        e.flowers=3;a=e.hp;Play(b,"maidiem");Check(e.flowers==0&&a-e.hp==12,"Mai Hoa Điểm blooms at three flowers");
        b=Make(d);e=b.s.enemies[0];Play(b,"tan");a=e.hp;Play(b,"truc");
        Check(b.s.advance==0&&a-e.hp==6,"Tấn Bộ adds 2 to the next attack");
        b=Make(d);e=b.s.enemies[0];e.damage=15;Play(b,"thoai");
        Check(b.s.block==6,"Thoái Bộ blocks 40% of the nearest intent");
        b=Make(d);e=b.s.enemies[0];Play(b,"bo");int p=e.posture;Play(b,"pha");
        Check(p-e.posture==18||e.opening,"Hoành Bộ flank adds 50% Phá Thế to the next strike");
        b=Make(d);int hand=b.s.hand.Count;Play(b,"phi");
        Check(b.s.dodge==1&&b.s.hand.Count==hand+1,"Phi Bộ dodges and draws a card");
        b=Make(d);e=b.s.enemies[0];Play(b,"tru");e.countdown=1;e.damage=0;b.Advance(1);
        Check(b.s.cycle==1&&b.s.block==5,"Trụ Bộ keeps block through the cycle end");
        b=Make(d);e=b.s.enemies[0];e.countdown=1;e.kind="area";e.damage=12;int hp=b.s.hp;Play(b,"thietban");
        Check(b.s.hp==hp,"Thiết Bản Kiều dodges a one-beat attack, even an area one");
        b=Make(d);e=b.s.enemies[0];e.countdown=1;e.kind="attack";e.damage=4;a=e.hp;int yi=b.s.yi;Play(b,"gat");
        Check(a-e.hp==4&&b.s.yi>yi,"Gạt Kiếm counters a fully blocked attack");
        b=Make(d);e=b.s.enemies[0];e.kind="attack";e.damage=10;p=e.posture;Play(b,"ta");
        Check(p-e.posture==6,"Tá Lực breaks with 60% of the intent's force");
        b=Make(d);e=b.s.enemies[0];e.posture=10;e.kind="attack";e.damage=12;Play(b,"pha");
        Check(e.opening&&e.kind=="recover"&&e.damage==0,"Phá Thế cancels the intent when it breaks");
        b=Make(d);e=b.s.enemies[0];e.kind="attack";e.damage=10;e.countdown=2;Play(b,"tulang");a=e.hp;hp=b.s.hp;b.Advance(1);
        Check(a-e.hp==5&&hp-b.s.hp==5,"Tứ Lạng Bạt Thiên Cân reflects half of the next attack");
        b=Make(d);b.s.qi=0;Play(b,"dieu");
        Check(b.s.qi==3,"Điều Tức gives +1 extra qi while Khí Nghịch is zero");
        b=Make(d);b.s.qi=0;b.s.reverse=1;Play(b,"dieu");
        Check(b.s.qi==2&&b.s.reverse==0,"Điều Tức lowers Khí Nghịch otherwise");
        b=Make(d);e=b.s.enemies[0];b.s.qi=0;Play(b,"tu");Check(b.s.qi==1&&b.s.pendingQi==3,"Tụ Khí banks delayed qi");
        e.countdown=1;e.damage=0;b.Advance(1);Check(b.s.qi==4&&b.s.pendingQi==0,"Tụ Khí pays out when an enemy acts");
        b=Make(d);b.s.poison=3;yi=b.s.yi;Play(b,"tinh");Check(b.s.poison==1&&b.s.yi==yi+1,"Tĩnh Tâm cleanses and grants Kiếm Ý");
        b=Make(d);e=b.s.enemies[0];e.dodge=1;b.s.qi=2;a=e.hp;Play(b,"kiemkhi");
        Check(a-e.hp==6&&b.s.qi==1,"Kiếm Khí costs 1 qi and cannot be dodged");
        b=Make(d);e=b.s.enemies[0];int cd=e.countdown;Play(b,"tamnhan");
        Check(e.countdown==cd&&e.opening,"Tâm Nhãn costs no beat and exposes an opening");
        b.s.chain=new[]{new Card("tamnhan")}.ToList();Check(b.Error(0)!="","Tâm Nhãn once per combat");b.Cancel();
        // imprints
        b=Make(d);e=b.s.enemies[0];e.damage=9;Play(b,"tan","diem");Check(e.damage==8,"Ấn Điểm Kiếm weakens the intent inside a move");
        b=Make(d);b.run.learned.Add("mai");Play(b,"hoanh","hoi","truc");Check(b.s.hand.Any(c=>c.id=="hoi"),"Ấn Hồi Kiếm returns it after the move");
        b=Make(d);Play(b,"thoai","gat");Check(b.s.parryYi,"Ấn Gạt Kiếm arms a Kiếm Ý parry");
        b=Make(d);b.run.ultimate="phavan";b.s.chain=new[]{"dieu","tu","bo","tan","truc"}.Select(x=>new Card(x)).ToList();
        Check(b.Cost(b.Matched())==3,"Ấn Tụ Khí lowers the move's qi cost");b.Cancel();
        b=Make(d);b.run.learned.Add("trieu");e=b.s.enemies[0];e.dodge=1;b.s.qi=5;a=e.hp;Play(b,"dieu","tan","kiemkhi","ha");
        Check(a>e.hp,"Ấn Kiếm Khí makes the move undodgeable");
        b=Make(d);b.s.chain=new[]{new Card("tan"),new Card("truc")}.ToList();var c2=b.Clone();c2.Execute(0);b.Execute(0);
        Check(JsonUtility.ToJson(c2.s)==JsonUtility.ToJson(b.s),"preview still equals execution with imprints");
        b=Make(d);b.s.hand=new[]{"truc","thoai","gat","hoanh"}.Select(x=>new Card(x)).ToList();b.s.chain=new[]{new Card("tan")}.ToList();
        Check(b.StepsAfter(b.s.hand[0])==0&&b.StepsAfter(b.s.hand[2])==-1,"combo hint: Trực Thứ completes Thanh Phong, Gạt Kiếm has no route");
        b.s.chain=new[]{new Card("thoai")}.ToList();b.run.learned.Add("nhan");
        Check(b.StepsAfter(b.s.hand[2])==0,"combo hint: Gạt Kiếm completes Bạch Vân after Thoái Bộ");
        Debug.Log("Card checks passed: "+passed);
    }
}
