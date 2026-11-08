using System;using System.Linq;using System.Collections.Generic;using HoaSon;
// English sweep: plays whole runs headless with Loc.En=true, translates every string the game would show
// (notices, combat log, beat events, placement errors, hints, rewards, events, wheels, item lines, card text)
// and prints whatever still looks Vietnamese. Use: ./run-locscan.sh [runs, default 40]
public static class LocScan{
 static readonly Dictionary<string,string> src=new Dictionary<string,string>();static readonly HashSet<string> all=new HashSet<string>();
 static void T(string s,string where){if(string.IsNullOrEmpty(s))return;foreach(var part in s.Split('\n')){var r=Loc.T(part);all.Add(r);if(Loc.Leftover(r)&&!src.ContainsKey(r))src[r]=where+" ⟦"+part+"⟧";}}
 static void PlanGreedy(BeatEngine b,Random rnd){
  var s=b.s;int bestScore=int.MinValue;List<BeatSlot> best=null;
  for(int t=0;t<25;t++){
   b.Clear();
   foreach(var c in s.hand.OrderBy(x=>rnd.Next()).ToList()){
    int hi=s.hand.IndexOf(c);var st=b.Stat(c);int at=-1;
    if(st.defend){var hb=b.hits.Where(h=>h.Harms&&b.Free(h.beat-st.beats+1,st.beats)).Select(h=>h.beat-st.beats+1).FirstOrDefault();if(hb>0)at=hb;}
    if(rnd.Next(4)==0)at=-1;
    var why=b.CanPlace(hi,at);T(why,"CanPlace");
    if(why=="")b.Place(hi,at);
    foreach(var n in b.NextSteps())T(n,"NextSteps");
   }
   var o=b.Preview();int sc=o.dealt*2-o.taken*3+o.kills*20+o.breaks*5;
   foreach(var e in o.events)T(e.text,"Preview."+e.kind);
   if(sc>bestScore){bestScore=sc;best=b.plan.Select(p=>new BeatSlot{kind=p.kind,card=p.card,start=p.start,beats=p.beats}).ToList();}
  }
  b.Clear();foreach(var p in best){int hi=s.hand.IndexOf(p.card);if(hi>=0)b.Place(hi,p.start);}
 }
 public static void Main(string[] a){
  UnityEngine.Resources.Root=a[0];var d=GameData.Load();Loc.En=true;
  int runs=a.Length>1?int.Parse(a[1]):40;
  // static content
  foreach(var c in d.cards){T(c.name,"card.name");T(c.description,"card.desc");T(c.text,"card.text");T(c.textUp,"card.textUp");T(c.keyword,"card.kw");T(c.group,"card.group");T(BeatEngine.Text(c.id,false),"BeatEngine.Text");T(BeatEngine.Text(c.id,true),"BeatEngine.Text+");}
  foreach(var m in d.moves){T(m.name,"move.name");T(m.description,"move.desc");T(BeatEngine.MoveEffect(m),"MoveEffect");}
  foreach(var it in d.items){T(it.name,"item.name");T(it.description,"item.desc");if(ItemsV3.Is(it.id))T(ItemsV3.Line(it),"ItemsV3.Line");}
  foreach(var t in ItemsV3.TierName)T(t,"TierName");
  foreach(var e in d.enemies){T(e.name,"enemy.name");if(e.intents!=null)foreach(var x in e.intents){T(x.name,"intent.name");T(x.kind,"intent.kind");}}
  foreach(var ch in d.chapters){T(ch.name,"chapter.name");T(ch.story,"chapter.story");}
  for(int i=0;i<Journey.EventCount;i++){var w=Journey.EventWheel(i);if(w!=null)foreach(var sg in w)T(sg.label,"Seg");}
  foreach(var st in new Tutorial().steps)T(st.title+"\n"+st.text,"Tutorial");
  // events, each choice, in every chapter they appear
  var j=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-loc"));
  for(int i=0;i<Journey.EventCount;i++)foreach(bool acc in new[]{true,false})for(int ch=0;ch<5;ch++)for(int s=0;s<3;s++){
   j.New(700+s+i*10+ch*1000);j.run.silver=200;j.run.chapter=ch;j.Map();j.screen="event";j.node="event";j.eventIndex=i;
   for(int k=0;k<4;k++){var g=new Gear(ItemsV3.Id(1+(i*7+k*13+s)%66));j.run.gear.Add(g);Inventory.AutoPlace(d,j.run,g);}
   try{j.Event(acc);T(j.notice,"Event"+i+(acc?"+":"-"));T(j.rewardTitle,"rewardTitle");T(j.fightNote,"fightNote");
     if(j.beat!=null)foreach(var l in j.battle.s.log)T(l,"log");}catch(Exception e){Console.WriteLine("EXC event "+i+" "+e.Message);}
  }
  // whole runs
  int wins=0,fights=0,maxCh=0,chs=0;
  for(int r=0;r<runs;r++){
   var rnd=new Random(r*31+5);
   j.New(5000+r);var run=j.run;
   // stack the backpack with random items so their combat hooks fire
   int extra=4+r%8;for(int k=0;k<extra;k++){var g=new Gear(ItemsV3.Id(1+rnd.Next(66)));run.gear.Add(g);j.OnGain(g);Inventory.AutoPlace(d,run,g);}
   run.maxHp+=60;run.hp=run.maxHp; // bot is weak; keep it alive to see later chapters
   T(j.notice,"New");
   for(int step=0;step<600&&run.active&&j.screen!="end";step++){
    string sc=j.screen;
    if(sc=="map"){
     int row=run.row;var lanes=Enumerable.Range(0,Journey.Lanes).Where(l=>j.CanEnter(row,l)).ToList();
     if(lanes.Count==0){Console.WriteLine("stuck map");break;}
     j.Enter(row,lanes[rnd.Next(lanes.Count)]);T(j.notice,"Enter."+j.node);T(j.rewardTitle,"rewardTitle");T(j.fightNote,"fightNote");
    }
    else if(sc=="combat"){
     var b=j.beat;if(b==null){Console.WriteLine("no beat engine");break;}
     int seen=0;fights++;
     for(int t=0;t<40&&j.screen=="combat";t++){
      foreach(var h in b.hits){T(h.name,"hit.name");T(h.kind,"hit.kind");}
      PlanGreedy(b,rnd);var o=b.Execute();
      foreach(var e in o.events)T(e.text,"event."+e.kind);
      var log=b.s.log;for(int k=0;k<log.Count;k++)T(log[k],"log");
      j.CheckCombat();T(j.notice,"CheckCombat");
      if(j.screen=="combat"&&t==39){b.s.hp=0;j.CheckCombat();}
     }
     if(j.screen!="end")wins++;
    }
    else if(sc=="reward"){
     T(j.rewardTitle,"rewardTitle");foreach(var id in j.rewards)T(id,"reward.id");
     j.Reward(j.rewards.Length>0&&rnd.Next(3)>0?j.rewards[rnd.Next(j.rewards.Length)]:"");T(j.notice,"Reward");
     if(j.screen!="reward"&&j.screen=="map"){}else if(j.screen!="reward"&&j.screen!="combat"&&j.screen!="end")j.Complete();
    }
    else if(sc=="event"){
     bool acc=rnd.Next(3)>0&&j.EventCan(j.eventIndex,true);j.Event(acc);T(j.notice,"Event"+j.eventIndex);
     if(j.screen=="event")j.Complete();
    }
    else if(sc=="shop"){
     foreach(var mv in j.ShopMoves())T(mv.name,"ShopMoves");
     if(run.silver>80&&j.Reroll())T(j.notice,"Reroll");
     j.Complete();
    }
    else if(sc=="rest"){j.Rest();T(j.notice,"Rest");if(j.screen=="rest")j.Complete();}
    else if(sc=="mentor"){var ms=j.ShopMoves();if(ms.Count>0){j.Gamble(ms[0].id,true,10,out float rl,out float chn);T(j.notice,"Gamble");}j.Complete();}
    else {j.Complete();}
    T(j.notice,"notice@"+sc);
   }
   T(j.outcome,"outcome");maxCh=Math.Max(maxCh,run.chapter);chs+=run.chapter;
  }
  Console.WriteLine("runs "+runs+" fights "+fights+" avg chapter "+(chs/(float)runs)+" max "+maxCh+" — untranslated: "+src.Count);
  if(a.Length>2)System.IO.File.WriteAllLines(a[2],all.OrderBy(x=>x).ToArray());
  foreach(var kv in src.OrderBy(k=>k.Value))Console.WriteLine(kv.Value+"\n   → "+kv.Key);
 }
}
