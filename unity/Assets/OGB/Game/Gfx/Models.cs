using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OGB
{
    /// <summary>Reads the models that bloodshot and tools/bakeao wrote (BSM3, docs/MODELS.md). Meshes are read once; every call gives a new object.</summary>
    public static class Models
    {
        sealed class Node { public string Name; public Vector3 Pivot; public Mesh Mesh; }
        sealed class Model { public Node[] Nodes; public Bounds Box; }
        static readonly Dictionary<string, Model> have = new(); static readonly HashSet<string> missed = new();
        static readonly VertexAttributeDescriptor[] Layout = {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4) };

        /// <summary>One child per moving node ("~door"); the still part sits on the root. Null when there is no such model.</summary>
        public static GameObject Make(string name, Material mat, Transform parent)
        {
            var m = Get(name); if (m == null) return null; var root = new GameObject(name); if (parent) { root.transform.SetParent(parent, false); root.layer = parent.gameObject.layer; }
            foreach (var n in m.Nodes)
            {
                var go = root; if (n.Name != "main") { go = new GameObject(n.Name) { layer = root.layer }; go.transform.SetParent(root.transform, false); go.transform.localPosition = n.Pivot; }
                if (!n.Mesh) continue; go.AddComponent<MeshFilter>().sharedMesh = n.Mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            return root;
        }
        public static bool Bounds(string name, out Bounds b) { var m = Get(name); b = m?.Box ?? default; return m != null; }

        static Model Get(string name)
        {
            if (have.TryGetValue(name, out var m)) return m; if (missed.Contains(name)) return null;
            var t = Resources.Load<TextAsset>("Models/" + name); if (!t) { missed.Add(name); Debug.LogWarning("GFX no model " + name); return null; }
            try { m = Read(name, t.bytes); have[name] = m; } catch (Exception e) { missed.Add(name); Debug.LogError("GFX model " + name + ": " + e.Message); } Resources.UnloadAsset(t); return m;
        }
        static Model Read(string name, byte[] b)
        {
            int o = 0; int I() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; } Vector3 V() { float x = F(), y = F(), z = F(); return new Vector3(x, y, z); }
            if (b.Length < 36 || b[0] != 'B' || b[1] != 'S' || b[2] != 'M' || b[3] is not ((byte)'3' or (byte)'4')) throw new FormatException("not a model"); bool packed = b[3] == '4'; if (packed) { b = Inflate.Run(b, 8, BitConverter.ToInt32(b, 4)); o = 0; } else o = 8; var q = new Model(); Vector3 a = V(), z = V(); q.Box.SetMinMax(a, z);
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; q.Nodes = new Node[I()];
            for (int n = 0; n < q.Nodes.Length; n++)
            {
                int len = I(); var k = q.Nodes[n] = new Node { Name = System.Text.Encoding.UTF8.GetString(b, o, len) }; o += len; k.Pivot = V(); Vector3 lo = V(), hi = V(); int nv = I(); if (packed) { Unpack(k, name, b, ref o, nv, I(), lo, hi); continue; } int v0 = o; o += nv * 28; int ni = I(), i0 = o, w = nv > 65535 ? 4 : 2; o += (ni * w + 3) & ~3; if (nv == 0) continue;
                var m = k.Mesh = new Mesh { name = name + "/" + k.Name }; m.SetVertexBufferParams(nv, Layout); m.SetVertexBufferData(b, v0, 0, nv * 28, 0, quiet); m.SetIndexBufferParams(ni, w == 4 ? IndexFormat.UInt32 : IndexFormat.UInt16); m.SetIndexBufferData(b, i0, 0, ni * w, quiet);
                var box = new Bounds(); box.SetMinMax(lo, hi); box.Expand(.05f); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni) { bounds = box, vertexCount = nv }, quiet); m.bounds = box; m.UploadMeshData(true);
            }
            return q;
        }

        // ------------------------------------------------------------ BSM4: the same mesh as differences, byte by byte (tools/packmodels.mjs)
        struct Vert { public Vector3 P; public short Nx, Ny, Nz, Nw; public Color32 C, T; }
        static void Unpack(Node k, string name, byte[] b, ref int at, int nv, int ni, Vector3 lo, Vector3 hi)
        {
            if (nv == 0) return; int o = at; float F(int i) => BitConverter.ToSingle(b, i); Vector3 from = new(F(o), F(o + 4), F(o + 8)); float span = F(o + 12); int bits = BitConverter.ToInt32(b, o + 16); o += 20; float step = span / ((1 << bits) - 1); var v = new Vert[nv];
            static int Zag(int z) => (z & 1) != 0 ? -(z >> 1) - 1 : z >> 1;
            for (int c = 0; c < 3; c++) { int p = 0, mask = (1 << bits) - 1; float f0 = from[c]; for (int i = 0; i < nv; i++) { p = p + Zag(b[o + i] | b[o + nv + i] << 8) & mask; float x = f0 + p * step; ref var q = ref v[i].P; if (c == 0) q.x = x; else if (c == 1) q.y = x; else q.z = x; } o += nv * 2; }
            for (int c = 0; c < 3; c++) { int p = 0; for (int i = 0; i < nv; i++) { p = p + Zag(b[o + i] | b[o + nv + i] << 8) & 1023; int n = p > 511 ? p - 1024 : p; short x = (short)(n * 32767 / 511); ref var q = ref v[i]; if (c == 0) q.Nx = x; else if (c == 1) q.Ny = x; else q.Nz = x; } o += nv * 2; }
            { int p = 0; for (int i = 0; i < nv; i++) { p = p + Zag(b[o + i] | b[o + nv + i] << 8) & 65535; v[i].Nw = (short)p; } o += nv * 2; }
            for (int c = 0; c < 8; c++) { int p = 0; for (int i = 0; i < nv; i++) { p = p + Zag(b[o + i]) & 255; if (c < 4) v[i].C[c] = (byte)p; else v[i].T[c - 4] = (byte)p; } o += nv; }
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; var m = k.Mesh = new Mesh { name = name + "/" + k.Name }; m.SetVertexBufferParams(nv, Layout); m.SetVertexBufferData(v, 0, 0, nv, 0, quiet);
            int e = 0; if (nv > 65535) { var x = new int[ni]; for (int i = 0; i < ni; i++) x[i] = e += Zag(b[o + i] | b[o + ni + i] << 8 | b[o + 2 * ni + i] << 16); m.SetIndexBufferParams(ni, IndexFormat.UInt32); m.SetIndexBufferData(x, 0, 0, ni, quiet); }
            else { var x = new ushort[ni]; for (int i = 0; i < ni; i++) x[i] = (ushort)(e += Zag(b[o + i] | b[o + ni + i] << 8 | b[o + 2 * ni + i] << 16)); m.SetIndexBufferParams(ni, IndexFormat.UInt16); m.SetIndexBufferData(x, 0, 0, ni, quiet); }
            at = o + ni * 3; var box = new Bounds(); box.SetMinMax(lo, hi); box.Expand(.05f); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni) { bounds = box, vertexCount = nv }, quiet); m.bounds = box; m.UploadMeshData(true);
        }
    }

    /// <summary>Raw deflate, unpacked. Written out here because the browser build has no zlib of its own to rely on.</summary>
    static class Inflate
    {
        static readonly ushort[] lenAt = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 }, farAt = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 };
        static readonly byte[] lenMore = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 }, farMore = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 }, order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
        /// <summary>A table over the next 15 bits: length in the low 4 bits, symbol above.</summary>
        static ushort[] Table(byte[] len, int at, int n)
        {
            var t = new ushort[32768]; int code = 0; for (int l = 1; l < 16; l++) { for (int s = 0; s < n; s++) if (len[at + s] == l) { int r = 0; for (int i = 0; i < l; i++) r |= (code >> i & 1) << (l - 1 - i); for (; r < 32768; r += 1 << l) t[r] = (ushort)(s << 4 | l); code++; } code <<= 1; } return t;
        }
        public static byte[] Run(byte[] b, int at, int size)
        {
            if (size < 0 || size > 1 << 28) throw new FormatException("bad size"); var o = new byte[size]; int w = 0, have = 0; ulong bits = 0; bool last;
            void Fill() { while (have <= 48) { bits |= (ulong)(at < b.Length ? b[at] : 0) << have; at++; have += 8; if (at > b.Length + 16) throw new FormatException("cut short"); } }
            int Take(int n) { Fill(); int v = (int)(bits & (1ul << n) - 1); bits >>= n; have -= n; return v; }
            do
            {
                last = Take(1) == 1; int kind = Take(2);
                if (kind == 0) { Take(have & 7); int n = Take(16); Take(16); while (n > 0 && have > 0) { o[w++] = (byte)bits; bits >>= 8; have -= 8; n--; } bits = 0; Buffer.BlockCopy(b, at, o, w, n); w += n; at += n; continue; }
                if (kind == 3) throw new FormatException("bad block"); ushort[] a, d;
                if (kind == 1) { var f = new byte[320]; for (int i = 0; i < 288; i++) f[i] = (byte)(i < 144 ? 8 : i < 256 ? 9 : i < 280 ? 7 : 8); for (int i = 288; i < 320; i++) f[i] = 5; a = Table(f, 0, 288); d = Table(f, 288, 30); }
                else
                {
                    int nl = Take(5) + 257, nd = Take(5) + 1, nc = Take(4) + 4; var cl = new byte[19]; for (int i = 0; i < nc; i++) cl[order[i]] = (byte)Take(3); var ct = Table(cl, 0, 19); var f = new byte[nl + nd];
                    for (int i = 0; i < nl + nd;) { Fill(); int e = ct[bits & 32767]; if (e == 0) throw new FormatException("bad table"); bits >>= e & 15; have -= e & 15; int s = e >> 4; if (s < 16) { f[i++] = (byte)s; continue; } byte v = 0; int n; if (s == 16) { v = f[i - 1]; n = 3 + Take(2); } else n = s == 17 ? 3 + Take(3) : 11 + Take(7); while (n-- > 0) f[i++] = v; }
                    a = Table(f, 0, nl); d = Table(f, nl, nd);
                }
                while (true)
                {
                    Fill(); int e = a[bits & 32767]; if (e == 0) throw new FormatException("bad code"); bits >>= e & 15; have -= e & 15; int s = e >> 4; if (s < 256) { o[w++] = (byte)s; continue; } if (s == 256) break; s -= 257; int n = lenAt[s], x = lenMore[s]; if (x > 0) { n += (int)(bits & (1ul << x) - 1); bits >>= x; have -= x; }
                    Fill(); e = d[bits & 32767]; if (e == 0) throw new FormatException("bad code"); bits >>= e & 15; have -= e & 15; s = e >> 4; int far = farAt[s]; x = farMore[s]; if (x > 0) { far += (int)(bits & (1ul << x) - 1); bits >>= x; have -= x; } for (int p = w - far; n > 0; n--) o[w++] = o[p++];
                }
            } while (!last);
            if (w != size) throw new FormatException("wrong length"); return o;
        }
    }
}
