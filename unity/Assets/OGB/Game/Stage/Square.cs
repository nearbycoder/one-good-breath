using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The square after rain. You wheeled the bench outside, and somebody has put strings up between the chimneys.</summary>
    public sealed class SquareSet : StageSet
    {
        static readonly Vector3 LipAt = new(-.15f, 1.62f, 0);
        static readonly Vector3[] A = { new(-5.0f, 3.95f, 3.4f), new(-6.4f, 5.0f, 6.2f), new(-8.4f, 6.4f, 9.6f) }, B = { new(5.2f, 4.05f, 3.4f), new(7.0f, 5.2f, 6.2f), new(9.0f, 6.7f, 9.6f) }; static readonly float[] Low = { .75f, .95f, 1.2f };
        Lamp fire;
        public SquareSet(Stage s) : base(s, "square") { }
        public override float UnitOf(Kind k) => k == Kind.Bell ? .24f : .19f;
        protected override void Layout()
        {
            Air = Place.Square; Hearth = new Vector3(-3.4f, .95f, 1.3f); PipeLen = 2.6f; Lip.localPosition = LipAt; Lip.localRotation = Quaternion.Euler(0, 0, -90); Tray.localPosition = new Vector3(1.5f, .55f, .6f); WaterY = .02f; WaterArea = new Bounds(new Vector3(0, 0, 4), new Vector3(30, .1f, 28));
            for (int i = 0; i < HookN; i++) { int row = i % 3, c = i / 3; float t = .5f + ((c & 1) == 0 ? 1 : -1) * (.055f + (c / 2) * .115f) + (row - 1) * .02f; Hang(i, Sag(A[row], B[row], Low[row], t) + Vector3.down * (.12f + .10f * StageKit.Rnd(i, 3)), .22f, .006f); }
        }
        protected override void Dress()
        {
            Put("cobbles", 0, 0, 4, 0, 1.35f); Put("hill", 0, -3, 150, 0, 1); for (int i = 0; i < 3; i++) Rope(A[i], B[i], Low[i], .014f, 28);
            Pane_(Put("pub", -6.6f, 0, 11.5f, -14), .22f); Pane_(Put("house_a", -12.2f, 0, 6.2f, -58), .40f); Pane_(Put("house_b", 1.0f, 0, 15.2f, 3), .12f); Pane_(Put("house_c", 8.4f, 0, 11.6f, 20), .55f); Pane_(Put("house_d", 12.6f, 0, 5.6f, 60), .68f); Pane_(Put("church", 13.5f, 0, 27, 14), .90f);
            Pane_(Put("house_c", -15, 0, 17, -30), .62f); Pane_(Put("house_a", -4.6f, 0, 24, -4), .48f); Pane_(Put("house_d", 6.2f, 0, 25, 8), .80f); Pane_(Put("house_b", 21, 0, 16, 40), .72f);
            Put("well", 3.5f, 0, 5.0f, 20); Put("bench", -2.0f, 0, .05f, 0, 1.45f); Put("cart", -5.4f, 0, 5.4f, 34); Put("barrel", -3.9f, 0, 8.3f); Put("barrel", -4.6f, 0, 8.0f, 60, .92f); Put("sign", -3.3f, 0, 8.6f, -14); Put("flowerbox", 6.2f, 0, 7.5f, 20); Put("steps", 1.0f, 0, 10.6f, 3); Put("wall_low", 9.2f, 0, 5.6f, 62); Put("wall_low", -9.2f, 0, 4.4f, -66); Put("crate", 1.9f, 0, 1.3f, 24); Put("crate", 2.5f, 0, 1.0f, -20, .8f); Put("bucket", 1.0f, 0, .9f, 0, 1.1f);
            var fu = Put("furnace", -3.7f, 0, 1.9f, -34, 1.05f); if (fu) StageKnow.SetLit(fu, 1); fire = Light(new Vector3(-3.2f, 1.0f, 1.0f), StageKit.Hdr(0xFF6E22, 8), 8.5f, -1, .18f);
            Post(-5.0f, 3.4f, .0f); Post(5.2f, 3.4f, .26f); Post(-6.4f, 6.2f, .5f); Post(7.0f, 6.2f, .74f);
            Light(new Vector3(-5.6f, 2.0f, 9.2f), StageKit.Hdr(0xFFB25A, 7), 7.5f, .22f, .05f); Light(new Vector3(1.0f, 2.2f, 12.6f), StageKit.Hdr(0xFFA860, 5), 6.5f, .12f, .04f); Light(new Vector3(8.0f, 2.2f, 9.2f), StageKit.Hdr(0xFFB86A, 6), 7, .55f, .04f); Light(new Vector3(-9.4f, 2.4f, 5.6f), StageKit.Hdr(0xFFA24A, 5), 7, .40f, .04f); Light(new Vector3(12, 5, 23), StageKit.Hdr(0xFFD9A0, 10), 14, .90f, .02f);
            Person("wick", 1.9f, 0, 2.6f, 14, 0, 0, Villager.Job.Work); Person("juno", -4.5f, 0, 3.0f, -14, 0, 1, Villager.Job.Work); Person("twins", 3.0f, 0, 2.9f, 22, 0, 2, Villager.Job.Carry); Person("vicar", -2.4f, 0, 4.5f, -10, 0, 3, Villager.Job.Work); Person("ines", 4.6f, 0, 3.6f, 30, 0, 4, Villager.Job.Work); Person("osei", .5f, 0, 5.4f, 4, 0, 5, Villager.Job.Work);
            Person("folk_a", -1.4f, 0, 6.3f, -8, .24f, from: new Vector3(-4.6f, 0, 10)); Person("folk_c", 2.2f, 0, 6.6f, 10, .30f, from: new Vector3(1, 0, 13)); Person("folk_b", -3.6f, 0, 6.0f, -20, .45f, from: new Vector3(-6, 0, 10)); Person("folk_d", 5.4f, 0, 5.2f, 34, .52f, from: new Vector3(8, 0, 10)); Person("folk_c", -.3f, 0, 8.0f, -2, .62f, from: new Vector3(1, 0, 13)); Person("folk_a", 4.4f, 0, 7.6f, 16, .70f, from: new Vector3(8, 0, 10)); Person("folk_d", -5.6f, 0, 7.2f, -26, .78f, from: new Vector3(-6, 0, 10)); Person("folk_b", 1.1f, 0, 7.4f, 5, .86f, from: new Vector3(1, 0, 13)); Person("orla", 6.8f, 0, 4.4f, 44, 2);
            Fore("lampcage", .97f, .82f, .50f, .46f, new Vector3(0, 20, 0)); Fore("barrel", -1.02f, -1.05f, .62f, .62f, new Vector3(0, 10, 0));
        }
        void Post(float x, float z, float at) { var g = Put("lamppost", x, 0, z); float y = Box(g, out var b) ? b.max.y - .32f : 3.6f; Light(new Vector3(x, y, z), StageKit.Hdr(0xFFAE55, 9), 8, at, .06f, g); }
        public override Shot View(View v)
        {
            float u = Mathf.Max(Unit, .15f); var glass = LipAt + new Vector3(u * 1.9f, -u * .1f, 0);
            switch (v)
            {
                case OGB.View.Door: return new Shot(new Vector3(2.4f, 1.15f, 3.4f), 4.2f, 2.9f, 6, 3, .05f, 0, 1.05f);
                case OGB.View.Window: return new Shot(new Vector3(.4f, 3.1f, 7), 13.5f, 7.6f, -3, 2, .0f, 0, 1.15f);
                case OGB.View.Away: return new Shot(new Vector3(0, 2.6f, 5), 9, 6, 4, 5, 0, 0, 1.1f);
            }
            return new Shot(glass, u * 13, u * 14.5f, -5, 3.5f, -.02f, 0, 1.25f);
        }
        protected override void Live(float dt) { if (fire != null) fire.Boost = .8f + .35f * StageKnow.Blow; }
    }
}
