using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The hill above the clouds. A broken dome to glaze, a garden to keep warm, and a man with a telescope and nothing to point it at.</summary>
    public sealed class ObservatorySet : StageSet
    {
        static readonly Vector3 LipAt = new(-1.2f, 7.6f, 2), Drum = new(14, 0, 19); float lipY = 7.6f;
        readonly Transform[] beds = new Transform[5]; Transform tube, gantry; readonly Transform[] arms = new Transform[5]; readonly Lamp[] warm = new Lamp[4]; float gantryTop = 9;
        public ObservatorySet(Stage s) : base(s, "observatory") { }
        public override float UnitOf(Kind k) => k == Kind.Dome ? 2.1f : 1.35f;
        static Vector3 Bed(int i) => i switch { 0 => new(-6.4f, 0, -5.6f), 1 => new(-2.2f, 0, -6.8f), 2 => new(2.4f, 0, -6.6f), 3 => new(6.4f, 0, -5.2f), _ => new(-9.6f, 0, -2.6f) };
        protected override void Layout()
        {
            Air = Place.Observatory; Handy = false; PipeLen = 15; Lip.localPosition = LipAt; Lip.localRotation = Quaternion.Euler(0, 0, -90); Tray.localPosition = new Vector3(5, .05f, -1); WaterY = .02f; WaterArea = new Bounds(new Vector3(0, 0, 4), new Vector3(60, .1f, 60));
            // Cloches in the garden, panes in the dome, and a few that simply hang about in the cold.
            for (int i = 0; i < HookN; i++)
            {
                if (i % 2 == 0) { int c = i / 2; var b = Bed(c % 5); Hang(i, b + new Vector3(((c / 5) - .8f) * 1.5f, 1.55f + .25f * StageKit.Rnd(i), .25f - (c / 5) * .35f), 0, 0); }
                else { int c = i / 2; float a = (-155 + c * 27.5f) * Mathf.Deg2Rad, el = (18 + (c % 3) * 22) * Mathf.Deg2Rad; Hang(i, Drum + new Vector3(Mathf.Cos(a) * Mathf.Cos(el) * 7.4f, 8.6f + Mathf.Sin(el) * 7.2f, Mathf.Sin(a) * Mathf.Cos(el) * 7.4f), 0, 0); Rock(Hooks[i].gameObject, Vector3.zero, new Vector3(3, 8, 3), .5f); }
            }
        }
        protected override void Dress()
        {
            Put("terrace", 0, 0, 0); var o = Put("observatory", Drum.x, 0, Drum.z, -20); Pane_(o, .5f); var te = Put("telescope", -8.6f, 0, 6.5f, 24, 1.25f); tube = Node(te, "~tube"); var or = Put("orrery", 7.6f, 0, -3.4f, 10, 1.5f); for (int i = 0; i < 5; i++) arms[i] = Node(or, "~arm" + i); Put("chartdesk", 10.6f, 0, -4.2f, 34); Put("steps", 13.0f, 0, 10.2f, -20, 1.2f);
            for (int i = 0; i < 5; i++) beds[i] = Put("plantbed", Bed(i).x, 0, Bed(i).z, (i - 2) * 7)?.transform;
            var ga = Put("gantry", -7.5f, 0, 2, 0); if (ga && Box(ga, out var gb)) { gantryTop = Mathf.Max(1, gb.max.y); gantry = ga.transform; gantry.localScale = Vector3.one * Mathf.Clamp((LipAt.y + 1.6f) / gantryTop, .3f, 3); }
            Put("pine", -17, -1.5f, 12, 0, 1.2f); Put("pine", -20, -2, 5, 80, 1.05f); Put("pine", -14.5f, -1.8f, 20, 160, 1.35f); Put("pine", 24, -2, 9, 40, 1.15f); Put("pine", 27, -3, 18, 200, 1.4f); Put("boulder", -13, -.2f, -2.5f, 30); Put("boulder", 16.5f, -.3f, -2, 200, .8f); Put("boulder", -15, -.6f, 4, 90, 1.5f);
            Put("hill", 0, -58, 230); Put("hill", 90, -50, 190, -50); Pane_(Put("village_far", -42, -34, 150, 10, 1.2f), .30f); Pane_(Put("village_far", 30, -38, 175, -20, 1.0f), .62f); Put("fallenmoon", -70, -52, 330, 20, 1.0f); Put("wall_low", -11.5f, 0, -6.6f, -40); Put("bench", -5.2f, 0, 1.2f, 0, 1.6f);
            for (int i = 0; i < 4; i++) { var b = Bed(new[] { 1, 2, 0, 3 }[i]); warm[i] = Light(b + new Vector3(.4f, 1.5f, -.4f), StageKit.Hdr(0xD6FF9A, 5), 5.5f, .12f + i * .22f, .02f); }
            Post(-10.8f, -5.6f, 0); Post(11.6f, -6.4f, .26f); Post(-11.5f, 8, .50f); Light(Drum + new Vector3(-1, 6, -1), StageKit.Hdr(0xFFC27A, 20), 22, .50f, .03f); Light(Drum + new Vector3(-4, 3, -7.6f), StageKit.Hdr(0xFFB060, 13), 13, .25f, .04f); Light(Drum + new Vector3(0, 12, 0), StageKit.Hdr(0xFFE0B0, 22), 26, .75f, .02f); Light(new Vector3(-8.6f, 4.5f, 5), StageKit.Hdr(0xFFC890, 14), 11, .60f, .04f); Light(new Vector3(0, 16, -14), StageKit.Hdr(0x9FC8FF, 16), 34, .97f, 0);
            Person("wick", -4.2f, 0, -8.2f, -10, 0, 0, Villager.Job.Work); Person("juno", -9.2f, 0, -6.0f, -26, 0, 1, Villager.Job.Work); Person("twins", 4.6f, 0, -7.6f, 16, 0, 2, Villager.Job.Work); Person("vicar", 8.4f, 0, -7.4f, 24, 0, 3, Villager.Job.Work); Person("ines", .2f, 0, -8.6f, 2, 0, 4, Villager.Job.Work); Person("osei", 10.0f, 0, -3.0f, 30, 0, 5, Villager.Job.Work);
            string[] who = { "folk_b", "folk_d", "folk_a", "folk_c" }; for (int i = 0; i < 9; i++) { float x = -7.8f + i * 2.05f; Person(who[i % 4], x, 0, -3.2f + (i % 3) * .8f, x * 2.4f, .22f + i * .08f, from: new Vector3(16, 0, -2 + i)); }
            Fore("pine", -1.02f, -.95f, .50f, 1.1f, new Vector3(0, 0, 6)); Fore("telescope", 1.06f, -1.12f, .42f, .60f, new Vector3(0, 200, 0));
        }
        void Post(float x, float z, float at) { var g = Put("lamppost", x, 0, z); float y = Box(g, out var b) ? b.max.y - .32f : 3.6f; Light(new Vector3(x, y, z), StageKit.Hdr(0xFFB762, 14), 11, at, .05f, g); }
        public override Shot View(View v)
        {
            float u = Mathf.Max(Unit, 1.1f); var glass = new Vector3(LipAt.x + u * 1.8f, lipY - u * .4f, LipAt.z);
            switch (v)
            {
                case OGB.View.Door: return new Shot(new Vector3(2.5f, 1.5f, -6), 11, 5.4f, 8, 4, .05f, 0, 1.05f);
                case OGB.View.Window: return new Shot(new Vector3(2, 6, 60), 78, 42, 10, 7, -.05f, 0, 1.15f);
                case OGB.View.Away: return new Shot(new Vector3(3, 6, 6), 30, 19, 6, 6, 0, 0, 1.1f);
            }
            return new Shot(glass, u * 12.5f, Mathf.Max(17.5f, u * 11), 5, 3, .17f, 0, 1.2f);
        }
        /// <summary>From here you can see everything: the credits are read against this.</summary>
        public Shot Valley(float t) => new(new Vector3(Mathf.Lerp(-34, 10, t), Mathf.Lerp(-16, -9, t), 140), 120, 74, Mathf.Lerp(-6, 5, t), Mathf.Lerp(6, 3, t), -.12f, 0, 1.1f);
        protected override void Live(float dt)
        {
            float y = LipAt.y; lipY = y; if (gantry) { float k = Mathf.Clamp((y + 1.6f) / gantryTop, .3f, 3); gantry.localScale = Vector3.one * k; }
            // Things grow in the warm, one bed after another.
            for (int i = 0; i < beds.Length; i++) if (beds[i]) { float g = Mathf.Lerp(.35f, 1.1f, StageKit.Ease((Lit - i * .16f) / .35f)); beds[i].localScale = new Vector3(1, StageKit.Toward(beds[i].localScale.y, g, .6f, dt), 1); }
            if (tube) tube.localRotation = Quaternion.Euler(Mathf.Sin(T * .11f) * 5, Mathf.Sin(T * .07f) * 14, 0); for (int i = 0; i < 5; i++) if (arms[i]) arms[i].localRotation = Quaternion.Euler(0, T * (22 - i * 4) * (.2f + .8f * Lit) + i * 70, 0);
        }
    }
}
