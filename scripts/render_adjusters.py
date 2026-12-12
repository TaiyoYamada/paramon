"""パラメータ調整のキーを、通常・選択・通常押下・選択押下の順に焼き込む。"""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import OUTPUT, finish, render, studio

UNIT = 0.015
WIDTH = 368
HEIGHT = 58


def rounded_shell(name, center, layers, materials, side_slots=None, chamfer=False):
    rings = []
    for half_width, half_height, radius, depth in layers:
        ring = []
        for corner, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            corner_radius = radius * 1.78 if chamfer and sx == sy else radius
            for step in range(9):
                angle = (corner + step / 8) * math.pi / 2
                x = sx * (half_width - corner_radius) + corner_radius * math.cos(angle)
                y = sy * (half_height - corner_radius) + corner_radius * math.sin(angle)
                if chamfer and sx == sy:
                    # 操作盤や出撃キーと同じ向きの対角を落とす。
                    plane = half_width + half_height - radius * 1.45
                    clip = max(0, sx * x + sy * y - plane)
                    x -= sx * clip * 0.5
                    y -= sy * clip * 0.5
                ring.append(((center + x) * UNIT, y * UNIT, depth * UNIT))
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


def selector(width, height, selected, pressed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Selector studio")
    scene.world.color = (0.12, 0.13, 0.16)

    rubber = finish("Vulcanized base", "151B22", 0.04, 0.62)
    alloy = finish("Glass-beaded titanium", "556B7A", 0.60, 0.31, "97A7AF", 0.12)
    edge = finish("Machined shoulder", "8FA0A8", 0.50, 0.26)
    seal = finish("Recessed seal", "0C131C", 0.05, 0.51)
    if selected:
        skirt = finish("Burnt-orange anodizing", "A74319", 0.27, 0.34)
        low, upper = ("DC671D", "FCAF40") if pressed else ("F58326", "FFCA5D")
        face = finish("Amber enamel", low, 0.05, 0.34, upper, 0.24)
    else:
        skirt = finish("Blue-black anodizing", "182A3B", 0.30, 0.38)
        low, upper = ("202C3B", "3C4F64") if pressed else ("263649", "465B71")
        face = finish("Slate enamel", low, 0.13, 0.39, upper, 0.25)

    x = width / 2
    y = height / 2
    rounded_shell(
        "Rubber foot",
        0,
        [
            (x - 3.3, y - 4.7, 6.2, 0),
            (x - 1.0, y - 2.0, 8.0, 1.8),
            (x - 1.0, y - 2.0, 8.0, 3.4),
            (x - 1.8, y - 2.8, 7.2, 4.2),
        ],
        [rubber],
        chamfer=True,
    )
    rounded_shell(
        "Folded titanium cradle",
        0,
        [
            (x - 1.8, y - 3.3, 7.2, 3.4),
            (x - 0.8, y - 2.1, 8.3, 4.5),
            (x - 0.8, y - 2.1, 8.3, 6.4),
            (x - 1.7, y - 3.1, 7.4, 8.7),
            (x - 3.4, y - 4.8, 6.6, 9.8),
            (x - 5.0, y - 6.4, 5.7, 9.3),
        ],
        [alloy, edge, seal],
        [0, 0, 0, 1, 2],
        chamfer=True,
    )
    top = 11.5 if pressed else 20.5
    cap = rounded_shell(
        "Enamel keycap",
        0,
        [
            (x - 5.2, y - 6.7, 7.2, 6.2),
            (x - 4.0, y - 5.8, 8.3, top - 4.8),
            (x - 3.1, y - 4.9, 8.9, top - 3.4),
            (x - 3.6, y - 5.5, 8.4, top - 1.7),
            (x - 4.5, y - 6.0, 7.8, top - 0.65),
            (x - 5.8, y - 6.9, 6.8, top),
        ],
        [skirt, face],
        [0, 0, 1, 1, 1],
        chamfer=True,
    )

    studio(scene, False)
    target = Vector((0, 0, 12 * UNIT))
    camera = scene.camera
    camera.location = target + Vector((0, -3.3, 10))
    camera.rotation_euler = (
        (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    camera.data.ortho_scale = width * UNIT
    return scene, cap, top


def adjuster(selected, pressed):
    scene, cap, top = selector(WIDTH, HEIGHT, selected, pressed)
    bevel = finish("Bead-blasted socket wall", "3E4955", 0.32, 0.40)
    glass = finish("Smoked icon well", "141D29", 0.11, 0.43, "313C49", 0.13)
    display = finish("Smoked value well", "111922", 0.09, 0.52, "222C39", 0.1)
    for name, center, width, radius, surface in (
        ("Icon socket", 29, 45, 10.0, glass),
        ("Value window", 309, 78, 8.0, display),
    ):
        cutter = rounded_shell(
            name,
            center - WIDTH / 2,
            [
                (width / 2 - 2.1, 18.0, radius - 2.1, top - 2.5),
                (width / 2 - 1.6, 18.8, radius - 1.6, top - 1.9),
                (width / 2, 20.4, radius, top + 0.4),
                (width / 2, 20.4, radius, top + 2),
            ],
            [surface, bevel],
            [0, 1, 1],
            chamfer=True,
        )
        carve = cap.modifiers.new(name, "BOOLEAN")
        carve.operation = "DIFFERENCE"
        carve.object = cutter
        carve.material_mode = "TRANSFER"
        cutter.hide_render = True
    return scene


def save_atlas(output, build_scene, width, height, samples):
    states = ((False, False), (True, False), (False, True), (True, True))
    output.parent.mkdir(parents=True, exist_ok=True)
    atlas = np.zeros((height * len(states), width, 4), np.float32)
    with TemporaryDirectory(dir=output.parent) as directory:
        for index, state in enumerate(states):
            path = Path(directory) / f"{index}.png"
            render(build_scene(*state), width, height, samples, path)
            image = bpy.data.images.load(str(path))
            pixels = np.empty(height * width * 4, np.float32)
            image.pixels.foreach_get(pixels)
            bottom = (len(states) - index - 1) * height
            atlas[bottom : bottom + height] = pixels.reshape(height, width, 4)

    image = bpy.data.images.new(
        output.stem, width=width, height=height * len(states), alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(output)
    image.file_format = "PNG"
    image.save()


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
    save_atlas(
        args.output, adjuster, WIDTH * args.scale, HEIGHT * args.scale, args.samples
    )


if __name__ == "__main__":
    main()
