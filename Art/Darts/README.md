# Dart art sources

The Dart's art sources: the Blender script, the close-up model it builds, its renders and the references. Unity never imports this folder.

| Path | What it is |
| --- | --- |
| `build_dart.py` | Builds the close-up model of design A, interceptor (stage 2): the stage 1 draft with full detail, its baked maps and the parts the engine states drive. Renders it and exports it for the Dart look, using the shared Blender code in `Art/ConceptToModel/blender_model.py`. |
| `dart_finish.py` | Composes the hull's finish (below) from what the bake gives about each texel of the atlas: the wear, grime, tone and heat, and the markings. `build_dart.py` calls it; it also runs alone, with plain Python, from a bake saved with `--bake-cache`, in under two minutes. |
| `panel_lines.py` | Writes `DartPanelLines.png`, the panel lines and screw heads the hull's shader draws (below), from the detail map, in under a second. `build_dart.py` and `dart_finish.py` use it; it also runs alone with plain Python: `python Art/Darts/panel_lines.py`. |
| `make_markings.py`, `markings.png`, `markings-sides.png` | Draws the markings the finish lays on the hull, in the model's own top view and in a side view of each side of the blue body (4000 pixels per unit): the hull number, the service and warning stencils, the emblem and the unit's code, and the hazard chevrons, in Sora. |
| `make_grain.py` | Makes `DartGrain.png`, a tiling grain (a fine normal grain, a speckle of tone and gloss, a broad mottling) that the hull's shader can project from the model's three axes. Its mottling makes the tone slightly uneven and says where the metal's scratches gather, and its speckle varies the tone a little. Its normal and gloss are off (0 in `DartHull.mat`): strong enough to see, they turned the grey to hammered stone and the paint to orange peel. |
| `model/dart-a.blend` | The close-up model, rebuilt from scratch on every run. Its hull material reads the maps the run writes into `Assets/Squadra/Visuals/Models/Dart/Textures`. |
| `renders/a/` | The review pictures (below). |
| `detail-map.json`, `detail-map-model.json` | The surface detail's part maps (below): what the concept shows, and what the model draws. |
| `renders/detail/` | The part maps drawn (`detail-map.png`, `detail-map-model.png`) and the model's own top view they are drawn on (`model-top.png`). |
| `renders/sandbox-10-units-high.png` | A capture from the game, the scale the gameplay comparison uses. |
| `reference/` | The generated references. They set the direction only; they are never textures, never traced and never ship. |

Designs C (frame) and the mix of A and C were drafted too and set aside by the author in favour of A. Stage 1's draft, `drafts/dart-draft-a.blend` built by `build_drafts.py`, is in the history before stage 2: the same script, extended and renamed, builds the close-up model from it.

## The references

- `dart-concept-a2-interceptor.png`: the approved concept of design A, from above and in three-quarter view. The draft's outline from above and its paint panels are measured from it, pixel by pixel, at 787 pixels per unit.
- `dart-a2-turnaround.png`: the same design from above, the side, the front and the rear, generated from the concept because the concept shows no side or front. Its heights are used; its front and rear spans came out about 20% too wide and are not.
- `dart-a2-nose-detail.png`, `dart-a2-tail-detail.png`, `dart-a2-underside-sections.png`: close-ups of the nose (gun bays, sensor eye, retro jets), the tail and engine, the underside and three cross-sections, generated from the concept and the turnaround. They settle what the concept does not show, such as where the retro jets sit; their scales disagree with one another, so nothing is measured from them.
- `dart-a2-gun-detail.png`, `dart-a2-mid-body-detail.png`, `dart-a2-wing-edge-detail.png`: the gun's profile and how its bay cradles it, the spine's levels with the blocks and the hatch's screws, and the wing's thick edges, generated from the concept for the second round of detail. Shapes are taken from them; sizes still come from the concept.
- `dart-finish-concept-rear.png`, `dart-finish-concept-three-quarter.png`: the finish, generated from game captures of the model: the Dart as a working drone, used but well maintained, from behind as Dodge Practice shows it and in the Showcase's three-quarter view. The finish follows them: its tone, wear, grime, markings and the engine's heat; the shape stays the model's.
- `dart-concept-c2-frame.png`, `dart-scale-a2.png`, `dart-scale-c2.png`: the first round's references for design C and the readability sheets.

## Building

From the repository root, with Blender 5.3:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python Art/Darts/build_dart.py
```

A run takes about ten minutes, nearly all of it baking the 4096-pixel maps (the surfaces about two, the occlusion about four, the light edges about one and a half). After `--`, `--no-render` only saves the `.blend`, the export and the maps; `--renders <dir>` renders into another folder, with the maps in its `textures` folder, without saving the `.blend`, the export or the maps, to look before replacing them; `--compare <dir>` renders only the comparisons with the concept, from the model before its detail, in seconds; `--map-picture` renders only the model's own top view the detail map is drawn on, `renders/detail/model-top.png`; `--bake-cache <file>` also saves what the bake gives the finish, so the finish can be tuned without baking again:

```powershell
python Art/Darts/dart_finish.py <file> <folder>
```

writes the three maps into the folder, as the build would, to look at in Unity before building again. A rerun writes the same maps, byte for byte, and the same model but for the time the FBX records: the bakes run on the CPU with a fixed seed, and the export's object IDs come from their names. A change made by hand in the `.blend` goes back into the script, since the next run overwrites it.

## The export

Every run that saves the `.blend` also writes, into `Assets/Squadra/Visuals/Models/Dart`:

- `Dart.fbx`: the hull, the parts, their plumes, the mount points and the muzzle points under the root, with the names and materials listed below, its edges bevelled in the mesh and its normals as built (each face reads flat and the bevels carry the turn); there is no normal map. Unity turns only the root to stand the model up, so the Dart look sets the root's rotation back to none and the hull lies as a Dart lies on the battlefield: nose along +X, left along +Y and top toward the game's camera.
- `Textures/DartBaseColor.png`: the base color in RGB (white where painted, so the owner's paint shows as chosen) and the **paint mask** in alpha.
- `Textures/DartMask.png`: metallic in R, ambient occlusion in G (a broad bake and a close contact bake, multiplied), the light edges in B and smoothness in A, as URP's Lit reads metallic and smoothness.
- `Textures/DartFinish.png`: the finish's layers, which the hull's shader lays on in colors of its own, tuned in Unity: the wear in R (down to bare metal), the grime in G, the light stencils in B and the hazard chevrons' yellow in A.
- `Textures/DartPanelLines.png` (`panel_lines.py`): how far each point of the hull's top, seen from above, lies from the nearest panel line, up to 2 mm (R), and from the nearest screw head's centre, up to 4 mm (G), for the left half (the right is its mirror), at about a quarter of a millimetre per texel; above it, the same for the blue body's steep sides, seen from the side, one strip for both. Two channels, uncompressed and without mipmaps (`DartLookAsset` imports it so).

The maps are one 4096-pixel atlas shared by the hull and every part. At the Showcase's closest zoom (a view 0.30 high) the Dart is about 3,600 pixels long on a 1080p screen, and the atlas gives about 1.2 texels to each of them, so the stencils stay sharp; the 2048-pixel atlas before it was magnified about 1.7 times there. The panel lines and the screw heads are finer than its texels can hold, so they are drawn by the shader instead (below).

Unity imports the model with the Dart look's own materials in place of the ones it names (`Models/Dart/Materials`): `DartHull` (shader `Squadra/DartHull`, URP's Lit reading the maps with the owner's paint laid on where the mask marks it, a clear coat on the paint, and a brightness and a smoothness for the unpainted metal and structure, tuned against the concept in the Showcase's light: a satin graphite metal, rough enough that its edges don't flash white as the Dart turns, its light edges brightened and polished smoother (`_EdgeLight`, `_EdgePolish`) and rubbed with fine scratches the shader draws (below); then the finish's layers, the paint weathered a little deeper and greyer than fresh, and the engine's bell lit from inside while it burns, its plates and seams drawn by the shader, by a heat and the flame's light `DartCloseUp` sets each frame on the engine alone). The paint is the Dart look's deeper shade of the owner's color (`DartLook.PaintFor`), not the palette's bright color itself, the glows in URP's Lit and `DartPlume` (shader `Squadra/DartPlume`). The `Dart` prefab beside it carries `DartCloseUp`, the Dart's controls, and `DartLook.asset` holds the whole look (see the README's Showcase section). **Squadra > Build Showcase Scene** makes the materials, the prefab and the look when they are missing (`DartLookAsset`). An FBX records when it was written, so a rerun changes the file even when the model is the same: commit it, and the maps, only when the model changed.

## What the model holds

The stage 1 draft's outline, volumes, part placement and paint areas, built one Blender unit long from the nose tip to the rear corner of the wingtips, nose along +X, top along +Z, the wings' mid-plane at z = 0, under a root empty `Dart`:

- `Hull`, one mesh of five pieces:
  - the body: a faceted fuselage on three levels above the wing roots (a flat top, a steep side, a lower ledge out to the wing), then an upright side and a flat keel; blue above the wing roots where the cover leaves it showing, bare metal beside the cover at the rear and in a strip along the ledge beside the cover all the way to the nose, grey below; flat along the top from the tail to about the guns, then tapering to the needle nose, every level following a smooth curve along the length so a reflection runs along it unbroken; 16 grille slots a side on the grey upper sides of the tail, each running from the grey strip up to the blue cover's edge; the spine thruster's port, cut through the fuselage on its centre line ahead of the hatch, the spine's flat top widening smoothly round it so the port fits; the sensor vent behind the nose, square at the back and pointed at the front, its floor ramping up to nothing;
  - the blue cover: a raised plate on the spine, following its levels a little above them with a stepped edge all round, its width on a smooth curve along the length; from above it starts over the grey tail, widening over the grille slope so the tail grilles meet its edge, widest at the hatch, and narrows along the nose to the tip, with the nose vent cut through it;
  - the wing and nose ledges: a solid grey frame, thick at the root and still thick at the tips, with a top flat out to its edge and a chamfer under the edge all round, whose side wall has a groove along it, and a wing thruster's port cut through each wing and its blue panel; from the gun bays forward the nose ledges ease down, rounded at both ends, to a flat plate running to the nose, just below the barrels;
  - the blue paint panels: plates standing on the grey frame, as in the concept, outlined as the author drew them on the detail map (number 16), their inner edges running under the body, about 1 mm proud beside the body and under half a millimetre at the tips (twice as proud, their painted walls outlined every plate in a bright band where lit and a dark one in shadow, far heavier than the finish concepts' thin line), each seated in a pocket so no gap shows round its foot (their undersides, hidden in the pockets, are left out);
  - the tail: the boxy grey housing ahead of the engine collar that the blue spine grows out of, the raised grey armour over the tail fins, a band of even width from the fin to the engine, standing tallest beside the engine, and the sensor blade lying in the nose vent.

  The `SensorEye` is a ball at the nose's tip, the needle running out of it.
- Mount points, empties on the hull: `Mount.Engine`, `Mount.Gun.L/R`, `Mount.RetroJet.L/R`, `Mount.Shield`, `Mount.Wing.L/R` (wings or armour; empty in this model), `Mount.Thruster.Wing.L/R` and `Mount.Thruster.Spine` (each at its port's centre, halfway between the hull's top and underside, its +Z along the top). They are the names every Dart look provides (`DartLook.MountNames`).
- `CentreOfMass`, an empty at the model's centre of mass, from the volumes of the hull and the parts with the engine counted solid: about 0.16 behind the middle of the nose-to-wingtip length, on the centre line, so the spine thruster ahead of it pushes about 1.25 times as hard as each wing thruster behind it for a lift. The Dart look fires the thrusters about it.
- Parts, each under its mount and built in the mount's space, so another can take its place, and each set into the hull rather than on it:
  - `Engine`: an armoured collar with eight clamps round a heat-stained bell, the hot glow deep inside at the throat (material `DartEngineGlow`, its brightness set by the engine state); with it its plume, `Engine.Plume`, rooted inside the bell (the game keeps it hidden and draws the engine's flame as a volume instead, `Visuals/EngineFlame.cs` with material `DartFlame`), and the side thrusters' puffs out of the collar's sides, `Engine.Puff.L/R`;
  - `Gun.L/R`: a bullet-shaped rear growing into the fattest part, a ribbed ring, the receiver, a copper band, a sharp cone down to a sleeve, a step and a long thin barrel with two rings, then the muzzle. It grows out of a straight feed pipe that runs back under the nose ledge down a dark bore in the bay's back wall, with a gap round it, so from above the gun's rear disappears under the ledge's edge; it lies cradled in a dark trough turned round its own axis, a little wider than the gun, so the ledge holds it from the wing side and the opening comes out as the concept's teardrop, the body's side being the trough's inner wall; its barrel lies in the open over the flat nose ledge, so it has a clear line of fire;
  - `RetroJet.L/R`: braking thrusters that fire forward to slow the Dart while the main engine is cut (the braking engine state), not for turning: each a pod hung under the nose ledge on a short pylon, with a small nozzle sunk in its open front, its throat glowing while it fires. The pod, its flame (`RetroJet.L/R.Flame`) and a side puff out of its outboard side (`RetroJet.L/R.Puff`) belong to the part, so moving or swapping the mount takes the whole jet;
  - `ShieldEmitter`: the round hatch on the spine, with its ring of eight screws;
  - `Thruster.Wing.L/R` and `Thruster.Spine`: the positioning thrusters, each a liner set into its port, the same on top and underneath: a thin titanium lip flush round the cut, a band of 24 light segments sloping down from it (materials `DartThrusterGlowTop` and `DartThrusterGlowUnder`), 36 fine radial vanes on a shallow floor (`DartThrusterVanesTop` and `DartThrusterVanesUnder`) and an open centre half the port's width across, a plain dark bore between the two floors that space shows through. Each side has its own materials so the Dart look lights only the side that fires. The wing ports are 0.043 across at (−0.29, ±0.14), the spine port 0.051 at x = 0.045, each 20% larger than the concept measured, as the author chose. Each has two jets, `.Jet.Up` and `.Jet.Down`, rooted at the floors and as wide as the open centre.
- The plumes, flames and puffs are soft cones one unit long from their roots along their own +X, turned to stream the way they fire, in material `DartPlume`; the Dart look stretches them to what an engine state asks for and sets how bright they burn. They are hidden in the review renders: the engine states are judged in the Showcase.
- Each gun's muzzle point, `Muzzle.Gun.L/R`: an arrow empty at the barrel tip pointing the way it fires (+X).
- Each gun's charge glow area: the copper band at the front of its receiver, material `DartChargeGlow`, copper while uncharged, its emission the charge value in the Dart look's charge glow color. That pink is a placeholder: per-Dart battles will give shots a look of their own and the charge glow follows it.
- The close-up finish is a working drone's, used but well maintained, after the finish concepts (the stage 2 model's first finish was clean, as its concept is; the author asked for this one later):
  - the edges are bevelled in the mesh itself (`finish_low`): every edge where the surface turns by more than 20° becomes a rounded strip 1.2 mm wide where its faces leave room, and stays sharp elsewhere (the rims of dark cut-outs, narrow faces). Its normals (`set_normals`) make each face read flat and let the bevels carry the turn, so an edge catches the light as a fine crisp line, where a bevel baked into a normal map blurred;
  - each surface bakes as its own material: paint (white where painted), gunmetal and graphite, and the tempered bronze-to-purple rim on the engine's bell, then the finish (below) over them;
  - the concept's own surface detail, from the detail map (below), drawn by the hull's shader: the blue wing split into plates as the finish concepts do, a border strip along its trailing side and the grille and another along the leading edge's frame, seams between them, lines where the grey frame bends and across the leading edge's frame, splitting it into plates, and seams across the spine; and screw heads only where the finish concepts put them: round each wing's tip, along its trailing strip and where the seams meet the strips, and a few on the frame;
  - ambient occlusion from the model itself, as soft shading: the bays, under the ledges, round the ports and the parts. The hull's shader lays it on the base color and on the reflections (half as strongly), not only on the ambient light as URP's Lit does, because the Showcase's light is nearly all direct;
  - light edges: every convex edge sharper than 20° that the light can reach (its outward side clear for 1.5 mm) is a band about 1 mm wide that fades out by 2.4 mm, mask B, which the shader brightens (by 0.8 on bare metal, 0.4 on paint), as worn metal catches the light on its edges.
- The model has about 55,500 vertices in Unity (the hull about 26,800, each gun about 2,900, the engine about 5,000, each positioning thruster about 3,400, half of it in its 72 vanes, the plumes, flames, puffs and jets about 3,500 together), most of them in the bevels and the hull's rings, with its maps in one 4096-pixel atlas: the budget the Showcase's closest view needs. The thrusters and their ports added about 14,500 of them, more than the 10,000 their specification allowed for. The battlefield model, at most 256 vertices, is made in stage 3.
- Materials in Blender: the surfaces are `DartPaint`, `DartGunmetal`, `DartGraphite`, `DartHeatRim`, `DartNozzleInside` and `DartShieldNode` while the model is built and baked, then one `DartHull` reading the maps; besides it `DartSensorEye`, `DartEngineGlow`, `DartChargeGlow`, the four thruster glows and `DartPlume`. The export carries those nine names.

## The finish

`dart_finish.py` composes the finish from the bake: where each texel lies on the model, which way it faces, which surface it is, how occluded it is and how far it is from the nearest open convex edge (the light edges' search, `WEAR_REACH` deep). Every effect is sized for the views the player has: chips and streaks at least 2 mm across, 2 to 3 pixels where Dodge Practice shows the Dart about 400 pixels wide.

- **Tone**: the paint uneven as the concept's, in three sizes: each panel a shade of its own (the panels are found from above, bounded by the panel lines, from `panel_lines.py`) right up to its lines, broad patches across the panels, and a fine mottle, and lighter where it faces up. Beside the lines, where the hull's shader draws them, the panels are found on a grid of quarter millimetres that the lines wall off: the millimetre grid left a jagged band of the middle shade a few millimetres wide along every line, which drew each groove as a row of stitches. The hull's shader greys the lighter paint and deepens the darker (`_PaintFade`), so the panels differ in color, not only in lightness: one saturation over every panel reads as a toy's. It fades each owner's color only as far as that color stands: the blue, the purple and the red shine far above the grey of their lightness and stay themselves, while the yellow, the green and the neutral grey lie near it, and faded as much as the blue the yellow Dart turned mint and the neutral one blue. The cool tint of the grey is for the blues alone. Check a change to the paint on every owner's color in the Showcase, not on the blue only. The bare metal worked gunmetal, as the concept paints the frame: uneven in broad patches, brushed in fine streaks along its length, warmed from the gunmetal's blue-grey toward neutral steel and stained a warm brown here and there; its gloss varies with the brushing. Even in tone, it reads as grey plastic. Over it, the hull's shader draws fine bright scratches, as the finish concepts rub the frame: hashed in cells over each part's surface, seen along the axis it faces most, so they need no UVs (`_ScratchCell`, 7 mm, up to two to a cell, `_ScratchDensity`); most short and faint and a few long and bright, most in a block of cells running within a few tens of degrees of one way, as a wipe or a tool leaves them; more in some patches than others, after the grain's mottling (`_ScratchPatches`); and each found within the pixel as the panel lines are, so a 0.15 mm scratch stays a crisp hairline up close and fades far off (`_ScratchFade`) without sparkling. Even in length, strength and direction, they read as straw; baked into the 4096-pixel atlas, they would blur into smudges up close. The paint's base color stays at or below white, so the owner's color is never brightened.
- **The blue body** (the raised cover along the spine): one piece from tail to nose, so no stretch of it takes a shade of its own. Its top is the lightest paint on the Dart, faded by the light it stands in, and its sides are deeper, each a little lighter toward its upper edge and uneven in long brushed streaks (`COVER_TOP`, `COVER_SIDE`); the strip under the low seam is a plate of its own. Its edges are worn pale (the light edges, the mask's B): a line a millimetre or so wide each side of the edge, stronger on some stretches than others and fainter along the foot, with chips a millimetre or three across broken out of it, crowded on some stretches and rare two or three millimetres in, where the wings' plates keep only a trace (`COVER_EDGE`, `PLATE_EDGE`). Even along its length, the line outlined the body; grown together, the chips read as a pale band; and full chips along the foot, against the dark gap under it, read as white specks. The hull's shader lays the wear in the owner's own color rubbed pale and chalky, a little cooler than white on a blue, which white turns lavender (`_WornPaintPale`, `_WornPaintLight`), not in bare metal, which has nothing round it to reflect in space and reads dark. Dirt gathers along the seam and washes down from it, faint runs come down from the upper edge, and the spine thruster's soot spills over onto the sides beside it. Before this, the sides were one even dark blue with nothing on them, the plainest and largest surface of the model.
- **Scratches in the paint**: a few long, faint hairlines the hull's shader draws as it does the metal's, in far larger cells (`_PaintScratchCell`) and in the worn paint's color. They fade with their whole share of a pixel (`_PaintScratchFade`), so the chase camera doesn't see them: drawn as strongly as the metal's, they read there as pale smears.
- **Heat**: the metal round the engine tempered from straw to blue the nearer the bell, and the collar and the bell's outside in bands of their own over the steel: straw-bronze at the collar's front, then blue, bronze, purple and copper over the collar, bronze, purple and blue down the bell toward the rim, the lip darker bronze. Turned in fine rings round the axis, kept nearly clean, and less metallic than the bare steel, as a film of oxide is: in space, with little round to reflect, the light then shows their colors.
- **Wear** (R): paint chipped down to bare metal along the exposed edges in broken runs, more on the leading edges, about 5% of the model, and a few scuffs and fine scratches on the open panels, rubbed into the paint, lighter and duller, not down to the metal: bare specks on blue paint read as white dots from behind. A line of wear along every painted edge reads as an outline drawn round each part, the look of a cheap model, so most of an edge keeps its paint. The bare metal's own edges are polished by handling, in a thin line broken here and there (on metal a line reads as polish), and faint scratches cross its faces every way, rubbed rather than bright: polished brighter, the frame's edges sparkle white as the Dart turns.
- **Grime** (G): in the recesses, a little round each screw head, and at the foot of every step, faint streaks back over the top from the nose, faint smudges over the open surfaces, soot behind the bell and round the muzzles, and the paint scorched in rays round each positioning thruster's port. On the bare metal, the dirt lies in patches and spots rather than evenly in every recess: evenly dirty, the frame reads as one flat grey.
- **Markings** (B, A and the base color): `markings.png`, projected from above onto the upward-facing paint and metal. The hull number 07 large on both wings, NO STEP and warning triangles, SERVICE with an arrow to the hatch on the spine, and hazard chevrons beside the engine and the guns. They read from behind, as Dodge Practice shows the Dart. The unit's emblem and SQD-07 stand on the spine, drawn out along it since the chase camera sees it at a low angle, and larger on both sides of the body (`markings-sides.png`, projected from the side, upright on each), in a deep shade of the paint (the base color darkened, `EMBLEM_DARK`), greyed as the paint round them, as the finish concepts paint them: left as fresh as their darkness makes them, they turned violet. The light stencils are white on dark paints and dark on light ones (the shader picks by the paint's lightness), matte and not metallic; the chevrons' yellow is the shader's, their black is in the base color. Their stripes are 9.5 mm apart: closer, the maps' smaller levels blend them to orange in Dodge Practice.

## The surface detail

The panel seams, frame lines and screws are listed in two part maps, drawn by the author in `Art/ConceptToModel/part_map_editor.py` and drawn out with `part_map.py`:

- `detail-map.json` records what the concept shows, numbered, on the concept itself. It is the reference: the concept is neither symmetric nor quite the model's shape, so its lines don't land on the model.
- `detail-map-model.json` lists what the model draws, on the model's own top view (`renders/detail/model-top.png`, 1600 pixels per unit, the nose's centre line at row 544), mirrored to both sides. Redraw it there after a change of shape, then build. The wing's plates and strips (1), the spine's seams (2), the frame's plates (19) and the screws (6 and 7) follow the finish concepts rather than the stage concept: the stage concept's own seams, kept before, ran as long parallel stripes beside the leading edge and outlined the port with a ring. The screws are as few as the finish concepts', about a dozen to a wing: rows of them down every strip and either side of every joint read as far too many. A seam that reaches the grey frame runs on across it to its edge, through the border strip, as a joint runs through every plate in the finish concepts: stopped at the blue, the paint read as a sticker laid on the frame. No line runs along the blue's own edge, which is already a step in the model: drawn on it too, the edge read as a heavy outline.

The blue body's sides have no map: the one long seam low on each, just above the crease where the side turns out to the wing, stepping up past the gun bay and running on to the nose, and the three screws beside it are listed in `panel_lines.py` (`SIDE_LINES`, `SIDE_SCREWS`), after the finish concept.

Nothing of the map is baked: the lines and the screw heads are drawn by the hull's shader (`DartHull.shader`), on the hull's upward faces from above and on the body's steep sides from the side, from `DartPanelLines.png`, which `panel_lines.py` writes from the map: how far each point of the top lies from the nearest line and from the nearest screw head's centre. A change to the map needs only `python Art/Darts/panel_lines.py`, and `dart_finish.py` again for the panels' tones and the dirt round the screws. Each line is a thin gap (`_PanelGap`, 1.2 mm), a dark blue-grey rather than black (`_PanelGapShade`, a quarter of the paint's brightness), with each plate's edge bevelled gently down to it (`_PanelBevel`, 1 mm, `_PanelBevelSlope` 0.5), so the edge on one side catches a little light and the one across turns from it, as the finish concepts draw them: at its darkest a line is about two thirds as bright as the paint beside it, a little darker than theirs, which are about four fifths: that light, ours looked too faint up close. Black, every plate read as outlined; with a steeper bevel, its lit and shaded halves, each about a pixel wide, aliased into a stair-stepped line with a dotted light one beside it, and up close the groove spread into a broad soft band. The shader finds each line's edge within the pixel, so the lines stay crisp at any zoom, and narrower than a pixel and a quarter they are drawn that wide and fainter, by the square root of their share (`_PanelLinePixels`, `_PanelLineFade`), so they don't flicker but stay fine dark lines, as the finish concepts draw them at the Showcase's usual sizes and in Dodge Practice; faded as much as they are narrower, as Golus fades grid lines, the plates all but vanished there, and drawn two pixels wide and hardly faded, every plate read as outlined in ink. Each screw head (`_ScrewSize`, 4.4 mm across) is a steel dome round a dark socket, sitting in a thin dark ring, both darker than the lines (`_ScrewShade`), drawn the same way; smaller than a pixel, it fades as a faint dot, so the rows don't sparkle far off. Baked into the 4096-pixel atlas, where a texel is about 0.8 mm on the paint, a line could be no finer than two texels: narrower, it stepped from texel to texel as a row of beads, and at the Showcase's closest zoom it read as a blurred stripe several pixels wide; a screw head blurred into a soft dot.

Every line and point of the map is drawn: what the model builds as geometry instead (the tail grilles, the thruster ports, the hatch and the blue panels' outline) is only marked there with a ring and a note, nothing drawn. Review the detail in the Showcase at the closest view, not in Blender's renders, which are lit and painted differently from the game.

## The renders

In `renders/a/`, with the maps on the hull:

| Picture | What it shows |
| --- | --- |
| `concept-top.png`, `concept-top-overlay.png` | The concept from above over the model at the same scale, and the two blended. |
| `concept-three-quarter.png` | The concept's three-quarter view over the model seen by the same camera, solved from five landmarks (nose tip, nozzle, both wingtips, hatch). The concept is painted with some perspective, so its engine looks larger. |
| `concept-turnaround-side.png`, `concept-turnaround-front.png` | The generated turnaround over the model, for heights. |
| `closeup-three-quarter-rear.png`, `closeup-three-quarter-front.png`, `closeup-side.png` | Blue, close up, studio lighting over a dark background, guns uncharged. |
| `detail-nose.png`, `detail-spine.png`, `detail-tail.png` | Closer still: the nose with a gun in its bay and a retro jet under the ledge, the spine with the hatch and the spine thruster's port, the tail with the engine and the armour. |
| `parts-top.png` | From straight above with the guns fully charged; each mount point, the muzzle point, the charge glow, the sensor eye, the shield emitter, the thrusters and the centre of mass labeled on the left side (the right mirrors it). The retro jets sit under the nose ledges, out of sight from above. |
| `banked-closeup.png` | From above in the battlefield's light: level, rolled 30° and rolled 60° into a right turn. |
| `gameplay-colors.png` | At gameplay size over the battlefield background, lit by its warm sun from the top left. Columns: blue, red, green, yellow, purple, orange, gray (neutral). Rows: 16, 20 and 24 pixels long, then 20 pixels rolled 30° and 50°. Each cell is 48 pixels square. `-x4` is the same enlarged four times, pixel for pixel. |
| `comparison.png` | Today's Darts around a planet in the game, beside the 20-pixel rows (level, then rolled 30°), both at 108 pixels per world unit. `-x3` is enlarged three times. |

## The game capture

`renders/sandbox-10-units-high.png` was taken in the Sandbox at 1920×1080 in play mode: the Sandbox opens on its whole map, so its camera was zoomed (`CameraRig.Lens.ZoomAt`) to the starting view's height of 10 world units, then captured with `ScreenCapture.CaptureScreenshot`. The scene was not changed or saved. Retake it the same way if the planets, the dots or the camera's starting height change; `SANDBOX_CROP` in the script picks the planet from it.

## Battlefield prototype

Run Blender 5.3 with `-b --factory-startup --python-exit-code 1 -P Art/Darts/build_dart.py -- --battlefield`. This path exports only Battlefield.fbx. The one-unit top relief shares design A's outline, panels and hardpoints. It needs depth testing and a fixed overhead view. In Unity mesh space the nose faces −X and the top faces +Z. Rotate 180 degrees around Y for a right-facing Dart. Read Muzzle.Gun.L and Muzzle.Gun.R relative to the mesh before batching.

UV0.x selects owner paint (1) or metal (0). UV0.y up to 1 gives the tone. Values 2, 3 and 4 identify charge, engine and eye respectively. Preserve values above 1. BattlefieldReview.shader supplies temporary colors only.

For the [review captures](renders/battlefield/), play Sandbox and run `unity command script eval -- --file Art/Darts/ReviewBattlefield.cs` once, then exit play. The script writes opening.png, closest.png and pair.png to Temp. It centers on Lune at heights 10 and 3.5, places 27 stationary ships plus three singles, then uses the Showcase renderer for the pair. The existing Sandbox dots remain visible elsewhere. The opening crop is 440 × 400 from (710, 340).

### Package 02 visual acceptance

Package 01 approved the interceptor silhouette, proportions and length of 0.24 world units. Keep all three fixed.

Package 02 must improve sharpness at opening zoom. Compare a new Unity capture with the [opening baseline](renders/battlefield/opening.png) and its [native crop](renders/battlefield/crop.png) at 100% scale. Use the same stationary layout, 1920 × 1080 resolution and 10-unit view height (about 26 pixels per Dart). Show clearer wing and nose edges and better separation between owner paint and metal for blue, red and neutral Darts, both alone and in the fleet. Check the [closest view](renders/battlefield/closest.png) for regressions at 3.5 units.

### Package 02 lighting review

[Opening comparison](renders/battlefield/lighting/opening.png) · [Closest and opening on two backgrounds](renders/battlefield/lighting/closest.png) · [Turn and drift](renders/battlefield/lighting/turn.webp) · [Mission](renders/battlefield/lighting/mission.png) · [1× and 8×](renders/battlefield/lighting/samples.png)

Play Sandbox and run `unity command script eval -- --file Art/Darts/ReviewBattlefieldLight.cs`, then exit play. The script writes the matched pairs and frame sequences to `Temp/DartLight/`. It draws both finishes in the same update so the moving backdrop and spinning worlds match. The [full frames](renders/battlefield/lighting/) use the Package 01 layout and crop above. The loop shows 72 steps of five degrees with a small sideways drift, played at 20 frames per second. It samples both zooms at native resolution. These are staged poses for lighting review.

[BattlefieldDart.shader](../../Assets/Squadra/Visuals/Shaders/BattlefieldDart.shader) reads linear owner color, part codes and turned normals from DartBatch. The [material](../../Assets/Squadra/Visuals/Materials/Darts/Work/BattlefieldDart.mat) stays outside the catalog scan. A temporary readable copy of the relief supplies shaped normals for the wing, spine and nozzle and a brighter metal tone on the sensor mount. This preparation in [ReviewBattlefieldLight.cs](ReviewBattlefieldLight.cs) is needed for the look. The FBX itself remains read-only. Each stationary frame uses 30 × 194 vertices in one mesh with three color groups. The eye emits light and the engine is cold.

On Direct3D 11 in the Unity 7 beta editor, both 1920 × 1080 Game views used Renderer2D with 8× geometry coverage. To check the live pass, draw a temporary opaque quad with a diagnostic fragment shader reporting `countbits(mask)` for `uint mask : SV_Coverage` and inspect a pixel inside one triangle in the Game view. The resolved backbuffer reported one sample. The separate 1× control in the review script changes only the temporary capture target.

The slow sweep moves three Darts at 27 degrees across one pixel in 16 steps. In the reviewed run, the largest adjacent-frame grayscale pixel changes on a 0–255 scale were 64, 45 and 64 for the prototype and 62, 50 and 62 for the new material (blue, red, neutral). This checks a single heading and subpixel path. Tiny glints can still shift, particularly on red.

### Package 03 formation review

[Current and proposed spacing](renders/battlefield/formations/spacing.png) · [Sandbox](renders/battlefield/formations/sandbox.png) · [First Contact](renders/battlefield/formations/mission.png) · [Crowded Lune](renders/battlefield/formations/moon.png)

Keep the approved 0.24 length for review. Each column uses the same poses. At 1920 × 1080 the lengths 0.21, 0.24 and 0.28 span about 23, 26 and 30 pixels in the standard 10-unit view. Both scenes actually open on their whole map at this aspect ratio. See the [Sandbox opening](renders/battlefield/formations/sandbox-24-map.png) at 16.52 units high and [First Contact opening](renders/battlefield/formations/mission-24-map.png) at 13.725. The closest view is 3.5 units high. The boards use native pixels from the scene camera, including world-space text. Screen overlays such as the Sandbox panel are outside the camera capture.

The [review script](ReviewFormations.cs) stages static poses in Play Mode. The control reads centres and headings from the paused dot batch. The proposed layout uses the same game counts and the approved relief, finish and lighting preparation. It changes no scene, style, import or simulation. Layout values in world units for later integration are as follows.

- Leave 0.285 between three lanes and budget 0.32 of arc per ship. Expand the lanes together if the circumference cannot hold the count. Keep the world count below the entire rotating area.
- Stagger the swarm by 0.412 along the course and 0.244 across it, with seeded variation. Leave 0.50 around other formations when choosing slots and keep the count 0.40 above the highest centre. The 40 travelling Darts draw as 34 ships under the existing count rule.
- Fit battle rows from the surface out, giving longer arcs more ships. Use 0.26 along each row, 0.34 between rows and 0.62 between opposing fronts. Lower the count when a row crosses its width. Keep world-space text closer to the camera than the opaque relief so a Dart cannot cover the HUD.
- Lune is an isolated sample at radius 0.5. Both sides of the downward battle show 64 ships for 300 Darts each. At 0.24 the tightest hull gap is 0.0665 and the closest fleet label is 0.127 away, about 7 and 14 pixels in the 10-unit view. At 0.28 the hull gap falls to 0.0345, under four pixels. These measurements cover the staged poses only. Movement, changes of formation and competing fleets on arbitrary maps still need separate checks.

To repeat, play the authored Sandbox with a 1920 × 1080 Game view. Run `./Art/Darts/ReviewFormations.ps1` in PowerShell to reset and pause, then repeat after a frame to capture. Exit play and open the standalone Mission scene. Enter play and pause immediately with `unity command script eval 'return UnityEngine.Object.FindAnyObjectByType<Squadra.GameController>().SetPaused(true);'`. Run the same PowerShell script once at 30 vs 30, then exit play. The script reuses the setup from [ReviewBattlefieldLight.cs](ReviewBattlefieldLight.cs). All frames and measurements go to `Temp/DartFormations/`.

Run `./Art/Darts/FormationBoards.ps1` on Windows for the four boards. For the geometry check, install Shapely if needed with `python -m pip install --target Temp/DartFormations/deps shapely` and run `python Art/Darts/check_formations.py`. It compares convex outlines of the projected mesh with one another and with fleet text bounds. It also checks the number of ships and labels. Screen overlays and HUD text are outside this measurement.

#### Package 03 follow-up · Flight above another Dart

[Orbit loop](renders/battlefield/formations/overpass.webp) · [One and two planes](renders/battlefield/formations/layers.png) · [Closest zoom](renders/battlefield/formations/depth.png)

This alternative lets large fleets spread in depth. The Sandbox experiment switches above 32 visible Darts as a comparison point. Both layers use opaque 0.24-unit Darts. A second batch 0.15 units farther from the camera uses a temporary copy of the material with dimmer paint, glints and eye. The upper hull occludes the lower one where they cross. The orthographic view gives no perspective cue, so the two layers also have offset paths. Two orbital bands each have unequal numbers at the two heights. That lets some Darts overtake while others are apart.

The loop shows 64 ships on Lune in a native 820-pixel crop at closest zoom. In two seconds the upper ships move two places, the lower one place. These speeds illustrate depth only. The swarm and battle views are stills. With 300 vs 300 the battle takes three rows per side across two heights. The smallest same-height gap there was 0.027 units, about three pixels at the standard view. Moving fronts could need more room. A switch of layout on a single production or casualty would cause a jump, so the cutoff is for the review only.

The Sandbox pass above also produces these samples. Run the board and geometry scripts again and run `python Art/Darts/pack_overpass.py` with Pillow for the loop. The check allows projected overlaps across heights and measures the uncovered fraction of each lower hull’s convex outline. The minimum was 74% across 60 orbit frames, 83% for the passing fleet and 84% for the battle. The loop packer checks every decoded frame against its Unity source.

#### Package 03 follow-up · Equal lighting at both heights

**Approved for Package 03 — middle column, equal brightness and the previous positions.**

[Selected orbit loop](renders/battlefield/formations/selected.webp) · [Original and selected at gameplay size](renders/battlefield/formations/selected.png) · [Three alternatives at closest zoom](renders/battlefield/formations/light.png)

Keep the compact two-level formations, offsets and passing speeds from the first layered sample. The darker Darts looked like shadows, so both heights now share the approved material at 0.24 units. Depth comes from occlusion and relative motion. The round orbit shown here has since been tilted into each world's equator, as described in [Package 10](#package-10--equatorial-orbits). The right column’s [independent paths](renders/battlefield/formations/equal-light.webp) were an alternative.

The Sandbox script records the middle column (`light`). The geometry check compares its positions and headings with the original layered sample. The minimum exposed fraction of a lower Dart’s projected convex outline was 74% across 60 orbit frames, 83% in the travelling still and 84% in battle. Counts and fleet label clearance held. The same board and packing commands above produce `selected.png` and `selected.webp` in `Temp/DartFormations/`.

### Package 04 · Flight in Showcase

[Round trip in Unity](renders/flight/flight.webp) · [Outbound comparison](renders/flight/flight.png)

Play Showcase and enable **Fly the loop**. The first burn accelerates the Dart to the right. It coasts dark, pitches through half a turn and brakes with the main engine pointing right. The main engine cancels the last drift. The three positioning nozzles start a continuous 180-degree pitch, switch off through the middle and fire in reverse to stop the turn nose-first. After arriving it rolls and slides both ways, lifts and descends. Switch to Three-quarter to see the height changes.

Only the two wing nozzles and the spine nozzle handle fast manoeuvres. Each fires straight through the hull. To pitch, the spine fires opposite the wings. A pure roll uses the two wings in opposition. Lift and descent use all three together. Showcase uses `DodgeTuning.PoseOf` for the same roll angles and travel distances as Dodge Practice. It eases into each pose over 0.75 seconds and back over another 0.75 seconds, with 0.3 seconds to see each pose and the level Dart. Dodge Practice keeps its quick response to a press. Both scenes use the same three-port layout. Dodge Practice reports changes in motion through `ThrusterMotion` and spreads them into short bursts. Showcase samples each pose and its acceleration together through `DartManoeuvre`. The jets reverse at peak speed and cut off during the hold. During a roll the wings fire in opposition, with the part of the slide along the hull’s top shared across the three ports. The Showcase skips the drill's camera shake, impacts and idle sway.

The source FBX stays as exported. Dodge Practice still controls its own engine looks, positioning jets and traffic bank. The Showcase loop uses model lengths and the travel speed tuned in the scene. The flight settings are on the Dart look. No battlefield formation, timing or orbit changes are part of this review.

To capture the default loop, start Showcase in Play Mode at 16:9 with the blue Dart. Run `unity command script eval -- --file Art/Darts/ReviewFlight.cs --timeout 200`, then `python Art/Darts/pack_flight.py` with Pillow on Windows. The script samples the actual Showcase loop and steps the exhaust at about 24 frames per second. It captures the outbound leg from above and the return from the three-quarter preset. It renders the camera stack at 1280 × 720, cropping the 972 × 720 model area without scaling. The packer compares every decoded frame with the Unity crops in `Temp/DartFlight`. Board frame numbers assume the default timing.

### Package 05 · Battlefield propulsion

[Individual Darts and the compact fleet](renders/battlefield/drive/drive.png) · [Eight seconds of Unity playback](renders/battlefield/drive/drive.webp)

The Sandbox camera follows each sample in place. The blue Dart in the loop flies an 18-unit trip in seven seconds, then holds. It burns, cools for 2.5 seconds and coasts dark. Only the main plume, nozzle heat and positioning jets mark propulsion. No travel dots appear during launch, coast, turns or braking. The last pitch takes 1.25 seconds. Heat can remain after the engine cuts off.

The other two rows in the loop isolate the positioning jets. Red rolls through 90 degrees. Neutral shows a descent with the hull held at 57 degrees so the jets are visible from the side. The last two rows of the still use the same moves in blue and red. These are separate manoeuvre samples with their own timing. Only the two wings and the spine fire. The exhaust points opposite the push, reverses for braking and cuts off for the hold. A jet pointing away can be hidden behind its hull.

For integration, pass the same pose, linear owner color and length to `DartBatch` and `DartDriveBatch`. Give the latter [DartDrive.mat](../../Assets/Squadra/Visuals/Materials/Darts/Work/DartDrive.mat) on a renderer sharing the hull's origin. Each plane uses one drive mesh across all paints. The jets use the close-up prefab's port locations and mass through `ThrusterLayout`. The [shader](../../Assets/Squadra/Visuals/Shaders/DartDrive.shader) limits a jet's contribution to 2.2 per channel before additive blending. The camera's bloom stays enabled. Both planes have the same hull lighting.

The original overhead relief is flat enough to vanish edge-on. The review adds two thin sections to its temporary readable copy, taking the hull from 194 to 216 vertices. The batch mirrors the finished surface for the underside. These sections are a visual approximation for turns. Carry the mesh preparation forward with the Package 02 normals when integrating. The FBX, import settings, AA, scene wiring and match rules are unchanged.

To repeat, play Sandbox at 1920 × 1080. Run `./Art/Darts/ReviewDrive.ps1 -Loop` in PowerShell, then repeat after a frame if it paused the starting layout. Exit play and run `python Art/Darts/pack_drive.py` with Pillow on Windows. It verifies all 192 decoded frames against the camera crops in `Temp/DartDrive`. Omit `-Loop` for the stills and checks alone.

The 40-Dart travelling fleet uses the Package 03 positions with 20 visible Darts above and 14 below. The check sampled and uploaded the hull and drive meshes on both planes 320 times after warm-up with zero managed bytes on the calling thread. Launch and braking each used 68 drive quads. Cold coast and rest both had zero drive quads. The check also inspects jet directions and reversal. It excludes planning, buffer growth, camera rendering and capture. Fleet positions are fixed for comparison. Live match movement belongs to Package 06.

### Package 06 · Mission and Sandbox

`FleetStyle` selects the shared Dart look. `BattlefieldRelief` prepares `Models/Dart/Battlefield.asset` from the read-only FBX using the same lighting normals and two sections as the review. To rebuild after changing the export, remove only the prepared mesh and run **Squadra > Rebuild Mission Scene**. The assigned materials are the reviewed `BattlefieldDart.mat` and `DartDrive.mat` in `Materials/Darts/Work`. Each height uses one opaque hull batch and one transparent drive batch across all owners, and another pair for the parked Darts beyond their world. Shots and sparks stay on the fleet layer.

Open Sandbox at 1920 × 1080. Run `unity command script eval -- --file Art/Darts/ReviewIntegration.cs` in Edit Mode for the preview and again in Play Mode. If it pauses the opening layout, run it again after a frame. Exit Play Mode, open Mission and run it just after starting play. The script renders the actual scene camera at map scale, 10 and 3.5 units high into `Temp/DartIntegration`. It checks the number of hull and drive meshes and their submeshes, and reports calling-thread managed bytes for 320 warmed paused fleet ticks. Planning, growth, camera rendering and capture are outside that measurement. The earlier formation comparison now takes the live scene as its control.

### Package 08 · Battlefield stress tests

At commit `0b97383`, two simultaneous battles held 500 visible Darts near 60 frames per second in the editor. At 1,000 they exceeded the 16.67 ms frame budget. At 2,000 the main thread spent most of the frame in `FleetLayer.Tick`. Rebuilding hulls was expensive even in orbit. Combat added two searches over pairs of Darts and, when the visible count changed, the cost of assigning new slots.

#### Repeat the run

Play the four-world Sandbox at 1920 × 1080. Run these commands in order in the same Play session, then exit play even if a check fails. The scripts take over the play copy, hide UI Toolkit, reposition the worlds, and replace the Sandbox update with a fixed 1/60 s step per rendered frame. The stress match has no sound layer or production. The display overrides affect just this run. Normal missions still draw at most 64 per side or travelling fleet.

```powershell
unity command script eval -- --file Art/Darts/ReviewStress.cs --timeout 200
unity command script eval -- --file Art/Darts/ReviewCombatCosts.cs --timeout 120
unity command script eval -- --file Art/Darts/CompareHulls.cs --timeout 120
```

[ReviewStress.cs](ReviewStress.cs) writes `system.txt`, `frames.csv` and game captures under `Recordings/DartStress/`. Each case warms for 48 frames and records 120. Four worlds share the orbit load. Two equal fleets fly opposite courses on separate routes. Two equal battles have four sides, each capped at a quarter of the target and starting with three times that many real Darts. Casualties, shots and sparks continue while the visible total stays fixed. The loss and repeat cases start one-to-one and fall to 60% of their starting size over two seconds. Only those cases hold the simulation clock during warm-up.

#### Editor results

Unity 7000.0.0b2 on an i5-14600KF and RTX 4080 SUPER, Direct3D 11, 8× AA, vSync 1, 60 fps target. Times in milliseconds. Main thread, GPU and frame columns use Unity frame timings. Tick measures just `FleetLayer.Tick` with a stopwatch. Columns overlap. Unity returns delayed frame timings, so compare distributions within each case. The GPU median excludes 98 zero readings across the 2,400 samples. The frame columns give the median and 95th percentile. These are editor measurements, sensitive to machine load. An earlier run of the 2,000-Dart battles took 53.75 ms per frame at the median.

| Case | Visible | Main median | GPU median | Tick median | Frame median | Frame p95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Orbit | 100 | 2.42 | 3.21 | 0.87 | 16.70 | 17.05 |
| Orbit | 500 | 5.94 | 4.46 | 4.19 | 16.66 | 16.98 |
| Orbit | 1,000 | 10.54 | 4.78 | 8.62 | 16.70 | 17.40 |
| Orbit | 2,000 | 19.87 | 6.11 | 17.90 | 21.40 | 22.10 |
| Flight | 100 | 2.73 | 4.89 | 1.18 | 16.67 | 17.08 |
| Flight | 500 | 7.76 | 4.88 | 5.96 | 16.68 | 17.21 |
| Flight | 1,000 | 13.89 | 4.98 | 11.89 | 16.77 | 17.66 |
| Flight | 2,000 | 26.10 | 7.16 | 24.09 | 27.66 | 32.27 |
| Two battles | 100 | 2.86 | 1.39 | 1.19 | 16.68 | 17.10 |
| Two battles | 500 | 8.51 | 4.01 | 6.48 | 16.68 | 17.05 |
| Two battles | 1,000 | 17.14 | 5.17 | 15.02 | 18.71 | 19.24 |
| Two battles | 2,000 | 41.05 | 10.97 | 38.71 | 42.65 | 43.55 |
| Losses | 100 → 60 | 2.60 | 1.30 | 1.01 | 16.66 | 17.25 |
| Losses | 500 → 300 | 8.17 | 3.59 | 6.18 | 16.66 | 22.54 |
| Losses | 1,000 → 600 | 24.04 | 5.99 | 21.75 | 26.61 | 33.66 |
| Losses | 2,000 → 1,200 | 52.19 | 11.75 | 49.73 | 54.05 | 73.87 |

Every sampled hull count matched, including the first 2,000-Dart loss step which immediately removed four Darts. Both meshes had the expected index counts and the framing checks found no clipped hull vertices. Ships can still occlude one another. The prepared relief uses 216 vertices and 474 indices. A single height accepted 2,427 complete hulls, 524,232 vertices and 1,150,398 indices with maximum index 524,231. With a 524,288 vertex cap, body 2,428 on that height would be refused along with its drive.

Calling-thread managed allocations inside `Match.Advance` (including casualty callbacks) and `FleetLayer.Tick` were zero throughout orbit and fixed-count combat. At 500, 1,000 and 2,000 in flight, drive buffers grew by allocating 1,024,480, 1,228,992 and 2,457,792 bytes respectively across the measured windows. The biggest individual tick allocated 1,638,496 bytes at 8,000 drive quads. At 500 and 1,000 with visible losses, sparks and dot buffers grew by 108,664 and 217,208 bytes across both calls. Replaying flight and losses at retained capacity gave zero bytes, with matching drive quad counts and matching loss, shot and spark counts. Setup, planning, world refresh, rendering outside the tick, captures and the test harness are outside the allocation probes. To repeat the warm flight check after the hull comparison, run a scratch copy of `ReviewStress.cs` in the same session with the `!sandbox.enabled` guard omitted, only `"flight"` in the mode list and output under `Recordings/DartStress/Warm/`.

#### Where the time goes

[ReviewCombatCosts.cs](ReviewCombatCosts.cs) writes `costs.csv`. Right after two battles have begun it times a second pass of separation on all four sides. (The figures below also time aiming, which battles no longer need.) It also times how long one side takes to share out its places in the front, and checks that it does so the same way twice. [CompareHulls.cs](CompareHulls.cs) writes `hulls.csv` and paired captures. It reuses fixed combat poses with both heights, paint, rolls and drives. It compares rebuilding the two hull meshes against submitting transforms and per-instance paint in groups of up to 250, with an in-memory variant of the hull shader. Medians in milliseconds over 20 combat probes and 90 frames per hull path.

| Visible | Aim, all | Separate, all | Assign, one side | Batch CPU | Instanced CPU | Whole GPU, batch / instanced |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 100 | 0.045 | 0.014 | 0.059 | 0.788 | 0.032 | 0.94 / 1.81 |
| 500 | 0.749 | 0.313 | 1.397 | 4.058 | 0.095 | 3.37 / 4.07 |
| 1,000 | 2.810 | 1.204 | 3.416 | 8.544 | 0.171 | 4.91 / 4.84 |
| 2,000 | 11.130 | 4.845 | 7.658 | 17.153 | 0.323 | 1.74 / 2.45 |

Both hull paths allocated zero bytes after warm-up. At 2,000 the paired 1080p captures differed at five pixels by at most one RGB level. GPU time varied between runs. The reliable advantage was CPU submission. This experiment covers fixed combat poses only. A production change would also need to preserve the mirrored underside through pitch, live effects, preview rendering and hardware fallback.

Instancing alone would still leave substantial combat work. Doubling a side quadruples the pairs examined for aim and separation. Rank assignment checks at most 95 later slots per Dart for up to four passes, but one loss can trigger both sides. Prioritize narrowing candidate searches while retaining closest-forward selection, tie order and the order of separation pushes. Measure re-ranking on casualty frames separately. Keep the approved model, display counts and simulation intact.

### Package 08B · Live fleet optimization

Repeat the three Package 08 commands above in one Sandbox Play session. They now exercise the production paths and write under `Recordings/DartStress/Optimized/`. The original scripts and results description are at `55052c3`. The two paths use the same battlefield relief and material settings. A copy with instancing disabled forces the mesh fallback for comparison.

- `DartBatch` owns the vertex budget and selects the path. On supported hardware in play, `DartInstances` keeps the latest transforms and paint per height and submits up to 250 hulls per call when a camera renders. Paused frames retain their poses. The negative local Z scale keeps the finished surface visible during a tail-first burn. The Sandbox edit preview and hardware without instancing use the combined mesh.
- `FleetLayer` retains movement and the order in which the two sides see each other. `DartContacts` bounds consecutive groups of 16 ships, skipping groups that cannot improve aim or touch the current ship. It widens a bound immediately when an earlier neighbour moves. `DartRanks` updates only the two costs affected by a swap. All three Burst jobs run synchronously with strict floating point and the original visit order.
- Hull and drive buffers reserve space when a match binds, the display changes or a fleet starts moving. Both heights allow for the two sides at each world plus current swarms, up to the per-height vertex budget. At 2,427 slots on each plane the drive lists alone reserve about 4.9 MB for all five possible quads per ship. This trades retained memory for smooth braking. Shots, sparks and the pool of returned ships start with space for bursts.

Same editor, hardware, AA, display overrides and sampling interval as Package 08. Times in milliseconds. Each cell gives the median and 95th percentile for 120 samples. The GPU columns omit 84 unavailable readings across the 2,400 samples.

| Case | Visible | Main thread | GPU | Fleet tick | Frame |
| --- | ---: | ---: | ---: | ---: | ---: |
| Orbit | 100 | 1.99 / 2.15 | 2.45 / 3.38 | 0.13 / 0.14 | 16.69 / 16.90 |
| Orbit | 500 | 2.27 / 2.65 | 2.79 / 3.98 | 0.33 / 0.46 | 16.69 / 17.31 |
| Orbit | 1,000 | 2.54 / 2.86 | 4.24 / 4.85 | 0.56 / 0.73 | 16.67 / 17.47 |
| Orbit | 2,000 | 2.97 / 3.40 | 4.00 / 5.31 | 1.01 / 1.20 | 16.65 / 17.53 |
| Flight | 100 | 2.32 / 2.75 | 4.16 / 5.59 | 0.45 / 0.64 | 16.65 / 17.26 |
| Flight | 500 | 3.80 / 4.79 | 4.09 / 6.25 | 1.96 / 2.83 | 16.69 / 17.55 |
| Flight | 1,000 | 5.72 / 7.50 | 4.90 / 5.75 | 3.76 / 5.48 | 16.66 / 17.86 |
| Flight | 2,000 | 9.01 / 12.71 | 5.04 / 6.26 | 7.11 / 10.82 | 16.72 / 17.99 |
| Two battles | 100 | 2.27 / 2.56 | 4.59 / 5.52 | 0.40 / 0.46 | 16.68 / 17.14 |
| Two battles | 500 | 3.72 / 4.52 | 4.11 / 6.62 | 1.66 / 1.84 | 16.64 / 17.48 |
| Two battles | 1,000 | 5.36 / 5.92 | 3.62 / 5.07 | 3.27 / 3.53 | 16.65 / 17.65 |
| Two battles | 2,000 | 9.01 / 9.53 | 6.76 / 10.05 | 6.86 / 7.24 | 16.67 / 17.31 |
| Losses | 100 → 60 | 1.86 / 2.29 | 4.24 / 9.02 | 0.32 / 0.42 | 16.66 / 17.20 |
| Losses | 500 → 300 | 3.13 / 4.20 | 8.02 / 8.42 | 1.55 / 2.41 | 16.70 / 17.86 |
| Losses | 1,000 → 600 | 5.78 / 7.39 | 7.44 / 7.98 | 4.01 / 5.60 | 16.62 / 18.91 |
| Losses | 2,000 → 1,200 | 10.29 / 13.61 | 7.46 / 8.59 | 8.16 / 11.76 | 16.63 / 17.74 |

Two outliers reached 230.37 ms in the 1,000-Dart battle and 176.92 ms in the 2,000-Dart loss run. No measured fleet tick in those cases exceeded 12.22 ms. The cause remains unconfirmed. A second run omitted the screenshot call and repeated the battle and loss cases three times each at 1,000 and 2,000. Across 360 samples per case, both fixed-count battles averaged 16.67 ms between updates with a maximum of 17.06 ms. With losses, three update intervals exceeded 20 ms and the longest was 22.20 ms. These are short editor runs with a 60 fps target. Standalone performance remains unmeasured.

At 2,000 the median search times for aim and separation fell to 0.84 and 0.32 ms, with 0.62 ms for assigning one side. The probes now time the jobs alone, excluding packing and heading smoothing. The full fleet tick includes both. Preparing two heights of fixed combat poses took 0.40 ms versus 17.38 ms for rebuilding the meshes. Camera submission for instances occurs later and is included in whole-frame measurements.

All 2,400 samples matched Package 08 by height, drive quad count, shots and sparks. The stress runs measured zero managed bytes inside `Match.Advance` and `FleetLayer.Tick`, including all 1,440 frames of the repeat without captures. One separate Sandbox replay measured 6,208 bytes during combat and its instrumented repeat measured zero. Mission and Sandbox ended at the prior 312 and 327 ticks with 38 and 36 survivors. The previous occasional close passes remain.

The ordered scans in [ReviewCombatCosts.cs](ReviewCombatCosts.cs) check the optimized contact results. A separate 36-step comparison at 25, 64, 125, 250, 500 and 1,000 per side reproduced the original positions, headings, slots, shot and spark counts byte for byte. At 2,000 the paired hull screenshots differed at two pixels by one RGB level. Seven paired flight captures checked a 64-Dart flight from thrust through coast, pitch and braking. At most nine pixels differed in any pair at 1920 × 1080.

### Package 09 · Battlefield weapons and destruction

[Three seconds of Mission combat](renders/battlefield/weapons.webp) from the Unity camera at a view height of 3.5 units. The clip plays 90 lossless frames at 30 fps. It shows three different things:

- **A bolt strikes a Dart that survives:** a small spray of sparks at the contact, along the bolt's way, and no flash.
- **A loss removes a drawn Dart:** the hull goes on the casualty step, with a tight white-hot explosion that briefly lights the hulls nearby.
- **A loss leaves the drawn count unchanged,** where one drawn Dart stands for several: a smaller flash near the formation, and no hull disappears.

The gun bands use the relief's existing charge code. Each Dart charges one side at a time. The barrel positions come from the named points on the same look, transformed with the hull at release. A bolt follows the barrel direction. Contact uses the relative travel of the bolt and each opposing Dart over the step, with two tapered sections approximating the nose and wings. The two heights are for drawing. A miss keeps its heading while the core and tail fade over 0.36 game seconds. When drawing many losses at once, only twelve recent full flashes can light the surrounding hulls. The strongest nearby contribution wins.

For a comparison with Package 08B, use the same four-world Sandbox run and [stress procedure](#repeat-the-run), with the play copy's target set to 60 fps. Use a fresh output directory to keep the earlier captures. The following editor times in milliseconds give the median and 95th percentile for 120 samples per case at 1920 × 1080 with 8× AA on the same machine.

| Case | Visible | Main thread | GPU | Fleet tick | Frame |
| --- | --- | --- | --- | --- | --- |
| Two battles | 2,000 | 9.43 / 9.82 | 6.43 / 8.35 | 7.36 / 7.58 | 16.70 / 17.02 |
| Losses | 2,000 → 1,200 | 10.75 / 14.66 | 6.28 / 8.06 | 8.80 / 12.60 | 16.61 / 17.38 |

All 2,400 samples matched Package 08B for upper and lower hull counts, drive quads and fleet sparks. Projectile counts vary with actual contacts and the longer fade. The 1,440-sample repeat without captures averaged 16.67 ms between updates for two battles with 2,000 visible Darts. The longest interval was 29.04 ms in the 1,000-Dart loss case. Both runs measured zero managed bytes on the calling thread inside match advancement and fleet ticks. Standalone performance was not measured.

The Mission and Sandbox reinforcement replays finished in 312 and 327 combat ticks with 38 and 36 survivors respectively. All 203 sampled launches matched the firing barrel's position and direction. Six paused redraws were pixel-identical. Switching to the mesh fallback changed at most eleven pixels in any of those six images.

### Package 10 · Equatorial orbits

[Seven seconds of the finished orbits](renders/battlefield/orbits/live.webp): fleets circling, a launch from all around Aureole and Rime, a fleet stringing out around Lune and a battle. The [specification](../../specifications/equatorial-orbits-spec.md) gives the reasons and the prototypes it chose from.

A Dart keeps its place as an angle and a distance in the plane of its world's orbit. `WorldOrbit` tilts that plane into the view and says where the Dart is seen, how its hull leans and whether it is beyond the world. Leaving for a battle or another world, a Dart levels out of the plane as it goes, and changes sides only outside the world's outline.

The first play test found that parked Darts jumped along the orbit, some of them backwards, each time a planet built one, and that a launch stopped them in a formation before it set off. Three rules replaced that:

- `OrbitRing` shares out a lane. Everyone keeps their order in it, and one more Dart moves nobody by more than half a place.
- `OrbitPace` takes a Dart to its place at between 0.4 and 1.15 times the orbit's speed. One that has just come in may hurry.
- `DartDeparture` carries a Dart out of its orbit: it glides on along it, banks round to the course, and closes in on its place in the formation during the flight. Short trips keep the main drive by halving the time of their half-turns at most. A thruster hop is left for trips under about two seconds.

The second play test found that fleets braked too late and then hung in front of the world while they turned round. The main drive used to stop a Dart 1.25 seconds before its arrival, at its last place in the formation. From there it was handed to its new place at rest, and rushed to it.

- `DartTrip` can end in a glide. Fleets brake down to 0.8 of their mean speed 1.6 seconds before they arrive, later on short trips, and turn nose first during the first five eighths of that. Showcase still brakes to a stop.
- `DartCarry` takes a Dart from one motion over to another. What it was off by, in place and speed, fades away along one smooth curve.
- Landing, a Dart keeps its speed. `FleetLayer` curves it into its lane with its nose along the curve, and it hurries round to its place only once it is in the lane.

In the review runs, a fleet of 24 stood still for the last 1.2 seconds before a battle and then changed its speed by up to 113 units/s². Now it keeps moving. Around a landing the sharpest change fell from 39 to 14 units/s².

The fourth play test found that a landing fleet joined the orbit from one side only: all of it swerved the way the orbit goes round. Now it [parts in front of the world](renders/battlefield/battle/landing.webp), and some of it passes the far side. The orbit itself still goes round one way. The fifth play test found the flying itself chaotic, so a landing fleet now flies in flights as well, as described below.

`DartNudge` is the push and catch of the thrusters, used for the small corrections in orbit.

Darts beyond their world have their own pair of hull and drive batches at each height. The globe surfaces write no depth, so an invisible disc per globe (`GlobeMask`) hides those Darts up to the globe's edge while they still show over its rings. An asteroid has no round edge. Its surface is drawn after the far Darts instead, so its real outline hides them.

The aura alone shows the owner for now. Its opacity is 0.34 at a planet of radius 1. Smaller worlds cover less of its bright middle, so theirs is lowered until it is equally bright at their edge.

The checks ran in a headless editor on the same machine as the earlier packages, with the code before this package and after it:

- Sent through a round orbit, every Dart of a 45-second match at eight worlds stayed within 0.000001 units of its earlier place and pose, and the pictures differed at up to four pixels.
- Tilted, 1.1 million Dart positions over three busy matches of 45 seconds, two of them with worlds crowded together, had 4,114 changes of side. The nearest was 0.117 units outside its world's edge.
- The preview and the first live frame of the Sandbox drew the same hulls at each height and side. Paused ticks allocated nothing. Instancing and the mesh fallback differed at up to two pixels.

[ReviewStress.cs](ReviewStress.cs) gave these times for `FleetLayer.Tick`, median and 95th percentile in milliseconds, without a Game view and without a frame rate limit. They don't compare with the tables above. Flights, battles and losses stayed within 0.2 ms of the earlier medians with instancing. All medians of managed bytes were zero.

| Case | Visible | Before | After |
| --- | --- | --- | --- |
| Orbit | 100 | 0.08 / 0.10 | 0.11 / 0.13 |
| Orbit | 500 | 0.27 / 0.30 | 0.43 / 0.52 |
| Orbit | 1,000 | 0.51 / 0.56 | 0.82 / 0.94 |
| Orbit | 2,000 | 0.97 / 1.09 | 1.58 / 1.73 |

After the first play test, with places in the lanes and corrections, the same run gave 0.24 / 0.35 ms for 100 Darts in orbit, 0.96 / 1.20 for 500, 1.69 / 1.93 for 1,000 and 3.13 / 3.72 for 2,000. Managed bytes stayed at zero. The changes after the second play test left these within 0.1 ms. The median for 2,000 Darts in flight rose from 2.57 to 3.26 ms.

Drawing one 1920 × 1080 picture with 8× AA and waiting for the graphics card took 2.29 ms before and 3.36 ms after with 2,000 Darts in orbit, and 1.52 and 2.04 ms with 1,000. Frame times in the Game view were not measured again.

### Battles in motion

[A battle of 24 against 34](renders/battlefield/battle/motion.webp), from the defenders leaving their orbit to the last shot and the way home, and [one of 150 against 210](renders/battlefield/battle/large.webp).

Darts used to hold their ranks while they fought: they moved at 0.3 to 0.4 units a second, mostly sideways. The first answer let every Dart pick its own enemy and fly attack runs on its own. In the play test that looked chaotic, even random. Measured, it was: Darts that belonged together flew apart, turned all the time and crossed each other's way, much like random walkers. So now nobody decides alone. Darts fly in flights, and a flight flies a course that is planned before it is flown.

- **A flight** (`DartFlight`, `FlightSeats`) is three to six Darts, fewer in small fleets. Its leader is a point that flies along a course. The Darts sit behind it and beside each other, on the way it has flown, so they turn where it turned, one after another. When one falls, the others close up.
- **A Dart** (`FlownDart`, `DartPilot`) follows its seat within what its engines can do. The main drive pushes along the nose, the thrusters bend its way, and all pushes have limits, so nothing it is told makes it jump.
- **A battle** (`BattleOval`) is an oval that both sides fly in opposite directions. They charge at each other on one straight, wheel to the same flank and meet again on the other straight. The attackers' way lies a little further out, so they pass beside each other. Whoever charges flies faster than whoever wheels. From four flights on one side there are two ovals next to each other, a main fight and a smaller, quicker one, out of step. Both turn away from the counts below the world. When a battle outgrows its ovals, or another fleet joins, it is laid out anew and the flights fly over to their new places.
- **The way there and back** (`FlightPlanner`, `FlightRoute`, `FlightTraffic`) is made of straights and bends no tighter than a flight can fly. Among the ways it could take, a flight picks a short one that keeps clear of the globe, the counts and the other flights.
- **A landing** gives each flight its own stretch of the orbit. Some join it on the near side. The others pass the far side in a line, break out of it one flight at a time and turn in, slowing down to the pace of the orbit.

Chance has no part in it. Flights differ by a few hundredths of a unit in the line they keep, and Darts by a small sway in their seats.

The match still decides how many fall and when. The drawing picks who, and has it shot down:

- `BattleHulls` takes the ships of a side from the number at the start of a battle to the number at its end in proportion to the losses. Before, most ships of a large fleet vanished in the last moments.
- `BattleLosses` knows the losses of the next two seconds. It picks a Dart together with an enemy that has it before its nose, and that enemy fires so that the bolt arrives as the other falls. The ship may fall about half a second early, so that a shot can be found, but only one ship ahead of the count, or a few in a large battle. If there is no shot, the loss waits for one. It takes the smallest flight first, so that few are left alone. When only one or two of a flight are left, they join another.
- `BattleAim` says how good a shot is. The later it is for one, the poorer a one will do, from right ahead at a short distance to nearly any.
- `BattleGuns` has the others fire, a flight at a time, and only at an enemy in front of them. Those bolts pass just beside it.

The sixth play test found that the last Darts of a battle exploded without a hit. In the last moment the battle still had several to lose, and nobody was in a place to shoot them. Measured with the flying alone, that was 12 % of all who fell. Now every Dart that falls is hit by a bolt:

- A battle lasts three to eight seconds instead of one to five. Its losses fall fast at first and further and further apart towards the end (`BattleTiming.Taper`), so that there is time to hunt down the last ones.
- One of the last ships may fall up to 1.5 seconds before the count says so. The last gun of a side is spared while it still has somebody to shoot down.
- The last two flights hurry or dawdle so that they come at each other head-on right before the end. They wait for that moment and fire together.
- A bolt that is to kill follows its target if that turns off. In the last quarter of a second whoever still has to fall is fired at by whoever is in the best place for it. Only one that is hidden behind the globe just then drops out unseen.

In 192 battles in the game, from 1 against 1 to 200 against 200, at 30 and 60 frames a second, with long frames in between and with another fleet joining, all 6,165 ships that fell were hit by a bolt. In 238,000 more losses with the flying alone, 29 were not: those ships were behind the globe.

Longer fights work the same way. Nothing assumes any more that both sides lose the same or at even intervals. Battles of up to a minute and sides that lose different numbers were tried as well. [What hit points, shields and weapon strength still need](../../specifications/backlog.md) is in the backlog.

To see whether this looks less random, every Dart's path was recorded before and after, and beside them the paths of Darts that wander at random:

| | 24 against 34: at random | Before | Now | 150 against 210: at random | Before | Now |
| --- | --- | --- | --- | --- | --- | --- |
| Time with a mate alongside, flying the same way | 40 % | 44 % | 94 % | 51 % | 59 % | 95 % |
| Neighbours turn together (1 as one, 0 unrelated) | 0.05 | 0.30 | 0.96 | 0.06 | 0.23 | 0.95 |
| Steep crossings of fresh trails, per Dart and second | 2.5 | 3.1 | 0.4 | 5.4 | 9.3 | 0.8 |
| Time flying straight | 13 % | 7 % | 38 % | 11 % | 6 % | 39 % |
| Time in turns tighter than two hulls | 34 % | 36 % | 13 % | 35 % | 32 % | 12 % |

In seven battles and six landings no Dart changes speed by more than 12 units/s², and in the battles none turns faster than 272 degrees a second. Over three busy matches of 45 seconds no Dart jumped, and all 2,095 changes of side happened outside the world's edge, the nearest 0.1 units from it. A landing takes longer than it did: nine of ten Darts are in their places after 6 to 7.5 seconds instead of 4.

[ReviewStress.cs](ReviewStress.cs) gave these times for `FleetLayer.Tick`, median and 95th percentile in milliseconds, measured as for Package 10. "Before" is Package 10, with its fronts. The median frame allocates nothing. Up to ten frames of a run allocate at most 1 KB, as lists grow.

| Case | Visible | Before | After |
| --- | --- | --- | --- |
| Battle | 100 | 0.44 / 0.58 | 0.51 / 0.84 |
| Battle | 500 | 1.79 / 2.13 | 2.38 / 3.96 |
| Battle | 1,000 | 3.59 / 4.14 | 4.26 / 5.72 |
| Battle | 2,000 | 7.50 / 8.14 | 8.43 / 13.30 |
| Losses | 100 | 0.40 / 0.52 | 0.54 / 0.75 |
| Losses | 500 | 1.89 / 3.04 | 2.44 / 3.79 |
| Losses | 1,000 | 5.26 / 7.00 | 5.02 / 6.56 |
| Losses | 2,000 | 11.09 / 14.99 | 9.92 / 12.31 |

For the few seconds a fleet takes to land, the medians are 0.34 ms for 100 Darts, 1.5 for 500, 3.0 for 1,000 and 6.0 for 2,000.
