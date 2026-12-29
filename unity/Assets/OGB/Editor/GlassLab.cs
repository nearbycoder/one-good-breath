using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using OGB.Rules;

namespace OGB.EditorTools
{
    /// <summary>The glass on its own, in a dark room, for looking at: tools/unity.sh OGB.EditorTools.GlassLab.Run -out dir -what sheet,hero,skins,hung,fx</summary>
    public static class GlassLab
    {
        static Camera cam; static string dir; static Transform root;
        static string Arg(string n, string d = null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }

        public static void Run()
        {
            dir = Arg("-out", "../build/glass"); Directory.CreateDirectory(dir); string what = Arg("-what", "sheet,hero,skins,hung,fx"); Room();
            try { if (what.Contains("hero")) Hero(); if (what.Contains("sheet")) Sheet(); if (what.Contains("skins")) Skins(); if (what.Contains("hung")) Hung(); if (what.Contains("fx")) Sparks(); if (what.Contains("sing")) Sing(); if (what.Contains("shapes")) Shapes(); } catch (Exception e) { Debug.LogException(e); }
        }

        static void Room()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); var rd = ScriptableObject.CreateInstance<UniversalRendererData>(); rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); Directory.CreateDirectory("Assets/Lab"); AssetDatabase.CreateAsset(rd, "Assets/Lab/r.asset"); var a = UniversalRenderPipelineAsset.Create(rd); a.supportsCameraOpaqueTexture = true; a.supportsHDR = true; a.msaaSampleCount = 4; AssetDatabase.CreateAsset(a, "Assets/Lab/a.asset"); GraphicsSettings.defaultRenderPipeline = a; QualitySettings.renderPipeline = a;
            cam = new GameObject("cam").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.004f, .005f, .008f); cam.allowHDR = true; cam.nearClipPlane = .01f; cam.farClipPlane = 200; var u = cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.requiresColorOption = CameraOverrideOption.On;
            var v = new GameObject("v").AddComponent<Volume>(); v.isGlobal = true; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p; var t = p.Add<Tonemapping>(true); t.mode.Override(TonemappingMode.ACES); var b = p.Add<Bloom>(true); b.intensity.Override(.55f); b.threshold.Override(1.1f); b.scatter.Override(.62f); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.012f, .013f, .02f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; root = new GameObject("lab").transform;
            // A wall of planks, a stone floor and a couple of far lamps, so that there is something to bend.
            var lit = Shader.Find("Universal Render Pipeline/Lit"); Material M(Color c, float s) { var m = new Material(lit); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", s); return m; } var wood = M(new Color(.16f, .085f, .045f), .25f); var stone = M(new Color(.12f, .12f, .13f), .55f); UnityEngine.Random.InitState(3);
            for (int i = 0; i < 26; i++) { var q = GameObject.CreatePrimitive(PrimitiveType.Cube); q.transform.SetParent(root); q.transform.localScale = new Vector3(.17f, 4, .05f); q.transform.position = new Vector3((i - 13) * .18f, 1, 1.3f + .02f * UnityEngine.Random.value); q.GetComponent<Renderer>().sharedMaterial = wood; } for (int x = -6; x < 6; x++) for (int z = -2; z < 5; z++) { var q = GameObject.CreatePrimitive(PrimitiveType.Cube); q.transform.SetParent(root); q.transform.localScale = new Vector3(.39f, .1f, .29f); q.transform.position = new Vector3(x * .4f + z % 2 * .2f, -.75f + .01f * UnityEngine.Random.value, z * .3f); q.GetComponent<Renderer>().sharedMaterial = stone; }
            var gl = M(Color.black, 0); gl.EnableKeyword("_EMISSION"); gl.SetColor("_EmissionColor", new Color(6, 2.6f, .8f)); foreach (var (x, y, s) in new[] { (-.9f, .35f, .07f), (.75f, .5f, .05f), (1.25f, .1f, .04f) }) { var q = GameObject.CreatePrimitive(PrimitiveType.Sphere); q.transform.position = new Vector3(x, y, 1.15f); q.transform.localScale = Vector3.one * s; q.GetComponent<Renderer>().sharedMaterial = gl; Lamp(new Vector3(x, y, 1.0f), new Color(1, .5f, .2f), .5f, 1.6f); }
            Lamp(new Vector3(-1.4f, .1f, -.3f), new Color(1, .42f, .12f), 2.2f, 4); Lamp(new Vector3(.8f, 1.3f, -.9f), new Color(.5f, .65f, 1), .8f, 4);
        }
        static Light Lamp(Vector3 p, Color c, float i, float r) { var l = new GameObject("l").AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = i; l.range = r; l.transform.position = p; return l; }

        /// <summary>A made-up gather: swell 0..1, tall stretches it, sag bends it.</summary>
        public static Blob Fake(float swell, float heat, Colour c, Skin s = Skin.Plain, Shape sh = Shape.Free, float tall = 1, float sag = .1f, float twist = .6f, float wall = -1, uint seed = 5)
        {
            var b = new Blob { Colour = c, Skin = s, Shape = sh, Twist = twist, Heat = heat, Seed = seed, Phase = Phase.Blowing, Life = 5, Angle = seed * .7f }; int n = Blob.N; float R = Mathf.Lerp(.42f, 1, swell), L = R * 2 * tall + .35f, W = wall > 0 ? wall : Mathf.Lerp(.42f, .07f, Mathf.Sqrt(swell));
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f), y = k * L, neck = .20f; float f = Mathf.Clamp01((y - .22f) / (L - .22f)), e = Mathf.Sqrt(Mathf.Max(0, 1 - (2 * f - 1) * (2 * f - 1))); float r = Mathf.Max(R * e, y < .5f ? Mathf.Lerp(neck, R * e, Mathf.SmoothStep(0, 1, y / .5f)) : 0); if (sh == Shape.Jacks) r *= 1 - .55f * Mathf.Exp(-Mathf.Pow((k - .36f) * 7, 2)); if (sh == Shape.Paddle && k > .8f) y = Mathf.Lerp(y, L * .84f, (k - .8f) * 5);
                b.R[i] = r; b.Y[i] = y; b.W[i] = Mathf.Min(W * (1 + .8f * Mathf.Exp(-Mathf.Pow((k - 1) * 6, 2))), r); b.T[i] = Mathf.Clamp01(heat * (1.08f - .30f * (1 - k)) + .05f * Mathf.Sin(k * 9)); b.SY[i] = -sag * k * k * L; b.SX[i] = .02f * Mathf.Sin(k * 3);
            }
            return b;
        }
        static Glass.Body Put(Blob b, Vector3 at, float unit, float sing = 0, Quaternion? r = null) { var g = new Glass.Body(64, 72, "g", root, true); g.L.Fill(b.R, b.Y, b.W, b.T, b.SX, b.SY, b.Angle, b.Twist, b.Shape == Shape.Optic ? 1 : 0, 12, b.R[0] * .85f, 0, new Vector4((int)b.Colour, (int)b.Skin, b.Seed, 0)); g.T.SetPositionAndRotation(at, r ?? Glass.Body.Frame(Vector3.right)); g.T.localScale = Vector3.one * unit; g.M.SetFloat("_Sing", sing); g.M.SetFloat("_Far", 1.2f); g.Go.SetActive(true); return g; }
        static void Clear() { foreach (var g in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)) if (g && g.gameObject.name is "g" or "ring" || g && g.GetComponent<HungGlass>()) UnityEngine.Object.DestroyImmediate(g.gameObject); }
        static Glass glass = new();
        static void Snap(string n, int w = 1600, int h = 900)
        {
            glass.Studio(1, cam); Shader.SetGlobalFloat("_GlLit", 1); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var rq = new RenderPipeline.StandardRequest { destination = rt }; RenderPipeline.SubmitRenderRequest(cam, rq); var o = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = o; File.WriteAllBytes($"{dir}/{n}.jpg", t.EncodeToJPG(92)); UnityEngine.Object.DestroyImmediate(t); rt.Release(); Debug.Log("SHOT " + n);
        }
        static void Aim(Vector3 p, float fov) { cam.transform.SetPositionAndRotation(p, Quaternion.identity); cam.fieldOfView = fov; }

        static void Hero()
        {
            Aim(new Vector3(.045f, .0f, -.42f), 24); var hot = Lamp(new Vector3(.04f, 0, -.05f), new Color(1, .4f, .1f), .3f, 3);
            foreach (var (n, b, s) in new[] { ("h1_gather", Fake(.05f, .97f, Colour.Clear, sag: .05f), 0f), ("h2_swell", Fake(.6f, .62f, Colour.Ruby, sag: .12f), 0f), ("h3_cobalt", Fake(1, .16f, Colour.Cobalt, sag: .08f), .4f), ("h4_clear", Fake(1, .04f, Colour.Clear, sag: .05f), 1f), ("h5_ruby", Fake(1, 0, Colour.Ruby, sag: .05f), 0f) }) { var g = Put(b, new Vector3(-.01f, 0, 0), .05f, s); hot.color = Glass.Heat(b.Heat); hot.intensity = .4f * b.Heat; Snap(n, 1280, 800); Clear(); }
            UnityEngine.Object.DestroyImmediate(hot.gameObject);
        }
        static void Sheet()
        {
            Aim(new Vector3(0, 0, -1.7f), 28); float[] T = { .95f, .7f, .45f, .22f, 0 }, S = { .1f, .4f, .7f, 1, 1 }; for (int r = 0; r < 5; r++) for (int c = 0; c < 7; c++) Put(Fake(S[r], T[r], (Colour)c, sag: .06f), new Vector3((c - 3) * .205f - .06f, .32f - r * .16f, 0), .055f); Snap("sheet", 1920, 1080); Clear();
        }
        static void Skins()
        {
            Aim(new Vector3(0, 0, -1.7f), 28); for (int r = 0; r < 5; r++) for (int c = 0; c < 7; c++) Put(Fake(r is 1 ? .35f : r is 2 ? .75f : 1, r is 1 ? .6f : r is 2 ? .25f : 0, new[] { Colour.Clear, Colour.Ruby, Colour.Cobalt, Colour.Amber, Colour.Sea, Colour.Vaseline, Colour.Moon }[(c + r) % 7], (Skin)(r + 1), sag: .06f, twist: .4f + c * .3f, seed: (uint)(c * 7 + 3)), new Vector3((c - 3) * .205f - .06f, .32f - r * .16f, 0), .055f); Snap("skins", 1920, 1080); Clear();
            Aim(new Vector3(.045f, .0f, -.42f), 24); foreach (var (n, k, c, tw) in new[] { ("s1_cane", Skin.Cane, Colour.Ruby, 1.4f), ("s2_murrine", Skin.Murrine, Colour.Clear, .2f), ("s3_leaf", Skin.Leaf, Colour.Cobalt, .2f), ("s4_thread", Skin.Thread, Colour.Amber, 0), ("s5_crackle", Skin.Crackle, Colour.Sea, 0) }) { Put(Fake(1, .0f, c, k, sag: .06f, twist: tw), new Vector3(-.01f, 0, 0), .05f); Snap(n, 1280, 800); Clear(); }
        }
        static void Shapes()
        {
            Aim(new Vector3(0, 0, -1.25f), 28); int i = 0; foreach (var (sh, c, tall, h) in new[] { (Shape.Optic, Colour.Amber, .9f, 0f), (Shape.Jacks, Colour.Sea, 1.4f, 0f), (Shape.LongDrop, Colour.Ruby, 2.1f, .1f), (Shape.Paddle, Colour.Cobalt, .8f, 0f), (Shape.Optic, Colour.Moon, .9f, .3f), (Shape.Free, Colour.Vaseline, 1.1f, 0f), (Shape.Optic, Colour.Clear, .8f, .75f), (Shape.Twin, Colour.Ruby, .7f, 0f) }) { Put(Fake(.95f, h, c, Skin.Plain, sh, tall, .1f, 1.0f, i == 7 ? .9f : -1), new Vector3((i % 4 - 1.5f) * .28f - .08f, i < 4 ? .13f : -.13f, 0), .07f); i++; } Snap("shapes", 1920, 1080); Clear();
        }
        static void Hung()
        {
            Aim(new Vector3(0, .05f, -1.2f), 34); for (int i = 0; i < 36; i++) { var b = Fake(1, 0, (Colour)(i * 5 % 7), (Skin)(i * 7 % 6), (Shape)(i * 3 % 6), .8f + .5f * (i % 3), 0, .2f + i % 5 * .3f, seed: (uint)(i * 37 + 11)); var p = new Piece { Id = i, Colour = b.Colour, Skin = b.Skin, Shape = b.Shape, R = b.R, Y = b.Y, W = b.W, SX = b.SX, SY = b.SY, Twist = b.Twist, Seed = b.Seed }; var g = glass.Build(p, root, .045f, i % 3 != 2); g.transform.position = new Vector3((i % 12 - 5.5f) * .105f, .36f - i / 12 * .22f, i % 2 * .12f); } Snap("hung", 1920, 1080); Clear();
        }
        static void Sing()
        {
            Aim(new Vector3(.045f, .0f, -.42f), 24); foreach (var s in new[] { .5f, .8f, 1f, 1.25f }) { Put(Fake(1, .12f, Colour.Sea, sag: .05f), new Vector3(-.01f, 0, 0), .05f, Mathf.Clamp01((s - .35f) / .6f)); var f = new Fx(); f.Init(); f.Halo(true, new Vector3(.05f, 0, 0), .055f, s, .86f, 1.08f, 1.35f, Color.white); for (int i = 0; i < 20; i++) { G.Now += .016f; f.Halo(true, new Vector3(.05f, 0, 0), .055f, s, .86f, 1.08f, 1.35f, Color.white); f.Frame(.016f); } Snap("sing_" + (int)(s * 100), 1280, 800); Clear(); UnityEngine.Object.DestroyImmediate(GameObject.Find("Fx")); }
        }
        static void Sparks()
        {
            Aim(new Vector3(0, 0, -1.0f), 28); var f = new Fx(); f.Init(); void Step(float t) { for (float a = 0; a < t; a += .016f) { G.Now += .016f; f.Frame(.016f); } }
            f.Burst("hair", new Vector3(-.12f, 0, 0), new Color(1, .66f, .24f), .06f, 95); f.Burst("shard", new Vector3(-.12f, 0, 0), new Color(.6f, .8f, 1), .06f, 110); f.Burst("spark", new Vector3(-.12f, 0, 0), new Color(5, 2.6f, .9f), .06f, 40); f.Burst("ring", new Vector3(-.12f, 0, 0), new Color(1.5f, 1.1f, .6f), .06f, 1); f.Burst("ember", new Vector3(.3f, -.1f, 0), new Color(3.2f, 1.05f, .22f), .06f, 40); f.Burst("steam", new Vector3(.15f, -.1f, 0), Color.white, .06f, 12); Step(.12f); Snap("fx1", 1600, 900); Step(.5f); Snap("fx2", 1600, 900); f.Burst("coin", new Vector3(.1f, -.1f, 0), new Color(1.6f, 1.15f, .5f), .05f, 12); Step(1.0f); Snap("fx3", 1600, 900); UnityEngine.Object.DestroyImmediate(GameObject.Find("Fx"));
        }
    }
}
