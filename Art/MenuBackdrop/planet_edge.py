"""Makes the main menu's planet edge image from a generated reference.

    python Art/MenuBackdrop/planet_edge.py <reference image> [output image]

The reference is a greyscale picture of a planet's horizon on black, made with Codex (see AGENTS.md >
Art pipeline): a large circular arc in the bottom-right corner, a dark night side below it, a thin lit
rim and a soft glow above. This script finds the rim, fits a circle to it and redraws the reference so
that its planet lands exactly where the menu expects it: in the 960 x 480 panel-pixel box MainMenu.uss
gives the planet edge, with the center and radius PlanetEdge.cs flies its formation around. Below the
rim the result is opaque and dark; above it, white whose alpha is the glow, fading out before the box's
edges. MainMenu.uss tints it with the accent color.

The default output is Assets/Squadra/Visuals/Textures/MenuPlanetEdge.png. Needs numpy and Pillow.
"""

import pathlib
import sys

import numpy as np
from PIL import Image

# The box and the planet in it, in panel pixels; keep them equal to PlanetEdge.cs.
BOX = (960.0, 480.0)
CENTER = (1013.0, 1816.0)
RADIUS = 1467.0

# The image is drawn at a little over twice the box, for windows larger than 1080p.
OUTPUT_SIZE = (2048, 1024)

# The night side: this grey at the rim, darkening to the deeper value far inside. Tinted with the accent in
# linear color space, the deeper value reads as the menu's background color.
NIGHT_AT_RIM = 0.19
NIGHT_DEEP = 0.10
NIGHT_FADE = 90.0  # panel pixels

# The glow fades out completely this far above the rim (panel pixels), so the box never shows.
GLOW_REACH = 200.0

# Inside the planet only the rim's own light is taken from the reference, this deep (panel pixels); the
# rest of the night side is drawn here, plain and dark.
RIM_DEPTH = 6.0

DEFAULT_OUTPUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/Squadra/Visuals/Textures/MenuPlanetEdge.png"


def find_rim(light):
    """The brightest point of each column where the rim shows: the horizon's points."""
    rows = np.argmax(light, axis=0)
    peaks = light[rows, np.arange(light.shape[1])]
    keep = peaks > 0.5 * peaks.max()
    xs = np.arange(light.shape[1])[keep].astype(np.float64)
    ys = rows[keep].astype(np.float64)
    return xs, ys


def fit_circle(xs, ys):
    """A least-squares circle through the points, dropping strays over a few rounds."""
    for _ in range(4):
        a = np.column_stack([xs, ys, np.ones_like(xs)])
        b = xs * xs + ys * ys
        (p, q, c), *_ = np.linalg.lstsq(a, b, rcond=None)
        cx, cy = p / 2.0, q / 2.0
        r = np.sqrt(c + cx * cx + cy * cy)
        residual = np.abs(np.hypot(xs - cx, ys - cy) - r)
        limit = max(2.5 * np.median(residual), 1.0)
        if np.all(residual <= limit):
            break
        xs, ys = xs[residual <= limit], ys[residual <= limit]
    return cx, cy, r


def sample(image, xs, ys):
    """The image at fractional pixel positions, blending the four nearest pixels; black outside it."""
    height, width = image.shape
    x0, y0 = np.floor(xs).astype(int), np.floor(ys).astype(int)
    fx, fy = xs - x0, ys - y0
    result = np.zeros_like(xs)
    for dx, dy, weight in ((0, 0, (1 - fx) * (1 - fy)), (1, 0, fx * (1 - fy)), (0, 1, (1 - fx) * fy), (1, 1, fx * fy)):
        px, py = x0 + dx, y0 + dy
        valid = (px >= 0) & (px < width) & (py >= 0) & (py < height)
        result[valid] += weight[valid] * image[py[valid], px[valid]]
    return result


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    source = Image.open(sys.argv[1]).convert("L")
    output = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else DEFAULT_OUTPUT

    light = np.asarray(source, dtype=np.float64) / 255.0
    xs, ys = find_rim(light)
    cx, cy, r = fit_circle(xs, ys)
    print(f"reference {source.size[0]} x {source.size[1]}: rim center ({cx:.0f}, {cy:.0f}), radius {r:.0f}")

    # Redraw the reference about the planet's center so that its circle lands on the menu's, scaled alike
    # across and along the rim. Angles count clockwise from straight up. The menu's box may show more of the
    # rim than the reference does: beyond the angles where the reference has the rim and its glow, the
    # nearest such angle is drawn.
    reach = GLOW_REACH * r / RADIUS
    angles = np.arctan2(xs - cx, cy - ys)
    tops_x = cx + (r + reach) * np.sin(angles)
    tops_y = cy - (r + reach) * np.cos(angles)
    covered = (tops_x >= 0) & (tops_x < light.shape[1]) & (tops_y >= 0) & (tops_y < light.shape[0])
    if not np.any(covered):
        sys.exit("the reference shows no stretch of rim with its glow above it")
    lowest, highest = angles[covered].min(), angles[covered].max()

    width, height = OUTPUT_SIZE
    per_panel = width / BOX[0]
    target_center = np.array(CENTER) * per_panel
    y, x = np.mgrid[0:height, 0:width].astype(np.float64)
    distance = np.hypot(x - target_center[0], y - target_center[1]) / per_panel
    angle = np.clip(np.arctan2(x - target_center[0], target_center[1] - y), lowest, highest)
    light = sample(light, cx + distance * r / RADIUS * np.sin(angle), cy - distance * r / RADIUS * np.cos(angle))

    # How far each pixel is inside the planet (negative above it), in output and panel pixels.
    inside = (RADIUS - distance) * per_panel
    above = np.clip(-inside, 0.0, None) / per_panel

    # Black in the reference is empty space: lift its faint floor to nothing.
    floor = np.percentile(light[above > GLOW_REACH], 99) if np.any(above > GLOW_REACH) else 0.0
    glow = np.clip((light - floor) / (1.0 - floor), 0.0, 1.0)
    glow *= np.clip(1.0 - above / GLOW_REACH, 0.0, 1.0) ** 2

    planet = np.clip(inside + 0.5, 0.0, 1.0)
    depth = np.clip(inside, 0.0, None) / per_panel
    night = NIGHT_DEEP + (NIGHT_AT_RIM - NIGHT_DEEP) * np.exp(-depth / NIGHT_FADE)
    night = np.clip(night + glow * np.clip(1.0 - depth / RIM_DEPTH, 0.0, 1.0), 0.0, 1.0)

    alpha = planet + (1.0 - planet) * glow
    value = np.where(alpha > 0.0, (planet * night + (1.0 - planet) * glow) / np.maximum(alpha, 1e-6), 1.0)

    pixels = np.dstack([value, value, value, alpha])
    Image.fromarray(np.round(pixels * 255.0).astype(np.uint8), "RGBA").save(output)
    print(f"wrote {output}")


if __name__ == "__main__":
    main()
