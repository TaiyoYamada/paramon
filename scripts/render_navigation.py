"""音量と移動の記号を透過アトラスの横一列に焼き込む。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import OUTPUT, finish, render, studio

SIZE = 384
ARTBOARD = 256
SCALE = 4.8 / ARTBOARD
DESTINATION = OUTPUT.parent / "Nav/Navigation.png"
TILES = ("Sound", "Mute", "Back", "Forward", "Record")


def rounded_outline(corners):
    outline = []
    vertices = [Vector((x, y)) for x, y, _ in corners]
    for index, (_, _, radius) in enumerate(corners):
        corner = vertices[index]
        before = (vertices[index - 1] - corner).normalized()
        after = (vertices[(index + 1) % len(vertices)] - corner).normalized()
        half_angle = before.angle(after) / 2
        tangent = radius / math.tan(half_angle)
        center = corner + (before + after).normalized() * (
            radius / math.sin(half_angle)
        )
        start = corner + before * tangent - center
        end = corner + after * tangent - center
        angle = math.atan2(start.y, start.x)
        sweep = math.atan2(start.x * end.y - start.y * end.x, start.dot(end))
        for step in range(17):
            theta = angle + sweep * step / 16
            outline.append(
                (
                    center.x + radius * math.cos(theta),
                    center.y + radius * math.sin(theta),
                )
            )
    return outline


def sound_band(inner, outer, angle):
    outline = []
    for radius, direction in ((outer, 1), (inner, -1)):
        for step in range(65):
            theta = math.radians(direction * angle * (step / 32 - 1))
            outline.append(
                (104 + radius * math.cos(theta), 128 + radius * math.sin(theta))
            )
    count = len(outline)
    cap = [
        (index, index + 1, count - index - 2, count - index - 1)
        for index in range(count // 2 - 1)
    ]
    return outline, cap


def enamel(name, outline, materials, cap=None):
    plane = [
        ((x - ARTBOARD / 2) * SCALE, (ARTBOARD / 2 - y) * SCALE) for x, y in outline
    ]
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(plane, plane[1:] + plane[:1]))
    count = len(plane)
    if cap is None:
        cap = [tuple(range(count))]
    if area < 0:
        plane.reverse()
        cap = [tuple(count - 1 - index for index in reversed(face)) for face in cap]

    plane = [Vector(point) for point in plane]
    inset_vectors = []
    for index, point in enumerate(plane):
        before = (point - plane[index - 1]).normalized()
        after = (plane[(index + 1) % len(plane)] - point).normalized()
        inward = Vector((-before.y - after.y, before.x + after.x))
        inset_vectors.append(inward / (1 + before.dot(after)))

    # 凹形の輪郭にも一定幅の面取りを残すため、外周と天面の間に断面を積む。
    sections = [(0, 0), (0, 0.054)]
    for step in range(1, 7):
        angle = math.pi * step / 12
        sections.append(
            (0.037 * (1 - math.cos(angle)), 0.054 + 0.063 * math.sin(angle))
        )
    vertices = [
        (point.x + normal.x * distance, point.y + normal.y * distance, height)
        for distance, height in sections
        for point, normal in zip(plane, inset_vectors)
    ]
    faces = [tuple(reversed(face)) for face in cap]
    bevel_start = len(faces) + count
    for section in range(len(sections) - 1):
        start = section * count
        for index in range(count):
            first = start + index
            second = start + (index + 1) % count
            faces.append((first, second, second + count, first + count))
    top = len(vertices) - count
    faces.extend(tuple(top + index for index in face) for face in cap)

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for material in materials:
        mesh.materials.append(material)
    for face in mesh.polygons[bevel_start : -len(cap)]:
        face.material_index = 2
    for face in mesh.polygons[-len(cap) :]:
        face.material_index = 1
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)


def navigation(tile):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Navigation studio")
    scene.world.color = (0.21, 0.21, 0.21)
    white = (
        finish("Ivory edge", "777D86", 0.28, 0.36),
        finish("White enamel", "FEFEFC", 0.0, 0.3, clear=0.34),
        finish("Pearl shoulder", "DBDFDF", 0.18, 0.29, clear=0.3),
    )
    red = (
        finish("Vermilion edge", "621811", 0.22, 0.37),
        finish("Vermilion enamel", "F1422C", 0.0, 0.31, clear=0.3),
        finish("Vermilion shoulder", "F57957", 0.12, 0.33),
    )
    black = (
        finish("Carbon edge", "111317", 0.0, 0.51),
        finish("Carbon enamel", "18191B", 0.0, 0.44, clear=0.06),
        finish("Carbon shoulder", "363637", 0.12, 0.42),
    )

    if tile in ("Sound", "Mute"):
        speaker = [
            (26, 97, 10),
            (64, 97, 2),
            (130, 50, 3),
            (130, 206, 3),
            (64, 159, 2),
            (26, 159, 10),
        ]
        enamel("Speaker", rounded_outline(speaker), white)
    if tile == "Sound":
        for name, inner, outer, angle in (
            ("Inner wave", 66, 83, 42),
            ("Outer wave", 105, 123, 43),
        ):
            outline, cap = sound_band(inner, outer, angle)
            enamel(name, outline, white, cap)
    if tile == "Mute":
        cross = [
            (-39, -11, 10),
            (-11, -11, 2),
            (-11, -39, 10),
            (11, -39, 10),
            (11, -11, 2),
            (39, -11, 10),
            (39, 11, 10),
            (11, 11, 2),
            (11, 39, 10),
            (-11, 39, 10),
            (-11, 11, 2),
            (-39, 11, 10),
        ]
        diagonal = 1.2 / math.sqrt(2)
        outline = rounded_outline(
            [
                (192 + (x - y) * diagonal, 128 + (x + y) * diagonal, radius * 1.2)
                for x, y, radius in cross
            ]
        )
        enamel("Mute cross", outline, red)
    if tile == "Back":
        arrow = [
            (10, 128, 19),
            (105, 36, 17),
            (132, 60, 16),
            (80, 111, 2),
            (235, 111, 16),
            (235, 145, 16),
            (80, 145, 2),
            (132, 196, 16),
            (105, 220, 17),
        ]
        enamel("Back arrow", rounded_outline(arrow), white)
    if tile in ("Forward", "Record"):
        paint = black if tile == "Forward" else white
        chevron = [
            (45, 23, 20),
            (66, 29, 18),
            (137, 128, 21),
            (66, 227, 18),
            (45, 233, 20),
            (26, 208, 20),
            (86, 128, 2),
            (26, 48, 20),
        ]
        for offset in (0, 96):
            outline = rounded_outline(
                [(x + offset, y, radius) for x, y, radius in chevron]
            )
            enamel("Forward chevron", outline, paint)

    studio(scene, False)
    for lamp in scene.objects:
        if lamp.type == "LIGHT":
            lamp.data.energy *= 0.26 if lamp.location.y > 5 else 0.96
    scene.camera.location = (0, -0.85, 10)
    scene.camera.rotation_euler = (
        (-scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 2
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--samples", type=int, default=384)
    parser.add_argument("--output", type=Path, default=DESTINATION)
    options = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    destination = options.output.resolve()
    destination.parent.mkdir(parents=True, exist_ok=True)
    DESTINATION.parent.mkdir(parents=True, exist_ok=True)

    atlas = np.empty((SIZE, SIZE * len(TILES), 4), dtype=np.float32)
    for index, tile in enumerate(TILES):
        path = DESTINATION.parent / f"{tile}.png"
        render(navigation(tile), SIZE, SIZE, options.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(SIZE * SIZE * 4, dtype=np.float32)
        image.pixels.foreach_get(pixels)
        atlas[:, index * SIZE : (index + 1) * SIZE] = pixels.reshape(SIZE, SIZE, 4)

    image = bpy.data.images.new(
        "Navigation", width=SIZE * len(TILES), height=SIZE, alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(destination)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
