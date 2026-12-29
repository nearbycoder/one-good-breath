using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>
    /// The whole game hangs from here. Builds everything by code in an empty scene, then every frame: hands (Inp), rules (GameRules), what happened (events to every module), pictures (Frame).
    /// Each module call is fenced: one that throws is reported once per message and the others carry on.
    /// </summary>
    public sealed class Main : MonoBehaviour
    {
        public static Main I { get; private set; }
        /// <summary>True once the rules exist and the modules have been started.</summary>
        public bool Playing { get; private set; }
        /// <summary>Different exceptions and errors since the start. The autopilot and the scripts report it.</summary>
        public static int Errors { get; private set; } public static string FirstError { get; private set; }
        /// <summary>The window changed size or the phone was turned.</summary>
        public static event Action Resized;
        /// <summary>G.R is a different game now (new, imported, loaded). Anything built from pieces has to be built again.</summary>
        public static event Action Fresh;
        public static Phase Phase => G.R != null && G.R.Blob != null ? G.R.Blob.Phase : Phase.Gathering;

        readonly List<IModule> mods = new(); readonly List<string> names = new(); readonly List<Ev> evs = new(256); readonly Dictionary<EvType, int> many = new();
        static readonly HashSet<string> said = new(); float saveIn = 10, saveSoon = -1, full; long lastMs; int sw, sh; bool hidden; static bool awake;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { I = null; Errors = 0; FirstError = null; said.Clear(); awake = false; Resized = null; Fresh = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (I != null) return; new GameObject("OGB").AddComponent<Main>(); }

        // ---------------------------------------------------------------- starting
        void Awake()
        {
            I = this; DontDestroyOnLoad(gameObject); Application.runInBackground = true; Screen.sleepTimeout = SleepTimeout.NeverSleep; Time.maximumDeltaTime = .1f; Application.logMessageReceived -= Heard; Application.logMessageReceived += Heard;
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Script.Read(); G.Prefs = Script.Busy ? new Prefs() : Prefs.Load(); G.In = new Inp(); G.Now = 0; G.Speed = 1; Perf.ApplyCap();
        }
        IEnumerator Start()
        {
            bool had = false; if (Script.WantsNew) { Debug.Log("OGB new game for a script"); Save.Forget(); Save.Damage(null, true); } else try { had = Save.Load(); } catch (Exception e) { Report("Save.Load", e); }
            if (!had) G.R = Rule.New(Script.Seed ?? (uint)(Save.Now & 0x7fffffff)); if (Save.Trouble != "") Debug.LogWarning("OGB save: " + Save.Trouble);
            foreach (var m in Modules.All)
            {
                IModule it = null; try { it = m.Make(); m.Put(it); mods.Add(it); names.Add(m.Name); } catch (Exception e) { Report(m.Name + ".new", e); }
                if (it != null) try { it.Init(); } catch (Exception e) { Report(m.Name + ".Init", e); }
                yield return null;                                                   // the browser gets to breathe between two modules
            }
            sw = Screen.width; sh = Screen.height; G.Prefs.Apply(false); Try("Stage.Go", () => G.Stage?.Go(Rule.Where(G.R), true)); lastMs = Save.Now; Playing = true; Perf.Grace(6);
            if (had && Save.AwaySeconds > 45) Missed(Save.AwaySeconds);
            if (Save.Trouble == "spare") Try("Toast", () => G.Ui?.Toast("Your save got wet. We dried the spare one.")); else if (Save.Trouble == "cracked") Try("Toast", () => G.Ui?.Toast("The save was a little cracked. Everything that could be read is back on its hook.")); else if (Save.Trouble == "lost") Try("Toast", () => G.Ui?.Toast("Your save would not open. We kept it, and lit a new furnace."));
            Web.Start(); Debug.Log($"OGB ready {Application.version} {Application.platform} {SystemInfo.graphicsDeviceType} tier {(G.Gfx != null ? G.Gfx.Tier : -1)} {Screen.width}x{Screen.height} loaded {had} errors {Errors}"); Script.Begin();
        }
        /// <summary>A different GameRules was put into G.R while playing: everybody is told, the camera jumps to the right place.</summary>
        public void Adopt(bool isNew) { G.In.Release(); evs.Clear(); Try("Fresh", () => Fresh?.Invoke()); Try("Stage.Go", () => G.Stage?.Go(Rule.Where(G.R), true)); Try("Ui.Command", () => G.Ui?.Command(isNew ? "new" : "loaded")); saveIn = 10; }
        /// <summary>Settings, "Start again", confirmed: the old game is gone.</summary>
        public void NewGame(uint? seed = null) { Save.Forget(); G.R = Rule.New(seed ?? (uint)(Save.Now & 0x7fffffff)); Adopt(true); Save.Write(true); }

        // ---------------------------------------------------------------- one frame
        void Update()
        {
            Perf.Frame(); if (!Playing || G.R == null) return; float dt = Mathf.Min(Time.deltaTime, .1f);
            // A hidden tab, a closed laptop, a phone in a pocket: whatever the reason, the clock on the wall says how long we were gone.
            long now = Save.Now; double gone = (now - lastMs) / 1000.0; lastMs = now; if (gone > 5 && !Script.Busy) { if (hidden) Shown(true); Missed(gone); G.In.Release(); Perf.Grace(); }
            if (Screen.width != sw || Screen.height != sh) { sw = Screen.width; sh = Screen.height; Perf.Grace(2); try { Resized?.Invoke(); } catch (Exception e) { Report("Resized", e); } }
            G.Now += dt;
            try { G.In.Poll(dt); if (G.In.Any) WakeSound(); Cursor.visible = G.In.Last is not Device.Pad; } catch (Exception e) { Report("Inp", e); }
            Steps(dt * Mathf.Max(0, G.Speed)); Tell();
            for (int i = 0; i < mods.Count; i++) { try { mods[i].Frame(dt); } catch (Exception e) { Report(names[i] + ".Frame", e); } if (names[i] == "Stage" && Script.Director != null && G.Stage?.Cam) Script.Director(G.Stage.Cam); }
            if (!Save.Off) { saveIn -= dt; if (saveSoon > 0) saveSoon = Mathf.Max(0, saveSoon - dt); if ((saveIn <= 0 || saveSoon is > -1 and <= 0) && (Phase != Phase.Blowing || saveIn < -8)) { saveIn = 10; saveSoon = -1; Save.Write(); } }
        }

        /// <summary>The rules in small equal steps, however fast the test clock runs. The autopilot decides anew for every step.</summary>
        void Steps(float total)
        {
            if (total <= 0) return; int n = Mathf.Clamp(Mathf.CeilToInt(total / .0168f), 1, 600); float h = Mathf.Min(total / n, .05f); G.R.AutoLetGo = G.Prefs.LetGoForMe && !G.Autopilot;
            for (int k = 0; k < n; k++)
            {
                if (G.Autopilot) try { Autopilot.Tick(h); } catch (Exception e) { Report("Autopilot", e); }
                bool blow = G.Autopilot ? G.In.FakeBlow : G.In.Blow; float turn = G.Autopilot ? G.In.FakeTurn : G.In.Turn; if (G.R.AutoLetGo && G.R.Finale.On && G.R.Finale.Ready) { full += h; if (full > 2.5f) blow = false; } else full = 0;   // the assist also lets the moon go
                try { Rule.Step(G.R, h, blow, turn); } catch (Exception e) { Report("Rules.Step", e); break; }
            }
            try { Rule.Drain(G.R, evs); } catch (Exception e) { Report("Rules.Events", e); }
        }

        void Tell()
        {
            if (evs.Count == 0) return; many.Clear();
            for (int e = 0; e < evs.Count; e++)
            {
                var ev = evs[e]; Matters(ev);
                // At test speed a frame holds hundreds of the small ones: a dozen of each kind is enough to look at.
                if (evs.Count > 48 && ev.Type is EvType.Paid or EvType.PersonMade or EvType.BlowStart or EvType.BlowStop or EvType.Sing or EvType.Gathered or EvType.LetGo or EvType.Burst or EvType.Light) { many.TryGetValue(ev.Type, out int c); many[ev.Type] = c + 1; if (evs.Count > 48 && c > 11) continue; }
                for (int i = 0; i < mods.Count; i++) try { mods[i].On(ev); } catch (Exception x) { Report(names[i] + ".On " + ev.Type, x); }
            }
            evs.Clear();
        }
        void Matters(in Ev e)
        {
            switch (e.Type)
            {
                case EvType.LetGo: if (e.P == null || e.P.By == 0) G.In.PieceGone(false); break;
                case EvType.Burst: if (e.P == null || e.P.By == 0) G.In.PieceGone(true); break;
                case EvType.Bought: case EvType.NewStyle: case EvType.OrderFilled: Soon(3); break;
                case EvType.PlaceOpened: Perf.Grace(5); Soon(.5f); break;
                case EvType.Remelted: case EvType.TripBack: case EvType.FinaleBegin: case EvType.FinaleBeat: case EvType.FinaleLetGo: case EvType.Credits: Soon(.5f); break;
            }
            if (G.Autopilot) Autopilot.On(e);
        }
        void Soon(float s) { if (saveSoon < 0 || s < saveSoon) saveSoon = s; }

        // ---------------------------------------------------------------- coming and going
        /// <summary>Time that passed without us. Up to ten minutes the rules simply catch up; longer, and it comes back as a scene (EvType.AwayBack, GameRules.LastAway).</summary>
        void Missed(double seconds)
        {
            if (seconds < 1 || G.R == null) return; try { if (seconds < 600) Rule.CatchUp(G.R, seconds); else Rule.Away(G.R, seconds); } catch (Exception e) { Report("Rules.Away", e); }
            lastMs = Save.Now; Soon(1);
        }
        void Shown(bool on) { if (on != hidden) return; hidden = !on; if (!on) { G.In?.Release(); Save.Write(true); } else { WakeSound(true); Perf.Grace(); } }
        void OnApplicationPause(bool p) => Shown(!p);
        void OnApplicationFocus(bool f) { Perf.Focused = f || Script.Busy; Perf.ApplyCap(); if (!f) { if (!Script.Busy) G.In?.Release(); Save.Write(); } else { WakeSound(true); Perf.Grace(2); } }
        void OnApplicationQuit() => Save.Write(true);
        /// <summary>Browsers and phones only let sound start inside a touch, click or key press.</summary>
        public static void WakeSound(bool again = false) { if (awake && !again || again && !awake) return; awake = true; try { G.Sound?.Unlock(); } catch (Exception e) { Report("Sound.Unlock", e); } }

        // from the page (Web/OGB.jslib)
        public void JsHidden(string s) => Shown(s != "1"); public void JsFocus(string s) => OnApplicationFocus(s == "1"); public void JsSave(string s) => Save.Write(true); public void JsScript(string s) => Script.Run(s);
        /// <summary>A save as text arrived (clipboard or file). The answer is said by the UI.</summary>
        public void JsImport(string s) { var bad = Save.Import(s); Try("Toast", () => G.Ui?.Toast(bad ?? "Unpacked. Nothing broke on the way.")); }

        // ---------------------------------------------------------------- fences
        public static void Try(string where, Action a) { try { a(); } catch (Exception e) { Report(where, e); } }
        /// <summary>Said once per place and message, counted every time it is new.</summary>
        public static void Report(string where, Exception e)
        {
            var st = e.StackTrace; int cut = st != null ? st.IndexOf('\n') : -1; string key = where + e.GetType().Name + e.Message + (cut > 0 ? st[..cut] : st); if (said.Count > 200 || !said.Add(key)) return; Debug.LogError($"OGB {where}: {e.GetType().Name}: {e.Message}\n{st}");
        }
        static void Heard(string m, string s, LogType t) { if (t is LogType.Exception or LogType.Error or LogType.Assert) { Errors++; FirstError ??= m.Split('\n')[0]; } }
    }
}
