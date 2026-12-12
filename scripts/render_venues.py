"""会場ボタンの金属枠を、通常・選択・通常押下・選択押下の順に焼き込む。"""

import argparse
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import OUTPUT, finish, render, studio

WIDTH = 243
HEIGHT = 73
UNIT = 0.02
FRAMES = OUTPUT.parent / "Venues"


def shell(name, layers, materials, wall_materials):
    vertices = []
    for left, top, right, bottom, cut, depth in layers:
        contour = (
            (left + cut, top),
            (left, top + cut),
            (left, bottom - cut),
            (left + cut, bottom),
            (right - cut, bottom),
            (right, bottom - cut),
            (right, top + cut),
            (right - cut, top),
        )
        vertices.extend(
            ((x - WIDTH / 2) * UNIT, (HEIGHT / 2 - y) * UNIT, depth * UNIT)
            for x, y in contour
        )

    count = 8
    faces = [tuple(reversed(range(count)))]
    for layer in range(len(layers) - 1):
        start = layer * count
        for index in range(count):
            a = start + index
            b = start + (index + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for material in materials:
        mesh.materials.append(material)
    for face in mesh.polygons[1:-1]:
        face.material_index = wall_materials[(face.index - 1) // count]
    mesh.polygons[-1].material_index = len(materials) - 1
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def venue(selected, pressed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.color = (0.1, 0.11, 0.14)
    gasket = finish("Graphite gasket", "0E1015", 0.06, 0.62)
    chassis = finish("Cut steel", "3C4047", 0.58, 0.4, "565B62", 0.08)
    if selected:
        shoulder = finish("Gold alloy shadow", "8D5D29", 0.58, 0.39)
        rim = finish("Champagne gold", "D39E47", 0.43, 0.34, "FFE99B", 0.13)
    else:
        shoulder = finish("Dark alloy shadow", "20242B", 0.52, 0.52)
        rim = finish("Brushed alloy", "545963", 0.66, 0.45, "85898E", 0.08)
    graphite = finish("Graphite nameplate", "191B21", 0.1, 0.61, "282B32", 0.05)
    window = finish("Window floor", "11141A", 0.04, 0.78)
    recess = finish("Window bevel", "202328", 0.3, 0.54)
    inner = finish("Black window lip", "080B10", 0.06, 0.72)

    shell(
        "Base",
        [
            (2.3, 1.8, 240.7, 72.2, 6, 0),
            (1, 1, 242, 72, 6.5, 1),
            (1, 1, 242, 72, 6.5, 3),
            (1.8, 1.8, 241.2, 71.2, 6, 3.7),
        ],
        [gasket, chassis],
        [0, 0, 1],
    )

    shift = 2 if pressed else 0
    top = 5.4 if pressed else 9.8
    shell(
        "Metal rim",
        [
            (2, 1 + shift, 241, 69 + shift, 6, 2.9),
            (2, 1 + shift, 241, 69 + shift, 6, top - 1.6),
            (2.75, 1.75 + shift, 240.25, 68.25 + shift, 5.3, top - 0.65),
            (3.7, 2.7 + shift, 239.3, 67.3 + shift, 4.6, top),
        ],
        [shoulder, rim],
        [0, 1, 1],
    )
    face = shell(
        "Nameplate and window surround",
        [
            (4.2, 3.6 + shift, 238.4, 66.85 + shift, 3, top - 0.08),
            (4.65, 4.1 + shift, 237.9, 66.45 + shift, 2.8, top + 0.95),
        ],
        [recess, graphite],
        [0],
    )

    # 窓の画像を重ねても、外周に黒い溝が残る寸法で彫る。
    cutter = shell(
        "Square window",
        [
            (6.6, 8.6 + shift, 145.4, 64.4 + shift, 0.02, top + 0.15),
            (6.4, 8.3 + shift, 145.6, 64.7 + shift, 0.03, top + 0.42),
            (5.36, 6.85 + shift, 147.0, 65.85 + shift, 0.04, top + 0.48),
            (5.04, 6.5 + shift, 147.35, 66.12 + shift, 0.05, top + 1.3),
        ],
        [window, inner],
        [1, 1, 1],
    )
    cutter.data.polygons[0].material_index = 0
    carve = face.modifiers.new("Recessed windscreen", "BOOLEAN")
    carve.operation = "DIFFERENCE"
    carve.object = cutter
    carve.material_mode = "TRANSFER"
    cutter.hide_render = True

    studio(scene, False)
    for light in bpy.data.lights:
        light.energy *= 0.67
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = WIDTH * UNIT
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 2
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--scale", type=int, default=4)
    parser.add_argument("--samples", type=int, default=384)
    parser.add_argument(
        "--output",
        type=Path,
        default=OUTPUT.parents[2] / "Assets/Game/Presentation/Resources/Venues.png",
    )
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    FRAMES.mkdir(parents=True, exist_ok=True)
    args.output.parent.mkdir(parents=True, exist_ok=True)

    width, height = WIDTH * args.scale, HEIGHT * args.scale
    states = ((False, False), (True, False), (False, True), (True, True))
    atlas = np.zeros((height * len(states), width, 4), np.float32)
    for index, (selected, pressed) in enumerate(states):
        path = FRAMES / f"{args.output.stem}-{index}.png"
        render(venue(selected, pressed), width, height, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(height * width * 4, np.float32)
        image.pixels.foreach_get(pixels)
        bottom = (len(states) - index - 1) * height
        atlas[bottom : bottom + height] = pixels.reshape(height, width, 4)

    image = bpy.data.images.new(
        "Venues", width=width, height=height * len(states), alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
