using System;using System.Linq;using System.Collections.Generic;using HoaSon;
public static class ItemTest{
 public static void Main(string[] a){
  UnityEngine.Resources.Root=a[0];var d=GameData.Load();
  var j=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-it"));
  int fails=0;
  for(int n=0;n<=65;n++){
   double turns=0,dealt1=0;int N=6;
   for(int i=0;i<N;i++){
    j.New(500+i);var r=j.run;r.chapter=2;r.silver=180;
    if(n>0){var g=new Gear(ItemsV3.Id(n));r.gear.Add(g);if(!Inventory.AutoPlace(d,r,g)){Console.WriteLine("no place "+n);}}
    try{
     var c=CombatEngine.Start(d,r,new[]{"guard"});var b=new BeatEngine(d,r,c);b.Begin();
     while(c.hp>0&&c.enemies.Any(e=>e.hp>0)&&b.turn<30){
       // simple plan: place every placeable card in order
       for(int k=0;k<7;k++){int hi=Enumerable.Range(0,b.s.hand.Count).FirstOrDefault(x=>b.CanPlace(x)=="" ) ;if(b.s.hand.Count==0||b.CanPlace(hi)!="")break;b.Place(hi);}
       var pv=b.Preview();var o=b.Execute();if(b.turn==2)dealt1+=o.dealt;
     }
     turns+=b.turn;
    }catch(Exception e){fails++;Console.WriteLine("ITEM "+n+" EXC "+e.Message+"\n"+e.StackTrace.Split('\n')[0]);break;}
   }
   Console.WriteLine($"{n,2} {(n>0?ItemsV3.Get(n).name:"(không)"),-26} turns {turns/N:F1}  dmg lượt1 {dealt1/N:F0}");
  }
  Console.WriteLine("fails "+fails);
 }
}
