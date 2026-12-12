"""ホームの補助ボタンを成形して、二色の押下差分と一緒に書き出す。"""

import argparse
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import finish, render, studio

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/ArtDirection/Dock"
TILE = 648
SCALE = 45
TILT = math.radians(14)

# バッジと名前板の肩を一つの土台にまとめる。
SOLE = [
    (108, 9, 10),
    (177, 47, 12),
    (184, 118, 8),
    (199, 135, 7),
    (200, 181, 10),
    (186, 199, 10),
    (31, 199, 10),
    (16, 181, 10),
    (17, 135, 7),
    (32, 118, 8),
    (39, 47, 12),
]
BADGE = [
    (108, 9, 10),
    (177, 47, 12),
    (180, 105, 10),
    (151, 145, 10),
    (65, 145, 10),
    (36, 105, 10),
    (39, 47, 12),
]
PLATE = [
    (39, 130, 9),
    (176, 130, 9),
    (194, 143, 9),
    (194, 178, 8),
    (181, 192, 8),
    (35, 192, 8),
    (21, 178, 8),
    (21, 144, 9),
]
PAINTS = (
    ("Orange", "C55016", "FFA039", "302019", "704023"),
    ("Mint", "227965", "81E6C0", "182E2B", "366B5A"),
)


def outline(corners):
    points = []
    for i, (x, y, cut) in enumerate(corners):
        prev_x, prev_y, _ = corners[i - 1]
        next_x, next_y, _ = corners[(i + 1) % len(corners)]
        prev_distance = math.hypot(prev_x - x, prev_y - y)
        next_distance = math.hypot(next_x - x, next_y - y)
        start = (
            x + (prev_x - x) * cut / prev_distance,
            y + (prev_y - y) * cut / prev_distance,
        )
        end = (
            x + (next_x - x) * cut / next_distance,
            y + (next_y - y) * cut / next_distance,
        )
        for step in range(9):
            t = step / 8
            a = (1 - t) ** 2
            b = 2 * t * (1 - t)
            c = t * t
            points.append(
                (a * start[0] + b * x + c * end[0], a * start[1] + b * y + c * end[1])
            )
    return list(reversed(points))


def cast(name, corners, center_y, reference_z, travel, levels, materials):
    section = outline(corners)
    points = []
    for sx, sy, z, _ in levels:
        for x, y in section:
            world_x = (x - 108) * sx / SCALE
            projected_y = (108 - center_y - (y - center_y) * sy) / SCALE
            world_y = (projected_y - reference_z * math.sin(TILT)) / math.cos(TILT)
            points.append((world_x, world_y - travel, z))

    count = len(section)
    faces = [tuple(reversed(range(count)))]
    for layer in range(len(levels) - 1):
        for i in range(count):
            j = (i + 1) % count
            a, b = layer * count + i, layer * count + j
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(points) - count, len(points))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    for material in materials:
        mesh.materials.append(material)
    mesh.polygons[0].material_index = levels[0][3]
    for layer, (_, _, _, material) in enumerate(levels[1:]):
        for i in range(1 + layer * count, 1 + (layer + 1) * count):
            polygon = mesh.polygons[i]
            polygon.material_index = material
            polygon.use_smooth = True
    mesh.polygons[-1].material_index = levels[-1][3]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)


def dock(paint, pressed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop")
    scene.world.color = (0.1, 0.11, 0.12)
    studio(scene, pressed=False)
    scene.camera.location = (0, -10 * math.sin(TILT), 10 * math.cos(TILT))
    scene.camera.rotation_euler = (TILT, 0, 0)
    scene.camera.data.ortho_scale = 216 / SCALE

    name, color_low, color_high, well_low, well_high = paint
    foot = finish("Soft black rubber", "141414", 0.0, 0.71, "252320")
    undercut = finish("Undercut", "141519", 0.23, 0.48)
    steel = finish("Smoked steel", "383941", 0.69, 0.33, "77746D", 0.14)
    edge = finish("Cut steel", "656069", 0.64, 0.28, "D9CEC0", 0.16)
    enamel = finish(f"{name} enamel", color_low, 0.32, 0.37, color_high, 0.28)
    well = finish(f"{name} inset", well_low, 0.17, 0.56, well_high, 0.15)
    graphite = finish("Graphite nameplate", "171A1E", 0.15, 0.60, "303334", 0.12)

    cast(
        "Fixed rubber seat",
        SOLE,
        103,
        0.18,
        0,
        [
            (0.945, 0.977, 0.032, 0),
            (0.99, 1.0, 0.055, 0),
            (1.02, 1.01, 0.093, 0),
            (1.02, 1.01, 0.146, 0),
            (1.005, 1.001, 0.194, 0),
            (0.973, 0.985, 0.224, 1),
            (0.944, 0.960, 0.228, 1),
        ],
        (foot, undercut),
    )

    dz = -0.20 if pressed else 0
    # ガイドに沿って天面を沈め、画面上では下へ7px動かす。
    travel = (7 / SCALE + dz * math.sin(TILT)) / math.cos(TILT) if pressed else 0
    cast(
        "Cast badge",
        BADGE,
        78,
        0.58,
        travel,
        [
            (0.93, 0.94, 0.234 + dz, 0),
            (1.0, 1.0, 0.29 + dz, 0),
            (1.015, 1.009, 0.382 + dz, 1),
            (1.012, 1.008, 0.471 + dz, 1),
            (1.0, 1.0, 0.518 + dz, 1),
            (0.975, 0.978, 0.564 + dz, 2),
            (0.938, 0.946, 0.581 + dz, 2),
            (0.908, 0.919, 0.582 + dz, 2),
            (0.892, 0.904, 0.575 + dz, 0),
            (0.881, 0.896, 0.558 + dz, 0),
            (0.849, 0.864, 0.552 + dz, 3),
            (0.79, 0.81, 0.527 + dz, 3),
            (0.774, 0.79, 0.507 + dz, 3),
            (0.754, 0.770, 0.501 + dz, 4),
            (0.726, 0.741, 0.499 + dz, 4),
        ],
        (undercut, steel, edge, enamel, well),
    )
    cast(
        "Cast nameplate",
        PLATE,
        161,
        0.61,
        travel,
        [
            (0.923, 0.90, 0.287 + dz, 0),
            (1.03, 1.04, 0.34 + dz, 0),
            (1.044, 1.055, 0.435 + dz, 1),
            (1.042, 1.055, 0.49 + dz, 1),
            (1.027, 1.034, 0.55 + dz, 1),
            (1.004, 0.979, 0.594 + dz, 2),
            (0.981, 0.925, 0.611 + dz, 2),
            (0.951, 0.868, 0.619 + dz, 3),
            (0.932, 0.828, 0.620 + dz, 3),
            (0.907, 0.768, 0.612 + dz, 4),
            (0.875, 0.709, 0.605 + dz, 4),
            (0.851, 0.675, 0.604 + dz, 4),
        ],
        (undercut, steel, edge, enamel, graphite),
    )
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--samples", type=int, default=32)
    parser.add_argument("--output", type=Path, default=OUTPUT / "Dock.png")
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    output = args.output.resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    atlas = np.zeros((2 * TILE, 2 * TILE, 4), dtype=np.float32)
    tile = np.empty((TILE, TILE, 4), dtype=np.float32)
    with tempfile.TemporaryDirectory(prefix="dock-") as directory:
        work = Path(directory) / "tile.png"
        for column, paint in enumerate(PAINTS):
            # Blenderの画素配列は画像の下から並ぶ。
            for row, pressed in enumerate((True, False)):
                render(dock(paint, pressed), TILE, TILE, args.samples, work)
                image = bpy.data.images.load(str(work))
                image.pixels.foreach_get(tile.ravel())
                atlas[
                    row * TILE : (row + 1) * TILE, column * TILE : (column + 1) * TILE
                ] = tile
    image = bpy.data.images.new("Dock", width=2 * TILE, height=2 * TILE, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
