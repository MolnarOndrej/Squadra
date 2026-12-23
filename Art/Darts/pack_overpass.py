"""Package the 60 Unity crops at native resolution, without re-rendering or scaling."""
from pathlib import Path
from PIL import Image

root = Path("Temp/DartFormations")
frames = [Image.open(root / f"sandbox-pass-{i}.png") for i in range(60)]
path = root / "selected.webp"
frames[0].save(path, save_all=True, append_images=frames[1:], lossless=True, method=2,
               duration=[33, 34, 33] * 20, loop=0)
with Image.open(path) as loop:
    assert loop.n_frames == len(frames)
    for i, original in enumerate(frames):
        loop.seek(i)
        assert loop.convert("RGB").tobytes() == original.convert("RGB").tobytes()
