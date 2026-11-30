# Driving the Unity editor from an agent

What agents (Claude, Codex or any other) have learned driving the Squadra editor without a person at the controls: through the `unity` command-line tool, which reaches the open editor through the Pipeline package, and through the unity-mcp tools. Each entry is a trap and the way around it. [AGENTS.md](../AGENTS.md) says what to verify and how to hand over; this guide says how to get it done in the editor.

Everything here was observed on Unity `6000.7.0b8` in November 2026, usually with the editor open on the user's desktop but not in front. The type, method and file names were checked against the repository when the guide was written; the editor behavior was not run again for it. Command names can change with the Pipeline package: `unity command --query <term>` lists the current ones.

## Talking to the editor

- **Prefer the `unity` CLI.** unity-mcp can drop out mid-session; the CLI drives the same editor. Run C# in the editor with a Roslyn script that `return`s a string:

  ```
  unity command script eval --project-path <project root> -- --file <scratchpad>/check.cs
  ```

  The file must end in `.cs`. Write it with a file tool: in the Bash tool, a heredoc (`<<'EOF'`) with an apostrophe anywhere in it fails with "unexpected EOF".
- **`--project-path`** is needed whenever the shell is not in the project root. A worktree is not the project the editor has open.
- **Timeouts.** A single eval or capture sometimes times out at about 50 s for no visible reason: wrap it in `timeout 60` and run it again. Now and then a call hangs past its own timeout while the editor is fine: stop it and run it again with the output redirected to a file. For long work such as a build pass `--timeout 580` to `unity command`.
- **Output.** `script eval` output often ends with a blank line, so `| tail -1` shows nothing; filter with `| grep result`. (`--result-only`, listed by `unity command --help`, was not tried.)
- **Say what is running.** The user stops long tool calls that go quiet. Say what is running before a long wait, and keep play checks short.
- **After an editor restart** `unity command` answers "still settling" for a while; wait before recompiling or testing. `unity open . --until-ready` reopens the project when the editor was closed.
- **unity-mcp `RunCommand` rejects `System.Reflection`; `script eval` allows it.** Use an eval for private members rather than adding public code for the check.
- **Roslyn evals cannot call extension methods with extension syntax** on a `VisualElement` (`root.Q<T>()`): write `UnityEngine.UIElements.UQueryExtensions.Q<T>(root, name)`.

## Compile and refresh

- **Domain reloads.** The editor refreshes when scripts change on disk. During the compile and reload every unity-mcp call fails with "Unity not detected (no fresh discovery files found)". It is not a crash: retry after a few seconds; `Logs/Editor.log` shows progress.
- **An unfocused editor may not notice new files.** `unity recompile` only reports the last compile status (with its errors); it does not make the editor look. Force it with an eval that calls `AssetDatabase.Refresh()`.
- **Waiting for a compile without `sleep`:** loop an eval that returns `EditorApplication.isCompiling` until it is false. `Temp/pipeline_recompile_status.json` also shows when a recompile has finished.
- **Files that never compile.** Scripts and asmdefs written while the editor was still in a long first refresh (after starting with compile errors and leaving safe mode) got `.meta` files but never entered compilation; the `.rsp` in `Library/Bee/artifacts/*.dag/` kept the old source list and a forced reimport did not help. What worked: move those files with their `.meta` out of `Assets`, refresh, move them back, refresh.
- **Win32 error 1224** (file mapped by the importer) when overwriting an imported asset right after a reload: run the step again.
- **Background ticking in Edit Mode.** With the editor in the background, `[ExecuteAlways]` `Update` and `EditorApplication.delayCall` do not run between `unity command` calls, even with `editor set_auto_tick` on; `EditorApplication.update` only ticks while a command is being answered, so an edit seems to have no effect. Flush the delay queue from a later eval with `typeof(EditorApplication).GetMethod("Internal_CallDelayFunctions", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null)`. `ObjectChangeEvents` for edits made in an eval are published only after it returns.
- **A quicker compile check:** once the editor has generated the projects, `dotnet build Squadra.slnx` compiles them in seconds (`.sln`/`.slnx` are not in git). To list unused usings, add `dotnet_diagnostic.IDE0005.severity = warning` to the root `.editorconfig` for the run only, and build with `-p:GenerateDocumentationFile=true -p:EnforceCodeStyleInBuild=true --no-incremental`.

## Running tests

- **`unity command test run -- --mode editor`** right after a recompile often fails once with "Editor closed the connection" or "No Pipeline instance found" (the domain reload). Wait about 10 s and run it again.
- **Never run Edit Mode tests in play mode**, and never start play mode during a run: the runner swaps in an empty scene, the user sees a blank Game view, and it logs "This cannot be used during play mode".
- **From unity-mcp `RunCommand`:** `UnityEditor.TestTools.TestRunner.Api.TestRunnerApi` with an `ICallbacks` class and `ExecutionSettings.runSynchronously = true`; the results are there when `Execute` returns.
- **Rules without Unity.** The rule assemblies have no engine references, so a scratch `dotnet test` project (kept in the scratchpad, not the repository) that compiles their sources and tests with NuGet NUnit 3.14 runs them in seconds, even while presentation code does not compile. It has handled `Match/Simulation`, `Match/Preparation`, `MissionEditor/Missions` and `Campaign/Rules` with their `Tests` together; target a .NET the machine has (net10.0 was needed). Unity's Test Runner remains the check that counts.
- **Presentation code** (Assembly-CSharp) cannot be reached from the Edit Mode test assemblies. An eval harness can: build a `Match`, put a `FleetLayer` on a temporary GameObject, wire the match events to it and step both.
- **Doubles in Unity's Mono** do not always come out in the shortest round-trip spelling: `ToString("R")` gave `4.9999999999999991` and `0.33333333333333331`. `MissionNumbers.Format` still round-trips exactly, so a test compares values, not the short spelling.

## Play-mode checks

### Starting and stopping

- **Running in the background.** `GameSettings` sets `Application.runInBackground` at startup and the Player Setting is on, so play mode keeps running while the editor is not in front.
- **Auto tick.** Run `unity command editor set_auto_tick` before `unity command editor.playmode start`, and `unity command editor set_auto_tick -- --enabled false` after `editor.playmode stop`.
- **A Mission-scene run on a custom layout:** put the mission JSON in a scratch folder under `Assets`, set `GameController.standaloneMission` through a `SerializedObject` without saving the scene (it is used when `CampaignSession.ActiveMissionId` is null), then start play mode. Delete the scratch folder afterwards.
- **Reimporting a `.uss` or `.uxml` in play mode** makes `UIDocument` rebuild its tree; references cached from the old tree go stale.

### Input while the editor is not in front

Keys and the pointer mostly do not reach the game while the editor is unfocused:

- A key queued with `InputSystem.QueueStateEvent` and `unity command runtime simulate_key` (arrow keys included) do not reach UI Toolkit.
- `unity command runtime simulate_pointer -- --x <x> --y <y> --action click --button right` takes screen pixels with the origin bottom left (screen = panel coordinates × `Screen.width / panel.visualTree.worldBound.width`). It reaches UI Toolkit for a few clicks, then silently stops while `Application.isFocused` is false, because the user's own mouse moves the same `Mouse` device. `editor focus` did not help.

So drive the game through its public methods instead:

| What | Call |
| --- | --- |
| A click on a world in a mission | `GameController.Click(index)` |
| Restart the mission | `GameController.Restart()` |
| Launch for another side | `game.Match.TryLaunch(Faction.Red, ...)` |
| Esc in the pause menu or the Mission Editor | `PauseMenu.PressEscape()`, `MissionEditorView.PressEscape()` |
| Back in a menu | `MainMenu.Back()`, `PauseMenu.Back()` |
| Pointer on the Mission Editor map | `MissionCanvas.PointerPress/PointerDrag/PointerRelease` |
| A menu button | send it a `NavigationSubmitEvent` |

UI Toolkit events sent from an eval (`PointerEnterEvent`, `PointerMoveEvent`, `PointerDownEvent.GetPooled(Event)`, `NavigationMoveEvent`, `NavigationSubmitEvent`) need `e.target = element` before `element.SendEvent(e)`; without it pointer events throw a NullReferenceException in `PreDispatch`. Further:

- A synthetic pointer move can make the panel send a second, real enter, so hover-cue counts (`MenuAudio.HoverCount`) may read double.
- `PointerEnterEvent` trickles down and does not bubble, so a root `TrickleDown` listener sees every enter. Propagation flags can be read by reflection on `EventBase` (`propagation`, `tricklesDown`, `bubbles`).
- `PointerCaptureHelper.GetCapturingElement(panel, id)` (not `panel.GetCapturingElement`) shows a stuck pointer capture.
- Several synthetic presses in one eval (one frame) can leave a button drawn with its pressed tint in the next capture although `resolvedStyle` is normal. One press per call avoids it; it is not a game bug.
- UI Toolkit's Navigate input comes from the project-wide actions (`Assets/Settings/InputSystem_Actions.inputactions`, "UI/Navigate", which also binds WASD). How they reach UI Toolkit is answered by the Input System package source, `InputForUI/InputSystemProvider.cs` under `Library/PackageCache/com.unity.inputsystem*`.

### Timed checks

Separate tool calls take seconds each, too slow to catch a moment of a battle. From one eval, register an `EditorApplication.update` callback that holds a list of steps (a condition on `game.Match.Elapsed` or on state, an action such as `game.Click(i)`, a `ScreenCapture.CaptureScreenshot`), then call `game.Restart()`. The callback survives the scene reload, so the steps run from t = 0 with frame accuracy; append state to a log file and wait for a DONE line.

- The callback must ignore the match being torn down (`if (game.Match == first) return;`) and find `GameController` and `FleetLayer` again on every tick; otherwise its first step acts on the old match and logs a MissingReferenceException from `DartSwarm`.
- `Time.timeScale` slows or speeds a match for such a run; set it back to 1. With a raised time scale and slow successive evals, match time runs far ahead between calls: condition on state, not on elapsed time.
- For menus, a scheduled script (`root.schedule.Execute(...).StartingIn(t)`, 250 ms apart) that sends UI events and logs focus, `MenuAudio.HoverCount` and the mode per step does the same.

### Before-and-after dumps

Presentation code has no tests. Evidence that a change preserved behavior: an eval that drives the scene through public methods and writes a text dump (UI Toolkit tree with classes and texts, match state, TMP texts, renderers on or off, dot counts) to a file, run before and after the change, then `diff`.

- For byte-identical runs of the Mission scene set `Time.captureDeltaTime = 1f / 60f` and `UnityEngine.Random.InitState(n)` before `game.Restart()`; shot and spark counts then match too. Set `captureDeltaTime` back to 0 afterwards.
- `VisualElement.GetClasses()` order is not the order the classes were added, and differs between editor sessions: sort each element's classes before diffing across sessions.
- Fleet dot positions follow `Time.time`, which `game.Restart()` does not reset: compare lanes, courses, wakes, labels, dot counts and colors, not dot positions.
- The standalone mission picks world names and looks at random on each play: compare by node ID (`N1`), not by name.

## Captures

- **UI Toolkit overlays.** unity-mcp `Unity_Camera_Capture` does not show them. `unity command capture game_view -- --output-path <png>` does; in play mode, so does `ScreenCapture.CaptureScreenshot(<path>)`, which writes at the end of the frame, so read the file in a later step.
- **`capture game_view` in play mode leaves an empty `Assets/Resources` folder** and its `.meta`: remove both.
- **One state per eval.** UI Toolkit `generateVisualContent` only runs when a frame is rendered, so a loop in one eval that changes the view many times paints only the last state. Per state: one eval, then `capture game_view`, then `unity command console status` (error and warning counts; `console get` and `console clear` exist too).
- **TextMeshPro text set from code in Edit Mode** has no vertices until a render rebuilds it: call `ForceMeshUpdate(true, true)` on each label before a capture.
- **`PlayModeWindow.SetCustomRenderingResolution`** leaves a named custom size in the user's Game view list; tell the user if you used it.
- **Temporary meshes and materials.** A ScriptableObject field set through `SerializedObject` to an in-memory Mesh or Material (never saved as an asset) silently stays null. `AssetDatabase.CreateAsset` it under a scratch folder in `Assets` and delete the folder afterwards.

### Visual catalog pictures

- `docs/visual-catalog/render-pictures.cs` (run as its header says) rewrites every catalog PNG. Keep the new or changed ones, restore the rest.
- A scratch copy with both `catalogPictures` and `comparison` false renders nothing; to render close-ups only, call `CloseUps(comparisonDir, ...)` directly.
- Renders are not exactly repeatable: catalog pictures differed from the committed ones by up to about 60 per channel with unchanged code, and two renders in one session by up to about 13. To judge a change, render the old and the new code back to back, not against the committed PNGs.
- PNGs are in Git LFS: `git show HEAD:<png>` gives the pointer text; pipe it through `git lfs smudge` for the image. Python may lack an imaging library; compare images in an eval with `Texture2D.LoadImage` and `GetPixels32` (an 8×8 texture means `LoadImage` failed).
- Render-cost timings in the editor (`Camera.Render` into a 1080p render texture plus a one-pixel `ReadPixels`, median of 120–150) varied by about ±0.3 ms between runs. Compare a look against a baseline with a parameter sweep (for example a `MaterialPropertyBlock` count), not one before/after pair.

## Builds

- **`BuildPipeline.BuildPlayer` from an eval works** (about a minute) but re-serializes project settings; see [Restoring side effects](#restoring-side-effects).
- **The Mission Editor:** an eval that calls `Squadra.EditorTools.SquadraMissionEditorBuilder.BuildPlayer()` with `--timeout 580` writes `Builds/MissionEditor`. Start the exe from PowerShell, capture its window, then `CloseMainWindow()`; an untouched new mission closes without a question.
- **Looking at a built player** without capturing the desktop: PowerShell `PrintWindow(process.MainWindowHandle, hdc, 3)` into a bitmap captures just that window. Too early it returns a blank frame; wait about 25 s.
- **Checking a player without input:** run it with `-logFile <scratch path>`, grep the log for `Squadra:` errors, and `grep -la` for the text of bundled TextAssets in `<Product>_Data/sharedassets*.assets`.
- **Closing it:** `taskkill /IM <exe>` without `/F` sends a close request (useful to check quit handling); `/F` ends it.

## Scenes, builders and modal dialogs

A modal dialog in the editor blocks every `unity command` until it is answered.

- **"Scene modified externally: Reload / Ignore"** appears when an open scene's file is replaced on disk, for example by a `git checkout` after a builder run. Open an empty scene first (`EditorSceneManager.NewScene`), restore, then open the wanted scene. Close a scene the same way before editing its YAML on disk.
- **Builders that call `EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()`** (the Mission Editor and Sandbox builders) block the eval with a save dialog when the open scene is dirty, also right after an eval that edited and saved, since the undo flush marks it dirty again. Save the scene first.
- **Clicking a dialog away** when one is already up: a PowerShell script that `EnumWindows` for the Unity process, finds class `#32770`, then the child `Button` with the wanted text, and sends it `BM_CLICK` (`0x00F5`) with `SendMessage`.
- **In a builder,** an asset reference taken before `EditorSceneManager.NewScene` can go stale, and wiring it afterwards silently stores null: load it again by path after the new scene. `EditorUtility.SetDirty` a ScriptableObject changed through `SerializedObject` before `AssetDatabase.SaveAssets`, or it is not written.
- **Moving assets with the editor open:** open an empty scene, `git mv` each file or folder together with its `.meta`, then `AssetDatabase.Refresh()`. Unity creates the `.meta` of new folders; remove emptied folders and their `.meta` yourself. What else a move must update is in AGENTS.md (Path strings).

## Restoring side effects

Many steps change files that are not part of the work. Restore them before the handover, and check `git status` at the end.

| Step | What changes | What to do |
| --- | --- | --- |
| Scene save, or play mode drawing new glyphs | `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset` (dynamic glyph atlas) | Restore it **once, at the very end**. Restoring it while more play runs are to come leaves glyphs missing from UI Toolkit text until the editor restarts. |
| Scene save or `AssetDatabase.SaveAssets` | Unrelated TMP and layout fields, camera-dependent `m_LocalScale` values and newly serialized fields in the open scene; `ProjectSettings/ProjectSettings.asset` (`cloudServicesEnabled`) | Keep only the intended scene hunks; restore the rest. |
| `BuildPipeline.BuildPlayer`, the Mission Editor build | `Assets/Settings/UniversalRP.asset`, `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/ProjectSettings.asset`, `GraphicsSettings.asset`, `MultiplayerManager.asset`, `UnityConnectSettings.asset` | Restore. |
| **Squadra > Rebuild Mission Scene** | Every object ID in `Match/Scenes/Mission.unity` | Restore the scene unless the builder changed. |
| `capture game_view` in play mode | Empty `Assets/Resources` and its `.meta` | Delete. |
| `render-pictures.cs` | Every PNG in `docs/visual-catalog` | Restore all but the new or changed looks. |
| Play tests | The real PlayerPrefs (volumes, `settings.audio.muteInBackground`) | Put the values back. |
| Entering play mode or saving after a style asset was edited in memory | The style asset, written mid-test | Put the values back, `AssetDatabase.SaveAssetIfDirty` it, check `git diff`. |
| Timed and dump runs | `Time.timeScale`, `Time.captureDeltaTime`, auto tick, a custom Game view size | Back to 1, 0 and off; tell the user about the size. |
| Scratch assets | Scratch folders under `Assets` | Delete with their `.meta`. |

**Never restore with a blanket `git checkout`** while the user may have uncommitted changes of their own. Stage your own work, save `git status --porcelain` before the run, and afterwards restore only the lines that are new.
