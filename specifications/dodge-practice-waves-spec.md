# Squadra Dodge Practice waves, crossfire and sound

## Problem Statement

After the [polish](dodge-practice-polish-spec.md), Dodge Practice looks good but still plays flat. The pace only ramps with the streak, and from a streak of about 20 every launch comes at the cap and the shortest gap, one after another, with no rhythm of tension and relief. Every launch is one threat, so there is never anything new to read once the four lanes are learned. A few things still look rough in play: the hit's shield bubble covers a third of the screen, the wingtip trails run down to the bottom of the screen like wires, the dust is hard to see, and a bar from ahead stacks its three lasers into one bright pillar over the Dart. The drill is also nearly silent: no engine, one sound per event, and music that ignores the run.

## Solution

From Dodge level 5 the pace comes in waves: a calm stretch, then a rush of threats as close together as the rules allow, called out as it starts and rewarded when it is cleared, with the world speeding up into a warp look while it lasts. From a streak of 10, a calm launch can send a crossfire: two threats along two lanes at once, which one move escapes. The shield, the trails, the dust and the bar's lasers are toned to read cleanly. Hits, last calls, milestones and rushes get layered sounds, and the music opens up and quickens a little as the streak grows and through a rush.

## User Stories

1. As a player, I want the drill to alternate calmer stretches with rushes, so that a run has a rhythm of tension and relief instead of one flat pace.
2. As a player, I want a rush announced before it starts and rewarded when I clear it, so that it feels like a challenge I won.
3. As a player, I want the world to rush past faster during a rush, so that I feel the speed.
4. As a player, I want new patterns once I know the basics, such as two threats at once that one move escapes, so that the drill keeps asking me to read something new.
5. As a player, I want the hit's shield, the trails, the dust and the bars' lasers to look clean, so that nothing rough distracts me.
6. As a player, I want to hear each hit, last call and milestone with weight, and music that builds as I do well, so that the drill feels alive.
7. As a new player, I want the drill to stay steady until I know the basics, so that rushes don't overwhelm me while I learn the lanes.
8. As the author, I want the waves, the crossfire and every new sound tunable, so that I can balance them by playing.

## Implementation Decisions

### Waves

- **From level 5.** Rushes start once the player reaches Dodge level 5, as they are hard on a new player. Below it the pace is steady at the streak's gap, as before. Reaching level 5 partway through a run starts a calm stretch at the next launch, so the first rush is announced as any other.
- **Calm and rush.** A run alternates a calm stretch of 6 launches and a rush of 5. In a calm stretch the time planned between launches is the streak's gap plus 0.3 s. In a rush it is the streak's gap less 0.8 s, never below the shortest gap, and threats are launched 1 Dart length per second faster than the streak's pace, never above the cap. A rush sends threats only, no Orbs. 0 launches in a rush turns the waves off: a steady pace at the streak's gap, as before.
- **Fair as ever.** The rule that every launch leaves time to read its cue, dodge it and return to the middle before the next asks for a response holds through a rush, so at the cap a rush can only be as close as the rules already allow; there the calm stretches are what change.
- **A hit ends a rush.** A hit ends a rush at once and starts a fresh calm stretch, as it resets the pace today.
- **Announced.** When the calm stretch's last launch goes out, the next launches are a rush: the display calls out "Rush" in cool blue under the top of the screen, where the milestones are called out, with a rising sound.
- **Cleared.** A rush is cleared when its last threat reaches the Dart and none of its threats hit it. Clearing earns 50 dodge experience, reported with that threat's outcome, and is called out as "Rush cleared" with a bright chord. A milestone or a new best reached by the same outcome takes the callout; the experience shows in the outcome's text either way.
- **Warp look.** While a rush is on, the world flies past faster with the pace, the near dust thickens into long streaks round the frame's edges and the view widens a little more, and a cool, slightly darker edge closes in. All of it eases in as the rush starts and out after its last threat has passed. Nothing of it is red, orange or gold, and it never crosses the lanes or the hints.

### Crossfire

- From a streak of 10, a launch in a calm stretch sends a crossfire a quarter of the time: two threats along two different lanes, launched together at the same speed so they reach the Dart at the same moment, and always with at least one move that escapes both. A rush sends none, and a hit brings the streak, and with it the crossfire, back to the start.
- Each threat of a crossfire is its own outcome: dodging both adds two to the streak, or four in their last call with an Orb for each; a move that escapes only one takes a hit from the other.
- The rules guarantee the shared escape: a crossfire whose threats share a lane, include an Orb or have no move in common is refused.
- While the help shows, the hints beside both lanes show only the keys that escape both threats.
- A crossfire counts as one launch of its stretch.
- Note: [Dodge Practice home range and training drones](dodge-practice-range-spec.md) sends every launch from a training drone, so a crossfire needs two of them.

### Looks

- **Shield.** The hit's shield bubble shrinks to about two thirds of its size, so it hugs the Dart instead of filling the screen; its cells, flare and ripple stay.
- Note: the shield was redone later and no longer shows whole, only where it is struck; [the visual catalog](../docs/visual-catalog.md#dodge-practice) describes it (Hit).
- **Wingtip trails.** Trails are shorter, taper to nothing at their old end and show only while the Dart moves, so they never run down to the edge of the screen.
  - Note: removed later. The Dart leaves no trails.
- **Dust.** The far specks are a little larger and brighter, and the near dust round the frame's edges a little thicker, so the speed reads at any pace.
- **Bars from ahead.** A bar's laser is one beam through its middle instead of three stacked ones, so from the chase camera its last call is one slim line, not a pillar.

### Sound

- **No engine hum.** An engine hum that rose with the pace was tried and dropped in play: the author disliked its sound. The music's pace carries the speed instead.
- **Layered events.** A hit layers its explosion with a shield impact and a low thump. A last-call dodge layers its whoosh with a bright shimmer. A milestone or a new best layers its chime with a short rising run of notes. A rush starts with a rising sweep and ends cleared with a bright chord.
  - Note: changed later. A hit is heard as the shield alone, a quick ricochet over the shield's hum, without the explosion and the thump; [the README](../README.md#dodge-practice) describes it.
- **New sounds** are synthesized in the editor from recipes, as the battlefield's are, the shield impact from the shared force-field recordings, into `DodgePractice/Sounds`. The scene builder renders any that are missing and wires them into the drill's sounds; a menu item renders them again.
- **Music that builds.** The music is a little muffled at the start of a run and opens up as the streak grows, fully open from a streak of 20 and through every rush; a hit muffles it for a moment. It also quickens a little: 4% faster at a streak of 20 and 4% more through a rush, gliding there over about two seconds and back down after a hit. Leaving practice, or any other scene's music, plays it open and at its own pace as before.
- Levels follow the Sound Effects and Music settings as they are now.

### Tuning

The waves and the crossfire join the tuning asset under a Waves header: launches in a calm stretch and in a rush, the calm stretch's extra gap, the rush's cut to the gap and its speed-up, the rush's experience, the level that brings rushes, and the crossfire's chance and starting streak; each joins the tuning's range checks. The looks are tuned on the scene, like the rest of the look, and the rush's look as a post-processing profile of its own, weighed in by the scene's grade. The layers, the music's opening and its pace are tuned on the scene's `Sounds`. The builder adds what is missing and keeps the values tuned in the scene.

### Shared parts and their users

- **`MusicPlayer`** (Audio), used by the main menu, the mission scene, the mission editor and Dodge Practice. It gains ways to muffle the music and to change its pace, which only Dodge Practice uses. Choosing a playlist, which every scene does as it opens, plays the music open and at its own pace again, so no other scene inherits Dodge Practice's muffling or pace.
- **`SoundSynth` and the force-field recordings** (Audio), used by the battlefield's sound recipes. Dodge Practice's recipes use them as they are, without changing them, and write only into `DodgePractice/Sounds`.
- **`SquadraSoundBuilder`** (Audio), the battlefield's sound builder. Its steps for reading a source recording, writing a sound only when it changed and setting a sound's import settings open to the other editor builders, so Dodge Practice's sound builder reuses them instead of copying them; what it renders, and its menu item, stay as they are.
- **`IDodgeLaunches`**, Dodge Practice's own: its two implementations, the drill's random launches and the tests' scripted launches, both move to volleys.

### Order of work

1. The rules: volleys and the crossfire, the waves, the rush's clearing, the tuning and its checks, with their Edit Mode tests.
2. The looks: shield, trails, dust and the bars' lasers. Play to check them.
3. The rush on screen: callouts, warp look, hints for a crossfire.
4. The sounds: recipes, the layers, the music's opening and pace, the builder's wiring.
5. `README.md`, the visual catalog and its pictures.

## Testing Decisions

- **Edit Mode** in `DodgePractice/Tests`, through the public rules, following the existing pace and outcome tests:
  - Waves: no rush below the level that brings them, and a calm stretch first when it is reached partway through a run; the calm and rush gaps and speeds, never below the shortest gap or above the cap; no Orbs in a rush from the drill's launches; a hit ending a rush and restarting the calm stretch; 0 rush launches giving the steady pace; the spacing guarantee over a long run with waves on.
  - Clearing: reported once, on the rush's last threat, with its experience; not when any of its threats hit, nor when a hit cut it short.
  - Crossfire: refused without a common escape, on one lane or with an Orb; both threats crossing at the same moment; one press dodging both, in their last call for two Orbs; a move escaping only one taking a hit; the drill's launches sending none below the starting streak or in a rush, and every one they send escapable.
  - The new tuning values join the range checks, and one large time step still gives the outcomes of many small ones.
- **Play** `DodgePractice/Scenes/DodgePractice.unity`: a run through several waves, a rush cleared and one broken by a hit, crossfires with and without the hints, the warp look coming and going, a hit from each lane with the smaller shield, the trails through each move, a bar from ahead in its last call, and the pause menu holding everything. Listen to the layered events and the music opening up and quickening with the streak and through a rush, and muffling on a hit.

## Out of Scope

- Ending a run, such as by shield charges: the drill stays endless.
  - Note: added later. Hits take the shield's energy and the run ends when it is gone; [the README](../README.md#dodge-practice) describes it.
- A score: the streak stays the measure of a run.
- Music written for the drill, in layers that come in with the streak: the music opens up instead, which works with any track. [Sound review and engine sounds](backlog.md)
- Patterns beyond the crossfire, such as feints or threats that change lanes.

## Assumptions to Validate

- A calm stretch of 6 and a rush of 5 give a good rhythm at every pace, and the calm stretches at the cap do not feel slow.
- A crossfire reads at a glance from a streak of 10, and the hints for both lanes make the shared escape clear.
- The warp look reads as speed and never hides a threat.
- The music's quickening reads as building, and its slight rise in pitch never sounds off.
- Level 5 is late enough for a new player to know the lanes before the first rush.
- The music's muffling at the start of a run reads as building up, not as a fault.
