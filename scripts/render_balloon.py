"""ホームのセリフ用に、象牙色のホーローをかぶせた吹き出しを撮影する。"""

import argparse
import importlib
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
studio = importlib.import_module("render_keys")
OUTPUT = ROOT.parent / "Logs/ArtDirection/Balloon/Balloon.png"
PIXELS_PER_UNIT = 60
FRAME_WIDTH = 432
FRAME_HEIGHT = 192
SHADOW_FADE_WIDTH = 24


def outline():
    # 360×120上で輪郭を引く。しっぽの根元も同じ曲線に含めて継ぎ目をなくす。
    start = (57, 3)
    segments = [
        (start, (331, 3), (331, 3), 1),
        ((345, 3), (356, 14), (356, 28), 20),
        ((356, 28), (356, 85), (356, 85), 1),
        ((356, 99), (345, 110), (331, 110), 20),
        ((331, 110), (57, 110), (57, 110), 1),
        ((42, 110), (32, 99), (32, 85), 20),
        ((32, 78), (25, 79), (11, 81), 14),
        ((6, 82), (3, 79), (7, 75), 12),
        ((14, 67), (32, 59), (32, 44), 20),
        ((32, 44), (32, 28), (32, 28), 1),
        ((32, 14), (43, 3), start, 20),
    ]
    points = []
    for control1, control2, end, steps in segments:
        for step in range(steps):
            t = step / steps
            u = 1 - t
            x, y = (
                u**3 * a + 3 * u**2 * t * b + 3 * u * t**2 * c + t**3 * d
                for a, b, c, d in zip(start, control1, control2, end)
            )
            points.append(Vector((x - 180, 60 - y)))
        start = end
    return list(reversed(points))


def shell(points, charcoal, enamel):
    normals = []
    count = len(points)
    for index, point in enumerate(points):
        before = (point - points[index - 1]).normalized()
        after = (points[(index + 1) % count] - point).normalized()
        tangent = (before + after).normalized()
        inset_direction = Vector((-tangent.y, tangent.x))
        # 先だけ内側へ倒すと、細くなる上下の縁が重ならない。
        tip_blend = min(1.0, (point.x + 175) / 16)
        tip_blend = tip_blend**2 * (3 - 2 * tip_blend)
        normals.append(Vector((1.0, 0.0)).lerp(inset_direction, tip_blend))

    # 同じ輪郭から下辺、チャコール枠、ホーローの丸い縁を積み上げる。
    levels = [
        (0.9, -2.1, 0),
        (0.1, -1.9, 1.3),
        (0.0, -1.4, 3.0),
        (0.0, -0.6, 4.8),
        (0.2, 0.0, 5.8),
        (0.7, 0.0, 6.8),
        (1.5, 0.0, 7.5),
        (2.5, 0.0, 7.9),
        (3.5, 0.0, 8.0),
        (3.5, 0.0, 8.9),
        (3.7, 0.0, 9.7),
        (4.1, 0.0, 10.35),
        (4.8, 0.0, 10.8),
        (5.8, 0.0, 11.05),
        (6.8, 0.0, 11.1),
    ]
    vertices = [
        (
            (point.x + normal.x * inset) / PIXELS_PER_UNIT,
            (point.y + normal.y * inset + y) / PIXELS_PER_UNIT,
            z / PIXELS_PER_UNIT,
        )
        for inset, y, z in levels
        for point, normal in zip(points, normals)
    ]
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(levels) - 1):
        for index in range(count):
            current = ring * count + index
            following = ring * count + (index + 1) % count
            faces.append((current, following, following + count, current + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))

    mesh = bpy.data.meshes.new("Balloon shell")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(charcoal)
    mesh.materials.append(enamel)
    for index, polygon in enumerate(mesh.polygons):
        polygon.material_index = int(index > 8 * count)
        polygon.use_smooth = index != 0 and index != len(mesh.polygons) - 1
    balloon = bpy.data.objects.new("Balloon shell", mesh)
    bpy.context.collection.objects.link(balloon)


def make_balloon():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Hangar fill")
    scene.world.color = (0.14, 0.13, 0.12)

    charcoal = studio.finish("Charcoal housing", "24231F", 0.08, 0.45)
    enamel = studio.finish("Ivory enamel", "F4EADD", 0.04, 0.38, clear=0.28)
    shell(outline(), charcoal, enamel)

    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, -0.015))
    bpy.context.object.is_shadow_catcher = True
    for position, power, width, height, color in [
        ((-2.1, 3.5, 4.3), 214, 5.2, 3.2, (1.0, 0.96, 0.90)),
        ((0.1, 3.4, 1.15), 156, 6.3, 0.50, (1.0, 0.89, 0.73)),
        ((2.9, -1.7, 4.9), 115, 4.0, 3.5, (1.0, 0.98, 0.94)),
    ]:
        bpy.ops.object.light_add(type="AREA", location=position)
        light = bpy.context.object
        light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
        light.data.shape = "RECTANGLE"
        light.data.size = width
        light.data.size_y = height
        light.data.energy = power
        light.data.color = color

    bpy.ops.object.camera_add(location=(0, 0, 9))
    camera = bpy.context.object
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = FRAME_WIDTH / PIXELS_PER_UNIT
    scene.camera = camera
    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--width", type=int, default=FRAME_WIDTH * 4)
    parser.add_argument("--samples", type=int, default=256)
    parser.add_argument("--output", type=Path, default=OUTPUT)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    height, remainder = divmod(args.width * FRAME_HEIGHT, FRAME_WIDTH)
    if args.width <= 0 or remainder:
        parser.error("--width は9の正の倍数を指定してください")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    output = args.output.resolve()
    studio.render(make_balloon(), args.width, height, args.samples, output)

    # シェルの外に足した余白で、レンダー枠まで届く薄い影を消す。
    image = bpy.data.images.load(str(output))
    pixels = np.empty(args.width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    x = np.arange(args.width)
    y = np.arange(height)
    edge_x = np.minimum(x, args.width - 1 - x)
    edge_y = np.minimum(y, height - 1 - y)
    distance = np.minimum(edge_x[None, :], edge_y[:, None])
    fade_width = SHADOW_FADE_WIDTH * args.width / FRAME_WIDTH
    fade = np.clip(distance / fade_width, 0, 1)
    pixels.reshape(height, args.width, 4)[:, :, 3] *= fade**2 * (3 - 2 * fade)
    image.pixels.foreach_set(pixels)
    image.save()
