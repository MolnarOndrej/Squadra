# Squadra base of operations

> **Changed after playing the rough base (2026-12-23).** The [README](../README.md#base-of-operations) describes what stands now.
>
> - **The Evasion Field is under construction at first,** like the other six. Its finished look, its line and its way to Dodge Practice are kept for when it opens, and Dodge Practice joins the build then. Before that, the drill is to [look as if it were flown next to the base](backlog.md#dodge-practice-in-the-bases-surroundings).
> - **No cranes and no scaffolding.** Nothing weighs anything up there. A building site shows what is built so far under a hologram of the whole building, and small builder drones carry the parts over and weld them in. This replaces the cranes, scaffolding and welders below and in the building sites' picture.
> - **Every place but Command has an unseen area,** a little wider than its platform and building, in which pointing means that place, also where Command's horns reach across it.
> - **The arrow keys follow a rule of the base's own,** since UI Toolkit's choice left most places out of reach.
> - **The switch over (step 6) came early:** Single Player opens the base, and missions and Dodge Practice lead back to it.
> - **The galaxy above Command shows the campaign:** its missions are worlds along one arm, won, next or still to come.
> - **Command never falls silent:** after an unlock its line names the new mission, and with none left to play it says "More missions coming soon" or "Campaign complete". A line under the base's name greets the commander with how the campaign stands.
> - **What can be entered stands out:** its title is larger and has an edge in its color. On a building site's card the locked button says "Coming soon" in place of "Enter".
> - **The lights come on from the citadel outward** when the player arrives from the main menu.
> - **Squadrons fly here with the battlefield Dart:** a patrol of five passes in formation, a pair keeps watch from the outer platform, three stand in the Hangar, and the commander's own Dart, number 07, turns on the turntable before it. They coast, steer with nozzles and banking, and move as one.
> - **What is built stays built:** the plates the drones weld on stay on their buildings as long as the game runs, also through a mission.
> - **A row of lamps over Command's door** counts the campaign's missions, like the worlds in the galaxy above it.
> - **Traffic gives way to a new place.** The left shuttle and the pair on watch use the two free platforms, and stay away once a place stands there.
> - **A place whose destination is missing** is out of service: it can be looked at but not entered.

## Problem Statement

Single Player opens a row of mission cards on a wallpaper. Between missions the player has no place of their own: nothing shows that they command a squadron, and nothing leads to the trainings and upgrades planned in [Dart progression](backlog.md#dart-progression-training-upgrades-and-shields). Dodge Practice, the first training, is in neither the menu nor the build, so a player can't reach it at all. Each new training would need another button somewhere.

## Solution

Single Player opens the squadron's base of operations: a colossal station in orbit high over the ringed world Aureole, alive with traffic and work. The player points at one of its places, sees it light up with its title, and clicks to fly into it. Command leads to the missions, the Evasion Field to Dodge Practice. Six more places, for upgrades and further trainings, stand as building sites until they are made. Leaving a mission or a training brings the player back to the base.

The base is made to grow. It is built from shared parts with free platforms, and a place is an entry in a list, so a ninth place joins without changing the other eight.

![The base of operations](../Art/HomeBase/reference/concept-base.png)

## User Stories

1. As a player, I want a home between missions, so that I feel I command a squadron rather than pick from a list.
2. As a player, I want the base to be huge, beautiful and alive, so that I enjoy coming back to it.
3. As a player, I want to see at a glance what each place is, so that I find what I want without trying them all.
4. As a player, I want a place to light up and show what it does when I point at it, so that I know what a click opens.
5. As a player, I want a click to fly me into the place, so that going there feels like moving through the base.
6. As a player, I want to reach every place with the keyboard too, so that I can play without the mouse.
7. As a player, I want Command to open the mission map I know, so that choosing a mission stays quick.
8. As a player, I want to come back to the base from a mission or a training, at the place I left from, so that I keep my bearings.
9. As a player, I want to see at the base that a new mission has opened, so that I don't miss it.
10. As a player, I want to reach Dodge Practice from the game, so that I can train between missions.
11. As a player who failed a training, I want its place to show how long it stays closed, so that I can do something else meanwhile.
12. As a player, I want places that aren't ready to show as building sites with their names, so that I see what is coming and don't mistake it for a fault.
13. As a returning player, I want the main menu's quick-play card to keep starting my next mission at once, so that the base never stands in my way.
14. As a player, I want the Darts round the base to fly as they do in the game, so that the base belongs to the same world.
15. As the author, I want to add, move or change a place without touching the others, so that the base can grow for years.
16. As the author, I want to tune the camera, the lights and the traffic in the scene, so that I can balance the look by playing.

## Implementation Decisions

### Getting there and back

- **Single Player** opens the base instead of the mission map.
- **The quick-play card** on the main menu keeps both buttons. **Play mission** starts the mission at once, as today. **Mission map** opens the base with the mission map already open.
- **From a mission:** the results screen's and the pause menu's way out lead to the base, no longer to the mission map. **Next Mission** still goes straight to the next mission.
- **From Dodge Practice:** its end panel and the pause menu lead to the base, no longer to the main menu.
- **On return,** the camera starts close to the place the player left from, eases out to the wide view in about a second, and that place is the highlighted one.
- **Out of the base:** the back button or Esc leads to the main menu. With the mission map open, they close the map first.
- **Wording:** in a mission and in Dodge Practice, "Back to Menu" and "Quit to Menu" become **Back to Base**, and the confirmation says the player will return to the base. What it says about lost or kept progress is unchanged. In the Sandbox, which still leads to the main menu, it stays "Quit to Menu".

### The places

| Place | Color | What it is for | Leads to | In the first version |
| --- | --- | --- | --- | --- |
| **Command** | blue `#5AA9FF` | Missions | The mission map | Open |
| **Evasion Field** | pink `#FF94CF` | Trains dodging | Dodge Practice | Open |
| **Hangar** | warm white `#FFD9A0` | All upgrades: weapons, health, shield capacity, fuel capacity | Nothing yet | Under construction |
| **Flight Range** | teal `#5EE6C1` | Trains speed | Nothing yet | Under construction |
| **Gunnery Range** | amber `#FFB84D` | Trains shooting accuracy | Nothing yet | Under construction |
| **Shield Lab** | violet `#A592FF` | Trains energy shield efficiency | Nothing yet | Under construction |
| **Fuel Depot** | green `#7BE37B` | Trains fuel efficiency | Nothing yet | Under construction |
| **Repair Dock** | white `#E9F1FF` | Trains repair efficiency | Nothing yet | Under construction |

- Every training is flown with a Dart, and improves a stat that counts on the missions' battlefields. How is each training's own specification.
- Red belongs to the enemy. No place, title or lamp of the base uses it.
- **The state of a place** is one of these, the first that applies:
  1. **Under construction:** it can't be entered.
  2. **Closed for a wait:** the player failed its training, and it can't be entered until the wait is over.
  3. **New:** something waits there that the player hasn't seen, such as a mission just unlocked.
  4. **Open.**

### Titles and the card

- **Every place has a title** on screen at all times, above it, in its color: its name, and under it one short line for its state:
  - "Under construction", with the whole title dimmed;
  - "Next Dart in 4:12" for a wait, counting down;
  - "New mission" for Command after an unlock, otherwise "Next: " and the name of the next mission to play, or nothing once none is left;
  - "Level 6" for a training, the player's level in it.
- **The highlighted place** also shows a card at the edge of the screen: its name, what it is for, one sentence about it, its state, and an **Enter** button, locked when the place can't be entered.
- Titles never cover each other, a place's own building or the card.

### Pointing, choosing and entering

- **Pointing** at a place or its title highlights it. The highlight stays on the last place pointed at, as in the menus. Command has it when the player first arrives.
- **The arrow keys or W, A, S and D** move the highlight to the nearest place in that direction. **Enter** enters it.
- **Highlighted,** a place gets an outline in its color, its own light grows stronger, and its loop comes to life:
  - **Command:** the galaxy above the citadel turns faster and brightens.
  - **Evasion Field:** the Dart in the meteor shower dodges one rock after another.
  - **Hangar:** the robot arms work on the Dart on its cradle.
  - **Flight Range:** the gates light up one after another ahead of the racing Darts.
  - **Gunnery Range:** the Dart hits one target after another.
  - **Shield Lab:** a test shot strikes the dome and ripples over it.
  - **Fuel Depot:** fuel pulses along the pipes to the tanker.
  - **Repair Dock:** the welding arms throw a shower of sparks.
  - **A building site:** its work lights come up and the welders get busy, in white rather than the place's color.
- **Entering** a place flies the camera toward it for just under a second while the picture fades, then opens what it leads to. Further input is ignored on the way.
- **A place that can't be entered** shows the press and does nothing, as disabled menu controls do.

### The mission map at the base

- Choosing Command flies the camera to the citadel's bridge, and the mission map opens over the dimmed base. The map itself is unchanged: its cards, pages, campaign progress, keyboard moves and the reveal of an unlocked mission.
- It moves out of the main menu, which no longer has a map screen, so there is still only one mission map.
- A mission unlocked by a win stays "new" at the base until the map has shown its reveal.
- The galaxy view that is to replace the map later is a feature of its own (see Out of Scope).

### The look

The approved pictures are in `Art/HomeBase/reference`. The whole base, `concept-base.png`, counts most.

- **Where:** in orbit, high over Aureole. The planet's cream and tan cloud bands fill the view far below and drift slowly, dark and calm enough behind the base for it to stand out. Its rings cross behind the citadel as one thin arc. A low warm star shines from the left. It must be plain at first sight that the base floats in space: the clouds show through the gaps between its decks, and its underside with hanging masts is in view.
- **The Crowned Wheel:** a stepped citadel between giant swept horns, with ring decks and straight spokes round it.
  - The outer ring is one unbroken, even circle. The bulge the picture gives it round the Hangar is a flaw and isn't built.
  - Each place stands on a round platform of its own, docked to a ring or a spoke. The Hangar stands inside the ring, clear of it.
  - Weathered slate-gray armor: large calm surfaces beside dense, purposeful detail.
- **Command** is by far the tallest part: the citadel, with a glazed blue bridge near its top and a large hologram of a spiral galaxy turning above it.
- **Restrained light:** most of the base is dark, calm armor. Windows are few and gathered in thin bands. The strong lights are only the places, each a pool of its own color, and brightest of all the galaxy above Command.
- **Scale:** crew are barely visible specks and vehicles tiny, so the base reads as the size of a city.
- **No** plants, trees, water, waterfalls or ice. No gate that fleets leave through, and no other giant upright ring apart from the Flight Range's slim course gates.
- **Building sites:** a platform with a bare frame in scaffolding, cranes, welders and stacked parts, each hinting at the outline of what it will be: the Hangar's great arch, one gate of the course, an empty pier, two of the four pylons, one of the three tanks, the bare gantry. `concept-building-sites.png` shows these frames; its setting, with ice and pillars, was turned down.
- **The Darts in the pictures** are only stand-ins. The game's own Dart, its engine and its nozzles are used.

### The Evasion Field

- **Two stages.** The player first dodges rocks inside a meteor shower and, once skilled, moves to open space and dodges the shots of training drones (`concept-evasion-field-shower.png`, `concept-evasion-field-drones.png`).
- **The meteor shower** is a broad river of tumbling rocks streaming past the base behind the Evasion Field's small launch platform, close by but never touching the base. Two faint pink beams from the platform mark the practice lane at the shower's edge, where a Dart dodges. The rocks have no fire or burning tails.
- **The drones' hangar** is a low armored bunker with four small launch bays, on the same spoke as the platform. It belongs to the Evasion Field: no title, no card, and clicking it counts as clicking the Evasion Field.
- **In the first version** the Evasion Field opens Dodge Practice as it is today, which starts with a drone. So the shower streams past, and the drones' hangar stands open with a drone hovering outside. The rock stage is a change to the drill itself with its own specification, [Rocks before drones in Dodge Practice](backlog.md#rocks-before-drones-in-dodge-practice). From then on the hangar's doors open only once the player reaches the drones, and the Dart seen from the base practices where the player does.
- The place is called Evasion Field; the drill keeps its name, Dodge Practice.

### Life at the base

- **Always moving:** the clouds below, the galaxy above Command, a tram on the outer ring, cranes and welders at the building sites, a few crew and vehicles, a shuttle now and then, and squadrons passing.
- **Never in the way:** nothing passes in front of a title or a place for long, and nothing but the highlight draws the eye.
- **How Darts fly near the base:**
  - They coast with their engines dark. Nothing slows them down in space, so nothing has to push.
  - They bank into their turns and steer with the three nozzles through the hull, two in the wings and one in the spine. They have no side thrusters.
  - An engine burns only when a squadron sets off, when it brakes tail-first on coming home, and on the Flight Range.
  - A squadron flies as one: every Dart repeats its leader's bank and nozzle bursts, at most running back through the formation as a short, even cascade. No Dart steers on its own.
- The base runs on real time, whatever the Game Speed.
- **Sound:** the menu's music and the menu's cues. The music plays on when the player goes between the main menu and the base.

### Growing the base

- **A place is an entry in a list,** `Places.asset`, with everything the base needs to know about it: an id, its name, color, texts, platform, title position, close camera view, models for its finished look and its building site, whether it is open, and what it leads to. The scene, the titles, the card, the keyboard and the camera all work from the list.
- **Ids are stable:** once shipped, an id is never changed or reused, as with missions.
- **A kit of parts:** ring segments, spokes, round platforms, towers, horns, scaffolding and docks share the same connectors, so a platform fits any ring or spoke and a ring can be extended.
- **Room to grow:** at least two platforms stand free in the first version, a further ring fits outside the present one, and the wide view and the titles have room for twelve places.
- **The test of it:** adding a ninth place takes a new entry, its models and a platform. It changes no code of the base and no other place.
- **Finishing a place** swaps its building site for its finished look and opens it. That belongs to the specification of what it leads to.

### The scene and its builder

- The base has a scene of its own, `HomeBase/Scenes/HomeBase.unity`, and joins the build together with `DodgePractice.unity`.
- `SquadraHomeBaseBuilder` creates the scene and adds what is missing. As in the Showcase and Dodge Practice, the lights and the values tuned in the scene survive a rebuild, and so do the entries of `Places.asset`.
- **Rules** (`HomeBase/Rules`, assembly `Squadra.HomeBase`): the state of a place, its state line, and what is wrong with a list of places (an id used twice, an open place that leads nowhere).
- **The camera** stands still apart from a slight sway with the pointer. The eight places fit the middle 16:9 of the screen; a wider screen shows more space at the sides. Free flight round the base isn't offered.
- **Models** are made through [concept-to-model](../docs/concept-to-model.md), with their sources in `Art/HomeBase`.

### Shared parts and their users

- **The mission map** (`MissionMap`, Campaign; used by the main menu). Its layout and styles move from `MainMenu.uxml` and `MainMenu.uss` to a `Campaign/UI` folder of its own, and its user becomes the base. `SquadraMenuBuilder` stops wiring it, and the main menu gets the mission catalog directly for its quick-play card.
- **Opening the mission map from elsewhere** (`MainMenu.OpenCampaignMap`, `CampaignSession.RequestMap`; used twice by `GameController`, for the way out and for a mission that can't be found). Both lead to the base; the request to open on the map stays for the quick-play card.
- **What the main menu does as it opens** (ends the run's clock and the mission, prepares the missions, starts the menu music). The base needs the same when a player comes back to it, so it moves to one place both use.
- **The music** (`MusicPlayer.PlayMenu`, Audio; used by the main menu) starts a fresh track each time it is asked. It now plays on when the menu's music is already playing. A return from a mission starts a fresh track, as today.
- **The pause menu and its confirmation** (`PauseMenu`, `QuitPrompt`; used by missions, the Sandbox and Dodge Practice). The run says where its way out leads, and the caption and the text follow. Sandbox texts don't change.
- **The way out on the end panels** (`MissionResults.uxml`, `DodgeEnd.uxml`): only the caption changes.
- **Menu navigation** (`MenuNavigation`, Menus; every menu screen). The titles are menu controls outside any declared line, which it already leaves to UI Toolkit to choose by position. Used unchanged.
- **The dialog, the back button, the menu cues and the Lumen look** (Menus, Audio): used unchanged.
- **A training's wait** (`Grounding`, `TrainingClock`, Training) and Dodge Practice's session (`DodgeSession`): the base reads them and changes neither. Dodge Practice's own panel still covers the wait right after a failure and when the scene is opened by itself.
- **The Dart** (Visuals): the base flies the game's Dart models. The manoeuvre rule that times bank and nozzles comes with the battlefield Dart, which is being made on a branch of its own. The base uses that rule rather than one of its own.
- **Dodge Practice's traffic** (`DodgeTraffic`) also flies Darts near the base, but it is made for a patch of the drill's view and runs on the drill's time. It only looks alike, so it stays apart.
- **The Showcase's camera** (`ShowcaseCamera`) orbits one model on the player's drag. The base's camera moves between fixed views. They stay apart.
- **Aureole** (`WorldLooks`, Visuals) is drawn on the battlefield as a ball a few hundred pixels wide. Seen from low orbit, it needs a look of its own, in Aureole's colors. The material the other scenes use is left alone.

### Order of work

Each step leaves the tests passing. The player keeps today's mission map until step 6, so the game never shows a half-made base.

1. **Mission map:** give it its own layout and styles, still shown by the main menu. No change in behavior.
2. **Menu entry:** move what the main menu does as it opens to one shared place. No change in behavior.
3. **Rough base,** in its own scene, opened from the editor: the rules with their tests, the list of places, simple shapes in the approved layout, the real camera, titles, card, highlight and keyboard. **The author approves how it reads and feels before anything is modeled.**
4. **Kit and first look:** the parts map, the kit, the citadel, the rings and platforms, the Evasion Field with its shower and the drones' hangar, the six building sites, Aureole below and the lights. **The author approves it against `concept-base.png`.**
5. **Life:** clouds, galaxy, tram, crew, cranes, shuttle and squadrons. The squadrons wait for the battlefield Dart to be on master.
6. **Switch over:** Single Player opens the base, the mission map moves there, missions and Dodge Practice lead back to it, the captions change, and both scenes join the build.
7. **Documents:** `README.md`, the visual catalog with its pictures, and the notes on how to drive the scene.

## Testing Decisions

- **Edit Mode tests** in `HomeBase/Tests`, through the public rules, following `Campaign/Tests`:
  - Each state, and which wins when several apply: a place under construction shows no wait, and a wait comes before something new.
  - The state lines: the wait in minutes and seconds, with a started second counting as whole as in Dodge Practice's panel; the next mission; no line when none is left; the training's level.
  - A list of places with a repeated id, or an open place that leads nowhere, is reported.
  - A list with a ninth place works like one with eight.
- **`Pause/Tests`:** the confirmation for a mission and for Dodge Practice names the base, and the Sandbox's is unchanged. What it says about progress stays as tested today.
- **`python Checks/check.py scenes`** includes the new scene by itself, since it plays every scene in the project. The base checks `Places.asset` against the rules as it starts and logs what is wrong as an error, so this check reports it.
- **Play** `HomeBase.unity`, `MainMenu.unity`, `Mission.unity`, `DodgePractice.unity` and `Sandbox.unity`:
  - every way in and out: from the main menu, the quick-play card's two buttons, a won, a lost and an abandoned mission, a finished, a failed and an abandoned practice, and the Sandbox, which still leads to the main menu;
  - a mission unlocked by a win: "New mission" at Command, the reveal on the map, then the plain line again;
  - a failed practice: the wait at the Evasion Field counting down, a click doing nothing, and the place opening by itself;
  - every place with the mouse and with the keys, the highlight staying put when the pointer leaves, and input ignored during a flight;
  - titles and card at 1280 × 720, 1920 × 1080, 2560 × 1440 and an ultrawide size: nothing overlapping or cut off;
  - a trial ninth place, and twelve, then removed;
  - Darts coasting dark, squadrons banking as one, and nothing hiding a title for long;
  - the music playing on between the main menu and the base.
- **Before step 6,** play a build, not only the editor, since two scenes join it.

## Out of Scope

- **The trainings and upgrades behind the six building sites:** [Dart progression](backlog.md#dart-progression-training-upgrades-and-shields) and [Speed training](backlog.md#speed-training). Each brings its place's finished look with it.
- **The rock stage of the dodging drill:** [Rocks before drones in Dodge Practice](backlog.md#rocks-before-drones-in-dodge-practice).
- **A real drone model:** the base shows the drill's drone until it is made. [Training drone look](backlog.md#training-drone-look)
- **A galaxy view in place of the mission map,** and worlds that change hands on it: [Galaxy conquest](backlog.md#galaxy-conquest). The galaxy above Command is only a hologram until then.
- **Saving what the base shows** between launches: [Saved campaign progress](backlog.md#saved-campaign-progress) and [Saved practice progress](backlog.md#saved-practice-progress).
- **The base growing by itself as the player conquers worlds,** such as docks that fill up: not decided. The kit and the free platforms leave room for it.
- **Sounds of the base's own,** such as a hum or radio chatter.
- **Settings and the quit button at the base:** they stay in the main menu, one step back.
- **Multiplayer.**

## Assumptions to Validate

- The six building sites read as places still to come, and the base looks impressive in its first version, when only two of eight places are finished. This is the greatest risk to the look, so step 4 is judged with the building sites in place. No approved picture shows that state yet; one should be painted before step 4.
- The base, the shower and the traffic run smoothly at the author's display resolution. The rough base of step 3 is measured first and sets the budget for the models.
- Aureole's clouds hold up filling half the view, without blurring or showing their repeat.
- The flight into a place, just under a second, still feels good the twentieth time.
- One more step between a mission and the mission map isn't missed, with Next Mission and the quick-play card there for the player in a hurry.
- UI Toolkit's choice of the nearest title feels right with the arrow keys. If it doesn't, the base gets a rule of its own for it.
- Eight titles always on screen inform without cluttering the picture.
- The change of light between the base and Dodge Practice, whose time of day follows the Dodge level, isn't felt as a jump to another place.
