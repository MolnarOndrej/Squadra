# Squadra Showcase

## Problem Statement

[Stage 2](dart-look-stage-2-close-up-model-spec.md) of the Dart look builds a detailed close-up model for training mini-games, which will show a Dart large, still in the middle of the screen or moving around it. Those screens don't exist yet, and the game shows every Dart as a dot a few pixels across, seen straight down. The author can judge the Dart only from Blender renders, which differ from what Unity draws: other lighting, other materials, no bloom and no owner color applied at runtime. There's no place to see the engine states, banking, charge glow, mount points and muzzle points working together in the game's renderer, from any angle, before the training screens are built on them.

The Dart is the first detailed 3D model, but not the last: more models may follow, and each would face the same problem.

## Solution

The **Showcase** is a 3D view of one model at a time: the lit model in the middle of an otherwise empty scene, over the space backdrop. The author orbits it with the mouse and zooms freely, unlike the battlefield's flat top-down view. A side panel holds what every model gets (preset camera angles, a turntable, the model's named points) and the actions the shown model offers. It is the Sandbox's side panel, unified into one shared part: its controls are the Showcase's own, but it looks, slides away, scrolls and takes the pointer and keyboard exactly as the Sandbox's does.

The Showcase is built for any model, and the Dart is its first and, for now, only one. The models it can show are listed in one list. Adding a model whose actions the Showcase already knows means adding a list entry, with no new scene or code. The Dart's actions are owner color, the four engine states, banking to either side, the guns' charge glow, and a flight mode in which the Dart flies a fixed loop with its banking and engine states following its motion.

It's an authoring scene played in the Editor. It isn't in the menu or in the game build. It is built before stage 2 starts, showing the stage 1 draft as the Dart's stand-in. Every Dart control works on what the Dart provides, so the engine, charge and flight controls come fully alive as stage 2 replaces the stand-in. The visual catalog's close-up pictures of a model are rendered in the Showcase's setup.

## User Stories

1. As the author, I want a scene that shows one model large, as a 3D model lit by studio lights over the space backdrop, so that I judge it as Unity renders it, not as Blender does.
2. As the author, I want to orbit the model by dragging with the left mouse button, as in a graphics editor, with the model staying where it is, so that I can inspect it from every angle.
3. As the author, I want to zoom with the mouse wheel, closer than the game ever shows the model and further away, so that I can inspect details and see how it reads smaller.
4. As the author, I want buttons for preset camera angles (top, side, front, rear and three-quarter), so that I can return to the views the reviews compare.
5. As the author, I want the top preset to show the model exactly as the game's camera does, straight down and without perspective, so that I see what a player will see.
6. As the author, I want a turntable that slowly turns the model around its vertical axis, so that I see it from every side without dragging.
7. As the author, I want to show the model's named points with their names and directions, so that I can check each sits where the design puts it.
8. As the author, I want to pick the model from the Showcase's list once it holds more than one, so that one scene serves every model.
9. As the developer, I want to add a model to the Showcase by adding it to the list, so that a new model needs no new scene and, if its actions are ones the Showcase knows, no new code.
10. As the author, I want the panel to show only the actions the shown model offers, so that it never offers a control that does nothing.
11. As the author, I want the Showcase's panel to look and behave like the Sandbox's (sliding away to the right, scrolling, owning the pointer and keyboard over it), even though its controls are different, so that both authoring scenes are worked the same way.
12. As the developer, I want that panel to be one shared part used by the Sandbox and the Showcase, so that a fix or a change to how it behaves reaches both instead of being copied.
13. As the author, I want to pick any of the six player colors, neutral gray or any other color for a model painted in its owner's color, so that I see the paint in every owner color and in colors not yet in the game.
14. As the author, I want a button for each of the Dart's engine states (pushing, cruising, holding still, braking), so that I can judge each state and the eases between them.
15. As the author, I want a slider that banks the Dart from its largest bank to the left to its largest bank to the right, so that I see the bank at every angle and check the parts and points stay attached.
16. As the author, I want a slider for the Dart's charge glow from none to full, so that I can judge the glow against the paint, the sensor eye and the engine.
17. As the author, I want a flight mode in which the Dart flies a fixed loop that pushes, cruises, turns both ways, brakes and holds, with its banking and engine states following its motion, so that I see the Dart in motion as a moving training screen will show it, the same way on every run.
18. As the author, I want to keep orbiting and zooming while the Dart flies, so that I can watch the flight from any angle.
19. As the author, I want the Showcase to show the stage 1 draft until the Dart's close-up model exists, so that the scene and its controls are ready and tried out before stage 2 starts.
20. As the author, I want the visual catalog's close-up pictures rendered by the catalog script in the Showcase's setup, so that they match the Showcase and can be repeated without anyone at the controls.
21. As the developer, I want how a Dart's motion becomes its engine state and bank to be one rule with its own tests, so that stage 3, per-Dart battles and training mini-games reuse what the Showcase shows instead of each guessing again.

## Implementation Decisions

### The scene

- `Assets/Squadra/Showcase/Scenes/Showcase.unity`, in a new `Showcase` feature folder. The Showcase has no rules of its own (the Dart's motion rule belongs to `Visuals`, see below), so its scripts sit at the feature's root, with `UI`, `Editor` and `Scenes` beside them.
- An authoring scene: opened and played in the Editor only. It's not in the menu and not in `EditorBuildSettings`, so a game build leaves it out.
- **Squadra > Build Showcase Scene** creates the scene and the list when they're missing. Once they exist they're the author's, as with the Sandbox: rerunning adds only what's missing (camera, lights, backdrop, post-processing, the panel) and points them at the shared looks and the list again. It keeps the lights, the list's entries and the other values tuned in the scene. To start over, delete the scene and run it again.
- The panel works in Play Mode. In Edit Mode the scene shows the list's first model still, from the top preset, with its actions at their defaults (for the Dart: level, cruising, uncharged and Blue).
- Nothing in the scene is particular to the Dart: it shows whatever model is chosen from the list.

### The models it shows

- **The list:** one asset in the Showcase feature, `Showcase/Models.asset`, listing the models the Showcase can show, in order. Each entry has a name for the picker, the model, and its **closest view**: the size at which the game ever shows that model largest, used as the starting distance.
- The Dart is the only entry for now. Its closest view is the **training still size**, the size at which a training mini-game shows a still Dart.
- A model is placed as the game places it: in the middle of the scene, flat in the battlefield's plane, its front along the battlefield's +X.
- **Before stage 2:** the Dart's entry is the stage 1 draft, design A, exported from `Art/Darts/build_drafts.py` as an FBX under `Assets/Squadra/Visuals`, beside the Dart material and mesh folders, with URP materials matching its paint, metal and glow colors. Its mount points, muzzle points, separate parts, paint material and charge glow area are named as `Art/Darts/README.md` lists them. Stage 2 points the entry at its Dart look instead. The stand-in is never used by missions or the Sandbox.
- **Picker:** a dropdown at the top of the panel, shown once the list holds more than one entry. Choosing a model shows it at the top preset at its closest view, with its actions at their defaults. The owner color carries over when the new model takes one too.

### What every model gets

- **The space backdrop** (`Space`) fills the screen behind the model, exactly as a mission shows it at its starting view, its sun just outside the top-left corner. It's a background of the screen, not a sky around the model, so it doesn't turn as the camera orbits.
- **Studio lighting:** a fixed setup of key, fill and rim lights, tuned in the scene and the same for every model. The key light comes from the upper left as seen from the top preset, the same side as the backdrop's sun and the battlefield's light. The model is lit by the scene's lights in URP. Nothing else in the scene is lit by them.
- **Post-processing:** the game's own profile (`SpaceVolume`), so bloom and color grading match the game.
- **The camera, the presets, the turntable and the points** below.

### Camera

- The Showcase has a camera of its own that orbits the model, kept apart from `CameraRig` (see Shared parts).
- **Orbit:** dragging with the left mouse button over the view turns the camera around the model, which stays where it is: left and right around the vertical axis, up and down over and under it, stopping just short of straight up and straight down so the view never flips. A drag that starts on the panel doesn't orbit.
- **Perspective:** the camera uses perspective while orbiting, so the model has depth as in a 3D editor. The top preset switches to an orthographic view straight down, at the game's angle, front to the right. The first drag away from it returns to perspective at the same apparent size.
- **Zoom:** the mouse wheel zooms freely, closer than the model's closest view and further away. A model's closest view is its starting distance; for the Dart, stage 2's vertex and texture budget is judged there, not at the closest zoom.
- **Presets:** top, side, front, rear and three-quarter (from above, behind and to one side). Each sets the angle and returns to the model's closest view. Play starts on the top preset.
- The model is framed in the part of the screen beside the panel, whether the panel is in or slid away, as the Sandbox's view is, so sliding the panel never moves the camera.

### Panel

- The Sandbox's side panel, built on the same shared part (see Shared parts), filled with the Showcase's own sections. Its layout, in `Showcase/UI`, holds only those sections. From the top: the model picker (when shown), the sections every model gets, then one section for each action the shown model offers. Sections for actions the model doesn't offer aren't shown.
- **Behaves as the Sandbox's panel does**, through the same code, not a copy of it:
  - it sits on the right where the Sandbox's does, is only as tall as what it shows and scrolls when that's taller than the window;
  - it starts slid away to the right; the arrow halfway down its left edge brings it in and slides it away again, and the camera stays where it is;
  - the pointer over it is the panel's: a press on it never orbits, the wheel over it scrolls it and never zooms, and an open dropdown list counts as the panel;
  - Tab gives the keyboard to its controls, sliding it away takes the keyboard back, and a value being typed is applied first;
  - its headings, rows, labels, notes, buttons, toggles, dropdowns, scroll bar and arrow look the same. The sliders, which the Sandbox's panel doesn't have yet, are styled in the shared sheet to match.
- What stays the Sandbox's own: its menu in the top right corner, its sections, and its dimming under the pause menu (the Showcase has no pause menu).
- **View:** the five presets.
- **Turntable:** on or off. It turns the model, not the camera, slowly around its vertical axis. It stops while the model flies.
- **Points:** a toggle that shows the points the model names as markers with their names, and a direction as an arrow where a point has one. The markers follow the model as it moves and are drawn over it so none hides inside it. For the Dart, these are every mount point and both muzzle points with their firing direction. A model with no named points has no Points section.

### Model actions

- A model offers its actions through controls it provides. The Showcase knows each kind of control and has one panel section for it. Today the kinds are those of the Dart: owner color, engine state, bank, charge and flight. A new model offering only these kinds is a list entry and nothing more. A model with an action of a new kind adds that kind of control and its section, and changes nothing in the others.
- The Dart's controls are owned by `Visuals`, not by the Showcase, so stage 2's Dart look provides them and training mini-games and stage 3 drive the same ones. They match what stage 2 already lists: the paint applied at runtime without changing the shared material, the bank up to the look's largest angle, the four engine states easing between one another, the charge from none to full, and the named points.
- The stand-in provides what the draft has: the paint, the bank, the charge glow on its copper bands, and the points. It accepts an engine state, which the panel shows, but has no plume or retro-jet firing to change until stage 2.
- **Color:** a button for each of the six player colors and neutral gray, from the palette, and a color picker for any other color. The paint follows at once.
- **Engine:** a button for each of pushing, cruising, holding still and braking. The current state is marked.
- **Bank:** a slider from the largest bank left to the largest bank right, level in the middle.
- **Charge:** a slider from none to full for both guns.
- **Flight:** a toggle for flight mode (below). It's offered for a model that has both an engine state and a bank to follow its motion.

### Flight mode

- The model flies a fixed loop in the battlefield's plane: from a hold it pushes away, cruises into a turn one way, then a turn the other way, brakes to a hold where it started, holds for a moment and repeats. It's the same on every run, so reviews can be compared.
- The loop is sized so that, from the top preset at the model's closest view, the model stays on screen. Its shape, speeds and hold time are values in the scene.
- The camera keeps the angle and distance it had and doesn't follow the model. Orbiting and zooming still work, still around the middle of the loop.
- The engine state and bank come from the motion through the motion rule. While it flies, the engine buttons and the bank slider show the values the motion gives and can't be changed. The other sections work as before.
- Leaving flight mode puts the model back in the middle, level and facing +X, with the engine state and bank set before flight mode.

### The motion rule

> **Note:** [Dart flight](dart-flight-spec.md) replaces the motion rule, the engine buttons, the bank slider and flight mode's loop: the engine is burning or off, an RCS section fires turns, sidesteps and a settle, and flight mode flies a trip and back by the flight rules.

- How a Dart's motion becomes its engine state and bank is one rule, in a new plain C# rules assembly under `Visuals` (`Visuals/Rules`, `noEngineReferences`), tested in `Visuals/Tests`.
- From a Dart's speed, its acceleration along its nose and how fast it turns, the rule gives:
  - the engine state: **pushing** while speeding up, **cruising** at a steady speed, **braking** while slowing, **holding still** when stopped;
  - the bank: a share of the look's largest bank, toward the inside of the turn, growing with how fast the Dart turns and reaching the largest bank at a set turn rate.
- The thresholds have defaults in the rule's code. The easing between states and toward a bank stays in the Dart look, as stage 2 says.
- The Showcase's flight mode is its first user. Stage 3 sets the battlefield Darts' states and bank from it, and per-Dart battles and training mini-games may use it.

### Catalog pictures

- `docs/visual-catalog/render-pictures.cs` gains a close-up render for each model in the Showcase's list: it sets the model up as the Showcase does (its lights, backdrop and post-processing, the three-quarter preset at the model's closest view), with its actions at their defaults (for the Dart: Blue, level, cruising and uncharged), and writes one picture.
- Models still being worked on stay out of `docs`, as for every look: the stand-in, and stage 2's model until it is added to the catalog, are rendered only with the script's `comparison` output into `Recordings/VisualCatalog`. The stage that adds a model's close-up to the catalog commits its picture and decides how its entry shows it.
- There is no capture button in the Showcase.

### Shared parts and their users

- **The color picker:** `SandboxColorPicker` in `Sandbox/View`, styled by the `sandbox-picker` USS classes in `SandboxPanel.uss`. Its only user today is `SandboxPanel`. It moves to `Menus/View` as `ColorPicker`, its rules to a stylesheet of its own in `Menus/UI` with the classes renamed `color-picker`, and the Sandbox panel includes that stylesheet. This is its own behavior-preserving step: the Sandbox panel looks and works as before. The Showcase panel is then its second user.
- **The side panel:** today part of `SandboxPanel` (`Sandbox/View`), `SandboxPanel.uxml` and `SandboxPanel.uss` (`Sandbox/UI`). Its frame is what the Showcase shares: the panel element, its slide-away arrow (`panelToggleButton`, the `sandbox-panel--collapsed` class, `SetExpanded`), the scroll view (`panelScroll`), whether the pointer and keyboard are the panel's (`IsPointerOver`, `HasFocus`, `Blur`, dropdown lists counting as the panel) and keeping the arrow keys from giving it the keyboard, plus the look of what goes in it (the `sandbox-panel`, `-panel-toggle`, `-scroll`, `-heading`, `-row`, `-label`, `-note`, `-problem`, `-field`, `-dropdown` and `-toggle` classes). The frame moves to `Menus/View` as `SidePanel`, its layout to a template in `Menus/UI` that the Sandbox's layout instances, and its rules to a stylesheet of its own there with the classes renamed `side-panel`. The arrow is drawn by `SandboxIcon`, which moves with it as `PanelIcon` (with its shapes); the Sandbox's menu buttons keep using it. `SandboxPanel` keeps the menu, its sections, the pause-menu dimming and the Sandbox's shortcuts, and builds on `SidePanel`. Its users to bring along: `SandboxPanel` and `SandboxRun` (which asks whether the pointer and keyboard are the panel's), the element names and classes queried from C#, the `Style` and `Template` `src` in the layouts, `SquadraSandboxBuilder` (its panel layout path and the fields it sets through `SceneWiring`) and the Sandbox scene's references. This is its own behavior-preserving step: the Sandbox panel looks and works as before. The Showcase panel is then its second user.
- **The space backdrop:** `Backdrop` in `Visuals` covers a `CameraRig`'s view with the backdrop and keeps its sun outside the top-left corner. Its users are the mission scene, the main menu and the Sandbox, wired by their builders. The Showcase uses it unchanged, with a still `CameraRig` of its own that only draws the backdrop, and the orbit camera draws the model over it. One rule for covering the view and placing the sun, nothing copied.
- **The camera:** `CameraRig` and `CameraStyle` are one orthographic camera looking straight down that fits a flat area clear of the UI, with zoom limits, panning and shake. The Showcase's orbit camera only looks alike: it turns around one point in 3D, switches between perspective and orthographic, and has no map, limits or shake. It stays apart, and neither `CameraRig` nor `CameraStyle` changes.
- **The palette** (`Visuals`): the Showcase only reads the player colors and gray.
- **The post-processing profile** (`SpaceVolume`): used as it is, not changed.
- **The visual catalog script** (`docs/visual-catalog/render-pictures.cs`): gains the close-up render. Every look it renders today renders as before.
- **The Dart's controls and the motion rule** are new in `Visuals`, with the Showcase as their first user, and stage 2, stage 3, per-Dart battles and training mini-games as later ones.
- Not touched: `FleetStyle`, `DartBatch`, the Dart material and mesh, missions and the Sandbox's battlefield.

### Order of work

1. Move the color picker from `Sandbox` to `Menus` as described under Shared parts. Behavior-preserving; the Sandbox panel looks and works as before.
2. Move the side panel's frame and look from `Sandbox` to `Menus` as described under Shared parts. Behavior-preserving; the Sandbox panel looks and works as before.
3. Add the motion rule's assembly in `Visuals/Rules`, with its tests.
4. Add the Dart's controls in `Visuals`, and export the stage 1 draft as the stand-in that provides them.
5. Add the Showcase scene, its list and its builder: the model from the list, the backdrop, the lights, post-processing and the orbit camera with its zoom and presets.
6. Add the panel on the shared side panel: the model picker, presets, turntable and points, then a section for each kind of Dart control (color, engine, bank, charge).
7. Add flight mode, driven by the motion rule.
8. Add the close-up render to the catalog script.
9. Update `README.md` (the Showcase, its list, its menu item, its panel working as the Sandbox's, and project layout, including where the side panel now lives), `AGENTS.md` (the new assembly in the table, the new builder under Generated scenes), `docs/visual-catalog.md` (the close-up render) and `Art/Darts/README.md` (the export).

## Testing Decisions

- **Motion rule** (Edit Mode, `Visuals/Tests`, following the camera rule tests in `Camera/Tests`): each engine state from its motion; holding still at no speed; the bank toward the inside of the turn in both directions, level when flying straight, growing with the turn rate and never past the largest bank; the edges at each threshold.
- **Color picker move:** the existing tests pass, `TypeFileConventionTests` included, and the Sandbox panel's picker is checked by playing the Sandbox: it looks the same, and picking a color still paints the player.
- **Side panel move:** the existing tests pass, and the Sandbox is played to check its panel looks and works as before: it starts slid away and its arrow slides it in and out with the camera staying put, it scrolls when the window is short, the wheel over it scrolls it, a press on it never pans or gives an order, the edge of the window doesn't move the view under it, Tab reaches its controls while the arrow keys and WASD still move the camera, every section edits as before, and it dims under the pause menu.
- No match rules change. All existing tests must still pass.
- **By playing `Showcase/Scenes/Showcase.unity` in the Editor:**
  - The Dart's stand-in shows in the middle, lit, over the backdrop, with bloom on its glows, in the Game view at 1920×1080 and in a narrower window.
  - Dragging orbits in every direction without flipping and without moving the model; a drag on the panel doesn't orbit; the wheel zooms both ways.
  - The panel behaves as the Sandbox's: it starts slid away, its arrow slides it in and out without the model moving on screen, it's only as tall as what it shows and scrolls when the window is short, the wheel over it scrolls it without zooming, picking from a dropdown doesn't orbit, and Tab reaches its controls. Side by side with the Sandbox's panel, its headings, rows, buttons, toggles and arrow look the same.
  - Each preset shows its angle at the closest view; the top preset matches the Dart's direction and look from the game's camera, and the first drag returns to perspective without a jump in size.
  - The turntable turns the model, and stops in flight mode.
  - Each color, gray and a picked color paint the Dart at once, and nothing else changes color.
  - The bank slider rolls the Dart to either side, the parts stay attached and the points follow.
  - The charge slider brightens both copper bands from none to full.
  - The points toggle shows every mount and muzzle point by name where `Art/Darts/README.md` places them, with the muzzle arrows forward.
  - Flight mode flies the loop on screen, banking into both turns, with the engine buttons showing pushing, cruising, braking and holding at the right moments; orbiting and zooming work while it flies; leaving it restores the Dart.
  - With the Dart as the only entry, there is no picker. With a temporary second entry (a duplicate of the Dart, or a model offering none of the Dart's controls), the picker appears, switching works, and a model without controls shows only View, Turntable and, if it has points, Points. The temporary entry isn't committed.
  - Stopping Play Mode leaves the scene and the list as saved.
- **Builder:** running the menu item on a missing scene makes the scene and the list; running it again on an edited scene keeps the edits and the list's entries.
- **Catalog script:** it renders the stand-in's close-up into `Recordings/VisualCatalog` from the `candidates` list, and the pictures of every existing look are unchanged.
- **Mission scene and main menu:** played once to check the backdrop and the menus are unchanged.

## Out of Scope

- Models other than the Dart. Planets, moons and asteroids are drawn by shaders on flat quads, not as 3D models, so the Showcase can't show them without turning them into models first. That isn't planned.
- The Dart's close-up model itself, the engine plume, the retro jets' firing and the eases between engine states (stage 2).
- The battlefield model and any change to how missions and the Sandbox draw Darts (stage 3).
- Training mini-games, upgrades, shields and choosing a look per faction (Dart progression, Factions in `backlog.md`).
- Shots, muzzle flashes and charging timing (Per-Dart battles in `backlog.md`). The charge is only set by hand here.
- A capture button. Review shots come from the Game view; catalog pictures come from the script.
- Showing several models at once, lighting per model, other backdrops, sound, and keyboard shortcuts for the panel's actions (Tab reaches its controls, as in the Sandbox).

## Assumptions to Validate

- The Dart's training still size. It is set as the Dart's closest view in the list, with the Dart's length filling about half the screen's height as a first guess, and confirmed with the author while building; stage 2's budget and the catalog pictures depend on it.
- That one fixed studio lighting setup serves every model well enough; if a later model needs its own, lighting per model becomes part of its list entry.
- That the motion rule's thresholds give a flight that reads naturally: no flicker between states at their edges, and braking that shows before the Dart stops.
- That the backdrop drawn by a still camera under the orbit camera gets bloom and color grading the same as in a mission.
- That the stand-in's materials, made in Unity to match the draft's colors, are close enough to judge the lighting, until stage 2 brings the real ones.
- That the Sandbox panel's frame comes apart from its sections and menu as a behavior-preserving move of a reasonable size. If it outgrows the Showcase, it is proposed as its own change before the Showcase's panel is built.
