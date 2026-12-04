"""Draws the game's application icon, the one the taskbar and the window show.

    python Art/AppIcon/app_icon.py [output image]

The icon is the tile of the logo's small lockup on the design canvas ("Logo 4 - Dart letters"): a navy
square with rounded corners and the accent Dart in its middle, the Dart as wide as half the tile. It is
drawn four times larger than the output and scaled down, which smooths its edges. The default output is
Assets/Squadra/Visuals/Textures/AppIcon.png, 1024 pixels square, which the Player settings use as the
default icon; Unity scales it down for each size the platform asks for. Needs Pillow.
"""

import pathlib
import sys

from PIL import Image, ImageDraw

SIZE = 1024
SUPERSAMPLE = 4

# The lockup's tile is 88 units with a corner radius of 24 and the Dart 44 units wide.
TILE_UNITS = 88.0
CORNER_UNITS = 24.0
DART_WIDTH_UNITS = 44.0

# The menus' focus color and accent (MenuLook.uss: --focus, --accent).
TILE_COLOR = (0x15, 0x1B, 0x3C, 255)
DART_COLOR = (0x5A, 0xA9, 0xFF, 255)

# The Dart of the logo, pointing up, in its own 84 x 90 box: the tip, the right foot, the notch, the left foot.
DART = [(42.0, 0.0), (84.0, 90.0), (42.0, 66.0), (0.0, 90.0)]
DART_BOX = (84.0, 90.0)

DEFAULT_OUTPUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/Squadra/Visuals/Textures/AppIcon.png"


def main():
    output = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_OUTPUT
    size = SIZE * SUPERSAMPLE
    unit = size / TILE_UNITS

    image = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((0, 0, size - 1, size - 1), radius=CORNER_UNITS * unit, fill=TILE_COLOR)

    scale = DART_WIDTH_UNITS / DART_BOX[0] * unit
    left = (size - DART_BOX[0] * scale) / 2.0
    top = (size - DART_BOX[1] * scale) / 2.0
    draw.polygon([(left + x * scale, top + y * scale) for x, y in DART], fill=DART_COLOR)

    image.resize((SIZE, SIZE), Image.LANCZOS).save(output)
    print(f"wrote {output}")


if __name__ == "__main__":
    main()
