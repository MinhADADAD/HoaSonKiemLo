using System;using System.Linq;using System.Collections.Generic;using HoaSon;
// Headless bot for the 5-beat engine: greedy planner that covers enemy hit beats with defence cards
// and fills the rest with attacks; tries every start beat permutation lightly via Preview().
public static class BeatSim{
 static Run NewRun(GameData d,int seed,int ch){
  var j=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-beatsim"));j.New(seed);var r=j.run;r.chapter=ch;return r;}
 static void PlanGreedy(BeatEngine b){
  var s=b.s;
  // try up to 60 random orderings, keep best preview score
  int bestScore=int.MinValue;List<Tuple<int,int>> best=null;
  var rnd=new Random(b.turn*7919+s.hp);
  for(int t=0;t<60;t++){
   b.Clear();var picks=new List<Tuple<int,int>>();
   var order=Enumerable.Range(0,s.hand.Count).OrderBy(x=>rnd.Next()).Select(i=>s.hand[i]).ToList();
   foreach(var c in order){
    int hi=s.hand.IndexOf(c);var st=b.Stat(c);
    int at=-1;
    if(st.defend){var hb=b.hits.Where(h=>h.Harms&&b.Free(h.beat-st.beats+1,st.beats)).Select(h=>h.beat-st.beats+1).FirstOrDefault();if(hb>0)at=hb;}
    if(rnd.Next(4)==0)at=-1;
    if(b.CanPlace(hi,at)=="")b.Place(hi,at);
   }
   var o=b.Preview();int sc=o.dealt*2-o.taken*3+o.kills*20+o.breaks*5;
   if(sc>bestScore){bestScore=sc;best=b.plan.Select(p=>Tuple.Create(s.hand.Count,p.start)).ToList();
     bestPlan=b.plan.Select(p=>new BeatSlot{kind=p.kind,card=p.card,start=p.start,beats=p.beats}).ToList();}
  }
  b.Clear();
  foreach(var p in bestPlan){int hi=s.hand.IndexOf(p.card);if(hi>=0)b.Place(hi,p.start);}
 }
 static List<BeatSlot> bestPlan;
 public static void Main(string[] a){
  UnityEngine.Resources.Root=a[0];var d=GameData.Load();
  int n=int.Parse(a[1]);
  foreach(var grp in new[]{"bandit","guard+assassin","elite1","boss1","elite","boss2","boss3","boss4","boss5"}){
   int ch=grp.StartsWith("boss")?int.Parse(grp.Substring(4))-1:0;
   double turns=0,taken=0,win=0,brk=0,moves=0;
   for(int i=0;i<n;i++){
    var r=NewRun(d,1000+i,ch);r.maxHp+=Journey.BossMaxHpGain*ch;r.hp=r.maxHp;
    var rr=new Random(i);var pool=new[]{"ha","lientram","kiemkhi","pha","tru","ta","maidiem","thietban","gat","truc"};
    for(int k=0;k<3*ch;k++)r.deck.Add(new Card(pool[rr.Next(pool.Length)]){upgraded=rr.Next(2)==0});
    for(int k=0;k<2*ch&&k<r.deck.Count;k++)r.deck[rr.Next(r.deck.Count)].upgraded=true;
    var mv=new[]{"mai","nhan","lac","van","lien","trieu"};for(int k=0;k<ch&&k<mv.Length;k++)if(!r.learned.Contains(mv[k]))r.learned.Add(mv[k]);
    var c=CombatEngine.Start(d,r,grp.Split('+'));var b=new BeatEngine(d,r,c);b.Begin();
    int hp0=c.hp;
    while(c.hp>0&&c.enemies.Any(e=>e.hp>0)&&b.turn<40){PlanGreedy(b);
      moves+=b.Moves().Count;var o=b.Execute();brk+=o.breaks;}
    turns+=b.turn;taken+=hp0-Math.Max(0,c.hp);if(c.hp>0)win++;
   }
   Console.WriteLine($"{grp,-16} win {win/n:P0}  turns {turns/n:F1}  hpLost {taken/n:F1}  breaks {brk/n:F1}  moves {moves/n:F1}");
  }
 }
}
