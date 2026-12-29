using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using OGB.Rules;

namespace OGB
{
    /// <summary>The places, the cameras and the direction. Shows one place at a time; between two of them the light goes down for a breath and comes up again, with the camera already moving.</summary>
    public sealed class Stage : IStage
    {
        public Camera Cam { get; private set; } public Rig Rig { get; private set; } public Transform Root { get; private set; }
        readonly StageSet[] sets = new StageSet[5]; ToolWall wall; StageSet shown; FinaleShow show;
        Place place; View view; int section; float lit, moodSent = -9; Place moodAt; Material fade; float dark, darkTo, darkIn = .16f, darkOut = .42f, hold; Action atDark; float dolly = 1; string lifted;
        /// <summary>Null while another set is on show (the wall, the shelf, the way home): all sets stand on the same spot, and the glass must not hang in somebody else's room.</summary>
        public Transform Lip => shown == null || shown == sets[(int)place] ? sets[(int)place].Lip : null; public float Unit => sets[(int)place].Unit; /*the way home really is in the other places: air, reflections and the light of the risen moon must follow*/ public Place Shown => shown != null && show != null && show.Travels ? shown.Air : place; public View View => view; public int Section => section; public Vector3 Tray => sets[(int)place].Tray.position; public float Lit => lit;
        /// <summary>0 the picture is there, 1 the veil between two places is shut. For the test scripts, with which set is on show and what the ending is doing.</summary>
        public float Dark => dark; public string Doing => $"{(shown == null ? "nothing" : shown.GetType().Name)} dark={dark:0.00} ending={show?.Doing}";
        /// <summary>The title is up: the glass sits low in the picture and leaves the dark above it for the name. Ends with the first breath.</summary>
        public bool Titled = true;
        /// <summary>The camera belongs to the ending just now.</summary>
        public bool Directed => show != null && show.On;
        public BenchSet Bench => (BenchSet)sets[0]; public ObservatorySet Hill => (ObservatorySet)sets[3]; public CraterSet Crater => (CraterSet)sets[4]; public StageSet Showing => shown; public StageSet Set(Place p) => sets[(int)p];

        public void Init()
        {
            Root = new GameObject("Stage").transform; var c = GameObject.FindWithTag("MainCamera"); Cam = c ? c.GetComponent<Camera>() : null; if (!Cam) { var g = new GameObject("Eye") { tag = "MainCamera" }; g.transform.SetParent(Root, false); Cam = g.AddComponent<Camera>(); } if (!UnityEngine.Object.FindAnyObjectByType<AudioListener>()) Cam.gameObject.AddComponent<AudioListener>(); Cam.clearFlags = CameraClearFlags.Skybox; Cam.backgroundColor = Color.black; Cam.allowHDR = true; { var u = Cam.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.dithering = true; } /* off by default: without it there is no bloom, no tone mapping and no exposure */
            Rig = new Rig(Cam); fade = StageKit.Fresh("OGBFade"); var f = StageKit.Mesh("dark", Cam.transform, StageKit.Quad, fade); f.transform.localPosition = Vector3.forward; fade.SetFloat(StageKit.Amount, 1); dark = 1; veil = f.GetComponent<Renderer>();
            sets[0] = new BenchSet(this); sets[1] = new SquareSet(this); sets[2] = new HarbourSet(this); sets[3] = new ObservatorySet(this); sets[4] = new CraterSet(this); wall = new ToolWall(this); show = new FinaleShow(this); Main.Fresh += Again;
        }
        Renderer veil;
        void Again() { show.Stop(); Titled = true; StageKnow.Read(); wall.Sync(); lifted = null; wall.Lift(null); atDark = null; darkTo = 0; }

        // ------------------------------------------------------------------ going places
        StageSet SetFor(View v) => v == View.Wall ? wall : v is View.Shelf or View.Pot ? sets[0] : sets[(int)place];
        void Put(StageSet s, bool instant)
        {
            if (shown != s) { shown?.Show(false); shown = s; s.Lit = StageKnow.Light(PlaceOf(s)); s.Show(true); } lit = StageKnow.Light(PlaceOf(s)); moodSent = -9; Mood(instant);
        }
        Place PlaceOf(StageSet s) => s == wall ? Place.Bench : s.Air;
        void Mood(bool instant) { var p = PlaceOf(shown); if (moodAt == p && Mathf.Abs(moodSent - lit) < .002f && !instant) return; moodAt = p; moodSent = lit; G.Gfx?.Mood(p, lit, instant); }
        /// <summary>Lights down, do it, lights up.</summary>
        public void Dip(Action act, float down = .16f, float up = .42f, float wait = 0, Color? tint = null) { if (act != null) atDark = act; darkTo = 1; darkIn = down; darkOut = up; hold = wait; fade.SetColor(StageKit.Tint, tint ?? Color.black); }
        /// <summary>Cuts to a set with the camera a little further off than it wants to be, so that it arrives.</summary>
        public void Cut(StageSet s, in Shot shot, float back) { Put(s, true); Rig.Want = shot; Rig.Snap(back); }

        public void Go(Place p, bool instant)
        {
            if (Directed && !instant) return; show.Stop(); view = View.Work; bool same = place == p && shown == sets[(int)p]; if (instant) { atDark = null; darkTo = 0; place = p; StageKnow.Read(); Cut(sets[(int)p], sets[(int)p].View(View.Work), 1.12f); dark = Mathf.Max(dark, .999f); return; }
            if (same) { place = p; return; } bool further = p > place; dolly = further ? .72f : 1.3f; place = p;   // forward goes in, back comes out
            Dip(() => { dolly = 1; Cut(SetFor(view), SetFor(view).View(view), further ? 1.45f : .72f); }, .34f, .95f, .08f);
        }
        /// <summary>The credits are over: back to the pipe, where the next village has written in.</summary>
        public void Back() { StageKnow.Bright = false; view = View.Work; var s = sets[(int)place]; Dip(() => { show.Stop(); StageKnow.Bright = false; Cut(s, s.View(View.Work), 1.3f); }, .7f, 1.2f, .1f); }
        public void Look(View v, int sec = 0)
        {
            sec = Mathf.Clamp(sec, 0, 4); if (Directed) { if (show.InCredits && v != View.Work) { show.Stop(); StageKnow.Bright = false; } else return; } if (view == v && section == sec) return; Titled = Titled && v == View.Work; bool wasWall = view == View.Wall; view = v; section = sec; if (v != View.Wall) { lifted = null; wall.Lift(null); }
            var s = SetFor(v); if (s == shown && atDark == null) return; dolly = v == View.Work || wasWall ? 1.10f : .86f; Dip(() => { dolly = 1; var t = SetFor(view); Cut(t, t.View(view), view == View.Work ? .88f : 1.16f); }, .13f, .34f);
        }
        public Transform Hook(Place p, int i) { var h = sets[(int)p].Hooks; return h[((i % h.Length) + h.Length) % h.Length]; }
        public int HookCount(Place p) => StageSet.HookN;
        public bool Peg(string id, out Vector3 world) => wall.Peg(id, out world) && view == View.Wall;
        public void Highlight(string id) { lifted = id; wall.Lift(id); }

        // ------------------------------------------------------------------ what happened
        public void On(in Ev e)
        {
            wall.Heard(e); shown?.Heard(e);
            switch (e.Type)
            {
                case EvType.BlowStart: Titled = false; break;
                case EvType.LetGo: if (e.A == 1 || e.P != null && e.P.Perfect) shown?.Clap(1.3f); break;
                case EvType.Burst: G.Shake(.32f); break; case EvType.NewStyle: shown?.Clap(1.8f); break; case EvType.Remelted: Dip(null, .5f, 1.6f, .3f); break;
                case EvType.PlaceOpened: if (e.A >= 0 && e.A < 5 && !Directed) Go((Place)e.A, false); break;
                case EvType.Light: if ((Place)e.A == place && e.N >= .999) { shown?.Clap(3); } break;
            }
            show.Heard(e);
        }

        // ------------------------------------------------------------------ one frame
        public void Frame(float dt)
        {
            if (shown == null) return; StageKnow.Frame(dt);
            // The rules can change the place by themselves (a re-melt sends everybody back to the newest one): never show another place than the one they work in.
            if (!Directed && G.R != null && G.R.Place != place) Go(G.R.Place, false);
            if (atDark != null && dark >= .999f && (hold -= dt) <= 0) { var a = atDark; atDark = null; darkTo = 0; try { a(); } catch (Exception e) { Debug.LogException(e); } }
            dark = Mathf.MoveTowards(dark, darkTo, dt / Mathf.Max(.02f, darkTo > dark ? darkIn : darkOut)); if (darkTo > .5f && atDark == null && dark >= .999f && (hold -= dt) <= 0) darkTo = 0; float d = dark * dark * (3 - 2 * dark); fade.SetFloat(StageKit.Amount, d); if (veil.enabled != d > .002f) veil.enabled = d > .002f;
            lit = StageKit.Toward(lit, show.LitFor(shown, StageKnow.Light(PlaceOf(shown))), .9f, dt); Mood(false);
            var eye = Directed && show.Gaze is { } g ? g : G.Glass != null && shown == sets[(int)place] && G.Glass.HotRadius > .0001f ? G.Glass.HotCentre : sets[(int)place].Lip.position + sets[(int)place].Lip.up * (Unit * 2); shown.Frame(dt, lit, eye);
            G.Trauma = Mathf.MoveTowards(G.Trauma, 0, dt * 1.5f); float shake = G.Prefs != null ? G.Prefs.Shake : 1; if (G.Calm) shake *= .15f;
            if (Directed) { show.Frame(dt); Rig.Blow = StageKnow.Blow * .5f; }
            else { Rig.Want = Fit(shown.View(view), eye); Rig.Stiff = view == View.Wall ? 6.5f : view == View.Work ? 3.6f : 4.4f; Rig.Blow = view == View.Work ? StageKnow.Blow : 0; }
            Rig.Want.W *= dolly; Rig.Want.H *= dolly; Rig.Frame(dt, G.Trauma * shake);
        }
        /// <summary>However big the glass gets, it stays in the picture: a tall bottle or a long drop pushes the camera back.</summary>
        Shot Fit(Shot s, Vector3 hot)
        {
            if (view != View.Work || shown != sets[(int)place] || G.Glass == null || G.Glass.HotRadius <= 0) return s; float r = G.Glass.HotRadius; var o = hot - s.Look; if (float.IsNaN(r) || o.sqrMagnitude > 100 * Unit * Unit) return s;   // further off than that it is the new moon on its way up
            float w = (Mathf.Abs(o.x) + r) * 2.5f, h = (Mathf.Abs(o.y) + r) * 2.5f / Mathf.Max(.5f, 1 - Mathf.Abs(s.Up)), k = Mathf.Max(1, Mathf.Max(w / s.W, h / s.H)); Rig.Solve(s, Rig.Aspect, out var low, out _, out _, out _); s.W *= k; s.H *= k; s.Look += new Vector3(o.x * .45f, o.y * .3f, 0); return Rig.Above(s, low.y, Rig.Aspect);
        }
    }
}
