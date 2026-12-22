# Squadra Dodge Practice polish

## Problem Statement

Dodge Practice plays well but looks and feels like a first playable. The rocks are dark, smooth blobs, the bolts read as yellow pills, the targeting lasers are flat lines, a hit flashes a flat disc and ring, and a last-call dodge is told mostly by the lasers turning gold. Nothing in the flight shows speed or the Dart's motion beyond its own moves, and the drill gives nothing back for a long streak beyond the number on the card. Professional arcade games stack several small effects on each important moment (hit-stop, a burst, a shield, a jolt of the picture, a sound), keep the flight alive between moves, and reward a run with milestones and a best to beat. Dodge Practice has to do the same without making any threat harder to read.

## Solution

The drill gets a pass of game feel and detail. Threats glow as plasma and energy: the lasers become soft beams with a hot core and pulses racing down them toward the Dart, the bolts carry a flickering plasma glow and shed embers. A hit bursts into a soft ball of light, lights a hexagonal shield bubble that flares where the shot struck and ripples out, and jolts the picture for a moment. A last-call dodge cools and drains the picture during its slow motion and sends a golden ring out from the Dart. The Dart hovers between moves, its wingtips draw vapor trails as it moves, and the view widens a little as the pace rises. The rocks become detailed, cratered shapes that grow out of the distance into a faint haze, the star gets a glint of rays and a corona, and a small moon joins the planet. The streak pops as it grows, changes color at its first milestone and once the hints are hidden, every tenth onto the streak is called out with a chime, and the card shows the session's best streak, with a callout the first time a run beats it.

## User Stories

1. As a player, I want the targeting lasers to glow and pulse toward the Dart, so that I see at a glance which way a threat will fly and that it is coming.
2. As a player, I want bolts to look like plasma, glowing and shedding embers, so that the threats feel dangerous and stand out from the scenery.
3. As a player, I want a hit to feel like an impact on the Dart's shield, so that I know at once that I was hit and where from.
4. As a player, I want a last-call dodge to feel like a highlight, so that I want to earn the next one.
5. As a player, I want the Dart and the world to feel alive and fast, so that flying the drill is a pleasure between threats too.
6. As a player, I want the scenery to be detailed and beautiful without ever looking like a threat, so that it adds to the drill without costing me a dodge.
7. As a player, I want my streak to be celebrated as it grows and my best streak to be shown, so that I have a goal for each run.
8. As the author, I want every new effect tunable on the scene, so that I can balance the look against readability by playing.

## Implementation Decisions

### Readability first

The rules of the [Dart Dodge Practice](dart-dodge-practice-spec.md) look hold for every new effect: nothing in the scenery may pass for a threat or an Orb, so the scenery carries no red, orange or gold and gives off no light, nothing new in the scenery flares or streaks level across the view (the side lanes are level), and the camera keeps its heading and horizon. New effects on the Dart and the threats are drawn, never decided: what the rules decide stays where the moves take the Dart.

### Threats

- **Lasers.** A laser is a soft beam: its edges fade out, its core burns hotter and whiter, and pulses of light run down it toward the Dart, faster than the threat behind them, so the beam shows which way the threat will come. The pulses start faint and strengthen as the threat nears. The colors stay as they are; the beam is a little wider, since its soft edges make it read thinner. Its flare through the last call is narrower and a little dimmer than before, so a flared laser stays thinner than its shot: the line marks where the shot will fly, and the shot itself stays the thing to watch.
- **Bolts and bars.** A bolt keeps its white-hot core and tail, inside a glow of orange plasma that flickers, each threat out of step with the others. The core burns pale yellow-white in its middle and deepens to orange at its outline, so it reads as a glowing volume with a crisp edge rather than a flat pill. The training drones' lenses and lights share it. The shots are smaller than before, visible without crowding the Dart: a bolt is about a quarter of the Dart's span long, and its glow stays close, at most a few times its width, so the bloom does not swell it into a cloud that hides its shape. It sheds small orange embers that drift off along its way and die. A bar gets a glow of its own round the whole bar. The struck shot's glow goes out with it.

### Hit

> **Note:** The burst, the shield and the hull flash were redone later: the shield takes the shot where it strikes and spreads its energy from there. [The visual catalog](../docs/visual-catalog.md#dodge-practice) describes the look (Hit).

The hit-stop, the knock, the hull flash, the sparks, the shake and the red edges stay. Added to them:

- The struck shot bursts into a soft ball of light, white-hot at first, swelling as it cools to orange and fades.
- The Dart's shield lights: a bubble of thin cyan hexagon outlines round the Dart, a little wider than its wings, flaring where the shot struck, with a ring of lit cells rippling out from there part of the way round and fading in under half a second. Both its sides are drawn, so a strike on the far side shows through. It replaces the flat shield ring.
- The picture jolts for a moment: its colors split toward the edges, it bulges slightly and brightens, and eases back over about 0.4 s of real time, through the hit-stop.

### Last call

The slow motion, the golden lasers, the motes and the whoosh stay; the [home range](dodge-practice-range-spec.md) later drops the golden lasers. Added to them:

- While the drill is slowed, the picture cools, loses some of its color and darkens at the edges, and comes back as the drill speeds back up, so the golden ring and motes stand out.
- A thin golden ring spreads out from the Dart, turned to the camera, and fades.

### The Dart in flight

- Between moves the Dart hovers gently, rising and rolling a touch, on the drill's clock. The hover is drawn only, and fires no thrusters.
- The wingtips draw thin, pale blue-white vapor trails, brightest the faster they move, all but gone at rest, streaming back at the world's pace and widening as they fade.
  - Note: removed later. The Dart leaves no trails.
- The view widens a little as the world's pace rises, on top of the widening for each move and the last call.
- **Engine light.** The engine casts a cool blue-white light just behind the Dart, flickering a little with its plume. The rocks it passes and the Dart's own tail and the trailing edges of its wings catch it. When too many lights reach one thing, it gives way to the shots' lights first, so a shot's glint on the hull is never lost to it.

### Scenery

- **Rocks.** Each rock is a shape of its own made when the scene starts: a lumpy, ridged body pitted with a few craters with raised rims, stretched a little. Its surface is dark gray with lighter mottling and fine grain, its crater floors sit in shade while its rims and ridges catch the light, a faint cold rim keeps its outline apart from the backdrop, and far rocks fade into a faint blue haze. A rock grows out of the distance as it comes into view instead of popping in. The large rocks round the frame are made the same way, more finely. The rules for where the rocks go are unchanged.
- **Star.** The star gets a faint warm corona and a glint of six thin rays, none of them level, that twinkles gently. It stays the only thing in the view that flares.
- **Moon.** A small gray moon, the game's own Lune look, hangs low on the left, in the distant layer that shifts with each move, away from the lanes and the card.
- The dust is unchanged.

### Streak rewards

- **Milestones.** Every tenth onto the streak is a milestone (the step is tunable; 0 turns them off). A last-call dodge that steps over a milestone still reaches it. A milestone is called out in teal under the top of the screen with a chime, and fades.
- **Best streak.** The session keeps its best streak, like its experience: it carries across runs while the game runs and starts over when it closes or Play Mode ends. The card shows it beside the streak. The first time in a run that the streak passes the best of the session's earlier runs, a callout says so in gold instead of a milestone; a first run has no best to beat.
- **The streak's number** pops as it grows, turns teal from the first milestone and gold once the hints are hidden (from a streak of 20), and goes back on a hit.
- The milestones and the best are rules, reported with each outcome, so presentation decides nothing.

### Tuning

Every new effect is tuned on the scene, like the rest of the look: the beams, glows, embers, burst, shield and golden ring on the `Stage` and its `Dodge Effects`, the trails on the Stage's `Wing Trails`, the hover, the widening with the pace and the engine light on the `Stage`, the moon, the star's glint and the rocks' growing on `Dodge Scenery`, and the hit's jolt and the last call's grade as post-processing profiles of their own, weighed in by the scene's grade. The milestone step is in the tuning asset. The builder adds what is missing and keeps the values tuned in the scene, as it does today.

### Shared parts and their users

None changed. The drill uses the shared Lune moon material, the shared noise functions in the Visuals shaders and the shared additive particle material as they are, without changing them. Its own beams, shield, rocks and shot cores are drawn with shaders of its own, in `DodgePractice/Shaders`. The engine light finds the nozzle through the named points the Dart's close-up model already offers, without changing the model.

### Order of work

1. The rules: milestones and the session's best streak reported with each outcome, the milestone step in the tuning, with their Edit Mode tests.
2. The threats: beams, plasma glows and embers. Play to check the lasers still read through the last call.
3. The hit and the last call: burst, shield, jolt, grade and golden ring. Play a hit from each lane and a last-call dodge.
4. The Dart and the scenery: hover, trails, widening, rocks, star glint, moon. Play the pace ramp.
5. The display: streak colors, milestones and the best streak, with their sound.
6. `README.md`, the visual catalog and its pictures.

## Testing Decisions

- **Edit Mode** in `DodgePractice/Tests`, through the public rules, following the existing run tests: milestones at each multiple of the step, a last-call dodge stepping over one, none without a step, none for a hit or a caught Orb, the streak reaching them again after a hit; the best streak kept across runs and never lowered by a hit, and a new best reported once per run, never in the session's first run. The milestone step joins the tuning's range checks.
- **Play** `DodgePractice/Scenes/DodgePractice.unity`: a hit from each lane (the shield flares on the struck side and never hides which spot the Dart is in), a last-call dodge (the grade and ring come and go with the slow motion), the lasers' pulses and flare at the base pace and near the cap, a run past several milestones and past an earlier run's best, the trails during each move, the engine light on the rocks it passes, the rocks growing in, and the pause menu holding every new effect still. Check that nothing new in the scenery can be taken for a threat.

## Out of Scope

- New sounds beyond the milestone's chime, such as an engine hum that rises with the pace and layered sounds for a hit and a last call: they belong with the sound review. [Sound review and engine sounds](backlog.md)
  - Note: [Dodge Practice waves, crossfire and sound](dodge-practice-waves-spec.md) adds the layered sounds; the engine hum it first planned was dropped in play.
- Saving the best streak when the game closes. [Saved practice progress](backlog.md)
- A setting to tone down the picture's jolt and the shake. [Camera settings](backlog.md)
- New threats, lanes or scenery that interacts with the drill.

## Assumptions to Validate

- The shield bubble reads as a hit on the shield, not as the Dart being somewhere else, from the close chase camera.
- The lasers' pulses read as the threat's direction, not as shots of their own.
- The picture's jolt reads as an impact and stays comfortable over many hits.
- A milestone every ten suits the pace: often enough to reward a good run, rare enough to mean something.
- The smaller shots stay easy to see coming at the speed cap and in a narrower Game view.
