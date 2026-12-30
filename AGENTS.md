# Project instructions

Squadra is a Unity 7 beta real-time space strategy game. `README.md` describes what the game does and where everything lives (> Project layout). This file says how to change it.

## Workflow

- **Specifications:** a specification request is documentation only; implement or file issues only when asked. Interview first: ask only the open product questions that change scope or behavior. When the decisions are settled, summarize them and **end the turn**. Only on an explicit go-ahead, write `specifications/<topic>-spec.md` from [`specifications/spec-template.md`](specifications/spec-template.md). Where the `/grill-me` or `/to-spec` skills disagree with this file, this file wins.
- **Before starting something new:** check whether a skill already covers it: the project's (`.claude/skills/`), those installed on the machine, and public ones (`npx skills find <query>`, a web search). Use or adapt one that fits and say which; read a third-party skill's scripts before running them. If none fits and the work will come back, propose writing one.
- **Missing tools:** if a tool or library would make the work smoother (a Python package, a CLI, a skill), propose installing it, with the command, instead of working around it.
- **Before editing:** read the nearby code and follow its patterns. Keep the diff to what was asked: no unrelated fixes, formatting, dependency upgrades or regenerated assets. Report a defect you find in passing in the handover, with repro steps, for a separate change.
- **Changing a shared part** (something more than one feature uses, such as the camera, settings or menus):
  - First find every user: C# references, UXML `Style`/`Template` `src`, the field names the builders set through `SceneWiring`, USS classes queried from C#, and GUID references in `.unity`, `.prefab` and `.asset` files. A C# search alone misses the last four.
  - Bring every user along: one owner, one rule, reused rather than copied. If two things only look alike, keep them apart and say why.
  - Unify first, in behavior-preserving commits that pass the tests on their own, then build the feature on it. This is part of the change, not an unrelated fix. If the unifying outgrows the feature, stop and propose it as its own change.
- **Refactors preserve behavior:** timing, event order, results, errors, input, navigation, visuals, audio, settings, file formats, persistence. Update every caller of a changed internal API. One subsystem at a time; commit pure moves and extractions separately from responsibility changes.
- **Art pipeline:**
  - **From a concept to a model:** follow [`docs/concept-to-model.md`](docs/concept-to-model.md) (skill `/concept-to-model`): a reference pack from Codex, a numbered part map the author corrects, a measured blockout compared with the concept, part-by-part review boards, then detail, maps and the delivery gate (`Art/ConceptToModel/gate.py`) before Unity. The skill calls the `scenario-blender-*` skills in `.claude/skills` for the craft of each phase.
  - **Sources:** a look's art sources (Blender scripts, `.blend` files, renders, references) live in `Art/<topic>/`, outside `Assets`, so Unity never imports them. A script builds the look in Blender 5.3 run headless (`blender --background --factory-startup --python <script>`), so the result doesn't depend on local add-ons. Exported models, textures and materials go under `Assets/Squadra/Visuals`. A change made by hand in a `.blend` goes back into the script.
  - **Generated images:** delegate image generation to Codex where it helps: concept and mood references before modeling a new look or a big redesign, source images for space backdrops and UI art, and starting points for surface maps (seams and poles fixed afterwards). Never for normal, height or roughness maps (they come from geometry), catalog thumbnails or review captures (they come from the game's renderer).
  - **Calling Codex:** write the prompt from the specification's description of the look, in a scratch file outside the repository, and run `codex exec --sandbox read-only -C Art/<topic>/reference - < <prompt file>`, attaching earlier images with `-i` to revise them. On Windows Codex can't write files, so copy the results from `%USERPROFILE%\.codex\generated_images\<session>\` into the reference folder. Judge size on the game's own render, since generated sizes are approximate.
  - **What gets committed:** only the images a specification or a look relies on, not every draft, and no prompts: generation doesn't reproduce an image from its prompt, and the specification already holds the brief.
  - **AI disclosure:** every visual in the game is made with AI tools (generated images and models built by agent-written scripts), and the game is disclosed as AI-generated as a whole, so no look is marked one by one. The visual catalog says so once. If a look made by hand ever ships, note that in its catalog entry instead.

## Contracts that break silently

- **Simulation order:** within one instant: production → capture completion → arrivals in launch order → battle casualties. One large time step equals many small ones. Don't weaken the tests that hold this.
- **Mission file format:** every field required, unknown/duplicate fields rejected, invariant-culture numbers that round-trip, UTF-8, atomic save, no silent overwrite of an externally changed file.
- **Stable ids:** a campaign mission's id, which is also its file's name (`mission-01.json` in `Assets/StreamingAssets/Missions`), is never reused or changed once shipped; progress is tracked by it. The same goes for the id of a place at the base (`HomeBase/Places.asset`).
- **`.meta` files:** move/rename a script with its `.meta`. `MonoBehaviour`/`ScriptableObject` class name = file name.
- **Serialized fields:** renaming a `[SerializeField]` needs `[FormerlySerializedAs]`, and the builders set fields by name via `SceneWiring`: update them too.
- **UI Toolkit:** rename element names and USS classes in `.uxml`, `.uss` and C# queries together.
- **Path strings:** a move must update UXML `Style`/`Template` `src` (relative), builder path constants, `ProjectSettings/EditorBuildSettings.asset` and mission catalog scene paths.
- **Generated scenes:** `SquadraSceneBuilder`, `SquadraMenuBuilder` and `SquadraMissionEditorBuilder` generate their scenes, so lasting scene changes go into the builder too. Don't regenerate as a side effect. `SquadraSandboxBuilder` only creates the Sandbox scene and adds missing structure: its worlds, samples and overrides are authored in the scene and must survive a rebuild. `SquadraShowcaseBuilder` does the same for the Showcase scene and its list of models: its lights, the list's entries and the values tuned in the scene must survive a rebuild. `SquadraDodgePracticeBuilder` does the same for the Dodge Practice scene: its lights and the values tuned in the scene must survive a rebuild. `SquadraHomeBaseBuilder` does the same for the Base of Operations scene and its list of places: its lights, the list's entries and the values tuned in the scene must survive a rebuild.
- **Don't commit** changes to `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset` or unrelated scene reserialization from play mode or saves.

## Architecture

All code is in `Assets/Squadra`, one folder per feature, with fixed subfolders: a rules folder (`Rules`, `Simulation`, `Preparation`, `Missions` or `Editing`), `View`, `UI`, `Editor`, `Scenes`, `Tests`, and asset folders named for what they hold. A feature without rules keeps its scripts at its root. Shared things go to the feature that owns the idea (`Menus`, `Visuals`, `Audio`, `SceneBuilding`), never to folders named for a kind of thing (scripts, enums, helpers).

| Assembly | Folder | Notes |
| --- | --- | --- |
| `Squadra.Simulation` | `Match/Simulation` | The match |
| `Squadra.Preparation` | `Match/Preparation` | Mission file to playable mission and world looks; references `Squadra.Missions` and `Squadra.Simulation` |
| `Squadra.Campaign` | `Campaign/Rules` | Also which files of the missions folder are the campaign, and their preparation; references `Squadra.Preparation` |
| `Squadra.Pause` | `Pause/Rules` | Also the game clock and `AudioMix`, the rule for how pausing and background muting scale the volumes |
| `Squadra.Menus` | `Menus/Rules` | Where a keyboard move goes along a declared line of menu controls |
| `Squadra.Sandbox` | `Sandbox/Rules` | Sandbox starting setup and session commands; references `Squadra.Simulation` |
| `Squadra.Viewpoint` | `Camera/Rules` | How the camera fits, zooms and moves; not `Squadra.Camera`, which would hide `UnityEngine.Camera` in `namespace Squadra` |
| `Squadra.Visuals` | `Visuals/Rules` | How a Dart's motion becomes its engine state and bank, where shots strike an energy shield, how their impact grows with their strength and when a worn one flares |
| `Squadra.Warp` | `Warp/Rules` | The course of a warp: what it looks like at each moment, and when each Dart of a formation jumps |
| `Squadra.Training` | `Training/Rules` | What every training shares: how long failing one keeps the player from it |
| `Squadra.DodgePractice` | `DodgePractice/Rules` | The Dodge Practice drill: moves, lanes, hits, pace, outcomes, the shield's energy, session progress |
| `Squadra.HomeBase` | `HomeBase/Rules` | The base's places: their state and its line, what is wrong with their list, where a key moves the highlight; the timetables of its trams, carts, shuttles, builder drones and squadrons |
| `Squadra.Missions` | `MissionEditor/Missions` | Mission file format |
| `Squadra.MissionEditing` | `MissionEditor/Editing` | References `Squadra.Missions` only |
| `Assembly-CSharp` (ns `Squadra`) | everything else | Unity, UI Toolkit, audio, `PlayerPrefs`, OS dialogs |
| `Assembly-CSharp-Editor` (ns `Squadra.EditorTools`) | every `Editor` folder | Scene builders |
| `Squadra.<Feature>.Tests` | every `Tests` folder | Edit Mode only |

- Rule assemblies are plain C# with `noEngineReferences`, tested without scenes. Dependencies point presentation → rules, never back; keep the graph acyclic. Change a boundary only for a named need.
- Rules reach the outside through interfaces they own (`IMissionFolder`, `IMissionFileStore`, `IMissionEditorShell`, `IMissionEditorPrompts`). A match reports through events and state; presentation shows it and decides no rule.
- Dependencies between presentation features are not compiler-checked. Don't add one without a reason, and state it in the change.
- Keep apart: the mission editor's JSON model vs. scene configuration (`WorldView`, `GameController`); session-only `CampaignSession` vs. persisted `GameSettings`.

## Code conventions

- One top-level type per file, named like the file (enforced by `TypeFileConventionTests`). Nest only private helpers. `partial` only where a source generator needs it (`[UxmlElement]`, `[AutoStaticsCleanup]`).
- Use the game's vocabulary (Darts, fleets, capture, battles, missions, campaign); no `Utils`/`Helpers`/`Types` names; don't rename agreed concepts.
- One reason to change per type: separate rules, rendering, input, persistence and platform calls. Coordinators only coordinate; state changes stay with the owner (`Battle`, `Node`).
- Interfaces only for real boundaries or test doubles. No DI framework or service locator; pass collaborators via constructors or serialized fields. Deduplicate only the same rule.
- Per-frame code (`Update`, drawing) allocates nothing: no LINQ, closures, new collections or string building, and no component lookups. Draw many alike things through `DartBatch`/`DotBatch`.
- Runtime code logs only setup problems, with `Debug.LogError`/`LogWarning`, a `Squadra: ` prefix and the object as context. Rules report through results and exceptions.
- A rule change comes with Edit Mode tests in its feature's `Tests`; a rule bug fix starts with a failing test.
- Comments explain why; keep existing timing and compatibility notes and move them with their code. Formatting follows `.editorconfig`.

## Docs, git and engine

- Update `README.md` for any behavior the player or mission author sees, and `docs/visual-catalog.md` for any new or changed look. Features agreed but not yet specified go into `docs/backlog.md`.
- `specifications/` holds only work still to be done. The pull request that lands the last of a specification's work deletes it, after moving what is recorded nowhere else: behavior to `README.md`, looks to the catalog, how a look is built to its `Art/<topic>/README.md`, later work to the backlog, and a rejected option, with its reason, to where someone would try it again. Git history keeps the rest.
- One branch and pull request per topic, never a commit to master. For agent work, name the branch `<agent>/<topic>` using the agent's name as the prefix, such as `claude/<topic>` or `codex/<topic>`. A specification lands in its own pull request before its implementation. Commit titles are imperative, without a closing period; pull requests are squash-merged.
- Unity `7000.0.0b2`. Change the editor or packages only for a named need, in its own change, which also rechecks the editor notes (`docs/unity-tool-workarounds.md` > Rechecking). Binary assets go through Git LFS (`.gitattributes`).
- A new trap in driving the editor goes into `docs/unity-tool-workarounds.md` (or `docs/agent-unity-automation.md` if it is about Squadra) in the pull request that ran into it, not into an agent's private notes.

## Verification

No hosted CI. Run what covers the change; run everything for a larger one. Master is kept green, so a failure on your branch is yours to explain unless it also fails on master.

In a worktree the open editor does not see, the scripts in `Checks` do the checking. They never touch an open editor, and say what failed:

- **Rules only:** `dotnet test Checks/RuleTests`, in seconds and without Unity, while working on rules. It does not replace the next one.
- **Tests, compile and format:** `python Checks/check.py tests --restore` runs all Edit Mode tests in a headless editor, and the format check. In the checkout the editor has open: `unity command test run -- --mode editor`, or Test Runner > EditMode > Run All; check the Console for runtime and editor errors; and `dotnet format whitespace --folder Assets/Squadra --verify-no-changes` (drop the flag to fix).
- **Every scene starts:** `python Checks/check.py scenes --restore` plays each scene for a few seconds in a headless editor, reports errors, exceptions and missing scripts, and saves pictures to `Logs/Checks/scenes`: look at them. It presses nothing, so it does not replace playing a scene the change affects.
- **Presentation/UI** (not covered by tests): play the affected scenes, `MainMenu/Scenes/MainMenu.unity`, `Match/Scenes/Mission.unity`, `MissionEditor/Scenes/MissionEditor.unity` (open `Sandbox/Scenes/Sandbox.unity` for a change to how the battlefield is drawn, and `Showcase/Scenes/Showcase.unity` for a change to the Showcase, the side panel or a close-up model), and check missing scripts and lost serialized values after moves.
- **Builders:** run the changed builder's **Squadra** menu item; restore generated assets you didn't mean to change.
- **Driving the editor:** [`docs/agent-unity-automation.md`](docs/agent-unity-automation.md) for this project (methods to drive, comparable runs, side effects to restore), [`docs/unity-tool-workarounds.md`](docs/unity-tool-workarounds.md) for gaps in the tools and the editor.

**Handover** (also the pull request description): report what ran and what it showed, which scenes were played, and what was not verified. Never present a failing or skipped check as passed. For refactors, also say what was hard to maintain and who owns what now.
