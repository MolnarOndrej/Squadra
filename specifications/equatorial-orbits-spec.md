# Squadra equatorial orbits

> Package 10. It builds on the flight, formations and combat merged in [pull request 102](https://github.com/MolnarOndrej/Squadra/pull/102). The pictures come from a throwaway prototype drawn by the game's own renderer: [the agreed look](../Art/Darts/renders/battlefield/orbits/agreed.png), [in motion](../Art/Darts/renders/battlefield/orbits/agreed.webp).

## Problem Statement

Parked Darts circle their world flat on the map, like a wreath laid around a disc. The world looks like a picture with ships around it, not a globe they orbit. On Aureole and Rime it is worse: the rings tilt around the globe while the Darts cut across them on a path of their own.

## Solution

Parked Darts orbit along their world's equator. They cross in front of the globe, pass its edge and disappear behind it, along the rings where the world has them. Everything a player reads the map by stays readable: fleet strength, whose Darts they are and an attack on its way.

The orbit replaces the owner ring's job of framing the world, so the ring is hidden until it gets a new look. A stronger glow in the owner's color shows who owns a world meanwhile. Only the drawing changes. Orders, travel times, battles, capture, counts and results stay as they are.

## User Stories

1. As a player, I want parked Darts to pass in front of their world and behind it, so that the world looks like a globe they orbit.
2. As a player, I want Darts at a ringed planet to fly along its rings, so that the planet, its rings and its fleet belong together.
3. As a player, I want worlds without rings to lean their orbits their own way, so that the map doesn't look stamped.
4. As a player, I want parked Darts to keep their shape and paint readable at normal zoom, so that I can still tell a few ships from many and mine from theirs.
5. As a player, I want the exact count to stay in place under the world while Darts pass out of sight, so that I never misjudge a fleet, even a single Dart.
6. As a player, I want to see who owns a world with no Darts parked there or with a capture under way, so that a hidden fleet or a hidden ring never costs me that.
7. As a player, I want a fleet to leave at once when I order it, also from behind the globe, so that the new orbit never delays an order.
8. As a player, I want defenders to swing out of orbit to meet an attack and survivors to ease back into it, so that no Dart jumps or pops into view.
9. As a player, I want battles to look and play as they do now, so that I can follow both fronts.
10. As a Sandbox user, I want the same orbits in the live run and in the Edit Mode preview, so that I can judge them in context, and the orbit speed setting to keep working.
11. As a visual author, I want a new world surface to get its orbit from the values it already has, so that adding a look needs no extra step.
12. As a developer, I want one rule for where an orbit runs, so that missions, the Sandbox and its preview can't drift apart.

## Implementation Decisions

### Each world's orbit

An orbit is described by its **opening**, its height divided by its width on screen, and its **lean**, the turn of its long axis on screen. Both come from the look of the world's surface:

| World | Opening | Lean |
| --- | --- | --- |
| A planet with visible rings (Aureole, Rime) | Its rings' `_RingOpening` (0.40 and 0.61) | Its rings' `_RingRoll` (0.19 and −0.88) |
| Any other surface with an axis tilt: the other planets, the moons, Cinder and Ferrite | 0.40 | The opposite of its `_Tilt`, so the orbit follows the surface's equator |
| A rock with a roll in the view: Arkose, Jasper, Kyanite, Sleet and Tephra | 0.40 | Its `_Roll` |

- A world has rings when its surface has a ring opacity above zero. Most surfaces without rings still carry the ring properties at their defaults, and those must not be used. Some surfaces lack them altogether.
- 0.40 is one value for the whole game, not a setting of each look. It was [compared with 0.25 and 0.60](../Art/Darts/renders/battlefield/orbits/opening.webp): 0.25 crowds large fleets, and at 0.60 the far side shows above the pole and no longer reads as an equator.
- The mission file format, the mission editor and the world materials don't change.
- The side of the orbit below its long axis is the near one, as for the planetary rings.

### How Darts move on it

- Darts cross the near side from right to left along the lean, the way the globes and rings turn. This is the opposite of today's direction, which would send them against the spin. A negative orbit speed in the Sandbox still turns them the other way.
- A Dart moves at a steady rate around the orbit in the orbit's own plane. On screen it then looks fastest in front and behind and slowest at the two ends, as a tilted circle does.
- The lanes, the two heights, their radii, spacing and speeds, the change of formation above 32 drawn Darts and how many Darts are drawn all stay as they are, measured in the orbit's plane. The outer lanes stay slower than the inner one.
- Parked Darts keep their engines dark, and a turn along the orbit still needs no thrust and no banking.

### How the hulls lean

- A parked Dart points its nose along its path on screen, and its hull tilts **halfway** from the map to the orbit's plane: 33° at an opening of 0.40, 26° at Rime's 0.61.
- This favors readability over physics. [Compared](../Art/Darts/renders/battlefield/orbits/lean.webp) with the exact plane, which turns hulls into slivers, and with hulls facing the camera, which look like icons sliding along a path.

### In front and behind

- A Dart behind the globe is hidden by the globe's visible edge, hull part by hull part as it crosses. It never fades, pops or vanishes whole. The same edge hides everything that belongs to it: the glow of a cooling engine, its jets, the charge of its guns.
- Hidden means hidden, for a lone Dart too, which is out of sight for about 4 of every 15 seconds at a planet of radius 1. There is no silhouette and no marker: the count and its color stand for the fleet. In the prototype no more than about a quarter of a larger fleet was hidden at once.
- Darts draw over the planetary rings on both sides, since they fly in the same plane, and over the globe's atmosphere glow. Behind Aureole's translucent rings they faded almost to nothing.
- Darts on the far side keep their full paint and light. Darker Darts were tried for the lower height and looked like shadows.
- An asteroid hides Darts with its real, turning outline, not with a circle around it. Its own drifting stones and dust may pass over them.
- Travelling fleets, battle fronts, shots, explosions, sparks, counts and the HUD draw in front of the globe, as now.

What the prototype showed about drawing this, for the implementation to weigh:

- A globe and its rings are one transparent draw that writes no depth. Sorting far Darts below it hides them at the exact edge, but puts them under the rings too.
- Writing the globe's disc into the depth buffer first and drawing far Darts behind that disc, above the surface, hid them at the edge and kept them over the rings. It gave clean edges with the 8x anti-aliasing the scenes use.
- A disc is wrong for asteroids. They have no rings, so sorting far Darts below their surface already uses the real outline.

### Leaving, arriving and fighting

> **Note:** changed after the first play test. Darts used to jump along the orbit whenever their number changed, and a launch stopped them in a formation before it set off. Now they keep their lane and order and move over slowly, never backwards. New Darts appear in the widest gaps, beyond the world where there is a choice. A launch has no gathering: each Dart glides on, banks round to its course within about a second and closes up with the others on the way. Arriving fleets string out along the orbit. Correcting puffs, out of scope below, are drawn in orbit too. Fleets fly at 1.6 units a second instead of 2.4. After the second play test fleets no longer stop in front of the world they reach. They brake earlier, turn nose first while they glide in, and are in their battle front when the battle starts, or curve straight into the orbit. After the fourth play test nobody forms a front. The fleets [meet on the move](../Art/Darts/README.md#battles-in-motion), and a fleet that lands joins the orbit round both sides of the world. After the fifth play test Darts no longer find their own way in a battle or a landing: they fly in flights that follow planned courses.

- **One rule for every change:** a Dart changes between in front of the globe and behind it only while it is outside the globe's outline. Its place, facing, lean and speed carry on from where they are.
- **Launch.** A fleet leaves at the moment of the order, in the gathering time it has today, from where its Darts really are. One behind the globe comes out past the edge on its way to its place in the formation. Hulls level out as they gather. No launch waits for a Dart to come round.
- **Arrival.** Darts ease from the travelling formation into their places in the orbit. One whose place is on the far side goes round the edge to reach it.
- **An attack on its way.** Defenders swing out of orbit to their front in the time they have today and level out. One that is hidden comes round the edge.
- **Battle.** Fronts, sidesteps, aiming, fire, hits and losses stay flat on the map and don't change.
- **After a battle.** Survivors ease back into orbit from where they fought and take up its lean.
- **New Darts** appear at their places as today, also when that place is hidden.
- Pausing, changing the game speed or orbit speed, resetting, restarting and editing a count while paused behave as today. A new orbit speed carries on from where every Dart is.
- Worlds that touch or coincide keep working. A fleet that needs no travel time stands at its target's orbit without a trip being planned.

### Showing the owner

- The owner ring is not drawn, neither the solid ring of an owned world nor the dashed one of a neutral world. Its object, style settings and the builder's wiring stay for its [new look](backlog.md#owner-ring-look).
- The aura of an owned world gets stronger: an opacity of 0.34 to start from, instead of 0.11, tuned in the Sandbox. A neutral world's stays at 0.03. The flash on a capture and the boost while selected still add to it. With today's aura, an owned world with no Darts [read as neutral](../Art/Darts/renders/battlefield/orbits/ownership.webp).
- During a capture the aura keeps the owner's color, while the arc, the Darts and the count show the captor's.
- The capture and selection rings stay round and as large as they are. They are part of the interface, not of the world.

### What stays put

- The count stays below the world, clear of the lowest point its fleet's orbit reaches rather than the lowest Dart at the moment, so it doesn't bob as Darts circle.
- The area that takes a click, hovering, the order line's two ends, the camera's framing and limits, and the shockwaves and sparks around a world keep using the round orbit distance.

### Shared parts and their users

- **`WorldView`** (Match) owns each world's orbit, since it knows the world's surface, and stops drawing the owner ring. In missions it is used by `GameController`, `FleetLayer`, `PlayerOrders`, `OrderPreview`, `Battlefield` and `MatchFeedback`; in the Sandbox by `SandboxWorld`, `SandboxPreview`, `SandboxDarts`, `SandboxOrders` and `SandboxRun`. The orbit and click distances keep their values and meaning, so only the users that place Darts change. `SquadraSceneBuilder` and `SquadraSandboxBuilder` keep wiring the same fields.
- **The rule for a tilted orbit** is new and belongs to `Visuals/Rules`, next to the flight rules, in plain C#: from a point on the round orbit, the opening and the lean, it gives the place on screen, the direction of travel, the hull's pose and whether the point is on the near side, and it finds the point of the orbit for a place on screen. Everything that places a parked Dart goes through it once.
- **`DartFormations`** (Match) keeps placing Darts on the round orbit and in battle fronts. Its orbit places go through the rule above. Users: `FleetLayer` and `SandboxDarts`, brought along together.
- **`DartSwarm`** (Match) starts a launch from the Darts' places, poses and speeds on the tilted orbit. Users: `FleetLayer`, and `SandboxDarts` for fleets already on their way, which have no launch and don't change.
- **`DartPlanes`**, with `DartBatch`, `DartInstances` and `DartDriveBatch` (Visuals), draws the far Darts apart from the near ones, at both heights, with instancing and with the mesh fallback. Users: `FleetLayer` and `SandboxDarts`. `DartBatch` is also used by `docs/visual-catalog/render-pictures.cs`, whose pictures of a Dart must not change.
- **`WorldStyle.asset`** (Visuals) holds the aura's opacity, shared by the Mission and Sandbox scenes. The default in code changes with it, since `SquadraAssetBuilder` makes a missing style from the defaults.
- **World surfaces** (Visuals): their looks don't change. If hiding Darts needs a change to a surface shader, its other users must look the same: the Dodge Practice scene, which shows Aureole and Lune, and the catalog pictures.
- **Kept apart:** the Showcase, Dodge Practice, the main menu's paintings and the Quick Play map draw no fleet in orbit through these parts. Dodge Practice's "orbit" is the base's own, not a Dart's.

### Order of work

1. Record matched pictures and runs of Mission and Sandbox. Then, preserving behavior, add the rule for a tilted orbit and send every parked Dart through it with an opening of 1, no lean and today's direction. Pictures, timing and tests stay the same.
2. Draw far and near Darts apart, hidden by the globe or the rock, with both rendering paths. Nothing is on the far side yet, so nothing changes on screen.
3. Turn on each world's opening and lean, the new direction and the half lean of the hulls, with the count's place, in Mission, the Sandbox and its preview together.
4. Bring launches, arrivals, gathering and returns along, one at a time.
5. Hide the owner ring and tune the aura.
6. Repeat the pictures, runs and measurements. Update the README, the visual catalog's text and its `dart` entry, and `Art/Darts/README.md`, which calls today's orbit provisional.

Each step passes its tests. Steps 3 and 4 land in one pull request, since a launch from a tilted orbit would jump between them.

## Testing Decisions

- **`Visuals/Tests`,** for the rule, following `ShieldSurfaceTests`:
  - an opening of 1 with no lean gives today's round orbit;
  - Aureole's and Rime's values put points on their rings, signs included;
  - the near side is the lower one, and Darts cross it from right to left;
  - equal times cover equal parts of the orbit, and the direction of travel matches the places around it;
  - a point found from its place on screen is the point it came from, for the near and the far side;
  - the nose follows the path and the hull tilts half as far as the plane, all the way round and without a jump;
  - the lowest point reached is right for a leaning orbit.
- **All Edit Mode tests** pass unchanged, `Match/Tests` above all: no count, casualty, arrival or result depends on the orbit. The format check passes.
- **Played,** in `Match/Scenes/Mission.unity` and `Sandbox/Scenes/Sandbox.unity`, at the closest view (3.5 units), the starting view (10) and the whole map, with matched pictures and short clips:
  - Aureole, Rime, a planet without rings, a moon, and asteroids of both kinds, a long, low one such as Tephra among them: near side, far side, and Darts crossing the edge, checked for pops, leaks of glow and gaps beside a rock.
  - 1, 3, 24, 32, 33 and 64 drawn Darts, in every player color and gray, against bright and dark worlds and backdrops.
  - Launches from in front, from behind and from both ends of the orbit; landings; defenders gathering; reinforcement; the return of survivors; a capture, uncontested and interrupted; two worlds close together with fleets at both.
  - Pause, game speed, orbit speed (a negative one too), a count edited while paused, a player recolored, reset and restart. The Edit Mode preview matches the first live frame.
  - `Art/Darts/ReviewIntegration.cs` still passes, with its fleet between worlds at the same place.
  - Clicks and hovering land where they did before.
- **Every scene starts:** `python Checks/check.py scenes --restore`, looking at the pictures.
- **Cost:** repeat the runs with 100, 500, 1,000 and 2,000 visible Darts described in `Art/Darts/README.md`, with instancing and the fallback, on the same machine and settings before and after. No managed allocations in the match and fleet steps, and no regression from the 60 fps editor baseline that isn't explained.

## Out of Scope

- The owner ring's new look: [backlog](backlog.md#owner-ring-look).
- Tilting battles, travelling fleets, or the capture and selection rings.
- An opening for each look, or an orbit set by the mission author.
- Orbit speeds from gravity, orbits in both directions, banking, and correcting puffs that are not drawn today.
- Marking or showing Darts behind the globe, and darkening them there.
- Match rules, sounds, the Dart's model, world surfaces and anti-aliasing.

## Assumptions to Validate

- That a launch, a gathering and a return look right from behind the globe within today's times, under a second at most and shorter still on short trips. The prototype showed parked Darts only.
- That Darts and their glow stay hidden at the edge of every asteroid, the rocks that sway or turn end over end among them.
- That large fleets don't clump at the ends of the orbit, where a tilted circle packs them closer on screen, at openings of 0.40 with 64 drawn Darts.
- That the stronger aura tells owners apart for every player color, on the blue and violet parts of the backdrop above all, on neighboring worlds whose auras overlap, and in the whole-map view.
- That drawing the far side apart stays within the frame time measured for 2,000 visible Darts.
