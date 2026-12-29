using System;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering.Universal;

namespace OGB
{
    /// <summary>Keeps the picture moving: measures frames, trims resolution and then quality when it is slow for 5 s, limits the frame rate, idles when nobody looks, and writes memory lines for long tests.</summary>
    public static class Perf
    {
        /// <summary>Averages over the last second or so, milliseconds and frames per second, and the worst frame of the last 5 s.</summary>
        public static float Ms { get; private set; } = 16.7f; public static float Fps => 1000 / Mathf.Max(.1f, Ms); public static float Worst { get; private set; }
        /// <summary>Resolution scale in use, .6 .. 1.</summary>
        public static float Scale { get; private set; } = 1;
        public static bool Focused = true; public static bool Free;                 // Free: tests run as fast as they can and never lower anything
        /// <summary>One line a minute with memory, for soak tests (-ogb "soak on").</summary>
        public static bool Soak;
        static float slow, grace = 6, worstT, worst, sum; static int n, dropped; static double soakAt; static float good; static bool scaled;

        public static float Target => Application.isMobilePlatform || Web.Phone ? 30 : Web.On ? 40 : 55;   // a calm game: glass that bends the light is worth more than the last ten frames
        /// <summary>Loading, a change of place or a change of quality is no proof of a slow machine.</summary>
        public static void Grace(float s = 3) { grace = Mathf.Max(grace, s); slow = 0; }

        public static void ApplyCap()
        {
            if (Free) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; return; }
            int cap = G.Prefs?.FrameCap ?? 0; bool phone = Application.isMobilePlatform;
            if (!Focused && !Web.On) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 15; return; }
            if (cap > 0) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = cap; }
            else if (phone) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; }
            else { QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; }
        }

        public static void Frame()
        {
            float ms = Time.unscaledDeltaTime * 1000; if (ms <= 0) return; Ms = Mathf.Lerp(Ms, Mathf.Min(ms, 250), 1 - Mathf.Exp(-ms / 900)); worst = Mathf.Max(worst, ms); worstT += ms; if (worstT > 5000) { Worst = worst; worst = 0; worstT = 0; }
            sum += ms; n++; if (Soak && Time.realtimeSinceStartupAsDouble > soakAt) { soakAt = Time.realtimeSinceStartupAsDouble + 60; Log(); }
            if (grace > 0) { grace -= Mathf.Min(ms, 100) / 1000; return; }
            if (Free || !Focused || G.Prefs == null || ms > 1000) return; float target = Target; int cap = G.Prefs.FrameCap; if (cap > 0) target = Mathf.Min(target, cap * .92f);
            if (Fps < target * .87f) { slow += ms / 1000; good = 0; } else { slow = Mathf.Max(0, slow - ms / 500); good += ms / 1000; }
            if (slow > 5) { slow = 0; Lower(); }
            // calm for a minute after resolution was trimmed: give a little back, once. If that was too much it is taken away again and stays away.
            else if (good > 60 && Scale < 1 && !scaled && G.Prefs.Tier < 0) { scaled = true; good = 0; SetScale(Mathf.Min(1, Scale + .1f)); Grace(2); }
        }
        static void Lower()
        {
            Grace(2.5f); int tier = 0; try { tier = G.Gfx?.Tier ?? 0; } catch { }
            if (Scale > (tier > 1 ? .86f : tier == 1 ? .66f : .61f)) SetScale(Scale - (tier > 0 ? .15f : .1f));
            else if (tier > 0 && G.Prefs.Tier < 0) { dropped++; SetScale(1); Main.Try("Gfx.SetTier", () => G.Gfx.SetTier(tier - 1)); ApplyCap(); }
            else if (Scale > .61f) SetScale(Scale - .1f); else { grace = 60; return; }
            Debug.Log($"PERF {Fps:0} fps was too slow, now tier {(G.Gfx != null ? G.Gfx.Tier : 0)} scale {Scale:0.00}");
        }
        /// <summary>Scale 1 is whatever the tier asked for: every tier has its own pipeline asset with its own resolution.</summary>
        public static void SetScale(float s) { Scale = Mathf.Clamp(s, .5f, 1); try { var a = UniversalRenderPipeline.asset; if (a == null) return; if (a != asset) { asset = a; full = a.renderScale; } a.renderScale = full * Scale; } catch (Exception e) { Main.Report("Perf.Scale", e); } }
        static UniversalRenderPipelineAsset asset; static float full = 1;

        /// <summary>One line: average frame, memory in MB, objects alive. Leaks show as numbers that only go up.</summary>
        public static string Line()
        {
            float avg = n > 0 ? sum / n : Ms; sum = 0; n = 0; const float M = 1 / 1048576f;
            return $"PERF t {Time.realtimeSinceStartup:0} avg {avg:0.0} ms worst {Mathf.Max(worst, Worst):0} tier {(G.Gfx != null ? G.Gfx.Tier : -1)} scale {Scale:0.00} mono {GC.GetTotalMemory(false) * M:0.0} unity {Profiler.GetTotalAllocatedMemoryLong() * M:0.0} gfx {Profiler.GetAllocatedMemoryForGraphicsDriver() * M:0.0} meshes {Resources.FindObjectsOfTypeAll<Mesh>().Length} mats {Resources.FindObjectsOfTypeAll<Material>().Length} tex {Resources.FindObjectsOfTypeAll<Texture>().Length} objects {Resources.FindObjectsOfTypeAll<GameObject>().Length} save {Save.Bytes / 1024} KB errors {Main.Errors}";
        }
        public static void Log() => Debug.Log(Line());
    }
}
