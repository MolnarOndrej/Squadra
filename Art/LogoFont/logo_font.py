"""Builds the font the main menu's logo is set in: Sora Bold with its A drawn as the Dart.

    python Art/LogoFont/logo_font.py [--width FRACTION] [--left UNITS] [--right UNITS] [--kern PAIR=UNITS ...] [--output FONT]

The font holds only the logo's letters, S, Q, U, D and R as Sora Bold draws them and A as the Dart: an
arrowhead pointing up, as tall as the capitals, its feet on the baseline and its tail notch between them. So the logo is plain text, SQUADRA, and the Dart is spaced by its
side bearings and the kerning pairs below as any letter is. Sora's own kerning is dropped, since it was made
for its A. The default output is Assets/Squadra/Visuals/Fonts/SquadraLogo-Bold.ttf. Needs fontTools.

Sora is under the SIL Open Font License 1.1 with no Reserved Font Name; this derived font is under the same
license (Visuals/Fonts/Sora-OFL.txt), named Squadra Logo so that it is not taken for Sora itself.
"""

import argparse
import pathlib

from fontTools import subset
from fontTools.feaLib.builder import addOpenTypeFeaturesFromString
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont

ROOT = pathlib.Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Assets/Squadra/Visuals/Fonts/Sora-Bold.ttf"
DEFAULT_OUTPUT = ROOT / "Assets/Squadra/Visuals/Fonts/SquadraLogo-Bold.ttf"

LETTERS = "SQUADR"

# The Dart's outline from its center, y pointing down: the tip, the right foot, the notch, the left foot, across
# as fractions of its width and up and down as fractions of its height.
DART = [(0.0, -0.5), (0.5, 0.5), (0.0, 0.3), (-0.5, 0.5)]

# The Dart's width as a fraction of its height, chosen by eye beside the broad round capitals.
WIDTH = 0.80

# The gaps beside the Dart in font units (1000 to the em), left and right, and the pairs kerned around it,
# chosen by eye on sheets of variants at the logo's size. The Dart's sides are steeper than Sora's A, so it
# needs wider gaps than the A's to look as far from its neighbors; the left gap is wider by the difference
# between U's right gap and D's left one, so that it stands as far from U as from D, and R, whose leg reaches
# out at the baseline, is kerned away from it.
LEFT = 77
RIGHT = 63
KERNING = {"RA": 40}


def build(width_fraction, left, right, kerning, output):
    font = TTFont(SOURCE)

    options = subset.Options()
    options.layout_features = []      # no Sora kerning: its pairs were made for its own A
    options.name_IDs = ["*"]
    options.notdef_outline = True
    options.hinting = True
    subsetter = subset.Subsetter(options)
    subsetter.populate(text=LETTERS + " ")
    subsetter.subset(font)

    cap = font["OS/2"].sCapHeight
    glyph_name = font.getBestCmap()[ord("A")]
    width = width_fraction * cap
    center_x = left + width / 2.0
    center_y = cap / 2.0

    pen = TTGlyphPen(None)
    points = [(round(center_x + x * width), round(center_y - y * cap)) for x, y in DART]
    # TrueType fills contours drawn clockwise; this order is.
    pen.moveTo(points[0])
    for point in points[1:]:
        pen.lineTo(point)
    pen.closePath()
    glyph = pen.glyph()
    font["glyf"][glyph_name] = glyph
    glyph.recalcBounds(font["glyf"])
    font["hmtx"][glyph_name] = (round(left + width + right), glyph.xMin)

    if kerning:
        cmap = font.getBestCmap()
        rules = " ".join(
            f"pos {cmap[ord(pair[0])]} {cmap[ord(pair[1])]} {units};" for pair, units in kerning.items())
        addOpenTypeFeaturesFromString(font, f"languagesystem DFLT dflt; languagesystem latn dflt; feature kern {{ {rules} }} kern;")

    rename(font)
    font.save(output)
    return output


def rename(font):
    names = font["name"]
    for record in list(names.names):
        if record.nameID in (1, 3, 4, 6, 16, 17, 21, 22):
            names.removeNames(nameID=record.nameID)
    family, style = "Squadra Logo", "Bold"
    for platform, encoding, language in ((3, 1, 0x409), (1, 0, 0)):
        names.setName(family, 1, platform, encoding, language)
        names.setName(style, 2, platform, encoding, language)
        names.setName(f"{family} {style}; derived from Sora Bold 2.000", 3, platform, encoding, language)
        names.setName(f"{family} {style}", 4, platform, encoding, language)
        names.setName("SquadraLogo-Bold", 6, platform, encoding, language)
    copyright = names.getDebugName(0)
    names.setName(copyright + " Modified by the Squadra project: the logo's letters only, A drawn as the Dart.",
                  0, 3, 1, 0x409)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--width", type=float, default=WIDTH)
    parser.add_argument("--left", type=int, default=LEFT)
    parser.add_argument("--right", type=int, default=RIGHT)
    parser.add_argument("--kern", action="append", default=None, metavar="PAIR=UNITS")
    parser.add_argument("--output", type=pathlib.Path, default=DEFAULT_OUTPUT)
    args = parser.parse_args()
    kerning = KERNING if args.kern is None else {
        pair: int(units) for pair, units in (item.split("=") for item in args.kern if item)}
    print(f"wrote {build(args.width, args.left, args.right, kerning, args.output)}")


if __name__ == "__main__":
    main()
