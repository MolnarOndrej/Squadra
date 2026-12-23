# Squadra Dodge Practice home range and training drones

## Problem Statement

After the [waves](dodge-practice-waves-spec.md), Dodge Practice plays with a rhythm, but its world never changes: the same view and light round the Dart at Dodge level 1 and at level 20, so getting better is only a number on the card. Space is empty of anyone else. The shots come from nowhere, and a beginner faces all four lanes at once from the first launch, so the drill teaches no lane on its own. Reaching a new level passes with no moment of its own, and a hit is over as soon as its burst fades, leaving nothing on the Dart.

Dodge Practice is the first of the training mini-games of [Dart progression](backlog.md), where getting better at dodging will later raise the Darts' dodge chance on the battlefield. The trainings are flown at one base of operations, the [single player hub](base-of-operations-spec.md), where the player will choose what to train. So the drill's world has to stay one place: a first try that jumped the Dart between eight sectors, a different planet each level, was dropped in favor of it.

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
10. As a player, I want about as long to see a shot from the side or below as one from ahead, so that no lane is harder only because of where the camera sits.
11. As a player, I want a last-call dodge to leave nothing over the lanes, so that I can read the next threat at once.
12. As a player, I want the base's traffic to look like Darts, so that I can tell what it is at a glance.
13. As a player, I want a move that keeps the Dart in an Orb's path to still catch it, so that I catch every Orb I am seen to meet.
14. As the author, I want the orbit, the drones, the traffic and the vent tunable, so that I can balance them by playing.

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
- **Planetshine:** as the star sets, the moon's night side takes a faint cool glow, the planet's light on it, so at the night points it reads as a moon in shadow rather than a black disc. By day it looks as before.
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
- **A barrel for every line:** a threat's shots fly along up to five lines across its lane, one through each spot the Dart can be in that the threat covers. A drone carries five barrels in a plus, spaced exactly as the spots are: one in the middle, one above and one below it by the lift, one either side by the slide.
  - Each shot leaves the barrel on its line. A bolt leaves the middle barrel ahead, or the barrel of its row or column from the side or below. A salvo leaves several barrels at once. A bar leaves the upright arm, its three barrels and the rail between them firing together. An Orb leaves the middle barrel.
  - Facing down its lane, a drone shows the barrels that lane uses. From ahead the plus faces the Dart. From the side the camera sees an upright stack of three barrels, the side lanes' lines. From below it sees a row of three, the lines from below. The barrels left over point along the lane's own line and never fire there.
- **Where they fly:** each drone sits on its lane's line, facing straight down it, with its barrels' mouths where that lane's shots come into view.
  - The drone ahead sits far ahead, at the far end of its lane, drifting further off as the pace rises. Its plus is as wide as a salvo from ahead, so it reads as large as the threats it sends.
  - Those to the sides and the one below sit mostly outside the view, only their barrels' mouths reaching in over the edge. A drone need not be seen whole, and one tucked further out must not cost any time to react. The shots come into view from the edge as they did before drones, and their lasers are the cue.
  - Its targeting lasers run from its barrels, its shots leave them, and an Orb comes out of the middle one.
  - Moving between lanes, a drone dashes out of the view past its edge and comes back in at its new lane, so it never crosses a lane, a hint or the Dart. It turns on the way to face down its new lane.
- **Time to react from the sides and below:** a shot from ahead is in view its whole flight. The lanes to the sides and below run only about 1.7 and 1.2 Dart lengths from the Dart to the view's edge, so a shot at the drill's speed crossed them in a fifth to a third of a second.
  - Such a shot now flies slower on screen, at one steady speed from its barrel to the Dart, so it is in view for about half its flight. It still reaches the Dart exactly when the rules say, and past the Dart it flies on as before.
  - The rules, the lasers, the last call and the hints are unchanged. Shots from ahead are unchanged.
  - Moving the drones in or drawing them smaller cannot do this: the length of a lane in view is set by the camera, and the barrels must stay on the shot lines.
- **Look:** a placeholder until a [model](backlog.md) is made through the [concept-to-model](../docs/concept-to-model.md) pipeline.
  - A gunmetal gun platform made in code like the rocks: a faceted core with four arms out to the four outer barrels, each barrel in a pod.
  - **Plating:** a darker gunmetal laid in machined plates, so it reads as hardware rather than a gray block.
    - Thin dark seams catch the light along their edges, and each plate is a slightly different tone, with rivets at its corners.
    - Worn spots show brighter bare metal, and a metal sheen reflects the space round it.
    - The drone ahead, far off, fades a little toward the backdrop's haze, as the far rocks do, while those at the edges stay crisp.
    - A shader of the drill's own draws it from the drone's own shape, without UVs or maps, so the plating holds whatever the placeholder's proportions, until the real model replaces it.
  - It hovers gently.
  - Each barrel has a lens in its mouth that glows a dim red at rest and brightens while a shot of its own is cued. A cued Orb lights the middle lens amber instead. A cued bar also lights the rail along the upright arm.
  - **Charge-up:** over the last third of a second before its shot leaves, the lens swells and burns hotter and a small red glow gathers at the barrel's mouth, so the moment it fires reads at a glance, amber for an Orb.
  - It flashes as the shot leaves: a hot flash bursts from that barrel, drawn out forward along it, and the drone kicks back.
  - **Detail:** cooling fins ring each barrel behind its collar, a pale trim band rings each pod and the core, and a small cool-white running light on each pod blinks slowly, each drone out of step.
  - Red belongs to the threats, and a drone is where they come from. Nothing else about it is red, orange or gold, and it never passes for a shot: it stands still at its lane, while shots fly.

### Catching an Orb

- An Orb flies a bolt's line from the drone's middle barrel through the Dart's middle: from the left or the right along the middle row, from below up the middle column, from ahead to the middle alone. It is caught by a Dart on that line as it arrives, and passes a Dart that has left it.
  - **From the left or the right:** a roll either way slides the Dart along the row, so it still meets the Orb and catches it. A lift or a lower leaves the row and lets the Orb pass.
  - **From below:** a lift or a lower moves the Dart along the column and still catches it. A roll either way lets it pass.
  - **From ahead:** any move lets it pass, as before.
- **On the line:** the Dart may be off the Orb's line by up to the catch tolerance, a tenth of a move's travel, as before. A move along the line counts for nothing, however far it has gone. What is left of a cut return counts by where it puts the Dart, as drawn: off the line it counts against the catch, along it not.
- **Drawn where it is caught:** an Orb meets the Dart wherever a move along its line has taken it. Its way stretches or shortens by the Dart's own move, so it never flies through a Dart that rolled toward it and on to the middle, then jumps back once caught.
- This replaces the drill's first rule, which caught an Orb only with a Dart truly centered, whatever its lane. The Orb hint keeps saying "Stay centered": a centered Dart still catches every Orb.
- The catch tolerance keeps its name and value in the tuning asset; its help text says it is measured off the Orb's line.

### Base traffic

- Darts head out from the base and patrols come home, in flights of two to four in a V behind their lead, and now and then a patrol passes across.
- **Darts, not streaks:** each is the game's own Dart model, the Dart the player flies, painted the home blue.
  - Flying almost straight toward or away from the camera, close to its eye line, a Dart is seen nearly edge on, its unpainted rear or underside toward the camera, so it shows as a dark Dart shape with a glowing engine. The traffic therefore flies in front of the planet, where those shapes stand out against its disc.
  - The Darts are drawn larger than their true size, as games draw distant craft: the nearest about a quarter of the player's Dart across, the farthest a few pixels.
  - Outbound flights come in over the top or the right edge of the view and fly off into the distance on long, bright plumes, shrinking away to nothing at the far end.
  - Homebound patrols grow out of the distance on a steady plume, and as they near the base they cut their engines and fire their retro jets to brake, then pass out over the top or the right edge.
  - Passing patrols come in over one of those edges, swoop down in front of the planet and leave over the other.
- **Their ways vary,** so they do not all fly the same line:
  - Each flight picks its own ends: where along the edge it comes in or leaves, and where in front of the planet, near or far, its far end lies.
  - Most ways bend a little, and the Darts bank into the turn.
  - Each flight is a little faster or slower than the last.
  - The first ways all ran from the top edge to the same small patch, so every flight seemed to fly the same line.
  - Their engines, flicker and exhaust run on the drill's time, still under the pause menu and slowed with a last call, like the player's Dart.
  - The first try, small white-blue streaks, was dropped: they read as nothing in particular.
- They keep to the top right, in front of the planet: above the right drone, right of the hints and clear of the pause button, away from the drone ahead. The top left is left out: there they passed the hints and the drone ahead, against dark space where a dark Dart cannot be seen. The scene can still give the traffic a patch on the left.
- About 2 flights a minute at level 1, rising to 6 from level 8: fewer than the first 3 and 12, which drew the eye too often.
- No enemy comes near the base: the distant battles tried with the sectors are dropped.

### The last call

- A last-call dodge no longer turns the dodged threat's lasers into golden streaks. They go out as it passes, like any dodged threat's, so nothing lingers over the lines of the threats still coming.
- The slow motion, the cooled picture, the golden ring, the motes and the whoosh stay.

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
  - `Stage`: how much of their flight shots from the sides and below are in view.
  - `Training Drones`: how far the drones reach into the view, their flights, hover, lenses, charge-up, running lights and firing flash. Their plating is `Drone.mat`, its plates, seams, rivets, wear, sheen and haze, and their trim is `DroneTrim.mat`.
  - `Dodge Traffic`: the traffic: its Dart model, how often it flies, where, how often a flight passes across or uses the side edge, how much its way bends and how far the Darts bank, how large and fast they fly and how much that varies, how far off, how far they shrink away and when patrols brake.
  - `Dodge Scenery`: the planetshine on the moon.
  - `Dodge Effects`: the vent, where it starts on the `Stage`.
  - `Sounds`: the fanfare.
- **The builder** adds what is missing, `DroneTrim.mat` included, fills the orbit's list only when it is empty, and keeps the values tuned in the scene.

### Shared parts and their users

- **The world looks** (Visuals): Aureole and Lune, also on the battlefield and in the Sandbox. The orbit sets their light direction on its own globes only, through property blocks, leaving the materials alone; the planetshine sets the moon's night-side light the same way.
- **The Dart's close-up model** (Visuals): the drill's Dart, the Showcase and now the traffic. The traffic flies copies of it, reused flight after flight, so the model gains a way to be put somewhere new without flying there: its exhaust starts afresh there instead of flinging a streak across the view. Only the traffic calls it; the Dart and the Showcase are unchanged.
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
  - **Catching an Orb:** from the left and the right a roll either way catches it and a lift or a lower misses it; from below a lift or a lower catches it and a roll misses it; from ahead every move misses it. What is left of a cut return along the Orb's line still catches it, across the line it misses.
- **Play** `DodgePractice/Scenes/DodgePractice.unity`, raising the level partway through runs:
  - every orbit point, and the glide at a level-up with threats in flight;
  - one drone touring the lanes at level 1, drones joining with the streak and leaving after a hit, and four at level 7;
  - each kind of shot leaving the right barrels from each lane: bolts, salvos, bars and Orbs, with their lenses, charge-up and flashes;
  - the drones' plating at the edges and on the drone ahead, at day and night points;
  - an Orb from the side caught by a roll, and one from below by a lift or a lower;
  - shots from the sides and below in view about half their flight and reaching the Dart on time;
  - a last-call dodge leaving no golden lines;
  - the traffic at levels 1 and 8: Darts heading out on bright plumes, patrols braking home and passing across, flights taking different ways, none crossing a lane or a hint or passing for a threat; and the vent;
  - the moon at the night points, and by day as before;
  - the pause menu holding all of it.

## Out of Scope

- **The base itself and choosing a training there:** the [single player hub](base-of-operations-spec.md).
- **A real drone model:** the placeholder stands until it is made. [Training drone look](backlog.md)
- **Drones that move along their lane, dodge or are shot down:** they only hold lanes and fire.
- **Saving the progress, and with it the orbit point:** [Saved practice progress](backlog.md).

## Assumptions to Validate

- One drone touring the lanes three launches at a time teaches each lane without dragging, and its breathers while it moves feel like a rhythm, not a stall.
- A drone mostly outside the view, its barrels reaching in, reads as the shooter, and its shots leaving it look right though they come from further out.
- The drone ahead, far off, is clear enough to watch, and its five barrels read as where each kind of threat comes from.
- Shots from the sides and below, slower on screen, still read as fast threats, and seeing them for half their flight makes those lanes about as fair as the lane ahead.
- The orbit's turning light reads as the same place at another time, and the night points stay bright enough to read the Dart and the threats.
- The traffic reads as the base at work and never draws the eye from a lane.
- Dark Dart shapes in front of the planet read as Darts at every orbit point; at the night points, where the planet is dark, their engines carry them.
