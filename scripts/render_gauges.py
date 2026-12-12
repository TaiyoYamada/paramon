"""対戦とリプレイの表示枠を、オレンジ・ミントの順に撮影する。"""

import argparse
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import finish, render, studio

ROOT = Path(__file__).resolve().parents[1]
PREVIEW = ROOT / "Logs/ArtDirection/Gauges"
RESOURCE = ROOT / "Assets/Game/Presentation/Resources/Gauges.png"
WIDTH = 450
HEIGHT = 144
UNIT = 0.013
PALETTES = (
    ("Orange", False, "56331F", "BC551E", "FFAD55"),
    ("Mint", True, "23473D", "298571", "77E2C4"),
)


def octagon(x, y, width, height, cut):
    return [
        (x + cut, y),
        (x + width - cut, y),
        (x + width, y + cut),
        (x + width, y + height - cut),
        (x + width - cut, y + height),
        (x + cut, y + height),
        (x, y + height - cut),
        (x, y + cut),
    ]


def machined_part(name, outline, profile, materials, mirrored):
    xs, ys = zip(*outline)
    half_width = (max(xs) - min(xs)) / 2
    half_height = (max(ys) - min(ys)) / 2
    center_x = min(xs) + half_width
    center_y = min(ys) + half_height
    # 左右で鏡像になるよう座標を動かし、上面の法線はどちらも上へ向ける。
    contour = outline if mirrored else list(reversed(outline))
    vertices = []
    for inset, depth, _ in profile:
        for x, y in contour:
            x = center_x + (x - center_x) * (half_width - inset) / half_width
            y = center_y + (y - center_y) * (half_height - inset) / half_height
            x = WIDTH - x if mirrored else x
            vertices.append(
                ((x - WIDTH / 2) * UNIT, (HEIGHT / 2 - y) * UNIT, depth * UNIT)
            )

    count = len(contour)
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(profile) - 1):
        for index in range(count):
            a = ring * count + index
            b = ring * count + (index + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for material in materials:
        mesh.materials.append(material)
    for face in mesh.polygons[1:-1]:
        face.material_index = profile[(face.index - 1) // count][2]
    mesh.polygons[-1].material_index = profile[-1][2]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def cut(part, name, outline, profile, materials, mirrored):
    tool = machined_part(name, outline, profile, materials, mirrored)
    carve = part.modifiers.new(name, "BOOLEAN")
    carve.operation = "DIFFERENCE"
    carve.material_mode = "TRANSFER"
    carve.object = tool
    tool.hide_render = True


def gauge(palette):
    name, mirrored, tint, painted, bright = palette
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop")
    scene.world.color = (0.09, 0.105, 0.12)
    studio(scene, False)
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 3
    # 真上から撮り、Unityの文字と顔を指定の画素位置に重ねる。
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = WIDTH * UNIT

    rubber = finish("Gasket", "121319", 0.06, 0.62)
    metal = finish("Brushed case", "535455", 0.57, 0.35)
    dark_metal = finish("Dark sidewall", "33343A", 0.41, 0.46)
    graphite = finish("Matte graphite", "2B2D32", 0.06, 0.73)
    bezel = finish("Bead blasted bevel", "414246", 0.37, 0.44)
    enamel = finish(name, painted, 0.36, 0.34, bright, 0.22)
    well = finish("Portrait well", tint, 0.08, 0.65)
    slot = finish("HP rail floor", "15171C", 0.07, 0.66)
    outline = [
        (18, 1),
        (430, 1),
        (448, 17),
        (448, 121),
        (435, 143),
        (16, 143),
        (1, 129),
        (1, 21),
    ]
    machined_part(
        "Seal",
        outline,
        [
            (1.3, 0, 0),
            (0, 1.2, 0),
            (0, 5.6, 0),
            (1.2, 6.3, 0),
        ],
        [rubber],
        mirrored,
    )
    case = machined_part(
        "Milled case",
        outline,
        [
            (1.8, 4, 0),
            (1.4, 5, 0),
            (1.4, 9.6, 0),
            (2.6, 11.8, 1),
            (4.5, 13, 1),
            (6.5, 13.2, 2),
        ],
        [dark_metal, metal, graphite],
        mirrored,
    )

    cut(
        case,
        "Portrait cavity",
        octagon(11, 11, 92, 122, 10),
        [
            (4.3, 7.1, 0),
            (3.4, 8.1, 1),
            (2, 11, 2),
            (0, 13.4, 2),
            (0, 14, 2),
        ],
        [well, enamel, bezel],
        mirrored,
    )
    cut(
        case,
        "HP rail",
        octagon(112, 47, 321, 18, 4),
        [
            (2, 10.7, 0),
            (1.3, 11.3, 1),
            (0, 13.4, 1),
            (0, 14, 1),
        ],
        [slot, bezel],
        mirrored,
    )

    # 側面の溝を低い位置で止め、顔窓と文字に色が入り込まないようにする。
    for offset in (0, 3.8):
        groove = [
            (5 + offset, 33),
            (7 + offset, 29),
            (7 + offset, 109),
            (5 + offset, 113),
        ]
        cut(
            case,
            "Anodized groove",
            groove,
            [
                (0.25, 11.6, 0),
                (0.16, 12.2, 0),
                (0, 14, 1),
            ],
            [enamel, dark_metal],
            mirrored,
        )
    signal = [(27, 136), (83, 136), (87, 134), (31, 134)]
    cut(
        case,
        "Anodized lip",
        signal,
        [
            (0.3, 12.6, 0),
            (0, 14, 1),
        ],
        [enamel, dark_metal],
        mirrored,
    )
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", action="store_true")
    parser.add_argument("--samples", type=int)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    scale = 1 if args.preview else 4
    samples = args.samples if args.samples else (32 if args.preview else 512)
    width, height = WIDTH * scale, HEIGHT * scale
    PREVIEW.mkdir(parents=True, exist_ok=True)
    atlas = np.empty((height * len(PALETTES), width, 4), dtype=np.float32)
    for row, palette in enumerate(PALETTES):
        path = PREVIEW / f"{palette[0]}-{'Preview' if args.preview else 'Final'}.png"
        render(gauge(palette), width, height, samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(width * height * 4, dtype=np.float32)
        image.pixels.foreach_get(pixels)
        # Blenderは下から並べるので、左側のオレンジを後半へ入れる。
        bottom = (len(PALETTES) - row - 1) * height
        atlas[bottom : bottom + height] = pixels.reshape(height, width, 4)

    image = bpy.data.images.new(
        "Gauges", width=width, height=height * len(PALETTES), alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(PREVIEW / "Gauges.png" if args.preview else RESOURCE)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
