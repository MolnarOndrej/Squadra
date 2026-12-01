"""Shared Blender code for building a look's model from its concept: colors and materials, shape building
(Part: convex hulls, boxes, turned profiles, spheres), boolean cuts, joining a hull's pieces, scenes, lights
and cameras, rendering and saving pictures, and the side-by-side comparison with the concept.

A look's script (such as Art/Darts/build_dart.py) imports it, running in Blender 5.3 headless:

    import os, sys
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ConceptToModel"))
    from blender_model import Part, carve, join, ...

The procedure is docs/concept-to-model.md. Models are built in their own units, nose along +X, the model's
left along +Y, top along +Z; materials are a list shared by every piece, and a face's material is an index
into it, so pieces keep their materials when joined.
"""

import math
import os
import time

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector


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


def oriented_box(centre, axes, halves):
    """The eight corners of a box at centre with the given axes and half sizes."""
    c = Vector(centre)
    ax = [Vector(a).normalized() * h for a, h in zip(axes, halves)]
    return [c + i * ax[0] + j * ax[1] + k * ax[2] for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]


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
    """Joins the hull's pieces into one object, keeping each face's material and the whole-number face
    attributes the pieces carry (such as which detail a face takes)."""
    bm = bmesh.new()
    names = sorted({a.name for obj in objects for a in obj.data.attributes
                    if a.domain == "FACE" and a.data_type == "INT" and not a.name.startswith(".")})
    layers = {n: bm.faces.layers.int.new(n) for n in names}
    for obj in objects:
        verts = [bm.verts.new(v.co) for v in obj.data.vertices]
        values = {}
        for n in names:
            attribute = obj.data.attributes.get(n)
            if attribute is not None and attribute.domain == "FACE":
                values[n] = [d.value for d in attribute.data]
        for polygon in obj.data.polygons:
            face = bm.faces.new([verts[i] for i in polygon.vertices])
            face.material_index = polygon.material_index
            for n, data in values.items():
                face[layers[n]] = data[polygon.index]
    materials = list(objects[0].data.materials)
    for obj in objects:
        bpy.data.objects.remove(obj)
    hull = bmesh_object(name, bm, materials)
    hull.parent = parent
    return hull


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


def save_rgba(array, path):
    """Saves top-down rows of RGBA values in 0..1 as an 8-bit PNG, the values written as they are."""
    height, width, _ = array.shape
    image = bpy.data.images.new("save", width, height, alpha=True)
    image.colorspace_settings.name = "Non-Color"
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(np.ascontiguousarray(np.clip(array[::-1], 0, 1), dtype=np.float32).ravel())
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


# ---------------------------------------------------------------------------------------------------------
# Comparing with the concept

def compare_with_concept(out_dir, concept, top, views):
    """Renders the model as the concept shows it and saves each pair one above the other, for checking the
    model against the concept. Writes only to out_dir:

    - concept-top.png and concept-top-overlay.png: the concept's view from above over the model's, and the
      two blended. `top` is (region, pixels per unit, nose pixel, nose x): the concept's region compared
      (left, top, width, height), its scale, the pixel of the nose tip and the nose tip's x in the model.
    - concept-<name>.png for each of `views`: {name: (image, direction to the camera, target, roll in
      degrees, pixels per unit, region)}, such as a camera solved with solve_camera.py or a generated
      turnaround's side view. The camera is orthographic.

    The caller sets the paint it wants compared before calling, and puts it back afterwards."""
    os.makedirs(out_dir, exist_ok=True)
    for obj in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(obj)
    setup_scene(0x141B26, 0x25303F, 0.35)
    studio_rig()
    reference = load_rgb(concept)
    (left, top_px, width, height), scale, nose, nose_x = top
    centre_x = (left + width / 2 - nose[0]) / scale + nose_x
    centre_y = (nose[1] - (top_px + height / 2)) / scale
    camera = add_camera("CompareTop", (centre_x, centre_y, 3), None, ortho_scale=width / scale, up_y=True)
    path = os.path.join(out_dir, "_compare.png")
    render(path, camera, width, height)
    mine = load_rgb(path)
    theirs = reference[top_px:top_px + height, left:left + width]
    save_rgb(np.vstack([theirs, mine]), os.path.join(out_dir, "concept-top.png"))
    save_rgb(theirs * 0.5 + mine * 0.5, os.path.join(out_dir, "concept-top-overlay.png"))
    for name, (image, direction, target, roll, view_scale, region) in views.items():
        picture = load_rgb(image)
        camera = add_camera("Compare" + name, Vector(target) + Vector(direction).normalized() * 3, target,
                            ortho_scale=region[2] / view_scale)
        turn = (Vector(target) - camera.location).to_track_quat("-Z", "Y")
        camera.rotation_euler = (turn @ Quaternion((0, 0, 1), math.radians(roll))).to_euler()
        l, t, w, h = region
        render(path, camera, w, h)
        save_rgb(np.vstack([picture[t:t + h, l:l + w], load_rgb(path)]), os.path.join(out_dir, "concept-" + name + ".png"))
    os.remove(path)
