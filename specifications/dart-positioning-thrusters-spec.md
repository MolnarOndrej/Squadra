# Squadra Dart positioning thrusters

## Problem Statement

In Dodge Practice the Dart lifts, lowers and rolls with nothing on it that could push it that way: a puff of gas leaves its middle, and its wings carry two slotted grilles that do nothing. Up close, where the drill shows the Dart, its moves don't have a believable cause. The author wants the Dart to look as real as possible and its dodges to make sense by physics.

## Solution

The Dart (design A) gets three positioning thrusters: small auxiliary engines that nudge it into place, while the main engine does the real pushing. Each is a round port that passes straight through the Dart and fires up or down:

- one in each wing's blue panel, where the slotted grille was;
- a larger one on the spine's centre line, ahead of the shield hatch, where the two blocks stood. The blocks are removed.

Each port is a flush round cut with a thin titanium lip. Just under the surface a ring of faint light segments circles a ring of fine radial vanes, around an open centre: space shows through the Dart there. The wing ports sit behind the Dart's centre of mass and the spine port ahead of it, so together they lift it without tipping its nose, and the two wing ports firing opposite ways roll it.

In Dodge Practice they fire as physics asks: a burst away from the move as it starts, a softer one the other way as the Dart slows at its spot, and the same on the way back. They replace the drill's gas puff.

The approved concept is `Art/Darts/reference/dart-a3-positioning-thrusters.png`: the approved concept of design A with the three ports, everything else unchanged.

## User Stories

1. As a player, I want to see what pushes the Dart each time it lifts, lowers or rolls in Dodge Practice, so that every dodge looks like a spacecraft's manoeuvre.
2. As a player, I want a burst as a move starts and a softer one firing the other way as the Dart stops, so that starting and stopping both have a cause.
3. As a player, I want a roll to come from the two wing ports firing opposite ways, so that it reads as the thrusters turning the Dart.
4. As a player, I want the ports to look like small, precise, advanced hardware that belongs to the Dart, with space showing through them, so that the Dart looks better up close.
5. As a player, I want the thrusters' pulses short and modest, clearly weaker than the main engine, so that they read as helpers that position the Dart and not as engines of their own.
6. As a player, I want the jets in my own color around a white core, as the main engine's plume is, so that they belong to my Dart.
7. As the author, I want the larger spine port ahead of the centre of mass and the wing ports behind it, so that the layout makes sense by physics.
8. As the author, I want each thruster as a separate part on a mount point, so that an upgrade can later fit stronger ones.
9. As the author, I want how hard the jets burn, how long a burst lasts and how far a jet reaches to be settings of the Dart look, so that I can tune them without code.
10. As the author, I want to judge the thrusters at rest in the Showcase and firing in Dodge Practice.

## Implementation Decisions

### The look

- **Concept:** `dart-a3-positioning-thrusters.png` (top view and three-quarter view) and its close-up `dart-a3-positioning-thruster-closeup.png` (the spine and a wing port at rest and firing), both in `Art/Darts/reference`. Codex drew them from the approved concept of design A over several rounds the author judged: deep pipes, flush coil rings, four styles, round bells with emitter rings above and below in several sizes, swept louvred housings, then the author's own sketch of small recessed ports, made see-through and then shallow. The concept settles the hardware: its shape, places and sizes. The jets' look is made in Unity and judged in play, not copied from the painting.
- **Sizes and places,** measured from the concept at its scale (787 pixels a unit, as the model was), to be measured again in phase 4: each wing port about 0.058 across, centred at about (−0.29, ±0.14), where the grilles were; the spine port about 0.075 across, on the centre line at about x = 0.04, across the spine's top facets.
- **Each port:** a flush round cut, nothing standing proud of the surface, with a thin machined titanium lip. Just under the lip, about a tenth of the port's width down, a ring of cyan light segments, and below it a ring of fine radial vanes, like a turbine's stator, converging toward an open centre about half the port's width across. The vanes sit near the surface, so the port reads as shallow and well lit, not as a well. The underside is the same, mirrored.
- **Through the hull:** the open centre is a plain, dark metal bore between the top and the bottom vane rings. The wing is about 0.03 thick at its ports, so space shows through them from almost any angle. The fuselage is about 0.13 tall at the spine port, so there the bore is a tube about three times as deep as it is wide: space shows through it from above and below, the bore's wall from the side.
- **The hull is cut through** at each port; the lip, light ring, vanes and bore are the part set into that cut. The blocks beside the spine, their sockets and slots, and the wing grilles are removed from the hull.
- **At rest** only the light ring glows, faintly; the lip, vanes and bore are machined metal.
- **Firing,** on the side that fires, the vanes glow from within, the light ring brightens and a little light falls on the lip. A short, narrow pulse of plasma leaves the port, a white core in a sheath of the owner's color, reaching about one port width before it fades: clearly weaker and smaller than the main engine's plume. The color is the owner's color itself, as the main engine's plume edge takes it, not the hull's deeper shade; the light ring takes it too. The Dart in Dodge Practice is always blue, so its jets are blue.
- **The surface detail:** the detail map's grille surround (part of number 1) goes with the grilles, and its marks for the grilles (13) and the blocks (14) become marks for the ports. Lines that would cross a port are rerouted round it. The author checks the changed map before it is drawn.
- **Budget:** the model stays within what the Showcase's closest view needs; the three ports may add about 10,000 vertices to today's 41,000.

### The physics

- **Three thrusters, three motions:** together they set how hard the Dart is pushed along its top (lift), how fast its roll speeds up or slows down, and how fast its pitch does. Three thrusters and three motions give exactly one way to fire them: the wing ports' sum and the spine port's push balance about the centre of mass for a lift without pitch, and the wing ports' difference rolls the Dart.
- **The centre of mass** is the model's own, from its volume, the engine counted as solid, computed by the build script and exported as a point (`CentreOfMass`). Measured on today's model it lies about 0.13 behind the Dart's middle, about as far from the spine port as from the wing ports, so the spine port pushes about as hard as both wing ports together.
- **Bursts:** a change of speed becomes thrust that pays it out over a short time, a burst, instead of one frame's spike, so a move that leaves at full speed at once still shows a burst, and a steady acceleration shows a steady jet. How much change of speed a full jet stands for, and how long a burst lasts, are Dart look settings. The same motion shows the same jets at any frame rate.
- **What is shown is what moves:** the jets follow the Dart's drawn motion in Dodge Practice (its moves, the lean into them, the swing past the middle and the settle), not only the rules' spots, so each jet matches what the player sees. A hit's knock is the bolt's push, not the Dart's, and fires nothing.
- A port pushes only along the Dart's top and underside. The part of a move that is sideways to the Dart (a roll's slide before it is fully rolled) has no thruster of its own and is left unshown; once the Dart has rolled, its slide is along its top and the ports show it.
- **Rule:** plain C# in `Visuals/Rules` (`Squadra.Visuals`), tested in `Visuals/Tests`: from the ports' places and the centre of mass, the thrust each needs for a lift, a roll and a pitch; and the bursts, from changes of speed over time.

### The Dart look

- **Mount points:** `Mount.Thruster.Wing.L`, `Mount.Thruster.Wing.R` and `Mount.Thruster.Spine` join `DartLook.MountNames`, each at its port's centre with its +Z along the Dart's top. The parts on them are `Thruster.Wing.L`, `Thruster.Wing.R` and `Thruster.Spine`, each with two jets, `.Jet.Up` and `.Jet.Down`, soft cones in the plume material like the engine's, and its light ring and vanes in a glow material of their own (`DartThrusterGlow`) whose brightness follows its thrust.
- **Control:** the close-up model gets a control through which its owner reports the Dart's change of motion (of its speed and of its turning, as the world sees them); the model turns it into its own lift, roll and pitch and fires its thrusters. Its owner needs to know nothing about where the thrusters are.
- **Settings** in `DartLook`: the change of speed and of roll and pitch rate a full jet stands for, a burst's length, a jet's reach and brightness at full, and the ring's and vanes' glow at rest and at full.
- The engine, its plume and side puffs, the retro jets, the guns and their charge glow, the bank and the paint are unchanged.

### Dodge Practice

- The stage reports the Dart's drawn motion to its model every frame, on the drill's own clock, so the jets pause, slow and stop with the drill.
- The gas puff from the Dart's middle at each move's start is removed. The engine still surges through each move.
- No new settings in the drill: the look's settings tune the jets.

### Notes on landed specifications

Landed specifications aren't rewritten. This one adds a note to each part it changes:

- [Stage 2](dart-look-stage-2-close-up-model-spec.md): the wing vents and the blocks give way to the positioning thrusters.
- [Dart flight](dart-flight-spec.md): the fresh design it plans (Order of work, step 3) is set aside; design A carries on, with these thrusters, and Dart flight's RCS clusters for turning and sidestepping are to be fitted to it.
- [Dart Dodge Practice](dart-dodge-practice-spec.md): the moves' gas puff is replaced by the positioning thrusters.
- `dart-clean-look-plan.md`: the fresh design's second round (concept f4) is set aside by the author, and design A carries on.

### Shared parts and their users

- **The mount points** (`DartLook.MountNames`): users `DartCloseUp`, `ShowcaseMarkers` (its labels), `DartLookAsset` (wires the look's parts by the names in the model) and `Art/Darts/build_dart.py`, which exports them. The three new names go into all of them together.
- **The close-up model's controls** (`DartCloseUp`, the `Visuals` control interfaces): users the Showcase and `DodgeStage`. The new control is added beside the others; nothing that uses the others changes. The Showcase doesn't report motion, so its Dart's thrusters stay at rest.
- **The Dart look asset and prefab** (`DartLook.asset`, `Dart.prefab`, the materials in `Models/Dart/Materials`): `DartLookAsset` makes the new glow material and wires the new parts when they are missing; the values tuned in the asset survive.
- **The export** (`Dart.fbx`, its maps in `Models/Dart/Textures`): rebuilt by `build_dart.py`, with its review renders, the gate and the model's top view the detail map is drawn on.
- **`DodgeEffects.Puff`:** used only by `DodgeStage`; removed with its settings once nothing calls it.
- Not touched: the battlefield (`DartBatch`, `FleetStyle`; the battlefield model is stage 3's), the match, the Sandbox.

### Order of work

No behavior-preserving refactor comes first.

1. The thrust rule in `Visuals/Rules` with its tests, used by nothing yet.
2. The model in `build_dart.py`, by `docs/concept-to-model.md` from phase 4: measure the ports on the concept, the blockout compared with it (gate), then the parts with their review boards, the detail map's change (the author checks it), the maps and the delivery gate. Update `Art/Darts/README.md`.
3. The Dart look: the mount points, the parts, the jets and the glow, the control, the settings; judged at rest in the Showcase.
4. Dodge Practice: the stage reports the motion, the gas puff goes; the jets tuned by playing. Update `README.md` (Dodge Practice, the Dart look) and the visual catalog's Dodge Practice picture.

## Testing Decisions

- Edit Mode tests for the thrust rule in `Visuals/Tests`, following `DartMotionTests` and `PaintShadeTests`:
  - a pure lift fires all three ports the same way, with no pitch about the centre of mass; a lower fires them all the other way;
  - a pure roll fires the wing ports opposite ways, equally, and the spine port not at all; a roll the other way swaps them;
  - a pitch alone fires the spine port against the wing ports with no lift;
  - the thrusts add up to what was asked, for any mix of the three;
  - a change of speed in one step gives a burst whose total is that change and which dies away over the burst's length; the same change spread over many small steps gives the same total and the same jets at the same moments;
  - a steady acceleration gives a steady jet;
  - thrust beyond a full jet is held at full;
  - invalid input (ports on one line, a centre of mass outside them, non-finite or negative times) is rejected.
- `TypeFileConventionTests` covers any new type; the match's and Dodge Practice's tests pass unchanged.
- The model: `gate.py` passes (or each warning is explained); the comparison with the concept from above and in three-quarter view; close-ups of each port, with back faces hidden as Unity draws them; space visible through each port from above and below, and through the wing ports from the chase camera's view.
- Played in `Showcase/Scenes/Showcase.unity`: the ports at rest from every preset, at the closest view and the starting distance; the Dart prefab and the scene checked for missing scripts and lost serialized values.
- Played in `DodgePractice/Scenes/DodgePractice.unity`: each move, a move that cuts a return short, a last-call dodge in slow motion, a hit (no jet from the knock), pause and resume (the jets hold still). The jets come from the right side of the right ports, burst at a move's start and brake at its end, stay clearly weaker than the main engine, and are never taken for a threat against the lasers, the bolts and the planet.

## Out of Scope

- Firing the thrusters from the Showcase's panel: with the RCS buttons of [Dart flight](dart-flight-spec.md).
- The RCS clusters for turning and sidestepping, flight on the battlefield and everything else in Dart flight.
- The battlefield model (stage 3), where the ports are too small to show.
- Thruster sounds: Sound review and engine sounds in `backlog.md`.
- Stronger thrusters as an upgrade: Dart progression in `backlog.md`.

## Assumptions to Validate

- That space showing through the ports reads at the drill's size and doesn't look like damage.
- That a burst at each move's start and a softer brake at its end read in the ~0.2 s a move takes, at the drill's pace cap, without turning into flicker.
- That the jets read from the chase camera when the Dart is rolled edge-on, where they fire sideways across the view.
- That the model's centre of mass, from its volume, puts the jets' strengths where they look right; if not, the point can be moved by hand in the build script.
- That the spine port's deep bore doesn't read as a dark pit from the chase camera.
- That the ports fit the vertex budget the Showcase's closest view allows.
