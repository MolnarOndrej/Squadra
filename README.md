# Squadra

Squadra is a 2D real-time space strategy game in development with Unity 7 beta. Command fleets between planets and moons, capture territory to build more Darts, and combine forces to overwhelm enemy defenses. A Dart is the basic fighter that planets and moons produce; a fleet is a group of Darts.

In Mission 1, First Contact, you lead Blue against Red. Each side starts with one planet and 30 Darts, and a neutral moon offers a foothold. Select a world you control, then click any other world to send your entire stationed fleet. Red builds up its defenses while you expand. You win once Red owns no planet, moon or asteroid and has no Darts left anywhere, and you lose once the same is true of you. Neutral worlds and their guards never stand in the way: capturing the moon is optional, but its Dart production can give you the edge.

Mission 2, Three Corners, has three players: you lead Green against Red and Blue, each starting with a single planet in a corner of a large map and no Darts yet. A mission can have up to six players, and you win it once every opponent is out.

This file says what the game does and where everything lives. The [visual catalog](docs/visual-catalog.md) shows how it looks, and [`AGENTS.md`](AGENTS.md) says how to change it.

## Playing

Use Unity `7000.0.0b2` (see [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)). Open `Assets/Squadra/MainMenu/Scenes/MainMenu.unity` and press Play. A build starts there too.

The main menu shows the logo and the game's version (the **Version** of the Player settings) over one of six painted wallpapers, another one each time it opens. Once a campaign mission has been won, a quick-play card on the right offers the mission to play next, with its place in the campaign, its name and a small map of its worlds: **Play mission** starts it, and **Mission map** opens the [base](#base-of-operations) with the mission map already up. With the keyboard, right moves from the buttons to the card, and left back. A disabled control, such as Multi Player, a locked mission or Next Mission after a defeat, shows the press when clicked and does nothing.

In the menu:

- **Single Player** opens the [Base of Operations](#base-of-operations), the player's home between missions. Its citadel, **Command**, opens the mission map: a row of cards, one per mission, with its number, its state (completed, playable or locked), its name and what it waits for. The mission to play next is outlined, and a bar under the cards shows the campaign's progress. Mission 1 is First Contact and Mission 2 is Three Corners; Missions 3–5 are locked previews, **Coming soon**, until their mission files exist.
- **Sandbox** starts a fresh run of the [Sandbox](#sandbox). It leaves the campaign's progress, the mission map and pending unlocks as they were.
- **Settings** has General (language, **Game Speed**, and how the [camera](#playing) moves, zooms and shakes), Graphics (display mode, resolution, VSync) and Sound (master, music and effects volume, and **Mute in Background**). They are saved on this computer. Game Speed is Slow (0.5x), Normal, Fast (1.5x) or Turbo (2x): production, travel, capture, battles, the mission time, orbits and effects run at that pace, while the camera, the menus and the music keep normal time. A display change must be confirmed within 12 seconds or it is reverted. Left or Right moves a focused slider one step, and faster the longer the key is held.
- **Quit** asks for confirmation.
- The mission map and Settings have a round back button beside their title. Esc goes back too, or cancels a dialog. On the mission map, the left/right arrow keys or A/D move around the row of missions that can be played and the page arrows, when there are several pages; up/down go to the back button and return to the mission. In Settings, up from the tabs reaches the back button.

Campaign progress lasts for one session: winning a mission marks it completed until the game is closed. A mission returns to the base from its results screen, or at any time from the pause menu, with **Back to Base**.

In a mission:

- Click a world you own to select it, then click another world to send every Dart stationed there. Fleets fly directly to any other world, friendly, neutral or hostile. Travel time is the distance between their centers divided by fleet speed.
- Point at a valid destination to preview the order with an animated line between the two orbits. Click the selected world again, or right-click, to cancel.
- The glow behind a world shows its owner's color, and the count below it always says how many Darts are there. Parked Darts circle the world's equator, along its rings if it has any, and pass out of sight behind it.
- A fleet that lands on an empty or beaten world needs five seconds to capture it. One that reaches a defended hostile world fights there; see [Battles](#battles).
- Planets build one Dart a second and moons one every two seconds while owned. Asteroids never build Darts; otherwise they are held, guarded, fought over and captured like any world.
- A side stays in the match while it owns any world, an empty one included, or has Darts anywhere: stationed, capturing, fighting or in flight. You win the moment no opponent is left, however many there were, and lose the moment you are out. Should both happen at the same instant, it counts as a defeat; that cannot happen in a mission, where every player starts with a world.

The camera, in a mission and in the Sandbox:

- **Opening view:** the same scale whatever the size of the map, centred on your starting world (with several, the one furthest from the middle of the map). A map whose worlds are small, or only a little larger than that view, is shown whole (the camera style's whole-map opening limit, 1.5 times the view's height by default).
- **Zoom:** the mouse wheel, which keeps the point under the cursor where it is, or `+` and `-`, which zoom toward the centre of the screen. `Home` shows the whole map, the furthest zoom out.
- **Movement:** the arrow keys or WASD, a drag with the left mouse button, or the cursor at the edge of the window. A click counts when the button is released, unless the press has dragged the map, so a drag never gives an order. Where the map cannot move, as when all of it is shown, the cursor may stray a little during a click (the camera style's click reach, 5% of the window's height by default).
- **Limits:** the view stops a little past the outermost worlds, so that a world at the edge can be brought out from under the HUD. Once every world fits on screen in one direction, the view no longer moves that way and glides into place.
- The camera runs at the same pace at every game speed. It holds still under the pause menu and eases back to the whole map when the match ends. Impacts shake it harder the closer it is zoomed in, and not at all when they are far outside the view. The view is never saved: a restart or the next mission opens on the starting view again.
- **In Settings > General:** **Camera Movement Speed** scales how fast the keys and the edges of the window move the view, and **Camera Zoom Speed** how far each step of the wheel or of `+` and `-` zooms, both from 25% to 100%, the standard; a drag always keeps the map under the cursor. **Screen Shake** is Off, Standard or Immersive, which shakes the camera twice as hard as Standard (the camera style's immersive shake). The choice holds for [Dodge Practice](#dodge-practice) too. It changes only the camera's shaking: flashes, shockwaves and sparks stay with it Off.

When the match ends, the results panel appears over the faded battlefield:

- It shows Victory or Defeat, the mission time (time actually played) and one row per player, yours first, with **Darts destroyed** and **Darts lost**. Darts lost counts every Dart a player lost in battle, attacking or defending; Darts destroyed counts the enemy and neutral guard Darts its fleets destroyed. A battle still under way when the match ends counts the Darts lost up to that moment.
- **Next Mission** launches the mission that follows in the campaign. It is disabled after a defeat and while the following mission cannot be played; hover it to see why. It is not shown when no mission follows.
- **Restart** starts a fresh attempt at the same mission. **Back to Base** opens the [base](#base-of-operations), at Command.
- Winning the last mission of the catalog shows **Campaign Complete!** instead, with Restart and Back to Base.
- Use the mouse, or the arrow keys or Tab with Enter or Space. The **Pause Menu** button or Esc opens the pause menu over the results.

## Battles

A hostile fleet that reaches a world with Darts stationed there starts a battle. Nothing is decided on arrival: the two sides lose one Dart each at the same moment, again and again, until one side has none left.

- How long a battle lasts depends on the balance of the two sides, not on their size. Equal forces fight for eight seconds; a side outnumbered ten to one or worse falls in three seconds; anything between is in between. Three quarters of the losses fall in the first half, and the last ones come further and further apart.
- 30 against 20 leaves 10 attackers, who then start the five-second capture; 20 against 30 leaves 10 defenders in control; a tie leaves nobody, and the world stays with its owner, or neutral.
- A fleet of either side that arrives during the battle joins it at once. Earlier losses stay lost, and the rest of the battle is timed afresh, three to eight seconds, for the forces then present.
- A world being fought over produces nothing, and a capture running there stands still; both carry on from where they were if the same side still holds the world afterwards. A new winner that is not the owner starts its own capture from zero, and an owner that wins back its world has it at once.
- Darts in a battle are committed: no fleet can be launched from a contested world, and nobody retreats. Orders from other worlds work as usual, including sending more Darts to the battle.
- The world shows both sides' counts in their colors and FIGHTING, with a capture shown as paused.

Battles are between two sides. What should happen when a third faction's fleet reaches a battle has not been decided, and a mission refuses it with an error instead of guessing. It cannot come to that yet, however many players a mission has, because only you send fleets. The Sandbox, where three players can be ordered, lets such a fleet wait just outside the world until the battle is over; it then arrives as any fleet would, in that same moment.

**What you see.** An order takes effect at once: each Dart lights its main drive and banks out of the orbit onto its course without slowing down. On the way the fleet closes up into flights of up to six Darts, one in front and the others in two wings behind it. A drive that burns leaves a short wake of exhaust; a Dart that coasts is dark. A fleet that comes to fight, or to a world that isn't its own, lights up again and charges in nose first. On a long way home the flights turn over one after the other, brake tail first and turn nose first again. The defenders of a world set out in flights as well, to meet an attack. The two sides charge nose on nose, shoot, pass, break off to either side in wide bends and meet again where their ways cross. Every Dart that falls is shot down: it flies on for a moment, burns and breaks apart. Each side's ships thin out in step with its losses, and the survivors fly home and ease into the orbit. In a large fleet each visible ship, shot or explosion can stand for several Darts; the counts are always exact. So that somebody can take aim, one of the last ships, or one in a small battle, may fall up to a second and a half before the count says so.

The battle length is set on the `Game` object in the mission scene (**Battles**: shortest and longest seconds, the decisive ratio and the curve between them). How the fight is drawn and heard is set on the `Fleets` object (**Battle**: how early defenders gather, how quickly they settle, and the most shots and sounds per second). The size, spacing and look of the Darts are in `Assets/Squadra/Visuals/Styles/FleetStyle.asset`; without the Dart look it points to, a mission does not start and the Sandbox has no Darts, with the cause in the Console.

## Pausing

Click the three-line icon in the top-right corner or press Esc at any point of a mission, a victory or defeat screen included. While the menu is open the mission is frozen: production, fleets, battles, captures, the mission time, orders, animation and effects all stand still. Resuming carries on from the same moment with the same world selected.

- **Resume**, or Esc on the pause menu, returns to the mission or to its result.
- **Restart** asks for confirmation, then starts a fresh attempt at the same mission. A victory already recorded stays in the campaign.
- **Settings** is the same Settings as in the main menu. A Game Speed chosen here applies when the mission is resumed. Esc first closes an open dropdown list, then cancels a display confirmation, and only then leaves Settings. The 12-second display confirmation keeps counting while the mission is paused.
- **Back to Base** and **Quit to Desktop** ask for confirmation. An unfinished match is dropped; a victory that was already on screen stays recorded.
- These confirmations open with Cancel focused.
- The mission music keeps playing at half its level, and the menu cues sound as usual.
- In [Dodge Practice](#dodge-practice) the menu has no Restart, and Back to Base ends the run without asking: the Dart flies off to the base, which opens about two seconds later. The experience and challenge progress earned so far stay for the session.

The game keeps running while another application is in front. With **Mute in Background** checked (Settings > Sound, off by default) nothing is heard until the game is in front again; volumes, a pause and the music's place in its track are untouched.

## Sandbox

The Sandbox scene (`Assets/Squadra/Sandbox/Scenes/Sandbox.unity`) is a battlefield to tune the game's looks on and to try out how it plays, without starting a mission. It is drawn by the mission's own renderers with the shared styles, so an edit to `WorldStyle`, `OrderPreviewStyle`, `FleetStyle`, a surface, the backdrop or the post-processing shows here at once and in every mission alike.

### Setting it up

In Edit Mode the scene shows its first moment frozen, with the whole battlefield in view. Everything below is saved with the scene:

- **Worlds:** each is an object under `Sandbox/Worlds`. Move it in the Scene view; on its **Sandbox World** component set its type, surface (an ID from the world looks, such as `thalassa`; empty or one of another type for the type's first), size, owner and Darts. Duplicate a world to add one, or delete it.
- **Under way at the start**, on each world: a capture (captor and progress; the Darts stationed there are the captor's) and a battle (attacker, its Darts and where the fronts meet; with a capture as well, the captor's Darts defend and the capture is held). A capture needs Darts there and a battle needs attackers; attackers at a world with nobody stationed land as a fleet would. **Edit Mode only** is the outline a hover or a selection would draw.
- **Sandbox Preview**, on the `Sandbox` object: the space backdrop by ID, the order preview's two worlds (Edit Mode only) and the fleets on their way (from, to, owner, Darts and how far along they are). A fleet's Darts are its own, not taken from the world it set out from.
- **Behavior** lists the values the sandbox may play by instead of the game's: Dart orbit speed, fleet speed, planet and moon production, and how many Darts are drawn for a fleet (up to which count every Dart is drawn, and the most drawn at a world and in transit). Unticked, a value is the game's default as the code has it now; ticked, the value beside it is used, in the sandbox only. The limits change only how many Darts are drawn: counts, battles and results stay exact.

Something that cannot be laid down, such as a fleet without both endpoints, is named in a warning in the Console and left out. The preview itself is made when the scene opens and never saved.

### Playing it

Press Play, or choose Sandbox in the main menu, and it plays on from that moment, at the game speed in Settings. There is no AI and no victory or defeat. The camera works [as in a mission](#playing), opening on the first listed player's starting world. The toolbar sits under the **Pause Menu** button, and an arrow under it slides the side panel in and out. The mouse wheel and a press over the panel are the panel's, and no camera key works while one of its controls has the keyboard; Tab gives it the keyboard.

- The **mode** button (or M) switches between Order mode, shown by a hand, and Inspect mode, shown by an arrow pointer; a run starts in Order mode. In Order mode clicks work as in a mission for whichever player owns the world. In Inspect mode a click never sends a fleet. In both, a click on a world that does not send a fleet makes it the one the panel edits. Neutral worlds give no orders, and Darts that are capturing or fighting cannot leave.
- **Pause** (or Space) freezes the battlefield; the panel and the camera keep working. The **multiplier** shows this run's game speed and steps to the next one; the choice is not saved.
- The **circling arrow** lays the starting moment down again and keeps the run's tuning, colors, speed and view.
- **World** edits the inspected world: its stationed Darts (during a capture the captor's, during a battle the defenders', and the battle is timed afresh; none ends a capture, or lets the attackers land), its owner (which calls off a capture or battle there, the attackers gone without counting as losses), its type (everything else stays, and the new type's surface and production apply) and whether it produces Darts. A value that cannot be used is refused with the reason.
- **Players** shows each player's Darts and recolors a player from a picker; the circling arrow at the end of its row gives back its own color.
- **Tuning** sets this run's production, fleet speed, orbit speed and visible limits, starting from **Behavior**. A value the run plays by instead of the game's is lit, and its circling arrow goes back to the game's. Darts being built, in orbit and on their way carry on from where they are at the new pace.

In the pause menu, **Resume** restores the run's own pause state, and **Restart** asks first, then resets the battlefield like the circling arrow. Choosing a Game Speed in its Settings ends the run's own speed; other settings keep it. **Quit to Menu** asks first, then returns to the main menu.

Nothing done in a run is kept: the scene, the shared looks, the game's defaults and the saved settings are left as they were.

## Showcase

The Showcase scene (`Assets/Squadra/Showcase/Scenes/Showcase.unity`) shows one 3D model at a time, large and lit as Unity renders it, so that a close-up model can be judged in the game's renderer before the screens that will show it exist. It is an authoring scene: open it and press Play in the Editor. It is not in the menu or in a build. The Dart is its one model for now.

- **Camera:** drag with the left mouse button to orbit around the model, and zoom with the mouse wheel. The view uses perspective, except at the top preset, which looks straight down as the game's camera does until the first drag. The camera runs on real time whatever the game speed.
- **The panel** is the shared side panel, slid in and out by the arrow on its left edge. From the top it offers a **Model** picker (once the list holds more than one), the **View** presets (Top, Side, Front, Rear and Three-quarter), **Anti-aliasing** (Off as the game draws today, FXAA or SMAA, on top of the project's 8x MSAA), a **Turntable**, and **Points**, which shows the points the model names, for the Dart its mount points and the way its guns fire. TAA is not offered: URP turns it off for the Showcase's stacked cameras.
- Below that comes a section for each action the model offers. The Dart has all of them: **Color**; **Engine**, burning or off; **Positioning thrusters**, for pitch, roll, lift and descent; **Charge**, the glow on the guns; and **Fly the loop**, a round trip with its burns, coast and half-turns that shows the four Dodge Practice moves at each end. The flight locks the thruster and engine controls, and the turntable waits.
- **Warp**, the last section, plays the [warp](docs/visual-catalog.md#warp) with its sounds: **Away and back** lets the Dart jump away and, after a moment, come back; **In** shows the arrival alone. **Darts** adds up to 48 copies behind it, in an arrow. **Pace** slows it down, and **Moment**, the seconds since the first Dart's jump, holds it wherever it is dragged. The other actions wait until it is over. It is seen best from the Rear and Three-quarter presets.

**Adding a model.** The models are listed in `Assets/Squadra/Showcase/Models.asset`: each entry has a name, the model, and its **closest view**, the height of the view in the model's lengths when the game shows it largest. A model offers its actions through the controls in `Visuals` it carries (`IPaintControl`, `IFlightControl`, `IEngineControl`, `IBankControl`, `IChargeControl`, `INamedPoints`), so a new one only needs its entry in the list.

**Tuning.** The lights, the reflections (`Studio Reflections`, drawn by `Art/Showcase/build_studio_reflections.py`), the loop (`Showcase` object) and the camera (`Orbit Camera`) are tuned in the scene. Stopping Play Mode leaves the scene and the list as saved.

The Dart's look is one asset, `Assets/Squadra/Visuals/Models/Dart/DartLook.asset`, so that a faction can later get one of its own that behaves the same. It holds the close-up and battlefield models, the materials, the flight's timing, the engine's states, sparks and light, the thrusters, the bank and the guns' charge glow. Edit it in the Inspector, also while the Showcase plays; restart the loop to plan the trips with new flight settings. The flame's shape and color are on `Models/Dart/Materials/DartFlame.mat`. The model and its maps come from [`Art/Darts/build_dart.py`](Art/Darts/README.md). Every Dart look names the same mount points and muzzle points, so an effect asks the look where a part sits or a gun fires from.

## Base of Operations

The Base of Operations scene (`Assets/Squadra/HomeBase/Scenes/HomeBase.unity`) is the hub of the single-player game ([specification](specifications/base-of-operations-spec.md)), opened by Single Player in the main menu. Its looks are in the [visual catalog](docs/visual-catalog.md#base-of-operations).

The base floats in orbit over Aureole: a great ring with a citadel in its middle and its places on round platforms. Below it the planet's clouds drift by, slowly and all in one flow, round a great storm the base keeps its station over. Under its name a line greets the commander and says how the campaign stands. Every place has a title with an emblem, its color and a line for its state; the title of a place that can be entered stands on a plate. Pointing at a place or its title highlights it, and so do the arrow keys or WASD, which go to the nearest place that way; a card then says what the place is for. A click, Enter or the card's button flies into it:

- **Command**, the citadel, opens the mission map over the base; Esc or the back button returns. Its line names the next mission, or says that more are coming soon or that the campaign is complete. The galaxy over it and the row of lamps over its door show the campaign's progress: steady for a mission won, pulsing amber for the next, faint or dark for those to come.
- **Evasion Field, Hangar, Flight Range, Gunnery Range, Shield Lab, Fuel Depot and Repair Dock** are under construction: the card's button says **Coming soon**. On each stands what is built so far, under a hologram of the whole building, while small builder drones weld on more, faster while the place is highlighted. What they weld on stays until the game is closed. A click on one is answered by its drones and its hologram; the answer always plays to its end, and the place rests for two seconds before it answers again.

Trams, carts, crew, shuttles and the squadron go about their work the whole time, on real time whatever the Game Speed. After the first win of a mission, the squadron salutes the player once.

Back from a mission or a training, the camera starts close to the place the player left from, which is highlighted, and draws away; until the titles and the card are back in view, the base takes no input. Esc at the base leaves for the main menu.

**The places** are listed in `Assets/Squadra/HomeBase/Places.asset`: each entry has an id, a name, a color, its texts, the dock of the wheel it stands on, where its title floats, how the camera looks at it up close, its finished look or its building site, how far round it pointing still counts, whether it is built and what it leads to.

- A new entry on a free dock is a new place, with no change to the code or to the other places; the traffic makes room for it. The wide view and the titles have room for twelve places.
- Ticking **Built** on the Evasion Field opens it: it then stands finished and leads to Dodge Practice, its line shows the Dodge level, and it closes for the wait after a failed practice, counting it down.
- A built place that leads nowhere, or to a scene that is not in the build, can be looked at but not entered, and its line says **Out of service**.
- [Dodge Practice](#dodge-practice) shows the base from the same list, so a place changed here changes there too. The sky, the lights and the meteor shower are kept in each of the two scenes: a value changed in one has to be changed in the other, and a test fails until it is.
- The base reports what is wrong with the list, such as an id or a dock used twice, as it starts.
- Another scene returns to the base by calling `BaseArrival.ReturnFrom(<its scene path>)`, which arrives at the place that leads to that scene, or at Command for a mission.

The models, their surfaces, their baked light and the planet's clouds are made by scripts in [`Art/HomeBase`](Art/HomeBase/README.md), which says how to change a part, build a new place and bake again.

## Dodge Practice

The Dodge Practice scene (`Assets/Squadra/DodgePractice/Scenes/DodgePractice.unity`) is a drill in dodging with a Dart up close, which lasts as long as the Dart's shield does. Its place at the [base](#base-of-operations), the Evasion Field, is still under construction, so it can't be reached from the game and is not in a build: open the scene and press Play in the Editor. Every entry starts a fresh run, unless the player still waits after failing the last one. Its looks are in the [visual catalog](docs/visual-catalog.md#dodge-practice).

A chase camera follows the Dart from close behind. Threats come along four lanes, from the left, the right, ahead and below, each fired by a **training drone** that holds the lane. As a threat appears, a red targeting laser marks each line its shots will fly, brightens as the threat nears and flares through its **last call**, the last moment to start a move that still gets clear. A hint beside the lane shows the keys that dodge it, until a streak of 20; a hit brings the hints back. The controls show at the bottom of the screen when the drill starts and after each hit. Sounds come from the threat's side.

**Moving.** **W** or **↑** lifts the Dart, **S** or **↓** lowers it, **A** or **←** rolls it to the left and **D** or **→** to the right. A press starts a quick move that leaves at once and returns to center by itself, held or not. Only one move counts at a time. Once the Dart is back past halfway, a new press starts its move at once; a press up to about 0.12 s before that waits for it, the latest such press taking the place of an earlier one; one still earlier is dropped with a soft tick. A key has to come up before it moves the Dart again, and the two keys of a direction count as one.

**Threats.** What decides is where the Dart is when the threat arrives: a move counts once it is halfway there.

- A **bolt** flies through the Dart's middle. From the side, lifting or lowering dodges it; from below, rolling does; from ahead, any move does, and it is the rarest threat.
- A **bar** comes only from ahead and stands across the middle column, so only rolling dodges it.
- A **salvo** is several shots side by side that leave one way out: from the side only up or only down, from below and from ahead only left or only right.
- A **crossfire**, from a streak of 10, is two threats along two lanes that reach the Dart together and that one move escapes; the hints show only the keys that escape both. Each counts on its own.
- An **Orb**, an amber crystal, comes down a lane now and then instead of a threat. Stay centered, or move along its line, to catch it. Catching or missing it leaves the streak alone.

**Dodging.** A missed threat is a **dodge**: experience and one onto the streak. A move started during the threat's last call makes it a **last-call dodge**: two onto the streak and an Orb, while the drill slows for a moment. The last call is about 0.12 s long at base speed and 0.06 s at the speed cap, and a move started after it is too late. An Orb, earned or caught, gives bonus experience and one toward the Orb challenge. Every 10 onto the streak is a milestone, called out by name.

**Being hit.** The shield starts a run at 100% and nothing gives energy back: a bolt or a salvo takes 10%, a bar 25%. A hit also resets the streak and the pace, while threats already in flight can still be dodged. The shield shows its wear where it is struck and flickers below 35%; its meter turns gold at half and red at a quarter. The harder the shot, the larger and louder its impact.

**The end of a run.** At 0% the shield breaks, a commander's voice orders to abort (one of ten orders, all heard before any repeats) and the Dart flies home to the base. A panel shows the run's longest streak, Orbs, experience and time, with **Practice Again** and **Back to Base**.

**Failing closes practice for five minutes.** The panel counts down to the next Dart, and Practice Again opens when it is ready. The time runs in real time from the moment the shield broke, whatever is on screen. Entering practice meanwhile shows only the panel. Leaving a run before its shield is gone starts no wait, and closing the game ends it. Every training has this rule, each with a wait of its own.

**How it gets harder:**

- As the streak grows, new threats come faster and closer together, up to a cap; each keeps the speed it started with. At most one threat at a time needs a move, with time to see it, make the move and come back to center.
- From Dodge level 5 the pace comes in **waves**: a calm stretch of 6 launches, then a **rush** of 5 threats as close together as the rules allow and a little faster, with no Orbs, called out as it starts. Clearing it with no hit earns 50 bonus experience; a hit ends it and starts a fresh calm stretch.
- Threats come only along lanes a drone holds. At level 1 there is one drone, straight ahead, where any move escapes. After three launches a drone moves to the next free lane of its tour (ahead, left, below, right), so a beginner meets one lane at a time, and sends nothing for the second that takes. A second drone joins from level 3, a third from level 5 and a fourth from level 7, and one more from a streak of 10 and another from 25, at most one in every lane. A hit sends the streak's drones away.

**The world around it** is that of the [base](#base-of-operations), which hangs in the distance above Aureole just as the player has it: the same places finished or under construction, the same campaign above Command, the same star and the same meteor shower, whose rocks pass as fast as the drill goes. Flights of home Darts set out from the base, come home to it and pass in front of it, more of them at higher levels. No enemy comes near. The music opens up and quickens a little as the streak grows, and a hit muffles it.

The drill stands at a fixed spot in the base's own space, at its true size, so one camera sees everything. From there none of the shower's rocks flies through a lane or a drone, and nothing bright lies behind the side lanes; check both after moving the scene's `Stage` or changing the shower. The view is the same at every Dodge level on purpose: the base always has the same light, and what reads best doesn't change with the level. A tour of several views and a turning light were both mocked up and declined for it.

The card in the top-left corner shows the run's streak with the session's best, its Orbs, the shield's energy, the Dodge level with its experience, and the Orb challenge. Experience, levels, the challenge and the best streak last until the game closes or Play Mode ends. The drill runs at its own pace whatever the Game Speed. Esc or the three-line icon opens the [pause menu](#pausing).

**Tuning:**

| What | Where |
| --- | --- |
| The rules: moves, last call, pace, chances, experience, the shield's energy (0 for both hits makes the drill endless), the wait after failing (0 for none), waves, crossfires and drones (no drone levels leave every lane open). A setting that puts a last-call dodge out of reach is reported in the Console as a run starts | `Assets/Squadra/DodgePractice/PracticeTuning.asset` |
| The camera, lasers, shots, hints and shield placement; sparks and dust; the rocks close by; drones; base traffic | The scene's `Stage`, `Dodge Effects`, `Dodge Scenery`, `Training Drones` and `Dodge Traffic` |
| Where the drill is flown, and which way it heads | The position and rotation of the scene's `Stage` |
| The last call's slow motion, and the ending's quiet, orders and recordings | `Dodge Practice` in the scene, with its `Dodge Ending` |
| How a worn shield looks and breaks | `Assets/Squadra/Visuals/Materials/EnergyShield.mat` |
| Post-processing: the practice's own, a hit's, the last call's and a rush's | `PracticeLook`, `PracticeHitLook`, `PracticeLastCallLook` and `PracticeRushLook` in `Assets/Squadra/DodgePractice`, weighed in by the scene's `Practice Grade` |
| Sounds and the music's opening and pace | The scene's `Sounds`. The clips in `DodgePractice/Sounds` are rendered by **Squadra > Rebuild Dodge Practice Sounds**, except the shield's, made by `Art/DodgePractice/shield-sounds/make_shield_sounds.py` |

## Mission editor

The Mission Editor is a separate Windows program, `SquadraMissionEditor.exe`, for placing worlds and setting their starting owners and Dart counts. It needs neither Unity nor the game, and can run beside the game. The game plays the mission files the campaign catalog assigns; see [Missions in the game](#missions-in-the-game).

To build it, run **Squadra > Build Mission Editor (Windows)** in Unity. The program is written to `Builds/MissionEditor`. To try it inside Unity instead, open `Assets/Squadra/MissionEditor/Scenes/MissionEditor.unity` and press Play.

The window is a toolbar, the map, and a panel with the selected object, the mission's settings, its players and the validation messages.

- **New**, **Open**, **Save** and **Save As** work on one `.json` file per mission (Ctrl+N, Ctrl+O, Ctrl+S, Ctrl+Shift+S). Save asks for a file the first time.
- **Add Node**, then a click on the map, places a neutral planet of size 1 with no Darts. Nodes are named `N1`, `N2` and so on; a node keeps its ID for good, and deleting a node never renumbers the others.
- Click a node to select it and drag it to move it. **Delete Selected**, or the Delete key, removes it. Esc, or a right-click anywhere on the map, cancels one step at a time: first a tool that is waiting for a click, then the selection.
- Drag the background, or drag with the middle or right button, to pan. Scroll to zoom, or use **-** and **+**. **Fit to Map** shows every node.
- A selected node shows its ID, type (planet, moon or asteroid), size, owner, starting Darts and X and Y; type exact coordinates there.
- **Size** is the body's radius in game world units, from 0.1 to 5. A planet starts at 1, a moon at 0.5 and an asteroid at 0.3. Changing a node's type sets its size to the new type's default, whatever it was.
- Nodes are drawn in their owner's color, neutral ones gray, at the real size of their body: the size divided by the distance scale, in map units. Bodies may overlap; of two overlapping nodes a click picks the one added later. A body too small to see has a thin ring around it and can still be clicked.
- **Mission** holds the mission's ID, name, distance scale and **Epic Music** toggle, which picks the epic soundtrack pool. The distance scale converts the distance between node centers from map units to game units.
- **Players** lists up to six players, each with an ID, fixed once added, and one of six colors that no other player has. Removing a player that owns nodes asks first and makes those nodes neutral.
- **Validation** lists what is wrong with the mission. Warnings, such as several nodes at one position, allow saving. Click a message to select the node it identifies.

A valid value typed into a field is applied at once. Text that is not valid stays in the field, marked in red with the reason, and the mission keeps its previous value; saving, leaving the mission or selecting something else then asks whether to discard that text or go back to it. Numbers use a period as the decimal sign.

The editor does not lose work quietly:

- New, Open and closing the window (or Ctrl+Q) offer **Save**, **Discard** and **Cancel** when the mission has unsaved changes. After Save the action only goes on if the save succeeded; after Discard the mission stays open until the new or opened mission has really taken its place.
- A file that cannot be read as a mission is refused with the reasons, and the mission being edited is left as it was.
- A save writes a temporary file beside the destination and swaps it in, so a failed save leaves the previous file whole.
- If the mission's file was changed or deleted by something else since the editor opened or saved it, Save asks: **Overwrite**, **Save As** or **Cancel**.

It does not protect against the program being killed or the power failing, there is no undo, and two programs editing the same file at the same time are not supported.

### Mission files

A mission is one UTF-8 JSON file. Version 3 requires every listed field and treats names and values as case-sensitive. The reader rejects missing, duplicate and unknown fields, including `edges`, as well as values of the wrong type. Version 2 files open with regular music and are saved as version 3. A version 1 file reports an unsupported version. A failed Open leaves the current document intact.

```json
{
  "schemaVersion": 3,
  "id": "first-contact",
  "name": "First Contact",
  "epicMusic": false,
  "map": { "distanceScale": 1 },
  "players": [
    { "id": "player1", "color": "blue" },
    { "id": "player2", "color": "red" }
  ],
  "nodes": [
    { "id": "N1", "type": "planet", "size": 1, "position": { "x": -6, "y": 0 }, "owner": "player1", "darts": 30 },
    { "id": "N2", "type": "moon", "size": 0.5, "position": { "x": 0, "y": 2.5 }, "owner": null, "darts": 0 },
    { "id": "N3", "type": "planet", "size": 1.2, "position": { "x": 6, "y": 0 }, "owner": "player2", "darts": 30 },
    { "id": "N4", "type": "asteroid", "size": 0.3, "position": { "x": 2, "y": -3 }, "owner": null, "darts": 0 }
  ]
}
```

- IDs are made of ASCII letters, digits, underscores and hyphens. Node IDs are unique among nodes and player IDs among players. Set `epicMusic` to `true` for the epic soundtrack pool or `false` for the regular pool.
- `color` is one of `blue`, `red`, `green`, `yellow`, `purple`, `orange`; no two players share one. `type` is `planet`, `moon` or `asteroid`.
- `size` is the body's radius in game world units, a number from 0.1 to 5. Every node states it, one at its type's default too; a file is never given a default for a size it leaves out. There is no field for what a node produces.
- `owner` is a player's ID, or `null` for a neutral node. `darts` is a whole number from 0 to 2147483647.
- Positions are in map units, X to the right and Y up; negative and fractional values are fine. Coordinates and the distance scale may be at most 1000000000 in size, and the distance scale must be greater than 0.
- Travel distances are calculated from node coordinates and the distance scale. Numbers are written with enough precision to preserve their values when the file is saved and reopened.

## Project layout

Everything of the game is under `Assets/Squadra`, one folder per feature, which holds all that belongs to it: rules, scene components, UI files, editor tooling, scenes and tests. A feature with rules keeps them in a subfolder that is an assembly of its own without Unity dependencies, and its Unity-side scripts beside them in `View`. A feature without rules keeps its scripts at its root. [`AGENTS.md`](AGENTS.md) lists the assemblies and what may depend on what.

The campaign's mission files are the exception: Unity copies only `Assets/StreamingAssets` into a build as plain files, so they are in `Assets/StreamingAssets/Missions`. First Contact is `mission-01.json` and Three Corners `mission-02.json`.

| Folder | What it holds |
| --- | --- |
| `Match` | One mission being played. `Simulation` has the rules, with the `Match` class owning orders, time, battles, capture, production and the result; `MatchOverrides` lets the sandbox play by other values. `Preparation` turns a mission file into a playable mission and deals each world its surface. `View` draws it and sends orders; its `WorldView`, `OrderPreview`, `DartFormations` and `DartSwarm` draw the sandbox too. `Scenes` has the one scene every mission is played in |
| `Results` | The results screen shown when a match ends |
| `Pause` | The pause menu, what it can pause (`IPausableRun`), and the game clock (`GameClock`): how the Game Speed setting, a sandbox run's own speed and the pause decide how fast gameplay runs |
| `Campaign` | Finding the missions in the missions folder, which of them are completed, available or locked, the session's progress and the mission map. `Missions.asset` is the mission catalog: how many missions are planned, their worlds' looks and the scene they are played in |
| `MainMenu` | The main menu, its screens, the logo and the quick-play card |
| `Settings` | The saved settings (`GameSettings`), the only code that sets Unity's time scale, and the Settings screen |
| `Menus` | What every menu screen is built from: keyboard navigation, dialog, back button, wallpaper, icons, the shared theme and panel settings, and the side panel and color picker the Sandbox and the Showcase share |
| `Audio` | Gameplay effects, menu cues, music, and the recipes and builder that render the effects |
| `Camera` | The one camera every scene uses. `Styles/CameraStyle.asset` holds all of its tuning and is read every frame, so it can be tuned while playing |
| `Visuals` | The look all scenes share. `Styles` has the Inspector-edited looks of the battlefield, `WorldLooks.asset` lists the surfaces and backdrops, and `Models`, `Materials`, `Shaders` and `Textures` hold the rest. `Rules` decides how Darts orbit, travel, fly in flights and fight, and how a shield is struck |
| `Sandbox` | The sandbox: its session's rules, the starting setup read from the scene, the panel |
| `Showcase` | The Showcase, with its list of models |
| `Warp` | The warp by which Darts leave or arrive, alone or as a squadron, for any scene to use. `Rules` has its course and how the jump runs through a formation, `View` plays it, and `WarpLook.asset` holds its timing and materials |
| `Training` | What every training shares: the wait after a failed one |
| `DodgePractice` | The drill: its rules, stage, display, sounds and tuning |
| `HomeBase` | The base of operations: the state of its places, the timetables of its traffic, its screen. `Places.asset` is the list of places |
| `MissionEditor` | `Missions` is the mission file format, `Editing` the editor's rules, `View` the window. File selection and exit sit behind a shell, so the same editor can later be brought into the game |
| `SceneBuilding` | What the scene builders share |
| `Conventions` | The test that every source file holds one top-level type named like the file |

Four things to know before building on the shared parts:

- **Pause menu in a new scene:** draw gameplay UI below the shared pause document so its scrim covers those controls. Add shared top-right icons to `battlefieldToolbar` with the `battlefield-toolbar__button` class to reuse its layout, tooltips and input handling.
- **`EnergyShield`** is a shield that anything seen up close can put round itself, not a fleet of Darts. Its owner places it, says where, when and how hard each shot strikes and how much energy is left, and draws it on its own clock; what drains it is the owner's rule.
- **`SquadronWarp`** warps close-up models a scene already has: give it the shipped `WarpLook.asset`, the Darts (front along their X axis, flying in any direction) and, for sound, a `WarpSounds` beside it, then call `Play`. It takes over their engines, hides each model while it is light, and shows it again when it arrives. The Darts may move meanwhile, and one that has left may be destroyed; `Cruise` says how hard they burn on their way. An animation that keeps its own time calls `Begin` and then, once in every frame, `Show` with the seconds, in any order. From three Darts on they share one bow wave, and from sixty on they are drawn with less detail. `WarpEffects` below it draws the light alone, for Darts that are no models, such as those of the battlefield; 300 of them from above took under 2 ms of the graphics card's time at 3840 × 2160 on an RTX 4080 SUPER. Under the 2D renderer space is not bent, and the rest is the same.
- **3D models** need the Universal renderer (`Assets/Settings/UniversalRenderer.asset`), which the cameras of the Showcase, Dodge Practice and the base use; the game's 2D renderer cannot light them.

### Scene builders

The builders are items of Unity's **Squadra** menu. None resets an asset to its defaults: materials, styles, post-processing profiles and lists are created when missing and otherwise keep every edit. To start one over, delete it and run its builder again.

| Menu item | What it does |
| --- | --- |
| **Rebuild Mission Scene** | Regenerates the mission scene from code. Points the mission catalog at it, and lists materials newly found in the surface and backdrop folders in the world looks |
| **Rebuild Main Menu Scene** | Regenerates the menu scene and puts it first in the build, followed by the mission scene, the base and the Sandbox |
| **Rebuild Mission Editor Scene** | Regenerates the Mission Editor's scene |
| **Build Mission Editor (Windows)** | Builds the Mission Editor from its scene alone, leaving the game's scene list as it is |
| **Build Sandbox Scene**, **Build Showcase Scene**, **Build Dodge Practice Scene**, **Build Base of Operations Scene** | Make the scene, and the lists, tuning, materials and prefabs it needs, when they are missing. Once it exists the scene is the author's: running the item again adds only missing structure and points it at the shared looks, and keeps what was tuned or listed in it. Only the Sandbox and the base go into the build |
| **Rewire Results Screen**, **Rewire Pause Menu** and **Rewire Sounds In Open Scene** | Connect that one part in the open scene, adding it if it is missing, and leave the rest alone |
| **Rebuild Sound Effects**, **Rebuild Dodge Practice Sounds** | Render the generated sounds again from their recipes |

The base's builder needs the models, textures and light maps that the scripts in `Art/HomeBase` export. It bakes the sky's reflection when `SkyReflection.exr` is missing, so delete that file after changing the sky.

### Outside the game's folder

- `Art/` holds the art sources, one folder per look: scripts, `.blend` files, concept references and renders. Unity never imports them; what the game uses is exported into `Assets/Squadra`. Building a model from a concept is described in [`docs/concept-to-model.md`](docs/concept-to-model.md).
- `Checks/` holds the checks that run without an open editor: `dotnet test Checks/RuleTests` runs the rule tests without Unity, `python Checks/check.py tests` every Edit Mode test and the format check, and `python Checks/check.py scenes` plays every scene for a few seconds, reports errors and saves a picture of each. In the editor, run the tests from **Window > General > Test Runner** (EditMode).
- `docs/` holds the [visual catalog](docs/visual-catalog.md), which shows every look the game has, the [backlog](docs/backlog.md) of features agreed but not yet specified, and two notes for agents: [Driving the Unity editor from an agent](docs/agent-unity-automation.md) and [Unity tool workarounds](docs/unity-tool-workarounds.md).
- `specifications/` holds the specifications of work still to be done; one is deleted once its work has landed, and git history keeps it. New ones start from `spec-template.md`.

## Missions in the game

Every campaign mission is a Mission Editor file, played in the one shared mission scene (`Assets/Squadra/Match/Scenes/Mission.unity`). There is no scene per mission.

- **Adding a mission.** Put its file into `Assets/StreamingAssets/Missions` and start the game: nothing has to be assigned or rebuilt. In a built game the same folder is `Squadra_Data/StreamingAssets/Missions`, next to the program, and a file added there is found too. The file's `id` and its name must be the same, case included, from `mission-01` in `mission-01.json` to `mission-99`. The Mission Editor gives a new mission a long ID of its own, so set the mission's ID to the next free number and save the file under that name.
- **Order.** The number is the mission's place in the campaign, which ends with its last mission, found or planned. An ID never changes once shipped, since progress is tracked by it.
- **Planned missions.** The mission catalog (`Assets/Squadra/Campaign/Missions.asset`) sets how many missions the map shows at least (**Planned Missions**, now 5). One without a file, a gap in the numbers included, is shown as **Coming soon** and keeps the ones after it locked. Missions beyond the planned ones are shown too.
- **Preparation.** Each time the game starts, every mission in the folder is read, checked and prepared, locked ones included; a file added later waits for the next start. One that cannot be played, for example because its ID differs from its file name, is shown on the map as **Could not be loaded**, with the reason logged as an error and in the card's tooltip. It never unlocks the one after it, and the other missions load all the same. Of two files with the same ID, only the one named after it is played. A `.json` file with any other name, such as a draft, is left out of the campaign and named in a warning in the log.
- **What the game can play.** The file must be valid for the Mission Editor, and on top of that: two to six players, one of them `player1`; each of them owning at least one node; every position times the distance scale within 100000 game units either way; and at most 1000000 starting Darts in all. Worlds at the same position are logged as a warning and the mission can still start; travel between them takes no time.
- **Who plays whom.** `player1` is always you, and every other player is an opponent, whatever its ID. Everyone plays in the color the file gives it, so you can lead any of the six colors; the base and Dodge Practice show your Darts in blue all the same. The opponents give no orders of their own yet: their worlds build Darts and defend themselves.
- **The battlefield.** A node's position times the distance scale is its place in the game, with X to the right and Y up. Size is the body radius in game units.
- **Surfaces.** Each world gets a surface from its type's material folder (`Assets/Squadra/Visuals/Materials/Planets`, `Moons`, `Asteroids`), each used once before any repeats. The choice is made when the mission is prepared and kept for the run of the game. The surface also decides how the parked fleet's orbit leans: along its rings if it shows any, otherwise along its equator. To add a surface, put a material in the type's folder and run **Squadra > Rebuild Mission Scene** to list it under a stable ID. A mission needs at least one surface for each type of world it uses.
- **Space backdrop.** Each mission is given one from `Assets/Squadra/Visuals/Materials/Backdrops` in the same way. There is one so far (`Space`); to add another, put a material using the `Squadra/Space` shader in that folder and run **Squadra > Rebuild Mission Scene**. With no backdrop in the folder, no mission can be played.
- **Mission map.** **Missions per Page**, on the `Mission Map` object in the base's scene, sets how many missions one page shows (1 to 10, default 5).
- **Playing the scene on its own.** Opened and played directly, the mission scene plays the mission whose ID is set as **Standalone Mission Id** on its `Game` object (`mission-01`, First Contact) outside the campaign. It can be any file in the missions folder named like its ID, a draft the campaign leaves out included: no progress is recorded and the results offer no Next Mission.

## Sound

`SoundLayer` plays an effect when a fleet departs, arrives peacefully or starts a battle, for a battle's shots and explosions as they are shown, when a world is captured, and when the match is won or lost. The shots and explosions are limited per battle and skipped while most voices are busy. The fleet and battle effects have several takes named `Name_1.wav`, `Name_2.wav` and so on; one is picked at random each time, with a small random change in pitch and level.

**Effects.** `Assets/Squadra/Audio/Editor/SoundRecipes.cs` describes each generated effect, and **Squadra > Rebuild Sound Effects** renders them to WAV files in `Assets/Squadra/Audio/Sfx`, overwriting the previous render. Departures and arrivals are shaped from the recordings in `Assets/Squadra/Audio/Sources`; the Dart explosions are recordings used as they are (`DartDestroyed_N.ogg`). To add a take of your own, drop a file with the next number into the `Sfx` folder and run **Squadra > Rewire Sounds In Open Scene**. Effect levels are set on the scene's `Sounds` object.

**Menu cues.** `MenuAudio` plays the clips in `Assets/Squadra/Audio/UI` in every menu, the results screen and the Mission Editor's dialogs. `MenuAudioStyle.asset` in that folder sets their levels, also during Play Mode. Master scales all sound, Music every soundtrack, and Sound Effects the menu cues and gameplay effects.

**Music.** `MusicPlayer` shuffles three pools, menu, regular and epic, and plays every track of a pool once before shuffling it again. A mission and the next one share playback when they use the same pool, and a restart keeps the track playing. The Sandbox always uses the regular pool. Menu tracks have 10 seconds of silence between them.

- **Installing the tracks:** Git ignores the `Regular` and `Epic` folders, because the license restricts redistributing the files on their own ([Pixabay Content License](https://pixabay.com/service/terms/)). Download the MP3s from the `source` links in [MusicCredits.json](Assets/Squadra/Audio/Music/MusicCredits.json) and put them in `Regular` or `Epic` under `Assets/Squadra/Audio/Music/Resources/Soundtracks`, under the file names in `asset`. In Unity, set the clips' **Load Type** to **Streaming**, **Compression Format** to **Vorbis** and **Quality** to **60%**, and enable **Load In Background**. Without them, missions and the Sandbox play without music.
- **Adding music:** put clips in `Menu`, `Regular` or `Epic`, set to **Streaming**, and update `MusicCredits.json`. The game picks them up on its next launch. With an empty `Menu` folder it plays the synthesized `MenuTheme.wav`.

## Credits

- Soundtrack artists and sources are listed in [MusicCredits.json](Assets/Squadra/Audio/Music/MusicCredits.json).
- Engine, force-field and explosion recordings: "Sci-Fi Sounds" by [Kenney](https://www.kenney.nl), released under CC0.
- Menu slider tick and dialog cue: Qvantor's [UI Picker Wheel Ticks](https://freesound.org/people/Qvantor/sounds/878242/) and [UI Pop-up Open](https://freesound.org/people/Qvantor/sounds/878253/), released under CC0.
- Dodge Practice's orders to abort: an AI voice, "Jacob L. - Military & Tactical Commander", generated with [ElevenLabs](https://elevenlabs.io) on its Starter plan (`Art/DodgePractice/voice`). The shield's hum and its flicker as it runs low are shaped from takes generated there too (`Art/DodgePractice/shield-sounds/takes`).
