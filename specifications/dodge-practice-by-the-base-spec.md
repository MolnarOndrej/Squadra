# Squadra Dodge Practice by the base

**Status:** built on the branch of this specification, which waits for the author's play test. The decisions below say what was built; the pull request that lands it deletes this file.

## Problem Statement

[Dodge Practice](../README.md#dodge-practice) was made before the [base of operations](base-of-operations-spec.md) and has surroundings of its own: a painted nebula, a small globe of Aureole in the corner, a moon, a star with a lens flare, and a light that changes with the Dodge level. The base hangs high over the same Aureole, which fills half its view, under one light that never changes. A player who flies from the base into the Evasion Field would land in a completely different place, and come back from it the same way.

## Solution

The drill is flown at the edge of the meteor shower that passes the base. Aureole lies below as it does from the base, the same star lights the Dart and the rocks, the rocks are those of the same shower, and the base itself hangs in the distance in the upper right, as it stands at that moment. The Darts that pass by fly to it and from it, and when the shield is gone the player's Dart flies home to it.

## User Stories

1. As a player, I want the drill to take place under the same sky, over the same world and in the same light as the base, so that going there and back feels like a short flight, not a change of place.
2. As a player, I want to see the base in the distance while I practice, so that I know where I am and what I am training for.
3. As a player, I want the base in the distance to look as I left it, with the same buildings finished or under construction and the same campaign shown above Command, so that it is my base and not a picture of one.
4. As a player, I want to fly among the rocks of the shower I saw from the base, so that I recognize the place I chose.
5. As a player, I want the passing flights to leave the base and come home to it, more of them as my Dodge level rises, so that the base feels alive.
6. As a player, I want my Dart to fly home to the base when its shield is gone, so that the end of a run makes sense.
7. As a player, I want lasers, bolts, Orbs, drones and key hints to stand out as clearly as before, so that the new surroundings never cost me a hit.
8. As a player, I want the whole world to stand still under the pause menu and slow with a last call, as before, so that nothing gives the pause away.
9. As a player, I want a level-up called out, so that I notice it although the light no longer changes.
10. As a developer, I want the sky, the light, the wheel, the shower and the places to have one owner used by both scenes, so that a change of the base also reaches the drill.

## Implementation Decisions

### Where the drill is flown

- **One space, one camera.** The drill is flown in the base's own space, at true size: a unit is a Dart's length in both scenes. The sky is worked out from where the camera stands, so Aureole, its rings, its moons and the star come out right by themselves. The second camera and its backdrop go.
- **The view** has what the approved mock-up has: the Dart heads up the shower's stream, Aureole's horizon lies behind the Dart, and dark space lies behind the side lanes. Bright rings or clouds behind a lane wash out its laser, so the heading is not free. From the mock-up's own spot the shower passes above the picture and is never seen, so the drill stands on its other side, turned 25° to the left: the shower streams by in the upper left, and none of its rocks flies through the lanes or the drones.
- **The view never changes.** No time of day and no other places as the level rises. The eight orbit points go, with their names. A level-up is called out as "Level N" with its fanfare.
- **The base** stands in the upper right, about 64 Dart lengths off, a clear landmark (picture 2, "Medium", of the mock-ups), a little further left and up than there so that the drone on the right doesn't touch it. It keeps clear of the pause button. The hint of the right lane stands in front of it, so the hints get a dark plate that keeps their words readable, over passing rocks too.

### What is there

- **The base** is the real one: the wheel with every place as its list has it, finished or under construction, the galaxy and the lamps showing the campaign. It is only looked at: nothing lights up under the pointer and no titles show.
- **The shower** is the base's own, in its place, with its rocks and its way. It passes at the speed at which the Dart flies past the drill's own rocks, not at the slow drift seen from the base. The drill's small and large rocks keep their paths, clear of the lanes and hints, and become rocks of that shower: the same stone in the same light.
- **The traffic** keeps its rules: how many flights at which level, two to four Darts in a V, never across a lane or a hint. What changes is the far end of their way, which is the base: a flight heading out grows out of it and passes over the edge of the view, one coming home flies off to it and brakes as it gets there, and the rest pass in front of it. They carry the position lights of the base's squadrons, since a dark Dart far off is hardly seen against dark space.
- **The end of a run:** the Dart flies off to the base and shrinks away beside its tower. The camera turns after it less than before, so that the base stays in view beside the end panel.

### Light and color

- The star's light, the cool light from behind, the light from all round and what metal mirrors are the base's own. The drill's key, fill and star lights and its studio reflections go.
- The rules of the [visual catalog](../docs/visual-catalog.md#dodge-practice) hold: red, orange and gold belong to the threats and the Orbs, nothing in the scenery streaks level across the view, and the lanes and hints stay clear. The base's few warm lamps are too small to pass for a shot.
- The drill keeps its own post-processing: the deeper vignette, and the looks of a hit, a last call and a rush.

### Time

The shower and the traffic run on the drill's time: they stand still under the pause menu and slow with a last call. The work at the base runs on real time, as it does there: from 60 lengths off it is too small for its pause to be missed.

### Shared parts and their users

| Part | Owner | Users | How they are brought along |
| --- | --- | --- | --- |
| How places are lit (`PlaceSiteStyle`) | The base | The base's screen; now the drill's distant base | Becomes an asset of its own instead of values inside the base's scene, with the same values, so both scenes read the same ones |
| Standing the places on their docks | `HomeBaseScreen` | The base's screen; now the distant base | Moves to `PlaceSite`, which both call |
| The orbit's sky, lights, wheel and shower in a scene | The base's scene builder | The base's builder; now the drill's | Moves to a builder class of its own that both call. A test compares the two saved scenes, since each keeps values tuned in it |
| The meteor shower (`MeteorShower`) | The base | The base's scene; now the drill's | Its owner may take its clock (`IClockControl`), as with the Dart's model. The base doesn't |
| The rocks' stone | The base's `MeteorRock.mat` | The shower; now the drill's rocks | The drill's own `Rock.mat` goes |
| The Darts' position lights (`SquadronLights`) | The base | The base's squadrons; now the drill's traffic | The same class and material |
| The camera's drift and zoom (`CameraRig`) | The camera | Dodge Practice's backdrop only | Go with the backdrop |

`StarDust` and the drill's own dust only look alike: the base's drifts slowly round a still camera, while the drill's streams past and thickens in a rush. They stay apart. So do the base's squadrons and the drill's traffic, as the base's specification already decided.

### Order of work

1. Give the shared parts of the base one owner, with no change to how the base looks or behaves.
2. Move the drill into the base's space: the camera, the sky, the light, the distant base, the shower. Remove the backdrop, the globes, the star and the orbit.
3. Turn the traffic and the ending toward the base.
4. Refine the look in several rounds on pictures of the running drill, checked against the approved mock-up and the concept pictures of the Evasion Field.
5. Bring the README, the visual catalog and the automation notes up to date.

## Testing Decisions

- No rule changes: moves, threats, pace, levels, drones and the shield stay as they are, and their Edit Mode tests keep passing unchanged.
- A new Edit Mode test among the project's conventions compares the sky, the lights and the shower saved in the two scenes, so that tuning one without the other is noticed.
- By playing, in `DodgePractice.unity`: every kind of threat against the new background, a level-up, a hit, a last call, a rush, the shield breaking and the flight home, entering while grounded, the pause menu, Practice Again and Back to Base.
- By playing, in `HomeBase.unity`: the base looks and answers as before.
- The way there and back, with the Evasion Field ticked **Built** for the check only.
- The time a frame takes, before and after, at the same window size.

## Out of Scope

- **Opening the Evasion Field,** which puts the drill in the game and in the build. It is a tick in the base's list once this has been play tested.
- **Rocks as threats:** [Rocks before drones in Dodge Practice](backlog.md#rocks-before-drones-in-dodge-practice).
- **Dust striking the shield:** [Dust and small rocks on the Dart's shield](backlog.md#dust-and-small-rocks-on-the-darts-shield).
- **A real drone model:** [Training drone look](backlog.md#training-drone-look).
- **A view that changes with the level.** A tour of several views and a turning light were both mocked up and declined for one fixed view: the base always has the same light, and the best view for reading threats is the same at every level.

## Assumptions to Validate

- The change from the base to the drill and back isn't felt as a jump.
- The base in the distance is a landmark and not a distraction, also after many runs.
- Without the changing light a level-up is still noticed and still feels like a reward.
- The whole base in the picture costs little enough at the author's display resolution.
