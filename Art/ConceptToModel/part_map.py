"""Draws a part map: the concept image with every feature numbered, and a legend beside it saying what each
one is, what it does and how it joins its neighbors. The author corrects the map before modeling starts,
and from then on review feedback can name features by number.

    python Art/ConceptToModel/part_map.py <map.json> <out.png>

map.json:
    {
      "image": "Art/Darts/reference/dart-concept-a2-interceptor.png",
      "crop": [40, 180, 860, 530],            optional: draw only this region
      "scale": 2,                              optional: enlarge the image first (default 1)
      "features": [
        {"n": 1, "at": [857, 444], "name": "sensor eye", "note": "glowing eye at the nose tip; shows the heading"},
        {"n": 2, "at": [640, 401], "name": "gun", "note": "fixed, forward; fed by a pipe from the hull"},
        ...
      ]
    }

"at" is in the original image's pixels. Each number is drawn in a ring beside its feature with a leader line,
so the feature itself stays visible.
"""

import argparse
import json
import textwrap

from PIL import Image, ImageDraw, ImageFont

RING = (255, 209, 102)       # the game's accent color, readable on dark concept art
TEXT = (230, 236, 255)
PANEL = (17, 24, 35)


def font(size):
    try:
        return ImageFont.truetype("arial.ttf", size)
    except OSError:
        return ImageFont.load_default(size=size)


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

    label_font, legend_font = font(max(14, 9 * scale)), font(18)
    radius = max(11, 7 * scale)
    draw = ImageDraw.Draw(image)
    for feature in spec["features"]:
        fx, fy = (feature["at"][0] - left) * scale, (feature["at"][1] - top) * scale
        # Put the ring up and to the side, away from the feature, and keep it inside the picture.
        dx, dy = feature.get("offset", (2.2 * radius, -2.2 * radius))
        cx = min(max(fx + dx, radius + 2), image.width - radius - 2)
        cy = min(max(fy + dy, radius + 2), image.height - radius - 2)
        draw.line([(fx, fy), (cx, cy)], fill=RING, width=2)
        draw.ellipse([fx - 3, fy - 3, fx + 3, fy + 3], fill=RING)
        draw.ellipse([cx - radius, cy - radius, cx + radius, cy + radius], fill=PANEL, outline=RING, width=2)
        draw.text((cx, cy), str(feature["n"]), fill=TEXT, font=label_font, anchor="mm")

    # Legend beside the picture.
    lines = []
    for feature in spec["features"]:
        head = "%d  %s" % (feature["n"], feature["name"])
        lines.append((head, True))
        for part in textwrap.wrap(feature.get("note", ""), 52):
            lines.append(("    " + part, False))
    line_height = 24
    legend = Image.new("RGB", (560, max(image.height, 20 + line_height * len(lines))), PANEL)
    ldraw = ImageDraw.Draw(legend)
    y = 12
    for text, head in lines:
        ldraw.text((14, y), text, fill=RING if head else TEXT, font=legend_font)
        y += line_height
    sheet = Image.new("RGB", (image.width + legend.width, max(image.height, legend.height)), PANEL)
    sheet.paste(image, (0, 0))
    sheet.paste(legend, (image.width, 0))
    sheet.save(args.out)
    print(args.out)


if __name__ == "__main__":
    main()
