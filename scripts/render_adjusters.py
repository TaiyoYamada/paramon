"""パラメータ調整のキーを、通常・選択・通常押下・選択押下の順に焼き込む。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import OUTPUT, finish, render, rgb, studio

UNIT = 0.015
WIDTH = 368
HEIGHT = 58


def rounded_shell(name, center, layers, materials, side_slots=None):
    rings = []
    for half_width, half_height, radius, depth in layers:
        ring = []
        for corner, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            for step in range(9):
                angle = (corner + step / 8) * math.pi / 2
                x = center + sx * (half_width - radius) + radius * math.cos(angle)
                y = sy * (half_height - radius) + radius * math.sin(angle)
                ring.append((x * UNIT, y * UNIT, depth * UNIT))
        rings.append(ring)

    count = len(rings[0])
    vertices = [point for ring in rings for point in ring]
    faces = [tuple(reversed(range(count)))]
    for layer in range(len(rings) - 1):
        offset = layer * count
        for index in range(count):
            a = offset + index
            b = offset + (index + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for material in materials:
        mesh.materials.append(material)
    for face in mesh.polygons[1:-1]:
        face.use_smooth = True
        if side_slots is not None:
            face.material_index = side_slots[(face.index - 1) // count]
    mesh.polygons[-1].material_index = len(materials) - 1
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def adjuster(selected, pressed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.color = (0.1, 0.11, 0.14)
    rubber = finish("Graphite gasket", "10131A", 0.04, 0.66)
    rail = finish("Satin frame", "3A3D45", 0.56, 0.46, "515658", 0.06)
    lower_wall = finish(
        "Anodized skirt", "AA3D00" if selected else "171C24", 0.13, 0.42
    )
    enamel = (
        finish("Tangerine enamel", "FF8508", 0.04, 0.31, "FFAF32", 0.20)
        if selected
        else finish("Silk graphite", "242932", 0.11, 0.52, "343D48", 0.11)
    )
    if selected:
        shader = enamel.node_tree.nodes.get("Principled BSDF")
        shader.inputs["Emission Color"].default_value = rgb("FF9B20")
        shader.inputs["Emission Strength"].default_value = 0.30
    bevel = finish("Well bevel", "56422F" if selected else "333E48", 0.20, 0.38)
    glass = finish("Smoked instrument glass", "10141A", 0.07, 0.51, "222B34", 0.1)
    display = finish("Graphite instrument window", "0F1217", 0.06, 0.62, "1B2026", 0.05)

    rounded_shell(
        "Gasket",
        0,
        [
            (180, 24, 8, 0),
            (182, 26, 10, 1.6),
            (182, 26, 10, 4),
            (180.5, 25, 9, 6.5),
        ],
        [rubber],
    )
    rounded_shell(
        "Metal frame",
        0,
        [
            (180, 25, 8.5, 4),
            (182.5, 26.5, 9.5, 5.5),
            (182.5, 26.5, 9.5, 8.5),
            (181, 25.5, 8.5, 10),
            (178, 23.5, 7.5, 10.6),
        ],
        [rail],
    )
    top = 12.4 if pressed else 21
    key = rounded_shell(
        "Key cap",
        0,
        [
            (179, 24, 8.0, 7),
            (179.8, 24.5, 8.5, top - 4.6),
            (179.1, 24.1, 8.2, top - 2.4),
            (178.0, 23.5, 7.6, top - 0.9),
            (176.4, 22.9, 7.0, top),
        ],
        [lower_wall, enamel],
        [0, 0, 1, 1],
    )

    for name, center, width, radius, surface in (
        ("Icon socket", 29, 44, 15, glass),
        ("Value window", 309, 78, 9, display),
    ):
        # くぼみを実際に削り、明るい天板にも深さが出るようにする。
        cutter = rounded_shell(
            name,
            center - WIDTH / 2,
            [
                (width / 2 - 2.1, 19.1, radius - 2, top - 1.6),
                (width / 2 - 1.6, 19.6, radius - 1.5, top - 1.2),
                (width / 2, 21.2, radius, top + 0.3),
                (width / 2, 21.2, radius, top + 2),
            ],
            [surface, bevel],
            [0, 1, 1],
        )
        carve = key.modifiers.new(name, "BOOLEAN")
        carve.operation = "DIFFERENCE"
        carve.object = cutter
        carve.material_mode = "TRANSFER"
        cutter.hide_render = True

    studio(scene, False)
    target = Vector((0, 0, 15 * UNIT))
    camera = scene.camera
    camera.location = target + Vector((0, -2.2, 10))
    camera.rotation_euler = (
        (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    camera.data.ortho_scale = WIDTH * UNIT
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--scale", type=int, default=4)
    parser.add_argument("--samples", type=int, default=384)
    parser.add_argument(
        "--output", type=Path, default=OUTPUT.parent / "Adjusters/Adjusters.png"
    )
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    args.output.parent.mkdir(parents=True, exist_ok=True)
    width, height = WIDTH * args.scale, HEIGHT * args.scale
    states = ((False, False), (True, False), (False, True), (True, True))
    atlas = np.zeros((height * len(states), width, 4), np.float32)
    frames = OUTPUT.parent / "Adjusters"
    frames.mkdir(parents=True, exist_ok=True)
    for index, (selected, pressed) in enumerate(states):
        path = frames / f"{args.output.stem}-{index}.png"
        render(adjuster(selected, pressed), width, height, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(height * width * 4, np.float32)
        image.pixels.foreach_get(pixels)
        bottom = (len(states) - index - 1) * height
        atlas[bottom : bottom + height] = pixels.reshape(height, width, 4)

    image = bpy.data.images.new(
        "Adjusters", width=width, height=height * len(states), alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
