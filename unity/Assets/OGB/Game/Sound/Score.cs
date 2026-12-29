using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>
    /// The score. A place has three stems of the same length that start on the same sample: the bed is always there, the movement comes with the light, the joy when it is nearly full.
    /// A good chain borrows from both early. The finale is seven layers over the sixteen bars that all five tunes share; one more joins at every beat.
    /// </summary>
    public sealed class Score
    {
        sealed class Track { public string Name; public string[] Clips; public AudioSource[] A; public float[] Want, Vol; public float Level, Goal, Up = .5f, Down = .5f, Began; public bool Started, Loop = true, Keep; public double At; }
        static readonly string[] Places = { "bench", "square", "harbour", "observatory", "crater" };
        readonly Sound S; readonly Transform root; readonly System.Collections.Generic.List<Track> tracks = new(); Track now; int place = -1, beat = -1; enum Mode { Place, Finale, LetGo, Credits } Mode mode; float since, hold = 1, chain, sync; bool creditsDue, near;
        /// <summary>Seconds after letting go when the way home is over and the credits may begin. The cue is written to the pictures in Stage/Finale.cs.</summary>
        const float CueEnds = 37.6f;
        public Score(Sound s, Transform r) { S = s; root = r; }
        public void Reset() { mode = Mode.Place; place = -1; beat = -1; creditsDue = false; chain = 0; }

        /// <summary>From letting go until the credits: nothing but the cue.</summary>
        public bool Home => mode == Mode.LetGo;
        public void On(in Ev e)
        {
            switch (e.Type)
            {
                case EvType.FinaleBegin: mode = Mode.Finale; beat = 0; hold = 1; Switch("finale", 2.5f, 1.2f); break;
                case EvType.FinaleBeat: if (mode != Mode.Finale) { mode = Mode.Finale; Switch("finale", 1.5f, 1); } beat = Mathf.Max(beat, e.A); break;
                case EvType.FinaleReady: beat = 8; break;
                case EvType.FinaleLetGo: mode = Mode.LetGo; since = 0; creditsDue = false; Switch("letgo", .12f, .01f); break;
                case EvType.Credits: creditsDue = true; if (mode != Mode.LetGo) { since = CueEnds; mode = Mode.LetGo; } break;
            }
        }

        // ---------------------------------------------------------------- tracks
        Track Load(string n)
        {
            foreach (var x in tracks) if (x.Name == n) return x; var t = new Track { Name = n, Loop = n != "letgo" && n != "credits" };
            if (n == "finale") { t.Clips = new string[7]; for (int i = 0; i < 7; i++) t.Clips[i] = "m_finale_" + i; } else if (!t.Loop) t.Clips = new[] { "m_" + n }; else t.Clips = new[] { "m_" + n + "_bed", "m_" + n + "_move", "m_" + n + "_joy" };
            int k = t.Clips.Length; t.A = new AudioSource[k]; t.Want = new float[k]; t.Vol = new float[k]; for (int i = 0; i < k; i++) { var a = t.A[i] = S.Source("music " + t.Clips[i]); a.clip = S.Clip(t.Clips[i]); a.loop = t.Loop; a.priority = 0; a.volume = 0; a.ignoreListenerPause = false; if (a.clip && a.clip.loadState == AudioDataLoadState.Unloaded) a.clip.LoadAudioData(); } t.Began = S.Now; tracks.Add(t); return t;
        }
        void Switch(string n, float outIn, float inIn) { var t = Load(n); foreach (var x in tracks) if (x != t) { if (x.Goal > 0 || x.Level > 0) x.Goal = 0; x.Down = 1 / Mathf.Max(.05f, outIn); } t.Keep = false; t.Goal = 1; t.Up = 1 / Mathf.Max(.05f, inIn); now = t; }
        /// <summary>Decode a cue before it is needed.</summary>
        void Ahead(string n) { foreach (var x in tracks) if (x.Name == n) return; Load(n).Keep = true; }
        /// <summary>All stems or none: they only begin once every one of them is decoded, on one moment of the sound card's clock.</summary>
        void Begin(Track t)
        {
            foreach (var a in t.A) if (a.clip && a.clip.loadState != AudioDataLoadState.Loaded) { if (a.clip.loadState == AudioDataLoadState.Unloaded) a.clip.LoadAudioData(); if (a.clip.loadState != AudioDataLoadState.Failed) return; }
            t.At = AudioSettings.dspTime + .08; foreach (var a in t.A) if (a.clip) a.PlayScheduled(t.At); t.Started = true; t.Began = S.Now; for (int i = 0; i < t.Vol.Length; i++) t.Vol[i] = t.Want[i];
        }
        void Drop(Track t) { foreach (var a in t.A) { if (!a) continue; var c = a.clip; a.Stop(); a.clip = null; if (c) c.UnloadAudioData(); Object.Destroy(a.gameObject); } tracks.Remove(t); if (now == t) now = null; }

        // ---------------------------------------------------------------- every frame
        public void Frame(float dt)
        {
            var r = G.R; if (r == null) return; since += dt; int at = (int)(G.Stage != null ? G.Stage.Shown : r.Place);
            switch (mode)
            {
                case Mode.Place: if (r.Finale.On && !r.Finale.LetGo) { mode = Mode.Finale; beat = r.Finale.Beat; Switch("finale", 2, 1.5f); break; } if (at != place || now == null) { place = at; Switch(Places[Mathf.Clamp(at, 0, 4)], 2.4f, 2.8f); } near = at == 4 && !r.Ended && r.LightOf(Place.Crater) > .9; if (near) Ahead("finale"); PlaceMix(r, dt); break;
                case Mode.Finale: if (!r.Finale.On) { Reset(); break; } if (beat >= 3) Ahead("letgo"); FinaleMix(r, dt); break;
                case Mode.LetGo: if (now != null && now.Name == "letgo") now.Want[0] = 1; if (since > 12) Ahead("credits"); if (creditsDue && since > CueEnds) { mode = Mode.Credits; Switch("credits", 1.6f, .3f); } else if (since > 60) Reset(); break;
                case Mode.Credits: if (now != null) { now.Want[0] = 1; if (now.Started && S.Now - now.Began > 4 && !now.A[0].isPlaying) Reset(); } break;
            }
            float g = S.MusicGain; for (int k = tracks.Count - 1; k >= 0; k--)
            {
                var t = tracks[k]; if (t.Keep) { if (mode == Mode.Place && !near) Drop(t); continue; } bool wait = t.Goal <= 0 && now != null && now != t && !now.Started && mode != Mode.LetGo && Fresh(now); if (!wait) t.Level = Mathf.MoveTowards(t.Level, t.Started ? t.Goal : 0, dt * (t.Goal > t.Level ? t.Up : t.Down)); if (!t.Started && t.Goal > 0) Begin(t); if (t.Goal <= 0 && t.Level <= .001f && !wait) { Drop(t); continue; }
                float level = t.Level * t.Level * (3 - 2 * t.Level); for (int i = 0; i < t.A.Length; i++) { t.Vol[i] += (t.Want[i] - t.Vol[i]) * (1 - Mathf.Exp(-dt * 1.1f)); t.A[i].volume = Mathf.Clamp01(t.Vol[i] * level * g); }
            }
            if ((sync += dt) > 3) { sync = 0; Together(); }
        }
        /// <summary>If a stem has slipped (a phone that slept, a tab that stalled) the others are put back beside it.</summary>
        void Together() { if (now == null || !now.Started || S.Now - now.Began < 2 || now.A.Length < 2 || !now.Loop) return; var a = now.A[0]; if (!a.clip || !a.isPlaying) return; float t = a.time, len = a.clip.length; for (int i = 1; i < now.A.Length; i++) { var b = now.A[i]; if (!b.clip) continue; if (!b.isPlaying) { b.Play(); b.time = t; continue; } float d = Mathf.Abs(b.time - t); if (d > len * .5f) d = len - d; if (d > .07f) b.time = Mathf.Min(t, len - .05f); } }

        /// <summary>The old music waits for the new to be decoded, but not for ever.</summary>
        bool Fresh(Track t) => S.Now - t.Began < 6;
        static float Rise(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        void PlaceMix(GameRules r, float dt)
        {
            if (now == null || now.A.Length < 3) return; float lit = G.Stage != null ? G.Stage.Lit : (float)r.LightOf((Place)place); if (!Sound.Fine(lit)) lit = 0; chain += (r.Chain - chain) * (1 - Mathf.Exp(-dt * .5f));
            // Every time round, something sits out, so a minute of music lasts longer than a minute.
            int p = now.Started ? (int)((S.Now - now.Began) / 60) : 0; bool talk = G.Stage != null && G.Stage.View is View.Wall or View.Shelf or View.Door; float quiet = talk ? .7f : 1;
            float move = Mathf.Max(Rise(.04f, .4f, lit), .85f * Rise(1.2f, 5, chain)), joy = Mathf.Max(Rise(.42f, .92f, lit), .75f * Rise(4, 8, chain)); if (p % 4 == 2) joy *= .35f; if (p % 4 == 3) move *= .55f;
            now.Want[0] = (1.12f - .12f * move) * quiet; now.Want[1] = move * quiet; now.Want[2] = joy * quiet;
        }
        void FinaleMix(GameRules r, float dt)
        {
            if (now == null || now.A.Length < 7) return; hold += ((r.Finale.Ready ? 1 : Mathf.Clamp01(r.Blob.Blow)) - hold) * (1 - Mathf.Exp(-dt * 2)); float k = .42f + .58f * hold; bool ready = beat >= 8;
            // Holding is what keeps them playing. Stop, and only the glass goes on, waiting.
            for (int i = 0; i < 7; i++) { float on = i == 0 ? 1.15f : beat >= i ? 1 : 0; if (ready) on = i switch { 0 => 1.2f, 1 => .9f, 4 => .8f, 5 => .55f, _ => 0 }; now.Want[i] = on * (i == 0 ? 1 : i is 1 or 4 ? .6f + .4f * hold : k * hold); }
        }
    }
}
