using System;
using System.Collections.Generic;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The tool wall: five lengths of plank with everything you could own hanging on it. What you have taken down leaves its shape in the soot.</summary>
    public sealed class ToolWall : StageSet
    {
        public const float Step = 4;
        static readonly string[][] Ids =
        {
            new[] { "block", "jacks", "paddle", "optic", "longdrop", "twin", "cane", "murrine", "leaf", "thread", "crackle", "chair", "gloves", "tweezers", "mallet" },
            new[] { "gather", "furnace", "glory", "annealer", "coal", "skylight", "hood" },
            new[] { "lungs", "cheeks", "whistle", "overtone", "bellows", "chorus" },
            new[] { "amber", "cobalt", "ruby", "sea", "vaseline", "moon", "frit", "mix", "book" },
            new[] { "wick", "juno", "twins", "vicar", "ines", "osei", "teach", "copybook", "cart", "bell", "lamplighter", "song" },
        };
        static readonly int[] Dyes = { 0xE08A1E, 0x1F3FB8, 0xB0152A, 0x2FA58E, 0xB9E03A, 0xDDE6FF };
        sealed class Item { public string Id; public int Section, Slot; public Transform Peg, Swing; public GameObject Body, Ghost; public Vector3 At; public float Lift, Want, Gone, Drop, Seed, Bottom; public bool Taken; }
        readonly List<Item> items = new(); readonly Dictionary<string, Item> byId = new(); int layout = -1; float eyeX; Lamp warm, warm2, cold; string lit;
        public ToolWall(Stage s) : base(s, "wall") { }
        protected override void Layout() { Unit = .03f; Wet = false; Air = Place.Bench; Handy = false; }
        public override float UnitOf(Kind k) => .03f;
        protected override void Dress()
        {
            for (int i = -1; i <= 5; i++) for (int y = 0; y < 3; y++) Put("pegwall", i * Step, y * 2 - 1, 0, 0, 1);
            for (int s = 0; s < Ids.Length; s++) for (int k = 0; k < Ids[s].Length; k++)
            {
                var it = new Item { Id = Ids[s][k], Section = s, Slot = k, Seed = items.Count * 2.17f }; it.Peg = Spot("peg " + it.Id, Vector3.zero); it.Swing = Spot("swing", Vector3.zero, it.Peg); it.Body = Make(it, it.Swing); items.Add(it); byId[it.Id] = it;
                it.Taken = Closed(it); if (it.Taken) { it.Gone = 1; Soot(it, 1); }
            }
            warm = Light(new Vector3(0, 2.6f, -1.5f), StageKit.Hdr(0xFFB063, 5.2f), 5.5f, -1, .06f); warm2 = Light(new Vector3(0, .7f, -1.2f), StageKit.Hdr(0xFF7A2C, 1.6f), 4, -1, .16f); cold = Light(new Vector3(0, 3.6f, -2), StageKit.Hdr(0x7FA6FF, 1.1f), 6, -1, 0); Arrange(true);
        }
        GameObject Make(Item it, Transform parent)
        {
            int who = Array.IndexOf(StageKnow.People, it.Id), hue = Array.IndexOf(Ids[3], it.Id); if (it.Section != 3 || hue > 5) hue = -1; var g = StageKit.Model(who >= 0 ? it.Id : hue >= 0 ? "jar" : "t_" + it.Id, parent); if (!g) return null; var t = g.transform;
            // Everything gets the same share of wall, however big it is in life. People hang as peg dolls.
            if (Box(g, out var b)) { float k = Mathf.Min(.40f / Mathf.Max(.01f, b.size.x), .46f / Mathf.Max(.01f, b.size.y)); k = Mathf.Min(k, .60f / Mathf.Max(.01f, b.size.z)); if (who < 0 && hue < 0) k = Mathf.Min(k, 1.7f); t.localScale = Vector3.one * k; t.localPosition = new Vector3(-b.center.x * k, -b.max.y * k - .02f, -b.max.z * k - .03f); it.Bottom = -b.size.y * k - .02f; }
            if (hue >= 0) StageKnow.SetTint(g, StageKit.Hdr(Dyes[hue], 1.3f), .9f); return g;
        }
        /// <summary>The model squashed flat against the planks and rubbed with smoke.</summary>
        void Soot(Item it, float a)
        {
            if (!it.Ghost && it.Body) { it.Ghost = UnityEngine.Object.Instantiate(it.Body, it.Peg, false); var t = it.Ghost.transform; it.Ghost.SetActive(true); var s = t.localScale; t.localScale = new Vector3(s.x * 1.03f, s.y * 1.03f, s.z * .0002f); var p = t.localPosition; p.z = -.012f; t.localPosition = p; var m = StageKit.Mat("OGBSoot"); foreach (var r in it.Ghost.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = m; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } }
            if (it.Ghost) it.Ghost.SetActive(a > .01f);
        }
        static bool Closed(Item it) => StageKnow.Closed(it.Id);
        /// <summary>Wide screens get long rows, tall screens get tall columns. Every tool keeps its own peg either way.</summary>
        void Arrange(bool now)
        {
            int want = S.Rig.Aspect < .8f ? 0 : S.Rig.Aspect < 1.25f ? 1 : 2; if (want == layout && !now) return; layout = want;
            foreach (var it in items) { int n = Ids[it.Section].Length, cols = Cols(n), rows = (n + cols - 1) / cols, r = it.Slot / cols, c = it.Slot % cols, inRow = r == rows - 1 ? n - r * cols : cols; float x = (c - (inRow - 1) * .5f) * DX, y = Mid + ((rows - 1) * .5f - r) * DY + .24f; x += (StageKit.Rnd(it.Slot, it.Section) - .5f) * .05f; y += (StageKit.Rnd(it.Slot, it.Section + 9) - .5f) * .05f; it.At = new Vector3(it.Section * Step + x, y, 0); it.Peg.localPosition = it.At; }
        }
        const float DX = .56f, DY = .70f, Mid = 2.0f;
        int Cols(int n) => layout == 0 ? (n > 9 ? 3 : n > 6 ? 3 : 2) : layout == 1 ? (n > 12 ? 4 : n > 9 ? 4 : 3) : n > 12 ? 5 : n > 9 ? 6 : n > 7 ? 5 : n > 6 ? 4 : 3;
        public override Shot View(View v)
        {
            Arrange(false); int s = Mathf.Clamp(S.Section, 0, 4), n = Ids[s].Length, cols = Cols(n), rows = (n + cols - 1) / cols; bool tall = layout == 0;
            // room above for the purse and the section names
            float a = S.Rig.Aspect, card = tall ? 0 : Mathf.Lerp(.36f, .24f, Mathf.InverseLerp(1.3f, 2.4f, a));   // the card with the price takes this much of the right side
            return new Shot(new Vector3(s * Step, Mid - .06f, -.05f), (cols * DX + .10f) / (1 - card - .04f), (rows * DY + .06f) / (tall ? .50f : .74f), 0, 2, tall ? .20f : -.02f, -card, .95f);
        }
        public override void Heard(in Ev e)
        {
            if (e.Type != EvType.Bought || e.Text == null || !byId.TryGetValue(e.Text, out var it)) return; bool closed = Closed(it); if (!Dressed) return;
            if (e.A <= 0) { it.Taken = false; it.Gone = 0; it.Drop = 1; if (it.Body) it.Body.SetActive(true); Soot(it, 0); return; }
            it.Gone = .001f; it.Taken = closed;
        }
        /// <summary>Lifted off the wall a little and lit, because somebody is looking at it.</summary>
        public void Lift(string id) => lit = id;
        public bool Peg(string id, out Vector3 at) { at = default; if (id == null || !byId.TryGetValue(id, out var it)) return false; at = Root.TransformPoint(it.At + new Vector3(0, Mathf.Min(it.Bottom, -.2f) - .02f, -.12f)); return On && it.Section == S.Section; }
        public Vector3 Middle(string id) => id != null && byId.TryGetValue(id, out var it) ? Root.TransformPoint(it.At + new Vector3(0, it.Bottom * .5f, -.1f)) : Vector3.zero;
        protected override void Live(float dt)
        {
            eyeX = StageKit.Toward(eyeX, S.Section * Step, 4, dt); Vector3 focus = new(eyeX, 2.6f, -1.5f); if (lit != null && byId.TryGetValue(lit, out var h)) focus = Vector3.Lerp(focus, new Vector3(h.At.x, h.At.y + .35f, -.95f), .75f);
            warm.P = Vector3.Lerp(warm.P, focus, 1 - Mathf.Exp(-5 * dt)); warm2.P = new Vector3(eyeX - 1.3f, .5f, -1.1f); cold.P = new Vector3(eyeX + 1.9f, 3.7f, -1.9f);
            foreach (var it in items)
            {
                if (Mathf.Abs(it.Section * Step - eyeX) > Step * 1.6f) continue; float want = it.Id == lit && !it.Taken ? 1 : 0; it.Lift = StageKit.Toward(it.Lift, want, 9, dt); float x = 0, y = 0, z = -.13f * it.Lift, tilt = 0;
                if (it.Gone > 0 && it.Gone < 1)
                {   // off the peg, a swing towards you, and down out of the picture; the next one, if there is one, is already in the queue
                    it.Gone += dt / .62f; float g = Mathf.Clamp01(it.Gone); y = .22f * Mathf.Sin(Mathf.Min(1, g * 1.5f) * Mathf.PI * .5f) - 2.6f * g * g * g; z -= 1.0f * StageKit.Ease(g); tilt = -36 * g; if (g >= 1) { it.Gone = 1; Soot(it, it.Taken ? 1 : 0); if (it.Taken) { if (it.Body) it.Body.SetActive(false); } else { it.Gone = 0; it.Drop = 1; } }
                }
                if (it.Drop > 0) { it.Drop = Mathf.Max(0, it.Drop - dt / .5f); float d = it.Drop; y += .55f * d * d; tilt += Mathf.Sin(d * 14) * 9 * d; }
                float s = it.Lift * Mathf.Sin(T * 3.1f + it.Seed) * 5 + Mathf.Sin(T * .9f + it.Seed) * .5f; it.Swing.localPosition = new Vector3(x, y, z); it.Swing.localRotation = Quaternion.Euler(tilt + it.Lift * 5, 0, s);
            }
        }
        /// <summary>After a load or a re-melt: hang everything the way the rules say it is.</summary>
        public void Sync() { if (!Dressed) return; foreach (var it in items) { it.Taken = Closed(it); it.Gone = it.Taken ? 1 : 0; if (it.Body) it.Body.SetActive(!it.Taken); Soot(it, it.Taken ? 1 : 0); } }
    }
}
