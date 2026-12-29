using System;
using UnityEngine;

namespace OGB
{
    /// <summary>Settings. Kept apart from the save, so that starting again does not turn the music back on. Change a field, then call Apply().</summary>
    [Serializable]
    public sealed class Prefs
    {
        /// <summary>Volumes 0..1. Mute wins over all of them.</summary>
        public float Master = .9f, Music = .7f, Sfx = .9f; public bool Mute;
        /// <summary>-1 = chosen for this machine, else 0 Low, 1 Medium, 2 High, 3 Ultra.</summary>
        public int Tier = -1;
        /// <summary>Text size .85 .. 1.5, screen shake 0 .. 1.</summary>
        public float TextSize = 1, Shake = 1;
        public bool ReducedMotion, Flashes = true;
        /// <summary>Colour-blind help: names and shapes next to every colour.</summary>
        public bool ColourCues;
        /// <summary>One press starts the breath, the next one lets go.</summary>
        public bool HoldToggle;
        /// <summary>The assist: lets go by itself at a safe moment.</summary>
        public bool LetGoForMe;
        public bool HideHud, ShowFps;
        /// <summary>Frame limit: 0 = as the screen wants, else 30, 60, 120.</summary>
        public int FrameCap;
        /// <summary>The Graphics lab: bit n-1 = technique n is on.</summary>
        public int Lab = 0xFFF;
        /// <summary>First-launch hints already shown, a bit each. The UI owns the meaning.</summary>
        public int Seen;

        /// <summary>Sent after every Apply, for anybody who keeps a copy of a setting.</summary>
        public event Action Changed;

        const string Key = "ogb.prefs";
        public static Prefs Load()
        {
            var p = new Prefs();
            try { var s = PlayerPrefs.GetString(Key, ""); if (s != "") JsonUtility.FromJsonOverwrite(s, p); else p.ReducedMotion = Web.ReducedMotion; }
            catch (Exception e) { Debug.LogWarning("prefs unreadable, using the usual ones: " + e.Message); p = new Prefs(); }
            p.Tidy(); return p;
        }
        void Tidy()
        {
            Master = Ok(Master, .9f, 0, 1); Music = Ok(Music, .7f, 0, 1); Sfx = Ok(Sfx, .9f, 0, 1); TextSize = Ok(TextSize, 1, .85f, 1.5f); Shake = Ok(Shake, 1, 0, 1); Tier = Mathf.Clamp(Tier, -1, 3); if (FrameCap != 0) FrameCap = Mathf.Clamp(FrameCap, 30, 240); Lab &= 0xFFF;
        }
        static float Ok(float v, float usual, float a, float b) => float.IsNaN(v) || float.IsInfinity(v) ? usual : Mathf.Clamp(v, a, b);

        public bool Tech(int n) => (Lab >> (n - 1) & 1) != 0;
        public void SetTech(int n, bool on) { if (on) Lab |= 1 << (n - 1); else Lab &= ~(1 << (n - 1)); Apply(); }

        /// <summary>Pushes every setting to whoever obeys it, tells the listeners, and saves.</summary>
        public void Apply(bool save = true)
        {
            Tidy(); float m = Mute ? 0 : Master;
            Main.Try("Sound.Volumes", () => G.Sound?.Volumes(m, Music, Sfx));
            Main.Try("Gfx.Tech", () => { if (G.Gfx == null) return; if (Tier >= 0 && G.Gfx.Tier != Tier) G.Gfx.SetTier(Tier); for (int n = 1; n <= 12; n++) if (G.Gfx.Tech(n) != Tech(n)) G.Gfx.SetTech(n, Tech(n)); });
            Perf.ApplyCap(); Main.Try("Prefs.Changed", () => Changed?.Invoke());
            if (save && !Script.Busy) Save();
        }
        public void Save() { try { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); } catch (Exception e) { Debug.LogWarning("prefs not saved: " + e.Message); } }
        /// <summary>Back to how it came out of the box.</summary>
        public void Reset() { int seen = Seen; JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Prefs { Seen = seen }), this); Apply(); }
    }
}
