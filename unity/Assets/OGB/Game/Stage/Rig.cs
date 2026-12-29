using UnityEngine;

namespace OGB
{
    /// <summary>A picture worth taking: what to look at, from which way, and how many metres of it must fit whatever the shape of the screen.</summary>
    public struct Shot
    {
        public Vector3 Look; public float Yaw, Pitch, W, H;
        /// <summary>Where the subject sits in the picture, -1..1 from the middle (Up .2 = a little above the middle).</summary>
        public float Up, Side, Roll;
        /// <summary>Multiplies the lens: under 1 is longer and flatter, over 1 is wider and closer.</summary>
        public float Lens;
        public Shot(Vector3 look, float w, float h, float yaw = 0, float pitch = 4, float up = 0, float side = 0, float lens = 1) { Look = look; W = w; H = h; Yaw = yaw; Pitch = pitch; Up = up; Side = side; Roll = 0; Lens = lens; }
        public static Shot Lerp(in Shot a, in Shot b, float t) => new() { Look = Vector3.Lerp(a.Look, b.Look, t), Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t), W = Geo(a.W, b.W, t), H = Geo(a.H, b.H, t), Up = Mathf.Lerp(a.Up, b.Up, t), Side = Mathf.Lerp(a.Side, b.Side, t), Roll = Mathf.Lerp(a.Roll, b.Roll, t), Lens = Mathf.Lerp(a.Lens, b.Lens, t) };
        static float Geo(float a, float b, float t) => Mathf.Exp(Mathf.Lerp(Mathf.Log(Mathf.Max(a, .01f)), Mathf.Log(Mathf.Max(b, .01f)), t));
    }

    /// <summary>The camera and the hand holding it. Critically damped, breathing, clamped when it shakes. Every framing is worked out from the aspect, so nothing important is ever cut off.</summary>
    public sealed class Rig
    {
        public readonly Camera Cam; public Shot Want; public float Stiff = 4.2f;
        /// <summary>0..1 how hard somebody is blowing: the camera leans in, and sits back when they let go.</summary>
        public float Blow; float lean, leanV;
        Vector3 pos, posV, look, lookV, up; float fov = 30, fovV, roll, rollV, dist = 1, t, aspect = 1.6f;
        public float Aspect => aspect; public float Distance => dist;
        public Rig(Camera cam) { Cam = cam; }

        public static float Fov(float a, float lens) => Mathf.Clamp(Mathf.Lerp(48, 30, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, 1.45f, a))) * (lens <= 0 ? 1 : lens), 12, 78);
        /// <summary>Where the camera stands to take this picture on a screen of this shape.</summary>
        public static void Solve(in Shot s, float a, out Vector3 pos, out Vector3 look, out float fov, out float d)
        {
            fov = Fov(a, s.Lens); float th = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), tw = th * a;
            d = Mathf.Max(s.H / (2 * th), s.W / (2 * tw)); var q = Quaternion.Euler(s.Pitch, s.Yaw, 0);
            look = s.Look - q * new Vector3(s.Side * d * tw, s.Up * d * th, 0); pos = look - q * Vector3.forward * d;
        }
        /// <summary>The same picture, but never from lower than this: the camera looks up from the ground, not from under it.</summary>
        public static Shot Above(Shot s, float low, float a)
        {
            for (int i = 0; i < 3; i++) { Solve(s, a, out var p, out var l, out _, out var d); if (p.y >= low - .001f || d < .001f) break; s.Pitch = Mathf.Rad2Deg * Mathf.Asin(Mathf.Clamp((low - l.y) / d, -.8f, .8f)); } return s;
        }
        public void Snap(float back = 1)
        {
            Refresh(); Solve(Want, aspect, out var p, out look, out fov, out dist); pos = look + (p - look) * back; posV = lookV = Vector3.zero; fovV = rollV = 0; roll = Want.Roll; Apply(0);
        }
        void Refresh() { aspect = Mathf.Clamp(Cam ? Cam.aspect : 1.6f, .3f, 4.2f); }
        static void Spring(ref float x, ref float v, float to, float w, float dt) { float e = Mathf.Exp(-w * dt), d = x - to, k = (v + w * d) * dt; v = (v - w * k) * e; x = to + (d + k) * e; }
        static void Spring(ref Vector3 x, ref Vector3 v, Vector3 to, float w, float dt) { float e = Mathf.Exp(-w * dt); var d = x - to; var k = (v + w * d) * dt; v = (v - w * k) * e; x = to + (d + k) * e; }
        public void Frame(float dt, float shake)
        {
            dt = Mathf.Clamp(dt, 0, .1f); t += dt; Refresh(); Spring(ref lean, ref leanV, Blow, Blow > lean ? 1.3f : 2.6f, dt);
            Solve(Want, aspect, out var p, out var l, out var f, out dist); p = l + (p - l) * (1 - .14f * lean);
            Spring(ref pos, ref posV, p, Stiff, dt); Spring(ref look, ref lookV, l, Stiff * 1.1f, dt); Spring(ref fov, ref fovV, f, Stiff, dt); Spring(ref roll, ref rollV, Want.Roll, Stiff, dt); Apply(shake);
        }
        void Apply(float shake)
        {
            float calm = G.Calm ? .25f : 1; float dd = Mathf.Max(.05f, (look - pos).magnitude);
            // breathing: two slow waves that never quite line up
            var drift = new Vector3(Mathf.Sin(t * .31f) * .011f + Mathf.Sin(t * .173f + 1) * .008f, Mathf.Sin(t * .43f + 2) * .009f, 0) * (dd * calm);
            var fwd = look - pos; var q = fwd.sqrMagnitude < 1e-8f ? Quaternion.identity : Quaternion.LookRotation(fwd, Mathf.Abs(fwd.normalized.y) > .995f ? Vector3.forward : Vector3.up);
            float s = shake * shake, n = t * 23; var j = Quaternion.Euler((Mathf.PerlinNoise(n, 3.1f) - .5f) * 2.6f * s, (Mathf.PerlinNoise(7.7f, n) - .5f) * 2.6f * s, (Mathf.PerlinNoise(n, 11.3f) - .5f) * 3.4f * s + roll + Mathf.Sin(t * .21f) * .22f * calm);
            var tr = Cam.transform; tr.SetPositionAndRotation(pos + q * drift + q * new Vector3((Mathf.PerlinNoise(n * .8f, 20) - .5f) * s, (Mathf.PerlinNoise(30, n * .8f) - .5f) * s, 0) * (dd * .02f), q * j);
            Cam.fieldOfView = fov; Cam.nearClipPlane = Mathf.Clamp(dd * .04f, .03f, 2); Cam.farClipPlane = Mathf.Clamp(dd * 60, 160, 2600);
        }
    }
}
