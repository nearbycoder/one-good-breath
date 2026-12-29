using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The weather and the furnace: one bed of air per place, and now and then a drip, a coal, a gull.</summary>
    public sealed class Air
    {
        static readonly string[] Beds = { "amb_bench", "amb_square", "amb_harbour", "amb_observatory", "amb_crater" };
        readonly Sound S; readonly Sound.Loop[] beds = new Sound.Loop[5]; readonly Sound.Loop fire; float coal = 1, drip = 2, far = 6, hush = 1;
        public Air(Sound s) { S = s; for (int i = 0; i < 5; i++) beds[i] = s.Make(Beds[i], 1.2f, 1); fire = s.Make("furnace", 1.5f, 1.5f); }
        public void Frame(float dt, float gain)
        {
            var st = G.Stage; var r = G.R; int at = (int)(st != null ? st.Shown : r != null ? r.Place : Place.Bench); var v = st != null ? st.View : View.Work; bool fin = r != null && r.Finale.On; hush = Mathf.MoveTowards(hush, fin ? .35f : 1, dt * .4f);
            for (int i = 0; i < 5; i++) { beds[i].Want = i == at ? (v == View.Window ? .62f : .42f) * hush : 0; beds[i].Run(dt, gain); }
            float heat = r != null ? Mathf.Clamp01(r.Level("furnace") / 8f) : 0; fire.Want = (at == 0 ? .26f + .10f * heat : at == 1 || at == 2 ? .10f : .05f) * (v == View.Pot ? 1.7f : v == View.Window ? .4f : 1) * hush; if (fire.A) fire.A.pitch = .92f + .14f * heat; fire.Run(dt, gain); if (fin) return;
            if ((coal -= dt) <= 0) { coal = S.R(1.6f, 6); S.Play("coals", (at == 0 ? .30f : .12f) * S.R(.5f, 1)); }
            if ((drip -= dt) <= 0) { drip = at == 1 ? S.R(.7f, 3) : S.R(4, 13); if (at <= 2) S.Play("drip", (at == 1 ? .24f : .12f) * S.R(.4f, 1), S.R(.85f, 1.2f)); }
            if ((far -= dt) <= 0) { far = S.R(9, 26); if (at == 2) S.Play("gull", .30f * S.R(.4f, 1), S.R(.9f, 1.08f)); else if (at == 1) S.Play("door", .05f, .7f); else if (at == 3) S.Play("creak", .10f, .35f); }
        }
    }
}
