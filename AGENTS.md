# Project instructions

Squadra is a Unity 6 real-time space strategy game. These rules apply to humans and agents alike. `README.md` describes what the game does and where everything lives (> Project layout). This file says how to change it.

## Workflow

- **Specifications:** a specification request is documentation only. Implement or file issues only when asked.
  1. Interview first. Ask only the open product questions that change scope or behavior, one at a time, each with your recommended answer.
  2. When the decisions are settled, summarize them and **end the turn**.
  3. Only on an explicit go-ahead, write `specifications/<topic>-spec.md` from [`specifications/spec-template.md`](specifications/spec-template.md).

  The user may drive these steps with the `/grill-me` and `/to-spec` skills. Where a skill disagrees with this file (`to-spec` publishes to an issue tracker), this file wins.
- **Before editing:** read the nearby code and follow its patterns. Keep the diff to what was asked: no unrelated fixes, formatting, dependency upgrades or regenerated assets. Report a defect you find in passing in the handover, with repro steps, and leave it for a separate change.
- **Changing a shared part:** a part is shared when more than one feature uses it (see [Shared parts](#shared-parts)).
  - Before changing it, list every user: C# references, UXML `Style`/`Template` `src`, the field names the builders set through `SceneWiring`, USS classes queried from C#, and GUID references to the asset in `.unity`, `.prefab` and `.asset` files. A C# search alone misses the last four.
  - Bring every user along: one owner, one rule, reused rather than copied. If two things only look alike, keep them apart and say why.
  - Do the unifying first, as behavior-preserving commits that pass the tests on their own. Then build the feature on it. This is part of the change, not an unrelated fix.
  - If the unifying outgrows the feature, stop and propose it as its own change.
- **Refactors preserve behavior:** timing, event order, results, errors, input, navigation, visuals, audio, settings, file formats, persistence.
  - Update every caller of a changed internal API.
  - One subsystem at a time.
  - Commit pure moves and extractions separately from responsibility changes.

## Done means

- [ ] The change does what was asked, and nothing else.
- [ ] Rule changes have Edit Mode tests, and all tests pass.
- [ ] Unity compiles with no new Console errors or warnings.
- [ ] The format check passes.
- [ ] The affected scenes were played.
- [ ] The docs are updated (see [Documentation](#documentation)).
- [ ] The handover says what ran, what it showed, and what was not verified.

### Verification

There is no hosted CI. Run what covers the change, and run everything for a larger one. Master is kept green, so a failure on your branch is yours to explain unless it also fails on master.

- **Tests:** `unity command test run -- --mode editor` with the editor open, or Test Runner > EditMode > Run All.
- **Compile:** let Unity compile and check the Console for runtime and editor errors.
- **Format:** `dotnet format whitespace --folder Assets/Squadra --verify-no-changes` (drop the flag to fix).
- **Presentation and UI** (no tests cover them): play the affected scenes:
  - `MainMenu/Scenes/MainMenu.unity`
  - `Match/Scenes/Mission.unity`
  - `MissionEditor/Scenes/MissionEditor.unity`
  - `Sandbox/Scenes/Sandbox.unity`, for any change to how the battlefield is drawn

  After moves, check for missing scripts and lost serialized values.
- **Builders:** run the changed builder's **Squadra** menu item, then restore any generated assets you didn't mean to change.

### Handover

- Report what ran and what it showed, which scenes were played, and what was not verified.
- Never present a failing or skipped check as passed.
- For refactors, also say what was hard to maintain and who owns what now.
- The handover is also the pull request description.

## Contracts that break silently

- **Simulation order:** within one instant: production → capture completion → arrivals in launch order → battle casualties. One large time step equals many small ones. Don't weaken the tests that hold this.
- **Mission file format:** every field required, unknown/duplicate fields rejected, invariant-culture numbers that round-trip, UTF-8, atomic save, no silent overwrite of an externally changed file.
- **Stable ids:** a mission catalog id is never reused or changed once shipped, because progress is tracked by it.
- **`.meta` files:** move/rename a script with its `.meta`. `MonoBehaviour`/`ScriptableObject` class name = file name.
- **Serialized fields:** renaming a `[SerializeField]` needs `[FormerlySerializedAs]`, and the builders set fields by name via `SceneWiring`: update them too.
- **UI Toolkit:** rename element names and USS classes in `.uxml`, `.uss` and C# queries together.
- **Path strings:** a move must update UXML `Style`/`Template` `src` (relative), builder path constants, `ProjectSettings/EditorBuildSettings.asset` and mission catalog scene paths.
- **Generated scenes:**
  - `SquadraSceneBuilder`, `SquadraMenuBuilder` and `SquadraMissionEditorBuilder` generate their scenes, so lasting scene changes go into the builder too.
  - Don't regenerate a scene as a side effect.
  - `SquadraSandboxBuilder` only creates the Sandbox scene and adds missing structure. The scene's worlds, samples and overrides are authored in the scene and must survive a rebuild.
- **Don't commit:**
  - changes to `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`;
  - unrelated scene reserialization from play mode or saves.

## Architecture

All code is in `Assets/Squadra`, one folder per feature. A feature holds its rules, scripts, UI, editor tooling, scenes, tests and assets in fixed subfolders:

- a rules folder (`Rules`, `Simulation`, `Preparation`, `Missions` or `Editing`);
- `View`, `UI`, `Editor`, `Scenes` and `Tests`;
- asset folders named for what they hold (`Music`, `Sfx`, `Shaders`, `Styles`, …).

A feature without rules keeps its scripts at its root. Shared things go to the feature that owns the idea (`Menus`, `Visuals`, `Audio`, `SceneBuilding`), never to folders named for a kind of thing (scripts, enums, helpers). `Conventions/Tests` holds project-wide checks and no feature.

| Assembly | Folder | Notes |
| --- | --- | --- |
| `Squadra.Simulation` | `Match/Simulation` | The match |
| `Squadra.Preparation` | `Match/Preparation` | Mission file to playable mission and world looks; references `Squadra.Missions` and `Squadra.Simulation` |
| `Squadra.Campaign` | `Campaign/Rules` | |
| `Squadra.Pause` | `Pause/Rules` | Also the game clock and `AudioMix` |
| `Squadra.Menus` | `Menus/Rules` | Where a keyboard move goes along a declared line of menu controls |
| `Squadra.Sandbox` | `Sandbox/Rules` | Sandbox starting setup and session commands; references `Squadra.Simulation` |
| `Squadra.Missions` | `MissionEditor/Missions` | Mission file format |
| `Squadra.MissionEditing` | `MissionEditor/Editing` | References `Squadra.Missions` only |
| `Assembly-CSharp` (ns `Squadra`) | everything else | Unity, UI Toolkit, audio, `PlayerPrefs`, OS dialogs |
| `Assembly-CSharp-Editor` (ns `Squadra.EditorTools`) | every `Editor` folder | Scene builders |
| `Squadra.<Feature>.Tests` | every `Tests` folder | Edit Mode only |

- Rule assemblies are plain C# with `noEngineReferences`, tested without scenes. Dependencies point presentation → rules, never back. Keep the graph acyclic, and change a boundary only for a named need.
- Rules reach the outside through interfaces they own (`IMissionFileStore`, `IMissionEditorShell`, `IMissionEditorPrompts`). A match reports through events and state; presentation shows it and decides no rule.
- The compiler doesn't check dependencies between presentation features. Add one only for a reason, and state the reason in the change.
- Keep these apart:
  - the mission editor's JSON model and scene configuration (`WorldView`, `GameController`);
  - the session-only `CampaignSession` and the persisted `GameSettings`.

### Shared parts

The parts several features use, and who owns each. Change them as in [Workflow](#workflow) > Changing a shared part. Keep this table current when a part gains or loses users.

| Part | Owner | Used by |
| --- | --- | --- |
| The match rules (`Match`) | `Match/Simulation` | Match, Sandbox |
| Drawing the battlefield: `WorldView`, `RouteLanes`, `DartFormations`, `DartSwarm`, `FleetCourse`, `DartDisplay` | `Match/View` | Match, Sandbox |
| Camera rig (`CameraRig`) | Visuals | Match, Sandbox, MainMenu, Audio (`SoundLayer`) |
| Palette, `Shapes`, `DartBatch`, `DotBatch` | Visuals | Match, Sandbox, MainMenu, Results, MissionEditor |
| Battlefield looks: `WorldStyle`, `RouteStyle`, `FleetStyle` assets, `WorldLooks` | Visuals | Match, Sandbox, Campaign, MainMenu |
| Saved settings (`GameSettings`) and the Settings screen | Settings | MainMenu, Pause, Match, Sandbox, Audio |
| Game clock (`GameClock`) and `AudioMix` | `Pause/Rules` | Settings, Match, Sandbox, Audio |
| Pause menu (`PauseMenu`, `IPausableRun`) | Pause | Match, Sandbox |
| Menu navigation, dialog, focus, icons, theme and panel settings | Menus | MainMenu, Pause, Results, Settings, Campaign |
| Shared menu look (`Menus/UI/Menu.uss`): screens, buttons, Settings, dialog, fade | Menus | MainMenu, Pause, Results, Settings |
| `MusicPlayer`, `SoundLayer`, `MenuAudio` | Audio | MainMenu, Match, Sandbox, every menu screen |
| Mission catalog and `MissionLibrary` | Campaign | MainMenu, Match |
| `SceneWiring`, `ProjectFolders` | SceneBuilding | every builder |

### Known exceptions

These deliberately break a rule above. Keep them, and don't add one without a reason recorded here.

- `AudioMix` sits in `Pause/Rules`: it is the rule for how pausing and background muting scale the volume settings.
- `MissionCatalog.Entry` is the only public nested type: Unity serializes it as the element of the catalog's list.
- `partial` is used only where a source generator needs it (`[UxmlElement]`, `[AutoStaticsCleanup]`).

## Code conventions

- **Structure:**
  - One top-level type per file, named like the file (enforced by `TypeFileConventionTests`). Nest only private helpers.
  - No `partial` to split a file.
- **Names:**
  - Use the game's vocabulary (Darts, fleets, capture, battles, missions, campaign).
  - No `Utils`, `Helpers` or `Types` names.
  - Don't rename agreed concepts.
- **Responsibilities:**
  - One reason to change per type: keep rules, rendering, input, persistence and platform calls apart.
  - Coordinators only coordinate. State changes stay with the owner (`Battle`, `Node`).
- **Collaborators:**
  - Use interfaces only for real boundaries or test doubles.
  - No DI framework or service locator: pass collaborators through constructors or serialized fields.
  - Deduplicate only the same rule.
- **Per-frame code** (`Update`, `LateUpdate`, drawing):
  - Allocate nothing per frame: no LINQ, closures, new collections or string building. Reuse buffers the way the batches do.
  - Look up components and objects once, not per frame.
  - Draw many alike things through `DartBatch` and `DotBatch`, not one `GameObject` each.
- **Logging:**
  - Runtime code logs only setup problems the developer must fix, such as missing wiring or a mission that can't be played.
  - Use `Debug.LogError` or `Debug.LogWarning`, start the message with `Squadra: `, and pass the object as context.
  - No `Debug.Log` left in.
  - Rules report through results and exceptions, never the console.
- **Tests:**
  - A rule change comes with Edit Mode tests in its feature's `Tests`.
  - A rule bug fix starts with a failing test.
  - Test names are sentences with underscores (`Invalid_orders_are_rejected`).
  - Test behavior through the public surface, not internals.
- **Comments and formatting:**
  - Comments explain why. Keep existing timing and compatibility notes, and move them with their code.
  - Formatting follows `.editorconfig`.

## Documentation

- **`README.md`** describes every behavior the player or mission author sees, and the project layout. Update the affected sections in the same change.
- **`docs/visual-catalog.md`** shows every look. A new or changed look updates its entry and picture, as described there.
- **Specifications** in `specifications/` record what was agreed and are not rewritten after they land.
  - When a later specification replaces part of one, add a note to the older one.
  - `dart-battle-spec.md` is the current word on the Dart's name and on combat.
- **Backlog:** features agreed but not yet specified go into `specifications/backlog.md`, each with why. Remove the entry when it gets its own specification.

## Git and pull requests

- Never commit to master. Work on a branch per topic (`claude/<topic>` for agent work), and open one pull request per topic.
- A specification lands in its own pull request (`Specify …`) before the one that implements it.
- Commit titles are imperative, in sentence case, with no closing period (`Add five new moon looks`). Pull requests are squash-merged, and the title becomes the commit on master.

## Engine and assets

- **Editor:** the project is on Unity `6000.7.0b8` (`ProjectSettings/ProjectVersion.txt`). Change the editor version, or add, remove or upgrade a package, only for a named need, in its own change.
- **Binary assets** (images, audio, fonts, models) go through Git LFS, as set in `.gitattributes`. Check `git lfs ls-files` after adding one.
