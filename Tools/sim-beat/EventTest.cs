using System;using System.Linq;using HoaSon;
public static class EventTest{public static void Main(string[] a){
 UnityEngine.Resources.Root=a[0];var d=GameData.Load();var j=new Journey(d,System.IO.Path.Combine(System.IO.Path.GetTempPath(),"hoason-ev"));
 for(int i=0;i<Journey.EventCount;i++)foreach(bool acc in new[]{true,false})for(int s=0;s<4;s++){
  j.New(900+s+i*10);j.run.silver=100;j.run.chapter=2;j.Map();j.screen="event";j.node="event";j.eventIndex=i;
  try{j.Event(acc);Console.WriteLine(i+" "+acc+" -> "+j.screen+" | "+j.notice);}catch(Exception e){Console.WriteLine("EXC "+i+" "+acc+" "+e.Message+" "+e.StackTrace.Split('\n')[0]);}
 }
}}
