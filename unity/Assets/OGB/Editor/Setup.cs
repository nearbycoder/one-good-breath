using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using OGB;

/// <summary>Everything about the project that is not a file somebody wrote: pipeline assets, quality, textures, references, player settings and the one empty scene. Safe to run again: tools/unity.sh Setup.Run</summary>
public static class Setup
{
    public const string Scene = "Assets/OGB/Main.unity", Id = "com.nearbycoder.onegoodbreath"; const string S = "Assets/OGB/Settings/";
    static readonly string[] Tiers = { "Low", "Medium", "High", "Ultra" };

    public static void Run()
    {
        foreach (var d in new[] { "Assets/OGB/Settings", "Assets/OGB/Resources/UI", "Assets/OGB/Resources/Tex" }) Directory.CreateDirectory(d); AssetDatabase.Refresh();
        Textures(); var p = new RenderPipelineAsset[4]; for (int i = 0; i < 4; i++) p[i] = Pipeline(i); Quality(p); MakeRefs(); Panel(); MakeScene(); Player(); AssetDatabase.SaveAssets(); Debug.Log("SETUP done");
    }
    static T Asset<T>(string path, System.Func<T> make) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = make(); AssetDatabase.CreateAsset(a, path); } return a; }
    static void Set(SerializedObject o, string n, object v)
    {
        var p = o.FindProperty(n); if (p == null) { Debug.LogWarning("SETUP no property " + n); return; }
        switch (v) { case bool b: p.boolValue = b; break; case int i: p.intValue = i; break; case float f: p.floatValue = f; break; case Vector3 w: p.vector3Value = w; break; case Object u: p.objectReferenceValue = u; break; }
    }

    static void Textures()
    {
        foreach (var n in new[] { "world_albedo", "world_normal" })
        {
            if (AssetImporter.GetAtPath($"Assets/OGB/Resources/Tex/{n}.png") is not TextureImporter t) { Debug.LogWarning("SETUP no " + n); continue; }
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); bool alb = n == "world_albedo"; const string mark = "ogb3"; if (t.userData == mark) continue;
            s.textureType = TextureImporterType.Default; s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 4; s.flipbookRows = 4; s.sRGBTexture = alb; s.alphaSource = TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.filterMode = FilterMode.Trilinear; s.aniso = 8; s.readable = false; t.SetTextureSettings(s); t.maxTextureSize = 4096;
            foreach (var (pf, max, f) in new[] { ("Standalone", 4096, TextureImporterFormat.BC7), ("WebGL", 2048, TextureImporterFormat.ASTC_6x6), ("Android", 2048, TextureImporterFormat.ASTC_6x6) }) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = pf, overridden = true, maxTextureSize = max, format = f, textureCompression = TextureImporterCompression.Compressed, compressionQuality = 40 });
            t.userData = mark; t.SaveAndReimport();
        }
        foreach (var (n, size, clamp, point) in new[] { ("noise", 512, false, false), ("caustic", 512, false, false), ("glass_caustic", 1024, true, false), ("env_studio", 1024, false, false), ("env_night", 1024, false, false) })
        {
            if (AssetImporter.GetAtPath($"Assets/OGB/Resources/Tex/{n}.png") is not TextureImporter t || t.userData == "ogb3") continue; t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; if (n.StartsWith("env")) t.wrapModeV = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear;
            foreach (var pf in new[] { "Standalone", "WebGL", "Android" }) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = pf, overridden = true, maxTextureSize = size, format = n == "glass_caustic" ? (pf == "Standalone" ? TextureImporterFormat.BC7 : TextureImporterFormat.ASTC_6x6) : TextureImporterFormat.RGBA32 }); t.userData = "ogb3"; t.SaveAndReimport();
        }
    }

    static RenderPipelineAsset Pipeline(int i)
    {
        var data = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        var rd = Asset($"{S}{Tiers[i]}Renderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>()); rd.postProcessData = data; rd.renderingMode = RenderingMode.Forward;
        T Feature<T>(string n) where T : ScriptableRendererFeature
        {
            var f = rd.rendererFeatures.OfType<T>().FirstOrDefault(); if (f) return f; f = ScriptableObject.CreateInstance<T>(); f.name = n; AssetDatabase.AddObjectToAsset(f, rd); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out string _, out long fid);
            var o = new SerializedObject(rd); var l = o.FindProperty("m_RendererFeatures"); l.arraySize++; l.GetArrayElementAtIndex(l.arraySize - 1).objectReferenceValue = f; var m = o.FindProperty("m_RendererFeatureMap"); if (m != null) { m.arraySize++; m.GetArrayElementAtIndex(m.arraySize - 1).longValue = fid; } o.ApplyModifiedPropertiesWithoutUndo(); return f;
        }
        if (i >= 2) { var s = new SerializedObject(Feature<ScreenSpaceAmbientOcclusion>("SSAO")); Set(s, "m_Settings.Intensity", 1.5f); Set(s, "m_Settings.Radius", .22f); Set(s, "m_Settings.DirectLightingStrength", .2f); Set(s, "m_Settings.Falloff", 90f); Set(s, "m_Settings.Downsample", i == 2); s.ApplyModifiedPropertiesWithoutUndo(); }
        if (i >= 1) { var sh = Feature<Shafts>("Shafts"); sh.Shade = AssetDatabase.LoadAssetAtPath<Shader>("Assets/OGB/Shaders/WorldShafts.shader"); EditorUtility.SetDirty(sh); }
        EditorUtility.SetDirty(rd);
        var mr = Asset(S + "MirrorRenderer.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>()); mr.postProcessData = data; mr.renderingMode = RenderingMode.Forward; EditorUtility.SetDirty(mr);
        var a = Asset($"{S}{Tiers[i]}.asset", () => UniversalRenderPipelineAsset.Create(rd)); var so = new SerializedObject(a); { var l = so.FindProperty("m_RendererDataList"); l.arraySize = 2; l.GetArrayElementAtIndex(0).objectReferenceValue = rd; l.GetArrayElementAtIndex(1).objectReferenceValue = mr; }
        Set(so, "m_SoftShadowQuality", i >= 2 ? 3 : 2); Set(so, "m_SupportsHDR", true); Set(so, "m_MSAA", i == 0 ? 1 : i == 3 ? 4 : 2); Set(so, "m_RenderScale", i == 0 ? .8f : 1f); Set(so, "m_MainLightShadowsSupported", true); Set(so, "m_MainLightShadowmapResolution", i == 0 ? 1024 : i == 3 ? 4096 : 2048); Set(so, "m_ShadowDistance", i == 0 ? 30f : 60f); Set(so, "m_ShadowCascadeCount", i == 0 ? 1 : i == 1 ? 2 : 4);
        Set(so, "m_Cascade4Split", new Vector3(.08f, .2f, .45f)); Set(so, "m_Cascade2Split", .2f); Set(so, "m_ShadowDepthBias", .8f); Set(so, "m_ShadowNormalBias", .6f); Set(so, "m_SoftShadowsSupported", true); Set(so, "m_AdditionalLightsRenderingMode", 0); Set(so, "m_AdditionalLightShadowsSupported", false); Set(so, "m_UseSRPBatcher", true); Set(so, "m_RequireDepthTexture", i >= 1); Set(so, "m_RequireOpaqueTexture", i >= 1); Set(so, "m_OpaqueDownsampling", i >= 2 ? 0 : 1); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); return a;
    }

    static void Quality(RenderPipelineAsset[] p)
    {
        GraphicsSettings.defaultRenderPipeline = p[2]; var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var l = q.FindProperty("m_QualitySettings"); l.arraySize = 4;
        for (int i = 0; i < 4; i++) { var e = l.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = Tiers[i]; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = p[i]; e.FindPropertyRelative("vSyncCount").intValue = 1; e.FindPropertyRelative("anisotropicTextures").intValue = 1; e.FindPropertyRelative("lodBias").floatValue = 2; e.FindPropertyRelative("excludedTargetPlatforms").ClearArray(); }
        q.FindProperty("m_CurrentQuality").intValue = 2; var per = q.FindProperty("m_PerPlatformDefaultQuality"); per.ClearArray(); int k = 0; foreach (var (n, v) in new[] { ("Android", 1), ("Standalone", 2), ("WebGL", 1) }) { per.InsertArrayElementAtIndex(k); var e = per.GetArrayElementAtIndex(k++); e.FindPropertyRelative("first").stringValue = n; e.FindPropertyRelative("second").intValue = v; } q.ApplyModifiedPropertiesWithoutUndo();
    }

    static void MakeRefs()
    {
        var r = Asset("Assets/OGB/Resources/Refs.asset", () => ScriptableObject.CreateInstance<Refs>()); Shader Sh(string n) => AssetDatabase.LoadAssetAtPath<Shader>($"Assets/OGB/Shaders/{n}.shader"); T Tx<T>(string n) where T : Texture => AssetDatabase.LoadAssetAtPath<T>($"Assets/OGB/Resources/Tex/{n}.png");
        r.World = Sh("World"); r.Sky = Sh("Sky"); r.Water = Sh("Water"); r.Shafts = Sh("WorldShafts"); r.Albedo = Tx<Texture2DArray>("world_albedo"); r.Normal = Tx<Texture2DArray>("world_normal"); r.Noise = Tx<Texture2D>("noise"); r.Caustic = Tx<Texture2D>("caustic"); r.EnvStudio = Tx<Texture2D>("env_studio"); r.EnvNight = Tx<Texture2D>("env_night"); EditorUtility.SetDirty(r);
        Debug.Log($"SETUP refs world {(bool)r.World} sky {(bool)r.Sky} water {(bool)r.Water} albedo {(bool)r.Albedo} normal {(bool)r.Normal} noise {(bool)r.Noise} caustic {(bool)r.Caustic} studio {(bool)r.EnvStudio} night {(bool)r.EnvNight}");
        var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var inc = gs.FindProperty("m_AlwaysIncludedShaders");
        foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/OGB" })) { var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); if (!s) continue; bool have = false; for (int i = 0; i < inc.arraySize; i++) have |= inc.GetArrayElementAtIndex(i).objectReferenceValue == s; if (!have) { inc.InsertArrayElementAtIndex(inc.arraySize); inc.GetArrayElementAtIndex(inc.arraySize - 1).objectReferenceValue = s; } } gs.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Panel()
    {
        const string tss = "Assets/OGB/Resources/UI/Theme.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
        var p = Asset("Assets/OGB/Resources/UI/Panel.asset", () => ScriptableObject.CreateInstance<PanelSettings>()); if (!p.themeStyleSheet) p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss); EditorUtility.SetDirty(p);
    }

    static void MakeScene() { if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, Scene); } EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; }

    static void Player()
    {
        PlayerSettings.companyName = "Nearbycoder"; PlayerSettings.productName = "One Good Breath"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = Color.black; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.gcIncremental = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.statusBarHidden = true;
        foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android }) PlayerSettings.SetApplicationIdentifier(t, Id);
    }
}
