using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using OGB.Rules;

namespace OGB
{
    /// <summary>The pipeline seen from the game: moods, lamps, mirror, fog, lens, quality and the twelve switches. All shader globals are filled in here (Shaders/WorldFog.hlsl lists them).</summary>
    public sealed class Gfx : IGfx
    {
        struct Lamp { public bool Used; public Vector3 P; public Color C; public float R, Fade, Score; public bool In; }
        const int Max = 32; readonly List<Lamp> lamps = new(96); readonly int[] top = new int[Max]; int topN; readonly Vector4[] lp = new Vector4[Max], lc = new Vector4[Max]; readonly float[] tech = new float[13];
        Material world, sky, water; Light sun; Mirror mirror; GameObject waterGo; bool waterOn; float waterY; Bounds waterBox; int tier = 2; bool ready;
        Bloom bloom; Tonemapping tone; ColorAdjustments grade; Vignette vig; FilmGrain grain; DepthOfField dof; ShadowsVolumeOverride shade;
        Place place; float lit; Mood now; bool fresh = true; float rise; bool rising; readonly Color[] moon = { new(.55f, .75f, 1), new(1, .72f, .38f), new(.75f, .85f, .95f) };
        static readonly int iT = Shader.PropertyToID("_OgbT"), iLP = Shader.PropertyToID("_OgbLampPos"), iLC = Shader.PropertyToID("_OgbLampCol"), iLN = Shader.PropertyToID("_OgbLampN"), iLit = Shader.PropertyToID("_OgbLit"), iCaus = Shader.PropertyToID("_OgbCaus"), iCausCol = Shader.PropertyToID("_OgbCausCol"), iCausP = Shader.PropertyToID("_OgbCausP");
        static void V(string n, Vector4 v) => Shader.SetGlobalVector(n, v); static void V(string n, Color c, float a) => Shader.SetGlobalVector(n, new Vector4(c.r, c.g, c.b, a));

        public int Tier => tier; public Material World { get { Ready(); return world; } }
        public void Init() { Ready(); int t = G.Prefs != null ? G.Prefs.Tier : -1; SetTier(t >= 0 ? t : Guess()); Mood(Place.Bench, 0, true); }

        void Ready()
        {
            if (ready) return; ready = true; var r = Refs.I; if (!r) { Debug.LogError("GFX no Refs: run Setup.Run"); r = ScriptableObject.CreateInstance<Refs>(); } for (int i = 0; i < 13; i++) tech[i] = 1;
            var fall = Shader.Find("Universal Render Pipeline/Lit"); world = new Material(r.World ? r.World : fall) { name = "World", enableInstancing = true }; if (r.Sky) { sky = new Material(r.Sky) { name = "Sky" }; RenderSettings.skybox = sky; } if (r.Water) water = new Material(r.Water) { name = "Water" };
            void Tex(string n, Texture t, Texture d) { if (!t) Debug.LogWarning("GFX no texture " + n); Shader.SetGlobalTexture(n, t ? t : d); } Texture grey = Texture2D.grayTexture, black = Texture2D.blackTexture;
            Tex("_OgbNoise", r.Noise, grey); if (r.Albedo) Shader.SetGlobalTexture("_OgbAlb", r.Albedo); if (r.Normal) Shader.SetGlobalTexture("_OgbNrm", r.Normal); Tex("_OgbCausTex", r.Caustic, black); Tex("_OgbEnvA", r.EnvStudio, black);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0;
            var g = new GameObject("Moonlight"); Object.DontDestroyOnLoad(g); sun = g.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1; sun.shadowBias = .04f; sun.shadowNormalBias = .5f; RenderSettings.sun = sun;
            var v = new GameObject("Lens").AddComponent<Volume>(); Object.DontDestroyOnLoad(v.gameObject); v.isGlobal = true; v.priority = 10; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p;
            bloom = p.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.scatter.Override(.68f); bloom.clamp.Override(40); tone = p.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES); grade = p.Add<ColorAdjustments>(true); grade.contrast.Override(6); vig = p.Add<Vignette>(true); vig.intensity.Override(.27f); vig.smoothness.Override(.55f); grain = p.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Medium1); grain.intensity.Override(.16f); grain.response.Override(.7f); dof = p.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Off); shade = p.Add<ShadowsVolumeOverride>(true);
            mirror = new Mirror(); V("_OgbCausCol", Vector4.zero); V("_OgbWaterP", Vector4.zero);
        }

        static int Guess()
        {
            if (Application.isMobilePlatform) return SystemInfo.systemMemorySize > 5500 && SystemInfo.graphicsMemorySize > 1500 ? 1 : 0; if (Application.platform == RuntimePlatform.WebGLPlayer) return 1;
            string n = SystemInfo.graphicsDeviceName.ToLowerInvariant(); if (n.Contains("llvmpipe") || n.Contains("swiftshader")) return 0; bool small = n.Contains("intel") && !n.Contains("arc") || n.Contains("780m") || n.Contains("radeon graphics") || n.Contains("vega") || SystemInfo.graphicsMemorySize < 3000; return small ? 2 : 3;
        }
        public void SetTier(int t)
        {
            tier = Mathf.Clamp(t, 0, 3); int q = Mathf.Min(tier, QualitySettings.count - 1); if (QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true); if (tier == 0) Shader.EnableKeyword("OGB_LOW"); else Shader.DisableKeyword("OGB_LOW");
            QualitySettings.vSyncCount = Application.platform == RuntimePlatform.WebGLPlayer ? 0 : 1; bloom.highQualityFiltering.Override(tier >= 2); bloom.maxIterations.Override(tier >= 2 ? 6 : 5); grain.active = tier >= 1; Smooth(); Shade(); Apply();
        }

        /// <summary>The lowest tier draws no extra samples, so the edges are smoothed afterwards; the glass is the last thing that should have steps.</summary>
        void Smooth() { var c = G.Stage?.Cam; if (!c) c = Camera.main; if (c && c.TryGetComponent<UniversalAdditionalCameraData>(out var u)) { u.antialiasing = tier == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None; } }

        /// <summary>How far shadows reach. Close at the bench, so they are crisp under the hands; far outside.</summary>
        void Shade()
        {
            bool near = place == Place.Bench; float far = near ? 14 : tier == 0 ? 32 : 64; int n = tier == 0 ? 1 : near || tier == 1 ? 2 : 4; shade.maxShadowDistance.Override(far); shade.cascadeCount.Override(n);
            shade.cascadeSplit0.Override(n == 2 ? .3f : .1f); shade.cascadeSplit1.Override(.25f); shade.cascadeSplit2.Override(.5f); shade.lastCascadeBorder.Override(.2f);
        }

        static readonly string[] names = { "", "Procedural noise", "Normal mapping", "Roughness maps", "Ambient occlusion", "Soft shadows", "Subsurface scattering", "Planar reflection", "Caustics", "Fresnel rim light", "Volumetric fog", "Emissive bloom", "ACES filmic tone mapping" };
        public string TechName(int n) => n is > 0 and < 13 ? names[n] : ""; public bool Tech(int n) => n is > 0 and < 13 && tech[n] > .5f; public void SetTech(int n, bool on) { if (n is < 1 or > 12) return; tech[n] = on ? 1 : 0; Apply(); }
        void Apply()
        {
            Shader.SetGlobalFloatArray(iT, tech); if (sun) sun.shadows = Tech(5) ? LightShadows.Soft : LightShadows.None; if (bloom) bloom.active = Tech(11); if (tone) tone.active = Tech(12); Shafts.On = Tech(10) && tier >= 1;
        }

        public void Mood(Place p, float l, bool instant)
        {
            if (p != place || instant) { if (instant || fresh) fresh = true; place = p; var r = Refs.I; if (r) Shader.SetGlobalTexture("_OgbEnvA", (p == Place.Bench ? r.EnvStudio : r.EnvNight) ? (p == Place.Bench ? r.EnvStudio : r.EnvNight) : (Texture)Texture2D.blackTexture); }
            lit = Mathf.Clamp01(l); Shade();
        }
        bool EnvHere() { var r = Refs.I; return r && (place == Place.Bench ? r.EnvStudio : r.EnvNight); }

        // ------------------------------------------------------------ lamps
        public int AddLamp(Vector3 pos, Color colour, float radius)
        {
            var l = new Lamp { Used = true, P = pos, C = colour, R = radius }; for (int i = 0; i < lamps.Count; i++) if (!lamps[i].Used) { lamps[i] = l; return i; } lamps.Add(l); return lamps.Count - 1;
        }
        public void SetLamp(int id, Vector3 pos, Color colour, float radius) { if (id < 0 || id >= lamps.Count) return; var l = lamps[id]; l.P = pos; l.C = colour; l.R = radius; lamps[id] = l; }
        public void RemoveLamp(int id) { if (id >= 0 && id < lamps.Count) lamps[id] = default; }
        /// <summary>The 32 that matter most from here. A lamp that comes or goes fades, so nothing pops.</summary>
        void Lamps(float dt)
        {
            var cam = G.Stage?.Cam; Vector3 e = cam ? cam.transform.position + cam.transform.forward * 1.5f : Vector3.zero; topN = 0; int limit = tier == 0 ? 12 : tier == 1 ? 20 : Max;
            for (int i = 0; i < lamps.Count; i++)
            {
                var l = lamps[i]; if (!l.Used) continue; float lum = Mathf.Max(l.C.r, l.C.g, l.C.b); l.Score = l.R <= .001f || lum <= .0005f ? 0 : lum * l.R * l.R / (1 + (l.P - e).sqrMagnitude) * (l.In ? 1.35f : 1); lamps[i] = l; if (l.Score <= 0) continue;
                int k = topN < limit ? topN++ : topN; if (k == topN && lamps[top[k - 1]].Score >= l.Score) continue; if (k == topN) k--; while (k > 0 && lamps[top[k - 1]].Score < l.Score) { top[k] = top[k - 1]; k--; } top[k] = i;
            }
            for (int i = 0; i < lamps.Count; i++) { var l = lamps[i]; l.In = false; lamps[i] = l; }
            float all = .62f * OGB.Mood.Factor("Lamps"); for (int k = 0; k < topN; k++) { var l = lamps[top[k]]; l.In = true; l.Fade = Mathf.MoveTowards(l.Fade, 1, dt * 4); lamps[top[k]] = l; float r = Mathf.Max(l.R, .01f), f = l.Fade * all; lp[k] = new Vector4(l.P.x, l.P.y, l.P.z, 1 / (r * r)); lc[k] = new Vector4(l.C.r * f, l.C.g * f, l.C.b * f, r); }
            for (int i = 0; i < lamps.Count; i++) if (!lamps[i].In && lamps[i].Fade > 0) { var l = lamps[i]; l.Fade = 0; lamps[i] = l; }
            Shader.SetGlobalVectorArray(iLP, lp); Shader.SetGlobalVectorArray(iLC, lc); mirror.LampN = new Vector4(topN, Tech(10) ? Mathf.Min(topN, tier == 0 ? 6 : 16) : 0, 0, 0); Shader.SetGlobalVector(iLN, mirror.LampN);
        }

        public void SetCaustic(Vector3 from, float radius, Color colour, float strength, float spin)
        {
            Shader.SetGlobalVector(iCaus, new Vector4(from.x, from.y, from.z, radius * 22 + .25f)); Shader.SetGlobalVector(iCausCol, new Vector4(colour.r, colour.g, colour.b, strength)); Shader.SetGlobalVector(iCausP, new Vector4(spin, 0, .37f, .61f));
        }

        // ------------------------------------------------------------ models and water
        public GameObject Model(string name, Transform parent = null) { Ready(); return Models.Make(name, world, parent); }
        public void Water(bool on, float y, Bounds area)
        {
            Ready(); waterOn = on; waterY = y; waterBox = area; if (!on) { if (waterGo) waterGo.SetActive(false); return; }
            if (!waterGo) { waterGo = new GameObject("Water") { layer = 4 }; waterGo.AddComponent<MeshFilter>().sharedMesh = Quad(); var r = waterGo.AddComponent<MeshRenderer>(); r.sharedMaterial = water; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            waterGo.SetActive(water); waterGo.transform.position = new Vector3(area.center.x, y, area.center.z); waterGo.transform.localScale = new Vector3(area.size.x, 1, area.size.z);
        }
        static Mesh Quad()
        {
            const int n = 24; var v = new Vector3[(n + 1) * (n + 1)]; var t = new int[n * n * 6]; for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) v[z * (n + 1) + x] = new Vector3((float)x / n - .5f, 0, (float)z / n - .5f);
            for (int z = 0, k = 0; z < n; z++) for (int x = 0; x < n; x++) { int a = z * (n + 1) + x; t[k++] = a; t[k++] = a + n + 1; t[k++] = a + 1; t[k++] = a + 1; t[k++] = a + n + 1; t[k++] = a + n + 2; } var m = new Mesh { name = "Water", vertices = v, triangles = t }; m.RecalculateBounds(); return m;
        }

        // ------------------------------------------------------------ every frame
        public void On(in Ev e)
        {
            if (e.Type == EvType.FinaleLetGo) { rising = true; PickMoon(); } else if (e.Type == EvType.Remelted) PickMoon();
        }
        void PickMoon()
        {
            if (G.R == null) return; int k = 0; for (int pass = 0; pass < 3 && k < 3; pass++) { int best = -1; for (int c = 1; c < 7; c++) { bool used = false; for (int j = 0; j < k; j++) used |= picked[j] == c; if (!used && G.R.Hearts[c] > 0 && (best < 0 || G.R.Hearts[c] > G.R.Hearts[best])) best = c; } if (best < 0) break; picked[k] = best; moon[k++] = Glow[best]; }
        }
        readonly int[] picked = new int[3];
        static readonly Color[] Glow = { new(.85f, .92f, 1), new(1, .60f, .18f), new(.25f, .85f, .68f), new(.20f, .38f, 1), new(1, .18f, .16f), new(.70f, 1, .22f), new(.78f, .82f, 1) };

        public void Frame(float dt)
        {
            Ready(); float k = fresh ? 1 : 1 - Mathf.Exp(-dt * 1.6f); fresh = false; int i = Mathf.Clamp((int)place, 0, 4); float l = Mathf.SmoothStep(0, 1, lit); var aim = OGB.Mood.Blend(OGB.Mood.Dark[i], OGB.Mood.Lit[i], l); now = k >= 1 ? aim : OGB.Mood.Blend(now, aim, k);
            if (G.R != null && G.R.Ended && !rising) { rising = true; rise = 1; PickMoon(); } if (rising) rise = Mathf.MoveTowards(rise, 1, dt / 22);
            var m = now; float r = Mathf.SmoothStep(0, 1, rise); Vector3 md = new Vector3(-.22f, Mathf.Lerp(-.02f, .46f, r), .86f).normalized; Color mc = (moon[0] + moon[1] + moon[2]) / 3;
            if (r > 0) { m.Sun = Vector3.Slerp(m.Sun, md, r); m.SunCol = Color.Lerp(m.SunCol, Color.Lerp(mc, Color.white, .55f) * 1.35f, r); m.Up += Color.Lerp(mc, Color.white, .5f) * (.05f * r); m.Stars *= 1 - .5f * r; m.Shaft *= 1 + r; }
            if (OGB.Mood.Tune.Count > 0) m = OGB.Mood.Tuned(m); sun.transform.rotation = Quaternion.LookRotation(-m.Sun); sun.intensity = 1; sun.color = Color.white;
            V("_OgbSunDir", m.Sun); V("_OgbSunCol", m.SunCol, 1); V("_OgbUp", m.Up, 1); V("_OgbSide", m.Side, 1); V("_OgbDown", m.Down, 1); V("_OgbZen", m.Zen, m.Stars); V("_OgbHor", m.Hor, m.Cloud); V("_OgbGlowDir", new Vector4(m.Glow.x, m.Glow.y, m.Glow.z, m.Tight)); V("_OgbGlowCol", m.GlowCol, 1);
            V("_OgbFogP", new Vector4(m.Fog, m.FogFall, m.FogY, m.Patch)); V("_OgbFogCol", m.FogCol, m.FogMax); V("_OgbFogSun", m.FogSun, m.Halo); V("_OgbDawn", m.Dawn, m.Dawn.a); Shader.SetGlobalVector(iLit, new Vector4(G.Stage?.Lit ?? lit, i, G.Now, r));
            V("_OgbMoon", new Vector4(md.x, md.y, md.z, Mathf.Lerp(.16f, .085f, r))); V("_OgbMoonA", moon[0], 1); V("_OgbMoonB", moon[1], 1); V("_OgbMoonC", moon[2], 1);
            V("_OgbWetP", new Vector4(m.Wet, m.Pool, m.Frost, m.Moss)); V("_OgbEnvP", new Vector4(m.Env, EnvHere() ? 1 : 0, 0, 0)); V("_OgbWaterP", new Vector4(waterY, waterOn ? .55f : 0, 0, 0)); V("_OgbWaterBox", new Vector4(waterBox.min.x, waterBox.min.z, waterBox.max.x, waterBox.max.z)); V("_OgbShaft", new Vector4(m.Shaft, place == Place.Bench ? 9 : 60, tier >= 2 ? 20 : 12, 0));
            grade.postExposure.Override(m.Exposure); grade.saturation.Override(m.Sat); bloom.intensity.Override(m.Bloom);
            Lamps(dt); var cam = G.Stage?.Cam; if (cam) { mirror.Frame(cam, Tech(7) && (waterOn || m.Wet + m.Pool + m.Frost > .1f), waterOn ? waterY : 0, tier == 0 ? 4 : tier == 1 ? 3 : 2); Focus(cam); }
        }
        /// <summary>A shallow lens for the close work, only where there is power to spare.</summary>
        void Focus(Camera cam)
        {
            bool on = tier >= 2 && G.Stage.View == View.Work && G.Glass != null && G.Glass.HotRadius > 0 && G.Stage.Shown <= Place.Square; if (!on) { dof.mode.Override(DepthOfFieldMode.Off); return; }
            float d = Mathf.Max(.1f, Vector3.Distance(cam.transform.position, G.Glass.HotCentre)); dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(d * 2.2f); dof.gaussianEnd.Override(d * 9); dof.gaussianMaxRadius.Override(.75f); dof.highQualitySampling.Override(tier >= 3);
        }

        public Texture2D Capture(int w, int h)
        {
            var cam = G.Stage?.Cam; if (!cam) return null; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var was = cam.targetTexture; var act = RenderTexture.active; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = act; cam.targetTexture = was; RenderTexture.ReleaseTemporary(rt); return t;
        }
    }
}
