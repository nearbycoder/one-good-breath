using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The tool of the chosen shape, held against the glass while you blow: the block cradles it, the jacks pinch its neck, the paddle waits at its end. Whatever size the glass has become, the tool has become too.</summary>
    public sealed class HeldTools
    {
        readonly StageSet set; readonly GameObject[] made = new GameObject[7]; readonly bool[] tried = new bool[7]; float near; Shape held = Shape.Free; Vector3 at; bool set0;
        public HeldTools(StageSet s) { set = s; }
        static string Name(Shape s) => s switch { Shape.Block => "t_block", Shape.Jacks => "t_jacks", Shape.Paddle => "t_paddle", Shape.Optic => "t_optic", Shape.LongDrop => "t_longdrop", _ => null };
        /// <summary>The part of the tool that touches, in the tool's own space, and how it is turned to do so (its front is -Z, it was modelled hanging by the top).</summary>
        static void Pose(Shape s, out Vector3 touch, out Quaternion turn)
        {
            switch (s)
            {
                case Shape.Block: touch = new(0, -.40f, -.105f); turn = Quaternion.Euler(0, 62, 0) * Quaternion.Euler(90, 0, 0); break;
                case Shape.Optic: touch = new(0, -.27f, -.17f); turn = Quaternion.Euler(0, 62, 0) * Quaternion.Euler(90, 0, 0); break;
                case Shape.Jacks: touch = new(0, -.455f, -.045f); turn = Quaternion.Euler(0, 8, 0) * Quaternion.Euler(-28, 0, 180); break;
                case Shape.Paddle: touch = new(0, -.40f, -.055f); turn = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, 180) * Quaternion.Euler(0, 180, 0); break;
                default: touch = Vector3.zero; turn = Quaternion.identity; break;
            }
        }
        public void Frame(float dt, bool work)
        {
            var b = G.R?.Blob; if (b == null) return; var s = b.Shape; bool on = work && Name(s) != null && b.Phase is Phase.Ready or Phase.Blowing && b.Life > .15f;
            if (s != held) { if (near < .03f || held == Shape.Free) { See(held, false); held = s; set0 = false; } else on = false; }
            near = StageKit.Toward(near, on ? .35f + .65f * Mathf.Clamp01(b.Blow * 1.4f) : 0, on ? 6 : 9, dt); if (Name(held) == null) return; if (near < .02f) { See(held, false); return; }
            int k = (int)held; if (!tried[k]) { tried[k] = true; made[k] = StageKit.Model(Name(held), set.Root); } var g = made[k]; if (!g) return; See(held, true);
            float u = set.Unit, wide = 0, low = 0, y = 0, end = 0; int neck = 4; for (int i = 0; i < Blob.N; i++) { if (b.R[i] > wide) { wide = b.R[i]; y = b.Y[i]; low = b.SY[i]; } end = Mathf.Max(end, b.Y[i]); } if (float.IsNaN(wide + y + low + end)) return;
            var lip = set.Lip; Vector3 ax = lip.up, p; float back = (1 - near) * 2.4f * u;
            switch (held)
            {
                case Shape.Paddle: p = lip.position + ax * ((end + .03f) * u + back) + Vector3.up * (b.SY[Blob.N - 1] * u); break;
                case Shape.Jacks: p = lip.position + ax * (b.Y[neck] * u) + Vector3.up * ((b.SY[neck] - b.R[neck] * .3f) * u - back); break;
                case Shape.LongDrop: p = lip.position - ax * (2.2f * u) - Vector3.up * (.35f * u); break;
                default: p = lip.position + ax * (y * u) + Vector3.up * ((low - wide * .98f) * u - back); break;
            }
            if (!set0) { at = p; set0 = true; } at = Vector3.Lerp(at, p, 1 - Mathf.Exp(-14 * dt)); Pose(held, out var touch, out var turn); float size = u / .03f * (held == Shape.LongDrop ? .55f : Mathf.Lerp(.62f, 1, Mathf.Clamp01(wide)));
            turn = Quaternion.Euler(0, 0, Mathf.Sin(b.Angle * 2) * 1.4f + Mathf.Sin(G.Now * 1.1f) * (held == Shape.LongDrop ? 5 : .8f)) * turn; g.transform.localScale = Vector3.one * size; g.transform.SetPositionAndRotation(at - turn * (touch * size), turn);
        }
        void See(Shape s, bool on) { var g = made[(int)s]; if (g && g.activeSelf != on) g.SetActive(on); }
    }
}
