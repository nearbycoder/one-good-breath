using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using OGB.Rules;

namespace OGB
{
    /// <summary>
    /// Test commands, separated by ;   Player: -ogb "new; seed 7; blow 1.2; shot first; quit" (with -shots folder, -size 1920x1080, -film 30).
    /// Page: ?test=... or ?ogb=... in the address, or window.ogb("...") at any time. Every command logs SCRIPT ok, the end logs SCRIPT done errors=N.
    /// A game started with a script keeps its save in its own slot, so testing never touches a real game. The list of commands is in Do().
    /// </summary>
    public static class Script
    {
        public static bool Busy { get; private set; } public static bool WantsNew { get; private set; } public static uint? Seed { get; private set; }
        static string first; static string dir; static Vector2Int size; static readonly Queue<string> todo = new(); static bool running; static readonly CultureInfo C = CultureInfo.InvariantCulture; static readonly StringBuilder report = new();
        /// <summary>Takes the camera after everybody else, for films and pictures.</summary>
        public static Action<Camera> Director;

        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public static void Read()
        {
            first = null; todo.Clear(); running = Busy = WantsNew = false; Seed = null; Director = null; size = default; report.Clear();
            try { first = Web.On ? Web.Query("test") is { Length: > 0 } t ? t : Web.Query("ogb") : Arg("-ogb"); dir = Arg("-shots"); if (Arg("-film") is { } f) Time.captureFramerate = int.Parse(f, C); if (Arg("-size") is { } s) { var p = s.Split('x'); size = new(int.Parse(p[0], C), int.Parse(p[1], C)); } } catch (Exception e) { Debug.LogWarning("OGB arguments: " + e.Message); }
            if (string.IsNullOrWhiteSpace(first)) { first = null; return; }
            Busy = true; Save.Slot = "ogb.test"; Perf.Free = !Web.On; try { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; } catch { }
            foreach (var raw in first.Split(';')) { var a = raw.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) continue; if (a[0] == "new") WantsNew = true; if (a[0] == "seed" && a.Length > 1 && uint.TryParse(a[1], out uint s)) Seed = s; }
        }
        public static void Begin() { if (first != null) { if (size.x > 0 && !Web.On) Screen.SetResolution(size.x, size.y, false); Run(first); first = null; } }
        public static void Run(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return; foreach (var raw in text.Split(';', '\n')) if (raw.Trim() != "") todo.Enqueue(raw.Trim()); if (running) return; running = Busy = true; Main.I.StartCoroutine(All());
        }
        static IEnumerator All()
        {
            yield return null;
            while (todo.Count > 0)
            {
                string raw = todo.Dequeue(); var a = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries); IEnumerator it = null; bool ok = true; string why = ""; try { it = Do(a, raw); } catch (Exception e) { ok = false; why = e.Message; }
                if (it != null) while (true) { object cur; try { if (!it.MoveNext()) break; cur = it.Current; } catch (Exception e) { ok = false; why = e.GetType().Name + " " + e.Message; break; } yield return cur; }
                if (ok) Debug.Log("SCRIPT ok " + raw); else { Debug.LogWarning($"SCRIPT failed {raw}: {why}"); report.Append(report.Length > 0 ? "," : "").Append('"').Append(raw.Replace('"', '\'')).Append(": ").Append(why.Replace('"', '\'').Replace('\n', ' ')).Append('"'); }
            }
            running = Busy = false; bool good = Main.Errors == 0 && report.Length == 0;
            Debug.Log($"SCRIPT done errors={Main.Errors} {Main.FirstError}"); Debug.Log($"TEST report {{\"ok\":{(good ? "true" : "false")},\"errors\":{Main.Errors},\"failed\":[{report}],\"fps\":{Perf.Fps.ToString("0.0", C)}}}"); Debug.Log("TEST done " + (good ? "ok" : "failed")); report.Clear();
        }

        static float F(string s) => float.Parse(s, NumberStyles.Float, C); static double D(string s) => double.Parse(s, NumberStyles.Float, C); static int N(string s) => (int)D(s); static bool On(string[] a, int i = 1) => a.Length <= i || a[i] is not ("0" or "off" or "false");
        static T E<T>(string s) where T : struct, Enum => int.TryParse(s, out int n) ? (T)Enum.ToObject(typeof(T), n) : Enum.Parse<T>(s, true);
        static Vector3 V(string s) { var p = s.Split(','); return new(F(p[0]), F(p[1]), F(p[2])); }
        static Vector2 At(string x, string y) => new(F(x) * Screen.width, (1 - F(y)) * Screen.height);
        /// <summary>Seconds of game time: with "speed 10" a wait of 2 takes a fifth of a second.</summary>
        static IEnumerator Wait(float s) { float t = 0; do { yield return null; t += Mathf.Min(Time.deltaTime, .1f) * Mathf.Max(G.Speed, .001f); } while (t < s); }
        static IEnumerator Real(float s) { float t = 0; do { yield return null; t += Mathf.Min(Time.deltaTime, .1f); } while (t < s); }

        /// <summary>All commands. x y are fractions of the window from the top left.</summary>
        static IEnumerator Do(string[] a, string raw)
        {
            string x = a.Length > 1 ? a[1] : "", y = a.Length > 2 ? a[2] : ""; var R = G.R; var I = G.In;
            switch (a[0].ToLowerInvariant())
            {
                // ---- the game itself
                case "new": if (!WantsNew) { Save.Forget(); G.R = Rule.New(x != "" ? (uint)N(x) : Seed ?? 1); Main.I.Adopt(true); } WantsNew = false; break;
                case "seed": if (Rule.Seed(R) != (uint)N(x)) { G.R = Rule.New((uint)N(x)); Main.I.Adopt(true); } break;
                case "give": Rule.Give(R, D(x)); break;
                case "sand": Rule.Sand(R, x == "" ? 100 : D(x)); break;
                case "all": Rule.All(R); break;
                case "up": Rule.Own(R, x, y == "" ? 1 : N(y)); break;
                case "buy": if (!Rule.Buy(R, x)) throw new Exception("not for sale now"); break;
                case "place": Rule.Open(R, E<Place>(x)); G.Stage?.Go(E<Place>(x), true); break;
                case "go": G.Stage?.Go(E<Place>(x), y == "now"); Rule.Visit(R, E<Place>(x)); break;
                case "lit": Rule.Light(R, F(x)); break;
                case "kind": Rule.SetKind(R, E<Kind>(x)); break; case "shape": Rule.SetShape(R, E<Shape>(x)); break; case "skin": Rule.SetSkin(R, E<Skin>(x)); break; case "colour": case "color": Rule.SetColour(R, E<Colour>(x)); break;
                case "people": Rule.People(R); break;
                case "make": Rule.Make(R, x == "" ? 10 : N(x)); break;
                case "away": Rule.Away(R, D(x)); break;
                case "remelt": Rule.Remelt(R); break;
                case "finale": Rule.Finale(R); break;
                case "letgo": I.FakeBlow = false; Rule.LetGo(R); break;
                // ---- hands
                case "blow": return Blow(x == "" ? 1.2f : F(x)); case "breath": return Breath(x == "" ? -1 : F(x), true); case "until": return Breath(F(x), false);
                case "hold": I.FakeBlow = true; break; case "release": I.FakeBlow = false; I.FakeTurn = 0; break; case "turn": I.FakeTurn = F(x); break;
                case "click": return Click(At(x, y), a.Length > 3 ? F(a[3]) : .1f); case "tap": return Tap(At(x, y), At(x, y), a.Length > 3 ? F(a[3]) : .1f); case "drag": return Tap(At(x, y), At(a[3], a[4]), a.Length > 5 ? F(a[5]) : 1); case "mouse": I.MouseTo(At(x, y), a.Length > 3 && On(a, 3)); break;
                case "key": return Press(E<Key>(x), y == "" ? .1f : F(y)); case "pad": return Pad(x, y == "" ? .1f : F(y)); case "stick": return Stick(new(F(x), F(y)), a.Length > 3 ? F(a[3]) : .5f);
                // ---- time
                case "wait": return Wait(F(x)); case "real": return Real(F(x)); case "speed": G.Speed = F(x); break; case "until-ready": return Ready();
                // ---- looks
                case "look": G.Stage?.Look(E<View>(x), y == "" ? 0 : N(y)); break; case "tech": if (x == "all") G.Prefs.Lab = On(a, 2) ? 0xFFF : 0; else G.Prefs.SetTech(N(x), On(a, 2)); G.Prefs.Apply(false); break;
                case "tier": Perf.SetScale(1); G.Prefs.Tier = N(x); if (N(x) >= 0) G.Gfx?.SetTier(N(x)); G.Prefs.Apply(false); break; case "scale": Perf.SetScale(F(x)); break;
                case "ui": G.Prefs.HideHud = !On(a); G.Prefs.Apply(false); G.Ui?.Command(On(a) ? "show" : "hide"); break; case "cmd": G.Ui?.Command(raw[4..].Trim()); break; case "toast": G.Ui?.Toast(raw[6..]); break; case "sound": G.Sound?.Play(x); break; case "fx": G.Fx?.Burst(x, G.Glass != null ? G.Glass.HotCentre : default, Color.white, 1, y == "" ? 40 : N(y)); break;
                case "tune": Mood.Tune[x] = F(y); break;
                case "pref": JsonUtility.FromJsonOverwrite(raw[raw.IndexOf('{')..], G.Prefs); G.Prefs.Apply(false); break;
                case "size": Screen.SetResolution(N(x), N(y), false); size = new(N(x), N(y)); return Frames(4);
                case "shot": return Shot(x == "" ? "shot" : x, false); case "clean": return Shot(x == "" ? "clean" : x, true); case "film": return Film(x, F(y)); case "rec": Main.I.StartCoroutine(Roll(x)); return Frames(1); case "cut": rolling = false; return Frames(2);
                case "cam": { var p = V(x); var q = Quaternion.LookRotation(V(y) - p); float fov = a.Length > 3 ? F(a[3]) : 40; Director = c => { c.transform.SetPositionAndRotation(p, q); c.fieldOfView = fov; }; break; } case "nocam": Director = null; break;
                case "fly": { Vector3 p0 = V(x), p1 = V(y), l0 = V(a[3]), l1 = V(a[4]); float sec = F(a[5]), fov = a.Length > 6 ? F(a[6]) : 40, t0 = G.Now; Director = c => { float k = Mathf.SmoothStep(0, 1, (G.Now - t0) / sec); var p = Vector3.Lerp(p0, p1, k); c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.Lerp(l0, l1, k) - p)); c.fieldOfView = fov; }; break; }
                // ---- long tests
                case "autopilot": return Pilot(x == "" ? 40 : F(x), y == "" ? 1800 : F(y)); case "soak": Perf.Soak = On(a); break; case "perf": Perf.Log(); break; case "saves": SaveTest(); break; case "save": Debug.Log("SCRIPT saved " + Save.Write(true)); break; case "load": if (Save.Load()) Main.I.Adopt(false); else throw new Exception("nothing to load"); break;
                case "state": Debug.Log("SCRIPT state " + Rule.State(R) + $" view={G.Stage?.View} tier={G.Gfx?.Tier} fps={Perf.Fps:0} device={I.Last} errors={Main.Errors} set={(G.Stage as Stage)?.Doing}"); break; case "aspect": if (G.Stage?.Cam is { } ac) { if (F(x) > 0) ac.aspect = F(x); else ac.ResetAspect(); } return Frames(2); case "frame": Debug.Log("SCRIPT frame " + Framed()); break;
                case "say": Debug.Log("SCRIPT say " + raw[4..]); break; case "ready": break;
                case "quit": Save.Write(true); Debug.Log($"SCRIPT quit errors={Main.Errors} {Main.FirstError}"); Debug.Log("TEST done " + (Main.Errors == 0 ? "ok" : "failed")); if (!Web.On) Application.Quit(Main.Errors > 0 ? 2 : 0); todo.Clear(); break;
                default: throw new Exception("no such command");
            }
            return null;
        }
        /// <summary>Where the glass is in the picture: middle as fractions from the top left, and its width and height as shares of the picture.</summary>
        static string Framed()
        {
            var c = G.Stage?.Cam; if (!c || G.Glass == null) return "nothing"; var p = c.WorldToViewportPoint(G.Glass.HotCentre); float r = G.Glass.HotRadius, h = p.z > .001f ? 2 * r / (2 * p.z * Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad)) : 0;
            return $"{G.Stage.Shown} {G.R.Kind} aspect {c.aspect:0.00} x {p.x:0.00} y {1 - p.y:0.00} wide {h / c.aspect:0.00} high {h:0.00} away {p.z:0.0} radius {r:0.000} set={(G.Stage as Stage)?.Doing}";
        }
        static IEnumerator Frames(int n) { while (n-- > 0) yield return null; }
        static IEnumerator Ready() { float t = 0; while (Main.Phase is not (Phase.Ready or Phase.Finale) && t < 8) { t += Time.deltaTime; yield return null; } }
        static IEnumerator Blow(float s) { yield return Ready(); G.In.FakeBlow = true; yield return Wait(s); G.In.FakeBlow = false; yield return null; }
        /// <summary>Blows until the glass sings at x (below 0: the middle of the good window). Then lets go, or keeps holding ("until", for pictures: follow it with speed 0).</summary>
        static IEnumerator Breath(float x, bool letGo)
        {
            yield return Ready(); G.In.FakeBlow = true; float t = 0; do { yield return null; t += Time.deltaTime * Mathf.Max(.01f, G.Speed); } while (t < 90 && Main.Phase is Phase.Ready or Phase.Blowing && G.R.Blob.Sing < (x < 0 ? (G.R.Blob.SingLow + G.R.Blob.SingHigh) / 2 : x)); if (letGo) { G.In.FakeBlow = false; yield return null; } else G.Speed = 0;
        }
        static IEnumerator Click(Vector2 p, float s) { G.In.MouseTo(p, false); yield return null; G.In.MouseTo(p, true); yield return Real(s); G.In.MouseTo(p, false); yield return null; yield return null; }
        static IEnumerator Tap(Vector2 p, Vector2 q, float s)
        {
            G.In.Finger(0, p, UnityEngine.InputSystem.TouchPhase.Began); float t = 0; yield return null; while (t < s) { t += Mathf.Min(Time.deltaTime, .1f); G.In.Finger(0, Vector2.Lerp(p, q, t / s), UnityEngine.InputSystem.TouchPhase.Moved); yield return null; } G.In.Finger(0, q, UnityEngine.InputSystem.TouchPhase.Ended); yield return null; yield return null;
        }
        static IEnumerator Press(Key k, float s) { G.In.KeyHold(k, true); yield return Real(s); G.In.KeyHold(k, false); yield return null; yield return null; }
        static IEnumerator Pad(string b, float s)
        {
            var g = b.ToLowerInvariant() switch { "a" => GamepadButton.South, "b" => GamepadButton.East, "x" => GamepadButton.West, "y" => GamepadButton.North, "lb" => GamepadButton.LeftShoulder, "rb" => GamepadButton.RightShoulder, "rt" => GamepadButton.RightTrigger, "lt" => GamepadButton.LeftTrigger, "start" => GamepadButton.Start, "select" => GamepadButton.Select, "up" => GamepadButton.DpadUp, "down" => GamepadButton.DpadDown, "left" => GamepadButton.DpadLeft, "right" => GamepadButton.DpadRight, _ => throw new Exception("no such button") };
            G.In.PadButton(g, true); yield return Real(s); G.In.PadButton(g, false); yield return null; yield return null;
        }
        static IEnumerator Stick(Vector2 v, float s) { G.In.PadStick(v); yield return Real(s); G.In.PadStick(default); yield return null; }
        static IEnumerator Pilot(float speed, float limit) { Autopilot.Begin(speed, limit); while (G.Autopilot) yield return null; }

        // ---------------------------------------------------------------- pictures
        static string Folder { get { var d = string.IsNullOrEmpty(dir) ? Path.Combine(Application.persistentDataPath, "shots") : dir; Directory.CreateDirectory(d); return d; } }
        static IEnumerator Shot(string name, bool clean)
        {
            if (Web.On && !clean) { Debug.Log("TEST shot " + name); yield return Real(.8f); yield break; }                // the page's tester takes it
            yield return new WaitForEndOfFrame(); Texture2D t = null; int w = size.x > 0 ? size.x : Screen.width, h = size.y > 0 ? size.y : Screen.height;
            if (!clean) { t = ScreenCapture.CaptureScreenshotAsTexture(); if (t != null && size.x > 0 && (t.width != w || t.height != h)) Debug.LogWarning($"SCRIPT the window is {t.width}x{t.height}, not {w}x{h}"); } else if (G.Gfx != null) t = G.Gfx.Capture(w, h);
            if (t == null) throw new Exception("no picture"); var f = Path.Combine(Folder, name + ".png"); File.WriteAllBytes(f, t.EncodeToPNG()); Debug.Log($"SHOT {f} {t.width}x{t.height}"); UnityEngine.Object.Destroy(t);
        }
        /// <summary>A numbered picture for every frame, at the rate of -film (30 if not given).</summary>
        static bool rolling;
        /// <summary>Films while the other commands go on, until "cut".</summary>
        static IEnumerator Roll(string name)
        {
            var d = Path.Combine(Folder, name); Directory.CreateDirectory(d); int fps = Time.captureFramerate > 0 ? Time.captureFramerate : Time.captureFramerate = 30, i = 0; rolling = true;
            while (rolling) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(d, $"{i++:00000}.jpg"), t.EncodeToJPG(93)); UnityEngine.Object.Destroy(t); yield return null; } Debug.Log($"FILM {d} {i} pictures at {fps}");
        }
        static IEnumerator Film(string name, float seconds)
        {
            var d = Path.Combine(Folder, name); Directory.CreateDirectory(d); int fps = Time.captureFramerate > 0 ? Time.captureFramerate : Time.captureFramerate = 30, n = Mathf.CeilToInt(seconds * fps);
            for (int i = 0; i < n; i++) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(d, $"{i:00000}.jpg"), t.EncodeToJPG(93)); UnityEngine.Object.Destroy(t); yield return null; } Debug.Log($"FILM {d} {n} pictures at {fps}");
        }

        // ---------------------------------------------------------------- the save, tried in every way it can go wrong
        static void SaveTest()
        {
            var bad = new List<string>(); void Is(bool ok, string what) { if (!ok) bad.Add(what); } var was = G.R; string slot = Save.Slot; double g = Rule.Glints(was);
            try
            {
                Save.Slot = "ogb.selftest"; Save.Forget(); Is(!Save.Load(), "an empty slot loads nothing"); G.R = was; Is(Save.Write(true), "write"); Is(Save.Write(true), "write again"); Is(Save.Load() && Math.Abs(Rule.Glints(G.R) - g) <= Math.Abs(g) * 1e-6 + 1e-6, "read back"); Is(Save.Trouble == "" && Save.AwaySeconds < 60, "clean load");
                string text = Save.Pack(Rule.Store(was), Save.Now), torn = text[..(text.Length / 2)]; Is(!Save.Unpack(torn, out _, out _), "half a save is noticed"); Is(!Save.Unpack(text.Replace('1', '2'), out _, out _), "an edited save is noticed"); Is(!Save.Unpack("", out _, out _) && !Save.Unpack("hello", out _, out _), "nonsense is noticed");
                Save.Damage(torn); G.R = null; Is(Save.Load() && Save.Trouble == "spare", "the spare is used"); G.R = was; Save.Damage("\0\0\0", true); Is(!Save.Load() && Save.Trouble == "lost", "all copies broken starts new"); G.R = was; Save.Write(true);
                Save.Damage(Save.Pack(Rule.Store(was), Save.Now + 86400000L * 30, 1L << 40)); Is(Save.Load() && Save.AwaySeconds == 0, "a clock from the future counts as no time"); Save.Damage(Save.Pack(Rule.Store(was), Save.Now - 86400000L, 1L << 41)); Is(Save.Load() && Save.AwaySeconds > 86000, "a day away is a day"); G.R = was;
                string ex = Save.Export(); Is(ex.Length > 40 && Save.TryText(ex) == null, "export and import"); Is(Save.TryText("OGBZ!!!") != null && Save.TryText(ex[..(ex.Length / 2)]) != null && Save.TryText("") != null, "bad imports are refused"); Is(Save.TryText(ex.Insert(60, "\n  ")) == null, "line breaks do not matter"); Debug.Log($"SCRIPT saves {(bad.Count == 0 ? "ok" : "FAILED: " + string.Join(", ", bad))} ({text.Length / 1024} KB, as text {ex.Length / 1024} KB {ex[..4]})");
            }
            finally { G.R = was; Save.Forget(); Save.Damage(null, true); Save.Slot = slot; } if (bad.Count > 0) throw new Exception(string.Join(", ", bad));
        }
    }
}
