using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The crater. The moon, half in the ground. Everybody is here with a lamp, and an airship's worth of breath.</summary>
    public sealed class CraterSet : StageSet
    {
        float lipY = 13, gantryH = 12, pump; Transform gantry, bellows, bellowsTop, airship; Vector3 shipAt; Material crackMat; Lamp crack, sky; readonly Lamp[] camp = new Lamp[5];
        public CraterSet(Stage s) : base(s, "crater") { }
        public override float UnitOf(Kind k) => k == Kind.Moon ? 20 : 4.6f;
        protected override void Layout()
        {
            Air = Place.Crater; Handy = false; Hearth = new Vector3(-9.6f, 1.7f, -8.4f); PipeLen = 60; Lip.localRotation = Quaternion.Euler(0, 0, -90); lipY = LipY(4.6f); Lip.localPosition = new Vector3(-4, lipY, 0); Tray.localPosition = new Vector3(14, 8, -4); Wet = false;
            // Moonlets go up and stay up.
            for (int i = 0; i < HookN; i++) { float a = i * 2.399f, k = Mathf.Sqrt((i + .6f) / HookN), x = Mathf.Sin(a) * k * 118 + 8, z = 14 + StageKit.Rnd(i, 4) * 46, y = 36 + (1 - k) * 34 + StageKit.Rnd(i, 6) * 14 - Mathf.Abs(x) * .06f; Hang(i, new Vector3(x, y, z), 0, 0); Rock(Hooks[i].gameObject, new Vector3(1.6f, 1.1f, 1.2f), new Vector3(4, 14, 4), .16f + StageKit.Rnd(i) * .1f); }
        }
        static float LipY(float u) => 7.6f + u * 1.32f;
        protected override void Dress()
        {
            Put("craterfloor", 0, 0, 0, 0, 2.4f); Put("craterfloor", new Vector3(20, -3.0f, 60), Quaternion.Euler(0, 130, 0), new Vector3(13, 5, 13)); /* the same ground once more, far larger: the plain round it and the hills behind */ var fm = Put("fallenmoon", 34, -7, 188, 0, 1.0f); if (fm) StageKnow.SetLit(fm, .35f); fallen = fm;
            string[] sh = { "shard_a", "shard_b", "shard_c" }; for (int i = 0; i < 16; i++) { float a = (i * 137.5f + 20) * Mathf.Deg2Rad, r = 34 + StageKit.Rnd(i, 7) * 60; var p = new Vector3(Mathf.Sin(a) * r, -.6f, Mathf.Cos(a) * r + 18); if (p.z < -6 && Mathf.Abs(p.x) < 40) continue; Put(sh[i % 3], p, Quaternion.Euler(StageKit.Rnd(i, 8) * 16 - 8, i * 73, StageKit.Rnd(i, 9) * 20 - 10), Vector3.one * (1.1f + StageKit.Rnd(i, 11) * 2.2f)); }
            var ga = Put("gantry", -16, 0, 0); if (ga && Box(ga, out var gb)) { gantry = ga.transform; gantryH = Mathf.Max(1, gb.max.y); } var be = Put("bellows", -19, 0, -8, 24, 2.4f); bellows = be ? be.transform : null; bellowsTop = Node(be, "~top"); if (bellowsTop) top0 = bellowsTop.localRotation;
            var ai = Put("airship", -48, 6, 50, 62, 1.0f); if (ai) { airship = ai.transform; shipAt = airship.localPosition; Pane_(ai, .1f); Rope(new Vector3(-40, 0, 38), shipAt + new Vector3(2, 1, -2), 1.2f, .09f); Rope(new Vector3(-52, 0, 42), shipAt + new Vector3(-4, 1, -2), 1.2f, .09f); }
            Pane_(Put("tent", 17, 0, -4, 24, 1.2f), .05f); Pane_(Put("tent", 24, 0, 3, 40, 1.35f), .30f); Pane_(Put("tent", -27, 0, 4, -34, 1.3f), .55f); Pane_(Put("tent", 31, 0, 14, 30, 1.4f), .75f); Put("cart", 11, 0, -8.5f, 60, 1.1f); Put("crate", 13, 0, -7, 20, 1.3f); Put("crate", 14.4f, 0, -6.4f, 50, 1.2f); Put("barrel", 12.6f, 0, -5.4f, 0, 1.2f); Put("boulder", -34, -.5f, -6, 40, 2.2f); Put("boulder", 38, -.5f, -2, 140, 2.6f); Put("hill", 0, -12, 330, 0, 1.4f);
            var fu = Put("furnace", -10, 0, -7.5f, -20, 1.8f); if (fu) StageKnow.SetLit(fu, 1); Light(new Vector3(-9.4f, 2, -9.2f), StageKit.Hdr(0xFF7A30, 12), 20, -1, .18f);
            crack = Light(new Vector3(20, 22, 78), StageKit.Hdr(0xBFD2FF, 9), 110, -1, .03f); sky = Light(new Vector3(-20, 44, -40), StageKit.Hdr(0x93AEEA, 2.2f), 120, -1, 0);
            Vector3[] c = { new(17, 2.6f, -6), new(25, 2.8f, 0), new(-27, 2.8f, 1), new(31, 3, 11), new(2, 3, 14) }; for (int i = 0; i < 5; i++) camp[i] = Light(c[i], StageKit.Hdr(0xFFB05A, 11), 20, .04f + i * .2f, .07f);
            Person("wick", 4.0f, 0, -13, 6, 0, 0, Villager.Job.Lamp, 1.15f); Person("juno", -5.6f, 0, -12.2f, -10, 0, 1, Villager.Job.Lamp, 1.15f); Person("twins", -14.6f, 0, -10.6f, -20, 0, 2, Villager.Job.Pump, 1.15f); Person("vicar", 7.2f, 0, -11.8f, 14, 0, 3, Villager.Job.Lamp, 1.15f); Person("ines", -1.4f, 0, -13.4f, -3, 0, 4, Villager.Job.Lamp, 1.15f); Person("osei", 10.4f, 0, -10.8f, 20, 0, 5, Villager.Job.Lamp, 1.15f); Person("orla", 1.4f, 0, -14.2f, 2, 2, -1, Villager.Job.Lamp, 1.15f);
            string[] who = { "folk_a", "folk_b", "folk_c", "folk_d" }; for (int i = 0; i < 26; i++) { float a = Mathf.Lerp(-68, 68, StageKit.Rnd(i, 12)) * Mathf.Deg2Rad, r = 15 + StageKit.Rnd(i, 13) * 20; var p = new Vector3(Mathf.Sin(a) * r * 1.2f, 0, 8 - Mathf.Cos(a) * r * .75f); var v = Person(who[i % 4], p.x, 0, p.z, -Mathf.Atan2(-p.x, 14) * Mathf.Rad2Deg * .6f, i < 5 ? 0 : .06f + (i - 5) * .043f, -1, i % 3 == 0 ? Villager.Job.Stand : Villager.Job.Lamp, 1.1f, p * 1.7f + Vector3.forward * 4); if (v.Here && v.Does == Villager.Job.Lamp) Carry(v, i); }
            foreach (var v in folk) if (v.Who >= 0 && v.Does == Villager.Job.Lamp) Carry(v, 40 + v.Who);
            Fore("shard_b", -1.02f, -1.06f, .45f, .75f, new Vector3(0, 40, -14)); Fore("shard_a", 1.06f, -1.12f, .38f, .55f, new Vector3(0, 120, 12));
        }
        GameObject fallen; Quaternion top0 = Quaternion.identity; float crackLit = -1;
        /// <summary>A lantern in the raised hand. Its own glow is drawn; only the camps throw real light.</summary>
        void Carry(Villager v, int i) { var arm = Node(v.T.gameObject, "~armR"); var g = StageKit.Model("lampcage", arm ? arm : v.T); if (!g) return; float s = Mathf.Max(.01f, Size(g)); g.transform.localScale = Vector3.one * (.34f / s); g.transform.localPosition = new Vector3(0, arm ? -.60f : 1.1f, arm ? -.04f : -.4f); g.transform.localRotation = Quaternion.Euler(-95, i * 40, 0); StageKnow.SetLit(g, 1); }
        public override Shot View(View v)
        {
            float u = Mathf.Max(Unit, 3.6f); var glass = new Vector3(-4 + u * 1.7f, lipY - u * .3f, 0);
            switch (v)
            {
                case OGB.View.Door: return new Shot(new Vector3(2, 2.2f, -11), 17, 8, 4, 4, .08f, 0, 1.05f);
                case OGB.View.Window: return new Shot(new Vector3(6, 34, 50), 150, 84, -4, -2, .0f, 0, 1.15f);
                case OGB.View.Away: return new Shot(new Vector3(0, 18, 10), 70, 42, 3, 2, 0, 0, 1.1f);
            }
            return new Shot(glass, u * 12, Mathf.Max(36, u * 9.6f), 4, -1.5f, .10f, 0, 1.25f);
        }
        /// <summary>The last breath, from close by the bellows to so far away that the people are only lights.</summary>
        public Shot Finale(float beat)
        {
            float b = Mathf.Clamp(beat, 0, 8) / 8, e = b * b * (3 - 2 * b); var glass = new Vector3(-4 + Unit * .9f * (.35f + b), lipY - Unit * .15f, 0);
            var near = new Shot(new Vector3(-7, 6.5f, -6), 30, 17, 26, -4, 0, 0, 1.2f); var far = new Shot(glass + new Vector3(6, 2, 0), 230, 176, -12, 1, .04f, 0, 1.15f); var s = Shot.Lerp(near, far, Mathf.Pow(e, .8f)); s.Yaw = Mathf.Lerp(26, -14, b) + Mathf.Sin(b * 9) * 3; return s;
        }
        public Vector3 GlassAt => Lip.position;
        protected override void Live(float dt)
        {
            lipY = LipY(Unit); Lip.localPosition = new Vector3(-4, lipY, 0); if (gantry) { float k = (lipY + Unit * .5f) / gantryH; gantry.localScale = new Vector3(k, k, k); gantry.localPosition = new Vector3(-4 - 9 * k, 0, 0); }
            float want = StageKnow.Blow > .1f ? Mathf.Sin(T * 2.3f) * .5f + .5f : 0; pump = StageKit.Toward(pump, want, 7, dt); StageKnow.Pump = pump; if (bellowsTop) bellowsTop.localRotation = Quaternion.Euler(-13 * (1 - pump), 0, 0) * top0;
            if (airship) { airship.localPosition = shipAt + new Vector3(Mathf.Sin(T * .23f) * 1.3f, Mathf.Sin(T * .31f) * .8f, Mathf.Sin(T * .17f)); airship.localRotation = Quaternion.Euler(Mathf.Sin(T * .29f) * 2, 62 + Mathf.Sin(T * .13f) * 4, Mathf.Sin(T * .37f) * 2.5f); }
            if (crack != null) crack.Boost = .55f + .6f * Lit; if (sky != null) sky.Boost = .5f + .8f * Lit; float cl = .3f + .9f * Lit; if (fallen && Mathf.Abs(cl - crackLit) > .02f) { crackLit = cl; StageKnow.SetLit(fallen, cl); }
            float hum = StageKnow.Finale != null && StageKnow.Finale.On && StageKnow.Blow > .1f ? 1 : 0; foreach (var v in folk) v.Hum = hum;
        }
    }
}
