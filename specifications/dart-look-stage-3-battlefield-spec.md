# Squadra Dart look, stage 3 of 3: battlefield

## Problem Statement

Missions and the Sandbox still draw every Dart as a round dot with trailing dots behind it in flight. After [stage 2](dart-look-stage-2-close-up-model-spec.md) the Dart has a real design with an engine that shows what it is doing, but the player never sees it: the battlefield shows no facing beyond the dots' movement, no banking, no engine and no difference between a launch, a cruise and an arrival.

## Solution

Stage 3 builds the battlefield model of the same design and makes it the game's Dart. Every drawn Dart, stationed, travelling or fighting, in every mission and the Sandbox, is the drone in its owner's paint. It banks into turns, and its engine plume shows whether it is pushing, cruising, holding still or braking, following the motion the game already has. The plume replaces the trail dots. The Dart grows to a size where all of this reads, tuned against the zoomable camera. The round dot is removed.

The Dart's size depends on the starting view and closest zoom that [camera zoom](camera-zoom-spec.md) added, so it is tuned against them. The battle choreography, the count rules and how many Darts are drawn stay as they are.

The Dart this stage brings to the battlefield is the one agreed in [stage 1](dart-look-stage-1-concept-spec.md#the-dart-as-agreed-for-all-three-stages) and built in stage 2.

## User Stories

1. As a player, I want every Dart to look like a small drone in its owner's paint, so that fleets look like fleets of machines, not dots.
2. As a player, I want to tell every player's Darts apart by their paint, and neutral guards by their gray, so that ownership stays clear at a glance.
3. As a player, I want Darts to bank into turns, orbiting ones included, so that their motion looks like flight.
4. As a player, I want launching Darts to push hard, travelling and orbiting ones to cruise, arriving ones to brake, and Darts in a battle front to hold still, so that I can read what a fleet is doing from its engines.
5. As a player, I want a travelling fleet to show only its engine plumes, without trailing dots, so that a swarm stays clean.
6. As a player, I want the Dart large enough to read its shape in the starting view, so that the new look is not lost at a few pixels.
7. As a player, I want the Dart to look good at the closest zoom, so that zooming into a battle rewards me.
8. As a player, I want formations, orbit lanes and battle fronts to grow with the Dart, so that Darts never overlap into a blur.
9. As a player, I want battles, shots, explosions and counts to work as before, so that only the look changes.
10. As a Sandbox user, I want a player color I pick to reach the paint and plumes of that player's Darts at once, so that recoloring works as it does now.
11. As a visual author, I want `FleetStyle` to point to one Dart look, so that I change the battlefield Dart in one place, the same for missions and the Sandbox.
12. As a visual author, I want a missing or unusable Dart look to be reported as an error, so that the game never silently falls back to a look from code.
13. As a visual author, I want the catalog's `dart` entry to show the new look from the game's renderer, so that the catalog stays the record of what ships.

## Implementation Decisions

### The battlefield model

- Built by the same Blender script from the same design as the close-up model: the same outline, proportions, paint areas and parts, reduced to at most 256 vertices, the hull's existing limit. A mount point gets its part on the battlefield model only where the part changes the outline.
- The battlefield model keeps the guns' charge glow area marked in its mesh and keeps the muzzle points, even though nothing on the battlefield uses them in this stage. A later charge glow across a whole fleet is then a change to the Dart shader and `DartBatch`, not a new model.
- It fills the battlefield slot of the stage 2 Dart look. The close-up model stays for training screens and the Showcase.
- Drawn with built-in shading: a fixed light direction in the Dart shader, the owner's color as the paint, a lighter edge on the lit side and a glowing sensor eye. It needs no scene lights and still glows under bloom like the rest of the battlefield.
- Drawn in batches, as Darts are today, never one object per Dart. The plume and retro jets are batched alongside the hulls.

### Banking and engine states on the battlefield

> **Note:** [Dart flight](dart-flight-spec.md) replaces this section and the retro jets elsewhere in this stage: battlefield Darts fly by the flight rules (burn, coast with the engine dark, flip, brake, arrive nose-first; RCS puffs drawn larger than their true size), turn flat without banking, and **keep their trail dots**, which this stage planned to remove.

- Each drawn Dart rolls in proportion to how sharply it turns, up to the look's largest angle. An orbiting Dart turns all the time, so it keeps a gentle bank.
- The engine state follows the motion the game already draws: a launch is **pushing**, transit and orbit are **cruising**, an arrival is **braking**, and a Dart in a battle front is **holding still**. Survivors returning to orbit cruise. State changes ease, as in stage 2.
- Darts face along their orbit, along their course in transit and toward the enemy in a battle, as now.

### Size and spacing

- The Dart grows from today's 0.11 units long to a size where its outline, banking and plume read in the starting view of the zoomable camera. It must also look good at the closest zoom. The value is tuned in the Sandbox against the camera's starting view and closest zoom (`Camera/Styles/CameraStyle.asset`, first set to 10 and 3.5 units high at 16:9); the earlier estimate was about 16 to 24 pixels long at 1080p in the starting view, roughly 1.5 to 2 times today's length.
- Orbit lanes, battle-front spacing and row spacing grow with the Dart, so formations keep their gaps.

### What the new look replaces

> **Note.** [Dart weapons and destruction](dart-weapons-spec.md) replaces this stage's round battle shots and explosions and brings charging, muzzle flashes and fire from the barrel tips forward from per-Dart battles. Landing and capture sparks stay as they are.

- The plume replaces the trail dots of travelling Darts, so the trail settings leave `FleetStyle`.
- The round dot material and mesh (`Materials/Darts/Dart.mat`, `Meshes/Dart.asset`) are removed. **Squadra > Rebuild Mission Scene** assigns the shipped Dart look to a style that has none, as it assigns surfaces today, and never recreates a dot. A Dart look cannot be rebuilt from code, so a missing one is an error, as for a world whose surface is missing: a mission does not start, and the Sandbox draws no Darts and logs the error once, saying what is missing.
- Shots, explosions and sparks stay round dots until per-Dart battles give shots their own look. Shots keep starting where they do now; starting them at the muzzle points, charging the guns and muzzle flashes come with per-Dart battles.
- The catalog keeps the ID `dart`. Its entry, thumbnail (captured from the game's renderer) and asset links describe the new look. README's paragraph on how to change a Dart's look is rewritten for the Dart look.

### Unchanged

- The battle choreography: defenders gathering, fronts facing each other, shots, explosions, survivors drifting back.
- How many Darts are drawn: up to the one-Dart-per-Dart limit every Dart is drawn, beyond it one drawn Dart stands for several, with the same limits. Counts, battles and results stay exact.
- Owner coloring without changing the shared material; the Sandbox recolor and its reset.

### Shared parts and their users

- **`FleetStyle`** (owned by `Visuals`): its Dart mesh and material give way to one Dart look reference, and its trail settings are removed. Users: `FleetLayer` and `DartFormations`/`DartSwarm` in missions; `SandboxDarts` and `SandboxPreview` in the Sandbox; `SceneStyles` and `SquadraAssetBuilder`, which set its fields by name through `SceneWiring`; `FleetStyle.asset`, referenced by GUID from `Sandbox.unity` and from the generated mission scene. Every code user moves to the Dart look in the same step; the builders' field names change with the fields; the asset keeps every other authored value.
- **`DartBatch`** (owned by `Visuals`): draws the hulls with the battlefield model, roll and built-in shading, and the plumes and retro jets with them. Users: `FleetLayer` and `SandboxDarts`. Both are brought along in the same step, so missions and the Sandbox keep drawing through the same path.
- **`DotBatch`** (owned by `Visuals`): keeps drawing shots, explosions and sparks; it no longer draws trails. Users: `FleetLayer`, `SandboxDarts` and the effects.
- **The palette:** read for the owner colors, unchanged.
- **The visual catalog and README:** updated for the new look.

### Order of work

1. Behavior-preserving: introduce the Dart look reference in `FleetStyle` holding today's dot mesh and material, and move every user and the builders to it. Nothing on screen changes; the tests pass.
2. Export the battlefield model into the Dart look and draw it with built-in shading in place of the dot, in missions and the Sandbox together.
3. Banking from turning.
4. The plume and retro jets with engine states from motion; remove the trail dots and their settings.
5. Tune the size and spacing against the zoomable camera.
6. Remove the dot material and mesh; change the builder to assign the Dart look; update the catalog and README.

## Testing Decisions

- No match rule changes. The existing Edit Mode tests (match, battle, elimination and results tests among them) must pass unchanged: counts, casualties and results do not depend on the look. `TypeFileConventionTests` covers any new type.
- Played in `Sandbox/Scenes/Sandbox.unity` and `Match/Scenes/Mission.unity`, in the starting view and at the closest zoom:
  - Stationed Darts orbit with a gentle bank and cruising plumes; launches push, transit cruises, arrivals brake, battle fronts hold, survivors cruise back to orbit.
  - All six player colors and gray read on the paint; a Sandbox recolor reaches paint and plumes at once and its reset restores them.
  - No trail dots remain; shots, explosions and sparks look as before.
  - Formations, orbit lanes and battle fronts keep their gaps at the new size.
  - Large fleets keep the same drawn limits and a practical frame rate.
- Clear the style's Dart look: the mission does not start and the Sandbox logs one error and draws no Darts. Rebuild: the builder assigns the shipped Dart look to a style without one and keeps an assigned one.
- After the moves, check `Sandbox.unity` and the regenerated mission scene for missing scripts and lost serialized values.

## Out of Scope

- Changes to battle rules, the choreography, shots' look or the drawn limits; per-Dart battles, and with them the guns' charge glow, muzzle flashes and shots fired from the muzzle points on the battlefield.
- Choosing a Dart look per player or faction; upgrades that change the look; shields; engine sounds. Each is in `backlog.md`.

## Assumptions to Validate

- The final Dart size, against the camera zoom's starting view and closest zoom.
- That the battlefield model keeps the chosen design recognizable within 256 vertices.
- That hulls, plumes and retro jets for the largest drawn fleets stay within a practical draw cost.
- That a roll proportional to turning reads well on orbiting Darts without looking unsteady.
