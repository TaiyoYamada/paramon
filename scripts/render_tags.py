"""相手選択の名札を橙、ミントの順で透過アトラスに書き出す。"""

import argparse
import importlib
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
render_keys = importlib.import_module("render_keys")
OUTPUT = ROOT.parent / "Logs/ArtDirection/Tags/Tags.png"
PIXELS_PER_UNIT = 50
ATLAS_WIDTH = 320
ATLAS_HEIGHT = 80
SCALE = 5


def outline(left, width, tail):
    right = width - 5
    start = (14, 4)
    segments = [
        ((14, 4), (right - 10, 4), (right - 10, 4), 1),
        ((right - 7, 4), (right - 5, 5), (right - 3, 8), 8),
        ((right - 1, 10), (right, 12), (right, 15), 8),
        ((right, 15), (right, 39), (right, 39), 1),
        ((right, 45), (right - 4, 49), (right - 10, 49), 12),
        *tail,
        ((14, 49), (14, 49), (14, 49), 1),
        ((8, 49), (5, 45), (5, 39), 12),
        ((5, 39), (5, 15), (5, 15), 1),
        ((5, 12), (6, 10), (8, 8), 8),
        ((10, 5), (12, 4), (14, 4), 8),
    ]
    points = []
    for first, second, end, steps in segments:
        for step in range(steps):
            t = step / steps
            u = 1 - t
            x, y = (
                u**3 * a + 3 * u**2 * t * b + 3 * u * t**2 * c + t**3 * d
                for a, b, c, d in zip(start, first, second, end)
            )
            points.append(Vector((left + x - ATLAS_WIDTH / 2, ATLAS_HEIGHT / 2 - y)))
        start = end
    return list(reversed(points))


def press(name, points, materials):
    count = len(points)
    normals = []
    for index, point in enumerate(points):
        incoming = (point - points[index - 1]).normalized()
        outgoing = (points[(index + 1) % count] - point).normalized()
        tangent = (incoming + outgoing).normalized()
        # しっぽの先では細い面の内側へ縁がはみ出さないよう幅を絞る。
        tip_blend = min(1.0, max(0.0, (point.y + 29) / 8))
        bevel_width = 0.45 + 0.55 * tip_blend
        normals.append(Vector((-tangent.y, tangent.x)) * bevel_width)

    # 細い外周だけ面の向きを変え、字が乗る平らな面から光の筋を外す。
    levels = [
        (0.45, 0.0, 0),
        (0.10, 0.45, 0),
        (0.00, 1.15, 0),
        (0.08, 1.75, 0),
        (0.35, 2.25, 1),
        (0.72, 2.65, 1),
        (1.13, 2.89, 1),
        (1.55, 3.00, 2),
        (2.02, 3.04, 2),
    ]
    vertices = [
        (
            (point.x + normal.x * inset) / PIXELS_PER_UNIT,
            (point.y + normal.y * inset) / PIXELS_PER_UNIT,
            height / PIXELS_PER_UNIT,
        )
        for inset, height, _ in levels
        for point, normal in zip(points, normals)
    ]
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(levels) - 1):
        for index in range(count):
            a = ring * count + index
            b = ring * count + (index + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for material in materials:
        mesh.materials.append(material)
    for polygon in mesh.polygons[1:-1]:
        ring = (polygon.index - 1) // count
        polygon.use_smooth = True
        polygon.material_index = levels[ring + 1][2]
    mesh.polygons[-1].material_index = 2
    badge = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(badge)


def make_tags():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop fill")
    scene.world.color = (0.19, 0.19, 0.18)

    orange_tail = [
        ((105, 49), (47, 49), (47, 49), 1),
        ((37, 49), (22, 64), (9, 67), 14),
        ((5, 68), (3.5, 66), (6.5, 62), 10),
        ((9.5, 58), (25, 49), (19, 49), 16),
    ]
    mint_tail = [
        ((185, 49), (118, 49), (118, 49), 1),
        ((110, 49), (106.5, 63), (102, 67), 14),
        ((100.8, 68.4), (99.2, 68.4), (98, 67), 10),
        ((93.5, 63), (90, 49), (82, 49), 14),
    ]
    orange = (
        render_keys.finish("Burnished copper", "7E350F", 0.64, 0.33),
        render_keys.finish("Bright copper", "FF9C45", 0.66, 0.27),
        render_keys.finish("Orange enamel", "EE6213", 0.22, 0.45, "FA8828", 0.22),
    )
    mint = (
        render_keys.finish("Burnished green", "286550", 0.64, 0.33),
        render_keys.finish("Bright green", "9CEFBF", 0.66, 0.27),
        render_keys.finish("Mint enamel", "47BE76", 0.22, 0.45, "68E5C1", 0.22),
    )
    press("Self badge", outline(0, 120, orange_tail), orange)
    press("Opponent badge", outline(120, 200, mint_tail), mint)

    for position, power, width, height, color in [
        ((-1.8, 3.4, 4.1), 305, 6.8, 3.9, (1.0, 0.97, 0.93)),
        ((0.2, 3.0, 1.3), 270, 7.6, 0.5, (1.0, 0.92, 0.80)),
        ((1.6, -2.9, 3.7), 140, 6.0, 2.8, (0.94, 0.99, 1.0)),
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
    camera.data.ortho_scale = ATLAS_WIDTH / PIXELS_PER_UNIT
    scene.camera = camera
    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--samples", type=int, default=40)
    parser.add_argument("--output", type=Path, default=OUTPUT)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    args.output.parent.mkdir(parents=True, exist_ok=True)
    render_keys.render(
        make_tags(),
        ATLAS_WIDTH * SCALE,
        ATLAS_HEIGHT * SCALE,
        args.samples,
        args.output,
    )
