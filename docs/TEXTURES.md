# Textures: exact encodings

Everything here is baked by our own code; run `models/tex/build.sh`. No photographs, no downloads. The sixteen tiles and the noise are Blood (`models/tex/*.blood`, in a bloodshot checkout). The four light maps (caustic, glass_caustic, env_studio, env_night) that ship were made by `models/tex/light.c`, a plain C program with the same physics as `light.blood`: rays bent by Snell's law and counted on the floor, and a small path tracer with a surface-aware blur against grain. It takes about a minute of processor time; the Blood version works too (`LIGHT=blood`) but took too long on release day.

## world_albedo.png and world_normal.png (Resources/Tex)

4096 x 4096, a 4 x 4 grid of 1024 tiles, slice 0 top left, left to right, then down. Unity: `textureShape = Texture2DArray`, `flipbookColumns = flipbookRows = 4`, wrap Repeat, trilinear, aniso 8, `alphaSource = FromInput`, `alphaIsTransparency = false`. Every tile repeats seamlessly in both directions.

| File | sRGB | R G B | A |
| --- | --- | --- | --- |
| `world_albedo` | **on** | base colour (for iron and brass: metal reflectance) | height, linear, 0..1, 0.5 is about the middle, 1 is the highest point |
| `world_normal` | **off** | R = normal x * .5 + .5, G = normal y * .5 + .5 (+Y is up the picture = Unity's +V), B = **roughness** (perceptual, 0 smooth) | ambient occlusion, 1 open |

```hlsl
half4 a = SAMPLE_TEXTURE2D_ARRAY(_WorldAlbedo, s, uv, layer); half4 q = SAMPLE_TEXTURE2D_ARRAY(_WorldNormal, s, uv, layer);
half3 n; n.xy = q.xy * 2 - 1; n.z = sqrt(saturate(1 - dot(n.xy, n.xy))); half rough = q.z, ao = q.w, height = a.w;
```

`uv = metres / Tile[layer]`. Tile = how many metres one repeat covers, Deep = metres between height 0 and height 1 (for parallax and wet hollows). Woods, brass brushing, paint strokes and leaf midribs run along **V** (up the picture). Brick, slate courses run along U.

| # | Layer | Tile m | Deep m | Metal | Notes |
| --- | --- | --- | --- | --- | --- |
| 0 | flagstone | 2.0 | .020 | | worn York stone flags, sooty joints, polished walkways |
| 1 | cobble | 1.6 | .045 | | rounded setts, already damp: tops roughness .3 |
| 2 | oak | 1.0 | .004 | | grain, rays, two knots, saw marks |
| 3 | darkwood | 1.0 | .006 | | smoked and charred timber, alligator cracks |
| 4 | brick | 0.9 | .012 | | Flemish bond, 12 courses, lime mortar, soot |
| 5 | plaster | 2.0 | .006 | | lime, trowel marks, hairline cracks |
| 6 | iron | 0.6 | .003 | partly (rust is not: metal = 1 - smoothstep(.6, .8, rough)) | forged, scale, rust |
| 7 | brass | 0.4 | .001 | 1 | brushed, aged, fingerprints in the roughness |
| 8 | slate | 1.2 | .020 | | split slates in courses |
| 9 | moonrock | 2.0 | .030 | | craters in craters, glassy beads (roughness .1) |
| 10 | sand | 1.0 | .020 | | wind ripples, bright and dark grains |
| 11 | cloth | 0.25 | .0015 | | wool twill, light and neutral: multiply by the dye |
| 12 | leather | 0.5 | .002 | | pebbled, creased |
| 13 | skin | 0.4 | .0008 | | pores and soft blotches, light and neutral: multiply by the dye |
| 14 | leaf | 0.25 | .0015 | | midribs, side veins, net |
| 15 | paint | 1.0 | .002 | | chipped, light and neutral: multiply by the dye |

```hlsl
static const float TILE[16] = { 2, 1.6, 1, 1, .9, 2, .6, .4, 1.2, 2, 1, .25, .5, .4, .25, 1 };
```

## noise.png

512 x 512, linear (sRGB off), uncompressed if possible, repeat. R = smooth value/gradient noise (8 cells), G = Worley distance (12 cells, 0 at a point, 1 far), B = fractal noise (5 octaves from 4 cells), A = blue noise (flat histogram, use unfiltered at whole texels for dither).

## caustic.png

512 x 512, linear, repeat. Real photon maps: light bent by Snell's law through a wavy periodic water surface and counted on the floor. R and G are two different water surfaces: scroll them against each other and combine with `min(r, g)` (or multiply) for moving water. B and A are light through lumpy glass, also tiling, for the walls and floor near hung glass. Brightness: `light = value * value * 6` (mean about 1).

## glass_caustic.png

1024 x 1024, linear, clamp. Four cookies in a 2 x 2 grid (each 512, black at its edge; the piece itself reaches to 0.625 of the half width), RGB with real colour dispersion: top left a plain bubble, top right the ribbed optic mould, bottom left a twisted cane, bottom right a tall bottle. `light = rgb * rgb * 8`. Project it below the glass in hand and multiply by the glass colour.

## env_studio.png and env_night.png

1024 x 512 equirectangular, sRGB **off**, U repeat, V clamp, mipmaps on. HDR in RGBM with a square curve: `float3 e = t.rgb * t.a; float3 light = e * e * 16;`. Direction: `u = atan2(d.x, d.z) / (2 PI) + .5`, `v = d.y` through `asin(d.y) / PI + .5` (Unity axes, +Z in the middle of the picture, +X to its right, up is up). Use mip level for blur: `lod = rough * 7`. What a lamp throws on the walls is counted 4 to 5 times stronger than the lamp looks in the picture (the picture stops at 16), so that the room can be read in the glass. Mean light: studio 0.033, night 0.024.

- `env_studio`: the workshop as the glass sees it: the camera looks along +Z. Furnace mouth on the left (-X), tool wall in front (+Z), cold window front right, lamps, dark opening behind the camera (-Z).
- `env_night`: outside: indigo sky with stars, the cold glow of the moon behind the hill, a row of warm windows and lamps, wet ground.
