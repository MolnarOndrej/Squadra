# Squadra Dodge Practice sectors, jumps and distant battles

## Problem Statement

After the [waves](dodge-practice-waves-spec.md), Dodge Practice plays with a rhythm, but its world never changes. The same ringed planet, moon and nebula stand round the Dart at Dodge level 1 and at level 20, so getting better is only a number on the card. Space is empty of anyone else: the shots come from nowhere, and nothing tells the player what the drill trains them for. Reaching a new level passes with no moment of its own, and a hit is over as soon as its burst fades, leaving nothing on the Dart.

## Solution

Each Dodge level is a sector of its own, with its own planet, moon, nebula and planet light, named as the player reaches it. A level-up jumps the Dart there: the level and the sector's name are called out with a jump sound, space streams past in a veil of blue streaks and the warp look, and the new sector opens round the Dart, the drill going on throughout. Far off, beyond the rocks, the war comes nearer with every level: patrols of Darts from level 2, skirmishes with the enemy from level 4, growing up to level 8. A hit leaves the Dart venting vapor and sparks from the struck side for a moment.

## User Stories

1. As a player, I want the world round the Dart to change as I level up, so that getting better takes me somewhere.
2. As a player, I want each level-up to be a moment, called out with the sector I reach, so that I notice and enjoy it.
3. As a player, I want to see the fighting I am training for far off, growing as I get better, so that the drill feels part of the war.
4. As a player, I want a hit to leave its mark on the Dart for a moment, so that it feels like damage, not only a reset.
5. As a player, I want none of this to hide a threat, a lane or a hint, so that the drill stays fair.
6. As the author, I want the sectors, the jump, the distant battles and the vent tunable on the scene, so that I can balance them by playing.

## Implementation Decisions

### Sectors

- Eight sectors, in order: **Aureole Reach**, **Pelagos Drift**, **Vesper Haze**, **Rime Expanse**, **Virelia Verge**, **Sahra Wastes**, **Thalassa Gate** and **Halite Deep**. Level 1 is the first, each level the next, and level 9 starts over from the first.
- A sector shows one of the game's own world looks as its planet, in the top-right corner, and one of its moon looks, low on the left: Aureole and Lune, Pelagos and Floe, Vesper and Cirque, Rime and Mare, Virelia and Floe, Sahra and Mare, Thalassa and Lune, Halite and Cirque.
- It colors the space backdrop's nebula with three colors and the void between them, kept dark and clear of red, orange and gold, the threats' and the Orbs' colors.
- Its planet lights the Dart's shaded side: the scene's fill light takes the sector's color, warm in Sahra Wastes, cool in Pelagos Drift, green in Virelia Verge, and so on.
- A run starts in the sector of the player's level.

### The jump

- When an outcome raises the Dodge level, the display calls out "Level N · sector name" in white where the milestones are called out, taking the callout from a milestone, a new best or a cleared rush reached by the same outcome. A jump sound plays: rising air, a deep boom and a bright chord.
- Over two seconds, the warp look of a rush comes in and out, and a veil of blue streaks radiating from the point ahead streams past behind the lanes, opening over a quarter of a second and closing over the next. The star's glint dims while the veil is up.
- Halfway through, behind the veil, the new sector replaces the old: planet, moon and nebula at once, the planet's light easing into its new color as the veil opens. The distant battles of the old sector are cleared.
- The drill goes on through the jump: threats still come, and the lanes, the threats and the hints are drawn over the veil.

### Distant battles

- **None at level 1**, a quiet training ground.
- **Patrols from level 2:** a V of Darts, small and white-blue, crosses the sky now and then, about 5 a minute at level 2 and 10 from level 8; from level 4 some are the enemy's, violet.
- **Skirmishes from level 4:** a flight of Darts and one of the enemy pass each other, trading tracer fire in their colors; most cost a ship, lost in a brief white flash with a spray of debris. About 4 a minute at level 4, 16 from level 8.
- They keep to the upper corners of the view, either side of the lane from ahead and above the side lanes, clear of the card and the pause button, far beyond the rocks. They are small and cool, so none of it can pass for a threat or an Orb, never crosses a lane or a hint, runs on the drill's time and stands still under the pause menu.

### Hit vent

- After a hit, the Dart vents pale blue-white vapor and a few sparks from the side the shot struck, just above the hull, streaming back past the camera at the world's pace. It thins out over about 1.4 seconds and stands still under the pause menu.

### Tuning

The sectors, the jump's length and the veil's distance and size are tuned on the scene's `Dodge Sectors`; the battles' levels, rates, places, sizes, colors and tracers on its `Dodge Skirmish`; the vent on its `Dodge Effects`, where it starts on the `Stage`; the jump's sound on its `Sounds`. The veil's streaks are tuned on its material, `Veil.mat`. The builder adds what is missing, fills the list of sectors only when it is empty, and keeps the values tuned in the scene.

### Shared parts and their users

- **The world looks** (Visuals): the planet and moon materials the battlefield and the Sandbox draw. The sectors show them as they are, without changing them.
- **`Backdrop`** (Visuals), the space backdrop every scene draws. Each sector shows its own copy of the backdrop's material through the backdrop's existing way of choosing one; the shared material and the other scenes are left alone.
- **`MusicPlayer`** (Audio): the change to it, the music's pace, belongs to the [waves](dodge-practice-waves-spec.md).

### Order of work

1. The sectors and the jump: the list, the veil, the swap, the level callout and the jump sound.
2. The distant battles.
3. The hit vent.
4. `README.md`, the visual catalog and its pictures.

## Testing Decisions

- **Edit Mode:** no rule changes. The Dodge level these follow is already reported and tested by the rules (`DodgeProgress`).
- **Play** `DodgePractice/Scenes/DodgePractice.unity`, raising the level partway through runs: every sector, the jump at each level-up with threats in flight, the level callout over a milestone, the distant battles at levels 1, 2, 4 and 8, hits from each lane for the vent, and the pause menu holding the jump, the battles and the vent.

## Out of Scope

- Hazards or threats of a sector's own: a sector changes the look only.
- Distant battles that take part in the drill: they never shoot at the Dart.
- Saving the progress, and with it the sector, when the game closes. [Saved practice progress](backlog.md)

## Assumptions to Validate

- A level-up every 100 to a few hundred experience comes often enough for the sectors to feel like a journey, and not so often that the jumps distract.
- The veil and the warp read as a jump and never hide a threat.
- The distant battles read as fighting at a glance and never draw the eye from a lane.
- Eight sectors are enough before the cycle repeats.
