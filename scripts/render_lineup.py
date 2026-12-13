"""対戦開始の名前を載せる左右の金属プレートを撮影する。"""

import argparse
import importlib
import math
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
    camera.location = (0, -1.38, 10)
    camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = 9.27

    rubber = keys.finish("Seal", "090B10", 0.16, 0.53, "222934")
    steel = keys.finish("Machined edge", "313B46", 0.72, 0.28, "A0AAA8")
    shell = keys.finish(name, paint, 0.46, 0.32, upper, 0.25)
    gasket = keys.finish("Gasket", "111419", 0.27, 0.50, "2E343A")
    graphite = keys.finish("Graphite", "10151B", 0.10, 0.54, "272E36")
    accent = keys.finish("Signal", signal, 0.22, 0.27, "FFF2CE", 0.27)

    # 外周の折り返しとネームプレートの間に、顔写真をはめるスペースを残す。
    outline = [
        (-4.41, -0.59),
        (-4.15, -0.90),
        (-2.63, -0.90),
        (-2.47, -0.82),
        (3.58, -0.82),
        (4.37, -0.12),
        (4.42, 0.04),
        (4.42, 0.47),
        (4.08, 0.81),
        (1.98, 0.81),
        (1.86, 0.89),
        (-4.10, 0.89),
        (-4.41, 0.59),
    ]
    inset = [
        (-2.53, -0.57),
        (-2.37, -0.70),
        (3.12, -0.70),
        (3.57, -0.29),
        (3.57, 0.39),
        (3.35, 0.62),
        (-2.37, 0.62),
        (-2.53, 0.46),
    ]
    for label, mat, shape, scale_x, scale_y, z, depth, bevel in (
        ("Seal", rubber, outline, 0.998, 1.005, -0.044, 0.061, 0.046),
        ("Polished lip", steel, outline, 0.992, 0.991, 0.050, 0.048, 0.040),
        ("Painted shell", shell, outline, 0.980, 0.929, 0.140, 0.044, 0.047),
        ("Screen seal", rubber, inset, 1.010, 1.028, 0.222, 0.013, 0.021),
        ("Inner edge", steel, inset, 1.004, 1.013, 0.248, 0.012, 0.018),
        ("Name face", graphite, inset, 0.991, 0.967, 0.275, 0.014, 0.022),
    ):
        points = [(x * scale_x * direction, y * scale_y) for x, y in shape]
        plaque(label, mat, [points], z, depth, bevel)

    # 顔の窓に二重の縁。穴を左右で反転しても照明の方向はそろえる。
    for title, mat, radius, z, depth, bevel in (
        ("Recess", rubber, 0.824, 0.205, 0.026, 0.044),
        ("Brushed seat", steel, 0.778, 0.250, 0.028, 0.048),
        ("Inner trim", shell, 0.738, 0.300, 0.025, 0.036),
        ("Lens gasket", gasket, 0.694, 0.333, 0.021, 0.028),
    ):
        ring = []
        for i in range(64):
            angle = math.tau * i / 64
            c, s = math.cos(angle), math.sin(angle)
            u = math.copysign(abs(c) ** 0.52, c)
            v = math.copysign(abs(s) ** 0.52, s)
            ring.append((direction * (-3.49 + radius * u), radius * v - 0.038))
        plaque(title, mat, [ring], z, depth, bevel)

    for x, y in [(-2.36, 0.71), (3.55, 0.55), (3.47, -0.53)]:
        for mat, radius, z, sides in [
            (rubber, 0.071, 0.249, 28),
            (steel, 0.054, 0.267, 28),
            (gasket, 0.028, 0.281, 6),
        ]:
            bpy.ops.mesh.primitive_cylinder_add(
                vertices=sides,
                radius=radius,
                depth=0.023,
                location=(direction * x, y, z),
            )
            pin = bpy.context.object
            pin.data.materials.append(mat)
            edge = pin.modifiers.new("Recessed socket", "BEVEL")
            edge.width, edge.segments = 0.006, 3

    for offset in (0, 0.19):
        slit = [(3.64, -0.27), (3.74, -0.27), (4.03, 0.34), (3.93, 0.34)]
        points = [((x + offset) * direction, y) for x, y in slit]
        plaque("Signal seat", rubber, [points], 0.235, 0.011, 0.020)
        plaque("Signal inlay", accent, [points], 0.258, 0.009, 0.010)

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
