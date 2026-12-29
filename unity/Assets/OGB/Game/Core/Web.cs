using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace OGB
{
    /// <summary>The page's side of the game (Web/OGB.jslib). Everywhere else these do the nearest sensible thing.</summary>
    public static class Web
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool On => true;
        [DllImport("__Internal")] static extern void OgbStart(); [DllImport("__Internal")] static extern int OgbErrors(); [DllImport("__Internal")] static extern int OgbHorn(); [DllImport("__Internal")] static extern string OgbQuery(string name);
        [DllImport("__Internal")] static extern int OgbPut(string k, string v); [DllImport("__Internal")] static extern string OgbGet(string k); [DllImport("__Internal")] static extern void OgbDrop(string k); [DllImport("__Internal")] static extern void OgbFlush();
        [DllImport("__Internal")] static extern int OgbCalm(); [DllImport("__Internal")] static extern int OgbCoarse(); [DllImport("__Internal")] static extern void OgbCopy(string s); [DllImport("__Internal")] static extern void OgbPaste(); [DllImport("__Internal")] static extern void OgbDownload(string name, string s); [DllImport("__Internal")] static extern void OgbPick();
        public static void Start() => OgbStart(); public static int Errors => OgbErrors(); public static string Query(string n) => OgbQuery(n); public static bool Put(string k, string v) => OgbPut(k, v) != 0; public static string Get(string k) => OgbGet(k); public static void Drop(string k) => OgbDrop(k); public static void Flush() => OgbFlush();
        public static bool ReducedMotion => OgbCalm() != 0; public static bool Phone => OgbCoarse() != 0; public static bool Horn => OgbHorn() != 0;
        public static void Copy(string s) => OgbCopy(s); public static void Paste() => OgbPaste(); public static void Download(string name, string s) => OgbDownload(name, s); public static void PickFile() => OgbPick();
#else
        public static bool On => false;
        public static void Start() { } public static int Errors => 0; public static string Query(string n) => ""; public static bool Put(string k, string v) => false; public static string Get(string k) => ""; public static void Drop(string k) { } public static void Flush() { }
        public static bool ReducedMotion => false; public static bool Phone => Application.isMobilePlatform; /// <summary>The sound card is running: browsers keep it off until the first touch.</summary>
        public static bool Horn => true;
        public static void Copy(string s) => GUIUtility.systemCopyBuffer = s;
        public static void Paste() => Main.I?.JsImport(GUIUtility.systemCopyBuffer);
        public static void Download(string name, string s) { try { var f = System.IO.Path.Combine(Application.persistentDataPath, name); System.IO.File.WriteAllText(f, s); GUIUtility.systemCopyBuffer = s; } catch (Exception e) { Debug.LogWarning(e.Message); } }
        public static void PickFile() => Paste();
#endif
    }
}
