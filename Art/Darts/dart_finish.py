"""The Dart's finish: a working drone's painted metal, used but well maintained, as the finish concept
(reference/dart-finish-concept-*.png) paints it. Composed from what build_dart.py's bake gives about every texel
of the atlas (where it lies on the model, which way it faces, which surface it is, how occluded it is, how far it
is from a convex edge) and from the markings pictures (make_markings.py).

It makes the maps the Dart look's hull material reads (build_dart.textures calls `textures`); the panel lines and the
screw heads are drawn by the hull's shader, from panel_lines.py:

- base color: RGB the surface's color (white where painted, so the owner's paint shows as chosen) with its tone
  varied across panels, the metal's brushed streaks, the heat's tempering colors round the engine and the black of
  the hazard chevrons; A the paint;
- mask: R metallic (none under the stencil paint, less on the tempered steel), G ambient occlusion, B the light edges
  (on the bare metal polished, on the paint worn pale), A smoothness (varied across the surface, matte under the
  stencils);
- finish: R wear (the paint and the stencils worn to bare metal along exposed edges; on the bare metal, its edges
  polished), G grime (dirt in the recesses, streaks running back over the top, soot behind the engine and at the
  muzzles), B the light stencils, A the yellow of the hazard chevrons. The hull's shader lays these on (the
  stencils' and the wear's colors are its own), so they are tuned in Unity without baking again.

Every effect is sized for the views the player has: chips and streaks at least 2 mm across, 2 to 3 pixels where
Dodge Practice shows the Dart about 400 pixels wide, so they read as wear and not as grain.

Run alone, from the repository root with Python, numpy and Pillow, it composes the maps again from a bake saved
by `build_dart.py -- --bake-cache <file>`, in seconds, to tune the finish:

    python Art/Darts/dart_finish.py <cache.npz> <output dir>
"""

import os
import sys

import numpy as np

import panel_lines

# The surfaces, in build_dart.py's order (it checks they match).
PAINT, GUNMETAL, GRAPHITE, HEAT_RIM, NOZZLE_INSIDE, EYE, ENGINE_GLOW, CHARGE_GLOW, SHIELD_NODE = range(9)
SURFACE_COUNT = 16
WORN = (PAINT, GUNMETAL, GRAPHITE, HEAT_RIM, SHIELD_NODE)      # what wears and gathers dirt
MARKED = (PAINT, GUNMETAL, GRAPHITE)                           # what the stencils are painted on

# As build_dart.py places them.
ENGINE_FRONT = -0.377        # the engine collar's front, on the axis
BELL_RIM = ENGINE_FRONT - 0.0845     # the bell's rim
# The engine's tempered bands, from the collar's front (0) to the bell's rim (1), linear, as the concept paints
# them over steel: straw-bronze at the collar's front, then blue, bronze, purple and copper over the collar, bronze
# where the bell comes out of it, purple, blue, the lip's darker bronze.
TEMPER_AT = [0.0, 0.12, 0.24, 0.36, 0.48, 0.58, 0.72, 0.88, 1.0]
TEMPER = [(0.36, 0.26, 0.15), (0.15, 0.19, 0.34), (0.45, 0.27, 0.13), (0.27, 0.15, 0.32), (0.50, 0.27, 0.12),
          (0.30, 0.15, 0.07), (0.17, 0.08, 0.22), (0.07, 0.11, 0.32), (0.16, 0.09, 0.05)]
MUZZLES = [(0.290, 0.047, 0.0070), (0.290, -0.047, 0.0070)]
# The positioning thrusters' ports, as build_dart.py places them: (x, y, the hole's radius), the wings' mirrored.
PORTS = [(-0.290, 0.140, 0.0211), (-0.290, -0.140, 0.0211), (0.045, 0.0, 0.0247)]

# The markings picture (make_markings.py): its area, (left x, top y, width, height), and scale.
MARKINGS_AREA = (-0.53, 0.34, 1.06, 0.68)
MARKINGS_SCALE = 4000
MARKINGS_FACING = 0.35       # projected from above onto faces whose normal leans up at least this much
# The picture of the blue body's two sides: its area, (left x, top z, width, height), the right side's over the left's,
# which is seen from the left and so runs the other way. Projected onto faces turned out to the side this much.
SIDE_MARKINGS_AREA = (-0.53, 0.1, 1.06, 0.1)
SIDE_MARKINGS_FACING = 0.7

WEAR_REACH = 0.0060          # as build_dart.WEAR_REACH: edge distances stop here


# ---------------------------------------------------------------------------------------------------------
# Noise in the model's own space, so it keeps one size over the whole hull whatever the atlas does, and the same
# on every run.

def _hash(ix, iy, iz, seed):
    h = (ix.astype(np.uint32) * np.uint32(374761393) + iy.astype(np.uint32) * np.uint32(668265263)
         + iz.astype(np.uint32) * np.uint32(2246822519) + np.uint32(seed * 3266489917 & 0xFFFFFFFF))
    h = (h ^ (h >> np.uint32(13))) * np.uint32(1274126177)
    h = h ^ (h >> np.uint32(16))
    return (h & np.uint32(0xFFFFFF)).astype(np.float32) / np.float32(0xFFFFFF)


def value_noise(points, frequency, seed):
    """Smooth value noise in [0, 1] at the points (N×3, model units); frequency per unit, one or per axis."""
    p = points * np.asarray(frequency, np.float32)
    i = np.floor(p)
    f = p - i
    u = f * f * (3.0 - 2.0 * f)
    i = i.astype(np.int64)
    ix, iy, iz = i[:, 0], i[:, 1], i[:, 2]
    ux, uy, uz = u[:, 0], u[:, 1], u[:, 2]
    result = np.zeros(len(points), np.float32)
    for dx in (0, 1):
        wx = ux if dx else 1.0 - ux
        for dy in (0, 1):
            wy = uy if dy else 1.0 - uy
            for dz in (0, 1):
                wz = uz if dz else 1.0 - uz
                result += wx * wy * wz * _hash(ix + dx, iy + dy, iz + dz, seed)
    return result


def fbm(points, frequency, seed, octaves=3):
    """Value noise over several octaves, each twice as fine and half as strong, in [0, 1]."""
    total = np.zeros(len(points), np.float32)
    weight, norm = 1.0, 0.0
    frequency = np.asarray(frequency, np.float32)
    for octave in range(octaves):
        total += weight * value_noise(points, frequency * (2 ** octave), seed + 17 * octave)
        norm += weight
        weight *= 0.5
    return total / norm


def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def hash01(values, seed):
    """A repeatable value in [0, 1) for each whole number."""
    return _hash(values, values * 0 + 7, values * 0 + 13, seed)


# The panels: the upward paint seen from above on a grid this fine, closed off by the panel lines (panel_lines.py)
# where a texel lies this near one.
PANEL_AREA = (-0.54, -0.36)
PANEL_CELL = 0.001
PANEL_GRID = (720, 1080)
PANEL_FACING = 0.3
PANEL_WALL = 0.0008
# Beside the lines, where those cells are too coarse, the panels are found on a grid this many times finer, each
# line a wall this far either side of it: over half a fine cell's diagonal, so no panel slips through a slanting one.
# Only where the paint faces about straight up: a slanted face seen from above is a sliver along a line, which would
# take one panel's shade at one end and another's at the other, so it keeps the middle shade.
PANEL_SPLIT = 4
PANEL_SEAM = 0.0002
PANEL_FLAT = 0.7
# How far a screw head reaches from its centre, the head and the dark ring round it, at the hull shader's defaults
# (_ScrewSize, _ScrewRing).
SCREW_HEAD = 0.0026


def panels(pos, nrm, paint_up, groove):
    """Which panel each upward-facing painted texel lies on, as a whole number, or -1: the stretches of paint the
    panel lines (`groove`, the texels on them) and the paint's edges close off, found on the grid seen from above.
    A panel the lines don't quite close runs on into the next, and so takes one shade with it."""
    rows = ((pos[:, 1] - PANEL_AREA[1]) / PANEL_CELL).astype(np.int64)
    cols = ((pos[:, 0] - PANEL_AREA[0]) / PANEL_CELL).astype(np.int64)
    inside = paint_up & (rows >= 1) & (rows < PANEL_GRID[0] - 1) & (cols >= 1) & (cols < PANEL_GRID[1] - 1)
    painted = np.zeros(PANEL_GRID, bool)
    wall = np.zeros(PANEL_GRID, bool)
    painted[rows[inside], cols[inside]] = True
    wall[rows[inside & groove], cols[inside & groove]] = True
    closed = wall.copy()
    for dr, dc in ((-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)):
        closed |= np.roll(np.roll(wall, dr, 0), dc, 1)
    free = painted & ~closed
    # Each free cell takes the smallest index among the free cells it reaches: spread to the neighbours, then
    # jump along the indices already taken, until nothing changes.
    index = np.arange(free.size, dtype=np.int64).reshape(PANEL_GRID)
    labels = np.where(free, index, free.size)
    while True:
        spread = labels.copy()
        for dr, dc in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            neighbour = np.roll(np.roll(labels, dr, 0), dc, 1)
            spread = np.where(free, np.minimum(spread, neighbour), spread)
        flat = spread.ravel()
        jumped = np.where(free.ravel(), flat[np.minimum(flat, free.size - 1)], free.size)
        jumped = np.where(free.ravel(), np.minimum(flat, jumped), free.size).reshape(PANEL_GRID)
        if np.array_equal(jumped, labels):
            break
        labels = jumped
    result = np.full(len(pos), -1, np.int64)
    found = labels[rows[inside], cols[inside]]
    result[np.nonzero(inside)[0]] = np.where(found < free.size, found, -1)
    # The texels the lines close off, on a line or in the cells round it, take the panel on their own side of it,
    # so a panel's shade ends on the line, where the hull's shader draws the groove. Left without one, they took
    # the middle shade: a jagged band a few millimetres wide, lighter or darker than the panels either side, which
    # drew every groove as a row of stitches.
    beside = np.nonzero(inside & (result < 0) & (nrm[:, 2] >= PANEL_FLAT))[0]
    if len(beside):
        result[beside] = panels_beside_lines(pos[beside, :2], painted & ~free, labels, free.size)
    return result


def panels_beside_lines(points, closed, labels, none):
    """The panel each point (N×2, seen from above) in the `closed` cells lies on, or -1: the panels (`labels`, `none`
    where there is none) spread into those cells on a grid PANEL_SPLIT times finer, round the lines and not across
    them, each line a wall PANEL_SEAM either side of it; then onto the lines themselves, from either side."""
    fine = PANEL_CELL / PANEL_SPLIT
    rows, cols = np.nonzero(closed)
    r0, c0 = max(rows.min() - 1, 0), max(cols.min() - 1, 0)
    r1, c1 = rows.max() + 2, cols.max() + 2

    def finer(cells):
        return np.repeat(np.repeat(cells[r0:r1, c0:c1], PANEL_SPLIT, 0), PANEL_SPLIT, 1)

    spread = finer(labels).astype(np.int32)
    reach = finer(closed)
    fr, fc = np.nonzero(reach)
    centres = np.stack([PANEL_AREA[0] + (c0 * PANEL_SPLIT + fc + 0.5) * fine,
                        PANEL_AREA[1] + (r0 * PANEL_SPLIT + fr + 0.5) * fine], axis=1)
    seam = np.zeros(reach.shape, bool)
    seam[fr, fc] = panel_lines.distance_at(centres, 2.0 * PANEL_SEAM) < PANEL_SEAM
    for allowed in (reach & ~seam, reach):
        while True:
            best = np.full(spread.shape, none, np.int32)
            np.minimum(best[1:], spread[:-1], out=best[1:])
            np.minimum(best[:-1], spread[1:], out=best[:-1])
            np.minimum(best[:, 1:], spread[:, :-1], out=best[:, 1:])
            np.minimum(best[:, :-1], spread[:, 1:], out=best[:, :-1])
            taken = allowed & (spread == none) & (best < none)
            if not taken.any():
                break
            spread[taken] = best[taken]
    row = ((points[:, 1] - PANEL_AREA[1]) / fine).astype(np.int64) - r0 * PANEL_SPLIT
    col = ((points[:, 0] - PANEL_AREA[0]) / fine).astype(np.int64) - c0 * PANEL_SPLIT
    found = spread[np.clip(row, 0, spread.shape[0] - 1), np.clip(col, 0, spread.shape[1] - 1)]
    return np.where(found < none, found, -1)


# ---------------------------------------------------------------------------------------------------------
# The finish

# The blue body: the raised cover along the spine, all of the paint this near the middle, ahead of the tail and above
# the wings' plates.
COVER_REACH = (-0.336, 0.0560, 0.0225)      # from x, within |y|, above z
# How bright each of its faces is painted. Its top stands lightest, as the finish concept has it, faded by the light it
# has stood in, over deeper sides; the wings' plates lie between.
COVER_TOP = 0.97
COVER_SIDE = 0.76
# Its worn edges, as the light edges (the mask's B) the hull's shader wears pale: a thin line along every edge, fainter
# on some stretches than others, with chips broken out of it. The wings' plates have only a trace of it.
COVER_EDGE = 0.75
COVER_EDGE_WIDTH = (0.0007, 0.0017)     # full to here from the edge, none from here: finer than the metal's
PLATE_EDGE = 0.12
COVER_BARE = 0.45


def sample_side_markings(markings, position):
    """The picture of the body's sides at each point, as seen from the side the point is on."""
    height = markings.shape[0] // 2
    right = position[:, 1] < 0.0
    x = np.where(right, position[:, 0], -position[:, 0])
    left = np.where(right, SIDE_MARKINGS_AREA[0], -SIDE_MARKINGS_AREA[0] - SIDE_MARKINGS_AREA[2])
    col = (x - left) * MARKINGS_SCALE - 0.5
    row = (SIDE_MARKINGS_AREA[1] - position[:, 2]) * MARKINGS_SCALE - 0.5 + np.where(right, 0, height)
    return sample_picture(markings, row, col)


def sample_markings(markings, position):
    """The markings picture (H×W×3, 0..1) at each point's place from above, bilinear."""
    col = (position[:, 0] - MARKINGS_AREA[0]) * MARKINGS_SCALE - 0.5
    row = (MARKINGS_AREA[1] - position[:, 1]) * MARKINGS_SCALE - 0.5
    return sample_picture(markings, row, col)


def sample_picture(markings, row, col):
    height, width = markings.shape[:2]
    c0 = np.clip(np.floor(col).astype(np.int64), 0, width - 2)
    r0 = np.clip(np.floor(row).astype(np.int64), 0, height - 2)
    fc = np.clip(col - c0, 0.0, 1.0)[:, None]
    fr = np.clip(row - r0, 0.0, 1.0)[:, None]
    top = markings[r0, c0] * (1.0 - fc) + markings[r0, c0 + 1] * fc
    bottom = markings[r0 + 1, c0] * (1.0 - fc) + markings[r0 + 1, c0 + 1] * fc
    inside = ((col >= 0) & (col < width - 1) & (row >= 0) & (row < height - 1))[:, None]
    return np.where(inside, top * (1.0 - fr) + bottom * fr, 0.0)


def cover_height(pos, cover):
    """How high each texel of the cover lies on it, 0 at its foot and 1 at its top, from the texels round it along
    its length."""
    bins = np.clip(((pos[:, 0] + 0.54) / 0.005).astype(np.int64), 0, 215)
    top = np.full(216, 0.0, np.float32)
    foot = np.full(216, 1.0, np.float32)
    np.maximum.at(top, bins[cover], pos[cover, 2])
    np.minimum.at(foot, bins[cover], pos[cover, 2])
    return np.clip((pos[:, 2] - foot[bins]) / np.maximum(top[bins] - foot[bins], 1e-4), 0.0, 1.0)


def compose(baked, markings, side_markings=None):
    """The finish's layers over the atlas, from the bake (H×W arrays, or H×W×3 for color, position and normal):
    tone and heat (RGB multipliers of the base color), black, gloss shift, stencil (metallic and gloss under it),
    the share of the light edges to keep, and the finish map's four channels."""
    size = baked["paint"].shape[:2]
    facing = baked["normal"][:, :, :3].astype(np.float32) * 2.0 - 1.0
    on = np.abs(np.linalg.norm(facing, axis=2) - 1.0) < 0.05
    surface = np.clip((baked["surface"].astype(np.float32) * SURFACE_COUNT).astype(np.int64), 0, SURFACE_COUNT - 1)
    rows, cols = np.nonzero(on)
    pos = baked["position"][rows, cols, :3].astype(np.float32)
    nrm = facing[rows, cols]
    nrm /= np.linalg.norm(nrm, axis=1, keepdims=True)
    kind = surface[rows, cols]
    paint = baked["paint"][rows, cols].astype(np.float32)
    occlusion = (baked["occlusion"][rows, cols] * baked["contact"][rows, cols]).astype(np.float32)
    edge = np.clip(baked["edge_distance"][rows, cols].astype(np.float32) / WEAR_REACH, 0.0, 1.0)
    worn = np.isin(kind, WORN)
    metal = worn & (kind != PAINT)
    # The screw heads the hull's shader draws: how far each upward texel lies from the nearest one's centre.
    screw = np.full(len(pos), panel_lines.SCREW_RANGE, np.float64)
    facing_up = nrm[:, 2] >= PANEL_FACING
    screw[facing_up] = panel_lines.screw_distance_at(pos[facing_up, :2])
    up = np.clip(nrm[:, 2], 0.0, 1.0)

    # The paint's tone, as the concept paints it: each panel a shade of its own, as panels painted and touched up
    # at different times are, and uneven within it, lighter where it faces up, toward the light it has stood in.
    # One even blue over the whole hull reads as a toy's.
    tone = np.ones(len(pos), np.float32)
    broad = smoothstep(0.30, 0.70, fbm(pos, 3.5, 11, 2))
    fine = fbm(pos, 16.0, 23, 2)
    paint_up = (kind == PAINT) & (nrm[:, 2] >= PANEL_FACING)
    on_line = np.zeros(len(pos), bool)
    on_line[paint_up] = panel_lines.distance_at(pos[paint_up, :2]) < PANEL_WALL
    panel = panels(pos, nrm, paint_up, on_line)
    shade = np.where(panel >= 0, hash01(np.maximum(panel, 0), 125), 0.5)
    # The paint's base color is white, so its tone only darkens: it stays at or below 1.
    paint_tone = 0.80 + 0.18 * (shade - 0.5) + 0.14 * (broad - 0.5) + 0.06 * (fine - 0.5) + 0.03 * up
    # The blue body, one piece from tail to nose, so no panel of it takes a shade of its own: its top lightest and its
    # sides deeper, each side lighter toward its upper edge, uneven in long brushed streaks, and the strip under the
    # low seam (panel_lines.SIDE_LINES) a plate of its own, a little lighter.
    cover = (kind == PAINT) & (pos[:, 0] > COVER_REACH[0]) & (np.abs(pos[:, 1]) < COVER_REACH[1])
    cover &= pos[:, 2] > COVER_REACH[2]
    side = cover * smoothstep(0.55, 0.85, np.abs(nrm[:, 1])).astype(np.float32)
    beside = cover & (np.abs(nrm[:, 1]) >= SIDE_MARKINGS_FACING)
    screw[beside] = panel_lines.screw_distance_at(pos[beside][:, (0, 2)], centres=panel_lines.SIDE_SCREWS)
    height = np.zeros(len(pos), np.float32)
    height[cover] = cover_height(pos[cover], np.ones(int(cover.sum()), bool))
    seam = panel_lines.SIDE_LINES[0]
    below = np.interp(pos[:, 0], [x for x, _ in seam], [z for _, z in seam]) - pos[:, 2]
    under = side * (below > 0.0)
    streaks = fbm(pos, (5.0, 150.0, 150.0), 131, 2)
    cover_tone = COVER_TOP + 0.10 * (broad - 0.5) + 0.05 * (fine - 0.5) + 0.05 * (streaks - 0.5)
    side_tone = COVER_SIDE + 0.12 * (height - 0.5) + 0.16 * (broad - 0.5) + 0.07 * (fine - 0.5) + 0.12 * (streaks - 0.5)
    cover_tone += (side_tone + 0.05 * under - cover_tone) * side
    paint_tone = np.where(cover, cover_tone, paint_tone)
    # The bare metal, as the concept paints its frame: worked gunmetal, uneven in broad patches, brushed in fine
    # streaks along the length, and stained a warm brown here and there where heat and dirt have dulled it. Even
    # in tone, it reads as grey plastic.
    brushed = fbm(pos, (3.0, 180.0, 180.0), 31, 2)
    patches = smoothstep(0.30, 0.70, fbm(pos, 7.0, 37, 2))
    metal_tone = 0.62 + 0.50 * patches + 0.30 * (brushed - 0.5)
    tone = np.where(kind == PAINT, paint_tone, np.where(metal, metal_tone, 1.0))
    stain = smoothstep(0.45, 0.80, fbm(pos, 16.0, 107, 3)) * metal
    warm = np.array([1.14, 0.95, 0.74], np.float32)

    # Heat round the engine: the housing's metal tempered from straw and bronze to blue and purple the nearer the
    # bell, as hot steel colors (the collar and the bell take bands of their own, below).
    radius = np.linalg.norm(pos[:, 1:3], axis=1)
    heat = smoothstep(ENGINE_FRONT + 0.035, ENGINE_FRONT - 0.07, pos[:, 0]) * (1.0 - smoothstep(0.045, 0.085, radius))
    heat *= metal & (kind != HEAT_RIM)
    heat *= 0.75 + 0.5 * fbm(pos, 30.0, 41, 2)
    straw = np.array([1.18, 1.0, 0.78], np.float32)
    temper = np.array([0.88, 0.80, 1.20], np.float32)
    tint = np.where((heat > 0.55)[:, None], straw + (temper - straw) * smoothstep(0.55, 1.0, heat)[:, None],
                    1.0 + (straw - 1.0) * smoothstep(0.0, 0.55, heat)[:, None])
    tint = np.where((heat > 0.0)[:, None], tint, 1.0)
    # The gunmetal's own grey leans blue, which space's blue light deepens: warmed toward the concept's neutral,
    # worked steel, then the stains warmer still.
    steel = np.array([1.08, 1.0, 0.88], np.float32)
    tint = tint * np.where(metal[:, None], steel, 1.0) * (1.0 + (warm - 1.0) * stain[:, None])

    # The collar and the bell's outside tempered in bands as the concept paints them: dark bronze at the collar's
    # front, copper over it, then purple and blue down the bell toward the rim, the lip itself darker bronze. Their
    # own colors, not a tint, as their metal is too dark for a tint to show; uneven, so the bands are never rings
    # drawn with a compass.
    along = np.clip((ENGINE_FRONT - pos[:, 0]) / (ENGINE_FRONT - BELL_RIM), 0.0, 1.0)
    along = np.clip(along + 0.12 * (fbm(pos, 70.0, 43, 2) - 0.5), 0.0, 1.0)
    outward = np.sum(nrm[:, 1:3] * pos[:, 1:3], axis=1) / np.maximum(radius, 1e-6) > 0.2
    # Within the collar's radius (0.070), so the clamps and the hull's housing beside the engine keep their metal.
    bell = (pos[:, 0] < ENGINE_FRONT) & (radius > 0.050) & (radius < 0.0712) & outward
    bell &= np.isin(kind, (HEAT_RIM, GRAPHITE, GUNMETAL))
    temper = np.empty((len(pos), 3), np.float32)
    for channel in range(3):
        temper[:, channel] = np.interp(along, TEMPER_AT, [stop[channel] for stop in TEMPER])
    # Turned and brushed round the axis, so the bands carry fine rings of their own; the collar's steel showing
    # through them, a little, in patches.
    turned = value_noise(pos, (300.0, 10.0, 10.0), 117)
    temper *= (0.85 + 0.75 * turned)[:, None]
    tempered = np.where(bell, np.where(kind == HEAT_RIM, 0.9, 0.45 + 0.25 * fbm(pos, 25.0, 119, 2)), 0.0)
    tempered = tempered.astype(np.float32)

    # The gloss: a little unevenness everywhere, so no surface has one even sheen; on the bare metal more, its
    # brushing catching the light in streaks.
    gloss = (0.10 * (fbm(pos, 9.0, 47, 2) - 0.5) + 0.04 * (fine - 0.5)) * worn
    gloss += (0.12 * (patches - 0.5) + 0.16 * (brushed - 0.5)) * metal

    # Wear: paint chipped along the exposed edges down to bare metal, in broken runs of chips rather than a line,
    # more on the leading edges and on some stretches than others, so most of an edge keeps its paint; on the
    # bare metal, the same chips rubbed bright. Plus a few scuffs on the open panels. A line of wear along every
    # edge reads as an outline drawn round each part, the look of a cheap model.
    close = (1.0 - edge) ** 2.0
    leading = 0.8 + 0.4 * np.clip(nrm[:, 0], 0.0, 1.0)
    amount = smoothstep(0.28, 0.68, fbm(pos, 9.0, 53, 2)) * leading
    chips = fbm(pos, 230.0, 59, 3)
    runs = smoothstep(0.36, 0.56, fbm(pos, 45.0, 57, 2))
    wear = smoothstep(0.54, 0.60, close * amount * runs + 0.55 * (chips - 0.5))
    # Scuffs and fine scratches over the open paint, the scratches along the airflow, in patches: the paint
    # rubbed lighter and duller, not bared. Bared to bright metal, lines this thin catch the light as white
    # specks that flicker as the Dart moves.
    scuffs = smoothstep(0.74, 0.80, fbm(pos, 70.0, 61, 3)) * smoothstep(0.62, 0.78, fbm(pos, 5.0, 67, 2)) * up
    scratches = smoothstep(0.78, 0.84, value_noise(pos, (30.0, 420.0, 420.0), 91)) * smoothstep(0.45, 0.75,
                                                                                                fbm(pos, 6.0, 93, 2))
    rubbed = np.maximum(0.8 * scuffs, 0.6 * scratches * up) * (kind == PAINT)
    # The bare metal's own edges polished bright by handling, in a thin line broken here and there, as the
    # concept's armour shows them (on metal a line reads as polish, not as an outline drawn round a painted
    # part), and scratches crossing its faces every way.
    polish = smoothstep(0.85, 0.98, 1.0 - edge) * smoothstep(0.45, 0.65, fbm(pos, 40.0, 109, 2))
    across = np.maximum(value_noise(pos, (420.0, 30.0, 420.0), 111), value_noise(pos, (30.0, 420.0, 420.0), 113))
    metal_scratches = smoothstep(0.80, 0.86, across) * smoothstep(0.40, 0.70, fbm(pos, 7.0, 115, 2))
    wear = np.maximum(wear, 0.7 * polish * metal)
    wear *= worn
    # Fewer on the blue body, whose worn edges are pale paint (below) rather than bare metal.
    wear = np.where(cover, COVER_BARE * wear, wear)
    # Rubbed and scratched: lighter in tone, duller in gloss.
    rubbed = np.maximum(rubbed, 0.5 * metal_scratches * metal)
    tone = np.where(kind == PAINT, np.minimum(tone + 0.16 * rubbed, 1.0), tone * (1.0 + 0.35 * rubbed))
    gloss -= 0.12 * rubbed

    # The light edges: all of them on the bare metal; on the paint worn pale, most along the blue body, whose edges
    # stand proud where hands, hoses and grit reach them. A thin line, stronger on some stretches than others, with
    # chips broken out of it here and there, as the finish concept draws it: even, it would outline the body.
    line = COVER_EDGE * (0.12 + 0.88 * smoothstep(0.36, 0.66, fbm(pos, (26.0, 40.0, 40.0), 137, 3)))
    # The chips are specks a millimetre or three across, crowded at the edge on some stretches and rare two or three
    # millimetres from it: grown together, they read as a pale band.
    crowded = smoothstep(0.36, 0.60, fbm(pos, 20.0, 139, 2))
    sparse = 0.73 - 0.19 * crowded + 0.10 * edge * (WEAR_REACH / 0.001)
    chipped = smoothstep(sparse, sparse + 0.05, fbm(pos, 280.0, 149, 2))
    line *= 1.0 - smoothstep(COVER_EDGE_WIDTH[0], COVER_EDGE_WIDTH[1], edge * WEAR_REACH)
    # Fainter along the foot, which stands under the body's side and is touched less; there, against the dark gap
    # beneath, full chips read as white specks.
    foot = side * (1.0 - smoothstep(0.10, 0.45, height))
    line *= 1.0 - 0.5 * foot
    edge_share = np.where(cover, line, np.where(kind == PAINT, PLATE_EDGE, 1.0)).astype(np.float32)
    edge_chips = (chipped * cover * (0.9 - 0.6 * foot)).astype(np.float32)

    # Grime: dirt gathered in the recesses and along the foot of every step, uneven; faint streaks running back
    # over the top faces from the nose; soot behind the engine's bell and round the muzzles.
    cavity = 1.0 - occlusion
    grime = smoothstep(0.05, 0.45, cavity) * (0.30 + 0.95 * fbm(pos, 24.0, 71, 3))
    streak = smoothstep(0.58, 0.88, value_noise(pos, (6.0, 150.0, 150.0), 73)) * fbm(pos, 5.0, 79, 2)
    grime += 0.45 * streak * smoothstep(0.3, 0.7, up)
    # Faint smudges over the open surfaces, where hands and tools have been: what keeps the paint from looking
    # factory new from the chase camera, where single chips and streaks are a pixel or two.
    grime += 0.22 * smoothstep(0.55, 0.85, fbm(pos, 12.0, 95, 3))
    # The bare metal's dirt in patches and spots of old dirt, as the concept's frame shows it, rather than even
    # in every recess: evenly dirty, it reads as one flat grey.
    blotches = smoothstep(0.30, 0.75, fbm(pos, 14.0, 101, 3))
    grime = np.where(metal, grime * (0.35 + 0.85 * blotches)
                     + 0.40 * smoothstep(0.72, 0.82, fbm(pos, 120.0, 103, 2)), grime)
    # Scorched round each positioning thruster's port, top and bottom, in rays as the concept shows them: its
    # jets' heat on the paint round the lip.
    for x, y, hole in PORTS:
        offset = pos[:, :2] - np.asarray((x, y), np.float32)
        distance = np.linalg.norm(offset, axis=1)
        heading = offset / np.maximum(distance, 1e-6)[:, None]
        rays = value_noise(np.stack([heading[:, 0] * 9.0, heading[:, 1] * 9.0, np.zeros_like(distance)], axis=1),
                           1.0, 121)
        reach = hole + 0.005 + 0.018 * rays
        scorch = (1.0 - smoothstep(hole + 0.001, reach, distance)) * (np.abs(nrm[:, 2]) > 0.5)
        grime += 0.85 * scorch * (kind == PAINT)
    # The spine thruster's soot run over the edge and down the sides beside it.
    for x, y, hole in PORTS:
        if y == 0.0:
            spill = np.exp(-((pos[:, 0] - x + 0.004) / (0.9 * hole)) ** 2) * smoothstep(0.35, 1.0, height)
            grime += 0.55 * spill * side * (0.4 + 1.2 * fbm(pos, (60.0, 25.0, 25.0), 151, 3))
    # Dirt washed down from the low seam on the body's sides and gathered along it, brown and patchy, and faint runs
    # down from the upper edge.
    grime += 0.42 * side * np.exp(-np.abs(below - 0.0012) / 0.0045) * smoothstep(0.35, 0.75, fbm(pos, 22.0, 157, 3))
    runs_down = smoothstep(0.62, 0.86, value_noise(pos, (170.0, 9.0, 9.0), 163))
    runs_down *= smoothstep(0.45, 0.70, fbm(pos, 7.0, 167, 2))
    grime += 0.28 * side * runs_down * (0.3 + 0.7 * height)
    # A little dirt worked in round each screw head, just past its dark ring.
    grime += 0.35 * (1.0 - smoothstep(SCREW_HEAD + 0.0003, SCREW_HEAD + 0.0015, screw)) * (screw > SCREW_HEAD) * worn
    soot = smoothstep(ENGINE_FRONT + 0.02, ENGINE_FRONT - 0.09, pos[:, 0]) * (1.0 - smoothstep(0.04, 0.10, radius))
    # Not over the collar and the bell's tempered steel, which the concept keeps bright.
    grime += 0.55 * soot * (0.6 + 0.6 * fbm(pos, 40.0, 83, 2)) * (1.0 - bell)
    for muzzle in MUZZLES:
        distance = np.linalg.norm(pos - np.asarray(muzzle, np.float32), axis=1)
        grime += 0.9 * np.exp(-distance / 0.007) * (pos[:, 0] < muzzle[0] + 0.002)
    # The collar and the bell's tempered steel kept nearly clean, as the concept shows it: dirty, its bands are lost.
    grime = np.clip(grime, 0.0, 1.0) * worn * (1.0 - 0.75 * tempered)

    # The stencils, projected from above.
    stencil = np.zeros((len(pos), 3), np.float32)
    marked = np.isin(kind, MARKED) & (nrm[:, 2] >= MARKINGS_FACING)
    if markings is not None and marked.any():
        stencil[marked] = sample_markings(markings, pos[marked])
    if side_markings is not None and beside.any():
        stencil[beside] = sample_side_markings(side_markings, pos[beside])
    light = stencil[:, 0] * (0.86 + 0.14 * fbm(pos, 110.0, 89, 2))
    yellow, black = stencil[:, 1], stencil[:, 2]
    painted = np.clip(light + yellow + black, 0.0, 1.0)

    def full(values, fill):
        out = np.full(size + values.shape[1:], fill, np.float32)
        out[rows, cols] = values
        return out

    return {
        "tone": full((tone[:, None] * tint) * (1.0 - 0.94 * black)[:, None], 1.0),
        "temper": full(temper, 0.0),
        "tempered": full(tempered, 0.0),
        "gloss": full(gloss, 0.0),
        "stencil": full(painted, 0.0),
        "edge_share": full(edge_share, 1.0),
        "edge_chips": full(edge_chips, 0.0),
        "finish": np.stack([full(wear, 0.0), full(grime, 0.0), full(light, 0.0), full(yellow, 0.0)], axis=2),
    }


STENCIL_SMOOTHNESS = 0.30    # stencil paint is matte


def textures(arrays, markings, side_markings=None):
    """The three maps the Dart look's hull material reads, as linear arrays (rows from the top), from the bake's
    arrays (H×W×4 or H×W) and the markings pictures (H×W×3 in 0..1, or None)."""
    baked = {name: (array if array.ndim == 2 or name in ("color", "normal", "position")
                    else array[:, :, 0]) for name, array in arrays.items()}
    layers = compose(baked, markings, side_markings)
    size = baked["paint"].shape[:2]
    base = np.ones(size + (4,), np.float32)
    base[:, :, :3] = baked["color"][:, :, :3] * layers["tone"]
    tempered = layers["tempered"][:, :, None]
    base[:, :, :3] += (layers["temper"] - base[:, :, :3]) * tempered
    base[:, :, 3] = baked["paint"]
    mask = np.zeros(size + (4,), np.float32)
    stencil = layers["stencil"]
    # The tempered steel's bands are a film of oxide on the metal: less of a mirror than the bare steel, so in
    # space, with little round to reflect, the light shows their colors rather than the dark it reflects.
    mask[:, :, 0] = baked["metallic"] * (1.0 - stencil) * (1.0 - 0.6 * layers["tempered"])
    mask[:, :, 1] = baked["occlusion"] * baked["contact"]
    mask[:, :, 2] = np.maximum(baked["edge_light"] * layers["edge_share"], layers["edge_chips"])
    smoothness = np.clip(1.0 - baked["roughness"] + layers["gloss"], 0.0, 1.0)
    mask[:, :, 3] = smoothness + (STENCIL_SMOOTHNESS - smoothness) * stencil
    return {"BaseColor": base, "Mask": mask, "Finish": layers["finish"].copy()}


def encode_srgb(rgb):
    rgb = np.clip(rgb, 0.0, 1.0)
    return np.where(rgb <= 0.0031308, rgb * 12.92, 1.055 * np.power(rgb, 1.0 / 2.4) - 0.055)


def main():
    from PIL import Image
    cache, out = sys.argv[1], sys.argv[2]
    baked = dict(np.load(cache))
    here = os.path.dirname(os.path.abspath(__file__))
    markings, side_markings = (np.asarray(Image.open(os.path.join(here, name)).convert("RGB"), np.float32) / 255.0
                               for name in ("markings.png", "markings-sides.png"))
    maps = textures(baked, markings, side_markings)
    os.makedirs(out, exist_ok=True)
    for name, array in maps.items():
        array = array.copy()
        if name == "BaseColor":
            array[:, :, :3] = encode_srgb(array[:, :, :3])
        pixels = np.clip(np.round(array * 255.0), 0, 255).astype(np.uint8)
        Image.fromarray(pixels, "RGBA").save(os.path.join(out, "Dart" + name + ".png"))
        print("wrote", name)


if __name__ == "__main__":
    main()
