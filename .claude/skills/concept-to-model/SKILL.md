---
name: concept-to-model
description: Build a 3D model in Blender from an approved concept image, for a Squadra look (a unit, a world, any visual), from reference pack to delivery: reference pack generated with Codex, numbered part map, measured blockout compared with the concept, part-by-part review boards, hard-surface detail, UVs and baked maps, and the delivery gate before Unity. Use when asked to model, rebuild, detail or refine a look from concept art, or to match a model to a concept image.
---

# From a concept image to a Blender model

The procedure lives in the repository so every agent follows the same one: do what `docs/concept-to-model.md` says, phase by phase, and stop at each gate for the author's answer. Read it whole first, with `AGENTS.md` > Art pipeline. This skill conducts; the craft of each phase comes from the Blender skills below, and Squadra's own rules win where they differ.

## The skills each phase calls

Load a skill when its phase starts and read its stance and gates before scripting.

| Phase (docs/concept-to-model.md) | Skill | What to take from it |
| --- | --- | --- |
| Every phase | `scenario-blender-expert` | The loop: build one stage, gate it with measured checks and a review sheet, fix before advancing. `references/bpy-reliability.md` before any non-trivial script; `references/blender-5.2-deltas.md` before trusting remembered API. |
| 5. Blockout, 6. Part passes | `scenario-blender-hard-surface` | Cut first, bevel after, normals last; a 30° micro bevel with Harden Normals after every cut; every groove or wall wider than twice the bevel; pick n-gons and booleans or a quad cage by the part. Its `shading_audit`, `clamp_probe` and `cutter_report` as gates, and a close-up of every cut. |
| 7. Close-up detail and maps | `scenario-blender-uv-baking` | Every hard edge a seam; padding res/128 (16 px at 2048); texel density first; measured, not guessed, ray extrusion; unique UVs wherever baked lighting differs. |
| 7. Close-up detail and maps | `scenario-blender-texturing-shading` | Data maps Non-Color; effects as grayscale masks with contrast; edge wear and dirt from baked curvature and occlusion, not from live Bevel or AO nodes, which are noisy. |
| 8. Assembly and handover | `scenario-blender-export` | FBX to Unity: axes, scale, materials and a re-import check of the written file. |
| 5 to 8, before every review | `Art/ConceptToModel/gate.py` | The delivery gate (`bx_audit.deliverable`, game profile) and the review sheets, with back faces hidden as Unity draws them, and close-ups of named parts. |

## How they fit Squadra

- **Headless only:** `blender --background --factory-startup --python <script>`, from the repository root, as AGENTS.md says. Skip what the skills say about the Scenario plugin, its MCP server, `skill_get` or a live GUI session. A sibling skill they name that is not in `.claude/skills` (retopology, lighting) is not needed for a script-built hard-surface look: go without it and say so.
- **Imports:** a script adds `.claude/skills/<skill>/scripts` to `sys.path`, found from its own location (`gate.py` shows how), and imports `bx_audit`, `bx_review`, `bx_hardsurface`, `bx_uvbake`, `bx_materials` or `bx_export`.
- **Blender 5.3:** the skills were tested on 5.2.1. Check an API against 5.3 when it fails, and note a difference in `docs/concept-to-model.md`.
- **Units:** the skills work in metres at real size (bevel widths in millimetres). A Squadra model is built in its own units (a Dart is one unit long): convert through the look's real size in the brief, or use the skills' relative rules (a micro bevel about 0.5% of the largest dimension).
- **Squadra's rules win:** sizes come from the concept (phase 4); a script builds the look and a rerun reproduces it (bakes with a fixed seed, large ones on the graphics card); normal, height and roughness maps come from geometry, never from a generated image; the author's gates stay.
- **Third-party:** the five `scenario-blender-*` skills are copied from scenario-labs/skills under the MIT license (`LICENSE.scenario-labs` beside each). Don't edit them: put what Squadra needs in `docs/concept-to-model.md`, this skill or `Art/ConceptToModel/`. Only a bug in their scripts is fixed in the copy, reported upstream and listed in the guide's Tools section, which also says how to update them.

## Tools

- `Art/ConceptToModel/`: the image scripts in plain Python with Pillow and numpy, `blender_model.py` (the shared Blender code a look's script imports) and `gate.py` (the delivery gate). The worked example is `Art/Darts/build_dart.py`.
- If a tool or library would make a step smoother and is missing, propose installing it with the command.
- Branch, commit, pull request and handover follow `AGENTS.md`.
