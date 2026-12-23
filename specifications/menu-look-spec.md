# Squadra menu look

> **Superseded in part.** With the [base of operations](base-of-operations-spec.md), Single Player opens the base instead of the mission map, and the map opens there, with the same look. The quick-play card's Mission map opens the base with the map already open.

## Problem Statement

Squadra's screens share one deep-navy style with gold highlights, all-capital labels in the default font, and buttons that grow when they take the focus. It reads as a placeholder next to the worlds and Darts on the battlefield: plain, a little stiff, with nothing that says "Squadra" except the word itself. The main menu offers no shortcut for a returning player, and the mission map shows the campaign as small dots that will not carry more than a number and a lock. The colors are partly typed out screen by screen, so the style can't be changed in one place, and a later step that recolors the menus as the campaign goes on (see Out of Scope) has nothing to hang on.

## Solution

Give every screen one new look, called Lumen in the design work: dark navy panels with soft rounded corners, the Sora font everywhere, and controls that show the focus through color, an outline and a tinted background, never by moving. Menu buttons carry a colored icon for their action. The title becomes a logo, SQUADRA with both A's drawn as Darts; the last one flies off and comes back while the main menu is open. After the first win, the main menu offers the next mission on a quick-play card with a small map of it. The mission map shows each mission as a card. The colors live in one place, so a later change can recolor every screen at once.

It replaces the visual direction, the centered title and the connected dots of the [main menu and mission map](main-menu-spec.md), and adds the quick-play card to the main menu's keyboard layout in [menu navigation](menu-navigation-spec.md); both carry a note pointing here.

The look was designed on a canvas of mockups: "C5 · Lumen Dock, standard menu", "Mood 1 · Frontier", "Mission map" and "Logo 4 · Dart letters" are the boards this specification follows. The canvas is at <https://claude.ai/artifact/SSXk7XMz5tHc6gopwcPx6G>; the values the look depends on are written out here, so the specification does not need it.

## User Stories

1. As a player, I want every screen of the game to share one modern, calm space look, so that the game feels finished and of a piece.
2. As a player, I want text that is easy to read at a glance, in one font across menus, panels and the battlefield, so that nothing looks borrowed.
3. As a player, I want the control I am on to stand out clearly without jumping or growing, so that the highlight never flickers when the pointer is near its edge.
4. As a player, I want the highlight to stay on the last control I pointed at, as today, so that moving the mouse off a button does not make it blink off.
5. As a player, I want each main menu action to have its own icon and color, so that I can find it without reading.
6. As a player, I want short button names without explanations under them, so that the menu stays quick and uncluttered.
7. As a player, I want the title to be a logo whose last letter is a Dart that flies away and comes back, so that the menu feels alive and tells me what the game is about.
8. As a returning player, I want the main menu to offer the next mission I can play, so that I can continue with one click.
9. As a new player, I want the main menu to lead me through Single Player and the mission map, so that I am not offered a shortcut before I know the game.
10. As a player, I want the quick-play card to show the mission's name and a small map of its worlds, so that I know what I am starting.
11. As a player, I want the mission map to show each mission as a card that says whether it is done, next or locked, with an icon and text as well as color, so that I can read the campaign at a glance.
12. As a player, I want the pause menu, the results panel, dialogs and Settings to look like the main menu, so that leaving a mission does not feel like changing games.
13. As a player, I want the in-match HUD (tallies, clock, hints, the pause icon) and the battlefield's counts in the same font and colors, so that the match and the menus match.
14. As a Sandbox or Showcase user, I want the side panel in the same look, so that the tools look like part of the game.
15. As a developer, I want every color, radius and font of the look defined once, so that a later change, such as recoloring by campaign progress or a web version, changes it in one place.

## Implementation Decisions

### The look

- **Colors.** One set of named colors, the Frontier set, used by every screen:

  | Name | Value | Used for |
  | --- | --- | --- |
  | background | `#070918` | behind panels where the backdrop does not show |
  | panel | `rgba(20, 26, 56, 0.62)` | cards, dialogs, the side panel |
  | panel line | `rgba(183, 192, 222, 0.12)` | panel outlines |
  | control | `rgba(255, 255, 255, 0.035)` | a control at rest |
  | focus | `#151B3C` | a control with the focus |
  | text | `#E9EEFF` | names, titles, values |
  | text dim | `#A9B3D6` | secondary text |
  | text faint | `#8C96B8` | captions, disabled hints |
  | ink | `#0B0F24` | text and icons on a filled accent |
  | accent | `#5AA9FF` | the primary action, selected tab, slider fill, toggles |

  Tints that the design mixes from these (a 16 % accent behind an icon, a 9 % halo around the focus) are named colors of their own, since Unity's styles cannot mix colors.
- **Action colors.** Each main menu action keeps its color wherever it appears: Single Player blue `#5AA9FF`, Sandbox teal `#5EE6C1`, Multi Player violet `#A592FF`, Settings gold `#FFD166`, Quit coral `#FF6B5A`. The pause menu uses the same ones: Resume blue, Restart teal, Settings gold, Quit to Menu violet, Quit to Desktop coral. Blue and Red as factions keep their own colors on the battlefield and in previews.
- **Font.** Sora (SIL Open Font License, its license file committed with it) replaces LiberationSans everywhere: menus, dialogs, Settings, the side panel, the HUD, Dart counts, fleet labels and floating battlefield text. Labels are in title case ("Single Player", "Quit to Menu"), not capitals. The Mission Editor keeps its own look and font (see Out of Scope).
- **Shapes.** Rounded corners: menu buttons 22 px, panels and cards 30 px, row buttons fully rounded (pills), icon tiles 15 px. Sizes on the canvas are for a 1440 × 810 view; the game's 1920 × 1080 panel scales them by 4/3.
- **Focus.** The control with the focus gets the focus background, an outline in its action color (the accent for controls without one), a 4 px halo in a faint tint of that color, and its icon tile fills with the color with the icon in ink. Nothing moves, grows or shrinks on focus or hover, so the control never slides out from under the pointer. Pressing tints the background more strongly and shrinks only the icon inside the tile slightly; the button's own area stays still. Pointer and keyboard behave as [menu navigation](menu-navigation-spec.md) says: the highlight is the focus, and it stays on the last control pointed at.
- **Disabled.** A disabled control is drawn at half strength and its icon is grey. Multi Player stays disabled, with a "Soon" tag on its right.
  > **Note:** added while implementing (pull request #84). Pressing a disabled control shows the press and does nothing, as the board's Multi Player does: a button's background takes its press color and its icon shrinks, with no outline. Controls with no press look of their own, such as the page arrows and switches, show nothing.
- **Backdrop.** The main menu keeps the Space backdrop. In front of it, along the bottom right, the dark edge of a planet curves across the screen with a thin lit rim in the accent color and a soft glow, and a small formation of Darts flies along it. The rim and glow are one image made with Codex (see AGENTS.md > Art pipeline), grey so that a tint sets its color. The other screens draw their panels over whatever is behind them, as today.
  > **Note:** replaced while implementing (pull request #84). The main menu and the pause menu's pages now sit on one of six painted wallpapers made with Codex, a different one each time the main menu opens; the Space backdrop, the planet edge and its formation of Darts are gone from the menu. See `docs/visual-catalog.md` > Main menu.

### Main menu

- **Layout.** The logo and the column of buttons on the left, the quick-play card on the right, nothing at the bottom: no tagline under the logo and no keyboard hints.
- **Buttons.** Single Player, Sandbox, Multi Player, Settings and Quit, in that order, each with its icon and its name only. Icons: a Dart for Single Player, a cube for Sandbox, two people for Multi Player, sliders for Settings, a power symbol for Quit. A small arrow appears at the right of the focused button. What each button does does not change.
- **Logo.** SQUADRA in Sora Bold, with both A's drawn as Darts pointing up, each the height of a capital letter with the Dart's tail notch at its foot. The first is in the text color; the last is in the accent color with its engine glow and a dotted trail below it. The Darts sit as close to their neighbors as the other letters do; the gaps are judged by eye, as type is kerned. Screen readers read "Squadra".
- **Logo flight.** When the main menu opens, the last Dart flies in from the bottom of the screen along a rounded curve and settles into its place, its engine glowing brighter while it flies. Every so often, at an interval that varies between about 15 and 30 seconds, it lifts off and flies away from the screen, growing smaller as it goes, so that the logo reads SQUADR for a few seconds, then flies in from the bottom again along the curve. The flight never stops while the main menu is shown, under dialogs and Settings included, and there is no option to turn it off. It runs on real time, like the rest of the menu.
  > **Note:** replaced while implementing (pull request #84). Both Darts are now in the text color and the logo stands still: the last Dart has no engine glow or trail and no longer flies. The logo is the text SQUADRA in its own font, Squadra Logo, built from Sora Bold with the A drawn as the Dart (`Art/LogoFont/logo_font.py`), so the font spaces the Darts.
- **Quick-play card.** Shown once the player has won at least one campaign mission in the session (with saved progress later, across launches). It offers the next mission: the first mission in catalog order that can be played now and has not been won. It shows the mission's place ("Campaign · Mission 2"), its name from the mission file, and a small map drawn from the file's worlds: each world a circle sized by its type and size, ringed in its owner's color (Blue, Red, or grey for neutral), with its starting Dart count. **Play mission** starts that mission exactly as choosing it on the mission map does. **Mission map** opens the mission map. The card is hidden while no mission meets the rule (no win yet, or every playable mission won). Single Player still opens the mission map. Mission files do not change.
- **Keyboard.** The column keeps its line from menu navigation (Single Player, Sandbox, Settings, Quit, skipping the disabled Multi Player). The card's two buttons form a row. Right from the column goes to Play mission; Left from the row's first button goes back to the column button that last had the focus. Up and Down in the row stay put. Without the card, Left and Right stay put, as today.

### Mission map

- Each mission is a card instead of a dot: its number large in the mission's color, its name below (from the file, or "Coming soon" for a preview), and on the right a state tile: a tick for completed, a Dart for available, a lock for locked or preview. The text states what the color shows, as today: completed, the mission to unlock it with, coming soon, or why it is unavailable.
- The available mission that is not yet won gets the focus look's outline and halo even without the focus, so the next step stands out. Locked and preview cards are drawn at reduced strength.
- Pages, the arrows, A/D and Left/Right, Missions per Page, the unlock animation and the reveal of a new mission keep their behavior. The connectors between dots go: the order of the cards shows the route.

### Other screens

- **Settings.** Tabs become a segmented control: a dark track with the selected tab filled in the text color with ink text. Sliders get an accent fill, a white handle with an accent ring, and the value at the right. Toggles become switches. Dropdowns and their open lists take the panel colors.
- **Dialogs.** A panel card with an icon tile on top (the power symbol for Quit, in coral), the title, the message, and the two buttons as pills side by side. Confirm is filled when it is the safe or main action; a destructive confirmation (Quit) is coral.
- **Pause menu.** The same buttons as the main menu, with icons: a Dart for Resume, a circular arrow for Restart, sliders for Settings, an exit door for Quit to Menu, the power symbol for Quit to Desktop. The pause icon in the corner becomes a rounded tile with three lines and an accent outline; its tooltip is a light pill with dark text.
- **Results.** The panel and its table in the new colors and font. Next Mission is a filled pill; Restart and Back to Menu are outlined pills. Disabled Next Mission keeps its tooltip.
- **Side panel (Sandbox, Showcase).** Same colors, font, controls and focus look as Settings, at the panel's own smaller control size.
- **HUD and battlefield text.** The tallies, clock, hints, world Dart counts, fleet labels and floating text change to Sora and to the text colors above; the faction colors stay.

### Shared parts and their users

- **The menu stylesheet** (`Menus/UI/Menu.uss`) owns the named colors, radii and the button, panel, tab, slider, toggle, dropdown, dialog and focus looks. Users: the main menu, mission map and Settings (`MainMenu.uxml` with `MainMenu.uss`), the pause menu (`PauseMenu.uxml`, `PauseMenu.uss`), the results panel (`MissionResults.uxml`, `MissionResults.uss`), and the Sandbox panel, which also loads `PauseMenu.uss`. The screens' own stylesheets keep only their layout and read every color from the shared names; the about 40 colors typed out in them today (`MainMenu.uss`, `MissionResults.uss`, `PauseMenu.uss`, the icon colors) move to the shared names.
- **The menu theme** (`Menus/UI/MenuTheme.tss` on `MenuPanel.asset`) styles the open list of a dropdown, which sits outside each screen's tree; its typed-out colors move to the same names, and the panel's text settings get the Sora font for UI Toolkit text.
- **The side panel** (`Menus/UI/SidePanel.uxml`, `SidePanel.uss`, `SidePanel.cs`, `ColorPicker.uss`, `MenuIconButton.uss`, `MenuTooltip.uss`): users are the Sandbox and the Showcase. Both are brought along in the same change; neither keeps the old look.
- **Menu icons** (`MenuIcon`, `MenuIconKind`, drawn in code): users are the mission map, the main menu layout, the side panel, the pause menu, the Sandbox and the Showcase. New kinds: Dart, Sandbox, Players, Settings, Power, Restart, Exit. The logo's two Darts are drawn the same way, so no vector-image package is added.
  > **Note:** replaced while implementing (pull request #84). The logo's Darts are glyphs of its font, Squadra Logo, so `MenuIcon` no longer draws them.
- **Menu navigation** (`MenuNavigation` and the `Squadra.Menus` step rules): the main menu declares the card row and its links to the column; the mission map's line now holds cards. The step rules do not change.
- **Element names and USS classes** queried from C# and set by the builders through `SceneWiring`: renamed or added classes change in the `.uxml`, `.uss` and C# together, and `SquadraMenuBuilder` and `SquadraSceneBuilder` are updated for any field they set.
- **TextMeshPro text** in the mission and Sandbox scenes (`HudView`, `WorldView`, `FleetLayer`, `EffectsLayer`, set up by `SquadraSceneBuilder` and `SquadraSandboxBuilder`): a new Sora font asset replaces LiberationSans SDF in their references, through the builders. `LiberationSans SDF.asset` itself is not edited.
- **The quick-play rule** lives in the campaign rules (`Campaign/Rules`), next to what decides which missions can be played, so the card and the map agree on it.

### Order of work

1. **Gather the colors (no visible change).** Move every typed-out color in the shared and screen stylesheets, the menu theme and the icon colors to named colors in `Menu.uss`, with today's values. Every screen looks the same as before; tests pass.
2. **Font.** Add Sora for UI Toolkit and as a TextMeshPro font asset, and switch every screen and the battlefield text to it, through the builders.
3. **Colors, shapes and focus.** Change the named colors to the Frontier set, the radii and the focus and pressed looks (no movement), the controls in Settings, dialogs and the side panel.
4. **Icons and buttons.** Add the new icon kinds and give the main menu and pause menu buttons their icons, colors and title-case names.
5. **Logo and backdrop.** The Dart letters logo and its flight, and the planet edge image.
6. **Quick-play card.** The rule with its tests, then the card, its map preview and its keyboard links.
7. **Mission map cards.**
8. **Docs.** `README.md` for the quick-play card and the mission map, and `docs/visual-catalog.md` for the menu backdrop and the logo.

Steps 1 and 2 can be one pull request and the rest another, or one pull request with a commit per step.

## Testing Decisions

- **Campaign Edit Mode tests** (`Campaign/Tests`, alongside the existing tests for which missions can be played): the quick-play rule. No card with no win; after winning Mission 1, the card offers Mission 2 when it is playable; when Mission 2 is a preview or unavailable, no card; with Missions 1 and 3 won and 2 not, it offers Mission 2; when every playable mission is won, no card; replaying a won mission does not change what it offers.
- **Menu navigation Edit Mode tests**: none new; the step rules do not change. The card row and its links are checked by playing.
- **Existing tests** that look up button texts or USS classes are updated with the renames; none is weakened.
- **By playing** (the main menu, a mission and the Sandbox, as AGENTS.md > Verification asks, plus the Showcase): every screen in the new look with no old color left; the focus never moves a control, and pointing near a button's edge does not flicker; the highlight stays on the last control pointed at; the logo's last Dart flies in on opening, leaves and returns at varying intervals, also while the Quit dialog and Settings are open; no card on a fresh start, the card after winning Mission 1, Play mission starts the offered mission, Mission map opens the map; Right and Left between the column and the card; mission cards in every state and the unlock reveal on another page; the pause menu, results, a dialog and Settings in the mission; HUD and battlefield text in Sora; the Sandbox and Showcase side panels; a small window and 1920 × 1080.
- **Builders**: run `SquadraMenuBuilder`, `SquadraSceneBuilder`, `SquadraSandboxBuilder` and `SquadraShowcaseBuilder`, and check the authored Sandbox and Showcase content survives and no serialized reference is lost.

## Out of Scope

- **Campaign moods**: recoloring the menus from blue to red as the campaign goes on. Its own specification follows this one; the named colors of this change are what it swaps. In the backlog.
- **Single player hub**: an orbit base or ship whose rooms lead to the missions, Dart training and upgrades, replacing the mission map as Single Player's first screen. In the backlog.
- **The Mission Editor's look and font.** It is an authoring tool with its own panel and theme, and stays as it is.
- **A reduced-motion option** for the logo, and pausing its flight: decided against.
- **Captions under buttons, a tagline under the logo and keyboard hints on screen**: decided against.
- **A shared design-values file for a web version.** The named colors in `Menu.uss` are the one source for now; moving them into such a file later is mechanical.
- **Sounds for the logo's flight.**

## Assumptions to Validate

- Sora renders crisply at the HUD's and battlefield's sizes through TextMeshPro, and its figures are as readable as today's for Dart counts.
- The Darts in the logo, drawn in code next to Sora text, can be spaced to look like letters at every window size; if not, the logo becomes one image.
- Ten mission cards fit on one page at 1920 × 1080 and stay readable in a small window, since Missions per Page allows up to ten.
- The planet edge image reads well behind the quick-play card and does not compete with the Space backdrop's nebula.
- A halo without shadows (an outer outline in a faint tint) reads as a glow in Unity; if not, a soft image behind the focused control.
