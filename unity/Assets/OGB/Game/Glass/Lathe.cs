using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using OGB.Rules;

namespace OGB
{
    /// <summary>Turns an outline (radius and distance along the pipe, per ring) into a smooth mesh the glass shader understands.
    /// Everything is in blob units with the pipe along +Y, so one mesh serves a marble and a moon. Refilling a mesh allocates nothing.</summary>
    public sealed class Lathe
    {
        [StructLayout(LayoutKind.Sequential)] public struct Vtx { public Vector3 P, N; public Vector4 A, B, K; }
        static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4), new(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4)
        };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        public readonly Mesh Mesh; public readonly int Rings, Segs;
        /// <summary>After Fill: widest radius, first and last ring along the axis, and the middle of the bulge, in blob units.</summary>
        public float MaxR, Low, High; public Vector3 Middle;
        readonly Vtx[] v; readonly float[] r, y, w, t, cx, cz, s, dr, dy, dx, dz, rc, co, si;

        public Lathe(int rings, int segs, string name)
        {
            Rings = rings + 2; Segs = segs; int n = Rings; r = new float[n]; y = new float[n]; w = new float[n]; t = new float[n]; cx = new float[n]; cz = new float[n]; s = new float[n]; dr = new float[n]; dy = new float[n]; dx = new float[n]; dz = new float[n]; rc = new float[n];
            co = new float[segs + 1]; si = new float[segs + 1]; for (int j = 0; j <= segs; j++) { float a = j % segs * Mathf.PI * 2 / segs; co[j] = Mathf.Cos(a); si[j] = Mathf.Sin(a); }
            v = new Vtx[n * (segs + 1)]; var ix = new ushort[(n - 1) * segs * 6]; int k = 0, q = segs + 1;
            for (int i = 0; i < n - 1; i++) for (int j = 0; j < segs; j++) { int a = i * q + j; ix[k++] = (ushort)a; ix[k++] = (ushort)(a + q); ix[k++] = (ushort)(a + 1); ix[k++] = (ushort)(a + 1); ix[k++] = (ushort)(a + q); ix[k++] = (ushort)(a + q + 1); }
            Mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave }; Mesh.MarkDynamic(); Mesh.SetVertexBufferParams(v.Length, Layout); Mesh.SetIndexBufferParams(ix.Length, IndexFormat.UInt16); Mesh.SetIndexBufferData(ix, 0, 0, ix.Length); Mesh.subMeshCount = 1;
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, ix.Length), Quiet); Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6);
        }

        static float Cat(float[] f, int i, float u) { int n = f.Length - 1; float a = f[Mathf.Max(i - 1, 0)], b = f[i], c = f[Mathf.Min(i + 1, n)], d = f[Mathf.Min(i + 2, n)]; return b + .5f * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a))); }
        static bool Ok(float x) => x > -1e4f && x < 1e4f;

        /// <summary>angle = how far the pipe has turned (radians, about +Y as Unity turns things). ribs = depth of the optic mould 0..1. pipe = radius of the pipe in blob units, 0 = none. heat = temperature where T is null.</summary>
        public void Fill(float[] R, float[] Y, float[] W, float[] T, float[] SX, float[] SY, float angle, float twist, float ribs, int ribCount, float pipe, float heat, Vector4 look)
        {
            int M = Rings - 2, n = R.Length; MaxR = 0;
            for (int i = 0; i < M; i++)
            {
                float f = i * (n - 1f) / (M - 1); int a = Mathf.Min((int)f, n - 2); float u = f - a; int k = i + 1;
                r[k] = Mathf.Max(Cat(R, a, u), .004f); y[k] = Cat(Y, a, u); w[k] = Mathf.Max(Mathf.Lerp(W[a], W[a + 1], u), .004f); t[k] = T == null ? heat : Mathf.Clamp01(Mathf.Lerp(T[a], T[a + 1], u)); cx[k] = -Cat(SX, a, u); cz[k] = Cat(SY, a, u);
                if (!Ok(r[k]) || !Ok(y[k])) { r[k] = .1f; y[k] = i * .01f; } if (!Ok(cx[k])) cx[k] = 0; if (!Ok(cz[k])) cz[k] = 0; if (r[k] > MaxR) MaxR = r[k];
            }
            // A collar behind the first ring (it hugs the pipe, or closes the neck of a finished piece) and a pole at the tip.
            float back = pipe > 0 ? Mathf.Max(.10f, r[1] * .5f) : r[1] * .18f; r[0] = pipe > 0 ? pipe * 1.06f : r[1] * .45f; y[0] = y[1] - back; w[0] = w[1]; t[0] = t[1] * (pipe > 0 ? .55f : 1); cx[0] = cx[1]; cz[0] = cz[1];
            int e = Rings - 1; float dirn = y[e - 1] >= y[e - 3] ? 1 : -1; r[e] = 0; y[e] = y[e - 1] + dirn * r[e - 1] * .35f; w[e] = w[e - 1]; t[e] = t[e - 1]; cx[e] = cx[e - 1]; cz[e] = cz[e - 1];
            s[0] = 0; for (int i = 1; i < Rings; i++) { float a = r[i] - r[i - 1], b = y[i] - y[i - 1]; s[i] = s[i - 1] + Mathf.Sqrt(a * a + b * b); } float len = Mathf.Max(s[e], .01f), wide = Mathf.Max(MaxR, .02f), area = 0; Vector3 mid = Vector3.zero;
            for (int i = 0; i < Rings; i++)
            {
                int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, e); float h = 1 / Mathf.Max(s[b] - s[a], 1e-5f); dr[i] = (r[b] - r[a]) * h; dy[i] = (y[b] - y[a]) * h; dx[i] = (cx[b] - cx[a]) * h; dz[i] = (cz[b] - cz[a]) * h;
                float nr = Mathf.Abs(dy[i]) / Mathf.Max(Mathf.Sqrt(dr[i] * dr[i] + dy[i] * dy[i]), 1e-4f); rc[i] = Mathf.Min(r[i] / Mathf.Max(nr, .1f), wide * 1.2f); if (rc[i] < r[i]) rc[i] = r[i];
                float ar = r[i] * r[i]; area += ar; mid += new Vector3(cx[i], y[i], cz[i]) * ar;
            }
            rc[e] = rc[e - 1]; if (rc[e] < wide * .3f) rc[e] = rc[e - 1] = wide * .3f; Middle = area > 0 ? mid / area : Vector3.zero; Low = y[0]; High = y[e];
            float turn = angle / (Mathf.PI * 2); turn -= Mathf.Floor(turn); int q = Segs + 1;
            for (int i = 0; i < Rings; i++)
            {
                float v01 = s[i] / len, off = turn + twist * v01, rib = ribs * Mathf.Clamp01(r[i] / wide * 1.4f - .25f) * Mathf.Clamp01((1 - v01) * 7); float ra = rib * .085f * r[i], phase = (turn + twist * v01) * ribCount * Mathf.PI * 2;
                for (int j = 0; j < q; j++)
                {
                    float c = co[j], z = si[j], rr = r[i], dth = 0, drs = dr[i];
                    if (rib > 0) { float p = j * (float)ribCount / Segs * Mathf.PI * 2 + phase, sp = Mathf.Sin(p), cp = Mathf.Cos(p); float sharp = 1 - (1 - cp) * (1 - cp) * .25f; rr += ra * (2 * sharp - 1.25f); float ds = -(1 - cp) * .5f * sp; dth = ra * 2 * ds * ribCount; drs += dth * twist * Mathf.PI * 2 / len; }
                    ref Vtx o = ref v[i * q + j]; o.P = new Vector3(cx[i] + rr * c, y[i], cz[i] + rr * z);
                    float ax = dx[i] + drs * c, ay = dy[i], az = dz[i] + drs * z, bx = dth * c - rr * z, bz = dth * z + rr * c;
                    float nx = ay * bz, ny = az * bx - ax * bz, nz = -ay * bx; float m = nx * nx + ny * ny + nz * nz; if (i == e || m < 1e-12f) { nx = 0; ny = dirn; nz = 0; } else { m = 1 / Mathf.Sqrt(m); nx *= m; ny *= m; nz *= m; }
                    o.N = new Vector3(nx, ny, nz); o.A = new Vector4(j / (float)Segs, v01, t[i], w[i]); o.B = new Vector4(rc[i], off, twist, len); o.K = look;
                }
            }
            Mesh.SetVertexBufferData(v, 0, 0, v.Length, 0, Quiet); float bx2 = wide * 2.6f; Mesh.bounds = new Bounds(new Vector3(Middle.x, (Low + High) * .5f, Middle.z), new Vector3(bx2 + 1, High - Low + 1, bx2 + 1));
        }

        /// <summary>Finished pieces hang from the neck: turned over so that the pipe end is on top and at the origin.</summary>
        public void TurnOver()
        {
            float y0 = y[0], top = 0; for (int i = 0; i < v.Length; i++) { ref var o = ref v[i]; o.P = new Vector3(o.P.x - cx[0], y0 - o.P.y, -(o.P.z - cz[0])); o.N = new Vector3(o.N.x, -o.N.y, -o.N.z); top = Mathf.Min(top, o.P.y); }
            Mesh.SetVertexBufferData(v, 0, 0, v.Length, 0, Quiet); Mesh.RecalculateBounds(); Middle = new Vector3(Middle.x - cx[0], y0 - Middle.y, -(Middle.z - cz[0]));
        }
    }
}
