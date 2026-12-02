"""Writes the Showcase's studio reflections: an HDR panorama that a reflection probe in the Showcase scene shows
on the model, so glossy paint and bare metal have something soft to reflect, as in a studio render.

Plain Python with numpy, no Blender: the picture is a few soft lights over a dark room, drawn as functions of
the direction, so a rerun writes the same file byte for byte. From the repository root:

    python Art/Showcase/build_studio_reflections.py [--debug]

It writes Assets/Squadra/Showcase/Lighting/StudioReflections.hdr (Radiance RGBE, linear), which Unity imports
as a cubemap (latitude-longitude, glossy convolution). --debug writes a marker panorama instead (red toward +X,
green toward +Y, blue toward -Z) to check how Unity maps it.

Directions are Unity's world axes in the Showcase: the model's nose along +X, its left along +Y and its top
toward -Z, where the camera looks down from at the top preset. The lights sit where the scene's studio lights
come from (SquadraShowcaseBuilder.BuildLights), so a reflection and a highlight agree.
"""
import argparse
import os

import numpy as np

WIDTH, HEIGHT = 1024, 512
OUTPUT = "Assets/Squadra/Showcase/Lighting/StudioReflections.hdr"


def unit(v):
    v = np.asarray(v, dtype=np.float64)
    return v / np.linalg.norm(v)


# Where each light is, as seen from the model, in linear RGB: (direction, color, angular radius in degrees,
# softness as a share of the radius, stretch along a second axis or None).
# - The key softbox, large and soft, behind and left of the model and above it: the key light's side.
# - The fill, smaller and dimmer, ahead and right, above.
# - A long strip low on the right, for a thin crisp line along the edges.
# - A dim bounce below, so undersides are not black in reflections.
LIGHTS = [
    (unit((-0.55, 0.45, -0.70)), (2.6, 2.45, 2.25), 34.0, 0.65, None),
    (unit((0.60, -0.55, -0.45)), (0.55, 0.62, 0.80), 22.0, 0.70, None),
    (unit((0.25, -0.85, -0.20)), (1.6, 1.7, 1.9), 5.0, 0.50, (unit((1.0, 0.0, 0.0)), 7.0)),
    (unit((0.0, 0.0, 1.0)), (0.035, 0.04, 0.05), 70.0, 1.0, None),
]

# The room: a dark blue grey like the concept's background, a little brighter overhead (-Z).
ROOM_LOW = np.array([0.006, 0.008, 0.012])
ROOM_HIGH = np.array([0.20, 0.22, 0.26])


def directions():
    """The world direction of every pixel's centre, as Unity maps a latitude-longitude cubemap."""
    u = (np.arange(WIDTH) + 0.5) / WIDTH
    v = (np.arange(HEIGHT) + 0.5) / HEIGHT
    uu, vv = np.meshgrid(u, v)
    return map_direction(uu, vv)


def map_direction(u, v):
    # How Unity's cubemap import (Cylindrical) maps a panorama, checked with --debug: the top row looks along
    # +Y, the middle column along +Z, a quarter of the width along -X, three quarters along +X and the edges
    # along -Z.
    longitude = (0.5 - u) * 2.0 * np.pi
    latitude = v * np.pi
    y = np.cos(latitude)
    r = np.sin(latitude)
    return np.stack([-r * np.sin(longitude), y, r * np.cos(longitude)], axis=-1)


def smooth(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def studio(d):
    up = -d[..., 2]  # toward the top preset's camera
    room = ROOM_LOW + (ROOM_HIGH - ROOM_LOW) * smooth(-0.2, 1.0, up)[..., None]
    image = room.copy()
    for direction, color, radius, softness, stretch in LIGHTS:
        if stretch is None:
            angle = np.degrees(np.arccos(np.clip(d @ direction, -1.0, 1.0)))
        else:
            # A strip: the angle across it counts in full, the angle along it divided by the stretch.
            axis, factor = stretch
            side = unit(np.cross(direction, axis))
            along = np.degrees(np.arcsin(np.clip(d @ axis, -1.0, 1.0)))
            across = np.degrees(np.arcsin(np.clip(d @ side, -1.0, 1.0)))
            facing = d @ direction > 0.0
            angle = np.where(facing, np.hypot(across, along / factor), 180.0)
        weight = 1.0 - smooth(radius * (1.0 - softness), radius, angle)
        image += weight[..., None] * np.asarray(color)
    return image


def debug(d):
    image = np.zeros(d.shape)
    image[..., 0] = smooth(0.9, 0.98, d[..., 0]) * 4.0
    image[..., 1] = smooth(0.9, 0.98, d[..., 1]) * 4.0
    image[..., 2] = smooth(0.9, 0.98, -d[..., 2]) * 4.0
    return image


def write_hdr(path, image):
    """Radiance RGBE, flat (not run-length encoded) scanlines, top row first."""
    rgb = np.maximum(image, 0.0).astype(np.float64)
    peak = rgb.max(axis=-1)
    mantissa, exponent = np.frexp(peak)
    scale = np.where(peak > 1e-32, mantissa * 256.0 / np.maximum(peak, 1e-32), 0.0)
    rgbe = np.zeros(rgb.shape[:2] + (4,), dtype=np.uint8)
    rgbe[..., :3] = np.clip(np.floor(rgb * scale[..., None]), 0, 255).astype(np.uint8)
    rgbe[..., 3] = np.where(peak > 1e-32, exponent + 128, 0).astype(np.uint8)
    header = "#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n" % (rgb.shape[0], rgb.shape[1])
    os.makedirs(os.path.dirname(path), exist_ok=True)
    temporary = path + ".tmp"
    with open(temporary, "wb") as f:
        f.write(header.encode("ascii"))
        f.write(rgbe.tobytes())
    os.replace(temporary, path)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--debug", action="store_true", help="write the axis markers instead of the studio")
    parser.add_argument("--output", default=OUTPUT)
    args = parser.parse_args()
    d = directions()
    write_hdr(args.output, debug(d) if args.debug else studio(d))
    print("wrote", args.output)


if __name__ == "__main__":
    main()
