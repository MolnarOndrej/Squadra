# Unity tool workarounds

Gaps in the tools agents use to drive the Unity editor, and in the editor itself, with the way around each. None of this is specific to Squadra: it is here only because the tools do not handle it yet. What is specific to Squadra is in [Driving the Unity editor from an agent](agent-unity-automation.md). Both pages are kept current by [Rechecking](#rechecking).

Seen with:

| Tool | Version |
| --- | --- |
| Unity editor | `6000.7.0b11` |
| `unity` CLI | `1.1.0` |
| Pipeline package (`com.unity.pipeline`), which the CLI and unity-editor-mcp talk to | `1.0.1` |
| unity-mcp (the `Unity_*` tools, from `com.unity.ai.assistant`) | `2.23.0-pre.1` |

Last full recheck: 2026-12-01.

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

Stdout is the returned value alone, with no prefix. The CLI also prints a hint line on stderr, so drop stderr (`2>/dev/null`) before `| tail -1`, or pass `--result-only` after `command` (`unity command --result-only script eval ...`) for the result as JSON. `unity recompile` picks up new files and lists compile errors, and `unity command script recompile_status` (or `Temp/pipeline_recompile_status.json`) gives the last result. `unity command test run -- --mode editor` prints a table with one line per test (name, status, duration, message) and no summary line: count the `Passed` lines and look for any other status. `capture game_view --output-path <file>` shows UI Toolkit overlays; `console status` gives the error and warning counts, and `console get` and `console clear` exist too. When a modal dialog is open, a command answers with the dialog's text and buttons instead of running; see [Modal dialogs](#modal-dialogs).

- **Only a `.cs` file is accepted.**
  Check: eval the same script saved as `.txt`; "File must have a .cs extension" = still true. Seen 2026-12-01.
- **Single calls time out at about 50 s for no visible reason.** Wrap an eval or capture in `timeout 60` and run it again.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **A call can hang past its own timeout** while the editor is fine. Stop it and run it again with the output redirected to a file.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **After an editor restart `unity command` answers "still settling"** for a while; wait before recompiling or testing. `unity open . --until-ready` reopens the project when the editor was closed.
  Intermittent (only after a restart). Seen 2026-11.
- **The editor can clear the project's `Temp/` directory on restart.** Keep eval scripts and result files that must survive a restart in a scratch directory such as the gitignored `Logs/`.
  Seen 2026-12-03: an eval could no longer find its script in `Temp/` after the editor restarted. The same check ran from `Logs/`.
- **`unity command test run -- --mode editor` right after a recompile can fail once** with "Editor closed the connection" or "No Pipeline instance found". Wait for the recompile status to report completion. If a reload interrupts the synchronous test result, use `unity command test run -- --mode editor --async-tests true` and poll `unity command test status`.
  Intermittent; a run right after a recompile passed in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **`capture game_view` saves the Game window at its size on screen,** not at the Game view's rendering resolution: with the view set to 1920×1080 in a smaller window it wrote 1280×720. For a full-resolution picture in play mode, use `ScreenCapture.CaptureScreenshot(path)` from an eval and read the file a moment later.
  Check: set a 1920×1080 Game view in a window smaller than that, `capture game_view --output-path <file>`; a smaller picture = still true. Seen 2026-12-02.
- **`editor.playmode start` brings the editor to the front** (`Application.isFocused` turns true). To check how the game behaves in the background, bring another window to the front after starting play mode. From PowerShell, pressing and releasing Alt with `keybd_event` around `SetForegroundWindow` on another process's main window worked in the 2026-12-01 recheck.
  Check: an eval returning `Application.isFocused` before and after `editor.playmode start`. Seen 2026-12-01.
- **`runtime simulate_key` does not reach UI Toolkit while the editor is not in front** (arrow keys and WASD included). Call the game's own methods instead.
  Check: in MainMenu play mode with the editor in the background, `runtime simulate_key --key DownArrow`; the focused button unchanged = still true. Seen 2026-12-01.
- **`runtime simulate_pointer` does not reach UI Toolkit while the editor is not in front.** Earlier a few clicks arrived before it stopped; in the rechecks none did. The user's own mouse moves the same `Mouse` device, and `editor focus` did not help. It takes screen pixels with the origin bottom left (screen = panel coordinates × `Screen.width / panel.visualTree.worldBound.width`): `runtime simulate_pointer --x <x> --y <y> --action click --button left`.
  Check: count `PointerDownEvent`s with a `TrickleDown` callback on the document root, send ten clicks; fewer than ten = still true. Seen 2026-12-01 (none of ten).

## unity-mcp

- **It can disconnect mid-session.** The `unity` CLI drives the same editor; switch to it.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **During a compile and domain reload every call fails** with "Unity not detected (no fresh discovery files found)". It is not a crash: retry after a few seconds; `Logs/Editor.log` shows progress.
  Check: change a script and call any `Unity_*` tool during the compile. Not caught in the 2026-11-30 and 2026-12-01 rechecks: the compile finished between calls. Seen 2026-11.
- **`RunCommand` refuses `using System.Reflection`,** so no `BindingFlags` or non-public members; plain `Type.GetMethods()` is allowed. A CLI `script eval` allows reflection.
  Check: a `RunCommand` with `using System.Reflection;`; "unauthorized namespaces" = still true. Seen 2026-12-01.
- **`Unity_Camera_Capture` does not show UI Toolkit overlays,** and in play mode it fails with "Failed to render scene preview", with or without a camera id (the Console names the cause: "Scene view is null"). Use the CLI's `capture game_view`, or in play mode `ScreenCapture.CaptureScreenshot`.
  Check: capture in and out of play mode on MainMenu; an error, or a picture without the menu buttons = still true. Seen 2026-12-01.
- **Edit Mode tests from `RunCommand`:** `UnityEditor.TestTools.TestRunner.Api.TestRunnerApi` with an `ICallbacks` class and `ExecutionSettings.runSynchronously = true`; the results are there when `Execute` returns.
  Check: run it with a filter on one test class; results returned = still works. Seen 2026-12-01.

## The editor

What Unity does that a driving tool could absorb but does not yet.

- **Files that never compile.** Scripts and asmdefs written while the editor was still in a long first refresh (after starting with compile errors and leaving safe mode) got `.meta` files but never entered compilation: the `.rsp` in `Library/Bee/artifacts/*.dag/` kept the old source list, and a forced reimport did not help. What worked: move those files with their `.meta` out of `Assets`, refresh, move them back, refresh. It happened again to one new script (`MainMenu/QuickPlayMap.cs`) added in an ordinary session: its `.meta` was written, but `CompilationPipeline.GetAssemblies()` did not list the file among the sources, so the `[UxmlElement]` type it declares did not exist. The same move out and back fixed it.
  Rare. Seen 2026-12-04.
- **A deleted script stays in the compile's source list.** After `MainMenu/MenuScenery.cs` was deleted (with `git rm`, the editor open), every compile failed with CS2001 "Source file ... could not be found", so the editor kept running the old code without saying so unless the Console is read; `CompilationPipeline.GetAssemblies()` still listed the file, and refreshing, adding another script or a clean recompile did not help. What worked: put the file and its `.meta` back, refresh and let it compile, delete them again, refresh.
  Rare. Seen 2026-12-04.
- **A theme's `@import` of a style sheet that is new in the same refresh can resolve to nothing.** `MenuTheme.tss` imported the new `MenuLook.uss`, the import was stored as null with no error, and every color the menus took from it came out as black and transparent, so the menus went invisible. A forced reimport of the importing sheet (`AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate)`) fixed it. After adding a sheet a theme imports, check the theme's `imports` (reflection on `StyleSheet`) or play and look.
  Rare. Seen 2026-12.
- **A forced reimport of a UXML in Play Mode rebuilds its document's tree,** and what the scene's scripts registered on the old tree in `Start` is gone: the menu draws but its buttons, navigation and `DisabledPress` no longer answer. Style sheets reimport in Play Mode without that. Restart Play Mode after reimporting a layout.
  Check: in MainMenu play mode, `AssetDatabase.ImportAsset("Assets/Squadra/MainMenu/UI/MainMenu.uxml", ImportAssetOptions.ForceUpdate)`, then press Multi Player; no `disabled-press` class on it = still true. Seen 2026-12-05.

- **Real mouse clicks through desktop control** (the computer-use tools) reach UI Toolkit, since they bring the editor to the front, with three catches. The editor's window is filed under Unity Hub's app id (`UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub`), so access has to be asked for that too, and opening "Unity" brings up the Hub's window over the editor. The first press after Play Mode starts arrives at panel position (0, 0) unless the pointer has moved over the Game view first. And a click presses and releases within one frame, so a press look never renders: hold the button with a mouse down, a wait of about 0.1 s and a mouse up. Seen 2026-12-05.

- **Win32 error 1224** (file mapped by the importer) when overwriting an imported asset right after a reload: run the step again.
  Intermittent; not seen in the 2026-11-30 and 2026-12-01 rechecks. Seen 2026-11.
- **Keys queued with `InputSystem.QueueStateEvent`** do not reach the game while the editor is not in front.
  Check: in MainMenu play mode, open Settings, queue Escape; still on Settings = still true. Seen 2026-12-01.
- **Queued input works only while the editor is in front,** as it is right after `editor.playmode start`: keyboard and mouse states (position, buttons, scroll) then reach the game. Partway through one session queued mouse states stopped arriving, even straight after a new `editor.playmode start`, while queued keys still did. Start play mode again and queue at once; check that `Mouse.current.position` took the queued value.
  Intermittent. Seen 2026-11-30.
- **UI Toolkit `generateVisualContent` only runs when a frame is rendered,** so a loop in one eval that changes the view many times paints only the last state. Per state: one eval, then a capture.
  Check: in one eval, add an element whose `generateVisualContent` counts calls and `MarkDirtyRepaint` it three times; 0 calls at return and 1 by the next eval = still true. Seen 2026-12-01.
- **TextMeshPro text set from code in Edit Mode** has no vertices until a render rebuilds it: call `ForceMeshUpdate(true, true)` on each label before a capture.
  Check: in the Sandbox scene, set a label's text from an eval; its mesh's vertex count 0 before `ForceMeshUpdate` = still true. Seen 2026-12-01.
- **An asset reference taken before `EditorSceneManager.NewScene`** goes stale in editor code (the new scene unloads unused assets), and assigning it afterwards silently stores null: load the asset again by path after the new scene. `EditorUtility.SetDirty` a ScriptableObject changed through `SerializedObject` before `AssetDatabase.SaveAssets`, or it is not written.
  Check: in an eval, load `FleetStyle.asset`, call `NewScene`, test the reference for null. Seen 2026-12-01.
- **A shader drawn for the first time shows as flat cyan** until its compile in the background finishes, so a capture right after opening a scene or importing a shader can catch the placeholder. Call `ShaderUtil.CompilePass(material, 0, true)` for the material first, or capture again a moment later.
  Check: change a shader, open a scene that uses it and capture the Game view at once; cyan in place of the material = still true. Seen 2026-12-02.
- **An `AssetDatabase.Refresh` in Play Mode that picks up a changed script reloads the domain:** objects made at runtime and not saved are gone (the Showcase's model), and UI Toolkit text can come back with jumbled glyphs until Play Mode restarts. Change scripts only outside Play Mode; shaders, materials and other assets reimport in Play Mode without a reload.
  Check: in Showcase Play Mode, touch a script and refresh from an eval; the model gone = still true. Seen 2026-12-02.
- **UI Toolkit's advanced text generator draws Arial Regular jumbled,** in play mode and in a Windows player alike: most glyphs too large and out of place, often all but a string's first. Unity's default theme picks that generator, and Arial Regular from the OS is the font a panel without text settings falls back to. Arial Bold and Italic, other OS fonts and the same `arial.ttf` imported as a project font draw correctly, the standard generator draws them all correctly, and neither clearing the font asset's data nor running the text jobs without worker threads changes anything. The game's themes import `Menus/UI/BaseTheme.tss`, which sets `-unity-text-generator: standard`.
  Check: in MainMenu play mode, set the root's `style.unityTextGenerator` to `TextGeneratorType.Advanced` from an eval and capture; jumbled buttons = still true. Fixed: also remove the rule from `BaseTheme.tss` (and the file, importing `unity-theme://default` again in both themes). Seen 2026-12-02 (6000.7.0b11, Windows 11 build 26300, Arial 7.07).

### Modal dialogs

A modal dialog blocks the editor until it is answered. A `unity command` then answers with the dialog's text and buttons, and runs nothing.

- **"Scene modified externally: Reload / Ignore"** appears when an open scene's file is replaced on disk, for example by `git checkout`. Open an empty scene first (`EditorSceneManager.NewScene`), change the file, then open the scene again. Close a scene the same way before editing its YAML on disk.
  Check: open a scratch scene, change its file on disk, refresh; the dialog = still true (the refreshing eval itself returns first). Seen 2026-12-01.
- **`EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()` opens a save dialog** when the open scene is dirty, also right after an eval that edited and saved, since the undo flush marks it dirty again. Save the scene first.
  By design.
- **Clicking a dialog away** when one is already up: a PowerShell script that `EnumWindows` for the Unity process, finds class `#32770`, then the child `Button` with the wanted text (strip `&`), and sends it `BM_CLICK` (`0x00F5`) with `SendMessage`. Worked in the 2026-11-30 and 2026-12-01 rechecks.
  By design (a technique, kept while the dialogs above exist).

## By design

How Unity, UI Toolkit and Mono work. Easy to get wrong from an eval; only the names are rechecked.

- **In Unity 6000.7, `Object.GetInstanceID()` is a compile error** (use `GetEntityId()`, which returns an `EntityId`), and `Object.FindFirstObjectByType` is obsolete (use `FindAnyObjectByType`).
- **Never run Edit Mode tests in play mode,** and never start play mode during a run: the runner swaps in an empty scene, the Game view goes blank, and it logs "This cannot be used during play mode".
- **Reimporting a `.uss` or `.uxml` in play mode** makes `UIDocument` rebuild its tree; references cached from the old tree go stale.
- **`ScreenCapture.CaptureScreenshot`** writes at the end of the frame: read the file in a later step.
- **`PlayModeWindow.SetCustomRenderingResolution`** leaves a named custom size in the user's Game view list; tell the user if you used it.
- **A ScriptableObject field set through `SerializedObject` to an in-memory Mesh or Material** (never saved as an asset) silently stays null. `AssetDatabase.CreateAsset` it under a scratch folder in `Assets` and delete the folder afterwards.
- **Entering play mode or saving writes ScriptableObjects edited in memory** to disk, also mid-test. Put the values back, `AssetDatabase.SaveAssetIfDirty` the asset, and check `git diff`.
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
- **Unity's Mono does not always write the shortest round-trip text for a double:** `ToString("R")` gave `4.9999999999999991` and `0.33333333333333331`.
- **A material keeps the values it was saved with** when its shader's default for a property changes: change the `.mat` too (its `m_Floats`, `m_Colors`), or the new default never shows.

## Rechecking

Run a recheck when Unity, the `unity` CLI or a package in the table above changes (the pull request that upgrades it does this), or when asked: "recheck the Unity notes", or `/recheck-unity-notes` in Claude Code. It covers this page and [Driving the Unity editor from an agent](agent-unity-automation.md).

1. **Versions.** Read `ProjectSettings/ProjectVersion.txt`, `unity --version` and `Packages/manifest.json` (`com.unity.pipeline`, `com.unity.ai.assistant`) and compare them with the table above.
2. **Quick pass, always, no editor.** Check that every type, member, file, path, menu item, scene and PlayerPrefs key both pages name still exists: search the repository, and `Library/PackageCache` for package sources. Fix renames; delete entries whose subject is gone.
3. **Full pass, only when a version changed or it was asked for.** Ask the user first: it drives their open editor (play mode, captures, scratch scenes and assets) and takes a while. Make sure no other session is using the editor, have the user save their open scenes, and save `git status --porcelain` of the checkout the editor has open before starting. Then:
   - Run every **Check**. Background checks need another window in front, and starting play mode brings the editor forward. Still happens: set **Seen** to today. Fixed: delete the entry, and its mentions in the other page. Behaves differently: rewrite the entry and its check. Could not run or inconclusive: leave it and say why, in the entry and the handover.
   - **Intermittent** entries: set **Seen** if one showed up anywhere during the recheck. Delete one when no full recheck has seen it for six months, or the release notes name the fix.
   - **Rare** entries: keep unless the release notes name the fix. **By design** entries: not run.
   - Compare what the full pass changed on disk with the restore table in [Driving the Unity editor from an agent](agent-unity-automation.md#restoring-side-effects): add rows for files it changed that the table lacks. Do not remove a row only because the recheck did not trigger it.
4. **Clean up.** Restore side effects by that table, delete scratch folders, leave play mode, reopen the scene that was open, and compare `git status --porcelain` with the saved one.
5. **Record.** Update the version table and the "Last full recheck" line (quick pass only: leave that line). Commit on `claude/recheck-unity-notes` and open a pull request whose description lists each entry as kept, updated, deleted or not run, with the reason for the last.
