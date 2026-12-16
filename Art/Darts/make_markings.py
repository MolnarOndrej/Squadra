"""Draws the Dart's markings, the stencils painted on its hull, as a picture of its top in model units, which
build_dart.py (through dart_finish.py) projects straight down onto the hull's upward faces:

- R: light stencil paint: the hull number on each wing panel, "NO STEP", the warning triangles by the thruster
  ports and the hatch, and the unit's emblem and code on the spine. The hull's shader paints it off-white, or a
  dark grey on a light owner's paint, so it reads in every player's color.
- G: the yellow of the hazard chevrons, beside the engine collar and behind the gun bays.
- B: the black between them.

Unlike the surface detail (detail-map-model.json), the markings are not mirrored: text reads the same way on both
sides. It reads from behind, as Dodge Practice's camera sees the Dart: the letters' tops toward the nose (+x), the
lines running from the left wing (+y) to the right.

Run from the repository root with Python and Pillow:

    python Art/Darts/make_markings.py

It writes Art/Darts/markings.png and, to check where each marking lands, renders/detail/markings-on-model-top.png
(the markings over the model's own top view, renders/detail/model-top.png).
"""

import os

from PIL import Image, ImageChops, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Fonts", "Sora-Bold.ttf")
SMALL_FONT = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Fonts", "Sora-SemiBold.ttf")
OUT = os.path.join(HERE, "markings.png")
MODEL_TOP = os.path.join(HERE, "renders", "detail", "model-top.png")
PREVIEW = os.path.join(HERE, "renders", "detail", "markings-on-model-top.png")

# The picture covers the model's top view as model-top.png does (left x, top y, width, height in model units),
# at about the atlas's own texel density, so a stencil's edge stays crisp at the Showcase's closest view.
AREA = (-0.53, 0.34, 1.06, 0.68)
SCALE = 4000                 # pixels per model unit
MODEL_TOP_SCALE = 1600       # model-top.png's

HULL_NUMBER = "07"
UNIT_CODE = "SQD-07"

# Where each marking sits (its centre, x and y in model units) and how tall its letters are (along x).
NUMBER = ((-0.378, 0.214), 0.040)
NO_STEP = ((-0.215, 0.104), 0.0062)
PORT_WARNING = ((-0.290, 0.186), 0.011)
HATCH_WARNING = ((-0.103, 0.0), 0.009)
EMBLEM = ((-0.205, 0.0), 0.016)
CODE = ((-0.240, 0.0), 0.0068)
# The chevrons' patches, (x0, x1, y0, y1), mirrored to both sides; their stripes' period across.
HAZARDS = [(-0.384, -0.345, 0.0425, 0.0550), (0.163, 0.177, 0.0445, 0.0640)]
HAZARD_PERIOD = 0.0095


def to_pixels(x, y):
    return (x - AREA[0]) * SCALE, (AREA[1] - y) * SCALE


def text_image(text, height, font_path=SMALL_FONT, stencil=False, spacing=0.08):
    """The text in white on black, upright, its capitals `height` model units tall; a stencil's ring letters
    keep two bridges, as a sprayed stencil's do."""
    cap = height * SCALE
    font = ImageFont.truetype(font_path, max(int(round(cap / 0.72)), 4))
    glyphs = []
    for char in text:
        box = font.getbbox(char)
        glyph = Image.new("L", (box[2] + 2, int(cap / 0.72 * 1.3) + 2), 0)
        ImageDraw.Draw(glyph).text((1 - box[0] if box[0] < 0 else 1, 1), char, font=font, fill=255)
        if stencil and char in "0O":
            ink = glyph.getbbox()
            if ink:
                middle = (ink[0] + ink[2]) / 2
                bridge = max(cap * 0.07, 2)
                ImageDraw.Draw(glyph).rectangle([middle - bridge / 2, 0, middle + bridge / 2, glyph.height], fill=0)
        glyphs.append((glyph, font.getlength(char) if char != " " else font.getlength(" ")))
    width = int(sum(advance for _, advance in glyphs) + cap * spacing * (len(glyphs) - 1)) + 4
    line = Image.new("L", (width, glyphs[0][0].height), 0)
    x = 2
    for glyph, advance in glyphs:
        line.paste(glyph, (int(round(x)), 0), glyph)
        x += advance + cap * spacing
    return line.crop(line.getbbox())


def triangle_image(height, with_mark=True):
    """A warning triangle, outlined, with an exclamation mark."""
    size = int(height * SCALE)
    image = Image.new("L", (size, size), 0)
    draw = ImageDraw.Draw(image)
    top, left, right = (size / 2, 0), (0, size - 1), (size - 1, size - 1)
    draw.polygon([top, right, left], fill=255)
    inset = size * 0.16
    draw.polygon([(size / 2, inset * 1.8), (size - 1 - inset, size - 1 - inset * 0.7),
                  (inset, size - 1 - inset * 0.7)], fill=0)
    if with_mark:
        w = size * 0.09
        draw.rectangle([size / 2 - w / 2, size * 0.40, size / 2 + w / 2, size * 0.70], fill=255)
        draw.rectangle([size / 2 - w / 2, size * 0.76, size / 2 + w / 2, size * 0.84], fill=255)
    return image


def emblem_image(height):
    """The unit's emblem: a chevron with swept wings over a bar, as a squadron's crest."""
    h = height * SCALE
    w = h * 1.9
    image = Image.new("L", (int(w) + 2, int(h) + 2), 0)
    draw = ImageDraw.Draw(image)
    cx = w / 2
    # The chevron, its point up (toward the nose once turned).
    draw.polygon([(cx, 0), (cx + h * 0.42, h * 0.78), (cx, h * 0.52), (cx - h * 0.42, h * 0.78)], fill=255)
    # The wings, swept back from the chevron's shoulders.
    for sign in (-1, 1):
        draw.polygon([(cx + sign * h * 0.30, h * 0.40), (cx + sign * w * 0.50, h * 0.30),
                      (cx + sign * w * 0.44, h * 0.48), (cx + sign * h * 0.36, h * 0.62)], fill=255)
    draw.rectangle([cx - h * 0.42, h * 0.86, cx + h * 0.42, h * 0.98], fill=255)
    return image


def place(channel, image, centre):
    """Lays the upright image on the picture turned so its top faces the nose (+x) and it reads toward -y."""
    turned = image.rotate(-90, expand=True, resample=Image.BICUBIC)
    px, py = to_pixels(*centre)
    channel.paste(ImageChops.lighter(channel.crop((int(px - turned.width / 2), int(py - turned.height / 2),
                                                   int(px - turned.width / 2) + turned.width,
                                                   int(py - turned.height / 2) + turned.height)), turned),
                  (int(px - turned.width / 2), int(py - turned.height / 2)))


def both_sides(centre):
    x, y = centre
    return [(x, y), (x, -y)] if y else [(x, y)]


def hazard(yellow, black, patch):
    """Diagonal yellow and black stripes over the patch, on both sides, slanting the same way on each."""
    x0, x1, y0, y1 = patch
    for sy in (1, -1):
        left, top = to_pixels(x0, max(sy * y0, sy * y1))
        right, bottom = to_pixels(x1, min(sy * y0, sy * y1))
        period = HAZARD_PERIOD * SCALE
        stripes = Image.new("L", (int(right - left), int(bottom - top)), 0)
        draw = ImageDraw.Draw(stripes)
        for k in range(-int(stripes.height / period) - 2, int(stripes.width / period) + 2):
            a = k * period
            draw.polygon([(a, 0), (a + period / 2, 0), (a + period / 2 + stripes.height, stripes.height),
                          (a + stripes.height, stripes.height)], fill=255)
        frame = Image.new("L", stripes.size, 255)
        yellow.paste(stripes, (int(left), int(top)))
        black.paste(ImageChops.subtract(frame, stripes), (int(left), int(top)))


def main():
    size = (int(round(AREA[2] * SCALE)), int(round(AREA[3] * SCALE)))
    light = Image.new("L", size, 0)
    yellow = Image.new("L", size, 0)
    black = Image.new("L", size, 0)

    (centre, height) = NUMBER
    number = text_image(HULL_NUMBER, height, FONT, stencil=True, spacing=0.10)
    for c in both_sides(centre):
        place(light, number, c)
    (centre, height) = NO_STEP
    for c in both_sides(centre):
        place(light, text_image("// NO STEP //", height), c)
    (centre, height) = PORT_WARNING
    for c in both_sides(centre):
        place(light, triangle_image(height), c)
    (centre, height) = HATCH_WARNING
    place(light, triangle_image(height), centre)
    (centre, height) = EMBLEM
    place(light, emblem_image(height), centre)
    (centre, height) = CODE
    place(light, text_image(UNIT_CODE, height), centre)
    for patch in HAZARDS:
        hazard(yellow, black, patch)

    Image.merge("RGB", (light, yellow, black)).save(OUT, optimize=True)

    # The check: the markings over the model's top view, at that picture's scale.
    if os.path.exists(MODEL_TOP):
        top = Image.open(MODEL_TOP).convert("RGB")
        small = [channel.resize(top.size, Image.LANCZOS) for channel in (light, yellow, black)]
        top.paste((235, 232, 220), (0, 0), small[0])
        top.paste((240, 180, 20), (0, 0), small[1])
        top.paste((15, 15, 15), (0, 0), small[2])
        top.save(PREVIEW, optimize=True)
    print("Squadra: drew the Dart's markings, %dx%d" % size)


if __name__ == "__main__":
    main()
