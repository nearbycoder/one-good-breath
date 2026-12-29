using System;
using System.Collections.Generic;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>Small meshes and materials the stage makes for itself: wire, rope, beams of light, the dark between two places.</summary>
    public static class StageKit
    {
        static readonly Dictionary<string, Material> mats = new(); static Mesh wire, quad; static readonly HashSet<string> missing = new();
        public static readonly int Amount = Shader.PropertyToID("_Amount"), Tint = Shader.PropertyToID("_Tint"), Flow = Shader.PropertyToID("_Flow"), Fall = Shader.PropertyToID("_Fall"), Soft = Shader.PropertyToID("_Soft");
        public static Material Mat(string file) { if (mats.TryGetValue(file, out var m) && m) return m; var s = Resources.Load<Shader>(file); if (!s) { if (missing.Add(file)) Debug.LogWarning("stage: no shader " + file); s = Shader.Find("Sprites/Default"); } return mats[file] = new Material(s) { hideFlags = HideFlags.DontSave }; }
        public static Material Fresh(string file) => new(Mat(file)) { hideFlags = HideFlags.DontSave };
        public static GameObject Model(string name, Transform parent)
        {
            GameObject g = null; try { g = G.Gfx?.Model(name, parent); } catch (Exception e) { if (missing.Add(name)) Debug.LogWarning("stage: " + name + ": " + e.Message); return null; }
            if (!g && missing.Add(name)) Debug.Log("stage: waiting for model " + name); return g;
        }
        public static GameObject Mesh(string name, Transform parent, Mesh m, Material mat) { var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; return g; }
        /// <summary>A pipe through points. U goes round, V goes along.</summary>
        public static Mesh Tube(Vector3[] p, float[] r, int sides)
        {
            int n = p.Length; var v = new Vector3[n * (sides + 1)]; var nn = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var ix = new int[(n - 1) * sides * 6]; Vector3 side = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var d = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; side = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized : Vector3.ProjectOnPlane(side, d).normalized; var b = Vector3.Cross(d, side);
                for (int k = 0; k <= sides; k++) { float a = k * Mathf.PI * 2 / sides; var o = side * Mathf.Cos(a) + b * Mathf.Sin(a); int q = i * (sides + 1) + k; v[q] = p[i] + o * r[i]; nn[q] = o; uv[q] = new Vector2(k / (float)sides, i / (n - 1f)); }
            }
            int t = 0; for (int i = 0; i < n - 1; i++) for (int k = 0; k < sides; k++) { int a = i * (sides + 1) + k, b = a + sides + 1; ix[t++] = a; ix[t++] = a + 1; ix[t++] = b; ix[t++] = b; ix[t++] = a + 1; ix[t++] = b + 1; }
            var m = new Mesh { name = "stage tube", hideFlags = HideFlags.DontSave }; if (v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.vertices = v; m.normals = nn; m.uv = uv; m.triangles = ix; m.RecalculateBounds(); return m;
        }
        /// <summary>One metre of wire hanging down from its origin. Scale Y for length, X and Z for thickness (it is 1 m thick).</summary>
        public static Mesh Wire { get { if (!wire) wire = Dress(Tube(new[] { Vector3.zero, Vector3.down }, new[] { .5f, .5f }, 5), 6, new Color32(40, 34, 30, 200)); return wire; } }
        /// <summary>Gives a home-made mesh what the world shader wants to know: which material, and the paint on it.</summary>
        public static Mesh Dress(Mesh m, int layer, Color32 dye) { int n = m.vertexCount; var c = new Color32[n]; var u = new List<Vector4>(n); for (int i = 0; i < n; i++) { c[i] = dye; u.Add(new Vector4(layer / 255f, .9f, .3f, 0)); } m.colors32 = c; m.SetUVs(0, u); return m; }
        public static Material World => G.Gfx?.World ? G.Gfx.World : Mat("OGBBeam");
        public static Mesh Cone(float r0, float r1, float len) { const int N = 9; var p = new Vector3[N]; var r = new float[N]; for (int i = 0; i < N; i++) { float t = i / (N - 1f); p[i] = Vector3.forward * (t * len); r[i] = Mathf.Lerp(r0, r1, t); } return Tube(p, r, 20); }
        public static Mesh Quad { get { if (!quad) { quad = new Mesh { name = "stage quad", hideFlags = HideFlags.DontSave, vertices = new[] { new Vector3(-1, -1), new Vector3(3, -1), new Vector3(-1, 3) }, triangles = new[] { 0, 1, 2 } }; quad.bounds = new Bounds(Vector3.zero, Vector3.one * 99999); } return quad; } }
        /// <summary>A number in 0..1 that always goes with this i.</summary>
        public static float Rnd(int i, int s = 0) { uint h = (uint)(i * 374761393 + s * 668265263 + 1013904223); h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xffff) / 65536f; }
        public static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        public static float Toward(float a, float b, float rate, float dt) => b + (a - b) * Mathf.Exp(-rate * dt);
        public static Color Hdr(int rgb, float k) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear * k;
    }

    /// <summary>One place: its models, lamps, people, hooks and pictures. Built the first time it is shown, asleep the rest of the time.</summary>
    public abstract class StageSet
    {
        public const int HookN = 24;
        protected readonly Stage S; public readonly Transform Root; public Transform Lip, Tray, PipeRoot; public readonly Transform[] Hooks = new Transform[HookN]; public bool Dressed, On; public float Lit = -1, Unit;
        /// <summary>The usual blob unit here, the length of the pipe as drawn, and where the eye goes in the Work view.</summary>
        protected float PipeLen = 1; protected float T;
        protected StageSet(Stage s, string name) { S = s; Root = new GameObject("set " + name).transform; Root.SetParent(s.Root, false); Lip = Spot("lip", Vector3.zero); Tray = Spot("tray", Vector3.zero); Layout(); if (Unit <= 0) Unit = UnitOf(default); Root.gameObject.SetActive(false); }
        protected abstract void Layout(); protected abstract void Dress(); public abstract float UnitOf(Kind k); public abstract Shot View(View v);
        protected virtual void Live(float dt) { } public virtual void Heard(in Ev e) { }
        /// <summary>The mirror: wet floor, puddles, sea or frost.</summary>
        public float WaterY = 0; public Bounds WaterArea; public bool Wet = true;
        /// <summary>Where embers and steam come from, if this place has a furnace or a bucket.</summary>
        public Vector3? Hearth, Pail;
        /// <summary>Which place's air this is (the wall borrows the workshop's).</summary>
        public Place Air;

        // ------------------------------------------------------------------ putting things down
        protected Transform Spot(string name, Vector3 p, Transform parent = null) { var t = new GameObject(name).transform; t.SetParent(parent ? parent : Root, false); t.localPosition = p; return t; }
        protected GameObject Put(string model, float x, float y, float z, float yaw = 0, float k = 1, Transform parent = null) => Put(model, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), Vector3.one * k, parent);
        protected GameObject Put(string model, Vector3 p, Quaternion q, Vector3 k, Transform parent = null) { var g = StageKit.Model(model, parent ? parent : Root); if (!g) return null; var t = g.transform; t.localPosition = p; t.localRotation = q; t.localScale = k; return g; }
        protected static Transform Node(GameObject g, string name) { if (!g) return null; var ts = g.GetComponentsInChildren<Transform>(true); foreach (var t in ts) if (t.name == name) return t; return null; }

        /// <summary>Something that moves a little for ever: a boat, a float, a hanging chain.</summary>
        struct Sway { public Transform T; public Vector3 P, Bob, Rock; public Quaternion Q; public float F, S; }
        readonly List<Sway> sways = new();
        protected GameObject Rock(GameObject g, Vector3 bob, Vector3 rock, float freq) { if (g) sways.Add(new Sway { T = g.transform, P = g.transform.localPosition, Q = g.transform.localRotation, Bob = bob, Rock = rock, F = freq, S = sways.Count * 1.73f }); return g; }

        // ------------------------------------------------------------------ lamps and windows
        /// <summary>A lamp that is lit when the place has earned it. With a model it also lights the model's own glow.</summary>
        public sealed class Lamp { public Vector3 P; public Color C; public float R, At, Lit, Flick, S; public int Id = -1; public Transform On; public GameObject Glow; public bool Out; public float Boost = 1; float shown = -1; public void Shine() { if (Glow && Mathf.Abs(Lit - shown) > .004f) { shown = Lit; StageKnow.SetLit(Glow, Lit); } } public void Forget() => shown = -1; }
        protected readonly List<Lamp> lamps = new();
        protected Lamp Light(Vector3 p, Color c, float radius, float at = -1, float flick = .08f, GameObject glow = null, Transform on = null) { var l = new Lamp { P = p, C = c, R = radius, At = at, Flick = flick, Glow = glow, On = on, S = lamps.Count * 3.1f }; lamps.Add(l); return l; }
        /// <summary>Windows and glows without a light of their own: they come on at a level.</summary>
        sealed class Pane { public GameObject G; public float At, Lit, Shown = -1; }
        readonly List<Pane> panes = new();
        protected GameObject Pane_(GameObject g, float at) { if (g) panes.Add(new Pane { G = g, At = at }); return g; }
        bool lampsOn;
        void LampsOn(bool on)
        {
            if (on == lampsOn) return; lampsOn = on; foreach (var l in lamps) { if (on && G.Gfx != null) l.Id = G.Gfx.AddLamp(l.P, Color.black, l.R); else if (!on && G.Gfx != null && l.Id >= 0) { G.Gfx.RemoveLamp(l.Id); l.Id = -1; } l.Forget(); }
        }
        /// <summary>Lamps keep burning for a while after they are asked to stop: the lantern catches, gutters and settles.</summary>
        static float Catch(float x) => x <= 0 ? 0 : x >= 1 ? 1 : Mathf.Clamp01(x * x * (1.9f - .9f * x) + Mathf.Sin(x * 31) * .28f * (1 - x) * x * 2);
        /// <summary>For the finale: every lamp brighter by this much.</summary>
        public float Glow = 1;
        void Lamps(float dt)
        {
            foreach (var l in lamps)
            {
                float want = !l.Out && Lit >= l.At ? 1 : 0; l.Lit = Mathf.MoveTowards(l.Lit, want, dt / 1.1f); l.Shine(); if (l.Id < 0 || G.Gfx == null) continue;
                float f = l.Flick <= 0 ? 1 : 1 + l.Flick * (Mathf.Sin(T * 7.3f + l.S) * .4f + Mathf.Sin(T * 12.7f + l.S * 2.1f) * .3f + Mathf.Sin(T * 3.1f + l.S * .7f) * .3f); G.Gfx.SetLamp(l.Id, l.On ? l.On.position : l.P, l.C * (Catch(l.Lit) * f * l.Boost * Glow), l.R);
            }
            foreach (var p in panes) { p.Lit = Mathf.MoveTowards(p.Lit, Lit >= p.At ? 1 : 0, dt / .9f); float v = Catch(p.Lit); if (Mathf.Abs(v - p.Shown) > .004f) { p.Shown = v; StageKnow.SetLit(p.G, v); } }
        }

        // ------------------------------------------------------------------ rope, wire, hooks
        protected static Vector3 Sag(Vector3 a, Vector3 b, float sag, float t) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t));
        protected void Rope(Vector3 a, Vector3 b, float sag, float r, int n = 20) { var p = new Vector3[n + 1]; var w = new float[n + 1]; for (int i = 0; i <= n; i++) { p[i] = Sag(a, b, sag, i / (float)n); w[i] = r; } StageKit.Mesh("rope", Root, StageKit.Dress(StageKit.Tube(p, w, 5), 11, new Color32(74, 58, 40, 235)), StageKit.World); }
        readonly List<(Transform hook, float len, float thick)> wires = new();
        /// <summary>A hook with its own wire up to whatever it hangs from.</summary>
        protected void Hang(int i, Vector3 p, float wire, float thick) { var h = Hooks[i] = Spot("hook " + i, p); h.localRotation = Quaternion.Euler(0, StageKit.Rnd(i, 5) * 360, 0); if (wire > 0) wires.Add((h, wire, thick)); }
        /// <summary>A wire with nothing on it yet: from its top end down.</summary>
        protected void Wire(Vector3 top, float len, float thick) { var g = StageKit.Mesh("wire", Root, StageKit.Wire, StageKit.World); g.transform.localPosition = top; g.transform.localScale = new Vector3(thick, len, thick); }
        void Wires() { foreach (var (h, len, th) in wires) { var g = StageKit.Mesh("wire", Root, StageKit.Wire, StageKit.World); g.transform.localPosition = h.localPosition + Vector3.up * len; g.transform.localScale = new Vector3(th, len, th); } wires.Clear(); }

        // ------------------------------------------------------------------ dark things close to the eye
        struct Near { public Transform T; public Vector3 V; public Quaternion Q; public float K; }
        readonly List<Near> near = new(); float nearAspect = -1, nearDist;
        /// <summary>Foreground for the Work view: x, y in the picture (-1..1), depth as a share of the way to the glass, size as a share of the picture's height there.</summary>
        protected void Fore(string model, float x, float y, float depth, float size, Vector3 turn) { var g = StageKit.Model(model, Root); if (!g) return; near.Add(new Near { T = g.transform, V = new Vector3(x, y, depth), Q = Quaternion.Euler(turn), K = size / Mathf.Max(.01f, Size(g)) }); }
        protected static float Size(GameObject g) { if (!Box(g, out var b)) return 1; return Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); }
        /// <summary>The box round a model in its own metres (before it was scaled or moved).</summary>
        public static bool Box(GameObject g, out Bounds b)
        {
            b = default; bool any = false; if (!g) return false; var inv = g.transform.worldToLocalMatrix;
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) { if (!f.sharedMesh) continue; var m = inv * f.transform.localToWorldMatrix; var s = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = m.MultiplyPoint3x4(s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p); } } return any;
        }
        void Nears()
        {
            var s = View(OGB.View.Work); float a = S.Rig.Aspect; Rig.Solve(s, a, out var p, out var l, out var f, out var d); if (Mathf.Abs(a - nearAspect) < .003f && Mathf.Abs(d - nearDist) < .01f * d) return; nearAspect = a; nearDist = d; var q = Quaternion.LookRotation(l - p); float th = Mathf.Tan(f * .5f * Mathf.Deg2Rad);
            foreach (var n in near) { float z = d * n.V.z; n.T.SetPositionAndRotation(p + q * new Vector3(n.V.x * th * a * z, n.V.y * th * z, z), q * n.Q); n.T.localScale = Vector3.one * (n.K * 2 * th * z); }
        }

        // ------------------------------------------------------------------ people
        protected readonly List<Villager> folk = new();
        protected Villager Person(string model, float x, float y, float z, float yaw, float at, int who = -1, Villager.Job job = Villager.Job.Stand, float k = 1, Vector3? from = null) { var v = new Villager(Root, model, new Vector3(x, y, z), yaw, at, who, job, k, from ?? new Vector3(x + Mathf.Sign(x == 0 ? 1 : x) * 3.5f * k, y, z + 1.5f * k)); if (v.Here) folk.Add(v); return v; }
        public void Clap(float how) { foreach (var v in folk) v.Clap(how); }
        /// <summary>For the finale: everybody who has ever been here.</summary>
        public bool Everybody;

        // ------------------------------------------------------------------ the pipe
        Transform pipe; float pipeSign = 1, pipeFat = 1;
        /// <summary>The blowpipe runs from the lip away from the glass. Fatness follows the glass, length follows the place.</summary>
        protected void Pipe() { PipeRoot = Spot("pipe", Vector3.zero, Lip); var g = StageKit.Model("pipe", PipeRoot); if (!g) return; pipe = g.transform; if (Box(g, out var b)) { pipeSign = b.center.y > 0 ? -1 : 1; } if (pipeSign < 0) pipe.localRotation = Quaternion.Euler(180, 0, 0); }
        void TurnPipe() { if (!pipe) return; float k = Mathf.Max(.0001f, Unit / .03f); PipeRoot.localScale = new Vector3(k, PipeLen, k); PipeRoot.localRotation = Quaternion.Euler(0, StageKnow.Angle * Mathf.Rad2Deg, 0); }

        // ------------------------------------------------------------------ life
        HeldTools held; /// <summary>Beyond the harbour the glass is bigger than anything you could hold to it.</summary>
        protected bool Handy = true;
        public void Show(bool on)
        {
            if (on && !Dressed) { Dressed = true; Root.gameObject.SetActive(true); try { Pipe(); Dress(); Wires(); } catch (Exception e) { Debug.LogException(e); } }
            if (on == On) return; On = on; Root.gameObject.SetActive(on); LampsOn(on); if (!on) return; Fx.Furnace = Hearth is { } h ? Root.TransformPoint(h) : null; Fx.Bucket = Pail is { } q ? Root.TransformPoint(q) : null; if (Wet) G.Gfx?.Water(true, Root.position.y + WaterY, WaterArea); else G.Gfx?.Water(false, 0, default); foreach (var v in folk) v.Settle(Lit); foreach (var l in lamps) l.Lit = !l.Out && Lit >= l.At ? 1 : 0; foreach (var p in panes) p.Lit = Lit >= p.At ? 1 : 0;
        }
        public void Frame(float dt, float lit, Vector3 look)
        {
            T += dt; Lit = lit; Unit = StageKit.Toward(Unit, UnitOf(StageKnow.Kind), 5, dt); Lamps(dt); TurnPipe(); if (near.Count > 0) Nears();
            float calm = G.Calm ? .4f : 1; foreach (var s in sways) { float a = T * s.F + s.S; float b = Mathf.Sin(a), c = Mathf.Sin(a * .73f + 1.3f), d = Mathf.Cos(a * .61f); s.T.localPosition = s.P + new Vector3(s.Bob.x * c, s.Bob.y * b, s.Bob.z * d) * calm; s.T.localRotation = s.Q * Quaternion.Euler(new Vector3(s.Rock.x * c, s.Rock.y * d, s.Rock.z * b) * calm); }
            foreach (var v in folk) v.Frame(dt, T, Everybody ? 1 : lit, look); if (Handy) (held ??= new HeldTools(this)).Frame(dt, S.View is OGB.View.Work or OGB.View.Window); Live(dt);
        }
    }
}
