"""画面が小さくても形で区別できる、炎・氷・雷のエナメル記章を作る。"""

import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy
import numpy as np

BASE = Path(__file__).resolve().parent
sys.path.insert(0, str(BASE))
keys = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque
OUTPUT = BASE.parent / "Logs/ArtDirection/Elements"


def fire():
    edge = keys.finish("Tangerine", "990E01", 0.19, 0.33, "FF5102", 0.4)
    middle = keys.finish("Flame", "FF5001", 0.18, 0.27, "FF9701", 0.34)
    inner = keys.finish("Hot", "FFED61", 0.12, 0.26, "FFFFE1", 0.4)
    path = [
        (-0.07, -0.954),
        (-0.31, -0.918),
        (-0.51, -0.818),
        (-0.673, -0.651),
        (-0.78, -0.43),
        (-0.81, -0.2),
        (-0.755, 0.062),
        (-0.645, 0.229),
        (-0.564, 0.30),
        (-0.542, 0.124),
        (-0.463, -0.038),
        (-0.388, -0.075),
        (-0.366, 0.218),
        (-0.253, 0.474),
        (-0.113, 0.654),
        (-0.028, 0.84),
        (-0.017, 0.996),
        (0.186, 0.872),
        (0.362, 0.643),
        (0.446, 0.365),
        (0.43, 0.094),
        (0.6, 0.226),
        (0.65, 0.407),
        (0.777, 0.167),
        (0.83, -0.084),
        (0.801, -0.36),
        (0.724, -0.546),
        (0.579, -0.74),
        (0.354, -0.891),
        (0.147, -0.95),
    ]
    inside = [
        (-0.03, -0.812),
        (-0.238, -0.784),
        (-0.397, -0.676),
        (-0.484, -0.513),
        (-0.46, -0.291),
        (-0.36, -0.4),
        (-0.226, -0.44),
        (-0.226, -0.224),
        (-0.166, 0.029),
        (-0.031, 0.316),
        (0.152, 0.072),
        (0.213, -0.124),
        (0.22, -0.283),
        (0.335, -0.215),
        (0.427, -0.125),
        (0.476, -0.331),
        (0.445, -0.565),
        (0.361, -0.693),
        (0.21, -0.784),
    ]
    core = [
        (-0.182, -0.67),
        (-0.19, -0.544),
        (-0.035, -0.235),
        (0.128, -0.435),
        (0.197, -0.61),
        (0.1, -0.718),
        (-0.055, -0.737),
    ]
    plaque("Outer", edge, [path], 0, 0.081, 0.081)
    plaque("Middle", middle, [inside], 0.177, 0.053, 0.060)
    plaque("Core", inner, [core], 0.316, 0.032, 0.042)


def ice():
    edge = keys.finish("Lapiz", "1554AE", 0.32, 0.19, "27A6E5", 0.19)
    crystal = keys.finish("Crystal", "34C9FF", 0.18, 0.28, "BDFFFF", 0.28)
    lattice = keys.finish("Snow", "D2F2FF", 0.22, 0.24, "FFFFFF")
    path = []
    arms = [
        (-0.124, 0.38),
        (-0.298, 0.62),
        (-0.298, 0.75),
        (-0.108, 0.582),
        (-0.102, 0.88),
        (0, 1.017),
        (0.102, 0.88),
        (0.108, 0.582),
        (0.298, 0.75),
        (0.298, 0.62),
        (0.124, 0.38),
    ]
    for n in range(6):
        a = -math.pi / 3 * n
        c, s = math.cos(a), math.sin(a)
        path.extend((x * c - y * s, x * s + y * c) for x, y in arms)
    plaque("Outer", edge, [path], 0, 0.057, 0.044)
    plaque(
        "Inner", crystal, [[(x * 0.91, y * 0.91) for x, y in path]], 0.125, 0.033, 0.019
    )
    for n in range(6):
        a = math.pi / 3 * n
        c, s = math.cos(a), math.sin(a)
        facet = [
            (-0.031, 0.173),
            (-0.052, 0.724),
            (0, 0.82),
            (0.052, 0.724),
            (0.031, 0.173),
        ]
        plaque(
            "Spine",
            lattice,
            [[(x * c - y * s, x * s + y * c) for x, y in facet]],
            0.219,
            0.019,
            0.015,
        )
    hexagon = [(math.cos(a * math.pi / 3), math.sin(a * math.pi / 3)) for a in range(6)]
    for rad, z, mat in [(0.342, 0.244, edge), (0.24, 0.293, lattice)]:
        plaque("Core", mat, [[(x * rad, y * rad) for x, y in hexagon]], z, 0.022, 0.021)


def lightning():
    edge = keys.finish("Violet", "4E0CB8", 0.27, 0.27, "9F41FA", 0.32)
    bolt = keys.finish("Spark", "A431FF", 0.18, 0.25, "E690FF", 0.33)
    gold = keys.finish("Flash", "FFDC44", 0.16, 0.22, "FFFAB1", 0.2)
    path = [
        (-0.013, 0.902),
        (0.673, 0.902),
        (0.153, 0.218),
        (0.72, 0.218),
        (-0.425, -0.974),
        (-0.202, -0.142),
        (-0.704, -0.142),
    ]
    plaque("Edge", edge, [path], 0, 0.063, 0.087)
    plaque("Violet", bolt, [path], 0.149, 0.055, 0.039)
    face = [
        (-0.022, 0.772),
        (0.475, 0.772),
        (-0.013, 0.105),
        (0.448, 0.105),
        (-0.276, -0.68),
        (-0.068, -0.029),
        (-0.501, -0.029),
    ]
    plaque("Gold", gold, [face], 0.276, 0.029, 0.028)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=512)
    parser.add_argument("--samples", type=int, default=256)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    size = args.size
    OUTPUT.mkdir(exist_ok=True, parents=True)
    atlas = np.empty((size, size * 3, 4), np.float32)
    for i, draw in enumerate([fire, ice, lightning]):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene = bpy.context.scene
        scene.world = bpy.data.worlds.new("Studio")
        scene.world.color = (0.155, 0.16, 0.19)
        keys.studio(scene, False)
        scene.camera.location = (0, -1, 10)
        scene.camera.rotation_euler = (
            (-scene.camera.location).to_track_quat("-Z", "Y").to_euler()
        )
        scene.camera.data.ortho_scale = 2.37
        draw()
        path = OUTPUT / (draw.__name__ + ".png")
        keys.render(scene, size, size, args.samples, path)
        img = bpy.data.images.load(str(path))
        pixels = np.empty(size * size * 4, np.float32)
        img.pixels.foreach_get(pixels)
        atlas[:, i * size : (i + 1) * size] = pixels.reshape(size, size, 4)
    result = bpy.data.images.new("Elements", width=3 * size, height=size, alpha=True)
    result.pixels.foreach_set(atlas.ravel())
    result.filepath_raw = str(OUTPUT / "Elements.png")
    result.file_format = "PNG"
    result.save()


if __name__ == "__main__":
    main()
