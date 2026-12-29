using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The harbour. The pipe hangs from the crane over black water, and the lighthouse has been dead since the moon came down.</summary>
    public sealed class HarbourSet : StageSet
    {
        static readonly Vector3 LipAt = new(-.4f, 3.7f, 0); const float Deck = 2.6f; static readonly Vector3 House = new(17, 1.2f, 58);
        Transform beam, head, chain; Material beamMat; float turn, burn; Lamp big; 
        public HarbourSet(Stage s) : base(s, "harbour") { }
        public override float UnitOf(Kind k) => k == Kind.Lens ? .72f : .5f;
        protected override void Layout()
        {
            Air = Place.Harbour; Hearth = new Vector3(-7.6f, Deck + 1, -1.1f); PipeLen = 6.5f; Lip.localPosition = LipAt; Lip.localRotation = Quaternion.Euler(0, 0, -90); Tray.localPosition = new Vector3(3.6f, .5f, 2); WaterY = 0; WaterArea = new Bounds(new Vector3(20, 0, 60), new Vector3(220, .1f, 180));
            // Two out of three float. The rest hang in the rigging.
            int f = 0, r = 0; for (int i = 0; i < HookN; i++)
            {
                if (i % 3 != 2) { float a = f * 2.399f, d = 2.2f + 1.55f * Mathf.Sqrt(f) * 1.35f; var p = new Vector3(2.6f + Mathf.Sin(a) * d * 1.25f, .62f, 8.5f + Mathf.Cos(a) * d * 1.1f); p.x = Mathf.Max(p.x, -4.2f + p.z * .12f); Hang(i, p, 0, 0); Rock(Hooks[i].gameObject, new Vector3(.05f, .10f, .05f), new Vector3(5, 9, 5), .9f + StageKit.Rnd(i) * .35f); f++; }
                else { float t = .5f + ((r & 1) == 0 ? 1 : -1) * (.07f + (r / 2) * .125f); Hang(i, Sag(new Vector3(-7.5f, 7.4f, 7), new Vector3(9.5f, 7.6f, 12), 1.5f, t) + Vector3.down * .25f, .3f, .018f); r++; }
            }
        }
        protected override void Dress()
        {
            Put("quay", -8.6f, 0, 8, -90); Put("quay", -8.6f, 0, 38, -90); var cr = Put("crane", -7.7f, Deck, .4f, 180); chain = Node(cr, "~chain"); Rope(new Vector3(-7.5f, 7.4f, 7), new Vector3(9.5f, 7.6f, 12), 1.5f, .03f, 28);
            var lh = Put("lighthouse", House.x, House.y, House.z, -20); head = Node(lh, "~lamp"); if (lh) StageKnow.SetLit(lh, 0); lighthouse = lh; Put("rocks", House.x, -.4f, House.z - 3, 0, 1.8f); Put("rocks", 30, -.5f, 40, 70, 1.2f); Put("rocks", -2, -.5f, 74, 190, 1.4f);
            Rock(Pane_(Put("boat_a", 9.5f, 0, 14, 205), .28f), new Vector3(.12f, .10f, .05f), new Vector3(1.6f, 1.4f, 3.2f), .62f); Rock(Pane_(Put("boat_b", -1.6f, 0, 24, 150), .52f), new Vector3(.12f, .11f, .05f), new Vector3(1.6f, 1.4f, 2.8f), .55f); Rock(Pane_(Put("boat_b", 20, 0, 27, 230), .70f), new Vector3(.1f, .12f, .05f), new Vector3(1.6f, 1.4f, 2.8f), .5f); Rock(Put("dinghy", 5.6f, 0, 6.5f, 250), new Vector3(.10f, .06f, .10f), new Vector3(2.5f, 5, 4), .8f);
            Rock(Pane_(Put("buoy", 13, 0, 24), .15f), new Vector3(.05f, .16f, .05f), new Vector3(6, 4, 7), .85f); Rock(Pane_(Put("buoy", 2, 0, 46), .60f), new Vector3(.05f, .16f, .05f), new Vector3(6, 4, 7), .75f);
            Put("bollard", -6.2f, Deck, 3.2f); Put("bollard", -6.2f, Deck, 11); Put("lobsterpot", -6.6f, Deck, 5.0f, 20); Put("lobsterpot", -7.0f, Deck, 5.9f, 70); Put("net", -8.4f, Deck, 7.4f, 30); Put("anchor", -6.9f, Deck, 8.8f, 40); Put("barrel", -7.6f, Deck, 4.0f); Put("crate", -7.4f, Deck, 2.7f, 20); Put("pier", 14, 0, 34, 20);
            Pane_(Put("village_far", -26, 0, 78, -14), .38f); Pane_(Put("house_c", -14, Deck, 16, -80), .20f); Pane_(Put("house_a", -14.5f, Deck, 28, -80), .45f); Pane_(Put("pub", -15, Deck, 42, -70), .66f); Put("hill", 0, -5, 190); Put("hill", -60, -8, 150, 40);
            var fu = Put("furnace", -8.2f, Deck, -.6f, -40, 1.1f); if (fu) StageKnow.SetLit(fu, 1); Light(new Vector3(-7.4f, Deck + 1.1f, -1.4f), StageKit.Hdr(0xFF6E22, 13), 11, -1, .18f);
            Mast(new Vector3(-6.5f, Deck, 7), .0f); Mast(new Vector3(-6.5f, Deck, 15), .24f); Mast(new Vector3(-6.5f, Deck, 24), .48f); Light(new Vector3(9.2f, 3.2f, 14), StageKit.Hdr(0xFFC05A, 12), 11, .28f, .06f); Light(new Vector3(-1.6f, 3.4f, 24), StageKit.Hdr(0xFFB34A, 13), 13, .52f, .06f); Light(new Vector3(20, 3.6f, 27), StageKit.Hdr(0xFFC05A, 13), 13, .70f, .06f); Light(new Vector3(-12, 5, 26), StageKit.Hdr(0xFFA24A, 14), 14, .45f, .03f);
            big = Light(House + new Vector3(0, 21, 0), StageKit.Hdr(0xFFE7B8, 60), 60, .985f, 0); beamMat = StageKit.Fresh("OGBBeam"); beamMat.SetColor(StageKit.Tint, StageKit.Hdr(0xFFE2AE, .5f)); beamMat.SetFloat(StageKit.Fall, 1); beamMat.SetFloat(StageKit.Soft, 1.6f); beam = Spot("beam", House + new Vector3(0, 21, 0)); var c = StageKit.Cone(.8f, 13, 130); StageKit.Mesh("ray", beam, c, beamMat); StageKit.Mesh("ray", beam, c, beamMat).transform.localRotation = Quaternion.Euler(0, 180, 0); beam.gameObject.SetActive(false);
            if (lh && Box(lh, out var lb)) { var top = head ? Root.InverseTransformPoint(head.position) : House + Vector3.up * (lb.max.y - 2.2f); if (top.y < House.y + 6) top = House + Vector3.up * (lb.max.y - 2.2f); beam.localPosition = top; big.P = top; }
            Person("wick", -6.4f, Deck, 1.9f, -58, 0, 0, Villager.Job.Work); Person("juno", -6.6f, Deck, 6.9f, -50, 0, 1, Villager.Job.Work); Person("twins", -6.9f, Deck, 4.4f, -50, 0, 2, Villager.Job.Work); Person("vicar", -7.3f, Deck, 9.8f, -40, 0, 3, Villager.Job.Work); Person("ines", -6.1f, Deck, .3f, -70, 0, 4, Villager.Job.Work); Person("osei", -6.5f, Deck, 12.6f, -40, 0, 5, Villager.Job.Work);
            string[] who = { "folk_a", "folk_c", "folk_b", "folk_d" }; for (int i = 0; i < 9; i++) Person(who[i % 4], -6.4f - (i % 3) * .75f, Deck, 8.2f + i * 1.75f, -42 - i * 2, .22f + i * .08f, from: new Vector3(-11.5f, Deck, 9 + i * 2)); 
            // Gulls: on the bollards, on the lamp, on the edge of things. They look at the glass too, in case it is food.
            Vector3[] perch = { new(-6.2f, Deck + .70f, 3.2f), new(-6.2f, Deck + .70f, 11), new(-6.0f, Deck, 5.9f), new(-6.05f, Deck, 6.35f), new(-6.0f, Deck, 14.2f), new(5.6f, .52f, 5.2f) }; for (int i = 0; i < perch.Length; i++) Person("gull", perch[i].x, perch[i].y, perch[i].z, -60 + i * 27, i < 3 ? -1 : .1f + i * .1f, -1, Villager.Job.Stand, 1.15f, perch[i] + new Vector3(3, 6, 4));
            Fore("bollard", -.98f, -1.10f, .55f, .52f, new Vector3(0, 0, 0)); Fore("net", 1.02f, 1.02f, .50f, .70f, new Vector3(160, 30, 20));
        }
        GameObject lighthouse;
        void Mast(Vector3 p, float at) { var g = Put("lamppost", p.x, p.y, p.z, -90); float y = Box(g, out var b) ? b.max.y - .32f : 3.6f; Light(p + Vector3.up * y, StageKit.Hdr(0xFFB04A, 14), 11, at, .05f, g); }
        public override Shot View(View v)
        {
            float u = Mathf.Max(Unit, .4f); var glass = LipAt + new Vector3(u * 1.8f, -u * .5f, 0);
            switch (v)
            {
                case OGB.View.Door: return new Shot(new Vector3(-5.4f, Deck + 1.0f, 5.5f), 5.6f, 3.4f, -22, 2, .04f, 0, 1.05f);
                case OGB.View.Window: return new Shot(new Vector3(7, 8.5f, 40), 46, 27, 5, 3, 0, 0, 1.1f);
                case OGB.View.Away: return new Shot(new Vector3(2, 4, 8), 17, 11, 2, 6, 0, 0, 1.1f);
            }
            return new Shot(glass, u * 13.5f, u * 15, 4, 3, .10f, 0, 1.25f);
        }
        protected override void Live(float dt)
        {
            if (chain) chain.localRotation = Quaternion.Euler(Mathf.Sin(T * .7f) * 1.2f, 0, Mathf.Sin(T * .9f) * 1.6f);
            // The lighthouse remembers what it is for.
            float want = Lit >= .985f ? 1 : 0; float was = burn; burn = Mathf.MoveTowards(burn, want, dt / 3.5f); turn += dt * 20 * burn; if (beam) { if (beam.gameObject.activeSelf != burn > .01f) beam.gameObject.SetActive(burn > .01f); if (burn > .01f) { beam.localRotation = Quaternion.Euler(-1.5f, turn, 0); beamMat.SetFloat(StageKit.Amount, burn * .8f); } if (lighthouse && Mathf.Abs(burn - was) > .0001f) StageKnow.SetLit(lighthouse, burn * 1.6f); }
            if (head) head.localRotation = Quaternion.Euler(0, turn, 0); if (big != null) { big.Out = burn < .05f; float face = Mathf.Abs(Mathf.Cos((turn - 192) * Mathf.Deg2Rad)); big.Boost = burn * (.35f + 1.3f * Mathf.Pow(face, 24)); }
        }
    }
}
