"""手描きの輪郭からPARAMONの銘板を押し出し、ボタンと同じ照明で撮影する。"""

import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy

root = Path(__file__).resolve().parent
sys.path.insert(0, str(root))
studio = importlib.import_module("render_keys")


def plaque(name, mat, outlines, z, depth, bevel):
    face = bpy.data.curves.new(name, "CURVE")
    face.dimensions = "2D"
    face.fill_mode = "BOTH"
    face.extrude = depth
    face.bevel_depth = bevel
    face.bevel_resolution = 4
    for points in outlines:
        path = face.splines.new("POLY")
        path.points.add(len(points) - 1)
        path.use_cyclic_u = True
        for p, (x, y) in zip(path.points, points):
            p.co = (x, y, 0, 1)
    obj = bpy.data.objects.new(name, face)
    obj.location.z = z
    obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj


def logo():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Day")
    scene.world.color = (0.14, 0.16, 0.22)
    studio.studio(scene, False)
    cam = scene.camera
    cam.location = (0, -2, 10)
    cam.rotation_euler = (-cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = 7.62
    dark = studio.finish("Shadow", "080B15", 0.15, 0.32, "101626")
    rim = studio.finish("Chrome", "6D7781", 0.84, 0.24, "ECE8D7", 0.23)
    white = studio.finish("Enamel", "BFCBDC", 0.28, 0.30, "F6F6F4", 0.29)
    orange = studio.finish("Ember", "E52402", 0.41, 0.29, "FFA904", 0.13)
    flash = studio.finish("Solar", "FF8B02", 0.25, 0.28, "FFDE21")
    inset = studio.finish("Ink", "261B14", 0.25, 0.35, "A44010")
    bowl = [
        (0.241, 0.541),
        (0.502, 0.541),
        (0.567, 0.605),
        (0.567, 0.754),
        (0.513, 0.808),
        (0.241, 0.808),
    ]
    outlines = {
        "P": [
            [
                (0, 0),
                (0.283, 0),
                (0.283, 0.325),
                (0.7, 0.325),
                (0.819, 0.458),
                (0.819, 0.88),
                (0.693, 1),
                (0, 1),
                (0, 0.724),
                (0.134, 0.724),
                (0, 0.628),
            ],
            bowl,
        ],
        "A": [
            [
                (0, 0),
                (0.284, 0),
                (0.322, 0.165),
                (0.547, 0.165),
                (0.58, 0),
                (0.87, 0),
                (0.663, 1),
                (0.207, 1),
            ],
            [(0.307, 0.376), (0.438, 0.845), (0.561, 0.376)],
        ],
        "R": [
            [
                (0, 0),
                (0.275, 0),
                (0.275, 0.344),
                (0.337, 0.344),
                (0.546, 0),
                (0.86, 0),
                (0.637, 0.347),
                (0.717, 0.347),
                (0.818, 0.46),
                (0.818, 0.881),
                (0.684, 1),
                (0, 1),
            ],
            bowl,
        ],
        "M": [
            [
                (0, 0),
                (0.254, 0),
                (0.254, 0.51),
                (0.464, 0.207),
                (0.691, 0.51),
                (0.691, 0),
                (0.951, 0),
                (0.951, 1),
                (0.682, 1),
                (0.465, 0.652),
                (0.263, 1),
                (0, 1),
            ]
        ],
        "O": [
            [
                (0.146, 0),
                (0.698, 0),
                (0.851, 0.147),
                (0.851, 0.852),
                (0.698, 1),
                (0.147, 1),
                (0, 0.852),
                (0, 0.145),
            ],
            [
                (0.289, 0.278),
                (0.289, 0.711),
                (0.336, 0.759),
                (0.518, 0.759),
                (0.564, 0.713),
                (0.564, 0.278),
                (0.522, 0.238),
                (0.328, 0.238),
            ],
        ],
        "N": [
            [
                (0, 0),
                (0.268, 0),
                (0.268, 0.48),
                (0.596, 0),
                (0.85, 0),
                (0.85, 1),
                (0.588, 1),
                (0.588, 0.513),
                (0.274, 1),
                (0, 1),
            ]
        ],
    }
    widths = [0.819, 0.87, 0.86, 0.87, 0.951, 0.851, 0.85]
    gaps = [-0.047, 0.077, 0.063, 0.075, 0.088, 0.077, 0]
    width = sum(widths) + sum(gaps)
    start = -width / 2
    skew = 0.236
    for j, (letter, w) in enumerate(zip("PARAMON", widths)):
        mid = start + w * 0.5
        lean = mid * 0.023
        shift = 0.086 * (mid / 3) ** 2
        shift -= 0.046

        def local(x, y):
            a = x - w * 0.5
            b = (y - 0.5) * (1 + abs(mid) * 0.027)
            return mid + a + skew * b, b + lean * a + shift

        paths = [[local(x, y) for x, y in loop] for loop in outlines[letter]]
        outer = paths[:1]
        face = orange if j >= 4 else white
        for mat, edge, down, level in [
            (rim, 0.111, -0.061, -0.259),
            (dark, 0.091, -0.061, -0.193),
            (dark, 0.077, 0, -0.112),
        ]:
            edge_points = outer[0][:8] if letter == "P" else outer[0]
            outline = [[(x, y + down) for x, y in edge_points]]
            plaque(letter, mat, outline, level, 0.049, edge)
        plaque(
            letter,
            inset if j >= 4 else dark,
            [outer[0][:8]] if letter == "P" else paths,
            -0.013,
            0.044,
            0.043,
        )
        plaque(letter, face, paths, 0.073, 0.064, 0.028)
        if letter == "O":
            for side in (-1, 1):
                ear = [
                    local(x if side < 0 else w - x, y)
                    for x, y in [(-0.065, 1.388), (0.33, 1.002), (0.09, 0.827)]
                ]
                plaque("Fox ear", dark, [ear], -0.27, 0.055, 0.045)
                plaque("Fox ear", white, [ear], -0.175, 0.042, 0.021)
                inset_ear = [
                    local(x if side < 0 else w - x, y)
                    for x, y in [(0.019, 1.246), (0.276, 0.952), (0.11, 0.87)]
                ]
                plaque("Fox ear", orange, [inset_ear], -0.083, 0.035, 0.01)
            inner = [
                [
                    local(x, y)
                    for x, y in (
                        (0.204, 0.256),
                        (0.19, 0.709),
                        (0.286, 0.81),
                        (0.563, 0.81),
                        (0.677, 0.706),
                        (0.669, 0.26),
                        (0.57, 0.186),
                        (0.291, 0.186),
                    )
                ]
            ]
            plaque("Eye", dark, inner, 0.165, 0.013, 0.02)
            for y, x, rx, ry, mat, z in (
                (0.5, 0.428, 0.165, 0.237, flash, 0.21),
                (0.5, 0.429, 0.117, 0.177, dark, 0.245),
                (0.594, 0.363, 0.042, 0.05, white, 0.273),
            ):
                glint = [
                    local(
                        x + rx * math.cos(i * math.pi / 12),
                        y + ry * math.sin(i * math.pi / 12),
                    )
                    for i in range(24)
                ]
                plaque("Iris", mat, [glint], z, 0.012, 0.006)
        start += w + gaps[j]
    ribbon = [
        (-3.34, -0.93),
        (-1.95, -0.87),
        (2.30, -0.87),
        (2.21, -0.962),
        (-3.13, -1.119),
    ]
    plaque("Stripe", dark, [ribbon], -0.223, 0.043, 0.014)
    plaque("Stripe", flash, [ribbon], 0.031, 0.025, 0.012)
    for i in range(3):
        x = 2.351 + 0.186 * i
        plaque(
            "Fletching",
            flash,
            [[(x, -0.974), (x + 0.112, -0.974), (x + 0.212, -0.82), (x + 0.1, -0.82)]],
            -0.021,
            0.046,
            0.011,
        )
    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--width", type=int, default=2016)
    parser.add_argument("--samples", type=int, default=128)
    opts = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    studio.render(
        logo(),
        opts.width,
        opts.width // 3,
        opts.samples,
        root.parent / "Logs/ArtDirection/Mark.png",
    )
