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

// ---------------------------------------------------------------------------------------------
// Tests for the 5-beat frame (BeatEngine) — the system the game actually runs.
// Called by BuildGame (menu "Run regression tests" and every build); a failure stops the build.
// Same file as CardTests on purpose: a brand-new .cs file can miss Unity's first compile pass.
// ---------------------------------------------------------------------------------------------
public static class BeatTests
{
    static int passed;
    static GameData d;
    static void Check(bool ok,string name){if(!ok)throw new System.Exception("BEAT TEST FAILED: "+name);passed++;Debug.Log("PASS (5 nhịp): "+name);}
    static Journey NewJourney(int seed){var j=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-beattest"));j.New(seed);return j;}
    // a fight with fixed, harmless enemies (5000 HP, posture 999, no telegraphed hits) and the given v3 items in the bag
    static BeatEngine Make(string grp,int seed,int chapter,params int[] items)
    {
        var r=NewJourney(seed).run;r.chapter=chapter;r.gear.Clear();
        int x=0;foreach(var n in items){r.gear.Add(new Gear(ItemsV3.Id(n),x,3));x+=2;}
        var c=CombatEngine.Start(d,r,grp.Split('+'));var b=new BeatEngine(d,r,c);b.Begin();
        foreach(var e in b.s.enemies){e.hp=e.maxHp=5000;e.posture=e.maxPosture=999;e.block=0;e.dodge=0;}
        b.hits.Clear();b.secret.Clear();return b;
    }
    static void Hand(BeatEngine b,params string[] ids){b.s.hand.Clear();foreach(var id in ids)b.s.hand.Add(new Card(id));}
    static void PlayAll(BeatEngine b){while(b.s.hand.Count>0)if(!b.Place(0))throw new System.Exception("cannot place "+b.s.hand[0].id+": "+b.CanPlace(0));}
    static int Dealt(BeatEngine b,int j){int hp=b.s.enemies[j].hp;b.Execute();return hp-b.s.enemies[j].hp;}

    public static void Run()
    {
        passed=0;d=GameData.Load();BeatEngine.RegisterCards(d);

        // ---- 30/10 fixes ---------------------------------------------------------------------
        foreach(var id in new[]{"thoai","phi","tulang","bo","diem","tamnhan"})
            Check(BeatEngine.Text(id,false)!=BeatEngine.Text(id,true),"nâng cấp "+id+" có tác dụng");
        Check(BeatEngine.Stat("tulang",true).reflect==.75f&&BeatEngine.Stat("bo",true).bpMul==1.75f&&BeatEngine.Stat("diem",true).weaken==4,"số liệu nâng cấp Tứ Lạng / Hoành Bộ / Điểm Kiếm");
        {var b=Make("bandit",5,0);Hand(b,"thoai");b.s.hand[0].upgraded=true;PlayAll(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=10,kind="area",name="t"});int hp=b.s.hp;b.Execute();Check(hp-b.s.hp==6,"Thoái Bộ+ đỡ 4 trước đòn diện rộng");}
        {
            System.Func<int,int> run=blk=>{var b=Make("bandit",7,0);b.run.learned.Add("trieu");b.s.enemies[0].block=blk;Hand(b,"dieu","tan","truc","ha");PlayAll(b);b.Execute();return b.lastEvents.Where(e=>e.kind=="move").Sum(e=>e.amount);};
            Check(run(0)>0&&run(100000)==0,"xuyên 30% không còn xuyên trọn giáp");
        }
        {
            System.Func<bool,int> run=learn=>{var b=Make("bandit",9,0);if(learn)b.run.learned.Add("vu");Hand(b,"hoanh","hoi","lientram","diem");PlayAll(b);int p=b.s.enemies[0].posture;b.Execute();return p-b.s.enemies[0].posture;};
            Check(run(true)-run(false)==9,"Mai Vũ Tán Hoa gây đủ Phá Thế 9");
        }
        {var b=Make("bandit",11,0);b.run.learned.Add("trieu");b.maxQi=0;Hand(b,"dieu","tan","kiemkhi","ha");PlayAll(b);Check(b.Moves().Any(m=>m.move.id=="trieu")&&b.QiShort,"cảnh báo thiếu Nội Lực khi ghép Triều Dương");}
        {var b=Make("bandit",11,0);b.run.learned.Add("trieu");Hand(b,"dieu","tan","truc","ha");PlayAll(b);Check(!b.QiShort,"đủ Nội Lực thì không cảnh báo");}
        {
            System.Func<int,int> run=cancel=>{var b=Make("bandit",13,0,26);Hand(b,"truc");PlayAll(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=5,kind="attack",name="t"});b.cancel[0]=cancel;return Dealt(b,0);};
            Check(run(0)>run(1)*1.8f,"Trống Trận chỉ ×2 khi đòn địch thật sự diễn ra");
        }
        {var r=NewJourney(3).run;r.gear.Clear();r.gear.Add(new Gear(ItemsV3.Id(23),0,0));r.gear.Add(new Gear(ItemsV3.Id(8),1,0));r.gear.Add(new Gear(ItemsV3.Id(2),0,1));Check(ItemsV3.Holders(d,r,8).Count==2,"Kính sao chép tính được Chuỗi Hạt Gỗ");}
        {
            System.Func<int[],int> run=items=>{var b=Make("bandit",15,0,items);Hand(b,"ha");PlayAll(b);return Dealt(b,0);};
            Check(run(new[]{63,39})*2<run(new[]{63}),"Trọng Kiếm Hoàn không cộng dồn với Thời Sa Lậu");
        }
        {var b=Make("bandit+bandit",17,0,45);Hand(b,"hoanh");PlayAll(b);int h0=b.s.enemies[0].hp,h1=b.s.enemies[1].hp;b.Execute();Check(h0-b.s.enemies[0].hp==h1-b.s.enemies[1].hp,"đòn diện rộng tăng bộ đếm 'đòn thứ n' một lần mỗi nhát");}
        {var b=Make("bandit",19,0);b.s.draw.Clear();b.s.discard.Clear();Hand(b,"tamnhan","truc");for(int i=0;i<10;i++)b.s.discard.Add(new Card("tamnhan"));b.Place(0);b.Execute();Check(b.eyeUsed&&!b.s.hand.Concat(b.s.draw).Any(c=>c.id=="tamnhan"),"trận thường: Tâm Nhãn rời bộ bài sau khi dùng");}
        Check(d.moves.All(m=>m.slots.Sum(sl=>sl.Split('|').Min(id=>BeatEngine.Stat(id,false).beats))<=5),"16/16 kiếm pháp vừa khung 5 nhịp");
        {var r=NewJourney(4).run;int ok=0;for(int i=0;i<30;i++){foreach(var c in r.deck)c.sealed1=false;r.rng=i*7919+1;ItemsV3.SealRandom(r);if(BeatEngine.Stat(r.deck.First(c=>c.sealed1).id,false).dmg>0)ok++;}Check(ok==30,"Ấn Kim chỉ rơi vào lá gây sát thương");}

        // ---- 03/11 fixes ---------------------------------------------------------------------
        // L3: against the final boss Tâm Nhãn stays in the deck — it is the only way to reveal the hidden blows
        {var b=Make("boss5",21,4);Check(BeatEngine.Tier(b.s.enemies[0],d,b.run)=="final","L3: trận thử là boss cuối");
         b.s.draw.Clear();b.s.discard.Clear();Hand(b,"tamnhan","truc");for(int i=0;i<10;i++)b.s.discard.Add(new Card("tamnhan"));b.Place(0);b.Execute();
         Check(b.eyeUsed&&b.s.hand.Concat(b.s.draw).Any(c=>c.id=="tamnhan"),"L3: đánh boss cuối, Tâm Nhãn vẫn ở lại để lộ đòn mỗi lượt");}
        // L4: a hidden blow never enters the preview — neither "nhận" nor "gây" (Trống Trận) may move
        {
            System.Func<bool,BeatEngine.Outcome> prev=withHit=>{var b=Make("boss5",23,4,26);Hand(b,"truc");PlayAll(b);if(withHit)b.hits.Add(new BeatHit{enemy=0,beat=1,damage=12,kind="attack",name="t"});Check(b.Hidden(0),"L4: đòn boss cuối đang ẩn");return b.Preview();};
            var with=prev(true);var without=prev(false);
            Check(with.taken==0&&with.dealt==without.dealt,"L4: bản xem trước không lộ đòn ẩn (nhận "+with.taken+", gây "+with.dealt+" = "+without.dealt+")");
            var bx=Make("boss5",23,4,26);Hand(bx,"truc");PlayAll(bx);bx.hits.Add(new BeatHit{enemy=0,beat=1,damage=12,kind="attack",name="t"});int hp=bx.s.hp;bx.Execute();
            Check(hp-bx.s.hp>0,"L4: khi ra đòn thật, đòn ẩn vẫn đánh trúng");
        }
        // L5: the starting deck holds Hoành Bộ, so the starting ultimate Ngũ Phong can be assembled
        {var r=NewJourney(25).run;Check(r.deck.Any(c=>c.id=="bo")&&r.ultimate=="ngu","L5: bộ bài khởi đầu có Hoành Bộ cho Ngũ Phong");
         var ngu=d.moves.First(m=>m.id=="ngu");Check(ngu.slots.All(sl=>sl.Split('|').Any(id=>r.deck.Any(c=>c.id==id))),"L5: bộ bài khởi đầu đủ lá ghép Ngũ Phong");}
        // L6: statuses — dodge avoids, a fully blocked damaging blow avoids, a 0-damage status blow can only be dodged
        {
            System.Func<string,string,int,int> st=(card,kind,dmg)=>{var b=Make("poison",27,0);if(card!="")Hand(b,card);else Hand(b);PlayAll(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=dmg,amount=2,kind=kind,name="t"});b.Execute();return kind=="poison"?b.s.poison:b.s.bleed;};
            Check(st("phi","poison",0)==0,"L6: né tránh được Pha độc (0 sát thương)");
            Check(st("gat","poison",0)>0,"L6: đỡ không tránh được Pha độc (0 sát thương)");
            Check(st("gat","bleed",5)==0,"L6: đỡ trọn đòn Xuất Huyết có sát thương thì không dính");
            Check(st("","bleed",5)>0,"L6: đứng yên thì dính Xuất Huyết");
        }
        // L7: the preview never rolls Xúc Xắc Gỗ Đào, so reordering cannot fish for a ×2
        {
            System.Func<int[],int> prev=items=>{var b=Make("bandit",29,0,items);Hand(b,"truc","diem","thuong");PlayAll(b);return b.Preview().dealt;};
            int plain=prev(new int[0]);bool same=true;for(int s=0;s<5;s++)if(prev(new[]{9})!=plain)same=false;
            Check(same,"L7: bản xem trước không tung xúc xắc");
        }
        // L10: huge numbers are capped instead of overflowing into negative damage (which healed the enemy)
        {var b=Make("bandit",31,0,53);b.run.v3knife=int.MaxValue;Hand(b,"truc");PlayAll(b);var o=b.Execute();Check(b.s.enemies[0].hp<=0&&o.dealt>0,"L10: sát thương vượt giới hạn số nguyên không tràn thành số âm");}
        // Thôn Thiên Hồ Lô: never eats the starting Kiếm Gỗ, takes the cheapest white/blue item first
        {var r=NewJourney(33).run;r.gear.Clear();
         r.gear.Add(new Gear(ItemsV3.Id(55),0,0));r.gear.Add(new Gear(ItemsV3.Id(12),2,0));r.gear.Add(new Gear(ItemsV3.Id(1),3,0));r.gear.Add(new Gear(ItemsV3.Id(3),4,0));
         ItemsV3.AfterWin(d,r,null);
         Check(r.gear.Any(g=>g.id==ItemsV3.Id(1))&&!r.gear.Any(g=>g.id==ItemsV3.Id(3))&&r.gear.Any(g=>g.id==ItemsV3.Id(12)),"Thôn Thiên Hồ Lô không nuốt Kiếm Gỗ khởi đầu, nuốt món rẻ nhất");}

        Debug.Log("5-beat checks passed: "+passed);
        System.Console.WriteLine("5-beat checks passed: "+passed);
    }
}
