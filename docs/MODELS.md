# Models

Every model is code: Blood (bloodshot) builds the mesh, `tools/bakeao` bakes the soft shading, Unity loads one small file.

## For modellers

```
models/build.sh <group> [names]     groups: shop tools village harbour heights people      no names = all
tools/look.sh <name> [yaw,pitch]    a lit picture: build/shots/m_<name>.png                (Read it with your picture tool)
tools/sheet.sh <group>              contact sheet: build/shots/sheet_<group>.png
```

Your file is `models/<group>.blood`, `namespace bloodshot.ogb`, and gives:

```
pub const ALL: [str; 2] = ["stool", "bucket"]
pub fn make(name: str) -> Option<Model> { if name == "stool" { return .Some(stool()) }; if name == "bucket" { return .Some(bucket()) }; .None }
```

Only `kit.blood`, `main.blood` and your file are compiled, in your own checkout, so nobody can break your build. The first build takes about 40 s, later ones less. Names private to your file should be `priv` or start with your group's letters: they share the namespace with the kit.

- Metres. +Y up, **+Z is the front**, +X is the right hand of somebody looking at the front. Triangles anticlockwise seen from outside. Stand it on Y = 0, origin in the middle of the base.
- `m.add(node, layer, mesh)` or `m.dyed(node, layer, mesh, |p, n| ink(0xRRGGBB, amount))`.
- **node**: `""` for everything that stays put. A name that starts with `~` stays a separate object (`"~door"`). Give it a hinge or joint with `m.pivot("~door", x, y, z)`; draw its parts in place, in the model's own space.
- **layer** (one of): `flagstone cobble oak darkwood brick plaster iron brass slate moonrock sand cloth leather skin leaf paint`, or without texture `glow window wax ember glass water-wet`. Aliases: `stone wood steel copper rope canvas straw rock tile`. A misspelt layer stops the build and says so.
- **dye** is paint over the layer's own colour: amount 0 leaves the texture alone, 1 replaces its colour (the height, bumps and roughness stay). For `cloth`, `paint`, `skin`, `leaf`, `glass`, `glow`, `wax` use amount 0.6 to 1 for the colour itself. For `glow` and `window` the dye is the colour of the light. Everything else: 0.1 to 0.6 for soot, wear, damp.
- Dye lives on corners. A long plank with eight corners cannot show a gradient: `dice(mesh, 0.1)` first.
- `m.hangs = true` for things that do not stand on a floor (no floor shadow is baked). `pipe shelf rafter lampcage bunting airship jar sign t_*` know it already.
- The baker prints one line per model: triangles, loose pieces, real size, the lowest point, mean AO, and warnings. It cuts long edges by itself where the shade changes, turns shells that are inside out, and repairs corners buried in other parts. Read the size: is it right?

## The space

**Unity (x, y, z) = Blood (x, y, -z)**, triangles rewound. So +X stays +X, the front looks towards **-Z in Unity**, and lettering reads the right way round. (DESIGN says "flips X": the result it asks for, front towards -Z, is this. A model with its front to the camera needs no turn when the camera looks along +Z.)

## BSM4, what ships

`tools/packmodels.mjs` turns every baked BSM3 file into BSM4 in place: 67 MB become 20 MB. Positions go into 10 to 16 bits of the mesh's own box (never coarser than 0.2 mm unless 16 bits run out, 2.3 mm on the largest hill), normals into 10 bits, everything else stays exact; all of it as differences, laid out byte by byte and deflated. `Models.cs` reads both, with its own small inflate, so a freshly baked BSM3 file works too.

## BSM3, the file

`Resources/Models/<name>.bytes`, little endian, already in Unity's space, vertices ready for the GPU.

| | |
| --- | --- |
| `char[4]` | `BSM3` |
| `u32` | version, 3 |
| `f32 x 3, f32 x 3` | bounds of the whole model: min, max |
| `u32` | node count. Node 0 is always `main` (it may be empty) |
| per node | |
| `u32, bytes` | name length, UTF-8 name (`main`, `~door`) |
| `f32 x 3` | pivot, in model space. Vertices are relative to it |
| `f32 x 3, f32 x 3` | bounds, relative to the pivot: min, max |
| `u32` | vertex count, then 28 bytes each |
| `u32` | index count, then `u16` each (`u32` each when there are more than 65535 vertices), padded to 4 bytes |

One vertex, 28 bytes:

| offset | format | semantic | meaning |
| --- | --- | --- | --- |
| 0 | Float32 x 3 | POSITION | metres |
| 12 | SNorm16 x 4 | NORMAL | xyz, w = 0 |
| 20 | UNorm8 x 4 | COLOR | dye: rgb in **sRGB** (convert in the shader), a = how much |
| 24 | UNorm8 x 4 | TEXCOORD0 | x: layer index / 255, y: baked AO (1 = open), z: thickness t, metres = 0.2 * t * t (for SSS), w: a random number per loose piece (vary tone, shift and turn the texture per plank or stone) |

Layer in the shader: `int layer = (int)round(uv.x * 255);` All three corners of a triangle always have the same layer, so plain interpolation is safe. Layers 0 to 15 are texture slices, 100 glow, 101 window, 102 wax, 103 ember, 104 glass, 105 water-wet.

### Reader

```csharp
static readonly VertexAttributeDescriptor[] Layout = {
    new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
    new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4) };

/// <summary>Builds an object with one child per moving node ("~door", "~head"); the still part sits on the root.</summary>
public static GameObject Read(string name, byte[] b, Material mat, Transform parent)
{
    int o = 0;
    int I() { int v = BitConverter.ToInt32(b, o); o += 4; return v; }
    float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; }
    Vector3 V() => new(F(), F(), F());
    if (b.Length < 36 || b[0] != 'B' || b[1] != 'S' || b[2] != 'M' || b[3] != '3') throw new FormatException(name);
    o = 8; V(); V();
    var root = new GameObject(name); if (parent) root.transform.SetParent(parent, false);
    const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
    for (int n = I(); n > 0; n--)
    {
        int len = I(); var node = System.Text.Encoding.UTF8.GetString(b, o, len); o += len;
        Vector3 pivot = V(), lo = V(), hi = V(); int nv = I(), v0 = o; o += nv * 28; int ni = I(), i0 = o, w = nv > 65535 ? 4 : 2; o += (ni * w + 3) & ~3;
        var go = root; if (node != "main") { go = new GameObject(node); go.transform.SetParent(root.transform, false); go.transform.localPosition = pivot; }
        if (nv == 0) continue;
        var m = new Mesh { name = name + "/" + node };
        m.SetVertexBufferParams(nv, Layout); m.SetVertexBufferData(b, v0, 0, nv * 28, 0, quiet);
        m.SetIndexBufferParams(ni, w == 4 ? IndexFormat.UInt32 : IndexFormat.UInt16); m.SetIndexBufferData(b, i0, 0, ni * w, quiet);
        var box = new Bounds(); box.SetMinMax(lo, hi); m.bounds = box; m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni) { bounds = box, vertexCount = nv }, quiet); m.UploadMeshData(true);
        go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }
    return root;
}
```

Cache the meshes per name, not the objects. `node` names are found with `root.transform.Find("~door")`.
