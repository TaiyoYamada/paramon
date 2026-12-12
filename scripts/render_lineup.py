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
    scene.world.color = (.13, .15, .18)
    keys.studio(scene, False)
    camera = scene.camera
    camera.location = (0, -.58, 10)
    camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = 9

    rubber = keys.finish("Seal", "090B10", .16, .53, "222934")
    steel = keys.finish("Machined edge", "313B46", .72, .28, "A0AAA8")
    shell = keys.finish(name, paint, .46, .32, upper, .25)
    gasket = keys.finish("Gasket", "111419", .27, .50, "2E343A")
    graphite = keys.finish("Graphite", "10151B", .10, .54, "272E36")
    accent = keys.finish("Signal", signal, .22, .27, "FFF2CE", .27)

    # 照明を固定したまま、先端の傾きだけを左右で反転する。
    outline = [
        (-4.38, -.60), (-4.01, -.92), (3.64, -.92), (4.44, -.07),
        (4.44, .45), (4.04, .93), (-4.17, .93), (-4.44, .65),
        (-4.44, -.47),
    ]
    inset = [
        (-3.44, -.57), (-3.31, -.748), (3.37, -.748), (3.57, -.48),
        (3.57, .53), (3.38, .744), (-3.31, .744), (-3.44, .59),
    ]
    for label, mat, shape, scale_x, scale_y, z, depth, bevel in (
        ("Seal", rubber, outline, .994, 1, -.005, .064, .034),
        ("Cut edge", steel, outline, .990, .974, .066, .041, .030),
        ("Painted shell", shell, outline, .982, .935, .138, .047, .029),
        ("Gasket", gasket, inset, 1.012, 1.025, .201, .020, .028),
        ("Name face", graphite, inset, 1, 1, .228, .018, .015),
    ):
        points = [(x * scale_x * direction, y * scale_y) for x, y in shape]
        plaque(label, mat, [points], z, depth, bevel)

    # 文字の外側に、先端と同じ角度を向く2本の短いスリットを並べる。
    for offset in (0, .19):
        slit = [(-4.19, -.23), (-4.04, -.23), (-3.72, .36), (-3.87, .36)]
        points = [((x + offset) * direction, y) for x, y in slit]
        plaque("Signal seat", rubber, [points], .216, .012, .020)
        plaque("Signal inlay", accent, [points], .236, .008, .008)
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", action="store_true")
    parser.add_argument("--samples", type=int, default=192)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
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
        atlas[bottom:bottom + height] = pixels.reshape(height, width, 4)

    output = PREVIEW / "Lineup.png" if args.preview else RESOURCE
    image = bpy.data.images.new("Lineup", width=width, height=2 * height, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
