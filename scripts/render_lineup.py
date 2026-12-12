"""対戦開始の名前を載せる左右の金属プレートを撮影する。"""

import argparse
import importlib
import sys
from pathlib import Path

import bpy
import numpy as np

SCRIPTS = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPTS))
keys = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque
ROOT = SCRIPTS.parent
PREVIEW = ROOT / "Logs/ArtDirection/Lineup"
RESOURCE = ROOT / "Assets/Game/Presentation/Resources/Lineup.png"

PALETTES = (
    ("Orange", 1, "AA3D08", "FFAA41", "FFD278"),
    ("Mint", -1, "147C74", "75EBC9", "B6FFE8"),
)


def lineup(palette):
    name, direction, paint, upper, signal = palette
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop")
    scene.world.color = (0.13, 0.15, 0.18)
    keys.studio(scene, False)
    camera = scene.camera
    camera.location = (0, -0.58, 10)
    camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = 9

    rubber = keys.finish("Seal", "090B10", 0.16, 0.53, "222934")
    steel = keys.finish("Machined edge", "313B46", 0.72, 0.28, "A0AAA8")
    shell = keys.finish(name, paint, 0.46, 0.32, upper, 0.25)
    gasket = keys.finish("Gasket", "111419", 0.27, 0.50, "2E343A")
    graphite = keys.finish("Graphite", "10151B", 0.10, 0.54, "272E36")
    accent = keys.finish("Signal", signal, 0.22, 0.27, "FFF2CE", 0.27)

    # 照明を固定したまま、先端の傾きだけを左右で反転する。
    outline = [
        (-4.38, -0.60),
        (-4.01, -0.92),
        (3.64, -0.92),
        (4.44, -0.07),
        (4.44, 0.45),
        (4.04, 0.93),
        (-4.17, 0.93),
        (-4.44, 0.65),
        (-4.44, -0.47),
    ]
    inset = [
        (-3.44, -0.57),
        (-3.31, -0.748),
        (3.37, -0.748),
        (3.57, -0.48),
        (3.57, 0.53),
        (3.38, 0.744),
        (-3.31, 0.744),
        (-3.44, 0.59),
    ]
    for label, mat, shape, scale_x, scale_y, z, depth, bevel in (
        ("Seal", rubber, outline, 0.994, 1, -0.005, 0.064, 0.034),
        ("Cut edge", steel, outline, 0.990, 0.974, 0.066, 0.041, 0.030),
        ("Painted shell", shell, outline, 0.982, 0.935, 0.138, 0.047, 0.029),
        ("Gasket", gasket, inset, 1.012, 1.025, 0.201, 0.020, 0.028),
        ("Name face", graphite, inset, 1, 1, 0.228, 0.018, 0.015),
    ):
        points = [(x * scale_x * direction, y * scale_y) for x, y in shape]
        plaque(label, mat, [points], z, depth, bevel)

    # 文字の外側に、先端と同じ角度を向く2本の短いスリットを並べる。
    for offset in (0, 0.19):
        slit = [(-4.19, -0.23), (-4.04, -0.23), (-3.72, 0.36), (-3.87, 0.36)]
        points = [((x + offset) * direction, y) for x, y in slit]
        plaque("Signal seat", rubber, [points], 0.216, 0.012, 0.020)
        plaque("Signal inlay", accent, [points], 0.236, 0.008, 0.008)
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", action="store_true")
    parser.add_argument("--samples", type=int, default=192)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    PREVIEW.mkdir(parents=True, exist_ok=True)
    width = 450 if args.preview else 1800
    height = width * 2 // 9
    atlas = np.empty((2 * height, width, 4), dtype=np.float32)
    for row, palette in enumerate(PALETTES):
        path = PREVIEW / (palette[0] + ".png")
        keys.render(lineup(palette), width, height, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(width * height * 4, dtype=np.float32)
        image.pixels.foreach_get(pixels)
        # Blenderの画素配列は下から始まるので、オレンジを後半に入れる。
        bottom = (1 - row) * height
        atlas[bottom : bottom + height] = pixels.reshape(height, width, 4)

    output = PREVIEW / "Lineup.png" if args.preview else RESOURCE
    image = bpy.data.images.new("Lineup", width=width, height=2 * height, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
