# Squadra direct fleet travel

## Problem Statement

World names and idle lanes fill the battlefield even when the player is watching a battle or has no fleet selected. A fleet can fly only along a connection the author drew, so every mission and Sandbox setup needs a list of permitted connections.

## Solution

Fleets fly directly between any two distinct worlds. Distance and fleet speed determine travel time. The only line between worlds is the order preview, visible while the player points from a selected source to a valid destination. Moving Darts show the flight after launch. Remove world names and connection authoring.

## User Stories

1. As a player, I want to send Darts directly to any other world from an eligible source, so I can choose a destination by looking at the battlefield.
2. As a player, I want to see one line to the destination I am pointing at before I send a fleet, so I can confirm the order.
3. As a player, I want to read the battlefield through world appearance, ownership, Dart counts and movement, so I can follow the fight with less clutter.
4. As a mission author, I want to place worlds and set their starting state without drawing connections, so I can build a playable map by placing its worlds.
5. As a Sandbox author, I want to configure a preview and fleets already in flight using their endpoints, so I can set up and review the same presentation used in missions.

## Implementation Decisions

### Orders and travel

- Any distinct world can be a destination, including friendly, neutral and opposing worlds. Existing source eligibility applies, including ownership, available Darts and the restrictions on sending from a world under capture or in battle. Selecting an eligible source and clicking a destination sends all its stationed Darts and clears the selection. Existing selection and cancellation controls still apply.
- Travel time is the straight-line center-to-center distance in game units divided by the current fleet speed. The mission's distance scale still converts map positions to game units. Body sizes affect the drawing. Distinct worlds with coincident centers have zero travel time and resolve through the normal arrival sequence.
- Fleets pass each other in open space. Arrival, capture, battle and elimination follow the existing match rules. Preserve event order and equivalence between one large time step and many small ones.

### Battlefield presentation

- Show one order preview from the selected source to the hovered world while clicking it would launch a fleet. Use the existing animated preview and its orbit endpoints. Hide it when the pointer leaves a valid destination or the order stops being available, including after launch or deselection. Hovering the selected source or pointing at empty space shows the battlefield without a preview.
- Remove idle lanes and the course and wake lines of fleets in transit. Keep the existing moving Darts, individual Dart trail dots and Dart counts. A fleet in flight creates no line of its own.
- Remove world name generation, dictionaries, battlefield captions, hover labels, Sandbox name fields and name references in order feedback. Use the selected world and the reason for a blocked order in the existing hints. Mission titles, node IDs used by authors and surface catalog names serve their existing roles.

### Mission files and authoring

- The Mission Editor lets authors place, select, move and delete worlds and edit their properties directly. Remove connection creation, selection and deletion, route distance overlays and connectivity warnings. Keep the map distance scale and coincident-world warning.
- Use schema version 2 for the route-free mission format. Omit the `edges` field entirely. Version 1 fails with an unsupported-version diagnostic, and `edges` in version 2 fails as an unknown field. The reader and writer retain the existing strict field and number rules. A failed Open leaves the current document intact.
- Update the bundled First Contact file to version 2. Keep its mission ID, campaign entry, title, worlds, starting state and distance scale.
- Remove authored connections from the Sandbox Inspector, setup and scene builder. Keep the authored order-preview example and the ability to configure starting fleets by source, destination, faction, Dart count and progress. Edit Mode shows these as frozen samples. Play Mode uses the match's launch and arrival rules. Preserve existing authored worlds, fleet samples, captures, battles and tuning through a rebuild.

### Shared parts and their users

- **Match simulation** owns launch eligibility, travel time and arrival. Campaign mission preparation and Sandbox setup both use the same direct travel rule. Sandbox starting fleets, commands and fleet-speed overrides use it too. Preserve in-flight progress when a Sandbox speed change retimes a fleet.
- **Match presentation** owns the order preview and transit drawing. The mission, Sandbox Play Mode and Sandbox's frozen Edit Mode sample share the preview and Dart presentation. Remove lane, course and wake drawing from all three. Use the same preview appearance in the Match and Sandbox scene references and builders.
- **Visuals** owns the world look catalog and preview style. Campaign mission preparation, the Sandbox and the asset builder consume world looks. Remove the name pools and their serialized catalog references while keeping surface and backdrop selection. Keep the existing preview tuning in the style used by both scenes.
- **Mission Editor** owns the JSON contract and the authoring tools. The reader and writer, editor session, canvas and controls, validation and game preparation all move to the route-free format together. Remove the connection and distance controls and their style and code references as one change. The editor's world IDs remain available for authoring.

### Order of work

1. Separate order-preview drawing from idle lane drawing and fleet placement from course and wake drawing. Keep the current picture and controls so missions and both Sandbox modes still behave the same in this step.
2. Add direct travel coverage through the public match interface and switch launch eligibility to allow any distinct destination. In the same change, remove authored connections from simulation, preparation, Sandbox, the Mission Editor and the file contract. Update the bundled mission and retire the route validation and controls together.
3. Remove idle lanes, course and wake lines, and the world name pipeline. Update shared styles, catalog assets, builders and scene wiring for the affected users. Update the README and visual catalog with the resulting behavior. Keep the tests passing at each step.

## Testing Decisions

- **Match Edit Mode.** Extend the travel tests to send fleets in both directions between distinct worlds and directly past an intervening world. Cover friendly, neutral and opposing destinations, rejected orders from ineligible sources, and the time and arrival order for different distances and coincident centers. Keep the existing battle, capture, production and time-step tests. First Contact already has a connection between every pair of worlds, so use a separate map to verify the broader launch rule.
- **Mission preparation and editor Edit Mode.** Prepare the updated First Contact file and verify its world positions, scale, mission identity, owners, Darts and surface assignment. Round-trip a version 2 file, reject version 1 and version 2 with `edges`, and verify that a rejected Open leaves the current document intact. Exercise world creation, selection, movement and deletion with the remaining validation.
- **Sandbox Edit Mode tests.** Verify that a starting fleet between any two distinct worlds resumes at its configured progress and arrives after the remaining time. Check invalid endpoints, live direct orders, retiming at a new fleet speed and reset of the authored setup.
- **Unity scene checks.** Play First Contact and Sandbox and verify preview appearance and disappearance, direct launches and clean transit while other fleets fly. Inspect Sandbox in Edit Mode for the frozen preview and starting fleets. Open the Mission Editor scene, save and reopen a new file, and try an old one. Run the affected scene builders and check the preview style, Sandbox authored samples and serialized references after rebuilding.

## Out of Scope

Fuel, jump range and any new travel resource or destination readout. Support or conversion tools for older custom mission files.

## Assumptions to Validate

- Moving Darts and their existing effects are enough to track small fleets and simultaneous flights at the usual zoom levels.
- Travel time gives players enough reason to choose a nearby world over a distant one. Play a map with several plausible destinations to see whether bypassing nearby worlds creates worthwhile choices.
