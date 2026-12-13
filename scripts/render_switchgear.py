"""格納庫の共通キーを、7色の通常・押下スプライトに焼く。"""

import argparse
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

WIDTH = 720
HEIGHT = 288

# ParamonControls.Key の行順。上面、手前側、縁の釉薬。
COATINGS = (
    ("夜のブルーグレー", "455975", "24354C", "1A2B41"),
    ("橙の琺瑯", "FFAA22", "EF6517", "AF360B"),
    ("乳白のセラミック", "FAF4E4", "C5CBCE", "9BAAB2"),
    ("青緑の琺瑯", "6BF1D8", "22B49B", "0F827A"),
    ("黄の琺瑯", "FFE054", "E89B17", "AA6810"),
    ("珊瑚の琺瑯", "FFA183", "EF685B", "AC4238"),
    ("つや消しの黒鉛", "343C48", "232B37", "1A202A"),
)

CHASSIS = (
    (-3.04, -0.60),
    (-2.81, -0.98),
    (-2.54, -1.105),
    (-2.19, -1.10),
    (-1.98, -1.06),
    (1.98, -1.06),
    (2.22, -1.105),
    (2.58, -1.105),
    (2.99, -0.79),
    (3.06, -0.62),
    (3.06, 0.63),
    (2.63, 1.015),
    (2.32, 1.015),
    (2.11, 1.08),
    (-2.56, 1.08),
    (-2.90, 0.96),
    (-3.04, 0.70),
)
CAP = (
    (-2.94, -0.58),
    (-2.57, -0.94),
    (-2.26, -0.99),
    (1.98, -0.99),
    (2.26, -0.88),
    (2.44, -0.85),
    (2.86, -0.50),
    (2.97, -0.28),
    (2.97, 0.56),
    (2.48, 1.015),
    (-2.52, 1.015),
    (-2.81, 0.89),
    (-2.94, 0.63),
)


def linear(color):
    return tuple((int(color[i : i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)) + (1,)


def finish(name, color, roughness, metallic=0, coat=0, lower=None):
    material = bpy.data.materials.new(name)
    nodes, links = material.node_tree.nodes, material.node_tree.links
    shader = nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = linear(color)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Coat Weight"].default_value = coat
    shader.inputs["Coat Roughness"].default_value = 0.22
    if lower is not None:
        coords = nodes.new("ShaderNodeTexCoord")
        axes = nodes.new("ShaderNodeSeparateXYZ")
        shade = nodes.new("ShaderNodeValToRGB")
        shade.color_ramp.elements[0].position = 0.07
        shade.color_ramp.elements[0].color = linear(lower)
        shade.color_ramp.elements[1].position = 0.95
        shade.color_ramp.elements[1].color = linear(color)
        links.new(coords.outputs["Generated"], axes.inputs[0])
        links.new(axes.outputs["Y"], shade.inputs[0])
        links.new(shade.outputs["Color"], shader.inputs["Base Color"])
    return material


def roll_corners(outline, width):
    points = []
    for index, point in enumerate(outline):
        corner = Vector(point)
        previous = Vector(outline[index - 1])
        following = Vector(outline[(index + 1) % len(outline)])
        before = corner.lerp(previous, min(0.45, width / (previous - corner).length))
        after = corner.lerp(following, min(0.45, width / (following - corner).length))
        for step in range(7):
            t = step / 6
            points.append(
                (1 - t) ** 2 * before + 2 * t * (1 - t) * corner + t**2 * after
            )
    return points


def shell(name, outline, profiles, materials):
    count = len(outline)
    vertices = [
        (x * width, y * length + shift, level)
        for width, length, shift, level, _ in profiles
        for x, y in outline
    ]
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(profiles) - 1):
        offset = ring * count
        for i in range(count):
            a = offset + i
            b = offset + (i + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    for material in materials:
        mesh.materials.append(material)
    for face in mesh.polygons[1:-1]:
        face.use_smooth = True
        face.material_index = profiles[(face.index - 1) // count + 1][4]
    mesh.polygons[-1].material_index = profiles[-1][4]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def light(name, location, power, width, height, color):
    data = bpy.data.lights.new(name, "AREA")
    data.shape = "RECTANGLE"
    data.size, data.size_y = width, height
    data.energy, data.color = power, color
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (-obj.location).to_track_quat("-Z", "Y").to_euler()


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    stone = finish("黒い鋳造アルミ", "202730", 0.46, 0.58)
    metal = finish("ガラスビーズ仕上げのチタン", "556169", 0.42, 0.71)
    edge = finish("磨いた切削面", "8F9DA2", 0.27, 0.73)
    collar = finish("キートップのチタン縁", "A3AFB7", 0.29, 0.64)
    rubber = finish("加硫ゴム", "191E23", 0.6)
    sleeve = finish("キーの摺動体", "212833", 0.34, 0.3)

    outline = roll_corners(CHASSIS, 0.14)
    shell(
        "床に接する防振材",
        outline,
        (
            (0.967, 0.982, 0, 0.012, 0),
            (0.994, 1.014, 0, 0.038, 0),
            (1.002, 1.028, 0, 0.072, 0),
            (0.998, 1.026, 0, 0.125, 0),
            (0.979, 1.001, 0, 0.147, 0),
        ),
        (rubber,),
    )
    shell(
        "切削した固定枠",
        outline,
        (
            (0.981, 0.994, 0, 0.096, 0),
            (1.000, 1.014, 0, 0.135, 0),
            (1.000, 1.018, 0, 0.184, 0),
            (0.993, 1.012, 0, 0.211, 1),
            (0.993, 1.012, 0, 0.275, 1),
            (0.990, 1.002, 0, 0.305, 1),
            (0.981, 0.972, 0, 0.339, 2),
            (0.969, 0.944, 0, 0.346, 2),
            (0.933, 0.881, 0, 0.330, 0),
        ),
        (stone, metal, edge),
    )
    shell(
        "キートップを受けるパッキン",
        outline,
        (
            (0.901, 0.900, 0, 0.310, 0),
            (0.962, 0.953, 0, 0.343, 0),
            (0.963, 0.954, 0, 0.362, 0),
            (0.946, 0.921, 0, 0.388, 0),
            (0.904, 0.855, 0, 0.373, 0),
        ),
        (rubber,),
    )

    face = roll_corners(CAP, 0.17)
    stem = shell(
        "キートップの摺動体",
        face,
        (
            (0.909, 0.83, 0.027, 0.322, 0),
            (0.923, 0.86, 0.027, 0.357, 0),
            (0.936, 0.86, 0.027, 0.625, 0),
        ),
        (sleeve,),
    )
    cap = shell(
        "縁を丸めて焼成したキートップ",
        face,
        (
            (0.953, 0.883, 0.026, 0.474, 2),
            (0.974, 0.928, 0.022, 0.488, 2),
            (0.989, 0.955, 0.020, 0.514, 2),
            (0.989, 0.958, 0.020, 0.546, 2),
            (0.983, 0.949, 0.026, 0.562, 2),
            (0.984, 0.950, 0.026, 0.571, 0),
            (0.989, 0.966, 0.026, 0.675, 0),
            (0.981, 0.967, 0.025, 0.725, 0),
            (0.967, 0.946, 0.022, 0.770, 1),
            (0.950, 0.908, 0.019, 0.802, 1),
            (0.930, 0.861, 0.014, 0.817, 1),
            (0.906, 0.795, 0.011, 0.814, 1),
            (0.874, 0.690, 0.007, 0.803, 1),
            (0.839, 0.546, 0.003, 0.790, 1),
            (0.805, 0.391, 0.002, 0.782, 1),
            (0.785, 0.216, 0.000, 0.779, 1),
        ),
        (edge_coating(COATINGS[0]), face_coating(COATINGS[0], 0), collar),
    )

    # 押し面の切り欠きから、キーを垂直に支えるガイドがのぞく。
    guide = roll_corners(
        (
            (2.49, -1.03),
            (2.73, -1.00),
            (2.99, -0.75),
            (3.00, -0.64),
            (2.89, -0.55),
            (2.75, -0.72),
            (2.50, -0.91),
        ),
        0.025,
    )
    shell(
        "右端のチタン製ガイド",
        guide,
        (
            (0.983, 0.964, -0.02, 0.255, 0),
            (1.000, 0.990, -0.01, 0.290, 0),
            (1.000, 1.000, 0, 0.405, 0),
            (0.991, 0.970, -0.01, 0.438, 1),
            (0.984, 0.929, -0.02, 0.451, 0),
        ),
        (metal, edge),
    )

    spring_curve = bpy.data.curves.new("キーを戻す圧縮ばね", "CURVE")
    spring_curve.dimensions = "3D"
    spring_curve.bevel_depth = 0.015
    spring_curve.bevel_resolution = 4
    helix = spring_curve.splines.new("POLY")
    helix.points.add(72)
    for i, point in enumerate(helix.points):
        phase = i / 72
        angle = math.tau * 2.75 * phase
        point.co = (0.067 * math.cos(angle), 0.067 * math.sin(angle), phase, 1)
    spring = bpy.data.objects.new("キーを戻す圧縮ばね", spring_curve)
    bpy.context.collection.objects.link(spring)
    spring.location = (-2.43, -1.006, 0.344)
    spring_curve.materials.append(edge)

    scene.render.engine = "CYCLES"
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.world = bpy.data.worlds.new("格納庫の環境光")
    background = scene.world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (0.36, 0.44, 0.53, 1)
    background.inputs["Strength"].default_value = 0.35

    bpy.ops.mesh.primitive_plane_add(size=200)
    bpy.context.object.is_shadow_catcher = True

    camera = bpy.data.objects.new(
        "正面からの製品撮影", bpy.data.cameras.new("正面からの製品撮影")
    )
    bpy.context.collection.objects.link(camera)
    camera.location = (0, -6.15, 11.95)
    aim = Vector((0, -0.012, 0.41))
    camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 6.44
    scene.camera = camera

    light("天井の大窓", (0, 2.0, 7.4), 650, 14.4, 2.7, (1.0, 0.94, 0.85))
    light("天面をなぞる反射板", (0, 4.3, 5.2), 315, 13.2, 0.6, (1.0, 0.98, 0.92))
    light("手前の反射板", (0, -4.2, 2.4), 96, 11.1, 2.3, (0.82, 0.92, 1.0))
    light("右端の反射板", (5.9, 0.6, 2.8), 75, 1.4, 2.7, (0.72, 0.90, 1.0))
    return scene, cap, stem, helix


def edge_coating(paint):
    name, _, lower, side = paint
    return finish(f"{name}・小口", lower, 0.33, 0.12, 0.24, side)


def face_coating(paint, row):
    name, upper, lower, _ = paint
    roughness = 0.54 if row == 6 else 0.34
    coat = 0 if row == 6 else 0.24
    return finish(f"{name}・押し面", upper, roughness, 0.04, coat, lower)


def seamless_strip(pixels):
    height, width = pixels.shape[:2]
    x = (np.arange(width) + 0.5) / width
    y = (np.arange(height) + 0.5) / height
    # 横に引き延ばす4割の範囲と、その端の反射をそろえる。
    middle = pixels[:, width * 3 // 8 : width * 5 // 8].mean(axis=1, keepdims=True)
    weight = np.clip((0.267 - np.abs(x - 0.5)) / 0.065, 0, 1)
    weight = (weight * weight * (3 - 2 * weight))[None, :, None]
    pixels *= 1 - weight
    pixels += middle * weight

    # 金属枠の輪郭を残し、枠の下を回り込む影だけをセルの手前で消す。
    side = np.minimum(x, 1 - x)[None, :] * width / height
    ends = np.minimum(y, 1 - y)[:, None]
    corner = (side + ends - 0.063) / 0.18
    fade = np.minimum(np.minimum(side / 0.11, ends / 0.107), corner)
    opacity = pixels[:, :, 3]
    solid = (opacity - 0.84) / 0.15
    fade = np.clip(np.maximum(fade, solid), 0, 1)
    opacity *= fade * fade * (3 - 2 * fade)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--scale", type=float, default=1)
    parser.add_argument("--samples", type=int, default=96)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])

    width, height = round(WIDTH * args.scale), round(HEIGHT * args.scale)
    scene, cap, stem, helix = build()
    scene.cycles.samples = args.samples
    scene.cycles.use_denoising = True
    scene.render.resolution_percentage = 100
    scene.render.resolution_x, scene.render.resolution_y = width, height
    args.output.parent.mkdir(parents=True, exist_ok=True)

    atlas = np.empty((height * len(COATINGS), 2 * width, 4), dtype=np.float32)
    with tempfile.TemporaryDirectory(dir=args.output.parent) as temp:
        frame = Path(temp) / "Key.png"
        scene.render.filepath = str(frame)
        for index, paint in enumerate(COATINGS):
            if index > 0:
                cap.data.materials[0] = edge_coating(paint)
                cap.data.materials[1] = face_coating(paint, index)
            row = len(COATINGS) - 1 - index
            for down in range(2):
                cap.location.z = stem.location.z = -0.302 * down
                spring_height = 0.092 if down else 0.22
                for i, point in enumerate(helix.points):
                    point.co.z = spring_height * i / 72
                bpy.ops.render.render(write_still=True)
                image = bpy.data.images.load(str(frame))
                pixels = np.empty(width * height * 4, dtype=np.float32)
                image.pixels.foreach_get(pixels)
                bpy.data.images.remove(image)
                pixels = pixels.reshape(height, width, 4)
                seamless_strip(pixels)
                atlas[
                    row * height : (row + 1) * height, down * width : (down + 1) * width
                ] = pixels

    image = bpy.data.images.new(
        "Keys", width=2 * width, height=len(COATINGS) * height, alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output.resolve())
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
