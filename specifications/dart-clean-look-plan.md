# The Dart's clean look: plan and handoff

A plan for the work that makes the Dart's close-up model look like its concept, carried out one step per session and
picked up from this file. Read it, then `AGENTS.md`, `docs/concept-to-model.md` (skill `/concept-to-model`),
`Art/Darts/README.md`, and the skills named in your step. When your step's gate is passed, update "Where things
stand" and your step's status here in your step's pull request.

## The goal

Make the Dart's close-up model in Unity look like its concept, `Art/Darts/reference/dart-concept-a2-interceptor.png`.
**Shape, proportions and mounts are approved: don't rebuild the geometry.** (Superseded on 2026-12-04: after step 3b
the author decided to rebuild the shape from a new part map of the concept, above all its outline from above. See
"Where things stand".) The author's words: "Where I can see the
biggest difference is the clean look. In the concept there are no jagged or blurred lines, it just feels smooth and
clean." The author allows any graphics technique that gets closer to the concept. They are not a graphics expert, but
they judge side-by-side comparisons well: show pictures, not settings. They check in the Showcase only.

**Codex is welcome** for anything that helps ("Feel free to use Codex to help you, even for generating whatever
would help you"): clean close-up reference sheets of the concept's surfaces, material and lighting references, a
second opinion on shader and lighting choices. Call it as AGENTS.md > Calling Codex says. Normal, height and
roughness maps still come from geometry, never from a generated image.

## Where things stand (2026-12-04)

- **Step 1 is done** and approved by the author ("I can still see some small issues but lets move on"), in pull
  request #67 (branch `claude/dart-clean-look`).
- **Step 2 is done** and approved by the author, once the hull reflected less light, in pull request #68 (branch
  `claude/dart-paint-light`).
- **Step 3 is done** and approved by the author (the tail grilles liked; "land step 3"), in pull request #69
  (branch `claude/dart-detail`).
  - The concept's part map: the author drew it in `Art/ConceptToModel/part_map_editor.py`
    (`Art/Darts/detail-map.json`, drawn to `Art/Darts/renders/detail/detail-map.png`). It records what the concept
    shows.
  - Round 1 (Blender renders) built from it: the blue wing panel redrawn to the author's outline (16), 16 tail
    slots, lines and screws baked into the maps from above. The author's answers: the grilles should meet the blue
    cover, not a painted stripe (12); the grille surround (1) and the fin lines (17) need redrawing; frame lines (8)
    and seams (5) must read differently, as the concept draws them; screws much subtler; judge in Unity, not in
    Blender's renders.
  - Then: the cover reaches down over the grille slope at the tail, its edge slanting outward toward the front, and
    the slots run from the grey strip to it. Lines on grey are a dark line with a light one beside it, on blue a
    faint hairline; screws are a shade off their surface with a dark rim.
  - The concept's shape and symmetry aren't the model's, so the detail comes from a second map drawn on the model's
    own top view (`Art/Darts/detail-map-model.json` on `renders/detail/model-top.png`, which
    `build_dart.py -- --map-picture` renders), started from the concept map's lines and corrected by the author in
    the editor (the grille surround, the fin lines, the frame lines carried out to the wing's edge).
  - Round 2 (Showcase captures at the closest zoom): the wing's top is flat out to its edge, without the chamfer
    that read as a second layer. Lines and screws are a little blurred at the closest zoom (the 2048 atlas is
    magnified about 1.7×), but the bigger gap is the material: the concept reads as hard metal with real grooves,
    ours as plastic. That is step 3b.
- **Step 3b's effects 1 to 3 are done,** on `claude/dart-material`; effects 4 and 5 wait for the rebuilt shape.
  - Effects 1 and 2, soft occlusion and light edges: approved ("I cant see such a big difference between stronger
    edges and occlusion + light edges but it definitely looks better"), at the built strengths.
  - Effect 3, the detail's lines and screws as grooves in a normal map, with the maps at 4096: built and shown. The
    author's answer was about the map, not the grooves: screws placed on lines don't work, the screws on the grey
    plate look odd (drawn half again as large as the blue ones, with a big dark socket, they read as craters), and
    there are too many lines. Not fixed here, since the detail map is redrawn on the rebuilt shape.
  - On the way, the unwrap was found to have left about 2,000 faces of the round parts (the caps and rings of the
    engine, guns, retro jets and hatch) with their UVs at one point; with a normal map, the hatch turned into a dark
    dome. Fixed in `unwrap`, which rewrote the export's UVs.
  - The grain from the first try (`Art/Darts/make_grain.py`, projected in `DartHull.shader`) is in the branch but
    off: every grain strength in `DartHull.mat` is 0. Effect 4 decides on the new shape whether it stays.
  - Both gate checks are in `gate.py`: corner normals leaning far off their face, and left/right symmetry
    (`--mirror y`).
- **Next: a fresh design, after Dart flight** (decided by the author on 2026-12-04, "I am not happy with the
  shape"). Asked about the shape, the author wanted the Dart to move by physics principles: RCS thrusters for
  turning, flips and sidesteps, and a flip and burn on the main engine in place of the retro jets. That is
  [Dart flight](dart-flight-spec.md), specified first. The shape then starts over from `docs/concept-to-model.md`
  phase 1, not phase 3:
  1. A new concept with Codex, a fresh design (the author's choice) around the RCS clusters at the nose and the tail
     and without retro jets.
  2. The shape's brief as a specification of its own. Agreed so far: the outline from above (what bothers the author
     most today), the paint layout from above, the spine's facets in the three-quarter view and the heights from the
     side must follow the approved concept.
  3. The reference pack, then the shape's part map on the new concept, drawn by the author in `part_map_editor.py`
     from an agent's draft, then measuring, a blockout gate and part passes.

  The bake, the shader and the Unity side carry over. Once the shape is approved, the detail map is drawn anew on
  its top view (fewer lines, screws clear of them), then step 3b's effects 4 and 5.
- **The new concept, round 1** (2026-12-05, branch `claude/dart-fresh-concept`). Decided by the author: the concept
  comes now, before Dart flight is implemented (flight still comes before the new shape is modeled); the design is
  fully open, keeping only the agreed Dart rules (unmanned drone, sensor eye at the nose, recessed main engine, two
  fixed nose guns with charge coils, shield node on the spine, the owner's paint over most of the top view, a
  pointed outline at 16 pixels); three directions to pick or mix from, then one refined; the RCS clusters as visible
  pods bolted on, two at the nose and two at the tail, far out for leverage. Codex drew three directions (Lance, a
  wingless spear; Chevron, a thick armoured arrowhead; Hammer, a chunky core with pods on sponsons), each with a
  readability sheet at battlefield sizes. The author liked none of them and asked for one concept a round, without
  the sheets.
- **Round 2:** one concept, `Art/Darts/reference/fresh/dart-concept-f4.png`, briefed as sleek and refined rather
  than chunky: one low faceted wedge tapering to a long nose, compact pods faired into its four corners, slim guns
  beside the nose. Only the images the chosen design relies on get committed.
- **The fresh design is set aside** (2026-12-10): the author dropped concept f4 and kept design A, which gets
  positioning thrusters for Dodge Practice instead ([Dart positioning thrusters](dart-positioning-thrusters-spec.md)):
  see-through ports in place of the wing grilles and the blocks. None of the fresh concepts is committed. Whether
  step 3b's effects 4 and 5 and the redrawn detail map now follow on design A is still open.
- **The hero finish** (2026-12-16, branch `claude/dart-hero-finish`): asked to make the Dart the game's best model up
  close, "more realistic, more scifi like", the author kept the geometry and chose a used but well maintained finish,
  technical stencils with a hull number, and the Dart's own lighting in Dodge Practice and the Showcase, after two
  Codex finish concepts (`Art/Darts/reference/dart-finish-concept-*.png`), without a specification at the author's
  request. It replaces this plan's clean finish: wear, grime, markings and the engine's heat are composed by
  `Art/Darts/dart_finish.py` into a fourth map (see `Art/Darts/README.md` > The finish). From behind, the bell glows
  round a small hot core: the throat's glow is a dimmer cool white, the plume's root a fan shaded like its side, and
  the engine's stream comes in past the bell. The frame is worked gunmetal after the concept's (patchy, brushed, stained, dirty in patches, its edges polished), and the collar banded steel; later the hull's shader rubs it with fine bright scratches every which way, as the finish concepts do, and brightens and polishes its edges. After the author's review, the paint's panels each take a shade of their own and fade greyer where lighter, the panel lines are drawn by the hull's shader from a distance field of the detail map (after Green, 2007), as fine dark gaps with each plate's edge bevelled down to them, crisp at every zoom and no wider than a pixel far off (baked into the 4096 atlas, a line could be no finer than two texels and read as a blurred stripe up close; a pale lip all along every line outlined each panel as a drawing does, and in patches it read as thick); the wing's paint is split into plates as the finish concepts do, with a border strip along each edge, in place of the stage concept's long parallel seams, and the screw heads are drawn by the same shader, steel domes round dark sockets, where baked they blurred into soft dots, and only where the finish concepts put them, about a dozen to a wing (rows down every strip were far too many); the lines stay dark two pixels wide far off, where fading them as much as they are narrower left the plates faint (later thinned to a pixel and a quarter and a lighter dark, after the author found them far more visible than the finish concepts', and the seams carried on across the grey frame to its edge, so the blue no longer reads as a sticker outlined on it; then lighter still, about two thirds of the paint's brightness, near the concepts', with a shallower bevel, which had aliased into stair-stepped lines with dotted light ones beside them, and each panel's shade carried to the line itself, where a jagged band of the middle shade had drawn every groove as a row of stitches), the leading edge's frame is split into bolted plates as the finish concepts draw it, the screws are bolts round dark sockets, the scuffs are rubbed rather than bare, and Dodge Practice's star light, ahead and level, is faint (0.35): brighter, it lit the wings' leading edges as a dotted white line. The blue body, the plainest and largest surface beside the concepts, was then finished on its own (2026-12-21): its sides lit by a stronger fill in the Showcase and Dodge Practice, where only a faint one had reached them, its edges worn pale with chips, a seam and screws low on each side, dirt along it, soot spilled from the spine's thruster, hairline scratches in the paint, and the emblem and SQD-07 dark on the spine and both sides, with SERVICE and an arrow by the hatch. Step 3b's effects 4 and 5 and the redrawn detail map stay open.
- **Noted by the author for later, not planned yet:** none open. (The white reflection along the blue covers' edges
  noted here before was the star light's, fixed by the hero finish; the front blue wing panel goes with the old
  design.)
- Each pull request updates the docs its own change touches (`README.md`, `Art/Darts/README.md`,
  `docs/visual-catalog.md` once the Dart's close-up is in the catalog) and this file.
- Work in `C:/Git/squadra` itself, not a worktree: the Unity editor has that folder open. One session at a time,
  since they share the editor and the files.
- Step 1's glare on the wing panels and along the cover's edges (the author's flaws 15 and 18) is tamed by step 2.
  The other small issues the author still saw after step 1 stay accepted: asked during step 2, they chose the glare
  only.
- **Step 4's lessons are written,** with the author's go-ahead, into `docs/concept-to-model.md` (phases 3, 6, 7 and 8
  and "Lessons from the Dart"), in step 3's pull request. Step 3b adds its own when it is done.
- **Gate checks, decided:** of the three offered in step 1, faces pointing inward is already in the gate
  (`bx_audit.deliverable`), so it's dropped. Kept, as small additions to `Art/ConceptToModel/gate.py` in step 3b's
  pull request, since step 3b reruns the gate anyway (done): a check for normals leaning far off their face (our own
  `set_normals` tipped them over at cone tips in step 1, which shows as smeared shading), and the toolkit's existing
  left/right symmetry check pointed at the model's mirror axis (`bx_audit.audit(symmetry_axis=...)`: y for the Dart,
  where the gate passes none and it checks x).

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
- **Shape changes:** the wing panels are raised plates (the author's choice), later lowered to about 1 mm proud
  beside the body (`A_PANEL_RAISE`): at 2 mm their painted walls outlined every plate in a bright band where lit
  and a dark one in shadow, far heavier than the finish concepts' thin line. The blocks are sunk into the spine
  (`A_BLOCK_BASE`, `slope_y`). The sensor eye sits at the nose tip.
- **Unity:**
  - MSAA 8x, shadows at 4096 with 4 cascades and soft shadows. These are in `UniversalRP.asset`, so they apply to
    every scene.
  - Specular antialiasing in `DartHull.shader`.
  - The engine glow's base colour is the nozzle's dark inside.

### Step 2: paint and light like the concept: DONE (#68)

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

### Step 3: the concept's own detail: DONE

- Number the surface detail the concept shows with `Art/ConceptToModel/part_map.py`: a few faint wing panel seams
  (along the leading edge and one diagonal to the root), single fasteners at panel corners (about 6 per wing panel),
  frame breaks where the frame bends, a few plates on the tail housing, the grilles, the blocks and the hatch. **The
  author corrects the map before anything is drawn.**
- Draw exactly what the corrected map lists, big enough to stay sharp at 540 px (lines at least 1.5–2 px, fasteners
  2–3 px), as geometry or crisp masks where that reads cleaner than a normal map. Keep grooves off thick edges and
  the curved tail armour (that's where the white specks came from).
- Review with `review_board.py`, one round at a time, the author answering by number.

### Step 3b: the material's feel (its own pull request): effects 1 to 3 DONE, 4 and 5 after the new shape

Agreed with the author after step 3's round 2. Side by side with the concept, the Dart looks like plastic. Enlarged,
the concept's realism is at the scale of parts, not of pixels:

1. A light line along every grey plate's edge and the blue plates' outer rims.
2. Soft darkening wherever a part steps down to another: beside the frame, round the grille, under the plates.
3. Grooves with depth: panel lines, the grille's lit lip, its slats, domed screw heads.
4. The paint is an even satin with a soft gradient, no speckle; the grey has a faint speckle and smudges in its gloss.

**How others do it** (researched with the author): painted metal for games is a layered material, as Substance
Painter's painted-metal smart materials build it: ambient occlusion and curvature baked from the mesh, a base paint
or metal at physically plausible values, masks from those bakes (lighter, rougher edges where the surface is convex;
darker, less reflective recesses), gloss that varies across the surface, and panel lines drawn as height that a
normal map carries. The project's `scenario-blender-texturing-shading` skill says the same. Sources:
[Adobe, smart materials and masks](https://helpx.adobe.com/substance-3d-painter/features/smart-materials-and-masks.html),
[Adobe, Metal Edge Wear](https://experienceleague.adobe.com/en/docs/substance-3d-painter/using/effects/generators/metal-edge-wear),
[Adobe, the PBR guide](https://www.adobe.com/learn/substance-3d-designer/web/the-pbr-guide-part-2),
[Creative Bloq, texturing hard surface models](https://www.creativebloq.com/3d/how-texture-hard-surface-models-51620495),
[80.lv, hard surface sci-fi materials](https://80.lv/articles/using-hard-surface-sci-fi-materials-the-right-way),
[Epic, physically based materials](https://dev.epicgames.com/documentation/unreal-engine/physically-based-materials-in-unreal-engine).

Step 1 removed such a bake: it came at too low a resolution and read as grain and specks. **Wear, scratches and
grime are welcome** if they make the Dart look more like the concept and more real. The author: step 1 was rejected
"because it just wasn't looking like the concept", not for having wear. So the test for every effect is the concept
side by side, never a rule against a kind of effect. Build it in `build_dart.py`'s bake (Substance Painter doesn't
fit the scripted, headless pipeline), every effect at least 2 px wide at the closest zoom, biggest effect first, each
judged in the Showcase at the closest zoom, at a normal zoom and on a turntable:

1. Soft occlusion in recesses, in the base color and as weaker reflections.
2. Light edges from the model's convex edges (its bevel strips are those edges).
3. Lines, screws and the grille's lip as grooves: height drawn from the model's detail map, baked into a normal map.
4. Then the grain: keep it on the grey if it still helps, drop it from the paint.
5. Then wear, scratches and grime, as far as they bring it closer to the concept.

Also in this pull request: the two gate checks from step 4 (see "Where things stand").

No new tools or downloads are needed: Blender bakes the occlusion and the normal map, the bevel strips give the
edges, the model's detail map gives the grooves. Scanned textures were discussed and set aside: the plan's rule is
that normal and roughness maps come from the geometry, and AGENTS.md says every visual is made with AI tools (a
scanned texture would need a note in the visual catalog). Ask the author before using one.

Probably at 4096 rather than 2048, which also sharpens the lines and screws.

The first try, committed on `claude/dart-material` and switched off (every strength 0) until effect 4:
`Art/Darts/make_grain.py` makes `DartGrain.png` (a fine normal grain, a speckle of tone and gloss, a broad
mottling), which `DartHull.shader` projects from the model's three axes (`_GrainMap` and its settings). Tuned to the values in the shader, the grey reads a little more like metal at a
normal zoom (median 60,61,69 to 65,67,75; the concept's 68,74,84); the paint shows no difference. Stronger, the grey
looked like hammered stone and the blue like orange peel; a less glossy paint turned pale.

### Step 4: wrap up: lessons DONE (in step 3's pull request), two gate checks move to step 3b

- With the author's yes, update `docs/concept-to-model.md` with what step 1 learned, and add the gate checks.
- Agreed by the author during step 3: next time, start the part map with the author drawing it in
  `part_map_editor.py`, over Codex's concept, every line and point under a named number, instead of an agent's
  traced first draft corrected in words. The agent's draft missed many faint lines, and words can't place them.
- Also from step 3: surface detail is placed on a map drawn on the model's own top view, not on the concept, since a
  concept is neither symmetric nor the model's exact shape; the concept's map is the reference for what to draw.
  Review detail in Unity at the game's closest zoom: Blender's review renders are lit and painted differently from
  the game, which step 2 matched to the concept.
- The stage 2 specification asks for wear and panel lines; don't rewrite it. Step 3 drew the concept's panel lines;
  wear is open to step 3b (the author rejected step 1's bake for not looking like the concept, not for its wear).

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
- **Close-ups at the closest zoom:** `ShowcaseCamera.Show(ShowcaseView.Top, 0.30f)`, then move the Showcase's
  holder of the model ("Showcase Model (made on load, not saved)", the hull's ancestor under the `Showcase`) by
  `hull.TransformPoint((px, py, 0)) - hull.TransformPoint(0)` so the point (px, py) sits where the origin was.
  Step 3's review points: wing (−0.30, 0.17), tail (−0.25, 0.07), wingtip (−0.40, 0.25), blocks (0.05, 0.06);
  three-quarter close-ups at height 0.40 on the wing point; the whole Dart at Top 0.78.
- At Top 0.78 the Showcase frames the model's origin at about x 738, not 747 as at the closest zoom: fit a map
  drawn over a whole-Dart capture to its lines (step 3b's numbered map first came out 6 mm off).
- Before a capture after a shader change, call `ShaderUtil.CompilePass(material, pass, true)` for each pass of the
  model's materials, or the capture catches the cyan placeholder.
- Capture the "before" pictures before changing anything: the author judges before | after | concept boards.
- Stop play mode afterwards and check `git status --short`. Restore
  `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`, which play mode rewrites.

## Traps met

- A custom URP fragment must pass its feature flags itself (`DartHull` copies URP's Lit fragment; compare with
  `Library/PackageCache/com.unity.render-pipelines.universal*/Shaders/LitForwardPass.hlsl`).
- Change scripts only outside play mode. Diff `.mat` and `.asset` files before committing: an eval that tries a
  setting in play mode changes the asset, which the editor writes on its next save.
- A material changed from an eval (`SetFloat`, `SetTexture`) is changed only in the editor's memory until
  `AssetDatabase.SaveAssetIfDirty(material)` (or the editor's next save of the project), so `git status` doesn't
  show it yet.
- `build_dart.py` calls `main()` when imported, with no options, so a quick script that imports it to call one
  function rebuilds the Dart and writes over the committed `.blend`, export, textures and renders. Restore them
  with `git checkout --`, or call it with `-- --renders <scratch dir> --no-render`.
- Blender: `blender --background --factory-startup --python Art/Darts/build_dart.py` takes about 10 minutes since
  the maps are 4096 (it took 1.5 at 2048); it ignores `PYTHONUNBUFFERED`, so to follow its progress run it through a
  script that calls `sys.stdout.reconfigure(line_buffering=True)` and then `runpy.run_path` on it;
  `-- --renders <dir> --no-render` writes the maps elsewhere without replacing the committed files (the determinism
  check).
