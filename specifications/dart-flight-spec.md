# Squadra Dart flight

## Problem Statement

Darts move like small aircraft, not like machines in space. A Dart keeps its plume burning while it cruises at a steady speed, although nothing slows it down. It brakes with two small retro jets beside the nose, which could never stop it as fast as its main engine sped it up. It rolls into turns, although there is no air to lean on. Holding still, its engine pulses for no reason. The author wants Squadra to follow physics principles without the player ever doing the physics: what moves a Dart should be believable, while the game stays fun.

The author also plans Darts that turn, dodge and fight on the battlefield, trained up close in mini-games and improved through upgrades (see Dart progression in `backlog.md`). That needs a way of moving that works in space and reads both close up and from above.

## Solution

Every change in a Dart's motion has a visible cause, and nothing pushes a Dart that doesn't need pushing:

- **The main engine** does the big changes: it burns to set off and burns to stop. To stop, the Dart flips tail-first, so the same engine brakes it. Between burns it is dark, with only the heat of the last burn fading in the nozzle.
- **RCS thrusters** at the nose and the tail do the small changes, each with a short puff: turning, the flips, sliding sideways (a sidestep, which is also a dodge), short hops, the last small stop before arriving, and the odd correction while parked in orbit.
- **No banking:** a Dart turns flat. Nothing in space gives it a reason to roll.
- **It always arrives nose-first:** a trip is planned backwards from the arrival, so the Dart has flipped back, guns forward and nearly still, before it reaches its place.

What causes each motion is accurate; how much is tuned for play. Burns are hard and short, a flip takes about a second, and RCS puffs on the battlefield are drawn larger than their true size so they show. All of it is visual: the match's rules, travel times, battles and counts don't change. The same rule moves the Dart close up (the Showcase, later training mini-games) and on the battlefield, which matter equally.

The Dart gets a fresh design around these thrusters, specified on its own after this one (see Order of work): it has RCS clusters at the nose and the tail and no retro jets.

> **Note:** [Dart positioning thrusters](dart-positioning-thrusters-spec.md) sets the fresh design aside: design A carries on, with three positioning thrusters for lifting, lowering and rolling, and this specification's RCS clusters are to be fitted to it. This also applies to step 3 of the Order of work and to the fresh design under Out of Scope.

## User Stories

1. As a player, I want a launching Dart to burn its main engine hard and then coast with its engine dark, so that its flight looks like a spacecraft's.
2. As a player, I want an arriving Dart to flip tail-first and brake on its main engine, so that stopping has a believable cause and a moment of drama.
3. As a player, I want every Dart to arrive nose-first, nearly still, with its guns forward, so that a fleet never arrives at a battle tail-first.
4. As a player, I want a short trip to use a shorter sequence that still looks right, so that nearby moves never look rushed or broken.
5. As a player, I want to see RCS puffs at the nose and the tail whenever a Dart turns, flips, slides sideways, hops forward or settles, so that every small movement has a cause I can see.
6. As a player, I want a Dart to turn without rolling, so that its motion follows physics.
7. As a player, I want Darts in a battle to sidestep while keeping their guns on the enemy, so that fighting looks like space combat and later dodging has a look to build on.
8. As a player, I want parked Darts to drift along their orbit with their engines dark and an occasional correcting puff, so that a parked fleet looks alive without wasting thrust.
9. As a player, I want travelling Darts to keep their trail dots while their engines are dark, so that I can still read where a fleet is going.
10. As a player, I want the RCS puffs to show at the battlefield's size, so that small movements read from above, not only up close.
11. As a player, I want flight to change nothing in a match's timing or results, so that the game plays as before.
12. As the author, I want to play the whole sequence in the Showcase's flight mode and fire each kind of thruster from its panel, so that I can judge the flight close up.
13. As the author, I want burn strength, flip and turn speed, coasting share, heat fade and puff size to be settings of the Dart look, so that I can tune the feel without code.
14. As the author, I want the RCS clusters as separate parts on mount points, so that an upgrade can later fit stronger thrusters.

## Implementation Decisions

### Physics principles

- **Accurate:** a change of speed or heading needs thrust in the opposite direction, from a nozzle that is on the model and fires visibly. Speed holds without thrust. A Dart turning or flipping fires one puff to start the turn and one to stop it. No roll.
- **Tuned for play:** accelerations and turn rates are far higher than a real craft's, so a manoeuvre takes a second or two. No fuel, collisions or overshoot. Gravity only holds a parked Dart in its world's orbit; trips ignore it and run in straight lines. Orders act at once. Puffs on the battlefield are larger than their true size. Sound is unchanged.
- **Purely visual:** flight is presentation. It fits inside what the match already decides: where and when a fleet leaves and arrives, where Darts stand in orbits and battle fronts. Nothing in the match simulation, its tests or its contracts changes.

### The trip

- A trip runs from the Dart's place when its fleet launches to its place on arrival (in an orbit or a battle front), in exactly the travel time the match gives the fleet.
- **Still against its place:** a place in an orbit moves along it, so a trip starts with the Dart's motion in the orbit it leaves, and its settle ends moving with the place it arrives at, still against it.
- **The full sequence:** turn toward the target (RCS), burn, coast with the engine dark, flip tail-first (RCS), brake burn, flip back nose-first (RCS) while drifting slowly on, and settle (forward-firing RCS) to a stop at its place, nose toward the target.
- **Planned backwards from the arrival:** the flip back and the settle take a fixed time and distance, so they always end on the Dart's place. The brake burn ends just before them; the turn, the burns and the flip take their set times, and the coast takes the rest. The peak speed follows from the distance and time left. The Dart therefore always arrives nose-first, however long the trip.
- **Shorter sequences:** a trip too short to coast leaves the coast out (burn, flip, brake, flip back, settle). A trip too short to flip doesn't turn round at all: the Dart stays nose-first and moves on RCS alone, forward, sideways or both, started and stopped by the ports that push the way it needs (see Thrusters). The rule picks the sequence from the distance and the time, so a trip that can be flown within the Dart look's settings never needs an acceleration beyond them.
- **When a trip can't be flown in time:** arriving on time comes first, since the match counts the fleet as arrived at that moment. A Dart that starts and stops at rest needs at least four times the distance over the time squared of acceleration, so at a fixed fleet speed a shorter hop needs more, and no choice of phases avoids it. When even the shortest sequence would need more than the settings allow (a very short hop, a very high fleet speed in the Sandbox, or a retimed trip with too little time left), the sequence is squeezed into the time there is: its turns, flips, burns and settle get shorter and harder than the settings, and it still ends nose-first and nearly still at the Dart's place, on time.
- **Computed, not stepped:** the Dart's place, heading and speed are worked out from the time since the trip started, never added up frame by frame, so pausing, the game speed and the frame rate don't change a trip.
- **Retimed trips:** when a trip's time changes in flight (a fleet speed change in the Sandbox), the rest of the trip is planned again from where the Dart is, how fast it moves and which way it faces, so it doesn't jump.
- **Fleets:** each Dart in a fleet flips and burns a little earlier or later than the others, by an offset fixed per Dart, so a fleet doesn't move as one block. Every Dart still arrives on time.

### Thrusters and what they show

- **Main engine:** burning or off. It burns only in a trip's burns, while the Dart speeds up along its nose: setting off, and braking tail-first, which is the same thrust with the Dart facing the other way. Burning shows the plume, easing in and out. Off shows no plume; after a burn the nozzle's heat glow fades over a few seconds.
- **RCS:** four clusters, two at the nose and two at the tail, one on each side. Each has ports firing sideways (outward); the nose clusters also have ports firing forward and the tail clusters ports firing rearward, so RCS can push the Dart any way across the battlefield without turning it. Every cluster also has ports firing up and down, to turn and move the Dart out of the map's plane. They don't fire while orbits and trips lie in that plane: they are there so the Dart's design won't need to change for orbits along a world's equator (see Equatorial orbits in `backlog.md`). They fire as physics asks:
  - turning: a nose cluster pushes one way and the opposite tail cluster the other, once to start the turn and once to stop it;
  - sliding sideways: the nose and tail clusters on one side together;
  - hopping forward: the tail clusters' rearward ports to start, the nose clusters' forward ports to stop;
  - settling: the nose clusters' forward ports;
  - flips: as turning, harder.
- **A puff** is a short, bright jet from a port, sized to show the push: a quick flick for a correction, a firmer one for a flip or a dodge.

### Turning, dodging and holding

> **Note.** [Equatorial orbits](equatorial-orbits-spec.md) takes parked Darts out of the map's plane: they orbit along their world's equator, all in the direction the globe turns, with their hulls leaning halfway into that plane. Gravity still holds them there with their engines dark. This also settles the orbits left out under Out of Scope.

- A Dart turns flat, on RCS. Its heading and its puffs show the turn.
- A **sidestep** slides the Dart sideways while it keeps its heading, with puffs on the side it pushes off from. It is the Dart's dodge.
- A Dart at rest needs no thrust. A parked Dart needs none either: its world's gravity holds it in its orbit, as a real orbit is held, so its engine is off. Now and then a small puff corrects where the drawn orbit differs from a free one: lanes that turn at speeds of their own, one of them the other way round, and the radius's slight sway. An orbiting Dart faces along its orbit, turning with it, which needs no thrust once it turns.

### On the battlefield

Built with the battlefield model of [stage 3](dart-look-stage-3-battlefield-spec.md), which uses this flight in place of its banking and engine states:

- Travelling Darts follow their trips; departures and arrivals are the turns, burns and flips above.
- Orbiting Darts are held by their world's gravity, with their engines off and the odd correcting puff.
- In a battle front, Darts turn to face and follow the enemy on RCS and sidestep now and then, as the front's visual jostling. Survivors returning to orbit make a short trip.
- **The trail dots stay** for travelling Darts, since their engines are dark most of the way. Stage 3 planned to remove them; this replaces that.
- Puffs are drawn larger than their true size, by a setting of the Dart look, and through batches like every Dart effect, never one object per puff.

### The flight rules

Plain C# in `Visuals/Rules` (`Squadra.Visuals`), tested in `Visuals/Tests`, used close up and on the battlefield alike:

- **The trip plan:** from a trip's start and end places and headings, its time and the Dart look's flight settings, the sequence, which thrusters each of its phases uses (the main engine for the burns, RCS for everything else), and the Dart's place, heading and speed at any moment of it. It also plans the rest of a retimed trip from a Dart's current motion.
- **The thrust:** from which thrusters the moment's phase uses and its motion (acceleration along the nose and sideways, and how fast the turn speeds up or slows down), whether the main engine burns and which RCS ports fire, and how hard. The phase decides which thrusters fire and the motion only how hard, so an RCS hop never lights the main engine, however hard a squeezed one pushes. Motion outside a trip (sidesteps and turns in a battle front, corrections in orbit, the Showcase's RCS buttons) is RCS.
- They replace what `DartMotion` gives today: the engine state from speed and acceleration, and the bank from the turn rate.

### The Dart look

- **Mount points:** `Mount.RetroJet.L/R` are removed; `Mount.Rcs.Nose.L/R` and `Mount.Rcs.Tail.L/R` are added, one RCS cluster on each, so an upgrade can swap them. Each port is a named point with the direction it fires, as the muzzle points are. The engine's side puffs and the retro jets with their flames and puffs are removed.
- **Settings:** the burn's plume, the heat glow's fade, the puff's look and its size on the battlefield, and the flight settings the trip plan reads (burn strength, turn and flip speed, how much of a trip may be coasting, the flip back's and the settle's time and distance, the offsets within a fleet). The bank and its easing are removed.
- **Until the fresh design is built,** today's close-up model gets the RCS ports as points only, near the nose and the tail, so flight can be built and judged in the Showcase first. The retro jets come off the model.

### The Showcase

- **Engine:** two buttons, burning and off, in place of the four engine states.
- **RCS:** buttons that fire a turn left, a turn right, a sidestep left, a sidestep right, a hop forward and a settle, in place of the bank slider.
- **Flight mode:** the loop becomes a trip and back: from a hold it turns, burns, coasts, flips, brakes, flips back and settles, sidesteps each way, then makes the trip back, the same on every run. It stays on screen from the top preset at the model's closest view, as now. While it flies, the engine and RCS sections show what the motion gives and can't be pressed.

### Notes on landed specifications

Landed specifications aren't rewritten. This one adds a note to each part it replaces:

- [Stage 1](dart-look-stage-1-concept-spec.md) and [stage 2](dart-look-stage-2-close-up-model-spec.md): the retro jets, the four engine states and banking.
- [Stage 3](dart-look-stage-3-battlefield-spec.md): banking, engine states from motion, the retro jets and the removal of the trail dots.
- [Showcase](showcase-spec.md): the engine and bank controls, flight mode and the motion rule.

### Shared parts and their users

- **The motion rule** (`DartMotion` and `EngineState`, owned by `Visuals/Rules`): users `Showcase` and `ShowcaseFlight` (flight mode), `ShowcasePanel` and `Showcase.uxml` (the engine buttons), `DartCloseUp`, `DartLook` and `DartEngineLook` (a look per engine state), `IEngineControl`, `DartLookAsset` and `DartMotionTests`. Replaced by the flight rules; every user moves in the same step. Stage 3 is the next user.
- **The bank** (`IBankControl`, the Dart look's largest bank): users `Showcase`, `ShowcasePanel` (the bank slider, its element names in `Showcase.uxml`), `ShowcaseMarkers` and `DartCloseUp`. Removed with all of them.
- **The mount points** (`DartLook.MountNames`): users `DartCloseUp`, `ShowcaseMarkers` (its labels), `DartLookAsset` (which wires the look's parts by the names in the model) and `Art/Darts/build_dart.py`, which exports them. The names change in all of them and in the export together.
- **The Dart look asset and prefab** (`DartLook.asset`, `Dart.prefab`): serialized fields that are renamed keep their values through `[FormerlySerializedAs]`; `DartLookAsset` rewires what it builds. The values tuned in the asset survive.
- **The Showcase scene and its builder** (`SquadraShowcaseBuilder`): the flight loop's values are authored in the scene and must survive a rebuild, so the new loop's values go into the scene and the builder together.
- Not touched in this change: `FleetStyle`, `DartBatch`, `DotBatch`, the mission scene and the Sandbox. Stage 3 brings the battlefield along.

### Order of work

No behavior-preserving refactor comes first: every user of the engine states and the bank changes behavior.

1. The flight rules in `Visuals/Rules` with their tests, beside `DartMotion`, used by nothing yet.
2. The Dart look and the Showcase: the main engine burning or off with its heat glow, the RCS ports on today's model with their puffs, the retro jets and banking removed, the panel's engine and RCS sections, flight mode on the flight rules. Then remove what `DartMotion` and the bank leave behind. Update `README.md` (the Showcase and the Dart look) and `Art/Darts/README.md`.
3. The Dart's fresh design, in a specification of its own: a new concept with Codex around the RCS clusters, then the shape by `docs/concept-to-model.md`. It builds the RCS clusters on these mount points.
4. The battlefield, with stage 3, on the flight rules.

## Testing Decisions

- Edit Mode tests for the flight rules in `Visuals/Tests`, following `DartMotionTests`:
  - a full, a short and a very short trip each cover exactly the trip's distance in exactly its time and end nose-first and still against the Dart's place;
  - a trip from an orbit place to an orbit place starts and ends moving with those places, without a jump;
  - the sequence picked for each, and no acceleration beyond the settings for every trip that can be flown within them;
  - a trip that can't (a very short hop, a very high fleet speed, too little time left after a retime) is squeezed and still ends nose-first and nearly still at its place, exactly on time;
  - place, heading and speed have no jumps between phases;
  - sampling a trip in large steps or small ones gives the same place at the same moment;
  - a trip retimed partway continues from the Dart's motion without a jump and still arrives nose-first on time;
  - a fleet's per-Dart offsets are fixed per Dart and keep every arrival on time;
  - the thrust: the main engine burns in a trip's burns, tail-first braking included, and is off while coasting or still and throughout an RCS-only trip, squeezed or not; the right RCS ports fire for a turn either way, a sidestep either way, a hop forward and a settle;
  - invalid input (negative or non-finite times, distances or settings) is rejected, as `DartMotion` does today.
- The match's tests must pass unchanged. `TypeFileConventionTests` covers any new type.
- Played in `Showcase/Scenes/Showcase.unity`: flight mode from the top and three-quarter presets, at the closest view and the starting distance: each phase reads, the puffs come from the ports, the Dart arrives nose-first, and the heat glow fades after each burn. Each engine and RCS button. After the change, check the Showcase scene and the Dart prefab for missing scripts and lost serialized values.
- The battlefield is played with stage 3.

## Out of Scope

- Dodge chance, skills trained in mini-games, RCS upgrades and anything else that lets flight change a battle's result: Dart progression and Per-Dart battles in `backlog.md`.
- The Dart's fresh design and its model: its own specification, next.
- The battlefield model and drawing it: stage 3.
- Fuel, gravity beyond holding a parked Dart in its orbit, orbital paths between worlds, collisions.
- Orbits along a world's equator, out of the map's plane: Equatorial orbits in `backlog.md`.
- Thruster sounds: Sound review and engine sounds in `backlog.md`.
- Any change to the match's rules, travel times or battles.

## Assumptions to Validate

- That fleets coasting with dark engines still read on the battlefield, with their trail dots.
- That flips of about a second and hard, short burns look right at today's fleet speeds and trip lengths, and how often trips need the shorter sequences or get squeezed. At the default fleet speed, mission-01's routes take about 4.3 and 8 seconds, so the flips alone take up much of a trip.
- That RCS puffs read at 16 to 24 pixels when drawn larger, without turning large fleets into noise, at a practical cost with hundreds of Darts.
- That a Dart leaving its orbit can start its trip from its orbital motion without a visible jump.
- That the settle hands a Dart over to its orbit or battle front without a jump.
- That turns read from above without banking, from the heading and the puffs.
