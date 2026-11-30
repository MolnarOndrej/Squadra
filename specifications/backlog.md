# Squadra backlog

Features agreed as worth doing but not yet specified. Each entry says what it is and why it came up. When one is picked up, give it its own specification in this folder and remove it here.

## Off-screen warnings

Show the player what happens on worlds outside the visible view: for example arrows at the screen edge pointing to an attack on one of their worlds, or a minimap.

Why: camera zoom and panning mean a mission no longer opens on the whole map, so an attack on a world the player cannot see is easy to miss. It was left out of the camera zoom specification to keep that change small; whether it is needed, and which form fits, is to be checked by playing with the zoomable camera.

## Camera settings

Add a camera section to the shared Settings (main menu and pause menu), saved with the other preferences:

- **Movement sensitivity:** how fast the view pans with the keys, edge scrolling and the middle-button drag.
- **Screen shake:** Off, Standard or Immersive.

Why: players differ in how fast they want the view to move, and some find screen shake uncomfortable while others want more of it. It was left out of the camera zoom specification because it adds saved settings and Settings controls; the zoom specification's Inspector values become the standard setting. Screen shake already exists, so its option does not have to wait for zoom.

Open questions for its specification: whether Immersive is stronger than today's shake, whether sensitivity also changes zoom speed, and whether Off also turns off other impact effects or only the shake.

## Sandbox panel keyboard navigation

Make the Sandbox panel work from the keyboard as well as with the mouse:

- Up and Down change a focused number field, such as Stationed Darts, as they do nowhere today.
- An open dropdown list starts its Up and Down moves from the selected value, not from the top of the list.
- Tab and Shift+Tab work while a dropdown list is open.
- Up and Down reach the Tuning section, as Tab and Shift+Tab already do.

Why: found while reviewing camera zoom (pull request 57). None of it comes from that change, which only keeps the arrow keys for the camera while nothing on the panel has the keyboard. It has a low priority, since the panel is meant mostly for the mouse.
