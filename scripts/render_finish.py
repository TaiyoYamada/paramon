"""決着の表示板。勝敗を色だけに頼らず、左側の金属文字と右の顔・カップをUnityで重ねる。"""

import argparse
import importlib
import sys
from pathlib import Path

import bpy
import numpy as np

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
studio = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque
OUTPUT = ROOT.parent / "Logs/ArtDirection/Finish"
COLORS = (
    ("Coral", "38151F", "691514", "FD4539", "FF9978", "5F2523"),
    ("White", "0D1D2A", "384C63", "9CACBF", "F2F8FF", "47596E"),
    ("Gold", "341300", "744002", "E67400", "FFD633", "77520D"),
)


def finish(colors):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.color = (0.075, 0.091, 0.119)
    studio.studio(scene, False)
    scene.camera.location = (0, -0.54, 10)
    scene.camera.rotation_euler = (
        (-scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    scene.camera.data.ortho_scale = 6.4
    name, shadow, mid, lit, light, grid = colors
    rubber = studio.finish("Edge", "080913", 0.2, 0.54)
    chrome = studio.finish("Forged aluminum", "36394B", 0.93, 0.25, "99A9AC", 0.21)
    enamel = studio.finish(name, lit, 0.29, 0.29, light, 0.18)
    dark = studio.finish("Powder", "0B0D18", 0.15, 0.64, "1A2132")
    color = studio.finish("Satin", shadow, 0.37, 0.42, mid, 0.15)
    tile = studio.finish("Inked squares", grid, 0.29, 0.46, mid)
    bright = studio.finish("Machined edge", light, 0.42, 0.27, "FFEDD0", 0.12)
    studio.housing(
        "Case", rubber, 3.15, 0.757, -0.009, [(0, 0), (0, 0.060), (0.02, 0.093)]
    )
    studio.housing(
        "Rim",
        chrome,
        3.125,
        0.730,
        -0.009,
        [(0, 0.076), (0.007, 0.105), (0.03, 0.13), (0.044, 0.126), (0.054, 0.115)],
    )
    studio.housing(
        "Socket",
        dark,
        3.063,
        0.67,
        0,
        [(0, 0.093), (0, 0.115), (0.017, 0.128), (0.023, 0.128)],
    )
    studio.housing(
        "Tint",
        color,
        3.017,
        0.624,
        0,
        [(0, 0.12), (0.013, 0.137), (0.027, 0.149), (0.053, 0.152)],
    )
    contour = [
        (-2.76, -0.61),
        (-0.53, -0.61),
        (0.033, 0.604),
        (-2.76, 0.604),
        (-2.9, 0.568),
        (-2.97, 0.464),
        (-2.97, -0.406),
    ]
    plaque("Type inset", dark, [contour], 0.151, 0.002, 0.007)

    for row in range(4):
        y = -0.587 + row * 0.294
        for i in range(row % 2, 8, 2):
            x = 0.16 + 0.316 * i + y * 0.36
            studio.inlay(
                "Flag",
                tile,
                [
                    (x, y, 0.155),
                    (x + 0.309, y, 0.155),
                    (x + 0.416, y + 0.287, 0.155),
                    (x + 0.107, y + 0.287, 0.155),
                ],
            )
    for x, width, mat in [(-0.504, 0.14, enamel), (-0.291, 0.035, bright)]:
        plaque(
            "Stripe",
            mat,
            [
                [
                    (x, -0.593),
                    (x + width, -0.593),
                    (x + width + 0.551, 0.593),
                    (x + 0.551, 0.593),
                ]
            ],
            0.163,
            0.003,
            0.008,
        )
    for i in range(3):
        x = -2.92 + 0.074 * i
        plaque(
            "Signal",
            enamel,
            [[(x, -0.308), (x + 0.03, -0.308), (x + 0.19, 0.308), (x + 0.16, 0.308)]],
            0.171,
            0.002,
            0.007,
        )
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--height", type=int, default=448)
    parser.add_argument("--samples", type=int, default=192)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    OUTPUT.mkdir(parents=True, exist_ok=True)
    height = args.height
    width = 4 * height
    atlas = np.zeros((len(COLORS) * height, width, 4), np.float32)
    for i, palette in enumerate(COLORS):
        scene = finish(palette)
        path = OUTPUT / (palette[0] + ".png")
        studio.render(scene, width, height, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(width * height * 4, np.float32)
        image.pixels.foreach_get(pixels)
        atlas[i * height : (i + 1) * height] = pixels.reshape(height, width, 4)
    image = bpy.data.images.new(
        "Finish", width=width, height=height * len(COLORS), alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(OUTPUT / "Finish.png")
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
