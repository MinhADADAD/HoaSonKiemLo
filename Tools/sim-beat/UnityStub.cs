using System;using System.Collections;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Reflection;using System.Text;
namespace UnityEngine{
public static class Mathf{public static int RoundToInt(float f){return (int)Math.Round(f);}public static int CeilToInt(float f){return (int)Math.Ceiling(f);}public static int FloorToInt(float f){return (int)Math.Floor(f);}
 public static float Pow(float a,float b){return (float)Math.Pow(a,b);}public static int Clamp(int v,int a,int b){return v<a?a:v>b?b:v;}public static float Clamp(float v,float a,float b){return v<a?a:v>b?b:v;}public static float Min(float a,float b){return Math.Min(a,b);}public static float Max(float a,float b){return Math.Max(a,b);}public static int Min(int a,int b){return Math.Min(a,b);}public static int Max(int a,int b){return Math.Max(a,b);}public static float Clamp01(float v){return Math.Max(0,Math.Min(1,v));}}
public struct Vector2Int{public int x,y;public Vector2Int(int a,int b){x=a;y=b;}}
public static class Debug{public static void Log(object o){}public static void LogException(Exception e){Console.WriteLine(e);}}
public static class Application{public static string persistentDataPath=Path.GetTempPath()+"hs-sim";public static string streamingAssetsPath="";}
public class TextAsset{public string text;}
public static class PlayerPrefs{static Dictionary<string,int> d=new Dictionary<string,int>();public static int GetInt(string k,int v=0){int r;return d.TryGetValue(k,out r)?r:v;}public static void SetInt(string k,int v){d[k]=v;}}
public static class Resources{public static string Root="";public static T Load<T>(string n) where T:class{var p=Path.Combine(Root,n+".json");if(!File.Exists(p))p=Path.Combine(Root,n+".txt");if(!File.Exists(p))return null;return new TextAsset{text=File.ReadAllText(p)} as T;}}
public static class JsonUtility{
 public static T FromJson<T>(string s){int i=0;var v=Parse(s,ref i);return (T)Bind(typeof(T),v);}
 public static string ToJson(object o){var sb=new StringBuilder();Write(o,sb);return sb.ToString();}
 static void Ws(string s,ref int i){while(i<s.Length&&char.IsWhiteSpace(s[i]))i++;}
 static object Parse(string s,ref int i){Ws(s,ref i);char c=s[i];
  if(c=='{'){i++;var d=new Dictionary<string,object>();Ws(s,ref i);if(s[i]=='}'){i++;return d;}while(true){Ws(s,ref i);var k=(string)Parse(s,ref i);Ws(s,ref i);i++;d[k]=Parse(s,ref i);Ws(s,ref i);if(s[i]==','){i++;continue;}i++;return d;}}
  if(c=='['){i++;var l=new List<object>();Ws(s,ref i);if(s[i]==']'){i++;return l;}while(true){l.Add(Parse(s,ref i));Ws(s,ref i);if(s[i]==','){i++;continue;}i++;return l;}}
  if(c=='"'){i++;var sb=new StringBuilder();while(s[i]!='"'){if(s[i]=='\\'){i++;char e=s[i];if(e=='u'){sb.Append((char)Convert.ToInt32(s.Substring(i+1,4),16));i+=4;}else sb.Append(e=='n'?'\n':e=='t'?'\t':e);}else sb.Append(s[i]);i++;}i++;return sb.ToString();}
  int st=i;while(i<s.Length&&",}] \n\r\t".IndexOf(s[i])<0)i++;var t=s.Substring(st,i-st);if(t=="true")return true;if(t=="false")return false;if(t=="null")return null;return double.Parse(t,CultureInfo.InvariantCulture);}
 static object Bind(Type t,object v){
  if(v==null)return null;
  if(t==typeof(string))return v as string;if(t==typeof(int))return Convert.ToInt32(v);if(t==typeof(float))return Convert.ToSingle(v);if(t==typeof(bool))return (bool)v;if(t==typeof(double))return Convert.ToDouble(v);
  if(t.IsArray){var l=(List<object>)v;var a=Array.CreateInstance(t.GetElementType(),l.Count);for(int k=0;k<l.Count;k++)a.SetValue(Bind(t.GetElementType(),l[k]),k);return a;}
  if(t.IsGenericType&&t.GetGenericTypeDefinition()==typeof(List<>)){var l=(List<object>)v;var r=(IList)Activator.CreateInstance(t);foreach(var x in l)r.Add(Bind(t.GetGenericArguments()[0],x));return r;}
  var d=(Dictionary<string,object>)v;object o;if(t.GetConstructor(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,Type.EmptyTypes,null)!=null)o=Activator.CreateInstance(t,true);else o=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
  foreach(var f in t.GetFields(BindingFlags.Public|BindingFlags.Instance)){if(f.IsNotSerialized)continue;object x;if(d.TryGetValue(f.Name,out x))f.SetValue(o,Bind(f.FieldType,x));}
  return o;}
 static void Write(object o,StringBuilder sb){
  if(o==null){sb.Append("null");return;}var t=o.GetType();
  if(o is string){sb.Append('"').Append(((string)o).Replace("\\","\\\\").Replace("\"","\\\"")).Append('"');return;}
  if(o is bool){sb.Append((bool)o?"true":"false");return;}
  if(o is int||o is float||o is double){sb.Append(Convert.ToString(o,CultureInfo.InvariantCulture));return;}
  if(o is IList){sb.Append('[');bool first=true;foreach(var x in (IList)o){if(!first)sb.Append(',');first=false;Write(x,sb);}sb.Append(']');return;}
  sb.Append('{');bool f1=true;foreach(var f in t.GetFields(BindingFlags.Public|BindingFlags.Instance)){if(f.IsNotSerialized)continue;if(!f1)sb.Append(',');f1=false;sb.Append('"').Append(f.Name).Append("\":");Write(f.GetValue(o),sb);}sb.Append('}');}
}}
