using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using OGB.Rules;

namespace OGB
{
    /// <summary>Everything small that flies: sparks, embers, steam, dust in the light, shards, golden angel hair, coins of light, rings.
    /// Six pools, six meshes, six draws. Sizes and speeds are in blob units, so a marble and a moon throw the same party.</summary>
    public sealed class Fx : IFx
    {
        /// <summary>Stage may set these when a place has a furnace mouth or a bucket. Null = none here.</summary>
        public static Vector3? Furnace, Bucket;
        /// <summary>Where the money counter is on the screen (0..1 from the bottom left). Coins of light fly there. The UI may move it.</summary>
        public static Vector2 Counter = new(.08f, .92f);
        /// <summary>Raised when a coin of light reaches the counter, so the UI can give the number a small push.</summary>
        public static event Action CoinLanded;

        const int Dot = 0, Streak = 1, Puff = 2, Shard = 3, Hair = 4, Ring = 5, HairSeg = 9;
        struct Mote { public Vector3 P, V; public Color C; public float Age, Life, Size, Rot, Spin, Drag, Grav, Seed, S; public byte Kind; }  // Kind: 0 plain, 1 coin, 2 ember, 3 dust, 4 growing ring
        [StructLayout(LayoutKind.Sequential)] struct Vtx { public Vector3 P; public Color C; public Vector4 U; }

        /// <summary>One kind of particle: a fixed pool, a mesh, a material.</summary>
        sealed class Pool
        {
            public readonly Mote[] M; public int N; public readonly Mesh Mesh; public readonly Vtx[] V; public readonly int Per; public readonly GameObject Go; readonly MeshRenderer mr; int shown = -1;
            static readonly VertexAttributeDescriptor[] Layout = { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Color, VertexAttributeFormat.Float32, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4) };
            public Pool(int kind, int max, float dst, Transform root, Shader sh, string name)
            {
                M = new Mote[max]; Per = kind == Hair ? HairSeg * 2 : kind == Shard ? 3 : 4; V = new Vtx[max * Per]; int[] ix; int k = 0;
                if (kind == Shard) { ix = new int[max * 3]; for (int i = 0; i < ix.Length; i++) ix[i] = i; }
                else if (kind == Hair) { ix = new int[max * (HairSeg - 1) * 6]; for (int i = 0; i < max; i++) for (int j = 0; j < HairSeg - 1; j++) { int b = i * Per + j * 2; ix[k++] = b; ix[k++] = b + 1; ix[k++] = b + 2; ix[k++] = b + 2; ix[k++] = b + 1; ix[k++] = b + 3; } }
                else { ix = new int[max * 6]; for (int i = 0; i < max; i++) { int b = i * 4; ix[k++] = b; ix[k++] = b + 1; ix[k++] = b + 2; ix[k++] = b + 2; ix[k++] = b + 1; ix[k++] = b + 3; } }
                Mesh = new Mesh { name = "fx " + name, hideFlags = HideFlags.DontSave }; Mesh.MarkDynamic(); Mesh.SetVertexBufferParams(V.Length, Layout); Mesh.SetIndexBufferParams(ix.Length, IndexFormat.UInt32); Mesh.SetIndexBufferData(ix, 0, 0, ix.Length); Mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), (MeshUpdateFlags)15); Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); IxPer = ix.Length / max;
                Go = new GameObject("fx " + name); Go.transform.SetParent(root, false); Go.AddComponent<MeshFilter>().sharedMesh = Mesh; mr = Go.AddComponent<MeshRenderer>(); var m = new Material(sh) { hideFlags = HideFlags.DontSave }; m.SetFloat("_Kind", kind); m.SetFloat("_DstB", dst); if (kind == Ring) { m.SetFloat("_ZT", 8); m.renderQueue += 5; } mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; mr.enabled = false;
            }
            readonly int IxPer;
            public ref Mote Add() { if (N < M.Length) return ref M[N++]; int o = UnityEngine.Random.Range(0, M.Length); return ref M[o]; }
            public void Upload(int count) { if (count > 0) Mesh.SetVertexBufferData(V, 0, 0, count * Per, 0, (MeshUpdateFlags)15); if (count != shown) { Mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * IxPer), (MeshUpdateFlags)15); Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); mr.enabled = count > 0; shown = count; } }
        }

        readonly Pool[] pools = new Pool[6]; Transform root; float emberDue, sparkDue, steamDue, moonDue; Vector3 right = Vector3.right, up = Vector3.up, fwd = Vector3.forward, eye; int dust; uint rnd = 77;
        // The live halo round the glass, set by Glass every frame: centre, radius of the glass, how sung it is.
        Vector3 haloAt; float haloR, haloSing, haloLow = .86f, haloHigh = 1.08f, haloBurst = 1.35f; Color haloC; bool haloOn; float haloFlash;

        float Rnd() { rnd = rnd * 1664525 + 1013904223; return (rnd >> 8) * (1f / 16777216f); }
        float R11() => Rnd() * 2 - 1;
        Vector3 Ball() { for (int i = 0; i < 8; i++) { var q = new Vector3(R11(), R11(), R11()); float m = q.sqrMagnitude; if (m < 1 && m > .01f) return q / Mathf.Sqrt(m); } return Vector3.up; }
        static float Few => G.Gfx == null ? 1 : G.Gfx.Tier switch { 0 => .45f, 1 => .7f, 2 => 1, _ => 1.25f };
        /// <summary>Gravity that feels right at every size: a marble drops smartly, a moon takes its time.</summary>
        public static float Fall(float unit) => 26 * Mathf.Pow(Mathf.Max(unit, .005f), .72f);

        public void Init()
        {
            if (root) return; root = new GameObject("Fx").transform; var sh = Resources.Load<Shader>("OGBFx"); if (!sh) sh = Shader.Find("OGB/Fx"); if (!sh) { Debug.LogError("Fx: no shader"); return; }
            pools[Dot] = new Pool(Dot, 700, 1, root, sh, "dots"); pools[Streak] = new Pool(Streak, 500, 1, root, sh, "sparks"); pools[Puff] = new Pool(Puff, 90, 10, root, sh, "steam"); pools[Shard] = new Pool(Shard, 260, 10, root, sh, "shards"); pools[Hair] = new Pool(Hair, 170, 10, root, sh, "angel hair"); pools[Ring] = new Pool(Ring, 16, 1, root, sh, "rings");
        }

        float Unit => G.Stage != null ? Mathf.Max(G.Stage.Unit, .005f) : .03f;

        public void On(in Ev e)
        {
            switch (e.Type)
            {
                case EvType.Paid: { int who = e.A; if (who == 0 || G.Stage == null) Coins(who == 0 && G.Stage != null ? G.Stage.Tray : Where(), Mathf.Clamp(3 + (int)Math.Log10(Math.Max(e.N, 1)) * 2, 3, 14)); break; }
                case EvType.PersonMade: if (G.Stage != null) Burst("tink", G.Stage.Tray, new Color(1, .75f, .4f), Unit, 3); break;
                case EvType.NewStyle: Burst("dust", Where(), new Color(1, .82f, .5f) * 2, Unit, 40); break;
                case EvType.OrderFilled: Coins(Where(), 12); break;
                case EvType.PlaceOpened: Burst("spark", Where(), new Color(1, .7f, .35f) * 4, Unit * 1.5f, 60); break;
            }
        }
        static Vector3 Where() => G.Glass != null && G.Glass.HotRadius > 0 ? G.Glass.HotCentre : G.Stage != null ? G.Stage.Tray : Vector3.zero;
        void Coins(Vector3 at, int n) => Burst("coin", at, new Color(1.6f, 1.15f, .5f), Unit, n);

        /// <summary>kinds: spark, ember, breath, steam, dust, shard, hair, moon, coin, ring, tink. size = one blob unit in metres.</summary>
        public void Burst(string kind, Vector3 at, Color c, float size, int count)
        {
            if (pools[0] == null) return; float s = Mathf.Max(size, .002f), g = Fall(s); int n = Mathf.Max(1, Mathf.RoundToInt(count * (kind is "coin" or "ring" ? 1 : Few)));
            switch (kind)
            {
                case "ring": { ref var m = ref pools[Ring].Add(); m = new Mote { P = at, C = c, Life = .7f, Size = s, S = s, Kind = 4, Seed = Rnd() }; return; }
                case "steam": case "moon": for (int i = 0; i < n; i++) { ref var m = ref pools[Puff].Add(); var b = Ball(); bool mo = kind == "moon"; m = new Mote { P = at + b * s * .5f, V = (b * (mo ? 1.2f : .35f) + Vector3.up * (mo ? .25f : .9f)) * s, C = mo ? new Color(.95f, .93f, .88f, .5f) * c : new Color(1, 1, 1, .34f) * c, Life = 1.6f + Rnd() * 1.6f, Size = s * (.5f + Rnd() * .6f), S = s, Drag = 1.3f, Grav = mo ? -.04f * g : .02f * g, Rot = Rnd() * 6, Spin = R11() * .5f, Seed = Rnd() }; } if (kind == "moon") Burst("dust", at, new Color(.9f, .9f, .85f), s, n * 2); return;
                case "shard": for (int i = 0; i < n; i++) { ref var m = ref pools[Shard].Add(); var b = Ball(); m = new Mote { P = at + b * s * .85f, V = b * s * (2 + 5 * Rnd()) + Vector3.up * s * 1.5f, C = c, Life = 1.3f + Rnd() * 1.2f, Size = s * (.05f + .17f * Rnd() * Rnd()), S = s, Drag = .9f, Grav = -g * .55f, Rot = Rnd() * 6, Spin = R11() * 14, Seed = Rnd() }; } return;
                case "hair": for (int i = 0; i < n; i++) { ref var m = ref pools[Hair].Add(); var b = Ball(); m = new Mote { P = at + b * s * .7f, V = b * s * (1.5f + 3.5f * Rnd()) + Vector3.up * s * 1.2f, C = c, Life = 3.2f + Rnd() * 3, Size = s * (.5f + 1.0f * Rnd()), S = s, Drag = 2.1f, Grav = -g * .045f, Rot = Rnd() * 6, Spin = R11() * 1.6f, Seed = Rnd() }; } return;
                case "coin": for (int i = 0; i < n; i++) { ref var m = ref pools[Dot].Add(); var b = Ball(); m = new Mote { P = at + b * s * .4f, V = (b * 1.8f + Vector3.up * 1.6f) * s, C = c, Life = .75f + .5f * (i + Rnd()) / n, Size = s * .105f, S = s, Kind = 1, Seed = Rnd() }; } return;
                case "dust": case "tink": for (int i = 0; i < n; i++) { ref var m = ref pools[Dot].Add(); var b = Ball(); float k = kind == "tink" ? .8f : 2.2f; m = new Mote { P = at + b * s * .6f, V = b * s * k * (.4f + Rnd()), C = c, Life = (kind == "tink" ? .35f : 1.2f) + Rnd() * .8f, Size = s * (.03f + .05f * Rnd()), S = s, Drag = 1.8f, Grav = -g * .03f, Seed = Rnd() }; } return;
                case "ember": for (int i = 0; i < n; i++) { ref var m = ref pools[Dot].Add(); var b = Ball(); m = new Mote { P = at + b * s * .3f, V = (b * .7f + Vector3.up * (1.2f + Rnd() * 1.6f)) * s, C = c, Life = 1.2f + Rnd() * 1.8f, Size = s * (.03f + .04f * Rnd()), S = s, Drag = .5f, Grav = .05f * g, Kind = 2, Seed = Rnd() }; } return;
                default: { float k = kind == "breath" ? .8f : 1; for (int i = 0; i < n; i++) { ref var m = ref pools[Streak].Add(); var b = Ball(); m = new Mote { P = at + b * s * (kind == "breath" ? 1.0f : .3f), V = b * s * k * (2 + 7 * Rnd() * Rnd()) + Vector3.up * s, C = c, Life = .35f + Rnd() * .75f, Size = s * .022f, S = s, Drag = 1.2f, Grav = -g * .5f, Seed = Rnd() }; } return; }
            }
        }

        /// <summary>Glass calls this every frame. The ring outside closes on the edge of the glass exactly at Sing = 1.</summary>
        public void Halo(bool on, Vector3 at, float radius, float sing, float low, float high, float burst, Color c) { haloOn = on; haloAt = at; haloR = radius; haloSing = sing; haloLow = low; haloHigh = high; haloBurst = burst; haloC = c; }

        public void Frame(float dt)
        {
            if (pools[0] == null) return; var cam = G.Stage?.Cam; if (!cam) cam = Camera.main; if (!cam) return; var ct = cam.transform; right = ct.right; up = ct.up; fwd = ct.forward; eye = ct.position; if (G.HitStop > 0) dt = 0; dt = Mathf.Min(dt, .1f);
            // On the way home the camera is in a place with another scale: dust as big as the crater's would fill the workshop with light.
            if (G.Stage != null && !G.Stage.Lip) { foreach (var q in pools) { q.N = 0; q.Upload(0); } dust = 0; return; }
            Emit(dt); Dots(dt, cam); Streaks(dt); Puffs(dt); Shards(dt); Hairs(dt); Rings(dt);
        }

        void Emit(float dt)
        {
            float u = Unit, few = Few * (G.Calm ? .5f : 1); var b = Glass.Live; var g = G.Glass;
            if (g != null && b != null && b.Phase is Phase.Blowing or Phase.Finale) { sparkDue += dt * b.Blow * Mathf.Clamp01(b.Heat * 1.6f - .3f) * 26 * few; while (sparkDue > 1) { sparkDue--; Burst("breath", g.HotCentre, new Color(4, 1.7f, .5f), g.HotRadius, 1); } }
            if (Furnace is Vector3 f) { emberDue += dt * 7 * few; while (emberDue > 1) { emberDue--; Burst("ember", f, new Color(3.2f, 1.05f, .22f), .18f, 1); } }
            if (Bucket is Vector3 k) { steamDue += dt * 2.2f; while (steamDue > 1) { steamDue--; Burst("steam", k, Color.white * .7f, .10f, 1); } }
            if (G.Stage != null && G.Stage.Shown == Place.Crater) { moonDue += dt * 1.1f; while (moonDue > 1) { moonDue--; Burst("moon", Where() + new Vector3(R11() * 5, -2.4f, R11() * 4) * u, Color.white * .35f, u * .9f, 1); } }
            // Motes that are always in the air round the glass.
            int want = (int)(110 * few); var d = pools[Dot]; if (dust < want) { dust++; ref var m = ref d.Add(); m = new Mote { Kind = 3, P = Where() + new Vector3(R11() * 6, R11() * 3.5f, R11() * 4) * u, Life = 1e9f, S = u, Seed = Rnd(), C = Color.white }; }
        }

        void Quad(Pool p, int i, Vector3 at, Vector3 x, Vector3 y, Color c, float z, float w) { var v = p.V; int b = i * 4; v[b] = new Vtx { P = at - x - y, C = c, U = new Vector4(0, 0, z, w) }; v[b + 1] = new Vtx { P = at - x + y, C = c, U = new Vector4(0, 1, z, w) }; v[b + 2] = new Vtx { P = at + x - y, C = c, U = new Vector4(1, 0, z, w) }; v[b + 3] = new Vtx { P = at + x + y, C = c, U = new Vector4(1, 1, z, w) }; }

        void Dots(float dt, Camera cam)
        {
            var p = pools[Dot]; var m = p.M; float t = G.Now, u = Unit; Vector3 c0 = Where(); var gl = G.Glass; Color hot = gl != null ? gl.HotColour : Color.black; float hr = gl != null ? Mathf.Max(gl.HotRadius, u * .3f) : u; int draw = 0, alive = 0;
            float depth = Mathf.Max(Vector3.Dot(c0 - eye, fwd), .1f); Vector3 goal = cam.ViewportToWorldPoint(new Vector3(Counter.x, Counter.y, depth * .8f));
            for (int i = 0; i < p.N; i++)
            {
                ref var q = ref m[i]; q.Age += dt; if (q.Age >= q.Life) { if (q.Kind == 1) CoinLanded?.Invoke(); m[i--] = m[--p.N]; continue; }
                float a = q.Age / q.Life, size = q.Size; Color c = q.C;
                if (q.Kind == 1)
                {   // a coin of light: a small hop, then straight home
                    if (a < .28f) { q.P += q.V * dt; q.V *= Mathf.Exp(-4 * dt); } else { float k = 1 - Mathf.Exp(-dt * (2 + 26 * (a - .28f) * (a - .28f) * 3)); k = Mathf.Max(k, dt / Mathf.Max(q.Life - q.Age, dt)); q.P = Vector3.LerpUnclamped(q.P, goal, Mathf.Clamp01(k)); } size *= 1 + .25f * Mathf.Sin(t * 21 + q.Seed * 40); c *= 1.5f;
                }
                else if (q.Kind == 3)
                {   // dust: drifts, wraps round the glass, shows only where there is light
                    alive++;
                    if (q.S != u) { q.S = u; q.P = c0 + new Vector3(R11() * 6, R11() * 3.5f, R11() * 4) * u; } float s = q.Seed * 50; q.P += new Vector3(Mathf.Sin(t * .31f + s), .35f + .5f * Mathf.Sin(t * .23f + s * 2), Mathf.Cos(t * .27f + s * 3)) * (u * .09f * dt); Vector3 o = (q.P - c0) / u; if (o.y > 3.5f) o.y -= 7; if (o.x > 6) o.x -= 12; if (o.x < -6) o.x += 12; if (o.z > 4) o.z -= 8; if (o.z < -4) o.z += 8; q.P = c0 + o * u;
                    float r2 = (q.P - c0).sqrMagnitude / (hr * hr); float near = 1 / (1 + r2 * .35f), tw = .55f + .45f * Mathf.Sin(t * (1 + q.Seed * 2) + s); c = hot * (near * .16f * tw) + new Color(.05f, .07f, .10f) * (tw * .35f); c.a = 1; size = u * (.018f + .022f * q.Seed);
                }
                else { q.V *= Mathf.Exp(-q.Drag * dt); q.V.y += q.Grav * dt; if (q.Kind == 2) { q.V.x += Mathf.Sin(t * 3 + q.Seed * 30) * q.S * dt * 1.6f; c *= .55f + .45f * Mathf.Sin(t * 17 * (.6f + q.Seed) + q.Seed * 60); c = Color.Lerp(c, c * new Color(.8f, .3f, .15f), a); } q.P += q.V * dt; float f = 1 - a; c *= f * f * Mathf.Min(1, a * 12 + .2f) + 0; size *= .6f + .4f * f; }
                if (c.r + c.g + c.b < .004f) continue; c.a = 1; Quad(p, draw++, q.P, right * (size * 2.2f), up * (size * 2.2f), c, q.Seed, a);
            }
            p.Upload(draw); dust = alive;   // counted, because a full pool gives their places away
        }

        void Streaks(float dt)
        {
            var p = pools[Streak]; var m = p.M;
            for (int i = 0; i < p.N; i++) { ref var q = ref m[i]; q.Age += dt; if (q.Age >= q.Life) { m[i--] = m[--p.N]; continue; } q.V *= Mathf.Exp(-q.Drag * dt); q.V.y += q.Grav * dt; q.P += q.V * dt; }
            for (int i = 0; i < p.N; i++) { ref var q = ref m[i]; float a = q.Age / q.Life, f = 1 - a; Color c = q.C * (f * (1.2f - .2f * f)); c.g *= .45f + .55f * f; c.b *= f; c.a = 1; Vector3 d = q.V * .035f; float len = d.magnitude, lo = q.Size * 1.5f; d = len < lo ? (len > 1e-6f ? d * (lo / len) : up * lo) : d; Vector3 x = Vector3.Cross(d, q.P - eye).normalized * q.Size; Quad(p, i, q.P, x, d, c, q.Seed, a); }
            p.Upload(p.N);
        }

        void Puffs(float dt)
        {
            var p = pools[Puff]; var m = p.M;
            for (int i = 0; i < p.N; i++) { ref var q = ref m[i]; q.Age += dt; if (q.Age >= q.Life) { m[i--] = m[--p.N]; continue; } q.V *= Mathf.Exp(-q.Drag * dt); q.V.y += q.Grav * dt; q.P += q.V * dt; q.Rot += q.Spin * dt; }
            for (int i = 0; i < p.N; i++) { ref var q = ref m[i]; float a = q.Age / q.Life; Color c = q.C; c.a *= Mathf.Min(1, a * 5) * (1 - a) * (1 - a); float s = q.Size * (1 + 1.8f * a), co = Mathf.Cos(q.Rot) * s, si = Mathf.Sin(q.Rot) * s; Quad(p, i, q.P, right * co + up * si, up * co - right * si, c, q.Seed, a); }
            p.Upload(p.N);
        }

        void Shards(float dt)
        {
            var p = pools[Shard]; var m = p.M; var v = p.V;
            for (int i = 0; i < p.N; i++) { ref var q = ref m[i]; q.Age += dt; if (q.Age >= q.Life) { m[i--] = m[--p.N]; continue; } q.V *= Mathf.Exp(-q.Drag * dt); q.V.y += q.Grav * dt; q.P += q.V * dt; q.Rot += q.Spin * dt; }
            for (int i = 0; i < p.N; i++)
            {
                ref var q = ref m[i]; float a = q.Age / q.Life, s1 = q.Seed * 6.28f, ca = Mathf.Cos(q.Rot), sa = Mathf.Sin(q.Rot), cb = Mathf.Cos(q.Rot * .7f + s1), sb = Mathf.Sin(q.Rot * .7f + s1); Vector3 x = new Vector3(ca * cb, sb, sa * cb), y = new Vector3(-sa, ca * .3f, ca).normalized, n = Vector3.Cross(x, y); float gl = Mathf.Pow(Mathf.Abs(Vector3.Dot(n, (new Vector3(-.4f, .7f, -.4f) - (q.P - eye).normalized).normalized)), 18);
                Color c = q.C; c.a = Mathf.Min(1, (1 - a) * 3) * .9f; float w = q.Size, l = w * (1.2f + 1.6f * q.Seed); int b = i * 3; v[b] = new Vtx { P = q.P - x * w, C = c, U = new Vector4(0, 0, 0, gl) }; v[b + 1] = new Vtx { P = q.P + x * w * .8f, C = c, U = new Vector4(1, 0, 0, gl) }; v[b + 2] = new Vtx { P = q.P + y * l, C = c, U = new Vector4(0, 1, 0, gl) };
            }
            p.Upload(p.N);
        }

        void Hairs(float dt)
        {
            var p = pools[Hair]; var m = p.M; var v = p.V; float t = G.Now;
            for (int i = 0; i < p.N; i++) { ref var q = ref m[i]; q.Age += dt; if (q.Age >= q.Life) { m[i--] = m[--p.N]; continue; } q.V *= Mathf.Exp(-q.Drag * dt); q.V.y += q.Grav * dt; float s = q.Seed * 40; q.V += new Vector3(Mathf.Sin(t * 1.1f + s), .15f * Mathf.Sin(t * 2.3f + s), Mathf.Cos(t * .9f + s)) * (q.S * 1.3f * dt); q.P += q.V * dt; q.Rot += q.Spin * dt; }
            for (int i = 0; i < p.N; i++)
            {
                ref var q = ref m[i]; float a = q.Age / q.Life, s = q.Seed * 40; Color c = q.C; c.a = Mathf.Min(1, q.Age * 8) * Mathf.Min(1, (1 - a) * 2.2f); Vector3 x = new Vector3(Mathf.Cos(q.Rot), .35f * Mathf.Sin(s), Mathf.Sin(q.Rot)), y = Vector3.Cross(x, new Vector3(Mathf.Sin(s), 1, Mathf.Cos(s))).normalized; float curl = 2.2f + 3.2f * q.Seed, L = q.Size; Vector3 prev = default; int b = i * p.Per;
                for (int j = 0; j < HairSeg; j++)
                {
                    float k = j / (HairSeg - 1f), an = k * curl + .35f * Mathf.Sin(t * 1.7f + s + k * 3), r = L * (.22f + .16f * k); Vector3 at = q.P + x * (L * (k - .5f)) + (y * Mathf.Sin(an) + Vector3.up * (.4f * Mathf.Cos(an * 1.3f))) * r; Vector3 dir = j == 0 ? x : at - prev; Vector3 side = Vector3.Cross(dir, at - eye).normalized * (q.S * .0085f);
                    v[b + j * 2] = new Vtx { P = at - side, C = c, U = new Vector4(0, k, q.Seed, .5f + .5f * Mathf.Sin(an)) }; v[b + j * 2 + 1] = new Vtx { P = at + side, C = c, U = new Vector4(1, k, q.Seed, .5f + .5f * Mathf.Sin(an)) }; prev = at;
                }
            }
            p.Upload(p.N);
        }

        void Rings(float dt)
        {
            var p = pools[Ring]; var m = p.M; int d = 0; bool calm = G.Calm || G.Prefs != null && !G.Prefs.Flashes;
            for (int i = 0; i < p.N; i++) { ref var q = ref m[i]; q.Age += dt; if (q.Age >= q.Life) { m[i--] = m[--p.N]; continue; } float a = q.Age / q.Life, e = 1 - (1 - a) * (1 - a) * (1 - a), R = q.Size * (1 + 2.4f * e), quad = R * 1.35f; Color c = q.C * ((1 - a) * (1 - a) * (calm ? .45f : 1)); c.a = 1; if (d < m.Length) Quad(p, d++, q.P, right * quad, up * quad, c, R / quad, .035f * (1 - a * .6f)); }
            if (haloOn && haloSing > .22f && haloR > 0 && d + 2 <= m.Length)
            {   // The ring closes like a camera shutter. It meets the glass at exactly 1; inside the window it turns solid and gold.
                float s = haloSing, open = s < 1 ? (1 - s) * 1.55f : (1 - s) * .55f, R = haloR * (1.06f + open), show = Mathf.Clamp01((s - .22f) * 3); bool good = s >= haloLow && s <= haloHigh; float late = Mathf.Clamp01((s - haloHigh) / Mathf.Max(haloBurst - haloHigh, .01f)); haloFlash = Mathf.MoveTowards(haloFlash, good ? 1 : 0, dt * 9);
                Color cold = new Color(.55f, .62f, .75f) * .42f, gold = new Color(1.6f, 1.12f, .45f) * 1.7f, danger = new Color(1.7f, .42f, .16f) * (1.1f + (calm ? 0 : .5f * Mathf.Sin(G.Now * 38))); Color c = Color.Lerp(Color.Lerp(cold, danger, late > 0 ? .35f + .65f * late : 0), gold, haloFlash) * show; c.a = 1; float quad = R * 1.25f, w = Mathf.Lerp(.010f, .022f, haloFlash) * haloR / quad; Quad(p, d++, haloAt, right * quad, up * quad, c, R / quad, w);
                // where it is going: a faint seat round the glass
                float seat = haloR * 1.06f, sq = seat * 1.2f; Color c2 = Color.Lerp(new Color(.5f, .55f, .62f) * .16f, gold * .5f, haloFlash) * show; c2.a = 1; Quad(p, d++, haloAt, right * sq, up * sq, c2, seat / sq, .006f);
            }
            else haloFlash = 0;
            p.Upload(d);
        }
    }
}
