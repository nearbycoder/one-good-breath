# One Good Breath: design and contracts

**The moon fell down. You blow glass. Start small.**

Read this whole file before you touch anything. It is short because it is binding. The code contracts are `unity/Assets/OGB/Rules/Contract.cs` and `unity/Assets/OGB/Game/Core/G.cs`.

## 1. The verb

Hold to blow. Keep turning so it does not sag. Let go at the right moment.

- **One breath is one piece.** A fresh gather is always already on the pipe. HOLD (pointer, space, gamepad A or right trigger, finger) and it swells. LET GO and it drops off the pipe, rings, and is worth something. About 2.2 s for a marble, up to 7 s for a dome. New gather arrives by itself in 0.6 s.
- **Turning.** Pointer moved sideways (or dragged, or A/D, arrows, left stick) rubs the pipe and gives it spin. Spin has inertia. Either direction works, rubbing back and forth works. The pipe also turns slowly by itself, so somebody who only holds still makes nice, slightly slumped glass. Never needs fast movement.
- **The moment.** As the wall thins, the glass starts to **sing**: a rising glass-harmonica note and a rim of light. `Blob.Sing` goes 0 to 1. Let go between `SingLow` and `SingHigh` = a Good Breath (perfect). Later is more daring and more valuable, right up to `SingBurst`, when it pops into golden angel-hair confetti, which somebody also wants (worth about 60%, own styles, never a loss).
- **Nothing fails.** Every accident is a style with a name that somebody collects.
- Holding forever is fine: it bursts, pays, gathers again and keeps blowing. An assist setting ("Let go for me") releases at a safe moment. Never reward fast clicking.

**What the player sees:** white-hot orange blob at the end of a pipe, close up, in the dark. It is the brightest thing in the world. It stretches, droops, thins, glows, and as it cools it goes from orange to *clear coloured glass*, and light starts to pour through it onto the wet stone.

## 2. Build = Shape × Skin × Colour

Three dials, freely changed at any time once owned. They change the blob's behaviour live, so every one is a verb change.

**Shapes** (`Shape`): *Free* (round-ish, sags, goes tall). *Block* (cherrywood cup: rounder, sags half, grows 40% bigger before it sings). *Jacks* (pinches a neck: a bottle; the air goes into the far bubble faster and faster). *Paddle* (flat base, stands up; wide bowls). *Optic* (ribbed mould: ribs that open like a pumpkin; turning twists them; twist is worth money). *LongDrop* (gravity is your friend: stop turning and it stretches long; length is worth money, evenness is not). *Twin* (two breaths per piece: first bubble sets, a second grows after it; the two values multiply).

**Skins** (`Skin`): *Plain*. *Cane* (candy stripes; turns wind them into a spiral; each whole turn adds value). *Murrine* (tiny flowers that open as it swells: worth more the bigger it opens). *Leaf* (silver leaf that tears into flecks as it stretches; worth more the thinner). *Thread* (a hot thread laid in a spiral while you turn). *Crackle* (let go hot = ice crackle; rewards early release).

**Colours** (`Colour`): *Clear* honest. *Amber* stays hot longer. *Sea* loves a slump: slump counts as evenness. *Cobalt* stiff: sags a third as much. *Ruby* daring pays double. *Vaseline* (uranium) glows by itself and hung pieces keep paying a trickle. *Moon* is lighter than air: it sags **up**, and grows half as big again.

## 3. The five places (acts)

The same verb each time, with the camera further back and the thing on the pipe absurdly bigger. Pipe is always horizontal, glass in the middle of the picture. `Stage.Unit` (metres per blob unit) grows: 0.03, 0.2, 0.5, 2.5, 20.

| Place | Kinds | What you see | Light goes to | Colour script |
| --- | --- | --- | --- | --- |
| **Bench** | Marble, Bead, Bauble, Bottle | Tiny stone workshop at night, wet flagstones, furnace mouth glowing at the left, tool wall behind, window with the dark village and a cold glow from the hill where the moon is | Shelves and rafters fill with your glass | Black, soot, ember orange, one cold blue window |
| **Square** | Lantern, Bell | You wheeled the bench outside. Cobbles after rain, a well, crooked houses, strings between chimneys | Lanterns on strings; windows come on one by one; people come out | Indigo night turning to warm amber pools |
| **Harbour** | Float, Lens | On the quay. Black water that mirrors, boats, a dead lighthouse. The pipe hangs from the crane | Floats on the water, lamps on masts, then the lighthouse beam turns | Teal, bottle green, sodium gold |
| **Observatory** | Cloche, Dome | A hill above the clouds. A broken dome, brass telescope, frost, stars | Panes in the dome, garden cloches with things growing under them | Violet, silver, brass; first hint of dawn green |
| **Crater** | Moonlet, Moon | The moon, half in the ground, cracked, dusty, enormous. Everybody is here with their lamps | Moonlets float up and stay in the sky | Bone white on black, then every colour you ever melted |

Each place has **Light 0..100%**. Every piece made there adds light. The set visibly brightens (lamps on, windows on, fog clears, people appear) at 0/25/50/75/100. At 100% the next place can be opened for a price. Old places stay visitable and keep their hung glass forever.

## 4. Economy (rules agent owns the numbers)

- **Glints ✦** are the money: light people pay with. Value of a piece = kind base × size × (evenness, thinness, daring, twist/tall/etc by build) × colour × upgrades × chain × order × hearts. First time a named style is made: ×5 and a card in the Style Book.
- **Sand** by colour: Sea, Vaseline and Moon colours need sand that comes from **trips to the crash site** (send somebody with a cart; 2 to 8 minutes; comes back with sand and a choice of 1 of 2 finds). Trips never fail.
- **Orders**: 3 villagers at the door want something specific ("something tall and blue, for a short sad man"). ×3 value. No timer, skip for free.
- **Good Breath chain**: consecutive perfect releases raise a chain (max 8, later 12). A miss drops it by half, never to zero.
- **People (apprentices)**: up to 6. Each repeats a piece **you made** (the Copybook: record any recent piece on anyone), at their own speed, with their own wobble. Their visible copies are wobbly versions of your profile. A better recording makes them better: active play feeds idle play.
- **Re-melting** (prestige, first offered when the Square is finished): choose up to 3 of your best hung pieces and put them back in the pot. Their colours stay in the glass forever as **Hearts** of that colour. Resets glints and most wall upgrades; keeps places, people, styles, hearts, colours, tools known (tools come back at 10% price). Each colour's first heart changes a rule: Amber: every gather starts already half blown. Sea: any slump also adds to the chain. Cobalt: a second pipe: the last piece is repeated by the pipe beside you. Ruby: bursting keeps the chain. Vaseline: hung pieces pay ten times as much. Moon: Twin works with every shape. Clear: orders ×5 instead of ×3. More hearts multiply value. A re-run reaches the old peak in under a third of the time and is plainly quicker in the first 30 s.
- **Offline**: full credit up to 12 h at people's rates, returned as a scene: the shelf of what they made while you slept, and pick one of two.
- **Length**: careful player 3.2 to 4 h to the credits, sloppy under 6 h, almost-idle under 10 h. First sale 3 s, first upgrade under 30 s, second dial by 2 min, first person by 8 min, Square by 15 min, first re-melt 35 to 50 min. Never 4 minutes without something useful to buy or do.

### Upgrades: the tool wall

The upgrade screen is the **real wall of the workshop**: objects on pegs with chalk price tags. Five sections you pan between: Hands, Fire, Breath, Colour, People. Buying one takes it down and it is then seen in use.

Ids are fixed (the wall model, the UI and the rules share them). (V) = changes the verb. `<n>` = levels.

- **Hands**: `block` V, `jacks` V, `paddle` V, `optic` V, `longdrop` V, `twin` V, `cane` V, `murrine` V, `leaf` V, `thread` V, `crackle` V, `chair`<3> V (the pipe turns itself, faster), `gloves`<4> (hold thinner glass: sings later, pays more for thin), `tweezers` V (rival of `mallet`: small pieces come three at a time), `mallet` V (rival of `tweezers`: 1 in 6 pieces comes out double size)
- **Fire**: `gather`<11> (a bigger gather: unlocks the next Kind), `furnace`<8> (bigger, hotter: value), `glory` V (glory hole: glass reheats while you blow, never stiffens), `annealer`<5> (thin and daring pay more), `coal`<4> (new gathers arrive faster), `skylight` V (rival of `hood`: daring window counts twice at night glow), `hood` V (rival of `skylight`: window for a Good Breath is half as wide again)
- **Breath**: `lungs`<6> (blow faster), `cheeks` V (first puff is instant: skips the slow start), `whistle`<3> V (the singing note starts earlier and the window is wider), `overtone` V (chain goes to 12 and each link rings a chord), `bellows` V (airship bellows: hold to pump, breath never tires, size ×2), `chorus` V (people hum along: when you make a Good Breath each person finishes a piece at once)
- **Colour**: `amber`, `cobalt`, `ruby`, `sea` (needs sand), `vaseline` (sand), `moon` (sand) all V; `frit`<5> (deeper colour, pays more), `mix` V (two colours swirled: second colour dial), `book`<3> (each named style pays more forever)
- **People**: `wick`, `juno`, `twins`, `vicar`, `ines`, `osei` (hire: six people), `teach`<6> (steadier hands), `copybook` V (you may record any piece on anyone; before it they copy your last good one), `cart`<4> (faster trips, more sand), `bell`<2> (more orders at the door), `lamplighter` (hung pieces earn), `song`<4> (people work faster)

That is 60-odd levels over 47 ids.

## 5. Story and voice

Dry, warm, short, specific. British village, no dates, no villains. You have taken over the glassworks from your aunt Orla, who left a note: *"Gone to look at the moon. Back Thursday. Do not let the furnace go out."* It has been Thursday several times. The moon came down on a Tuesday and missed the pub.

People: **Wick** (nine, candle-maker's child, thinks glass is a slow kind of candle), **Juno** (out-of-work lamplighter, resents nothing, mentions it often), **the Twins** (Hal and Mal; one wage), **the Vicar** (has preached against vanity, wants a very large window), **Ines** (harbourmaster, speaks in tides), **Dr. Osei** (astronomer, "between moons").

**Ending (never cut).** At the Crater, with the Crater lit and `gather` at Moon, the whole village brings the airship bellows. One breath, held 60 to 75 seconds in beats (`FinaleState.Beat` 0..7): a first puff; each person joins and the glass jumps; the colours you kept swirl in one by one; all the pieces you hung in every place light up and send their light to it; it sings with every note of the score. It cannot burst. If you let go early it waits, holding its shape: carry on when you like. At the end the prompt is only: **let go.** The new moon comes off the pipe, does not fall, and goes up. Moonlight crosses the crater, the hill, the harbour, the square, and lands on the workbench on your very first marble. Aunt Orla's voice line (text): "There you are. It's Thursday." Credits over the lit village. Then endless mode: *other villages have written in*. Moons of other colours, no more plot.

Letter keys (rules emit them, `Rules/Words.cs` holds the text): `bench.0 .25 .50 .75 .100` and the same for `square harbour observatory crater`; `first.piece first.burst first.perfect first.order first.style first.trip first.person`; `person.wick person.juno person.twins person.vicar person.ines person.osei`; `colour.amber` and so on for each colour; `remelt.1` to `remelt.5`; `trip.0` to `trip.3`; `finale.0` to `finale.7`; `end.orla`; `endless.1`; `away`.

## 6. World layout and models

Unity units are metres, +Y up, left-handed. Bloodshot is right-handed: the importer flips X. Every model sits on Y = 0 with its front towards -Z in Unity (+Z in Blood), origin at the middle of the base, unless noted. **All set models share one shader** (`OGB/World`): triplanar layers from a texture array picked per vertex, plus vertex dye, vertex AO, and an emission/SSS channel. No UVs needed.

Model file: `Resources/Models/<name>.bytes`, format **BSM3** (see `docs/MODELS.md`, owned by the pipeline agent). Material layer names (fixed order, index = array slice):
`0 flagstone, 1 cobble, 2 oak, 3 darkwood, 4 brick, 5 plaster, 6 iron, 7 brass, 8 slate, 9 moonrock, 10 sand, 11 cloth, 12 leather, 13 skin, 14 leaf, 15 paint`.
Special layers (no texture): `100 glow` (dye × emission, driven by light level), `101 window` (glows when the place is lit), `102 wax` (SSS), `103 ember` (animated hot coals), `104 glass` (cheap set-dressing glass), `105 water-wet` (dark wet gloss).
Named nodes stay separate when the name starts with `~` (moving or clickable parts: `~wheel`, `~door`).

Model list (name: size, notes). H = seen close, two or more look-and-fix passes, 8k to 40k tris. M = middle, 2k to 10k. F = far, under 2k.

- **shop** (models/shop.blood): `workshop` (the room shell: 5 x 4 x 3 m interior, stone walls, beams, chimney breast, window opening with mullions, flagstone floor with a drain, open towards the camera; H), `furnace` (1.6 m, brick and iron, arched mouth with `103 ember` inside, door on `~door`; H), `bench` (glassblower's bench: long arms the pipe rolls on, seat, scorched wood; H), `pipe` (blowpipe 1.4 m, along +Y, tip at origin, wooden grip, mouthpiece; H), `marver` (steel table; H), `annealer` (iron kiln on legs; M), `shelf` (wall shelf 1.6 m; M), `rafter` (beam with hooks; M), `stool`, `bucket` (with water), `crate` (straw-packed), `lampcage` (M each), `bellows` (airship bellows with brass and patched canvas, `~top` moves; H).
- **tools** (models/tools.blood), H, each about real size, origin at its hanging point, hanging down -Y: `t_block t_jacks t_paddle t_optic t_longdrop t_twin t_cane t_murrine t_leaf t_thread t_crackle t_chair t_gloves t_tweezers t_mallet t_gather t_furnace t_glory t_annealer t_coal t_skylight t_hood t_lungs t_cheeks t_whistle t_overtone t_bellows t_chorus t_frit t_mix t_book t_teach t_copybook t_cart t_bell t_lamplighter t_song`, `jar` (colour jar with cork, glass 104 and sand inside dyed white so it can be tinted), `pegwall` (4 x 2 m section of plank wall with pegs, soot, chalk marks).
- **village** (models/village.blood): `house_a house_b house_c house_d` (crooked stone and timber houses, 101 windows, 7 to 10 m; M, silhouettes with chimneys), `pub` (The Near Miss; M), `church` (M), `well`, `lamppost`, `cobbles` (24 x 24 m wet ground with puddle hollows and a gutter), `steps`, `wall_low`, `cart`, `sign`, `barrel`, `flowerbox`, `bunting` (rope with hooks 8 m), `hill` (F, distant hill silhouettes 300 m), `village_far` (F, cluster of roofs seen from the hills).
- **harbour** (models/harbour.blood): `quay` (30 m stone quay with rings and steps; M), `crane` (timber harbour crane with chain; M), `boat_a boat_b` (fishing boats with mast; M), `dinghy`, `lighthouse` (24 m, `~lamp` head; M), `net`, `bollard`, `lobsterpot`, `pier`, `buoy`, `anchor`, `rocks`.
- **heights** (models/heights.blood): `observatory` (round stone drum 14 m, broken iron dome ribs with missing panes; M), `telescope` (brass, 5 m, `~tube`; H), `terrace` (flagstone hilltop with frost and a balustrade; M), `orrery` (brass; M), `chartdesk`, `plantbed` (soil and seedlings, 14 leaf), `pine`, `boulder`, `fallenmoon` (the moon half buried, 120 m, craters, one huge crack with faint light inside; H silhouette), `craterfloor` (80 m of ejecta, dust, rim rocks), `shard_a shard_b shard_c` (moonrock splinters), `gantry` (timber and airship-girder rig that holds the giant pipe; M), `tent`, `airship` (patched, moored; M).
- **people** (models/people.blood): `wick juno twins vicar ines osei orla` and `folk_a folk_b folk_c folk_d` (stylised, chunky, warm, 1.2 to 1.8 m, big coats and scarves, faces that read at 200 px; nodes `~head ~armL ~armR ~body` with origins at the joints; M to H), `cat`, `gull`.

## 7. Look

The material showcase: **deep darkness round one glowing thing.** Exposure for the dark; the glass is the light source. References: Joseph Wright of Derby, *Blade Runner 2049* orange, *Inside*, *Return of the Obra Dinn* restraint, real Murano workshop photography. Every frame has a foreground (dark, out of focus: bench arm, tool, rope), a middle (the glass), a background (depth, fog, a far cold light).

How each technique belongs here: 01 noise in every surface and in the glass (seeds, cords). 02 normals on stone, wood, brick. 03 wet and dry flagstones, polished bench arms. 04 vertex AO baked by our own tool plus SSAO on High and Ultra. 05 cold moon-glow through the window with soft shadows, and the furnace. 06 wax, skin, leaves, thick coloured glass. 07 true planar mirror on the wet floor, the puddles, the harbour and the frost. 08 caustics thrown by the glass in hand and by hung glass onto stone, and on the quay wall. 09 Fresnel rim on glass and people. 10 furnace haze, window shafts, sea fog, moon dust. 11 bloom only from hot glass, coals, lamps, windows. 12 ACES with per-place exposure.

Works on WebGL 2 (no compute, no VFX Graph, no Shader Graph needed). One main directional light with shadows; all other lights are our own lamp array in the world shader.

## 8. Who owns which files

One owner per folder. Do not edit somebody else's files; if you need something, code against the contract and mention it in your final report. Never edit `Contract.cs` or `G.cs` without a strong reason; adding a field is fine, renaming is not.

| Agent | Owns |
| --- | --- |
| rules | `Rules/*` except Words.cs, `tests/bot/*` |
| words | `Rules/Words.cs` |
| core | `Game/Core/*` (Main, Inp, Prefs, Save, Autopilot) |
| glass | `Game/Glass/*`, `Game/Fx/*`, `Shaders/Glass*`, `Shaders/Fx*` |
| gfx | `Game/Gfx/*`, `Shaders/World*`, `Shaders/Sky*`, `Shaders/Fog*`, `Shaders/Water*`, `Editor/Setup.cs` |
| stage | `Game/Stage/*` |
| ui | `Game/UI/*`, `Resources/UI`, `Resources/Fonts` |
| sound | `audio/*`, `Game/Sound/*`, `Resources/Audio` |
| pipeline | `models/kit.blood`, `models/main.blood`, `models/build.sh`, `tools/bakeao*`, `Editor/Models*`, `docs/MODELS.md` |
| shop, tools, village, harbour, heights, people | their one `.blood` file each |
| textures | `models/tex/*`, `Resources/Tex/*` |
| keyart | `models/art/*`, `press/*` art, icon |
| builds | `Editor/Build*`, `Editor/WebPack*`, `tools/*`, WebGL template |
| site | `site/*`, `README.md`, `CREDITS.md`, `LICENSE` |

The integrator (main thread) owns the Unity project itself: **no agent opens `unity/` with the editor.** Agents that need an editor use a private copy (`cp -a --reflink=auto unity ~/idle8/work-one-good-breath/<agent>-unity`), one at a time per machine through `tools/lock.sh` with `KIT_LOCK_NAME=ogb-editor KIT_SLOTS=2`, displays 162 to 169, `-force-vulkan`. `tools/check.sh` compiles all C# in seconds without an editor.
