# Warp: art sources

How the [warp](../../docs/visual-catalog.md#warp) of the Darts is made, filmed and heard. Nothing of it is modeled or painted: shaders draw all of it from the seconds since the jump, so it can be slowed, held and run backward. The two concept pictures it was built toward, generated with Codex, are in [`reference`](reference).

## The idea

Space is a taut, clear skin and the Dart a needle. That decides what belongs and what doesn't: lines, film, tears and ripples do; fire, smoke, lightning and a tunnel of streaks don't. White is kept for the moment of the jump, and everything else is ice blue, violet and pale gold on dark, with the owner's color in the hull.

## What draws it

`WarpEffects.cs` hands every Dart's warp to the shaders in one buffer and draws each part once for all of them.

| Part | Shader | What it is |
| --- | --- | --- |
| Bent space | `WarpLens` | A quad at the point that shows the picture behind it shifted. It never bends a Dart: `WarpPicture.hlsl` leaves out all that is nearer than the end of the warp |
| Hull | `WarpHull` | The Dart's hull with its lines, dark in the hush, drawn out at the jump and cooling after an arrival; once more as the echo |
| Hole | `WarpRift` | The torn rim and the other sky inside |
| Bow wave | `WarpBow` | A shell whose edge splits light |
| Lines | `WarpThreads` | Ribbons turned to the camera: threads, braid, lip, ripple, tears and the line itself |
| Flash and dust | `WarpSparks` | One star and the grains the echo crumbles to |

**Squadra > Build Showcase Scene** makes the look, its materials, the hull's mesh and the map of its lines (`WarpLookAsset.cs`, `WarpHullMesh.cs`, `WarpHullMap.cs`) when they are missing. After the Dart's close-up model has changed, delete `Meshes/WarpHull.asset` and `Textures/WarpHullLines.png` and run it again.

Tune the timing, the number of threads and the shares of a squadron on `WarpLook.asset`, and brightness and widths on the materials, also while the Showcase plays. Three things have to agree: the seconds in which a Dart is drawn out (`WarpTiming.cs` and `Warp.hlsl`, which a test compares), those in which the echo crumbles (`WarpEcho.mat` and `WarpSparks.shader`), and the hush with the sounds (`HUSH` in the script below).

## Sounds

`python Art/Warp/sounds/make_warp_sounds.py` writes them all to `Assets/Squadra/Warp/Sounds`, the same every time. `WarpSounds.cs` plays them: one gathers, the first Dart has a whole sound, and each that follows a light passage, all of them notes of one open chord.

## Looking at it

The scripts run in the open editor through `unity command script eval`, while the Showcase or the Base of Operations plays. Each says at its top what it reads.

- `ReviewWarp.cs` films set shots at a fixed step into `Logs/Warp`. It switches the Showcase's own model off, so start Play Mode again afterwards.
- `pack_films.py` lays the pictures out as a sheet or packs them as a `.webp`; those in [`renders`](renders) were made so.
- `EncodeFilms.cs` joins leaving and arriving into an `.mp4` with the sounds.
- `ReviewFleet.cs` draws 100 and 300 warps over the Sandbox's battlefield, from above, and prints what they cost.

## Tried and dropped

- **Bending all that is on the screen:** it smeared the Darts beside the point and the base behind it into rainbows.
- **A cross of light at the point:** that is a lens, not a place in space. The flash lies along the flight.
- **Streaks inside the hole:** they filled it with white. The sky seen through it says more.
- **A whole hole for every Dart of a squadron:** two dozen of them hid the wave that runs through the formation.
