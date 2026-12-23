# Squadra Dart look, stage 2 of 3: close-up model

## Problem Statement

After [stage 1](dart-look-stage-1-concept-spec.md) the author has chosen a Dart design, but only as a rough blockout. Training mini-games will show a Dart close up, still in the middle of the screen or moving around it, and upgrades, shields and factions will later change it. The game has no Dart that holds up at that size, no engine that shows what the Dart is doing, and no way to swap a part or a whole look without remodeling.

## Solution

Stage 2 builds the chosen design as a detailed close-up model: realistic hard-surface detail, owner-colored paint, a recessed engine nozzle with a plume in four states, retro jets, banking, named mount points, and guns with muzzle points and a charge glow. It is packaged as one self-contained **Dart look**, ready for the battlefield model of [stage 3](dart-look-stage-3-battlefield-spec.md) and for factions with looks of their own later.

The close-up model is reviewed in the **Dart Showcase**, an authoring scene with its own specification. That specification is in `backlog.md` and must be written and built before this stage starts. Missions and the Sandbox keep drawing today's dot in this stage.

> **Note:** the Dart Showcase is now specified as the **Showcase** in [showcase-spec.md](showcase-spec.md): a 3D view of any model in its list, with the Dart as the first. The author orbits and zooms freely, so "the Showcase's largest view" below means the Dart's starting distance, the training still size: the close-up model's budget is judged there, not at the closest zoom. This stage points the Showcase's Dart entry at its Dart look. The engine states, bank, charge and points are driven through a set of controls in `Visuals` that this stage's Dart look provides, and the Showcase's motion rule is what turns motion into an engine state and a bank.

The Dart this stage builds is the one agreed in [stage 1](dart-look-stage-1-concept-spec.md#the-dart-as-agreed-for-all-three-stages), in the design chosen there.

**Chosen in stage 1:** design A, interceptor, built as the draft in `Art/Darts/drafts/dart-draft-a.blend` by `Art/Darts/build_drafts.py`, with its review renders in `Art/Darts/renders/a/` and the references it was matched against in `Art/Darts/reference/` (see `Art/Darts/README.md`). Designs C and the mix were drafted and set aside. Two details are settled beyond the stage 1 agreement: the retro jets hang in pods under the nose ledges, out of sight from above, and each gun's charge glow area is the copper band at the front of its receiver. Left for this stage: panel lines, fasteners and the segment lines on the wing edges' sides.

## User Stories

1. As the author, I want the chosen Dart built in full detail, so that it looks like believable sci-fi hardware when shown large.
2. As the author, I want the owner's color applied as paint on the main hull panels at runtime, so that one model serves all six player colors, gray and any color picked in the Sandbox.
3. As the author, I want bare metal, dark structure, panel lines, vents and wear around the paint, so that the Dart does not look like a toy up close.
4. As the author, I want a glowing sensor eye at the nose, so that the Dart has a clear front and a sense of watching.
5. As the author, I want the main engine as a recessed nozzle with its glow inside, so that it reads as a thruster, not a lamp.
6. As the author, I want the engine to show four states, so that I can see whether the Dart is pushing, cruising, holding still or braking.
7. As the author, I want the Dart to roll into a turn by a set amount, so that a turn reads from above.
8. As the author, I want the hull, engine, retro jets, guns and shield emitter as separate parts on named mount points, so that upgrades and factions can later swap or add parts.
9. As the author, I want each gun to have a muzzle point and a charge glow I can set from none to full, so that charging, muzzle flashes and shots can later be added without touching the model.
10. As the author, I want every part of the look in one Dart look asset, so that a faction can later get a whole look of its own that behaves the same.
11. As the author, I want the model built by a script I can rerun, so that a change to proportions or detail is repeatable.
12. As the author, I want to judge all of this in the Dart Showcase, so that I review the Dart as it will render in the game, not in Blender.

## Implementation Decisions

### The close-up model

> **Note:** [Dart positioning thrusters](dart-positioning-thrusters-spec.md) replaces the wing vents (the slotted grilles on the blue wing panels) and the two blocks beside the spine: three see-through round ports, one in each wing and a larger one on the spine ahead of the shield hatch, fire up or down to lift, lower and roll the Dart.

- Built from the chosen stage 1 draft by the same Blender 5.3 script, run headless, extended with full detail: bevels, panel seams, vents, fasteners and wear, UVs, and detail maps (normals and ambient occlusion) baked from a high-detail version onto the close-up model. The script, `.blend` files and renders stay in `Art/Darts/`; the exported FBX models and their textures go under `Assets/Squadra/Visuals`, beside the existing Dart material and mesh folders.
- Shown one or a few at a time, so it has no 256-vertex limit. Its budget is set during implementation from what the Showcase's largest view needs: the Dart still in the middle of the screen, as large as a training mini-game shows it. No mini-game shows it closer, and a moving Dart is shown at that size or smaller.
- Lit by the scene's lights in URP, unlike the battlefield model's built-in shading.
- Generated images may be used for concept and detail ideas through the art pipeline in AGENTS.md. Normal, height and roughness maps come only from the model, never from a generated image.

### Paint and materials

- The paint is a mask on the hull: where the mask is set, the owner's color is applied at runtime from the palette, without changing the shared material. Gray is used for neutral.
- The paint covers the main top panels, enough that the owner stays clear when the battlefield model is drawn small.
- The remaining materials are bare gunmetal, dark graphite structure, an emissive cyan sensor eye, the engine's hot interior and the guns' charge glow.

### Guns

> **Note.** [Dart weapons and destruction](dart-weapons-spec.md) uses the muzzle points and charge color on the battlefield before per-Dart battles. The Showcase keeps its manual charge control.

- The guns are fixed and face forward, as agreed in stage 1; the Dart turns to aim.
- Each gun has a named muzzle point at its barrel tip, with the direction it fires. The Dart look lists the muzzle points, so an effect asks the look where a gun fires from instead of guessing an offset per look.
- Each gun's charge glow area is marked in the model and glows by one value from none to full, set at runtime without changing the shared material, like the paint. Its color is its own, not the owner's and not the sensor eye's cyan, so it can match the one shot look that per-Dart battles will give shots. At none the guns look like bare hardware.
- In this stage the Showcase sets the charge value. Charging timing, muzzle flashes, recoil and shots are not part of this stage; per-Dart battles and training mini-games will drive the charge value and add those effects at the muzzle points.

### Engine, retro jets and banking

> **Note:** [Dart flight](dart-flight-spec.md) replaces this section's retro jets, four engine states and banking: the main engine is burning or off, with a heat glow fading after a burn; RCS clusters at the nose and the tail turn, flip, sidestep and settle the Dart; it turns flat; and a trip is planned so the Dart arrives nose-first. Their mount points change with it.

- The engine is a separate part: the nozzle on the hull, and a plume drawn behind it with its own material. The plume is nearly white, with a hint of the owner's color at its edge.
- Four engine states:
  - **Pushing:** a long, bright, flickering plume.
  - **Cruising:** a medium, steady plume.
  - **Holding still:** a short, dim, pulsing glow, with small side thruster puffs now and then.
  - **Braking:** the main plume cut, and the two retro jets beside the nose firing forward.
- A change of state eases over a short time instead of jumping. In this stage the Showcase sets the state; stage 3 sets it from the Darts' motion on the battlefield; per-Dart battles and training mini-games will set it directly.
- Banking is a roll around the Dart's length, at any angle up to a set largest one, so a gentle turn banks only partway; the Showcase sets it in this stage.

### The Dart look

- One self-contained Dart look asset holds the close-up model, a slot for the battlefield model (filled in stage 3), the materials, the engine and retro-jet parts, the named mount points, the muzzle points, the engine state settings and the charge glow settings.
- The mount points are a fixed set of names that every Dart look provides: engine, gun or guns at the nose, shield emitter on the dorsal spine, and wings or armor. One version of each part is made.
- A future faction look plugs into the same behavior because it must provide the same mount points, muzzle points, engine states and charge glow. Choosing a look per player or faction is not part of this stage (see Factions in `backlog.md`).

### Shared parts and their users

- **The palette** (owned by `Visuals`) gives the owner colors. The close-up model only reads it; nothing in it changes.
- **The Dart Showcase** is the close-up model's only user in this stage. It comes from its own specification.
- `FleetStyle`, `DartBatch`, the Dart material and mesh, the missions and the Sandbox are not touched. They change in stage 3.

### Order of work

1. Extend the stage 1 script: detailed hull, parts, UVs, baking, export.
2. Add the Dart look asset with the close-up model, materials, parts, mount points, muzzle points, engine state settings and charge glow settings.
3. Paint mask and owner color at runtime; engine plume and its four states; retro jets; banking; the guns' charge glow.
4. Review in the Dart Showcase with the author and adjust until accepted.

## Testing Decisions

- No match rule changes, so no new Edit Mode tests. The existing tests must still pass, `TypeFileConventionTests` included for any new type.
- In the Dart Showcase, played in the Editor:
  - The Dart reads as a believable unmanned drone up close, from the top, side and three-quarter views, with no seams, gaps or stretched textures.
  - All six player colors and gray look right on the paint, and a color picked in the Showcase follows at once.
  - Each engine state is recognizable on its own from the top, side and three-quarter views, and changes between states ease.
  - Banking to either side reads, and the parts stay attached at every angle.
  - Flying a path across the screen, the Dart banks into its turns and its engine states follow its motion, reading as well as when it holds still.
  - Every mount point sits where the design puts it, and every muzzle point sits at its barrel tip pointing forward, at every bank angle.
  - The charge glow rises smoothly from none to full on both guns, reads apart from the sensor eye and the engine, and leaves the paint untouched.
- Rerunning the Blender script reproduces the same exported models and textures.

## Out of Scope

- The battlefield model, its size, and any change to missions, the Sandbox, `FleetStyle`, the catalog or README (stage 3).
- The Dart Showcase scene itself, with its own specification.
- Upgrade rules or parts beyond one version of each; shields; choosing a look per faction; per-Dart battles with their charging timing, muzzle flashes, recoil and shots; engine sounds. Each is in `backlog.md`.

## Assumptions to Validate

- That the engine states, banking and charge glow can be driven by a few settings on the Dart look that stage 3, per-Dart battles and training mini-games reuse unchanged.
- That one paint mask can keep all six player colors and gray readable under the Showcase's lighting and the game's bloom.
- The close-up model's vertex and texture budget, set from the Showcase's largest view.
