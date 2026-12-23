# Squadra Dart look, stage 1 of 3: concept

## Problem Statement

The Dart is the heart of Squadra, and today it is a round glowing dot a few pixels across. It shows no facing, no engine and no sense of being a machine. The game is heading toward Darts that fly, turn, bank, fight several enemies at once and carry shields and upgrades, and toward training mini-games that show a Dart close up, still in the middle of the screen or moving around it. A dot cannot carry any of that, and a detailed model built without first agreeing on its outline would risk the wrong shape for months of later work.

The author has no agreed design to judge. Concept images exist (see References), but generated images are not consistent between views and are never true top or side views, so they cannot settle proportions or prove the outline reads at gameplay size.

## Solution

Stage 1 turns the agreed direction into three rough Blender drafts (blockouts) of the Dart and renders them, so the author can pick one design, or a mix, before any detailed model is built. Nothing in the game changes in this stage.

The three drafts follow the concept references:

1. **A, interceptor:** a swept delta wing with a raised spine and a notched tail, one solid painted shape.
2. **C, frame:** a pointed core with two forward-swept outrigger blades on struts, the blade tips and the nose forming one arrowhead with narrow gaps.
3. **Mix:** A's solid delta body with C's separate forward-swept blades.

Each draft is reviewed from Blender renders: close up, and at battlefield size beside today's dot and a planet.

This is the first of three stages. [Stage 2](dart-look-stage-2-close-up-model-spec.md) builds the chosen design as a detailed close-up model, after the Dart Showcase exists; [stage 3](dart-look-stage-3-battlefield-spec.md) builds the battlefield model and puts it in missions and the Sandbox, sized for the zoomable camera that [camera zoom](camera-zoom-spec.md) added.

### The Dart, as agreed for all three stages

> **Note.** [Dart weapons and destruction](dart-weapons-spec.md) brings the fixed guns' battlefield effects forward from per-Dart battles. The gun design stays the same.

> **Note:** [Dart flight](dart-flight-spec.md) replaces the retro jets and banking below: the Dart brakes by flipping tail-first on its main engine, turns, flips and sidesteps on RCS clusters at the nose and the tail, and turns flat. The Dart also gets a fresh design around those thrusters, specified on its own.

- **What it is:** an unmanned drone. No cockpit, canopy or pilot. Planets build one every second and fleets of hundreds are lost in battle, which suits a machine.
- **Style:** realistic hard-surface sci-fi: believable as hardware when shown large in a training screen, still a clear pointed shape at battlefield size. An original design that resembles no ship from an existing film, game or franchise.
- **Outline:** reads as "a pointed thing heading that way" even when only a few pixels long.
- **Nose:** one sensor eye at the tip, glowing softly. It also shows which way the Dart faces. Two small retro jets beside the nose point forward, for braking.
- **Tail:** one main engine as a recessed nozzle (a bell set into the tail, dark heat-stained rim, cooling fins) with the hot glow deep inside it, not a flat glowing disc.
- **Player color:** the owner's color is the paint on the main hull panels and covers most of the top view, so the owner is clear at a glance. The rest is bare gunmetal and dark structure with panel lines and vents. Neutral guards are the same Dart with gray paint. The paint must work for all six player colors (blue, red, green, yellow, purple, orange) and gray.
- **Separate parts:** the hull, the engine (nozzle and plume) and the retro jets are separate parts, so either can change with an upgrade without remodeling the hull. A shield will later be another separate part drawn around the hull.
- **Mount points:** the hull has named mount points for the engine, one or two small guns at the nose, a shield emitter on the dorsal spine, and wings or armor. One version of each part is made; the mount points let upgrades or factions swap and add parts later.
- **Guns:** fixed and facing forward, so the whole Dart turns to aim; there are no turrets and no pivots. Each gun has a named **muzzle point** at its barrel tip, with the direction it fires, where a shot, a muzzle flash or a charge glow starts. Each gun also has a **charge glow area** (coils or a capacitor band along the barrel), separate from the sensor eye and the engine, whose brightness the game sets while it runs, so the guns can visibly charge before firing. The guns, their muzzle points and their charge glow are made ready for shooting effects; the effects themselves come with per-Dart battles (see `backlog.md`).
- **Two models of one design:** a detailed close-up model (stage 2) and a battlefield model of at most 256 vertices (stage 3). They share the outline, proportions, paint layout, parts, mount points and muzzle points.
- **Banking:** the Dart rolls into turns, so a turn reads as a turn from the top-down camera. The drafts must show how each outline changes when rolled.

## User Stories

1. As the author, I want three rough drafts of the Dart in Blender, so that I can choose a design from real 3D shapes instead of generated pictures.
2. As the author, I want each draft rendered close up in a three-quarter and a side view, so that I can judge whether it looks like believable sci-fi hardware.
3. As the author, I want each draft rendered from straight above at battlefield size, so that I can see whether its outline still reads as a pointed Dart at a few pixels.
4. As the author, I want the battlefield-size renders in all six player colors and gray, beside today's dot and a planet, so that I can check that the owner is clear at a glance and compare with what the game shows now.
5. As the author, I want each draft rendered rolled into a turn, so that I can see whether banking reads from above.
6. As the author, I want the drafts to show the sensor eye, recessed nozzle, retro jets, gun mounts and shield-emitter node in place, so that I judge the full design, not only the outline.
7. As the author, I want each draft to mark where its guns fire from and where they glow when charging, so that shooting effects added later start from the right place without a remodel.
8. As the author, I want to pick one draft or ask for a mix, so that stage 2 starts from a design I agreed to.
9. As the author, I want the drafts made by a script I can rerun, so that a requested change to proportions is quick and repeatable.
10. As a player, I want the chosen Dart to be an original design, so that it feels like Squadra's own unit.

## Implementation Decisions

### Drafts

- Three drafts: A (interceptor), C (frame) and the mix, following the references below and the agreed Dart above. A draft is a blockout: correct outline, proportions, part placement and paint areas, with flat paint and metal colors. No panel detail, textures or baking.
- Each draft already separates the hull, engine and retro jets and marks the mount points, the muzzle points and the guns' charge glow areas, so the chosen draft carries straight into stage 2.
- The drafts stay out of the game: no Unity asset, scene or style changes in this stage.

### How the drafts are made

- A Python script for **Blender 5.3** builds every draft and its renders. Blender runs headless (`--background --factory-startup`), so the result does not depend on the add-ons installed on a machine. Blender is never opened by hand for this, and nothing depends on a Blender MCP connection.
- The script, any `.blend` files and the renders live in `Art/Darts/`, outside `Assets`, so Unity never imports them. `.blend` files and renders go through Git LFS, as `.gitattributes` already sets up.
- A change made by hand in a `.blend` file goes back into the script.

### Renders for the review

- Per draft: a close-up three-quarter view and a side view, lit like a studio over a dark background; a top view at gameplay size (about 16 to 24 pixels long, matching the camera's starting view, 10 units high at 1080p) in the six player colors and gray; and a top view rolled into a turn.
- One comparison picture per draft at gameplay size with today's dot and a planet, made by placing the draft's top-view render beside a Sandbox capture at the same scale. The Sandbox scene itself is not changed or saved.
- These gameplay-size renders replace the readability sheets in the references, whose smallest Darts came out about twice as large as requested.

### References

The concept references were generated with Codex and are kept in `Art/Darts/reference/`. They are references only: they set the direction, they are never textures or traced, and they never ship.

- `dart-concept-a2-interceptor.png`: design A, top view and three-quarter view.
- `dart-concept-c2-frame.png`: design C, top view and three-quarter view.
- `dart-scale-a2.png`, `dart-scale-c2.png`: each design from above in the six player colors and gray, at decreasing sizes.

What the references showed, and what the drafts must keep or fix:

- A carries the most color at small sizes because it is one solid painted shape; its outline is an unmistakable arrowhead.
- C has the more distinctive outline, a forked arrow, and its separate blades would make banking striking; its metal core takes up some of the color.
- Both stay recognizable at their smallest size, and gray neutral stands apart. Yellow and orange come close at the smallest size; that is a question for the player colors, not the Dart, and is recorded under Assumptions to Validate.
- In the first round all designs had an engine that looked like a headlamp facing backward. The revised images fixed it with a recessed nozzle, which the drafts follow.
- In A, the pods beside the nose could be read as guns or as retro jets. The drafts make the two clearly different: guns as thin barrels, retro jets as small forward-facing nozzles.

### Shared parts and their users

None. The drafts and renders live in `Art/Darts/` and touch nothing in `Assets`.

### Order of work

1. Write the Blender script with the shared Dart parts (nozzle, sensor eye, retro jets, guns with their muzzle points and charge glow areas, shield-emitter node, mount point markers) and the three draft outlines.
2. Render the close-up, top, banked and color views, and make the comparison pictures with the Sandbox capture.
3. Review with the author; adjust the script and render again until a draft, or a mix, is chosen.
4. Record the choice and its renders in this folder's stage 2 specification before stage 2 starts.

## Testing Decisions

No game behavior changes, so there are no tests. The review is visual:

- At gameplay size, each draft's outline reads as pointed with a clear heading, the paint dominates, and the six player colors and gray are told apart, apart from the yellow and orange question below.
- Close up, each draft reads as a believable unmanned drone, with the sensor eye, nozzle, retro jets, guns and shield node where the agreed Dart puts them.
- Each gun's muzzle point sits at its barrel tip and points forward, and its charge glow area is clearly apart from the sensor eye and the engine.
- Rolled into a turn, each outline visibly changes from above.
- Rerunning the script reproduces the same drafts and renders.

## Out of Scope

- Any change to the game: Unity assets, scenes, styles, the catalog, the Dart's size or its drawing.
- The detailed close-up model, textures, baking and the engine plume and its states (stage 2).
- The battlefield model, banking and engine states in missions and the Sandbox (stage 3).
- The Dart Showcase scene, Dart progression (training, upgrades and shields), per-Dart battles with their shooting effects (charging, muzzle flash, shots), factions, and the sound review with engine sounds. Each is in `backlog.md`.

## Assumptions to Validate

- That about 16 to 24 pixels is the right gameplay length for the starting view. Camera zoom keeps the starting view 10 units high at 16:9 and adds a closest zoom 3.5 units high; stage 3 sets the final size against both.
- That yellow and orange stay apart at the smallest sizes. If not, the player colors may need adjusting, in a change of their own.
- That a Python script in headless Blender 5.3 can produce the renders this stage needs, including the banked view, without opening Blender.
