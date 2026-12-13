"""操作盤の共通フレームを、9分割で使う透過画像に焼く。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

# 上右と下左にはラッチを収め、角の細部を四隅39/256の範囲に置く。
CONTOUR = (
    (-3.75, -3.95),
    (3.55, -3.95),
    (3.95, -3.66),
    (3.95, 3.39),
    (3.75, 3.59),
    (3.40, 3.95),
    (-3.62, 3.95),
    (-3.84, 3.84),
    (-3.95, 3.65),
    (-3.95, -3.45),
    (-3.88, -3.76),
)


def linear(color):
    values = [int(color[i : i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(
        v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in values
    ) + (1,)


def finish(name, color, roughness, metallic=0.0, coat=0.0, anisotropic=0.0):
    material = bpy.data.materials.new(name)
    shader = material.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = linear(color)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Coat Weight"].default_value = coat
    shader.inputs["Coat Roughness"].default_value = 0.25
    shader.inputs["Anisotropic"].default_value = anisotropic
    return material


def rounded(contour, inset, radius):
    corners = [Vector(point) for point in contour]
    offsets = []
    for i, corner in enumerate(corners):
        incoming = (corner - corners[i - 1]).normalized()
        outgoing = (corners[(i + 1) % len(corners)] - corner).normalized()
        left = Vector((-incoming.y, incoming.x))
        right = Vector((-outgoing.y, outgoing.x))
        offsets.append(corner + inset * (left + right) / (1 + left.dot(right)))
    points = []
    for i, corner in enumerate(offsets):
        before = offsets[i - 1] - corner
        after = offsets[(i + 1) % len(offsets)] - corner
        start = corner + before.normalized() * min(radius, before.length * 0.46)
        end = corner + after.normalized() * min(radius, after.length * 0.46)
        for step in range(13):
            t = step / 12
            points.append((1 - t) ** 2 * start + 2 * (1 - t) * t * corner + t**2 * end)
    return points


def shell(name, contour, radius, sections, materials):
    loops = [
        rounded(contour, inset, max(0.012, radius - inset * 0.35))
        for inset, _, _ in sections
    ]
    count = len(loops[0])
    vertices = [
        (x, y, section[1]) for loop, section in zip(loops, sections) for x, y in loop
    ]
    faces = [tuple(reversed(range(count)))]
    for index in range(len(loops) - 1):
        start = index * count
        for i in range(count):
            a = start + i
            b = start + (i + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    for material in materials:
        mesh.materials.append(material)
    for face in mesh.polygons[1:-1]:
        face.use_smooth = True
        face.material_index = sections[(face.index - 1) // count + 1][2]
    mesh.polygons[-1].material_index = sections[-1][2]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def light(name, location, target, power, width, height, color):
    data = bpy.data.lights.new(name, "AREA")
    data.shape = "RECTANGLE"
    data.size, data.size_y = width, height
    data.energy, data.color = power, color
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (
        (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()
    )
    return obj


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    rubber = finish("暗い吸振ゴム", "171E29", 0.66)
    casting = finish("燻したチタン鋳物", "333F4B", 0.45, 0.70, 0.14)
    edge = finish("研削したダーククローム", "859099", 0.20, 0.80, 0.22)
    anodized = finish(
        "ガラス粒で艶を抑えたアルマイト", "606A73", 0.36, 0.66, 0.10, 0.18
    )
    bronze = finish("ばねのリン青銅", "A87C53", 0.32, 0.71, 0.15)

    core = finish("黒鉛色のアルマイト", "252D3B", 0.62, 0.19, 0.06)
    nodes = core.node_tree.nodes
    links = core.node_tree.links
    shader = nodes["Principled BSDF"]
    coords = nodes.new("ShaderNodeTexCoord")
    axis = nodes.new("ShaderNodeSeparateXYZ")
    shade = nodes.new("ShaderNodeValToRGB")
    shade.color_ramp.interpolation = "B_SPLINE"
    shade.color_ramp.elements[0].color = linear("30363F")
    shade.color_ramp.elements[1].color = linear("423F3E")
    shade.color_ramp.elements.new(0.57).color = linear("313844")
    grain = nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = 175
    grain.inputs["Detail"].default_value = 2.0
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Distance"].default_value = 0.0009
    bump.inputs["Strength"].default_value = 0.17
    links.new(coords.outputs["Generated"], axis.inputs[0])
    links.new(axis.outputs["Y"], shade.inputs["Fac"])
    links.new(shade.outputs["Color"], shader.inputs["Base Color"])
    links.new(coords.outputs["Generated"], grain.inputs["Vector"])
    links.new(grain.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])

    shell(
        "筐体を受ける防振層",
        CONTOUR,
        0.27,
        (
            (0.032, 0.021, 0),
            (0.008, 0.041, 0),
            (0.000, 0.067, 0),
            (0.014, 0.101, 0),
            (0.035, 0.121, 0),
        ),
        (rubber,),
    )
    shell(
        "ダーククロームの外枠",
        CONTOUR,
        0.27,
        (
            (0.050, 0.064, 0),
            (0.020, 0.092, 0),
            (0.020, 0.138, 0),
            (0.029, 0.160, 0),
            (0.055, 0.195, 1),
            (0.081, 0.213, 1),
            (0.108, 0.220, 1),
            (0.138, 0.218, 2),
            (0.165, 0.200, 2),
            (0.179, 0.163, 1),
            (0.194, 0.142, 0),
        ),
        (casting, edge, anodized),
    )
    shell(
        "着脱部を受けるゴム溝",
        CONTOUR,
        0.27,
        (
            (0.176, 0.136, 0),
            (0.186, 0.166, 0),
            (0.205, 0.160, 0),
            (0.231, 0.122, 0),
            (0.250, 0.119, 0),
        ),
        (rubber,),
    )
    shell(
        "奥まった黒鉛の天板",
        CONTOUR,
        0.27,
        (
            (0.221, 0.117, 0),
            (0.231, 0.129, 0),
            (0.241, 0.147, 1),
            (0.260, 0.164, 1),
            (0.280, 0.172, 1),
            (0.317, 0.172, 1),
        ),
        (casting, core),
    )

    # ばね板の端が座から張り出し、金属の下にゴムの隙間が見える。
    mounts = (
        ((3.57, 3.57), -45, 0.77, 0.26, bronze),
        ((-3.72, -3.62), -60, 0.45, 0.16, casting),
    )
    for center, bearing, length, width, stop in mounts:
        angle = math.radians(bearing)
        direction = Vector((math.cos(angle), math.sin(angle)))
        across = Vector((-direction.y, direction.x))
        origin = Vector(center)
        seat = (
            (-0.50, -0.47),
            (0.32, -0.47),
            (0.52, -0.19),
            (0.48, 0.29),
            (0.24, 0.54),
            (-0.42, 0.54),
            (-0.54, 0.13),
        )
        outline = [
            origin + along * length * direction + side * width * across
            for along, side in seat
        ]
        shell(
            "ラッチのゴム受け",
            outline,
            0.023,
            (
                (0.005, 0.154, 0),
                (0, 0.192, 0),
                (0.006, 0.227, 0),
            ),
            (rubber,),
        )
        plate = (
            (-0.45, -0.28),
            (0.07, -0.33),
            (0.29, -0.09),
            (0.25, 0.05),
            (0.13, 0.17),
            (0.02, 0.15),
            (-0.16, 0.42),
            (-0.39, 0.41),
        )
        outline = [
            origin + along * length * direction + side * width * across
            for along, side in plate
        ]
        latch = shell(
            "指を掛けるばね板",
            outline,
            0.013,
            (
                (0.009, 0.216, 0),
                (0.000, 0.240, 0),
                (0.003, 0.262, 1),
                (0.016, 0.278, 2),
            ),
            (casting, edge, anodized),
        )
        for vertex in latch.data.vertices:
            vertex.co.z -= (vertex.co.xy - origin).dot(direction) * 0.065
        tab = ((0.31, -0.27), (0.44, -0.10), (0.38, 0.24), (0.25, 0.32))
        outline = [
            origin + along * length * direction + side * width * across
            for along, side in tab
        ]
        shell(
            "ばね板の留め片",
            outline,
            0.012,
            (
                (0.004, 0.222, 0),
                (0.000, 0.232, 0),
                (0.005, 0.247, 0),
            ),
            (stop,),
        )

    data = bpy.data.cameras.new("真上からの製品撮影")
    camera = bpy.data.objects.new(data.name, data)
    bpy.context.collection.objects.link(camera)
    camera.location = (0, 0, 16)
    data.type = "ORTHO"
    data.ortho_scale = 8
    scene.camera = camera

    scene.world = bpy.data.worlds.new("格納庫の環境光")
    ambient = scene.world.node_tree.nodes["Background"]
    ambient.inputs["Color"].default_value = (0.41, 0.45, 0.49, 1)
    ambient.inputs["Strength"].default_value = 0.42

    light("天井の大窓", (0, 1.75, 6.4), (0, 0, 0), 343, 11, 4.8, (1.0, 0.94, 0.87))
    light(
        "上辺を磨く反射板", (0, 7.3, 3.2), (0, 3.4, 0), 255, 11, 1.1, (1.0, 0.91, 0.80)
    )
    side = light(
        "左の反射板", (-7.4, 0.4, 3.8), (-3.7, 0, 0), 110, 10, 1.3, (0.77, 0.90, 1.0)
    )
    side.rotation_euler.rotate_axis("Z", math.pi / 2)
    side = light(
        "右の反射板", (7.2, 1.2, 3.1), (3.7, 0, 0), 85, 10, 1.6, (0.74, 0.86, 1.0)
    )
    side.rotation_euler.rotate_axis("Z", math.pi / 2)
    light("手前の反射板", (0, -6.3, 3.0), (0, -3.2, 0), 96, 11, 1.2, (0.71, 0.85, 1.0))
    light(
        "留め具に映る暖色の光",
        (5.1, 5.4, 4.9),
        (3.55, 3.55, 0),
        43,
        2.4,
        1.5,
        (1.0, 0.72, 0.48),
    )
    return scene


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--size", type=int, default=1024)
    parser.add_argument("--samples", type=int, default=192)
    parser.add_argument(
        "--output", type=Path, default=Path("Logs/ArtDirection/Chassis/Panel.png")
    )
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    scene = build()
    scene.render.engine = "CYCLES"
    scene.cycles.samples = args.samples
    scene.cycles.use_denoising = True
    scene.cycles.adaptive_threshold = 0.008
    scene.render.resolution_x = args.size
    scene.render.resolution_y = args.size
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    args.output.parent.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(args.output.resolve())
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
