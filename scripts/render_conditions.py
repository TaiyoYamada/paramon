"""対戦条件の南京錠とサイコロを、透過PNGの2列に書き出す。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Euler, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from render_keys import finish, render

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/ArtDirection/Conditions"


def box(name, center, dimensions, radius, material):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    bevel = obj.modifiers.new("Rounded casting", "BEVEL")
    bevel.width = radius
    bevel.segments = 8
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    return obj


def normals(obj):
    for face in obj.data.polygons:
        face.use_smooth = True
    modifier = obj.modifiers.new("Flat face normals", "WEIGHTED_NORMAL")
    modifier.keep_sharp = True


def subtract(obj, cutter):
    bpy.context.view_layer.objects.active = obj
    cut = obj.modifiers.new("Recess", "BOOLEAN")
    cut.operation = "DIFFERENCE"
    cut.object = cutter
    bpy.ops.object.modifier_apply(modifier=cut.name)
    bpy.data.objects.remove(cutter, do_unlink=True)


def padlock():
    charcoal = finish("Charcoal housing", "343943", 0.22, 0.37, clear=0.2)
    amber = finish("Amber casing", "ED8E17", 0.26, 0.31, "FFC356", 0.27)
    steel = finish("Stainless shackle", "CFDCE6", 0.79, 0.26)
    dark = finish("Keyway", "10151B", 0.02, 0.51)
    body = box("Housing", (0, 0.065, -0.37), (1.86, 0.67, 1.37), 0.17, charcoal)
    normals(body)

    panel = box("Amber face", (0, -0.28, -0.36), (1.76, 0.29, 1.29), 0.135, amber)
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=64,
        radius=0.181,
        depth=0.4,
        location=(0, -0.43, -0.22),
        rotation=(math.pi / 2, 0, 0),
    )
    subtract(panel, bpy.context.object)
    stem = box("Keyway stem", (0, -0.43, -0.408), (0.2, 0.4, 0.34), 0.029, dark)
    subtract(panel, stem)
    normals(panel)
    box("Keyway backing", (0, -0.258, -0.35), (0.49, 0.042, 0.65), 0.017, dark)

    curve = bpy.data.curves.new("Bent shackle", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = 0.124
    curve.bevel_resolution = 8
    curve.use_fill_caps = True
    bend = curve.splines.new("POLY")
    arc = [
        (
            math.cos(i * math.pi / 48) * 0.545,
            0,
            0.65 + math.sin(i * math.pi / 48) * 0.545,
            1,
        )
        for i in range(49)
    ]
    points = [(0.545, 0, 0.09, 1), *arc, (-0.545, 0, 0.09, 1)]
    bend.points.add(len(points) - 1)
    for point, coordinate in zip(bend.points, points):
        point.co = coordinate
    bend.use_smooth = True
    shackle = bpy.data.objects.new("Stainless shackle", curve)
    bpy.context.collection.objects.link(shackle)
    curve.materials.append(steel)


PIPS = (
    ((0, 0),),
    ((-1, -1), (1, 1)),
    ((-1, -1), (0, 0), (1, 1)),
    ((-1, -1), (-1, 1), (1, -1), (1, 1)),
    ((-1, -1), (-1, 1), (0, 0), (1, -1), (1, 1)),
    ((-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1)),
)
# 法線、面の横、面の縦の順。向かい合う面は 1+6、2+5、3+4。
FACES = (
    ((0, 0, 1), (1, 0, 0), (0, 1, 0)),
    ((0, -1, 0), (1, 0, 0), (0, 0, 1)),
    ((1, 0, 0), (0, 1, 0), (0, 0, 1)),
    ((-1, 0, 0), (0, -1, 0), (0, 0, 1)),
    ((0, 1, 0), (-1, 0, 0), (0, 0, 1)),
    ((0, 0, -1), (-1, 0, 0), (0, 1, 0)),
)


def die(name, center, angles, size, shell, ink):
    cube = box(name, (0, 0, 0), (1, 1, 1), 0.105, shell)
    dots = []
    for face, pattern in zip(FACES, PIPS):
        normal, horizontal, vertical = map(Vector, face)
        for x, y in pattern:
            offset = horizontal * (0.216 * x) + vertical * (0.216 * y)
            bpy.ops.mesh.primitive_uv_sphere_add(
                segments=24,
                ring_count=16,
                radius=0.087,
                location=offset + normal * 0.526,
            )
            subtract(cube, bpy.context.object)
            bpy.ops.mesh.primitive_uv_sphere_add(
                segments=24,
                ring_count=12,
                radius=0.075,
                location=offset + normal * 0.469,
            )
            dot = bpy.context.object
            dot.name = "Recessed pip"
            dot.rotation_euler = normal.to_track_quat("Z", "Y").to_euler()
            dot.scale.z = 0.15
            dot.data.materials.append(ink)
            for polygon in dot.data.polygons:
                polygon.use_smooth = True
            dots.append(dot)
    normals(cube)
    # 目と外装は同じ回転を与え、すべての面の対応を保つ。
    orientation = Euler(tuple(math.radians(angle) for angle in angles)).to_quaternion()
    for obj in [cube, *dots]:
        obj.location = Vector(center) + orientation @ (obj.location * size)
        obj.rotation_euler = (
            orientation @ obj.rotation_euler.to_quaternion()
        ).to_euler()
        obj.scale *= size


def dice():
    mint = finish("Mint enamel", "49CEB2", 0.1, 0.33, clear=0.25)
    ivory = finish("Ivory enamel", "F0EAE0", 0.08, 0.33, clear=0.22)
    ink = finish("Black pip inlay", "253742", 0.06, 0.44)
    die("Mint die", (-0.64, 0.17, -0.13), (-9, 13, 7), 1.19, mint, ink)
    die("Ivory die", (0.74, -0.24, 0.11), (88, -18, -13), 1.10, ivory, ink)


def studio(camera_position, target, frame):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workbench")
    scene.world.color = (0.14, 0.15, 0.17)
    for position, power, width, height, color in (
        ((-3, -3.4, 5), 218, 4.4, 3.6, (1, 0.94, 0.85)),
        ((0, -3.9, 0.1), 55, 3.8, 2.7, (1, 0.94, 0.86)),
        ((4, -2, 2), 120, 3.3, 4.0, (0.79, 0.90, 1)),
        ((-1, 2.6, 3), 205, 3.7, 1.5, (1, 0.91, 0.76)),
        ((1.4, 2.8, 0.15), 92, 2.1, 3.4, (0.78, 0.91, 1)),
    ):
        bpy.ops.object.light_add(type="AREA", location=position)
        light = bpy.context.object
        light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
        light.data.shape = "RECTANGLE"
        light.data.size = width
        light.data.size_y = height
        light.data.energy = power
        light.data.color = color
    bpy.ops.object.camera_add(location=camera_position)
    camera = bpy.context.object
    camera.rotation_euler = (
        (Vector(target) - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = frame
    scene.camera = camera
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=512)
    parser.add_argument("--samples", type=int, default=192)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    size = args.size
    OUTPUT.mkdir(parents=True, exist_ok=True)
    atlas = np.empty((size, 2 * size, 4), np.float32)
    for column, (name, model, camera, target, frame) in enumerate(
        (
            ("Padlock", padlock, (2.1, -7, 2.7), (0, 0, 0.09), 3.03),
            ("Dice", dice, (1.6, -6, 3.8), (0.04, 0, 0.02), 3.32),
        )
    ):
        scene = studio(camera, target, frame)
        model()
        path = OUTPUT / f"{name}.png"
        render(scene, size, size, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(size * size * 4, np.float32)
        image.pixels.foreach_get(pixels)
        atlas[:, column * size : (column + 1) * size] = pixels.reshape(size, size, 4)
    image = bpy.data.images.new("Conditions", width=2 * size, height=size, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(OUTPUT / "Conditions.png")
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
