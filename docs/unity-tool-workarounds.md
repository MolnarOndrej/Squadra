# Unity tool workarounds

Gaps in the tools agents use to drive the Unity editor, and in the editor itself, with the way around each. None of this is specific to Squadra: it is here only because the tools do not handle it yet. When an update fixes an entry, delete it. What is specific to Squadra is in [Driving the Unity editor from an agent](agent-unity-automation.md).

Observed in November 2026 with:

| Tool | Version |
| --- | --- |
| Unity editor | `6000.7.0b8` |
| `unity` CLI | `1.1.0` |
| Pipeline package (`com.unity.pipeline`), which the CLI and unity-editor-mcp talk to | `0.10.0-exp.1` |
| unity-mcp (the `Unity_*` tools; probably from `com.unity.ai.assistant`) | `2.21.0-pre.2` (not confirmed) |

The entries were not run again when this page was written. Command names can change with the Pipeline package: `unity command --query <term>` lists the current ones.

## The `unity` CLI

- **Running C# in the editor:** a Roslyn script that `return`s a string, in a file ending in `.cs` (other extensions are refused):

  ```
  unity command script eval --project-path <project root> -- --file <scratchpad>/check.cs
  ```

- **`--project-path`** is needed whenever the shell is not in the project root.
- **Timeouts.** A single eval or capture sometimes times out at about 50 s for no visible reason: wrap it in `timeout 60` and run it again. Now and then a call hangs past its own timeout while the editor is fine: stop it and run it again with the output redirected to a file. Long work such as a build needs `--timeout 580`.
- **Output.** `script eval` output often ends with a blank line, so `| tail -1` shows nothing; filter with `| grep result`. (`--result-only`, listed by `unity command --help`, was not tried.)
- **After an editor restart** `unity command` answers "still settling" for a while; wait before recompiling or testing. `unity open . --until-ready` reopens the project when the editor was closed.
- **`unity recompile` only reports the last compile status** (with its errors); it does not make an unfocused editor look for new files. Force that with an eval that calls `AssetDatabase.Refresh()`. To wait for the compile without `sleep`, loop an eval that returns `EditorApplication.isCompiling` until it is false; `Temp/pipeline_recompile_status.json` also shows when a recompile has finished.
- **`unity command test run -- --mode editor`** right after a recompile often fails once with "Editor closed the connection" or "No Pipeline instance found": wait about 10 s and run it again.
- **Play mode:** run `unity command editor set_auto_tick` before `editor.playmode start`, and `editor set_auto_tick -- --enabled false` after `editor.playmode stop`.
- **Input while the editor is not in front.** `runtime simulate_key` does not reach UI Toolkit (arrow keys included). `runtime simulate_pointer -- --x <x> --y <y> --action click --button right` takes screen pixels with the origin bottom left (screen = panel coordinates × `Screen.width / panel.visualTree.worldBound.width`); it reaches UI Toolkit for a few clicks, then silently stops while `Application.isFocused` is false, because the user's own mouse moves the same `Mouse` device. `editor focus` did not help. Call the game's own methods instead.
- **`capture game_view`** shows UI Toolkit overlays. In play mode it leaves an empty `Assets/Resources` folder and its `.meta`: delete both.
- **`console status`** gives the error and warning counts; `console get` and `console clear` exist too.

## unity-mcp

- **It can disconnect mid-session.** The `unity` CLI drives the same editor; switch to it.
- **During a compile and domain reload** every call fails with "Unity not detected (no fresh discovery files found)". It is not a crash: retry after a few seconds; `Logs/Editor.log` shows progress.
- **`RunCommand` rejects `System.Reflection`;** a CLI `script eval` allows it.
- **`Unity_Camera_Capture` does not show UI Toolkit overlays.** Use the CLI's `capture game_view`, or in play mode `ScreenCapture.CaptureScreenshot`.
- **Edit Mode tests from `RunCommand`:** `UnityEditor.TestTools.TestRunner.Api.TestRunnerApi` with an `ICallbacks` class and `ExecutionSettings.runSynchronously = true`; the results are there when `Execute` returns.

## The editor

What Unity does that a driving tool could absorb but does not yet.

### Compiling and importing

- **The editor refreshes when files change on disk,** and the compile and domain reload take every tool offline for a while (see above).
- **Files that never compile.** Scripts and asmdefs written while the editor was still in a long first refresh (after starting with compile errors and leaving safe mode) got `.meta` files but never entered compilation: the `.rsp` in `Library/Bee/artifacts/*.dag/` kept the old source list, and a forced reimport did not help. What worked: move those files with their `.meta` out of `Assets`, refresh, move them back, refresh.
- **Win32 error 1224** (file mapped by the importer) when overwriting an imported asset right after a reload: run the step again.

### In the background

- **Edit Mode does not tick between commands.** With the editor in the background, `[ExecuteAlways]` `Update` and `EditorApplication.delayCall` do not run between `unity command` calls, even with auto tick on; `EditorApplication.update` only ticks while a command is being answered, so an edit seems to have no effect. Flush the delay queue from a later eval with `typeof(EditorApplication).GetMethod("Internal_CallDelayFunctions", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null)`. `ObjectChangeEvents` for edits made in an eval are published only after it returns.
- **Keys queued with `InputSystem.QueueStateEvent`** do not reach the game while the editor is not in front.
- **UI Toolkit `generateVisualContent` only runs when a frame is rendered,** so a loop in one eval that changes the view many times paints only the last state. Per state: one eval, then a capture.
- **TextMeshPro text set from code in Edit Mode** has no vertices until a render rebuilds it: call `ForceMeshUpdate(true, true)` on each label before a capture.
- **`ScreenCapture.CaptureScreenshot`** writes at the end of the frame: read the file in a later step.

### Modal dialogs

A modal dialog blocks every `unity command` until it is answered.

- **"Scene modified externally: Reload / Ignore"** appears when an open scene's file is replaced on disk, for example by `git checkout`. Open an empty scene first (`EditorSceneManager.NewScene`), change the file, then open the scene again. Close a scene the same way before editing its YAML on disk.
- **`EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()`** opens a save dialog when the open scene is dirty, also right after an eval that edited and saved, since the undo flush marks it dirty again. Save the scene first.
- **Clicking a dialog away** when one is already up: a PowerShell script that `EnumWindows` for the Unity process, finds class `#32770`, then the child `Button` with the wanted text, and sends it `BM_CLICK` (`0x00F5`) with `SendMessage`.

### Other traps

- **Never run Edit Mode tests in play mode,** and never start play mode during a run: the runner swaps in an empty scene, the Game view goes blank, and it logs "This cannot be used during play mode".
- **Reimporting a `.uss` or `.uxml` in play mode** makes `UIDocument` rebuild its tree; references cached from the old tree go stale.
- **`PlayModeWindow.SetCustomRenderingResolution`** leaves a named custom size in the user's Game view list; tell the user if you used it.
- **A ScriptableObject field set through `SerializedObject` to an in-memory Mesh or Material** (never saved as an asset) silently stays null. `AssetDatabase.CreateAsset` it under a scratch folder in `Assets` and delete the folder afterwards.
- **Entering play mode or saving writes ScriptableObjects edited in memory** to disk, also mid-test. Put the values back, `AssetDatabase.SaveAssetIfDirty` the asset, and check `git diff`.
- **In editor code that calls `EditorSceneManager.NewScene`,** an asset reference taken before it can go stale, and assigning it afterwards silently stores null: load the asset again by path after the new scene. `EditorUtility.SetDirty` a ScriptableObject changed through `SerializedObject` before `AssetDatabase.SaveAssets`, or it is not written.

## Unity, UI Toolkit and Mono facts

Not bugs, but easy to get wrong from an eval.

- **Roslyn evals cannot use extension syntax** on a `VisualElement` (`root.Q<T>()`): write `UnityEngine.UIElements.UQueryExtensions.Q<T>(root, name)`.
- **UI Toolkit events sent from code** (`PointerEnterEvent`, `PointerMoveEvent`, `PointerDownEvent.GetPooled(Event)`, `NavigationMoveEvent`, `NavigationSubmitEvent`) need `e.target = element` before `element.SendEvent(e)`; without it pointer events throw a NullReferenceException in `PreDispatch`.
- **A synthetic pointer move can make the panel send a second, real enter,** so hover counts may read double.
- **`PointerEnterEvent` trickles down and does not bubble,** so a root `TrickleDown` listener sees every enter. Propagation flags can be read by reflection on `EventBase` (`propagation`, `tricklesDown`, `bubbles`).
- **`PointerCaptureHelper.GetCapturingElement(panel, id)`** (not `panel.GetCapturingElement`) shows a stuck pointer capture.
- **Several synthetic presses in one eval** (one frame) can leave a button drawn with its pressed tint in the next capture although `resolvedStyle` is normal. One press per call avoids it.
- **`VisualElement.GetClasses()` order** is not the order the classes were added, and differs between editor sessions: sort before comparing across sessions.
- **Unity's Mono does not always write the shortest round-trip text for a double:** `ToString("R")` gave `4.9999999999999991` and `0.33333333333333331`.

## Agent shells

- **In Claude Code's Bash tool, a heredoc (`<<'EOF'`) with an apostrophe anywhere in it fails** with "unexpected EOF". Write scripts with a file tool instead.
