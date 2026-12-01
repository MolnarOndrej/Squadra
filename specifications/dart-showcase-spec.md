# Squadra Dart Showcase

## Problem Statement

[Stage 2](dart-look-stage-2-close-up-model-spec.md) of the Dart look builds a detailed close-up model for training mini-games, which will show a Dart large, still in the middle of the screen or moving around it. Those screens don't exist yet, and the game shows every Dart as a dot a few pixels across, seen straight down. The author can judge the Dart only from Blender renders, which differ from what Unity draws: other lighting, other materials, no bloom and no owner color applied at runtime. There's no place to see the engine states, banking, charge glow, mount points and muzzle points working together in the game's renderer, from any angle, before the training screens are built on them.

## Solution

The **Dart Showcase** is a 3D view of a single Dart: the lit close-up model in the middle of an otherwise empty scene, over the space backdrop. The author orbits it with the mouse and zooms freely, unlike the battlefield's flat top-down view. A side panel holds preset camera angles and the Dart's actions: a turntable, the four engine states, banking to either side, the guns' charge glow, the mount and muzzle points, a flight mode in which the Dart flies a fixed loop with its banking and engine states following its motion, and any owner color.

It's an authoring scene played in the Editor. It isn't in the menu or in the game build. It is built before stage 2 starts, showing the stage 1 draft as a stand-in. Every control works on what the Dart provides, so the engine, charge and flight controls come fully alive as stage 2 replaces the stand-in. The visual catalog's close-up pictures of a Dart are rendered in the Showcase's setup.

## User Stories

1. As the author, I want a scene that shows one Dart large, as a 3D model lit by studio lights over the space backdrop, so that I judge the close-up model as Unity renders it, not as Blender does.
2. As the author, I want to orbit the Dart by dragging with the left mouse button, as in a graphics editor, with the Dart staying where it is, so that I can inspect it from every angle.
3. As the author, I want to zoom with the mouse wheel, closer and further than the training size, so that I can inspect details and see how the Dart reads smaller.
4. As the author, I want buttons for preset camera angles (top, side, front, rear and three-quarter), so that I can return to the views the reviews compare.
5. As the author, I want the top preset to show the Dart exactly as the game's camera does, straight down and without perspective, so that I see what a player will see.
6. As the author, I want a turntable that slowly turns the Dart around its vertical axis, so that I see it from every side without dragging.
7. As the author, I want a button for each engine state (pushing, cruising, holding still, braking), so that I can judge each state and the eases between them.
8. As the author, I want a slider that banks the Dart from its largest bank to the left to its largest bank to the right, so that I see the bank at every angle and check the parts stay attached.
9. As the author, I want a slider for the guns' charge glow from none to full, so that I can judge the glow against the paint, the sensor eye and the engine.
10. As the author, I want to show every mount point and muzzle point with its name and direction, so that I can check each sits where the design puts it, at every bank angle.
11. As the author, I want a flight mode in which the Dart flies a fixed loop that pushes, cruises, turns both ways, brakes and holds, with its banking and engine states following its motion, so that I see the Dart in motion as a moving training screen will show it, the same way on every run.
12. As the author, I want to keep orbiting and zooming while the Dart flies, so that I can watch the flight from any angle.
13. As the author, I want to pick any of the six player colors, neutral gray or any other color, so that I see the paint in every owner color and in colors not yet in the game.
14. As the author, I want the Showcase to show the stage 1 draft until the close-up model exists, so that the scene and its controls are ready and tried out before stage 2 starts.
15. As the author, I want the visual catalog's close-up pictures of a Dart rendered by the catalog script in the Showcase's setup, so that they match the Showcase and can be repeated without anyone at the controls.
16. As the developer, I want how a Dart's motion becomes its engine state and bank to be one rule with its own tests, so that stage 3, per-Dart battles and training mini-games reuse what the Showcase shows instead of each guessing again.

## Implementation Decisions

### The scene

- `Assets/Squadra/Showcase/Scenes/DartShowcase.unity`, in a new `Showcase` feature folder. The Showcase has no rules of its own (the motion rule belongs to `Visuals`, see below), so its scripts sit at the feature's root, with `UI`, `Editor` and `Scenes` beside them.
- An authoring scene: opened and played in the Editor only. It's not in the menu and not in `EditorBuildSettings`, so a game build leaves it out.
- **Squadra > Build Dart Showcase Scene** creates the scene when it's missing. Once it exists the scene is the author's, as with the Sandbox: rerunning adds only what's missing (camera, lights, backdrop, post-processing, the Dart, the panel) and points them at the shared looks again. It keeps the lights, the starting distance and the other values tuned in the scene. To start over, delete the scene and run it again.
- The panel works in Play Mode. In Edit Mode the scene shows the Dart still, from the top preset, level, uncharged and Blue.

### What it shows

- One Dart in the middle of the scene, nose along the battlefield's +X, flat in the battlefield's plane, as the game would place it.
- **The space backdrop** (`Space`) fills the screen behind the Dart, exactly as a mission shows it at its starting view, its sun just outside the top-left corner. It's a background of the screen, not a sky around the Dart, so it doesn't turn as the camera orbits.
- **Studio lighting:** a fixed setup of key, fill and rim lights, tuned in the scene. The key light comes from the upper left as seen from the top preset, the same side as the backdrop's sun and the battlefield's light. The Dart is lit by the scene's lights in URP, as stage 2 requires. Nothing else in the scene is lit by them.
- **Post-processing:** the game's own profile (`SpaceVolume`), so bloom and color grading match the game.
- **Before stage 2:** the stand-in is the stage 1 draft, design A, exported from `Art/Darts/build_drafts.py` as an FBX under `Assets/Squadra/Visuals`, beside the Dart material and mesh folders, with URP materials matching its paint, metal and glow colors. Its mount points, muzzle points, separate parts, paint material and charge glow area are named as `Art/Darts/README.md` lists them. Stage 2 replaces it with the close-up model in its Dart look. The stand-in is never used by missions or the Sandbox.

### The Dart's controls

- The Showcase drives the shown Dart through one set of controls: owner color, bank angle, engine state, charge value, and a listing of its mount and muzzle points. The controls are owned by `Visuals`, not by the Showcase, so stage 2's Dart look provides them and training mini-games and stage 3 drive the same ones. They match what stage 2 already lists: the paint applied at runtime without changing the shared material, the bank up to the look's largest angle, the four engine states easing between one another, the charge from none to full, and the named points.
- The stand-in provides what the draft has: the paint, the bank, the charge glow on its copper bands, and the points. It accepts an engine state, which the panel shows, but has no plume or retro-jet firing to change until stage 2.

### Camera

- The Showcase has a camera of its own that orbits the Dart, kept apart from `CameraRig` (see Shared parts).
- **Orbit:** dragging with the left mouse button over the view turns the camera around the Dart, which stays where it is: left and right around the vertical axis, up and down over and under it, stopping just short of straight up and straight down so the view never flips. A drag that starts on the panel doesn't orbit.
- **Perspective:** the camera uses perspective while orbiting, so the Dart has depth as in a 3D editor. The top preset switches to an orthographic view straight down, at the game's angle, nose to the right. The first drag away from it returns to perspective at the same apparent size.
- **Zoom:** the mouse wheel zooms freely, closer than the training size and further away. The starting distance is the **training still size**, the size at which a training mini-game shows a still Dart, set as a value in the scene. Stage 2's vertex and texture budget is judged at this size, not at the closest zoom.
- **Presets:** top, side, front, rear and three-quarter (from above, behind and to one side). Each sets the angle and returns to the training still size. Play starts on the top preset.
- The Dart is framed in the part of the screen the panel leaves free.

### Panel

- A side panel on the right, built with UI Toolkit, in `Showcase/UI`.
- **View:** the five presets.
- **Turntable:** on or off. It turns the Dart, not the camera, slowly around its vertical axis. It stops in flight mode.
- **Engine:** a button for each of pushing, cruising, holding still and braking. The current state is marked.
- **Bank:** a slider from the largest bank left to the largest bank right, level in the middle.
- **Charge:** a slider from none to full for both guns.
- **Points:** a toggle that shows every mount point and muzzle point as a marker with its name, and each muzzle point's firing direction as an arrow. The markers follow the Dart as it banks, turns and flies, and are drawn over it so none hides inside the hull.
- **Flight:** a toggle for flight mode (below).
- **Color:** a button for each of the six player colors and neutral gray, from the palette, and a color picker for any other color. The paint follows at once.

### Flight mode

- The Dart flies a fixed loop in the battlefield's plane: from a hold it pushes away, cruises into a turn one way, then a turn the other way, brakes to a hold where it started, holds for a moment and repeats. It's the same on every run, so reviews can be compared.
- The loop is sized so that, from the top preset at the training still size, the Dart stays on screen. Its shape, speeds and hold time are values in the scene.
- The camera keeps the angle and distance it had and doesn't follow the Dart. Orbiting and zooming still work, still around the middle of the loop.
- The Dart's engine state and bank come from its motion through the motion rule. While it flies, the engine buttons and the bank slider show the values the motion gives and can't be changed. The charge slider, the colors and the points work as before.
- Leaving flight mode puts the Dart back in the middle, level and facing +X, with the engine state and bank set before flight mode.

### The motion rule

- How a Dart's motion becomes its engine state and bank is one rule, in a new plain C# rules assembly under `Visuals` (`Visuals/Rules`, `noEngineReferences`), tested in `Visuals/Tests`.
- From a Dart's speed, its acceleration along its nose and how fast it turns, the rule gives:
  - the engine state: **pushing** while speeding up, **cruising** at a steady speed, **braking** while slowing, **holding still** when stopped;
  - the bank: a share of the look's largest bank, toward the inside of the turn, growing with how fast the Dart turns and reaching the largest bank at a set turn rate.
- The thresholds have defaults in the rule's code. The easing between states and toward a bank stays in the Dart look, as stage 2 says.
- The Showcase is its first user. Stage 3 sets the battlefield Darts' states and bank from it, and per-Dart battles and training mini-games may use it.

### Catalog pictures

- `docs/visual-catalog/render-pictures.cs` gains a close-up render for each Dart look that has a close-up model: it sets the Dart up as the Showcase does (its lights, backdrop and post-processing, the three-quarter preset at the training still size), Blue, level, cruising and uncharged, and writes one picture.
- Looks still being worked on stay out of `docs`, as for every look: the stand-in, and stage 2's model until it is added to the catalog, are rendered only with the script's `comparison` output into `Recordings/VisualCatalog`. The stage that adds the close-up model to the catalog commits its picture and decides how the Dart entry shows it.
- There is no capture button in the Showcase.

### Shared parts and their users

- **The color picker:** `SandboxColorPicker` in `Sandbox/View`, styled by the `sandbox-picker` USS classes in `SandboxPanel.uss`. Its only user today is `SandboxPanel`. It moves to `Menus/View` as `ColorPicker`, its rules to a stylesheet of its own in `Menus/UI` with the classes renamed `color-picker`, and the Sandbox panel includes that stylesheet. This is its own behavior-preserving step: the Sandbox panel looks and works as before. The Showcase panel is then its second user.
- **The space backdrop:** `Backdrop` in `Visuals` covers a `CameraRig`'s view with the backdrop and keeps its sun outside the top-left corner. Its users are the mission scene, the main menu and the Sandbox, wired by their builders. The Showcase uses it unchanged, with a still `CameraRig` of its own that only draws the backdrop, and the orbit camera draws the Dart over it. One rule for covering the view and placing the sun, nothing copied.
- **The camera:** `CameraRig` and `CameraStyle` are one orthographic camera looking straight down that fits a flat area clear of the UI, with zoom limits, panning and shake. The Showcase's orbit camera only looks alike: it turns around one point in 3D, switches between perspective and orthographic, and has no map, limits or shake. It stays apart, and neither `CameraRig` nor `CameraStyle` changes.
- **The palette** (`Visuals`): the Showcase only reads the player colors and gray.
- **The post-processing profile** (`SpaceVolume`): used as it is, not changed.
- **The visual catalog script** (`docs/visual-catalog/render-pictures.cs`): gains the close-up render. Every look it renders today renders as before.
- **The Dart's controls and the motion rule** are new in `Visuals`, with the Showcase as their first user, and stage 2, stage 3, per-Dart battles and training mini-games as later ones.
- Not touched: `FleetStyle`, `DartBatch`, the Dart material and mesh, missions and the Sandbox's battlefield.

### Order of work

1. Move the color picker from `Sandbox` to `Menus` as described under Shared parts. Behavior-preserving; the Sandbox panel looks and works as before.
2. Add the motion rule's assembly in `Visuals/Rules`, with its tests.
3. Add the Dart's controls in `Visuals`, and export the stage 1 draft as the stand-in that provides them.
4. Add the Showcase scene and its builder: the Dart, the backdrop, the lights, post-processing and the orbit camera with its zoom and presets.
5. Add the panel: presets, turntable, engine, bank, charge, points and colors.
6. Add flight mode, driven by the motion rule.
7. Add the close-up render to the catalog script.
8. Update `README.md` (the Showcase, its menu item and project layout), `AGENTS.md` (the new assembly in the table, the new builder under Generated scenes), `docs/visual-catalog.md` (the close-up render) and `Art/Darts/README.md` (the export).

## Testing Decisions

- **Motion rule** (Edit Mode, `Visuals/Tests`, following the camera rule tests in `Camera/Tests`): each engine state from its motion; holding still at no speed; the bank toward the inside of the turn in both directions, level when flying straight, growing with the turn rate and never past the largest bank; the edges at each threshold.
- **Color picker move:** the existing tests pass, `TypeFileConventionTests` included, and the Sandbox panel's picker is checked by playing the Sandbox: it looks the same, and picking a color still paints the player.
- No match rules change. All existing tests must still pass.
- **By playing `Showcase/Scenes/DartShowcase.unity` in the Editor:**
  - The stand-in shows in the middle, lit, over the backdrop, with bloom on its glows, in the Game view at 1920×1080 and in a narrower window.
  - Dragging orbits in every direction without flipping and without moving the Dart; a drag on the panel doesn't orbit; the wheel zooms both ways.
  - Each preset shows its angle at the training still size; the top preset matches the Dart's direction and look from the game's camera, and the first drag returns to perspective without a jump in size.
  - The turntable turns the Dart, and stops in flight mode.
  - Each color, gray and a picked color paint the Dart at once, and nothing else changes color.
  - The bank slider rolls the Dart to either side, the parts stay attached and the points follow.
  - The charge slider brightens both copper bands from none to full.
  - The points toggle shows every mount and muzzle point by name where `Art/Darts/README.md` places them, with the muzzle arrows forward.
  - Flight mode flies the loop on screen, banking into both turns, with the engine buttons showing pushing, cruising, braking and holding at the right moments; orbiting and zooming work while it flies; leaving it restores the Dart.
  - Stopping Play Mode leaves the scene as saved.
- **Builder:** running the menu item on a missing scene makes it; running it again on an edited scene keeps the edits.
- **Catalog script:** it renders the stand-in's close-up into `Recordings/VisualCatalog` from the `candidates` list, and the pictures of every existing look are unchanged.
- **Mission scene and main menu:** played once to check the backdrop and the menus are unchanged.

## Out of Scope

- The close-up model itself, the engine plume, the retro jets' firing and the eases between engine states (stage 2).
- The battlefield model and any change to how missions and the Sandbox draw Darts (stage 3).
- Training mini-games, upgrades, shields and choosing a look per faction (Dart progression, Factions in `backlog.md`). A picker for the Dart look is left out until there is more than one.
- Shots, muzzle flashes and charging timing (Per-Dart battles in `backlog.md`). The charge is only set by hand here.
- A capture button. Review shots come from the Game view; catalog pictures come from the script.
- Showing several Darts at once, other backdrops, sound, and keyboard control of the panel.

## Assumptions to Validate

- The training still size. It is set as the starting distance in the scene, with the Dart's length filling about half the screen's height as a first guess, and confirmed with the author while building; stage 2's budget and the catalog pictures depend on it.
- That the motion rule's thresholds give a flight that reads naturally: no flicker between states at their edges, and braking that shows before the Dart stops.
- That the backdrop drawn by a still camera under the orbit camera gets bloom and color grading the same as in a mission.
- That the stand-in's materials, made in Unity to match the draft's colors, are close enough to judge the lighting, until stage 2 brings the real ones.
