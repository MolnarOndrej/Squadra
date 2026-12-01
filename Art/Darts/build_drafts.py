"""Builds the stage 1 Dart draft (blockout) of design A, interceptor, and renders it for review.

Run from the repository root with Blender 5.3, headless and without local add-ons:

    blender --background --factory-startup --python Art/Darts/build_drafts.py

Options after `--`: `--no-render` only saves the .blend file; `--renders <dir>` renders into another folder
without saving the .blend (for looking before replacing the review renders); `--compare <dir>` only renders
the views compared with the concept into that folder.

What it writes (see Art/Darts/README.md for how to read the pictures):

    Art/Darts/drafts/dart-draft-a.blend   hull, engine, retro jets, guns, shield emitter, mount points and
                                          muzzle points, nose along +X, top along +Z
    Art/Darts/renders/a/*.png             close-ups, parts, gameplay-size colors, banking, the comparison with
                                          today's Darts, and the comparisons with the concept

The specification is specifications/dart-look-stage-1-concept-spec.md. A change made by hand in the .blend
goes back into this script: the .blend file is rebuilt from scratch on every run.
"""

import math
import os
import sys
import time

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
DRAFTS_DIR = os.path.join(HERE, "drafts")
RENDERS_DIR = os.path.join(HERE, "renders")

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


# ---------------------------------------------------------------------------------------------------------
# Colors and materials

def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_linear(value):
    return tuple(srgb_to_linear(((value >> shift) & 0xFF) / 255.0) for shift in (16, 8, 0))


def hex_srgb(value):
    return tuple(((value >> shift) & 0xFF) / 255.0 for shift in (16, 8, 0))


# The game's palette (Assets/Squadra/Visuals/Palette.cs): six players and the neutral guards.
PLAYER_COLORS = (
    ("blue", 0x3FA9FF),
    ("red", 0xFF4D5E),
    ("green", 0x4FD675),
    ("yellow", 0xF2E24A),
    ("purple", 0xB47CFF),
    ("orange", 0xFF9340),
    ("gray", 0x9AA3B5),
)
VOID = 0x05060F           # Palette.Void, the battlefield background
STUDIO_BACKGROUND = 0x111823

PAINT, GUNMETAL, GRAPHITE, HEAT_RIM, NOZZLE_INSIDE, EYE, ENGINE_GLOW, CHARGE_GLOW, SHIELD_NODE, MARKER, \
    LABEL, LEADER = range(12)

# The guns' charge glow has a color of its own: not an owner's, not the sensor eye's cyan, not the engine's
# hot white. Per-Dart battles will give shots one look and the charge glow follows it; until then this
# placeholder only has to stand apart.
CHARGE_COLOR = 0xFF3CA0


def make_material(name, color, metallic=0.0, roughness=0.5, emission=None, strength=0.0):
    material = bpy.data.materials.new(name)
    if material.node_tree is None:  # before Blender 5, materials started without nodes
        material.use_nodes = True
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = strength
    return material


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
    bsdf = materials[PAINT].node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*hex_linear(color_hex), 1.0)


def set_charge(materials, amount):
    """The guns' charge glow, from none (bare hardware) to full."""
    bsdf = materials[CHARGE_GLOW].node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Emission Strength"].default_value = 14.0 * amount


# ---------------------------------------------------------------------------------------------------------
# Geometry

def signed_area(outline):
    return 0.5 * sum(x0 * y1 - x1 * y0 for (x0, y0), (x1, y1) in zip(outline, outline[1:] + outline[:1]))


def mirrored(half):
    """A full outline from its left half (+Y), which runs from the nose (y = 0) to the tail centre (y = 0)."""
    return list(half) + [(x, -y) for x, y in reversed(half[1:-1])]


def mirror_y(outline):
    return [(x, -y) for x, y in reversed(outline)]


class Part:
    """One object's mesh, built in the object's own space with one material index per face."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()

    def _faces(self, faces, material):
        for face in faces:
            face.material_index = material

    def convex(self, points, material):
        verts = [self.bm.verts.new(p) for p in points]
        result = bmesh.ops.convex_hull(self.bm, input=verts)
        self._faces([g for g in result["geom"] if isinstance(g, bmesh.types.BMFace)], material)
        unused = result["geom_interior"] + result["geom_unused"]
        if unused:
            bmesh.ops.delete(self.bm, geom=[v for v in unused if isinstance(v, bmesh.types.BMVert)],
                             context="VERTS")

    def beam(self, p0, p1, width, height, material):
        """A box from p0 to p1, flat side up."""
        p0, p1 = Vector(p0), Vector(p1)
        along = (p1 - p0).normalized()
        side = along.cross(Vector((0, 0, 1)))
        if side.length < 1e-6:
            side = Vector((0, 1, 0))
        side = side.normalized() * width / 2
        up = side.cross(along).normalized() * height / 2
        corners = [p + s + u for p in (p0, p1) for s in (side, -side) for u in (up, -up)]
        self.convex(corners, material)

    def lathe(self, profile, materials, segments=24, centre=(0, 0, 0)):
        """Turns a profile of (x, radius) points around the X axis; materials[i] is segment i's material.
        A radius of zero closes the surface at the axis."""
        cx, cy, cz = centre
        rings = []
        for x, r in profile:
            if r <= 0:
                rings.append([self.bm.verts.new((cx + x, cy, cz))])
            else:
                rings.append([self.bm.verts.new((cx + x, cy + r * math.cos(2 * math.pi * s / segments),
                                                  cz + r * math.sin(2 * math.pi * s / segments)))
                              for s in range(segments)])
        for i, (a, b) in enumerate(zip(rings, rings[1:])):
            faces = []
            for s in range(segments):
                t = (s + 1) % segments
                if len(a) == 1 and len(b) == 1:
                    continue
                if len(a) == 1:
                    faces.append(self.bm.faces.new((a[0], b[t], b[s])))
                elif len(b) == 1:
                    faces.append(self.bm.faces.new((a[s], a[t], b[0])))
                else:
                    faces.append(self.bm.faces.new((a[s], a[t], b[t], b[s])))
            self._faces(faces, materials[i])

    def sphere(self, centre, radius, material, segments=16, rings=8, z_scale=1.0):
        result = bmesh.ops.create_uvsphere(self.bm, u_segments=segments, v_segments=rings, radius=radius,
                                           matrix=Matrix.Translation(centre) @ Matrix.Diagonal((1, 1, z_scale, 1)))
        faces = {f for v in result["verts"] for f in v.link_faces}
        self._faces(faces, material)

    def finish(self, materials, parent=None, location=(0, 0, 0), smooth=False):
        mesh = bpy.data.meshes.new(self.name)
        self.bm.normal_update()
        self.bm.to_mesh(mesh)
        self.bm.free()
        for material in materials:
            mesh.materials.append(material)
        if smooth:
            for polygon in mesh.polygons:
                polygon.use_smooth = True
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent = parent
        obj.location = location
        return obj


def empty(name, parent, location, display="PLAIN_AXES", size=0.03, rotation=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    obj.empty_display_type = display
    obj.empty_display_size = size
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    obj.location = location
    obj.rotation_euler = rotation
    return obj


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
A_BODY = [(-0.385, 0.028, 0.056, 0.050, 0.032, 0.046),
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


def oriented_box(centre, axes, halves):
    """The eight corners of a box at centre with the given axes and half sizes."""
    c = Vector(centre)
    ax = [Vector(a).normalized() * h for a, h in zip(axes, halves)]
    return [c + i * ax[0] + j * ax[1] + k * ax[2] for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]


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
    for outline in (A_TAIL_ARMOUR, mirror_y(A_TAIL_ARMOUR)):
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
    part.lathe([(0.488, 0.0), (0.488, 0.0042), (0.509, 0.0)], [GUNMETAL, GUNMETAL], segments=8)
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
                   [NOZZLE_INSIDE] * 3, segments=24, centre=(0, sign * gy, gz))
        # Its inner edge stops at the spine's side, so the bay sits against the spine as in the concept.
        trough = [(0.003, 0.0), (0.003, 0.0100), (0.008, 0.0128), (0.016, 0.0150), (0.024, 0.0155),
                  (0.042, 0.0155), (0.054, 0.0110), (0.066, 0.0098), (0.072, 0.0088), (0.075, 0.0045),
                  (0.112, 0.0045), (0.112, 0.0)]
        part.lathe([(gx + x, r) for x, r in trough], [NOZZLE_INSIDE] * (len(trough) - 1), segments=32,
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


def triangulate(outline):
    """Ear-clipping triangulation of a simple polygon."""
    pts = list(outline)
    if signed_area(pts) < 0:
        pts = pts[::-1]

    def cross(o, u, v):
        return (u[0] - o[0]) * (v[1] - o[1]) - (u[1] - o[1]) * (v[0] - o[0])

    triangles = []
    while len(pts) > 3:
        for i in range(len(pts)):
            a, b, c = pts[i - 1], pts[i], pts[(i + 1) % len(pts)]
            if cross(a, b, c) <= 0:
                continue
            if any(cross(a, b, p) >= 0 and cross(b, c, p) >= 0 and cross(c, a, p) >= 0
                   for p in pts if p not in (a, b, c)):
                continue
            triangles.append((a, b, c))
            del pts[i]
            break
        else:
            raise ValueError("Squadra: cannot triangulate an outline")
    triangles.append(tuple(pts))
    return triangles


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
            points = [(x + 0.0033 * math.cos(2 * math.pi * i / 12), sign * 0.047 + 0.0033 * math.sin(2 * math.pi * i / 12),
                       h) for i in range(12) for h in (z - 0.003, z + 0.03)]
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


def bmesh_object(name, bm, materials):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    for material in materials:
        mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def carve(obj, cutter):
    """Cuts the cutter's volume out of the object; the new walls take the cutter's dark material."""
    modifier = obj.modifiers.new("Carve", "BOOLEAN")
    modifier.operation = "DIFFERENCE"
    modifier.solver = "EXACT"
    modifier.object = cutter
    modifier.material_mode = "TRANSFER"
    modifier.use_self = True  # the cutters overlap one another, and the wing's chamfer folds at the fin tips
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = bpy.data.meshes.new_from_object(evaluated)
    obj.modifiers.remove(modifier)
    old = obj.data
    obj.data = mesh
    bpy.data.meshes.remove(old)


def join(objects, name, parent):
    """Joins the hull's pieces into one object, keeping each face's material."""
    bm = bmesh.new()
    for obj in objects:
        verts = [bm.verts.new(v.co) for v in obj.data.vertices]
        for polygon in obj.data.polygons:
            bm.faces.new([verts[i] for i in polygon.vertices]).material_index = polygon.material_index
    materials = list(objects[0].data.materials)
    for obj in objects:
        bpy.data.objects.remove(obj)
    hull = bmesh_object(name, bm, materials)
    hull.parent = parent
    return hull


# ---------------------------------------------------------------------------------------------------------
# The parts on the hull's mount points. Each is built in its mount point's space, front along +X, so that
# another part can take its place under the same mount.

def build_engine(materials, mount):
    """The main engine: an armoured collar with eight clamps round a heat-stained bell that stands out
    behind it, the hot glow deep inside at the throat."""
    part = Part("Engine")
    # Collar: front lip, two segments split by a groove, rear lip.
    part.lathe([(0.004, 0.055), (0.004, 0.067), (0.0, 0.070), (-0.022, 0.070), (-0.024, 0.0675),
                (-0.026, 0.070), (-0.046, 0.070), (-0.049, 0.065), (-0.049, 0.056)],
               [GUNMETAL, GUNMETAL, GUNMETAL, GRAPHITE, GRAPHITE, GUNMETAL, GUNMETAL, GRAPHITE], segments=48)
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        radial = Vector((0, math.cos(a), math.sin(a)))
        side = Vector((0, -math.sin(a), math.cos(a)))
        part.convex(oriented_box(radial * 0.0725 + Vector((-0.0245, 0, 0)), ((1, 0, 0), side, radial),
                                 (0.0255, 0.0065, 0.0045)), GRAPHITE)
    # Bell: outside from the collar back to the heat-stained rim, then down the inside to the throat.
    part.lathe([(-0.049, 0.056), (-0.066, 0.0595), (-0.082, 0.065), (-0.0845, 0.064), (-0.082, 0.061),
                (-0.060, 0.051), (-0.035, 0.040), (-0.015, 0.032)],
               [GRAPHITE, HEAT_RIM, HEAT_RIM, NOZZLE_INSIDE, NOZZLE_INSIDE, NOZZLE_INSIDE, NOZZLE_INSIDE],
               segments=48)
    part.lathe([(-0.015, 0.032), (-0.012, 0.016), (-0.011, 0.0)], [ENGINE_GLOW, ENGINE_GLOW], segments=48)
    return part.finish(materials, parent=mount)


def build_retro_jet(materials, mount, name):
    """A retro jet: a braking thruster that fires forward to slow the Dart while the main engine is cut. A
    pod hung under the nose ledge on a short pylon, with a small nozzle sunk in its open front. The whole
    jet is the part, so moving or swapping its mount takes all of it."""
    part = Part(name)
    # The pod: a tapered rear, then a cylinder open at the front down to the nozzle.
    part.lathe([(-0.075, 0.0), (-0.075, 0.004), (-0.050, 0.0125), (0.0, 0.0125), (0.0, 0.0098),
                (-0.028, 0.0098), (-0.028, 0.0)],
               [GRAPHITE, GRAPHITE, GRAPHITE, GUNMETAL, NOZZLE_INSIDE, NOZZLE_INSIDE], segments=16)
    # The pylon up into the ledge.
    part.convex([(x, y, z) for x in (-0.062, -0.006) for y in (-0.003, 0.003) for z in (0.010, 0.016)], GRAPHITE)
    part.lathe([(-0.028, 0.0), (-0.028, 0.006), (-0.004, 0.0085), (0.0, 0.0095), (0.0015, 0.0090),
                (-0.002, 0.0075), (-0.020, 0.0045), (-0.020, 0.0)],
               [GRAPHITE, GRAPHITE, HEAT_RIM, HEAT_RIM, NOZZLE_INSIDE, NOZZLE_INSIDE, NOZZLE_INSIDE], segments=16)
    return part.finish(materials, parent=mount)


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
    part.lathe([(-0.024, 0.0), (-0.024, 0.0045), (0.006, 0.0045), (0.006, 0.0)], [GUNMETAL] * 3, segments=24)
    part.lathe([(-0.0175, 0.0), (-0.0175, 0.0060), (-0.0150, 0.0060), (-0.0150, 0.0)], [GRAPHITE] * 3,
               segments=24)
    part.lathe(GUN_PROFILE, [GUNMETAL] * (len(GUN_PROFILE) - 1), segments=24)
    part.lathe([(0.0418, 0.0115), (0.0418, 0.0118), (0.0440, 0.0118), (0.0440, 0.0112)], [CHARGE_GLOW] * 3,
               segments=24)
    part.lathe(GUN_FRONT, [GUNMETAL] * (len(GUN_FRONT) - 3) + [NOZZLE_INSIDE] * 2, segments=20)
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
               [GUNMETAL, GUNMETAL, GRAPHITE, GRAPHITE, SHIELD_NODE], segments=32)
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        part.lathe([(0.0030, 0.0), (0.0030, 0.0017), (0.0047, 0.0017), (0.0051, 0.0009), (0.0051, 0.0)],
                   [GRAPHITE, GRAPHITE, GUNMETAL, GUNMETAL], segments=8,
                   centre=(0, 0.0195 * math.cos(a), 0.0195 * math.sin(a)))
    obj = part.finish(materials, parent=mount)
    obj.rotation_euler = (0, -math.pi / 2, 0)  # the lathe turns round X; lay the hatch on the spine
    return obj


def build_sensor_eye(materials, hull):
    part = Part("SensorEye")
    part.sphere((0, 0, 0), 0.0055, EYE)
    return part.finish(materials, parent=hull, location=(0.479, 0, 0.002), smooth=True)


def build_dart():
    """Builds draft A under a root empty named Dart. Returns the root, the materials and the review marks."""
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
    tail = build_tail(materials)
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
        build_retro_jet(materials, retro_mount, "RetroJet." + side)
        wing_mount = empty("Mount.Wing." + side, hull, (-0.24, sign * 0.19, 0.0))
        if side == "L":
            marks.append(("gun mount", Vector(mount.location), 1))
            marks.append(("charge glow", Vector(mount.location) + charge, 1))
            marks.append(("muzzle", Vector(mount.location) + Vector((GUN_LENGTH, 0, 0)), 1))
            marks.append(("retro jet", Vector(retro_mount.location), 1))
            marks.append(("wing/armor mount", Vector(wing_mount.location), 1))
    return root, materials, marks


# ---------------------------------------------------------------------------------------------------------
# Rendering

def eevee_engine():
    engines = bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys()
    return "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else "BLENDER_EEVEE_NEXT"


def setup_scene(background_hex, ambient_hex, ambient_strength):
    scene = bpy.context.scene
    scene.render.engine = eevee_engine()
    scene.eevee.taa_render_samples = 64
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.film_transparent = False
    scene.render.resolution_percentage = 100

    # What the camera sees behind the Dart is the plain background; what lights it is a dim ambient.
    world = bpy.data.worlds.new("World")
    scene.world = world
    if world.node_tree is None:
        world.use_nodes = True
    nodes, links = world.node_tree.nodes, world.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputWorld")
    mix = nodes.new("ShaderNodeMixShader")
    path = nodes.new("ShaderNodeLightPath")
    ambient = nodes.new("ShaderNodeBackground")
    ambient.inputs["Color"].default_value = (*hex_linear(ambient_hex), 1)
    ambient.inputs["Strength"].default_value = ambient_strength
    seen = nodes.new("ShaderNodeBackground")
    seen.inputs["Color"].default_value = (*hex_linear(background_hex), 1)
    links.new(path.outputs["Is Camera Ray"], mix.inputs["Fac"])
    links.new(ambient.outputs["Background"], mix.inputs[1])
    links.new(seen.outputs["Background"], mix.inputs[2])
    links.new(mix.outputs["Shader"], output.inputs["Surface"])


def add_light(name, kind, location, target, energy, color=(1, 1, 1), size=1.0):
    data = bpy.data.lights.new(name, kind)
    data.energy = energy
    data.color = color
    if kind == "AREA":
        data.size = size
    elif kind == "SUN":
        data.angle = math.radians(2)
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = location
    look_at(obj, target)
    return obj


def look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def add_camera(name, location, target, ortho_scale=None, lens=60, up_y=False):
    data = bpy.data.cameras.new(name)
    if ortho_scale:
        data.type = "ORTHO"
        data.ortho_scale = ortho_scale
    else:
        data.lens = lens
    data.clip_start = 0.01
    data.clip_end = 100
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = location
    if up_y:
        obj.rotation_euler = (0, 0, 0)  # straight down, nose (+X) to the right, the Dart's left (+Y) up
    else:
        look_at(obj, target)
    return obj


def studio_rig():
    """Three large soft lights over a dark background, like a product shot."""
    return [add_light("Key", "AREA", (-0.8, 1.2, 3.0), (0, 0, 0), 120, (1.0, 0.97, 0.92), 3.0),
            add_light("Fill", "AREA", (1.6, -1.8, 1.4), (0, 0, 0), 45, (0.82, 0.88, 1.0), 3.0),
            add_light("Rim", "AREA", (-2.4, -0.4, 1.2), (0, 0, 0), 70, (0.85, 0.9, 1.0), 1.5)]


def battlefield_rig():
    """The battlefield's light: one warm sun just outside the top-left of the screen."""
    return [add_light("Sun", "SUN", (-1, 1, 1.6), (0, 0, 0), 3.4, hex_linear(0xFFDDB0))]


def render(path, camera, width, height):
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.filepath = temporary(path)
    bpy.ops.render.render(write_still=True)
    move_into_place(temporary(path), path)


def temporary(path):
    return path[:-4] + ".writing.png"


def move_into_place(source, path):
    """Replaces path with source. A picture open in a viewer, or being indexed, can be locked for a moment
    on Windows, so this tries again for a few seconds before giving up."""
    for attempt in range(40):
        try:
            os.replace(source, path)
            return
        except PermissionError:
            if attempt == 39:
                raise
            time.sleep(0.25)


def load_rgb(path):
    """An image as top-down rows of sRGB floats."""
    image = bpy.data.images.load(path)
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(height, width, 4)[::-1, :, :3].copy()


def save_rgb(array, path):
    height, width, _ = array.shape
    rgba = np.ones((height, width, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(array[::-1], 0, 1)
    image = bpy.data.images.new("save", width, height, alpha=False)
    image.pixels.foreach_set(rgba.ravel())
    image.filepath_raw = temporary(path)
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)
    move_into_place(temporary(path), path)


def enlarge(array, factor):
    """Nearest-neighbour enlargement, so each game pixel stays a crisp square."""
    return np.repeat(np.repeat(array, factor, axis=0), factor, axis=1)


def solid(height, width, color_hex):
    return np.tile(np.array(hex_srgb(color_hex), dtype=np.float32), (height, width, 1))


def render_cell(path, camera, size):
    render(path, camera, size, size)
    cell = load_rgb(path)
    os.remove(path)
    return cell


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


def render_draft(draft_id, root, materials, marks):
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
    """Today's Darts and a planet beside the draft at the same scale: the 20-pixel rows of the sheet."""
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

CONCEPT = os.path.join(HERE, "reference", "dart-concept-a2-interceptor.png")
TURNAROUND = os.path.join(HERE, "reference", "dart-a2-turnaround.png")
# The concept's top view: 787 pixels per unit, the nose tip at pixel (857, 444). The region compared.
CONCEPT_TOP = (40, 180, 860, 530)
CONCEPT_SCALE = 787.0
CONCEPT_NOSE = (857, 444)
CONCEPT_BLUE = 0x2F6CF0


def compare_with_concept(out_dir, root, materials, cameras):
    """Renders the draft as the concept shows it and puts the two side by side, for checking the model
    against the concept while modeling. Writes only to out_dir."""
    os.makedirs(out_dir, exist_ok=True)
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    setup_scene(0x141B26, 0x25303F, 0.35)
    studio_rig()
    set_paint(materials, CONCEPT_BLUE)
    concept = load_rgb(CONCEPT)
    left, top, width, height = CONCEPT_TOP
    centre_x = (left + width / 2 - CONCEPT_NOSE[0]) / CONCEPT_SCALE + 0.5
    centre_y = (CONCEPT_NOSE[1] - (top + height / 2)) / CONCEPT_SCALE
    camera = add_camera("CompareTop", (centre_x, centre_y, 3), None, ortho_scale=width / CONCEPT_SCALE, up_y=True)
    path = os.path.join(out_dir, "_compare.png")
    render(path, camera, width, height)
    mine = load_rgb(path)
    theirs = concept[top:top + height, left:left + width]
    save_rgb(np.vstack([theirs, mine]), os.path.join(out_dir, "concept-top.png"))
    save_rgb(theirs * 0.5 + mine * 0.5, os.path.join(out_dir, "concept-top-overlay.png"))
    for name, (image, direction, target, roll, scale, region) in cameras.items():
        reference = load_rgb(image)
        camera = add_camera("Compare" + name, Vector(target) + Vector(direction).normalized() * 3, target,
                            ortho_scale=region[2] / scale)
        turn = (Vector(target) - camera.location).to_track_quat("-Z", "Y")
        camera.rotation_euler = (turn @ Quaternion((0, 0, 1), math.radians(roll))).to_euler()
        l, t, w, h = region
        render(path, camera, w, h)
        save_rgb(np.vstack([reference[t:t + h, l:l + w], load_rgb(path)]), os.path.join(out_dir, "concept-" + name + ".png"))
    os.remove(path)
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


def main():
    global RENDERS_DIR
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--renders" in args:
        RENDERS_DIR = args[args.index("--renders") + 1]
    root, materials, marks = build_dart()
    if "--compare" in args:
        compare_with_concept(args[args.index("--compare") + 1], root, materials, concept_views())
        return
    if "--renders" not in args:
        os.makedirs(DRAFTS_DIR, exist_ok=True)
        blend = os.path.join(DRAFTS_DIR, "dart-draft-a.blend")
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
        if os.path.exists(blend + "1"):
            os.remove(blend + "1")  # Blender's backup of the previous build
    if "--no-render" not in args:
        render_draft("a", root, materials, marks)
        compare_with_concept(os.path.join(RENDERS_DIR, "a"), root, materials, concept_views())
    print("Squadra: built draft A")


main()
