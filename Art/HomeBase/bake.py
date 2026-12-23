"""The baked light of the base's models, one map each, on the second texture coordinates the kit lays out.

    R  how open a point is to its surroundings (occlusion)
    G  light of the model's lamps in the place's own color
    B  light of its white lamps
    A  the star's light, once it has bounced off something

G, B and A hold the square root of the light over LIGHT_RANGE, so that dim light keeps its steps; HomeBaseHull.shader
undoes it. Everything of the base is baked where it stands, so a place darkens the ring beside it and the other way round.
"""

import os
import time

import bpy
import numpy as np
from mathutils import Vector

from kit import hull_material
from layout import STAR_LIGHT

LIGHT_RANGE = 4.0
OWN = ("Accent", "Window")
MARGIN = 3
LAMP_STRENGTH = 5.0  # of the kit's lamps, so that their pools of light stand up to the star


def use_card(cycles):
    """The graphics card bakes about thirty times as fast as the processor, to the same values within rounding."""
    preferences = bpy.context.preferences.addons["cycles"].preferences
    try:
        preferences.compute_device_type = "OPTIX"
    except TypeError:  # this Blender knows no such cards
        return False
    preferences.refresh_devices()
    cards = [device for device in preferences.devices if device.type == "OPTIX"]
    for device in preferences.devices:
        device.use = device in cards
    cycles.device = "GPU" if cards else "CPU"
    return bool(cards)


def prepare(samples):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    cycles = scene.cycles
    if not use_card(cycles):
        print("no graphics card to bake on: the processor takes hours", flush=True)
    cycles.samples = samples
    cycles.seed = 7
    cycles.use_adaptive_sampling = False
    cycles.max_bounces = 3
    cycles.diffuse_bounces = 3
    cycles.sample_clamp_indirect = 4.0
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    scene.world.light_settings.distance = 1.6
    background = next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND")
    background.inputs["Color"].default_value = (0, 0, 0, 1)
    background.inputs["Strength"].default_value = 0

    material = hull_material()
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (0.26, 0.25, 0.25, 1)
    shader.inputs["Roughness"].default_value = 0.8
    target = nodes.new("ShaderNodeTexImage")
    nodes.active = target
    return target


def lights(lamps):
    """The lamps as lights, by the channel they go into; and the star."""
    made = {"own": [], "white": [], "star": []}
    collection = bpy.context.scene.collection
    for i, lamp in enumerate(lamps):
        data = bpy.data.lights.new(f"Lamp{i}", "SPOT")
        data.energy = lamp.power * LAMP_STRENGTH
        data.shadow_soft_size = lamp.size
        data.spot_size = 2.8
        data.spot_blend = 1.0
        obj = bpy.data.objects.new(f"Lamp{i}", data)
        obj.location = lamp.point
        obj.rotation_euler = Vector(lamp.toward).to_track_quat("-Z", "Y").to_euler()
        collection.objects.link(obj)
        made["own" if lamp.kind in OWN else "white"].append(obj)
    data = bpy.data.lights.new("Star", "SUN")
    data.energy = 3.14159
    data.angle = 0.02
    star = bpy.data.objects.new("Star", data)
    star.rotation_euler = Vector(STAR_LIGHT).to_track_quat("-Z", "Y").to_euler()
    collection.objects.link(star)
    made["star"].append(star)
    for group in made.values():
        for obj in group:
            obj.hide_render = True
    return made


def bake(objects, target, size, lamps):
    """The four channels of one model's map, as an array of <size> square, its first row at the foot."""
    image = bpy.data.images.new("Bake", size, size, float_buffer=True, is_data=True)
    target.image = image
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]

    def run(kind, group=None, passes=None):
        for obj in lamps.get(group, ()):
            obj.hide_render = False
        options = {"pass_filter": passes} if passes else {}
        start = time.time()
        bpy.ops.object.bake(type=kind, uv_layer="Light", margin=MARGIN, margin_type="EXTEND", use_clear=True, target="IMAGE_TEXTURES", **options)
        print(f"  {group or 'occlusion'}: {time.time() - start:.1f} s", flush=True)
        for obj in lamps.get(group, ()):
            obj.hide_render = True
        pixels = np.empty(size * size * 4, np.float32)
        image.pixels.foreach_get(pixels)
        return pixels.reshape(size, size, 4)[..., 0].copy()

    def packed(light):
        return np.sqrt(np.clip(light / LIGHT_RANGE, 0, 1))

    occlusion = run("AO")
    own = run("DIFFUSE", "own", {"DIRECT", "INDIRECT"}) if lamps["own"] else np.zeros_like(occlusion)
    white = run("DIFFUSE", "white", {"DIRECT", "INDIRECT"}) if lamps["white"] else np.zeros_like(occlusion)
    star = run("DIFFUSE", "star", {"INDIRECT"})
    bpy.data.images.remove(image)
    return np.stack([np.clip(occlusion, 0, 1), packed(own), packed(white), packed(star)], -1)


def save(pixels, path):
    size = pixels.shape[0]
    image = bpy.data.images.new("Out", size, size, alpha=True, is_data=True)
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    image.file_format = "PNG"
    os.makedirs(os.path.dirname(path), exist_ok=True)
    image.filepath_raw = path
    image.save()
    bpy.data.images.remove(image)
