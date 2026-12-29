using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The workshop at night. Furnace on the left, one cold window on the right, and the glass between them.</summary>
    public sealed class BenchSet : StageSet
    {
        static readonly Vector3 LipAt = new(-.40f, .884f, -.90f), Mouth = new(-1.74f, .92f, .92f), Pane = new(1.27f, 1.60f, 2.06f);
        Transform door; Lamp fire, moon; float open, pots; GameObject[] owned; static readonly string[] OwnedId = { "gloves", "bell", "book", "copybook", "coal", "cart", "annealer", "bellows", "lamplighter" };
        Villager cat;
        public BenchSet(Stage s) : base(s, "bench") { }
        public override float UnitOf(Kind k) => k switch { Kind.Marble => .023f, Kind.Bead => .027f, Kind.Bauble => .032f, Kind.Bottle => .036f, _ => .036f };
        protected override void Layout()
        {
            Air = Place.Bench; Hearth = Mouth + new Vector3(.06f, 0, -.16f); Pail = new Vector3(.62f, .34f, -.45f); PipeLen = 1; Lip.localPosition = LipAt; Lip.localRotation = Quaternion.Euler(0, 0, -90); Tray.localPosition = new Vector3(-.17f, .757f, -.74f); WaterY = 0; WaterArea = new Bounds(new Vector3(0, 0, -.6f), new Vector3(6, .1f, 5.4f));
            // The first marble, on its own, where the window can find it.
            Hang(0, new Vector3(-.06f, 1.055f, -.36f), 1.50f, .0014f);
            for (int i = 1; i < HookN; i++) { int row = (i - 1) % 3, c = (i - 1) / 3; float side = (c & 1) == 0 ? 1 : -1, x = -.30f + side * (.17f + (c / 2) * .29f + row * .08f) + (row == 1 ? -.05f : .04f), z = .02f + row * .56f, y = 1.20f + row * .115f + StageKit.Rnd(i, 1) * .13f - c * .006f; Hang(i, new Vector3(x, y, z + StageKit.Rnd(i, 2) * .14f), 2.60f - y, .0016f); }
        }
        protected override void Dress()
        {
            Put("workshop", 0, 0, 0); Put("bench", LipAt.x - .62f, 0, LipAt.z + .06f); var f = Put("furnace", -1.74f, 0, 1.44f, -3); door = Node(f, "~door"); Put("marver", new Vector3(LipAt.x + .40f, 0, LipAt.z + .22f), Quaternion.Euler(0, 2, 0), new Vector3(1.1f, .895f, 1.15f));
            Put("rafter", -.2f, 2.60f, .02f); Put("rafter", -.2f, 2.60f, 1.16f); Put("annealer", -.28f, 0, 1.62f, 0); Put("shelf", 2.34f, 1.34f, -.55f, 90); Put("shelf", 2.34f, 1.74f, -.55f, 90); Put("shelf", -.12f, 1.20f, 1.90f);
            Put("stool", .74f, 0, .62f, 20); Put("bucket", .62f, 0, -.45f, 40); Put("crate", 1.62f, 0, 1.42f, -18); Put("crate", 2.06f, 0, .98f - .95f, 30); Put("bellows", -2.10f, 0, -.35f, -60, .38f);
            Jars(); Put("stool", -.92f, 0, .30f, 30); cat = Person("cat", -.92f, .45f, .30f, -14, -1);
            // The tools you own turn up round the bench.
            owned = new[] { Put("t_gloves", new Vector3(-1.16f, .86f, -1.02f), Quaternion.Euler(0, 24, 8), Vector3.one * .8f), Put("t_bell", new Vector3(2.40f, 2.1f, .30f), Quaternion.Euler(0, 90, 0), Vector3.one), Put("t_book", new Vector3(-.02f, 1.62f, 1.86f), Quaternion.identity, Vector3.one * .8f), Put("t_copybook", new Vector3(.40f, 1.40f, 1.90f), Quaternion.identity, Vector3.one * .6f), Put("t_coal", new Vector3(-1.05f, .46f, .80f), Quaternion.Euler(0, 20, 0), Vector3.one), Put("t_cart", new Vector3(2.44f, 1.2f, 1.45f), Quaternion.Euler(0, 90, 0), Vector3.one), Put("t_annealer", new Vector3(-.28f, 1.75f, 1.93f), Quaternion.identity, Vector3.one * .8f), Put("t_bellows", new Vector3(-2.44f, 1.75f, .1f), Quaternion.Euler(0, -90, 0), Vector3.one), Put("t_lamplighter", new Vector3(2.44f, 1.95f, 1.2f), Quaternion.Euler(0, 90, 0), Vector3.one) };
            fire = Light(Mouth + new Vector3(.10f, .12f, -.40f), StageKit.Hdr(0xFF8438, 5.6f), 4.2f, -1, .20f); moon = Light(new Vector3(1.15f, 1.7f, 1.5f), StageKit.Hdr(0x86B0FF, 2.4f), 3.4f, -1, 0);
            Hung(.42f, 1.96f, .62f, .20f); Hung(-1.0f, 1.98f, -.10f, .45f); Hung(1.75f, 2.0f, .10f, .70f); Hung(.12f, 2.05f, 1.55f, .92f);
            // Apprentices have their own corners; neighbours come in out of the cold when it gets warm in here.
            Person("wick", 1.22f, 0, .46f, 24, 0, 0, Villager.Job.Work); Person("juno", -.84f, 0, .72f, -8, 0, 1, Villager.Job.Work); Person("twins", 1.74f, 0, .90f, 30, 0, 2, Villager.Job.Work); Person("vicar", .82f, 0, 1.52f, 12, 0, 3, Villager.Job.Work); Person("ines", 1.34f, 0, 1.50f, 20, 0, 4, Villager.Job.Work); Person("osei", -.66f, 0, 1.34f, -10, 0, 5, Villager.Job.Work);
            Vector3 doorway = new(2.7f, 0, .60f); Person("folk_b", 2.05f, 0, .48f, 48, .5f, -1, Villager.Job.Stand, 1, doorway); Person("folk_d", 1.98f, 0, 1.24f, 36, .75f, -1, Villager.Job.Stand, 1, doorway);
            Fore("t_jacks", -.84f, .90f, .52f, .52f, new Vector3(0, 40, 24)); Fore("bucket", .98f, -1.16f, .60f, .50f, new Vector3(0, 30, 0));
        }
        void Hung(float x, float y, float z, float at) { var g = Put("lampcage", x, y - .40f, z); Wire(new Vector3(x, 2.62f, z), 2.62f - y, .004f); Light(new Vector3(x, y - .20f, z), StageKit.Hdr(0xFFA24A, 1.5f), 2.1f, at, .07f, g); }
        void Jars() { int[] dye = { 0xE08A1E, 0x1F3FB8, 0xB0152A, 0x2FA58E, 0xB9E03A, 0xDDE6FF }; string[] id = { "amber", "cobalt", "ruby", "sea", "vaseline", "moon" }; for (int i = 0; i < 6; i++) { var g = Put("jar", new Vector3(2.32f, 1.70f, -1.10f + i * .21f), Quaternion.Euler(0, 60 + i * 20, 0), Vector3.one); if (!g) continue; Stand(g, 1.36f + (i % 2) * .40f); StageKnow.SetTint(g, StageKit.Hdr(dye[i], 1.2f), .9f); } }
        /// <summary>Tools are modelled hanging from their top. This stands one on a shelf instead.</summary>
        static void Stand(GameObject g, float y) { if (Box(g, out var b)) { var p = g.transform.localPosition; p.y = y - b.min.y * g.transform.localScale.y; g.transform.localPosition = p; } }
        public override Shot View(View v)
        {
            float u = Mathf.Max(Unit, .02f); var glass = LipAt + new Vector3(u * 1.9f, -u * .25f, 0);
            switch (v)
            {
                case OGB.View.Shelf: return new Shot(new Vector3(2.28f, 1.52f, -.55f), 1.75f, 1.10f, 78, 2, .05f, .0f, 1.05f);
                case OGB.View.Door: return new Shot(new Vector3(1.72f, 1.02f, .85f), 1.70f, 1.60f, 32, 2, .02f, 0, 1.15f);
                case OGB.View.Window: return new Shot(Pane + new Vector3(-.10f, -.10f, 0), 1.55f, 1.45f, 6, -2, .04f, 0, 1.1f);
                case OGB.View.Pot: return new Shot(Mouth + new Vector3(0, .04f, 0), 1.0f, 1.1f, -16, 6, .05f, 0, 1.15f);
                case OGB.View.Away: return new Shot(new Vector3(-.1f, 1.20f, .5f), 2.4f, 2.0f, -2, 2, 0, 0, 1.25f);
            }
            var s = new Shot(glass, u * 10.8f, u * 11.6f, -3, 4, .02f, 0, 1.35f); if (S.Titled) { s.W *= 1.35f; s.H *= 1.3f; s.Up = -.30f; } return s;
        }
        protected override void Live(float dt)
        {
            float blow = StageKnow.Blow; open = StageKit.Toward(open, S.View == OGB.View.Pot ? 1 : .32f + .25f * blow, 3, dt); if (door) door.localRotation = Quaternion.Euler(0, -112 * (1 - open), 0);
            if (fire != null) fire.Boost = .75f + .35f * open + .25f * blow + .12f * StageKnow.Level("furnace"); if (moon != null) moon.Boost = 1.15f - .5f * Lit;
            if (owned != null) for (int i = 0; i < owned.Length; i++) if (owned[i]) { bool on = StageKnow.Level(OwnedId[i]) > 0; if (owned[i].activeSelf != on) owned[i].SetActive(on); }
        }
        /// <summary>Close on the very first marble, with the moon in it.</summary>
        public Shot First(float t) => new(Root.InverseTransformPoint(Hooks[0].position) + new Vector3(0, -.030f, 0), Mathf.Lerp(.34f, .17f, t), Mathf.Lerp(.30f, .15f, t), Mathf.Lerp(-24, -9, t), Mathf.Lerp(7, 2, t), .04f, 0, 1);
    }
}
