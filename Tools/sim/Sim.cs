using System;using System.Collections.Generic;using System.Linq;using HoaSon;
public static class Sim{
 static Random rnd;
 static List<int> Find(CombatEngine b,MoveDef m){var used=new HashSet<int>();var found=new List<int>();
  foreach(var slot in m.slots){int i=-1;for(int j=0;j<b.s.hand.Count;j++)if(!used.Contains(j)&&slot.Split('|').Contains(b.s.hand[j].id)){i=j;break;}if(i<0)return null;used.Add(i);found.Add(i);}return found;}
 static void Choose(CombatEngine b,List<int> ids){var cards=ids.Select(i=>b.s.hand[i]).ToList();foreach(int i in ids.OrderByDescending(x=>x))b.s.hand.RemoveAt(i);b.s.chain.AddRange(cards);}
 static int EnemyHp(Combat c){return c.enemies.Sum(e=>Math.Max(0,e.hp));}
 static void Bot(CombatEngine b,bool greedy){
  var s=b.s;
  if(!greedy){
   if(s.bleed>=3&&b.run.potions[0]>0){b.Potion(0);return;}
   if(s.poison>=3&&b.run.potions[3]>0){b.Potion(3);return;}
   if(s.reverse>=2&&b.run.potions[2]>0){b.Potion(2);return;}
   if(s.heart==1&&s.buff==""&&!b.Available().Any(m=>m.ultimate&&Find(b,m)!=null))b.Empower("Minh Kiếm");
  }
  var options=new List<List<int>>();for(int i=0;i<s.hand.Count;i++)options.Add(new List<int>{i});
  if(!greedy)foreach(var m in b.Available()){var q=Find(b,m);if(q!=null)options.Add(q);}
  double best=-1e9;List<int> chosen=null;int bt=0;
  for(int t=0;t<s.enemies.Count;t++){if(s.enemies[t].hp<=0)continue;
   foreach(var o in options){var c=b.Clone();Choose(c,o);if(c.Error(t)!="")continue;c.Execute(t);
    double score=(EnemyHp(s)-EnemyHp(c.s))*1.15+(c.s.enemies.Count(e=>e.hp<=0)-s.enemies.Count(e=>e.hp<=0))*25;
    if(!greedy)score+=(c.s.advance-s.advance)*.8+(c.s.parry>s.parry?2.5:0)+(c.s.pendingQi-s.pendingQi)*1.0+(c.s.hold>s.hold?2:0)+(c.s.dodgeAll>s.dodgeAll?5:0)
      +Enumerable.Range(0,s.enemies.Count).Sum(k=>c.s.enemies[k].intentIndex==s.enemies[k].intentIndex?(CombatEngine.IntentDamage(s.enemies[k])-CombatEngine.IntentDamage(c.s.enemies[k]))*1.2+(c.s.enemies[k].redirect>0?CombatEngine.IntentDamage(s.enemies[k])*0.8:0)+(c.s.enemies[k].flank>0?2:0):0);
    if(!greedy)score+=(c.s.hp-s.hp)*2.5+(c.s.block-s.block)*.6+(c.s.qi-s.qi)*1.2+(c.s.yi-s.yi)*.5+(c.s.heart-s.heart)*3+(c.s.dodge-s.dodge)*3-(o.Count-1)*.5;
    else score+=(c.s.hp-s.hp)*1.0+(c.s.block-s.block)*.3;
    if(c.s.hp<=0)score-=999;if(c.s.enemies.All(e=>e.hp<=0))score+=200;
    if(score>best){best=score;chosen=o;bt=t;}}}
  if(chosen==null){b.Wait();return;}
  Choose(b,chosen);b.Execute(bt);}
 static void Place(Journey j){foreach(var g in j.run.gear.Where(g=>g.x<0).ToList())Inventory.AutoPlace(j.data,j.run,g);}
 public class Result{public bool win;public int chapter,floor,hpAtBoss;public List<int> bossHp=new List<int>();public string death="";public int items,deck,elites,learned;}
 public static Result Play(GameData d,int seed,string diff,bool greedy,int asc){
  rnd=new Random(seed);var j=new Journey(d,System.IO.Path.GetTempPath()+"hs-sim");j.difficulty=diff;j.meta.ascension=10;j.ascension=asc;j.New(seed*7919+13);
  var res=new Result();int guard=0;
  while(j.screen!="end"&&guard++<4000){
   var r=j.run;
   switch(j.screen){
    case "map":{
     double hpr=r.hp/(double)r.maxHp;var opts=Enumerable.Range(0,Journey.Lanes).Where(l=>j.CanEnter(r.row,l)).ToList();
     int bl=opts[0];double bs=-1e9;
     foreach(var l in opts){string k=j.Node(r.row,l);double sc;
      if(greedy)sc=rnd.NextDouble();
      else if(hpr<.45)sc=k=="rest"?10:k=="treasure"?8:k=="event"?5:k=="shop"?4:k=="mentor"?3:k=="combat"?2:k=="elite"?-5:0;
      else sc=k=="treasure"?9:k=="elite"?(hpr>.7?6:1):k=="combat"?5:k=="event"?4:k=="shop"?(r.silver>=70?6:2):k=="mentor"?(r.pages>=1?7:0):k=="rest"?2:0;
      sc+=rnd.NextDouble()*.5;if(sc>bs){bs=sc;bl=l;}}
     if(j.Node(r.row,bl)=="boss")res.bossHp.Add(r.hp*100/r.maxHp);
     j.Enter(r.row,bl);break;}
    case "combat":{for(int k=0;k<200&&j.screen=="combat";k++){if(j.battle.s.hp<=0||j.battle.s.enemies.All(e=>e.hp<=0)){j.CheckCombat();continue;}Bot(j.battle,greedy);}
     if(j.screen=="combat"){j.battle.s.hp=0;j.CheckCombat();}
     if(j.screen=="end"){res.death=j.node;}
     break;}
    case "reward":{var g=j.rewards;string pick="";
     if(greedy)pick=g[rnd.Next(g.Length)];
     else{var items=g.Where(x=>x.StartsWith("item:")).ToList();
      if(items.Count>0){pick=items.OrderBy(x=>{var it=d.Item(x.Substring(5));return it.rarity=="legendary"?0:it.rarity=="rare"?1:2;}).First();}
      else{var useful=g.Where(x=>x.StartsWith("card:")&&r.learned.Any(m=>d.Move(m).slots.Any(sl=>sl.Split('|').Contains(x.Substring(5))))).ToList();
       if(useful.Count>0&&r.deck.Count<26)pick=useful[rnd.Next(useful.Count)];}}
     j.Reward(pick);Place(j);break;}
    case "shop":{
     foreach(var e in r.shopStock.Where(x=>x[0]=='i').ToList()){var id=e.Substring(1);int p=j.ItemPrice(id);if(r.silver>=p+10||greedy&&r.silver>=p){j.Buy(e,p,()=>{var gg=new Gear(id);r.gear.Add(gg);Inventory.AutoPlace(d,r,gg);});}}
     if(Inventory.PotionCount(r)<2&&r.silver>=j.PotionPackPrice)j.Buy("med",j.PotionPackPrice,()=>{Inventory.AddPotion(d,r,0);Inventory.AddPotion(d,r,3);});
     if(r.expansion<3&&r.silver>=j.ExpandPrice){j.Pay(j.ExpandPrice);r.expansion++;Place(j);}
     j.Complete();break;}
    case "rest":{
     var curse=r.gear.FirstOrDefault(g=>d.Item(g.id).Cursed&&g.x>=0);
     if(r.hp<r.maxHp*.7||greedy)j.Rest();
     else{var c=r.deck.FirstOrDefault(x=>!x.upgraded&&d.Card(x.id).damage>0)??r.deck.FirstOrDefault(x=>!x.upgraded);if(c!=null)c.upgraded=true;j.Complete();}
     break;}
    case "mentor":{
     if(!greedy){var cand=d.moves.Where(m=>!m.ultimate&&!r.learned.Contains(m.id)).OrderByDescending(m=>m.slots.Count(sl=>sl.Split('|').Any(x=>r.deck.Any(c=>c.id==x)))).ToList();
      while(r.pages>=1&&cand.Count>0){j.Learn(cand[0].id);cand.RemoveAt(0);}}
     j.Complete();break;}
    case "event":{int i=j.eventIndex;double hpr=r.hp/(double)r.maxHp;bool acc;
     if(greedy)acc=rnd.Next(2)==0;
     else acc=i==3?hpr>.5:i==4?hpr>.7:i==10?hpr>.6:i==5?hpr>.4:true;
     if(!j.EventCan(i,acc))acc=false;
     j.Event(acc);Place(j);break;}
    case "inventory":j.screen="map";break;
    default:j.screen="map";break;
   }
   res.chapter=j.run.chapter;res.floor=j.run.row;
  }
  res.win=j.outcome=="KIẾM LỘ VIÊN THÀNH";res.items=j.run.gear.Count(g=>g.x>=0);res.deck=j.run.deck.Count;res.elites=j.run.elites;res.learned=j.run.learned.Count;return res;}
 public static void Main(string[] a){
  UnityEngine.Resources.Root=a[0];var d=GameData.Load();int n=int.Parse(a[1]);string diff=a.Length>2?a[2]:"normal";int asc=a.Length>3?int.Parse(a[3]):0;if(a.Length>4)foreach(var x in a[4].Split(','))CombatEngine.Disabled.Add(x);bool onlyT=a.Length>4;
  foreach(bool greedy in onlyT?new[]{false}:new[]{false,true}){
   int wins=0;var bh=new List<int>[5];for(int q=0;q<5;q++)bh[q]=new List<int>();double it=0,dk=0,el=0,ln=0;var ch=new int[6];var hpb=new List<int>();var deaths=new Dictionary<string,int>();
   for(int s=1;s<=n;s++){var r=Play(d,s,diff,greedy,asc);if(r.win)wins++;for(int q=0;q<r.bossHp.Count;q++)bh[q].Add(r.bossHp[q]);it+=r.items;dk+=r.deck;el+=r.elites;ln+=r.learned;ch[r.win?5:r.chapter]++;if(!r.win){var k="ch"+(r.chapter+1)+":"+r.death;deaths[k]=deaths.ContainsKey(k)?deaths[k]+1:1;}}
   Console.WriteLine((greedy?"greedy  ":"tactical")+" "+diff+" A"+asc+": win "+(100.0*wins/n).ToString("F1")+"%  reached ch1-5/win: "+string.Join(" ",ch)+"  deaths: "+string.Join(", ",deaths.OrderByDescending(x=>x.Value).Take(6).Select(x=>x.Key+"="+x.Value)));
   Console.WriteLine("   hp%@boss "+string.Join(" ",bh.Select(q=>q.Count==0?"-":q.Average().ToString("F0")))+"  items "+(it/n).ToString("F1")+" deck "+(dk/n).ToString("F1")+" elites "+(el/n).ToString("F1")+" moves "+(ln/n).ToString("F1"));
  }}
}
