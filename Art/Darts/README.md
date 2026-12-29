# Dart art sources

How the Dart is built, exported, drawn and tested: the Blender scripts, the close-up model and the battlefield model they build, the renders and the references. Unity never imports this folder. What the Dart looks like in the game is in the [visual catalog](../../docs/visual-catalog.md#darts).

| Path | What it is |
| --- | --- |
| `build_dart.py` | Builds the close-up model of design A, the interceptor: its full detail, its baked maps and the parts the engine states drive. Renders it and exports it for the Dart look, using the shared Blender code in `Art/ConceptToModel/blender_model.py`. With `--battlefield` it exports the [battlefield model](#the-battlefield-model) instead. |
| `dart_finish.py` | Composes the hull's [finish](#the-finish) from what the bake gives about each texel of the atlas. `build_dart.py` calls it; it also runs alone, with plain Python, from a bake saved with `--bake-cache`, in under two minutes. |
| `panel_lines.py` | Writes `DartPanelLines.png`, the panel lines and screw heads the hull's shader draws, from the [detail map](#the-surface-detail), in under a second. The two scripts above use it; it also runs alone with plain Python. |
| `make_markings.py`, `markings.png`, `markings-sides.png` | Draws the markings the finish lays on the hull, in the model's own top view and in a side view of each side of the blue body (4000 pixels per unit), in Sora. |
| `make_grain.py` | Makes `DartGrain.png`, a tiling grain that the hull's shader projects from the model's three axes. Its mottling makes the tone slightly uneven and says where the metal's scratches gather, and its speckle varies the tone a little. Its normal and gloss are off (0 in `DartHull.mat`): strong enough to see, they turned the grey to hammered stone and the paint to orange peel. |
| `model/dart-a.blend` | The close-up model, rebuilt from scratch on every run. Its hull material reads the maps the run writes into `Assets/Squadra/Visuals/Models/Dart/Textures`. |
| `detail-map.json`, `detail-map-model.json`, `renders/detail/` | The surface detail's part maps, and the maps drawn on the concept and on the model's own top view (`model-top.png`). |
| `renders/a/`, `renders/sandbox-10-units-high.png` | The [review pictures](#the-renders), and the game capture they compare sizes with. |
| `renders/battlefield/`, `renders/flight/` | Captures from the game: the battlefield model with its drives, weapons, orbits and battles, and the Showcase's flight. |
| `Review*`, `CompareHulls.cs`, `check_formations.py`, `check_motion.py`, `pack_*.py`, `FormationBoards.ps1` | [Checks and captures](#checks-and-captures) of the battlefield model and the flight. |
| `reference/` | The generated references. They set the direction only; they are never textures, never traced and never ship. |

## The references

- `dart-concept-a2-interceptor.png`: the approved concept, from above and in three-quarter view. The model's outline from above and its paint panels are measured from it, pixel by pixel, at 787 pixels per unit.
- `dart-a2-turnaround.png`: the same design from above, the side, the front and the rear, generated because the concept shows no side or front. Its heights are used; its front and rear spans came out about 20% too wide and are not.
- `dart-a2-nose-detail.png`, `dart-a2-tail-detail.png`, `dart-a2-underside-sections.png`, `dart-a2-gun-detail.png`, `dart-a2-mid-body-detail.png`, `dart-a2-wing-edge-detail.png`: close-ups that settle what the concept does not show, such as where the retro jets sit and how a gun lies in its bay. Shapes are taken from them; sizes are not, since their scales disagree with one another.
- `dart-finish-concept-rear.png`, `dart-finish-concept-three-quarter.png`: the finish, generated from game captures of the model: a working drone, used but well maintained. The tone, wear, grime, markings and the engine's heat follow them; the shape stays the model's.
- `dart-concept-c2-frame.png`, `dart-scale-a2.png`, `dart-scale-c2.png`: the first round's references for design C, which the author set aside in favour of A, and the readability sheets.

## Building

From the repository root, with Blender 5.3:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python Art/Darts/build_dart.py
```

A run takes about ten minutes, nearly all of it baking the 4096-pixel maps. Blender ignores `PYTHONUNBUFFERED`, so its output arrives late; to follow a run, start it through a small script that calls `sys.stdout.reconfigure(line_buffering=True)` and then `runpy.run_path` on this one. After `--`:

| Option | What it does |
| --- | --- |
| `--no-render` | Only saves the `.blend`, the export and the maps |
| `--renders <dir>` | Renders into another folder, with the maps in its `textures` folder, and saves nothing else: to look before replacing them |
| `--compare <dir>` | Renders only the comparisons with the concept, from the model before its detail, in seconds |
| `--map-picture` | Renders only `renders/detail/model-top.png`, which the detail map is drawn on |
| `--bake-cache <file>` | Also saves what the bake gives the finish, so that `python Art/Darts/dart_finish.py <file> <folder>` can write the three maps into a folder without baking again |
| `--battlefield` | Exports only the battlefield model |

A rerun writes the same maps, byte for byte: the bakes run on the CPU with a fixed seed, and the export's object IDs come from their names. An FBX records when it was written, so the file changes even when the model is the same: commit it, and the maps, only when the model changed. A change made by hand in the `.blend` goes back into the script, since the next run overwrites it.

## The export

Every run that saves the `.blend` also writes, into `Assets/Squadra/Visuals/Models/Dart`:

- `Dart.fbx`: the hull, the parts, their plumes, the mount points and the muzzle points under the root. Its edges are bevelled in the mesh and its normals are as built; there is no normal map. Unity turns only the root to stand the model up, so the Dart look sets the root's rotation back to none and the hull lies as a Dart lies on the battlefield: nose along +X, left along +Y and top toward the game's camera.
- `Textures/DartBaseColor.png`: the base color in RGB (white where painted, so the owner's paint shows as chosen) and the **paint mask** in alpha.
- `Textures/DartMask.png`: metallic in R, ambient occlusion in G (a broad bake and a close contact bake, multiplied), the light edges in B and smoothness in A.
- `Textures/DartFinish.png`: the finish's layers, which the hull's shader lays on in colors of its own, tuned in Unity: the wear in R (down to bare metal), the grime in G, the light stencils in B and the hazard chevrons' yellow in A.
- `Textures/DartPanelLines.png` (`panel_lines.py`): how far each point of the hull's top lies from the nearest panel line, up to 2 mm (R), and from the nearest screw head's centre, up to 4 mm (G), for the left half, which the right mirrors; above it, the same for the blue body's steep sides, seen from the side. Two channels, uncompressed and without mipmaps (`DartLookAsset` imports it so).

The first three are one 4096-pixel atlas shared by the hull and every part. At the Showcase's closest zoom the Dart is about 3,600 pixels long on a 1080p screen and the atlas gives each about 1.2 texels, so the stencils stay sharp; a 2048-pixel atlas was magnified about 1.7 times there.

In Unity the model wears the Dart look's own materials (`Models/Dart/Materials`). `DartHull` (shader `Squadra/DartHull`) is URP's Lit reading the maps, with the owner's paint and a clear coat laid on where the mask marks it, the finish's layers over it, and the engine's bell lit from inside by a heat that `DartCloseUp` sets each frame. The paint is the Dart look's deeper shade of the owner's color (`DartLook.PaintFor`), not the palette's bright color itself. The `Dart` prefab carries `DartCloseUp`, the Dart's controls, and `DartLook.asset` holds the whole look (see the README's [Showcase](../../README.md#showcase)). **Squadra > Build Showcase Scene** makes the materials, the prefab and the look when they are missing.

## What the model holds

One Blender unit long from the nose tip to the rear corner of the wingtips, nose along +X, top along +Z, the wings' mid-plane at z = 0, under a root empty `Dart`:

- **`Hull`**, one mesh of five pieces:
  - the body: a faceted fuselage on three levels above the wing roots, blue where the cover leaves it showing and bare metal at the rear and along the ledge, tapering from about the guns to the needle nose. Every level follows a smooth curve along the length, so a reflection runs along it unbroken. The tail grilles, the spine thruster's port and the sensor vent are cut into it;
  - the blue cover: a raised plate along the spine with a stepped edge all round, widest at the hatch, narrowing along the nose to the tip;
  - the wing and nose ledges: a solid grey frame, still thick at the tips, with a wing thruster's port cut through each wing. From the gun bays forward the ledges ease down to a flat plate just below the barrels;
  - the blue paint panels: plates standing on the grey frame, outlined as the author drew them on the detail map (number 16), about 1 mm proud beside the body and under half a millimetre at the tips. Twice as proud, their painted walls outlined every plate in a bright band where lit and a dark one in shadow, far heavier than the finish concepts' thin line. Each sits in a pocket, so no gap shows round its foot;
  - the tail: the grey housing the blue spine grows out of, the raised armour over the tail fins, and the sensor blade in the nose vent.

  The `SensorEye` is a ball at the nose's tip.
- **Mount points**, empties on the hull: `Mount.Engine`, `Mount.Gun.L/R`, `Mount.RetroJet.L/R`, `Mount.Shield`, `Mount.Wing.L/R` (wings or armour; empty in this model), `Mount.Thruster.Wing.L/R` and `Mount.Thruster.Spine` (each at its port's centre, halfway through the hull, its +Z along the top). Every Dart look provides these names (`DartLook.MountNames`).
- **`Muzzle.Gun.L/R`**: an arrow empty at each barrel's tip, pointing the way it fires (+X).
- **`CentreOfMass`**, from the volumes of the hull and the parts with the engine counted solid: about 0.16 behind the middle, so the spine thruster ahead of it pushes about 1.25 times as hard as each wing thruster behind it for a lift. The Dart look fires the thrusters about it.
- **Parts**, each under its mount and built in the mount's space, so another can take its place, and each set into the hull rather than on it:
  - `Engine`: an armoured collar with eight clamps round a heat-stained bell, the glow deep at its throat (`DartEngineGlow`), and the side thrusters' puffs, `Engine.Puff.L/R`. Its own plume, `Engine.Plume`, is kept hidden: the game draws the flame as a volume instead (`Visuals/EngineFlame.cs` with `DartFlame`);
  - `Gun.L/R`: a bullet-shaped rear, a receiver with a copper band, and a long thin barrel. Its rear disappears under the nose ledge; it lies in a dark trough a little wider than the gun, whose opening comes out as the concept's teardrop, and its barrel lies in the open with a clear line of fire. The copper band is the charge glow (`DartChargeGlow`). Its pink is a placeholder until per-Dart battles give shots a look of their own;
  - `RetroJet.L/R`: braking thrusters that fire forward while the main engine is cut, not for turning. The pod under the nose ledge, its flame and its side puff belong to the part, so swapping the mount takes the whole jet;
  - `ShieldEmitter`: the round hatch on the spine, with its ring of eight screws;
  - `Thruster.Wing.L/R` and `Thruster.Spine`: the positioning thrusters, each a liner set into its port, the same on top and underneath: a titanium lip, a band of 24 light segments, 36 radial vanes on a shallow floor, and an open centre half the port's width across that space shows through. Each side has its own materials, so the Dart look lights only the side that fires. The ports are 20% larger than the concept measured, as the author chose. Each has two jets, `.Jet.Up` and `.Jet.Down`, rooted at the floors and as wide as the open centre.
- The plumes, flames and puffs are soft cones one unit long from their roots along their own +X, in material `DartPlume`; the Dart look stretches them to what an engine state asks for. The review renders hide them: judge the engine states in the Showcase.

How its surface is made:

- **Bevels in the mesh** (`finish_low`): every edge where the surface turns by more than 20° becomes a rounded strip 1.2 mm wide where its faces leave room. The normals (`set_normals`) make each face read flat and let the bevels carry the turn, so an edge catches the light as a crisp line, where a bevel baked into a normal map blurred.
- **Ambient occlusion** goes on the base color and on the reflections (half as strongly), not only on the ambient light as URP's Lit does, because the Showcase's light is nearly all direct.
- **Light edges** (mask B): every convex edge sharper than 20° that the light can reach is a band about 1 mm wide that fades out by 2.4 mm, which the shader brightens, as worn metal catches the light on its edges.
- **Budget:** about 55,500 vertices in Unity, most of them in the bevels, the hull's rings and the thrusters' vanes, for the Showcase's closest view.

## The finish

The finish is a working drone's, used but well maintained; a clean one, as the first concept is, was built first and replaced at the author's wish. `dart_finish.py` composes it from the bake: where each texel lies on the model, which way it faces, which surface it is, how occluded it is and how far it is from the nearest open convex edge. Every effect is sized for the views the player has: chips and streaks at least 2 mm across, 2 to 3 pixels where Dodge Practice shows the Dart about 400 pixels wide.

- **Paint tone:** uneven in three sizes: each panel a shade of its own right up to its lines, broad patches across the panels, and a fine mottle, lighter where it faces up.
  - The hull's shader greys the lighter paint and deepens the darker (`_PaintFade`), so the panels differ in color, not only in lightness: one saturation over every panel reads as a toy's.
  - It fades each owner's color only as far as that color stands. Blue, purple and red shine far above the grey of their lightness and stay themselves; faded as much as the blue, the yellow Dart turned mint and the neutral one blue. Check a change to the paint on every owner's color in the Showcase.
  - Beside the lines, the panels are found on a grid of quarter millimetres: a millimetre grid left a jagged band along every line, which drew each groove as a row of stitches.
- **Bare metal:** worked gunmetal, uneven in broad patches, brushed in fine streaks along its length and stained a warm brown here and there. Even in tone, it reads as grey plastic. Over it, the shader draws fine bright scratches, hashed in cells over each part's surface so that they need no UVs (`_ScratchCell`, `_ScratchDensity`, `_ScratchPatches`): most short and faint, a few long and bright, most in one block of cells running within a few tens of degrees of one way. Even in length, strength and direction they read as straw; baked into the atlas they blurred into smudges.
- **The blue body** (the raised cover along the spine): one piece from tail to nose, so no stretch of it takes a shade of its own; lightest on top, its sides deeper and unevenly brushed (`COVER_TOP`, `COVER_SIDE`). Dirt gathers along its seam, and the spine thruster's soot spills over its sides.
  - Its edges are worn pale, more on some stretches than others, with small chips broken out (`COVER_EDGE`, `PLATE_EDGE`). Even along its length, the line outlined the body; grown together, the chips read as a pale band; along the dark gap at the foot, full chips read as white specks.
  - The wear there is the owner's own color rubbed pale and chalky (`_WornPaintPale`, `_WornPaintLight`), not bare metal, which has nothing round it to reflect in space and reads dark.
- **Scratches in the paint:** a few long, faint hairlines (`_PaintScratchCell`) that fade far off (`_PaintScratchFade`), so the chase camera doesn't see them: drawn as strongly as the metal's, they read there as pale smears.
- **Heat:** the metal round the engine tempered from straw to blue the nearer the bell, and the collar and bell in bands of bronze, blue, purple and copper. Kept nearly clean and less metallic than the bare steel, as a film of oxide is: in space, with little round to reflect, the light then shows their colors.
- **Wear** (R): paint chipped down to bare metal along the exposed edges in broken runs, about 5% of the model, and a few scuffs on the open panels, rubbed into the paint rather than down to the metal: bare specks on blue paint read as white dots from behind. Most of an edge keeps its paint, because a line of wear along every painted edge reads as an outline, the look of a cheap model. The bare metal's own edges are polished in a thin, broken line; polished brighter, they sparkle white as the Dart turns.
- **Grime** (G): in the recesses, round each screw head and at the foot of every step, soot behind the bell and round the muzzles, and the paint scorched in rays round each thruster's port. On the bare metal it lies in patches and spots: evenly dirty, the frame reads as one flat grey.
- **Markings** (B, A and the base color): the hull number 07 on both wings, NO STEP and warning triangles, SERVICE with an arrow to the hatch, and hazard chevrons beside the engine and the guns, projected from above; the emblem and SQD-07 on the spine and both sides of the body.
  - They read from behind, as Dodge Practice shows the Dart, and the emblem on the spine is drawn out along it since the chase camera sees it at a low angle.
  - The light stencils are white on dark paints and dark on light ones. The emblem is a deep shade of the paint (`EMBLEM_DARK`), greyed as the paint round it; left as fresh as its darkness makes it, it turned violet.
  - The chevrons' stripes are 9.5 mm apart: closer, the maps' smaller levels blend them to orange in Dodge Practice.

## The surface detail

The panel seams, frame lines and screws are listed in two part maps, drawn by the author in `Art/ConceptToModel/part_map_editor.py` and drawn out with `part_map.py`:

- `detail-map.json` records what the concept shows, on the concept itself. It is the reference: the concept is neither symmetric nor quite the model's shape, so its lines don't land on the model.
- `detail-map-model.json` lists what the model draws, on the model's own top view (`renders/detail/model-top.png`, 1600 pixels per unit, the nose's centre line at row 544), mirrored to both sides. Redraw it there after a change of shape, then build. What the model builds as geometry instead, such as the tail grilles and the thruster ports, is only marked there with a ring and a note.
- The blue body's sides have no map: their seam and screws are listed in `panel_lines.py` (`SIDE_LINES`, `SIDE_SCREWS`).

What the map draws follows the finish concepts, for these reasons:

- **Seams:** the first concept's long parallel stripes beside the leading edge outlined the port with a ring. A seam that reaches the grey frame runs on across it to its edge; stopped at the blue, the paint read as a sticker laid on the frame. No line runs along the blue's own edge, which is already a step in the model: drawn on it too, the edge read as a heavy outline.
- **Screws:** about a dozen to a wing. Rows of them down every strip and either side of every joint read as far too many.

The hull's shader draws the lines and the screw heads from `DartPanelLines.png`, so a change to the map needs only `python Art/Darts/panel_lines.py`, and `dart_finish.py` again for the panels' tones and the dirt round the screws. Baked into the 4096-pixel atlas, a line could be no finer than two texels: it stepped from texel to texel as a row of beads, and a screw head blurred into a soft dot.

- **A line** is a thin gap (`_PanelGap`), dark blue-grey (`_PanelGapShade`), with each plate's edge bevelled gently down to it (`_PanelBevel`, `_PanelBevelSlope`), so one side catches a little light and the other turns from it. At its darkest it is about two thirds as bright as the paint beside it. As light as the concepts' four fifths, it looked too faint up close; black, every plate read as outlined; with a steeper bevel, its lit and shaded halves aliased into a stair-stepped line.
- **Far off**, a line narrower than a pixel and a quarter is drawn that wide and fainter, by the square root of its share (`_PanelLinePixels`, `_PanelLineFade`). Faded by its full share, the plates all but vanished; drawn two pixels wide and hardly faded, they read as outlined in ink.
- **A screw head** (`_ScrewSize`) is a steel dome round a dark socket in a thin dark ring (`_ScrewShade`), drawn the same way; smaller than a pixel, it fades, so the rows don't sparkle.

Review the detail in the Showcase at the closest view, not in Blender's renders, which are lit and painted differently from the game.

## The renders

In `renders/a/`, with the maps on the hull:

| Picture | What it shows |
| --- | --- |
| `concept-top.png`, `concept-top-overlay.png` | The concept from above over the model at the same scale, and the two blended. |
| `concept-three-quarter.png` | The concept's three-quarter view over the model seen by the same camera, solved from five landmarks (nose tip, nozzle, both wingtips, hatch). The concept is painted with some perspective, so its engine looks larger. |
| `concept-turnaround-side.png`, `concept-turnaround-front.png` | The generated turnaround over the model, for heights. |
| `closeup-*.png`, `detail-*.png` | Blue, close up, in studio lighting, guns uncharged: the whole Dart from three sides, then the nose, the spine and the tail. |
| `parts-top.png` | From straight above with the guns fully charged, every mount point and part labeled on the left side. The retro jets sit under the nose ledges, out of sight. |
| `banked-closeup.png` | From above in the battlefield's light: level, rolled 30° and rolled 60° into a right turn. |
| `gameplay-colors.png` | At gameplay size over the battlefield background, in every owner's color, 16 to 24 pixels long, level and rolled. `-x4` is the same enlarged four times. |
| `comparison.png` | The dots the game drew before beside the 20-pixel rows, both at 108 pixels per world unit. `-x3` is enlarged three times. |

`renders/sandbox-10-units-high.png`, which the last one is cut from (`SANDBOX_CROP`), was taken in the Sandbox at 1920×1080 in Play Mode, its camera zoomed with `CameraRig.Lens.ZoomAt` to a view 10 world units high.

## The battlefield model

`--battlefield` exports only `Battlefield.fbx`, a one-unit relief of design A seen from above, with the same outline, panels and hardpoints. Its silhouette, proportions and length on the battlefield, 0.24 world units, are approved: keep all three. In the tightest battle formation, 0.28 leaves less than four pixels between hulls.

- **Preparation:** the FBX stays read-only. `BattlefieldRelief` makes the readable `Models/Dart/Battlefield.asset` from it, with normals shaped for the wing, spine and nozzle, a brighter metal on the sensor mount, and two thin sections, since the flat relief vanished edge-on in a turn. It has 216 vertices and may have at most 256. After changing the export, delete only the prepared mesh and run **Squadra > Rebuild Mission Scene**.
- **Axes:** in Unity mesh space the nose faces −X and the top +Z. Rotate 180° around Y for a right-facing Dart. It needs depth testing and a view from above. `Muzzle.Gun.L/R` are read relative to the mesh.
- **Part codes:** UV0.x is owner paint (1) or metal (0). UV0.y up to 1 is the tone; 2, 3 and 4 mark the charge band, the engine and the eye, so values above 1 have to survive any processing.
- **Hull:** [`BattlefieldDart.shader`](../../Assets/Squadra/Visuals/Shaders/BattlefieldDart.shader) reads the linear owner color, part codes and turned normals from `DartBatch`. The batch mirrors the finished surface for the underside.
- **Drives:** [`DartDrive.shader`](../../Assets/Squadra/Visuals/Shaders/DartDrive.shader) draws the main plume, the cooling nozzle and the positioning jets, one quad per firing port, through `DartDriveBatch`, which takes the same pose, color and length as the hull. The jets sit at the close-up prefab's ports and share the work through `ThrusterLayout`; each adds at most 2.2 per channel, so that the bloom doesn't swallow the hull.
- **Two heights:** above 32 visible Darts a fleet flies at two heights 0.15 units apart, and the upper hulls hide the lower ones where they cross. Both share one material and one lighting: a dimmer lower layer looked like shadows. The view has no perspective, so depth comes from hiding and from passing speeds.
- **Labels** lie closer to the camera than the hulls, so a Dart never covers a count.

Pictures: [lighting at both zooms](renders/battlefield/lighting/closest.png), [a turn over a planet and open space](renders/battlefield/lighting/turn.webp), [1× and 8× anti-aliasing](renders/battlefield/lighting/samples.png), [drives](renders/battlefield/drive/drive.png) ([playing](renders/battlefield/drive/drive.webp)) and [the two heights in orbit](renders/battlefield/formations/selected.webp).

### Drawing many Darts

- `DartBatch` picks the path. In play, on hardware that supports it, `DartInstances` keeps the latest transforms and paint per height and submits up to 250 hulls per call; paused frames keep their poses. The Sandbox's Edit Mode preview and other hardware use one combined mesh per height. Both paths draw the same picture.
- One height holds at most 2^19 vertices, 2,427 hulls. A hull beyond that is refused along with its drive.
- Darts beyond their world have a pair of hull and drive batches of their own. The globes write no depth, so an invisible disc per globe (`GlobeMask`) hides those Darts up to the globe's edge while they still show over its rings. An asteroid has no round edge: its surface is drawn after the far Darts instead, so its real outline hides them.
- Buffers reserve space when a match binds, the display changes or a fleet sets off, for both sides at each world and the fleets under way. That trades memory for no allocation as many Darts brake at once.
- `DartContacts` keeps the Darts of one side apart, and skips groups of 16 that cannot touch the current one. Doubling a side otherwise quadruples the pairs to check.

## Flight in Showcase

[A round trip](renders/flight/flight.webp) and [its outbound leg in nine frames](renders/flight/flight.png). The main engine accelerates, the Dart coasts dark, turns tail-first and brakes to a stop; then the nozzles turn it nose-first in one continuous pitch.

Only the two wing nozzles and the spine nozzle steer, straight through the hull. For a pitch the spine fires opposite the wings, for a roll the wings fire in opposition, for lift and descent all three together. At each end the Showcase demonstrates Dodge Practice's four moves at a slower pace: `DodgeTuning.PoseOf` gives both scenes the same angles and distances. Dodge Practice spreads a change of motion into short bursts (`ThrusterMotion`), and the Showcase samples each pose and its acceleration together (`DartManoeuvre`).

## Weapons and losses

[Five seconds of a battle from close by](renders/battlefield/weapons.webp) show three different things:

- **A bolt strikes a Dart that survives:** a small spray of sparks at the contact, along the bolt's way, and no flash.
- **A loss removes a drawn Dart:** the hull flies on for an eighth of a second, glowing where the bolt struck, and breaks apart in a fire of three uneven tongues. It keeps most of the ship's speed, cools from white to orange within a quarter of a second and sheds embers and splinters in the ship's color. A round white flash, as before, read as a disc laid over the battle.
- **Where many fall at once,** each later fire dims once its hull is gone, so that the Darts that fight on stay in sight.
- **A loss leaves the drawn count unchanged,** where one drawn Dart stands for several: a smaller flash near the formation, and no hull disappears.

Each Dart charges one gun at a time, on the relief's charge band. The barrel's place comes from the look's named points, turned with the hull at release, and the bolt flies the way the barrel points. A bolt is one even streak, drawn out along its way, with one long muzzle flash along the barrel. Contact uses the relative travel of the bolt and each opposing Dart over the step, with two tapered sections for the nose and the wings; the two heights are for drawing only. A miss keeps its heading and fades over 0.36 game seconds. Only the twelve latest full flashes light other hulls, the strongest nearby one winning.

## Wakes

A main drive that burns leaves its exhaust hanging for a quarter of a second (`DartWakes`): one soft ribbon a Dart, in the owner's color, from the nozzle back along the very way the nozzle flew. It shows how a ship moves, which a hull a quarter of a unit long can't by itself.

- `WakeStrength` says how much of it there is. It grows out of the nozzle as the drive comes up and dims everywhere at once as the drive is cut, so it never hangs apart from its ship. An earlier version did, and looked like stray blue lines far from the wings.
- Only a drive that pushes the Dart on leaves one. A Dart that coasts or is parked has none, and one that brakes tail first flies into its own exhaust.
- All wakes are one mesh in front of the worlds and one behind them, filled by a compiled job and drawn with the drives' own material, below the hulls.

## Orbits

[A fleet of 40 on a long way home](renders/battlefield/orbits/live.webp): it leaves its orbit, draws up to a column, turns over, brakes, and joins those who circle there.

Settled by comparing pictures from the game's renderer:

- **Opening and lean:** a world with visible rings gives its Darts the opening and lean of its rings. Everywhere else the orbit leans with the surface and is 0.40 as high as it is wide on screen, one value for the whole game. [Compared](renders/battlefield/orbits/opening.webp) with 0.25, which crowds large fleets, and 0.60, where the far side shows above the pole and no longer reads as an equator.
- **Hulls lean halfway** from the map into the orbit's plane. [Compared](renders/battlefield/orbits/lean.webp) with the exact plane, which turns them into slivers, and with hulls facing the camera, which look like icons sliding along a path.
- **Behind the world a Dart is hidden,** a lone one too, with no silhouette or marker: the count stands for the fleet. Beside the world, the far Darts keep their full paint, since darker ones look like shadows.
- **Darts draw over planetary rings** on both sides. Behind Aureole's translucent rings they faded almost to nothing.

A Dart keeps its place as an angle and a distance in the plane of its world's orbit. `WorldOrbit` tilts that plane into the view and says where the Dart is seen, how its hull leans and whether it is beyond the world. Leaving, a Dart levels out of the plane as it goes, and changes sides only outside the world's outline.

- **In the lane:** `OrbitRing` shares it out. Everyone keeps their order, and one more Dart moves nobody by more than half a place; before that rule, parked Darts jumped along the orbit each time a planet built one. `OrbitPace` takes a Dart to its place at between 0.7 and 1.15 times the orbit's speed, never backwards. `DartNudge` is the push and catch of the thrusters for small corrections.
- **Leaving:** neighbours in the orbit leave together, as the flight they then travel in. `DartDeparture` has each one fly on round the orbit until it is its turn, then bend round to its course under power. It never slows down for that. Before, a Dart fell to half the orbit's speed or less, and most of their ways broke by more than 45 degrees.
- **On the way:** `TravellingFleet` works a whole trip out as the fleet sets out, so where everyone is depends on the time alone. The flights draw up to a column (`FleetFormation`), one in front and the others in two wings behind it. The larger the fleet, the longer the column; it hardly gets wider. `FleetSchedule` says when they burn, coast and charge, and `FleetTrip` flies one flight by it.
- **Arriving:** a fleet that comes to fight, or to a world that isn't its own, lights up again and flies nose first all the way. One that comes home and has the time for it turns over, brakes tail first and turns nose first again, one flight after the other. All of a fleet doing that at once looked like a machine. Its speed only changes twice either way. The Showcase still brakes to a stop (`DartTrip`).
- **Into the lane:** `LaneEntry` has a Dart bear off towards its lane at a slight angle while it circles on, as an aircraft changes lanes, with its nose along its way. How far it has come over depends on the way it has flown, not on the time. Moved over in a fixed time instead, Darts slid sideways and spun on the spot at the ends of the orbit, where they barely move over the map.
- **From one motion to another:** `DartBlend` fades away what a Dart is off by, in place, in speed and in the bend it is in, along one smooth curve. `DartCarry`, which leaves the bend out, does so for a whole fleet that is to arrive earlier or later than it set out to.

The aura alone shows the owner for now. Its opacity is 0.34 at a planet of radius 1, and lower at smaller worlds, which cover less of its bright middle, until it is equally bright at their edge. At its former 0.11, an owned world with no Darts looked neutral.

## Battles in motion

[A battle of 24 against 34](renders/battlefield/battle/motion.webp), from the launch to the way home, [one of 150 against 210](renders/battlefield/battle/large.webp) and [a landing](renders/battlefield/battle/landing.webp).

Nobody decides alone: Darts fly in flights, and a flight flies a course that is planned before it is flown. When every Dart picked its own enemy, the fight looked random, and measured much like random walkers. Chance has no part in it now. Flights differ by a few hundredths of a unit in the line they keep, and Darts by a small sway in their seats.

- **A flight** (`DartFlight`, `FlightSeats`) is three to six Darts, fewer in small fleets. Its leader is a point that flies along a course. The Darts sit behind it and beside each other, on the way it has flown, so they turn where it turned, one after another. When one falls, the others close up.
- **A Dart** (`FlownDart`, `DartPilot`) follows its seat within what its engines can do. The main drive pushes along the nose, the thrusters bend its way, and all pushes have limits, so nothing it is told makes it jump.
- **A battle** (`BattleGround`, `BattleLoops`) is two wide loops side by side that cross in the middle, a lying eight. Both sides fly it in opposite directions, so they always meet head-on in the crossing, and every flight breaks to the left after one charge and to the right after the next. The loops slowly turn about the crossing, so nobody flies its own old line again. A battle keeps clear of the counts below the world. When it outgrows its loops, or another fleet joins, it is laid out anew and the flights fly over to their new places. The narrow ovals that came before had every flight wheel at its hardest at both ends, always to the same side, and read as laps.
- **The way there and back** (`FlightPlanner`, `FlightRoute`, `FlightTraffic`) is made of straights and bends no tighter than a flight can fly. Among the ways it could take, a flight picks a short one that keeps clear of the globe, the counts and the other flights.
- **A landing** gives each flight its own stretch of the orbit, where there is room for it as seen on the map (`OrbitCrowd`). Some join it on the near side. The others pass the far side in a line, break out of it one flight at a time and turn in, slowing down to the pace of the orbit.
- **Nobody waits for anybody.** What is left of a flight joins one ahead of it that flies much the same way, and one ahead has those behind close up to it. Closing up is tied to the flight's own speed, so nobody hangs in a slow bend.

The match decides how many fall and when. The drawing picks who, and has every one of them shot down:

- `BattleHulls` takes the ships of a side from the number at the start of a battle to the number at its end in proportion to the losses.
- `BattleLosses` knows the losses of the next few seconds, more of them in small battles. It picks a Dart together with an enemy that has it before its nose, and that enemy fires so that the bolt arrives as the other falls. The ship may fall about half a second early, one of the last, or one in a small battle, up to 1.5 seconds; if there is no shot, the loss waits for one. It takes the smallest flight first, and when only one or two of a flight are left, they join another.
- `BattleAim` says how good a shot is. The later it is for one, the poorer a one will do.
- `BattleGuns` has the others fire, a flight at a time, and only at an enemy in front of them. Those bolts pass just beside it.
- **The end:** the losses come further and further apart (`BattleTiming.Taper`), so that there is time to hunt down the last ones. The last two flights hurry or dawdle so that they come at each other head-on right before the end. A bolt that is to kill follows its target if that turns off. Only a Dart hidden behind the globe just then drops out unseen.

Nothing assumes that both sides lose the same or at even intervals. [What hit points, shields and weapon strength still need](../../docs/backlog.md) is in the backlog.

To compare a change with: what `check_motion.py` measures in the fights that `ReviewMotion.cs` stages, before the wide loops, the wakes and the new launches and landings, and with them.

| | 24 against 34 | 150 against 210 |
| --- | ---: | ---: |
| Slowest at the launch, as a share of the orbit's speed, median Dart | 0.48 → 0.97 | 0.49 → 0.96 |
| Darts whose way breaks by over 45 degrees within 0.1 s at the launch | 54 % → 0 | 54 % → 0 |
| Greatest fall of a fleet's speed on the way | 48 % → 2 % | 49 % → 5 % |
| Turn rate in battle, 95th percentile, degrees a second | 241 → 153 | 239 → 131 |
| Share of a battle at the hardest turn | 8 % → 0 | 6 % → 0 |
| Darts that turn on the spot as they come into the orbit | – | 58 % → 0 |
| Slip as they come into the orbit, 95th percentile, degrees | – | 16.2 → 2.4 |

## Checks and captures

All but the packers and the geometry check run inside the open editor, in the scene named, with a 1920 × 1080 Game view: `unity command script eval -- --file Art/Darts/<script>`. The PowerShell scripts call it themselves. Leave Play Mode afterwards.

| Script | Scene | What it does |
| --- | --- | --- |
| `ReviewIntegration.cs` | Sandbox, in Edit Mode and again in Play Mode; Mission, just after starting play | Renders the scene's camera at map scale, 10 and 3.5 units high into `Temp/DartIntegration`, checks the hull and drive meshes, and reports what 320 paused fleet ticks allocate. If it pauses the opening layout, run it again after a frame |
| `ReviewMotion.cs`, then `check_motion.py` | Sandbox, in Play Mode | Stages eight fights and trips at a fixed step, films them and records where every Dart is in every frame. The Python script measures the record, compares two runs (`--against`) and cuts contact sheets, strobes and the clips above. `Logs/DartMotion/run.txt` says what to film; the script's head explains it |
| `ReviewStress.cs`, `ReviewCombatCosts.cs`, `CompareHulls.cs` | Sandbox, in Play Mode | The [stress run](#performance) |
| `ReviewFlight.cs`, then `pack_flight.py` | Showcase, in Play Mode, with the blue Dart (add `--timeout 200`) | Captures the default loop into `Temp/DartFlight` and packs the clip and the comparison |
| `ReviewDrive.ps1`, with `-Loop` for the clip, then `pack_drive.py` | Sandbox, in Play Mode | Captures the drives and jets into `Temp/DartDrive` |
| `ReviewBattlefield.cs`, `ReviewBattlefieldLight.cs`, `ReviewFormations.ps1` with `FormationBoards.ps1`, `check_formations.py` and `pack_overpass.py` | Sandbox, in Play Mode | Staged the comparisons that settled the model's shape, its lighting, and the spacing and heights of formations, into `Temp`. `check_formations.py` needs Shapely |

The packers need Pillow and compare every decoded frame with its Unity source.

### Performance

Play the Sandbox and run these in order in the same session. They take over the running scene: they hide the UI, move the worlds and replace the update with a fixed 1/60 s step. Each case warms up for 48 frames and records 120, with four worlds, two fleets or two battles sharing the visible Darts. Results and captures go to `Recordings/DartStress/Optimized/`.

```powershell
unity command script eval -- --file Art/Darts/ReviewStress.cs --timeout 200
```

```powershell
unity command script eval -- --file Art/Darts/ReviewCombatCosts.cs --timeout 120
```

```powershell
unity command script eval -- --file Art/Darts/CompareHulls.cs --timeout 120
```

The latest times for `FleetLayer.Tick`, median and 95th percentile in milliseconds, in the editor (Unity 7000.0.0b2) on an i5-14600KF and RTX 4080 SUPER, without a Game view and without a frame rate limit:

| Visible Darts | Orbit | Flight | Battle | Losses |
| ---: | ---: | ---: | ---: | ---: |
| 100 | 0.23 / 0.26 | 0.24 / 0.28 | 0.66 / 1.18 | 0.69 / 1.48 |
| 500 | 0.86 / 0.94 | 0.81 / 1.00 | 3.20 / 3.99 | 3.20 / 4.27 |
| 1,000 | 1.70 / 1.89 | 1.54 / 1.93 | 5.54 / 7.72 | 6.49 / 8.10 |
| 2,000 | 3.17 / 3.42 | 2.98 / 3.89 | 11.93 / 15.38 | 13.50 / 15.66 |

- With the wide loops, the wakes and the burning losses, a battle costs a fifth to a third more than before, and a flight half as much. The game draws at most 64 Darts per side at a world and per fleet, unless told otherwise, so a battle of 2,000 is there to compare changes by.
- The median frame allocates nothing. Up to ten frames of a run allocate at most 1 KB, as lists grow.
- **Whole frames** were last measured before the orbits and the flights: two battles with 2,000 visible Darts took 9.4 ms on the main thread and 6.4 ms on the graphics card, at 1920 × 1080 with 8× anti-aliasing, and held 60 frames per second. A standalone build has not been measured.
- Unity's frame timings are sensitive to the machine's load: compare runs made on the same machine, one right after the other.
