"""フェーダーの通常と押下を横2コマの透過画像に焼き込む。"""

import argparse
import importlib.util
import sys
from pathlib import Path

import bpy
import numpy as np


def fader(keys, pressed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.color = (0.12, 0.13, 0.15)

    rubber = keys.finish("Graphite gasket", "242A31", 0.07, 0.58)
    metal = keys.finish("Satin titanium", "8A8D8D", 0.62, 0.33, "C1C1B9")
    ceramic = keys.finish("Warm white ceramic", "9CA5A7", 0.02, 0.33, "DED5BD", 0.16)
    grip = keys.finish("Graphite finger pocket", "2B353B", 0.11, 0.47, "4A4947")
    grip_rib = keys.finish("Soft grip ridges", "616568", 0.09, 0.55)
    orange = keys.finish("Orange index", "FF731C", 0.14, 0.30, "FFB351", 0.22)

    keys.housing(
        "Seat",
        rubber,
        0.825,
        0.85,
        -0.035,
        [
            (0.07, 0),
            (0.024, 0.011),
            (0, 0.045),
            (0, 0.085),
            (0.027, 0.13),
            (0.075, 0.14),
        ],
    )
    keys.housing(
        "Collar",
        metal,
        0.813,
        0.83,
        -0.028,
        [(0.032, 0.087), (0, 0.104), (0, 0.142), (0.012, 0.16), (0.055, 0.18)],
    )
    top = 0.33 if pressed else 0.53
    center = 0.013
    layers = [
        (0.758, 0.781, 0.151, ceramic),
        (0.781, 0.817, 0.190, ceramic),
        (0.793, 0.826, top - 0.11, ceramic),
        (0.788, 0.817, top - 0.06, ceramic),
        (0.752, 0.771, top - 0.013, ceramic),
        (0.690, 0.710, top, ceramic),
        (0.363, 0.538, top, ceramic),
        (0.329, 0.509, top - 0.028, ceramic),
        (0.298, 0.469, top - 0.092, grip),
        (0.260, 0.428, top - 0.115, grip),
    ]
    # 上面から奥へつながる面を張り、指を置く部分を実際にくぼませる。
    rings = [
        [
            (px * x / 0.81, py * y / 0.83 + center, pz)
            for px, py, pz in keys.contour(0.81, 0.83, 0, z, 0)
        ]
        for x, y, z, _ in layers
    ]
    width = len(rings[0])
    vertices = [point for ring in rings for point in ring]
    faces = [tuple(reversed(range(width)))]
    for ring in range(len(rings) - 1):
        start = ring * width
        for index in range(width):
            a = start + index
            b = start + (index + 1) % width
            faces.append((a, b, b + width, a + width))
    faces.append(tuple(range(len(vertices) - width, len(vertices))))
    mesh = bpy.data.meshes.new("Ceramic slider")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(ceramic)
    mesh.materials.append(grip)
    for face in mesh.polygons[1:-1]:
        layer = (face.index - 1) // width
        face.material_index = 1 if layers[layer][3] == grip else 0
        face.use_smooth = layer != 5
    mesh.polygons[-1].material_index = 1
    knob = bpy.data.objects.new(mesh.name, mesh)
    bpy.context.collection.objects.link(knob)

    for name, material, half_width, half_height, y in [
        ("Index", orange, 0.222, 0.062, center),
        ("Upper grip", grip_rib, 0.195, 0.040, center + 0.194),
        ("Lower grip", grip_rib, 0.195, 0.040, center - 0.194),
    ]:
        inset = keys.housing(
            name,
            material,
            0.81,
            0.83,
            0,
            [
                (0.039, top - 0.117),
                (0, top - 0.111),
                (0.014, top - 0.099),
                (0.037, top - 0.093),
            ],
        )
        inset.scale.x = half_width / 0.81
        inset.scale.y = half_height / 0.83
        inset.location.y = y

    keys.studio(scene, pressed)
    scene.camera.location = (0, -3.2, 10)
    scene.camera.rotation_euler = (
        (-scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    scene.camera.location.z += 0.08
    scene.camera.data.ortho_scale = 1.94
    return scene


def main():
    spec = importlib.util.spec_from_file_location(
        "render_keys", Path(__file__).with_name("render_keys.py")
    )
    keys = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(keys)

    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=256)
    parser.add_argument("--samples", type=int, default=128)
    parser.add_argument(
        "--output", type=Path, default=keys.OUTPUT.parent / "Controls/Fader.png"
    )
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    args.output.parent.mkdir(parents=True, exist_ok=True)
    size = args.size
    atlas = np.zeros((size, 2 * size, 4), np.float32)
    for frame in range(2):
        scene = fader(keys, pressed=bool(frame))
        path = args.output.with_name(f"{args.output.stem}-{frame}.png")
        keys.render(scene, size, size, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(size * size * 4, np.float32)
        image.pixels.foreach_get(pixels)
        atlas[:, frame * size : (frame + 1) * size] = pixels.reshape(size, size, 4)

    image = bpy.data.images.new("Fader", width=2 * size, height=size, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
