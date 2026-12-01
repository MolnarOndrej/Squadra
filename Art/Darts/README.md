# Dart art sources

The Dart's art sources: the Blender script, the draft it builds, its renders and the references. Unity never imports this folder. The specifications are [stage 1, concept](../../specifications/dart-look-stage-1-concept-spec.md), [stage 2, close-up model](../../specifications/dart-look-stage-2-close-up-model-spec.md) and [stage 3, battlefield](../../specifications/dart-look-stage-3-battlefield-spec.md).

| Path | What it is |
| --- | --- |
| `build_drafts.py` | Builds the stage 1 draft of design A, interceptor, renders it and exports it for the Showcase, using the shared Blender code in `Art/ConceptToModel/blender_model.py`. |
| `drafts/dart-draft-a.blend` | The draft, rebuilt from scratch on every run. |
| `renders/a/` | The review pictures (below). |
| `renders/sandbox-10-units-high.png` | A capture from the game, the scale the gameplay comparison uses. |
| `reference/` | The generated references. They set the direction only; they are never textures, never traced and never ship. |

Designs C (frame) and the mix of A and C were drafted too and set aside by the author in favour of A.

## The references

- `dart-concept-a2-interceptor.png`: the approved concept of design A, from above and in three-quarter view. The draft's outline from above and its paint panels are measured from it, pixel by pixel, at 787 pixels per unit.
- `dart-a2-turnaround.png`: the same design from above, the side, the front and the rear, generated from the concept because the concept shows no side or front. Its heights are used; its front and rear spans came out about 20% too wide and are not.
- `dart-a2-nose-detail.png`, `dart-a2-tail-detail.png`, `dart-a2-underside-sections.png`: close-ups of the nose (gun bays, sensor eye, retro jets), the tail and engine, the underside and three cross-sections, generated from the concept and the turnaround. They settle what the concept does not show, such as where the retro jets sit; their scales disagree with one another, so nothing is measured from them.
- `dart-a2-gun-detail.png`, `dart-a2-mid-body-detail.png`, `dart-a2-wing-edge-detail.png`: the gun's profile and how its bay cradles it, the spine's levels with the blocks and the hatch's screws, and the wing's thick edges, generated from the concept for the second round of detail. Shapes are taken from them; sizes still come from the concept.
- `dart-concept-c2-frame.png`, `dart-scale-a2.png`, `dart-scale-c2.png`: the first round's references for design C and the readability sheets.

## Building

From the repository root, with Blender 5.3:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python Art/Darts/build_drafts.py
```

A run takes about 20 seconds. After `--`, `--no-render` only saves the `.blend` and the export; `--renders <dir>` renders into another folder without saving the `.blend` or the export, to look before replacing the review pictures; `--compare <dir>` renders only the comparisons with the concept. A rerun reproduces the renders to within 1/255 per channel. A change made by hand in the `.blend` goes back into the script, since the next run overwrites it.

## The export

Every run that saves the `.blend` also exports the draft to `Assets/Squadra/Visuals/Models/DartStandIn/DartDraftA.fbx`: the hull, the parts, the mount points and the muzzle points under the root, with the names and materials listed below. It is the Dart's stand-in in the [Showcase](../../README.md#showcase) until stage 2's close-up model takes its place; missions and the Sandbox never use it. Unity turns only the root to stand the model up, so the stand-in sets the root's rotation back to none and the hull lies as a Dart lies on the battlefield: nose along +X, left along +Y and top toward the game's camera.

Unity imports it with the stand-in's own URP materials in place of the draft's (`Models/DartStandIn/Materials`, in the draft's paint, metal and glow colors), and the `DartStandIn` prefab beside it offers the Dart's controls with what the draft has: the paint, the bank, the charge glow on the copper bands and the mount and muzzle points. **Squadra > Build Showcase Scene** makes the materials and the prefab when they are missing (`DartStandInAsset`). An FBX records when it was written, so a rerun changes the file even when the draft is the same: commit it only when the draft changed.

## What the draft holds

A blockout: outline, volumes, part placement and paint areas, with flat paint and metal colors. Built one Blender unit long from the nose tip to the rear corner of the wingtips, nose along +X, top along +Z, the wings' mid-plane at z = 0, under a root empty `Dart`:

- `Hull`, one mesh of five pieces:
  - the body: a faceted fuselage on three levels above the wing roots (a flat top, a steep side, a lower ledge out to the wing), then an upright side and a flat keel; blue above the wing roots where the cover leaves it showing, bare metal beside the cover at the rear and in a strip along the ledge beside the cover all the way to the nose, grey below; flat along the top from the tail to about the guns, then a straight taper to the needle nose; grilles along the grey rear of the ledge; the two blocks beside the spine, each a wedge lying on the ledge on a base flange, with two sockets and a slot on top; the sensor vent behind the nose, square at the back and pointed at the front, its floor ramping up to nothing;
  - the blue cover: a raised plate on the spine, following its levels a little above them with a stepped edge all round; from above it is narrow where it starts over the grey tail, widest at the hatch, and narrows along the nose to the tip, with the nose vent cut through it;
  - the wing and nose ledges: a solid grey frame, thick at the root and still thick at the tips, with a chamfered edge all round whose side wall has a groove along it, and the vents; from the gun bays forward the nose ledges are a flat plate running to the nose, just below the barrels;
  - the blue paint panels, sunk into pockets in the grey frame;
  - the tail: the boxy grey housing ahead of the engine collar that the blue spine grows out of, the raised grey armour over the tail fins, a band of even width from the fin to the engine, standing tallest beside the engine, and the sensor blade lying in the nose vent.

  The `SensorEye` is set into the nose.
- Mount points, empties on the hull: `Mount.Engine`, `Mount.Gun.L/R`, `Mount.RetroJet.L/R`, `Mount.Shield`, `Mount.Wing.L/R` (wings or armour; empty in this draft).
- Parts, each under its mount and built in the mount's space, so another can take its place, and each set into the hull rather than on it:
  - `Engine`: an armoured collar with eight clamps round a heat-stained bell, the hot glow deep inside at the throat;
  - `Gun.L/R`: a bullet-shaped rear growing into the fattest part, a ribbed ring, the receiver, a copper band, a sharp cone down to a sleeve, a step and a long thin barrel with two rings, then the muzzle. It grows out of a straight feed pipe that runs back under the nose ledge down a dark bore in the bay's back wall, with a gap round it, so from above the gun's rear disappears under the ledge's edge; it lies cradled in a dark trough turned round its own axis, a little wider than the gun, so the ledge holds it from the wing side and the opening comes out as the concept's teardrop, the body's side being the trough's inner wall; its barrel lies in the open over the flat nose ledge, so it has a clear line of fire;
  - `RetroJet.L/R`: braking thrusters that fire forward to slow the Dart while the main engine is cut (the braking engine state), not for turning: each a pod hung under the nose ledge on a short pylon, with a small nozzle sunk in its open front. The pod belongs to the part, so moving or swapping the mount takes the whole jet;
  - `ShieldEmitter`: the round hatch on the spine, with its ring of eight screws.
- Each gun's muzzle point, `Muzzle.Gun.L/R`: an arrow empty at the barrel tip pointing the way it fires (+X).
- Each gun's charge glow area: the copper band at the front of its receiver, material `DartChargeGlow`, copper while uncharged, its emission the charge value. Its pink glow is a placeholder: per-Dart battles will give shots a look of their own and the charge glow follows it.
- The draft has about 5,700 vertices (the hull about 2,300, each gun about 870, the engine about 980). It is the close-up model's starting point, not the battlefield model: that one, at most 256 vertices, is made in stage 3.
- Materials: `DartPaint` (the owner's color), `DartGunmetal` (bare metal: the edge bands, nose ledges, tail section and blocks), `DartGraphite` (dark structure and the underside), `DartHeatRim`, `DartNozzleInside`, `DartSensorEye`, `DartEngineGlow`, `DartShieldNode`.

## The renders

In `renders/a/`:

| Picture | What it shows |
| --- | --- |
| `concept-top.png`, `concept-top-overlay.png` | The concept from above over the draft at the same scale, and the two blended. |
| `concept-three-quarter.png` | The concept's three-quarter view over the draft seen by the same camera, solved from five landmarks (nose tip, nozzle, both wingtips, hatch). The concept is painted with some perspective, so its engine looks larger. |
| `concept-turnaround-side.png`, `concept-turnaround-front.png` | The generated turnaround over the draft, for heights. |
| `closeup-three-quarter-rear.png`, `closeup-three-quarter-front.png`, `closeup-side.png` | Blue, close up, studio lighting over a dark background, guns uncharged. |
| `parts-top.png` | From straight above with the guns fully charged; each mount point, the muzzle point, the charge glow, the sensor eye and the shield emitter labeled on the left side (the right mirrors it). The retro jets sit under the nose ledges, out of sight from above. |
| `banked-closeup.png` | From above in the battlefield's light: level, rolled 30° and rolled 60° into a right turn. |
| `gameplay-colors.png` | At gameplay size over the battlefield background, lit by its warm sun from the top left. Columns: blue, red, green, yellow, purple, orange, gray (neutral). Rows: 16, 20 and 24 pixels long, then 20 pixels rolled 30° and 50°. Each cell is 48 pixels square. `-x4` is the same enlarged four times, pixel for pixel. |
| `comparison.png` | Today's Darts around a planet in the game, beside the 20-pixel rows (level, then rolled 30°), both at 108 pixels per world unit. `-x3` is enlarged three times. |

## The game capture

`renders/sandbox-10-units-high.png` was taken in the Sandbox at 1920×1080 in play mode: the Sandbox opens on its whole map, so its camera was zoomed (`CameraRig.Lens.ZoomAt`) to the starting view's height of 10 world units, then captured with `ScreenCapture.CaptureScreenshot`. The scene was not changed or saved. Retake it the same way if the planets, the dots or the camera's starting height change; `SANDBOX_CROP` in the script picks the planet from it.
