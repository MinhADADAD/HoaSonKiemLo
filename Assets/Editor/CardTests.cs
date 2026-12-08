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
        b.hits.Clear();return b;
    }
    static void Hand(BeatEngine b,params string[] ids){b.s.hand.Clear();foreach(var id in ids)b.s.hand.Add(new Card(id));}
    static void PlayAll(BeatEngine b){while(b.s.hand.Count>0)if(!b.Place(0))throw new System.Exception("cannot place "+b.s.hand[0].id+": "+b.CanPlace(0));}
    static int Dealt(BeatEngine b,int j){int hp=b.s.enemies[j].hp;b.Execute();return hp-b.s.enemies[j].hp;}
    // real starting HP of an enemy group in the 5-beat frame at a given chapter (0-based)
    static int MaxHp(string id,int chapter){var r=NewJourney(77).run;r.chapter=chapter;var c=CombatEngine.Start(d,r,new[]{id});var b=new BeatEngine(d,r,c);b.Begin();return b.s.enemies[0].maxHp;}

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
        // D1 (03/11): no hidden blows. The final boss shows every hit from turn 1 and the preview counts them;
        // Tâm Nhãn therefore has no reveal job left and leaves the deck after use, final boss included (replaces fix L3)
        {var b=Make("boss5",21,4);Check(BeatEngine.Tier(b.s.enemies[0],d,b.run)=="final","D1: trận thử là boss cuối");
         b.hits.Add(new BeatHit{enemy=0,beat=1,damage=12,kind="attack",name="t"});Check(b.Preview().taken>0,"D1: bản xem trước tính đủ đòn boss cuối");
         var b2=Make("boss5",21,4);b2.s.draw.Clear();b2.s.discard.Clear();Hand(b2,"tamnhan","truc");for(int i=0;i<10;i++)b2.s.discard.Add(new Card("tamnhan"));b2.Place(0);b2.Execute();
         Check(b2.eyeUsed&&!b2.s.hand.Concat(b2.s.draw).Any(c=>c.id=="tamnhan"),"D1: Tâm Nhãn rời bộ bài sau khi dùng, kể cả khi đánh boss cuối");}
        // D1: an enemy's evade move is a telegraphed intent on the timeline, never a secret roll
        {var b=Make("assassin",22,0);bool seen=false;
         for(int t=0;t<12&&!seen;t++){b.s.hp=b.run.maxHp;seen=b.hits.Any(h=>h.kind=="evade");b.Execute();}
         Check(seen,"D1: Né của địch hiện trên khung nhịp");}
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

        // ---- D2 (03/11): Kiếm Ý ------------------------------------------------------------------
        {
            // one enemy blow on beat 1 against the given card (or nothing); returns the engine after the frame
            System.Func<string,int,int,string,BeatEngine> blow=(card,dmg,startYi,kind)=>{var b=Make("bandit",41,0);b.s.yi=startYi;if(card!="")Hand(b,card);else Hand(b);PlayAll(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=dmg,kind=kind,name="t"});b.Execute();return b;};
            Check(blow("thoai",9,0,"attack").s.yi==1,"D2: né đòn 9 sát thương bằng Thoái Bộ → +1 Kiếm Ý");
            Check(blow("gat",13,0,"attack").s.yi==0,"D2: Gạt Kiếm đỡ một phần đòn 13 → không có Kiếm Ý");
            Check(blow("gat",5,0,"attack").s.yi==1,"D2: Gạt Kiếm đỡ trọn đòn 5 → +1 Kiếm Ý");
            Check(blow("gat",0,0,"poison").s.yi==0,"D2: đỡ đòn 0 sát thương → không có Kiếm Ý");
            Check(blow("truc",6,0,"attack").s.yi==1,"D2: trần đòn mà còn sống → +1 Kiếm Ý");
            {var b=Make("bandit",43,0);b.s.hp=5;Hand(b,"truc");PlayAll(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=30,kind="attack",name="t"});b.Execute();Check(b.s.hp<=0&&b.s.yi==0,"D2: trần đòn rồi gục → không có Kiếm Ý");}
            Check(blow("thoai",9,5,"attack").s.yi==5,"D2: đã đủ 5 Kiếm Ý thì không tăng thêm");
            Check(blow("",9,0,"attack").s.yi==0,"D2: đứng yên trúng đòn → không có Kiếm Ý");
            {var b=Make("bandit",45,0,51);Hand(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=9,kind="attack",name="t"});b.Execute();Check(b.s.yi==0,"D2: né tự động của Vô Ảnh Bộ không cho Kiếm Ý");}
            {var b=Make("bandit",47,0);Hand(b,"gat");PlayAll(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=5,kind="attack",name="t"});b.cancel[0]=1;b.Execute();Check(b.s.yi==0,"D2: đòn bị hủy không cho Kiếm Ý");}
            // spending
            System.Func<int,BeatEngine> thanh=yi=>{var b=Make("bandit",49,0);b.run.learned.Add("thanh");b.s.yi=yi;Hand(b,"tan","truc");PlayAll(b);b.Execute();return b;};
            var t0=thanh(0);var t3=thanh(3);
            float r0=t0.lastEvents.Where(e=>e.kind=="move").Sum(e=>e.amount),r3=t3.lastEvents.Where(e=>e.kind=="move").Sum(e=>e.amount);
            Check(r3/r0>1.4f&&r3/r0<1.55f&&t3.s.yi==0,"D2: 3 Kiếm Ý → Thanh Phong ×1,45 rồi về 0 ("+r0+" → "+r3+")");
            {var b=Make("bandit",51,0);b.run.learned.Add("bach");b.s.yi=3;Hand(b,"thoai","gat");PlayAll(b);b.Execute();Check(b.s.yi==3,"D2: kiếm pháp thủ (Bạch Vân) không tiêu Kiếm Ý");}
            {var b=Make("bandit",53,0,38);b.run.learned.Add("thanh");b.s.yi=3;Hand(b,"tan","truc");PlayAll(b);var o=b.Execute();Check(o.yiSpent==3,"D2: Ảnh Phân Thân lặp kiếm pháp không tiêu Kiếm Ý lần hai");}
            // the preview predicts the gain and never touches the real state
            {var b=Make("bandit",55,0);Hand(b,"thoai","gat");PlayAll(b);b.hits.Add(new BeatHit{enemy=0,beat=1,damage=9,kind="attack",name="t"});b.hits.Add(new BeatHit{enemy=0,beat=2,damage=5,kind="attack",name="t"});
             var p=b.Preview();Check(p.yiGain==2&&b.s.yi==0,"D2: bản xem trước báo +2 Kiếm Ý mà không đổi trạng thái thật");
             var o=b.Execute();Check(o.yiGain==p.yiGain&&b.s.yi==2,"D2: kết quả thật khớp dự báo");}
        }

        // ---- Bước 1 cân bằng máu (04/11) ---------------------------------------------------------
        for(int ch=0;ch<d.chapters.Length;ch++)
        {
            int boss=MaxHp(d.chapters[ch].boss,ch);
            foreach(var el in d.chapters[ch].elite.Split('|'))Check(MaxHp(el,ch)<boss,"chương "+(ch+1)+": tinh anh "+el+" ("+MaxHp(el,ch)+") ít máu hơn boss dạng 1 ("+boss+")");
        }
        foreach(var id in d.chapters[0].easy)Check(MaxHp(d.chapters[0].elite.Split('|')[0],0)>MaxHp(id,0),"chương 1: tinh anh nhiều máu hơn "+id+" đi lẻ");
        {
            System.Func<int,int> heal=ch=>{var b=Make(d.chapters[ch].boss,31,ch);var e=b.s.enemies[0];e.maxHp=1000;e.hp=1;Hand(b,"truc");PlayAll(b);b.Execute();return e.phase>=2?e.hp:-1;};
            Check(heal(2)==400,"boss chương 3 sang dạng 2 hồi 40% máu");
            Check(heal(3)==600,"boss chương 4 sang dạng 2 hồi 60% máu");
        }
        {
            bool was=Journey.BeatMode;
            Journey.BeatMode=false;int legacy=Journey.BossMaxHpGain;
            Journey.BeatMode=true;int beat=Journey.BossMaxHpGain;
            Journey.BeatMode=was;
            Check(beat==10&&legacy==5,"hạ thủ lĩnh: +10 Sinh lực tối đa ở 5 Nhịp, chế độ cũ giữ +5");
        }
        // ---- Cửa hàng gộp thẻ + đồ (15/11) ----------------------------------------------------------
        {
            bool was=Journey.BeatMode;Journey.BeatMode=true;
            int cards=0,withCard=0,runs=300;bool capOk=true,sizeOk=true,dupOk=true;
            for(int i=0;i<runs;i++)
            {
                var j=NewJourney(900+i);j.Stock();var goods=j.run.shopStock.Where(x=>x[0]=='c'||x[0]=='i').ToList();
                int nc=goods.Count(x=>x[0]=='c');cards+=nc;if(nc>0)withCard++;
                if(nc>Journey.ShopCardMax)capOk=false;
                if(goods.Count!=j.ShopGoodsSlots)sizeOk=false;
                if(goods.Distinct().Count()!=goods.Count)dupOk=false;
            }
            Check(capOk,"cửa hàng: tối đa "+Journey.ShopCardMax+" lá bài trên kệ");
            Check(sizeOk&&dupOk,"cửa hàng: kệ luôn đủ số ô và không trùng hàng");
            Check(cards>runs/4&&cards<runs*2,"cửa hàng: thẻ ra ít (trung bình "+(cards/(float)runs).ToString("0.00")+" lá mỗi kệ, không phải 5)");
            Check(withCard<runs&&withCard>runs/3,"cửa hàng: có kệ không thẻ, có kệ có thẻ ("+withCard+"/"+runs+")");
            var rr=NewJourney(77);rr.Stock();rr.run.silver=999;rr.run.shopSold.Add(rr.run.shopStock.First(x=>x[0]=='c'||x[0]=='i'));
            bool ok=rr.Reroll();
            Check(ok&&rr.run.shopStock.Count(x=>x[0]=='c'||x[0]=='i')==rr.ShopGoodsSlots&&!rr.run.shopSold.Any(x=>x[0]=='c'||x[0]=='i'),"đổi hàng: thay lại cả kệ (đồ lẫn thẻ) và xoá dấu đã bán");
            Journey.BeatMode=was;
        }
        // ---- Học Kiếm (07/11) ----------------------------------------------------------------------
        {
            var j=NewJourney(5);bool hadSave=System.IO.File.Exists(j.SavePath);
            bool was=Journey.BeatMode;Journey.BeatMode=false;
            j.StartTutorial();
            var b=j.beat;var t=j.tutorial;
            Check(j.screen=="combat"&&Journey.BeatMode&&b!=null,"Học Kiếm luôn chạy Khung 5 Nhịp kể cả khi tắt trong Cài đặt");
            Check(b.s.hand.Select(c=>c.id).SequenceEqual(Tutorial.Hand(1))&&b.hits.Count==1&&b.hits[0].beat==2&&b.hits[0].damage==7&&b.s.enemies[0].hp==Tutorial.FoeHp,"Học Kiếm lượt 1: tay bài và đòn địch đúng kịch bản");
            Check(!t.CanExecute(b),"Học Kiếm: chưa cho Xuất Chiêu khi chưa tới bước đó");
            System.Action<string,int> put=(id,at)=>{int i=b.s.hand.FindIndex(c=>c.id==id);if(i<0||!b.Place(i,at))throw new System.Exception("tutorial: cannot place "+id+" at "+at+": "+(i<0?"not in hand":b.CanPlace(i,at)));};
            System.Action advance=()=>{for(int g=0;g<40&&!t.CanExecute(b);g++){if(t.Current.manual)t.Next();else t.Update(b,b.Preview());}};
            string[][] plan={new[]{"gat:2","truc:1","hoanh:3","truc:5"},new[]{"tan:1","truc:2","thoai:4","diem:3","hoi:5"},new[]{"thoai:1","gat:4","truc:2","diem:3","hoi:5"},new[]{"kiemkhi:1","kiemkhi:2","truc:3","tan:4","gat:5"}};
            for(int turn=1;turn<=4&&j.screen=="combat";turn++)
            {
                Check(b.s.hand.Select(c=>c.id).SequenceEqual(Tutorial.Hand(turn)),"Học Kiếm lượt "+turn+": tay bài đúng kịch bản");
                foreach(var pl in plan[turn-1]){var sp=pl.Split(':');put(sp[0],int.Parse(sp[1]));}
                t.Update(b,b.Preview());
                advance();
                Check(t.CanExecute(b)&&t.Current.turn==turn&&t.Current.exec,"Học Kiếm lượt "+turn+": làm đúng thì tới bước Xuất Chiêu");
                if(turn==3)Check(b.Preview().yiGain==2,"Học Kiếm lượt 3: thủ hai đòn được +2 Kiếm Ý");
                b.Execute();t.Executed(turn);j.CheckCombat();
            }
            int extra=0;
            for(;extra<30&&j.screen=="combat";extra++)
            {
                for(int i=0;i<b.s.hand.Count;)if(b.Stat(b.s.hand[i]).dmg>0&&b.CanPlace(i)=="")b.Place(i);else i++;
                b.Execute();t.Executed(b.turn-1);j.CheckCombat();
            }
            Debug.Log("Học Kiếm: xong sau "+(4+extra)+" lượt");
            Check(j.screen=="tutorial_end"&&j.meta.tutorial==1&&!Journey.ForceBeat,"Học Kiếm: hạ đối thủ thì sang màn hoàn thành và ghi nhớ đã học (sau "+(4+extra)+" lượt)");
            Check(4+extra<=7,"Học Kiếm kết thúc trong 7 lượt khi làm theo hướng dẫn");
            Check(System.IO.File.Exists(j.SavePath)==hadSave,"Học Kiếm không ghi đè bản lưu hành trình");
            j.QuitTutorial();Journey.BeatMode=was;
            Check(j.tutorial==null&&j.run==null,"thoát Học Kiếm dọn sạch trận luyện tập");
        }
        // ---- Lá vàng (09/11): mọi lá nhóm Khí tốn đúng 1 Nội Lực, chiếm 1 Nhịp -------------------------------
        {
            bool ok=true;foreach(var c in d.cards.Where(c=>c.group=="Khí"))foreach(bool up in new[]{false,true}){var t=BeatEngine.Stat(c.id,up);if(t.cost!=1||t.beats!=1||!BeatEngine.GoldCard(c.id))ok=false;}
            Check(ok,"lá vàng: cả 5 lá nhóm Khí tốn 1 Nội Lực, 1 Nhịp (cả bản nâng cấp)");
            var dt=BeatEngine.Stat("dieu",false);Check(dt.qi-dt.cost==1,"lá vàng: Điều Tức tốn 1 cộng 2, lời 1 Nội Lực");
        }
        // ---- Bộ bài khởi đầu (07/12): đổi 1 Điều Tức thành Kiếm Khí, giữ 1 Điều Tức cho Ngũ Phong; gói Triều Dương giữ cả 2 -----------------
        {
            bool wasForce=Journey.ForceBeat;Journey.ForceBeat=true;
            var ids=NewJourney(1201).run.deck.Select(c=>c.id).ToList();
            Check(ids.Count==16&&ids.Count(x=>x=="dieu")==1&&ids.Count(x=>x=="kiemkhi")==1,"bộ khởi đầu 5 Nhịp: đủ 16 lá, 1 Điều Tức (cho Ngũ Phong), 1 Kiếm Khí");
            Check(ids.Count(x=>x=="hoi")==1&&ids.Count(x=>x=="ha")==1&&ids.Count(x=>x=="tu")==0,"bộ khởi đầu 5 Nhịp: 1 Hồi Kiếm, 1 Hạ Trảm, chưa có Tụ Khí");
            var jp=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-beattest"));jp.meta.bosses=1;jp.pack=2;jp.New(1202);
            var ip=jp.run.deck.Select(c=>c.id).ToList();
            Check(jp.run.pack=="Triều Dương Sơ Tức"&&ip.Count(x=>x=="dieu")==2&&ip.Contains("tu")&&jp.run.learned.Contains("trieu"),"gói Triều Dương Sơ Tức giữ 2 Điều Tức + Tụ Khí để ghép Triều Dương");
            Journey.ForceBeat=wasForce;
        }
        // ---- Ngôn ngữ (09/11) ------------------------------------------------------------------------
        {
            bool wasEn=Loc.En;
            var vn=new System.Text.RegularExpressions.Regex("[ăâđêôơưĂÂĐÊÔƠƯàáảãạằắẳẵặầấẩẫậèéẻẽẹềếểễệìíỉĩịòóỏõọồốổỗộờớởỡợùúủũụừứửữựỳýỷỹỵÀÁẢÃẠÈÉẺẼẸÌÍỈĨỊÒÓỎÕỌÙÚỦŨỤỲÝỶỸỴ]");
            System.Func<string,string> left=x=>{var t=Loc.T(x);return Loc.Leftover(t)?t:null;};
            Loc.En=false;
            Check(Loc.T("Không đủ Bạc.")=="Không đủ Bạc.","tiếng Việt: chữ giữ nguyên");
            Loc.En=true;
            Check(Loc.Count>1300,"tiếng Anh: nạp bảng dịch ("+Loc.Count+" mục)");
            Check(Loc.T("Không đủ Bạc.")=="Not enough Silver.","tiếng Anh: câu trọn vẹn");
            Check(Loc.T("Dự kiến: gây <color=#FFD35A>12</color> · nhận <color=#FF7A6A>7</color>")=="Forecast: deal <color=#FFD35A>12</color> · take <color=#FF7A6A>7</color>","tiếng Anh: câu ghép có số ở giữa");
            Check(Loc.T("KIẾM · XUYÊN GIÁP")=="SWORD · PIERCE","tiếng Anh: chữ in hoa ghép từ dữ liệu");
            var bad=Loc.Keys.Select(left).Where(x=>x!=null).ToList();
            Check(bad.Count==0,"tiếng Anh: mọi mục trong bảng dịch hết chữ Việt"+(bad.Count>0?" — còn: "+bad[0]:""));
            var shown=new System.Collections.Generic.List<string>();
            foreach(var c in d.cards){shown.Add(c.name);shown.Add(c.group);shown.Add(BeatEngine.Text(c.id,false));shown.Add(BeatEngine.Text(c.id,true));}
            foreach(var m in d.moves){shown.Add(m.name);shown.Add(BeatEngine.MoveEffect(m));}
            foreach(var e in d.enemies){shown.Add(e.name);foreach(var it in e.intents)shown.Add(it.name);}
            foreach(var ch in d.chapters){shown.Add(ch.name);shown.Add(ch.story);}
            foreach(var it in d.items){shown.Add(it.name);shown.Add(it.description);}
            var miss=shown.Where(x=>!string.IsNullOrEmpty(x)).Select(left).Where(x=>x!=null).Distinct().ToList();
            Check(miss.Count==0,"tiếng Anh: tên/mô tả thẻ, kiếm pháp, địch, chương, vật phẩm hiển thị hết chữ Việt"+(miss.Count>0?" — "+miss.Count+" chỗ, vd: "+miss[0]:""));
            Check(Loc.T("Dạ Vô Cực")=="Da Vo Cuc"&&Loc.T("Lạc Thanh Phong")=="Lac Thanh Phong","tiếng Anh: tên riêng bỏ dấu");
            var ej=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-loc-test"));var evBad=new System.Collections.Generic.List<string>();
            for(int i=0;i<Journey.EventCount;i++)foreach(bool acc in new[]{true,false}){ej.New(4400+i);ej.run.silver=200;ej.run.chapter=2;ej.Map();ej.screen="event";ej.node="event";ej.eventIndex=i;
                try{ej.Event(acc);}catch{}var t=left(ej.notice??"");if(t!=null)evBad.Add(t);var w=Journey.EventWheel(i);if(w!=null)foreach(var sg in w){var u=left(sg.label);if(u!=null)evBad.Add(u);}}
            Check(evBad.Count==0,"tiếng Anh: kết quả 19 kỳ ngộ và vòng quay hết chữ Việt"+(evBad.Count>0?" — vd: "+evBad[0]:""));
            Loc.En=wasEn;
        }
        Debug.Log("5-beat checks passed: "+passed);
        System.Console.WriteLine("5-beat checks passed: "+passed);
    }
}
