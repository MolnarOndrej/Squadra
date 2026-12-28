r"""The delivery gate for a look's model: the checks an engine cares about and the review sheets an artist orbits
with, run headless on the look's saved .blend. It joins the look's script to the scenario-blender-expert skill's
toolkit (`.claude/skills/scenario-blender-expert/scripts`: `bx_audit`, `bx_review`).

Run from the repository root with Blender 5.3:

    blender -b Art/Darts/model/dart-a.blend --factory-startup --python-exit-code 1 \
        -P Art/ConceptToModel/gate.py -- --root Dart --out <dir> [--exclude Plume,Flame,Puff,.Jet.] [--res 400] \
        [--closeups Engine,Gun.L] [--mirror y]

`--root` is the empty the look's parts hang under; every mesh under it is a part, except those whose names hold
one of `--exclude` (effects such as plumes, which are not surfaces). `--mirror` is the axis the look is mirrored
across (x, y or z; the Dart's is y, its left along +Y); without it no symmetry is checked. It writes into `--out`:

- `gate.json`: `bx_audit.deliverable` with the game profile (floating parts, parts inside out, faces pointing
  inward, z-fighting, unapplied scale, missing UVs), `bx_audit.audit` per part, the normals leaning far off their
  faces and, with `--mirror`, each part's share of vertices with a mirror partner;
- `review.png`: silhouette, matcap and wire from the front, right, three-quarter, back and top;
- `culled.png`: the matcap again with back faces hidden, as Unity draws them, on magenta: a face pointing inward
  shows as a hole;
- `closeup-<part>.png` for each of `--closeups`: that part framed close, matcap with and without back faces, from
  the front, right, three-quarter and back. A whole-model sheet is too small to show a part's holes or smears.

The per-part lines leave out what the look's scripts make on purpose: vertices split along sharp edges (so the
normals stay sharp in Unity) and solids that overlap one another (a gun's ribs sunk into its receiver). Both stay
in `gate.json`.

It prints `GATE PASS` or `GATE FAIL` with the errors, and exits with 2 on a failure. Read both sheets before
showing the author anything (docs/concept-to-model.md).
"""

import json
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(HERE, "..", "..", ".claude", "skills", "scenario-blender-expert", "scripts"))
import bx_audit  # noqa: E402
import bx_review  # noqa: E402

VIEWS = ("front", "right", "threequarter", "back", "top")


def arguments():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = dict(zip(argv[::2], argv[1::2]))
    if "--root" not in args or "--out" not in args:
        raise SystemExit("Squadra: gate.py needs --root <empty> and --out <dir>")
    excluded = [e for e in args.get("--exclude", "").split(",") if e]
    closeups = [c for c in args.get("--closeups", "").split(",") if c]
    mirror = "xyz".index(args["--mirror"]) if "--mirror" in args else None
    return args["--root"], args["--out"], excluded, int(args.get("--res", "400")), closeups, mirror


def parts(root_name, excluded):
    root = bpy.data.objects.get(root_name)
    if root is None:
        raise SystemExit("Squadra: no object named " + root_name)
    return [o for o in root.children_recursive
            if o.type == "MESH" and not any(e in o.name for e in excluded)]


# What the look's scripts make on purpose; see the module's notes.
EXPECTED = ("duplicate verts", "self-intersecting face pairs", "vertices with 6+ edges")


def focus(obj):
    """The sphere round a part, for a close-up."""
    from mathutils import Vector
    corners = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    centre = sum(corners, Vector()) / 8
    return tuple(centre), max((c - centre).length for c in corners) * 1.15


def main():
    root, out, excluded, res, closeups, mirror = arguments()
    os.makedirs(out, exist_ok=True)
    meshes = parts(root, excluded)
    gate = bx_audit.deliverable(meshes, profile="game")
    # Hard-surface parts are triangulated for the engine and do not deform, so quads and poles do not count.
    audits = {}
    for obj in meshes:
        report = bx_audit.audit(obj)
        audits[obj.name] = {"verdict": bx_audit.verdict(report, deforming=False),
                            "triangles": report.get("tris"), "faces": report.get("faces")}
    leaning = leaning_normals(meshes)
    for name, found in leaning.items():
        if found["tipped"]:
            gate["errors"].append("%s: %d corner normals point away from their face (first at %s): the face shades "
                                  "as if lit from behind" % (name, found["tipped"], found["tipped_at"]))
        if found["leaning"]:
            gate["warnings"].append("%s: %d corner normals lean more than %d degrees off their face (first at %s): "
                                    "smeared shading" % (name, found["leaning"], LEAN_WARNING, found["leaning_at"]))
    gate["pass"] = not gate["errors"]
    symmetry = mirror_partners(meshes, mirror) if mirror is not None else {}
    for name, share in symmetry.items():
        print("SYMMETRY", name, "%.1f%%" % share)
        if share < SYMMETRY_WARNING:
            gate["warnings"].append("%s: only %.1f%% of its vertices have a partner across %s = 0"
                                    % (name, share, "xyz"[mirror]))
    with open(os.path.join(out, "gate.json"), "w", encoding="utf-8") as f:
        json.dump({"deliverable": gate, "parts": audits, "leaning normals": leaning, "symmetry %": symmetry}, f,
                  indent=1, default=str)

    sheet = bx_review.review(meshes, out, views=VIEWS, modes=("silhouette", "matcap", "wire"), res=res)
    os.replace(sheet, os.path.join(out, "review.png"))
    sheet = bx_review.review(meshes, out, views=VIEWS, modes=("matcap",), res=res, culling=True)
    os.replace(sheet, os.path.join(out, "culled.png"))
    for name in closeups:
        part = bpy.data.objects[name]
        rows = []
        for culling in (False, True):
            sheet = bx_review.review(meshes, out, views=VIEWS[:4], modes=("matcap",), res=res, focus=focus(part),
                                     culling=culling)
            row = os.path.join(out, "_row%d.png" % len(rows))  # every sheet is written under the same name
            os.replace(sheet, row)
            rows.append(row)
        stack(rows, os.path.join(out, "closeup-" + name + ".png"))

    for name, audit in audits.items():
        shown = [v for v in audit["verdict"] if not any(v.endswith(e) for e in EXPECTED)]
        if shown:
            print("PART", name, "; ".join(shown))
    for warning in gate["warnings"]:
        print("WARNING", warning)
    for error in gate["errors"]:
        print("ERROR", error)
    print("GATE", "PASS" if gate["pass"] else "FAIL", "-", len(meshes), "parts,", len(gate["errors"]), "errors,",
          len(gate["warnings"]), "warnings")
    if not gate["pass"]:
        sys.exit(2)


# A corner normal tipped past a right angle from its face shades that face as if lit from behind; one leaning past
# LEAN_WARNING smears the light across it. Both came from a look's own normals: the Dart's set_normals tipped them
# over round its cones' tips before it limited how far a normal may lean.
LEAN_WARNING = 60


def leaning_normals(meshes):
    """Per part, how many corner normals lean past LEAN_WARNING degrees and past 90 off their face, and where the
    first of each is (world space)."""
    found = {}
    for obj in meshes:
        mesh = obj.data
        normals = mesh.corner_normals
        counts = {"leaning": 0, "tipped": 0, "leaning_at": None, "tipped_at": None}
        for polygon in mesh.polygons:
            if polygon.area <= 1e-12:
                continue
            for index in polygon.loop_indices:
                lean = math.degrees(normals[index].vector.angle(polygon.normal, 0.0))
                for kind, limit in (("tipped", 90), ("leaning", LEAN_WARNING)):
                    if lean > limit:
                        counts[kind] += 1
                        if counts[kind + "_at"] is None:
                            counts[kind + "_at"] = tuple(round(c, 4) for c in obj.matrix_world @ polygon.center)
                        break
        if counts["leaning"] or counts["tipped"]:
            found[obj.name] = counts
    return found


# A part built from one mirrored definition matches across the mirror almost vertex for vertex; well below that,
# one side was built differently. The Dart's hull matches 98.9%: the exact boolean cuts each side's wing grille a
# little differently.
SYMMETRY_WARNING = 98.0


def mirror_partners(meshes, axis):
    """Per part, the share of its vertices with a partner mirrored across `axis` = 0 (world space), within the
    toolkit's tolerance. A part named .L or .R is matched against its partner on the other side; any other part
    against itself."""
    from mathutils.kdtree import KDTree
    by_name = {obj.name: obj for obj in meshes}
    shares = {}
    for obj in meshes:
        partner = obj
        for side, other in ((".L", ".R"), (".R", ".L")):
            if side in obj.name and obj.name.replace(side, other) in by_name:
                partner = by_name[obj.name.replace(side, other)]
        points = [obj.matrix_world @ v.co for v in obj.data.vertices]
        targets = [partner.matrix_world @ v.co for v in partner.data.vertices]
        if not points:
            continue
        size = max(max(p[i] for p in points) - min(p[i] for p in points) for i in range(3)) or 1.0
        tree = KDTree(len(targets))
        for i, p in enumerate(targets):
            tree.insert(p, i)
        tree.balance()
        hits = 0
        for p in points:
            mirrored = p.copy()
            mirrored[axis] = -mirrored[axis]
            if tree.find(mirrored)[2] <= size * 1e-3:
                hits += 1
        shares[obj.name] = round(100.0 * hits / len(points), 2)
    return shares


def stack(paths, out_path):
    """Puts sheets of the same width one above the other, and removes them."""
    import numpy as np
    images = [bpy.data.images.load(p) for p in paths]
    width = images[0].size[0]
    rows = []
    for image in images:
        pixels = np.empty(image.size[0] * image.size[1] * 4, np.float32)
        image.pixels.foreach_get(pixels)
        rows.append(pixels.reshape(image.size[1], width, 4))
    joined = np.vstack(rows[::-1])  # Blender's rows run bottom up
    result = bpy.data.images.new("stacked", width, joined.shape[0], alpha=True)
    result.pixels.foreach_set(joined.ravel())
    result.filepath_raw = out_path
    result.file_format = "PNG"
    result.save()
    for image in images + [result]:
        bpy.data.images.remove(image)
    for p in paths:
        os.remove(p)


main()
