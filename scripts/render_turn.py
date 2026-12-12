"""きせかえ画面の左右の回転矢印を一枚のアトラスに焼き込む。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import OUTPUT, finish, render, studio

PREVIEWS = OUTPUT.parent / "Turn"
DESTINATION = OUTPUT.parents[2] / "Assets/Game/Presentation/Resources/Turn.png"
DIRECTIONS = (("Left", -1), ("Right", 1))


def outline(direction):
    outer = []
    inner = []
    for step in range(81):
        progress = step / 80
        angle = math.radians(34 + 229 * progress)
        center = Vector((1.31 * math.cos(angle), 1.64 * math.sin(angle)))
        normal = Vector((1.64 * math.cos(angle), 1.31 * math.sin(angle))).normalized()
        half_width = 0.22 + 0.14 * progress
        outer.append(center + normal * half_width)
        inner.append(center - normal * half_width)

    # 軌道の接線へ矢じりを伸ばし、手前で横向きになるようにする。
    tangent = Vector((-normal.y, normal.x))
    head = [center + normal * 0.94, center + tangent * 1.32, center - normal * 0.94]
    points = [(point.x * direction, point.y) for point in outer + head + inner[::-1]]
    return points if direction > 0 else points[::-1]


def arrow(direction):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Turn studio")
    scene.world.color = (0.075, 0.078, 0.082)
    shadow = finish("Burnt sienna underside", "392115", 0.16, 0.39)
    wall = finish("Amber enamel side", "743208", 0.17, 0.31, "EB7315", 0.32)
    split = wall.node_tree.nodes.get("Separate XYZ")
    ramp = wall.node_tree.nodes.get("Color Ramp")
    wall.node_tree.links.new(split.outputs["Z"], ramp.inputs[0])
    yellow = finish("Polished yellow enamel", "E69606", 0.08, 0.31, "F6B919", 0.24)
    rim = finish("Golden shoulder", "F5A117", 0.18, 0.24, clear=0.42)

    contour = outline(direction)
    count = len(contour)
    vertices = [(x, y, z) for z in (0, 0.34) for x, y in contour]
    faces = [tuple(reversed(range(count)))]
    for i in range(count):
        next_i = (i + 1) % count
        faces.append((i, next_i, next_i + count, i + count))
    faces.append(tuple(range(count, count * 2)))

    mesh = bpy.data.meshes.new("Turn arrow")
    mesh.from_pydata(vertices, [], faces)
    for material in (shadow, wall, yellow, rim):
        mesh.materials.append(material)
    for polygon in mesh.polygons[1:-1]:
        polygon.material_index = 1
    mesh.polygons[-1].material_index = 2
    obj = bpy.data.objects.new(mesh.name, mesh)
    bpy.context.collection.objects.link(obj)

    rounding = obj.modifiers.new("Enamel bevel", "BEVEL")
    rounding.width = 0.095
    rounding.segments = 6
    rounding.material = 3
    rounding.harden_normals = True

    studio(scene, False)
    for lamp in scene.objects:
        if lamp.type == "LIGHT":
            lamp.data.energy *= 0.32 if lamp.location.y > 5 else 0.72
    bpy.ops.object.light_add(type="AREA", location=(-0.75, 4.9, 2.3))
    reflection = bpy.context.object
    reflection.rotation_euler = (
        (Vector((0, 0, 0.34)) - reflection.location).to_track_quat("-Z", "Y").to_euler()
    )
    reflection.data.shape = "RECTANGLE"
    reflection.data.size = 4.8
    reflection.data.size_y = 0.28
    reflection.data.energy = 41
    reflection.data.color = (1, 0.97, 0.88)

    target = Vector((-0.04 * direction, -0.06, 0.17))
    view_angle = math.radians(25)
    camera = scene.camera
    camera.location = target + Vector(
        (0, -10 * math.cos(view_angle), 10 * math.sin(view_angle))
    )
    camera.rotation_euler = (
        (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    camera.data.ortho_scale = 3.72
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 2
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--final", action="store_true")
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    width, height, samples = (640, 512, 384) if args.final else (160, 128, 96)
    PREVIEWS.mkdir(parents=True, exist_ok=True)

    atlas = np.empty((height, width * len(DIRECTIONS), 4), dtype=np.float32)
    for index, (name, direction) in enumerate(DIRECTIONS):
        path = PREVIEWS / f"{name}-{width}.png"
        render(arrow(direction), width, height, samples, path)
        if args.final:
            image = bpy.data.images.load(str(path))
            pixels = np.empty(width * height * 4, dtype=np.float32)
            image.pixels.foreach_get(pixels)
            atlas[:, index * width : (index + 1) * width] = pixels.reshape(
                height, width, 4
            )

    if args.final:
        image = bpy.data.images.new(
            "Turn", width=width * len(DIRECTIONS), height=height, alpha=True
        )
        image.pixels.foreach_set(atlas.ravel())
        image.filepath_raw = str(DESTINATION)
        image.file_format = "PNG"
        image.save()


if __name__ == "__main__":
    main()
