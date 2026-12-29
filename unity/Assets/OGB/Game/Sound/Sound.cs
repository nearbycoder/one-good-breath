using System;
using System.Collections.Generic;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>
    /// Everything you hear. Short sounds come from a pool with a limit per kind, and two of the same in one moment become one, a little louder.
    /// The glass itself (breath, creak, the singing note, the turning pipe) is read from the Blob every frame. The score is in Score.cs, the weather in Air.cs.
    /// Every pitched sound sits on D E F# A B, so nothing can argue with the music. All volume changes are made here by hand: mixers do nothing on the web.
    /// </summary>
    public sealed class Sound : ISound
    {
        /// <summary>One kind of sound: its takes, how many may ring at once, how much each play may wander in pitch, and how long two hits count as one.</summary>
        sealed class Kin { public AudioClip[] Takes; public int Last = -1, Max = 4; public float Wander = .03f, Merge = .045f, When = -9; public Voice Latest; public bool Tuned; }
        sealed class Voice { public AudioSource A; public Kin K; public float Until, Vol, Since; public int Rank; }
        struct Later { public float At; public string Name; public float Vol, Pitch; public int Take; }
        /// <summary>A loop that is always ready and mostly silent.</summary>
        public sealed class Loop
        {
            public AudioSource A; public float Want, Vol, Rate = 8, Fall = 8;
            public void Run(float dt, float gain) { Vol += (Want - Vol) * (1 - Mathf.Exp(-dt * (Want > Vol ? Rate : Fall))); if (!A || !A.clip) return; float v = Mathf.Clamp01(Vol * gain); if (v > .0015f) { A.volume = v; if (!A.isPlaying && A.clip.loadState == AudioDataLoadState.Loaded) A.Play(); } else if (A.isPlaying && Want <= 0) { A.volume = 0; A.Stop(); } else A.volume = v; }
        }

        const int Voices = 26; readonly Dictionary<string, Kin> kin = new(); readonly Dictionary<string, AudioClip> clips = new(); readonly Voice[] pool = new Voice[Voices]; readonly Later[] later = new Later[40]; int laters;
        readonly System.Random rng = new(11); Transform root; Score score; Air air; float master = .9f, music = .7f, sfx = .9f, duck = 1, duckTo = 1, duckFor; bool ready, open, asked;
        Loop breath, sing, sing5, sing8, turn; Piece fell; float fellAt = -9, creakIn, sparkIn, wake = 1, lastLight = -1; int lastPlace = -1; bool singing; int topped, tuned;
        /// <summary>At the top of the chain the chord stops climbing and begins to wander.</summary>
        static readonly int[] Tune = { -2, -1, 1, 0, -3, -1, 2, 0 };
        /// <summary>The note each kind sings when it is ready to let go, small to large: A B F# E D B A F# E D A D.</summary>
        static readonly int[] Note = { 81, 83, 78, 76, 74, 71, 69, 66, 64, 62, 57, 50 };
        static readonly string[] Lands = { "land_marble", "land_marble", "land_tink", "land_tink", "land_bell", "land_bell", "land_float", "land_dome", "land_bell", "land_dome", "land_moon", "land_moon" };
        /// <summary>What other folders call things.</summary>
        static readonly Dictionary<string, string> Also = new() { ["paper"] = "page", ["letter"] = "page", ["no"] = "nope", ["error"] = "nope", ["remelt"] = "pour", ["melt"] = "pour", ["dial"] = "tap", ["colour"] = "made", ["click"] = "tap", ["hover"] = "tick", ["ui"] = "tap", ["close"] = "back", ["knock"] = "door", ["trip"] = "cart", ["steam"] = "sizzle", ["pop"] = "burst", ["confetti"] = "burst", ["perfect"] = "good", ["order_filled"] = "order", ["moon"] = "moonrise", ["whoosh"] = "swoosh", ["land"] = "land_tink", ["hung"] = "hang", ["sold"] = "coin", ["paid"] = "coin", ["ember"] = "coals" };

        /// <summary>Our own clock: it runs with the pictures, also when a film is being captured faster or slower than life.</summary>
        public float Now { get; private set; }
        /// <summary>The buttons ask for everything at full strength; these are the ones that should not get it.</summary>
        static readonly Dictionary<string, float> Soft = new() { ["buy"] = .55f, ["page"] = .5f, ["paper"] = .5f, ["colour"] = .8f, ["remelt"] = .95f, ["person"] = .8f, ["door"] = .7f, ["style"] = .75f, ["order"] = .8f };
        public float SfxGain => sfx * sfx * 1.1f; public float MusicGain => Mathf.Pow(music, 1.5f) * 1.1f * duck; public bool Open => open; public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ---------------------------------------------------------------- getting ready
        public void Init()
        {
            root = new GameObject("Sound").transform; UnityEngine.Object.DontDestroyOnLoad(root.gameObject); var groups = new Dictionary<string, List<AudioClip>>();
            foreach (var c in Resources.LoadAll<AudioClip>("Audio"))
            {
                if (!c) continue; clips[c.name] = c; if (c.name.StartsWith("m_")) continue; int u = c.name.LastIndexOf('_'); string n = u > 0 && u < c.name.Length - 1 && char.IsDigit(c.name[u + 1]) ? c.name[..u] : c.name; if (!groups.TryGetValue(n, out var l)) groups[n] = l = new(); l.Add(c);
            }
            foreach (var g in groups) { g.Value.Sort((a, b) => Number(a.name).CompareTo(Number(b.name))); var k = kin[g.Key] = new Kin { Takes = g.Value.ToArray() }; Limits(g.Key, k); }
            for (int i = 0; i < Voices; i++) pool[i] = new Voice { A = Source("voice " + i) }; if (kin.Count == 0) Debug.LogWarning("OGB sound: no clips in Resources/Audio");
            breath = Make("breath", 9, 12); sing = Make("sing", 10, 22); sing5 = Make("sing", 7, 22); sing8 = Make("sing", 5, 22); turn = Make("turn", 6, 5); score = new Score(this, root); air = new Air(this); ready = true; open = !Web.On; Main.Fresh += Forget;
        }
        public static bool Fine(float x) => !(float.IsNaN(x) || float.IsInfinity(x));
        static int Number(string n) { int u = n.LastIndexOf('_'); return u > 0 && int.TryParse(n[(u + 1)..], out int k) ? k : 0; }
        static void Limits(string n, Kin k)
        {
            k.Tuned = n is "good" or "coin" or "style" or "order" or "lit" or "buy" or "person" or "open" or "moonrise" or "land_bell" or "land_dome" or "land_moon" or "land_tink" or "made" or "hang"; if (k.Tuned) k.Wander = .004f;
            k.Max = n switch { "coin" => 5, "made" => 3, "burst" or "good" or "style" or "order" => 2, "lit" or "open" or "moonrise" or "pour" or "cart" or "door" => 1, "creak" => 2, "tick" or "tap" => 3, _ => 4 }; k.Merge = n switch { "burst" => .12f, "made" => .16f, "coin" => .03f, "buy" or "page" or "peg" => .15f, "lit" or "style" or "order" => .4f, _ => .045f };
        }
        public AudioClip Clip(string n) => clips.TryGetValue(n, out var c) ? c : null;
        public AudioSource Source(string n) { var g = new GameObject(n); g.transform.SetParent(root, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; a.dopplerLevel = 0; a.reverbZoneMix = 0; return a; }
        public Loop Make(string clip, float rise, float fall) { var a = Source("loop " + clip); a.loop = true; a.clip = Clip(clip); a.volume = 0; a.priority = 20; return new Loop { A = a, Rate = rise, Fall = fall }; }

        // ---------------------------------------------------------------- the contract
        /// <summary>Call from the first touch, click or key, and again when the tab comes back.</summary>
        public void Unlock() { asked = true; open = Web.Horn; wake = Mathf.Min(wake, .15f); AudioListener.pause = false; }
        public void Volumes(float ma, float mu, float sf) { master = Mathf.Clamp01(ma); music = Mathf.Clamp01(mu); sfx = Mathf.Clamp01(sf); }
        public void Play(string name, float vol = 1, float pitch = 1, Vector3? at = null)
        {
            if (!ready || string.IsNullOrEmpty(name)) return;
            if (name == "tink") { Hit(vol, pitch, at); return; }                                 // the glass agent's word for "it touched something just now"
            Sing(name, vol >= 1 && Soft.TryGetValue(name, out float q) ? q : vol, pitch, at, -1);
        }
        /// <summary>Lower the music for a moment so that something can be heard.</summary>
        public void Duck(float to, float seconds) { if (to <= duckTo || duckFor <= 0) { duckTo = to; duckFor = Mathf.Max(duckFor, seconds); } }

        void Sing(string name, float vol, float pitch, Vector3? at, int take)
        {
            if (!open || vol <= .001f || !Sound.Fine(pitch)) return; if (!kin.TryGetValue(name, out var k) && !(Also.TryGetValue(name, out var other) && kin.TryGetValue(other, out k))) return;
            float now = Now; var last = k.Latest; if (now - k.When < k.Merge && last != null && last.K == k && last.A.isPlaying) { last.Vol = Mathf.Min(1, last.Vol + vol * .2f); return; } k.When = now;
            int n = k.Takes.Length, i = take >= 0 ? Mathf.Min(take, n - 1) : n < 2 ? 0 : (k.Last + 1 + rng.Next(n - 1)) % n; k.Last = i; var c = k.Takes[i]; if (!c) return; if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); if (c.loadState != AudioDataLoadState.Loaded) return;   // still being unpacked: silence is better than late
            Voice best = null, old = null; int same = 0; for (int j = 0; j < Voices; j++) { var v = pool[j]; if (!v.A.isPlaying || now > v.Until) { best ??= v; continue; } if (v.K == k) { same++; if (old == null || v.Since < old.Since) old = v; } }
            if (same >= k.Max && old != null) best = old; if (best == null) { for (int j = 0; j < Voices; j++) if (best == null || pool[j].Vol * (1 + pool[j].Rank) / (1 + now - pool[j].Since) < best.Vol * (1 + best.Rank) / (1 + now - best.Since)) best = pool[j]; }
            pitch = Mathf.Clamp(pitch * R(1 - k.Wander, 1 + k.Wander), .2f, 3); var a = best.A; a.Stop(); a.clip = c; a.pitch = pitch; best.Vol = Mathf.Clamp01(vol) * R(.93f, 1); best.K = k; best.Since = now; best.Until = now + c.length / pitch + .1f; best.Rank = k.Tuned ? 2 : 0; k.Latest = best; a.volume = best.Vol * SfxGain; a.priority = 90; a.panStereo = Side(at); a.Play();
        }
        static float Side(Vector3? at) { if (at == null) return 0; var cam = G.Stage?.Cam; if (!cam) return 0; var v = cam.WorldToViewportPoint(at.Value); return v.z <= 0 || !Sound.Fine(v.x) ? 0 : Mathf.Clamp((v.x - .5f) * .9f, -.55f, .55f); }
        /// <summary>The same, a little later. Music cues and the second half of a gesture.</summary>
        public void Soon(float wait, string name, float vol = 1, float pitch = 1, int take = -1) { if (laters < later.Length) later[laters++] = new Later { At = Now + wait, Name = name, Vol = vol, Pitch = pitch, Take = take }; }

        // ---------------------------------------------------------------- a piece comes off the pipe
        /// <summary>Glass touched something. The first touch after letting go is the landing of that kind, the rest are small ones.</summary>
        void Hit(float vol, float pitch, Vector3? at)
        {
            if (fell != null) { var p = fell; fell = null; Land(p, Mathf.Clamp(vol + .25f, .5f, 1), at); return; }
            bool late = Now - fellAt > .9f; Sing(late ? "hang" : "made", vol * (late ? .8f : .55f), late ? 1 : Mathf.Clamp(pitch, .7f, 1.4f), at, -1);
        }
        void Land(Piece p, float vol, Vector3? at)
        {
            fellAt = Now; int k = Mathf.Clamp((int)p.Kind, 0, 11); string n = p.Colour == OGB.Rules.Colour.Moon && p.Kind >= Kind.Bauble ? "land_moon" : p.Shape == Shape.Jacks && k < 4 ? "land_tink" : Lands[k];
            // Bigger rings lower, thinner rings higher, and always by a step that stays in the key.
            float st = -12 * .7f * Mathf.Log(Mathf.Clamp(Sound.Fine(p.Size) ? p.Size : 1, .3f, 4), 2) + (p.Thin - .5f) * 7 + (p.Kind == Kind.Bead ? 5 : p.Kind == Kind.Bottle ? -5 : p.Kind == Kind.Bell ? -5 : p.Kind == Kind.Lens ? 7 : p.Kind == Kind.Cloche ? 5 : p.Kind == Kind.Moon ? -12 : 0); Sing(n, vol, Tone(Snap(st)), at, -1);
        }
        static readonly int[] Steps = { -17, -12, -7, -5, 0, 5, 7, 12, 17 }; static int Snap(float s) { int b = 0; for (int i = 0; i < Steps.Length; i++) if (Mathf.Abs(Steps[i] - s) < Mathf.Abs(b - s)) b = Steps[i]; return b; }
        static float Tone(float semis) => Mathf.Pow(2, semis / 12);
        void Forget() { fell = null; laters = 0; lastPlace = -1; lastLight = -1; score?.Reset(); }

        public void On(in Ev e)
        {
            if (!ready) return; var r = G.R; bool mine = e.P == null || e.P.By == 0; int chain = r != null ? r.Chain : 0; score.On(e); if (score.Home && e.Type != EvType.FinaleLetGo) return;   // on the way home there is only the score
            switch (e.Type)
            {
                case EvType.Gathered: Play("gather", .42f, Big(1.12f, .7f)); break;
                case EvType.BlowStart: if (r != null && r.Blob.Phase != Phase.Finale) Play("swoosh", .16f, .8f); break;
                case EvType.LetGo:
                    if (!mine || e.P == null) break; Play("crack", .62f, Big(1.15f, .62f)); Settle(e.P); if (e.P.Skin == OGB.Rules.Skin.Crackle) Play("sizzle", .7f); if (e.A == 1) { int c = Mathf.Clamp(Mathf.Max(chain, e.P.Chain), 1, 12); if (c >= 6 && c == topped) c += Tune[tuned++ & 7]; else { topped = c; tuned = 0; } c = Mathf.Clamp(c, 1, 12); Soon(.05f, "good", .60f + .03f * c, e.P.Kind >= Kind.Cloche ? .5f : e.P.Kind >= Kind.Lantern ? .75f : 1, c - 1); Duck(.55f, .5f + .08f * c); } break;
                case EvType.Burst: if (!mine) { Play("made", .5f); break; } fell = null; Play("burst", .95f, Big(1.1f, .55f)); if (r != null && r.Kind >= Kind.Lantern) Play("land_dome", .4f, 1.5f); Duck(.25f, .55f); break;
                case EvType.Paid: Coins(e); break;
                case EvType.NewStyle: Soon(.42f, "style", .75f); Duck(.5f, 1.4f); break;
                case EvType.OrderFilled: Soon(.28f, "order", .8f); break;
                case EvType.OrderNew: Play("chalk", .3f); break;
                case EvType.Bought: Play("peg", .85f, Up(e.Text)); Play("buy", .55f); if (e.Text is "wick" or "juno" or "twins" or "vicar" or "ines" or "osei") { Play("door", .7f); Soon(.75f, "person", .8f); } else if (e.Text == "bellows") Soon(.3f, "bellows", .8f); else if (e.Text is "coal" or "furnace" or "glory") Soon(.2f, "coals", .9f); Soon(.4f, "chalk", .5f); break;
                case EvType.Hung: if (mine) Soon(1.6f, "hang", .3f); break;
                case EvType.Light: Lights(e.A, (float)e.N); break;
                case EvType.CanOpen: Soon(.5f, "order", .6f, .5f); break;
                case EvType.PlaceOpened: Play("open", .9f); Soon(1.1f, "lit", .55f); Duck(.3f, 2); break;
                case EvType.PersonMade: Play("made", .30f, Tone(e.A % 3 == 0 ? 0 : e.A % 3 == 1 ? 5 : -5)); break;
                case EvType.TripBack: Play("cart", .75f); Soon(1.9f, "door", .75f); break;
                case EvType.CanRemelt: Soon(.6f, "pour", .35f, .8f); break;
                case EvType.Remelted: Play("pour", .95f); Duck(.15f, 3); Soon(3, "lit", .7f); break;
                case EvType.Letter: if (e.Text == null || e.Text.StartsWith("finale") || e.Text.StartsWith("end")) break; Play("page", .5f); Soon(.34f, "chalk", .16f, 1.3f); break;
                case EvType.AwayBack: Play("door", .7f); Soon(1, "page", .6f); break;
                case EvType.FinaleBegin: Play("bellows", .8f, .7f); break;
                case EvType.FinaleBeat: Soon(.02f, "good", .55f, .5f, Mathf.Clamp(e.A, 0, 7)); if (e.A > 0) Play("bellows", .7f, .62f); Play("creak", .35f, .3f); break;
                case EvType.FinaleReady: Play("good", .7f, .5f); break;
                case EvType.FinaleLetGo: Play("crack", .9f, .4f); break;
            }
        }
        /// <summary>If nobody reports the landing (glass that floats, or a view without glass), it lands by the clock.</summary>
        void Settle(Piece p) { fell = p; fellAt = Now; }
        float Big(float small, float large) { var r = G.R; return r == null ? 1 : Mathf.Lerp(small, large, (int)r.Kind / 11f); }
        static float Up(string id) { int h = 0; if (id != null) foreach (char c in id) h = h * 31 + c; return .9f + .2f * ((h & 0x7fff) % 100) / 100f; }
        void Coins(in Ev e)
        {
            double n = Math.Max(1, e.N), rich = G.R != null ? Math.Max(1, G.R.Glints) : 1; if (e.A > 0 || e.B > 0) { Play("coin", .13f, 1); return; }                                       // other people's money is a murmur
            int c = Mathf.Clamp(1 + (int)(5 * Math.Sqrt(n / rich)) + (n > 1000 ? 1 : 0), 1, 6), from = rng.Next(2); for (int i = 0; i < c; i++) Soon(.10f + .055f * i, "coin", .34f - .02f * i, 1, Mathf.Min(5, from + i));
        }
        void Lights(int place, float n)
        {
            float was = place == lastPlace ? lastLight : n; lastPlace = place; lastLight = n; if (n < was) return; for (int q = 1; q <= 4; q++) if (was < q * .25f && n >= q * .25f - .0001f) { Soon(.25f, "lit", .6f + .08f * q, 1, q == 4 ? 2 : q - 1); Duck(.45f, 2.2f); return; }
        }

        // ---------------------------------------------------------------- every frame
        public void Frame(float dt)
        {
            if (!ready) return; Now += dt; if (Web.On) open = asked && Web.Horn; float now = Now, un = dt; wake = Mathf.MoveTowards(wake, 1, un * 1.6f); AudioListener.volume = open ? master * wake : 0; if (!open) { return; }
            for (int i = laters - 1; i >= 0; i--) if (now >= later[i].At) { var l = later[i]; later[i] = later[--laters]; Sing(l.Name, l.Vol, l.Pitch, null, l.Take); }
            if (fell != null && now - fellAt > (fell.Kind >= Kind.Moonlet || fell.Colour == OGB.Rules.Colour.Moon ? .12f : .75f)) { var p = fell; fell = null; Land(p, .8f, null); }
            duckFor -= un; if (duckFor <= 0) duckTo = 1; duck += (duckTo - duck) * (1 - Mathf.Exp(-un * (duckTo < duck ? 14 : 2.2f))); float s = SfxGain; for (int i = 0; i < Voices; i++) { var v = pool[i]; if (v.A.isPlaying) v.A.volume = Mathf.Clamp01(v.Vol * s); }
            Glass(un, s); air.Frame(un, s); score.Frame(un);
        }

        /// <summary>What the hot glass is doing, as sound.</summary>
        void Glass(float dt, float s)
        {
            var r = G.R; var b = r?.Blob; if (b == null) return; bool fin = b.Phase == Phase.Finale, on = (b.Phase == Phase.Blowing || fin) && !score.Home; float big = (int)b.Kind / 11f, blow = Mathf.Clamp01(b.Blow), full = Mathf.Clamp01(b.Air / Mathf.Max(.2f, b.Air + b.Glass)), g = Mathf.Clamp01(b.Sing);
            // Breath: a hollow pipe. It darkens as the space inside grows.
            breath.Want = on ? .34f * Mathf.Pow(blow, .7f) * (1 - .45f * g) : 0; if (breath.A) breath.A.pitch = Mathf.Clamp(Mathf.Lerp(1.32f, .70f, big) * (1.12f - .30f * full) * (.94f + .08f * blow), .3f, 2);
            float sp = Mathf.Abs(b.Spin); turn.Want = Mathf.Clamp01((sp - .5f) / 9) * .24f; if (turn.A) turn.A.pitch = Mathf.Clamp((.75f + sp * .05f) * Mathf.Lerp(1.1f, .6f, big), .4f, 1.7f);
            // The glass complains as it cools and stretches, in rather the same way as a boat.
            if (on && blow > .3f) { creakIn -= dt * (g > .3f ? .4f + 1.6f * g + (b.Sing > b.SingHigh ? 1.8f : 0) : .1f) * (fin ? .4f : 1); if (creakIn <= 0) { creakIn = R(.45f, 1.1f); Play("creak", .16f + .26f * g, Mathf.Lerp(1.25f, .42f, big) * (.9f + .3f * g)); } } else creakIn = .4f;
            Song(b, on, fin, big, dt); breath.Run(dt, s); turn.Run(dt, s); sing.Run(dt, s); sing5.Run(dt, s); sing8.Run(dt, s);
        }
        /// <summary>The singing note: climbs an octave to the note of this kind, sits exactly on it while the moment lasts (and a fifth joins in), then goes sharp and starts to shake.</summary>
        void Song(Blob b, bool on, bool fin, float big, float dt)
        {
            float x = Sound.Fine(b.Sing) ? b.Sing : 0, lo = Mathf.Max(.2f, b.SingLow), hi = Mathf.Max(lo + .01f, b.SingHigh), top = Mathf.Max(hi + .05f, b.SingBurst); int note = Note[Mathf.Clamp((int)b.Kind, 0, 11)]; if (fin) note = 62; float m, v, v5 = 0, v8 = 0, shake = 0;
            if (!on || x < .1f) { sing.Want = sing5.Want = sing8.Want = 0; singing = false; return; }
            float up = Mathf.Clamp01((x - .1f) / (lo - .1f)); if (x < lo) { m = note - 12 * Mathf.Pow(1 - up, 1.35f); v = .04f + .30f * up * up; }
            else if (x <= hi || fin) { m = note; v = .44f; v5 = .20f; v8 = G.R.Chain >= 3 || fin ? .10f : .05f; if (!singing && !fin) { singing = true; Play("made", .4f, Tone(note - 62 > 12 ? 12 : 0)); Duck(.5f, .4f); } }
            else { float z = Mathf.Clamp01((x - hi) / (top - hi)); m = note + 1.6f * z * z; v = .46f + .18f * z; v5 = .22f; v8 = .10f + .16f * z; shake = z; }
            if (x > lo * .8f && !fin) Duck(.72f, .15f); float t = Now; m += Mathf.Sin(t * (31 + 22 * shake)) * .32f * shake; sing.Want = v; sing5.Want = v5; sing8.Want = v8; float p = Tone(m - 74); if (big > .8f) { sing.Want *= 1.3f; }
            if (sing.A) { float q = sing.A.pitch, w = Mathf.Clamp(p, .12f, 3); sing.A.pitch = sing.Vol < .01f ? w : Mathf.Lerp(q, w, 1 - Mathf.Exp(-dt * 26)); } if (sing5.A) sing5.A.pitch = Mathf.Clamp(p * (note % 12 == 11 || note % 12 == 6 ? 1.33484f : 1.49831f) * (1 + .012f * shake * Mathf.Sin(t * 19)), .12f, 3); if (sing8.A) sing8.A.pitch = Mathf.Clamp(p * 2 * (1 - .009f * shake), .12f, 3);
        }
    }
}
