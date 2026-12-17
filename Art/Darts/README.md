# Dart art sources

The Dart's art sources: the Blender script, the close-up model it builds, its renders and the references. Unity never imports this folder. The specifications are [stage 1, concept](../../specifications/dart-look-stage-1-concept-spec.md), [stage 2, close-up model](../../specifications/dart-look-stage-2-close-up-model-spec.md) and [stage 3, battlefield](../../specifications/dart-look-stage-3-battlefield-spec.md).

| Path | What it is |
| --- | --- |
| `build_dart.py` | Builds the close-up model of design A, interceptor (stage 2): the stage 1 draft with full detail, its baked maps and the parts the engine states drive. Renders it and exports it for the Dart look, using the shared Blender code in `Art/ConceptToModel/blender_model.py`. |
| `dart_finish.py` | Composes the hull's finish (below) from what the bake gives about each texel of the atlas: the wear, grime, tone and heat, and the markings. `build_dart.py` calls it; it also runs alone, with plain Python, from a bake saved with `--bake-cache`, in under two minutes. |
| `make_markings.py`, `markings.png` | Draws the markings the finish lays on the hull, in the model's own top view (4000 pixels per unit): the hull number, the service and warning stencils, the emblem and the hazard chevrons, in Sora. |
| `make_grain.py` | Makes `DartGrain.png`, a tiling grain (a fine normal grain, a speckle of tone and gloss, a broad mottling) that the hull's shader can project from the model's three axes. A first try for the material's feel; it is off (every grain strength in `DartHull.mat` is 0) until the plan's grain step decides whether it stays. |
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

A run takes about ten minutes, nearly all of it baking the 4096-pixel maps (the surfaces and the normal map about three, the occlusion about four, the light edges about one and a half). After `--`, `--no-render` only saves the `.blend`, the export and the maps; `--renders <dir>` renders into another folder, with the maps in its `textures` folder, without saving the `.blend`, the export or the maps, to look before replacing them; `--compare <dir>` renders only the comparisons with the concept, from the model before its detail, in seconds; `--map-picture` renders only the model's own top view the detail map is drawn on, `renders/detail/model-top.png`; `--bake-cache <file>` also saves what the bake gives the finish, so the finish can be tuned without baking again:

```powershell
python Art/Darts/dart_finish.py <file> <folder>
```

writes the four maps into the folder, as the build would, to look at in Unity before building again. A rerun writes the same maps, byte for byte, and the same model but for the time the FBX records: the bakes run on the CPU with a fixed seed, and the export's object IDs come from their names. A change made by hand in the `.blend` goes back into the script, since the next run overwrites it.

## The export

Every run that saves the `.blend` also writes, into `Assets/Squadra/Visuals/Models/Dart`:

- `Dart.fbx`: the hull, the parts, their plumes, the mount points and the muzzle points under the root, with the names and materials listed below, its edges bevelled in the mesh and its normals as built (each face reads flat and the bevels carry the turn); the normal map carries only the detail map's grooves and screw heads. Unity turns only the root to stand the model up, so the Dart look sets the root's rotation back to none and the hull lies as a Dart lies on the battlefield: nose along +X, left along +Y and top toward the game's camera.
- `Textures/DartBaseColor.png`: the base color in RGB (white where painted, so the owner's paint shows as chosen, with the detail map's lines and screw heads in it) and the **paint mask** in alpha.
- `Textures/DartMask.png`: metallic in R, ambient occlusion in G (a broad bake and a close contact bake, multiplied), the light edges in B and smoothness in A, as URP's Lit reads metallic and smoothness.
- `Textures/DartNormal.png`: the detail's grooves and screw heads as a tangent-space normal map (MikkTSpace, Y up, as Unity computes its tangents), flat everywhere else.
- `Textures/DartFinish.png`: the finish's layers, which the hull's shader lays on in colors of its own, tuned in Unity: the wear in R (down to bare metal), the grime in G, the light stencils in B and the hazard chevrons' yellow in A.

The maps are one 4096-pixel atlas shared by the hull and every part. At the Showcase's closest zoom (a view 0.30 high) the Dart is about 3,600 pixels long on a 1080p screen, and the atlas gives about 1.2 texels to each of them, so lines, screws and grooves stay sharp; the 2048-pixel atlas before it was magnified about 1.7 times there.

Unity imports the model with the Dart look's own materials in place of the ones it names (`Models/Dart/Materials`): `DartHull` (shader `Squadra/DartHull`, URP's Lit reading the maps with the owner's paint laid on where the mask marks it, a clear coat on the paint, and a brightness and a smoothness for the unpainted metal and structure, tuned against the concept in the Showcase's light: a satin graphite metal, rough enough that its edges don't flash white as the Dart turns; then the finish's layers, the paint weathered a little deeper and greyer than fresh, and the engine's bell lit from inside while it burns, by a heat `DartCloseUp` sets each frame on the engine alone). The paint is the Dart look's deeper shade of the owner's color (`DartLook.PaintFor`), not the palette's bright color itself, the glows in URP's Lit and `DartPlume` (shader `Squadra/DartPlume`). The `Dart` prefab beside it carries `DartCloseUp`, the Dart's controls, and `DartLook.asset` holds the whole look (see the README's Showcase section). **Squadra > Build Showcase Scene** makes the materials, the prefab and the look when they are missing (`DartLookAsset`). An FBX records when it was written, so a rerun changes the file even when the model is the same: commit it, and the maps, only when the model changed.

## What the model holds

The stage 1 draft's outline, volumes, part placement and paint areas, built one Blender unit long from the nose tip to the rear corner of the wingtips, nose along +X, top along +Z, the wings' mid-plane at z = 0, under a root empty `Dart`:

- `Hull`, one mesh of five pieces:
  - the body: a faceted fuselage on three levels above the wing roots (a flat top, a steep side, a lower ledge out to the wing), then an upright side and a flat keel; blue above the wing roots where the cover leaves it showing, bare metal beside the cover at the rear and in a strip along the ledge beside the cover all the way to the nose, grey below; flat along the top from the tail to about the guns, then tapering to the needle nose, every level following a smooth curve along the length so a reflection runs along it unbroken; 16 grille slots a side on the grey upper sides of the tail, each running from the grey strip up to the blue cover's edge; the spine thruster's port, cut through the fuselage on its centre line ahead of the hatch, the spine's flat top widening smoothly round it so the port fits; the sensor vent behind the nose, square at the back and pointed at the front, its floor ramping up to nothing;
  - the blue cover: a raised plate on the spine, following its levels a little above them with a stepped edge all round, its width on a smooth curve along the length; from above it starts over the grey tail, widening over the grille slope so the tail grilles meet its edge, widest at the hatch, and narrows along the nose to the tip, with the nose vent cut through it;
  - the wing and nose ledges: a solid grey frame, thick at the root and still thick at the tips, with a top flat out to its edge and a chamfer under the edge all round, whose side wall has a groove along it, and a wing thruster's port cut through each wing and its blue panel; from the gun bays forward the nose ledges ease down, rounded at both ends, to a flat plate running to the nose, just below the barrels;
  - the blue paint panels: plates standing on the grey frame, as in the concept, outlined as the author drew them on the detail map (number 16), their inner edges running under the body, about 2 mm proud beside the body and 1 mm at the tips, each seated in a pocket so no gap shows round its foot (their undersides, hidden in the pockets, are left out);
  - the tail: the boxy grey housing ahead of the engine collar that the blue spine grows out of, the raised grey armour over the tail fins, a band of even width from the fin to the engine, standing tallest beside the engine, and the sensor blade lying in the nose vent.

  The `SensorEye` is a ball at the nose's tip, the needle running out of it.
- Mount points, empties on the hull: `Mount.Engine`, `Mount.Gun.L/R`, `Mount.RetroJet.L/R`, `Mount.Shield`, `Mount.Wing.L/R` (wings or armour; empty in this model), `Mount.Thruster.Wing.L/R` and `Mount.Thruster.Spine` (each at its port's centre, halfway between the hull's top and underside, its +Z along the top). They are the names every Dart look provides (`DartLook.MountNames`).
- `CentreOfMass`, an empty at the model's centre of mass, from the volumes of the hull and the parts with the engine counted solid: about 0.16 behind the middle of the nose-to-wingtip length, on the centre line, so the spine thruster ahead of it pushes about 1.25 times as hard as each wing thruster behind it for a lift. The Dart look fires the thrusters about it.
- Parts, each under its mount and built in the mount's space, so another can take its place, and each set into the hull rather than on it:
  - `Engine`: an armoured collar with eight clamps round a heat-stained bell, the hot glow deep inside at the throat (material `DartEngineGlow`, its brightness set by the engine state); with it its plume, `Engine.Plume`, rooted inside the bell, and the side thrusters' puffs out of the collar's sides, `Engine.Puff.L/R`;
  - `Gun.L/R`: a bullet-shaped rear growing into the fattest part, a ribbed ring, the receiver, a copper band, a sharp cone down to a sleeve, a step and a long thin barrel with two rings, then the muzzle. It grows out of a straight feed pipe that runs back under the nose ledge down a dark bore in the bay's back wall, with a gap round it, so from above the gun's rear disappears under the ledge's edge; it lies cradled in a dark trough turned round its own axis, a little wider than the gun, so the ledge holds it from the wing side and the opening comes out as the concept's teardrop, the body's side being the trough's inner wall; its barrel lies in the open over the flat nose ledge, so it has a clear line of fire;
  - `RetroJet.L/R`: braking thrusters that fire forward to slow the Dart while the main engine is cut (the braking engine state), not for turning: each a pod hung under the nose ledge on a short pylon, with a small nozzle sunk in its open front, its throat glowing while it fires. The pod, its flame (`RetroJet.L/R.Flame`) and a side puff out of its outboard side (`RetroJet.L/R.Puff`) belong to the part, so moving or swapping the mount takes the whole jet;
  - `ShieldEmitter`: the round hatch on the spine, with its ring of eight screws;
  - `Thruster.Wing.L/R` and `Thruster.Spine`: the positioning thrusters, each a liner set into its port, the same on top and underneath: a thin titanium lip flush round the cut, a band of 24 light segments sloping down from it (materials `DartThrusterGlowTop` and `DartThrusterGlowUnder`), 36 fine radial vanes on a shallow floor (`DartThrusterVanesTop` and `DartThrusterVanesUnder`) and an open centre half the port's width across, a plain dark bore between the two floors that space shows through. Each side has its own materials so the Dart look lights only the side that fires. The wing ports are 0.043 across at (−0.29, ±0.14), the spine port 0.051 at x = 0.045, each 20% larger than the concept measured, as the author chose. Each has two jets, `.Jet.Up` and `.Jet.Down`, rooted at the floors and as wide as the open centre.
- The plumes, flames and puffs are soft cones one unit long from their roots along their own +X, turned to stream the way they fire, in material `DartPlume`; the Dart look stretches them to what an engine state asks for and sets how bright they burn. They are hidden in the review renders: the engine states are judged in the Showcase.
- Each gun's muzzle point, `Muzzle.Gun.L/R`: an arrow empty at the barrel tip pointing the way it fires (+X).
- Each gun's charge glow area: the copper band at the front of its receiver, material `DartChargeGlow`, copper while uncharged, its emission the charge value in the Dart look's charge glow color. That pink is a placeholder: per-Dart battles will give shots a look of their own and the charge glow follows it.
- The close-up finish is a working drone's, used but well maintained, after the finish concepts (the stage 2 model's first finish was clean, as its concept is; the author asked for this one later):
  - the edges are bevelled in the mesh itself (`finish_low`): every edge where the surface turns by more than 20° becomes a rounded strip 1.2 mm wide where its faces leave room, and stays sharp elsewhere (the rims of dark cut-outs, narrow faces). Its normals (`set_normals`) make each face read flat and let the bevels carry the turn, so an edge catches the light as a fine crisp line; the normal map carries only the detail's grooves, never the edges;
  - each surface bakes as its own material: paint (white where painted), gunmetal and graphite, and the tempered bronze-to-purple rim on the engine's bell, then the finish (below) over them;
  - the concept's own surface detail, and only that, drawn from above into the maps from the detail map (below): faint seams on the blue panels, lines where the grey frame bends, single screw heads at panel corners. Each line is also a groove 0.5 mm deep and about 2 mm wide, its walls lit on one side and shaded on the other, and each screw head a low dome with a dip for its socket, in the normal map;
  - ambient occlusion from the model itself, as soft shading: the bays, under the ledges, round the ports and the parts. The hull's shader lays it on the base color and on the reflections (half as strongly), not only on the ambient light as URP's Lit does, because the Showcase's light is nearly all direct;
  - light edges: every convex edge sharper than 20° that the light can reach (its outward side clear for 1.5 mm) is a band about 1 mm wide that fades out by 2.4 mm, mask B, which the shader brightens (by 0.8 on bare metal, 0.4 on paint), as worn metal catches the light on its edges.
- The model has about 55,500 vertices in Unity (the hull about 26,800, each gun about 2,900, the engine about 5,000, each positioning thruster about 3,400, half of it in its 72 vanes, the plumes, flames, puffs and jets about 3,500 together), most of them in the bevels and the hull's rings, with its maps in one 4096-pixel atlas: the budget the Showcase's closest view needs. The thrusters and their ports added about 14,500 of them, more than the 10,000 their specification allowed for. The battlefield model, at most 256 vertices, is made in stage 3.
- Materials in Blender: the surfaces are `DartPaint`, `DartGunmetal`, `DartGraphite`, `DartHeatRim`, `DartNozzleInside` and `DartShieldNode` while the model is built and baked, then one `DartHull` reading the maps; besides it `DartSensorEye`, `DartEngineGlow`, `DartChargeGlow`, the four thruster glows and `DartPlume`. The export carries those nine names.

## The finish

`dart_finish.py` composes the finish from the bake: where each texel lies on the model, which way it faces, which surface it is, how occluded it is and how far it is from the nearest open convex edge (the light edges' search, `WEAR_REACH` deep). Every effect is sized for the views the player has: chips and streaks at least 2 mm across, 2 to 3 pixels where Dodge Practice shows the Dart about 400 pixels wide.

- **Tone**: the paint a little uneven from panel to panel and lighter where it faces up. The bare metal worked gunmetal, as the concept paints the frame: uneven in broad patches, brushed in fine streaks along its length, warmed from the gunmetal's blue-grey toward neutral steel and stained a warm brown here and there; its gloss varies with the brushing. Even in tone, it reads as grey plastic. The paint's base color stays at or below white, so the owner's color is never brightened.
- **Heat**: the metal round the engine tempered from straw to blue the nearer the bell, and the collar and the bell's outside in bands of their own over the steel: straw-bronze at the collar's front, then blue, bronze, purple and copper over the collar, bronze, purple and blue down the bell toward the rim, the lip darker bronze. Turned in fine rings round the axis, kept nearly clean, and less metallic than the bare steel, as a film of oxide is: in space, with little round to reflect, the light then shows their colors.
- **Wear** (R): paint chipped down to bare metal along the exposed edges in broken runs, more on the leading edges, about 5% of the model, and a few scuffs and fine scratches on the open panels. A line of wear along every painted edge reads as an outline drawn round each part, the look of a cheap model, so most of an edge keeps its paint. The bare metal's own edges are polished bright by handling, in a thin line broken here and there (on metal a line reads as polish), and faint scratches cross its faces every way.
- **Grime** (G): in the recesses and at the foot of every step, faint streaks back over the top from the nose, faint smudges over the open surfaces, soot behind the bell and round the muzzles, and the paint scorched in rays round each positioning thruster's port. On the bare metal, the dirt lies in patches and spots rather than evenly in every recess: evenly dirty, the frame reads as one flat grey.
- **Markings** (B, A and the base color): `markings.png`, projected from above onto the upward-facing paint and metal. The hull number 07 large on both wings, a stencilled emblem and SQD-07 on the spine, NO STEP and warning triangles, and hazard chevrons beside the engine and the guns. They read from behind, as Dodge Practice shows the Dart. The light stencils are white on dark paints and dark on light ones (the shader picks by the paint's lightness), matte and not metallic; the chevrons' yellow is the shader's, their black is in the base color. Their stripes are 9.5 mm apart: closer, the maps' smaller levels blend them to orange in Dodge Practice.

## The surface detail

The concept's panel seams, frame lines and screws are listed in two part maps, drawn by the author in `Art/ConceptToModel/part_map_editor.py` and drawn out with `part_map.py`:

- `detail-map.json` records what the concept shows, numbered, on the concept itself. It is the reference: the concept is neither symmetric nor quite the model's shape, so its lines don't land on the model.
- `detail-map-model.json` lists what the model draws, on the model's own top view (`renders/detail/model-top.png`, 1600 pixels per unit, the nose's centre line at row 544), mirrored to both sides. Redraw it there after a change of shape, then build.

`build_dart.py` reads the model's map, draws its lines and screw heads into a picture of the top in model units (dark lines, a lighter line beside the ones on grey, screw heads a shade off their surface with a dark rim) and bakes it into the maps from above, on the hull's upward-facing faces only. It draws every line and point of the map: what the model builds as geometry instead (the tail grilles, the thruster ports, the hatch and the blue panels' outline) is only marked there with a ring and a note, nothing drawn. Review the detail in the Showcase at the closest view, not in Blender's renders, which are lit and painted differently from the game.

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
