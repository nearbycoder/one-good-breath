using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>
    /// The ending, directed. One breath in beats while the camera walks backwards; light from every place climbs to the glass; then it is let go, and we follow it up,
    /// and follow its light back down through every place to the first marble on the bench. After that the credits, over a valley with all its lamps lit.
    /// </summary>
    public sealed class FinaleShow
    {
        enum Act { Off, Breath, Rise, Home, Marble, Credits }
        readonly Stage S; Act act; float t, beat, rise; Vector3 moon0; int stop; bool creditsDue, turning, leaving; Transform streams; readonly Material[] mats = new Material[5]; Material shaft; Transform ray; Shot from, to; float len;
        static readonly int[] Hue = { 0xFFB05A, 0xFFD27A, 0x6FE3C8, 0xB79CFF, 0xDCE8FF };
        public FinaleShow(Stage s) { S = s; }
        public bool On => act != Act.Off; public Vector3? Gaze { get; private set; } public bool InCredits => act == Act.Credits; public bool Travels => act >= Act.Home; public string Doing => act + (act == Act.Home ? " " + stop : "");
        /// <summary>The rules give the way home this long: from letting go to Aunt Orla.</summary>
        const float Span = GameRules.FinaleRise;
        /// <summary>Seconds since the glass was let go, for whoever wants to time words to the pictures. -1 before that.</summary>
        public float SinceLetGo { get; private set; } = -1; public bool AtMarble => act == Act.Marble;
        public void Stop() { if (act == Act.Off) return; act = Act.Off; Gaze = null; turning = leaving = false; SinceLetGo = -1; if (streams) streams.gameObject.SetActive(false); if (ray) ray.gameObject.SetActive(false); for (int i = 0; i < 5; i++) { S.Set((Place)i).Everybody = false; S.Set((Place)i).Glow = 1; } }
        /// <summary>By the time we fly home every place is as bright as it can be.</summary>
        public float LitFor(StageSet s, float usual) => act >= Act.Rise ? 1 : usual;
        public void Heard(in Ev e)
        {
            switch (e.Type)
            {
                case EvType.FinaleBegin: Begin(); break;
                case EvType.FinaleBeat: if (act == Act.Off) Begin(); S.Showing?.Clap(.9f); G.Shake(.18f + .02f * e.A); break;
                case EvType.FinaleReady: beat = Mathf.Max(beat, 7); break;
                case EvType.FinaleLetGo: if (act == Act.Off) Begin(); act = Act.Rise; t = 0; SinceLetGo = 0; moon0 = G.Glass != null && G.Glass.HotRadius > 0 ? G.Glass.HotCentre : S.Crater.GlassAt + Vector3.right * S.Unit; rise = 0; from = S.Rig.Want; G.Shake(.35f); S.Showing?.Clap(5); break;
                case EvType.Credits: creditsDue = true; if (act == Act.Off) { SinceLetGo = 60; ToCredits(); } break;
                case EvType.BlowStart: if (act == Act.Credits && t > 4) Leave(); break;
            }
        }
        void Begin()
        {
            if (S.Shown != Place.Crater || S.Showing != S.Crater) S.Go(Place.Crater, true); act = Act.Breath; t = 0; beat = 0; creditsDue = turning = leaving = false; SinceLetGo = -1; S.Crater.Everybody = true; Build();
        }
        void Build()
        {
            if (streams) { streams.gameObject.SetActive(true); return; } streams = new GameObject("streams").transform; streams.SetParent(S.Root, false);
            // Five rivers of light, one from each place you have been, over the rim and up to the glass.
            for (int i = 0; i < 5; i++) { mats[i] = StageKit.Fresh("OGBBeam"); mats[i].SetColor(StageKit.Tint, StageKit.Hdr(Hue[i], 1.6f)); mats[i].SetFloat(StageKit.Flow, 5 + i); mats[i].SetFloat(StageKit.Fall, 0); mats[i].SetFloat(StageKit.Soft, 1.3f); mats[i].SetFloat(StageKit.Amount, 0); var g = StageKit.Mesh("stream " + (Place)i, streams, River(i), mats[i]); g.transform.localPosition = Vector3.zero; }
            shaft = StageKit.Fresh("OGBBeam"); shaft.SetColor(StageKit.Tint, StageKit.Hdr(0xC9DAFF, .55f)); shaft.SetFloat(StageKit.Fall, 1); shaft.SetFloat(StageKit.Soft, 1.8f); ray = StageKit.Mesh("moonlight", S.Root, StageKit.Cone(.25f, .62f, 1), shaft).transform; ray.gameObject.SetActive(false);
        }
        static Mesh River(int i)
        {
            const int N = 40; var p = new Vector3[N]; var r = new float[N]; float side = i switch { 0 => -1.25f, 1 => 1.1f, 2 => -.75f, 3 => .62f, _ => -.1f }; var a = new Vector3(side * 190, -4, 150 - Mathf.Abs(side) * 60); var c = new Vector3(side * 105, 118 + i * 9, 60); var b = new Vector3(-4 + 17 + side * 9, 34 + 6 - Mathf.Abs(side) * 5, 6);
            for (int k = 0; k < N; k++) { float u = k / (N - 1f), v = 1 - u; p[k] = a * (v * v) + c * (2 * u * v) + b * (u * u) + new Vector3(Mathf.Sin(u * 11 + i * 2) * 2.4f, Mathf.Cos(u * 9 + i) * 2.4f, Mathf.Sin(u * 7 + i * 3) * 3) * Mathf.Sin(u * Mathf.PI); r[k] = Mathf.Lerp(2.6f, .8f, u); } return StageKit.Tube(p, r, 10);
        }

        public void Frame(float dt)
        {
            t += dt; if (SinceLetGo >= 0) SinceLetGo += dt; var F = StageKnow.Finale; Gaze = null; if (ray && ray.gameObject.activeSelf && act != Act.Home && act != Act.Marble) ray.gameObject.SetActive(false);
            switch (act)
            {
                case Act.Breath:
                {
                    float want = F != null && F.On ? Mathf.Max(F.Beat, F.Progress * 8) : beat; beat = StageKit.Toward(beat, want, .55f, dt); S.Rig.Stiff = 1.5f; S.Rig.Want = S.Crater.Finale(beat); Hold(S.Rig.Want);
                    for (int i = 0; i < 5; i++) mats[i].SetFloat(StageKit.Amount, StageKit.Ease((beat - 2.6f - i * .75f) / .9f) * (.55f + .45f * StageKnow.Blow)); S.Crater.Glow = 1 + .07f * beat; break;
                }
                case Act.Rise:
                {   // it does not fall
                    rise = .55f * Mathf.Pow(Mathf.Max(0, t - 1.2f), 2); Vector3 at = moon0 + Vector3.up * rise; if (G.Glass != null && G.Glass.HotRadius > 0 && G.Glass.HotCentre.y > moon0.y + 1) at = G.Glass.HotCentre; Gaze = at; for (int i = 0; i < 5; i++) mats[i].SetFloat(StageKit.Amount, Mathf.Clamp01(1 - t * .5f)); S.Rig.Stiff = 1.3f;
                    var s = from; float e = StageKit.Ease((t - .4f) / (Span * .34f)); s.Look = Vector3.Lerp(from.Look, new Vector3(at.x * .6f, at.y, at.z), e); s.Pitch = Mathf.Lerp(from.Pitch, -26, e); s.W = Mathf.Lerp(from.W, 170, e); s.H = Mathf.Lerp(from.H, 130, e); s.Up = .12f * e; Rig.Solve(from, S.Rig.Aspect, out var p0, out _, out _, out _); S.Rig.Want = Rig.Above(s, p0.y, S.Rig.Aspect); if (t > Span * .42f) Home(0); break;
                }
                case Act.Home:
                {
                    float k = Mathf.Clamp01(t / len); S.Rig.Stiff = 2.2f; S.Rig.Want = Shot.Lerp(from, to, k * (2 - k) * .55f + k * .45f); Moonlight(k); if (!turning && t > len - .35f && stop < 4) { int n = stop + 1; turning = true; S.Dip(() => Home2(n), .35f, .7f, 0, new Color(.20f, .25f, .36f)); } if (stop == 4 && !turning && t > len) { act = Act.Marble; t = 0; } break;
                }
                case Act.Marble: S.Rig.Stiff = 1.2f; S.Rig.Want = S.Bench.First(StageKit.Ease(t / 9)); Moonlight(1); if (creditsDue && t > 7.5f || t > 16) ToCredits(); break;
                case Act.Credits: S.Rig.Stiff = 1; if (S.Showing == S.Hill) S.Rig.Want = S.Hill.Valley(.5f - .5f * Mathf.Cos(t * .035f)); if (t > 6 && (G.Ui == null ? t > 120 : !G.Ui.ModalOpen)) Leave(); break;
            }
        }
        /// <summary>Back to work, asked once: asking again every frame would hold the dark for ever.</summary>
        void Leave() { if (leaving) return; leaving = true; S.Back(); }
        /// <summary>However big the glass has become, it fits.</summary>
        void Hold(Shot s) { if (G.Glass == null || G.Glass.HotRadius <= 0) return; float r = G.Glass.HotRadius; var o = G.Glass.HotCentre - s.Look; float need = (Mathf.Abs(o.y) + r) * 2.3f, wide = (Mathf.Abs(o.x) + r) * 2.2f; float k = Mathf.Max(1, Mathf.Max(need / s.H, wide / s.W)); if (k < 6) { s.W *= k; s.H *= k; s.Look += new Vector3(o.x, o.y, 0) * .3f; S.Rig.Want = s; } }

        // ------------------------------------------------------------------ the way home
        void Home(int n) { act = Act.Home; stop = n; t = 0; len = 1; turning = true; from = to = S.Rig.Want; S.Dip(() => Home2(n), .9f, 1.1f, .1f, new Color(.55f, .62f, .78f)); }
        void Home2(int n)
        {
            turning = false; if (act != Act.Home) return; stop = n; t = 0; var set = S.Set((Place)(4 - n)); set.Everybody = true; StageKnow.Bright = true; var w = set.View(View.Window); from = to = w; len = Span * .125f; if (streams) streams.gameObject.SetActive(false);
            switch (n)
            {
                case 0: from.Look += new Vector3(-20, 10, 0); from.Pitch = 9; to.Look += new Vector3(16, -16, -20); to.W *= .62f; to.H *= .62f; to.Pitch = 5; break;                 // down over the crater
                case 1: from.W *= 1.25f; from.H *= 1.25f; from.Yaw -= 10; to = set.View(View.Away); to.Yaw = 4; break;                                                            // over the hill and its dome
                case 2: from.Yaw += 9; from.W *= 1.1f; from.H *= 1.1f; to.W *= .5f; to.H *= .5f; to.Look = new Vector3(2, 4, 14); break;                                            // across the black water
                case 3: from.Look += Vector3.up * 2.2f; from.Pitch = 11; to.W *= .5f; to.H *= .5f; to.Look = new Vector3(1.2f, 2.0f, 9); to.Pitch = 3; break;                       // up the street to a lit window
                case 4: len = 3.4f; to = S.Bench.First(0); break;                                                                                                                  // in through it
            }
            S.Cut(set, from, 1.04f);
        }
        /// <summary>A slope of moonlight that crosses each place from the right, a little after we do.</summary>
        void Moonlight(float k)
        {
            if (!ray) return; if (!ray.gameObject.activeSelf) ray.gameObject.SetActive(true); Rig.Solve(S.Rig.Want, S.Rig.Aspect, out var p, out var l, out _, out var d); var q = Quaternion.LookRotation(l - p); var a = l + q * new Vector3(d * .55f, d * .75f, d * .5f); var b = l + q * new Vector3(Mathf.Lerp(d * .30f, 0, k), -d * .10f, d * .12f); var v = b - a; ray.SetPositionAndRotation(a, Quaternion.LookRotation(v)); float w = d * .42f; ray.localScale = new Vector3(w, w, v.magnitude * 1.15f); shaft.SetFloat(StageKit.Amount, .75f * StageKit.Ease(k * 2.4f));
        }
        void ToCredits() { Build(); act = Act.Credits; t = 0; leaving = false; StageKnow.Bright = true; if (streams) streams.gameObject.SetActive(false); S.Dip(() => { t = 0; S.Hill.Everybody = true; S.Cut(S.Hill, S.Hill.Valley(0), 1.05f); }, 1.4f, 2.4f, .3f); }
    }
}
