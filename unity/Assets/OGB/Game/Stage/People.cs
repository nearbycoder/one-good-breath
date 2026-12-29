using System.Collections.Generic;
using UnityEngine;

namespace OGB
{
    /// <summary>Somebody from the village. Breathes, looks at the glass, shuffles in when the light is good enough, claps softly, and works if you are paying them.
    /// Everybody was modelled holding their own things, so arms only ever move a little from how they were made.</summary>
    public sealed class Villager
    {
        public enum Job { Stand, Work, Carry, Lamp, Pump }
        public readonly Transform T; readonly Vector3 home, from; readonly float at, seed, size, yaw; public readonly int Who; public Job Does;
        sealed class Joint { public Transform T; public Quaternion Q; public Vector3 S; public float Side; }
        readonly List<Joint> heads = new(), arms = new(), bodies = new(), tails = new();
        float on, clap, clapWait, turn, nod, glance, glanceT, hum; bool shown = true; public bool Here => T; public float Near => on; public float Hum;
        public Villager(Transform root, string model, Vector3 p, float yaw, float at, int who, Job job, float k, Vector3 from)
        {
            var g = StageKit.Model(model, root); if (!g) return; T = g.transform; T.localScale = Vector3.one * k; T.localPosition = p; home = p; this.from = from; this.yaw = yaw; this.at = at; Who = who; Does = job; size = k; seed = p.x * 7.13f + p.z * 3.7f + model.Length;
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) { var l = t.name.StartsWith("~head") ? heads : t.name.StartsWith("~arm") ? arms : t.name.StartsWith("~body") ? bodies : t.name.StartsWith("~tail") ? tails : null; l?.Add(new Joint { T = t, Q = t.localRotation, S = t.localScale, Side = t.localPosition.x >= 0 ? 1 : -1 }); }
            if (model == "twins") for (int i = 0; i < arms.Count; i++) arms[i].Side = arms[i].T.name.StartsWith("~armL") ? 1 : -1;
        }
        bool Wanted(float lit) => Who >= 0 ? StageKnow.Hired(Who) : lit >= at;
        /// <summary>Already where they should be: when the place is shown nobody has to run in.</summary>
        public void Settle(float lit) { on = Wanted(lit) ? 1 : 0; }
        public void Clap(float how) { if (on < .9f) return; clapWait = .1f + StageKit.Rnd((int)(seed * 91)) * .35f; clap = how * (.8f + .5f * StageKit.Rnd((int)(seed * 37))); }
        public void Frame(float dt, float t, float lit, Vector3 look)
        {
            if (!T) return; bool want = Wanted(lit); on = Mathf.MoveTowards(on, want ? 1 : 0, dt / 3.2f); bool vis = on > .001f && !(G.Stage is { } st && st.View is View.Window or View.Work or View.Pot && st.Shown == Rules.Place.Bench && tails.Count == 0); /* so close to the glass there is only room for a stomach; the cat is small enough to stay */ if (vis != shown) { shown = vis; T.gameObject.SetActive(vis); } if (!vis) return;
            float e = StageKit.Ease(on), walk = Mathf.Sin(on * Mathf.PI), step = t * 7 + seed; var p = Vector3.Lerp(from, home, e); p.y += Mathf.Abs(Mathf.Sin(step)) * .045f * size * walk;
            hum = StageKit.Toward(hum, Hum, 3, dt); float sway = Mathf.Sin(t * 1.9f + seed * .1f) * 3.2f * hum + Mathf.Sin(t * .63f + seed) * .7f, br = Mathf.Sin(t * 1.55f + seed), tip = 0;
            float face = yaw; if (walk > .05f) { var d = home - from; if (!want) d = -d; float w = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; face = Mathf.LerpAngle(yaw, w, Mathf.Clamp01(walk * 2)); }
            // hands: up is towards the front, in is towards each other
            float lu = br * 1.6f, ru = -br * 1.3f, li = 0, ri = 0, s1 = Mathf.Sin(step) * 16 * walk; lu += s1; ru -= s1;
            switch (Does)
            {
                case Job.Work: { float w = t * 2.6f + seed; lu += Mathf.Sin(w) * 11 * e; ru += Mathf.Sin(w + 1.9f) * 14 * e; li = Mathf.Sin(w * .5f) * 7 * e; ri = Mathf.Cos(w * .5f) * 8 * e; tip = 2.5f + Mathf.Sin(w * .5f) * 1.5f; break; }
                case Job.Lamp: lu += 5 + Mathf.Sin(t * .7f + seed) * 4; ru += 5 + Mathf.Sin(t * .6f + seed) * 4; break;
                case Job.Pump: lu += 30 * StageKnow.Pump - 8; ru += 30 * StageKnow.Pump - 8; tip = 11 * StageKnow.Pump; break;
            }
            if (clap > 0) { if (clapWait > 0) clapWait -= dt; else { clap -= dt; float k = Mathf.Clamp01(clap * 4), b = Mathf.Abs(Mathf.Sin(t * 10.5f + seed)); lu += k * (7 + 6 * b); ru += k * (7 + 6 * b); li += k * 17 * b; ri += k * 17 * b; p.y += k * b * .012f * size; } }
            T.localPosition = p; T.localRotation = Quaternion.Euler(-tip, face, sway + Mathf.Sin(step) * 3 * walk);
            foreach (var b in bodies) b.T.localScale = new Vector3(b.S.x * (1 + br * .006f), b.S.y * (1 + br * .009f), b.S.z * (1 + br * .012f));
            // looking: mostly at the glass, now and then at something else
            glanceT -= dt; if (glanceT < 0) { glanceT = 1.6f + 4 * StageKit.Rnd((int)(t * 10) + (int)(seed * 13)); glance = StageKit.Rnd((int)(t * 7) + (int)(seed * 29), 3) > .66f ? (StageKit.Rnd((int)(t * 5) + (int)(seed * 17), 4) - .5f) * 80 : 0; }
            var eye = T.position + T.up * (1.4f * T.lossyScale.y); var to = Quaternion.Inverse(T.rotation) * (look - eye); float wy = Mathf.Clamp(Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg + glance, -52, 52), wp = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -22, 26);
            turn = StageKit.Toward(turn, wy, 3.2f, dt); nod = StageKit.Toward(nod, wp, 3.2f, dt); for (int i = 0; i < heads.Count; i++) heads[i].T.localRotation = Quaternion.Euler(nod + br * .8f, turn * (i == 0 ? 1 : .8f), Mathf.Sin(t * .8f + seed + i * 2) * 1.6f + sway * .6f) * heads[i].Q;
            for (int i = 0; i < arms.Count; i++) { var a = arms[i]; bool l = a.Side > 0; a.T.localRotation = Quaternion.Euler(l ? lu : ru, a.Side * (l ? li : ri), 0) * a.Q; }
            for (int i = 0; i < tails.Count; i++) tails[i].T.localRotation = Quaternion.Euler(0, Mathf.Sin(t * .9f + seed) * 14 + Mathf.Sin(t * 2.3f) * 5, 0) * tails[i].Q;
        }
    }
}
