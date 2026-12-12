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
    scene.world.color = (.12, .13, .15)

    rubber = keys.finish("Graphite gasket", "242A31", .07, .58)
    metal = keys.finish("Satin titanium", "8A8D8D", .62, .33, "C1C1B9")
    ceramic = keys.finish("Warm white ceramic", "9CA5A7", .02, .33, "DED5BD", .16)
    grip = keys.finish("Graphite finger pocket", "2B353B", .11, .47, "4A4947")
    grip_rib = keys.finish("Soft grip ridges", "616568", .09, .55)
    orange = keys.finish("Orange index", "FF731C", .14, .30, "FFB351", .22)

    keys.housing("Seat", rubber, .825, .85, -.035,
                 [(.07, 0), (.024, .011), (0, .045), (0, .085), (.027, .13), (.075, .14)])
    keys.housing("Collar", metal, .813, .83, -.028,
                 [(.032, .087), (0, .104), (0, .142), (.012, .16), (.055, .18)])
    top = .33 if pressed else .53
    center = .013
    layers = [
        (.758, .781, .151, ceramic),
        (.781, .817, .190, ceramic),
        (.793, .826, top - .11, ceramic),
        (.788, .817, top - .06, ceramic),
        (.752, .771, top - .013, ceramic),
        (.690, .710, top, ceramic),
        (.363, .538, top, ceramic),
        (.329, .509, top - .028, ceramic),
        (.298, .469, top - .092, grip),
        (.260, .428, top - .115, grip),
    ]
    # 上面から奥へつながる面を張り、指を置く部分を実際にくぼませる。
    rings = [
        [(px * x / .81, py * y / .83 + center, pz)
         for px, py, pz in keys.contour(.81, .83, 0, z, 0)]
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
        ("Index", orange, .222, .062, center),
        ("Upper grip", grip_rib, .195, .040, center + .194),
        ("Lower grip", grip_rib, .195, .040, center - .194),
    ]:
        inset = keys.housing(name, material, .81, .83, 0,
                             [(.039, top - .117), (0, top - .111),
                              (.014, top - .099), (.037, top - .093)])
        inset.scale.x = half_width / .81
        inset.scale.y = half_height / .83
        inset.location.y = y

    keys.studio(scene, pressed)
    scene.camera.location = (0, -3.2, 10)
    scene.camera.rotation_euler = (-scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera.location.z += .08
    scene.camera.data.ortho_scale = 1.94
    return scene


def main():
    spec = importlib.util.spec_from_file_location("render_keys", Path(__file__).with_name("render_keys.py"))
    keys = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(keys)

    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=256)
    parser.add_argument("--samples", type=int, default=128)
    parser.add_argument("--output", type=Path, default=keys.OUTPUT.parent / "Controls/Fader.png")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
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
        atlas[:, frame * size:(frame + 1) * size] = pixels.reshape(size, size, 4)

    image = bpy.data.images.new("Fader", width=2 * size, height=size, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
