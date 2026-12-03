# The Dart's clean look: plan and handoff

A plan for the work that makes the Dart's close-up model look like its concept, carried out one step per session and
picked up from this file. Read it, then `AGENTS.md`, `docs/concept-to-model.md` (skill `/concept-to-model`),
`Art/Darts/README.md`, and the skills named in your step. When your step's gate is passed, update "Where things
stand" and your step's status here in your step's pull request.

## The goal

Make the Dart's close-up model in Unity look like its concept, `Art/Darts/reference/dart-concept-a2-interceptor.png`.
**Shape, proportions and mounts are approved: don't rebuild the geometry.** The author's words: "Where I can see the
biggest difference is the clean look. In the concept there are no jagged or blurred lines, it just feels smooth and
clean." The author allows any graphics technique that gets closer to the concept. They are not a graphics expert, but
they judge side-by-side comparisons well: show pictures, not settings. They check in the Showcase only.

**Codex is welcome** for anything that helps ("Feel free to use Codex to help you, even for generating whatever
would help you"): clean close-up reference sheets of the concept's surfaces, material and lighting references, a
second opinion on shader and lighting choices. Call it as AGENTS.md > Calling Codex says. Normal, height and
roughness maps still come from geometry, never from a generated image.

## Where things stand (2026-12-03)

- **Step 1 is done** and approved by the author ("I can still see some small issues but lets move on"), in pull
  request #67 (branch `claude/dart-clean-look`).
- **Step 2 is done** and approved by the author, once the hull reflected less light, in its pull request (branch
  `claude/dart-paint-light`).
- **Next: step 3**, once step 2's pull request is merged, on a branch of its own from master, its own pull request.
  Each pull request updates the docs its own change touches (`README.md`, `Art/Darts/README.md`,
  `docs/visual-catalog.md` once the Dart's close-up is in the catalog) and this file.
- Work in `C:/Git/squadra` itself, not a worktree: the Unity editor has that folder open. One session at a time,
  since they share the editor and the files.
- Step 1's glare on the wing panels and along the cover's edges (the author's flaws 15 and 18) is tamed by step 2.
  The other small issues the author still saw after step 1 stay accepted: asked during step 2, they chose the glare
  only.
- Still open with the author: lessons from the Dart for `docs/concept-to-model.md` (its bevel, bake, wear and normal
  map rules describe the old approach; see "What step 1 learned"), and new checks for
  `Art/ConceptToModel/gate.py` (triangles facing inward, corner normals leaning far off their face, left/right
  asymmetry). Offered during step 1, not answered yet: ask before step 4.

## What was found before step 1 (measured in the Showcase, 1920×1080, top view)

Items 1 to 4 are fixed by step 1; 5 and 6 by step 2.

1. The bake put dirt into the textures: grime, streaks, darkened panel lines, edge wear, rivet rows and procedural
   seams. At about 540 px they read as grain, smudged lines and white specks.
2. Bevels and grooves baked into the normal map were 1–2 px wide on screen and blurred.
3. No MSAA: silhouettes and facet edges stair-stepped; SMAA only softened them a little.
4. The Key Light's soft shadow on the hull's own lower facets drew a sawtooth edge.
5. **Paint colour:** the hull uses the owner's colour as is (`DartCloseUp.cs`, `_PaintColor`). `Palette.Blue`
   (0x3FA9FF) is a light sky blue made for glowing dots; the concept's paint is deep royal blue. Concept paint:
   median 24,94,228, p10 14,63,147, p90 44,128,248. Unity before step 1: median 59,160,212, p10–p90 only 106–164 in
   green: flat. Concept frame grey median 66,73,84; Unity 76,79,86.
6. **Flat lighting:** in the concept each facet of the spine has its own brightness and the wings shade from light
   to dark; in Unity the paint's spread is under half the concept's.

A simple automatic "deeper paint" rule (saturation up, value ×0.88) was tried on every player colour: blue still
came out azure rather than royal blue, and Neutral turned bluish.

## Steps (one author gate each; stop and wait at each)

### Step 1: clean bake, real edges, clean rendering: DONE (#67)

What it changed, for the later steps:

- **Maps:** clean (white where painted, one value per surface) and no normal map.
- **Edges:** bevelled in the mesh by `finish_low`, `bevel_weights` and `set_normals` in `Art/Darts/build_dart.py`
  (EDGE_ANGLE 20°, EDGE_BEVEL 1.2 mm, LEAN_LIMIT 25°).
- **Smooth length:** the body and the cover follow smooth curves through their stations (`smooth_through`,
  `RING_STEP`), and the nose ledges ease in (`ledge_ease`).
- **Shape changes:** the wing panels are raised plates (the author's choice). The blocks are sunk into the spine
  (`A_BLOCK_BASE`, `slope_y`). The sensor eye sits at the nose tip.
- **Unity:**
  - MSAA 8x, shadows at 4096 with 4 cascades and soft shadows. These are in `UniversalRP.asset`, so they apply to
    every scene.
  - Specular antialiasing in `DartHull.shader`.
  - The engine glow's base colour is the nozzle's dark inside.

### Step 2: paint and light like the concept: DONE

What it changed, for the later steps:

- **Paint:** `DartLook` holds a hull shade per palette colour (`paintShades`): Blue 0x1A5CFF, Red 0xE31F32, Green
  0x20BE4C, Yellow 0xD7C61E, Purple 0x7D32E3, Orange 0xE3711A, Neutral 0x9AA3B5. `DartLook.PaintFor` picks it, and
  any other colour goes through `PaintShade.Deepen` (`Visuals/Rules`, tested in `PaintShadeTests`): more saturated
  and a little darker by how saturated it is, greys left alone. `DartCloseUp` paints the hull with it; the plume's
  edge keeps the owner's colour itself.
- **Material:** `DartHull` has a smoothness scale of its own for the unpainted metal (`_StructureSmoothness`). Paint
  smoothness 0.7 under a full clear coat of smoothness 0.7; metal brightness 0.45 and smoothness 0.7.
- **Lights** (scene and `BuildLights`): a key high from the upper left, a low kicker from the same side, a weak cool
  fill, a rim from behind and a point light off to the upper left that shades the wings across their width; ambient
  (0.04, 0.045, 0.065); the studio reflections at 0.3.
- **Measured** in the top view: paint median 36,103,227, p10 17,39,123, p90 54,116,236 (concept 24,93,227,
  12,56,131, 43,121,248; step 1 about 60,163,215); frame grey 72,76,87 (concept 68,74,84).

Its brief:

Skills: `/concept-to-model`, `unity:urp-postprocessing` if useful.

- **Paint tone, on the Dart only:** keep `Palette` (the battlefield dots need their bright colours). Give the Dart
  look a paint shade per palette colour: Blue = the concept's 0x185EE4, others matched to the same depth, Neutral stays
  grey; a colour picked freely in the Sandbox goes through a rule that deepens saturated colours and leaves greys
  alone. A rule in plain C# goes in `Visuals/Rules` with Edit Mode tests. Show all six player colours and grey.
- **Light and material response:** relight the Showcase so the spine's facets read at distinct brightnesses and the
  wings shade as in the concept; satin paint with thin bright highlights along facet edges; frame graphite near
  66,73,84 with lighter bevelled edges; engine housing dark. Retune `_ClearCoatMask`/`_ClearCoatSmoothness`, paint
  smoothness and `_StructureBrightness` as needed. Lights live in the scene and `SquadraShowcaseBuilder.BuildLights`:
  the builder keeps the scene's lights, so change both. Don't touch the shared Neutral tonemapping or the backdrop.
- Tame the glare carried over from step 1 (wing panels, cover edges).
- Measure the paint's median and p10/p90 spread against the concept's (numbers above).
- **Gate:** concept | step 1 | step 2 sheet, top and three-quarter, and the seven-colour sheet.

### Step 3: the concept's own detail (one or two sessions)

- Number the surface detail the concept shows with `Art/ConceptToModel/part_map.py`: a few faint wing panel seams
  (along the leading edge and one diagonal to the root), single fasteners at panel corners (about 6 per wing panel),
  frame breaks where the frame bends, a few plates on the tail housing, the grilles, the blocks and the hatch. **The
  author corrects the map before anything is drawn.**
- Draw exactly what the corrected map lists, big enough to stay sharp at 540 px (lines at least 1.5–2 px, fasteners
  2–3 px), as geometry or crisp masks where that reads cleaner than a normal map. Keep grooves off thick edges and
  the curved tail armour (that's where the white specks came from).
- Review with `review_board.py`, one round at a time, the author answering by number.

### Step 4: wrap up (end of step 3's session if context allows)

- With the author's yes, update `docs/concept-to-model.md` with what step 1 learned, and add the gate checks.
- The stage 2 specification asks for wear and panel lines; don't rewrite it, just say in the handover that the author
  chose the clean look.

## What step 1 learned

- **Judge at the zoom the player has.** The Showcase's closest view is the model's closest height × 0.15: for the
  Dart a view height of about 0.30. Captures nearer than that show flaws the author can't see.
- **Bevels in the mesh need room.** `bevel_weights` bevels an edge only where both faces leave more than 2.2×
  EDGE_BEVEL; an overlapping bevel folds faces inward, and Unity drops them as dark patches.
- **Normals by smooth groups, not face by face.** Group a vertex's faces across edges that turn by EDGE_ANGLE or
  less and weight by area. Choosing neighbours face by face left steps in the shading along long strips. Round a
  cone's tip, narrow the group (LEAN_LIMIT), or the normals tip over.
- **Straight lines between stations show in reflections.** Each station of a piecewise-linear profile is a crease
  a reflection breaks on; smooth curves and close rings fix it.
- **Parts that meet must meet inside each other.** A part standing just clear of another leaves a slot. A wall at
  its end has bevelled corners that glint as spots. Bury hidden ends deeper than the bevel's width.
- **Booleans and bent faces:** the EXACT boolean misreads large or bent n-gons. Triangulate them before cutting.
  `bmesh.ops.inset_region` needs `use_boundary=True` to inset a face whose edges are the mesh's boundary.
- **Symmetry:** build both sides from one mirrored definition. A convex hull splits a mirrored box's sides into
  triangles differently on each side, so build boxes face by face (`block_solid`). Where a bevel strip lies between
  two materials it takes one of them, not always the same on both sides: keep parts that meet in one material.
  Mirroring the finished mesh was tried and put a step on the centre line at the nose.
- **Check by measuring:** the step 1 session measured seams, normal lean, left/right asymmetry and material
  mismatches with small Blender scripts over the built mesh. Those measurements are what the proposed gate checks
  would automate.

## What step 2 learned

- **The tonemapping eases bright blue down.** The concept's own 0x185EE4 painted as it is came out duller (median
  27,94,205); 0x1A5CFF lands on the concept. Pick a shade by its render, not by its value.
- **No light straight above the model.** In the orthographic top view a light above mirrors on the flat panels as
  one white glare. Local lights stand off to the side.
- **Smooth metal flashes as the model turns.** Bare metal smoother than the paint, with the reflection probe at half,
  looked right from above but drew mirror-white streaks along the frame's edges and the nose's facets on the
  turntable, and the author found the Dart too shiny. Judge reflections on a turntable sweep, not only in the
  presets.
- **Less clear coat washes the paint out.** Lowering `_ClearCoatMask` paled the blue (red channel 42–46); keep the
  coat and lower its smoothness instead.

## Capturing the Showcase

The Showcase scene has the Game view at 1920×1080 ("Squadra 1080p"). In play mode, from `unity command script eval`
(see `docs/agent-unity-automation.md`):

- `Showcase.ShowView(view)` for a preset, or `ShowcaseCamera.Show(view, height)` for a preset at another zoom.
  `ShowView` keeps the paint; `ShowModel` resets it to the palette's blue, which the Dart paints in its shade of
  the concept's royal blue (step 2).
- Set the engine (`Showcase.Engine.Engine = EngineState.Cruising`) and the anti-aliasing (`Showcase.Antialiasing`)
  the same for every capture, wait about 2 s, then `ScreenCapture.CaptureScreenshot`.
- A point of the model from `build_dart.py` at (x, y, z) is at (x, y, −z) in the hull's local space in Unity.
- The Dart is at about x 440–1030, y 355–725 in the top view at its closest zoom; crop there and scale to the
  concept's 40,180–880,700 for sheets.
- Stop play mode afterwards and check `git status --short`. Restore
  `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`, which play mode rewrites.

## Traps met

- A custom URP fragment must pass its feature flags itself (`DartHull` copies URP's Lit fragment; compare with
  `Library/PackageCache/com.unity.render-pipelines.universal*/Shaders/LitForwardPass.hlsl`).
- Change scripts only outside play mode. Diff `.mat` and `.asset` files before committing: an eval that tries a
  setting in play mode writes to them.
- Blender: `blender --background --factory-startup --python Art/Darts/build_dart.py` takes about 1.5 minutes;
  `-- --renders <dir> --no-render` writes the maps elsewhere without replacing the committed files (the determinism
  check).
