"""Draws a part map: the concept image with every feature numbered, and a legend beside it saying what each
one is, what it does and how it joins its neighbors. The author corrects the map before modeling starts,
and from then on review feedback can name features by number. The author can also draw or correct the map
themselves in `part_map_editor.py`, which reads and writes the same file.

    python Art/ConceptToModel/part_map.py <map.json> <out.png>

map.json:
    {
      "image": "Art/Darts/reference/dart-concept-a2-interceptor.png",
      "crop": [40, 180, 860, 530],            optional: draw only this region (left, top, width, height)
      "scale": 2,                              optional: enlarge the image first (default 1)
      "plain": true,                           optional: repeat the image unmarked below, to check the marks
      "mirror_axis": 443,                      optional: the model's centre line, a row of the image
      "features": [
        {"n": 1, "at": [857, 444], "name": "sensor eye", "note": "glowing eye at the nose tip; shows the heading"},
        {"n": 2, "paths": [[[137, 288], [199, 305], [241, 296]]], "name": "panel seam", "note": "..."},
        {"n": 3, "points": [[118, 228], [138, 279]], "name": "fasteners", "note": "..."},
        ...
      ]
    }

Coordinates are in the original image's pixels. A feature is a spot ("at"), lines ("paths", each a list of
points; "path" for a single line) or a set of points ("points", such as fasteners), or several of these. Each
number is drawn in a ring beside its feature with a leader line, at "at" or else beside its first line's
middle; "offset" moves the ring. Every point of "points" is circled and carries the number; "size" is the
diameter of what the points mark (a screw head), in the original image's pixels, and sets the circles' size.

With "mirror_axis", the map is drawn for one half of the model and every feature is drawn again mirrored
across that row, since the model is symmetric even where the concept isn't quite: a feature on the centre line
is drawn as its half, up to the axis. "mirror": false keeps a feature on one side only, for one the model has
on one side. Entries may share a number: the legend lists the number once, with the first entry's name and
note.
"""

import argparse
import json
import textwrap

from PIL import Image, ImageDraw, ImageFont

RING = (255, 209, 102)       # the game's accent color, readable on dark concept art
PATH = (96, 232, 255)        # line features, apart from the leader lines
TEXT = (230, 236, 255)
PANEL = (17, 24, 35)


def font(size):
    try:
        return ImageFont.truetype("arial.ttf", size)
    except OSError:
        return ImageFont.load_default(size=size)


def paths_of(feature):
    return feature.get("paths", []) + ([feature["path"]] if "path" in feature else [])


def mirror_row(spec, feature):
    """The row a feature is mirrored across, or None."""
    return spec.get("mirror_axis") if feature.get("mirror", True) else None


def middle(path):
    half = len(path) // 2
    return path[half] if len(path) % 2 else [(a + b) / 2 for a, b in zip(path[half - 1], path[half])]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("map")
    parser.add_argument("out")
    args = parser.parse_args()
    spec = json.load(open(args.map, encoding="utf-8"))

    image = Image.open(spec["image"]).convert("RGB")
    left, top = 0, 0
    if "crop" in spec:
        left, top, w, h = spec["crop"]
        image = image.crop((left, top, left + w, top + h))
    scale = spec.get("scale", 1)
    if scale != 1:
        image = image.resize((image.width * scale, image.height * scale), Image.LANCZOS)

    label_font, legend_font, small_font = font(max(14, 9 * scale)), font(18), font(max(12, 6 * scale))
    radius = max(11, 7 * scale)
    plain = image.copy() if spec.get("plain") else None
    draw = ImageDraw.Draw(image)

    def place(point):
        return (point[0] - left) * scale, (point[1] - top) * scale

    def mark(feature, row):
        """Draws a feature's lines and points, mirrored across row if one is given."""
        flip = (lambda p: p) if row is None else (lambda p: [p[0], 2 * row - p[1]])
        label = str(feature["n"])
        for path in paths_of(feature):
            draw.line([place(flip(p)) for p in path], fill=PATH, width=max(2, scale), joint="curve")
            if row is not None:
                mx, my = place(flip(middle(path)))
                draw.text((mx + 4, my + 4), label, fill=PATH, font=small_font, anchor="lt")
        r = feature["size"] / 2 * scale if "size" in feature else max(5, 3 * scale)
        for px, py in (place(flip(p)) for p in feature.get("points", ())):
            draw.ellipse([px - r, py - r, px + r, py + r], outline=RING, width=2)
            draw.text((px + r + 2, py - r - 2), label, fill=RING, font=small_font, anchor="lb")

    for feature in spec["features"]:
        mark(feature, None)
        row = mirror_row(spec, feature)
        if row is not None:
            mark(feature, row)
        paths = paths_of(feature)
        if "at" in feature:
            anchor = feature["at"]
        elif paths:
            anchor = middle(paths[0])
        else:
            continue
        fx, fy = place(anchor)
        # Put the ring up and to the side, away from the feature, and keep it inside the picture.
        dx, dy = feature.get("offset", (2.2 * radius, -2.2 * radius))
        cx = min(max(fx + dx, radius + 2), image.width - radius - 2)
        cy = min(max(fy + dy, radius + 2), image.height - radius - 2)
        draw.line([(fx, fy), (cx, cy)], fill=RING, width=2)
        draw.ellipse([fx - 3, fy - 3, fx + 3, fy + 3], fill=RING)
        draw.ellipse([cx - radius, cy - radius, cx + radius, cy + radius], fill=PANEL, outline=RING, width=2)
        draw.text((cx, cy), str(feature["n"]), fill=TEXT, font=label_font, anchor="mm")

    # Legend beside the picture, one entry per number.
    lines, listed = [], set()
    for feature in spec["features"]:
        if feature["n"] in listed:
            continue
        listed.add(feature["n"])
        lines.append(("%d  %s" % (feature["n"], feature.get("name", "")), True))
        for part in textwrap.wrap(feature.get("note", ""), 52):
            lines.append(("    " + part, False))
    line_height = 24
    legend = Image.new("RGB", (560, max(image.height, 20 + line_height * len(lines))), PANEL)
    ldraw = ImageDraw.Draw(legend)
    y = 12
    for text, head in lines:
        ldraw.text((14, y), text, fill=RING if head else TEXT, font=legend_font)
        y += line_height
    if plain is not None:
        both = Image.new("RGB", (image.width, image.height * 2 + 8), PANEL)
        both.paste(image, (0, 0))
        both.paste(plain, (0, image.height + 8))
        image = both
    sheet = Image.new("RGB", (image.width + legend.width, max(image.height, legend.height)), PANEL)
    sheet.paste(image, (0, 0))
    sheet.paste(legend, (image.width, 0))
    sheet.save(args.out)
    print(args.out)


if __name__ == "__main__":
    main()
