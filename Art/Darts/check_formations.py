"""Check the staged, full-size poses saved by ReviewFormations.cs. Run from the project root."""
import csv
from itertools import combinations
from pathlib import Path
import sys

root = Path("Temp/DartFormations")
sys.path.insert(0, str(root / "deps"))
from shapely import MultiPoint, box, union_all
from shapely.affinity import rotate, scale, translate


def rows(path):
    with path.open() as f:
        return [tuple(map(float, row)) for row in csv.reader(f)]


samples = {"mission": (60, 2), "sandbox": (131, 5), "sandbox-orbit": (64, 1), "sandbox-battle": (128, 1)}
expected = {}
for group, totals in samples.items():
    scene, _, suffix = group.partition("-")
    for variant in ["21", "24", "28"] + ([] if suffix else ["control"]):
        expected[f"{scene}-{variant}" + (f"-{suffix}" if suffix else "")] = totals

for name, totals in expected.items():
    path = root / f"{name}-labels.csv"
    scene, variant, *_ = name.split("-")
    length = .24 if variant == "control" else int(variant) / 100
    outline = MultiPoint(rows(root / f"{scene}-shape.csv")).convex_hull
    hull = scale(outline, length, length, origin=(0, 0))
    poses = rows(root / f"{name}.csv")
    ships = [translate(rotate(hull, angle, origin=(0, 0), use_radians=True), x, y)
             for x, y, angle in poses]
    labels = [box(*bounds) for bounds in rows(path)]
    assert (len(ships), len(labels)) == totals, name
    gaps = [a.distance(b) for a, b in combinations(ships, 2)]
    clearance = min(a.distance(b) for a in ships for b in labels)
    print(f"{name:23} {len(ships):3} hulls {len(labels)} labels   touching pairs {gaps.count(0):3}"
          f"   nearest hull {min(gaps):.4f}   nearest label {clearance:.4f}")
    if variant != "control":
        assert min(gaps) > 0 and clearance > 0

# Allow crossings only across different flight planes. Measure how much of
# each lower hull stays visible, even where several upper silhouettes overlap.

def check_layers(name, totals, frames):
    low = {int(i) for (i,) in rows(root / f"{name}-low.csv")}
    labels = [box(*bounds) for bounds in rows(root / f"{name}-labels.csv")]
    hull = scale(MultiPoint(rows(root / "sandbox-shape.csv")).convex_hull, .24, .24, origin=(0, 0))
    gaps, fractions, clearances = [], [], []
    for frame in frames:
        positions = rows(root / f"{frame}.csv")
        assert (len(positions), len(labels)) == totals
        planes = [[], []]
        for i, (x, y, angle) in enumerate(positions):
            ship = translate(rotate(hull, angle, origin=(0, 0), use_radians=True), x, y)
            planes[i in low].append(ship)
            clearances.extend(ship.distance(label) for label in labels)
        for plane in planes:
            gaps.append(min(a.distance(b) for a, b in combinations(plane, 2)))
        for ship in planes[1]:
            nearby = [a for a in planes[0] if a.intersects(ship)]
            if nearby:
                fractions.append(ship.difference(union_all(nearby)).area / ship.area)
    print(f"{name} {len(frames)} frames, lower {len(low)}, in-plane gap {min(gaps):.4f}, "
          f"nearest label {min(clearances):.4f}, least visible lower outline {min(fractions, default=1):.1%}")
    assert min(gaps) > 0 and min(clearances) > 0 and min(fractions, default=1) > .5

for layout in ("layers", "light", "free"):
    for suffix in ("", "-orbit", "-battle"):
        name = "sandbox-" + layout + suffix
        if layout == "light":
            assert rows(root / f"{name}.csv") == rows(root / f"sandbox-layers{suffix}.csv")
        frames = [f"sandbox-pass-{i}" for i in range(60)] if name == "sandbox-light-orbit" else [name]
        check_layers(name, samples["sandbox" + suffix], frames)
