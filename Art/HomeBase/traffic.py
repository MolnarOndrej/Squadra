"""What moves about the base: the tram, carts, shuttles and the crew. Their fronts point along Y, their feet at height 0."""

import math

from kit import (ACCENT, AMBER, ARMOR_SMALL, COPPER, DARK, DARK_PLATES, LAMP, PLAIN, PLAIN_LIGHT, RIBBED, STEEL, WINDOW, WORKS_SMALL, YELLOW, Part,
                 outline, rectangle, trim)


def lengthwise(y0, y1):
    """The frames of a body drawn along Y, its outline as (x, z)."""
    return [((0, y0, 0), (-1, 0, 0), (0, 0, 1), 0.0), ((0, y1, 0), (-1, 0, 0), (0, 0, 1), y1 - y0)]


def body(part, corners, looks, y0, y1, chamfer=0.008, ends=PLAIN):
    """A body with the same outline all along; <corners> anticlockwise as seen from behind, mirrored for the frame."""
    part.sweep(lengthwise(y0, y1), outline(corners, looks, chamfer), ends)


def tram():
    """One car of the ring's tram: low, glazed along both sides, with a bogie at each end."""
    part = Part("Tram", 51)
    side = trim("TallWindows", "Light")
    shape = [(-0.066, 0.012), (0.066, 0.012), (0.078, 0.035), (0.074, 0.105), (0.050, 0.128), (-0.050, 0.128), (-0.074, 0.105), (-0.078, 0.035)]
    looks = [DARK, DARK, side, PLAIN_LIGHT, ARMOR_SMALL, PLAIN_LIGHT, side, DARK]
    body(part, shape, looks, -0.23, 0.23)
    for s in (-1, 1):
        part.block((0, s * 0.245, 0.022), (0.115, 0.04, 0.085), PLAIN_LIGHT, chamfer=0.010)
        part.block((0, s * 0.15, 0), (0.10, 0.08, 0.02), DARK)
        with part.detail():
            for x in (-0.035, 0.035):
                part.glow((x, s * 0.266, 0.045), (0.018, 0.004, 0.010), LAMP if s > 0 else AMBER)
    for k in range(3):
        part.block((0, -0.13 + k * 0.13, 0.127), (0.055, 0.07, 0.012), WORKS_SMALL)
    return [part]


def cart():
    """A small cargo cart, with a container on its bed."""
    part = Part("Cart", 52)
    draw_cart(part, True)
    return [part]


def draw_cart(part, loaded):
    """The cart, also for those that stand parked in a model."""
    part.block((0, 0, 0.012), (0.062, 0.17, 0.018), DARK)
    part.block((0, 0.065, 0.028), (0.058, 0.040, 0.036), YELLOW, taper=0.005, chamfer=0.005)
    if loaded:
        part.block((0, -0.025, 0.030), (0.054, 0.105, 0.046), RIBBED, chamfer=0.004)
    with part.detail():
        for x in (-0.026, 0.026):
            for y in (-0.055, 0.0, 0.060):
                part.block((x, y, 0), (0.014, 0.026, 0.024), DARK)
            part.glow((x * 0.7, 0.087, 0.030), (0.010, 0.004, 0.008), LAMP)
        part.glow((0, 0.082, 0.052), (0.044, 0.010, 0.010), WINDOW)
        part.glow((0, 0.055, 0.064), (0.010, 0.010, 0.008), AMBER)


def figure(part, foot, yaw, look=PLAIN_LIGHT):
    """Somebody of the crew who stands in a model, seen from afar: legs, body and head."""
    with part.at(foot, yaw):
        part.crate(0.017, 0.011, 0.030, DARK, DARK)
        part.crate_at((0, 0, 0.030), (0.024, 0.013, 0.026), look)
        part.crate_at((0, 0, 0.056), (0.012, 0.012, 0.014), PLAIN_LIGHT)


def shuttle():
    """A stubby transport: a hold between two engine pods, with a glazed nose. No wings, since nothing here flies in air."""
    part = Part("Shuttle", 53)
    hold = [(-0.075, 0.045), (0.075, 0.045), (0.095, 0.075), (0.090, 0.150), (0.055, 0.185), (-0.055, 0.185), (-0.090, 0.150), (-0.095, 0.075)]
    side = trim("Hatches", "Light")
    body(part, hold, [DARK_PLATES, DARK_PLATES, side, PLAIN_LIGHT, ARMOR_SMALL, PLAIN_LIGHT, side, DARK_PLATES], -0.17, 0.13, 0.010)
    # The nose, narrowing.
    frames = [((0, 0.127, 0.115), (-1, 0, 0), (0, 0, 1), 0.0, (1, 1)), ((0, 0.20, 0.108), (-1, 0, 0), (0, 0, 1), 0.07, (0.82, 0.78)),
              ((0, 0.255, 0.098), (-1, 0, 0), (0, 0, 1), 0.13, (0.52, 0.42))]
    part.sweep(frames, outline([(x, z - 0.115) for x, z in hold], ARMOR_SMALL, 0.010), PLAIN_LIGHT)
    for x in (-0.030, 0.0, 0.030):
        part.beam((x * 1.1, 0.185, 0.172), (x * 0.85, 0.232, 0.140), 0.026, 0.006, WINDOW, 0, True)
    for s in (-1, 1):  # engine pods on short arms
        part.beam((s * 0.08, -0.06, 0.115), (s * 0.15, -0.06, 0.115), 0.07, 0.035, PLAIN, 0.005, False)
        pod = [(s * 0.155 + 0.040 * math.cos(math.pi * k / 4 + 0.39), 0.115 + 0.040 * math.sin(math.pi * k / 4 + 0.39)) for k in range(8)]
        body(part, pod, ARMOR_SMALL, -0.18, 0.06, 0.004)
        part.block((s * 0.155, -0.19, 0.088), (0.052, 0.03, 0.054), DARK)
        with part.detail():
            part.glow((s * 0.155, -0.206, 0.100), (0.034, 0.004, 0.030), ACCENT)
            part.glow((s * 0.155, 0.062, 0.110), (0.012, 0.006, 0.012), AMBER if s < 0 else LAMP)
        part.beam((s * 0.06, 0.05, 0.045), (s * 0.085, 0.07, 0.004), 0.012, 0.012, STEEL)
        part.beam((s * 0.06, -0.11, 0.045), (s * 0.085, -0.13, 0.004), 0.012, 0.012, STEEL)
    part.block((0, -0.06, 0.184), (0.07, 0.14, 0.014), WORKS_SMALL)
    return [part]


def crew():
    """Somebody in a suit. A few pixels tall, so only the parts that read: legs, body, pack and a light helmet."""
    part = Part("Crew", 54)
    part.block((0, 0, 0.028), (0.020, 0.013, 0.026), PLAIN_LIGHT, taper=-0.001)
    part.block((-0.006, 0, 0), (0.008, 0.010, 0.031), PLAIN)
    part.block((0.006, 0, 0), (0.008, 0.010, 0.031), PLAIN)
    part.block((0, -0.0095, 0.032), (0.015, 0.008, 0.021), YELLOW)
    part.block((0, 0, 0.053), (0.013, 0.013, 0.015), PLAIN_LIGHT, taper=0.002)
    for s in (-1, 1):
        part.block((s * 0.0125, 0.002, 0.029), (0.006, 0.008, 0.024), PLAIN_LIGHT)
    part.glow((0, 0.0062, 0.059), (0.009, 0.001, 0.006), WINDOW)
    return [part]


MODELS = {"Tram": tram, "Cart": cart, "Shuttle": shuttle, "Crew": crew}
