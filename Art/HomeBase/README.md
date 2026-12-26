# Base of operations: art sources

The Crowned Wheel in orbit over Aureole, as the [Base of Operations](../../README.md#base-of-operations) scene shows it. Everything is built by scripts, so a change goes into a script and never into an exported file. The approved pictures are in [`reference`](reference); `concept-base.png` counts most.

One unit is about 25 meters. A Dart is one unit long and a crew member 0.07 tall. X runs right and Y away from the camera.

## Building it

From the repository root:

```powershell
blender --background --factory-startup --python Art/HomeBase/build_base.py -- --bake
```

| Script | Writes | Takes about |
| --- | --- | --- |
| `build_base.py` | every model, `Assets/Squadra/Visuals/Models/HomeBase/<Model>.fbx` | 20 seconds |
| `build_base.py -- --bake` | the models and their light maps, `Textures/<Model>Light.png`, on the graphics card and with a fixed seed | 5 minutes on an RTX 4080 SUPER |
| `build_base.py -- --draft` | the same at half size and with few samples, for looking at | half a minute |
| `build_base.py -- --check --no-export` | nothing: it lists faces that would flicker and pieces that float (`check.py`) | 15 seconds |
| `surfaces.py` | the tiling surfaces, `HullShape.png` and `HullTone.png` | 15 seconds |
| `clouds.py` | the planet's clouds, `Clouds.png` | a minute |

`--only <model> ...` keeps it to some models. The others still darken and light them in the bake. Commit only maps baked with `--bake`, never drafts.

Run the check before a bake. It looks at the whole base as it stands, which the delivery gate can't: `Art/ConceptToModel/gate.py` judges one model alone, so it calls everything on a building site's floor floating (the floor is part of `Wheel`), and it also counts overlaps nobody can see.

Then run **Squadra > Build Base of Operations Scene**. It makes what is missing and keeps every value tuned in the scene.

## Part map

| Part | Where | What it is |
| --- | --- | --- |
| Outer ring | `wheel.py`, `ring_sector` | 12 sectors of 4 bays: deck with the tram's channel, armored walls outside and inside, machinery and masts below |
| Rooms in the ring | `galleries.py` | six bays of the front, open behind glass with people in them: a lookout in a blister of glass, a hall two decks high, a landing with a stair, a garage and the crew's cabins; and the shelter on the deck where carts stand. `ROOMS` says which bay holds what |
| Sails | `sails.py` | two solar wings on the right, turned so that the star's glint holds a few of their segments, two pale radiators on the left, almost edge on to the star, and more solar wings folded under the ring's front |
| Citadel's ring | `wheel.py`, `citadel_sector` | 6 sectors, exported as `Platform.Command`, since pointing at it means Command |
| Platforms | `wheel.py`, `platform` | one per dock in `layout.py`, two of them free |
| Roads | `wheel.py`, `road` | straight decks on girders between docks and rings, from the list in `layout.py` |
| Citadel | `citadel.py` | five terraces, the tower with its ribs and gallery, the bridge with its room and crew, four horns, two ramps that climb from the ring to the bridge, the door with a seat for every mission's lamp, the crest, small rooms in the terraces' lips, lattice masts, two pads, the dish |
| Heart | `heart.py` | the keel under the citadel with the reactor in it; the slit its light comes through is an object of its own |
| Heraldry | `heraldry.py` | the relief of a Dart over Command's door, after the outline of the real model, and the plates along the first terrace |
| Places | `places.py` | seven building sites, the finished Evasion Field, the builder drone with the plate it carries, and the one container that is delivered |
| Holograms | `plan.py` | what is still to be built, as bare solids and few lines: broad ones for the outline, thin ones inside it |
| Traffic | `traffic.py` | tram, cart, shuttle, crew |

Empties in the models mark points the game reads:

| Mark | Meaning |
| --- | --- |
| `Dock.<name>` | where a place stands |
| `Road.<n>.A`, `.B` | both ends of a road, for the carts |
| `Track` | the middle of the tram's channel |
| `Walk.<name>` | a point of the circle the crew walks on a platform |
| `Pad.<n>` | a shuttle's pad on the citadel |
| `Stop.<n>` | on the tram's track, where it stops at a road |
| `Stock.<n>` | the top of the pile of armor plates the builder drones fetch from |
| `Work.<n>` | where they weld the plates in, in this order: a plate's middle on the hologram's skin |
| `Bay.<n>`, `Bay.Lead` | the middle of a Dart parked in the Hangar, and of the commander's own on the turntable |
| `Campaign.<n>` | the lamps over the citadel's door, one for every mission |
| `Table` | the top of the table in the bridge's room, over which its hologram stands |
| `Heart.Top`, `Heart.Foot` | both ends of the slit in the keel |

`Work`, `Bay` and `Campaign` are turned as well: `mark(name, point, out)` in `kit.py` makes the mark's forward in Unity point along `out`, which is out of the wall or where the Dart's nose points.

What the game turns is an object of its own, with its origin on the axis, upright: `Radar` in `Command` and `Turntable` in `HangarSite` (the disc and the cradle; the rim, the pit and the collar round the disc stand still). `Heart.Detail` in `Command` stands still and only shines: the blue slit in the keel, by itself so that its light can breathe.

An object whose name ends in `.Detail` holds the small parts of the one beside it. It is drawn but can't be pointed at.

## How a part gets its look

- **One material for everything solid.** A vertex color says which color, surface, shade and wear a part has, so a whole model is drawn at once. The names are those of [`HomeBaseHull.shader`](../../Assets/Squadra/HomeBase/Shaders/HomeBaseHull.shader).
- **Paint** is flat shapes a hair above the armor, never a texture of its own: `part.emblem` and `part.lettering` draw the squadron's emblem and any words, on a wall through `part.on_wall`. The squadron's blue is for these and for a few things people touch: doors, seats, the way along the hall's glass.
- **Edges catch the star.** The looks named `EDGE` go on the narrow bevels along kerbs, ribs and the terraces' lips. They and the dark recesses under them draw the base's form from afar.
- **Surfaces** tile on the first texture coordinates, which are in units. They are made from geometry drawn by `surfaces.py`, never from a generated picture. Two strips of `Trim` are for one thing each: `Solar` for solar cells, and `Room` for whatever is indoors, smooth and without dust or wear, for at a room's size the armor's surfaces look like rough stone.
- **Lamps cost nothing while playing.** `part.lamp(...)` puts a lamp into the bake only. The map holds how open a point is, the light of the place's own lamps, of the white lamps, and the star's light bounced back, so the game can brighten each kind by itself. Cycles doesn't denoise what it bakes, so `bake.settled` takes the grain out, patch by patch.

- **No two faces in one plane.** They would flicker as the camera moves. Paint, strewn parts and crossing girders therefore each lie a hair higher or are a hair thinner than their neighbors (`Part.hair` in `kit.py`).

## Adding a place

1. Use a free dock, or add one to `DOCKS` in `layout.py` with a road to it in `SPOKES`.
2. Write its model in `places.py`, round its dock as the origin, and list it in `MODELS` in `build_base.py`.
3. Check it with `--check`, then build and bake it with `--only <model>`, and the `Wheel` too if its dock or road is new.
4. Add its entry to `Assets/Squadra/HomeBase/Places.asset`. No code changes.

Two platforms stand free, and a further ring fits outside the present one. The traffic that uses the free ones gives way to a place there: the left shuttle and the drone that unloads it on `Free.1`, the pair on watch, its crew and cart on `Free.2`. A title that would lie over a nearer one gets a longer stem by itself; the wide view was tried with twelve places.
