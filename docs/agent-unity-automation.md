# Driving the Unity editor from an agent

How agents (Claude, Codex or any other) check their work in the Squadra editor without a person at the controls: which of the game's methods to drive, how to make runs comparable, what the project's builds and scripts leave behind and how to put it back. [AGENTS.md](../AGENTS.md) says what to verify and how to hand over; this page says how to do it in this project. The gaps in the tools and the editor themselves (timeouts, reloads, input while the editor is not in front, modal dialogs) are in [Unity tool workarounds](unity-tool-workarounds.md), to be dropped as the tools are fixed.

Use the `unity` CLI (`unity command script eval -- --file <script>.cs`) for most of this. The type, method and file names here were checked against the repository on 2026-12-21; the editor behavior was observed while working. A [recheck](unity-tool-workarounds.md#rechecking) checks the names on this page too; when following it shows something here is wrong, fix the page in the same pull request.

## Working with the user

- **The editor is open on the user's desktop,** usually not in front. Agent worktrees are not the project it has open: pass `--project-path` with the checkout the editor has open, and expect it to see that checkout's files, not the worktree's.
- **A worktree can have an editor of its own,** headless, while the user's stays open on the main checkout: `Unity.exe -batchmode -projectPath <worktree> -logFile <log> -executeMethod <Type.Method>`, or `-runTests -testPlatform EditMode -testResults <xml>`. Only one editor at a time per worktree. The first start imports everything (about five minutes on 2026-12-21); later ones take 15 to 60 seconds.
- **Say what is running before a long wait.** The user stops tool calls that go quiet; keep play checks short.

## Compile

- **Compile with Unity 7.** Run `unity recompile` against the open editor. Once Unity has generated the solution and restored the SDK packages, `dotnet build Squadra.slnx --no-restore` also works. It took two minutes for the full solution during the 2026-12-21 check. Unity generates the `.gen.csproj` and `.Analyzers.gen.props` files, a `global.json` with the SDK versions and a `NuGet.config` pointing into the local editor installation. Let the editor regenerate them on each machine.
- **Unused usings:** add `dotnet_diagnostic.IDE0005.severity = warning` to the root `.editorconfig` for the run only, and build with `-p:GenerateDocumentationFile=true -p:EnforceCodeStyleInBuild=true --no-incremental`. Do not commit the line.

## Tests

- **Rules without Unity.** The rule assemblies have no engine references, so `dotnet test Checks/RuleTests` compiles their sources and tests with NuGet NUnit 3.14 and runs them in seconds, even while presentation code does not compile (`--filter <name>` runs some of them). It compiles everything into one assembly, so a reference the `.asmdef` files forbid passes here and fails in Unity, and it leaves out `Conventions/Tests`, which needs Unity. A rules folder not named `Rules` is added to `RuleTests.csproj` by hand. Unity's Test Runner remains the check that counts.
- **All Edit Mode tests in a worktree:** `python Checks/check.py tests --restore` (about half a minute once the worktree is imported).
- **Presentation code** (Assembly-CSharp) cannot be reached from the Edit Mode test assemblies. An eval harness can: build a `Match`, put a `FleetLayer` on a temporary GameObject, wire the match events to it and step both.
- **Mission numbers.** `MissionNumbers.Format` uses invariant round-trip formatting. Test the value after parsing. The Unity 7 editor uses .NET 10 and printed `0.3333333333333333` for one third.

## Play-mode checks

### Every scene, headless

`python Checks/check.py scenes --restore` plays every scene under `Assets/Squadra` for three seconds in a headless editor (`SceneSmokeCheck`), in under a minute once the worktree is imported. It fails on errors, exceptions and missing scripts, lists warnings, and saves a 1920×1080 picture of each scene with its UI to `Logs/Checks/scenes`.

- **`--restore`** puts back the tracked files Unity rewrote that were unchanged before the run, so don't edit the worktree meanwhile. Without it they are only listed, as are new files and files that were already changed.
- **From a cold shader cache a picture can be wrong,** such as the Mission Editor without its text. The script says when the cache was cold: run it again.
- **Left out:** the `SearchDatabase` ArgumentOutOfRangeException that Unity's own search index throws while a headless editor starts.

### Starting

- **Play mode keeps running in the background:** `GameSettings` sets `Application.runInBackground` before the first scene loads, and the Player Setting is on.
- **A Mission-scene run on a custom layout:** put the mission JSON in a scratch folder under `Assets`, set `GameController.standaloneMission` through a `SerializedObject` without saving the scene (it is used when `CampaignSession.ActiveMissionId` is null), then start play mode. Delete the scratch folder afterwards.
- **Throw away the first picture from a cold shader cache.** The first play run in a new worktree, or after `Library/ShaderCache` was cleared, drew Dodge Practice's star as a soft blob in place of its spikes; every later run drew it right. Compare looks only from the second run on.

### Driving the game

For deterministic checks, call the game's methods directly. To test input itself, use the Game view in Play Mode and check that `Time.frameCount` advances between calls.

- **Keyboard.** For navigation, send `unity command runtime simulate_key --key DownArrow --action down`, then `--action up` on a later frame. A single `press` left focus unchanged. Queuing `new KeyboardState(Key.Escape)` and then an empty state with `InputSystem.QueueStateEvent` closed Settings in the background.
- **Pointer.** Use `unity command runtime simulate_pointer --x <x> --y <y> --action click --button left`. For an element center in panel coordinates, scale by `Screen.width / root.panel.visualTree.worldBound.width` and subtract the scaled y from `Screen.height`. In MainMenu, a root `PointerDownEvent` listener registered with `TrickleDown.TrickleDown` received ten of ten clicks on Multi Player while the editor was in the background. Use `down` and `up` separately to inspect a held press.
- **Focus.** Both checks ran with `UnityEditorInternal.InternalEditorUtility.isApplicationActive` false and `Application.isFocused` true. Recheck both before interpreting a failed input test.

| What | Call |
| --- | --- |
| A click on a world in a mission | `GameController.Click(index)` |
| Restart the mission | `GameController.Restart()` |
| Launch for another side | `game.Match.TryLaunch(Faction.Red, ...)` |
| Esc in the pause menu or the Mission Editor | `PauseMenu.PressEscape()`, `MissionEditorView.PressEscape()` |
| Back in a menu | `MainMenu.Back()`, `PauseMenu.Back()` |
| Pointer on the Mission Editor map | `MissionCanvas.PointerPress/PointerDrag/PointerRelease` |
| A menu button | send it a `NavigationSubmitEvent` (with `e.target` set) |
| Zoom, Home, the end-of-mission ease | `CameraRig.Lens.Zoom(steps)`, `.ShowWholeMap()`, `.Lock()` |
| A Showcase preset, model or flight | `Showcase.ShowView(view)`, `.ShowModel(index)`, `.SetFlying(bool)`; use `.SetBurning(bool)` or `.Fire(new DartThrust(lift, roll, pitch))` with flight off. Read `.Drive.Thrust` for current output. Paint, charge and points are available through `.Paint`, `.Charge` and `.Points`. See `Art/Darts/ReviewFlight.cs` for timed captures. |
| A place at the base, the way in and the way back | `HomeBaseScreen.Highlight(index)`, `.Enter(index)` (the flight takes just under a second, then `.MapOpen` or the place's scene), `.Back()`; the last two are ignored until `.TakesInput`, which is false on the way in and on the way back until the titles are in view. The index is the place's position in `HomeBase/Places.asset` |
| The base up close, and back | `HomeBaseCamera.StandAt(from, at)`, `.FlyBack()`; `HomeBaseScreen` must not be flying in |
| A moment of a shuttle's round | set the private `BaseShuttle.clock` (seconds into its round) by reflection |
| The Showcase camera at an angle and zoom | `ShowcaseCamera.Show(view, height)`; its drag and wheel only with queued mouse input, as the battlefield camera's |
| A move in Dodge Practice | `DodgePracticeRun.Run.Press(DodgeKey.W)`, then `.Release(DodgeKey.W)` the next frame; a threat's last call is `Incoming.LastCallOpens` to `LastCallCloses` in `Run.InFlight`, and `Incoming.EscapedBy(manoeuvre)` says which moves dodge it |
| Dodge Practice again without its five-minute wait | `DodgeSession.Grounding.Begin(0d, 0d)`, or leave Play Mode; the end panel's own countdown sees it on the next frame |

- Menu hover cues are counted in `MenuAudio.HoverCount`; a synthetic pointer move can count twice.
- **The Showcase:** `ShowView` keeps the model's paint. `ShowModel` carries it between paintable models and falls back to the palette's blue when there was no paint control. The wheel zooms in no closer than the model's closest view × 0.15 (for the Dart a view height of about 0.30): judge a close-up model's flaws there, since a capture nearer than that shows what the player can't see. A point of the Dart from `build_dart.py` at (x, y, z) is at (x, y, −z) in its hull's local space.
- **After a script reload in Showcase Play Mode**, the first model returns at the top preset with its default paint, engine off and no charge. Reapply the desired settings before a capture. To check recovery, start flight, add a temporary C# script and refresh, then delete the script and refresh again. After each reload, check for one model, one set of controls and no Console errors. Turn flight back on from the panel and verify that the model moves.
- **The camera's keys, drag and edges** need device input. `CameraControls` sets the lens's steering and ends a drag every frame from the real devices, so calling `Lens.Steer` or `Lens.BeginDrag` from an eval is undone at once. A queued `MouseState` needs a non-zero `delta`: the camera ignores the window's edges until the mouse has moved. The left button both pans and gives orders: queue a press, positions further apart than the drag threshold and a release for a drag; a press and a release at the same place for a click (`GameController.Click(index)` still gives one directly). In the Sandbox, select a world (`SandboxRun.Select`) before focusing the panel's Darts field: its section is hidden until then.
- UI Toolkit's Navigate input comes from the project-wide actions (`Assets/Settings/InputSystem_Actions.inputactions`, "UI/Navigate", which also binds WASD). How they reach UI Toolkit is in the Input System package source, `InputSystem/Runtime/Plugins/InputForUI/InputSystemProvider.cs` under `Library/PackageCache/com.unity.inputsystem*`.

### Timed checks

Separate tool calls take seconds each, too slow to catch a moment of a battle. From one eval, register an `EditorApplication.update` callback that holds a list of steps (a condition on `game.Match.Elapsed` or on state, an action such as `game.Click(i)`, a `ScreenCapture.CaptureScreenshot`), then call `game.Restart()`. The callback survives the scene reload, so the steps run from t = 0 with frame accuracy; append state to a log file and wait for a DONE line.

- The callback must ignore the match being torn down (`if (game.Match == first) return;`) and find `GameController` and `FleetLayer` again on every tick; otherwise its first step acts on the old match and logs a MissingReferenceException from `DartSwarm`.
- `Time.timeScale` slows or speeds a match for such a run; set it back to 1. With a raised time scale and slow successive evals, match time runs far ahead between calls: condition on state, not on elapsed time.
- **Dodge Practice runs on `Time.unscaledDeltaTime`.** `Time.captureDeltaTime` does not fix that step. To freeze or step the drill, disable `DodgePracticeRun` temporarily and follow its `Update` in order. Advance `Run`, show `Stage` and the drones, then advance the scenery, orbit and traffic. Update `Stage.WorldPace` and `Stage.Rush`, flow the effects, show the grade, flow the sounds and tick the HUD. Use reflection for the private fields and `SlowMotion()`. Hit-stop and the last call use `stopLeft` and `slowLeft` on real time. Pass zero for both real and simulated time to freeze the frame, and re-enable the component afterwards. A run ends once hits have used up the shield: advance `DodgeEnding` last to play that out, or set `Run.Tuning.BoltDrain` and `BarDrain` to 0 for a drill that goes on.
- For menus, a scheduled script (`root.schedule.Execute(...).StartingIn(t)`, 250 ms apart) that sends UI events and logs focus, `MenuAudio.HoverCount` and the mode per step does the same.

### Before-and-after dumps

Presentation code has no tests. Evidence that a change preserved behavior: an eval that drives the scene through public methods and writes a text dump (UI Toolkit tree with classes and texts, match state, TMP texts, renderers on or off, dot counts) to a file, run before and after the change, then `diff`.

- For byte-identical runs of the Mission scene set `Time.captureDeltaTime = 1f / 60f` and `UnityEngine.Random.InitState(n)` before `game.Restart()`; shot and spark counts then match too. Set `captureDeltaTime` back to 0 afterwards.
- Sort each element's classes before diffing dumps from different editor sessions.
- Fleet dot positions follow `Time.time`, which `game.Restart()` does not reset: compare the order preview, Dart counts and colors.
- The standalone mission picks world surfaces at random on each play. Use node IDs such as `N1` to identify worlds across runs.

## Looks and the visual catalog

- `docs/visual-catalog/render-pictures.cs` (run as its header says) rewrites every catalog PNG. Keep the new or changed ones, restore the rest.
- A scratch copy with both `catalogPictures` and `comparison` false renders nothing; to render close-ups only, call `CloseUps(comparisonDir, ...)` directly.
- Renders are not exactly repeatable: catalog pictures differed from the committed ones by up to about 60 per channel with unchanged code, and two renders in one session by up to about 13. To judge a change, render the old and the new code back to back, not against the committed PNGs.
- PNGs are in Git LFS: `git show HEAD:<png>` gives the pointer text; pipe it through `git lfs smudge` for the image. Python may lack an imaging library; compare images in an eval with `Texture2D.LoadImage` and `GetPixels32` (an 8×8 texture means `LoadImage` failed).
- Render-cost timings in the editor (`Camera.Render` into a 1080p render texture plus a one-pixel `ReadPixels`, median of 120–150) varied by about ±0.3 ms between runs. Compare a look against a baseline with a parameter sweep (for example a `MaterialPropertyBlock` count), not one before/after pair.

## Builds

- **`BuildPipeline.BuildPlayer` from an eval works** (about a minute) but re-serializes project settings; see [Restoring side effects](#restoring-side-effects).
- **Checking a built game by itself:** `BuildPlayerOptions.extraScriptingDefines` with `ENABLE_RUNTIME_PIPELINE_DEV` does not put the Pipeline's server in the player, since the packages' define constraints don't see it. Rather than flip the project's toggle, build with a temporary script under `Assets` that walks the game from `[RuntimeInitializeOnLoadMethod]`, writes what it saw to a file and quits; delete it afterwards. Running the player changes its saved window size in the registry: export `HKCU\Software\DefaultCompany\Squadra` first and import it after.
- **The Mission Editor:** an eval that calls `Squadra.EditorTools.SquadraMissionEditorBuilder.BuildPlayer()` with `--timeout 580` writes `Builds/MissionEditor`. Start the exe from PowerShell, capture its window, then `CloseMainWindow()`; an untouched new mission closes without a question.
- **Looking at a built player** without capturing the desktop: PowerShell `PrintWindow(process.MainWindowHandle, hdc, 3)` into a bitmap captures just that window. Too early it returns a blank frame; wait about 25 s.
- **Checking a player without input:** run it with `-logFile <scratch path>`, grep the log for `Squadra:` errors, and `grep -la` for the text of bundled TextAssets in `<Product>_Data/sharedassets*.assets`.
- **Closing it:** `taskkill /IM <exe>` without `/F` sends a close request (useful to check quit handling); `/F` ends it.

## Scenes and builders

- **Rebuild Mission Scene can log a missing camera style while creating the camera.** The log comes from CameraRig.OnEnable on component creation. Check the saved camera rig for its style after the builder finishes wiring it.
- **Save the open scene before running a builder.** The Mission Editor and Sandbox builders ask to save a dirty scene, and that dialog blocks the eval.
- **Starting a builder's scene over:** open an empty scene (`EditorSceneManager.NewScene`) before deleting the scene asset. A deleted scene that is still open stays loaded and dirty, so the builder's save prompt blocks the eval.
- **Restoring a builder's scene** while it is open raises the editor's "modified externally" dialog: open an empty scene first (see [Modal dialogs](unity-tool-workarounds.md#modal-dialogs)).
- **Moving assets with the editor open:** open an empty scene, `git mv` each file or folder together with its `.meta`, then `AssetDatabase.Refresh()`. Unity creates the `.meta` of new folders; remove emptied folders and their `.meta` yourself. What else a move must update is in AGENTS.md (Path strings).

## Restoring side effects

Many steps change files that are not part of the work. Restore them before the handover, and check `git status` at the end.

| Step | What changes | What to do |
| --- | --- | --- |
| Unity 7 Play Mode or code reload | `ProjectSettings/Packages/com.unity.learn.iet-framework/Settings.json` may rewrite Boolean type names from `mscorlib` to `System.Private.CoreLib`. URP can add emission fields to `DodgePractice/Materials/Glow.mat` and `Visuals/Models/Dart/Materials/DartExhaust.mat`. | Compare against the pre-run files, including files already modified by the upgrade. Restore only incidental rewrites. |
| Any headless run (and probably any editor start) | `ProjectSettings/ProjectAuditorSettings.asset`: a trailing space after `SuppressedDiagnostics:` | Restore; `Checks/check.py --restore` does. |
| Scene save, or new glyphs drawn (in play mode, or by text set from code in Edit Mode) | `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset` (dynamic glyph atlas) | Restore it **once, at the very end**. Restoring it while more play runs are to come leaves glyphs missing from UI Toolkit text, or drawn oversized and jumbled over one another, until the editor restarts; a forced reimport of the asset does not help. |
| Scene save or `AssetDatabase.SaveAssets` | Unrelated TMP and layout fields, camera-dependent `m_LocalScale` values and newly serialized fields in the open scene; `ProjectSettings/ProjectSettings.asset` (`cloudServicesEnabled`) | Keep only the intended scene hunks; restore the rest. |
| `BuildPipeline.BuildPlayer`, the Mission Editor build | `Assets/Settings/DefaultVolumeProfile.asset`, `Assets/Settings/UniversalRP.asset`, `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/ProjectSettings.asset`, `GraphicsSettings.asset`, `MultiplayerManager.asset`, `UnityConnectSettings.asset` | Restore. |
| **Squadra > Rebuild Mission Scene** | Every object ID in `Match/Scenes/Mission.unity` | Restore the scene unless the builder changed. |
| Saving the Dodge Practice scene after a play run in it or a script reload (an eval's `SaveScene`, or a builder run) | The Practice Camera's `m_ClearFlags` in `DodgePractice/Scenes/DodgePractice.unity`, from 3 (depth) to 4 (nothing): the camera is a URP overlay camera, and after play mode or a domain reload its clear flags are Nothing in memory without the scene being marked dirty | Set `clearFlags` back to `Depth` in the same eval, just before saving, and check the diff for the line. Closing and reopening the scene is not enough if a recompile follows. |
| Entering play mode (the Microsoft GDK package writes `Assets/Resources/GDKEditionAutoGen` and removes only that subfolder when play mode ends) | Empty `Assets/Resources` and its `.meta` | Remove them only if this run created them and the folder is empty. |
| `render-pictures.cs` | Every PNG in `docs/visual-catalog` | Restore all but the new or changed looks. |
| Play tests | The real PlayerPrefs (volumes, `settings.audio.muteInBackground`) | Put the values back. |
| Entering play mode or saving after a style asset (`WorldStyle`, `OrderPreviewStyle`, `FleetStyle`), the Showcase's list (`Showcase/Models.asset`, such as a temporary second model) the Dart look (`Visuals/Models/Dart/DartLook.asset`, such as engine states tried out) or a material (such as `DartHull.mat`, values tried from an eval, which `git status` doesn't show until saved) was edited in memory | The asset, written mid-test | Put the values back, `AssetDatabase.SaveAssetIfDirty` it, check `git diff`. |
| **Squadra > Build Showcase Scene** on a project without the `Showcase` layer or the Universal renderer | `Assets/Settings/UniversalRP.asset` and `ProjectSettings/TagManager.asset` reserialized with fields of the current Unity beside the added renderer and layer | Keep only the renderer list entry and the layer line, unless the change is meant to add them. |
| Timed and dump runs | `Time.timeScale`, `Time.captureDeltaTime`, auto tick, a custom Game view size | Back to 1, 0 and the auto tick state it had; tell the user about the size. |
| Scratch assets | Scratch folders under `Assets` | Delete with their `.meta`. |

**Record `git status --porcelain` before the run.** Back up files already changed in the working tree that Unity may write. Compare their hashes afterwards because a second edit to a modified file leaves its status unchanged. Restore only the side effects of the run.

On Windows, keep a disk backup of an already-modified TMP font atlas before running a builder or Play Mode check. `File.WriteAllBytes` can fail with Win32 error 1224 while the Editor has the asset mapped. At the end of testing, a copy of the backup on the project drive can restore the atlas with `File.Replace`. Check the restored file's hash against the backup.
