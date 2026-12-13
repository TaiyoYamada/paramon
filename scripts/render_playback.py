"""戦闘とリプレイの操作アイコンを透過アトラスに焼き込む。"""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))


from render_keys import finish, render, studio

TILES = ("Speed", "Fast", "Skip", "Previous", "Play", "Pause", "Next", "Restart")


def casting(name, outline, height, depth, bevel, paint, capped=None):
    count = len(outline)
    if capped is None:
        capped = [tuple(range(count))]
    vertices = [(x, y, z) for z in (height - depth, height) for x, y in outline]
    faces = [tuple(reversed(face)) for face in capped]
    for corner in range(count):
        following = (corner + 1) % count
        faces.append((corner, following, following + count, corner + count))
    faces.extend(tuple(corner + count for corner in face) for face in capped)

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for material in paint:
        mesh.materials.append(material)
    for face in mesh.polygons[-len(capped) :]:
        face.material_index = 1
    part = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(part)
    shoulder = part.modifiers.new("Polished radius", "BEVEL")
    shoulder.width = bevel
    shoulder.segments = 5
    shoulder.material = 2
    shoulder.harden_normals = True


def bar(name, center, width, length, rotation, paint):
    # 端の切り欠きは、立体が小さく映っても短い傾斜面として残す。
    x, y = width / 2, length / 2
    cut = width * 0.2
    corners = [
        (-x + cut, -y),
        (x - cut, -y),
        (x, -y + cut),
        (x, y - cut),
        (x - cut, y),
        (-x + cut, y),
        (-x, y - cut),
        (-x, -y + cut),
    ]
    c, s = math.cos(rotation), math.sin(rotation)
    outline = [
        (center[0] + a * c - b * s, center[1] + a * s + b * c) for a, b in corners
    ]
    casting(name, outline, 0.28, 0.24, min(0.075, 0.14 * width), paint)


def arrow(name, center, width, height, direction, paint):
    # 切り詰めた先端と角の斜面で、太い輪郭のまま部品の厚みを見せる。
    points = [
        (-0.50, -0.41),
        (-0.39, -0.50),
        (0.44, -0.067),
        (0.50, 0),
        (0.44, 0.067),
        (-0.39, 0.50),
        (-0.50, 0.41),
    ]
    outline = [(center + direction * x * width, y * height) for x, y in points]
    if direction < 0:
        outline.reverse()
    casting(name, outline, 0.32, 0.28, 0.085, paint)


def dial(fast, ivory, amber, steel):
    center_y = -0.71
    angles = [math.radians(-14 + i * 208 / 64) for i in range(65)]
    lip = [
        (radius * math.cos(angle), center_y + radius * math.sin(angle))
        for radius, sweep in ((1.92, angles), (1.59, angles[::-1]))
        for angle in sweep
    ]
    count = len(lip)
    segments = [(i, i + 1, count - 2 - i, count - 1 - i) for i in range(64)]
    casting("Forged dial rim", lip, 0.29, 0.26, 0.073, ivory, segments)
    for index, degrees in enumerate((15, 45, 75, 105, 135, 165)):
        angle = math.radians(degrees)
        major = index in (0, 2, 5)
        distance = 1.29
        center = (distance * math.cos(angle), center_y + distance * math.sin(angle))
        color = amber if fast and index < 2 else steel
        bar(
            "Index mark",
            center,
            0.21 if major else 0.16,
            0.34 if major else 0.26,
            angle - math.pi / 2,
            color,
        )

    angle = math.radians(10 if fast else 122)
    c, s = math.cos(angle), math.sin(angle)
    needle = [
        (-0.31, -0.19),
        (1.44, -0.141),
        (1.67, -0.035),
        (1.67, 0.035),
        (1.44, 0.141),
        (-0.31, 0.19),
    ]
    casting(
        "Pumpkin enamel needle",
        [(x * c - y * s, center_y + x * s + y * c) for x, y in needle],
        0.49,
        0.25,
        0.063,
        amber,
    )
    hub = [
        (
            0.35 * math.cos(i * math.tau / 48),
            center_y + 0.35 * math.sin(i * math.tau / 48),
        )
        for i in range(48)
    ]
    casting("Polished pivot", hub, 0.55, 0.30, 0.072, ivory)


def restart(ivory):
    # 継ぎ目を消した一枚の鋳物にして、軌道と矢じりの反射をつなげる。
    outside = []
    inside = []
    for index in range(65):
        progress = index / 64
        angle = math.radians(-137 + 239 * progress)
        center = Vector((1.36 * math.cos(angle), 1.30 * math.sin(angle)))
        normal = Vector((math.cos(angle), math.sin(angle)))
        radius = 0.23 + 0.08 * progress
        outside.append(center + normal * radius)
        inside.append(center - normal * radius)
    tangent = Vector((-normal.y, normal.x))
    head = [center + normal * 0.67, center + tangent * 1.14, center - normal * 0.67]
    outline = [tuple(point) for point in outside + head + inside[::-1]]
    casting("Rewind ring", outline, 0.32, 0.28, 0.08, ivory)


def icon(tile):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Playback studio")
    scene.world.color = (0.13, 0.13, 0.13)
    ivory = (
        finish("Warm titanium wall", "5F4A42", 0.24, 0.34),
        finish("Ivory ceramic", "F6EAD6", 0.02, 0.28, clear=0.34),
        finish("Pearl shoulder", "D7C7B3", 0.25, 0.26, clear=0.37),
    )
    amber = (
        finish("Copper wall", "632A16", 0.34, 0.31),
        finish("Pumpkin enamel", "F28220", 0.02, 0.29, "FFAC51", 0.30),
        finish("Golden shoulder", "D07733", 0.24, 0.28, clear=0.33),
    )
    steel = (
        finish("Graphite wall", "22272C", 0.2, 0.36),
        finish("Satin titanium", "9B9F9E", 0.2, 0.34),
        finish("Silver edge", "818A8A", 0.32, 0.31),
    )

    if tile in ("Speed", "Fast"):
        dial(tile == "Fast", ivory, amber, steel)
    elif tile == "Skip":
        arrow("First transport vane", -1.18, 1.19, 2.47, 1, ivory)
        arrow("Second transport vane", 0.15, 1.19, 2.47, 1, ivory)
        bar("Transport stop", (1.43, 0), 0.44, 2.55, 0, amber)
    elif tile in ("Previous", "Next"):
        direction = 1 if tile == "Next" else -1
        arrow("Step vane", -direction * 0.35, 2.05, 2.80, direction, ivory)
        bar("Step stop", (direction * 1.24, 0), 0.54, 2.80, 0, amber)
    elif tile == "Play":
        arrow("Play vane", 0.14, 2.85, 3.18, 1, ivory)
    elif tile == "Pause":
        for x in (-0.61, 0.61):
            bar("Pause rail", (x, 0), 0.76, 2.84, 0, ivory)
    else:
        restart(amber)

    studio(scene, False)
    for lamp in scene.objects:
        if lamp.type == "LIGHT":
            lamp.data.energy *= 0.16 if lamp.location.y > 5 else 0.66
    scene.camera.location = (0, -0.82, 10)
    scene.camera.rotation_euler = (
        (-scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    scene.camera.data.ortho_scale = 4.46
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 1
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=384)
    parser.add_argument("--samples", type=int, default=192)
    parser.add_argument("--output", type=Path, required=True)
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    destination = options.output.resolve()
    destination.parent.mkdir(parents=True, exist_ok=True)
    size = options.size
    atlas = np.empty((size * 2, size * 4, 4), dtype=np.float32)
    pixels = np.empty(size * size * 4, dtype=np.float32)

    with TemporaryDirectory(dir=destination.parent) as scratch:
        for index, tile in enumerate(TILES):
            scene = icon(tile)
            path = Path(scratch) / f"{tile}.png"
            render(scene, size, size, options.samples, path)
            image = bpy.data.images.load(str(path))
            image.pixels.foreach_get(pixels)
            column = index % 4
            row = 1 - index // 4
            atlas[
                row * size : (row + 1) * size, column * size : (column + 1) * size
            ] = pixels.reshape(size, size, 4)

    image = bpy.data.images.new("Playback", width=size * 4, height=size * 2, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(destination)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
