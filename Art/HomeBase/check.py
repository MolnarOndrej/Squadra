"""Looks for two faults of the base's models that are hard to see in a picture:

- faces lying in one plane with others and facing the same way, which flicker as the camera moves (z-fighting);
- pieces that touch nothing.

Only what can be seen from the outside and from above counts. Everything is checked where it stands, so a place is also
checked against the platform beside it.
"""

import collections
import math

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

CLOSE = 3e-4        # faces nearer than this to one plane may flicker
SMALL = 2e-6        # square units: nobody sees anything flicker on less
TOUCHING = 0.02     # a piece this near another one stands on it
SAMPLES = ((1 / 3, 1 / 3, 1 / 3), (0.6, 0.2, 0.2), (0.2, 0.6, 0.2), (0.2, 0.2, 0.6))


class Faces:
    """All triangles of some models as they stand."""

    def __init__(self, models):
        points, corners, self.owner = [], [], []
        bpy.context.view_layer.update()
        for model in models:
            for obj in model.objects:
                if obj.type != "MESH" or not obj.data.color_attributes:  # holograms have no colors and may overlap
                    continue
                obj.data.calc_loop_triangles()
                first = len(points)
                points += [obj.matrix_world @ v.co for v in obj.data.vertices]
                for t in obj.data.loop_triangles:
                    corners.append([first + i for i in t.vertices])
                    self.owner.append(obj.name)
        self.points = np.array(points)
        self.corners = np.array(corners)
        self.tree = BVHTree.FromPolygons(points, corners, all_triangles=True)
        self.a, self.b, self.c = (self.points[self.corners[:, k]] for k in range(3))
        cross = np.cross(self.b - self.a, self.c - self.a)
        length = np.linalg.norm(cross, axis=1)
        self.area = length / 2
        self.normal = cross / np.maximum(length, 1e-12)[:, None]

    def covers(self, k, point):
        """Whether triangle <k> reaches over a point of its plane, and not just with its edge."""
        a, b, c, n = self.a[k], self.b[k], self.c[k], self.normal[k]
        return min(np.cross(b - a, point - a) @ n, np.cross(c - b, point - b) @ n, np.cross(a - c, point - c) @ n) > 1e-7

    def seen(self, point, normal):
        start, out = Vector(point) + Vector(normal) * 0.001, Vector(normal)
        side = out.orthogonal().normalized()
        up = out.cross(side)
        ways = [out] + [out * 0.5 + (side * math.cos(k * math.pi / 4) + up * math.sin(k * math.pi / 4)) * 0.85 for k in range(8)]
        return any(way.normalized().z > -0.3 and self.tree.ray_cast(start, way.normalized(), 6.0)[0] is None for way in ways)

    def inside(self, point, others):
        """Whether it is within one of <others>. Undersides nobody sees are left open, so what hangs out of one touches nothing,
        yet walls stand round it: more of them are left than entered on the way out."""
        within = 0
        for k in range(8):
            way = Vector((math.cos(k * math.pi / 4 + 0.1), math.sin(k * math.pi / 4 + 0.1), 0))
            at, left = Vector(point) - Vector((0, 0, 0.004)), 0
            for _ in range(24):
                at, normal, j, _ = self.tree.ray_cast(at, way)
                if at is None:
                    break
                if others[j]:
                    left += 1 if normal.dot(way) > 0 else -1
                at = at + way * 1e-4
            within += left > 0
        return within > 4


def flickering(faces):
    """(owner, other owner): the area that flickers and a point of it."""
    found = collections.defaultdict(lambda: [0.0, None, 0.0])
    for i in range(len(faces.corners)):
        normal = faces.normal[i]
        if faces.area[i] < SMALL or normal[2] < -0.6:
            continue
        for u, v, w in SAMPLES:
            point = faces.a[i] * u + faces.b[i] * v + faces.c[i] * w
            others = [j for _, _, j, _ in faces.tree.find_nearest_range(Vector(point), CLOSE)
                      if j != i and normal @ faces.normal[j] > 0.999 and len(set(faces.corners[i]) & set(faces.corners[j])) < 2
                      and abs((point - faces.a[j]) @ faces.normal[j]) < CLOSE and faces.covers(j, point)]
            if others and faces.seen(point, normal):
                one = found[tuple(sorted((faces.owner[i], faces.owner[others[0]])))]
                one[0] += faces.area[i]
                if faces.area[i] > one[2]:
                    one[1], one[2] = tuple(round(float(x), 2) for x in point), faces.area[i]
                break
    return {pair: (area, at) for pair, (area, at, _) in found.items()}


def floating(faces):
    """The pieces that touch nothing: (owner, a point of it, its size)."""
    _, same = np.unique(np.round(faces.points, 4), axis=0, return_inverse=True)
    root = np.arange(same.max() + 1)

    def find(k):
        while root[k] != k:
            root[k] = root[root[k]]
            k = root[k]
        return k

    welded = same.reshape(-1)[faces.corners]
    for x, y, z in welded:
        x, y, z = find(x), find(y), find(z)
        root[y] = root[z] = x
        root[z] = x
    piece = np.array([find(k) for k in welded[:, 0]])
    members = collections.defaultdict(list)
    for k, p in enumerate(piece):
        members[p].append(k)
    found = []
    biggest = max(members, key=lambda p: len(members[p]))
    for p, ks in members.items():
        if p == biggest:
            continue
        points = np.unique(np.concatenate([faces.points[faces.corners[ks]].reshape(-1, 3), (faces.a[ks] + faces.b[ks] + faces.c[ks]) / 3]), axis=0)
        # Its lowest points first: most things stand on something.
        order = points[np.argsort(points[:, 2])]
        if any(piece[j] != p for q in order[:400] for _, _, j, _ in faces.tree.find_nearest_range(Vector(q), TOUCHING)):
            continue
        # A piece may also pass through another without a point near it.
        own = BVHTree.FromPolygons([Vector(q) for q in faces.points[faces.corners[ks]].reshape(-1, 3)],
                                   [(k * 3, k * 3 + 1, k * 3 + 2) for k in range(len(ks))], all_triangles=True)
        if not any(piece[j] != p for _, j in own.overlap(faces.tree)) and not faces.inside(points[points[:, 2].argmax()], piece != p):
            size = points.max(0) - points.min(0)
            found.append((faces.owner[ks[0]], tuple(round(float(x), 2) for x in points.mean(0)), tuple(round(float(x), 3) for x in size)))
    return found


def report(models):
    """Prints what it finds, and returns whether all is well."""
    faces = Faces(models)
    flicker = flickering(faces)
    for (one, other), (area, at) in sorted(flicker.items(), key=lambda f: -f[1][0]):
        print(f"FLICKERS: {one} and {other} share a plane near {at}, {area:.4f} square units", flush=True)
    loose = floating(faces)
    for owner, at, size in loose:
        print(f"FLOATS: a piece of {owner} at {at}, {size} large", flush=True)
    print(f"checked {len(faces.corners)} triangles: {len(flicker)} flicker, {len(loose)} pieces float", flush=True)
    return not flicker and not loose
