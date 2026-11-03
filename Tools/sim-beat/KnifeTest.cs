using System;using System.Linq;using HoaSon;
public static class KnifeTest{public static void Main(string[] a){
 UnityEngine.Resources.Root=a[0];var d=GameData.Load();var j=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-kt"));j.New(77);var r=j.run;
 r.gear.Clear();
 var k=new Gear(ItemsV3.Id(33),0,0);r.gear.Add(k);var f=new Gear(ItemsV3.Id(2),1,1);r.gear.Add(f);
 Console.WriteLine("before "+string.Join(",",r.gear.Select(g=>g.id+"@"+g.x+","+g.y)));
 Console.WriteLine("note: "+ItemsV3.BeforeFight(d,r));
 Console.WriteLine("after "+string.Join(",",r.gear.Select(g=>g.id+"@"+g.x+","+g.y))+" knife="+r.v3knife);
}}
