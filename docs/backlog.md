# Squadra backlog

Features agreed as worth doing but not yet specified. Each entry says what it is and why it came up. When one is picked up, give it its own specification in `specifications/` and remove it here.

## Off-screen warnings

Show the player what happens on worlds outside the visible view: for example arrows at the screen edge pointing to an attack on one of their worlds, or a minimap.

Why: camera zoom and panning mean a mission no longer opens on the whole map, so an attack on a world the player cannot see is easy to miss. It was left out of the camera zoom specification to keep that change small; whether it is needed, and which form fits, is to be checked by playing with the zoomable camera.

## Camera settings

Add a camera section to the shared Settings (main menu and pause menu), saved with the other preferences:

- **Movement sensitivity:** how fast the view pans with the keys and edge scrolling.
- **Screen shake:** Off, Standard or Immersive.

Why: players differ in how fast they want the view to move, and some find screen shake uncomfortable while others want more of it. It was left out of the camera zoom specification because it adds saved settings and Settings controls; today's Inspector values become the standard setting. Screen shake already exists, so its option does not have to wait for zoom.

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
- **Orbs:** every training rewards good timing with Orbs, as Dodge Practice does. An Orb gives bonus experience for the stat being trained and counts toward that training's own challenge. Each training sets how they are earned.
- **What training raises:** speed, dodging, shooting accuracy, energy shield efficiency, fuel efficiency and repair efficiency. More may come; range and critical hits are possible later ones.
- **What upgrades raise:** the weapons (attack damage), health, energy shield capacity and fuel capacity. Health is taken only while the shield is missing or used up, and a Dart whose health reaches 0 is destroyed. How and when the player gets an upgrade is open.
- **Speed:** trained on a [course flown against the clock](#speed-training), not bought as an engine upgrade. The two may be combined later.
- **Upgrades:** Darts that are bigger, stronger, better protected and so on. In single player they apply per player (the AI opponents included): every Dart of a player is the same at any moment, and an upgrade applies to that player's Darts already built. How upgrades work in multiplayer is open.
- **Shields:** energy shields drawn as a separate part around the hull, not part of the hull model.
- Upgrades may later change the Dart's look through the Dart look's mount points (a bigger engine, extra guns, a shield emitter).
- **Dodging:** Darts dodge by sidestepping on their positioning thrusters. The player trains dodging in close-up mini-games, and getting better at it gives each of the player's Darts a small, capped chance to evade a shot on the battlefield; stronger thrusters, an upgrade on their mount points, make sidesteps quicker and longer.

Why: the Dart is the heart of the game, and the [Dart's close-up model](../Art/Darts/README.md) was made with its separate parts and mount points ready for this. Shields only mean something once battles are per-Dart (see Per-Dart battles). A dodge chance changes who wins, so it needs battles that are no longer decided one for one; today's sidesteps are only shown, with no effect on a battle.

## Galaxy conquest

Let the galaxy view change as the player conquers it. Worlds belong to systems, systems to sectors and sectors to the galaxy, and the view shows who holds each: winning missions takes a system, holding its systems takes a sector, and the front moves across the galaxy over the campaign.

Why: the game is about conquering worlds, so the campaign should show the conquest growing beyond one battlefield, and the author would like it to carry over to multiplayer later, where players or factions could fight over the same galaxy. It came up while designing the [base of operations](../specifications/base-of-operations-spec.md), whose Command place opens the mission map for now and is meant to open a galaxy view later; that view comes first and can stand still, and this makes it evolve. Open questions for its specification: how many layers the player really needs (systems and sectors, or only one of them); whether a mission takes one system or several take it together; whether the enemy can take a system back, and what the player does about it; what holding a sector gives, such as an upgrade or a new mission; what makes a system open to attack, for example a lane from one the player holds; how it fits missions that unlock in a fixed order; and how much of it is saved with [campaign progress](#saved-campaign-progress).

## Speed training

Train the Darts' speed on a course at the base: the player flies a Dart close up through ring gates against the clock, steering, turning and dodging what stands in the way, and getting better at it makes the Darts faster on the battlefield.

Why: the author wants speed to be earned by flying rather than bought as an engine upgrade, and it gives the base's Flight Range a training of its own, apart from dodging. Open questions for its specification: what the player steers with, since Dodge Practice only knows sidesteps between fixed spots; whether missing a gate costs time or ends the run; what counts as failing, which closes the training for a while; how much faster a Dart can get before the missions' balance has to follow; and whether an engine upgrade joins it later.

## Opening the Evasion Field

Let the player fly [Dodge Practice](../README.md#dodge-practice) from the [base of operations](../README.md#base-of-operations): tick **Built** on the Evasion Field in the base's list of places and add the drill's scene to the build.

Why: seven of the base's eight places can only be looked at, and the drill, flown beside the base now, would be the second thing to do there. The way there and back works in the Editor with the tick set for a trial; it was never tried in a built game. Open question: whether it opens with the drones first, as the drill is today, or waits for [the rocks](#rocks-before-drones-in-dodge-practice).

## Rocks before drones in Dodge Practice

Start Dodge Practice with something simpler than drones: rocks, coming only from ahead, which any move dodges. The [training drones](../README.md#dodge-practice) and the other lanes join later, once the player has the moves.

The [base of operations](../specifications/base-of-operations-spec.md#the-evasion-field) sets the two stages: the player first flies inside the meteor shower that passes the base, and once skilled moves to open space and dodges the drones' shots. At the base, the doors of the drones' hangar then open only when the player reaches the drones, and the Dart seen from there practices where the player does.

Why: a new player learns to move first and to read shooters after, and a field of drifting rocks explains itself. Today the drill opens with a drone straight ahead. Open questions for its specification: which level or feat moves the player on to the drones, and whether they can go back to the shower; how a rock that must be dodged is told apart from those that only pass by, and which cue it gives in place of a drone's laser; how much of the shield it takes; and how it fits [dust and small rocks on the shield](#dust-and-small-rocks-on-the-darts-shield), which strike without being a threat.

## Building sites that open with progress

Let the player see that the base grows because of what they do: the building sites get on with the campaign, and a place opens when its building is finished.

Why: today the drones' work stays only while the game runs and leads to nothing, so a building site is a promise without a date. The [base of operations](../specifications/base-of-operations-spec.md) is meant to show the player's progress. It needs [saved campaign progress](#saved-campaign-progress) first. Open questions for its specification: whether missions won, trainings or a currency move a building on; whether the player chooses what is built next; how much of a building each step adds, and whether it is shown when the player comes home.

## Flying out to a mission

When the player starts a mission from the base, show the squadron setting out in place of today's short fade: a fleet of Darts flies away from the base in formation and [warps out](#warp-effect), and the mission opens after it. The commander sends the fleet off with a spoken line, in the voice that orders to abort at the end of [Dodge Practice](../README.md#dodge-practice).

Why: nothing connects the base with the battlefield today, and this shows the player's own fleet going from one to the other. Two parts of it exist: five Darts already pass the base in an arrow and burn as they leave, as the salute after a first win (`BaseSalute`), and `Art/DodgePractice/voice/speak_abort_orders.py` records lines in the commander's voice. The base has no gate that fleets leave through, by the author's choice, so the fleet warps out in open space. Open questions for its specification: how long it lasts and whether the player can skip it; whether it plays every time; what happens with missions started without the base, by Next Mission or from the main menu's quick-play card; how many lines there are, and whether they fit the mission; and whether the fleet is seen coming out of warp at the battlefield.

## Warp effect

Give Darts a warp: a look and a sound for a fleet that jumps away, and maybe for one that arrives.

Why: [flying out to a mission](#flying-out-to-a-mission) needs it first. It is probably a feature of its own, so that other scenes can use it later. Open questions for its specification: what it looks like, chosen from concept pictures; whether the whole fleet jumps at once or one Dart shortly after another; whether arriving looks different from leaving; and whether it is only seen close up or also from above on the battlefield, where it has to stay affordable with hundreds of Darts.

## A livelier planet below the base

Improve the look of Aureole below the [base of operations](../README.md#base-of-operations) with finer details and weather, so that it looks like an active planet, at the standard of the base above it:

- **Weather:** something is going on in the clouds, such as a storm that turns and changes while the player watches.
- **Planet details:** finer clouds and rings, and movement in them, such as the rings slowly rotating.
- **No signs of people:** no lights, ships or buildings on the planet or in its clouds. The life of people belongs to the base.

Why: the planet is a big part of the picture at the base, where the player keeps coming back, so it needs detail to match. Today it hardly changes ([what it looks like](visual-catalog.md#base-of-operations)): the clouds are one tiling picture, laid over itself at two sizes and creeping along slowly, the storms are swirls that keep their shape, and the rings take over four hours to turn once. Only soft lightning and a thin aurora move on the dark side. Open questions for its specification: which weather there is besides storms, and whether clouds get real height and shadows; how fast the storms and the rings turn, so that it shows and the planet still looks huge; how much may move before the base and its titles stop standing out ([readability](#base-of-operations-readability)); and what it may cost, since the sky is worked out for every pixel ([performance](#base-of-operations-performance-on-weaker-computers)). Dodge Practice shows the same sky, so it has to be checked there too.

## Keyboard focus after clicking a place at the base

When the player clicks a building, move keyboard focus to its title, even if it is under construction. Check by moving from Command toward the card's Enter button, clicking the Repair Dock building on the way and pressing Enter immediately. The Repair Dock should stay selected and the mission map should stay closed.

The base ignores places the pointer crosses on its way to the card. A click during that move can change the card while leaving keyboard focus on Command. Verify this with a mouse and keyboard in Play Mode.

## Base titles near the top of the screen

Keep the base's titles clear of one another and inside the window when there is too little room to lift one above another. Check the final positions of all twelve titles with two close together near the top edge, including while the camera sways.

The current check separates titles before the screen edges come into play. Moving a title back inside the window can put it over its neighbor again.

## Time between a building's answers to clicks

Let a building finish its answer to a click and rest for the full time set in the scene before it answers again. Check repeated clicks at 10 frames a second and after a long frame.

The lights and builder drones advance by at most 50 milliseconds per frame, while the rest timer counts all elapsed time. At 10 frames a second the Fuel Depot can accept another click with 1.2 seconds of its first pulse still to run. Start the rest when the answer finishes or use the same clock for both.

## Base of Operations readability

Go over the base's titles and picture on more screens than the one it was made on:

- **Building sites:** whether seven titles that say "Under construction" can be quieter, so that what can be entered stands out more.
- **Bright clouds:** the contrast of the titles that lie over the planet's lit side.
- **Solar wings:** the slight shimmer of their thin edges at 1080p while the camera moves, about 800 of the picture's 2 million pixels. An [anti-aliasing setting](#anti-aliasing-setting) may be the answer.
- **Narrow and very wide windows:** the wide view, the titles and the card at 4:3, 21:9 and 32:9.

Why: a review of the finished base raised them. The base was judged in 16:9, mostly from still pictures, and of these only the shimmer was measured.

## Base of Operations performance on weaker computers

Measure the base where it is likely to be slow, then set a budget for it: frame time on an integrated or older graphics card, memory allocated per frame once everything flies, how hard the graphics card works while the player only looks, and whether memory grows over many trips to a mission and back.

Why: the base was measured only on the author's computer, which has a strong graphics card. Open questions for its specification: which computer is the slowest the game is meant for, and what gives way first there (the crowd of small traffic, the shadows, the resolution or the frame rate).

## Base of Operations sounds

Give the base sounds of its own under the menu's music: a quiet ambience of the station, something for flying into Command and the galaxy lighting up, and the squadron passing in its salute.

Why: the base looks alive but is silent apart from the music and the menu's clicks. The specification left its sounds out. Open questions for its specification: whether the sound of a shuttle or a drone follows how close the camera is, how the sounds go down as the mission map opens, and how it fits the [sound review](#sound-review-and-engine-sounds).

## Checks of the base's content

Let the checks in `Checks` find a broken entry in the base's list of places before anybody plays: a dock that isn't on the wheel, a model without the marks its lights, drones and lines look for, and a built place whose scene is not in the build.

Why: the base reports these as it starts, so they are found only when somebody opens it and reads the log. More places will be added over time. Open questions for its specification: whether it is an Edit Mode test or a part of `check.py`, since the test assemblies don't see the presentation code.

## The base's light when its scene is opened alone

Make the Base of Operations scene look the same when it is opened directly in the editor as when the player comes to it from the main menu.

Why: started directly, the scene gets about a third of its ambient light ([editor notes](unity-tool-workarounds.md)), so a look judged there comes out too dark. The game itself is not affected. The base is the only scene lit this way. Open question for its specification: whether the scene can set its ambient light itself as it starts.

## Training drone look

Give Dodge Practice's training drones a real model, made through the [concept-to-model](concept-to-model.md) pipeline: a gunnery drone that reads as the squadron's own training gear, keeping the placeholder's five barrels in a plus, spaced like the Dart's spots, each with a lens its targeting laser comes from, and the rail its bars leave. Maybe a few kinds as more drones join.

Why: [Dodge Practice's home range](../README.md#dodge-practice) brought drones that fire the shots, drawn for now as a placeholder hull made in code, since there was no model for them. Other trainings may want shooters or targets of the same family.

## Dust and small rocks on the Dart's shield

Let the dust and small rocks Dodge Practice flies through strike the Dart's shield:

- **Dust:** many grains strike at about the same time, each a tiny, brief spark of plasma on the shield, all of them sharing one faint electric crackle.
- **Small rocks:** a knock clearly weaker than a bolt's: a small impact with the shield's hum, short and quiet.

Why: hits on the shield already differ by how hard the projectile strikes, and the author wants that range used, from a grain of dust to a wide ray. The shield is ready for it (`ShieldStrength.Dust` and `ShieldStrength.Rock`, and the dust's crackle in `DodgeSounds`), but today nothing in the drill strikes it with either: dust and rocks only pass by, never across a lane. It was set aside to be made on its own. Open questions for its specification: whether they take any of the shield's energy or are only seen and heard; whether a rock can be dodged and counts for the streak; whether they come all the time, in clouds or from a certain Dodge level; and how they stay clear of the threats the player has to read.

## Per-Dart battles

Replace the count-based battle with a real simulation of each Dart: Darts move freely around the battle, turn, shoot and dodge, against several enemies at once, and shots that miss fly on through space and fade. Shots get one look of their own, not the owner's color, which upgrades may change later. Shooting gets effects of its own: the guns charge before firing (the Dart look's charge glow), and a muzzle flash and the shot start at the gun's muzzle point. Particles for these must stay affordable with hundreds of Darts.

The battle decides how each shot ends, and the drawing only shows it. Agreed so far:

- **Miss:** the bolt flies straight on past the target and slowly fades, without steering, a sudden end or sparks.
- **Dodge:** looks like a miss, even if the drawn bolt briefly overlaps the dodging Dart: that Dart shows no hit on its hull or shield.
- **Hit on the hull:** the bolt ends where it meets the hull, in a small spray along its way.
- **Hit on the shield:** the bolt ends at the shield's surface and only the shield answers it. No bolt or sparks reach the hull behind it.

Why: today's battle is decided by counts (one-for-one losses over three to eight seconds) and the fight on screen only shows it, although its Darts already [fly in flights and shoot each other down](../Art/Darts/README.md#battles-in-motion). The author wants Darts to fight for real. It was kept out of the Dart look specifications, which only make the Dart ready for it: banking, the engine states, the separate parts, the fixed forward guns with their muzzle points and the charge glow are what a dogfight will drive. Open questions for its specification include determinism and tests, the cost with hundreds of Darts, what happens to "one drawn Dart stands for several", and third factions in a battle.

Hit points, shields and weapon strength are planned as well. The drawing is ready for the longer fights they bring. It no longer assumes that both sides lose the same or at even intervals: it asks the battle, for each side, when its next losses fall (`Battle.TimeToLoss`) and how many are left at the end (`Battle.SurvivorsOf`), and starts afresh when that changes (`Battle.Reckonings`). It was tried with battles of up to a minute and with sides that lose different numbers. What still has to change for them:

- The match itself takes Darts in pairs: `Battle` schedules pairs, and the `BattleCasualties` event and the battle report count them. With unequal losses each side needs its own schedule.
- The drawing needs to know a loss 1.9 seconds ahead (`BattleLosses.Foresees`), to put an enemy behind it in time. If hits decide a battle as they land, the match has to settle them that much ahead, or the drawing has to follow.
- A bolt either kills or passes by. One that hits a shield or only damages a Dart has no look yet.
- In a large fleet one drawn ship stands for several Darts, so its damage has to be shown in some other way than theirs.

## Factions

Let factions have Darts that look different while sharing the same behavior and characteristics: each faction gets its own Dart look.

Why: the author may want factions later; not planned soon. The Dart look specifications make every look a self-contained asset with the same mount points, muzzle points, engine states and charge glow, so a faction's look plugs into the same behavior. Choosing a look per player or faction is what remains.

## Sound review and engine sounds

Review and redo the existing sounds, and add engine sounds for Darts.

Why: the author plans to revisit the game's sound, and the new Dart engine states (pushing, cruising, holding, braking) call for sounds of their own. Engine sound for dozens or hundreds of Darts needs its own decisions, such as one combined sound per fleet, levels, and how it changes with zoom, so it was kept out of the Dart look specifications. [Dodge Practice](../README.md#dodge-practice) already has layered sounds and music that opens up and quickens with the streak (its engine hum was dropped in play), synthesized like the battlefield's sounds; the review covers them too, and music written for the drill in layers that come in with the streak.

## Anti-aliasing setting

Add **Anti-aliasing** to Settings > Graphics, saved with the other preferences, offering the techniques the render pipeline (URP) has: Off, FXAA (fast, softens the whole image a little), SMAA (sharper, a little slower), MSAA at 2x, 4x or 8x (smooths the edges of models only, costs more at higher counts) and TAA (smoothest, can blur or ghost in motion).

Why: players should be able to trade smoother edges for better performance. Mission and Sandbox draw with 8x MSAA. The [Off and 8x comparison](../Art/Darts/renders/battlefield/lighting/samples.png) shows stepped wing and nose edges with MSAA off. 2x and 4x have not been compared.

Compare Off, 2x, 4x and 8x in Mission and Sandbox. Verify the effective sample count and measure GPU frame time on representative hardware. At opening and closest zoom, check blue, red and neutral Darts alone and in fleets against bright and dark backgrounds. Watch for shimmer during turns and slow movement, and check that silhouettes and owner colors stay readable even with AA off. Evaluate 4x as the default and 8x as an optional higher-quality setting. If lower settings hurt readability, test shader edge smoothing on the Darts and measure its cost.

Open questions for its specification: the default after these comparisons; whether all of the techniques are worth offering or a few; how MSAA, set in the pipeline asset for every camera, and the others, set per camera, are applied at runtime to every scene's cameras; and whether the Showcase, an authoring scene, follows the setting or keeps a fixed one so reviews compare.

## Visual catalog pictures out of date

Re-render the catalog pictures of the planets and asteroids so they match what `docs/visual-catalog/render-pictures.cs` draws today, and keep them that way.

Why: running the script on the Showcase branch drew every planet and asteroid the same as the committed pictures, but with a different patch of the space backdrop behind them, up to 238 per color channel apart (the moons, the backdrop and the Dart differed by 9 or less). The script places the backdrop where the Sandbox scene frames its battlefield in Edit Mode, and that framing has changed since the pictures were committed, so any change that renders the catalog now shows the backdrop behind every body changing. To see it, run the script and compare `planet-pelagos.png` with the committed one. Open question for its change: whether the close-ups should keep the backdrop behind them at all, or show the bodies on a fixed patch of sky that no scene change moves.

## Showcase screenshots and markup

Let the author take screenshots in the Showcase that an agent can reproduce exactly, and draw on them to mark what they like and what they don't:

- **Screenshots:** a key or a panel button saves the game view as a picture, with a small file beside it recording the view: the model, the camera's preset or pose, the zoom, the paint color, the engine state, the bank and the resolution. An agent renders the same picture from that file, at the same resolution, from the editor.
- **Markup:** the author draws on a screenshot freehand, for example in one color for what they like and another for what they don't, maybe with numbered pins and short notes. The marked-up picture is saved beside the clean one, so an agent can read both.

Why: while the Dart's paint and lighting were tuned, the agent took its captures with scripts of its own that don't always match the author's view, so the author's feedback came as words ("reflecting way too much light") rather than marked-up pictures. Open questions for its specification: where the pictures are saved and how an agent finds the newest; a key, a button or both, and whether the side panel shows in the picture; which drawing tools (pens, colors, pins, text, undo); whether the Sandbox and the mission scene need it later; and how the comparison sheets shown at visual gates fit in.

## Fleet travel range and fuel

Play direct-travel maps before deciding whether fleets should have a maximum range or spend fuel on each launch. A range limit could make staging worlds matter again. Consumable fuel would let players trade a long flank now against the ability to reinforce later.

## Owner ring look

Give the ring that shows a world's owner a new look, or replace it with something else that does its job.

Why: the Darts' [orbits](../Art/Darts/README.md#orbits) are tilted now, so the round ring no longer frames them. The author plans new visuals for it, and it is hidden until then, with a stronger aura showing the owner's color. In a [prototype](../Art/Darts/renders/battlefield/orbits/ownership.webp), today's ring laid in the tilted orbit, passing behind the globe with the Darts, tied the owner, the orbit and the fleet together and stayed clear at whole-map zoom. Open questions for its specification: whether it lies in the orbit or stays round, how it goes with planetary rings and with the capture and selection rings, what a neutral world shows, and whether the aura goes back to its former strength.

## Saved campaign progress

Keep the campaign's progress when the game closes: which missions are won and which unlocks the mission map has already shown, so a new launch picks up where the player left off instead of starting at Mission 1.

Why: campaign progress lasts one session today, and the author plans to add saving. The main menu's quick-play card is for a returning player and the campaign moods color the menus by progress, so both pay off only once progress outlasts a launch. Open questions for its specification: where it is saved and in what format (next to the preferences or a file of its own); what happens to a saved mission id that the catalog no longer has, and to progress when missions are added or reordered; one profile or several save slots; a way to reset the campaign; and whether Dart progression's upgrades are saved with it.

## Saved practice progress

Keep Dodge Practice's progress when the game closes, in a file: the dodge experience, and with it the Dodge level, the Orbs toward the challenge and the best streak, saved before the player quits to the menu or the desktop, so a new launch carries on from them.

Why: practice progress lasts one session today, like the campaign's. The author plans to save it to a file, so practice's Quit to Desktop already says only that the game will close and never warns that practice progress will be lost. Open questions for its specification: whether it shares a file with saved campaign progress, saving the totals and working the level out from them so a retuned level still lands right, and a way to reset it.

## Campaign moods

Recolor the menus as the campaign goes on, from cool blue to red for the hardest, last missions. A mission's place in the campaign, from 0 for the first to 1 for the last, picks one of four moods in steps of a quarter: Frontier (today's blue), Dusk (violet and indigo), Ember (warm peach and coral, a glowing planet edge) and Red Giant (near-black and crimson, a large red star). The last mission is always Red Giant, however many missions there are. The main menu takes the mood of the next mission to play, and each card on the mission map takes its own mission's mood, so the map runs from blue to red. Sandbox and Settings stay Frontier. In Red Giant the backdrop is red but the focus stays a hot orange-gold, so red keeps meaning the enemy and the focus stays readable.

Why: the author wants the campaign's rising difficulty to show, without knowing yet how many missions there will be. The menu look puts every color in named colors so that a mood only swaps them (one USS class per mood). Mockups of the four moods and the mission map are on the design canvas next to the menu look's. It waits for the menu look, and pays off fully once campaign progress is saved across launches. Open questions for its specification: whether the pause menu and results take the mood of the mission being played, and what the menu shows after the last mission is won.
