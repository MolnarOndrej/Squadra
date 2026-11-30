# Squadra camera zoom and panning

> **Changed after playing the implementation.** The edge strip is a share of the window's height (first 2%) rather than 10 pixels, so it is equally wide at every resolution. Keyboard and edge movement still ease in but stop at once. The map is dragged with the left mouse button rather than the middle one: a press that moves further than a small threshold pans the map and gives no order, and an order's click counts on release. Screen shake is in map units again, so it is stronger the closer the camera is zoomed in, and it fades out for impacts outside the view, with none beyond its reach. Zooming in no longer brings the backdrop's sun glow onto the battlefield. The mouse wheel zooms toward the cursor, keeping the point under it where it is (decided against below, then chosen after playing); the `+` and `-` keys still zoom toward the centre of the screen. Along a direction in which the uncovered part of the screen can hold every world, the view no longer pans: the border shrinks as the view grows toward that point, and from there the worlds are held in place, gliding into the whole-map view as the camera zooms out, so the whole-map view cannot be moved by the border and a map whose worlds fit at the starting scale opens with all of them in view. A scene also opens on the whole-map view when its worlds are only a little larger than the starting view: up to the camera style's whole-map opening limit, 1.5 times the starting view's height by default, measured without the room for the HUD and the Sandbox panel, so a map just past the starting area shows all of it rather than its corner. The text below is kept as written.

## Problem Statement

The camera of a mission always shows the whole map and cannot be moved. On a small map that is fine, but a larger map is shown from further away, so its worlds and Darts get smaller with every world added and each mission looks different in scale. The player cannot look closer at a battle, and cannot keep the part of the map they care about large on screen. The Sandbox has the same fixed camera.

The camera's code is spread out too. The camera rig sits in `Visuals` and fits whatever rectangle a scene gives it. The room the HUD needs at the top and bottom of the screen is added inside `Battlefield.Frame`, and the room the Sandbox panel needs on the right is added by widening that rectangle in `SandboxRun`: the same idea, a part of the screen covered by UI, solved twice in two places. Adding zoom and panning on top of that would spread the camera further.

## Solution

In a mission and in the Sandbox's play mode, the player can zoom the battlefield in and out and move around it. Every mission and every Sandbox run opens at the same scale, whatever the size of its map, centred on the player's own starting world. The mouse wheel and the `+` / `-` keys zoom toward the centre of the screen, `Home` shows the whole map, and the view moves with the arrow keys or WASD, by holding the middle mouse button and dragging, or by touching the edge of the screen with the cursor. Zoom and keyboard movement ease smoothly. The view never goes further out than the whole map and never moves further than a border of space past the outermost worlds. Only the battlefield zooms: the HUD and the space backdrop look exactly as they do now. The camera holds still under the pause menu, and when a mission ends it eases back to the whole map.

Before that, the camera gets one owner. A new `Camera` feature holds the camera rig, its rules and its controls, and every scene that shows the battlefield or the menu scenery uses that one camera: the main menu, the mission and the Sandbox, in Play Mode and in Edit Mode. A scene tells the camera what it must show and which edges of the screen its UI covers; the camera works out the view. The main menu keeps a fixed camera: it uses the same camera, but no player input can zoom, move or scroll it. The refactor comes first, in steps that change nothing on screen, and the zoom and panning are built on top of it.

## User Stories

1. As a player, I want to zoom in with the mouse wheel or `+`, so that I can look closer at a battle or a group of worlds.
2. As a player, I want to zoom out with the mouse wheel or `-`, so that I can see more of the map at once.
3. As a player, I want zoom to go toward the centre of the screen, so that what I am looking at stays where it is.
4. As a player, I want `Home` to show the whole map, so that I can get an overview at any moment.
5. As a player, I want to move the view with the arrow keys or WASD, so that I can look at another part of the map without the mouse.
6. As a player, I want to drag the map with the middle mouse button, like swiping, so that I can move it directly to where I want it.
7. As a player, I want the view to move when the cursor touches the edge of the screen, so that I can move around while my hand stays on the mouse.
8. As a player, I want zooming and keyboard movement to be smooth, so that I never lose track of where I am.
9. As a player, I want keyboard and edge movement to look equally fast at every zoom level, so that moving around feels the same whether I am close or far.
10. As a player, I want every mission to open at the same scale, so that worlds and Darts are the same size in every mission and a large map does not open too far away.
11. As a player, I want a mission to open centred on my own starting world, so that I start where my forces are.
12. As a player, I want the view to stop a little past the outermost worlds, so that I never get lost in empty space.
13. As a player, I want to be able to move a world at the edge of the map out from under the HUD, so that nothing on the map stays hidden.
14. As a player, I want the HUD to keep its size and place on screen at every zoom, so that it stays readable.
15. As a player, I want the space backdrop and its sun to stay as they look now, so that zooming only changes the battlefield.
16. As a player, I want an explosion to shake the screen equally hard at every zoom, so that impacts feel the same close up and far away.
17. As a player, I want sounds to pan by where they are in what I see, so that I can hear where off-screen action is.
18. As a player, I want the camera to hold still while the pause menu is open, so that menu keys never move the map.
19. As a player, I want the view to ease back to the whole map when a mission ends, so that the results are shown over the whole battlefield.
20. As a player, I want a restart or the next mission to open at the same starting view again, so that every attempt starts the same way.
21. As a player, I want middle-button dragging never to give an order, so that moving the map never sends a fleet.
22. As a player, I want the main menu to stay still whatever I press, scroll or drag, so that the menu scenery always sits where it was designed to.
23. As a Sandbox user, I want the same camera in the Sandbox as in a mission, so that I see battles there as the player will.
24. As a Sandbox user, I want the camera to keep working while the Sandbox is paused with Space, so that I can look around a frozen moment.
25. As a Sandbox user, I want the wheel and edge movement to leave the side panel alone, and camera keys to do nothing while I type a value, so that using the panel never moves the map.
26. As a Sandbox user, I want the Sandbox in Edit Mode to keep showing its whole battlefield as it does now, so that I can lay it out without a camera to steer.
27. As a designer, I want the starting zoom, the closest zoom, the border, the speeds and the easing set in the Inspector, so that I can tune them by playing without changing code.
28. As a developer, I want one place that owns the camera, and one rule for the screen space UI covers, so that a change to the camera is made once and holds in every scene.

## Implementation Decisions

### Shared parts and their users

Users were found as `AGENTS.md` > Changing a shared part describes: C# references, the fields the builders set by name through `SceneWiring`, and GUID references to the rig's script in scenes, prefabs and assets. No UXML, USS class or prefab refers to the camera.

**The camera rig** (`CameraRig`). Owner today: `Visuals`. Owner after: `Camera/View`.

| User | What it uses | How it is brought along |
| --- | --- | --- |
| `MainMenu/Scenes/MainMenu.unity`, `Match/Scenes/Mission.unity`, `Sandbox/Scenes/Sandbox.unity` | The rig's script, by GUID | The script moves with its `.meta`, keeping its class name and namespace, so the references hold. |
| `SquadraSceneBuilder` (mission scene; `BuildCamera` also serves the main menu) | Builds the rig and sets its area to 17.8 × 10 around the origin; wires `rig` into `GameController`, `HudView`, `Backdrop` and `SoundLayer` | Field names unchanged. It also adds the camera controls to the mission scene and wires them by name. |
| `SquadraMenuBuilder` | `BuildCamera`; wires `rig` into `Backdrop` and `MenuScenery` | Unchanged. Adds no camera controls. |
| `SquadraSandboxBuilder` | Finds the rig; wires `rig` into `SandboxPreview` | Unchanged. Adds the camera controls when missing; keeps the authored worlds. |
| `GameController` (mission) | Fits the rig to `Battlefield.Frame` | Hands the camera the worlds' area, the covered edges, the starting world and whether it takes input, and locks it when the match ends. |
| `SandboxRun` (Sandbox, Play Mode) | Fits the rig to `Battlefield.Frame`, widened for the panel | Hands the camera the same as a mission, with the panel as a covered edge; stops widening the area. |
| `SandboxPreview` (Sandbox, Edit Mode) | Fits the rig to `Battlefield.Frame`; exposes the rig to `SandboxRun` | Hands the camera the worlds' area and today's covered edges (top and bottom, no panel). Edit Mode has no zoom or controls and shows the whole-map view, as today. |
| Main menu | Shows the rig's area set by the builder; hands nothing at runtime | Unchanged: it shows the same 17.8 × 10 area around the origin and has no camera controls. |
| `HudView` (HUD and results scrim), `Backdrop` (space backdrop and sun), `SoundLayer` (sound panning), `MenuScenery` | Read `CameraRig.View` | Unchanged: they keep reading `View`, which stays the rectangle shown, without shake. |
| `MatchFeedback` (mission and Sandbox) | `CameraRig.Shake` with fixed amplitudes | Calls unchanged; the rig scales the shake by the zoom (see What zooms and what does not). |

**The area to show** (`Battlefield.Frame`). Users: `GameController`, `SandboxRun`, `SandboxPreview`. It keeps working out the area the worlds and what is drawn around them take. The bands it adds for the HUD move to the covered edges, and its minimum area (17.8 × 10) becomes the camera's starting view area.

**The screen covered by UI.** Two rules today, one after: the camera rules hold the covered edges, as shares of the screen, and fit the area into the rest.

- Mission: the top and bottom bands `Battlefield.Frame` adds today, for the HUD's top bar and hint line.
- Sandbox in Play Mode: the same top and bottom bands, which today's frame keeps there too and where the Sandbox menu sits, and the panel's share on the right. As today, the panel's share counts whether the panel is in or slid away.
- Sandbox in Edit Mode: the same top and bottom bands, no panel.

**Kept apart: the mission editor's `MapViewport`.** It pans and zooms its canvas by other rules: zoom in pixels per map unit over a range of 1e-7 to 1e5, zoom toward the cursor, no border, no easing and no covered edges, with rounding of picked positions and grid steps of its own. It draws on a UI Toolkit canvas, and the editor is also built as a program of its own. Sharing code with the game's camera would force one set of rules on the other and tie the editor to the game, for a few lines of coordinate conversion. They are not the same rule, so they stay apart.

### Order of work

Each step is its own commit, passes the tests on its own and is checked on its own. Steps 1 to 3 change nothing on screen.

1. **Move the rig.** `CameraRig` moves, with its `.meta`, from `Visuals` to `Camera/View`. Its class name and namespace stay, so every scene and builder keeps its reference. A pure move, committed alone.
2. **One fitting rule.** The arithmetic that fits an area to the window at any aspect ratio moves out of `CameraRig` into the camera rules, with tests. The main menu, the mission and the Sandbox (Play Mode and Edit Mode) all fit through it. Every scene shows exactly the view it shows today.
3. **Covered screen edges.** Each scene tells the camera which shares of the screen its UI covers, as listed in Shared parts and their users. The camera fits the worlds into the rest of the screen. `Battlefield.Frame` then gives only the area the worlds and what is drawn around them take, and `SandboxRun` stops widening it. Each scene, the Sandbox in Edit Mode included, still shows exactly today's view, at every window shape.
4. **Zoom and panning,** as described below, on that camera.

### The camera feature

- New feature folder `Camera`:
  - `Camera/Rules`: the camera rules (fitting, covered edges, zoom limits, the border, the starting view, movement, drag and the eases). Assembly and namespace `Squadra.Viewpoint`, plain C# with `noEngineReferences` and no references, working on its own small point and rectangle values and real seconds, so it can be tested without a scene. It is not called `Squadra.Camera`: a namespace `Squadra.Camera` would hide `UnityEngine.Camera` from every script in `namespace Squadra`, the rig's own `Camera` property included. The folder can still be `Camera`, as `MissionEditor/Missions` holds `Squadra.Missions`.
  - `Camera/View`: `CameraRig` (the view, the fit and the shake) and the camera controls (the component that reads the mouse and keyboard), in `Assembly-CSharp`.
  - `Camera/Tests`: the camera rule tests, assembly `Squadra.Viewpoint.Tests`.

  It is a feature of its own rather than part of `Visuals` because it has rules, and a rules folder in `Visuals` would move every `Visuals` script into `View`.
- The scenes decide what to show and the camera decides how. The scenes hand the camera the worlds' area, the covered edges, the starting world, and each frame whether it takes input and whether the pointer is over their UI. The camera never looks at the pause menu, the Sandbox panel or the match itself. None of the scenes works out a view of its own.
- Only the mission and the Sandbox in Play Mode have the camera controls, so in the main menu and in the Sandbox's Edit Mode no key, wheel, edge or drag can zoom or move the camera.
- **Dependencies.** The mission, Sandbox and main menu presentation depend on `Camera/View` to show their battlefield or scenery. `Visuals` (`Backdrop`) and `Audio` (`SoundLayer`) also depend on it, to place the backdrop and pan sounds by the shown view; today they depend on the rig inside `Visuals` for the same reason. `Camera/View` depends on none of them, only on its rules and Unity's input, so the graph stays acyclic. `Visuals` no longer holds the camera.

### Where zoom and panning apply

- The mission scene (`Match/Scenes/Mission.unity`) and the Sandbox scene (`Sandbox/Scenes/Sandbox.unity`) in Play Mode, with the same behaviour in both.
- The **whole-map view** is what the scene fits today: every world with what is drawn around it, clear of the covered edges.
- The main menu's camera and the Sandbox's Edit Mode view stay fixed, and the mission editor's canvas keeps its own pan and zoom unchanged.

### Zoom

- Zoom is measured as the height of the map shown on screen, in map units, so every mission is shown at the same scale whatever its map's size. Three values bound it:
  - **Starting view area**, Inspector value, first set to 17.8 × 10 units: the 16:9 view the battlefield was designed for. It is fitted to the window by the camera's fitting rule, like any other area: at 16:9 the view is exactly that, a wider window keeps the height and shows more to the sides, and a narrower one keeps the width and shows more above and below. So the starting view depends on the window's shape, never on the map's size, and no window shape starts with less of the battlefield than it was designed to show.
  - **Closest view height**, Inspector value, first set to 3.5 units (about 3× closer than the starting view at 16:9).
  - **Furthest:** the whole-map view. The view never goes further out than the whole map.
- The whole-map view is never smaller than the starting view. The starting view area takes over from the battlefield's minimum area (17.8 × 10), which keeps a small map from being blown up today: the two are the same idea, the area the battlefield was designed for, and only the starting view area remains, in the camera. A small map therefore opens exactly as it does today, showing all of it; the player can zoom in, but not further out.
- Inputs:
  - The mouse wheel and touchpad scroll zoom by an amount in proportion to the scroll, with one wheel notch a fixed zoom step (Inspector value, a factor on the view height).
  - The `+` keys (the `=`/`+` key and numpad `+`) zoom in and the `-` keys (`-` and numpad `-`) zoom out, one step per press, repeating at a steady rate while held.
  - `Home` eases to the whole-map view.
- Zoom always goes toward the centre of the screen, from every input. Where zooming out would show more than the border allows, the view slides back inside as part of the same ease.
- Zoom eases to its target over about 0.15 s (Inspector value). A new step while easing continues from where the view is, toward the new target.
- A window resize keeps the zoom (the view height in map units), recomputes the whole-map view for the new aspect ratio and moves the view back inside the border if needed.

### Moving the view

- Arrow keys and WASD move the view, diagonally with two keys at once, at a speed that looks the same on screen at every zoom (Inspector value, in view heights per second). Starting and stopping ease like zoom.
- Edge scrolling moves the view at the same speed while the cursor is within a thin strip along the edge of the window (Inspector value, first set to 10 pixels). It works only while the cursor is inside the window and the window has focus.
- Holding the middle mouse button drags the map with the cursor: the point under the cursor stays under it, without easing, until the view reaches the border. A middle-button drag never selects, cancels or sends anything; left and right clicks keep their meaning.
- All movement runs on real time: it is as fast at every game speed.
- **Border:** the view can move until the outermost worlds, with their orbits and names, are a border's distance (Inspector value, in map units) in from the uncovered part of the screen, and no further. Because the limit uses the covered edges, a world at the top or bottom of the map can be brought out from under the HUD, and in the Sandbox a world on the right out from under the panel. The same limit applies at every zoom, the whole-map view included. The space backdrop already covers the whole view wherever it is.

### Starting view

- Each mission start, restart and Next Mission, and each Sandbox run, opens at the starting view area, fitted to the window. The player's zoom and position are never saved, in `GameSettings` or elsewhere.
- The view is centred on the human player's starting world (Blue today, the first listed player in the Sandbox). When that player starts with several worlds, it is the one furthest from the centre of the whole-map view; on a tie, the first in the mission's order. Nothing assumes the human is Blue, so each player can later get their own starting view.
- If centring on that world would pass the border, the view stops at the border and the world sits off-centre toward its edge.
- Mission preparation already refuses a mission where a player owns no world, so a mission always has a starting world. A Sandbox setup can give its first player no world; the Sandbox then opens centred on the whole-map view.
- The Sandbox's Reset lays the battlefield down again and leaves the camera where it is.

### Pause, the end of a mission and other input

- Under the pause menu, in a mission and in the Sandbox, the camera takes no input. A zoom already easing settles within its ease. Like orders, camera input on the frame the pause menu closes is ignored.
- The Sandbox's own pause (Space or the panel's Pause button) leaves the camera working.
- When a mission's match ends, the view eases to the whole-map view (Inspector duration) and the camera takes no more input; the results screen is shown over it. The Sandbox never ends.
- In the Sandbox, the wheel over the panel scrolls the panel and never zooms, edge scrolling does not start while the cursor is over the panel, and no camera key works while one of the panel's controls has the keyboard. Space and M keep their meaning.
- Escape stays the pause menu's in both scenes.

### What zooms and what does not

- The battlefield zooms: worlds, Darts, routes, courses and effects. Hovering and clicking a world work at every zoom, because they already go through the camera.
- The HUD, the results scrim and the space backdrop with its sun keep their size and place on screen. They already place themselves from the shown view, scaled by its height.
- The shown view is settled before anything reads it in a frame, so the HUD and backdrop never trail the battlefield by a frame while the view moves.
- Screen shake is scaled by the zoom: its amplitudes keep their current meaning on a view 10 units high (the starting view at 16:9) and grow or shrink with the shown view's height, so a shake looks equally strong on screen at every zoom.
- Sounds pan by where they are in the shown view, as today; their volume does not change with zoom or with being off screen.

### Documentation

- `README.md`:
  - **Playing:** the camera controls in a mission (wheel and `+`/`-`, `Home`, arrow keys and WASD, middle-button drag, edge scrolling), the starting view, and that the view eases to the whole map when a mission ends.
  - **Sandbox:** the same camera in Play Mode, the wheel over the panel, the keys while typing, Space pause, Reset leaving the camera where it is, and the fixed whole-map view in Edit Mode. Its note that sliding the panel leaves the camera where it is stays true.
  - **Project layout:** `Camera` added; the camera rig removed from `Visuals`.
- `AGENTS.md`: the assembly table gains `Squadra.Viewpoint` in `Camera/Rules`.
- This specification replaces the fixed whole-map camera of two landed specifications, which each get a note pointing here: `node-rts-first-playable-spec.md` (user story 1, Map and presentation) and `mission-scene-generation-spec.md` (Camera and preserved presentation).

## Testing Decisions

Edit Mode tests in `Camera/Tests` hold the rules through the public surface of `Squadra.Viewpoint`, in terms of what the player sees. They follow `Menus/Tests/MenuStepTests.cs` for a small presentation rule tested without a scene, `Pause/Tests/GameSpeedTests.cs` for real-time behaviour, and `Match/Tests/MatchTests.cs` for one large time step equalling many small ones.

- **Fitting:** for maps of several shapes, with and without covered edges, at 16:9, 4:3 and 21:9, the fitted view is the one the game shows today in the mission, the Sandbox in Play Mode and the Sandbox in Edit Mode. The expected values are recorded from the game before steps 2 and 3 change the code.
- A scene opens at the starting view area fitted to the window (17.8 × 10 at 16:9, more height at 4:3 and 16:10, more width at 21:9), whatever the map's size, centred on the human's starting world; with several, the one furthest from the map's centre, the first on a tie; stopped at the border when centring would pass it; on the whole-map centre when the human owns no world (Sandbox). The whole-map view is never smaller than the starting view, and a small map opens on the same view as today.
- Zoom never goes closer than the closest height or further than the whole map; zooming keeps the centre, except that zooming out near a border slides the view back inside.
- No movement (keys, edge, drag) and no zoom ever takes the view past the border, at any zoom, and the border keeps the outermost worlds clear of the covered edges.
- Keyboard and edge movement cover the same share of the screen per second at every zoom, and use real seconds.
- A drag keeps the dragged point under the cursor until the view reaches the border.
- Eases reach their target within their duration, and the result is the same in one large time step as in many small ones.
- A window aspect change keeps the zoom and keeps the view inside the border.
- A held camera takes no input; a locked camera eases to the whole map and then takes no input.

The existing tests, `TypeFileConventionTests` included, run after every step and still pass.

Not covered by tests, checked by playing:

- **After steps 1 to 3:** `MainMenu/Scenes/MainMenu.unity`, `Match/Scenes/Mission.unity` and `Sandbox/Scenes/Sandbox.unity` (in Edit Mode and in Play Mode) look exactly as before at 16:9, 4:3 and 21:9 and while the window is resized, compared with screenshots taken before step 1: the menu scenery in its corner, the worlds framed clear of the HUD and the Sandbox panel, the HUD, backdrop and sun in place, shake and sound panning as before. No missing scripts or lost serialized values after the move.
- **After step 4,** in the mission (from the menu, including Restart and Next Mission) and the Sandbox:
  - Wheel, touchpad, `+`/`-` (main row and numpad), `Home`, arrow keys, WASD, middle-button drag and edge scrolling, in fullscreen and windowed mode, with the cursor leaving the window and the window losing focus.
  - The HUD and backdrop stay unchanged on screen while zooming and moving, with no frame of lag; worlds can be hovered and clicked at every zoom; a middle-button drag gives no order.
  - Shake looks the same at every zoom; sound panning follows the view.
  - The pause menu holds the camera; the end of a mission eases to the whole map behind the results screen.
  - In the Sandbox: the wheel over the panel, edge scrolling over the panel, typing a value, Space pause and Reset; in Edit Mode the view stays the whole battlefield and nothing moves it.
  - In the main menu, the wheel, the camera keys, a middle-button drag and the cursor at every edge move nothing.
  - `MissionEditor/Scenes/MissionEditor.unity`: the canvas pans and zooms as before.
  - The rebuilt mission scene and the Sandbox scene have no missing scripts or lost serialized values, and the Sandbox keeps its authored worlds.

## Out of Scope

In the backlog (`specifications/backlog.md`):

- Camera settings (movement sensitivity, screen shake Off/Standard/Immersive). Until then the Inspector values are the only tuning.
- Off-screen warnings (edge arrows, a minimap).

Decided against, and not in the backlog:

- Zoom or movement in the main menu, or in the Sandbox's Edit Mode.
- Changing the mission editor's canvas or sharing its `MapViewport` with the game's camera (see Shared parts and their users).
- Zoom toward the cursor: zoom goes toward the centre of the screen.
- Rotating the camera.

Left out, not planned; each would need its own reason to be added to the backlog:

- Pinch and touch gestures, and gamepad input: the game has neither touch nor gamepad controls.
- Following a fleet or jumping to a world.
- Hint-line text about the camera controls.
- A view for a player who has lost and only watches (a future multiplayer topic).

## Assumptions to Validate

- The first values (starting area 17.8 × 10 units, closest 3.5 units, a 10-pixel edge strip) are comfortable. They are Inspector values so they can be tuned by playing. Today's missions may fit within the starting view, so the difference shows mostly on larger maps.
- On a narrow window (4:3, 16:10) the starting view keeps the designed width, so worlds are drawn a little smaller there than at 16:9, as they are today.
- Missing an attack on a world off screen is acceptable until off-screen warnings are added.
- In the Sandbox, with the panel shown, edge scrolling cannot move the view to the right; the keys and the drag can. Check that this is not in the way.
- Being able to move the whole-map view by the border is not confusing.
- Leaving the camera where it is on the Sandbox's Reset is what a Sandbox user expects.
