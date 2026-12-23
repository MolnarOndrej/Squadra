# Squadra Dart Dodge Practice

## Problem Statement

Players have no way to practice dodging with a Dart up close or improve the Darts they command. The author needs to see which manoeuvres read clearly and feel good from close up before committing to the Dart's shape or propulsion design.

## Solution

An endless single-player drill keeps a Dart near the center of the screen while threats approach along four lanes: from the left, the right, ahead and below. A tap triggers a quick manoeuvre and an automatic return to center. Each safe dodge earns experience and builds a streak. A last-call dodge adds two to the streak and earns an Orb, which gives bonus experience and counts toward a practice challenge. Rare incoming Orbs reward staying centered.

> **Note:** A run now ends: the shield has energy that hits take, and at 0% it breaks, practice is aborted and the Dart flies away. That closes practice for a while, so an entry meanwhile starts no run. The [README](../README.md#dodge-practice) describes the rules and [the visual catalog](../docs/visual-catalog.md#dodge-practice) the look (Worn shield, Shield breaking).

The first playable is a standalone practice scene with session-only progression. It establishes a Dodge level that later per-Dart battles can use to give the player's Darts a small chance to evade a shot in Node RTS missions.

## User Stories

1. As a player, I want to see the Dart up close and read where each threat is coming from and which ways it leaves open, so that I can choose a manoeuvre quickly.
2. As a player, I want to tap a direction with WASD or the arrow keys, so that I can dodge and be ready for the next threat without having to steer back to center.
3. As a player, I want a safe early or late dodge to earn experience, so that I can improve while learning the last-call timing.
4. As a player, I want each threat to mark its path as soon as it appears and to signal its last call, so that I know where it will fly and when to dodge for an Orb.
5. As a player, I want incoming Orbs to be easy to recognize, so that I know when to stay centered and catch one.
6. As a player, I want a streak to make practice faster and a hit to ease the pace, so that I can keep practicing at a pace I can handle.
7. As a player, I want to see my streak, Dodge level, and challenge progress, so that I can tell what each response earned.
8. As the author, I want to adjust the manoeuvres, timing, pace, and rewards without changing code, so that I can iterate on the drill before finalizing the Dart's look.
9. As a player, I want to hear and see each Orb being collected, so that I know it counted without looking away from the Dart.
10. As a player, I want to pause practice with Squadra's shared menu, so that I can take a break, adjust settings, or leave the drill.

## Implementation Decisions

### Camera and manoeuvres

The chase camera looks from behind and above the Dart, high enough to show the lanes beside and below it. The Dart starts centered and level. The camera keeps its heading and horizon through every manoeuvre; it trails a small, tunable share of each move a moment late, so the move is felt without the lanes swinging away. The drill is drawn in real 3D: threats and incoming Orbs fly straight at the Dart from the left and the right at a right angle, from straight ahead and from straight below, and keep their size, growing on screen only as perspective brings them closer. As a threat appears, a targeting laser marks each line its shots will fly, from the far end of its lane to just past the Dart, and stays until the threat passes. The lasers brighten as the threat nears and flare through its last call. Threats from the sides and from below come into view only over the end of their lanes, so their lasers are their cue. Once past the Dart, every shot and every missed Orb flies on, faster, until it is off screen, so nothing that has gone by vanishes on the spot or stays in view long enough to pass for something still coming. Shots from ahead and from below fly on toward the camera, so they shrink away before they get near it.

| Keys | Manoeuvre |
| --- | --- |
| W or ↑ | Lift the Dart. |
| S or ↓ | Lower the Dart. |
| A or ← | Roll left, raising the right wing by 90°, and slide left. |
| D or → | Roll right, raising the left wing by 90°, and slide right. |

A fresh press starts a short pulse. Play a sound once at the start of each manoeuvre. The Dart leaves at once, at full speed, eases into the manoeuvre, holds it a moment and returns automatically to neutral whether the key is held or released. Each direction must be released before it can be pressed again. The two keys for a direction behave as aliases. A held key never repeats a manoeuvre.

Only one manoeuvre counts at a time. A new one can start once the Dart is back past halfway on its way to neutral, where it already counts as centered, and cuts the rest of that return short: what is left of the return is only drawn, easing out under the new move, except that an incoming Orb is caught only by a Dart truly centered, so it counts against the catch. A press made a moment before a new move can start (tunable, 0.12 s to start with) waits and starts its move as soon as it can; only the latest waiting press is kept. Any other press during a manoeuvre is dropped with a soft tick, so the player hears that it was not taken.

Each manoeuvre takes the Dart to one of five spots: the middle, up, down, left or right. A move counts as having reached its spot once it is halfway there. Each threat covers some of the spots, and it hits the Dart if the Dart is on a covered spot when it arrives; it misses otherwise. Three kinds of threat train two skills:

- **Bolt.** A single shot through the Dart's middle that can be dodged more than one way. From the side it sweeps the middle row (left, middle and right), so lifting or lowering dodges it and rolling only slides along it. From below it rises up the middle column (down, middle and up), so rolling aside dodges it. From ahead it covers the middle only, so any move dodges it. Since that asks for no choice, a bolt from ahead is the rarest threat: most threats from ahead that are not salvos are bars.
- **Bar.** A tall shot from ahead only, standing across the middle column (up, middle and down), so only a roll to either side dodges it.
- **Salvo.** Several parallel shots that cover every spot but one gap, so only one move dodges it. From the side a salvo flies along the rows, so its gap is up or down. From below it rises up the columns, so its gap is left or right. From ahead its gap is left or right too: from the chase camera above and behind the Dart, a shot from ahead passing over or under it runs along its hull on screen, so lifting or lowering out of a volley from ahead would not read as getting out of the way.

What is drawn is what decides: each shot of a threat flies down its lane through the spots it covers, so a dodge is seen to leave the threat's path and a hit is seen to strike. While a threat comes down a lane, its lasers show the lines it covers, and a hint beside the lane shows the keys that dodge it; for an incoming Orb, the call to stay centered. The hints are for learning: from a streak of 20 on (tunable) they stay hidden, and a hit brings them back. The controls are shown at the bottom of the screen as pictures of the keys, WASD or the arrows, when practice starts and for a moment after each hit, and not otherwise. A threat that a move dodges counts as a safe dodge. Starting that move in the threat's last call earns the Orb bonus. Threats from behind are left out for now: they would appear late and large past the camera. Later, turrets, ships or structures can fire these threats, to make them easier to read. The drill can use a placeholder with an obvious nose and wings, and its layout must let the author judge the neutral silhouette, both rolls, and the space the two vertical moves need.

### Last call, outcomes and progression

Orbs are a reward in every practice mini-game. Each practice defines how players earn them. An Orb grants bonus XP for the stat being trained and counts toward that practice's Orb challenges. Earning one plays a collection sound and briefly animates the Orb flying to the practice's counter.

- **Timing.** Each threat has a last call: the last moment to start a move that still gets clear. It ends at the latest press whose manoeuvre reaches its spot before the threat arrives, and it lasts a tunable time at base speed that shrinks in proportion as threats speed up. With the starting values it lasts about 0.12 s at base speed and 0.06 s at the cap. A fresh press that starts a manoeuvre the threat leaves open qualifies anywhere in the last call, including both edges. A waiting press is judged by the moment its manoeuvre starts, which is what the player sees, not by the moment its key went down. A press after the last call is too late, and the threat hits. Award the Orb only once the threat misses the Dart. The cue lead runs from a threat's appearance to the start of its last call.
- **Stereo by lane.** Sounds are placed left and right by lane: a threat from the left is heard on the left and one from the right on the right, and those from ahead and from below in the middle. That holds for a hit. A dodged shot's sound, and a near miss's whoosh, sweeps across to the other side as the shot passes. A manoeuvre's sound leans a little toward the side the Dart moves to.
- **Safe dodge.** Every threat that misses the Dart grants base dodge XP. A regular safe dodge adds one to the streak. A last-call dodge adds two to the streak in total and grants one Orb in the same outcome. Award each threat's outcome once.
- **Hit.** A threat that hits the Dart grants no XP or Orb and resets the streak. Other threats already in flight continue along their paths at their original speeds. The player can still dodge them and earn last-call rewards. The next threat spawns at base speed, and the launch gap returns to its starting value. Later launches follow the difficulty ramp as the streak rebuilds. The run continues and previously earned progress is kept.
- **Pickup.** Occasionally an incoming Orb takes a threat's place. Give it a distinct shape and visual treatment. It travels to the Dart's neutral position and is caught by being centered as it reaches the Dart. Catching it grants one Orb. It has no hit outcome, and catching or missing it leaves the streak alone.
- **Progression.** A last-call dodge and a caught pickup each immediately add one Orb to the current run and grant the same bonus dodge XP and one challenge credit. Total dodge XP advances the Dodge level at tunable thresholds. Show the current run's streak and Orb count, the Dodge level and progress to the next level, and progress toward the challenge target.
- **Orb feedback.** As soon as an Orb is earned, play a short sound and animate the Orb flying to the on-screen counter. The animation starts at the Dart. Increase the displayed count by one when the Orb arrives. If the player leaves during the animation, the XP and challenge credit already earned carry through the session. Give safe dodges and hits their own distinct feedback.
- **Placeholder audio.** The first playable can use placeholder sounds for manoeuvres and Orb collection. The final sound choices are open.

### Look

The drill looks like flight through space rather than a diagram, following the concept references in `Art/DodgePractice/reference`: a side salvo, a volley from ahead and a last-call near miss. Every effect serves the reading of a threat, and nothing in the scenery may pass for one.

> **Note:** [Dart positioning thrusters](dart-positioning-thrusters-spec.md) replaces the thruster gas puffed out at each move's start (Moves, below): the Dart's three positioning thrusters fire as its drawn motion asks, a burst as a move starts and a softer one the other way as it stops.

> **Note:** [Dodge Practice polish](dodge-practice-polish-spec.md) replaces the bolts' and the lasers' look (Threats), the shield ring (Hit) and the rocks' look (Flight), and adds to the hit, the last call, the flight, the star, the grade and the display: a moon, a hover, wingtip trails, a view widening with the pace, streak milestones and the session's best streak.

> **Note:** [Dodge Practice home range](dodge-practice-range-spec.md) drops the golden lasers after a last-call dodge (Last call): the dodged threat's lasers go out as it passes.

> **Note:** [Dodge Practice home range](dodge-practice-range-spec.md) changes how an Orb is caught (Moves and Pickup): a Dart still on the Orb's line catches it, so a roll catches one from the side and a lift or a lower one from below; only a move off its line lets it pass.

- **Threats.** A bolt is plasma: a white-hot core, a fiery tail behind it, and a light that glints on the hull as it passes. A bar is the same plasma, one tall capsule standing across the middle column. An incoming Orb carries a golden light.
- **Moves.** Each move puffs thruster gas out on the side the Dart moves away from, and the engine surges through it. The Dart leans into each move: its nose pitches up into a lift and down into a lower, and it turns slightly toward a roll's slide. On the way back it passes neutral by a little and settles, and a cut return eases out under the next move. The camera's view widens a touch with each move, and more with a last-call dodge, keeping its heading and horizon. The lean, the overshoot and the widening are drawn only: what the rules decide stays where the moves take the Dart.
- **Hit.** The drill stops dead for an instant (hit-stop, about 70 ms), as the slow motion does on the drill's own clock, so every rule holds. A shield ring flashes round the Dart, its hull flashes white, sparks fly off along the bolt's way, the Dart is knocked back along the bolt's way and wobbles back into place, the camera shakes briefly, and the screen's edges flash red.
- **Last call.** A last-call dodge is the drill's highlight. The whole drill slows for a moment and eases back to full speed, the dodged threat's lasers burn gold and fade, golden motes burst out of the near miss as the Orb leaves the Dart, and a low whoosh replaces the dodge sound. The slow motion slows the drill's own clock, so every rule holds as it is; it only stretches the moment in real time.
- **Flight.** Space dust streams past and rocks tumble by in a band below the Dart, clear of the lanes. A bright star stands above the lanes. A large planet, one of the game's own world looks (Aureole), fills the top-right corner, running a little past the frame's top and right edges, lit from its upper left as on the battlefield. It may lie under the pause button, which stays on top of it. The star has a lens flare of its own, without ghosts, which would cross the middle of the view. Only the star flares, so no bright bolt casts a ghost that could pass for a threat. The star also lights the Dart's leading edges as a warm rim.
- **Speed you can feel.** The world flies past as fast as the drill's pace: the dust and the rocks speed up with the speed new threats are launched at, and the dust thickens and its streaks lengthen with them. After a hit the world eases back down to base speed over about a second rather than stopping short. The world's speed runs on the drill's own clock, so the slow motion and the pause menu hold it too. A second layer of dust, nearer, larger and faster, passes close round the view, and the distant layer shifts very slightly against each move, so the Dart is seen to move against something distant. The backdrop, the planet and the star are that one layer and shift together, so nothing distant slides against anything else.
- **Rocks round the frame.** Besides the small rocks below, a few large dark rocks sweep past round the frame's edges and above the lanes, for scale and speed. They never cross a lane's line or a key hint, carry no red, orange or gold, and give off no light, so none can be taken for a threat or an Orb.
- **Grade.** The practice adds a deeper vignette over the game's post-processing to draw the eye to the Dart.
- Effects, scenery and slow motion are tunable in the Editor with the rest of the scene's look.

### Runs, difficulty and tuning

- The first playable is entered through its own Unity scene. Every entry begins a fresh run with the Dart centered, zero Orbs, zero streak, base threat speed, and the starting launch gap. Ending a run clears its incoming objects and reward animations. Dodge XP, levels and challenge progress carry across runs in the current play session and reset when the game closes or Editor Play Mode ends.
- As the streak rises, newly spawned threats start at higher speeds and the gaps between launches shorten. Each threat keeps the speed it was given at spawn. Set a maximum speed and a minimum gap. Several objects can be in flight, with at most one requiring a response at any given time. Give the player time to recognize its cue and complete a timely manoeuvre, even at the speed cap. After a successful response there must be time to return to neutral and start the next required move. A pickup also has to be reachable from the previous successful response.
- Make the pulse travel, duration and return, the press buffer, how far into a move counts as reaching its spot, cue lead time, the last call's length at base speed, starting and capped pace, streak ramp, salvo, bar and pickup chances, XP awards, the XP each level takes, and challenge target tunable in the Editor. Tune the starting values by playing the drill. Every difficulty setting offered by the drill must preserve a reachable safe dodge and a reachable Orb timing window.

### Pause menu

- Escape or the shared pause button opens the pause menu with **Resume**, **Settings**, **Quit to Menu**, and **Quit to Desktop**. Dodge Practice omits Restart. A hit resets the streak and the pace for new spawns during the current run. To begin a fresh run, leave practice and enter it again.
- Pause freezes manoeuvres, threats, spawn timing, and Orb animations. Directional input is reserved for menu navigation while paused. Resume continues from the same moment in the run. Use the shared Settings and keyboard navigation. Quit to Menu asks nothing, since leaving whenever they like is what a player practising wants: it ends the run at once and opens the main menu, and the session keeps what the run earned. Quit to Desktop follows the shared exit behavior and its confirmation.
  - Note: changed later. Quit to Menu still asks nothing, but the Dart is seen flying away before the main menu opens. With the [base of operations](base-of-operations-spec.md) it is called Back to Base and leads to the base.

### Shared parts and their users

- **Pause menu.** `Pause` owns `PauseMenu`, its UXML and USS, and the `IPausableRun` contract. The mission's `GameController` and `SandboxRun` are the current users. Their builders use `SquadraSceneBuilder.BuildPause`, and the Mission and Sandbox scenes reference the shared document and component. Sandbox's panel also imports the pause stylesheet for toolbar clearance. Each run declares whether it offers Restart. The shared menu uses that availability for the visible controls, navigation, and activation. Mission and Sandbox continue to offer Restart. Dodge Practice uses the same document and pause flow with the four actions above.
- **Dart movement.** Dodge Practice owns its camera, manoeuvres, timing, and session progression. A placeholder Dart can be supplied within the practice scene. This drill uses direct arcade manoeuvres for its close-up movement. The flight rules and future battlefield dodge presentation are covered separately. [Dart flight](dart-flight-spec.md)

### Order of work

1. Let a run declare whether it offers Restart through the shared pause menu. Verify the Mission and Sandbox menus still offer the same actions before adding the drill.
2. Establish the drill's rules and their Edit Mode tests for pulses, spots and coverage, threat outcomes, timing, and the difficulty ramp.
3. Play the four manoeuvres and last-call timing in the standalone scene with a placeholder Dart. Tune the camera, silhouettes, and starting pace before relying on model details.
4. Add incoming Orbs, session progression, the challenge display, and Orb feedback, with tests for both ways of earning an Orb. Wire the shared pause menu into the scene. Play through the pace ramp, a hit, pause and resume, and re-entry. Document how to open the drill in `README.md` when implemented.
5. Pick a look from concept references, then give the drill its look: threats and their light, moves, hits and the last call, then the flight around the Dart. Check readability after each step.

## Testing Decisions

- **Edit Mode** in `DodgePractice/Tests`, through the public practice rules. Follow the match rule tests for timed outcomes. Verify both key sets, a quick tap, a sustained hold, release and re-press, and overlapping inputs: a press that cuts a return short, a waiting press that starts on time and is judged for the last call when its move starts, a later waiting press replacing an earlier one, and presses too early to wait being dropped. Check that the Dart returns to neutral on schedule and that changing the time-step size preserves outcomes.
- Cover safe dodges before, within, and after the last call. Check both edges, which moves dodge a bolt, a bar and a salvo from every lane and that every other input, or none, is a hit, which gaps each lane's salvos can leave, and a qualifying press followed by a hit. Confirm a regular safe dodge adds one to the streak and a last-call dodge adds two and grants one Orb in the same outcome. Confirm exactly one outcome per threat and exactly one bonus per Orb.
- Check that catching a pickup grants the same XP and challenge credit as a last-call dodge, missing it leaves progression unchanged, and both outcomes preserve the streak. Verify XP thresholds, hit recovery, and a fresh session. Leave and re-enter practice after earning Orbs and raising the streak. Check that the run begins with zero Orbs, zero streak, base speed, and the starting launch gap each time.
- Resolve a hit with a faster threat still in flight. Check that it continues at the same speed, can still be dodged for an Orb, and leaves enough time to respond to the next threat, which spawns at base speed.
- Exercise all four lanes, bolts, bars and salvos from the easiest pace to the cap, including repeat lanes, direction changes, and pickups after the latest valid dodge. Check that the available response time covers cue, movement, and return and that the caps hold through long streaks. Check that the help hides from its streak and comes back after a hit.
- **Play** `DodgePractice/Scenes/DodgePractice.unity` with the placeholder. Check that each threat's lasers appear with it, mark every line its shots take, and stay readable during manoeuvres. Check that sounds come from the threat's side and that a dodged shot's sound sweeps across. Check warning readability, the lasers' flare through the last call, the hints and their hiding from streak 20, the controls at the start and after a hit, that dodged shots pass clear of the Dart and fly on off screen, pickup recognition, and outcome feedback at both extremes of the pace range. Try the drill in a wide Game view and a narrower one. Have a first-time player describe what earned an Orb and what caused a hit without coaching.
- Try all four manoeuvres. Check that a sound plays once as each pulse begins, that holding a key produces no extra sound, that a press during a move too early to wait plays only the soft tick, and that a press just before the Dart is back halfway starts its move as soon as it can.
- Earn an Orb each way. Check that the sound plays once when the Orb is earned, the Orb flies from the Dart to the counter, and the displayed count goes up by one on arrival. For a last-call dodge, check that the streak increases by two as soon as the Orb is earned. Leave practice mid-animation and return in the same session. Check that the run's Orb counter starts at zero while the Orb's XP and challenge credit are already recorded. Check that a safe dodge without an Orb, a hit, and a missed pickup each leave the Orb counter and feedback idle.
- Play the look: a last-call dodge, a hit and every move, and a move that cuts a return short. Check that the lean and the overshoot read as flying without hiding which spot the Dart is in, and that the hit-stop reads as an impact rather than a stutter. Check that the slow motion eases back without changing what follows, that the lasers, the bolts and the key hints stay readable over the planet, the rocks and the dust, and that nothing in the scenery or the star's flare can be taken for a threat. Check that the dust and rocks speed up with the streak, ease down after a hit, and hold still under the pause menu, that the near dust and the large rocks never cross a lane's line or a hint, and that the backdrop's shift reads as depth, not as the camera turning.
- Open pause in Dodge Practice with a manoeuvre, a threat, or an Orb animation in progress. Check that the four actions are visible and reachable by keyboard, input stays in the menu, the effects and the passing rocks stand still, and resume continues from the frozen state. Exercise Settings, Quit to Menu leaving at once, and the Quit to Desktop confirmation. In `Match/Scenes/Mission.unity` and `Sandbox/Scenes/Sandbox.unity`, check that Restart is still reachable and restarts the run after confirmation.

## Out of Scope

- Combined horizontal and vertical manoeuvres, threats from above or behind, and the turrets, ships and structures that will fire them. Revisit these after testing whether the four lanes read clearly from the chase camera.
- Final Dart modelling, thruster and nozzle design, realistic flight, and final sounds for the hit and the near miss.
- Other practice techniques, the single-player hub, and progression saved across launches. [Single-player hub and saved campaign progress](backlog.md)
- Applying Dodge levels in Node RTS combat. The current count-based battle removes Darts in pairs. When individual shots can resolve against individual Darts, the intended upgrade gives every Dart belonging to the trained player a small, capped chance to evade a shot. The chance curve and the combat rules belong with per-Dart battles. [Dart progression and per-Dart battles](backlog.md)

## Assumptions to Validate

- A fixed chase camera can keep a close-up Dart and all four lanes readable while the wings roll edge-on, with the targeting lasers as the cue for threats from the sides and below.
- A tap and automatic return give enough control for casual play. Players read a bolt's several ways out and a salvo's single gap from the lasers in time to choose a move.
- The lasers' flare reads as a timing window over a range of speeds. Players can earn steady progress through safe dodges and noticeably faster progress through well-timed dodges.
- Faster travel and shorter gaps can keep the drill engaging through the first pace cap while preserving time to read each cue.
