"""Draws the Dart's markings, the stencils painted on its hull, as two pictures in model units which build_dart.py
(through dart_finish.py) projects onto it: its top, straight down onto the hull's upward faces, and the two sides of
its blue body, straight in onto each.

- R: light stencil paint: the hull number on each wing panel, "NO STEP", the warning triangles by the thruster
  ports and the hatch, and "SERVICE" with an arrow to the hatch. The hull's shader paints it off-white, or a dark
  grey on a light owner's paint, so it reads in every player's color.
- G: the yellow of the hazard chevrons, beside the engine collar and behind the gun bays.
- B: dark paint: the black between them, and, less of it, the unit's emblem and code on the spine and on the body's
  sides, a deep shade of the owner's paint, as the finish concepts paint them.

Unlike the surface detail (detail-map-model.json), the markings are not mirrored: text reads the same way on both
sides. On the top it reads from behind, as Dodge Practice's camera sees the Dart: the letters' tops toward the nose
(+x), the lines running from the left wing (+y) to the right. On the body's sides it reads upright, from whichever
side it is seen.

Run from the repository root with Python and Pillow:

    python Art/Darts/make_markings.py

It writes Art/Darts/markings.png and markings-sides.png and, to check where each marking lands,
renders/detail/markings-on-model-top.png (the markings over the model's own top view, renders/detail/model-top.png).
"""

import os

from PIL import Image, ImageChops, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Fonts", "Sora-Bold.ttf")
SMALL_FONT = os.path.join(HERE, "..", "..", "Assets", "Squadra", "Visuals", "Fonts", "Sora-SemiBold.ttf")
OUT = os.path.join(HERE, "markings.png")
SIDES_OUT = os.path.join(HERE, "markings-sides.png")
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
# On the spine, from the hatch back: the warning and the service arrow, pointing to it, then the unit's emblem and
# code, both drawn out along the hull, since the chase camera sees the spine at a low angle.
HATCH_WARNING = ((-0.102, 0.0), 0.012)
SERVICE = ((-0.1185, 0.0), 0.0068)
SERVICE_ARROW = ((-0.1335, 0.0), 0.0095)
EMBLEM = ((-0.196, 0.0), 0.030)
CODE = ((-0.2235, 0.0), 0.0074)
CODE_STRETCH = 1.4
# The body's sides, seen from the side: (x, z) of each marking's centre and its height, the emblem first and the
# code after it as they are read, so on the left side, whose nose points the other way, they change places.
SIDE_AREA = (-0.53, 0.0, 1.06, 0.1)      # left x, bottom z, width, height
SIDE_EMBLEM = ((-0.098, 0.0645), 0.0270)
SIDE_CODE = ((0.002, 0.0650), 0.0118)
# How much of the dark paint the emblem and the code take: a deep shade of the paint under them, not black.
EMBLEM_DARK = 0.70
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


def emblem_image(height, stretch=1.0):
    """The unit's emblem, after the finish concept's: an arrowhead over a diamond, between two pairs of swept wing
    bars. `stretch` narrows it by that much for its height."""
    h = height * SCALE
    half = 1.45 * h / stretch
    supersample = 4
    image = Image.new("L", (int(2 * half * supersample) + 2, int(h * supersample) + 2), 0)
    draw = ImageDraw.Draw(image)

    def at(u, v):       # u out from the middle, 1 at a wing's tip; v up, 0 to 1
        return (half * (1.0 + u)) * supersample, h * (1.0 - v) * supersample

    for sign in (-1, 1):
        for shape in (
                [(0.0, 1.0), (0.21, 0.20), (0.125, 0.20), (0.0, 0.66)],                   # the arrowhead's leg
                [(0.0, 0.44), (0.085, 0.24), (0.0, 0.0)],                                  # the diamond
                [(0.215, 0.44), (1.0, 0.92), (0.90, 0.70), (0.255, 0.30)],                 # the upper bar
                [(0.275, 0.24), (0.80, 0.56), (0.71, 0.36), (0.315, 0.10)]):               # the lower bar
            draw.polygon([at(sign * u, v) for u, v in shape], fill=255)
    return image.resize((image.width // supersample, image.height // supersample), Image.LANCZOS)


def arrow_image(height):
    """An arrow pointing up."""
    h = int(height * SCALE)
    w = int(h * 0.72)
    image = Image.new("L", (w + 1, h + 1), 0)
    draw = ImageDraw.Draw(image)
    draw.polygon([(w / 2, 0), (w, h * 0.46), (0, h * 0.46)], fill=255)
    draw.rectangle([w * 0.38, h * 0.40, w * 0.62, h], fill=255)
    return image


def shaded(image, amount):
    return image.point(lambda value: int(round(value * amount)))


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


def draw_sides():
    """The body's two sides as one picture: the right side, seen from the right with the nose to the right, over the
    left side, seen from the left with the nose to the left."""
    width, height = int(round(SIDE_AREA[2] * SCALE)), int(round(SIDE_AREA[3] * SCALE))
    dark = Image.new("L", (width, 2 * height), 0)
    middle = (SIDE_EMBLEM[0][0] + SIDE_CODE[0][0]) / 2
    for row, sign in ((0, 1), (1, -1)):
        for image, ((x, z), _) in ((emblem_image(SIDE_EMBLEM[1]), SIDE_EMBLEM),
                                   (text_image(UNIT_CODE + " //", SIDE_CODE[1]), SIDE_CODE)):
            # The same distance before and after the middle on both sides, in the way each is read.
            along = sign * middle + (x - middle)
            px = (along - (SIDE_AREA[0] if sign > 0 else -SIDE_AREA[0] - SIDE_AREA[2])) * SCALE
            py = row * height + (SIDE_AREA[1] + SIDE_AREA[3] - z) * SCALE
            dark.paste(shaded(image, EMBLEM_DARK), (int(px - image.width / 2), int(py - image.height / 2)))
    empty = Image.new("L", dark.size, 0)
    return Image.merge("RGB", (empty, empty, dark))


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
    (centre, height) = SERVICE
    place(light, text_image("SERVICE", height), centre)
    (centre, height) = SERVICE_ARROW
    place(light, arrow_image(height), centre)
    (centre, height) = EMBLEM
    place(black, shaded(emblem_image(height, stretch=2.0), EMBLEM_DARK), centre)
    (centre, height) = CODE
    code = text_image(UNIT_CODE, height)
    place(black, shaded(code.resize((code.width, int(code.height * CODE_STRETCH)), Image.LANCZOS), EMBLEM_DARK), centre)
    for patch in HAZARDS:
        hazard(yellow, black, patch)

    Image.merge("RGB", (light, yellow, black)).save(OUT, optimize=True)
    draw_sides().save(SIDES_OUT, optimize=True)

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
