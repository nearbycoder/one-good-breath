using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Players from the command line. tools/dev.sh, web.sh, android.sh, mac.sh, windows.sh and linux.sh call these, each in a private copy of the project.
/// OGB_OUT = where to put them, OGB_ROOT = the repository (for the icon), OGB_VERSION = 1.0.0, OGB_KEYSTORE and OGB_KEYPASS = the Android key.</summary>
public static class BuildGame
{
    const string Scene = "Assets/OGB/Main.unity", Name = "OneGoodBreath", App = "One Good Breath";
    static string Env(string k) => Environment.GetEnvironmentVariable(k);
    static string Out => Env("OGB_OUT") ?? Path.GetFullPath(Application.dataPath + "/../../build");
    static bool Has(string f) => Array.IndexOf(Environment.GetCommandLineArgs(), f) >= 0;

    static bool dry;
    /// <summary>Goes through the settings of every platform without building, so that a surprise costs seconds and not a place in the queue.</summary>
    public static void Rehearse()
    {
        dry = true; int bad = 0; foreach (var (n, a) in new (string, Action)[] { ("linux", Linux), ("windows", Windows), ("mac", Mac), ("android", Android), ("web", Web) }) try { a(); Debug.Log("BUILD rehearsed " + n); } catch (Exception e) { bad++; Debug.Log("BUILD rehearsal of " + n + " failed: " + e.GetType().Name + " " + e.Message); }
        dry = false; if (bad > 0) EditorApplication.Exit(5);
    }
    static bool Go(BuildTarget t, string path, BuildOptions o = BuildOptions.CompressWithLz4HC)
    {
        if (dry) return false;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = Out + "/" + path, options = o }); var s = r.summary;
        Debug.Log($"BUILD {t} {s.result} {s.totalSize / 1048576} MB {s.totalTime.TotalSeconds:0} s errors {s.totalErrors} -> {path}"); if (s.result == BuildResult.Succeeded) return true;
        foreach (var step in r.steps) foreach (var m in step.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("BUILD error in " + step.name + ": " + m.content.Split('\n')[0]); EditorApplication.Exit(3); return false;
    }

    /// <summary>Makes the project buildable: the graphics owner's Setup.Run writes scene and pipeline assets when they are missing, then version, icon and the settings every platform shares.</summary>
    static void Ready()
    {
        if (!File.Exists(Scene) || Env("OGB_SETUP") == "1")
        {
            var t = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("OGB", StringComparison.Ordinal)).SelectMany(a => a.GetTypes()).FirstOrDefault(x => x.Name == "Setup"); var run = t?.GetMethod("Run", Type.EmptyTypes);
            if (run != null) try { run.Invoke(null, null); Debug.Log("BUILD setup ran"); } catch (Exception e) { Debug.LogError("BUILD setup failed: " + (e.InnerException ?? e)); }
        }
        if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, Scene); Debug.Log("BUILD no scene: made an empty one"); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        string v = Env("OGB_VERSION"); /*a build that waited in the queue takes the version of the sources it finds*/ if (string.IsNullOrEmpty(v) || new Version(PlayerSettings.bundleVersion) > new Version(v)) v = PlayerSettings.bundleVersion; if (!string.IsNullOrEmpty(v)) { var n = v.Split('.').Select(int.Parse).ToArray(); PlayerSettings.bundleVersion = v; PlayerSettings.Android.bundleVersionCode = n[0] * 10000 + n[1] * 100 + n[2] + 1; }
        PlayerSettings.productName = App; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = Color.black; PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true; PlayerSettings.usePlayerLog = true; try { Icons(); } catch (Exception e) { Debug.LogWarning("BUILD icons: " + e.Message); } AssetDatabase.SaveAssets();
    }

    /// <summary>press/icon.png (1024, full square), and if there press/icon-fg.png (Android's front layer on transparent, the middle two thirds are always visible).</summary>
    static void Icons()
    {
        string press = Env("OGB_ROOT") is { } root ? root + "/press/" : null; if (press == null) return; Directory.CreateDirectory("Assets/OGB/Icon");
        Texture2D Pic(string n)
        {
            string from = press + n, to = "Assets/OGB/Icon/" + n; if (!File.Exists(from)) return null; if (!File.Exists(to) || !File.ReadAllBytes(from).AsSpan().SequenceEqual(File.ReadAllBytes(to))) { File.Copy(from, to, true); AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceSynchronousImport); }
            var i = (TextureImporter)AssetImporter.GetAtPath(to); if (i.mipmapEnabled || i.textureCompression != TextureImporterCompression.Uncompressed) { i.mipmapEnabled = false; i.alphaIsTransparency = true; i.npotScale = TextureImporterNPOTScale.None; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        }
        var icon = Pic("icon.png"); if (!icon) { Debug.Log("BUILD no press/icon.png: Unity's own icon stays"); return; } PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        var fg = Pic("icon-fg.png"); var bg = Pic("icon-bg.png"); if (!bg) bg = icon; var mono = Pic("icon-mono.png"); if (!mono) mono = fg;
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android)) { var l = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind); bool two = kind.ToString().StartsWith("Adaptive", StringComparison.Ordinal); if (two && !fg) continue; foreach (var p in l) if (two) { if (p.minLayerCount >= 3 || p.maxLayerCount >= 3) p.SetTextures(bg, fg, mono); else p.SetTextures(bg, fg); } else p.SetTextures(icon); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, l); }
    }

    static void Desk(BuildTarget t, string path, BuildOptions o = BuildOptions.CompressWithLz4HC) { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.CoreCLR); Ready(); Go(t, path, o); }
    /// <summary>The one the tests drive: unpacked, so it is made in seconds.</summary>
    public static void Dev() { Api(BuildTarget.StandaloneLinux64, UnityEngine.Rendering.GraphicsDeviceType.Vulkan); Desk(BuildTarget.StandaloneLinux64, "dev/ogb.x86_64", BuildOptions.None); }
    static void Api(BuildTarget t, params UnityEngine.Rendering.GraphicsDeviceType[] a) { PlayerSettings.SetUseDefaultGraphicsAPIs(t, false); PlayerSettings.SetGraphicsAPIs(t, a); }
    public static void Linux() => Desk(BuildTarget.StandaloneLinux64, "linux/" + Name + ".x86_64");
    public static void Windows() => Desk(BuildTarget.StandaloneWindows64, "windows/" + Name + ".exe");
    public static void Mac() => Desk(BuildTarget.StandaloneOSX, "mac/" + App + ".app");

    /// <summary>One installable file. The key comes from outside (tools/android.sh): updates install over each other only while they are all signed with the same one.</summary>
    public static void Android()
    {
        bool quick = Has("-quick"); var t = NamedBuildTarget.Android; string key = Env("OGB_KEYSTORE"), pass = Env("OGB_KEYPASS"); bool own = !string.IsNullOrEmpty(key) && File.Exists(key); PlayerSettings.Android.useCustomKeystore = own;
        if (own) { PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = pass; PlayerSettings.Android.keyaliasName = "breath"; } else Debug.Log("BUILD android: no key given, signed with the debug key of this machine");
        PlayerSettings.SetApplicationIdentifier(t, "com.nearbycoder.onegoodbreath"); PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Minimal); PlayerSettings.SetIl2CppCompilerConfiguration(t, quick ? Il2CppCompilerConfiguration.Debug : Il2CppCompilerConfiguration.Release); PlayerSettings.SetIl2CppCodeGeneration(t, quick ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.Android.renderOutsideSafeArea = true;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.exportAsGoogleAndroidProject = false; EditorUserBuildSettings.development = false; Ready(); Go(BuildTarget.Android, "android/one-good-breath.apk");
        if (own) { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = ""; AssetDatabase.SaveAssets(); }
    }

    /// <summary>Twice from the same code: computers read DXT, phones read ASTC, and either would unpack the other's pictures to four bytes a pixel and run out of memory. The page picks.
    /// -quick skips the phone half and most of the optimising.</summary>
    public static void Web()
    {
        bool quick = Has("-quick"), desk = quick || Has("-desk"); var t = NamedBuildTarget.WebGL; PlayerSettings.WebGL.template = "PROJECT:OGB"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = false; PlayerSettings.WebGL.nameFilesAsHashes = false; PlayerSettings.WebGL.threadsSupport = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance; PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Minimal); PlayerSettings.SetIl2CppCodeGeneration(t, quick ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
        Optimise(quick ? "BuildTimes" : Env("OGB_LTO") == "1" ? "RuntimeSpeedLTO" : "RuntimeSpeed"); Ready();
        if (dry) return; if (!desk) { Textures(true); if (!Go(BuildTarget.WebGL, "web-phone", BuildOptions.None)) return; }
        Textures(false); if (!Go(BuildTarget.WebGL, "web", BuildOptions.None)) return; WebPack.Run(Out + "/web", desk ? null : Out + "/web-phone");
    }
    static readonly Dictionary<string, TextureImporterPlatformSettings> before = new();
    /// <summary>BuildPlayer goes back to its own subtarget, whatever webGLBuildSubtarget says: pictures left on Automatic stayed DXT, and phones unpack those to four bytes a pixel.
    /// So for the phone half every compressed picture gets ASTC by name. For computers those get their own setting back, and the ones Setup.cs made ASTC become DXT or BC7.</summary>
    static void Textures(bool phone)
    {
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.DXT; var change = new List<string>(); if (phone) before.Clear();
        foreach (var path in AssetDatabase.FindAssets("t:Texture", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray())
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter i) continue; var s = i.GetPlatformTextureSettings("WebGL"); string f = s.format.ToString(); bool astc = f.StartsWith("ASTC", StringComparison.Ordinal), bc = f.StartsWith("DXT", StringComparison.Ordinal) || f.StartsWith("BC", StringComparison.Ordinal);
            if (phone)
            {
                if (s.overridden && astc) continue; before[path] = i.GetPlatformTextureSettings("WebGL");
                if (!s.overridden) { s.overridden = true; s.maxTextureSize = i.maxTextureSize; s.textureCompression = i.textureCompression; s.format = TextureImporterFormat.Automatic; bc = false; }
                if ((int)s.format == -1 ? s.textureCompression == TextureImporterCompression.Uncompressed : !bc) { before.Remove(path); continue; }
                s.format = s.textureCompression == TextureImporterCompression.CompressedHQ ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            }
            else if (before.TryGetValue(path, out var own)) s = own;
            else if (s.overridden && astc) s.format = f == "ASTC_8x8" && !i.DoesSourceTextureHaveAlpha() ? TextureImporterFormat.DXT1 : f == "ASTC_4x4" ? TextureImporterFormat.BC7 : TextureImporterFormat.DXT5;
            else continue;
            i.SetPlatformTextureSettings(s); AssetDatabase.WriteImportSettingsIfDirty(path); change.Add(path);
        }
        AssetDatabase.StartAssetEditing(); try { foreach (var c in change) AssetDatabase.ImportAsset(c, ImportAssetOptions.ForceUpdate); } finally { AssetDatabase.StopAssetEditing(); }
        if (!phone) before.Clear(); var all = AssetDatabase.FindAssets("t:Texture", new[] { "Assets" }).Select(g => AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(g))).Where(t => t).ToArray();
        int now = all.Count(t => t.graphicsFormat.ToString().Contains("ASTC")); foreach (var t in all) Debug.Log($"BUILD web texture {t.name} {t.width}x{t.height} {t.graphicsFormat}");
        Debug.Log($"BUILD web textures for {(phone ? "phones" : "computers")}: {change.Count} read again, {now} are ASTC now"); if (phone ? now == 0 : now > 0) { Debug.LogError("BUILD pictures in the wrong format"); EditorApplication.Exit(5); }
    }
    // The type lives in the web module, which a machine without it (and tools/check.sh) does not have.
    static void Optimise(string how)
    {
        var p = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.WebGL.UserBuildSettings")).FirstOrDefault(x => x != null)?.GetProperty("codeOptimization"); if (p == null) { Debug.Log("BUILD web: no code optimisation setting found"); return; }
        p.SetValue(null, Enum.Parse(p.PropertyType, how)); Debug.Log("BUILD web code: " + p.GetValue(null));
    }
}
