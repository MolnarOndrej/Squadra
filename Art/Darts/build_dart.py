"""Builds the Dart's close-up model, design A, interceptor: the stage 1 draft with full detail, its baked maps,
the parts the engine states drive, and the export for Unity, and renders it for review.

Run from the repository root with Blender 5.3, headless and without local add-ons:

    blender --background --factory-startup --python Art/Darts/build_dart.py

Options after `--`: `--no-render` only saves the .blend file, the export and the textures; `--renders <dir>`
renders into another folder, with the maps in its `textures` folder, without saving the .blend, the export or
the textures (for looking before replacing them); `--compare <dir>` only renders the views compared with the concept into that
folder, from the model before its detail and bakes, which is quick.

What it writes (see Art/Darts/README.md for how to read the pictures):

    Art/Darts/model/dart-a.blend          the close-up model: hull, engine, retro jets, guns, shield emitter,
                                          their plumes and puffs, mount points and muzzle points, nose along
                                          +X, top along +Z, with the baked maps packed in
    Art/Darts/renders/a/*.png             close-ups, parts, gameplay-size colors, banking, the comparison with
                                          today's Darts, and the comparisons with the concept
    Assets/Squadra/Visuals/Models/Dart/Dart.fbx
    Assets/Squadra/Visuals/Models/Dart/Textures/Dart{BaseColor,Mask,Normal}.png
                                          the close-up model and its maps, for the Dart look

The specifications are specifications/dart-look-stage-1-concept-spec.md (the design) and
specifications/dart-look-stage-2-close-up-model-spec.md (the close-up model). A change made by hand in the
.blend goes back into this script: the .blend file is rebuilt from scratch on every run.
"""

import math
import os
import sys
import time

import bmesh
import bpy
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
# The shared Blender code for building a model from its concept (docs/concept-to-model.md). No bytecode
# cache, so nothing is left beside it in the repository.
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(HERE, "..", "ConceptToModel"))
from blender_model import (PLAYER_COLORS, STUDIO_BACKGROUND, VOID, Part, add_camera, battlefield_rig,  # noqa: E402
                           bmesh_object, carve, compare_with_concept, empty, enlarge, hex_linear, join,
                           load_rgb, make_material, mirror_y, mirrored, oriented_box, render, render_cell,
                           save_rgb, save_rgba, setup_scene, signed_area, solid, studio_rig, triangulate)
MODEL_DIR = os.path.join(HERE, "model")
RENDERS_DIR = os.path.join(HERE, "renders")
# The close-up model for the Dart look (specifications/dart-look-stage-2-close-up-model-spec.md). Unity imports it
# with the look's own materials in place of the ones it names; nothing in a mission or the Sandbox uses it yet.
EXPORT_DIR = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Models", "Dart")
EXPORT_PATH = os.path.join(EXPORT_DIR, "Dart.fbx")
TEXTURE_DIR = os.path.join(EXPORT_DIR, "Textures")

# A Sandbox capture from the game at the starting view's scale (10 world units high at 1920x1080), the scale
# the comparison pictures are made at. It comes from the game's renderer; README.md says how it was taken.
SANDBOX_CAPTURE = os.path.join(RENDERS_DIR, "sandbox-10-units-high.png")
PIXELS_PER_WORLD_UNIT = 108.0

# A Dart is built one Blender unit long, from tail (x = -0.5) to nose (x = +0.5). At gameplay size it is
# drawn this many pixels long; the specification asks for about 16 to 24 at the starting view.
GAMEPLAY_LENGTHS = (16, 20, 24)
GAMEPLAY_LENGTH = 20
BANK_ANGLES = (0, 30, 60)
GAMEPLAY_BANK_ANGLES = (30, 50)

# Round parts are turned with this many segments: enough that no facet shows on a rim at the Showcase's closest
# view, where the Dart fills about half the screen's height.
ROUND = 64          # the engine
GUN_ROUND = 32      # the guns, their bays and the shield emitter
SMALL_ROUND = 24    # the retro jets, the screws and the needle

# The baked maps: one square atlas shared by the hull and every part. At the Showcase's closest view the Dart is
# about 540 pixels long on a 1080p screen, and this gives about four texels to each of those pixels.
TEXTURE_SIZE = 2048


# ---------------------------------------------------------------------------------------------------------
# The Dart's materials

PAINT, GUNMETAL, GRAPHITE, HEAT_RIM, NOZZLE_INSIDE, EYE, ENGINE_GLOW, CHARGE_GLOW, SHIELD_NODE, MARKER, \
    LABEL, LEADER = range(12)

# The guns' charge glow has a color of its own: not an owner's, not the sensor eye's cyan, not the engine's
# hot white. Per-Dart battles will give shots one look and the charge glow follows it; until then this
# placeholder only has to stand apart.
CHARGE_COLOR = 0xFF3CA0

# What each surface is made of, baked into the maps: linear base color, metallic and roughness. Painted areas
# take the owner's color at runtime; their base color is the grime the paint is multiplied by.
SURFACES = {
    PAINT: ((0.96, 0.96, 0.96), 0.0, 0.50),
    GUNMETAL: (hex_linear(0x5A6068), 0.65, 0.42),
    GRAPHITE: (hex_linear(0x2C3036), 0.35, 0.62),
    HEAT_RIM: (hex_linear(0x4A3528), 0.85, 0.38),
    NOZZLE_INSIDE: (hex_linear(0x1C1D22), 0.70, 0.50),
    SHIELD_NODE: (hex_linear(0x6E757E), 0.55, 0.30),
    EYE: (hex_linear(0x7FEFFF), 0.0, 0.3),
    ENGINE_GLOW: (hex_linear(0xFFE2B8), 0.0, 0.4),
    CHARGE_GLOW: (hex_linear(0xB07848), 0.9, 0.35),
}
BARE_METAL = hex_linear(0x8C9299)   # where the paint is worn through, and on worn metal edges

# The materials the export carries, by name; Unity puts the Dart look's own in their place. Every surface the
# maps describe is one hull material; the glows and the plumes have their own, since they are set at runtime.
HULL, EXPORT_EYE, EXPORT_ENGINE_GLOW, EXPORT_CHARGE_GLOW, PLUME = range(5)
EXPORT_SLOT = {PAINT: HULL, GUNMETAL: HULL, GRAPHITE: HULL, HEAT_RIM: HULL, NOZZLE_INSIDE: HULL,
               SHIELD_NODE: HULL, EYE: EXPORT_EYE, ENGINE_GLOW: EXPORT_ENGINE_GLOW,
               CHARGE_GLOW: EXPORT_CHARGE_GLOW}


def make_materials():
    materials = [None] * 12
    materials[PAINT] = make_material("DartPaint", hex_linear(0x3FA9FF), 0.0, 0.62)
    materials[GUNMETAL] = make_material("DartGunmetal", hex_linear(0x50565E), 0.5, 0.55)
    materials[GRAPHITE] = make_material("DartGraphite", hex_linear(0x2A2E34), 0.5, 0.6)
    materials[HEAT_RIM] = make_material("DartHeatRim", hex_linear(0x3A2A22), 0.9, 0.42)
    materials[NOZZLE_INSIDE] = make_material("DartNozzleInside", hex_linear(0x101114), 0.8, 0.5)
    materials[EYE] = make_material("DartSensorEye", hex_linear(0x7FEFFF), 0.0, 0.3, hex_linear(0x5CE6FF), 2.5)
    materials[ENGINE_GLOW] = make_material("DartEngineGlow", hex_linear(0xFFE2B8), 0.0, 0.4,
                                           hex_linear(0xFFD7A0), 30.0)
    materials[CHARGE_GLOW] = make_material("DartChargeGlow", hex_linear(0xB07848), 0.9, 0.35,
                                           hex_linear(CHARGE_COLOR), 0.0)
    materials[SHIELD_NODE] = make_material("DartShieldNode", hex_linear(0x6A7078), 0.5, 0.4)
    materials[MARKER] = make_material("ReviewMarker", (0, 0, 0), 0.0, 1.0, hex_linear(0xFFD166), 4.0)
    materials[LABEL] = make_material("ReviewLabel", (0, 0, 0), 0.0, 1.0, hex_linear(0xE6ECFF), 1.0)
    materials[LEADER] = make_material("ReviewLeader", (0, 0, 0), 0.0, 1.0, hex_linear(0x8791B0), 0.8)
    return materials


def set_paint(materials, color_hex):
    """The owner's color, on the hull's preview material once the maps are baked, on the draft's paint before."""
    paint = bpy.data.materials.get("DartHull")
    if paint is not None:
        paint.node_tree.nodes["Paint"].outputs[0].default_value = (*hex_linear(color_hex), 1.0)
        return
    bsdf = materials[PAINT].node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*hex_linear(color_hex), 1.0)


def set_charge(materials, amount):
    """The guns' charge glow, from none (bare hardware) to full."""
    bsdf = materials[CHARGE_GLOW].node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Emission Strength"].default_value = 14.0 * amount


# ---------------------------------------------------------------------------------------------------------
# Draft A, interceptor, measured from the concept (Art/Darts/reference/dart-concept-a2-interceptor.png) and
# the generated turnaround and detail sheets beside it. One unit runs from the nose tip to the rear corner of
# the wingtips; the wings' mid-plane is z = 0, where the blue upper body meets the grey lower body.

# The left half of the outline from above, from the nose round to the tail centre (measured from the
# concept's top view: the nose ledge, the kink where the wing's leading edge starts, the cut wingtip, the
# trailing edge, the small tail fin and the wing root at the engine collar). The concept is drawn very slightly
# tilted, its nose about 6 pixels above the line between its wingtips, so the nose ledges are measured across
# both edges (full width halved), not from that line.
A_OUTLINE = [(0.470, 0.0), (0.440, 0.0145), (0.400, 0.024), (0.350, 0.0345), (0.300, 0.0452), (0.250, 0.0573),
             (0.200, 0.0719), (0.150, 0.0846), (0.111, 0.0935), (-0.016, 0.120), (-0.439, 0.313),
             (-0.500, 0.313), (-0.448, 0.160), (-0.492, 0.137), (-0.489, 0.130), (-0.448, 0.122), (-0.414, 0.114),
             (-0.398, 0.107), (-0.387, 0.084), (-0.385, 0.060), (-0.385, 0.0)]

# The blue wing panel (left half), traced from the concept's paint (the trailing edge's grey band by eye,
# where shading hid the paint from the trace); its inner edge runs under the body.
A_WING_PANEL = [(-0.474, 0.300), (-0.447, 0.300), (-0.327, 0.246), (-0.262, 0.208), (-0.257, 0.201),
                (-0.209, 0.178), (-0.085, 0.132), (-0.026, 0.117), (0.086, 0.0895), (0.158, 0.0745), (0.158, 0.041),
                (0.158, 0.02), (-0.13, 0.02), (-0.13, 0.073), (-0.308, 0.079), (-0.330, 0.117), (-0.351, 0.155),
                (-0.430, 0.178)]

# The body's cross-sections: (x, top half width, top height, shoulder half width, keel half width, keel depth).
# The shoulder is where the blue upper body meets the grey lower body, level with the wing root's top.
# The first section stands just ahead of the wing's root edge (x = -0.385), inside the tail housing, so the body's
# tail cap and the wing's root edge never lie in one plane and flicker.
A_BODY = [(-0.3835, 0.028, 0.056, 0.050, 0.032, 0.046),
          (-0.326, 0.028, 0.078, 0.056, 0.034, 0.050),
          (-0.250, 0.028, 0.082, 0.056, 0.033, 0.048),
          (-0.185, 0.027, 0.085, 0.054, 0.032, 0.047),
          (-0.070, 0.026, 0.087, 0.051, 0.030, 0.045),
          (0.060, 0.023, 0.086, 0.043, 0.027, 0.041),
          (0.180, 0.019, 0.078, 0.031, 0.023, 0.035),
          # Extra sections where the nose ledges ease down, so the body's shoulder follows that curve and the
          # cover laid over it fits.
          (0.210, 0.01775, 0.071, 0.02975, 0.0215, 0.033),
          (0.240, 0.0165, 0.064, 0.0285, 0.020, 0.031),
          (0.260, 0.01567, 0.0593, 0.02767, 0.019, 0.02967),
          (0.300, 0.014, 0.050, 0.026, 0.017, 0.027),
          (0.400, 0.008, 0.027, 0.020, 0.010, 0.017),
          (0.465, 0.004, 0.012, 0.012, 0.006, 0.009),
          (0.490, 0.0015, 0.006, 0.006, 0.003, 0.004)]
A_TOP_PAINT_FROM = -0.326    # the top of the body is painted ahead of the grey tail section
A_SIDE_PAINT_FROM = -0.185   # its upper sides are painted ahead of the grilles

A_WING_ROOT = 0.040          # wing thickness on the centre line
A_WING_TAPER = 0.075         # thinner by this much per unit of span
A_EDGE_GROOVE = 0.0012       # how deep the groove runs along the side of the wing's edge
A_NOSE_TAPER_FROM = 0.160    # ahead of this the nose ledges thin toward the tip
A_NOSE_TAPER = 0.100
A_LEDGE_FLAT_FROM = 0.260    # from here to the nose the ledges' top is a flat plate, just below the barrels
A_LEDGE_TOP = 0.0025
A_EDGE_BAND = 0.006          # the chamfer round the wing's thick edge
A_PANEL_DEPTH = 0.0025       # how deep the blue panels sit in the grey frame

A_GUN = (0.180, 0.047, 0.0070)       # rear of each gun, its axis below the nose ledge's top
# The bore the feed pipe comes out of: wider than the pipe, and under the nose ledge's top, which slopes down
# from the spine toward the edge there.
A_GUN_BORE = 0.0060
A_RETRO = (0.262, 0.042, -0.0272)    # front of each retro jet's pod, hanging under the nose ledge
A_ENGINE = (-0.377, 0.0, 0.0)        # front of the engine collar
A_SHIELD_X = -0.064
# The two blocks beside the spine: front and back, and how far out they reach.
A_BLOCK = (0.016, 0.071, 0.058)


def block_top(x):
    """The blocks' flat top: a little below the crease between the spine's side and its ledge."""
    tw, ht, sw, kw, kb = body_section(x)
    hs = shoulder_height(x, sw)
    return upper_crease(tw, ht, sw, hs)[1] - 0.002
# The sensor vent behind the nose: (x, half width, depth) from its square back to its point.
A_VENT = [(0.408, 0.0048, 0.0075), (0.446, 0.0048, 0.0035), (0.462, 0.0, 0.0005)]


def wing_thickness(x, y):
    t = A_WING_ROOT - A_WING_TAPER * abs(y)
    if x > A_NOSE_TAPER_FROM:
        t -= A_NOSE_TAPER * (x - A_NOSE_TAPER_FROM)
    return max(t, 0.003)


def wing_top(x, y, edge=False):
    """The height of the wing's top: thick at the root and still thick at the tips, then from the gun bays
    forward easing down to the nose ledges' flat top, which runs to the nose just below the barrels."""
    half = wing_thickness(x, y) / 2
    # A thick edge all round, squarer still at the trailing edges and tail fins.
    rear = max((0.85 if x < -0.38 else 0.75) * half, 0.0015) if edge else half
    if x <= A_NOSE_TAPER_FROM:
        return rear
    flat = A_LEDGE_TOP - (0.0012 if edge else 0.0)
    f = min(1.0, (x - A_NOSE_TAPER_FROM) / (A_LEDGE_FLAT_FROM - A_NOSE_TAPER_FROM))
    return rear + (flat - rear) * f


def wing_bottom(x, y, edge=False):
    """The depth of the wing's underside, which keeps the plain taper all the way to the nose."""
    half = wing_thickness(x, y) / 2
    return max((0.85 if x < -0.38 else 0.75) * half, 0.0015) if edge else half


def body_section(x):
    """The body's cross-section at x, interpolated between the stations."""
    if x <= A_BODY[0][0]:
        return A_BODY[0][1:]
    for a, b in zip(A_BODY, A_BODY[1:]):
        if x <= b[0]:
            f = (x - a[0]) / (b[0] - a[0])
            return tuple(p + (q - p) * f for p, q in zip(a[1:], b[1:]))
    return A_BODY[-1][1:]


def shoulder_height(x, shoulder):
    return min(wing_top(x, shoulder), 0.4 * body_section(x)[1])


def body_profile(x, tw, ht, sw, kw, kb):
    """Flat top, two facets down each upper side to the shoulder, a short upright side and a chamfer to the
    flat keel."""
    hs = shoulder_height(x, sw)
    mw, mh = upper_crease(tw, ht, sw, hs)
    right = [(tw, ht), (mw, mh), (sw, hs), (sw, -0.3 * kb), (kw, -kb)]
    return right + [(-y, z) for y, z in reversed(right)]


def upper_crease(tw, ht, sw, hs):
    """Where the spine's steep side meets the lower ledge that runs out to the wing root. The ledge carries
    the grilles at the rear and the two blocks."""
    return tw + 0.45 * (sw - tw), hs + 0.25 * (ht - hs)


def build_wing(materials):
    """The wing and nose ledges as one solid grey frame: thick at the root and still thick at the tips, with
    a chamfered edge, and the nose ledges a flat plate from the gun bays to the nose. The top is planar on each
    side of the centre line behind the nose, so the paint panels sit flat in their pockets."""
    bm = bmesh.new()
    outline = mirrored(A_OUTLINE)
    if signed_area(outline) < 0:
        outline = outline[::-1]
    face = bm.faces.new([bm.verts.new((x, y, 0)) for x, y in outline])
    bm.normal_update()
    bmesh.ops.inset_region(bm, faces=[face], thickness=A_EDGE_BAND, depth=0, use_even_offset=True)
    # Cut lines where the top bends, and through the stretch where it eases from the wing root down to the
    # flat nose ledges, so no large face is left to be triangulated above where the formula puts it.
    for co, no in (((0, 0, 0), (0, 1, 0)), ((A_NOSE_TAPER_FROM, 0, 0), (1, 0, 0)),
                   ((A_LEDGE_FLAT_FROM, 0, 0), (1, 0, 0)), ((0.21, 0, 0), (1, 0, 0)),
                   ((0, 0.025, 0), (0, 1, 0)), ((0, -0.025, 0), (0, 1, 0))):
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=no)
    edge = {v for e in bm.edges if e.is_boundary for v in e.verts}
    depth = {}
    for v in bm.verts:
        depth[v] = wing_bottom(v.co.x, v.co.y, v in edge)
        v.co.z = wing_top(v.co.x, v.co.y, v in edge)
    top = list(bm.faces)
    for f in top:
        f.material_index = GUNMETAL
    # The underside follows the plain taper. The edge between them is a grey wall with a groove along its
    # middle.
    under = {v: bm.verts.new((v.co.x, v.co.y, -depth[v])) for v in list(bm.verts)}
    for f in top:
        bm.faces.new([under[v] for v in reversed(f.verts)]).material_index = GRAPHITE
    boundary = [e for e in bm.edges if e.is_boundary and all(v in under for v in e.verts)]
    inward = {}
    for e in boundary:
        a, b = e.verts
        along = (b.co - a.co).to_2d()
        normal = Vector((-along.y, along.x)).normalized()
        centre = e.link_faces[0].calc_center_median().to_2d()
        if normal.dot(centre - a.co.to_2d()) < 0:
            normal = -normal
        for v in (a, b):
            inward[v] = inward.get(v, Vector((0, 0))) + normal
    levels = {}
    for v, n in inward.items():
        n = n.normalized() * A_EDGE_GROOVE
        mid = (v.co.z - depth[v]) / 2
        e = (v.co.z + depth[v]) / 2
        levels[v] = [v,
                     bm.verts.new((v.co.x, v.co.y, mid + 0.25 * e)),
                     bm.verts.new((v.co.x + n.x, v.co.y + n.y, mid + 0.25 * e)),
                     bm.verts.new((v.co.x + n.x, v.co.y + n.y, mid - 0.25 * e)),
                     bm.verts.new((v.co.x, v.co.y, mid - 0.25 * e)),
                     under[v]]
    for e in boundary:
        a, b = e.verts
        for i in range(5):
            face = bm.faces.new((levels[a][i], levels[b][i], levels[b][i + 1], levels[a][i + 1]))
            face.material_index = GRAPHITE if i in (1, 2, 3) else GUNMETAL
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bmesh_object("Hull.Wing", bm, materials)


def clean(obj):
    """Removes what the boolean cuts leave behind: vertices on one another, faces of no area and faces made twice
    on the same vertices (three in the cover's nose vent), which flicker in Unity."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6)
    seen, twice = set(), []
    for face in bm.faces:
        key = frozenset(v.index for v in face.verts)
        if key in seen:
            twice.append(face)
        seen.add(key)
    bmesh.ops.delete(bm, geom=twice, context="FACES_ONLY")
    bm.to_mesh(obj.data)
    bm.free()


def drop_shared(obj, other):
    """Removes from obj the faces the other piece also has, on the same places: the cover dips into the body so no
    gap shows under its edge, and where the nose vent is shallower than that dip both were cut the same faces."""
    def key(face, matrix):
        return frozenset(tuple(round(c, 6) for c in matrix @ v.co) for v in face.verts)

    theirs = bmesh.new()
    theirs.from_mesh(other.data)
    taken = {key(f, other.matrix_world) for f in theirs.faces}
    theirs.free()
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    shared = [f for f in bm.faces if key(f, obj.matrix_world) in taken]
    bmesh.ops.delete(bm, geom=shared, context="FACES_ONLY")
    bm.to_mesh(obj.data)
    bm.free()
    return len(shared)


def remove_hidden_undersides(panels):
    """The panels' undersides lie hidden in their pockets once carved, so they take no room in the maps."""
    bm = bmesh.new()
    bm.from_mesh(panels.data)
    bm.normal_update()
    hidden = [f for f in bm.faces if f.material_index == GRAPHITE and f.normal.z < -0.9]
    bmesh.ops.delete(bm, geom=hidden, context="FACES")
    bm.to_mesh(panels.data)
    bm.free()


def build_wing_panels(materials):
    """The blue paint panels, each sunk into a pocket in the grey frame."""
    part = Part("Hull.Panels")
    for outline in (A_WING_PANEL, mirror_y(A_WING_PANEL)):
        if signed_area(outline) < 0:
            outline = outline[::-1]
        low = [part.bm.verts.new((x, y, wing_thickness(x, y) / 2 - A_PANEL_DEPTH - 0.0003)) for x, y in outline]
        high = [part.bm.verts.new((x, y, wing_thickness(x, y) / 2 - 0.0009)) for x, y in outline]
        part.bm.faces.new(list(reversed(low))).material_index = GRAPHITE
        part.bm.faces.new(high).material_index = PAINT
        for i in range(len(outline)):
            j = (i + 1) % len(outline)
            part.bm.faces.new((low[i], low[j], high[j], high[i])).material_index = GRAPHITE
    return part.finish(materials)


# The raised grey armour over each tail fin and the chevron that runs from it toward the engine (left
# half): flush with the wing's trailing edge and fin outside, its inner edge an even 0.024 inside the
# chevron's edge from the fin to the engine.
A_TAIL_ARMOUR = [(-0.448, 0.160), (-0.492, 0.137), (-0.489, 0.130), (-0.448, 0.122), (-0.414, 0.114),
                 (-0.398, 0.107), (-0.387, 0.084), (-0.385, 0.059), (-0.361, 0.061), (-0.364, 0.090),
                 (-0.381, 0.124), (-0.406, 0.137), (-0.4425, 0.145)]


# The armour stands this far proud of the wing's edge, so its walls never lie in the same plane as the edge's and
# flicker where they meet.
A_ARMOUR_PROUD = 0.0008


def armour_outline(outline):
    """The armour's outline with its outer side, the first eight points, which follow the wing's edge, moved out
    by A_ARMOUR_PROUD."""
    outer = outline[:8]
    cx = sum(p[0] for p in outline) / len(outline)
    cy = sum(p[1] for p in outline) / len(outline)

    def spread(points):
        return sum(math.hypot(x - cx, y - cy) for x, y in points)

    moved = max(offset_polyline(outer, A_ARMOUR_PROUD), offset_polyline(outer, -A_ARMOUR_PROUD), key=spread)
    return moved + list(outline[8:])


def armour_height(y):
    """How far the armour stands above the wing: highest beside the engine, low at the fin tips."""
    return 0.003 + 0.20 * max(0.0, 0.15 - abs(y))


def build_tail(materials):
    """The hull's pieces that nothing is carved from: the boxy grey housing ahead of the engine collar,
    which the blue spine grows out of, the raised armour over the tail fins, standing tallest beside the
    engine, and the sensor blade in the nose vent."""
    part = Part("Hull.Tail")
    # Housing: an octagonal block as wide as the collar, narrowing a step toward the spine.
    for x0, x1, w, top, bottom, c in ((-0.386, -0.340, 0.057, 0.062, -0.054, 0.018),
                                      (-0.340, -0.318, 0.052, 0.064, -0.048, 0.017)):
        points = []
        for x in (x0, x1):
            for y, z in ((w - c, top), (w, top - c), (w, bottom + c), (w - c, bottom)):
                points += [(x, y, z), (x, -y, z)]
        part.convex(points, GUNMETAL)
    # A raised plate on top of the housing, as the concept shows.
    part.convex([(x, y, z) for x in (-0.372, -0.336) for y in (-0.016, 0.016) for z in (0.058, 0.067)], GUNMETAL)
    # Not carved with the body, so it stays in its vent: the sensor blade lying along the nose vent's ramped floor, thickest at the back.
    blade = []
    for x, half, rise in ((0.412, 0.0017, 0.0030), (0.430, 0.0019, 0.0024), (0.452, 0.0, 0.0010)):
        floor = vent_floor(x)
        for y in ((-half, half) if half else (0.0,)):
            blade += [(x, y, floor - 0.002), (x, y, floor + rise)]
    part.convex(blade, GUNMETAL)
    # Armour over the tail fins.
    armour = armour_outline(A_TAIL_ARMOUR)
    for outline in (armour, mirror_y(armour)):
        if signed_area(outline) < 0:
            outline = outline[::-1]
        low = [part.bm.verts.new((x, y, -wing_thickness(x, y) / 2 - 0.002)) for x, y in outline]
        high = [part.bm.verts.new((x, y, wing_thickness(x, y) / 2 + armour_height(y))) for x, y in outline]
        faces = [part.bm.faces.new(list(reversed(low)))]
        for i in range(len(outline)):
            j = (i + 1) % len(outline)
            faces.append(part.bm.faces.new((low[i], low[j], high[j], high[i])))
        part._faces(faces, GUNMETAL)
        cap = part.bm.faces.new(high)
        cap.material_index = GUNMETAL
        part.bm.normal_update()
        bevel = bmesh.ops.inset_region(part.bm, faces=[cap], thickness=0.003, depth=0.0015, use_even_offset=True)
        part._faces(bevel["faces"], GUNMETAL)
    return part.finish(materials)


# The body profile's facets, in order round the section from the top's right edge: steep side, ledge,
# upright side, chamfer, keel, then the same on the left, and the flat top.
BODY_FACETS = ("side", "ledge", "upright", "chamfer", "keel", "chamfer", "upright", "ledge", "side", "top")


def body_paint(x, facet):
    """The body's own paint, beside and under the blue cover: its top and steep sides are bare metal where
    the cover leaves them showing at the rear, painted further forward."""
    if facet in ("top", "side"):
        return PAINT if x > A_SIDE_PAINT_FROM else GUNMETAL
    if facet == "ledge":
        return GUNMETAL  # a bare-metal strip all along beside the cover
    return GUNMETAL if facet == "upright" else GRAPHITE


# The raised blue cover on the spine, seen from above: narrow where it starts above the grey tail, widest at
# the hatch, then narrowing along the nose to the tip. (x, half width), measured from the concept.
A_COVER = [(-0.330, 0.025), (-0.280, 0.029), (-0.230, 0.033), (-0.180, 0.037), (-0.130, 0.041),
           (-0.080, 0.0455), (-0.030, 0.043), (0.020, 0.040), (0.070, 0.036), (0.120, 0.033), (0.180, 0.030),
           (0.240, 0.027), (0.300, 0.024), (0.350, 0.020), (0.400, 0.016), (0.440, 0.012), (0.465, 0.008),
           (0.485, 0.0035)]
A_COVER_THICKNESS = 0.0035


def cover_width(x):
    for (x0, w0), (x1, w1) in zip(A_COVER, A_COVER[1:]):
        if x <= x1:
            return w0 + (w1 - w0) * (x - x0) / (x1 - x0)
    return A_COVER[-1][1]


def body_surface(x, y):
    """The height of the body's upper surface at x, a distance y out from the centre line."""
    tw, ht, sw, kw, kb = body_section(x)
    hs = shoulder_height(x, sw)
    mw, mh = upper_crease(tw, ht, sw, hs)
    y = abs(y)
    if y <= tw:
        return ht
    if y <= mw:
        return ht + (mh - ht) * (y - tw) / (mw - tw)
    return mh + (hs - mh) * min(1.0, (y - mw) / (sw - mw))


def build_cover(materials):
    """The raised blue cover on the spine: a plate that follows the spine's levels a little above them,
    with a stepped edge all round."""
    part = Part("Hull.Cover")
    bm = part.bm
    rings = []
    stations = sorted({x for x, _ in A_COVER} | {s[0] for s in A_BODY if A_COVER[0][0] < s[0] < A_COVER[-1][0]})
    for x in stations:
        cw = cover_width(x)
        tw, ht, sw, kw, kb = body_section(x)
        hs = shoulder_height(x, sw)
        mw, mh = upper_crease(tw, ht, sw, hs)
        # Through the spine's own creases where the cover reaches past them, so no crease pokes through.
        crease = min(mw, cw - 0.0002)
        edge = min(tw, crease - 0.0002)
        right = [(cw, body_surface(x, cw) - 0.001)] + [(y, body_surface(x, y) + A_COVER_THICKNESS)
                                                        for y in (cw, crease, edge)]
        ring = right + [(-y, z) for y, z in reversed(right)]
        rings.append([bm.verts.new((x, y, z)) for y, z in ring])
    faces = []
    n = len(rings[0])
    for a, b in zip(rings, rings[1:]):
        for j in range(n):
            k = (j + 1) % n
            faces.append(bm.faces.new((a[j], a[k], b[k], b[j])))
    faces.append(bm.faces.new(list(reversed(rings[0]))))
    faces.append(bm.faces.new(rings[-1]))
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    for f in faces:
        f.material_index = PAINT
    return part.finish(materials)


def vent_floor(x):
    """The height of the nose vent's floor at x."""
    for (x0, _, d0), (x1, _, d1) in zip(A_VENT, A_VENT[1:]):
        if x <= x1:
            depth = d0 + (d1 - d0) * (x - x0) / (x1 - x0)
            return body_section(x)[1] - depth
    return body_section(x)[1] - A_VENT[-1][2]


def build_body(materials):
    """The faceted fuselage: a blue upper body with a flat top over a grey lower body and keel, ending in
    the needle nose. The two blocks beside the spine belong to it too."""
    part = Part("Hull.Body")
    bm = part.bm
    rings = [[bm.verts.new((s[0], y, z)) for y, z in body_profile(*s)] for s in A_BODY]
    faces = []
    n = len(rings[0])
    for a, b in zip(rings, rings[1:]):
        for j in range(n):
            k = (j + 1) % n
            face = bm.faces.new((a[j], a[k], b[k], b[j]))
            face.material_index = body_paint(face.calc_center_median().x, BODY_FACETS[j])
            faces.append(face)
    for cap in (bm.faces.new(list(reversed(rings[0]))), bm.faces.new(rings[-1])):
        cap.material_index = GUNMETAL
        faces.append(cap)
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    # The needle beyond the sensor eye.
    part.lathe([(0.488, 0.0), (0.488, 0.0042), (0.509, 0.0)], [GUNMETAL, GUNMETAL], segments=SMALL_ROUND)
    # The two blocks beside the spine: each a wedge whose inner face lies on the spine's ledge, standing on
    # a base flange on the wing root.
    for sign in (1, -1):
        wedge, flange = [], []
        for x in (A_BLOCK[0], A_BLOCK[1]):
            tw, ht, sw, kw, kb = body_section(x)
            hs = shoulder_height(x, sw)
            mw, mh = upper_crease(tw, ht, sw, hs)
            top = block_top(x)
            inner = mw + (sw - mw) * (mh - top) / (mh - hs) + 0.0008
            wedge += [(x, sign * inner, top), (x, sign * A_BLOCK[2], top), (x, sign * A_BLOCK[2], hs - 0.003),
                      (x, sign * (sw + 0.0008), hs - 0.003)]
        for x in (A_BLOCK[0] - 0.004, A_BLOCK[1] + 0.004):
            hs = shoulder_height(x, body_section(x)[2])
            flange += [(x, sign * y, z) for y in (body_section(x)[2], A_BLOCK[2] + 0.004)
                       for z in (hs - 0.003, hs + 0.0035)]
        part.convex(wedge, GUNMETAL)
        part.convex(flange, GRAPHITE)
    body = part.finish(materials)
    return body


def wing_cutters(materials):
    """What is carved into the wing: the gun bays in the nose ledges (the body's side is each bay's inner
    wall) and the vents."""
    part = Part("WingCutters")
    gx, gy, gz = A_GUN
    for sign in (1, -1):
        # A trough turned round the gun's own axis, a little larger than the gun: the gun lies cradled in
        # the ledge, and where the trough meets the ledge's top it opens as the concept's teardrop.
        # It starts at a flat back wall, which the gun's feed pipe comes out of through a bore.
        # The wall stands just ahead of the gun's rear, so the hull's edge covers the pipe and the gun seems
        # to come out from under it; the bay is dark and a little wider than the gun, as the concept draws it.
        part.lathe([(gx - 0.013, 0.0), (gx - 0.013, A_GUN_BORE), (gx + 0.004, A_GUN_BORE), (gx + 0.004, 0.0)],
                   [NOZZLE_INSIDE] * 3, segments=GUN_ROUND, centre=(0, sign * gy, gz))
        # Its inner edge stops at the spine's side, so the bay sits against the spine as in the concept.
        trough = [(0.003, 0.0), (0.003, 0.0100), (0.008, 0.0128), (0.016, 0.0150), (0.024, 0.0155),
                  (0.042, 0.0155), (0.054, 0.0110), (0.066, 0.0098), (0.072, 0.0088), (0.075, 0.0045),
                  (0.112, 0.0045), (0.112, 0.0)]
        part.lathe([(gx + x, r) for x, r in trough], [NOZZLE_INSIDE] * (len(trough) - 1), segments=48,
                   centre=(0, sign * gy, gz))
    wing_vents(part)
    panel_pockets(part)
    return part.finish(materials)


def panel_pockets(part):
    """The pockets in the grey frame that the blue panels sit in. A pocket is not convex, so it is cut as
    triangles, each a convex prism."""
    for outline in (A_WING_PANEL, mirror_y(A_WING_PANEL)):
        for triangle in triangulate(outline):
            part.convex([(x, y, z) for x, y in triangle
                         for z in (wing_thickness(x, y) / 2 - A_PANEL_DEPTH, wing_thickness(x, y) / 2 + 0.02)],
                        GRAPHITE)


def panel_cutters(materials):
    """What is carved into the blue panels: the vents."""
    part = Part("PanelCutters")
    wing_vents(part)
    return part.finish(materials)


def body_cutters(materials):
    """What is carved into the body: the holes in the two blocks, the sensor vent and the grilles beside the
    spine."""
    part = Part("BodyCutters")
    # The two round sockets in the top of each block, and the short slot between them.
    for sign in (1, -1):
        for x in (0.030, 0.057):
            z = block_top(x)
            points = [(x + 0.0033 * math.cos(2 * math.pi * i / 16), sign * 0.047 + 0.0033 * math.sin(2 * math.pi * i / 16),
                       h) for i in range(16) for h in (z - 0.003, z + 0.03)]
            part.convex(points, NOZZLE_INSIDE)
        z = block_top(0.0435)
        part.convex([(x, sign * 0.047 + dy, h) for x in (0.0405, 0.0465) for dy in (-0.0007, 0.0007)
                     for h in (z - 0.0015, z + 0.03)], NOZZLE_INSIDE)
    # The sensor vent on the spine behind the nose: square at the back, pointed at the front, its floor
    # ramping up from a deep back to nothing at the tip.
    points = []
    for x, half, depth in A_VENT:
        h = body_section(x)[1]
        for y in ((-half, half) if half else (0.0,)):
            points += [(x, y, h - depth), (x, y, h + 0.03)]
    part.convex(points, NOZZLE_INSIDE)
    # The grilles on the grey upper sides of the tail section.
    for sign in (1, -1):
        for i in range(13):
            x = -0.315 + 0.0095 * i
            tw, ht, sw, kw, kb = body_section(x)
            hs = shoulder_height(x, sw)
            mw, mh = upper_crease(tw, ht, sw, hs)
            a = Vector((x, sign * mw, mh))
            b = Vector((x, sign * sw, hs))
            along = b - a
            normal = Vector((0, sign * (mh - hs), sw - mw)).normalized()
            centre = (a + b) / 2
            part.convex(oriented_box(centre, ((1, 0, 0), along, normal), (0.0024, along.length * 0.36, 0.004)),
                        NOZZLE_INSIDE)
    return part.finish(materials)


def wing_vents(part):
    """The vents on the wings: six bars, each slanting outward toward the nose, stacked across."""
    for sign in (1, -1):
        u = Vector((0.95, sign * 0.31, 0)).normalized()
        v = Vector((-u.y, u.x, 0))
        centre = Vector((-0.286, sign * 0.141, 0))
        for i in range(6):
            c = centre + v * (0.0085 * (i - 2.5))
            c.z = wing_thickness(c.x, c.y) / 2 - 0.002  # deeper than the panel's pocket, however the wing tilts
            part.convex(oriented_box(c, (u, v, (0, 0, 1)), (0.016, 0.003, 0.005)), NOZZLE_INSIDE)


# ---------------------------------------------------------------------------------------------------------
# The parts on the hull's mount points. Each is built in its mount point's space, front along +X, so that
# another part can take its place under the same mount.

def build_engine(materials, mount):
    """The main engine: an armoured collar with eight clamps round a heat-stained bell that stands out
    behind it, the hot glow deep inside at the throat. Its plume and its two side puffs belong to it."""
    part = Part("Engine")
    # A turned surface faces outward when its profile runs toward +X, so the engine's profiles run from the bell's
    # rim forward: drawn the other way they face inward, and Unity, which draws only front faces, shows through
    # them. Collar: rear lip, two segments split by a groove, front lip.
    part.lathe(list(reversed([(0.004, 0.055), (0.004, 0.067), (0.0, 0.070), (-0.022, 0.070), (-0.024, 0.0675),
                              (-0.026, 0.070), (-0.046, 0.070), (-0.049, 0.065), (-0.049, 0.056)])),
               list(reversed([GUNMETAL, GUNMETAL, GUNMETAL, GRAPHITE, GRAPHITE, GUNMETAL, GUNMETAL, GRAPHITE])),
               segments=ROUND)
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        radial = Vector((0, math.cos(a), math.sin(a)))
        side = Vector((0, -math.sin(a), math.cos(a)))
        part.convex(oriented_box(radial * 0.0725 + Vector((-0.0245, 0, 0)), ((1, 0, 0), side, radial),
                                 (0.0255, 0.0065, 0.0045)), GRAPHITE)
    # Bell: from the throat out along the inside to the heat-stained rim, then forward along the outside to the
    # collar; the glow deep inside at the throat, facing back out of the nozzle.
    part.lathe(list(reversed([(-0.049, 0.056), (-0.066, 0.0595), (-0.082, 0.065), (-0.0845, 0.064), (-0.082, 0.061),
                              (-0.060, 0.051), (-0.035, 0.040), (-0.015, 0.032)])),
               list(reversed([GRAPHITE, HEAT_RIM, HEAT_RIM, NOZZLE_INSIDE, NOZZLE_INSIDE, NOZZLE_INSIDE,
                              NOZZLE_INSIDE])), segments=ROUND)
    part.lathe([(-0.011, 0.0), (-0.012, 0.016), (-0.015, 0.032)], [ENGINE_GLOW, ENGINE_GLOW], segments=ROUND)
    engine = part.finish(materials, parent=mount)
    # The plume starts inside the bell, so its root glows in the nozzle, and streams back along -X.
    build_plume("Engine.Plume", materials, engine, (-0.030, 0.0, 0.0), math.pi, 0.043, ENGINE_PLUME)
    # The side thrusters' puffs, out of the collar's sides, which hold the Dart still.
    for side, sign in (("L", 1), ("R", -1)):
        build_plume("Engine.Puff." + side, materials, engine, (-0.024, sign * 0.071, 0.0), sign * math.pi / 2,
                    0.0045, PUFF)
    return engine


def build_retro_jet(materials, mount, name, sign):
    """A retro jet: a braking thruster that fires forward to slow the Dart while the main engine is cut. A
    pod hung under the nose ledge on a short pylon, with a small nozzle sunk in its open front, the throat
    glowing while it fires. The whole jet is the part, so moving or swapping its mount takes all of it,
    its flame and its side puff with it. `sign` is the side, 1 on the left and -1 on the right."""
    part = Part(name)
    # The pod: a tapered rear, then a cylinder open at the front down to the nozzle.
    part.lathe([(-0.075, 0.0), (-0.075, 0.004), (-0.050, 0.0125), (0.0, 0.0125), (0.0, 0.0098),
                (-0.028, 0.0098), (-0.028, 0.0)],
               [GRAPHITE, GRAPHITE, GRAPHITE, GUNMETAL, NOZZLE_INSIDE, NOZZLE_INSIDE], segments=SMALL_ROUND)
    # The pylon up into the ledge.
    part.convex([(x, y, z) for x in (-0.062, -0.006) for y in (-0.003, 0.003) for z in (0.010, 0.016)], GRAPHITE)
    part.lathe([(-0.028, 0.0), (-0.028, 0.006), (-0.004, 0.0085), (0.0, 0.0095), (0.0015, 0.0090),
                (-0.002, 0.0075), (-0.020, 0.0045), (-0.020, 0.0)],
               [GRAPHITE, GRAPHITE, HEAT_RIM, HEAT_RIM, NOZZLE_INSIDE, NOZZLE_INSIDE, ENGINE_GLOW],
               segments=SMALL_ROUND)
    jet = part.finish(materials, parent=mount)
    build_plume(name + ".Flame", materials, jet, (-0.004, 0.0, 0.0), 0.0, 0.0072, RETRO_FLAME)
    build_plume(name + ".Puff", materials, jet, (-0.040, sign * 0.0125, 0.0), sign * math.pi / 2, 0.0035, PUFF)
    return jet


GUN_PROFILE = [(0.0, 0.0), (0.0025, 0.0040), (0.006, 0.0068), (0.010, 0.0088), (0.015, 0.0104),
               (0.0202, 0.0113), (0.0262, 0.0115), (0.0418, 0.0115)]
GUN_FRONT = [(0.0440, 0.0112), (0.0540, 0.0058), (0.0660, 0.0053), (0.0660, 0.0042), (0.0704, 0.0042),
             (0.0704, 0.0030), (0.0820, 0.0030), (0.0820, 0.0040), (0.0840, 0.0040), (0.0840, 0.0030),
             (0.0960, 0.0030), (0.0960, 0.0038), (0.0975, 0.0038), (0.0975, 0.0030), (0.1060, 0.0030),
             (0.1060, 0.0042), (0.1100, 0.0042), (0.1100, 0.0020), (0.1040, 0.0)]
GUN_LENGTH = 0.110


def build_gun(materials, mount, name):
    """A fixed forward gun cradled in its bay, as the concept and its detail sheet draw it: a bullet-shaped
    rear growing into the fattest part, a ribbed ring, the receiver, a copper band at its front (the charge
    glow area), a sharp cone down to a sleeve, a step and a long thin barrel with two rings, then the muzzle,
    its muzzle point at the tip. Returns the gun and the centre of its charge glow area, in the mount's
    space."""
    part = Part(name)
    # The feed pipe from the hull, coming out through a flange in the bay's back wall into the gun's rear.
    # Straight back along the gun's axis, down a bore in the bay's back wall with a gap round it, to a ring
    # at the bottom of the bore.
    part.lathe([(-0.024, 0.0), (-0.024, 0.0045), (0.006, 0.0045), (0.006, 0.0)], [GUNMETAL] * 3, segments=GUN_ROUND)
    part.lathe([(-0.0175, 0.0), (-0.0175, 0.0060), (-0.0150, 0.0060), (-0.0150, 0.0)], [GRAPHITE] * 3,
               segments=GUN_ROUND)
    part.lathe(GUN_PROFILE, [GUNMETAL] * (len(GUN_PROFILE) - 1), segments=GUN_ROUND)
    part.lathe([(0.0418, 0.0115), (0.0418, 0.0118), (0.0440, 0.0118), (0.0440, 0.0112)], [CHARGE_GLOW] * 3,
               segments=GUN_ROUND)
    part.lathe(GUN_FRONT, [GUNMETAL] * (len(GUN_FRONT) - 3) + [NOZZLE_INSIDE] * 2, segments=GUN_ROUND)
    # The ribbed ring: sixteen short ribs round the receiver's back.
    for k in range(16):
        a = 2 * math.pi * k / 16
        radial = Vector((0, math.cos(a), math.sin(a)))
        side = Vector((0, -math.sin(a), math.cos(a)))
        part.convex(oriented_box(radial * 0.0117 + Vector((0.0232, 0, 0)), ((1, 0, 0), side, radial),
                                 (0.0030, 0.0011, 0.0007)), GRAPHITE)
    gun = part.finish(materials, parent=mount)
    # A single arrow points along its local +Z, so turn it to point along +X, the way the gun fires.
    empty("Muzzle." + name, gun, (GUN_LENGTH, 0, 0), display="SINGLE_ARROW", size=0.05,
          rotation=(0, math.pi / 2, 0))
    return gun, Vector((0.0429, 0, 0))


def build_shield_emitter(materials, mount):
    """The round hatch on the spine that the shield is projected from."""
    part = Part("ShieldEmitter")
    part.lathe([(0.0, 0.0), (0.0, 0.025), (0.003, 0.0245), (0.0035, 0.022), (0.0032, 0.021), (0.0045, 0.0)],
               [GUNMETAL, GUNMETAL, GRAPHITE, GRAPHITE, SHIELD_NODE], segments=GUN_ROUND + 16)
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        part.lathe([(0.0030, 0.0), (0.0030, 0.0017), (0.0047, 0.0017), (0.0051, 0.0009), (0.0051, 0.0)],
                   [GRAPHITE, GRAPHITE, GUNMETAL, GUNMETAL], segments=12,
                   centre=(0, 0.0195 * math.cos(a), 0.0195 * math.sin(a)))
    obj = part.finish(materials, parent=mount)
    obj.rotation_euler = (0, -math.pi / 2, 0)  # the lathe turns round X; lay the hatch on the spine
    return obj


def build_sensor_eye(materials, hull):
    """The glowing sensor eye: a ball, turned like the other round parts so that every run builds it alike."""
    part = Part("SensorEye")
    radius = 0.0056
    # Exactly 0 at both ends, so each closes in one point rather than a ring of points on one another.
    profile = [(-radius * math.cos(math.pi * i / 12), radius * math.sin(math.pi * i / 12) if 0 < i < 12 else 0.0)
               for i in range(13)]
    part.lathe(profile, [EYE] * 12, segments=SMALL_ROUND)
    eye = part.finish(materials, parent=hull, location=(0.479, 0, 0.002), smooth=True)
    # Turned half a facet, so that none of its facets lies in the plane of the nose's sides, where it flickered.
    eye.rotation_euler = (math.pi / SMALL_ROUND, 0, 0)
    return eye


# ---------------------------------------------------------------------------------------------------------
# The plumes: what the engine states drive. Each is a soft cone one unit long from its root along its own +X,
# turned to stream the way its thruster fires; the Dart look stretches it to the length and width a state
# asks for, and its shader glows it from the root to the tip (its UVs: u round, v from root to tip).

# (rings along it, radius along it as a share of the root's, from root to tip)
ENGINE_PLUME = (16, [(0.0, 0.92), (0.06, 1.0), (0.18, 0.96), (0.45, 0.72), (0.75, 0.38), (1.0, 0.0)])
RETRO_FLAME = (10, [(0.0, 0.9), (0.10, 1.0), (0.45, 0.70), (1.0, 0.0)])
PUFF = (8, [(0.0, 0.8), (0.25, 1.6), (0.6, 2.0), (1.0, 0.0)])


def build_plume(name, materials, parent, location, turn, radius, shape):
    """A plume of the given root radius and shape at location in the parent's space, turned round Z so that
    its +X streams the way it fires."""
    rings, profile = shape
    segments = 24
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    grid = []
    for r in range(rings + 1):
        t = r / rings
        for (t0, s0), (t1, s1) in zip(profile, profile[1:]):
            if t <= t1:
                share = s0 + (s1 - s0) * (t - t0) / (t1 - t0)
                break
        grid.append([bm.verts.new((t, radius * share * math.cos(2 * math.pi * s / segments),
                                   radius * share * math.sin(2 * math.pi * s / segments)))
                     for s in range(segments)])
    for r in range(rings):
        for s in range(segments):
            t = (s + 1) % segments
            face = bm.faces.new((grid[r][s], grid[r + 1][s], grid[r + 1][t], grid[r][t]))
            face.material_index = PLUME_INDEX
            for loop, (u, v) in zip(face.loops, ((s, r), (s, r + 1), (s + 1, r + 1), (s + 1, r))):
                loop[uv].uv = (u / segments, v / rings)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # The root's cap, so a plume seen from behind is filled: on vertices of its own, so it stays flat and never
    # shows as a bright line seen edge on.
    cap = bm.faces.new([bm.verts.new(v.co) for v in reversed(grid[0])])
    cap.material_index = PLUME_INDEX
    for loop in cap.loops:
        loop[uv].uv = (0.5, 0.0)
    bm.normal_update()
    obj = bmesh_object(name, bm, materials + [plume_material()])
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    obj.parent = parent
    obj.location = location
    obj.rotation_euler = (0, 0, turn)
    obj.hide_render = True  # the plumes are judged in the Showcase, as the game draws them
    return obj


PLUME_INDEX = 12  # after the twelve materials of make_materials


def plume_material():
    material = bpy.data.materials.get("DartPlume")
    return material or make_material("DartPlume", (0, 0, 0), 0.0, 1.0, hex_linear(0xFFF4E6), 4.0)


def build_dart():
    """Builds the Dart under a root empty named Dart. Returns the root, the materials and the review marks."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    materials = make_materials()
    root = empty("Dart", None, (0, 0, 0), size=0.1)

    wing = build_wing(materials)
    panels = build_wing_panels(materials)
    body = build_body(materials)
    cover = build_cover(materials)
    for cutter, targets in ((wing_cutters(materials), (wing,)), (panel_cutters(materials), (panels,)),
                            (body_cutters(materials), (body, cover))):
        for obj in targets:
            carve(obj, cutter)
        bpy.data.objects.remove(cutter)
    for obj in (wing, panels, body, cover):
        clean(obj)
    drop_shared(cover, body)
    remove_hidden_undersides(panels)
    tail = build_tail(materials)
    # Which panel-line drawing each piece of the hull takes (detail_map below).
    for obj, zone in ((wing, ZONE_WING), (panels, ZONE_WING), (body, ZONE_BODY), (cover, ZONE_COVER),
                      (tail, ZONE_BODY)):
        set_zone(obj, zone)
    hull = join([body, cover, wing, panels, tail], "Hull", root)
    build_sensor_eye(materials, hull)

    marks = []
    engine_mount = empty("Mount.Engine", hull, A_ENGINE)
    build_engine(materials, engine_mount)
    marks.append(("engine mount", Vector(A_ENGINE), -1))

    tw, ht, sw, kw, kb = body_section(A_SHIELD_X)
    shield_mount = empty("Mount.Shield", hull, (A_SHIELD_X, 0, ht + A_COVER_THICKNESS))
    build_shield_emitter(materials, shield_mount)
    marks.append(("shield emitter", Vector(shield_mount.location), 1))
    marks.append(("sensor eye", Vector((0.479, 0, 0.002)), 1))

    gx, gy, gz = A_GUN
    rx, ry, rz = A_RETRO
    for side, sign in (("L", 1), ("R", -1)):
        mount = empty("Mount.Gun." + side, hull, (gx, sign * gy, gz))
        gun, charge = build_gun(materials, mount, "Gun." + side)
        retro_mount = empty("Mount.RetroJet." + side, hull, (rx, sign * ry, rz))
        build_retro_jet(materials, retro_mount, "RetroJet." + side, sign)
        wing_mount = empty("Mount.Wing." + side, hull, (-0.24, sign * 0.19, 0.0))
        if side == "L":
            marks.append(("gun mount", Vector(mount.location), 1))
            marks.append(("charge glow", Vector(mount.location) + charge, 1))
            marks.append(("muzzle", Vector(mount.location) + Vector((GUN_LENGTH, 0, 0)), 1))
            marks.append(("retro jet", Vector(retro_mount.location), 1))
            marks.append(("wing/armor mount", Vector(wing_mount.location), 1))
    return root, materials, marks


# ---------------------------------------------------------------------------------------------------------
# The close-up detail: panel lines, fasteners and the segment lines on the wing edges' sides, drawn as a height
# map seen from above in the Dart's own units and laid on the hull by its zone; wear on the edges; and the
# maps baked from all of it onto the model's UVs.

ZONE_WING, ZONE_COVER, ZONE_BODY = 1, 2, 3
# The height map's extent (x from, x to, y from, y to) and how many pixels it draws per unit.
DETAIL_RANGE = (-0.53, 0.53, -0.355, 0.355)
DETAIL_PIXELS = 3200
# Sized to read at the Showcase's closest view, where the Dart is about 540 pixels long on a 1080p screen: a panel
# line about a pixel and a half wide, a fastener about two pixels across.
GROOVE = 0.0012     # a panel line's half width
RIVET = 0.0017      # a fastener's radius


def set_zone(obj, zone):
    attribute = obj.data.attributes.new("zone", "INT", "FACE")
    attribute.data.foreach_set("value", [zone] * len(obj.data.polygons))


class DetailMap:
    """The panel lines and fasteners, one height channel per zone: 0 is the surface, -1 the bottom of a groove
    and up to 0.8 the top of a fastener. Rows run up the Dart's +Y, as Blender stores an image's rows."""

    def __init__(self):
        x0, x1, y0, y1 = DETAIL_RANGE
        self.width = int(round((x1 - x0) * DETAIL_PIXELS))
        self.height = int(round((y1 - y0) * DETAIL_PIXELS))
        self.channels = np.zeros((3, self.height, self.width), np.float32)

    def _window(self, xmin, xmax, ymin, ymax):
        x0, _, y0, _ = DETAIL_RANGE
        c0 = max(int((xmin - x0) * DETAIL_PIXELS) - 1, 0)
        c1 = min(int((xmax - x0) * DETAIL_PIXELS) + 2, self.width)
        r0 = max(int((ymin - y0) * DETAIL_PIXELS) - 1, 0)
        r1 = min(int((ymax - y0) * DETAIL_PIXELS) + 2, self.height)
        xs = x0 + (np.arange(c0, c1) + 0.5) / DETAIL_PIXELS
        ys = y0 + (np.arange(r0, r1) + 0.5) / DETAIL_PIXELS
        return (slice(r0, r1), slice(c0, c1)), np.meshgrid(xs, ys)

    def groove(self, zone, a, b, mirror=True, half=GROOVE):
        """A panel line from a to b, and its mirror image on the right side."""
        for sign in ((1, -1) if mirror else (1,)):
            (ax, ay), (bx, by) = (a[0], sign * a[1]), (b[0], sign * b[1])
            window, (x, y) = self._window(min(ax, bx) - half, max(ax, bx) + half, min(ay, by) - half,
                                          max(ay, by) + half)
            dx, dy = bx - ax, by - ay
            t = np.clip(((x - ax) * dx + (y - ay) * dy) / max(dx * dx + dy * dy, 1e-12), 0.0, 1.0)
            d = np.hypot(x - (ax + t * dx), y - (ay + t * dy))
            profile = np.clip(1.0 - (d / half) ** 2, 0.0, 1.0)
            channel = self.channels[zone - 1][window]
            np.minimum(channel, -profile, out=channel)

    def polyline(self, zone, points, mirror=True):
        for a, b in zip(points, points[1:]):
            self.groove(zone, a, b, mirror)

    def rivet(self, zone, p, mirror=True, radius=RIVET):
        """A domed fastener at p, and its mirror image."""
        for sign in ((1, -1) if mirror else (1,)):
            px, py = p[0], sign * p[1]
            window, (x, y) = self._window(px - radius, px + radius, py - radius, py + radius)
            d = np.hypot(x - px, y - py)
            dome = 0.8 * np.sqrt(np.clip(1.0 - (d / radius) ** 2, 0.0, 1.0))
            channel = self.channels[zone - 1][window]
            np.maximum(channel, np.where(d < radius, dome, channel), out=channel)

    def rivets(self, zone, points, spacing, mirror=True, inset=0.0):
        """Fasteners along a polyline, evenly spaced, starting and ending `inset` from its ends."""
        for p in along(points, spacing, inset):
            self.rivet(zone, p, mirror)

    def image(self):
        rgba = np.ones((self.height, self.width, 4), np.float32)
        rgba[:, :, :3] = np.clip(0.5 + 0.5 * np.moveaxis(self.channels, 0, -1), 0.0, 1.0)
        image = bpy.data.images.new("DartDetail", self.width, self.height, alpha=True, float_buffer=True)
        image.colorspace_settings.name = "Non-Color"
        image.pixels.foreach_set(rgba.ravel())
        return image


def along(points, spacing, inset=0.0):
    """Points spaced evenly along a polyline, `inset` from its ends."""
    total = sum(math.dist(a, b) for a, b in zip(points, points[1:]))
    count = max(int((total - 2 * inset) / spacing), 0)
    step = (total - 2 * inset) / count if count else 0.0
    return [point_along(points, (inset + i * step) / total)[0] for i in range(count + 1)]


def offset_polyline(points, distance):
    """The polyline moved `distance` to its left (as it runs), with mitred corners."""
    result = []
    for i, p in enumerate(points):
        normals = []
        neighbours = ([(points[i - 1], p)] if i > 0 else []) + ([(p, points[i + 1])] if i < len(points) - 1 else [])
        for a, b in neighbours:
            dx, dy = b[0] - a[0], b[1] - a[1]
            length = math.hypot(dx, dy)
            normals.append((-dy / length, dx / length))
        nx, ny = sum(n[0] for n in normals), sum(n[1] for n in normals)
        length = math.hypot(nx, ny)
        nx, ny = nx / length, ny / length
        scale = distance / max(nx * normals[0][0] + ny * normals[0][1], 0.3)
        result.append((p[0] + nx * scale, p[1] + ny * scale))
    return result


def detail_map():
    """The panel lines and fasteners of the left half, mirrored onto the right."""
    detail = DetailMap()

    # The wing: the segment lines across its thick edge, which run down its sides as well, every 0.03 round the
    # outline from the nose ledge to the tail fin.
    outline = A_OUTLINE[1:20]
    for p, (tx, ty) in ticks(outline, 0.030, 0.006):
        nx, ny = -ty, tx
        detail.groove(ZONE_WING, (p[0] - nx * 0.0095, p[1] - ny * 0.0095), (p[0] + nx * 0.0095, p[1] + ny * 0.0095))
    # The paint panel's leading edge, from its tip to the nose ledge, and lines inside it: one along the leading
    # edge and two across, the panel's own seams, each with a row of fasteners.
    leading = list(reversed(A_WING_PANEL[1:10]))
    seam = offset_polyline(leading, -0.022)[1:-1]
    detail.polyline(ZONE_WING, seam)
    detail.rivets(ZONE_WING, offset_polyline(seam, -0.0048), 0.013, inset=0.006)
    for t, length in ((0.30, 0.125), (0.62, 0.15)):
        p, (tx, ty) = point_along(leading, t)
        nx, ny = ty, -tx  # inward, toward the body
        start = (p[0] + nx * 0.003, p[1] + ny * 0.003)
        end = (p[0] + nx * length, p[1] + ny * length)
        detail.groove(ZONE_WING, start, end)
        detail.rivets(ZONE_WING, [(start[0] + tx * 0.0048, start[1] + ty * 0.0048),
                                  (end[0] + tx * 0.0048, end[1] + ty * 0.0048)], 0.013, inset=0.008)
    # Fasteners along the grey strip between the panel and the leading edge.
    detail.rivets(ZONE_WING, offset_polyline(leading, 0.0105)[1:], 0.012, inset=0.012)
    # The nose ledges: plates across, between the gun bays and the tip.
    for x in (0.215, 0.300, 0.385):
        detail.groove(ZONE_WING, (x, 0.0), (x, 0.11))
        detail.rivets(ZONE_WING, [(x - 0.005, 0.025), (x - 0.005, 0.08)], 0.012)

    # The cover on the spine: plates across it, fastened at each end, and a seam down the nose.
    for x in (-0.250, -0.150, 0.025, 0.130, 0.240, 0.350):
        detail.groove(ZONE_COVER, (x, -0.05), (x, 0.05), mirror=False)
        for dx in (-0.006, 0.006):
            detail.rivet(ZONE_COVER, (x + dx, cover_width(x) * 0.55))
    detail.groove(ZONE_COVER, (0.240, 0.0), (0.410, 0.0), mirror=False)

    # The body and the tail: plates across the body's sides, a seam round the tail housing, and fasteners along
    # the armour over the tail fins.
    for x in (-0.200, -0.060, 0.105, 0.265):
        detail.groove(ZONE_BODY, (x, -0.075), (x, 0.075), mirror=False)
    detail.groove(ZONE_BODY, (-0.355, -0.07), (-0.355, 0.07), mirror=False)
    armour = [(-0.373, 0.062), (-0.3755, 0.087), (-0.3895, 0.1155), (-0.41, 0.1255), (-0.445, 0.1335)]
    detail.rivets(ZONE_BODY, armour, 0.012, inset=0.005)
    return detail


def ticks(points, spacing, corner):
    """Points every `spacing` along a polyline, each with its direction, keeping `corner` clear of its corners."""
    result = []
    s = spacing / 2
    for a, b in zip(points, points[1:]):
        length = math.dist(a, b)
        tx, ty = (b[0] - a[0]) / length, (b[1] - a[1]) / length
        while s <= length:
            if corner <= s <= length - corner:
                result.append(((a[0] + tx * s, a[1] + ty * s), (tx, ty)))
            s += spacing
        s -= length
    return result


def point_along(points, share):
    """The point a share of the way along a polyline, with its direction."""
    lengths = [math.dist(a, b) for a, b in zip(points, points[1:])]
    s = share * sum(lengths)
    for (a, b), length in zip(zip(points, points[1:]), lengths):
        if s <= length:
            f = s / length
            return (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f), \
                ((b[0] - a[0]) / length, (b[1] - a[1]) / length)
        s -= length
    a, b = points[-2], points[-1]
    return b, ((b[0] - a[0]) / lengths[-1], (b[1] - a[1]) / lengths[-1])


class Nodes:
    """Builds a material's node graph from small expressions: each takes sockets or plain numbers."""

    def __init__(self, material):
        self.tree = material.node_tree
        self.tree.nodes.clear()

    def node(self, kind, **settings):
        node = self.tree.nodes.new(kind)
        for key, value in settings.items():
            setattr(node, key, value)
        return node

    def link(self, value, socket):
        if hasattr(value, "is_output"):
            self.tree.links.new(value, socket)
        else:
            socket.default_value = value

    def math(self, operation, a, b=0.0, c=None):
        node = self.node("ShaderNodeMath", operation=operation)
        self.link(a, node.inputs[0])
        self.link(b, node.inputs[1])
        if c is not None:
            self.link(c, node.inputs[2])
        return node.outputs[0]

    def vector(self, operation, a, b=(0.0, 0.0, 0.0)):
        node = self.node("ShaderNodeVectorMath", operation=operation)
        self.link(a, node.inputs[0])
        self.link(b, node.inputs[1])
        return node.outputs["Value" if operation in ("DOT_PRODUCT", "LENGTH") else "Vector"]

    def scale(self, v, factor):
        node = self.node("ShaderNodeVectorMath", operation="SCALE")
        self.link(v, node.inputs[0])
        self.link(factor, node.inputs["Scale"])
        return node.outputs["Vector"]

    def mix(self, a, b, f):
        """a where f is 0, b where f is 1, for colors as vectors."""
        return self.vector("ADD", self.scale(a, self.math("SUBTRACT", 1.0, f)), self.scale(b, f))

    def ramp(self, value, low, high):
        node = self.node("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP", clamp=True)
        self.link(value, node.inputs["Value"])
        node.inputs["From Min"].default_value = low
        node.inputs["From Max"].default_value = high
        return node.outputs["Result"]

    def noise(self, scale, detail=4.0, vector=None):
        node = self.node("ShaderNodeTexNoise")
        node.inputs["Scale"].default_value = scale
        node.inputs["Detail"].default_value = detail
        if vector is not None:
            self.link(vector, node.inputs["Vector"])
        else:
            self.link(self.node("ShaderNodeTexCoord").outputs["Object"], node.inputs["Vector"])
        return node.outputs["Fac"]

    def output(self, shader):
        out = self.node("ShaderNodeOutputMaterial")
        self.link(shader, out.inputs["Surface"])

    def emit(self, value):
        emission = self.node("ShaderNodeEmission")
        if isinstance(value, (int, float)):
            value = (value, value, value)
        if isinstance(value, tuple):
            value = (*value[:3], 1.0)
        self.link(value, emission.inputs["Color"])
        emission.inputs["Strength"].default_value = 1.0
        self.output(emission.outputs[0])

    def target(self, image):
        """The image a bake writes into: the active image node."""
        node = self.node("ShaderNodeTexImage", image=image)
        self.tree.nodes.active = node


def detail_height(n, detail_image):
    """The height of the panel lines and fasteners where the surface is, by its zone (0 off the hull)."""
    x0, x1, y0, y1 = DETAIL_RANGE
    mapping = n.node("ShaderNodeMapping", vector_type="POINT")
    n.link(n.node("ShaderNodeTexCoord").outputs["Object"], mapping.inputs["Vector"])
    mapping.inputs["Location"].default_value = (-x0 / (x1 - x0), -y0 / (y1 - y0), 0.0)
    mapping.inputs["Scale"].default_value = (1.0 / (x1 - x0), 1.0 / (y1 - y0), 1.0)
    texture = n.node("ShaderNodeTexImage", image=detail_image, interpolation="Cubic", extension="CLIP")
    n.link(mapping.outputs["Vector"], texture.inputs["Vector"])
    channels = n.node("ShaderNodeSeparateColor")
    n.link(texture.outputs["Color"], channels.inputs["Color"])
    zone = n.node("ShaderNodeAttribute", attribute_type="GEOMETRY", attribute_name="zone").outputs["Fac"]
    height = 0.0
    for index, name in enumerate(("Red", "Green", "Blue")):
        value = n.math("SUBTRACT", n.math("MULTIPLY", channels.outputs[name], 2.0), 1.0)
        height = n.math("ADD", height, n.math("MULTIPLY", value, n.math("COMPARE", zone, index + 1.0, 0.5)))
    return height


def edge_wear(n):
    """How worn an edge is: none on flat surfaces, rising on sharp edges where it rubs, broken up into chips."""
    bevel = n.node("ShaderNodeBevel", samples=16)
    bevel.inputs["Radius"].default_value = 0.0010
    geometry = n.node("ShaderNodeNewGeometry")
    edge = n.math("SUBTRACT", 1.0, n.vector("DOT_PRODUCT", bevel.outputs["Normal"], geometry.outputs["True Normal"]))
    edge = n.ramp(edge, 0.03, 0.15)
    # Worn through along about a third of an edge's length, in chips of a few millimetres on a real drone.
    chips = n.ramp(n.noise(120.0, 5.0), 0.54, 0.62)
    return n.ramp(n.math("MULTIPLY", edge, chips), 0.35, 0.75)


def bake_quantity(n, index, quantity, detail_image):
    """What a surface bakes for one map: 'color' (linear base color; the grime the paint is multiplied by on
    painted areas), 'metallic', 'roughness' or 'paint' (1 where the owner's paint shows)."""
    color, metallic, roughness = SURFACES.get(index, ((0, 0, 0), 0.0, 1.0))
    detailed = index in (PAINT, GUNMETAL, GRAPHITE)
    wear = edge_wear(n) if index in (PAINT, GUNMETAL, GRAPHITE, SHIELD_NODE) else 0.0
    grime = n.noise(28.0, 6.0)
    # Faint streaks along the Dart's length, as if left by its own exhaust and the wind of launches.
    coords = n.node("ShaderNodeTexCoord").outputs["Object"]
    streaks = n.noise(1.0, 3.0, n.vector("MULTIPLY", coords, (6.0, 90.0, 90.0)))
    if quantity == "paint":
        return n.math("SUBTRACT", 1.0, wear) if index == PAINT else 0.0
    if quantity == "metallic":
        return n.math("ADD", metallic, n.math("MULTIPLY", wear, 0.75 - metallic)) if wear != 0.0 else metallic
    if quantity == "roughness":
        value = n.math("ADD", roughness, n.math("MULTIPLY", n.math("SUBTRACT", streaks, 0.5), 0.22))
        value = n.math("ADD", value, n.math("MULTIPLY", n.math("SUBTRACT", grime, 0.5), 0.15))
        if wear != 0.0:
            value = n.math("ADD", value, n.math("MULTIPLY", wear, 0.32 - roughness))
        return n.math("MAXIMUM", value, 0.12)
    # The base color: grime and streaks, darker in the panel lines, heat-stained toward the engine, bare metal
    # where the edges are worn.
    shade = n.math("ADD", 0.92, n.math("MULTIPLY", grime, 0.16))
    shade = n.math("MULTIPLY", shade, n.math("ADD", 0.94, n.math("MULTIPLY", streaks, 0.12)))
    if detailed:
        height = detail_height(n, detail_image)
        shade = n.math("MULTIPLY", shade, n.math("SUBTRACT", 1.0,
                                                 n.math("MULTIPLY", n.math("MINIMUM", height, 0.0), -0.55)))
        heat = n.ramp(n.math("MULTIPLY", coords_x(n), -1.0), 0.30, 0.40)
        heat = n.math("MULTIPLY", heat, 0.0 if index == PAINT else 0.55)
        tinted = n.mix(color, hex_linear(0x2E2A2C), heat)
    else:
        tinted = color
    if index == HEAT_RIM:
        # Bronze to a bluish purple round the rim, as hot steel tempers.
        tinted = n.mix(color, hex_linear(0x3B3552), n.ramp(n.noise(60.0, 3.0), 0.35, 0.65))
    base = n.scale(tinted, shade)
    if wear != 0.0:
        base = n.mix(base, BARE_METAL, wear)
    return base


def coords_x(n):
    separate = n.node("ShaderNodeSeparateXYZ")
    n.link(n.node("ShaderNodeTexCoord").outputs["Object"], separate.inputs["Vector"])
    return separate.outputs["X"]


def detail_material(name, index, detail_image):
    """The high-detail surface the normal map is baked from: the panel lines and fasteners as relief."""
    material = bpy.data.materials.new(name)
    n = Nodes(material)
    bsdf = n.node("ShaderNodeBsdfDiffuse")
    if index in (PAINT, GUNMETAL, GRAPHITE):
        bump = n.node("ShaderNodeBump")
        bump.inputs["Distance"].default_value = 0.0008
        n.link(detail_height(n, detail_image), bump.inputs["Height"])
        n.link(bump.outputs["Normal"], bsdf.inputs["Normal"])
    n.output(bsdf.outputs[0])
    return material


def low_meshes(root):
    return [o for o in root.children_recursive if o.type == "MESH" and not is_plume(o)]


def is_plume(obj):
    return obj.name.endswith(("Plume", "Flame")) or ".Puff" in obj.name


def finish_low(objects):
    """Readies each mesh for its maps and for Unity: triangles (so Unity and the bake agree on them), split
    where the surface turns sharply, smooth elsewhere. Returns, by mesh, the source of its high-detail copy for
    the normal bake: the same triangles before the split, since a bevel only rounds an edge two faces share."""
    sources = {}
    for obj in objects:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
        for face in bm.faces:
            face.smooth = True
        source = sources[obj] = obj.data.copy()
        bm.to_mesh(source)
        sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(30)]
        bmesh.ops.split_edges(bm, edges=sharp)
        bm.to_mesh(obj.data)
        bm.free()
    return sources


def select_only(objects, active):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = active


def unwrap(objects):
    """One atlas for every mesh: projected by facing, the same texel size everywhere, packed with room for the
    bakes' margins."""
    select_only(objects, objects[0])
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(32), island_margin=0.0, area_weight=0.0,
                             correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(udim_source="CLOSEST_UDIM", rotate=True, margin_method="FRACTION",
                            margin=8.0 / TEXTURE_SIZE, shape_method="CONCAVE")
    bpy.ops.object.mode_set(mode="OBJECT")


def bake_image(name):
    image = bpy.data.images.new(name, TEXTURE_SIZE, TEXTURE_SIZE, alpha=True, float_buffer=True)
    image.colorspace_settings.name = "Non-Color"
    return image


def setup_bake(samples):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.seed = 0
    scene.cycles.use_denoising = False
    scene.render.bake.margin = 6
    scene.render.bake.margin_type = "EXTEND"


def with_materials(objects, materials):
    """Gives every mesh the same material list (slot i is surface i), returning what to put back."""
    saved = {o: list(o.data.materials) for o in objects}
    for obj in objects:
        for i, material in enumerate(materials):
            if i < len(obj.data.materials):
                obj.data.materials[i] = material
    return saved


def restore_materials(saved):
    for obj, materials in saved.items():
        for i, material in enumerate(materials):
            obj.data.materials[i] = material


def bake_maps(root, sources):
    """Bakes the atlas maps onto every mesh of the Dart and returns them as linear arrays (rows from the top):
    base color with the paint in alpha, and metallic, occlusion and smoothness. Takes the unsplit sources
    finish_low returns for the high-detail copies, and removes them."""
    started = time.time()
    lows = low_meshes(root)
    setup_bake(1)
    detail_image = detail_map().image()
    images = {}
    # The surfaces' own values, straight from their shading.
    for quantity in ("color", "metallic", "roughness", "paint"):
        image = images[quantity] = bake_image("Bake." + quantity)
        materials = []
        for index in range(12):
            material = bpy.data.materials.new("Bake.%s.%d" % (quantity, index))
            n = Nodes(material)
            n.emit(bake_quantity(n, index, quantity, detail_image))
            n.target(image)
            materials.append(material)
        saved = with_materials(lows, materials)
        select_only(lows, lows[0])
        bpy.ops.object.bake(type="EMIT", use_clear=True, target="IMAGE_TEXTURES")
        restore_materials(saved)
        for material in materials:
            bpy.data.materials.remove(material)
    print("Squadra: baked the surfaces in %.0f s" % (time.time() - started))

    # Ambient occlusion from the model itself: bays, the undersides of ledges, round the blocks and parts.
    setup_bake(96)
    if bpy.context.scene.world is None:
        bpy.context.scene.world = bpy.data.worlds.new("Bake")
    bpy.context.scene.world.light_settings.distance = 0.05
    image = images["occlusion"] = bake_image("Bake.occlusion")
    materials = []
    for index in range(12):
        material = bpy.data.materials.new("Bake.occlusion.%d" % index)
        n = Nodes(material)
        n.output(n.node("ShaderNodeBsdfDiffuse").outputs[0])
        n.target(image)
        materials.append(material)
    saved = with_materials(lows, materials)
    select_only(lows, lows[0])
    bpy.ops.object.bake(type="AO", use_clear=True, target="IMAGE_TEXTURES")
    restore_materials(saved)
    print("Squadra: baked the occlusion in %.0f s" % (time.time() - started))

    # Normals from a high-detail copy of each mesh: its edges bevelled and its panel lines and fasteners in relief.
    setup_bake(1)
    image = images["normal"] = bake_image("Bake.normal")
    for material in materials:
        material.node_tree.nodes.active.image = image
    saved = with_materials(lows, materials)
    detail_materials = [detail_material("Detail.%d" % i, i, detail_image) for i in range(12)]
    first = True
    for low in lows:
        high = low.copy()
        high.data = sources[low]
        bpy.context.scene.collection.objects.link(high)
        high.matrix_world = low.matrix_world
        for i, material in enumerate(detail_materials):
            if i < len(high.data.materials):
                high.data.materials[i] = material
        bevel = high.modifiers.new("Bevel", "BEVEL")
        bevel.limit_method = "ANGLE"
        bevel.angle_limit = math.radians(30)
        bevel.width = 0.0006
        bevel.segments = 3
        bevel.harden_normals = True
        bevel.use_clamp_overlap = True
        bevel.miter_outer = "MITER_ARC"
        select_only([high, low], low)
        bpy.ops.object.bake(type="NORMAL", use_selected_to_active=True, cage_extrusion=0.0015,
                            max_ray_distance=0.004, normal_space="TANGENT", use_clear=first,
                            target="IMAGE_TEXTURES")
        first = False
        bpy.data.objects.remove(high)
        bpy.data.meshes.remove(sources[low])
    restore_materials(saved)
    for material in materials + detail_materials:
        bpy.data.materials.remove(material)
    bpy.data.images.remove(detail_image)
    print("Squadra: baked the normals in %.0f s" % (time.time() - started))

    arrays = {}
    for quantity, image in images.items():
        pixels = np.empty(TEXTURE_SIZE * TEXTURE_SIZE * 4, np.float32)
        image.pixels.foreach_get(pixels)
        arrays[quantity] = pixels.reshape(TEXTURE_SIZE, TEXTURE_SIZE, 4)[::-1].copy()
        bpy.data.images.remove(image)
    return arrays


def textures(arrays):
    """The three maps the Dart look's hull material reads, as linear arrays (rows from the top):

    - base color: RGB the base color (the grime the paint is multiplied by, where painted), A the paint;
    - mask: R metallic, G ambient occlusion, B unused, A smoothness (as URP's Lit reads metallic and smoothness);
    - normal: tangent space, +Y up as Unity reads it."""
    base = arrays["color"].copy()
    base[:, :, 3] = arrays["paint"][:, :, 0]
    mask = np.zeros_like(base)
    mask[:, :, 0] = arrays["metallic"][:, :, 0]
    mask[:, :, 1] = arrays["occlusion"][:, :, 0]
    mask[:, :, 3] = 1.0 - arrays["roughness"][:, :, 0]
    normal = arrays["normal"].copy()
    normal[:, :, 3] = 1.0
    return {"BaseColor": base, "Mask": mask, "Normal": normal}


def encode_srgb(rgb):
    rgb = np.clip(rgb, 0.0, 1.0)
    return np.where(rgb <= 0.0031308, rgb * 12.92, 1.055 * np.power(rgb, 1.0 / 2.4) - 0.055)


def save_textures(maps, directory):
    os.makedirs(directory, exist_ok=True)
    for name, array in maps.items():
        out = array.copy()
        if name == "BaseColor":
            out[:, :, :3] = encode_srgb(out[:, :, :3])
        save_rgba(np.clip(out, 0.0, 1.0), os.path.join(directory, "Dart" + name + ".png"))


def preview_images(maps, saved):
    """The maps as Blender images for the hull's material: the saved textures when they were saved, which the
    .blend then refers to, or else linear images in memory."""
    images = {}
    for name, array in maps.items():
        if saved:
            image = bpy.data.images.load(os.path.join(TEXTURE_DIR, "Dart" + name + ".png"))
            image.filepath = bpy.path.relpath(image.filepath, start=MODEL_DIR)
            image.colorspace_settings.name = "sRGB" if name == "BaseColor" else "Non-Color"
        else:
            image = bpy.data.images.new("Dart" + name, TEXTURE_SIZE, TEXTURE_SIZE, alpha=True, float_buffer=True)
            image.colorspace_settings.name = "Non-Color"
            image.pixels.foreach_set(np.ascontiguousarray(array[::-1]).ravel())
        image.alpha_mode = "CHANNEL_PACKED"
        images[name] = image
    return images


def hull_material(images):
    """The hull's material in Blender, reading the maps as the Dart look's shader does: the base color
    multiplied by the paint where the paint shows, metallic and smoothness from the mask, its occlusion
    darkening the base color, and the normal map."""
    material = bpy.data.materials.new("DartHull")
    n = Nodes(material)
    uv = n.node("ShaderNodeUVMap", uv_map="UVMap").outputs["UV"]

    def texture(name):
        node = n.node("ShaderNodeTexImage", image=images[name], interpolation="Linear")
        n.link(uv, node.inputs["Vector"])
        return node

    base, mask, normal = texture("BaseColor"), texture("Mask"), texture("Normal")
    paint = n.node("ShaderNodeRGB", name="Paint")
    paint.outputs[0].default_value = (*hex_linear(0x3FA9FF), 1.0)
    channels = n.node("ShaderNodeSeparateColor")
    n.link(mask.outputs["Color"], channels.inputs["Color"])
    tint = n.mix((1.0, 1.0, 1.0), paint.outputs[0], base.outputs["Alpha"])
    albedo = n.scale(n.vector("MULTIPLY", base.outputs["Color"], tint), channels.outputs["Green"])
    bsdf = n.node("ShaderNodeBsdfPrincipled")
    n.link(albedo, bsdf.inputs["Base Color"])
    n.link(channels.outputs["Red"], bsdf.inputs["Metallic"])
    n.link(n.math("SUBTRACT", 1.0, mask.outputs["Alpha"]), bsdf.inputs["Roughness"])
    normal_map = n.node("ShaderNodeNormalMap", uv_map="UVMap")
    n.link(normal.outputs["Color"], normal_map.inputs["Color"])
    n.link(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    n.output(bsdf.outputs[0])
    return material


def export_materials(objects, materials, hull):
    """Gives each mesh the export's materials: every surface the maps describe becomes the hull's one material;
    the glows and the plumes keep their own. Only the materials a mesh uses stay on it."""
    by_slot = {HULL: hull, EXPORT_EYE: materials[EYE], EXPORT_ENGINE_GLOW: materials[ENGINE_GLOW],
               EXPORT_CHARGE_GLOW: materials[CHARGE_GLOW], PLUME: plume_material()}
    for obj in objects:
        mesh = obj.data
        if is_plume(obj):
            slots = [PLUME] * len(mesh.materials)
        else:
            slots = [EXPORT_SLOT.get(i, HULL) for i in range(len(mesh.materials))]
        used = sorted({slots[p.material_index] for p in mesh.polygons})
        indices = [slots[p.material_index] for p in mesh.polygons]
        mesh.materials.clear()
        for slot in used:
            mesh.materials.append(by_slot[slot])
        mesh.polygons.foreach_set("material_index", [used.index(i) for i in indices])


# ---------------------------------------------------------------------------------------------------------
# The review renders


def review_markers(materials, marks):
    """Spheres on the mount points, labels above and below the Dart, and leader lines to them."""
    objects = []
    above = sorted([m for m in marks if m[2] > 0], key=lambda m: m[1].x)
    below = [m for m in marks if m[2] < 0]
    for side, group in ((1, above), (-1, below)):
        for i, (text, position, _) in enumerate(group):
            tier = i % 4 if side > 0 else 0
            label_y = side * (0.48 + 0.06 * tier)
            label_x = position.x
            part = Part("Marker." + text)
            part.sphere((position.x, position.y, position.z + 0.03), 0.009, MARKER)
            part.beam((position.x, position.y, 0.09), (label_x, label_y - side * 0.012, 0.09), 0.0025, 0.0005,
                      LEADER)
            objects.append(part.finish(materials))
            curve = bpy.data.curves.new("Label." + text, "FONT")
            curve.body = text
            curve.size = 0.032
            curve.align_x = "CENTER"
            curve.align_y = "CENTER"
            label = bpy.data.objects.new("Label." + text, curve)
            label.data.materials.append(materials[LABEL])
            bpy.context.scene.collection.objects.link(label)
            label.location = (label_x, label_y, 0.1)
            objects.append(label)
    return objects


def render_dart(draft_id, root, materials, marks):
    out = os.path.join(RENDERS_DIR, draft_id)
    os.makedirs(out, exist_ok=True)
    temp = os.path.join(out, "_cell.png")

    # Close-ups, lit like a studio.
    setup_scene(STUDIO_BACKGROUND, 0x25303F, 0.35)
    rig = studio_rig()
    set_paint(materials, 0x3FA9FF)
    set_charge(materials, 0.0)
    cameras = [
        ("closeup-three-quarter-rear.png", add_camera("Rear", (-1.45, 1.05, 0.8), (0.0, 0, -0.04), lens=58)),
        ("closeup-three-quarter-front.png", add_camera("Front", (1.45, 1.1, 0.72), (-0.02, 0, -0.04), lens=58)),
    ]
    for file, camera in cameras:
        render(os.path.join(out, file), camera, 1600, 1000)
    side = add_camera("Side", (0, -3, 0.0), (0, 0, 0), ortho_scale=1.12)
    render(os.path.join(out, "closeup-side.png"), side, 1600, 520)
    # Details close up: the nose with its guns and retro jets, the spine's hatch and blocks, the tail.
    for file, location, target in (("detail-nose.png", (0.55, 0.42, 0.28), (0.26, 0.02, 0.0)),
                                   ("detail-spine.png", (0.18, 0.30, 0.42), (-0.06, 0.03, 0.04)),
                                   ("detail-tail.png", (-0.80, 0.42, 0.30), (-0.40, 0.06, 0.0))):
        render(os.path.join(out, file), add_camera("Detail", location, target, lens=60), 1600, 1000)

    # Parts: straight from above, the guns charged, each mount point labeled.
    set_charge(materials, 1.0)
    markers = review_markers(materials, marks)
    top = add_camera("Top", (0, 0, 3), (0, 0, 0), ortho_scale=1.47, up_y=True)  # spans the taller side
    top.location = (-0.01, 0.0, 3)
    render(os.path.join(out, "parts-top.png"), top, 1600, 1800)
    for obj in markers:
        bpy.data.objects.remove(obj)
    set_charge(materials, 0.0)

    # From here on the battlefield's light: its sun over Void, so that a roll reads as it would in the game.
    for obj in rig:
        bpy.data.objects.remove(obj)
    setup_scene(VOID, 0x5A6690, 0.6)
    battlefield_rig()

    # Banking, close up from above: level and rolled into a right turn.
    cells = []
    for angle in BANK_ANGLES:
        root.rotation_euler = (math.radians(angle), 0, 0)
        cells.append(render_cell(temp, add_camera("Bank", (0, 0, 3), None, ortho_scale=1.1, up_y=True), 640))
    root.rotation_euler = (0, 0, 0)
    save_rgb(np.hstack(cells), os.path.join(out, "banked-closeup.png"))

    # Gameplay size: each Dart a few pixels long.
    cell_size = 48
    rows = []
    for length in GAMEPLAY_LENGTHS:
        camera = add_camera("Game", (0, 0, 3), None, ortho_scale=cell_size / length, up_y=True)
        row = []
        for _, color in PLAYER_COLORS:
            set_paint(materials, color)
            row.append(render_cell(temp, camera, cell_size))
        rows.append(np.hstack(row))
    camera = add_camera("Game", (0, 0, 3), None, ortho_scale=cell_size / GAMEPLAY_LENGTH, up_y=True)
    banked_rows = []
    for angle in GAMEPLAY_BANK_ANGLES:
        root.rotation_euler = (math.radians(angle), 0, 0)
        row = []
        for _, color in PLAYER_COLORS:
            set_paint(materials, color)
            row.append(render_cell(temp, camera, cell_size))
        banked_rows.append(np.hstack(row))
    root.rotation_euler = (0, 0, 0)
    sheet = np.vstack(rows + banked_rows)
    save_rgb(sheet, os.path.join(out, "gameplay-colors.png"))
    save_rgb(enlarge(sheet, 4), os.path.join(out, "gameplay-colors-x4.png"))

    if os.path.exists(SANDBOX_CAPTURE):
        comparison(out, sheet, cell_size)
    else:
        print("Squadra: no Sandbox capture at", SANDBOX_CAPTURE, "- comparison pictures skipped")
    set_paint(materials, 0x3FA9FF)


# The part of the Sandbox capture the comparison shows: a planet with its stationed Darts, at the starting
# view's scale (left, top, width, height in capture pixels).
SANDBOX_CROP = (540, 130, 500, 440)


def comparison(out, sheet, cell_size):
    """Today's Darts and a planet beside the model at the same scale: the 20-pixel rows of the sheet."""
    capture = load_rgb(SANDBOX_CAPTURE)
    left, top, width, height = SANDBOX_CROP
    crop = capture[top:top + height, left:left + width]
    level = sheet[cell_size:2 * cell_size]
    banked = sheet[3 * cell_size:4 * cell_size]
    gap = 12
    panel_width = level.shape[1]
    panel = solid(height, panel_width, VOID)
    y = (height - 2 * cell_size - gap) // 2
    panel[y:y + cell_size] = level
    panel[y + cell_size + gap:y + 2 * cell_size + gap] = banked
    divider = solid(height, 2, 0x232A6B)
    picture = np.hstack([crop, divider, panel])
    save_rgb(picture, os.path.join(out, "comparison.png"))
    save_rgb(enlarge(picture, 3), os.path.join(out, "comparison-x3.png"))


# ---------------------------------------------------------------------------------------------------------
# The comparison with the concept

CONCEPT = os.path.join(HERE, "reference", "dart-concept-a2-interceptor.png")
TURNAROUND = os.path.join(HERE, "reference", "dart-a2-turnaround.png")
# The concept's top view: 787 pixels per unit, the nose tip at pixel (857, 444). The region compared.
CONCEPT_TOP = (40, 180, 860, 530)
CONCEPT_SCALE = 787.0
CONCEPT_NOSE = (857, 444)
CONCEPT_BLUE = 0x2F6CF0


def compare_dart_with_concept(out_dir, materials):
    """Renders the comparisons with the concept, painted the concept's blue."""
    set_paint(materials, CONCEPT_BLUE)
    compare_with_concept(out_dir, CONCEPT, (CONCEPT_TOP, CONCEPT_SCALE, CONCEPT_NOSE, 0.5), concept_views())
    set_paint(materials, 0x3FA9FF)


# The concept's three-quarter view, solved from five landmarks (nose tip, nozzle, wingtips, hatch): nearly
# orthographic, looking down from the rear right and rolled. Direction to the camera, the point at the
# picture's centre, roll in degrees, pixels per unit, and the concept's region.
CONCEPT_THREE_QUARTER = (CONCEPT, (-0.383, -0.351, 0.855), (-0.01, 0.02, -0.216), 19.7, 770.0,
                         (930, 190, 840, 520))


def concept_views():
    """The views compared with the concept: its three-quarter view, and the generated turnaround's side and
    front views (881 pixels per unit; its spans are too wide, so those two are for heights only)."""
    return {"three-quarter": CONCEPT_THREE_QUARTER,
            "turnaround-side": (TURNAROUND, (0, -1, 0), (0.0233, 0, 0.0068), 0, 881.0, (290, 640, 900, 170)),
            "turnaround-front": (TURNAROUND, (1, 0, 0), (0, -0.0125, 0.031), 0, 881.0, (250, 880, 200, 130))}


def stable_fbx_ids():
    """Blender's FBX exporter gives each object an ID from Python's hash of its name, which changes from run to run;
    a hash of the name's bytes in its place makes a rerun write the same file, but for when it was written."""
    import hashlib
    from io_scene_fbx import fbx_utils
    original = getattr(fbx_utils, "_squadra_key_to_uuid", fbx_utils._key_to_uuid)
    fbx_utils._squadra_key_to_uuid = original

    def key_to_uuid(uuids, key):
        if not (isinstance(key, int) and 0 <= key < 2 ** 63):
            key = int.from_bytes(hashlib.sha1(repr(key).encode("utf-8")).digest()[:8], "little") >> 1
        return original(uuids, key)

    fbx_utils._key_to_uuid = key_to_uuid


def export_dart(root):
    """Writes the close-up model as an FBX for Unity: the hull, its parts, plumes, mount points and muzzle points
    under the root, with their names, UVs and materials, normals as built (sharp where the surface turns
    sharply) and no tangents: Unity computes them the way the bake did. Unity turns only the root to stand the
    model up; under it the hull comes in with its nose along +X, its left along +Y and its top along -Z, as a
    Dart lies on the battlefield seen by the game's camera, so the Dart look sets the root's rotation back to
    none. An FBX records when it was written, so a rerun changes the file even when the model is the same."""
    os.makedirs(EXPORT_DIR, exist_ok=True)
    stable_fbx_ids()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in [root] + list(root.children_recursive):
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.abspath(EXPORT_PATH), use_selection=True,
                             object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF", use_tspace=False,
                             add_leaf_bones=False, bake_anim=False, path_mode="STRIP")


def count_vertices(root):
    meshes = [o for o in root.children_recursive if o.type == "MESH"]
    return {o.name: len(o.data.vertices) for o in meshes}


def main():
    global RENDERS_DIR
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--renders" in args:
        RENDERS_DIR = args[args.index("--renders") + 1]
    root, materials, marks = build_dart()
    if "--compare" in args:
        compare_dart_with_concept(args[args.index("--compare") + 1], materials)
        return
    plumes = [o for o in root.children_recursive if is_plume(o)]
    lows = low_meshes(root)
    sources = finish_low(lows)
    unwrap(lows)
    maps = textures(bake_maps(root, sources))
    saving = "--renders" not in args
    # Beside the trial renders, the trial maps, to look at; otherwise the maps for Unity.
    save_textures(maps, TEXTURE_DIR if saving else os.path.join(RENDERS_DIR, "textures"))
    export_materials(lows + plumes, materials, hull_material(preview_images(maps, saving)))
    counts = count_vertices(root)
    print("Squadra: %d vertices (%s)" % (sum(counts.values()),
                                         ", ".join("%s %d" % item for item in sorted(counts.items()))))
    if saving:
        os.makedirs(MODEL_DIR, exist_ok=True)
        blend = os.path.join(MODEL_DIR, "dart-a.blend")
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True, relative_remap=True)
        if os.path.exists(blend + "1"):
            os.remove(blend + "1")  # Blender's backup of the previous build
        export_dart(root)
    if "--no-render" not in args:
        render_dart("a", root, materials, marks)
        compare_dart_with_concept(os.path.join(RENDERS_DIR, "a"), materials)
    print("Squadra: built the Dart's close-up model")


main()
