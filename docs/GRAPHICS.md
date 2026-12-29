# Graphics: the twelve

Every technique below runs in the shipped places, on computers and in the browser. Each one can be switched off while you play: **Settings, Graphics lab**. The pictures are the same frozen moment with only that technique changed, taken from the real game by `tools/graphics.sh`.

Everything solid is drawn by one shader, [World.shader](../unity/Assets/OGB/Shaders/World.shader). Glass has its own, `OGB/Glass`. The switches are twelve numbers the shaders read (`_OgbT`), so nothing is swapped or reloaded when you flip one.

| # | Technique | Where it is and how it works | Off | On |
| --- | --- | --- | --- | --- |
| 01 | Procedural noise | Every surface: grain, stains, soot and wear are layers of noise in the 16 materials, and a second, larger noise breaks up tiling across walls and ground. Also the clouds, the fog's patches and the waves. | [off](graphics/01-off.jpg) | [on](graphics/01-on.jpg) |
| 02 | Normal mapping | Mortar, cobbles, wood grain, craters in moon rock, ripples on water. Mapped from three sides, so there are no seams. | [off](graphics/02-off.jpg) | [on](graphics/02-on.jpg) |
| 03 | Roughness map | Worn stone shines where feet polished it, brass is bright where hands hold it and dull in the corners, rain pools are smooth and the ground between them is not. | [off](graphics/03-off.jpg) | [on](graphics/03-on.jpg) |
| 04 | Ambient occlusion | Baked into the corners of every model by a ray tracer (`tools/bakeao.c`), times the cracks in the material, times screen-space occlusion on Medium and up. | [off](graphics/04-off.jpg) | [on](graphics/04-on.jpg) |
| 05 | Soft directional shadows | The moon, through the window at the bench and across the square outside. Up to four cascades, soft edges, a shorter and sharper range indoors. | [off](graphics/05-off.jpg) | [on](graphics/05-on.jpg) |
| 06 | Subsurface scattering | Light through the glass you blow (thin walls glow, thick ones stay deep), through skin, leaves, wax and canvas. The models carry their own thickness. | [off](graphics/06-off.jpg) | [on](graphics/06-on.jpg) |
| 07 | Planar reflection | A second camera draws the real scene mirrored: in the harbour, in rain pools on the cobbles, on the polished dish floor. | [off](graphics/07-off.jpg) | [on](graphics/07-on.jpg) |
| 08 | Caustics | The glass on the pipe throws its own moving light on the bench, in its own colour, and water throws ripples on whatever stands beside it. | [off](graphics/08-off.jpg) | [on](graphics/08-on.jpg) |
| 09 | Fresnel rim light | A cold edge from the moon side on people, tools and glass, so they stand off the dark. | [off](graphics/09-off.jpg) | [on](graphics/09-on.jpg) |
| 10 | Volumetric fog | Height fog with drifting patches that every lamp lights, and shafts of moonlight marched through the shadow map. | [off](graphics/10-off.jpg) | [on](graphics/10-on.jpg) |
| 11 | Emissive bloom | Only what is truly bright: the furnace, hot glass, lit lamps. The threshold sits above white, so nothing goes milky. | [off](graphics/11-off.jpg) | [on](graphics/11-on.jpg) |
| 12 | ACES filmic tone mapping | Exposure is tuned per place and changes as the place lights up. | [off](graphics/12-off.jpg) | [on](graphics/12-on.jpg) |

## Quality levels

Chosen by itself on the first start, changeable in Settings. The game also lowers its resolution a little when a machine falls behind.

| | Low | Medium | High | Ultra |
| --- | --- | --- | --- | --- |
| Lamps lighting each pixel | 12 | 20 | 32 | 32 |
| Mirror | quarter size | third | half | half |
| Shadows | one cascade | two | four | four, 4096 |
| Screen-space occlusion | no | yes | yes | yes |
| Light shafts | no | 12 steps | 20 steps | 20 steps |
| Edge smoothing | none | 2x | 2x | 4x |
| Depth of field at the bench | no | no | yes | yes, finer |
