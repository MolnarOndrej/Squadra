"""Works out the camera a concept image was drawn from, so the model can be rendered from the same view and
the two compared one above the other.

    python Art/ConceptToModel/solve_camera.py <landmarks.json>

landmarks.json:
    {
      "size": [840, 520],                      the region of the concept the landmarks are measured in
      "points": [
        {"name": "nose tip", "model": [0.507, 0, 0], "image": [800, 45]},
        {"name": "nozzle", "model": [-0.459, 0, 0], "image": [150, 325]},
        ...                                      at least five, spread over the object
      ],
      "guess": {"camera": [-1.2, -0.8, 0.8], "target": [0, 0, 0]}   optional starting point
    }

"model" is in the model's units and axes (for the Dart: nose along +X, its left along +Y, top along +Z);
"image" is in pixels of the region, from its top-left corner. Prints the camera's direction from its target,
the target, the roll (degrees, about the view axis), and the scale (pixels per unit at the target) with the
equivalent lens for a 36 mm sensor, plus the error at each landmark. A concept painted nearly flat solves to
a very distant camera: render it orthographic, at that scale.

Feed the result to the look script's concept comparison: an orthographic camera at target + direction,
looking at the target, rolled by the roll, its ortho scale = region width / scale.
"""

import argparse
import json
import math

import numpy as np


def basis(camera, target, roll):
    forward = target - camera
    forward /= np.linalg.norm(forward)
    right = np.cross(forward, [0.0, 0.0, 1.0])
    right /= np.linalg.norm(right)
    up = np.cross(right, forward)
    c, s = math.cos(roll), math.sin(roll)
    return forward, c * right + s * up, -s * right + c * up


def project(params, model, size):
    camera, target, roll, focal = params[0:3], params[3:6], params[6], params[7]
    forward, right, up = basis(camera, target, roll)
    d = model - camera
    depth = d @ forward
    return np.stack([size[0] / 2 + focal * (d @ right) / depth, size[1] / 2 - focal * (d @ up) / depth], axis=1)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("landmarks")
    args = parser.parse_args()
    spec = json.load(open(args.landmarks, encoding="utf-8"))
    size = spec["size"]
    model = np.array([p["model"] for p in spec["points"]], dtype=float)
    image = np.array([p["image"] for p in spec["points"]], dtype=float)
    if len(model) < 5:
        raise SystemExit("Give at least five landmarks.")
    guess = spec.get("guess", {})
    camera = np.array(guess.get("camera", [-1.2, -0.8, 0.8]), dtype=float)
    target = np.array(guess.get("target", model.mean(axis=0)), dtype=float)
    params = np.concatenate([camera, target, [0.0, size[0] * 1.5]])

    def residual(p):
        return (project(p, model, size) - image).ravel()

    damping = 1e-2
    for _ in range(1000):  # Levenberg-Marquardt with a numerical Jacobian
        r = residual(params)
        jacobian = np.empty((r.size, params.size))
        for i in range(params.size):
            step = np.zeros_like(params)
            step[i] = 1e-6 * max(1.0, abs(params[i]))
            jacobian[:, i] = (residual(params + step) - r) / step[i]
        normal = jacobian.T @ jacobian
        delta = np.linalg.solve(normal + damping * np.diag(np.diag(normal) + 1e-9), -jacobian.T @ r)
        if (residual(params + delta) ** 2).sum() < (r ** 2).sum():
            params, damping = params + delta, damping * 0.5
        else:
            damping *= 4
        if np.abs(delta).max() < 1e-10:
            break

    camera, target, roll, focal = params[0:3], params[3:6], params[6], params[7]
    distance = float(np.linalg.norm(camera - target))
    errors = np.linalg.norm(project(params, model, size) - image, axis=1)
    print("direction to camera", np.round((camera - target) / distance, 4).tolist())
    print("target", np.round(target, 4).tolist())
    print("roll %.2f degrees" % math.degrees(roll))
    print("scale %.1f pixels per unit at the target; distance %.3g; lens %.1f mm on 36 mm"
          % (focal / distance, distance, focal * 36 / size[0]))
    print("nearly orthographic: render orthographic" if distance > 50 else "perspective: render with that lens")
    print("rms error %.1f px" % math.sqrt((errors ** 2).mean()))
    for point, error in zip(spec["points"], errors):
        print("  %-20s %.1f px" % (point.get("name", ""), error))


if __name__ == "__main__":
    main()
