---
name: recheck-unity-notes
description: Recheck the Unity editor automation notes (docs/unity-tool-workarounds.md and docs/agent-unity-automation.md) against the current repository, tool versions and open editor, then update or remove entries that no longer hold. Use when asked to check whether these notes or workarounds are still relevant, or after Unity, the unity CLI or an editor package was upgraded.
---

# Recheck the Unity notes

The procedure lives in the repository so every agent follows the same one: do exactly what `docs/unity-tool-workarounds.md` > **Rechecking** says. Read that page and `docs/agent-unity-automation.md` whole first.

- `/recheck-unity-notes quick` runs the version comparison and the quick pass only.
- Without an argument, also run the full pass if a version changed, after asking the user (it drives their open editor).
- Use the upgrade branch when rechecking an upgrade. For a standalone pass use `<agent>/recheck-unity-notes`. Follow `AGENTS.md` for the commit, pull request and handover.
