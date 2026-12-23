# Squadra Dart weapons and destruction

> This specification takes the Package 08B battlefield prototype as its starting point. The renderer, replays and performance measurements below refer to that build.

## Problem Statement

In Mission and the playable Sandbox the Darts have two fixed guns, but shots leave the middle of the hull as a string of dots in the owner's color. Each shot disappears near the opponent's original position even if the opponent has moved away. A shower of similar dots can mean a Dart was destroyed or that the fleet lost strength while every visible Dart survived. At normal zoom it is hard to tell those events apart.

## Solution

Show the firing gun charge, flash and send a short, bright bolt straight out of its muzzle. A hit stops the bolt at the struck surface. Only a miss or a successful dodge lets the bolt fly past the target on its original course and slowly fade from view. A destroyed Dart disappears in a concentrated white-hot flash that briefly lights nearby hulls.

Package 09 brings these visuals forward from [Per-Dart battles](backlog.md#per-dart-battles). The [existing battle](dart-battle-spec.md) still decides when each side loses a Dart. A visible hit can leave a Dart flying, and a loss can happen without a visible hit.

## User Stories

1. As a player, I want to see which gun is about to fire and follow its shot from the barrel, so that a Dart's facing makes sense.
2. As a player, I want to recognize the same weapon on every side, so that I can tell its fire from fleet colors and engine glow.
3. As a player, I want to see a bolt stop on impact or streak past a Dart that evades it and slowly fade, so that I can tell a hit from a miss as the fleets move.
4. As a player, I want a loss to look distinct from a hit, so that I can tell which Darts survived even when one stands for several.
5. As a player, I want to see the fighting at strategic zoom and the gun detail up close, so that I can follow both fronts without losing sight of the counts.
6. As a player, I want the battle to keep its pace, sound and outcome at every zoom and speed, so that I can still plan reinforcements and pause to inspect the action.
7. As a Sandbox author, I want the same weapons in a live run as in a mission, so that I can judge the effects against different fleets and worlds.
8. As a developer, I want the surface a shot reaches to determine where the effect appears, so that a future energy shield can intercept the shot before it reaches the hull.

## Implementation Decisions

### From charge to discharge

- Each drawn Dart alternates its left and right guns on successive shots. Only the firing gun's marked band brightens to the Dart look's magenta. A short flash at that barrel tip coincides with release. The glow falls back to bare hardware. Keep the cyan eye, engine heat, positioning jets and owner paint distinct.
- Use the named muzzle of the drawn Dart in its pose at release, including its size, roll and height. The bolt starts there and travels straight along the fixed gun's axis. It has a white-hot core, a magenta edge and a short luminous tail. The same weapon serves all owners, including neutral guards. Recoloring a fleet leaves the weapon unchanged.
- Fit charging into the existing time before a shot. Keep the first shot due 0.25 seconds into battle, the existing cadence and weighting by each side's visible strength. Shorten the visible build-up if needed. Never hold a shot or queue a catch-up volley to finish an animation.
- A charge follows its Dart through movement and changes of rank. If that Dart disappears, clear its charge. A replacement shooter for a due shot fires from its own muzzle. A reused Dart inherits neither charge nor barrel history. When fighting ends, cancel pending charges and stop new fire.

### Hits, misses and future dodges

- Judge visible contact along the distance the bolt travelled during the step, accounting for the opposing Darts' motion. A bolt that crosses a hull between frames still strikes it. A Dart that has moved clear leaves no sparks at its old position. Keep the shot local to its battle.
- On the first visible opposing hull it meets, end the bolt at the incoming edge. Throw a small, short spray of sparks whose direction follows the strike. Leave the hull, paint and flight intact. There is no damage state.
- **Miss.** The bolt visibly clears the target on its original heading. Its core and tail gradually lose brightness until they disappear, with enough travel past the target to read the miss at normal speed. Keep the fade within a bounded distance and lifetime. No steering, abrupt cutoff, impact flash or sparks at the missed Dart. A shot already in flight cannot hit a retired Dart or transfer to a new battle.
- **Successful dodge.** When [per-Dart battles](backlog.md#per-dart-battles) introduce dodge chance, the simulation decides whether the target dodges. Show the same straight flight and gradual fade as a miss, even if the drawn bolt briefly overlaps the dodging Dart. Suppress both hull and shield impacts on that Dart. Package 09 adds no dodge roll and assigns no combat outcome to today's sidesteps.
- **Shield hit.** Keep the incoming direction and contact point separate from the hull response. When a future shield intercepts a bolt, stop it at the shield surface and show only the shield response. No bolt or sparks reach the hull behind it. Today every battlefield Dart is unshielded. [Dart progression](backlog.md#dart-progression-training-upgrades-and-shields) retains that work.

### Losing a Dart

| What the player sees | Response |
| --- | --- |
| A bolt strikes a surviving Dart | A small directional spray at contact. No destruction flash. |
| A casualty removes a visible Dart | Remove the hull on the existing casualty step. At its last pose show a tight white-hot explosion, directional sparks and a rapidly fading glow. Briefly light nearby hulls, strongest near the loss. |
| A casualty leaves the drawn count unchanged | Keep the existing reduced, rate-limited cue near the formation. Use a smaller flash with no hull disappearance or full destruction effect. |

Use the incoming direction for a coincident strike. Where there is no corresponding bolt, take the direction from the opposing front. Never manufacture a killing shot, wait for a projectile or change which Dart disappears. If contact and destruction coincide, the explosion takes visual priority. Keep illumination local and restrained even when several Darts disappear together. No hull fragments, persistent debris, large fireballs or screen-wide flash.

### Readability, time and cost

- At close zoom show the individual charge, muzzle flash, bolt, directional spray and reflected light. As Darts get smaller or the fighting gets denser, reduce secondary sparks, glow and illumination first. Keep shot direction, the distinction between contact and loss, fleet colors, gaps and counts legible. Zooming during a shot must leave its path and age intact.
- Keep the existing limits on visible Darts, representative losses, shots and sound voices. Bound simultaneous visual work across battles. Use the optimized batched renderer with reserved capacity and no per-frame managed allocations. Preserve the mesh fallback, both equally lit heights, the 0.24-unit relief, read-only model and current anti-aliasing.
- Use the game clock for the whole effect, including illumination. Pause freezes the picture. Resuming or changing speed continues from the same state. Clear transient effects on reset or replacement of a match. Effects never delay results or a survivor's return to orbit.
- Preserve the simulation, event order, paired casualties, reinforcement timing, aggregation, counts, results and sounds. Changes to effect detail must not perturb the choices that drive flight, visible losses or audio.

### Shared parts and their users

- **Match** owns live battle presentation. Mission's `GameController` and `SandboxRun` share `MatchFeedback`, `FleetLayer` and `DartEffects`. Both get the same firing and casualty behavior. Keep the existing `SoundLayer` cues. Landing and capture sparks keep their own appearance and timing even where they share `DotBatch` with battle effects.
- **Visuals** owns the Dart look, muzzle points, charge color and rendering. `DartPlanes` draws live fleets, travelling swarms and the static `SandboxDarts` preview through `DartBatch`. Carry the same hull appearance through `DartInstances` and the combined mesh. Travel and edit previews have idle guns. The preview stays silent and still. Keep label and effect depths used by worlds, fleet labels, the HUD and other effects.
- **Assets and builders.** Mission and Sandbox share `FleetStyle.asset` and its `DartLook.asset`. Keep the assignments made by `SquadraAssetBuilder`, `DartLookAsset`, `BattlefieldRelief`, `SquadraSceneBuilder` and `SquadraSandboxBuilder`. Preserve authored overrides. No new scene wiring or UI is required by this specification.
- **Close-up users.** Showcase and Dodge Practice use the Dart prefab. Retain the Showcase's manual charge and named points. Dodge Practice's weapons and shield communicate training threats and energy. Keep their behavior and appearance separate from battlefield effects.

### Order of work

1. Record comparable Mission and Sandbox runs. In a behavior-preserving step, separate any shared handling of battle fire and losses from landing and capture bursts where needed. Verify the old pictures, timings and sounds before changing them.
2. Bring the muzzle pose and charge through both rendering paths. Add alternating fire, release flashes and bolts in both live scenes.
3. Add moving contacts, directional sparks and fading misses. Check small battles before tuning destruction and the reduced cue for aggregated losses.
4. Add restrained local illumination and tune the detail against zoom and battle density. Repeat the comparisons and stress runs. Update the README and the visual catalog's `dart` entry with the implemented behavior and game captures.

Keep each step passing its tests. Land this specification separately before implementation.

## Testing Decisions

- In `Visuals/Tests`, follow `ThrusterLayoutTests`, `ShieldSurfaceTests` and `ShieldImpactsTests` for any new visual rules. Exercise their public behavior with alternating guns, cancelled charges, a moving target, a crossing between frames, a miss, the first of two contacts, reversed strike directions, pause and expiry. Compare one large step with smaller steps along the same paths.
- Compare a hit and a near miss at normal speed in both live scenes. A hit leaves no bolt beyond the hull. Track the miss past the target on the same line until its brightness fades smoothly to zero. Pause and resume during the fade. When dodge chance and shields arrive, repeat with a confirmed dodge that overlaps the drawn hull and a confirmed shield hit. Only the dodged bolt should continue past that Dart.
- Run all Edit Mode tests and the format check. Keep `Match/Tests` coverage of battles, reinforcement at a due loss, elimination and results unchanged. Check compilation and the Console. Run the scene startup checks and inspect the captures.
- Play `Match/Scenes/Mission.unity` and `Sandbox/Scenes/Sandbox.unity`. Compare matched before and after Unity captures and short recordings at normal speed, at strategic and closest zoom. Step through both barrels, both heights, a sidestep, a miss, a surviving hit and a visible loss. Check the same events with instancing and the mesh fallback.
- Exercise a duel, unequal forces, compressed fleets, simultaneous battles and reinforcements. Remove a charging Dart, pause mid-flight, change speed and zoom, recolor, reset and start again. Check the final casualty, return to orbit, friendly landing, capture, audio and results. Keep the authored rate settings in both scenes (24 shots, 8 shot sounds and 5 blast sounds per second per battle) and the existing voice limits. Verify the static Sandbox preview, Showcase charge controls and Dodge Practice shields remain unchanged.
- Repeat the Package 08B comparisons described in the prototype's `Art/Darts/README.md` under “Live fleet optimization”. Use the same Unity editor setup at 1920 × 1080 with 8× anti-aliasing and a 60 fps target. The reference replays ended after 312 combat ticks with 38 survivors in Mission and 327 with 36 in Sandbox. Compare counts, casualty steps and sound timing separately from the changed pixels and spark counts.
- Measure 100, 500, 1,000 and 2,000 visible Darts in orbit, flight, two battles and sustained losses. Compare median and 95th percentile frame, fleet, main-thread and GPU times, allocation samples and outliers. Repeat without screenshots. Check for zero managed bytes in the measured match and fleet steps and investigate regressions against the 60 fps editor baseline. Report standalone results separately if measured.

## Out of Scope

Per-Dart combat, damage, dodge chance, upgrades and battlefield shields remain in the [backlog](backlog.md). No new sounds, recoil, training changes, flight or formation changes, travel trails, model redesign, hull breakup or persistent wreckage.

## Assumptions to Validate

- The magenta band and short tail read against every fleet color, bright worlds and dark space. Tune charge duration, bolt width, spark spread and glow falloff from real Unity footage.
- The fixed guns produce enough visible contacts with the current facing and sidesteps. Check this without turning Darts to suit the effects.
- Nearby illumination stays subtle in overlapping bursts. The optimized editor run averaged 16.67 ms between updates for two battles with 2,000 visible Darts without screenshots. Measure how much detail fits that budget. That result gives no standalone performance guarantee.
