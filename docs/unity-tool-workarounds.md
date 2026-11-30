# Unity tool workarounds

Gaps in the tools agents use to drive the Unity editor, and in the editor itself, with the way around each. None of this is specific to Squadra: it is here only because the tools do not handle it yet. What is specific to Squadra is in [Driving the Unity editor from an agent](agent-unity-automation.md). Both pages are kept current by [Rechecking](#rechecking).

Seen with:

| Tool | Version |
| --- | --- |
| Unity editor | `6000.7.0b8` |
| `unity` CLI | `1.1.0` |
| Pipeline package (`com.unity.pipeline`), which the CLI and unity-editor-mcp talk to | `0.10.0-exp.1` |
| unity-mcp (the `Unity_*` tools; probably from `com.unity.ai.assistant`) | `2.21.0-pre.2` (not confirmed) |

Last full recheck: none yet (entries recorded from work in November 2026).

Every entry ends with how it is rechecked:

- **Check:** a short test; if it still shows the problem, the entry stays. **Seen** is the last month a check or real work showed it.
- **Intermittent:** no reliable test; note whether it showed up during the recheck.
- **Rare:** needs a setup a recheck cannot make; keep it until Unity's release notes name the fix.
- **By design:** how Unity is meant to work; only the names are rechecked.

Command names can change with the Pipeline package: `unity command --query <term>` lists the current ones.

## The `unity` CLI

Running C# in the editor: a Roslyn script that `return`s a string, in a file of its own. Pass `--project-path` whenever the shell is not in the project root, and `--timeout 580` for long work such as a build:

```
unity command script eval --project-path <project root> -- --file <scratchpad>/check.cs
```

- **Only a `.cs` file is accepted.**
  Check: eval the same script saved as `.txt`; refused = still true. Seen 2026-11.
- **No extension-method syntax in an eval** on a `VisualElement` (`root.Q<T>()`): write `UnityEngine.UIElements.UQueryExtensions.Q<T>(root, name)`.
  Check: with `using UnityEngine.UIElements;`, eval `return new VisualElement().Q<VisualElement>() == null ? "none" : "self";`; a compile error = still true. Seen 2026-11.
- **Single calls time out at about 50 s for no visible reason.** Wrap an eval or capture in `timeout 60` and run it again.
  Intermittent. Seen 2026-11.
- **A call can hang past its own timeout** while the editor is fine. Stop it and run it again with the output redirected to a file.
  Intermittent. Seen 2026-11.
- **`script eval` output often ends with a blank line,** so `| tail -1` shows nothing; filter with `| grep result`.
  Check: eval a script returning `"ok"`, piped through `tail -1`; empty = still true. Also try `--result-only` (listed by `unity command --help`, not tried yet); if it prints the result cleanly, recommend it instead. Seen 2026-11.
- **After an editor restart `unity command` answers "still settling"** for a while; wait before recompiling or testing. `unity open . --until-ready` reopens the project when the editor was closed.
  Intermittent (only after a restart). Seen 2026-11.
- **`unity recompile` only reports the last compile status;** it does not make an unfocused editor look for new files. Force that with an eval that calls `AssetDatabase.Refresh()`. To wait without `sleep`, loop an eval that returns `EditorApplication.isCompiling` until it is false; `Temp/pipeline_recompile_status.json` also shows when a recompile has finished.
  Check: with the editor not in front, write a scratch script with a compile error under a scratch `Assets` folder, run `unity recompile`; the error not reported = still true. Delete the folder. Seen 2026-11.
- **`unity command test run -- --mode editor` right after a recompile often fails once** with "Editor closed the connection" or "No Pipeline instance found". Wait about 10 s and run it again.
  Check: change a script, recompile, run the tests at once; the error = still true (may take a few tries). Seen 2026-11.
- **Play mode needs auto tick.** Run `unity command editor set_auto_tick` before `editor.playmode start`, and `editor set_auto_tick -- --enabled false` after `editor.playmode stop`.
  Check: start play mode without it, with the editor not in front; `Time.frameCount` unchanged across two evals a few seconds apart = still needed. Seen 2026-11.
- **`runtime simulate_key` does not reach UI Toolkit while the editor is not in front** (arrow keys included). Call the game's own methods instead.
  Check: in MainMenu play mode, simulate a down arrow; focus unchanged = still true. Seen 2026-11.
- **`runtime simulate_pointer` stops reaching UI Toolkit after a few clicks while the editor is not in front**, because the user's own mouse moves the same `Mouse` device; `editor focus` did not help. It takes screen pixels with the origin bottom left (screen = panel coordinates × `Screen.width / panel.visualTree.worldBound.width`): `runtime simulate_pointer -- --x <x> --y <y> --action click --button right`.
  Check: ten clicks on a menu button in play mode; fewer than ten arrive = still true. Seen 2026-11.
- **`capture game_view` in play mode leaves an empty `Assets/Resources` folder** and its `.meta`: delete both. (It does show UI Toolkit overlays.) `console status` gives the error and warning counts; `console get` and `console clear` exist too.
  Check: capture in play mode, then `git status`. Seen 2026-11.

## unity-mcp

- **It can disconnect mid-session.** The `unity` CLI drives the same editor; switch to it.
  Intermittent. Seen 2026-11.
- **During a compile and domain reload every call fails** with "Unity not detected (no fresh discovery files found)". It is not a crash: retry after a few seconds; `Logs/Editor.log` shows progress.
  Check: change a script and call any `Unity_*` tool during the compile. Seen 2026-11.
- **`RunCommand` rejects `System.Reflection`;** a CLI `script eval` allows it.
  Check: a `RunCommand` that calls `typeof(EditorApplication).GetMethods()`; refused = still true. Seen 2026-11.
- **`Unity_Camera_Capture` does not show UI Toolkit overlays.** Use the CLI's `capture game_view`, or in play mode `ScreenCapture.CaptureScreenshot`.
  Check: capture MainMenu in play mode with both; menu buttons missing from the first = still true. Seen 2026-11.
- **Edit Mode tests from `RunCommand`:** `UnityEditor.TestTools.TestRunner.Api.TestRunnerApi` with an `ICallbacks` class and `ExecutionSettings.runSynchronously = true`; the results are there when `Execute` returns.
  Check: run it; results returned = still works. Seen 2026-11.

## The editor

What Unity does that a driving tool could absorb but does not yet.

- **Files that never compile.** Scripts and asmdefs written while the editor was still in a long first refresh (after starting with compile errors and leaving safe mode) got `.meta` files but never entered compilation: the `.rsp` in `Library/Bee/artifacts/*.dag/` kept the old source list, and a forced reimport did not help. What worked: move those files with their `.meta` out of `Assets`, refresh, move them back, refresh.
  Rare. Seen 2026-11.
- **Win32 error 1224** (file mapped by the importer) when overwriting an imported asset right after a reload: run the step again.
  Intermittent. Seen 2026-11.
- **Edit Mode does not tick between commands.** With the editor in the background, `[ExecuteAlways]` `Update` and `EditorApplication.delayCall` do not run between `unity command` calls, even with auto tick on; `EditorApplication.update` only ticks while a command is being answered, so an edit seems to have no effect. Flush the delay queue from a later eval with `typeof(EditorApplication).GetMethod("Internal_CallDelayFunctions", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null)`. `ObjectChangeEvents` for edits made in an eval are published only after it returns.
  Check: with the editor not in front, an eval that queues a `delayCall` writing a scratch file; the file still missing at the next eval = still true. Seen 2026-11.
- **Keys queued with `InputSystem.QueueStateEvent`** do not reach the game while the editor is not in front.
  Check: in MainMenu play mode, open Settings, queue Escape; still on Settings = still true. Seen 2026-11.
- **UI Toolkit `generateVisualContent` only runs when a frame is rendered,** so a loop in one eval that changes the view many times paints only the last state. Per state: one eval, then a capture.
  Check: in one eval, add an element whose `generateVisualContent` counts calls and `MarkDirtyRepaint` it three times; a count of 0 at return = still true. Seen 2026-11.
- **TextMeshPro text set from code in Edit Mode** has no vertices until a render rebuilds it: call `ForceMeshUpdate(true, true)` on each label before a capture.
  Check: in the Sandbox scene, set a label's text from an eval; `textInfo.characterCount` or the mesh's vertex count 0 = still true. Seen 2026-11.
- **Several synthetic presses in one eval** (one frame) can leave a button drawn with its pressed tint in the next capture although `resolvedStyle` is normal. One press per call avoids it.
  Check: two `NavigationSubmitEvent`s to a menu button in one eval, then capture. Seen 2026-11.
- **An asset reference taken before `EditorSceneManager.NewScene`** can go stale in editor code, and assigning it afterwards silently stores null: load the asset again by path after the new scene. `EditorUtility.SetDirty` a ScriptableObject changed through `SerializedObject` before `AssetDatabase.SaveAssets`, or it is not written.
  Check: in an eval, load `FleetStyle.asset`, call `NewScene`, test the reference for null. Seen 2026-11.

### Modal dialogs

A modal dialog blocks every `unity command` until it is answered.

- **"Scene modified externally: Reload / Ignore"** appears when an open scene's file is replaced on disk, for example by `git checkout`. Open an empty scene first (`EditorSceneManager.NewScene`), change the file, then open the scene again. Close a scene the same way before editing its YAML on disk.
  Check: open a scratch scene, change its file on disk, refresh; the dialog = still true. Seen 2026-11.
- **`EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()` opens a save dialog** when the open scene is dirty, also right after an eval that edited and saved, since the undo flush marks it dirty again. Save the scene first.
  By design.
- **Clicking a dialog away** when one is already up: a PowerShell script that `EnumWindows` for the Unity process, finds class `#32770`, then the child `Button` with the wanted text, and sends it `BM_CLICK` (`0x00F5`) with `SendMessage`.
  By design (a technique, kept while the dialogs above exist).

## By design

How Unity, UI Toolkit and Mono work. Easy to get wrong from an eval; only the names are rechecked.

- **Never run Edit Mode tests in play mode,** and never start play mode during a run: the runner swaps in an empty scene, the Game view goes blank, and it logs "This cannot be used during play mode".
- **Reimporting a `.uss` or `.uxml` in play mode** makes `UIDocument` rebuild its tree; references cached from the old tree go stale.
- **`ScreenCapture.CaptureScreenshot`** writes at the end of the frame: read the file in a later step.
- **`PlayModeWindow.SetCustomRenderingResolution`** leaves a named custom size in the user's Game view list; tell the user if you used it.
- **A ScriptableObject field set through `SerializedObject` to an in-memory Mesh or Material** (never saved as an asset) silently stays null. `AssetDatabase.CreateAsset` it under a scratch folder in `Assets` and delete the folder afterwards.
- **Entering play mode or saving writes ScriptableObjects edited in memory** to disk, also mid-test. Put the values back, `AssetDatabase.SaveAssetIfDirty` the asset, and check `git diff`.
- **UI Toolkit events sent from code** (`PointerEnterEvent`, `PointerMoveEvent`, `PointerDownEvent.GetPooled(Event)`, `NavigationMoveEvent`, `NavigationSubmitEvent`) need `e.target = element` before `element.SendEvent(e)`; without it pointer events throw a NullReferenceException in `PreDispatch`.
- **A synthetic pointer move can make the panel send a second, real enter,** so hover counts may read double.
- **`PointerEnterEvent` trickles down and does not bubble,** so a root `TrickleDown` listener sees every enter. Propagation flags can be read by reflection on `EventBase` (`propagation`, `tricklesDown`, `bubbles`).
- **`PointerCaptureHelper.GetCapturingElement(panel, id)`** (not `panel.GetCapturingElement`) shows a stuck pointer capture.
- **`VisualElement.GetClasses()` order** is not the order the classes were added, and differs between editor sessions: sort before comparing across sessions.
- **Unity's Mono does not always write the shortest round-trip text for a double:** `ToString("R")` gave `4.9999999999999991` and `0.33333333333333331`.

## Agent shells

- **In Claude Code's Bash tool, a heredoc (`<<'EOF'`) with an apostrophe anywhere in it fails** with "unexpected EOF". Write scripts with a file tool instead.
  Check: run a three-line heredoc containing `it's` through `cat`. Seen 2026-11.

## Rechecking

Run a recheck when Unity, the `unity` CLI or a package in the table above changes (the pull request that upgrades it does this), or when asked: "recheck the Unity notes", or `/recheck-unity-notes` in Claude Code. It covers this page and [Driving the Unity editor from an agent](agent-unity-automation.md).

1. **Versions.** Read `ProjectSettings/ProjectVersion.txt`, `unity --version` and `Packages/manifest.json` (`com.unity.pipeline`, `com.unity.ai.assistant`) and compare them with the table above.
2. **Quick pass, always, no editor.** Check that every type, member, file, path, menu item, scene and PlayerPrefs key both pages name still exists: search the repository, and `Library/PackageCache` for package sources. Fix renames; delete entries whose subject is gone.
3. **Full pass, only when a version changed or it was asked for.** Ask the user first: it drives their open editor (play mode, captures, scratch scenes and assets) and takes a while. Have them save their open scenes, and save `git status --porcelain` before starting. Then:
   - Run every **Check**. Still happens: set **Seen** to this month. Fixed: delete the entry, and its mentions in the other page. Behaves differently: rewrite the entry and its check. Could not run: leave it and say why in the handover.
   - **Intermittent** entries: set **Seen** if one showed up anywhere during the recheck. Delete one when no full recheck has seen it for six months, or the release notes name the fix.
   - **Rare** entries: keep unless the release notes name the fix. **By design** entries: not run.
   - Compare what the full pass changed on disk with the restore table in [Driving the Unity editor from an agent](agent-unity-automation.md#restoring-side-effects): add rows for files it changed that the table lacks. Do not remove a row only because the recheck did not trigger it.
4. **Clean up.** Restore side effects by that table, delete scratch folders, turn auto tick off, leave play mode, and compare `git status --porcelain` with the saved one.
5. **Record.** Update the version table and the "Last full recheck" line (quick pass only: leave that line). Commit on `claude/recheck-unity-notes` and open a pull request whose description lists each entry as kept, updated, deleted or not run, with the reason for the last.
