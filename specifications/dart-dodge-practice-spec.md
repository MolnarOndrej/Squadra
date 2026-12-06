# Squadra Dart Dodge Practice

## Problem Statement

Players have no way to practice dodging with a Dart up close or improve the Darts they command. The author needs to see which manoeuvres read clearly and feel good from close up before committing to the Dart's shape or propulsion design.

## Solution

An endless single-player drill keeps a Dart near the center of the screen while projectiles approach from four sides. A tap triggers a quick manoeuvre and an automatic return to center. Each safe dodge earns experience and builds a streak. A qualifying hoop dodge adds two to the streak and earns an Orb, which gives bonus experience and counts toward a practice challenge. Rare incoming Orbs reward staying centered.

The first playable is a standalone practice scene with session-only progression. It establishes a Dodge level that later per-Dart battles can use to give the player's Darts a small chance to evade a shot in Node RTS missions.

## User Stories

1. As a player, I want to see the Dart up close and read where each projectile is coming from, so that I can choose a manoeuvre quickly.
2. As a player, I want to tap a direction with WASD or the arrow keys, so that I can dodge and be ready for the next threat without having to steer back to center.
3. As a player, I want a safe early or late dodge to earn experience, so that I can improve while learning the hoop timing.
4. As a player, I want to see every lane's hoop throughout the run, so that I know where to time a dodge for an Orb as soon as a projectile appears.
5. As a player, I want incoming Orbs to be easy to recognize, so that I know when to stay centered and catch one.
6. As a player, I want a streak to make practice faster and a hit to ease the pace, so that I can keep practicing at a pace I can handle.
7. As a player, I want to see my streak, Dodge level, and challenge progress, so that I can tell what each response earned.
8. As the author, I want to adjust the manoeuvres, timing, pace, and rewards without changing code, so that I can iterate on the drill before finalizing the Dart's look.
9. As a player, I want to hear and see each Orb being collected, so that I know it counted without looking away from the Dart.
10. As a player, I want to pause practice with Squadra's shared menu, so that I can take a break, adjust settings, or leave the drill.

## Implementation Decisions

### Camera and manoeuvres

The fixed third-person camera looks from behind and slightly above the Dart. The Dart starts centered and level. The camera holds its framing and horizon through every manoeuvre. Projectiles and incoming Orbs can approach from the left, right, top, or bottom of the view. Each of the four lanes has a fixed hoop. All four hoops stay visible and readable around the Dart throughout the run, including between spawns and while an Orb approaches.

| Keys | Manoeuvre |
| --- | --- |
| W or ↑ | Lift the Dart. |
| S or ↓ | Lower the Dart. |
| A or ← | Roll left in place, raising the right wing by 90°. |
| D or → | Roll right in place, raising the left wing by 90°. |

A fresh press starts a short pulse from neutral. Play a sound once at the start of each manoeuvre. The Dart moves quickly into the manoeuvre and returns automatically to neutral whether the key is held or released. Each direction must be released before it can be pressed again. The two keys for a direction behave as aliases. Only one manoeuvre can run at a time, and presses made during it expire. A held key never repeats a manoeuvre.

Each projectile has a readable approach lane and an indicated dodge. Aim side threats so rolling the threatened wing out of the path can clear them. Aim the other threats so lifting or lowering the Dart gives it clearance. A projectile that clears the Dart counts as a safe dodge. The indicated input matters for the Orb bonus. The drill can use a placeholder with an obvious nose and wings, and its layout must let the author judge the neutral silhouette, both rolls, and the space the two vertical moves need.

### Hoops, outcomes and progression

Orbs are a reward in every practice mini-game. Each practice defines how players earn them. An Orb grants bonus XP for the stat being trained and counts toward that practice's Orb challenges. Earning one plays a collection sound and briefly animates the Orb flying to the practice's counter.

- **Timing.** Each hoop marks a short visible stretch of its lane just before a projectile can reach the Dart. A fresh press that starts the indicated manoeuvre qualifies anywhere from the projectile center's entry into that stretch through its exit, including the edges. Award the Orb only once the projectile clears the Dart safely.
- **Safe dodge.** Every projectile that clears the Dart grants base dodge XP. A regular safe dodge adds one to the streak. A qualifying hoop dodge adds two to the streak in total and grants one Orb in the same outcome. Award each projectile's outcome once.
- **Hit.** A projectile that hits the Dart grants no XP or Orb and resets the streak. Other projectiles already in flight continue along their paths at their original speeds. The player can still dodge them and earn hoop rewards. The next projectile spawns at base speed, and the launch gap returns to its starting value. Later launches follow the difficulty ramp as the streak rebuilds. The run continues and previously earned progress is kept.
- **Pickup.** Occasionally an incoming Orb takes a projectile's place. Give it a distinct shape and visual treatment. It travels to the Dart's neutral position and is caught by being centered as it reaches the Dart. Catching it grants one Orb. It has no hit outcome, and catching or missing it leaves the streak alone.
- **Progression.** A qualifying hoop dodge and a caught pickup each immediately add one Orb to the current run and grant the same bonus dodge XP and one challenge credit. Total dodge XP advances the Dodge level at tunable thresholds. Show the current run's streak and Orb count, the Dodge level and progress to the next level, and progress toward the challenge target.
- **Orb feedback.** As soon as an Orb is earned, play a short sound and animate the Orb flying to the on-screen counter. The animation starts at the hoop for a qualifying dodge and at the Dart for a caught pickup. Increase the displayed count by one when the Orb arrives. If the player leaves during the animation, the XP and challenge credit already earned carry through the session. Give safe dodges and hits their own distinct feedback.
- **Placeholder audio.** The first playable can use placeholder sounds for manoeuvres and Orb collection. The final sound choices are open.

### Runs, difficulty and tuning

- The first playable is entered through its own Unity scene. Every entry begins a fresh run with the Dart centered, zero Orbs, zero streak, base projectile speed, and the starting launch gap. Ending a run clears its incoming objects and reward animations. Dodge XP, levels and challenge progress carry across runs in the current play session and reset when the game closes or Editor Play Mode ends.
- As the streak rises, newly spawned projectiles start at higher speeds and the gaps between launches shorten. Each projectile keeps the speed it was given at spawn. Set a maximum speed and a minimum gap. Several objects can be in flight, with at most one requiring a response at any given time. Give the player time to recognize its cue and complete a timely manoeuvre, even at the speed cap. After a successful response there must be time to return to neutral and start the next required move. A pickup also has to be reachable from the previous successful response.
- Make the pulse travel, duration and return, projectile paths and cue lead time, hoop placement and timing window, starting and capped pace, streak ramp, pickup chance, XP awards, level thresholds, and challenge target tunable in the Editor. Tune the starting values by playing the drill. Every difficulty setting offered by the drill must preserve a reachable safe dodge and a reachable Orb timing window.

### Pause menu

- Escape or the shared pause button opens the pause menu with **Resume**, **Settings**, **Quit to Menu**, and **Quit to Desktop**. Dodge Practice omits Restart. A hit resets the streak and the pace for new spawns during the current run. To begin a fresh run, leave practice and enter it again.
- Pause freezes manoeuvres, projectiles, spawn timing, and Orb animations. Directional input is reserved for menu navigation while paused. Resume continues from the same moment in the run. Use the shared Settings, keyboard navigation, and quit confirmations. Confirming Quit to Menu ends the run and opens the main menu. Quit to Desktop follows the shared exit behavior.

### Shared parts and their users

- **Pause menu.** `Pause` owns `PauseMenu`, its UXML and USS, and the `IPausableRun` contract. The mission's `GameController` and `SandboxRun` are the current users. Their builders use `SquadraSceneBuilder.BuildPause`, and the Mission and Sandbox scenes reference the shared document and component. Sandbox's panel also imports the pause stylesheet for toolbar clearance. Each run declares whether it offers Restart. The shared menu uses that availability for the visible controls, navigation, and activation. Mission and Sandbox continue to offer Restart. Dodge Practice uses the same document and pause flow with the four actions above.
- **Dart movement.** Dodge Practice owns its camera, manoeuvres, timing, and session progression. A placeholder Dart can be supplied within the practice scene. This drill uses direct arcade manoeuvres for its close-up movement. The flight rules and future battlefield dodge presentation are covered separately. [Dart flight](dart-flight-spec.md)

### Order of work

1. Let a run declare whether it offers Restart through the shared pause menu. Verify the Mission and Sandbox menus still offer the same actions before adding the drill.
2. Establish the drill's rules and their Edit Mode tests for pulses, projectile outcomes, timing, and the difficulty ramp.
3. Play the four manoeuvres and hoop timing in the standalone scene with a placeholder Dart. Tune the camera, silhouettes, and starting pace before relying on model details.
4. Add incoming Orbs, session progression, the challenge display, and Orb feedback, with tests for both ways of earning an Orb. Wire the shared pause menu into the scene. Play through the pace ramp, a hit, pause and resume, and re-entry. Document how to open the drill in `README.md` when implemented.

## Testing Decisions

- **Edit Mode** in `DodgePractice/Tests`, through the public practice rules. Follow the match rule tests for timed outcomes. Verify both key sets, a quick tap, a sustained hold, release and re-press, and overlapping inputs. Check that the Dart returns to neutral on schedule and that changing the time-step size preserves outcomes.
- Cover safe dodges before, within, and after the hoop window. Check both edges, off-center projectile passage through the hoop, the wrong input, and a qualifying press followed by a hit. Confirm a regular safe dodge adds one to the streak and a qualifying hoop dodge adds two and grants one Orb in the same outcome. Confirm exactly one outcome per projectile and exactly one bonus per Orb.
- Check that catching a pickup grants the same XP and challenge credit as a hoop dodge, missing it leaves progression unchanged, and both outcomes preserve the streak. Verify XP thresholds, hit recovery, and a fresh session. Leave and re-enter practice after earning Orbs and raising the streak. Check that the run begins with zero Orbs, zero streak, base speed, and the starting launch gap each time.
- Resolve a hit with a faster projectile still in flight. Check that it continues at the same speed, can still be dodged for an Orb, and leaves enough time to respond to the next projectile, which spawns at base speed.
- Exercise all four lanes from the easiest pace to the cap, including repeat lanes, direction changes, and pickups after the latest valid dodge. Check that the available response time covers cue, movement, and return and that the caps hold through long streaks.
- **Play** `DodgePractice/Scenes/DodgePractice.unity` with the placeholder. Check that all four hoops are visible before the first spawn, between spawns, during manoeuvres, and while an Orb approaches. Check warning readability, hoop entry and exit, wing and hull clearance, pickup recognition, and outcome feedback at both extremes of the pace range. Try the drill in a wide Game view and a narrower one. Have a first-time player describe what earned an Orb and what caused a hit without coaching.
- Try all four manoeuvres. Check that a sound plays once as each pulse begins and that holding a key or pressing a direction during an active pulse produces no extra sound.
- Earn an Orb each way. Check that the sound plays once when the Orb is earned, the Orb flies from the hoop or Dart to the counter, and the displayed count goes up by one on arrival. For a qualifying hoop dodge, check that the streak increases by two as soon as the Orb is earned. Leave practice mid-animation and return in the same session. Check that the run's Orb counter starts at zero while the Orb's XP and challenge credit are already recorded. Check that a safe dodge without an Orb, a hit, and a missed pickup each leave the Orb counter and feedback idle.
- Open pause in Dodge Practice with a manoeuvre, a projectile, or an Orb animation in progress. Check that the four actions are visible and reachable by keyboard, input stays in the menu, and resume continues from the frozen state. Exercise Settings and the quit confirmations. In `Match/Scenes/Mission.unity` and `Sandbox/Scenes/Sandbox.unity`, check that Restart is still reachable and restarts the run after confirmation.

## Out of Scope

- Combined horizontal and vertical manoeuvres, and threats from ahead or behind. Revisit these after testing whether the first four directions read clearly from the fixed camera.
- Final Dart modelling, thruster and nozzle design, and realistic flight.
- Other practice techniques, the single-player hub, and progression saved across launches. [Single-player hub and saved campaign progress](backlog.md)
- Applying Dodge levels in Node RTS combat. The current count-based battle removes Darts in pairs. When individual shots can resolve against individual Darts, the intended upgrade gives every Dart belonging to the trained player a small, capped chance to evade a shot. The chance curve and the combat rules belong with per-Dart battles. [Dart progression and per-Dart battles](backlog.md)

## Assumptions to Validate

- A fixed rear camera can keep a close-up Dart and all four lanes readable while the wings roll edge-on.
- A tap and automatic return give enough control for casual play, and a roll in place looks like it clears a side threat.
- The hoop reads as a timing window over a range of speeds. Players can earn steady progress through safe dodges and noticeably faster progress through well-timed dodges.
- Faster travel and shorter gaps can keep the drill engaging through the first pace cap while preserving time to read each cue.
