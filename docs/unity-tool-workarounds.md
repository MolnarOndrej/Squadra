# Unity tool workarounds

Gaps in the tools agents use to drive the Unity editor, and in the editor itself, with the way around each. None of this is specific to Squadra: it is here only because the tools do not handle it yet. What is specific to Squadra is in [Driving the Unity editor from an agent](agent-unity-automation.md). Both pages are kept current by [Rechecking](#rechecking).

Seen with:

| Tool | Version |
| --- | --- |
| Unity editor | `7000.0.0b2` |
| `unity` CLI | `1.4.0` |
| Pipeline package (`com.unity.pipeline`), which the CLI and unity-editor-mcp talk to | `1.0.1` |
| unity-mcp (the `Unity_*` tools, from `com.unity.ai.assistant`) | `2.23.0-pre.1` |

Last full recheck: 2026-12-21 (Windows, Unity 7 beta 2). The CLI and the AI Assistant MCP relay were tested separately. The two CLI timeouts, the post-compile test failure, a mid-session MCP disconnect and Win32 error 1224 did not recur.

Every entry ends with how it is rechecked:

- **Check:** a short test; if it still shows the problem, the entry stays. **Seen** is the last date a check or real work showed it.
- **Intermittent:** no reliable test; note whether it showed up during the recheck.
- **Rare:** needs a setup a recheck cannot make; keep it until Unity's release notes name the fix.
- **By design:** how Unity is meant to work; only the names are rechecked.

Command names can change with the Pipeline package: `unity command --query <term>` lists the current ones.

## The `unity` CLI

Running C# in the editor: a Roslyn script that `return`s a string, in a file of its own. Pass `--project-path` whenever the shell is not in the project root, and `--timeout 580` for long work such as a build:

```
unity command script eval --project-path <project root> -- --file <scratchpad>/check.cs
```

A string returned by `script eval` goes to stdout. Keep stderr separate for CLI hints and diagnostics. `unity command --result-only script eval ...` returns the value as JSON. `unity recompile` picks up changed files. Check `unity command script recompile_status` for `failed` and `compilationFailed` before testing. `unity command test run --mode editor` prints a row per test without totals. For totals, use `unity command test run --mode editor --async-tests true` and poll `unity command test status --detail failures` until it completes. `test status` can report `no_tests` after a synchronous run.

`unity command console status --format json` includes both the captured counts and, once seeded, `groundTruth` from the Editor. The capture can retain entries that the visible Console has cleared. Use `console get --level warn` to inspect messages. See [Modal dialogs](#modal-dialogs) if a command reports a blocked editor.

- **A completed profiling script can coincide with two Pipeline Console errors.** On Windows, a failed response to `GET /api/commands` was followed by “This operation cannot be performed after the response has been submitted” in `BasePipelineServer`. Check the stack and command result before repeating a long run. Both the script’s return value and the expected 720 timing rows were present during the Dart hull comparison. Seen 2026-12-23.
- **A synchronous Edit Mode run can return before the Test Runner restores the scene.** Starting Play Mode immediately can interrupt `RestoreSceneSetupTask` with "This cannot be used during play mode" and leave an empty scene. Before starting Play Mode, check that `SceneManager.GetActiveScene().path` has returned to the original path and the expected root objects are present. If interrupted, stop Play Mode, reopen the original scene and rerun the tests.
  Intermittent. Seen 2026-12-22 on Windows after a full run.
- **Only a `.cs` file is accepted.**
  Check: eval the same script saved as `.txt`; "File must have a .cs extension" = still true. Seen 2026-12-21.
- **Single calls time out at about 50 s for no visible reason.** Wrap an eval or capture in `timeout 60` and run it again.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **A call can hang past its own timeout** while the editor is fine. Stop it and run it again with the output redirected to a file.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **The editor can take time to settle after a restart.** Wait for `unity status --until-ready --project-path <root>` before compiling or testing. `unity open . --until-ready` reopens a closed project.
  Intermittent. Seen 2026-12-21 during the upgrade import. The CLI reported `starting` while packages and assets loaded.
- **The editor can clear the project's `Temp/` directory on restart.** Keep eval scripts and result files that must survive a restart in a scratch directory such as the gitignored `Logs/`.
  Seen 2026-12-03: an eval could no longer find its script in `Temp/` after the editor restarted. The same check ran from `Logs/`.
- **`unity command test run -- --mode editor` right after a recompile can fail once** with "Editor closed the connection" or "No Pipeline instance found". Wait for the recompile status to report completion. If a reload interrupts the synchronous test result, use `unity command test run -- --mode editor --async-tests true` and poll `unity command test status`.
  Intermittent; a run right after a recompile passed in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **Starting Play Mode while an asynchronous Edit Mode run is finishing can interrupt scene restoration.** Wait for `unity command test status -- --detail failures` to report `completed` before entering play. If the Console shows `RestoreSceneSetupTask` throwing “This cannot be used during play mode”, stop play, reopen the intended scene and rerun the tests. The totals alone can still show every test passing.
  Seen 2026-12-23. During a domain reload the Pipeline server also logged a disposed `HttpRequestQueueV2Handle` for a command sent while the editor was compiling. Wait for `script recompile_status` to report completion before starting play.
- **`capture game_view` defaults to 1280×720.** Set `--width 1920 --height 1080` to capture a 1920×1080 Game view at full resolution, including UI Toolkit. Match the Game view aspect ratio to avoid stretching.
- **`capture game_view` enlarges instead of rendering larger.** Asked for 3840×2160 from a 1920×1080 Game view, it returned a picture of that size in which every pixel was an exact 2×2 copy (seen 2026-12-25). For a true 4K picture, set the Game view itself to 3840×2160 (add a fixed size through `UnityEditor.GameViewSizes` by reflection, and remove it afterwards), then use `ScreenCapture.CaptureScreenshot`; `Camera.main.pixelWidth` says what was really rendered.
  Check: compare the PNG dimensions with and without explicit dimensions at a 1920×1080 Game view. Seen 2026-12-21.
- **`capture game_view` misses meshes drawn for one camera.** It renders through a camera of its own, so `Graphics.RenderMesh` and its relatives with `RenderParams.camera` set are not in the picture, though the player sees them. Use `ScreenCapture.CaptureScreenshot(<path>)` from an eval in Play Mode, which writes the frame as shown, or leave `camera` unset.
  Check: draw a mesh each frame with `RenderParams.camera = Camera.main` and compare both pictures. Seen 2026-12-23 with the outline of the base's places.
- **The Game view can have focus inside a background editor.** Check `UnityEditorInternal.InternalEditorUtility.isApplicationActive` for the editor and `Application.isFocused` for the game. With `editor.playmode start` the game ran in the background. The editor stayed inactive while the game reported focus.
  Check: log both flags before and after starting Play Mode with another application in front. Seen 2026-12-21.
- **A simulated key press can be too short for navigation.** In MainMenu, `unity command runtime simulate_key --key DownArrow` left focus unchanged. Send `--action down` and `--action up` on separate frames. Always release the key.
  Check: compare `root.focusController.focusedElement` before and after each method. Only the separate calls moved focus. Seen 2026-12-21.

## unity-mcp

- **It can disconnect mid-session.** The `unity` CLI drives the same editor; switch to it.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **MCP discovery can fail during compilation and reload.** If the relay reports “Unity not detected (no fresh discovery files found)”, check `Logs/Editor.log` and retry after compilation.
  Check: call a `Unity_*` tool while the editor compiles a changed script. On 2026-12-21 `Unity_RunCommand` issued during the compile returned successfully after a delay. The exact reload interval was inconclusive. Last failure seen 2026-11.
- **`RunCommand` refuses `using System.Reflection`,** so no `BindingFlags` or non-public members; plain `Type.GetMethods()` is allowed. A CLI `script eval` allows reflection.
  Check: a `RunCommand` with `using System.Reflection;`; "unauthorized namespaces" = still true. Seen 2026-12-21.
- **`Unity_Camera_Capture` can omit UI Toolkit overlays.** In Edit Mode it captured only the background. In Play Mode the default capture failed with “Scene view is null”. Use `unity command capture game_view` for the player’s view.
  Check: capture in and out of play mode on MainMenu; an error, or a picture without the menu buttons = still true. Seen 2026-12-21.
- **Edit Mode tests from `RunCommand`:** `UnityEditor.TestTools.TestRunner.Api.TestRunnerApi` with an `ICallbacks` class and `ExecutionSettings.runSynchronously = true`; the results are there when `Execute` returns.
  Check: run a single fixture and inspect the callback results before `Execute` returns. Seen 2026-12-21 with all 33 `ViewFitTests` passing.

## The editor

What Unity does that a driving tool could absorb but does not yet.

- **Safe Mode can retain a removed package’s analyzer.** After removing a package, the running editor still reported CS0006 for its source generator although the regenerated `*.Analyzers.gen.props` files no longer referenced it. Reopen the project if a clean import succeeds and the open editor alone still reports the missing DLL. Read the project’s `Logs/Editor.log` when `unity status` can’t name the errors. Pipeline commands are unavailable in Safe Mode.
  Rare. Seen 2026-12-21 after removing AI Inference and Visual Scripting.

- **Files that never compile.** A new script or asmdef can receive a `.meta` without entering compilation. Check `CompilationPipeline.GetProjects(ProjectTarget.Editor)` and each project’s `sourceFileRelativePaths`. Unity 6 omitted new files during a long initial refresh and later omitted `MainMenu/QuickPlayMap.cs` in an ordinary session. A forced reimport failed. Moving the affected files and their `.meta` files out of `Assets`, refreshing, moving them back and refreshing again worked.
  Rare. Seen 2026-12-04.
- **A deleted script stays in the compile's source list.** After `MainMenu/MenuScenery.cs` was deleted (with `git rm`, the editor open), every compile failed with CS2001 "Source file ... could not be found", so the editor kept running the old code without saying so unless the Console is read. The Unity 6 compiler still listed the file, and refreshing, adding another script or a clean recompile did not help. What worked: put the file and its `.meta` back, refresh and let it compile, delete them again, refresh.
  Rare. Seen 2026-12-04.
- **A theme's `@import` of a style sheet that is new in the same refresh can resolve to nothing.** `MenuTheme.tss` imported the new `MenuLook.uss`, the import was stored as null with no error, and every color the menus took from it came out as black and transparent, so the menus went invisible. A forced reimport of the importing sheet (`AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate)`) fixed it. After adding a sheet a theme imports, check the theme's `imports` (reflection on `StyleSheet`) or play and look.
  Rare. Seen 2026-12.
- **A forced reimport of a UXML in Play Mode rebuilds its document's tree,** and what the scene's scripts registered on the old tree in `Start` is gone: the menu draws but its buttons, navigation and `DisabledPress` no longer answer. Style sheets reimport in Play Mode without that. Restart Play Mode after reimporting a layout.
  Check: in MainMenu play mode, `AssetDatabase.ImportAsset("Assets/Squadra/MainMenu/UI/MainMenu.uxml", ImportAssetOptions.ForceUpdate)`, then press Multi Player; no `disabled-press` class on it = still true. Seen 2026-12-21.

- **Real mouse clicks through desktop control** (the computer-use tools) reach UI Toolkit, since they bring the editor to the front, with three catches. The editor's window is filed under Unity Hub's app id (`UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub`), so access has to be asked for that too, and opening "Unity" brings up the Hub's window over the editor. The first press after Play Mode starts arrives at panel position (0, 0) unless the pointer has moved over the Game view first. And a click presses and releases within one frame, so a press look never renders: hold the button with a mouse down, a wait of about 0.1 s and a mouse up. Seen 2026-12-05.

- **Win32 error 1224** (file mapped by the importer) when overwriting an imported asset right after a reload: run the step again.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **A queued mouse state can stop arriving mid-session.** Check `Mouse.current.position` against the requested coordinates. Restart Play Mode and queue again if they differ. Background keyboard and pointer checks are in [Driving the game](agent-unity-automation.md#driving-the-game).
  Intermittent. Last seen 2026-11-30. On 2026-12-21 all ten simulated clicks arrived with the editor in the background.
- **Queued keys never reach the game while it has no focus.** With another application in front, `Application.isFocused` can stay false, or turn false again right after `GameView.Focus()`. A `KeyboardState` queued with `QueueStateEvent` then never shows in the game's own (`Dynamic`) input updates, even with `AllDeviceInputAlwaysGoesToGameView` and `BackgroundBehavior.IgnoreFocus` set while playing. So a camera that does not move looks like a bug in the game. Subscribe to `InputSystem.onAfterUpdate` and, when `InputState.currentUpdateType` is `Dynamic`, call `InputState.Change(Keyboard.current, new KeyboardState(<keys>))` every update; unsubscribe at the end.
  Check: in Mission, with another application in front, queue `Key.D` and count the `Dynamic` updates in which `Keyboard.current.dKey.isPressed`; 0 = still true. Seen 2026-12-28; the same queued keys had arrived earlier that day.
- **UI Toolkit `generateVisualContent` only runs when a frame is rendered,** so a loop in one eval that changes the view many times paints only the last state. Per state: one eval, then a capture.
  Check: in one eval, add an element whose `generateVisualContent` counts calls and `MarkDirtyRepaint` it three times; 0 calls at return and 1 by the next eval = still true. Seen 2026-12-21.
- **TextMeshPro text set from code in Edit Mode** has no vertices until a render rebuilds it: call `ForceMeshUpdate(true, true)` on each label before a capture.
  Check: change an active `Fleet Count` in Sandbox. Its mesh had zero vertices before `ForceMeshUpdate(true, true)` and a populated mesh afterwards. An inactive template stayed empty. Seen 2026-12-21.
- **An asset reference taken before `EditorSceneManager.NewScene`** goes stale in editor code (the new scene unloads unused assets), and assigning it afterwards silently stores null: load the asset again by path after the new scene. `EditorUtility.SetDirty` a ScriptableObject changed through `SerializedObject` before `AssetDatabase.SaveAssets`, or it is not written.
  Check: in an eval, load `FleetStyle.asset`, call `NewScene`, test the reference for null. Seen 2026-12-21.
- **A shader drawn for the first time shows as flat cyan** until its compile in the background finishes, so a capture right after opening a scene or importing a shader can catch the placeholder. Call `ShaderUtil.CompilePass(material, 0, true)` for the material first, or capture again a moment later.
  Check: change a shader, open a scene that uses it and capture the Game view at once; cyan in place of the material = still true. Seen 2026-12-21.
- **A scene started directly in Play Mode can have about a third of its ambient light.** With gradient (Trilight) ambient, `RenderSettings.ambientProbe` of the Base of Operations came out 0.32 times as bright when Play Mode started in that scene as when it was loaded from the main menu. Judge such a scene's light, and take its pictures, after entering it from another scene.
  Check: start Play Mode in `HomeBase.unity` and evaluate `RenderSettings.ambientProbe` upward, then load `MainMenu`, load `HomeBase` again and compare; different values = still true. Seen 2026-12-25.

### Headless (`-batchmode`)

`Assets/Squadra/SceneBuilding/Editor/SceneSmokeCheck.cs` has the code for each.

- **The game is laid out for a 640×480 screen.** `Screen.SetResolution`, `-screen-width` and `-screen-height` change nothing. A `GameView` that is created but never shown, with its internal `targetSize` set, sizes the UI, and a camera drawing into a render texture takes that texture's aspect. That `GameView` logs a NullReferenceException from `OnPlayModeStateChanged` each time Play Mode starts or stops.
  Check: log `Handles.GetMainGameViewSize()` in a `-batchmode` run started with `-screen-width 1920 -screen-height 1080`; 640×480 = still true. Seen 2026-12-21.
- **`Camera.Render` leaves out the UI,** which URP draws only to a screen. Call `ScriptableRenderContext.DrawUIOverlay` from `RenderPipelineManager.endContextRendering`; from `endCameraRendering`, stacked cameras draw over it.
  Check: render MainMenu's camera into a texture in a `-batchmode` run; no menu buttons = still true. Seen 2026-12-21.
- **Editor preferences are shared with the editor the user has open.** `EditorUtility.audioMasterMute = true` in a headless run stayed on as the user's saved preference. Mute with `AudioListener.volume` in Play Mode, and set nothing that `EditorPrefs` keeps.
  By design.

### Modal dialogs

A modal dialog blocks the editor until it is answered. A `unity command` then answers with the dialog's text and buttons, and runs nothing.

- **"Scene modified externally: Reload / Ignore"** appears when an open scene's file is replaced on disk, for example by `git checkout`. Open an empty scene first (`EditorSceneManager.NewScene`), change the file, then open the scene again. Close a scene the same way before editing its YAML on disk.
  Check: open a scratch scene, change its file on disk, refresh; the dialog = still true (the refreshing eval itself returns first). Seen 2026-12-21.
- **`EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()` opens a save dialog** when the open scene is dirty, also right after an eval that edited and saved, since the undo flush marks it dirty again. Save the scene first.
  By design.
- **Clicking a dialog away** when one is already up: a PowerShell script that `EnumWindows` for the Unity process, finds class `#32770`, then the child `Button` with the wanted text (strip `&`), and sends it `BM_CLICK` (`0x00F5`) with `SendMessage`. Worked in the 2026-11-30 and 2026-12-01 rechecks.
  By design (a technique, kept while the dialogs above exist).

## By design

How Unity, UI Toolkit and .NET work. Only the names are rechecked.

- **In Unity 7, `Object.GetInstanceID()` is a compile error** (use `GetEntityId()`, which returns an `EntityId`), and `Object.FindFirstObjectByType` is obsolete (use `FindAnyObjectByType`).
- **Never run Edit Mode tests in play mode,** and never start play mode during a run: the runner swaps in an empty scene, the Game view goes blank, and it logs "This cannot be used during play mode".
- **Reimporting a `.uxml` in Play Mode** can rebuild the `UIDocument` tree and invalidate cached elements. A style-only change can leave the tree intact.
- **`ScreenCapture.CaptureScreenshot`** writes at the end of the frame: read the file in a later step.
- **`PlayModeWindow.SetCustomRenderingResolution`** leaves a named custom size in the user's Game view list; tell the user if you used it.
- **A ScriptableObject field set through `SerializedObject` to an in-memory Mesh or Material** (never saved as an asset) silently stays null. `AssetDatabase.CreateAsset` it under a scratch folder in `Assets` and delete the folder afterwards.
- **Saving, or closing the editor, writes ScriptableObjects and materials edited in memory** to disk. Put the values back, `AssetDatabase.SaveAssetIfDirty` the asset, and check `git diff`. Entering Play Mode writes nothing by itself, but a package can save the whole project then: the Microsoft GDK package did at every start, and left an empty `Assets/Resources` behind, until it was removed on 2026-12-28.
- **UI Toolkit events sent from code** (`PointerEnterEvent`, `PointerMoveEvent`, `PointerDownEvent.GetPooled(Event)`, `NavigationMoveEvent`, `NavigationSubmitEvent`) need `e.target = element` before `element.SendEvent(e)`; without it pointer events throw a NullReferenceException in `PreDispatch`.
- **A synthetic pointer move can make the panel send a second, real enter,** so hover counts may read double.
- **`PointerEnterEvent` trickles down and does not bubble,** so a root `TrickleDown` listener sees every enter. Propagation flags can be read by reflection on `EventBase` (`propagation`, `tricklesDown`, `bubbles`).
- **The Input System's UI navigation repeat uses scaled game time.** `InputSystemProvider` sends the first move when the key is pressed, then waits for `Time.timeAsRational` to advance. To reproduce, hold Right on a native UI Toolkit slider at `Time.timeScale = 0`: it changes once. The shared Settings sliders use their own repeat timer on unscaled time and let UI Toolkit apply each step.
- **`PointerCaptureHelper.GetCapturingElement(panel, id)`** (not `panel.GetCapturingElement`) shows a stuck pointer capture.
- **`VisualElement.GetClasses()` order** is not the order the classes were added, and differs between editor sessions: sort before comparing across sessions.
- **A template's children are matched against the template's own container, not where they are shown.** With `content-container` in a UXML template, the children that an instance adds are drawn inside the content container, but a selector's parent and ancestors are matched along the instance's logical parent, the `TemplateContainer`. So `.side-panel .switch` never matched a switch added to a side panel; scope such a rule by a class on the `TemplateContainer` (`.side-panel-frame .switch`). Style variables still inherit through the drawn hierarchy.
- **A border radius larger than half an element's height draws an ellipse,** not a pill: corners do not clamp to a common size as in CSS. A pill sets its radius to half its own height.
- **A queued mouse scroll is not normalized.** Real wheel events reach `Mouse.scroll` as ±1 per notch (the native runtime normalizes them, `InputSettings.scrollDeltaBehavior`), but a `MouseState.scroll` queued with `QueueStateEvent` arrives as given: queue 1 for one notch, not 120.
- **The mouse position reads (0, 0) until the mouse first moves** in a fresh play session, which is the bottom-left corner of the Game view, not "unknown".
- **An eval runs in the user's culture:** `float.Parse("0.3")` throws a FormatException where the decimal sign is a comma. Parse and format numbers in an eval with `CultureInfo.InvariantCulture`.
- **URP's Lit sets `_EMISSION` from the material's `globalIlluminationFlags`** (`RealtimeDirectEmission`) whenever it checks the material, so a keyword switched on from code without that flag is gone again, also in the saved `.mat`. A glowing material made in code sets the flag and an emission color.
- **An overlay camera ignores its own Opaque Texture setting,** so a shader on it that reads `_CameraOpaqueTexture` doesn't get what that camera has drawn. A `ScriptableRenderPass` with `ConfigureInput(Color | Depth)`, enqueued on that camera in `beginCameraRendering`, makes URP copy both (`WarpPicture.cs`).
- **An editor script can encode a film with sound:** `UnityEditor.Media.MediaEncoder` writes H.264 with an audio track, with no other program installed (`Art/Warp/EncodeFilms.cs`).
- **A material keeps the values it was saved with** when its shader's default for a property changes: change the `.mat` too (its `m_Floats`, `m_Colors`), or the new default never shows.

## Rechecking

Run a recheck when Unity, the `unity` CLI or a package in the table above changes (the pull request that upgrades it does this), or when asked: "recheck the Unity notes", or `/recheck-unity-notes` in Claude Code. It covers this page and [Driving the Unity editor from an agent](agent-unity-automation.md).

1. **Versions.** Read `ProjectSettings/ProjectVersion.txt`, `unity --version` and `Packages/manifest.json` (`com.unity.pipeline`, `com.unity.ai.assistant`) and compare them with the table above.
2. **Quick pass, always, no editor.** Check that every type, member, file, path, menu item, scene and PlayerPrefs key both pages name still exists: search the repository, and `Library/PackageCache` for package sources. Fix renames; delete entries whose subject is gone.
3. **Full pass, only when a version changed or it was asked for.** Ask the user first: it drives their open editor (play mode, captures, scratch scenes and assets) and takes a while. Make sure no other session is using the editor, have the user save their open scenes, and save `git status --porcelain` of the checkout the editor has open before starting. Then:
   - Run every **Check**. For background checks, verify the editor’s foreground state again after starting Play Mode. Still happens: set **Seen** to today. Fixed: delete the entry, and its mentions in the other page. Behaves differently: rewrite the entry and its check. Could not run or inconclusive: leave it and say why, in the entry and the handover.
   - **Intermittent** entries: set **Seen** if one showed up anywhere during the recheck. Delete one when no full recheck has seen it for six months, or the release notes name the fix.
   - **Rare** entries: keep unless the release notes name the fix. **By design** entries: not run.
   - Compare what the full pass changed on disk with the restore table in [Driving the Unity editor from an agent](agent-unity-automation.md#restoring-side-effects): add rows for files it changed that the table lacks. Do not remove a row only because the recheck did not trigger it.
4. **Clean up.** Restore side effects by that table, delete scratch folders, leave play mode, reopen the scene that was open, and compare `git status --porcelain` with the saved one.
5. **Record.** Update the version table and, for a full pass, the "Last full recheck" date. Use the upgrade branch for an upgrade or `<agent>/recheck-unity-notes` for a standalone pass, following `AGENTS.md`. Commit the changes and list each entry as kept, updated, deleted or not run in the pull request. Explain any skipped checks.
