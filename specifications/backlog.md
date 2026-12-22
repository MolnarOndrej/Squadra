# Squadra backlog

Features agreed as worth doing but not yet specified. Each entry says what it is and why it came up. When one is picked up, give it its own specification in this folder and remove it here.

## Off-screen warnings

Show the player what happens on worlds outside the visible view: for example arrows at the screen edge pointing to an attack on one of their worlds, or a minimap.

Why: camera zoom and panning mean a mission no longer opens on the whole map, so an attack on a world the player cannot see is easy to miss. It was left out of the camera zoom specification to keep that change small; whether it is needed, and which form fits, is to be checked by playing with the zoomable camera.

## Camera settings

Add a camera section to the shared Settings (main menu and pause menu), saved with the other preferences:

- **Movement sensitivity:** how fast the view pans with the keys, edge scrolling and the middle-button drag.
- **Screen shake:** Off, Standard or Immersive.

Why: players differ in how fast they want the view to move, and some find screen shake uncomfortable while others want more of it. It was left out of the camera zoom specification because it adds saved settings and Settings controls; the zoom specification's Inspector values become the standard setting. Screen shake already exists, so its option does not have to wait for zoom.

Open questions for its specification: whether Immersive is stronger than today's shake, whether sensitivity also changes zoom speed, and whether Off also turns off other impact effects or only the shake.

## Sandbox panel keyboard navigation

Make the Sandbox panel work from the keyboard as well as with the mouse:

- Up and Down change a focused number field, such as Stationed Darts, as they do nowhere today.
- An open dropdown list starts its Up and Down moves from the selected value, not from the top of the list.
- Tab and Shift+Tab work while a dropdown list is open.
- Up and Down reach the Tuning section, as Tab and Shift+Tab already do.

Why: found while reviewing camera zoom (pull request 57). None of it comes from that change, which only keeps the arrow keys for the camera while nothing on the panel has the keyboard. It has a low priority, since the panel is meant mostly for the mouse.

## Dart progression: training, upgrades and shields

Let the player make their Darts better, as one connected feature designed together:

- **Training:** mini-games where the player trains and upgrades Darts, showing a Dart close up: still in the middle of the screen in some, moving around the screen in others. No mini-game shows it closer than the still view. The kind of feature Swords & Souls: Neverseen has for its hero is the inspiration, not something to copy.
- **A Dart in every training:** the player always flies a Dart, on the gunnery range too, where they hit targets with its own guns. Each training improves a stat that the player's Darts then have on the missions' battlefields.
- **Failing a training:** every training closes for a while once the player fails it, as [Dodge Practice](../README.md#dodge-practice) does, and only that one: the others stay open.
- **What training raises:** speed, dodging, shooting accuracy, energy shield efficiency, fuel efficiency and repair efficiency. More may come; range and critical hits are possible later ones.
- **What upgrades raise:** the weapons (attack damage), health, energy shield capacity and fuel capacity. Health is taken only while the shield is missing or used up, and a Dart whose health reaches 0 is destroyed. How and when the player gets an upgrade is open.
- **Speed:** trained on a [course flown against the clock](#speed-training), not bought as an engine upgrade. The two may be combined later.
- **Upgrades:** Darts that are bigger, stronger, better protected and so on. In single player they apply per player (the AI opponents included): every Dart of a player is the same at any moment, and an upgrade applies to that player's Darts already built. How upgrades work in multiplayer is open.
- **Shields:** energy shields drawn as a separate part around the hull, not part of the hull model.
- Upgrades may later change the Dart's look through the Dart look's mount points (a bigger engine, extra guns, a shield emitter).
- **Dodging:** Darts dodge by sidestepping on their RCS thrusters ([Dart flight](dart-flight-spec.md)). The player trains dodging in close-up mini-games, and getting better at it raises the Darts' dodge chance on the battlefield; stronger RCS clusters, an upgrade on their mount points, make sidesteps quicker and longer.

Why: the Dart is the heart of the game, and the Dart look specifications ([stage 1](dart-look-stage-1-concept-spec.md)) were shaped so the close-up model, the separate parts and the mount points are ready for this. Shields only mean something once battles are per-Dart (see Per-Dart battles). A dodge chance changes who wins, so it needs battles that are no longer decided one for one; Dart flight only shows sidesteps, with no effect on a battle.

## Single player hub

Give single player a place to come back to between missions: an orbit base, a ship or a corner of the galaxy whose parts the player clicks to go somewhere. One of them leads to the campaign's missions (a ship's deck map could be the mission map), others to the training mini-games and upgrades of Dart progression. Single Player would open the hub instead of the mission map. The kind of feature Swords & Souls: Neverseen has in its town, with buildings that open their own scenes, is the inspiration, not something to copy.

The hub also shows how long each training stays closed after the player failed it (its `Grounding`, such as `DodgeSession.Grounding`), so they see the waits where they choose what to fly rather than only on a training's end panel.

Why: Dart progression adds training and upgrades that apply across single player, and they need a home next to the missions. The idea came up while specifying the [menu look](menu-look-spec.md), which keeps Single Player opening the mission map and drops captions under the main menu buttons so that a hub can later change what Single Player leads to. The author has settled on a base of operations for the trainings: they are flown at the base, where the player chooses what to train, and [Dodge Practice](dodge-practice-range-spec.md) already flies on the base's home range, the base out of view behind the camera. Open questions for its specification: whether the missions start from the same base, a ship or a galaxy view; whether the mission map becomes part of it or stays a screen of its own; and how it shows what is new or ready.

## Galaxy conquest

Let the galaxy view change as the player conquers it. Worlds belong to systems, systems to sectors and sectors to the galaxy, and the view shows who holds each: winning missions takes a system, holding its systems takes a sector, and the front moves across the galaxy over the campaign.

Why: the game is about conquering worlds, so the campaign should show the conquest growing beyond one battlefield, and the author would like it to carry over to multiplayer later, where players or factions could fight over the same galaxy. It came up while designing the [single player hub](#single-player-hub), whose missions are to be chosen on a galaxy view; that view comes first and can stand still, and this makes it evolve. Open questions for its specification: how many layers the player really needs (systems and sectors, or only one of them); whether a mission takes one system or several take it together; whether the enemy can take a system back, and what the player does about it; what holding a sector gives, such as an upgrade or a new mission; what makes a system open to attack, for example a lane from one the player holds; how it fits missions that unlock in a fixed order; and how much of it is saved with [campaign progress](#saved-campaign-progress).

## Speed training

Train the Darts' speed on a course at the base: the player flies a Dart close up through ring gates against the clock, steering, turning and dodging what stands in the way, and getting better at it makes the Darts faster on the battlefield.

Why: the author wants speed to be earned by flying rather than bought as an engine upgrade, and it gives the base's Flight Range a training of its own, apart from dodging. Open questions for its specification: what the player steers with, since Dodge Practice only knows sidesteps between fixed spots; whether missing a gate costs time or ends the run; what counts as failing, which closes the training for a while; how much faster a Dart can get before the missions' balance has to follow; and whether an engine upgrade joins it later.

## Rocks before drones in Dodge Practice

Start Dodge Practice with something simpler than drones: rocks, coming only from ahead, which any move dodges. The [training drones](dodge-practice-range-spec.md) and the other lanes join later, once the player has the moves.

Why: a new player learns to move first and to read shooters after, and a field of drifting rocks explains itself. Today the drill opens with a drone straight ahead. Open questions for its specification: how many levels stay with rocks alone; whether rocks go on once drones fly; how a rock that must be dodged is told apart from those that only pass by, and which cue it gives in place of a drone's laser; how much of the shield it takes; and how it fits [dust and small rocks on the shield](#dust-and-small-rocks-on-the-darts-shield), which strike without being a threat.

## Training drone look

Give Dodge Practice's training drones a real model, made through the [concept-to-model](../docs/concept-to-model.md) pipeline: a gunnery drone that reads as the squadron's own training gear, keeping the placeholder's five barrels in a plus, spaced like the Dart's spots, each with a lens its targeting laser comes from, and the rail its bars leave. Maybe a few kinds as more drones join.

Why: [Dodge Practice's home range](dodge-practice-range-spec.md) brought drones that fire the shots, drawn for now as a placeholder hull made in code, since there was no model for them. Other trainings may want shooters or targets of the same family.

## Dust and small rocks on the Dart's shield

Let the dust and small rocks Dodge Practice flies through strike the Dart's shield:

- **Dust:** many grains strike at about the same time, each a tiny, brief spark of plasma on the shield, all of them sharing one faint electric crackle.
- **Small rocks:** a knock clearly weaker than a bolt's: a small impact with the shield's hum, short and quiet.

Why: hits on the shield already differ by how hard the projectile strikes, and the author wants that range used, from a grain of dust to a wide ray. The shield is ready for it (`ShieldStrength.Dust` and `ShieldStrength.Rock`, and the dust's crackle in `DodgeSounds`), but today nothing in the drill strikes it with either: dust and rocks only pass by, never across a lane. It was set aside to be made on its own. Open questions for its specification: whether they take any of the shield's energy or are only seen and heard; whether a rock can be dodged and counts for the streak; whether they come all the time, in clouds or from a certain Dodge level; and how they stay clear of the threats the player has to read.

## Per-Dart battles

Replace the count-based battle with a real simulation of each Dart: Darts move freely around the battle, turn, shoot and dodge, against several enemies at once, and shots that miss fly on through space and fade. Shots get one look of their own, not the owner's color, which upgrades may change later. Shooting gets effects of its own: the guns charge before firing (the Dart look's charge glow), and a muzzle flash and the shot start at the gun's muzzle point. Particles for these must stay affordable with hundreds of Darts.

Why: today's battle is decided by counts (one-for-one losses over one to five seconds) and the fight on screen only shows it. The author wants Darts to fight for real. It was kept out of the Dart look specifications, which only make the Dart ready for it: banking, the engine states, the separate parts, the fixed forward guns with their muzzle points and the charge glow are what a dogfight will drive. Open questions for its specification include determinism and tests, the cost with hundreds of Darts, what happens to "one drawn Dart stands for several", and third factions in a battle.

## Factions

Let factions have Darts that look different while sharing the same behavior and characteristics: each faction gets its own Dart look.

Why: the author may want factions later; not planned soon. The Dart look specifications make every look a self-contained asset with the same mount points, muzzle points, engine states and charge glow, so a faction's look plugs into the same behavior. Choosing a look per player or faction is what remains.

## Sound review and engine sounds

Review and redo the existing sounds, and add engine sounds for Darts.

Why: the author plans to revisit the game's sound, and the new Dart engine states (pushing, cruising, holding, braking) call for sounds of their own. Engine sound for dozens or hundreds of Darts needs its own decisions, such as one combined sound per fleet, levels, and how it changes with zoom, so it was kept out of the Dart look specifications. [Dodge Practice waves, crossfire and sound](dodge-practice-waves-spec.md) gave Dodge Practice layered sounds and music that opens up and quickens with the streak (its engine hum was dropped in play), synthesized like the battlefield's sounds; the review covers them too, and music written for the drill in layers that come in with the streak.

## Anti-aliasing setting

Add **Anti-aliasing** to Settings > Graphics, saved with the other preferences, offering the techniques the render pipeline (URP) has: Off, FXAA (fast, softens the whole image a little), SMAA (sharper, a little slower), MSAA at 2x, 4x or 8x (smooths the edges of models only, costs more at higher counts) and TAA (smoothest, can blur or ghost in motion).

Why: the game's worlds, routes and dots are drawn with soft edges and have needed none, so it runs with none today (MSAA off in `Assets/Settings/UniversalRP.asset`, no anti-aliasing on any camera). 3D models show stepped edges without it, as the Dart did in the Showcase, and stage 3 brings a 3D Dart to the battlefield, where players may want to trade speed for smoother edges. Open questions for its specification: the default; whether all of the techniques are worth offering or a few; how MSAA, set in the pipeline asset for every camera, and the others, set per camera, are applied at runtime to every scene's cameras; and whether the Showcase, an authoring scene, follows the setting or keeps a fixed one so reviews compare.

## Visual catalog pictures out of date

Re-render the catalog pictures of the planets and asteroids so they match what `docs/visual-catalog/render-pictures.cs` draws today, and keep them that way.

Why: running the script on the Showcase branch drew every planet and asteroid the same as the committed pictures, but with a different patch of the space backdrop behind them, up to 238 per color channel apart (the moons, the backdrop and the Dart differed by 9 or less). The script places the backdrop where the Sandbox scene frames its battlefield in Edit Mode, and that framing has changed since the pictures were committed, so any change that renders the catalog now shows the backdrop behind every body changing. To see it, run the script and compare `planet-pelagos.png` with the committed one. Open question for its change: whether the close-ups should keep the backdrop behind them at all, or show the bodies on a fixed patch of sky that no scene change moves.

## Showcase screenshots and markup

Let the author take screenshots in the Showcase that an agent can reproduce exactly, and draw on them to mark what they like and what they don't:

- **Screenshots:** a key or a panel button saves the game view as a picture, with a small file beside it recording the view: the model, the camera's preset or pose, the zoom, the paint color, the engine state, the bank and the resolution. An agent renders the same picture from that file, at the same resolution, from the editor.
- **Markup:** the author draws on a screenshot freehand, for example in one color for what they like and another for what they don't, maybe with numbered pins and short notes. The marked-up picture is saved beside the clean one, so an agent can read both.

Why: while the Dart's paint and lighting were tuned (step 2 of the [Dart's clean look](dart-clean-look-plan.md)), the agent took its captures with scripts of its own that don't always match the author's view, so the author's feedback came as words ("reflecting way too much light") rather than marked-up pictures. Open questions for its specification: where the pictures are saved and how an agent finds the newest; a key, a button or both, and whether the side panel shows in the picture; which drawing tools (pens, colors, pins, text, undo); whether the Sandbox and the mission scene need it later; and how the comparison sheets shown at visual gates fit in.

## Fleet travel range and fuel

Play direct-travel maps before deciding whether fleets should have a maximum range or spend fuel on each launch. A range limit could make staging worlds matter again. Consumable fuel would let players trade a long flank now against the ability to reinforce later.

## Equatorial orbits

Let parked Darts orbit along their world's equator instead of circling it flat on the map: a flattened ellipse matching the world's tilt, like its rings (`_RingRoll`, `_RingOpening`), with Darts passing in front of the globe and hidden behind it.

Why: the author prefers it to today's flat circling. It came up while settling what holds a parked Dart in its orbit in [Dart flight](dart-flight-spec.md), which answers that with gravity and keeps orbits flat; it was kept out of that specification because it reaches well beyond flight. Open questions for its specification:

- **Flight:** trips leave and join an orbit out of the map's plane, so Darts pitch and move up and down on the RCS clusters' up and down ports, which Dart flight adds but leaves unused. Whether a Dart may roll for it, which Dart flight rules out for turns; and departures from behind the globe.
- **Formations:** `DartFormations.OrbitPlace` and its three lanes: whether outer lanes turn slower as under gravity, and the lane that turns the other way round. Where battle fronts form, and in which plane survivors return to orbit.
- **Drawing:** the battlefield uses the 2D renderer and a camera looking straight down, so in front of and behind the globe has to be drawn by order, for example in two passes, for Darts, dots and effects; and whether a fleet still reads with half of it hidden.
- **Everything that shows orbits:** the Sandbox's orbit speed, the main menu's scenery, stage 3 of the Dart look, `README.md` and the visual catalog.

## Saved campaign progress

Keep the campaign's progress when the game closes: which missions are won and which unlocks the mission map has already shown, so a new launch picks up where the player left off instead of starting at Mission 1.

Why: campaign progress lasts one session today (the [main menu specification](main-menu-spec.md) left saving out of scope), and the author plans to add saving. The [menu look](menu-look-spec.md)'s quick-play card is for a returning player and the campaign moods color the menus by progress, so both pay off only once progress outlasts a launch. Open questions for its specification: where it is saved and in what format (next to the preferences or a file of its own); what happens to a saved mission id that the catalog no longer has, and to progress when missions are added or reordered; one profile or several save slots; a way to reset the campaign; and whether Dart progression's upgrades are saved with it.

## Saved practice progress

Keep Dodge Practice's progress when the game closes, in a file: the dodge experience, and with it the Dodge level, the Orbs toward the challenge and the best streak, saved before the player quits to the menu or the desktop, so a new launch carries on from them.

Why: practice progress lasts one session today, like the campaign's. The author plans to save it to a file, so practice's Quit to Desktop already says only that the game will close and never warns that practice progress will be lost. Open questions for its specification: whether it shares a file with saved campaign progress, saving the totals and working the level out from them so a retuned level still lands right, and a way to reset it.

## Campaign moods

Recolor the menus as the campaign goes on, from cool blue to red for the hardest, last missions. A mission's place in the campaign, from 0 for the first to 1 for the last, picks one of four moods in steps of a quarter: Frontier (the [menu look](menu-look-spec.md)'s blue), Dusk (violet and indigo), Ember (warm peach and coral, a glowing planet edge) and Red Giant (near-black and crimson, a large red star). The last mission is always Red Giant, however many missions there are. The main menu takes the mood of the next mission to play, and each card on the mission map takes its own mission's mood, so the map runs from blue to red. Sandbox and Settings stay Frontier. In Red Giant the backdrop is red but the focus stays a hot orange-gold, so red keeps meaning the enemy and the focus stays readable.

Why: the author wants the campaign's rising difficulty to show, without knowing yet how many missions there will be. The menu look puts every color in named colors so that a mood only swaps them (one USS class per mood). Mockups of the four moods and the mission map are on the design canvas next to the menu look's. It waits for the menu look, and pays off fully once campaign progress is saved across launches. Open questions for its specification: whether the pause menu and results take the mood of the mission being played, and what the menu shows after the last mission is won.
