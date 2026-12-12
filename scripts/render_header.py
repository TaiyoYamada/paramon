"""見出し用の天板を作る。戻るキーの縁と右の留め具の内側は横に伸縮できる。"""

import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
studio = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque


def make_header():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workbench")
    scene.world.color = (0.072, 0.077, 0.084)
    studio.studio(scene, False)
    scene.camera.location = (0, -0.14, 10)
    scene.camera.rotation_euler = (
        (-scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    scene.camera.data.ortho_scale = 6
    rubber = studio.finish("Rubber", "05080F", 0.03, 0.67)
    paint = studio.finish("Black enamel", "060B13", 0.15, 0.68, "192433", 0.06)
    rim = studio.finish("Brushed metal", "282D37", 0.71, 0.37, "687788", 0.12)
    orange = studio.finish("Copper", "D83601", 0.39, 0.26, "FF8D05", 0.18)
    solar = studio.finish("Sun", "FA9408", 0.17, 0.24, "FFD31E", 0.24)
    port = studio.finish("Groove", "050913", 0.34, 0.36)
    steel = studio.finish("Fastener", "748293", 0.84, 0.28, "AAB0B9")

    corners = [
        (-2.54, -0.331),
        (2.636, -0.331),
        (2.876, -0.089),
        (2.876, 0.251),
        (2.799, 0.332),
        (-2.54, 0.332),
    ]
    for name, mat, z, thickness, bevel, dy in [
        ("Seat", rubber, -0.22, 0.046, 0.092, -0.044),
        ("Lip", rim, -0.085, 0.012, 0.067, 0),
        ("Seal", port, -0.03, 0.018, 0.043, 0),
        ("Enamel", paint, 0.044, 0.022, 0.023, 0),
    ]:
        plaque(name, mat, [[(x, y + dy) for x, y in corners]], z, thickness, bevel)
    x, y = 2.738, 0.195
    for z, rad, mat, sides in [
        (0.094, 0.061, rubber, 36),
        (0.102, 0.048, steel, 36),
        (0.116, 0.024, port, 6),
    ]:
        points = [
            (
                x + rad * math.cos(2 * math.pi * i / sides),
                y + rad * math.sin(2 * math.pi * i / sides),
            )
            for i in range(sides)
        ]
        plaque("Pin", mat, [points], z, 0.002, 0.004)
    for x, mat in [(-1.632, orange), (-1.471, solar)]:
        points = [
            (x - 0.126, -0.250),
            (x - 0.048, -0.250),
            (x + 0.126, 0.250),
            (x + 0.048, 0.250),
        ]
        plaque("Channel", port, [points], 0.095, 0.001, 0.032)
        plaque("Stripe", mat, [points], 0.117, 0.004, 0.011)
    for i in range(2):
        x = 2.478 + i * 0.09
        points = [
            (x - 0.022, -0.393),
            (x + 0.029, -0.393),
            (x + 0.060, -0.359),
            (x + 0.010, -0.359),
        ]
        plaque("Lock", orange, [points], 0.035, 0.004, 0.002)
    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--height", type=int, default=320)
    parser.add_argument("--samples", type=int, default=192)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    path = ROOT.parent / "Logs/ArtDirection/Controls/Header.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    studio.render(make_header(), args.height * 6, args.height, args.samples, path)
