"""Builds the models of the base of operations, the Crowned Wheel in orbit over Aureole, bakes their light and exports them.

    blender --background --factory-startup --python Art/HomeBase/build_base.py -- [--bake] [--draft] [--only <model> ...]
        [--check] [--render <folder>] [--no-export]

--bake writes the light maps too (on the graphics card and with a fixed seed, so a rerun on the same computer writes the
same maps); --draft bakes them at half size and with few samples, for looking at. --check looks for faces that would flicker and for pieces
that float (check.py), and ends with an error if there are any. The surfaces come from surfaces.py, run by itself.

    layout.py    where everything stands
    kit.py       the ways to make a part, with its texture coordinates and normals
    plan.py      the holograms of what is still to be built
    wheel.py, citadel.py, places.py, traffic.py    the models
    galleries.py, sails.py    the rooms in the ring's front, and what hangs from the ring
    heart.py, heraldry.py    the keel under the citadel, and the relief and plates on its front
    bake.py      their baked light

The wheel is one model with an empty called "Dock.<name>" for every platform; each place is a model of its own, built
round its dock, so it can be swapped or added without touching the wheel. An object whose name ends in ".Detail" holds the
small parts of the one beside it, which can't be pointed at.
"""

import math
import os
import sys
import time

import bpy
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import bake  # noqa: E402
import check  # noqa: E402
import citadel  # noqa: E402
import kit  # noqa: E402
import places  # noqa: E402
import traffic  # noqa: E402
import wheel  # noqa: E402
from layout import DOCKS, VIEW_AT, VIEW_DISTANCE, VIEW_FOV, VIEW_PITCH  # noqa: E402

EXPORT_DIR = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Models", "HomeBase")

# Every model: what builds it, the dock it stands on, and how large its light map is (0: none).
MODELS = {
    "Wheel": (lambda: wheel.build_wheel(), None, 4096),
    "Command": (citadel.build_command, "Command", 4096),
    "EvasionField": (places.build_evasion_field, "EvasionField", 1024),
    "EvasionFieldSite": (places.build_evasion_field_site, "EvasionField", 1024),
    "HangarSite": (places.build_hangar_site, "Hangar", 2048),
    "FlightRangeSite": (places.build_flight_range_site, "FlightRange", 1024),
    "GunneryRangeSite": (places.build_gunnery_range_site, "GunneryRange", 1024),
    "ShieldLabSite": (places.build_shield_lab_site, "ShieldLab", 1024),
    "FuelDepotSite": (places.build_fuel_depot_site, "FuelDepot", 1024),
    "RepairDockSite": (places.build_repair_dock_site, "RepairDock", 1024),
    "BuilderDrone": (places.build_builder_drone, None, 0),
    "Container": (places.build_container, None, 0),
    **{name: (build, None, 0) for name, build in traffic.MODELS.items()},
}
AWAY = [name for name, (_, _, size) in MODELS.items() if size == 0]  # not standing anywhere


class Model:
    def __init__(self, name):
        build, dock, self.size = MODELS[name]
        self.name = name
        self.lamps = []
        self.objects = []
        self.names = []
        for made in build():
            if isinstance(made, kit.Part):
                objects = made.objects(made.home)
                for lamp in made.lamps:
                    lamp.point = lamp.point + Vector(made.home)
                self.lamps += made.lamps
            else:
                objects = [made]
            self.objects += objects
        if name == "Wheel":
            self.objects += wheel.docks()
        x, y = DOCKS[dock][:2] if dock else (0, 0)
        self.at = Vector((x, y, 0))
        self.meshes = [o for o in self.objects if o.type == "MESH" and o.data.name in kit.CHARTS]
        self.scale = self.used = 0
        if self.size:
            self.scale, self.used, self.places = kit.pack(self.meshes, self.size)

    def triangles(self):
        return sum(len(p.vertices) - 2 for o in self.objects if o.type == "MESH" for p in o.data.polygons)

    def stand(self):
        """Takes its names away for the next model, which may want the same, and moves it onto its dock."""
        for obj in self.objects:
            obj.name = self.name + ":" + obj.name
            obj.location = obj.location + self.at
        for lamp in self.lamps:
            lamp.point = lamp.point + self.at

    def join(self):
        """One mesh of all it bakes, once it is exported: every object baked by itself costs a pass of its own."""
        bpy.ops.object.select_all(action="DESELECT")
        for obj in self.meshes:
            obj.select_set(True)
        whole = self.meshes[0]
        bpy.context.view_layer.objects.active = whole
        gone = set(self.meshes[1:])
        self.objects = [o for o in self.objects if o not in gone]
        if gone:
            bpy.ops.object.join()
        self.meshes = [whole]


def stable_fbx_ids():
    """Object ids from the names, so a rebuild writes the same file (Blender takes them from Python's per-run hash)."""
    import zlib
    from io_scene_fbx import fbx_utils

    def key_to_uuid(uuids, key):
        uuid = zlib.crc32(repr(key).encode()) or 1
        while uuid in uuids:
            uuid += 1
        return uuid

    fbx_utils._key_to_uuid = key_to_uuid


def export(model):
    os.makedirs(EXPORT_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in model.objects:
        obj.select_set(True)
    # Forward Z, up Y: Blender's X, Y (away) and Z (up) arrive in Unity as X, Z and Y, with nothing turned.
    bpy.ops.export_scene.fbx(filepath=os.path.join(EXPORT_DIR, model.name + ".fbx"), use_selection=True,
                             object_types={"EMPTY", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF",
                             use_tspace=False, add_leaf_bones=False, bake_anim=False, colors_type="LINEAR")


def bake_all(models, wanted, draft):
    target = bake.prepare(48 if draft else 160)
    lamps = bake.lights([lamp for m in models.values() if m.name not in AWAY for lamp in m.lamps])
    for model in models.values():
        if model.name in AWAY:
            for obj in model.objects:
                obj.hide_render = True
    plans = [o for m in models.values() for o in m.objects if o.type == "MESH" and o.data.name not in kit.CHARTS]
    for model in models.values():
        if model.size:
            model.join()
    for obj in plans:  # holograms take no light and cast no shadow
        obj.hide_render = True
    for name in wanted:
        model = models[name]
        if not model.size:
            continue
        # The Evasion Field stands there as a building site, except for its own finished map.
        for obj in models["EvasionField"].meshes if "EvasionField" in models else ():
            obj.hide_render = name != "EvasionField"
        for obj in models["EvasionFieldSite"].meshes if "EvasionFieldSite" in models else ():
            obj.hide_render = name == "EvasionField"
        start = time.time()
        size = model.size // 2 if draft else model.size
        pixels = bake.settled(bake.bake(model.meshes, target, size, lamps), model.places // (model.size // size))
        bake.save(pixels, os.path.join(EXPORT_DIR, "Textures", name + "Light.png"))
        print(f"baked {name} at {size} in {time.time() - start:.1f} s", flush=True)


def render(directory):
    scene = bpy.context.scene
    pitch = math.radians(VIEW_PITCH)
    at = Vector(VIEW_AT)
    eye = at + Vector((0, -math.cos(pitch), math.sin(pitch))) * VIEW_DISTANCE
    data = bpy.data.cameras.new("View")
    camera = bpy.data.objects.new("View", data)
    data.sensor_fit = "VERTICAL"
    data.angle = math.radians(VIEW_FOV)
    camera.matrix_world = Matrix.Translation(eye) @ (at - eye).to_track_quat("-Z", "Y").to_matrix().to_4x4()
    scene.collection.objects.link(camera)
    scene.camera = camera
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
    shading = scene.display.shading
    shading.light = "MATCAP"
    shading.studio_light = "basic_side.exr"
    shading.color_type = "SINGLE"
    shading.show_cavity = True
    shading.show_shadows = False
    shading.show_backface_culling = True
    scene.view_settings.view_transform = "Standard"
    os.makedirs(directory, exist_ok=True)
    scene.render.filepath = os.path.join(directory, "forms.png")
    bpy.ops.render.render(write_still=True)


def main():
    arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = []
    if "--only" in arguments:
        for word in arguments[arguments.index("--only") + 1:]:
            if word.startswith("--"):
                break
            only.append(word)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    import addon_utils
    addon_utils.enable("io_scene_fbx")
    addon_utils.enable("cycles")
    stable_fbx_ids()
    baking = "--bake" in arguments or "--draft" in arguments
    wanted = only or list(MODELS)
    models = {}
    for name in MODELS if baking else wanted:  # what is baked needs its neighbors
        start = time.time()
        model = models[name] = Model(name)
        if name in wanted and "--no-export" not in arguments:
            export(model)
        model.stand()
        print(f"{name}: {len(model.objects)} objects, {model.triangles()} triangles, {model.scale:.0f} texels a unit, "
              f"{model.used:.0%} of the map, {time.time() - start:.1f} s", flush=True)
    if "--render" in arguments:
        for name in [*AWAY, "EvasionField"]:
            for obj in models[name].objects if name in models else ():
                obj.hide_render = True
        render(os.path.abspath(arguments[arguments.index("--render") + 1]))
    if "--check" in arguments:
        # The Evasion Field's two looks stand in one spot, and what moves about stands nowhere: each is checked alone.
        alone = [models[name] for name in models if name in AWAY or name == "EvasionField"]
        standing = [model for model in models.values() if model not in alone]
        if not all([check.report(group) for group in [standing, *([one] for one in alone)] if group]):
            sys.exit(2)
    if baking:
        bake_all(models, wanted, "--draft" in arguments)


if __name__ == "__main__":
    main()
