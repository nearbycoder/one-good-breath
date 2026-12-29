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
            if (b.Length < 36 || b[0] != 'B' || b[1] != 'S' || b[2] != 'M' || b[3] != '3') throw new FormatException("not BSM3"); o = 8; var q = new Model(); Vector3 a = V(), z = V(); q.Box.SetMinMax(a, z);
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; q.Nodes = new Node[I()];
            for (int n = 0; n < q.Nodes.Length; n++)
            {
                int len = I(); var k = q.Nodes[n] = new Node { Name = System.Text.Encoding.UTF8.GetString(b, o, len) }; o += len; k.Pivot = V(); Vector3 lo = V(), hi = V(); int nv = I(), v0 = o; o += nv * 28; int ni = I(), i0 = o, w = nv > 65535 ? 4 : 2; o += (ni * w + 3) & ~3; if (nv == 0) continue;
                var m = k.Mesh = new Mesh { name = name + "/" + k.Name }; m.SetVertexBufferParams(nv, Layout); m.SetVertexBufferData(b, v0, 0, nv * 28, 0, quiet); m.SetIndexBufferParams(ni, w == 4 ? IndexFormat.UInt32 : IndexFormat.UInt16); m.SetIndexBufferData(b, i0, 0, ni * w, quiet);
                var box = new Bounds(); box.SetMinMax(lo, hi); box.Expand(.05f); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni) { bounds = box, vertexCount = nv }, quiet); m.bounds = box; m.UploadMeshData(true);
            }
            return q;
        }
    }
}
