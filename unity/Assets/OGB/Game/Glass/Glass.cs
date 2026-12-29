using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using OGB.Rules;

namespace OGB
{
    /// <summary>Hot glass, the moment it leaves the pipe, finished glass, and the light all of them throw.</summary>
    public sealed class Glass : IGlass
    {
        // ---- what the rest of the game can ask
        public Vector3 HotCentre { get; private set; } public float HotRadius { get; private set; } public Color HotColour { get; private set; }
        /// <summary>The gather being drawn. Labs and tests may put their own here.</summary>
        public static Blob Source; public static Blob Live => Source ?? G.R?.Blob;

        static readonly int IdHeat = Shader.PropertyToID("_Heat"), IdSing = Shader.PropertyToID("_Sing"), IdGlow = Shader.PropertyToID("_Glow"), IdFar = Shader.PropertyToID("_Far"), IdFade = Shader.PropertyToID("_Fade"), IdMix = Shader.PropertyToID("_MixAmt"), IdMixSig = Shader.PropertyToID("_MixSig"), IdHue = Shader.PropertyToID("_Hue"), IdDst = Shader.PropertyToID("_DstB"), IdHero = Shader.PropertyToID("_Hero"), IdSig = Shader.PropertyToID("_Sig"),
            GX = Shader.PropertyToID("_GlX"), GZ = Shader.PropertyToID("_GlZ"), GFire = Shader.PropertyToID("_GlFire"), GWin = Shader.PropertyToID("_GlWin"), GSky = Shader.PropertyToID("_GlSky"), GLow = Shader.PropertyToID("_GlLow"), GLit = Shader.PropertyToID("_GlLit"), GNow = Shader.PropertyToID("_GlNow"), GEnvA = Shader.PropertyToID("_GlEnvAmt"), GEnv = Shader.PropertyToID("_GlEnv"), GHot = Shader.PropertyToID("_GlHot"), GHotC = Shader.PropertyToID("_GlHotC"), GTech = Shader.PropertyToID("_GlTech");

        static Shader shader; static Material hungMat; static Lathe hungLathe; Transform root; Body live; readonly Flight[] flights = new Flight[7]; int nextFlight;
        Vector3 sigNow, mixSig; readonly float[] lastT = new float[Blob.N], sx = new float[Blob.N], sy = new float[Blob.N]; Vector2 jig, jigV; float lastSpin, hue, hueTo, mixNow, sing; Colour lastColour; int lamp = -1; bool refract;
        static readonly List<HungGlass> hung = new(); readonly int[] lampIds = new int[24]; readonly HungGlass[] lampFor = new HungGlass[24]; readonly HungGlass[,] placed = new HungGlass[5, 24]; readonly int[,] coming = new int[5, 24]; float lampDue, syncDue; Place shown; Color fire, win, sky, low; bool lookSet;

        /// <summary>Linear light that glass at temperature t throws on the room. The surface itself is drawn with a gentler curve (OGBGlassBody.hlsl), or it would be a white hole.</summary>
        public static Color Heat(float t) { t = Mathf.Clamp01(t); float i = t * t * (2.1f + 9.5f * t * t * t); return new Color(i, i * (.024f + .49f * t * t), i * (.001f + .30f * t * t * t * t), 1); }
        public static Vector3 Sigma(Colour c) => c switch { Colour.Clear => new(.13f, .045f, .075f), Colour.Amber => new(.10f, .80f, 3.0f), Colour.Sea => new(2.5f, .36f, .62f), Colour.Cobalt => new(2.5f, 1.35f, .05f), Colour.Ruby => new(.16f, 3.6f, 2.7f), Colour.Vaseline => new(.80f, .10f, 2.6f), _ => new(.10f, .20f, .34f) };
        /// <summary>The colour light has after passing through this glass: what it throws on the floor.</summary>
        public static Color Tint(Colour c) { var s = Sigma(c); if (c == Colour.Moon) return new Color(.72f, .82f, 1f); if (c == Colour.Vaseline) return new Color(.55f, 1f, .16f); return new Color(Mathf.Exp(-s.x * 1.1f), Mathf.Exp(-s.y * 1.1f), Mathf.Exp(-s.z * 1.1f)); }

        /// <summary>One lathe, its object and its own material. Used for the gather and for pieces in the air.</summary>
        public sealed class Body
        {
            public readonly Lathe L; public readonly GameObject Go; public readonly Material M; public readonly Transform T; readonly MeshRenderer mr;
            public Body(int rings, int segs, string name, Transform parent, bool refract)
            {
                Load(); L = new Lathe(rings, segs, name); Go = new GameObject(name); T = Go.transform; T.SetParent(parent, false); Go.AddComponent<MeshFilter>().sharedMesh = L.Mesh; mr = Go.AddComponent<MeshRenderer>(); M = new Material(shader) { hideFlags = HideFlags.DontSave, renderQueue = 3010 }; M.SetFloat(IdDst, refract ? 0 : 5); M.SetFloat(IdHero, 1); Quiet(mr); mr.sharedMaterial = M; Go.SetActive(false);
            }
            public void Refract(bool on) => M.SetFloat(IdDst, on ? 0 : 5);
            /// <summary>Stands the glass on the end of a pipe: +Y along the pipe, +Z as close to world up as it goes (that is the direction slump is measured in).</summary>
            public static Quaternion Frame(Vector3 axis) { var z = Vector3.up - axis * Vector3.Dot(Vector3.up, axis); if (z.sqrMagnitude < .001f) z = Vector3.forward; return Quaternion.LookRotation(z.normalized, axis); }
        }
        static void Quiet(MeshRenderer mr) { mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; }
        static void Load() { if (!shader) { shader = Resources.Load<Shader>("OGBGlass"); if (!shader) shader = Shader.Find("OGB/Glass"); } if (!hungMat && shader) { hungMat = new Material(shader) { hideFlags = HideFlags.DontSave, renderQueue = 3000 }; hungMat.SetFloat(IdDst, 5); hungMat.SetFloat(IdHero, 0); hungMat.SetFloat(IdHeat, 0); } }

        public void Init()
        {
            if (root) return; Load(); if (!shader) { Debug.LogError("Glass: no shader"); return; } hung.Clear(); root = new GameObject("Glass").transform; refract = CanRefract(); Main.Fresh += Forget; live = new Body(64, 72, "gather", root, refract); for (int i = 0; i < flights.Length; i++) flights[i] = new Flight(new Body(40, 48, "piece in the air " + i, root, refract)); for (int i = 0; i < 24; i++) lampIds[i] = -1;
            var env = Resources.Load<Texture2D>("Tex/env_studio"); if (env) { Shader.SetGlobalTexture(GEnv, env); Shader.SetGlobalFloat(GEnvA, .8f); } else { Shader.SetGlobalTexture(GEnv, Texture2D.blackTexture); Shader.SetGlobalFloat(GEnvA, 0); } Studio(1, Camera.main);
        }
        static bool CanRefract() { var a = UniversalRenderPipeline.asset; return a && a.supportsCameraOpaqueTexture && (G.Gfx == null || G.Gfx.Tier > 0); }

        /// <summary>The room the glass reflects, by place: warm fire on one side, cold window on the other.</summary>
        public void Studio(float k, Camera cam)
        {
            Color f, w, s, l; switch (G.Stage != null ? G.Stage.Shown : Place.Bench)
            {
                case Place.Square: f = new(7f, 3.3f, 1.05f); w = new(1.5f, 1.9f, 3.9f); s = new(.012f, .015f, .034f); l = new(.035f, .022f, .014f); break;
                case Place.Harbour: f = new(7.4f, 3.7f, .85f); w = new(1.3f, 2.7f, 3.1f); s = new(.008f, .020f, .026f); l = new(.012f, .020f, .020f); break;
                case Place.Observatory: f = new(5.4f, 3.1f, 1.5f); w = new(2.7f, 2.6f, 4.4f); s = new(.020f, .018f, .036f); l = new(.022f, .020f, .026f); break;
                case Place.Crater: f = new(5.2f, 3.2f, 1.7f); w = new(4.1f, 3.9f, 3.6f); s = new(.026f, .026f, .030f); l = new(.040f, .038f, .036f); break;
                default: f = new(9f, 3.1f, .70f); w = new(1.7f, 2.4f, 4.2f); s = new(.010f, .012f, .020f); l = new(.034f, .015f, .007f); break;
            }
            if (!lookSet) { k = 1; lookSet = true; } fire = Color.Lerp(fire, f, k); win = Color.Lerp(win, w, k); sky = Color.Lerp(sky, s, k); low = Color.Lerp(low, l, k); float fl = 1 + .07f * Mathf.Sin(G.Now * 9.1f) * Mathf.Sin(G.Now * 5.3f) + .03f * Mathf.Sin(G.Now * 23);
            Shader.SetGlobalVector(GFire, fire * fl); Shader.SetGlobalVector(GWin, win); Shader.SetGlobalVector(GSky, sky); Shader.SetGlobalVector(GLow, low); Vector3 z = cam ? cam.transform.forward : Vector3.forward; z.y = 0; z = z.sqrMagnitude < .01f ? Vector3.forward : z.normalized; Shader.SetGlobalVector(GZ, z); Shader.SetGlobalVector(GX, new Vector3(z.z, 0, -z.x)); var x = G.Gfx; Shader.SetGlobalVector(GTech, new Vector4(x == null || x.Tech(9) ? 1 : 0, x == null || x.Tech(6) ? 1 : 0, x == null || x.Tech(1) ? 1 : 0, 0)); Shader.SetGlobalFloat(GNow, G.Now); Shader.SetGlobalFloat(GLit, G.Stage != null ? G.Stage.Lit : 1);
        }

        public void On(in Ev e)
        {
            if (!root) return;
            switch (e.Type)
            {
                case EvType.Gathered: jigV += new Vector2(.3f, -.9f); break;
                case EvType.BlowStart: jigV += new Vector2(0, .8f); break;
                case EvType.BlowStop: jigV += new Vector2(0, -.6f); break;
                case EvType.LetGo: if (e.P != null) LetGo(e.P, e.A == 1); break;
                case EvType.Burst: if (e.P != null) Pop(e.P); break;
                case EvType.Hung: if (e.P != null) Hang(e.P, (Place)e.A, e.B); break;
                case EvType.FinaleBegin: hueTo = 0; break;
                case EvType.FinaleBeat: hueTo = Mathf.Clamp01((e.A - 1) / 5f); G.Fx?.Burst("ring", HotCentre, new Color(1.6f, 1.3f, .9f), HotRadius, 1); break;
                case EvType.FinaleLetGo: LetMoonGo(); break;
                case EvType.PlaceOpened: case EvType.Remelted: for (int i = 0; i < flights.Length; i++) flights[i].End(); break;
            }
        }

        /// <summary>Another game was loaded or begun. Its pieces count from 1 as well, so nothing that hangs or flies may stay.</summary>
        void Forget() { for (int i = 0; i < flights.Length; i++) flights[i].Drop(); for (int p = 0; p < 5; p++) for (int i = 0; i < 24; i++) { if (placed[p, i]) UnityEngine.Object.Destroy(placed[p, i].gameObject); placed[p, i] = null; coming[p, i] = 0; } hue = hueTo = 0; syncDue = 0; G.HitStop = 0; }

        // ---- every frame
        public void Frame(float dt)
        {
            if (!root) return; if (G.HitStop > 0) { G.HitStop -= dt; dt = 0; } dt = Mathf.Min(dt, .1f); var cam = G.Stage?.Cam; if (!cam) cam = Camera.main; bool r = CanRefract(); if (r != refract) { refract = r; live.Refract(r); for (int i = 0; i < flights.Length; i++) flights[i].B.Refract(r); }
            Studio(1 - Mathf.Exp(-dt * 1.5f), cam); hue = Mathf.MoveTowards(hue, hueTo, dt * .25f); var pl = G.Stage != null ? G.Stage.Shown : Place.Bench; if (pl != shown) { shown = pl; for (int i = 0; i < flights.Length; i++) flights[i].End(); } DrawLive(dt, cam); for (int i = 0; i < flights.Length; i++) if (flights[i].On) flights[i].Frame(dt, this); Sync(dt); Swing(dt, cam);
        }

        void DrawLive(float dt, Camera cam)
        {
            var b = Live; var st = G.Stage; var fx = G.Fx as Fx; Transform lip = st?.Lip; bool on = b != null && lip && b.Phase != Phase.Done; float widest = 0; if (on) for (int i = 0; i < Blob.N; i++) widest = Mathf.Max(widest, b.R[i]); on &= widest > .02f; if (live.Go.activeSelf != on) live.Go.SetActive(on);
            if (!on) { HotRadius = Mathf.MoveTowards(HotRadius, 0, dt); HotColour = Color.Lerp(HotColour, Color.black, 1 - Mathf.Exp(-dt * 7)); fx?.Halo(false, default, 0, 0, 0, 0, 0, default); sing = 0; }
            else
            {
                float unit = Mathf.Max(st.Unit, .001f); if (b.Life > 1.5f && b.Phase == Phase.Blowing) kindUnit[(int)b.Kind] = unit; float soft = Mathf.Clamp01(b.Heat * 1.5f); Vector3 axis = lip.up;
                // Hot glass wobbles: a spring at the tip, kicked by every change of mind of the hand.
                float kick = Mathf.Clamp((b.Spin - lastSpin) * .05f, -1, 1); lastSpin = b.Spin; jigV.x += kick; float h = Mathf.Min(dt, .033f), stiff = Mathf.Lerp(420, 130, soft); jigV += (-stiff * jig - Mathf.Lerp(16, 6.5f, soft) * jigV) * h; jig += jigV * h; if (!(jig.sqrMagnitude < 1)) { jig = Vector2.zero; jigV = Vector2.zero; }
                float ny = 1 / Mathf.Max(Mathf.Abs(b.Y[Blob.N - 1]), .1f); for (int i = 0; i < Blob.N; i++) { float a = b.Y[i] * ny; a *= a * soft; sx[i] = b.SX[i] + jig.x * a; sy[i] = b.SY[i] + jig.y * a; lastT[i] = b.T[i]; } lastColour = b.Colour;
                live.L.Fill(b.R, b.Y, b.W, b.T, sx, sy, b.Angle, b.Twist, b.Shape == Shape.Optic ? 1 : 0, 12, b.R[0] * .85f, 0, Look(b.Colour, null, b.Skin, b.Seed, 0));
                float grow = Mathf.SmoothStep(.35f, 1, b.Life * 5); live.T.SetPositionAndRotation(lip.position, Body.Frame(axis)); live.T.localScale = Vector3.one * (unit * grow);
                sing = Mathf.Lerp(sing, Mathf.Clamp01((b.Sing - .35f) / .6f) * (b.Phase == Phase.Finale ? .5f : 1), 1 - Mathf.Exp(-dt * 14)); var m = live.M; m.SetFloat(IdSing, sing); m.SetFloat(IdHero, G.Gfx == null || G.Gfx.Tier > 0 ? 1 : 0); m.SetFloat(IdFar, 1.1f + unit * 7); float ease = b.Life < .15f ? 1 : 1 - Mathf.Exp(-dt * 5); sigNow = Vector3.Lerp(sigNow, Sigma(b.Colour), ease); m.SetVector(IdSig, new Vector4(sigNow.x, sigNow.y, sigNow.z, 1)); if (b.Mix.HasValue) mixSig = Vector3.Lerp(mixSig, Sigma(b.Mix.Value), mixNow < .02f ? 1 : ease); mixNow = Mathf.MoveTowards(mixNow, b.Mix.HasValue ? 1 : 0, dt * 2); m.SetFloat(IdMix, mixNow); m.SetVector(IdMixSig, mixSig); m.SetFloat(IdHue, b.Phase == Phase.Finale ? hue : 0); m.SetFloat(IdGlow, b.Phase == Phase.Finale ? .15f + hue * .5f : 0);
                HotCentre = live.T.TransformPoint(live.L.Middle); HotRadius = live.L.MaxR * unit * grow; Color tint = Tint(b.Colour); var hc = Heat(b.Heat); HotColour = hc * .8f + tint * (.10f + (b.Colour is Colour.Vaseline or Colour.Moon ? .35f : .06f) + sing * .35f + (b.Phase == Phase.Finale ? hue * 1.6f : 0));
                // the halo stands off the silhouette: half the longer side of the bulge, not only its radius
                float reach = Mathf.Max(live.L.MaxR, (live.L.High - Mathf.Max(live.L.Low, 0)) * .5f) * unit; fx?.Halo(b.Phase == Phase.Blowing || b.Phase == Phase.Ready && b.Sing > .3f, HotCentre, Mathf.Lerp(HotRadius, reach, .5f), b.Sing, b.SingLow, b.SingHigh, b.SingBurst, tint);
            }
            Shader.SetGlobalVector(GHot, new Vector4(HotCentre.x, HotCentre.y, HotCentre.z, Mathf.Max(HotRadius, .0001f))); Shader.SetGlobalVector(GHotC, HotColour * .5f);
            if (G.Gfx == null) return; float u2 = st != null ? st.Unit : .03f; float reach2 = Mathf.Max(1.9f, u2 * Mathf.Lerp(24, 7, Mathf.InverseLerp(.5f, 15, u2)));   /* a moon at the bench's scale would light the crater from rim to rim, all white */ if (lamp < 0) lamp = G.Gfx.AddLamp(HotCentre, HotColour, reach2); else G.Gfx.SetLamp(lamp, HotCentre, HotColour, reach2);
            float bright = b != null && on ? Mathf.Clamp01((HotRadius / u2 - .25f) * 1.4f) * (.45f + .55f * Mathf.Clamp01(1.2f - b.Heat)) : 0; G.Gfx.SetCaustic(HotCentre, Mathf.Max(HotRadius, .001f), Color.Lerp(Tint(lastColour), new Color(1, .45f, .12f), b != null ? Mathf.Clamp01(b.Heat * 1.3f) : 0), bright, b != null ? b.Angle : 0);
        }

        static Vector4 Look(Colour c, Colour? mix, Skin s, uint seed, float lit) => new((float)c + (mix.HasValue ? 8 * ((int)mix.Value + 1) : 0), (float)s, seed % 1000, lit);

        // ---- letting go
        void LetGo(Piece p, bool perfect)
        {
            if (p.Burst) { Pop(p); return; } var st = G.Stage; if (st == null || !st.Lip) return; Transform lip = st.Lip; float u = st.Unit; Vector3 at = lip.position + lip.up * (p.Y[0] * u);
            var f = Take(); f.Launch(p, lip, u, lastT, st.Tray); Color tint = Tint(p.Colour); HitStop(perfect ? .055f : .028f); G.Shake(perfect ? .16f : .07f);
            G.Fx?.Burst("tink", at, new Color(3, 1.8f, .8f), u * .5f, 8); G.Fx?.Burst("spark", at, new Color(5, 2.2f, .7f), u * .5f, perfect ? 22 : 9);
            if (perfect) { G.Fx?.Burst("ring", HotCentre, new Color(2.0f, 1.45f, .65f), Mathf.Max(HotRadius, u * .5f), 1); G.Fx?.Burst("dust", HotCentre, Color.Lerp(tint, new Color(1, .62f, .22f), .65f) * 1.7f, Mathf.Max(HotRadius, u * .5f), 34); }
            G.Fx?.Burst("ring", HotCentre, tint * .4f, Mathf.Max(HotRadius, u * .4f) * .8f, 1);
        }
        static void HitStop(float s) { if (!G.Calm) G.HitStop = Mathf.Max(G.HitStop, s); }
        void Pop(Piece p)
        {
            var st = G.Stage; float u = st != null ? st.Unit : .03f, R = Mathf.Max(HotRadius, u * .6f); Vector3 at = HotRadius > 0 ? HotCentre : st != null ? st.Tray : Vector3.zero; Color tint = Tint(p.Colour), gold = new(1.0f, .66f, .24f); HitStop(.06f); G.Shake(.34f);
            G.Fx?.Burst("hair", at, Color.Lerp(gold, tint, .25f), R, 95); G.Fx?.Burst("shard", at, Color.Lerp(tint, Color.white, .3f), R, 110); G.Fx?.Burst("spark", at, new Color(5, 2.6f, .9f), R, 40); G.Fx?.Burst("dust", at, Color.Lerp(gold, tint, .25f) * 1.7f, R, 60); G.Fx?.Burst("ring", at, new Color(1.5f, 1.1f, .6f), R, 1);
        }
        Flight Take() { for (int i = 0; i < flights.Length; i++) if (!flights[i].On) return flights[i]; int best = 0; float age = -1; for (int i = 0; i < flights.Length; i++) if (flights[i].Age > age) { age = flights[i].Age; best = i; } flights[best].End(); return flights[best]; }
        void Hang(Piece p, Place place, int index)
        {
            syncDue = 0; var st = G.Stage; if (st == null || place != st.Shown || index < 0 || index >= 24) return; var hook = st.Hook(place, index); if (!hook) return;
            for (int i = 0; i < flights.Length; i++) if (flights[i].On && flights[i].P == p) { flights[i].GoTo(hook, place, index); coming[(int)place, index] = p.Id; return; }
        }

        /// <summary>What was blown at the observatory is as big as its door. On the dome and over the beds it hangs smaller, or it would hide both.</summary>
        /// <summary>A moon that hangs with the rest is a small one: at full size it would hide the crater.</summary>
        static float HungUnit(float u) => Mathf.Min(u, 6);
        static float HangSize(Place at, int i) => at == Place.Observatory ? (i % 2 == 1 ? .42f : .55f) : at == Place.Crater ? (i % 3 == 0 ? .48f : .36f) : 1;
        /// <summary>Metres per blob unit of each kind: learned from Stage while that kind is on the pipe, otherwise what Stage used when this was written.</summary>
        static readonly float[] kindUnit = { .023f, .027f, .032f, .036f, .19f, .24f, .5f, .72f, 1.35f, 2.1f, 4.6f, 20f };
        /// <summary>Keeps the hooks of every visible place true to the rules: after a load, a trip to another place, an apprentice's work or a re-melt. At most three new pieces a frame.</summary>
        void Sync(float dt)
        {
            var st = G.Stage; var ru = G.R; if (st == null || ru == null) return; syncDue -= dt; if (syncDue > 0) return; syncDue = .25f; int budget = 3;
            for (int pl = 0; pl < 5; pl++)
            {
                var first = st.Hook((Place)pl, 0); if (!first || !first.gameObject.activeInHierarchy) continue; var list = ru.HungAt((Place)pl); int hooks = Mathf.Min(24, st.HookCount((Place)pl));
                for (int i = 0; i < hooks; i++)
                {
                    var want = i < list.Count ? list[i] : null; var cur = placed[pl, i]; if (want == null) { if (cur) { G.Fx?.Burst("dust", cur.transform.TransformPoint(cur.Middle), cur.Tint * 2, cur.Metres, 12); UnityEngine.Object.Destroy(cur.gameObject); placed[pl, i] = null; } continue; }
                    if (cur && cur.Id == want.Id) continue; if (coming[pl, i] == want.Id && InAir(want.Id)) continue; if (budget-- <= 0) { syncDue = 0; return; } PutAt((Place)pl, i, want);
                }
            }
        }
        bool InAir(int id) { for (int i = 0; i < flights.Length; i++) if (flights[i].On && flights[i].P.Id == id) return true; return false; }
        void PutAt(Place pl, int i, Piece p)
        {
            var hook = G.Stage?.Hook(pl, i); if (!hook) return; if (placed[(int)pl, i]) UnityEngine.Object.Destroy(placed[(int)pl, i].gameObject); coming[(int)pl, i] = 0; var go = Build(p, hook, HungUnit(kindUnit[Mathf.Clamp((int)p.Kind, 0, 11)]) * HangSize(pl, i), true); placed[(int)pl, i] = go.GetComponent<HungGlass>();
        }
        void LetMoonGo()
        {
            var st = G.Stage; if (st == null || !st.Lip) return; var b = Live; if (b == null) return; var p = new Piece { Id = -1, Kind = Kind.Moon, Shape = b.Shape, Skin = b.Skin, Colour = Colour.Moon, Mix = b.Mix, Seed = b.Seed, Twist = b.Twist, Size = 1 }; Array.Copy(b.R, p.R, Blob.N); Array.Copy(b.Y, p.Y, Blob.N); Array.Copy(b.W, p.W, Blob.N);
            var f = Take(); f.Launch(p, st.Lip, st.Unit, lastT, st.Tray); f.Rise(hue); HitStop(.12f); G.Shake(.3f); G.Fx?.Burst("ring", HotCentre, new Color(2, 1.9f, 1.7f), HotRadius, 1); G.Fx?.Burst("dust", HotCentre, new Color(2, 1.9f, 1.6f), HotRadius, 120);
        }

        /// <summary>A piece between the pipe and its place in the world. Pooled; several fly at once.</summary>
        sealed class Flight
        {
            static readonly float[] wx = new float[Blob.N], wy = new float[Blob.N]; public readonly Body B; public Piece P; public bool On; public float Age; Vector3 pos, vel, tray, spinAxis; Quaternion rot, rest; float unit, heat, still, spin, rad, hang, seedF; bool rolls, floats, rise, slid; int bounces; Transform hook; Place hookAt; int slot; float go; Vector3 from; Quaternion fromR; float fade, hueK; int lampId = -1; float tink;
            public Flight(Body b) { B = b; }
            public void Launch(Piece p, Transform lip, float u, float[] T, Vector3 trayAt)
            {
                P = p; On = true; Age = 0; unit = u; tray = trayAt; heat = 1; still = 0; bounces = 0; hook = null; go = -1; fade = 1; rise = false; slid = false; hueK = 0; seedF = (p.Seed % 97) / 97f; tink = .5f; float mean = 0; for (int i = 0; i < T.Length; i++) mean += T[i]; mean /= T.Length;
                float A = G.R != null ? G.R.LastAngle : 0, ca = Mathf.Cos(A), sa = Mathf.Sin(A); for (int i = 0; i < Blob.N; i++) { wx[i] = ca * p.SX[i] - sa * p.SY[i]; wy[i] = sa * p.SX[i] + ca * p.SY[i]; }
                B.L.Fill(p.R, p.Y, p.W, T, wx, wy, A, p.Twist, p.Shape == Shape.Optic ? 1 : 0, 12, 0, mean, Look(p.Colour, p.Mix, p.Skin, p.Seed, 0)); pos = lip.position; rot = Body.Frame(lip.up); rad = B.L.MaxR * u; hang = (B.L.High - B.L.Low) * u;
                rolls = p.Kind is Kind.Marble or Kind.Bead or Kind.Float || p.Shape == Shape.Block && p.Kind == Kind.Bauble; floats = p.Kind is Kind.Moonlet or Kind.Moon || p.Colour == Colour.Moon && p.Kind >= Kind.Bauble; vel = lip.up * u * 1.1f; rest = p.Shape == Shape.Paddle || !rolls ? Quaternion.AngleAxis(p.Seed % 360, Vector3.up) * Quaternion.Euler(180, 0, 0) : rot; spinAxis = Vector3.Cross(Vector3.up, lip.up).normalized; if (spinAxis.sqrMagnitude < .1f) spinAxis = Vector3.right; spin = rolls ? 3.5f : 0;
                B.M.SetFloat(IdHeat, 1); B.M.SetFloat(IdFade, 1); B.M.SetFloat(IdSing, 0); B.M.SetFloat(IdGlow, 0); B.M.SetFloat(IdHue, 0); B.M.SetVector(IdSig, Vector4.zero); B.M.SetFloat(IdMix, 0); B.M.SetFloat(IdFar, 1 + u * 5); B.T.localScale = Vector3.one * u; Put(); B.Go.SetActive(true);
            }
            public void Rise(float h) { rise = true; hueK = h; from = Mid; }
            public void GoTo(Transform h, Place at, int index) { hook = h; hookAt = at; slot = index; }
            public void End() { if (!On) return; On = false; B.Go.SetActive(false); if (hook && P != null && G.Glass is Glass g) g.PutAt(hookAt, slot, P); hook = null; P = null; if (lampId >= 0) { G.Gfx?.RemoveLamp(lampId); lampId = -1; } }
            /// <summary>Ends without going to its hook.</summary>
            public void Drop() { hook = null; End(); }
            Vector3 Mid => pos + rot * B.L.Middle * unit;
            void Put() => B.T.SetPositionAndRotation(pos, rot);

            public void Frame(float dt, Glass g)
            {
                Age += dt; heat *= Mathf.Exp(-dt * (rise ? .25f : 1.5f)); B.M.SetFloat(IdHeat, heat); Vector3 c = B.L.Middle * unit;
                if (rise)
                {   // The new moon does not fall.
                    if (G.Stage != null && G.Stage.Shown == Place.Bench) { g.HotRadius = 0; g.HotColour = Color.black; End(); return; }   // home: a moon this size would drown a room in light
                    Vector3 m0 = from + Vector3.up * (1.1f * Age * Age / (1 + .06f * Age) * unit / 20); rot = Quaternion.AngleAxis(dt * 2.2f, Vector3.up) * rot; pos += m0 - Mid; g.HotCentre = Mid; g.HotRadius = rad; g.HotColour = new Color(1.3f, 1.35f, 1.6f) * Mathf.Min(1, .2f + Age * .1f); B.M.SetFloat(IdGlow, Mathf.Min(1.3f, .3f + Age * .12f)); B.M.SetFloat(IdHue, hueK * Mathf.Clamp01(1 - Age * .05f)); Lamp(Mid, new Color(2.4f, 2.5f, 2.9f) * Mathf.Min(1, .2f + Age * .1f), unit * 60); Put(); if (Age > 120) End(); return;
                }
                if (go >= 0)
                {   // to the hook, in one long arc that arrives with no speed
                    if (!hook) { End(); return; } go += dt / Mathf.Clamp(.65f + .05f * Vector3.Distance(from, hook.position) / unit * .1f, .65f, 1.1f); float k = Mathf.Clamp01(go), e = k * k * (3 - 2 * k), arc = Mathf.Sin(k * Mathf.PI) * unit * 2.2f; var goalR = hook.rotation * Quaternion.Euler(180, 0, 0); rot = Quaternion.Slerp(fromR, goalR, e); pos = Vector3.LerpUnclamped(from, hook.position, e) + Vector3.up * arc; B.T.localScale = Vector3.one * Mathf.Lerp(unit, HungUnit(unit) * HangSize(hookAt, slot), e); Put();
                    if (go >= 1) { G.Sound?.Play("tink", .7f, .9f + .3f * seedF, hook.position); G.Fx?.Burst("tink", hook.position, Tint(P.Colour) * 2, unit * .6f, 10); End(); } return;
                }
                float fall = Fx.Fall(unit);
                if (floats)
                {   // moon glass goes the other way
                    vel.y = Mathf.Lerp(vel.y, unit * 1.5f, 1 - Mathf.Exp(-dt * 1.4f)); vel.x *= Mathf.Exp(-dt * 2); vel.z *= Mathf.Exp(-dt * 2); Vector3 m0 = Mid; rot = Quaternion.Slerp(rot, rest * Quaternion.Euler(8 * Mathf.Sin(Age * 1.7f), 0, 6 * Mathf.Sin(Age * 1.3f)), 1 - Mathf.Exp(-dt * 1.6f)); pos += m0 - Mid + vel * dt; Put(); if (Age > .9f && hook) Depart(); else if (Age > 2.2f) Slide(dt, Vector3.up * .8f); return;
                }
                float low = Low(), floor = tray.y; vel.y -= fall * dt; pos += vel * dt; Vector3 m1 = Mid;
                if (rolls) rot = Quaternion.AngleAxis(spin * Mathf.Rad2Deg * dt, spinAxis) * rot; else rot = Quaternion.Slerp(rot, rest, 1 - Mathf.Exp(-dt * (still > 0 ? 9 : 5))); pos += m1 - Mid; low = Low();
                if (low < floor && vel.y < 0)
                {
                    pos.y += floor - low; float hit = -vel.y / Mathf.Max(fall, .01f); if (hit > .06f && bounces < 4) { vel.y *= rolls ? -.42f : -.26f; bounces++; float v = Mathf.Clamp01(hit * 2.2f); G.Sound?.Play("tink", .25f + .5f * v, 1.25f - .15f * Mathf.Log10(unit * 33 + 1) + .1f * seedF, Mid); if (bounces == 1) { G.Fx?.Burst("tink", new Vector3(Mid.x, floor, Mid.z), Heat(heat * .6f) + Tint(P.Colour), unit, 9); if (unit > .3f) { G.Shake(.12f); G.Fx?.Burst("moon", new Vector3(Mid.x, floor, Mid.z), Color.white * .5f, unit * .8f, 5); } } } else vel.y = 0;
                }
                bool down = low <= floor + unit * .02f; if (down) { still += dt; float d = Mathf.Exp(-dt * (rolls ? 1.1f : 7)); Vector3 to = tray - Mid; to.y = 0; vel.x = vel.x * d + (rolls ? to.x * 3.2f * dt : to.x * 5 * dt); vel.z = vel.z * d + (rolls ? to.z * 3.2f * dt : to.z * 5 * dt); Vector3 flat = new(vel.x, 0, vel.z); if (rolls && flat.sqrMagnitude > 1e-10f) { spinAxis = Vector3.Cross(Vector3.up, flat).normalized; spin = flat.magnitude / Mathf.Max(rad, .001f); } else spin *= d; }
                else { Vector3 to = tray - Mid; vel.x = Mathf.Lerp(vel.x, to.x * 2.4f, 1 - Mathf.Exp(-dt * 5)); vel.z = Mathf.Lerp(vel.z, to.z * 2.4f, 1 - Mathf.Exp(-dt * 5)); }
                Put(); tink -= dt; if (tink < 0 && heat > .05f) { tink = .18f + .5f * UnityEngine.Random.value; G.Fx?.Burst("tink", Mid, Tint(P.Colour), rad, 1); }
                if (hook && still > .28f) Depart(); else if (Age > 1.35f && still > .3f || Age > 3) Slide(dt, Vector3.zero);
            }
            float Low() { Vector3 a = rot * Vector3.up; float half = Mathf.Max(0, (B.L.High - B.L.Low) * unit * .5f - rad); float mid = (pos + a * ((B.L.High + B.L.Low) * .5f * unit)).y; return mid - Mathf.Abs(a.y) * half - rad; }
            void Depart() { go = 0; from = pos; fromR = rot; }
            void Slide(float dt, Vector3 lift)
            {   // sold: off the edge of the picture and into the straw
                if (!slid) { slid = true; still = Mathf.Max(still, .3f); } fade -= dt * 1.5f; var cam = G.Stage?.Cam; Vector3 dir = cam ? cam.transform.right : Vector3.right; dir.y = 0; float k = 1 - fade; pos += (dir.normalized * (14 * k + 1.5f) + lift) * (unit * dt); tray += dir.normalized * ((14 * k + 1.5f) * unit * dt); Put(); if (fade < .3f) B.M.SetFloat(IdFade, Mathf.Max(0, fade / .3f)); if (fade <= 0) End();
            }
            void Lamp(Vector3 at, Color c, float r) { if (G.Gfx == null) return; if (lampId < 0) lampId = G.Gfx.AddLamp(at, c, r); else G.Gfx.SetLamp(lampId, at, c, r); }
        }

        // ---- finished glass
        public GameObject Build(Piece p, Transform parent, float metres, bool lit)
        {
            Load(); var go = new GameObject("piece " + p.Id); var t = go.transform; t.SetParent(parent, false); t.localScale = Vector3.one * metres / Mathf.Max(parent ? parent.lossyScale.x : 1, 1e-4f); hungLathe ??= new Lathe(26, 28, "hung"); hungLathe.Fill(p.R, p.Y, p.W, null, p.SX, p.SY, p.Seed % 628 * .01f, p.Twist, p.Shape == Shape.Optic ? 1 : 0, 12, 0, 0, Look(p.Colour, p.Mix, p.Skin, p.Seed, lit ? 1 : 0)); hungLathe.TurnOver();
            var mesh = UnityEngine.Object.Instantiate(hungLathe.Mesh); mesh.name = go.name; mesh.UploadMeshData(true); go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); Quiet(mr); mr.sharedMaterial = hungMat; var h = go.AddComponent<HungGlass>(); h.Mesh = mesh; h.Id = p.Id; h.Lit = lit; h.Tint = Tint(p.Colour); h.Phase = p.Seed % 100 * .37f; h.Metres = metres; h.Middle = hungLathe.Middle; h.Own = p.Colour is Colour.Vaseline or Colour.Moon ? .5f : 0; h.Rest = t.localRotation; h.Seed = p.Seed % 1000; h.Born = G.Now; h.Scale = t.localScale; hung.Add(h); return go;
        }

        void Swing(float dt, Camera cam)
        {
            float t = G.Now, amp = G.Calm ? .5f : 1.5f; Vector3 eye = cam ? cam.transform.position : Vector3.zero;
            for (int i = hung.Count - 1; i >= 0; i--) { var h = hung[i]; if (!h) { if (h.Mesh) UnityEngine.Object.Destroy(h.Mesh); /* OnDestroy never comes for a piece that was never on show */ hung[i] = hung[^1]; hung.RemoveAt(hung.Count - 1); continue; } if (!h.isActiveAndEnabled) continue; float w = 1.6f / Mathf.Sqrt(Mathf.Max(h.Metres * 8, .3f)); h.transform.localRotation = h.Rest * Quaternion.Euler(amp * Mathf.Sin(t * w + h.Phase), 0, amp * .8f * Mathf.Sin(t * w * .83f + h.Phase * 1.7f)); float age = t - h.Born; if (age < .6f) { float e = 1 - age / .6f; h.transform.localScale = h.Scale * Mathf.Max(.01f, 1 - e * e * e); h.Grown = false; } else if (!h.Grown) { h.Grown = true; h.transform.localScale = h.Scale; } }
            if (G.Gfx == null) return; lampDue -= Time.unscaledDeltaTime; if (lampDue > 0) return; lampDue = .3f; float lit = G.Stage != null ? G.Stage.Lit : 1;
            // The 24 nearest lit pieces are lamps. Small list, simple selection; runs three times a second.
            for (int i = 0; i < hung.Count; i++) { var h = hung[i]; h.Rank = h && h.isActiveAndEnabled && (h.LitAt(lit) > .02f || h.Own > 0) ? (h.transform.position - eye).sqrMagnitude : float.MaxValue; }
            for (int s = 0; s < 24; s++)
            {
                int best = -1; float q = float.MaxValue; for (int i = 0; i < hung.Count; i++) if (hung[i].Rank < q) { q = hung[i].Rank; best = i; } if (best < 0) { if (lampIds[s] >= 0) { G.Gfx.RemoveLamp(lampIds[s]); lampIds[s] = -1; } continue; }
                var h = hung[best]; h.Rank = float.MaxValue; Color c = Color.Lerp(h.Tint, new Color(1, .72f, .42f), .35f) * (h.LitAt(lit) * .9f + h.Own * .4f); Vector3 at = h.transform.TransformPoint(h.Middle); float r = Mathf.Max(h.Metres * 12, .6f); if (lampIds[s] < 0) lampIds[s] = G.Gfx.AddLamp(at, c, r); else G.Gfx.SetLamp(lampIds[s], at, c, r);
            }
        }
    }

    /// <summary>Marks a finished piece in the world: what Glass needs to swing it and to use it as a lamp. Owns its mesh.</summary>
    public sealed class HungGlass : MonoBehaviour { [NonSerialized] public Mesh Mesh; [NonSerialized] public int Id; [NonSerialized] public bool Lit, Grown; [NonSerialized] public Color Tint; [NonSerialized] public float Phase, Metres, Own, Rank, Seed, Born; [NonSerialized] public Vector3 Scale; public float LitAt(float lit) { float th = (Seed * .37f - Mathf.Floor(Seed * .37f)) * .8f, k = Mathf.Clamp01((lit - th) / .06f); return Lit ? k * (.35f + .65f * lit) : 0; } [NonSerialized] public Vector3 Middle; [NonSerialized] public Quaternion Rest; void OnDestroy() { if (Mesh) Destroy(Mesh); } }
}
