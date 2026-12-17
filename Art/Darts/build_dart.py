"""Builds the Dart's close-up model, design A, interceptor: the stage 1 draft with full detail, its baked maps,
the parts the engine states drive, and the export for Unity, and renders it for review.

Run from the repository root with Blender 5.3, headless and without local add-ons:

    blender --background --factory-startup --python Art/Darts/build_dart.py

Options after `--`: `--no-render` only saves the .blend file, the export and the textures; `--renders <dir>`
renders into another folder, with the maps in its `textures` folder, without saving the .blend, the export or
the textures (for looking before replacing them); `--compare <dir>` only renders the views compared with the concept into that
folder, from the model before its detail and bakes, which is quick; `--map-picture` only renders the picture the
detail map is drawn on (renders/detail/model-top.png, or under `--renders`), also quick; `--bake-cache <file>`
also saves what the bake gives the finish, so dart_finish.py can compose the maps again in seconds without baking.

The surface detail comes from detail-map-model.json, drawn on that picture with
Art/ConceptToModel/part_map_editor.py.

What it writes (see Art/Darts/README.md for how to read the pictures):

    Art/Darts/model/dart-a.blend          the close-up model: hull, engine, retro jets, guns, shield emitter,
                                          their plumes and puffs, mount points and muzzle points, nose along
                                          +X, top along +Z, with the baked maps packed in
    Art/Darts/renders/a/*.png             close-ups, parts, gameplay-size colors, banking, the comparison with
                                          today's Darts, and the comparisons with the concept
    Assets/Squadra/Visuals/Models/Dart/Dart.fbx
    Assets/Squadra/Visuals/Models/Dart/Textures/Dart{BaseColor,Mask,Normal,Finish}.png
                                          the close-up model and its maps, for the Dart look; the finish
                                          (wear, grime, markings) is composed by dart_finish.py, the markings
                                          drawn by make_markings.py

The specifications are specifications/dart-look-stage-1-concept-spec.md (the design) and
specifications/dart-look-stage-2-close-up-model-spec.md (the close-up model). A change made by hand in the
.blend goes back into this script: the .blend file is rebuilt from scratch on every run.
"""

import json
import math
import os
import sys
import time

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import intersect_point_line
from mathutils.kdtree import KDTree

HERE = os.path.dirname(os.path.abspath(__file__))
# The shared Blender code for building a model from its concept (docs/concept-to-model.md). No bytecode
# cache, so nothing is left beside it in the repository.
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(HERE, "..", "ConceptToModel"))
sys.path.insert(0, HERE)
import dart_finish  # noqa: E402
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

# The baked maps: one square atlas shared by the hull and every part. At the Showcase's closest zoom the Dart is
# about 3,600 pixels long on a 1080p screen (a view 0.30 high), and this gives about 1.2 texels to each of them, so
# the lines, screws and grooves stay sharp there; the 2048 atlas before it was magnified about 1.7 times. The
# islands keep the room between them the 2048 atlas had (ISLAND_MARGIN), so the UVs, and the export, stay the same.
TEXTURE_SIZE = 4096
ISLAND_MARGIN = 8.0 / 2048
BAKE_MARGIN = TEXTURE_SIZE * 6 // 2048


# ---------------------------------------------------------------------------------------------------------
# The Dart's materials

PAINT, GUNMETAL, GRAPHITE, HEAT_RIM, NOZZLE_INSIDE, EYE, ENGINE_GLOW, CHARGE_GLOW, SHIELD_NODE, MARKER, \
    LABEL, LEADER, THRUSTER_GLOW_TOP, THRUSTER_GLOW_UNDER, THRUSTER_VANES_TOP, THRUSTER_VANES_UNDER = range(16)
MATERIAL_COUNT = 16
# The finish (dart_finish.py) knows the surfaces by these numbers.
assert (dart_finish.PAINT, dart_finish.GUNMETAL, dart_finish.GRAPHITE, dart_finish.HEAT_RIM, dart_finish.NOZZLE_INSIDE,
        dart_finish.SHIELD_NODE, dart_finish.SURFACE_COUNT) == (PAINT, GUNMETAL, GRAPHITE, HEAT_RIM, NOZZLE_INSIDE,
                                                               SHIELD_NODE, MATERIAL_COUNT)

# The guns' charge glow has a color of its own: not an owner's, not the sensor eye's cyan, not the engine's
# hot white. Per-Dart battles will give shots one look and the charge glow follows it; until then this
# placeholder only has to stand apart.
CHARGE_COLOR = 0xFF3CA0

# What each surface is made of, baked into the maps: linear base color, metallic and roughness. Painted areas
# take the owner's color at runtime; their base color is white, so the paint shows as chosen.
SURFACES = {
    PAINT: ((1.0, 1.0, 1.0), 0.0, 0.50),
    GUNMETAL: (hex_linear(0x5A6068), 0.65, 0.42),
    GRAPHITE: (hex_linear(0x2C3036), 0.35, 0.62),
    HEAT_RIM: (hex_linear(0x4A3528), 0.85, 0.38),
    NOZZLE_INSIDE: (hex_linear(0x1C1D22), 0.70, 0.50),
    SHIELD_NODE: (hex_linear(0x6E757E), 0.55, 0.30),
    EYE: (hex_linear(0x7FEFFF), 0.0, 0.3),
    ENGINE_GLOW: (hex_linear(0x1C1D22), 0.0, 0.4),
    CHARGE_GLOW: (hex_linear(0xB07848), 0.9, 0.35),
    THRUSTER_GLOW_TOP: (hex_linear(0x1C1D22), 0.0, 0.4),
    THRUSTER_GLOW_UNDER: (hex_linear(0x1C1D22), 0.0, 0.4),
    THRUSTER_VANES_TOP: (hex_linear(0x5A6068), 0.65, 0.42),
    THRUSTER_VANES_UNDER: (hex_linear(0x5A6068), 0.65, 0.42),
}

# The materials the export carries, by name; Unity puts the Dart look's own in their place. Every surface the
# maps describe is one hull material; the glows and the plumes have their own, since they are set at runtime.
HULL, EXPORT_EYE, EXPORT_ENGINE_GLOW, EXPORT_CHARGE_GLOW, PLUME = range(5)
# The thrusters' glows come after them, each kept as its own material: a ring or vanes, on top or underneath.
THRUSTER_GLOWS = (THRUSTER_GLOW_TOP, THRUSTER_GLOW_UNDER, THRUSTER_VANES_TOP, THRUSTER_VANES_UNDER)
EXPORT_SLOT = {PAINT: HULL, GUNMETAL: HULL, GRAPHITE: HULL, HEAT_RIM: HULL, NOZZLE_INSIDE: HULL,
               SHIELD_NODE: HULL, EYE: EXPORT_EYE, ENGINE_GLOW: EXPORT_ENGINE_GLOW,
               CHARGE_GLOW: EXPORT_CHARGE_GLOW}
EXPORT_SLOT.update({glow: PLUME + 1 + i for i, glow in enumerate(THRUSTER_GLOWS)})


def make_materials():
    materials = [None] * MATERIAL_COUNT
    materials[PAINT] = make_material("DartPaint", hex_linear(0x3FA9FF), 0.0, 0.62)
    materials[GUNMETAL] = make_material("DartGunmetal", hex_linear(0x50565E), 0.5, 0.55)
    materials[GRAPHITE] = make_material("DartGraphite", hex_linear(0x2A2E34), 0.5, 0.6)
    materials[HEAT_RIM] = make_material("DartHeatRim", hex_linear(0x3A2A22), 0.9, 0.42)
    materials[NOZZLE_INSIDE] = make_material("DartNozzleInside", hex_linear(0x101114), 0.8, 0.5)
    materials[EYE] = make_material("DartSensorEye", hex_linear(0x7FEFFF), 0.0, 0.3, hex_linear(0x5CE6FF), 2.5)
    materials[ENGINE_GLOW] = make_material("DartEngineGlow", hex_linear(0x1C1D22), 0.0, 0.4,
                                           hex_linear(0xFFD7A0), 30.0)
    materials[CHARGE_GLOW] = make_material("DartChargeGlow", hex_linear(0xB07848), 0.9, 0.35,
                                           hex_linear(CHARGE_COLOR), 0.0)
    materials[SHIELD_NODE] = make_material("DartShieldNode", hex_linear(0x6A7078), 0.5, 0.4)
    materials[MARKER] = make_material("ReviewMarker", (0, 0, 0), 0.0, 1.0, hex_linear(0xFFD166), 4.0)
    materials[LABEL] = make_material("ReviewLabel", (0, 0, 0), 0.0, 1.0, hex_linear(0xE6ECFF), 1.0)
    materials[LEADER] = make_material("ReviewLeader", (0, 0, 0), 0.0, 1.0, hex_linear(0x8791B0), 0.8)
    # The positioning thrusters' light rings, faintly lit at rest, and their vanes, bare metal at rest: the Dart look
    # brightens both with each thruster's thrust, on the side it fires from, and colors them the owner's color. A
    # material for each, on each side, since the two glow unlike at rest and each side lights apart.
    for side, ring, vanes in (("Top", THRUSTER_GLOW_TOP, THRUSTER_VANES_TOP),
                              ("Under", THRUSTER_GLOW_UNDER, THRUSTER_VANES_UNDER)):
        materials[ring] = make_material("DartThrusterGlow" + side, hex_linear(0x1C1D22), 0.0, 0.4,
                                        hex_linear(0x5CE6FF), 3.0)
        materials[vanes] = make_material("DartThrusterVanes" + side, hex_linear(0x50565E), 0.5, 0.55,
                                         hex_linear(0x5CE6FF), 0.0)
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

# The blue wing panel (left half), as the author drew it on the concept (number 16 of detail-map.json). Where
# it meets the body's side its inner edge runs on under the body, so no gap shows; its front stops short of the
# gun bay and its point by the gun is kept off the wing's edge band.
A_WING_PANEL = [(-0.4701, 0.3056), (-0.4454, 0.3050), (-0.2656, 0.2135), (-0.2592, 0.2001), (-0.2046, 0.1741),
                (-0.1868, 0.1773), (-0.0896, 0.1309), (-0.0489, 0.1175), (-0.0121, 0.1118), (0.1576, 0.0757),
                (0.166, 0.0610), (0.166, 0.02), (-0.1144, 0.02), (-0.1144, 0.0559), (-0.1296, 0.0686),
                (-0.3037, 0.0699), (-0.3520, 0.1537), (-0.4091, 0.1709), (-0.4479, 0.2770), (-0.4625, 0.2872)]

# The body's cross-sections: (x, top half width, top height, shoulder half width, keel half width, keel depth).
# The shoulder is where the blue upper body meets the grey lower body, level with the wing root's top.
# The first section stands just ahead of the wing's root edge (x = -0.385), inside the tail housing, so the body's
# tail cap and the wing's root edge never lie in one plane and flicker.
A_BODY = [(-0.3835, 0.028, 0.056, 0.050, 0.032, 0.046),
          (-0.326, 0.028, 0.078, 0.056, 0.034, 0.050),
          (-0.250, 0.028, 0.082, 0.056, 0.033, 0.048),
          (-0.185, 0.027, 0.085, 0.054, 0.032, 0.047),
          # Where the upper side's paint starts, ahead of the tail grilles (A_SIDE_PAINT_FROM), on the line between
          # its neighbours.
          (-0.156, 0.0267478, 0.0855043, 0.0532435, 0.0314957, 0.0464957),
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
A_SIDE_PAINT_FROM = -0.156   # its upper sides are painted ahead of the grilles, where the cover hides their edge

A_WING_ROOT = 0.040          # wing thickness on the centre line
A_WING_TAPER = 0.075         # thinner by this much per unit of span
A_EDGE_GROOVE = 0.0012       # how deep the groove runs along the side of the wing's edge
A_NOSE_TAPER_FROM = 0.160    # ahead of this the nose ledges thin toward the tip
A_NOSE_TAPER = 0.100
A_LEDGE_FLAT_FROM = 0.260    # from here to the nose the ledges' top is a flat plate, just below the barrels
A_LEDGE_TOP = 0.0025
A_EDGE_BAND = 0.006          # a band of faces round the wing's edge, the chamfer under it
A_PANEL_DEPTH = 0.0025       # how deep the blue panels' pockets go into the grey frame
A_PANEL_RAISE = 0.055        # how far the panels stand above the frame, as a share of the wing's thickness

A_GUN = (0.180, 0.047, 0.0070)       # rear of each gun, its axis below the nose ledge's top
# The bore the feed pipe comes out of: wider than the pipe, and under the nose ledge's top, which slopes down
# from the spine toward the edge there.
A_GUN_BORE = 0.0060
A_RETRO = (0.262, 0.042, -0.0272)    # front of each retro jet's pod, hanging under the nose ledge
A_ENGINE = (-0.377, 0.0, 0.0)        # front of the engine collar
A_SHIELD_X = -0.064
A_EYE = (0.489, 0.0, 0.0)            # the sensor eye's centre, on the needle's axis where the nose ends
# The positioning thrusters (specifications/dart-positioning-thrusters-spec.md): round ports through the hull that
# fire up or down to lift, lower and roll the Dart. (x, y, the radius of the hole they sit in), the y of the left
# one: one in each wing's blue panel where the slotted grilles were, and a larger one on the spine ahead of the
# shield hatch. Smaller than the concept draws them, which the spine's flat top couldn't hold (about 0.047 wide
# there, between sides that fall almost straight down); the author chose that, and then a fifth larger than the
# spine's top held, with the top widened round the spine thruster to fit it (A_SPINE_SWELL).
A_THRUSTER_WING = (-0.290, 0.140, 0.0211)
A_THRUSTER_SPINE = (0.045, 0.0, 0.0247)
# The spine's flat top swells round the spine thruster, so the port lies on it with room beside it for the bevel along
# the top's edges: (how much wider each side it is at the port, how far ahead and behind the swell reaches).
A_SPINE_SWELL = (0.0045, 0.055)
# The sensor vent behind the nose: (x, half width, depth) from its square back to its point.
A_VENT = [(0.408, 0.0048, 0.0075), (0.446, 0.0048, 0.0035), (0.462, 0.0, 0.0005)]


def wing_thickness(x, y):
    t = A_WING_ROOT - A_WING_TAPER * abs(y)
    if x > A_NOSE_TAPER_FROM:
        t -= A_NOSE_TAPER * (x - A_NOSE_TAPER_FROM)
    return max(t, 0.003)


def wing_top(x, y):
    """The height of the wing's top: thick at the root and still thick at the tips, then from the gun bays
    forward easing down to the nose ledges' flat top, which runs to the nose just below the barrels. Flat out to
    the edge, as the concept draws the frame: one piece, its frame lines running to the edge. (It was lowered round
    the edge, a chamfer that read from above as a second strip along the leading edge.)"""
    half = wing_thickness(x, y) / 2
    if x <= A_NOSE_TAPER_FROM:
        return half
    return half + (A_LEDGE_TOP - half) * ledge_ease(min(1.0, (x - A_NOSE_TAPER_FROM) /
                                                         (A_LEDGE_FLAT_FROM - A_NOSE_TAPER_FROM)))


# How much of the way down to the nose ledges the ease rounds at each end: a straight slope met the level top
# behind and the flat plate ahead in two creases, which the cover on the spine showed as lines in a reflection.
A_LEDGE_ROUNDING = 0.25


def ledge_ease(t):
    """How far down the ledges have eased at t, 0 where they start to 1 at the flat plate: a straight slope,
    rounded into the level parts at both ends."""
    r = A_LEDGE_ROUNDING
    if t < r:
        return t * t / (2 * r * (1 - r))
    if t > 1 - r:
        return 1 - (1 - t) ** 2 / (2 * r * (1 - r))
    return (t - r / 2) / (1 - r)


def wing_bottom(x, y, edge=False):
    """The depth of the wing's underside, which keeps the plain taper all the way to the nose."""
    half = wing_thickness(x, y) / 2
    return max((0.85 if x < -0.38 else 0.75) * half, 0.0015) if edge else half


def smooth_through(xs, ys):
    """A curve through the points (xs ascending) whose slope changes smoothly, and which never overshoots
    between two of them (Fritsch and Carlson's monotone cubic). Joined by straight lines, the body's stations
    and the cover's widths turned at each station: a line across the cover where a reflection broke."""
    h = [b - a for a, b in zip(xs, xs[1:])]
    d = [(q - p) / w for p, q, w in zip(ys, ys[1:], h)]
    m = [d[0]] + [0.0 if d0 * d1 <= 0.0 else (3 * h0 + 3 * h1) / ((2 * h1 + h0) / d0 + (h1 + 2 * h0) / d1)
                  for h0, h1, d0, d1 in zip(h, h[1:], d, d[1:])] + [d[-1]]

    def at(x):
        if x <= xs[0]:
            return ys[0]
        for i in range(len(h)):
            if x <= xs[i + 1]:
                t = (x - xs[i]) / h[i]
                return (ys[i] * (2 * t ** 3 - 3 * t ** 2 + 1) + m[i] * h[i] * (t ** 3 - 2 * t ** 2 + t)
                        + ys[i + 1] * (3 * t ** 2 - 2 * t ** 3) + m[i + 1] * h[i] * (t ** 3 - t ** 2))
        return ys[-1]
    return at


BODY_CURVES = [smooth_through([s[0] for s in A_BODY], [s[i] for s in A_BODY]) for i in range(1, 6)]


def body_section(x):
    """The body's cross-section at x, on smooth curves through the stations, its flat top swelling round the spine
    thruster."""
    tw, ht, sw, kw, kb = (curve(x) for curve in BODY_CURVES)
    return tw + spine_swell(x), ht, sw, kw, kb


def spine_swell(x):
    """How much wider each side the spine's flat top is at x for the spine thruster (A_SPINE_SWELL): a smooth swell,
    widest at the port, easing in and out with no turn where it starts or ends, so a reflection runs on unbroken."""
    extra, reach = A_SPINE_SWELL
    along = (x - A_THRUSTER_SPINE[0]) / reach
    return extra * (0.5 + 0.5 * math.cos(math.pi * along)) if abs(along) < 1 else 0.0


# The body's and the cover's rings stand at their stations and in between at most this far apart, so their
# surfaces follow the smooth curves through the stations.
RING_STEP = 0.006


def ring_stations(stations):
    """The stations, with as few in between each two as keep the rings at most RING_STEP apart."""
    out = []
    for a, b in zip(stations, stations[1:]):
        n = math.ceil((b - a) / RING_STEP - 1e-9)
        out += [a + (b - a) * i / n for i in range(n)]
    return out + [stations[-1]]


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
    the grilles at the rear."""
    return tw + 0.45 * (sw - tw), hs + 0.25 * (ht - hs)


def build_wing(materials):
    """The wing and nose ledges as one solid grey frame: thick at the root and still thick at the tips, with
    a chamfered edge, and the nose ledges a flat plate from the gun bays to the nose. The top is planar on each
    side of the centre line behind the nose, so the paint panels sit flat on it."""
    bm = bmesh.new()
    outline = mirrored(A_OUTLINE)
    if signed_area(outline) < 0:
        outline = outline[::-1]
    face = bm.faces.new([bm.verts.new((x, y, 0)) for x, y in outline])
    bm.normal_update()
    # The outline is the mesh's boundary, which the inset leaves alone unless told to take it: without the band the
    # top was a few large faces stretched between the edge points, sagging and tilting under the panels. The
    # underside's chamfer is lowered on the band (wing_bottom).
    bmesh.ops.inset_region(bm, faces=[face], thickness=A_EDGE_BAND, depth=0, use_even_offset=True,
                           use_boundary=True)
    # Cut lines where the top bends, and through the stretch where it eases from the wing root down to the
    # flat nose ledges, so no large face is left to be triangulated above where the formula puts it.
    ease = ring_stations([A_NOSE_TAPER_FROM, A_LEDGE_FLAT_FROM])
    for co, no in [((0, 0, 0), (0, 1, 0)), ((0, 0.025, 0), (0, 1, 0)), ((0, -0.025, 0), (0, 1, 0))] + [
            ((x, 0, 0), (1, 0, 0)) for x in ease]:
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=no)
    edge = {v for e in bm.edges if e.is_boundary for v in e.verts}
    depth = {}
    for v in bm.verts:
        depth[v] = wing_bottom(v.co.x, v.co.y, v in edge)
        v.co.z = wing_top(v.co.x, v.co.y)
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
    # The top and underside are large many-sided faces, some of them not flat where the top eases down to the nose
    # ledges. Left whole, the boolean that carves the pockets and gun bays splits each its own way and on one side
    # mistakes what is inside: the right gun bay came out half cut and a pocket's cutter left spikes.
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    whole = [f for f in bm.faces if len(f.verts) > 4 or (len(f.verts) == 4 and max(
        abs((v.co - f.verts[0].co).dot(f.normal)) for v in f.verts) > 1e-5)]
    bmesh.ops.triangulate(bm, faces=whole, quad_method="BEAUTY", ngon_method="BEAUTY")
    return bmesh_object("Hull.Wing", bm, materials)


def clean(obj):
    """Removes what the boolean cuts and the bevel leave behind: vertices on one another, faces of no area and faces
    made twice on the same vertices (three in the cover's nose vent), which flicker in Unity."""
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


def panel_top(x, y):
    """The height of the blue panels' top."""
    return wing_thickness(x, y) * (0.5 + A_PANEL_RAISE)


def build_wing_panels(materials):
    """The blue paint panels: plates standing on the grey frame, as in the concept, about 2 mm proud beside the
    body and 1 mm at the tips (A_PANEL_RAISE), each seated in a pocket so no gap shows round its foot."""
    part = Part("Hull.Panels")
    for outline in (A_WING_PANEL, mirror_y(A_WING_PANEL)):
        if signed_area(outline) < 0:
            outline = outline[::-1]
        low = [part.bm.verts.new((x, y, wing_thickness(x, y) / 2 - A_PANEL_DEPTH - 0.0003)) for x, y in outline]
        high = [part.bm.verts.new((x, y, panel_top(x, y))) for x, y in outline]
        part.bm.faces.new(list(reversed(low))).material_index = GRAPHITE
        part.bm.faces.new(high).material_index = PAINT
        for i in range(len(outline)):
            j = (i + 1) % len(outline)
            part.bm.faces.new((low[i], low[j], high[j], high[i])).material_index = PAINT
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


# The raised blue cover on the spine, seen from above. Over the tail it reaches down past the spine's crease onto
# the grey upper side, its edge slanting outward toward the front, so the tail grilles run from the grey strip by
# the wing up to it and shorten as it widens, as the concept draws them; ahead of them it narrows again to its
# widest over the hatch, then along the nose to the tip. (x, half width)
A_COVER = [(-0.330, 0.0405), (-0.280, 0.0428), (-0.230, 0.0458), (-0.186, 0.0490), (-0.160, 0.0508),
           (-0.130, 0.0495), (-0.080, 0.0455), (-0.030, 0.043), (0.020, 0.040), (0.070, 0.036), (0.120, 0.033), (0.180, 0.030),
           (0.240, 0.027), (0.300, 0.024), (0.350, 0.020), (0.400, 0.016), (0.440, 0.012), (0.465, 0.008),
           (0.485, 0.0035)]
A_COVER_THICKNESS = 0.0035


cover_width = smooth_through([x for x, _ in A_COVER], [w for _, w in A_COVER])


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
    for x in ring_stations(stations):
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


def solid_box(part, corners, material):
    """A six-sided solid from its eight corners, the four round one end and then the four round the other in the
    same order. Built side by side as quads: a convex hull splits each side into triangles, one way on a left part
    and the other way on its mirror on the right, and the bevels then round the two sides' corners unlike."""
    verts = [part.bm.verts.new(c) for c in corners]
    sides = [(0, 1, 2, 3), (7, 6, 5, 4)] + [(i, 4 + i, 4 + (i + 1) % 4, (i + 1) % 4) for i in range(4)]
    faces = [part.bm.faces.new([verts[i] for i in side]) for side in sides]
    bmesh.ops.recalc_face_normals(part.bm, faces=faces)
    part._faces(faces, material)


def build_body(materials):
    """The faceted fuselage: a blue upper body with a flat top over a grey lower body and keel, ending in
    the needle nose."""
    part = Part("Hull.Body")
    bm = part.bm
    rings = [[bm.verts.new((x, y, z)) for y, z in body_profile(x, *body_section(x))]
             for x in ring_stations([s[0] for s in A_BODY])]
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
    body = part.finish(materials)
    return body


def wing_cutters(materials):
    """What is carved into the wing: the gun bays in the nose ledges (the body's side is each bay's inner
    wall) and the positioning thrusters' holes."""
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
    thruster_holes(part, THRUSTER_GROW["wing"])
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
    """What is carved into the blue panels: the positioning thrusters' holes."""
    part = Part("PanelCutters")
    thruster_holes(part, THRUSTER_GROW["panels"])
    return part.finish(materials)


def body_cutters(materials, piece):
    """What is carved into the body or the cover (piece): the spine thruster's hole, the sensor vent and the
    grilles beside the spine."""
    part = Part("BodyCutters")
    thruster_holes(part, THRUSTER_GROW[piece])
    # The sensor vent on the spine behind the nose: square at the back, pointed at the front, its floor
    # ramping up from a deep back to nothing at the tip.
    points = []
    for x, half, depth in A_VENT:
        h = body_section(x)[1]
        for y in ((-half, half) if half else (0.0,)):
            points += [(x, y, h - depth), (x, y, h + 0.03)]
    part.convex(points, NOZZLE_INSIDE)
    # The grilles on the grey upper sides of the tail section (number 12 of the detail map): 16 slots, from the grey
    # strip by the wing up to the blue cover's edge, which slants outward toward the front, so the slots shorten
    # and the cover takes their place.
    for sign in (1, -1):
        for i in range(GRILLE_SLOTS):
            x = GRILLE_FROM + (GRILLE_TO - GRILLE_FROM) * i / (GRILLE_SLOTS - 1)
            tw, ht, sw, kw, kb = body_section(x)
            hs = shoulder_height(x, sw)
            mw, mh = upper_crease(tw, ht, sw, hs)
            a = Vector((x, sign * mw, mh))
            b = Vector((x, sign * sw, hs))
            along = b - a
            normal = Vector((0, sign * (mh - hs), sw - mw)).normalized()
            # As shares of the upper side from the crease (0) to the shoulder (1): from just clear of the cover's
            # edge, so the cover is never cut, to near the shoulder.
            start, end = (cover_width(x) - mw) / (sw - mw) + 0.06, 0.92
            centre = a + along * ((start + end) / 2)
            part.convex(oriented_box(centre, ((1, 0, 0), along, normal),
                                     (GRILLE_HALF_WIDTH, along.length * (end - start) / 2, 0.004)), NOZZLE_INSIDE)
    return part.finish(materials)


# How much wider than a port's own hole each piece of the hull is cut. The pieces overlap inside the hull (the cover
# dips into the body, the wing runs through it, the panels' inner edges reach under it), so each is cut a little
# wider than the others, and no two pieces' hole walls lie one on the other, where they would flicker. The lip
# reaches further (THRUSTER_OVER), so it covers the steps at the surface.
THRUSTER_GROW = {"body": 0.0, "cover": 0.0001, "panels": 0.0002, "wing": 0.0003}


def thruster_holes(part, grow):
    """The holes the positioning thrusters sit in, straight through the hull, `grow` wider than the ports' own.
    Cut with the piece's other cutters in one go: cut on their own, afterwards, they changed how those came out
    (the sensor vent no longer the same in the cover and the body, folds where the pockets' floors meet)."""
    for x, y, radius in thruster_places():
        part.convex([(x + (radius + grow) * math.cos(a), y + (radius + grow) * math.sin(a), z)
                     for a in thruster_angles() for z in (-0.2, 0.2)], NOZZLE_INSIDE)


# The tail grilles' slots: how many a side, the first and last one's centre (the first just clear of the tail
# housing), and half a slot's width along the body.
GRILLE_SLOTS = 16
GRILLE_FROM = -0.314
GRILLE_TO = -0.186
GRILLE_HALF_WIDTH = 0.0022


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


# ---------------------------------------------------------------------------------------------------------
# The positioning thrusters. Each is a round port set into its hole through the hull, as the close-up concept
# (dart-a3-positioning-thruster-closeup.png) draws it: a thin titanium lip flush with the surface; just inside it a
# band sloping in and down that carries a ring of light segments; then a short wall down to a ring of fine radial
# vanes, like a turbine's stator, round an open centre half the port's width; and the dark bore through to the same,
# mirrored, on the underside. Everything follows the hull's surface round the port, top and bottom, so the lip sits
# flush however the surface tilts.

THRUSTER_SEGMENTS = 72       # round the port; the hole is cut with the same, so the lip covers its edge
THRUSTER_OVER = 0.0006       # how far the lip reaches past the hole's edge, covering the seam
THRUSTER_PROUD = 0.0003      # how far the lip stands above the surface: a hair, so it never lies in its plane
THRUSTER_LIP = 0.0012        # how far the lip reaches in from the hole's edge
THRUSTER_BAND = 0.0014       # how far the band of lights reaches in, and down, at 45 degrees
THRUSTER_FLOOR = 0.0050      # how far below the surface the vanes stand, on the floor round the bore
THRUSTER_VANE_HEIGHT = 0.0022
THRUSTER_VANE_WIDTH = 0.0006
THRUSTER_VANE_COUNT = 36     # an even number, so the vanes are mirrored across the port's centre line
THRUSTER_OPEN = 0.5          # the open centre's width, as a share of the hole's
JET = (8, [(0.0, 0.9), (0.15, 1.0), (0.5, 0.6), (1.0, 0.0)])


def thruster_light(segment):
    """Whether a segment of the band round the port is lit: two of every three, in a pattern the same mirrored
    across the port's centre line, so the left and right wing ports match."""
    return segment % 3 != 1


def thruster_places():
    """Each thruster's (x, y, radius): the left wing's, the right wing's, the spine's."""
    x, y, radius = A_THRUSTER_WING
    return [(x, y, radius), (x, -y, radius), A_THRUSTER_SPINE]


def thruster_angles():
    # Started half a step round, so no corner of the port lies on its centre line, where the left and right wing
    # ports' mirrored corners would otherwise differ.
    return [2 * math.pi * (i + 0.5) / THRUSTER_SEGMENTS for i in range(THRUSTER_SEGMENTS)]


def thruster_surfaces(x0, y0):
    """The hull's top and underside round the thruster at (x0, y0), as functions of (x, y)."""
    if abs(y0) > 0.05:
        return panel_top, lambda x, y: -wing_bottom(x, y)
    return (lambda x, y: body_surface(x, y) + A_COVER_THICKNESS), (lambda x, y: -body_section(x)[4])


def build_thruster(materials, hull, name, x0, y0, radius):
    """One positioning thruster on its mount point, which stands at the port's centre halfway between the hull's
    top and underside, its +Z along the Dart's top. Its two jets stream from the open centre, one up and one down."""
    top, bottom = thruster_surfaces(x0, y0)
    mid = (top(x0, y0) + bottom(x0, y0)) / 2
    mount = empty("Mount." + name, hull, (x0, y0, mid))
    part = Part(name)
    bm = part.bm
    angles = thruster_angles()

    def point(r, a, surface, offset):
        x, y = x0 + r * math.cos(a), y0 + r * math.sin(a)
        return (x - x0, y - y0, surface(x, y) + offset - mid)

    out = radius + THRUSTER_OVER
    lip = radius - THRUSTER_LIP
    wall = lip - THRUSTER_BAND
    bore = THRUSTER_OPEN * radius
    # The liner's profile, round from the lip on top, down the bore and back up its outside, buried in the hull:
    # (radius, surface, offset from it, material of the stretch to the next point).
    profile = [(out, top, THRUSTER_PROUD, SHIELD_NODE), (lip, top, THRUSTER_PROUD, THRUSTER_GLOW_TOP),
               (wall, top, THRUSTER_PROUD - THRUSTER_BAND, GRAPHITE), (wall, top, -THRUSTER_FLOOR, NOZZLE_INSIDE),
               (bore, top, -THRUSTER_FLOOR, NOZZLE_INSIDE), (bore, bottom, THRUSTER_FLOOR, NOZZLE_INSIDE),
               (wall, bottom, THRUSTER_FLOOR, GRAPHITE),
               (wall, bottom, THRUSTER_BAND - THRUSTER_PROUD, THRUSTER_GLOW_UNDER),
               (lip, bottom, -THRUSTER_PROUD, SHIELD_NODE), (out, bottom, -THRUSTER_PROUD, GRAPHITE)]
    rings = [[bm.verts.new(point(r, a, surface, offset)) for a in angles] for r, surface, offset, _ in profile]
    faces = []
    for i, (_, _, _, material) in enumerate(profile):
        j = (i + 1) % len(profile)
        for k in range(THRUSTER_SEGMENTS):
            n = (k + 1) % THRUSTER_SEGMENTS
            face = bm.faces.new((rings[i][k], rings[i][n], rings[j][n], rings[j][k]))
            if material in (THRUSTER_GLOW_TOP, THRUSTER_GLOW_UNDER):
                face.material_index = material if thruster_light(k) else GRAPHITE
            else:
                face.material_index = material
            faces.append(face)
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    # The vanes, standing on the floor from the wall (into it a little, so no seam shows) to the open centre.
    half = THRUSTER_VANE_WIDTH / 2
    for surface, sign, vanes in ((top, -1, THRUSTER_VANES_TOP), (bottom, 1, THRUSTER_VANES_UNDER)):
        floor, crest = sign * THRUSTER_FLOOR, sign * (THRUSTER_FLOOR - THRUSTER_VANE_HEIGHT)
        for i in range(THRUSTER_VANE_COUNT):
            a = 2 * math.pi * i / THRUSTER_VANE_COUNT
            corners = []
            for r in (bore, wall + 0.0003):
                spread = half / r
                corners += [point(r, a + da, surface, h) for da, h in ((-spread, floor + sign * 0.0002),
                                                                       (spread, floor + sign * 0.0002),
                                                                       (spread, crest), (-spread, crest))]
            solid_box(part, corners, vanes)
    thruster = part.finish(materials, parent=mount)
    for jet, surface, sign in (("Up", top, 1), ("Down", bottom, -1)):
        plume = build_plume(name + ".Jet." + jet, materials, thruster,
                            (0, 0, surface(x0, y0) - sign * THRUSTER_FLOOR - mid), 0, bore, JET)
        plume.rotation_euler = (0, -sign * math.pi / 2, 0)  # its +X streams out of the port
    return mount


def mesh_mass(bm):
    """A closed mesh's volume and its moment about the origin, as if solid metal throughout."""
    bmesh.ops.triangulate(bm, faces=bm.faces)
    volume, moment = 0.0, Vector((0, 0, 0))
    for face in bm.faces:
        a, b, c = (loop.vert.co for loop in face.loops)
        part = a.dot(b.cross(c)) / 6.0
        volume += part
        moment += part * (a + b + c) / 4.0
    return volume, moment


def solid_mass(overlapping, apart):
    """The volume and moment of the hull's closed pieces together. Those that overlap (the body round the wing, the
    cover's edge dipping into the body, the tail's root) are counted once where they do: a copy of the first joined
    by boolean union with the rest. Those apart, which meet the others only at their edges (the panels in their
    pockets), add their own: joined in the same union, they came out lopsided, a few millimetres to one side."""
    union = bpy.data.objects.new("Mass", overlapping[0].data.copy())
    bpy.context.scene.collection.objects.link(union)
    for other in overlapping[1:]:
        modifier = union.modifiers.new("Union", "BOOLEAN")
        modifier.operation = "UNION"
        modifier.solver = "EXACT"
        modifier.object = other
        modifier.use_self = True
    mesh = bpy.data.meshes.new_from_object(union.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    old = union.data
    bpy.data.objects.remove(union)
    bpy.data.meshes.remove(old)
    total, moment = 0.0, Vector((0, 0, 0))
    for data in [mesh] + [obj.data for obj in apart]:
        bm = bmesh.new()
        bm.from_mesh(data)
        volume, part = mesh_mass(bm)
        bm.free()
        total += volume
        moment += part
    bpy.data.meshes.remove(mesh)
    return total, moment


def centre_of_mass(root, hull_mass):
    """The Dart's centre of mass, from its volume as if every part were solid metal alike: the hull from its closed
    pieces (hull_mass, from solid_mass), each part on it by its own volume, and the open ones (the engine's bell and
    the guns, turned round their axes) filled in, as their convex hulls."""
    bpy.context.view_layer.update()
    total, moment = hull_mass
    for obj in low_meshes(root):
        if obj.name == "Hull":
            continue
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bm.transform(obj.matrix_world)
        if not all(e.is_manifold for e in bm.edges):
            filled = bmesh.new()
            result = bmesh.ops.convex_hull(filled, input=[filled.verts.new(v.co) for v in bm.verts])
            bmesh.ops.delete(filled, geom=list({v for v in result["geom_interior"] + result["geom_unused"]
                                                if isinstance(v, bmesh.types.BMVert)}), context="VERTS")
            bm.free()
            bm = filled
        volume, part = mesh_mass(bm)
        bm.free()
        total += volume
        moment += part
    return moment / total


def build_sensor_eye(materials, hull):
    """The glowing sensor eye: a ball at the nose's tip, the needle running out of it, as in the concept's nose detail.
    Its back half lies inside the nose; set further back and larger, it broke out through the nose's thin sides
    as two glowing spots. Turned like the other round parts so that every run builds it alike."""
    part = Part("SensorEye")
    radius = 0.0048
    # Exactly 0 at both ends, so each closes in one point rather than a ring of points on one another.
    profile = [(-radius * math.cos(math.pi * i / 12), radius * math.sin(math.pi * i / 12) if 0 < i < 12 else 0.0)
               for i in range(13)]
    part.lathe(profile, [EYE] * 12, segments=SMALL_ROUND)
    eye = part.finish(materials, parent=hull, location=A_EYE, smooth=True)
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
    # shows as a bright line seen edge on. A fan round a middle vertex, its u running from 0 in the middle to 1 at
    # the rim and its v at -1, which marks it as the cap: the plume's shader shades it from a hot core in the
    # middle out to nothing at the rim, as a plume seen down its length glows, not as one even disc.
    middle = bm.verts.new((0.0, 0.0, 0.0))
    rim = [bm.verts.new(v.co) for v in grid[0]]
    for s in range(segments):
        cap = bm.faces.new((middle, rim[(s + 1) % segments], rim[s]))
        cap.material_index = PLUME_INDEX
        for loop, u in zip(cap.loops, (0.0, 1.0, 1.0)):
            loop[uv].uv = (u, -1.0)
    bm.normal_update()
    obj = bmesh_object(name, bm, materials + [plume_material()])
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    obj.parent = parent
    obj.location = location
    obj.rotation_euler = (0, 0, turn)
    obj.hide_render = True  # the plumes are judged in the Showcase, as the game draws them
    return obj


PLUME_INDEX = MATERIAL_COUNT  # after the materials of make_materials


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
    for cutter, obj in ((wing_cutters(materials), wing), (panel_cutters(materials), panels),
                        (body_cutters(materials, "body"), body), (body_cutters(materials, "cover"), cover)):
        carve(obj, cutter)
        bpy.data.objects.remove(cutter)
    for obj in (wing, panels, body, cover):
        clean(obj)
    tail = build_tail(materials)
    hull_mass = solid_mass([body, cover, wing, tail], [panels])
    drop_shared(cover, body)
    remove_hidden_undersides(panels)
    hull = join([body, cover, wing, panels, tail], "Hull", root)
    hull.pass_index = HULL_INDEX
    build_sensor_eye(materials, hull)

    marks = []
    engine_mount = empty("Mount.Engine", hull, A_ENGINE)
    build_engine(materials, engine_mount)
    marks.append(("engine mount", Vector(A_ENGINE), -1))

    tw, ht, sw, kw, kb = body_section(A_SHIELD_X)
    shield_mount = empty("Mount.Shield", hull, (A_SHIELD_X, 0, ht + A_COVER_THICKNESS))
    build_shield_emitter(materials, shield_mount)
    marks.append(("shield emitter", Vector(shield_mount.location), 1))
    marks.append(("sensor eye", Vector(A_EYE), 1))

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

    for (x, y, radius), name in zip(thruster_places(), ("Thruster.Wing.L", "Thruster.Wing.R", "Thruster.Spine")):
        mount = build_thruster(materials, hull, name, x, y, radius)
        if name != "Thruster.Wing.R":
            marks.append(("thruster", Vector(mount.location), 1))
    com = empty("CentreOfMass", hull, centre_of_mass(root, hull_mass))
    print("Squadra: the centre of mass is at (%.4f, %.4f, %.4f)" % tuple(com.location))
    marks.append(("centre of mass", Vector(com.location), -1))
    return root, materials, marks


# ---------------------------------------------------------------------------------------------------------
# The maps: the surfaces' own clean colors, metallic and smoothness, the paint, and soft occlusion, baked onto the
# model's UVs. The edges are real bevels on the mesh, not drawn into a normal map: at the Showcase's closest view
# a bevel baked into a normal map is a pixel or two wide and blurs, while a bevel in the geometry stays crisp.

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


def bake_quantity(n, index, quantity, detail):
    """What a surface bakes for one map: 'color' (linear base color; white where painted, so the owner's paint
    shows as chosen), 'metallic', 'roughness' or 'paint' (1 where the owner's paint shows). Each surface is one
    clean value: no grime, streaks or wear, which at the Showcase's closest view read as grain and specks. On the
    hull the model's surface detail is drawn into the color and the paint (detail_channels)."""
    color, metallic, roughness = SURFACES.get(index, ((0, 0, 0), 0.0, 1.0))
    if quantity == "metallic":
        return metallic
    if quantity == "roughness":
        return roughness
    line, light, head, socket = detail_channels(n, detail)
    painted = index == PAINT
    if quantity == "paint":
        # A screw head on the paint keeps part of it: the concept paints it as the blue dulled toward grey. A line's
        # lip is the paint rubbed thin along a plate's edge.
        if not painted:
            return 0.0
        kept = n.math("MULTIPLY_ADD", head, -(1.0 - SCREW_PAINT), 1.0)
        return n.math("MAXIMUM", n.math("MULTIPLY_ADD", light, -LIP_RUBBED, kept), 0.0)
    if index == HEAT_RIM:
        # Bronze to a bluish purple round the engine's rim, as hot steel tempers.
        color = n.mix(color, hex_linear(0x3B3552), n.ramp(n.noise(60.0, 3.0), 0.35, 0.65))
    darken, lighten = LINE_ON_PAINT if painted else LINE_ON_METAL
    color = n.scale(color, n.math("MULTIPLY_ADD", line, -darken, 1.0))
    color = n.scale(color, n.math("MULTIPLY_ADD", light, lighten, 1.0))
    if painted:
        color = n.mix(color, SCREW_ON_PAINT, head)
    else:
        color = n.scale(color, n.math("MULTIPLY_ADD", head, SCREW_LIFT, 1.0))
    return n.scale(color, n.math("MULTIPLY_ADD", socket, -SOCKET_DARKEN, 1.0))


# ---------------------------------------------------------------------------------------------------------
# The surface detail: seams, frame lines, plates' outlines and screw heads, as the author drew them on the model's
# own top view (DETAIL_MAP; renders/detail/model-top.png is the picture, drawn by `--map-picture`). The concept's
# map (detail-map.json) records what the concept shows; it was drawn on the concept, whose shape and symmetry the
# model can't follow exactly, so the model has its own. The lines are drawn from above into a picture in the
# model's own units, mirrored to both sides, and the bake projects it straight down onto the hull's upward faces:
# crisp in the maps instead of cut into the mesh, since at the Showcase's closest view, about 540 pixels for the
# Dart's one unit, a line is about a pixel wide, too narrow for a groove the bevels could keep.

DETAIL_MAP = os.path.join(HERE, "detail-map-model.json")
# Every line and point of the model's map is drawn. What the model builds as geometry instead (the tail grilles,
# the wing grilles, the blocks, the hatch, the blue wing panel's outline, A_WING_PANEL) is only marked there with a
# ring and a note, so no list of numbers is kept here: the editor renumbers the map when it closes a gap.
# Lines are drawn as the finish concepts draw them: a thin, nearly black gap between two plates, and right beside
# it a light lip where one plate's edge catches the light (how much darker, how much lighter). On the paint the lip
# is the paint rubbed thin along the plate's edge (LIP_RUBBED of it gone), so the lighter metal shows through: a
# lighter base color alone can't lighten the owner's paint past its own shade. Softer or wider, a line reads as a
# smudge rather than a cut. The lip runs along its line, right beside it, on the side toward the centre line and
# the tail (LIGHT_SIDE, on both sides alike); a line that turns toward that direction slides its lip under itself
# over LIGHT_TURN of the cosine, so a ring's lip fades out where it changes side instead of jumping.
# Each is at least two of the atlas's texels wide (a texel is about 0.8 mm on the paint): narrower, a line steps
# from texel to texel and reads as a row of beads up close.
LINE_WIDTH = 0.0016          # about 6 pixels at the closest zoom
LIGHT_WIDTH = 0.0018
LIGHT_SIDE = (-0.41, -0.91)  # on the left side (+y); mirrored on the right
LIGHT_TURN = 0.3
LINE_ON_METAL = (0.6, 0.4)
LINE_ON_PAINT = (0.6, 0.35)
LIP_RUBBED = 0.3
# Where along its line the lip shows: noise this fine (per unit, patches of a few centimetres), the lip fading in
# between these two of its values.
LIP_PATCHES = 30.0
LIP_KEPT = (0.45, 0.65)
# Screw heads, bolts as the finish concepts draw them: on the paint, steel with a trace of the blue left on it
# (SCREW_ON_PAINT, keeping SCREW_PAINT of the paint); on the grey, lighter than the frame; and a dark socket in the
# centre, so each reads as a ring round a hole rather than a dot.
SCREW_ON_PAINT = (0.42, 0.43, 0.45)
SCREW_PAINT = 0.2
SCREW_LIFT = 0.45
SOCKET_SHARE = 0.5           # the socket's share of the head's diameter
SOCKET_DARKEN = 0.8
# The relief the normal map carries: each line a groove, each screw head a low dome with its socket a dip in it.
# A groove's walls slope by up to GROOVE_DEPTH / GROOVE_HALF_WIDTH * pi / 2, about 35 degrees, so one wall faces
# the light and the other turns from it, as a cut in metal does.
GROOVE_DEPTH = 0.00036
GROOVE_HALF_WIDTH = 0.0008
SCREW_DOME = 0.0004
SOCKET_DEPTH = 0.0004
SLOPE_OFFSET = 0.5           # how the slopes are kept positive in the relief image
SLOPE_SCALE = 0.1
# The picture: the area of the model it covers (left, bottom, width, height) and its pixels per unit, several to
# each texel of the maps.
DETAIL_AREA = (-0.53, -0.33, 1.06, 0.66)
DETAIL_RESOLUTION = 3072
# The hull's faces take the detail when their normal points up at least this much (a ramp, so a line fades over a
# rounded edge instead of stopping): the walls and the steep sides stay plain.
DETAIL_FACING = (0.3, 0.5)
HULL_INDEX = 1               # the hull's object pass index, which the bake reads to draw the detail on it alone


def read_detail_map():
    """The detail map's features, how to convert a point from the map picture's pixels to model units, and its
    pixels per unit (a screw's "size" is a diameter in pixels)."""
    with open(DETAIL_MAP, encoding="utf-8") as f:
        spec = json.load(f)
    scale, (col, row) = spec["px_per_unit"], spec["origin"]
    return spec["features"], (lambda p: ((p[0] - col) / scale, (row - p[1]) / scale)), scale


def detail_picture():
    """The detail seen from above, rows from the bottom (y = DETAIL_AREA's bottom): a linear RGBA array, R the
    dark lines, G the light lines beside them, B the screw heads, A their sockets, antialiased by coverage; and
    its relief, the height of the surface in model units (the lines' grooves below it, the screw heads above)."""
    left, bottom, width, height = DETAIL_AREA
    w, h = round(width * DETAIL_RESOLUTION), round(height * DETAIL_RESOLUTION)
    picture = np.zeros((h, w, 4), np.float32)
    relief = np.zeros((h, w), np.float32)
    features, model, scale = read_detail_map()

    def grid(lo, hi):
        """The pixels round the box lo-hi, as their centres' model coordinates."""
        c0 = max(int((lo[0] - left) * DETAIL_RESOLUTION) - 2, 0)
        c1 = min(int((hi[0] - left) * DETAIL_RESOLUTION) + 3, w)
        r0 = max(int((lo[1] - bottom) * DETAIL_RESOLUTION) - 2, 0)
        r1 = min(int((hi[1] - bottom) * DETAIL_RESOLUTION) + 3, h)
        xs = left + (np.arange(c0, c1) + 0.5) / DETAIL_RESOLUTION
        ys = bottom + (np.arange(r0, r1) + 0.5) / DETAIL_RESOLUTION
        return (slice(r0, r1), slice(c0, c1)), np.meshgrid(xs, ys)

    def cover(channel, where, distance, radius):
        """Coverage of the pixels whose centres lie `distance` from the shape, `radius` its half width."""
        value = np.clip((radius - distance) * DETAIL_RESOLUTION + 0.5, 0.0, 1.0)
        picture[where + (channel,)] = np.maximum(picture[where + (channel,)], value)

    def segment(a, b, radius):
        """The pixels round the segment a-b, within `radius`, and their distances from it."""
        lo = (min(a[0], b[0]) - radius, min(a[1], b[1]) - radius)
        hi = (max(a[0], b[0]) + radius, max(a[1], b[1]) + radius)
        where, (x, y) = grid(lo, hi)
        dx, dy = b[0] - a[0], b[1] - a[1]
        t = np.clip(((x - a[0]) * dx + (y - a[1]) * dy) / max(dx * dx + dy * dy, 1e-12), 0.0, 1.0)
        return where, np.hypot(x - a[0] - t * dx, y - a[1] - t * dy)

    def disc(c, radius):
        where, (x, y) = grid((c[0] - radius, c[1] - radius), (c[0] + radius, c[1] + radius))
        return where, np.hypot(x - c[0], y - c[1])

    def groove(where, distance):
        """A rounded groove: GROOVE_DEPTH deep on the line, rising to the surface GROOVE_HALF_WIDTH from it, flat at
        the bottom and the rims and steepest between."""
        t = np.clip(distance / GROOVE_HALF_WIDTH, 0.0, 1.0)
        relief[where] = np.minimum(relief[where], -GROOVE_DEPTH * 0.5 * (1.0 + np.cos(np.pi * t)))

    for feature in features:
        sides = (1, -1) if feature.get("mirror", True) else (1,)
        for sign in sides:
            side_x, side_y = LIGHT_SIDE[0], sign * LIGHT_SIDE[1]
            for path in feature.get("paths", []) + ([feature["path"]] if "path" in feature else []):
                points = [model(p) for p in path]
                for a, b in zip(points, points[1:]):
                    a, b = (a[0], sign * a[1]), (b[0], sign * b[1])
                    where, distance = segment(a, b, max(LINE_WIDTH / 2, GROOVE_HALF_WIDTH))
                    cover(0, where, distance, LINE_WIDTH / 2)
                    groove(where, distance)
                    # The lip beside the line, square to it.
                    length = max(np.hypot(b[0] - a[0], b[1] - a[1]), 1e-9)
                    nx, ny = (a[1] - b[1]) / length, (b[0] - a[0]) / length
                    shift = (LINE_WIDTH + LIGHT_WIDTH) / 2 * np.clip((nx * side_x + ny * side_y) / LIGHT_TURN,
                                                                     -1.0, 1.0)
                    ox, oy = nx * shift, ny * shift
                    cover(1, *segment((a[0] + ox, a[1] + oy), (b[0] + ox, b[1] + oy), LIGHT_WIDTH / 2),
                          LIGHT_WIDTH / 2)
            head = feature.get("size", 5) / scale / 2
            for p in feature.get("points", []):
                x, y = model(p)
                where, distance = disc((x, sign * y), head)
                cover(2, where, distance, head)
                cover(3, where, distance, head * SOCKET_SHARE)
                # A low dome, and the socket a dip in its top.
                t = np.clip(distance / head, 0.0, 1.0)
                s = np.clip(distance / (head * SOCKET_SHARE), 0.0, 1.0)
                relief[where] = np.maximum(relief[where], SCREW_DOME * (1.0 - t * t) - SOCKET_DEPTH * (1.0 - s * s))
    # The light line shows only beside the dark one, not over it.
    picture[:, :, 1] = np.clip(picture[:, :, 1] - picture[:, :, 0], 0.0, 1.0)
    # And only here and there along it, where hands and tools have rubbed a plate's edge: a lip the same all along
    # every line outlines each panel, as a drawing does.
    rows, cols = np.nonzero(picture[:, :, 1] > 0.0)
    points = np.stack([left + (cols + 0.5) / DETAIL_RESOLUTION, bottom + (rows + 0.5) / DETAIL_RESOLUTION,
                       np.zeros(len(rows))], axis=1).astype(np.float32)
    rubbed = dart_finish.fbm(points, LIP_PATCHES, 131)
    picture[rows, cols, 1] *= np.clip((rubbed - LIP_KEPT[0]) / (LIP_KEPT[1] - LIP_KEPT[0]), 0.0, 1.0)
    return picture, relief


def detail_images():
    """The detail picture and its relief's slopes as Blender images for the bakes. The slopes, the relief's rise
    per unit along x (R) and y (G), are kept positive as SLOPE_OFFSET + slope * SLOPE_SCALE."""
    picture, relief = detail_picture()
    rise_y, rise_x = np.gradient(relief, 1.0 / DETAIL_RESOLUTION)
    slopes = np.zeros_like(picture)
    slopes[:, :, 0] = SLOPE_OFFSET + rise_x * SLOPE_SCALE
    slopes[:, :, 1] = SLOPE_OFFSET + rise_y * SLOPE_SCALE
    slopes[:, :, 3] = 1.0
    images = []
    for name, pixels in (("DartDetail", picture), ("DartRelief", slopes)):
        image = bpy.data.images.new(name, pixels.shape[1], pixels.shape[0], alpha=True, float_buffer=True)
        image.colorspace_settings.name = "Non-Color"
        image.alpha_mode = "CHANNEL_PACKED"
        image.pixels.foreach_set(np.ascontiguousarray(pixels).ravel())
        images.append(image)
    return images


def detail_sample(n, image):
    """The picture `image` seen from above where it falls on the hull, and how much of it the surface takes: all
    on the hull's upward faces, none elsewhere."""
    left, bottom, width, height = DETAIL_AREA
    where = n.vector("MULTIPLY", n.vector("SUBTRACT", n.node("ShaderNodeTexCoord").outputs["Object"],
                                          (left, bottom, 0.0)), (1.0 / width, 1.0 / height, 0.0))
    picture = n.node("ShaderNodeTexImage", image=image, interpolation="Linear", extension="CLIP")
    n.link(where, picture.inputs["Vector"])
    normal = n.node("ShaderNodeSeparateXYZ")
    n.link(n.node("ShaderNodeNewGeometry").outputs["Normal"], normal.inputs["Vector"])
    on_hull = n.math("COMPARE", n.node("ShaderNodeObjectInfo").outputs["Object Index"], float(HULL_INDEX), 0.5)
    gate = n.math("MULTIPLY", on_hull, n.ramp(normal.outputs["Z"], *DETAIL_FACING))
    channels = n.node("ShaderNodeSeparateColor")
    n.link(picture.outputs["Color"], channels.inputs["Color"])
    return channels, picture, gate


def detail_channels(n, image):
    """The detail picture's four channels where it falls on the hull's upward faces, zero elsewhere."""
    channels, picture, gate = detail_sample(n, image)
    return [n.math("MULTIPLY", gate, out) for out in (channels.outputs["Red"], channels.outputs["Green"],
                                                      channels.outputs["Blue"], picture.outputs["Alpha"])]


def relief_normal(n, image):
    """The surface's normal with the relief on it: the shading normal tipped against the relief's slope, which
    lies in the plane seen from above and is turned into the surface's own plane."""
    channels, _, gate = detail_sample(n, image)
    normal = n.node("ShaderNodeNewGeometry").outputs["Normal"]
    rise = [n.math("MULTIPLY", gate, n.math("DIVIDE", n.math("SUBTRACT", channels.outputs[c], SLOPE_OFFSET),
                                                     SLOPE_SCALE)) for c in ("Red", "Green")]
    combine = n.node("ShaderNodeCombineXYZ")
    n.link(rise[0], combine.inputs["X"])
    n.link(rise[1], combine.inputs["Y"])
    slope = combine.outputs["Vector"]
    along = n.vector("SUBTRACT", slope, n.scale(normal, n.vector("DOT_PRODUCT", normal, slope)))
    tipped = n.node("ShaderNodeVectorMath", operation="NORMALIZE")
    n.link(n.vector("SUBTRACT", normal, along), tipped.inputs[0])
    return tipped.outputs["Vector"]


def low_meshes(root):
    return [o for o in root.children_recursive if o.type == "MESH" and not is_plume(o)]


def is_plume(obj):
    return obj.name.endswith(("Plume", "Flame")) or ".Puff" in obj.name or ".Jet." in obj.name


# The edges' bevel, built into the exported mesh: an edge where the surface turns by more than EDGE_ANGLE becomes a
# narrow rounded strip that catches a crisp highlight (bevel_weights says which). At the Showcase's closest view,
# about 540 pixels for the Dart's one unit, the bevel is about two thirds of a pixel wide: a fine bright line, not a
# band. 20 degrees takes in every facet of the spine; the round parts' facets, 15 degrees at most, stay smooth.
EDGE_ANGLE = math.radians(20)
EDGE_BEVEL = 0.0012
EDGE_SEGMENTS = 2


def finish_low(objects):
    """Readies each mesh for its maps and for Unity, as scenario-blender-hard-surface's game mid-poly: its sharp
    edges bevelled where there is room and kept sharp elsewhere (bevel_weights); cleaned of what the bevel leaves
    (faces of no area, faces made twice where the hull's pieces meet); then triangles (so Unity and the bake agree
    on them) with normals that make faces read flat and the bevels carry the turn (set_normals). The export writes
    the normals as built."""
    for obj in objects:
        bevel_weights(obj)
        for polygon in obj.data.polygons:
            polygon.use_smooth = True
        bevel = obj.modifiers.new("Bevel", "BEVEL")
        bevel.limit_method = "WEIGHT"
        bevel.width = EDGE_BEVEL
        bevel.segments = EDGE_SEGMENTS
        # Clamped edge by edge by the weights instead: the modifier's own clamp holds the whole mesh's bevel to what
        # its narrowest place allows, which on the hull is next to nothing.
        bevel.use_clamp_overlap = False
        bevel.miter_outer = "MITER_ARC"
    apply_modifiers(objects)
    for obj in objects:
        clean(obj)
        triangulate = obj.modifiers.new("Triangulate", "TRIANGULATE")
        triangulate.quad_method = "BEAUTY"
        triangulate.ngon_method = "BEAUTY"
    apply_modifiers(objects)
    for obj in objects:
        set_normals(obj)


# How far a corner's normal may lean from its face before set_normals narrows its group: past the most a narrow
# face beside a broad one leans (a chamfer's long thin triangles), short of a cone's tip, where every face meets.
LEAN_LIMIT = math.radians(25)


def set_normals(obj):
    """Gives each corner the normal of the faces round its vertex that it reaches across smooth edges, those
    where the surface turns by EDGE_ANGLE or less, weighted by their area. A face beside a bevel then reads flat,
    since its large area outweighs the bevel's thin segments; a bevel's segments, a curved surface's facets and the
    gentle bends of the spine and the wings shade smoothly into one another; and the faces on both sides of a smooth
    edge always share its normals, so a surface built of many faces reads as one piece. Choosing the neighbours
    face by face instead (those within EDGE_ANGLE of the face itself) gave two faces of one flat stretch different
    neighbours where a crease came near that angle: steps in the shading across the cover and the wings' edge
    band. Where a group turns further than LEAN_LIMIT from a face (round a cone's tip), the face takes only the
    faces of its group within EDGE_ANGLE of it. Blender's Weighted Normal modifier, weighting by face strength, bent some corners
    across a sharp turn: a smear of light over a flat face (the blocks' ends)."""
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.faces.ensure_lookup_table()
    normals = [None] * len(mesh.loops)
    for vertex in bm.verts:
        group = {face: face for face in vertex.link_faces}

        def root(face):
            while group[face] is not face:
                face = group[face]
            return face

        for edge in vertex.link_edges:
            if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) <= EDGE_ANGLE:
                a, b = (root(face) for face in edge.link_faces)
                if a is not b:
                    group[b] = a
        sums = {}
        for face in vertex.link_faces:
            key = root(face)
            sums[key] = sums.get(key, Vector()) + face.normal * face.calc_area()
        for loop in vertex.link_loops:
            face = loop.face
            normal = sums[root(face)]
            if normal.length == 0.0 or normal.angle(face.normal, 0.0) > LEAN_LIMIT:
                # Round the tip of a cone every face joins one group, whose normal points along the axis.
                normal = Vector()
                for other in vertex.link_faces:
                    if root(other) is root(face) and other.normal.angle(face.normal, 0.0) <= EDGE_ANGLE:
                        normal += other.normal * other.calc_area()
            normals[mesh.polygons[face.index].loop_start + list(face.loops).index(loop)] = (
                normal.normalized() if normal.length > 0.0 else face.normal.copy())
    bm.free()
    mesh.normals_split_custom_set(normals)


def bevel_weights(obj):
    """Which edges the bevel rounds: every edge where the surface turns by more than EDGE_ANGLE and its faces leave
    room for the whole bevel on both sides. The rest of those edges stay sharp (marked so, which the weighted
    normals keep): the rims of the dark cut-outs (vents, grilles, sockets, gun bays), which read crisper as hard
    edges, and edges beside a face too narrow for the bevel anywhere along them (a groove, the nose's tip, a long
    panel where it passes a vent's rim), where the bevel would overlap itself. An overlapping bevel folds the face
    over, and the triangles that then face inward Unity leaves out: dark patches on the panels."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    weight = bm.edges.layers.float.get("bevel_weight_edge") or bm.edges.layers.float.new("bevel_weight_edge")
    for edge in bm.edges:
        edge[weight] = 0.0
        if len(edge.link_faces) != 2 or edge.calc_face_angle(0.0) <= EDGE_ANGLE:
            continue
        a, b = (v.co for v in edge.verts)
        along = (b - a).normalized()
        room = min(max(((v.co - a) - along * (v.co - a).dot(along)).length for v in face.verts)
                   for face in edge.link_faces)
        for face in edge.link_faces:
            for other in face.edges:
                if other.verts[0] not in edge.verts and other.verts[1] not in edge.verts:
                    room = min(room, segment_gap(a, b, other.verts[0].co, other.verts[1].co))
        if room > 2.2 * EDGE_BEVEL and all(face.material_index != NOZZLE_INSIDE for face in edge.link_faces):
            edge[weight] = 1.0
        else:
            edge.smooth = False
    bm.to_mesh(obj.data)
    bm.free()


def segment_gap(a, b, c, d):
    """How close the segments a-b and c-d come, if they don't cross."""
    return min(point_to_segment(a, c, d), point_to_segment(b, c, d), point_to_segment(c, a, b),
               point_to_segment(d, a, b))


def point_to_segment(p, a, b):
    t = min(max(intersect_point_line(p, a, b)[1], 0.0), 1.0)
    return (p - a.lerp(b, t)).length


def apply_modifiers(objects):
    """Replaces each mesh by its modifiers' result, under the same name: the export's IDs come from names
    (stable_fbx_ids)."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in objects:
        built = bpy.data.meshes.new_from_object(obj.evaluated_get(depsgraph), preserve_all_data_layers=True,
                                                depsgraph=depsgraph)
        old = obj.data
        name = old.name
        obj.modifiers.clear()
        obj.data = built
        bpy.data.meshes.remove(old)
        built.name = name


def select_only(objects, active):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = active


def unwrap(objects):
    """One atlas for every mesh: projected by facing, one surface at a time so that every boundary between two
    surfaces (the paint's edge above all) is an island's edge and no texel mixes them, the same texel size
    everywhere, and packed with room for the bakes' margins."""
    select_only(objects, objects[0])
    bpy.context.tool_settings.mesh_select_mode = (False, False, True)
    # Each surface is selected out of edit mode and projected in a fresh one. Selected through bmesh while staying
    # in edit mode, smart_project missed hundreds of the round parts' faces (caps and rings of the engine, guns,
    # retro jets and hatch): they kept their UVs at one point, read their colour from one texel and had no tangents
    # for the normal map, which turned the hatch into a dark dome.
    for index in sorted({p.material_index for o in objects for p in o.data.polygons}):
        for obj in objects:
            for vertex in obj.data.vertices:
                vertex.select = False
            for edge in obj.data.edges:
                edge.select = False
            for polygon in obj.data.polygons:
                polygon.select = polygon.material_index == index
                if polygon.select:
                    for v in polygon.vertices:
                        obj.data.vertices[v].select = True
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(32), island_margin=0.0, area_weight=0.0,
                                 correct_aspect=True, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(udim_source="CLOSEST_UDIM", rotate=True, margin_method="FRACTION",
                            margin=ISLAND_MARGIN, shape_method="CONCAVE")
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
    scene.render.bake.margin = BAKE_MARGIN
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


def bake_maps(root, edges):
    """Bakes the atlas maps onto every mesh of the Dart and returns them as linear arrays (rows from the top):
    base color with the paint in alpha, and metallic, occlusion, smoothness and the light edges (edge_light)."""
    started = time.time()
    lows = low_meshes(root)
    setup_bake(1)
    images = {}
    detail, relief = detail_images()
    # The surfaces' own values, straight from their shading, with the concept's detail drawn over the hull.
    for quantity in ("color", "metallic", "roughness", "paint"):
        image = images[quantity] = bake_image("Bake." + quantity)
        materials = []
        for index in range(MATERIAL_COUNT):
            material = bpy.data.materials.new("Bake.%s.%d" % (quantity, index))
            n = Nodes(material)
            n.emit(bake_quantity(n, index, quantity, detail))
            n.target(image)
            materials.append(material)
        saved = with_materials(lows, materials)
        select_only(lows, lows[0])
        bpy.ops.object.bake(type="EMIT", use_clear=True, target="IMAGE_TEXTURES")
        restore_materials(saved)
        for material in materials:
            bpy.data.materials.remove(material)
    bpy.data.images.remove(detail)

    # The relief as a normal map, in each texel's tangent space (MikkTSpace, as Unity computes it from the
    # exported normals and UVs): flat wherever the detail map draws nothing.
    image = images["relief"] = bake_image("Bake.relief")
    materials = []
    for index in range(MATERIAL_COUNT):
        material = bpy.data.materials.new("Bake.relief.%d" % index)
        n = Nodes(material)
        bsdf = n.node("ShaderNodeBsdfDiffuse")
        n.link(relief_normal(n, relief), bsdf.inputs["Normal"])
        n.output(bsdf.outputs[0])
        n.target(image)
        materials.append(material)
    saved = with_materials(lows, materials)
    select_only(lows, lows[0])
    bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", use_clear=True, target="IMAGE_TEXTURES")
    restore_materials(saved)
    for material in materials:
        bpy.data.materials.remove(material)
    bpy.data.images.remove(relief)
    print("Squadra: baked the surfaces in %.0f s" % (time.time() - started))

    # Ambient occlusion from the model itself, at two reaches: the broad shading of the bays, the undersides of
    # ledges and round the blocks and parts; and the contact shading where one part steps down to another (beside
    # the frame, round the grilles, at a plate's foot), which the broad reach spreads too thin to see. Enough
    # samples that it carries no grain.
    for quantity, distance in (("occlusion", OCCLUSION_DISTANCE), ("contact", CONTACT_DISTANCE)):
        images[quantity] = bake_occlusion(lows, quantity, distance)
    print("Squadra: baked the occlusion in %.0f s" % (time.time() - started))

    # Where each texel lies on the model, which way its face looks and which surface it is: for the light edges
    # and the finish (dart_finish.py).
    setup_bake(1)
    for quantity in ("position", "normal", "surface"):
        image = images[quantity] = bake_image("Bake." + quantity)
        materials = []
        for index in range(MATERIAL_COUNT):
            material = bpy.data.materials.new("Bake.%s.%d" % (quantity, index))
            n = Nodes(material)
            geometry = n.node("ShaderNodeNewGeometry")
            # Both kept positive, as an emission's color.
            if quantity == "position":
                n.emit(n.vector("ADD", geometry.outputs["Position"], (POSITION_OFFSET,) * 3))
            elif quantity == "normal":
                n.emit(n.vector("ADD", n.scale(geometry.outputs["True Normal"], 0.5), (0.5, 0.5, 0.5)))
            else:
                n.emit((index + 0.5) / MATERIAL_COUNT)
            n.target(image)
            materials.append(material)
        saved = with_materials(lows, materials)
        select_only(lows, lows[0])
        bpy.ops.object.bake(type="EMIT", use_clear=True, target="IMAGE_TEXTURES")
        restore_materials(saved)
        for material in materials:
            bpy.data.materials.remove(material)

    arrays = {}
    for quantity, image in images.items():
        pixels = np.empty(TEXTURE_SIZE * TEXTURE_SIZE * 4, np.float32)
        image.pixels.foreach_get(pixels)
        arrays[quantity] = pixels.reshape(TEXTURE_SIZE, TEXTURE_SIZE, 4)[::-1].copy()
        bpy.data.images.remove(image)
    print("Squadra: baked the positions in %.0f s" % (time.time() - started))
    arrays["position"] = arrays["position"][:, :, :3] - POSITION_OFFSET
    arrays["edge_light"], arrays["edge_distance"] = edge_light(arrays["position"], arrays["normal"],
                                                               visible_edges(edges, lows))
    print("Squadra: baked the maps in %.0f s" % (time.time() - started))
    return arrays


OCCLUSION_SAMPLES = 512
OCCLUSION_DISTANCE = 0.05
# A plate stands about 2 mm proud of the frame and a groove is about as deep: the contact shading reaches a little
# further than that, so it darkens a band beside each step a few pixels wide at the closest view.
CONTACT_DISTANCE = 0.004
POSITION_OFFSET = 1.0        # added to the baked positions, which lie within a unit of the origin


def bake_occlusion(lows, name, distance):
    """Ambient occlusion within `distance` of each texel, as an image."""
    setup_bake(OCCLUSION_SAMPLES)
    if bpy.context.scene.world is None:
        bpy.context.scene.world = bpy.data.worlds.new("Bake")
    bpy.context.scene.world.light_settings.distance = distance
    image = bake_image("Bake." + name)
    materials = []
    for index in range(MATERIAL_COUNT):
        material = bpy.data.materials.new("Bake.%s.%d" % (name, index))
        n = Nodes(material)
        n.output(n.node("ShaderNodeBsdfDiffuse").outputs[0])
        n.target(image)
        materials.append(material)
    saved = with_materials(lows, materials)
    select_only(lows, lows[0])
    bpy.ops.object.bake(type="AO", use_clear=True, target="IMAGE_TEXTURES")
    restore_materials(saved)
    for material in materials:
        bpy.data.materials.remove(material)
    return image


# ---------------------------------------------------------------------------------------------------------
# The light edges: in the concept every grey plate's edge and the blue plates' outer rims carry a light line, as
# worn and polished metal catches the light along its edges. They come from the model's own convex edges, those
# the bevel rounds (sharper than EDGE_ANGLE), as a mask the hull's material lightens by: full over the bevel and a
# little beyond, fading out on the face beside it. Measured in the model, not in the atlas, so the line keeps one
# width wherever an island's texels fall.
EDGE_LIGHT_FULL = 0.0010     # full light out to here from the edge, over the bevel (EDGE_BEVEL wide)
EDGE_LIGHT_FADE = 0.0024     # and none from here
EDGE_SAMPLE_STEP = 0.0002    # how closely the edges are sampled
# A texel takes an edge's light only when it lies on one of the edge's two faces or between them (on the bevel):
# not the other side of a thin plate, nor a face the edge merely passes near.
EDGE_FACE_MATCH = 0.97
# An edge whose outside is closed within this reach (by another piece, at a plate's foot, or buried in another
# piece) carries no light: there the contact shading darkens instead.
EDGE_CLEARANCE = 0.0015
EDGE_CANDIDATES = 48         # how many of a texel's nearest edge points are tried
# How far from an edge the finish looks for it, wearing the paint off (dart_finish.py): chips 2 to 5 mm across are
# 2 to 3 pixels in Dodge Practice and over a dozen at the Showcase's closest view.
WEAR_REACH = dart_finish.WEAR_REACH


def convex_edges(objects):
    """Every convex edge where the surface turns by more than EDGE_ANGLE, before the bevel: (a, b, n1, n2), its
    ends and its two faces' normals, in world space. The rims of the dark cut-outs (the grilles, the vents, the
    bays) are in, as the lit lip the concept draws round its grilles; edges inside them are left out."""
    edges = []
    for obj in objects:
        matrix = obj.matrix_world
        turn = matrix.to_3x3().inverted().transposed()
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        for edge in bm.edges:
            if len(edge.link_faces) != 2 or not edge.is_convex or edge.calc_face_angle(0.0) <= EDGE_ANGLE:
                continue
            if all(face.material_index == NOZZLE_INSIDE for face in edge.link_faces):
                continue
            a, b = (matrix @ v.co for v in edge.verts)
            n1, n2 = ((turn @ face.normal).normalized() for face in edge.link_faces)
            edges.append((a, b, n1, n2))
        bm.free()
    return edges


def visible_edges(edges, objects):
    """Points along the edges whose outside is open, each with its edge's two face normals, after the bevel."""
    bm = bmesh.new()
    for obj in objects:
        mesh = obj.data.copy()
        mesh.transform(obj.matrix_world)
        bm.from_mesh(mesh)
        bpy.data.meshes.remove(mesh)
    tree = BVHTree.FromBMesh(bm)
    bm.free()
    points = []
    for a, b, n1, n2 in edges:
        out = (n1 + n2).normalized()
        steps = max(int((b - a).length / EDGE_SAMPLE_STEP), 1)
        for i in range(steps + 1):
            p = a.lerp(b, i / steps)
            if tree.ray_cast(p + out * 1e-5, out, EDGE_CLEARANCE)[0] is None:
                points.append((p, n1, n2))
    return points


def cell_keys(cells):
    """One integer per grid cell (the last axis holds a cell's three indices, each within ±2**20)."""
    cells = cells + (1 << 20)
    return (cells[..., 0] << 42) | (cells[..., 1] << 21) | cells[..., 2]


def cells_near(points, size):
    """The keys of the grid cells `size` wide that hold one of the points or touch one that does."""
    cells = np.floor(np.array([tuple(p) for p in points]) / size).astype(np.int64)
    offsets = np.array([(x, y, z) for x in (-1, 0, 1) for y in (-1, 0, 1) for z in (-1, 0, 1)], np.int64)
    return np.unique(cell_keys((cells[:, None, :] + offsets[None, :, :]).reshape(-1, 3)))


def edge_light(position, normal, points):
    """The light edges' mask over the atlas (rows from the top), from each texel's position and face normal; and
    each texel's distance to that edge, out to WEAR_REACH (WEAR_REACH where none is nearer), where the finish
    wears the paint off (dart_finish.py)."""
    tree = KDTree(len(points))
    for i, (p, _, _) in enumerate(points):
        tree.insert(p, i)
    tree.balance()
    mask = np.zeros((TEXTURE_SIZE, TEXTURE_SIZE), np.float32)
    reach = np.full((TEXTURE_SIZE, TEXTURE_SIZE), WEAR_REACH, np.float32)
    facing = normal[:, :, :3] * 2.0 - 1.0
    # Only the texels on the model (an empty texel's normal is not a unit vector) and within reach of an edge, found
    # first through a grid of cells WEAR_REACH wide: the tree is slow to answer for a point far from every edge.
    near = cells_near([p for p, _, _ in points], WEAR_REACH)
    keys = cell_keys(np.floor(position / WEAR_REACH).astype(np.int64))
    rows, cols = np.nonzero((np.abs(np.linalg.norm(facing, axis=2) - 1.0) < 0.05) & np.isin(keys, near))
    for row, col, co, n in zip(rows.tolist(), cols.tolist(), position[rows, cols].tolist(),
                               facing[rows, cols].tolist()):
        n = Vector(n).normalized()
        # The nearest edge this texel's face belongs to, among the nearest points (in order of distance): the
        # points within reach can number hundreds round a small part, so not all of them.
        for _, index, distance in tree.find_n(co, EDGE_CANDIDATES):
            if distance >= WEAR_REACH:
                break
            _, n1, n2 = points[index]
            out = (n1 + n2).normalized()
            if max(n.dot(n1), n.dot(n2)) >= EDGE_FACE_MATCH or n.dot(out) >= n1.dot(out) - 0.01:
                t = min(max((distance - EDGE_LIGHT_FULL) / (EDGE_LIGHT_FADE - EDGE_LIGHT_FULL), 0.0), 1.0)
                mask[row, col] = 1.0 - t * t * (3.0 - 2.0 * t)
                reach[row, col] = distance
                break
    return mask, reach


def textures(arrays):
    """The four maps the Dart look's hull material reads, as linear arrays (rows from the top), with the finish
    composed over the surfaces (dart_finish.textures says what each channel holds):

    - base color: RGB the base color (white where painted), A the paint;
    - mask: R metallic, G ambient occlusion (the broad and the contact shading together), B the light edges, A
      smoothness (as URP's Lit reads metallic and smoothness);
    - normal: the detail map's grooves and screw heads, in tangent space (Y up, as Unity reads it);
    - finish: R wear, G grime, B the light stencils, A the hazard chevrons' yellow.

    The edges' bevels are not in the normal map: they are in the mesh itself, where they stay crisp."""
    return dart_finish.textures(arrays, read_markings())


MARKINGS = os.path.join(HERE, "markings.png")


def read_markings():
    """The markings picture (make_markings.py) as an array, rows from the top, in 0..1."""
    image = bpy.data.images.load(MARKINGS)
    image.colorspace_settings.name = "Non-Color"
    width, height = image.size
    pixels = np.empty(width * height * 4, np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return pixels.reshape(height, width, 4)[::-1, :, :3].copy()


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


# The finish's colors at the hull shader's defaults (DartHull.shader), linear.
FINISH_STENCIL = hex_linear(0xD9D6CC)
FINISH_HAZARD = hex_linear(0xF2B31A)
FINISH_WEAR = hex_linear(0xBFC2C7)
FINISH_GRIME = hex_linear(0x1F1C1A)
FINISH_GRIME_STRENGTH = 0.7


def hull_material(images):
    """The hull's material in Blender, reading the maps as the Dart look's shader does: the base color
    multiplied by the paint where the paint shows, metallic and smoothness from the mask, its occlusion
    darkening the base color, and the normal map's grooves."""
    material = bpy.data.materials.new("DartHull")
    n = Nodes(material)
    uv = n.node("ShaderNodeUVMap", uv_map="UVMap").outputs["UV"]

    def texture(name):
        node = n.node("ShaderNodeTexImage", image=images[name], interpolation="Linear")
        n.link(uv, node.inputs["Vector"])
        return node

    base, mask, finish = texture("BaseColor"), texture("Mask"), texture("Finish")
    paint = n.node("ShaderNodeRGB", name="Paint")
    paint.outputs[0].default_value = (*hex_linear(0x3FA9FF), 1.0)
    channels = n.node("ShaderNodeSeparateColor")
    n.link(mask.outputs["Color"], channels.inputs["Color"])
    layers = n.node("ShaderNodeSeparateColor")
    n.link(finish.outputs["Color"], layers.inputs["Color"])
    tint = n.mix((1.0, 1.0, 1.0), paint.outputs[0], base.outputs["Alpha"])
    albedo = n.vector("MULTIPLY", base.outputs["Color"], tint)
    # The finish as the hull's shader lays it on, at its default colors: the stencils, the chevrons' yellow, the
    # wear down to bare metal (half as much on the bare metal) and the grime over all.
    albedo = n.mix(albedo, FINISH_STENCIL, layers.outputs["Blue"])
    albedo = n.mix(albedo, FINISH_HAZARD, finish.outputs["Alpha"])
    wear = n.math("MULTIPLY", layers.outputs["Red"], n.math("MULTIPLY_ADD", base.outputs["Alpha"], 0.5, 0.5))
    albedo = n.mix(albedo, FINISH_WEAR, wear)
    grime = n.math("MULTIPLY", layers.outputs["Green"], FINISH_GRIME_STRENGTH)
    albedo = n.scale(n.mix(albedo, FINISH_GRIME, grime), channels.outputs["Green"])
    metallic = n.math("ADD", channels.outputs["Red"],
                      n.math("MULTIPLY", wear, n.math("SUBTRACT", 1.0, channels.outputs["Red"])))
    roughness = n.math("SUBTRACT", 1.0, mask.outputs["Alpha"])
    roughness = n.math("MINIMUM", n.math("MULTIPLY_ADD", grime, 0.3, roughness), 1.0)
    bsdf = n.node("ShaderNodeBsdfPrincipled")
    n.link(albedo, bsdf.inputs["Base Color"])
    n.link(metallic, bsdf.inputs["Metallic"])
    n.link(roughness, bsdf.inputs["Roughness"])
    normal = n.node("ShaderNodeNormalMap", space="TANGENT", uv_map="UVMap")
    n.link(texture("Normal").outputs["Color"], normal.inputs["Color"])
    n.link(normal.outputs["Normal"], bsdf.inputs["Normal"])
    n.output(bsdf.outputs[0])
    return material


def export_materials(objects, materials, hull):
    """Gives each mesh the export's materials: every surface the maps describe becomes the hull's one material;
    the glows and the plumes keep their own. Only the materials a mesh uses stay on it."""
    by_slot = {HULL: hull, EXPORT_EYE: materials[EYE], EXPORT_ENGINE_GLOW: materials[ENGINE_GLOW],
               EXPORT_CHARGE_GLOW: materials[CHARGE_GLOW], PLUME: plume_material()}
    by_slot.update({EXPORT_SLOT[glow]: materials[glow] for glow in THRUSTER_GLOWS})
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


# The picture the detail map is drawn on (renders/detail/model-top.png): the model straight from above, before its
# detail and maps, this many pixels per unit, covering this area (left, top, width, height in model units). The
# map records the same scale and the pixel of the model's origin, which the build converts its points with.
MAP_PICTURE_SCALE = 1600
MAP_PICTURE_AREA = (-0.53, 0.34, 1.06, 0.68)


def render_map_picture(path, materials):
    """Renders the picture the detail map is drawn on, painted the concept's blue under the comparisons' lights."""
    left, top, width, height = MAP_PICTURE_AREA
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    setup_scene(0x141B26, 0x25303F, 0.35)
    studio_rig()
    set_paint(materials, CONCEPT_BLUE)
    camera = add_camera("MapPicture", (left + width / 2, top - height / 2, 3), None, ortho_scale=width, up_y=True)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    render(path, camera, round(width * MAP_PICTURE_SCALE), round(height * MAP_PICTURE_SCALE))
    set_paint(materials, 0x3FA9FF)
    print("Squadra: the map picture, %d pixels per unit, origin at pixel (%g, %g)"
          % (MAP_PICTURE_SCALE, -left * MAP_PICTURE_SCALE, top * MAP_PICTURE_SCALE))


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
    under the root, with their names, UVs and materials, normals as built (hardened beside the bevels and
    weighted by face area, finish_low) and no tangents, which no map needs. Unity turns only the root to stand the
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


def save_bake_cache(baked, path):
    """What the bake gives the finish (dart_finish.py), saved so the finish can be composed again in seconds with
    plain Python, without baking: `python Art/Darts/dart_finish.py <cache> <dir>`."""
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    np.savez(path, **{name: (array if name == "position" else array.astype(np.float16))
                      for name, array in cache_arrays(baked).items()})
    print("Squadra: saved the bake for the finish in " + path)


def cache_arrays(baked):
    """The baked arrays the maps are made of, one channel each where one is enough."""
    arrays = {}
    for name, array in baked.items():
        if array.ndim == 2:
            arrays[name] = array
        elif name in ("color", "relief", "normal", "position"):
            arrays[name] = array[:, :, :3]
        else:
            arrays[name] = array[:, :, 0]
    return arrays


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
    if "--map-picture" in args:
        render_map_picture(os.path.join(RENDERS_DIR, "detail", "model-top.png"), materials)
        return
    plumes = [o for o in root.children_recursive if is_plume(o)]
    lows = low_meshes(root)
    edges = convex_edges(lows)
    finish_low(lows)
    unwrap(lows)
    baked = bake_maps(root, edges)
    if "--bake-cache" in args:
        save_bake_cache(baked, args[args.index("--bake-cache") + 1])
    maps = textures(baked)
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
