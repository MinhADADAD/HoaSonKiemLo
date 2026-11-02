using System.Diagnostics;
using System.IO;
using UnityEditor;
public static class QATools
{
    static string Exe{get{return Path.GetFullPath("../HoaSon-StS-Windows/HoaSonKiemLo.exe");}}
    [MenuItem("Hoa Son/Run QA capture (1920x1080)")] static void Qa1080(){Run("-qaCapture -screen-width 1920 -screen-height 1080 -screen-fullscreen 0");}
    [MenuItem("Hoa Son/Run QA capture (1280x800)")] static void Qa800(){Run("-qaCapture -screen-width 1280 -screen-height 800 -screen-fullscreen 0");}
    [MenuItem("Hoa Son/Play built game")] static void Play(){Run("-screen-fullscreen 0 -screen-width 1600 -screen-height 900");}
    [MenuItem("Hoa Son/Close built game")] static void Close(){foreach(var p in Process.GetProcessesByName("HoaSonKiemLo")){try{p.Kill();}catch{}}}
    static void Run(string args)
    {
        if(!File.Exists(Exe)){UnityEngine.Debug.LogError("Build first: "+Exe);return;}
        Process.Start(new ProcessStartInfo(Exe,args){WorkingDirectory=Path.GetDirectoryName(Exe),UseShellExecute=false});
    }
}
