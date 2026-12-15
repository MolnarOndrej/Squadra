# Squadra Dodge Practice home range and training drones

## Problem Statement

After the [waves](dodge-practice-waves-spec.md), Dodge Practice plays with a rhythm, but its world never changes: the same view and light round the Dart at Dodge level 1 and at level 20, so getting better is only a number on the card. Space is empty of anyone else. The shots come from nowhere, and a beginner faces all four lanes at once from the first launch, so the drill teaches no lane on its own. Reaching a new level passes with no moment of its own, and a hit is over as soon as its burst fades, leaving nothing on the Dart.

Dodge Practice is the first of the training mini-games of [Dart progression](backlog.md), where getting better at dodging will later raise the Darts' dodge chance on the battlefield. The trainings are flown at one base of operations, the [single player hub](backlog.md), where the player will choose what to train. So the drill's world has to stay one place: a first try that jumped the Dart between eight sectors, a different planet each level, was dropped in favor of it.

## Solution

The drill flies on the home range by the base of operations, which orbits the ringed world Aureole with its moon Lune. The base is out of view behind the camera. Each Dodge level is a later point in the base's orbit: the planet's lit side and the light on the Dart turn from day through dusk and night to dawn, and the star sets and rises. A level-up is called out with the orbit point's name and a fanfare, and the world glides there over a few seconds.

Training drones fire the shots. Level 1 has one drone, straight ahead. Every few shots it flies to another lane, one lane after another, and more drones join as the level and the streak grow, up to one in every lane. Round the base, Darts head out and patrols come home, more of them as the level rises. A hit leaves the Dart venting vapor and sparks from the struck side for a moment.

## User Stories

1. As a player, I want to train at the same base every time, so that the drill feels like my squadron's home and the place I come back to for other trainings.
2. As a player, I want the world round the base to change as I level up, so that getting better shows.
3. As a player, I want each level-up to be a moment, so that I notice and enjoy it.
4. As a player, I want to see what fires at me, so that the shots come from somewhere and I can watch the shooter.
5. As a new player, I want to face one shooter from one direction at first, then each lane in turn, so that I learn the lanes one at a time before they come together.
6. As a player, I want more shooters as my level and streak rise, so that the drill grows with me.
7. As a player, I want to see the base busy round me, so that the range feels part of a squadron at war.
8. As a player, I want a hit to leave its mark on the Dart for a moment, so that it feels like damage, not only a reset.
9. As a player, I want none of this to hide a threat, a lane or a hint, so that the drill stays fair.
10. As the author, I want the orbit, the drones, the traffic and the vent tunable, so that I can balance them by playing.

## Implementation Decisions

### The home range and its orbit

- The place is always the same: the ringed planet Aureole large in the top-right corner, the moon Lune low on the left, the star above the lanes and the space backdrop as before.
- Each Dodge level is a point of the base's orbit, eight in a cycle, starting over at level 9:
  1. **Dayside:** the planet lit from the upper left, as before.
  2. **Afternoon:** lit more from the side.
  3. **Dusk:** half lit; the star dims.
  4. **Twilight:** a thick crescent; the star low and faint.
  5. **Nightside:** a thin crescent rim; the star set, hidden.
  6. **First light:** the crescent thickening; the star rising, faint.
  7. **Dawn:** half lit; the star brighter.
  8. **Morning:** nearly full; the star full.
- The planet and the moon are lit from the star's side throughout, so the light never contradicts the star.
- **The light on the Dart follows:**
  - The scene's star light dims and sets with the star.
  - The fill light, the planet's glow on the Dart's shaded side, takes each point's color: warm cream by day, cooler and bluer at night.
  - The key light that reads the Dart's shape never changes, so the Dart reads the same at every point.
- A run starts at the orbit point of the player's level.

### The level-up

- When an outcome raises the Dodge level, the display calls out "Level N · orbit point" in white, where the milestones are called out. It takes the callout from a milestone, a new best or a cleared rush reached by the same outcome.
- A level-up fanfare plays: a soft swell of air under a rising run of bells into a bright chord.
- The world glides from the old orbit point to the new over 6 seconds: the planet's and the moon's light turn, the star dims or brightens, and the fill light changes color.
- The drill goes on throughout.

### Training drones

- **Rules:** a run's launches come only along lanes that a training drone holds and is ready to fire along. Every launch counts, Orbs included: a drone lobs an Orb as it fires a shot.
  - **How many:**
    - The level brings drones: 1 at level 1, 2 from level 3, 3 from level 5 and 4 from level 7.
    - The streak brings one more from 10 and another from 25, for the run until a hit.
    - The total is at most one drone per lane, four.
  - **Tour:** drones take their lanes in a tour: ahead, left, below, right. The first drone holds the lane ahead, which any move escapes, and each drone that joins takes the first free lane of the tour.
  - **Moving:** after sending 3 launches from its lane, a drone moves to the next free lane of the tour after its own; with none free it stays. It leaves once its last threat has reached the Dart and flies for 1.2 s, sending nothing until it is at its new lane. A drone that joins also flies in for 1.2 s.
  - **Leaving:** when a hit lowers the count, the drone that joined last leaves once its last threat has reached the Dart, sending nothing more.
  - **Waiting:** a launch due while no drone is ready waits for the next to be. One drone moving gives the drill a breather.
  - **Crossfire:** a crossfire needs two ready drones in two lanes, so it comes only once at least two fly.
  - **Fairness:** every guarantee of the drill holds: the spacing between launches, the last call and the shared escape of a crossfire. Drones can only delay a launch.
  - **Off:** a tuning with no drone levels turns the drones off and leaves every lane open, as before.
- **Where they fly:** each drone sits on its lane's line, where that lane's shots come into view.
  - The drone ahead sits far ahead, at the far end of its lane, drifting further off as the pace rises. It is drawn larger than the others, so it reads that far off.
  - Those to the sides sit just inside the view's edges, all of each drone in view.
  - The one below sits just inside the bottom edge.
  - Its targeting laser runs from it, its shots leave it, and an Orb comes out of it.
  - Moving between lanes, a drone dashes out of the view past its edge and comes back in at its new lane, so it never crosses a lane, a hint or the Dart.
- **Look:** a placeholder until a [model](backlog.md) is made through the [concept-to-model](../docs/concept-to-model.md) pipeline.
  - A compact gunmetal hull, made in code like the rocks, about two fifths of the Dart's length: a faceted body, two short fins and a gun under a round lens.
  - It hovers gently and turns to face the Dart.
  - Its lens glows a dim red at rest, brightens while one of its threats is cued, and flashes as it fires, when a hot flash bursts from its gun and it kicks back.
  - Red belongs to the threats, and a drone is where they come from. Nothing else about it is red, orange or gold, and it never passes for a shot: it stands still at its lane, while shots fly.

### Base traffic

- Darts head out from the base and patrols come home, in flights of two to four in formation: small white-blue streaks.
  - Outbound flights come in over the top edge of the view and shrink into the distance.
  - Homebound flights grow out of the distance and pass out over the top edge.
- They keep to the upper corners, either side of the lane ahead and above the side lanes, clear of the card and the pause button.
- About 3 flights a minute at level 1, rising to 12 from level 8.
- No enemy comes near the base: the distant battles tried with the sectors are dropped.

### Hit vent

- After a hit, the Dart vents pale blue-white vapor and a few sparks from the side the shot struck, just above the hull, streaming back past the camera at the world's pace. It thins out over about 1.4 seconds and stands still under the pause menu.

### Tuning

- **The tuning asset** gains, under Training drones:
  - the levels that bring drones;
  - the streaks that bring one more;
  - the launches a drone sends before moving;
  - its flying time.

  Each joins the range checks: the drone levels must start at 1 and rise.
- **The scene:**
  - `Dodge Orbit`: the orbit points (name, light angle, star, fill color) and the glide's length.
  - `Training Drones`: the drones' look, places, hover, lens and firing flash.
  - `Dodge Traffic`: the traffic.
  - `Dodge Effects`: the vent, where it starts on the `Stage`.
  - `Sounds`: the fanfare.
- **The builder** adds what is missing, fills the orbit's list only when it is empty, and keeps the values tuned in the scene.

### Shared parts and their users

- **The world looks** (Visuals): Aureole and Lune, also on the battlefield and in the Sandbox. The orbit sets their light direction on its own globes only, through property blocks, leaving the materials alone.
- **`IDodgeLaunches`**, Dodge Practice's own. Both implementations, the drill's random launches and the tests' scripted ones, are told the lanes they may launch along.
- **`MusicPlayer`** (Audio): its change, the music's pace, belongs to the [waves](dodge-practice-waves-spec.md).

### Order of work

1. The rules: drones in the run and their tuning, with their Edit Mode tests.
2. The drones on stage.
3. The orbit and the level-up, replacing the sectors and the jump.
4. Base traffic, replacing the distant battles.
5. `README.md`, the visual catalog and its pictures.

## Testing Decisions

- **Edit Mode** tests in `DodgePractice/Tests`, through `DodgeRun`, following the wave and crossfire tests:
  - **Without drone levels:** every lane is open.
  - **With drones:**
    - Launches come only along lanes a ready drone holds; the first drone holds the lane ahead.
    - A drone moves after its launches to the next free lane of the tour, and sends nothing while it flies.
    - The launch after a move comes no earlier than the drone's arrival.
    - Drones join with the level and the streak, at most four, and the streak's drones leave after a hit, once their threats have passed.
    - There is no crossfire with one drone.
    - A scripted launch along a lane no ready drone holds is refused.
    - One large time step gives the same launches and drones as many small ones.
    - The new tuning values join the range checks.
- **Play** `DodgePractice/Scenes/DodgePractice.unity`, raising the level partway through runs:
  - every orbit point, and the glide at a level-up with threats in flight;
  - one drone touring the lanes at level 1, drones joining with the streak and leaving after a hit, and four at level 7;
  - each drone's laser, firing flash and Orbs;
  - the traffic at levels 1 and 8, and the vent;
  - the pause menu holding all of it.

## Out of Scope

- **The base itself and choosing a training there:** the [single player hub](backlog.md).
- **A real drone model:** the placeholder stands until it is made. [Training drone look](backlog.md)
- **Drones that move along their lane, dodge or are shot down:** they only hold lanes and fire.
- **Saving the progress, and with it the orbit point:** [Saved practice progress](backlog.md).

## Assumptions to Validate

- One drone touring the lanes three launches at a time teaches each lane without dragging, and its breathers while it moves feel like a rhythm, not a stall.
- A drone at the view's edge reads as the shooter, and its shots leaving it look right though they come from further out.
- The drone ahead, small and far off, is clear enough to watch.
- The orbit's turning light reads as the same place at another time, and the night points stay bright enough to read the Dart and the threats.
- The traffic reads as the base at work and never draws the eye from a lane.
