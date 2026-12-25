"""A building site's plan: the building to come as a hologram, its faces faint and its edges bright.

Unlike the kit's parts these are bare closed solids, without texture coordinates: the shader (HoloPlan.shader) needs only
their shape. Every solid is checked to be closed, so that no face can point the wrong way.

A plan must read as the finished building at one glance from the game's wide view, so it draws few lines: the outline
broad (BOLD), what divides a large face thin (FINE). A flat-sided solid gets all its edges, a round or vaulted one only those
it asks for itself. What is only a line is no part of the place: it can't be pointed at and gets no outline.
"""

import math

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

BOLD, LINE, FINE = 0.030, 0.018, 0.010


class Plan:
    """Gathers simple solids into one mesh, and the lines along their edges into another."""

    def __init__(self):
        self.points = []
        self.faces = []
        self.smooth = []
        self.drawn = []  # for every face, how wide its sharp edges are drawn; 0 where the solid draws its own lines
        self.lines = []

    def add(self, points, faces, smooth=False, edges=LINE):
        start = len(self.points)
        self.points += [tuple(p) for p in points]
        for face in faces:
            self.faces.append([start + i for i in face])
            self.smooth.append(smooth)
            self.drawn.append(edges)

    def line(self, points, width=LINE, closed=False):
        """A bright line through points."""
        self.lines.append(([Vector(p) for p in points], width, closed))

    def tube(self, points, width, closed):
        """A line as a solid: a square bar bent through its points."""
        count = len(points)
        corners, side = [], None
        for i, p in enumerate(points):
            before, after = points[(i - 1) % count if closed else max(i - 1, 0)], points[(i + 1) % count if closed else min(i + 1, count - 1)]
            a = (p - before).normalized() if p != before else (after - p).normalized()
            b = (after - p).normalized() if after != p else a
            ahead = (a + b).normalized()
            if side is None:
                side = ahead.cross(Vector((0, 0, 1)) if abs(ahead.z) < 0.9 else Vector((0, 1, 0)))
            side = (side - ahead * side.dot(ahead)).normalized()
            up = side.cross(ahead)
            wide = width / 2 / max(ahead.dot(b), 0.5)  # a bend's corner lies further out
            corners += [p + side * (x * wide) + up * (y * wide) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        faces = []
        for i in range(count if closed else count - 1):
            k, n = 4 * i, 4 * ((i + 1) % count)
            # Round a closed line the frame may come back turned; its corners are then joined to the nearest.
            shift = min(range(4), key=lambda s: sum((corners[k + j] - corners[n + (j + s) % 4]).length for j in range(4)))
            faces += [(k + j, k + (j + 1) % 4, n + (j + 1 + shift) % 4, n + (j + shift) % 4) for j in range(4)]
        if not closed:
            faces += [(3, 2, 1, 0), tuple(4 * (count - 1) + i for i in range(4))]
        self.add(corners, faces)

    def ring(self, centre, radius, facing, width=LINE, steps=32):
        """A line round a circle whose axle points along <facing>."""
        axle = Vector(facing).normalized()
        side = (Vector((0, 0, 1)) if abs(axle.z) < 0.9 else Vector((1, 0, 0))).cross(axle).normalized()
        up = axle.cross(side)
        self.line([Vector(centre) + (side * math.cos(2 * math.pi * k / steps) + up * math.sin(2 * math.pi * k / steps)) * radius for k in range(steps)],
                  width, True)

    def box(self, centre, size, yaw=0.0, taper=1.0, edges=LINE):
        """A box standing on <centre>: size is its width, depth and height, taper its top's share of its foot."""
        w, d, h = size[0] / 2, size[1] / 2, size[2]
        c, s = math.cos(yaw), math.sin(yaw)
        points = []
        for z, k in ((0, 1.0), (h, taper)):
            for x, y in ((-w, -d), (w, -d), (w, d), (-w, d)):
                points.append((centre[0] + (x * c - y * s) * k, centre[1] + (x * s + y * c) * k, centre[2] + z))
        self.add(points, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], False, edges)

    def prism(self, centre, sides, low, high, z0, z1, turn=0.0, smooth=False, caps=True, edges=LINE):
        """A turned solid: <sides> round, <low> wide at z0 and <high> wide at z1 (radii)."""
        points = []
        for z, r in ((z0, low), (z1, high)):
            for i in range(sides):
                a = turn + 2 * math.pi * i / sides
                points.append((centre[0] + r * math.cos(a), centre[1] + r * math.sin(a), centre[2] + z))
        around = [(i, (i + 1) % sides, sides + (i + 1) % sides, sides + i) for i in range(sides)]
        # The caps share the sides' points: a loose cap has no inside or outside, and could end up facing the wrong way.
        self.add(points, around, smooth, edges)
        if caps:
            first = len(self.points) - 2 * sides
            for cap in (reversed(range(sides)), range(sides, 2 * sides)):
                self.faces.append([first + i for i in cap])
                self.smooth.append(False)
                self.drawn.append(edges)

    def beam(self, start, end, width, height, rise=0.0):
        """A straight bar between two points, <width> across and <height> tall, its middle on the line."""
        a, b = Vector(start), Vector(end)
        along = (b - a).normalized()
        up = Vector((0, 0, 1)) if abs(along.z) < 0.95 else Vector((0, 1, 0))
        side = along.cross(up).normalized()
        up = side.cross(along)
        points = []
        for p in (a, b):
            for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                points.append(p + side * (x * width / 2) + up * (z * height / 2 + rise))
        self.add(points, [(0, 1, 2, 3), (7, 6, 5, 4), (4, 5, 1, 0), (5, 6, 2, 1), (6, 7, 3, 2), (7, 4, 0, 3)])

    def ball(self, centre, radius, rings=12, sides=24):
        """A ball, drawn by its equator and four lines from pole to pole."""
        points = [(centre[0], centre[1], centre[2] - radius)]
        for i in range(1, rings):
            t = math.pi * i / rings - math.pi / 2
            for j in range(sides):
                a = 2 * math.pi * j / sides
                points.append((centre[0] + radius * math.cos(t) * math.cos(a), centre[1] + radius * math.cos(t) * math.sin(a),
                               centre[2] + radius * math.sin(t)))
        points.append((centre[0], centre[1], centre[2] + radius))
        top = len(points) - 1
        faces = []
        for j in range(sides):
            n = (j + 1) % sides
            faces.append((0, 1 + n, 1 + j))
            for i in range(rings - 2):
                k = 1 + i * sides
                faces.append((k + j, k + n, k + sides + n, k + sides + j))
            k = 1 + (rings - 2) * sides
            faces.append((k + j, k + n, top))
        self.add(points, faces, True, 0)
        self.ring(centre, radius + 0.004, (0, 0, 1), BOLD, sides)
        for turn in (math.pi / 4, -math.pi / 4):
            self.ring(centre, radius + 0.004, (math.cos(turn), math.sin(turn), 0), LINE, sides)

    def disc(self, centre, radius, facing, thickness=0.02, steps=20):
        """An upright disc, without lines of its own."""
        axle = Vector(facing).normalized()
        side = Vector((0, 0, 1)).cross(axle).normalized()
        up = axle.cross(side)
        points = [Vector(centre) + axle * (s * thickness / 2) + (side * math.cos(2 * math.pi * k / steps) + up * math.sin(2 * math.pi * k / steps)) * radius
                  for s in (-1, 1) for k in range(steps)]
        self.add(points, [(k, (k + 1) % steps, steps + (k + 1) % steps, steps + k) for k in range(steps)]
                 + [tuple(reversed(range(steps))), tuple(range(steps, 2 * steps))], False, 0)

    def shell(self, outline, thickness, y0, y1, front=BOLD, back=0, ridges=FINE):
        """A vault: <outline>, points (x, z) from its left foot over the top to its right, drawn out from y0 to y1. Its lines
        are the arch at its <front>, inside and out, the one at its <back> and the <ridges> between them, each by its width."""
        inner = []
        for i, (x, z) in enumerate(outline):
            before, after = outline[max(i - 1, 0)], outline[min(i + 1, len(outline) - 1)]
            along = Vector((after[0] - before[0], after[1] - before[1])).normalized()
            inner.append((x + along.y * thickness, z - along.x * thickness))
        loop = outline + inner[::-1]
        count = len(loop)
        points = [(x, y, z) for y in (y0, y1) for x, z in loop]
        faces = [(i, (i + 1) % count, count + (i + 1) % count, count + i) for i in range(count)]
        half = len(outline)
        for i in range(half - 1):  # the ends, piece by piece, since the whole outline is not convex
            quad = (i, i + 1, count - 2 - i, count - 1 - i)
            faces += [quad, tuple(count + k for k in reversed(quad))]
        self.add(points, faces, False, 0)
        if front:
            self.line([(x, y0, z) for x, z in loop], front, True)
        if back:
            self.line([(x, y1, z) for x, z in outline], back)
        if ridges:
            for x, z in outline[1:-1]:
                self.line([(x, y0, z), (x, y1, z)], ridges)

    def dome(self, centre, radius, rings, sides):
        """Half a ball on its flat side."""
        points = []
        for i in range(rings):
            t = math.pi / 2 * i / rings
            for j in range(sides):
                a = 2 * math.pi * (j + 0.5 * (i % 2)) / sides
                points.append((centre[0] + radius * math.cos(t) * math.cos(a), centre[1] + radius * math.cos(t) * math.sin(a),
                               centre[2] + radius * math.sin(t)))
        points.append((centre[0], centre[1], centre[2] + radius))
        faces = [tuple(reversed(range(sides)))]
        for i in range(rings - 1):
            k, n = i * sides, (i + 1) * sides
            for j in range(sides):  # triangles, each ring turned half a step against the one below
                m = (j + 1) % sides
                if i % 2 == 0:
                    faces += [(k + j, k + m, n + j), (k + m, n + m, n + j)]
                else:
                    faces += [(k + j, k + m, n + m), (k + j, n + m, n + j)]
        last = (rings - 1) * sides
        faces += [(last + j, last + (j + 1) % sides, len(points) - 1) for j in range(sides)]
        self.add(points, faces, True, FINE)
        self.ring(centre, radius + 0.004, (0, 0, 1), BOLD, sides)

    def pylon(self, foot, width, top, yaw=0.0):
        """A square pylon from <foot> up to the height <top>, narrowing as the Shield Lab's do."""
        self.box(foot, (width, width, top - foot[2]), yaw, 0.55)
        self.box((foot[0], foot[1], top), (0.14, 0.14, 0.1), yaw)

    def hoop(self, centre, radius, thickness, facing, steps=48, a0=0.0, a1=2 * math.pi, edges=BOLD):
        """A thin upright hoop, or a part of one, whose axle points along <facing> (level), drawn by one line round its front."""
        axle = Vector(facing).normalized()
        side = Vector((0, 0, 1)).cross(axle).normalized()
        closed = abs(a1 - a0) >= 2 * math.pi - 1e-6
        count = steps if closed else steps + 1
        points = []
        for i in range(count):
            a = a0 + (a1 - a0) * i / steps
            out = side * math.cos(a) + Vector((0, 0, 1)) * math.sin(a)
            middle = Vector(centre) + out * radius
            for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                points.append(middle + out * (x * thickness / 2) + axle * (y * thickness / 2))
        faces = []
        for i in range(steps):
            k, n = 4 * i, 4 * ((i + 1) % count)
            for j in range(4):
                faces.append((k + j, k + (j + 1) % 4, n + (j + 1) % 4, n + j))
        if not closed:
            faces += [(3, 2, 1, 0), tuple(4 * steps + i for i in range(4))]
        self.add(points, faces, False, 0)
        if edges:
            for x in (-1, 1):
                self.line([(Vector(points[4 * i]) + Vector(points[4 * i + 1])) / 2 + (Vector(points[4 * i + 1]) - Vector(points[4 * i])) * (x / 2)
                           for i in range(count)], edges if x > 0 else edges / 2, closed)

    def objects(self):
        faces = self.mesh("Plan")
        edges = Plan()
        work = bmesh.new()
        work.from_mesh(faces.data)
        for edge in work.edges:
            width = self.drawn[edge.link_faces[0].index]
            if width and (edge.calc_face_angle(0.0) > math.radians(14) or any(f.smooth for f in edge.link_faces)):
                edges.beam(edge.verts[0].co, edge.verts[1].co, width, width)
        work.free()
        for points, width, closed in self.lines:
            edges.tube(points, width, closed)
        return [faces, edges.mesh("PlanEdges")]

    @staticmethod
    def skin(faces, point):
        """The place on the skin of a plan's mesh nearest to a point, and the way out of it."""
        tree = BVHTree.FromPolygons([v.co for v in faces.data.vertices], [tuple(p.vertices) for p in faces.data.polygons])
        at, normal, _, _ = tree.find_nearest(Vector(point))
        return at, normal

    def mesh(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.points, [], self.faces)
        mesh.materials.append(bpy.data.materials.get(MATERIALS[name]) or bpy.data.materials.new(MATERIALS[name]))
        for polygon, smooth in zip(mesh.polygons, self.smooth):
            polygon.use_smooth = smooth
        work = bmesh.new()
        work.from_mesh(mesh)
        loose = sum(not edge.is_manifold for edge in work.edges)
        if loose:
            raise ValueError(f"{name}: {loose} edges belong to no closed solid, so a face could point the wrong way")
        bmesh.ops.recalc_face_normals(work, faces=work.faces)
        work.to_mesh(mesh)
        work.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


# The materials the game gives the two meshes, by their names.
MATERIALS = {"Plan": "Plan", "PlanEdges": "PlanEdge"}
