"""The kit the base of operations is built from: a few ways to make a solid, each with everything a game needs of it.

Every part is made of patches: a sheet of points with their normals, laid out flat. The kit knows the layout as it makes
the shape, so nothing is unwrapped afterwards:

- edges are rounded by a narrow chamfer whose points keep the normals of the flat faces beside it, so faces read flat
  and every edge catches the light;
- the first texture coordinates are in units, for the tiling surfaces (surfaces.py), or run along a strip of trim;
- the second ones place every patch in one map per model, for its baked light (bake.py);
- a vertex color says which color, surface and tint a part has, so a whole model is one material.

The names of colors here are those of HomeBaseHull.shader. Blender's axes: X right, Y away from the camera, Z up.
"""

import contextlib
import math
import os
import random

import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon

from surfaces import SURFACES, TILE, TRIMS

# The colors of the hull, in the shader's order.
COLORS = ["Armor", "Light", "Dark", "Steel", "Deck", "Yellow", "Paint", "Copper", "Window", "Accent", "Lamp", "Amber", "Squadron"]
GLOWING = ("Window", "Accent", "Lamp", "Amber")


class Look:
    """What a part is made of: a color, a surface or a strip of trim, and how it lies on the part."""

    def __init__(self, color, surface="Plain", scale=1.0, wear=0.5, tint=0.10, turned=False):
        self.color = COLORS.index(color)
        self.trim = TRIMS.get(surface)
        self.surface = SURFACES.index("Trim" if self.trim else surface)
        self.scale = scale    # how much larger than life the surface lies on it
        self.wear = wear
        self.tint = tint      # how far parts of this look differ in shade
        self.turned = turned  # the surface lies across the part instead of along it


ARMOR = Look("Armor", "Plating", 1.0, 0.55)
ARMOR_SMALL = Look("Armor", "Plating", 0.6, 0.6)
LIGHT = Look("Light", "Plating", 0.8, 0.6)
PLAIN = Look("Armor", "Plain", 1.0, 0.6)
PLAIN_LIGHT = Look("Light", "Plain", 1.0, 0.7)
DARK = Look("Dark", "Plain", 1.0, 0.45)
DARK_PLATES = Look("Dark", "Plating", 0.7, 0.45)
WORKS = Look("Dark", "Machinery", 1.0, 0.5, 0.2)
WORKS_SMALL = Look("Dark", "Machinery", 0.5, 0.5, 0.2)
STEEL = Look("Steel", "Plain", 1.0, 0.8)
DECK = Look("Deck", "Deck", 1.0, 0.45)
DECK_SMALL = Look("Deck", "Deck", 0.6, 0.45)
RIBBED = Look("Armor", "Ribbed", 0.7, 0.6, 0.2)
YELLOW = Look("Yellow", "Plain", 0.7, 0.9)
YELLOW_HAZARD = Look("Yellow", "Hazard", 1.0, 0.9)
PAINT = Look("Paint", "Plain", 1.0, 1.0)
COPPER = Look("Copper", "Plain", 1.0, 0.5)
SQUADRON = Look("Squadron", "Plain", 1.0, 0.8, 0.03)  # the player's blue, as on the Darts
EDGE = Look("Light", "Plain", 1.0, 1.0, 0.02)  # the worn bevel along a large form, which catches the light
WINDOW = Look("Window")
ACCENT = Look("Accent")
LAMP = Look("Lamp")
AMBER = Look("Amber")


# The squadron's emblem, as painted on its Darts (Art/Darts/make_markings.py): one half of it, 1 wide and 0.69 tall.
EMBLEM = [[(0.0, 1.0), (0.0, 0.66), (0.125, 0.20), (0.21, 0.20)], [(0.0, 0.44), (0.0, 0.0), (0.085, 0.24)],
          [(0.215, 0.44), (0.255, 0.30), (0.90, 0.70), (1.0, 0.92)], [(0.275, 0.24), (0.315, 0.10), (0.71, 0.36), (0.80, 0.56)]]
EMBLEM_HEIGHT = 1 / 2.9  # for a width of 1
FONT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Squadra", "Visuals", "Fonts", "Sora-Bold.ttf")


def trim(name, color="Armor", wear=0.5):
    return Look(color, name, 1.0, wear, 0.08)


# ---------------------------------------------------------------------------------- outlines


class Strip:
    """A run of points across a part that share a look: their places, normals and distance along the outline."""

    def __init__(self, points, normals, look):
        self.points = np.array(points, float)
        self.normals = np.array(normals, float)
        self.look = look
        steps = np.linalg.norm(np.diff(self.points, axis=0), axis=1)
        self.along = np.concatenate([[0.0], np.cumsum(steps)])


def outward(d):
    return np.array([d[1], -d[0]])


def outline(corners, looks, chamfer=0.01, closed=True):
    """An outline of straight runs with its corners cut off, each cut keeping the normals of the runs beside it.

    <corners> run anticlockwise round what is solid; <looks> is one look, or one for each run (None leaves it open).
    Returns its strips, and for every point which corner it belongs to."""
    corners = [np.array(c, float) for c in corners]
    count = len(corners) if closed else len(corners) - 1
    if not isinstance(looks, (list, tuple)):
        looks = [looks] * count
    runs = []
    for i in range(count):
        a, b = corners[i], corners[(i + 1) % len(corners)]
        length = np.linalg.norm(b - a)
        d = (b - a) / max(length, 1e-9)
        c = min(chamfer, length * 0.32)
        start = c if closed or i > 0 else 0.0
        end = c if closed or i < count - 1 else 0.0
        runs.append((a + d * start, b - d * end, outward(d), looks[i], i))
    strips = []
    k = 0
    while k < count:
        look = runs[k][3]
        points, normals, owners = [], [], []
        while k < count and runs[k][3] is look:
            a, b, n, _, i = runs[k]
            points += [a, b]
            normals += [n, n]
            owners += [i, (i + 1) % len(corners)]
            k += 1
        # The chamfer to the next run belongs to this strip.
        if (closed or k < count) and runs[k % count][3] is not None:
            a, _, n, _, i = runs[k % count]
            points.append(a)
            normals.append(n)
            owners.append(i)
        if look is not None and len(points) > 1:
            strip = Strip(points, normals, look)
            strip.owners = owners
            strips.append(strip)
    return strips


def circle_outline(radius, sides, look, turn=0.0, a0=0.0, a1=2 * math.pi):
    angles = turn + a0 + (a1 - a0) * np.arange(sides + 1) / sides
    normals = np.stack([np.cos(angles), np.sin(angles)], 1)
    return Strip(normals * radius, normals, look)


def polygon(radius, sides, turn=0.0):
    return [(radius * math.cos(turn + 2 * math.pi * i / sides), radius * math.sin(turn + 2 * math.pi * i / sides))
            for i in range(sides)]


def rectangle(width, depth, cut=0.0):
    w, d = width / 2, depth / 2
    if cut <= 0:
        return [(-w, -d), (w, -d), (w, d), (-w, d)]
    return [(-w + cut, -d), (w - cut, -d), (w, -d + cut), (w, d - cut), (w - cut, d), (-w + cut, d), (-w, d - cut), (-w, -d + cut)]


# ---------------------------------------------------------------------------------- the part


class Lamp:
    """A light that is only baked: its light lies in the model's map."""

    def __init__(self, point, power, kind, size, toward):
        self.point, self.power, self.kind, self.size, self.toward = point, power, kind, size, toward


class Part:
    """One object of a model. Large forms go into its body, which can be pointed at and outlined; small ones, inside
    <with part.detail():>, into a second object that is only seen."""

    def __init__(self, name, seed=1):
        self.name = name
        self.rng = random.Random(seed)
        self.patches = {"": [], ".Detail": []}
        self.layer = ""
        self.lamps = []
        self.matrix = Matrix()
        self.weight = 1.0  # the share of the light map a unit of these parts gets
        self.tint = None
        self.home = (0, 0, 0)  # where the object stands in its model
        self.hairs = 0
        self.trusses = 0

    @contextlib.contextmanager
    def detail(self, weight=0.6):
        before = self.layer, self.weight
        self.layer, self.weight = ".Detail", weight
        yield
        self.layer, self.weight = before

    @contextlib.contextmanager
    def at(self, place, yaw=0.0, matrix=None):
        """Builds what follows from another origin, turned round the vertical by <yaw>."""
        before = self.matrix
        self.matrix = before @ (matrix if matrix is not None else Matrix.Translation(Vector(place)) @ Matrix.Rotation(yaw, 4, "Z"))
        yield
        self.matrix = before

    @contextlib.contextmanager
    def on_wall(self, place, facing):
        """Builds what follows on a wall: X along it to the right as seen from outside, Y up it, Z out of it."""
        out = Vector(facing).normalized()
        right = Vector((0, 0, 1)).cross(out)
        right = right.normalized() if right.length > 1e-6 else Vector((1, 0, 0))
        up = out.cross(right)
        m = Matrix((right, up, out)).transposed().to_4x4()
        m.translation = Vector(place)
        with self.at(None, matrix=m):
            yield

    def hair(self):
        """A hair's breadth, another one each time. Added to the height of what is strewn about or painted across other
        paint, it keeps two faces from lying in one plane, where they would flicker."""
        self.hairs = self.hairs % 23 + 1
        return self.hairs * 0.0005

    # ------------------------------------------------------------------ patches

    def patch(self, points, normals, uv, faces, look, size):
        """<uv> in units along the patch, from 0,0 to <size>."""
        m = np.array(self.matrix)
        points = np.asarray(points, float) @ m[:3, :3].T + m[:3, 3]
        normals = np.asarray(normals, float) @ m[:3, :3].T
        normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)
        if look.trim:
            low, height = look.trim
            tall = max(size[1], 1e-6)
            tiled = np.stack([uv[:, 0] * height / tall + self.rng.randrange(8) * 0.25, low + uv[:, 1] / tall * height], 1)
        else:
            flat = uv[:, ::-1] if look.turned else uv
            tiled = flat / look.scale + (self.rng.randrange(16) * 0.125, self.rng.randrange(16) * 0.125)
        tint = self.tint if self.tint is not None else self.rng.uniform(-1, 1)
        color = ((look.color * 8 + 4) / 255.0, (look.surface * 16 + 8) / 255.0,
                 min(max(0.5 + tint * look.tint, 0), 1), look.wear)
        self.patches[self.layer].append((points, normals, tiled / TILE, uv, faces, color, (max(size[0], 1e-4), max(size[1], 1e-4)), self.weight))

    def grid(self, points, normals, u, v, look):
        """A sheet of points, rows along <u> and columns along <v>."""
        n, m = points.shape[:2]
        uu = np.broadcast_to(np.asarray(u, float).reshape(n, -1), (n, m))
        vv = np.broadcast_to(np.asarray(v, float).reshape(1, m) if np.ndim(v) == 1 else v, (n, m))
        uv = np.stack([uu - uu.min(), vv - vv.min()], -1).reshape(-1, 2)
        i = np.arange(n * m).reshape(n, m)
        faces = np.stack([i[:-1, :-1], i[1:, :-1], i[1:, 1:], i[:-1, 1:]], -1).reshape(-1, 4)
        self.patch(points.reshape(-1, 3), normals.reshape(-1, 3), uv, faces, look, uv.max(0))

    def cap(self, points, normal, look, axis=None):
        """A flat face with any outline."""
        points = np.asarray(points, float)
        n = np.array(Vector(normal).normalized())
        right = np.array(axis, float) if axis is not None else (np.array([1.0, 0, 0]) if abs(n[2]) > 0.5 else np.cross([0, 0, 1.0], n))
        right = right - n * right.dot(n)
        right /= np.linalg.norm(right)
        up = np.cross(n, right)
        uv = np.stack([points @ right, points @ up], 1)
        low = uv.min(0)
        size = uv.max(0) - low
        flat = [Vector((a, b, 0)) for a, b in uv]
        faces = np.array(tessellate_polygon([flat]))
        self.patch(points, np.tile(n, (len(points), 1)), uv - low, faces, look, size)

    # ------------------------------------------------------------------ paint

    # Markings are flat shapes a hair above the armor, in the plane of the current origin (on_wall), never a texture.

    def emblem(self, x, y, width, look):
        """The squadron's emblem round a middle."""
        height = width * EMBLEM_HEIGHT
        for sign in (-1, 1):
            for shape in EMBLEM:
                self.cap([(x + sign * u * width / 2, y + (v - 0.5) * height, 0) for u, v in shape], (0, 0, 1), look, (1, 0, 0))

    def lettering(self, text, x, y, height, look):
        """A line of text in the game's own typeface round a middle, its capitals <height> tall."""
        curve = bpy.data.curves.new("Lettering", "FONT")
        curve.font = bpy.data.fonts.load(FONT, check_existing=True)
        curve.body, curve.size, curve.resolution_u = text, height / 0.72, 2
        written = bpy.data.objects.new("Lettering", curve)
        mesh = bpy.data.meshes.new_from_object(written)
        mesh.calc_loop_triangles()
        points = np.array([v.co for v in mesh.vertices])
        faces = np.array([t.vertices for t in mesh.loop_triangles])
        low, high = points.min(0), points.max(0)
        bpy.data.objects.remove(written)
        bpy.data.curves.remove(curve)
        bpy.data.meshes.remove(mesh)
        flat = points[:, :2] - low[:2]
        self.patch(points - (low + high) / 2 + (x, y, 0), np.tile((0.0, 0.0, 1.0), (len(points), 1)), flat, faces, look, flat.max(0))

    # ------------------------------------------------------------------ solids

    def sweep(self, frames, strips, ends=False, tile_round=None):
        """Draws an outline along a way. A frame is its point, the directions the outline's x and y lie in there, how far
        along the way it is, and how wide and tall the outline is there."""
        origin = np.array([f[0] for f in frames], float)
        side = np.array([f[1] for f in frames], float)
        up = np.array([f[2] for f in frames], float)
        along = np.array([f[3] for f in frames], float)
        scale = np.array([f[4] if len(f) > 4 else (1.0, 1.0) for f in frames], float)
        for strip in strips:
            x, y = strip.points[:, 0], strip.points[:, 1]
            points = (origin[:, None] + side[:, None] * (x[None, :, None] * scale[:, None, None, 0])
                      + up[:, None] * (y[None, :, None] * scale[:, None, None, 1]))
            normals = side[:, None] * strip.normals[None, :, None, 0] + up[:, None] * strip.normals[None, :, None, 1]
            self.grid(points, np.broadcast_to(normals, points.shape).copy(), along, strip.along * scale.mean(), strip.look)
        if ends:
            look = ends if isinstance(ends, Look) else strips[0].look
            for k, sign in ((0, -1), (-1, 1)):
                loop = [origin[k] + side[k] * (p[0] * scale[k, 0]) + up[k] * (p[1] * scale[k, 1])
                        for strip in strips for p in (strip.points[:-1] if len(strips) > 1 or np.allclose(strip.points[0], strip.points[-1]) else strip.points)]
                ahead = origin[1] - origin[0] if k == 0 else origin[-1] - origin[-2]
                self.cap(loop, Vector(ahead) * sign, look)

    def revolve(self, corners, looks, a0, a1, steps, chamfer=0.01, closed=True, centre=(0, 0, 0), ends=None):
        """An outline of (radius, height) turned round the vertical, from one angle to another; <ends> closes both."""
        if ends is not None:
            for a, sign in ((a0, 1), (a1, -1)):
                c, s = math.cos(a), math.sin(a)
                self.cap([(centre[0] + r * c, centre[1] + r * s, centre[2] + z) for r, z in corners], (s * sign, -c * sign, 0), ends)
        for strip in outline(corners, looks, chamfer, closed):
            angles = np.linspace(a0, a1, steps + 1)
            c, s = np.cos(angles)[:, None], np.sin(angles)[:, None]
            r, z = strip.points[:, 0][None], strip.points[:, 1][None]
            points = np.stack([centre[0] + r * c, centre[1] + r * s, np.broadcast_to(centre[2] + z, (steps + 1, r.shape[1]))], -1)
            nr, nz = strip.normals[:, 0][None], strip.normals[:, 1][None]
            normals = np.stack([nr * c, nr * s, np.broadcast_to(nz, (steps + 1, nr.shape[1]))], -1)
            middle = abs(float(strip.points[:, 0].mean()))
            # A whole number of tiles goes round, so that the pieces of a ring meet without a jump.
            length = max(round(2 * math.pi * middle / TILE), 1) * TILE if middle > 1.0 else 2 * math.pi * middle
            self.grid(points, normals, angles / (2 * math.pi) * length, strip.along, strip.look)

    def stack(self, ground, wall, looks, top=None, chamfer=0.008, corner=None, smooth=None):
        """Walls standing on an outline on the ground. <ground> is its corners, or (radius, sides) for a round one;
        <wall> runs from its foot up as (out from the outline, height). <top> closes it with a flat roof."""
        round_one = isinstance(ground, tuple) and np.isscalar(ground[0])
        if round_one:
            strip = circle_outline(ground[0], ground[1], None, smooth or 0.0)
            base, normals, mitre = strip.points, strip.normals, strip.normals
        else:
            corners = [np.array(c, float) for c in ground]
            strip = outline(corners, ARMOR, chamfer if corner is None else corner)[0]
            count = len(corners)
            mitres = []
            for i in range(count):
                before = outward(unit(corners[i] - corners[i - 1]))
                after = outward(unit(corners[(i + 1) % count] - corners[i]))
                mitres.append((before + after) / max(1 + before.dot(after), 0.2))
            base, normals = strip.points, strip.normals
            mitre = np.array([mitres[o] for o in strip.owners])
        round_way = strip.along
        for rise in outline(wall, looks, chamfer, False):
            out, z = rise.points[:, 0], rise.points[:, 1]
            flat = base[:, None] + mitre[:, None] * out[None, :, None]
            points = np.concatenate([flat, np.broadcast_to(z[None, :, None], (len(base), len(z), 1))], -1)
            nr, nz = rise.normals[:, 0], rise.normals[:, 1]
            level = normals[:, None] * nr[None, :, None]
            n = np.concatenate([level, np.broadcast_to(nz[None, :, None], (len(base), len(z), 1))], -1)
            self.grid(points, n, round_way, rise.along, rise.look)
        if top is not None:
            out, z = wall[-1]
            ring = (base + mitre * out)[:-1]
            self.cap(np.concatenate([ring, np.full((len(ring), 1), z)], 1), (0, 0, 1), top)

    def block(self, foot, size, look=ARMOR_SMALL, yaw=0.0, top=None, taper=0.0, chamfer=0.006, cut=0.0):
        """A box standing on <foot>: width, depth and height; its walls lean in by <taper> units, its corners may be cut."""
        w, d, h = size
        with self.at(foot, yaw):
            if self.layer and min(size) < 0.09 and cut <= 0:  # too small for its edges to be seen
                self.crate(w, d, h, look, top or look, taper)
                return
            c = min(chamfer, h * 0.3, max(min(w, d) / 2 - max(taper, 0), 0) * 0.5)
            self.stack(rectangle(w, d, cut), [(0, 0), (-taper, h - c), (-taper - c, h)], look, top or look, c, min(c, chamfer))

    def crate(self, w, d, h, look, top, taper=0.0):
        ring = rectangle(w, d)
        points, normals, u = [], [], []
        run = 0.0
        for i in range(4):
            a, b = ring[i], ring[(i + 1) % 4]
            n = outward(unit(np.subtract(b, a)))
            length = math.dist(a, b)
            for p, at in ((a, run), (b, run + length)):
                k = (1 - 2 * taper / w, 1 - 2 * taper / d)
                points.append([(p[0], p[1], 0), (p[0] * k[0], p[1] * k[1], h)])
                normals.append([(n[0], n[1], 0)] * 2)
                u.append(at)
            run += length
        p, n = np.array(points, float), np.array(normals, float)
        faces = np.array([(4 * i, 4 * i + 2, 4 * i + 3, 4 * i + 1) for i in range(4)])
        uv = np.stack([np.repeat(u, 2), np.tile([0.0, h], 8)], 1)
        self.patch(p.reshape(-1, 3), n.reshape(-1, 3), uv, faces, look, (run, h))
        self.cap(p[[0, 2, 4, 6], 1], (0, 0, 1), top)

    def crate_at(self, foot, size, look, top=None):
        """A box with plain edges, for what is too small for them to be seen."""
        with self.at(foot):
            self.crate(*size, look, top or look)

    def beam(self, a, b, width, height, look=STEEL, chamfer=0.0, ends=True, up=(0, 0, 1)):
        """A bar from <a> to <b>, its middle on the line."""
        a, b = Vector(a), Vector(b)
        way = (b - a).normalized()
        up = Vector(up) if abs(way.dot(Vector(up))) < 0.95 else Vector((0, 1, 0))
        side = way.cross(up).normalized()
        up = side.cross(way)
        length = (b - a).length
        if chamfer > 0:
            strips = outline(rectangle(width, height), look, chamfer)
        else:
            strips = outline(rectangle(width, height), look, 0.0)
        self.sweep([(a, side, up, 0.0), (b, side, up, length)], strips, ends)

    def pipe(self, points, radius, look=STEEL, sides=8, bend=0.06, ends=False):
        """A round pipe through points, its bends rounded."""
        points = [Vector(p) for p in points]
        way = [points[0]]
        for before, at, after in zip(points, points[1:], points[2:]):
            if bend <= 0:
                way.append(at)
                continue
            r = min(bend, (at - before).length * 0.45, (after - at).length * 0.45)
            p, q = at + (before - at).normalized() * r, at + (after - at).normalized() * r
            for t in (0.0, 0.25, 0.5, 0.75, 1.0):
                way.append(p.lerp(at, t).lerp(at.lerp(q, t), t))
        way.append(points[-1])
        frames = []
        run = 0.0
        ahead = (way[1] - way[0]).normalized()
        side = ahead.cross(Vector((0, 0, 1)) if abs(ahead.z) < 0.9 else Vector((0, 1, 0))).normalized()
        for i, p in enumerate(way):
            a = (way[min(i + 1, len(way) - 1)] - way[max(i - 1, 0)]).normalized()
            side = (side - a * side.dot(a)).normalized()
            if i:
                run += (p - way[i - 1]).length
            frames.append((p, side, side.cross(a), run))
        self.sweep(frames, [circle_outline(radius, sides, look)], ends)

    def drum(self, foot, radius, height, look=ARMOR_SMALL, sides=20, top=None, taper=0.0, chamfer=0.006):
        """A round block."""
        with self.at(foot):
            c = min(chamfer, height * 0.3)
            self.stack((radius, sides), [(0, 0), (-taper, height - c), (-taper - c, height)], look, top or look, c)

    def dome(self, centre, radius, look, rings=8, sides=24, low=0.0, high=math.pi / 2, squash=1.0):
        """A part of a ball between two heights, given as angles."""
        t = np.linspace(low, high, rings + 1)[None, :]
        a = np.linspace(0, 2 * math.pi, sides + 1)[:, None]
        n = np.stack([np.cos(t) * np.cos(a), np.cos(t) * np.sin(a), np.broadcast_to(np.sin(t), (sides + 1, rings + 1))], -1)
        points = n * radius * np.array([1, 1, squash]) + np.array(centre)
        normals = n * np.array([1, 1, 1 / squash])
        self.grid(points, normals, a[:, 0] * radius * 0.8, t[0] * radius, look)

    def hoop(self, centre, radius, corners, facing, looks, steps=64, a0=0.0, a1=2 * math.pi, chamfer=0.006):
        """An upright ring, or a part of one, whose axle points along <facing>. The outline is (out from the ring's
        middle line, along the axle)."""
        axle = Vector(facing).normalized()
        side = Vector((0, 0, 1)).cross(axle).normalized()
        up = axle.cross(side)
        m = Matrix((side, up, axle)).transposed().to_4x4()
        m.translation = Vector(centre)
        with self.at(None, matrix=m):
            self.revolve([(radius + x, y) for x, y in corners], looks, a0, a1, steps, chamfer, ends=PLAIN if a1 - a0 < 6.2 else None)

    def truss(self, a, b, width, look=STEEL, bar=0.16, brace=0.10, joints=True):
        """A square lattice girder: four rails, slanted braces, and plates where they meet."""
        a, b = Vector(a), Vector(b)
        way = (b - a).normalized()
        up = Vector((0, 0, 1)) if abs(way.z) < 0.9 else Vector((0, 1, 0))
        side = way.cross(up).normalized()
        up = side.cross(way)
        corners = [side * (x * width / 2) + up * (z * width / 2) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for corner in corners:
            self.beam(a + corner, b + corner, width * bar, width * bar, look)
        length = (b - a).length
        count = max(1, round(length / (width * 1.25)))
        # Slanted braces cross the straight ones, and girders meet: each a hair thinner than the other, so that none share a face.
        self.trusses = 1 - self.trusses
        straight = width * brace + self.trusses * 0.002
        slanted = straight - 0.004
        with self.detail(0.5):
            for k in range(count + 1):
                p = a + way * (length * k / count)
                for j in range(4):
                    self.beam(p + corners[j], p + corners[(j + 1) % 4], straight, straight, look, 0, False)
                if k == count:
                    break
                q = a + way * (length * (k + 1) / count)
                for j in range(4):
                    first, second = corners[j], corners[(j + 1) % 4]
                    if (k + j) % 2:
                        first, second = second, first
                    self.beam(p + first, q + second, slanted, slanted, look, 0, False)

    def rail(self, points, height=0.055, every=0.11, look=STEEL):
        """A handrail along points on a deck."""
        points = [Vector(p) for p in points]
        with self.detail(0.3):
            for a, b in zip(points, points[1:]):
                length = (b - a).length
                count = max(1, round(length / every))
                for k in range(count):
                    p = a.lerp(b, k / count)
                    self.beam(p, p + Vector((0, 0, height)), 0.006, 0.006, look, 0, False)
                for z in (height, height * 0.55):
                    lift = Vector((0, 0, z))
                    self.beam(a + lift, b + lift, 0.007, 0.007, look, 0, False)

    # ------------------------------------------------------------------ light

    def lamp(self, point, power=1.0, kind="Lamp", size=0.04, toward=(0, 0, -1)):
        """A light that falls on what is round it in the baked map: "Accent" in the place's color, "Lamp" in white."""
        at = self.matrix @ Vector(point)
        self.lamps.append(Lamp(at, power, kind, size, self.matrix.to_3x3() @ Vector(toward)))

    def glow(self, foot, size, look=LAMP, yaw=0.0):
        """A small glowing block."""
        with self.detail(0.2), self.at(foot, yaw):
            self.crate(*size, look, look)

    # ------------------------------------------------------------------ into Blender

    def objects(self, location=(0, 0, 0)):
        made = []
        for layer, patches in self.patches.items():
            if patches:
                made.append(to_object(self.name + layer, patches, location))
        return made


def crest_lamps(part, places, top, power):
    """Hooded lamps over a crest, since paint in the shade can't be read. They are built on the crest's wall (on_wall)."""
    for x in places:
        part.beam((x, top, 0.0), (x, top + 0.045, 0.115), 0.010, 0.010, STEEL, 0, False)
        part.block((x, top + 0.045, 0.105), (0.075, 0.020, 0.030), DARK)
        part.glow((x, top + 0.032, 0.108), (0.055, 0.006, 0.020), LAMP)
        part.lamp((x, top + 0.024, 0.120), power, "Lamp", 0.03, (0, -1, -0.62))


def mark(name, point, out=None, up=(0, 0, 1)):
    """An empty that marks a point the game reads. With <out> it is turned: its Y (Unity's forward) points that way, and its
    Z (Unity's up) as near to <up> as it can."""
    empty = bpy.data.objects.new(name, None)
    empty.location = point
    if out is not None:
        y = Vector(out).normalized()
        x = y.cross(Vector(up)).normalized()
        empty.rotation_mode = "QUATERNION"
        empty.rotation_quaternion = Matrix((x, y, x.cross(y))).transposed().to_quaternion()
    bpy.context.scene.collection.objects.link(empty)
    return empty


def unit(v):
    v = np.asarray(v, float)
    return v / max(np.linalg.norm(v), 1e-9)


def to_object(name, patches, location):
    """One mesh of patches. Where each lies in the light map is settled once the whole model is made (pack)."""
    points = np.concatenate([p[0] for p in patches])
    normals = np.concatenate([p[1] for p in patches])
    uv = np.concatenate([p[2] for p in patches])
    flat = np.concatenate([p[3] for p in patches])
    counts = np.array([len(p[0]) for p in patches])
    starts = np.concatenate([[0], np.cumsum(counts)[:-1]])
    colors = np.repeat(np.array([p[5] for p in patches]), counts, axis=0)
    owner = np.repeat(np.arange(len(patches)), counts)
    size = np.array([p[6] for p in patches])
    weight = np.array([p[7] for p in patches])

    corners, lengths = [], []
    for patch, start in zip(patches, starts):
        faces = np.asarray(patch[4]) + start
        # Its normals say which way a face looks; its points follow.
        a, b, c = points[faces[:, 0]], points[faces[:, 1]], points[faces[:, 2]]
        n = np.cross(b - a, c - a)
        if faces.shape[1] == 4:
            n += np.cross(c - a, points[faces[:, 3]] - a)
        wrong = (n * normals[faces].sum(1)).sum(1) < 0
        faces[wrong] = faces[wrong][:, ::-1]
        good = np.linalg.norm(n, axis=1) > 1e-12
        faces = faces[good]
        corners.append(faces.ravel())
        lengths.append(np.full(len(faces), faces.shape[1]))
    corners = np.concatenate(corners).astype(np.int32)
    lengths = np.concatenate(lengths).astype(np.int32)

    mesh = bpy.data.meshes.new(name)
    mesh.vertices.add(len(points))
    mesh.vertices.foreach_set("co", points.astype(np.float32).ravel())
    mesh.loops.add(len(corners))
    mesh.loops.foreach_set("vertex_index", corners)
    mesh.polygons.add(len(lengths))
    mesh.polygons.foreach_set("loop_start", np.concatenate([[0], np.cumsum(lengths)[:-1]]).astype(np.int32))
    for layer, values in (("Surface", uv), ("Light", flat)):
        made = mesh.uv_layers.new(name=layer)
        made.data.foreach_set("uv", values[corners].astype(np.float32).ravel())
    looks = mesh.color_attributes.new("Look", "FLOAT_COLOR", "CORNER")
    looks.data.foreach_set("color", colors[corners].astype(np.float32).ravel())
    mesh.update(calc_edges=True)
    mesh.shade_smooth()
    mesh.normals_split_custom_set_from_vertices(normals.astype(np.float32))
    mesh.materials.append(hull_material())
    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    bpy.context.scene.collection.objects.link(obj)
    CHARTS[mesh.name] = (owner[corners], flat[corners], size, weight)
    return obj


# For every mesh: the patch each of its corners belongs to, where on it, and the patches' sizes and shares of the map.
CHARTS = {}


def hull_material(name="Hull"):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def pack(objects, size, padding=2):
    """Lays the patches of a model's objects out in one square map of <size> pixels, all at one scale. Returns that scale,
    how much of the map is used, and every patch's place in it: its left and lower edge, width and height in pixels."""
    charts = [(obj, *CHARTS[obj.data.name]) for obj in objects if obj.data.name in CHARTS]
    sizes = np.concatenate([s * w[:, None] for _, _, _, s, w in charts])
    tall = sizes[:, 1] > sizes[:, 0]
    wide = np.where(tall[:, None], sizes[:, ::-1], sizes)  # all lying down
    order = np.argsort(-wide[:, 1], kind="stable")

    def lay(scale):
        w = np.maximum(np.ceil(wide[:, 0] * scale), 2) + padding
        h = np.maximum(np.ceil(wide[:, 1] * scale), 2) + padding
        if w.max() > size:
            return None
        places = np.zeros((len(wide), 2))
        # Shelves filled from the tallest patches down; a shelf's rest is used by whatever still fits.
        x, y, shelf = 0.0, 0.0, 0.0
        for i in order:
            if x + w[i] > size:
                x, y, shelf = 0.0, y + shelf, 0.0
            if shelf == 0.0:
                shelf = h[i]
                if y + shelf > size:
                    return None
            places[i] = x, y
            x += w[i]
        return places

    low, high = 1.0, 2000.0
    best = None
    for _ in range(18):
        middle = math.sqrt(low * high)
        places = lay(middle)
        if places is None:
            high = middle
        else:
            low, best = middle, (middle, places)
    scale, places = best
    start = 0
    for obj, owner, flat, s, w in charts:
        mine = slice(start, start + len(s))
        start += len(s)
        t = tall[mine][owner]
        share = flat / s[owner]
        share = np.where(t[:, None], share[:, ::-1], share)
        inner = np.maximum(np.ceil(wide[mine] * scale), 2)[owner] - 1.0
        uv = (places[mine][owner] + padding / 2 + 0.5 + share * inner) / size
        obj.data.uv_layers["Light"].data.foreach_set("uv", uv.astype(np.float32).ravel())
    used = (wide.prod(1) * scale * scale).sum() / size ** 2
    room = np.maximum(np.ceil(wide * scale), 2) + padding
    return scale, used, np.concatenate([places, room], 1).astype(int)
