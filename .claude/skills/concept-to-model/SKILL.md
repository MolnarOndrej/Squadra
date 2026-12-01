---
name: concept-to-model
description: Build a 3D model in Blender from an approved concept image, for a Squadra look (a unit, a world, any visual): reference pack generated with Codex, numbered part map, measured blockout compared with the concept, part-by-part review boards. Use when asked to model, rebuild or refine a look from concept art, or to match a model to a concept image.
---

# From a concept image to a Blender model

The procedure lives in the repository so every agent follows the same one: do what `docs/concept-to-model.md` says, phase by phase, and stop at each gate for the author's answer. Read it whole first, with `AGENTS.md` > Art pipeline.

- The tools are in `Art/ConceptToModel/`: image scripts in plain Python with Pillow and numpy, and `blender_model.py`, the shared Blender code a look's script imports. The worked example is `Art/Darts/build_drafts.py`.
- If a tool or library would make a step smoother and is missing, propose installing it with the command.
- Branch, commit, pull request and handover follow `AGENTS.md`.
