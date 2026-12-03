# From a concept image to a Blender model

How an agent turns an approved concept image into a model built by a headless Blender script, with the author reviewing at a few fixed points instead of chasing details round after round. [AGENTS.md](../AGENTS.md) > Art pipeline says where a look's files live and how to call Codex; this page is the order of work, the review gates and the tools. The Dart (`Art/Darts/`, design A) was the first look built this way; its script, `build_dart.py`, is the worked example.

Each phase ends with something the author reviews. Don't start the next phase before they answer. Before each review, run the delivery gate (`gate.py`, under Tools) and look at its sheets yourself: the author should never be the one to find a hole, a smear or a part floating free.

The skill `/concept-to-model` conducts this procedure, and the craft of each phase comes from the Blender skills it calls (`scenario-blender-expert`, `-hard-surface`, `-uv-baking`, `-texturing-shading`, `-export`); its table says which phase loads which. Where they and this page differ, this page wins.

## 1. The brief

The author gives, in the look's specification or in chat:

- **Concept:** the approved image or images, and which view counts most.
- **Size:** how large the model is drawn on screen (in pixels), and the closest it is ever seen.
- **Parts:** each part and what it does ("retro jets: brake, firing forward"), and which must be separate so they can be swapped (each one goes on a named mount point).
- **Must match vs free:** what must look exactly like the concept, and where the agent may interpret.
- **Colors:** which areas take the owner's paint, which are bare metal or dark structure, what glows.
- **Limits:** vertex budget, what is left for a later stage (panel lines, wear, textures).

What the brief leaves open, the part map (phase 3) asks about.

## 2. The reference pack

A concept usually shows only one or two views, and a model built from them comes out flat and guessed. Before modeling, have Codex draw what is missing, attaching the concept (and earlier sheets) and saying "copy, don't redesign":

- a **turnaround**: top, side, front and rear, orthographic, aligned, flat lighting;
- **cross-sections** and the **underside**;
- one **detail sheet per part**, with a close three-quarter view, orthographic views and a cross-section that shows **how the part joins** its neighbors.

Run several sheets at once (one `codex exec` per sheet, in the background) and copy them from `%USERPROFILE%\.codex\generated_images\` as AGENTS.md says.

Generated sheets disagree with each other in scale. Take **sizes** from the approved concept only (measured, phase 4), **heights** from the turnaround after checking its scale against a feature the concept also shows, and only **shapes, volumes and joints** from the detail sheets. Commit the sheets the model relies on to `Art/<topic>/reference/`.

## 3. The part map (gate)

Number every feature on the concept with `part_map.py`, each with one line: what it is, what it does, how it joins its neighbors, and whether it belongs to the hull or is a separate part. Mark what you are unsure of with a question. The author corrects the map, in words by number or by drawing in `part_map_editor.py` where lines are faint or many; record the result in `Art/<topic>/README.md`.

Joints are features too: on the Dart, most late fixes were about how a part meets the hull (the guns' feed pipes, the blocks on the spine's ledge, the cover over the spine), not about the parts themselves.

## 4. Measuring

- `crop.py` to look closely at any detail.
- `measure.py` for the outline and the paint areas from above, row by row, in model units (`--origin` at the nose, `--scale` in pixels per unit).
- **Measure widths across both edges** and halve them; don't measure one side from an assumed centre line. A concept can be drawn very slightly tilted: the Dart's nose sat 6 pixels above the line between its wingtips, and measuring the top half from that line made the whole nose up to 0.009 too wide on each side until `silhouette.py` caught it.
- `solve_camera.py` for every view that is not straight from above: from five or more landmarks it finds the camera, so the model can be rendered from exactly the concept's view.

## 5. The blockout (gate)

The script builds the whole silhouette, the volumes and the paint layout, with every part already a separate object on its mount point. It also renders the comparisons with the concept (the Dart's `compare_with_concept`: concept above model from above, a 50/50 overlay, the solved three-quarter camera, and the turnaround's side and front for heights).

- `silhouette.py --stacked` on the comparison from above: aim for an overlap of about 0.90 and bands within about 10%.
- Look at the comparisons in a scratch folder first (the look script's `--renders <dir>` or `--compare <dir>`). Replace the committed review renders, and show them to the author, only once they match.
- Run `gate.py` on the saved `.blend` and read `review.png` (silhouette, matcap and wire from five sides): the forms read without materials, and nothing floats.

## 6. Part passes (one gate per round)

Model each part against its detail sheet. Each round, send the author one `review_board.py` sheet: a row per numbered feature you changed, the concept's crop beside the model's. The author answers by number. Joints get rows of their own.

- **Edges catch the light** (`scenario-blender-hard-surface`): cut first, bevel after, normals last. A small bevel at 30° with Harden Normals after every cut, so no edge is perfectly sharp; normals weighted by face area, so flat faces read flat. On a model shown large, real bevels on the exported mesh beat bevels baked into the normal map: they stay crisp and do not shimmer at a distance.
- **Every groove, wall or step is wider than twice the bevel,** or the bevel shrinks across the whole part. Keep a cutter clearly away from an edge or exactly on it.
- **Before each round:** `gate.py --closeups <the parts you changed>`. In the close-ups with back faces hidden, a face pointing inward shows as magenta: Blender's renders draw both sides of a face and hide it, Unity draws only the front.

## 7. Close-up detail and maps

A model shown large gets its small surface detail in maps baked by the same script, and its edges and larger forms in geometry (phase 6). The Dart's stage 2, `build_dart.py`, is the worked example of the maps.

- **Design the detail from the concept, not from a rule.** Number every panel seam, fastener group, vent and hatch the concept shows, as in phase 3, and let the author correct the map before drawing any of it. A concept's detail is sparse and grouped (fasteners at panel corners, calm areas between busy ones); evenly repeated rows of fasteners read as noise. A Codex detail sheet of a surface, copied from the concept, helps where the concept is too small to read.
- **Size the detail for the closest view the game shows,** in pixels: the Dart's panel lines are about a pixel and a half wide and its fasteners two pixels across when it is 540 pixels long. Detail drawn for Blender's close renders vanishes in the game, and detail finer than a pixel or two shimmers.
- **Panel lines and fasteners as a height map** drawn in numpy, seen from above in the model's own units, one channel per part of the hull, chosen per face by an integer face attribute. A line drawn across a vertical wall's footprint runs down the wall, which gives the segment lines on edges' sides for free.
- **Bake from a high-detail copy:** the same mesh with a bevel modifier (harden normals) and the height map as bump gives the normal map; the base color, metallic, roughness and paint mask are emission bakes of the surfaces' own shading (grime, streaks, edge wear from Cycles' Bevel node); occlusion is an AO bake of the model itself. One atlas for every mesh, unwrapped together.
- **Triangulate and split the low mesh at sharp edges before unwrapping,** export normals without tangents, and let Unity compute MikkTSpace tangents: Unity and the bake then agree and the normal map fits.
- **Faces nobody sees** (a panel's underside in its pocket) are removed after the cuts, so they take no room in the atlas.
- **Padding and seams** (`scenario-blender-uv-baking`): islands at least res/128 apart (16 pixels at 2048), every hard edge a seam, unique UVs wherever baked lighting differs.
- **Wear and dirt from baked maps** (`scenario-blender-texturing-shading`): drive edge wear from curvature derived from the baked normal map and dirt from the baked occlusion, through masks with contrast. Cycles' Bevel and AO nodes are noisy, and thresholding them gives specks.
- Use the CPU and a fixed seed for the bakes, so a rerun writes the same maps.

## 8. Assembly and handover

- **The gate passes:** `gate.py` prints `GATE PASS`, or every remaining warning is explained in the handover.
- **The export reaches Unity as built** (`scenario-blender-export`): scale, axes, materials by name, normals kept; then the model in the Showcase, in Unity's own renderer, from every preset.
- The full review set (close-ups, the labeled parts view with mount and muzzle points, gameplay sizes in every player color, the comparison with the game), the look's README, and the pull request as AGENTS.md describes.

## Giving feedback (for the author)

- **By number:** "3: thinner", "7: should be gray, ending at 3". One line per feature.
- **What and which way,** not how: "too flat", "connected to the hull from the wing side". The agent finds how.
- **A picture** when words don't cover it: a crop or a screenshot with a circle.

## Lessons from the Dart

- **Booleans:** use Blender's exact solver with `use_self` when cutters overlap one another. Carve only the piece a cut belongs to; a gun bay cut through the body ate the fuselage's side. Anything that must not be carved (a blade lying in a vent) goes in a piece added after the cuts.
- **A part that moves with its mount must be built in that part.** The retro jets' pods were built into the hull, so moving the mount moved only the nozzle.
- **Check heights with a raycast** when something pokes through a surface; a `bmesh` inset collapses at sharp tips, so the surface may not be where its formula says.
- **A shell over another surface** (the Dart's raised blue cover) has to follow that surface's creases exactly, or the surface pokes through it. A body lofted through sections runs straight between them, so where it has to follow a curve (the Dart's shoulder where the nose ledges ease down), give it sections close together there; otherwise the shell, computed on the curve, and the body, straight between sections, part company.
- **Paint by facet,** not by how steep a face is, so each level keeps its color.
- **A turned profile faces outward only when it runs toward +X** (`Part.lathe`). The Dart's engine was turned from its front to its rim, so its collar and bell faced inward: Blender's renders showed them, and Unity, drawing only front faces, showed through them. `gate.py`'s close-ups with back faces hidden catch it.
- **Reruns must reproduce the files:** a `bmesh` UV sphere came out slightly different on each run and reshuffled the whole UV atlas (the eye is now turned like the other round parts), and Blender's FBX exporter takes object IDs from Python's per-run string hash (`stable_fbx_ids` in `build_dart.py`). Compare two runs' maps byte for byte before trusting a bake.
- **Two surfaces in one plane flicker in Unity.** The gate found the Dart's tail armour measured flush with the wing's edge, the body's tail cap on the wing root, the eye's facets in the plane of the nose's sides, and vent faces cut into both the body and the cover where the cover dips into the body. Stand a part a little proud of the edge it follows (the armour, by 0.8 mm), start a piece just off another's face, turn a round part half a facet, and drop from one piece the faces another already has. After the cuts, weld, dissolve faces of no area and remove faces made twice (`clean` in `build_dart.py`).
- **Windows briefly locks new PNGs** (a viewer or an indexer): write under a temporary name and move into place, retrying.
- **Python reads Windows paths** (`C:/...`), not Git Bash's `/c/...`.

## Tools

In `Art/ConceptToModel/`, run with plain Python (`python -m pip install pillow numpy`); each script's `--help` gives its options and file formats.

| Script | What it does |
| --- | --- |
| `crop.py` | Crops regions and enlarges them pixel for pixel. |
| `measure.py` | Measures the object or one paint color row by row or column by column, in pixels and model units; can save the mask. |
| `part_map.py` | Draws the numbered part map with its legend: spots, lines (seams, breaks) and sets of points (fasteners), mirrored across the centre line. |
| `part_map_editor.py` | Opens a part map in the browser, where the author draws or corrects it number by number (lines, points, where each ring sits) over the concept and saves it back to the same file. |
| `review_board.py` | Lays the concept's and the model's crops side by side per numbered feature. |
| `silhouette.py` | Overlap and band-by-band width of the model against the concept, with an overlay picture. |
| `solve_camera.py` | Finds the camera a concept view was drawn from, from landmarks. |
| `gate.py` | Run in Blender on a look's saved `.blend`: the delivery gate (`bx_audit.deliverable`, game profile: floating parts, parts inside out, z-fighting, duplicate faces, unapplied scale, missing UVs) and the review sheets, with back faces hidden as Unity draws them and close-ups of named parts. Its docstring gives the command. |

The Blender side is `blender_model.py`, imported by each look's script running in Blender: colors and materials, shape building (`Part`: convex hulls, boxes, turned profiles, spheres), boolean cuts (`carve`), joining a hull's pieces, scenes, lights and cameras, rendering and saving pictures, and `compare_with_concept`. `Art/Darts/build_dart.py` shows how a look uses it; what only one look needs stays in that look's script.

### The Blender skills

`.claude/skills/scenario-blender-expert`, `-hard-surface`, `-uv-baking`, `-texturing-shading` and `-export` are copied, with the fixes below, from [scenario-labs/skills](https://github.com/scenario-labs/skills) (commit `0a105d2`, 30 November 2026) under the MIT license, kept in `LICENSE.scenario-labs` beside each. Each brings its stance and gates in `SKILL.md`, tested procedures and a critique rubric in `references/`, and a toolkit in `scripts/` that uses only Blender, bmesh and numpy (the export skill also starts Blender again to re-import what it wrote). They target Blender 5.2.1 and a metric, real-size scene; "How they fit Squadra" in `/concept-to-model` says how to use them here.

To update them, read the new versions' scripts first (AGENTS.md), then copy the five folders over the old ones with the new license, change the commit here, and rerun `gate.py` on the Dart to check the toolkit still loads. Don't edit them in place: what Squadra needs goes on this page, in the skill or in `Art/ConceptToModel/`. The exception is a bug in their scripts: fix it in the copy with a comment naming the upstream issue, report it upstream, and list it here, so an update can drop the fix once upstream has it. Fixed here:

- `scenario-blender-export/scripts/bx_export.py`, `_pack_unsaved_images`: an FBX export with embedded textures wrote the old pixels of a packed image edited after packing ([scenario-labs/skills#473](https://github.com/scenario-labs/skills/issues/473)), and every copy it made came out black, because setting the color space after the pixels regenerates a new image in Blender 5.3 ([reported in the same issue](https://github.com/scenario-labs/skills/issues/473#issuecomment-7346085151)).
- `scenario-blender-hard-surface/scripts/bx_hardsurface.py`, `review`: failed on every call with a `TypeError`, because its stand-in for `bx_review._set_mode` dropped the `culling` argument ([scenario-labs/skills#475](https://github.com/scenario-labs/skills/issues/475)).
- `scenario-blender-uv-baking/scripts/bx_uvbake.py`, `bake_high_to_low`: the adaptive bake failed with a `TypeError` when `maps` listed `NORMAL` after another map ([scenario-labs/skills#474](https://github.com/scenario-labs/skills/issues/474)); `bake_id`: colored each material from Python's `hash()` of its name, which changes from one run to the next, so every rebuild baked a different ID map ([scenario-labs/skills#476](https://github.com/scenario-labs/skills/issues/476)); `hookup_maps` and `bake_review`: their AO preview addressed the Mix node's sockets by name, which has one of each per data type, so they now pick the enabled one ([scenario-labs/skills#477](https://github.com/scenario-labs/skills/issues/477); works either way in Blender 5.3, where a name lookup returns the enabled socket and an identifier such as `A_Color` is not a key).
