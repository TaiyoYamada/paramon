"""格納庫の発進ボタンを、通常と押下の透過画像に焼く。"""

import argparse
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

WIDTH = 448
HEIGHT = 132
FRAME_OUTLINE = (
    (-4.18, -0.29),
    (-4.14, -0.77),
    (-3.72, -1.07),
    (-2.98, -1.07),
    (-2.68, -1.00),
    (2.48, -1.00),
    (2.91, -0.91),
    (3.21, -0.61),
    (3.47, -0.61),
    (4.19, -0.30),
    (4.19, 0.47),
    (3.63, 1.01),
    (-2.78, 1.01),
    (-3.03, 1.08),
    (-3.71, 1.08),
    (-4.18, 0.76),
)
CAP_OUTLINE = (
    (-4.08, -0.63),
    (-3.88, -0.93),
    (-3.65, -1.00),
    (2.70, -1.00),
    (2.98, -0.87),
    (3.24, -0.73),
    (3.44, -0.73),
    (4.11, -0.33),
    (4.14, 0.49),
    (3.54, 1.00),
    (-3.55, 1.00),
    (-4.00, 0.75),
)


def material(name, hex_color, metal, roughness, coat=0.0):
    mat = bpy.data.materials.new(name)
    shader = mat.node_tree.nodes["Principled BSDF"]
    color = tuple((int(hex_color[i : i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Coat Weight"].default_value = coat
    shader.inputs["Coat Roughness"].default_value = 0.20
    return mat


def grain(mat, scale, distance, strength):
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    noise = nodes.new("ShaderNodeTexNoise")
    coords = nodes.new("ShaderNodeTexCoord")
    bump = nodes.new("ShaderNodeBump")
    noise.inputs["Scale"].default_value = scale
    noise.inputs["Detail"].default_value = 2
    bump.inputs["Distance"].default_value = distance
    bump.inputs["Strength"].default_value = strength
    links.new(coords.outputs["Object"], noise.inputs["Vector"])
    links.new(noise.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], nodes["Principled BSDF"].inputs["Normal"])


def softened_outline(outline, radius=0.13):
    points = []
    for index, point in enumerate(outline):
        previous = Vector(outline[index - 1])
        corner = Vector(point)
        following = Vector(outline[(index + 1) % len(outline)])
        before = corner.lerp(previous, min(0.42, radius / (previous - corner).length))
        after = corner.lerp(following, min(0.42, radius / (following - corner).length))
        for step in range(7):
            t = step / 6
            points.append(
                (1 - t) ** 2 * before + 2 * t * (1 - t) * corner + t**2 * after
            )
    return points


def shell(name, outline, profiles, materials):
    vertices = [
        (point.x * width, point.y * length + offset, z)
        for width, length, offset, z, _ in profiles
        for point in outline
    ]
    count = len(outline)
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(profiles) - 1):
        start = ring * count
        for i in range(count):
            following = (i + 1) % count
            faces.append(
                (
                    start + i,
                    start + following,
                    start + count + following,
                    start + count + i,
                )
            )
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    for mat in materials:
        mesh.materials.append(mat)
    for face in mesh.polygons[1:-1]:
        face.use_smooth = True
        face.material_index = profiles[(face.index - 1) // count + 1][4]
    mesh.polygons[-1].material_index = profiles[-1][4]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def rod(name, coords, radius, mat):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.resolution_u = 4
    curve.bevel_depth = radius
    curve.bevel_resolution = 4
    spline = curve.splines.new("POLY")
    spline.points.add(len(coords) - 1)
    for point, coord in zip(spline.points, coords, strict=True):
        point.co = (*coord, 1)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    curve.materials.append(mat)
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
    scene.render.engine = "CYCLES"
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.world = bpy.data.worlds.new("格納庫の環境光")
    scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (
        0.34,
        0.41,
        0.54,
        1,
    )
    scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.33

    enamel = material("黄橙のエナメル", "FF9C05", 0.02, 0.32, 0.18)
    shoulder = material("赤橙のエナメル", "D64B12", 0.20, 0.26, 0.48)
    ceramic = material("ガラスビーズ仕上げのチタン", "656D70", 0.62, 0.34)
    metal = material("研磨したチタン", "A3ADAF", 0.83, 0.22)
    dark = material("黒鉛色の鋳造ハウジング", "333837", 0.52, 0.31)
    rubber = material("グリップ用のゴム", "292623", 0.0, 0.50)
    grain(enamel, 120, 0.005, 0.11)
    grain(ceramic, 76, 0.011, 0.21)
    grain(rubber, 81, 0.016, 0.31)

    nodes, links = enamel.node_tree.nodes, enamel.node_tree.links
    coordinates = nodes.new("ShaderNodeTexCoord")
    axes = nodes.new("ShaderNodeSeparateXYZ")
    glaze = nodes.new("ShaderNodeValToRGB")
    glaze.color_ramp.elements[0].position = 0.04
    glaze.color_ramp.elements[0].color = (0.93, 0.19, 0.002, 1)
    glaze.color_ramp.elements[1].position = 0.95
    glaze.color_ramp.elements[1].color = (1.0, 0.56, 0.015, 1)
    links.new(coordinates.outputs["Generated"], axes.inputs[0])
    links.new(axes.outputs["Y"], glaze.inputs[0])
    links.new(glaze.outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])

    outline = softened_outline(FRAME_OUTLINE, 0.11)
    cap_outline = softened_outline(CAP_OUTLINE, 0.19)
    for point in cap_outline:
        point.y -= max(0, 0.4 - point.y) * 0.13
    shell(
        "鋳造ハウジング",
        outline,
        (
            (0.960, 0.980, 0, 0.06, 0),
            (0.998, 1.070, 0, 0.13, 0),
            (1.012, 1.097, 0, 0.21, 0),
            (1.012, 1.097, 0, 0.30, 0),
            (1.001, 1.052, 0, 0.43, 1),
            (0.989, 1.008, 0, 0.49, 1),
            (0.956, 0.929, 0, 0.50, 2),
            (0.940, 0.894, 0, 0.45, 0),
        ),
        (dark, ceramic, metal),
    )
    shell(
        "ハウジングのゴム受け",
        outline,
        (
            (0.789, 0.80, 0, 0.43, 0),
            (0.948, 0.92, 0, 0.47, 0),
            (0.934, 0.88, 0, 0.52, 0),
            (0.860, 0.81, 0, 0.54, 0),
        ),
        (rubber,),
    )
    stem = shell(
        "キャップの根元",
        outline,
        (
            (0.894, 0.77, 0.06, 0.50, 0),
            (0.902, 0.79, 0.06, 0.55, 0),
            (0.903, 0.79, 0.06, 0.68, 0),
        ),
        (dark,),
    )
    cap = shell(
        "押し面のホーロー成形",
        cap_outline,
        (
            (0.907, 0.818, 0.076, 0.65, 0),
            (0.934, 0.891, 0.076, 0.66, 0),
            (0.951, 0.935, 0.076, 0.72, 0),
            (0.953, 0.956, 0.076, 0.83, 0),
            (0.930, 0.955, 0.076, 0.94, 0),
            (0.908, 0.929, 0.076, 1.024, 1),
            (0.875, 0.880, 0.076, 1.054, 1),
            (0.836, 0.829, 0.076, 1.051, 1),
            (0.767, 0.723, 0.076, 1.017, 1),
            (0.635, 0.545, 0.076, 0.975, 1),
            (0.458, 0.383, 0.076, 0.959, 1),
            (0.219, 0.194, 0.076, 0.953, 1),
        ),
        (shoulder, enamel),
    )

    # スプリングはキャップと固定枠の間から見える幅に合わせる。
    springs = []
    for x, y in ((-3.65, -0.95), (2.70, -0.91), (2.93, -0.90)):
        coords = []
        for step in range(97):
            phase = step / 96
            angle = phase * math.tau * 3.25
            coords.append(
                (x + math.cos(angle) * 0.088, y + math.sin(angle) * 0.088, phase)
            )
        spring = rod("圧縮ばね", coords, 0.028, metal)
        spring.location.z = 0.46
        spring.scale.z = 0.27
        springs.append(spring)

    grip = softened_outline(
        ((-4.17, -0.71), (-3.78, -0.89), (-3.73, 0.99), (-4.17, 0.73)),
        0.08,
    )
    shell(
        "左端の滑り止め",
        grip,
        (
            (0.97, 0.91, 0, 0.38, 0),
            (1.00, 1.00, 0, 0.46, 0),
            (0.999, 0.98, 0, 0.53, 0),
            (0.994, 0.91, 0, 0.57, 0),
        ),
        (rubber,),
    )
    glow = material("左肩に埋めた導光材", "4DE1B6", 0.04, 0.28, 0.43)
    shader = glow.node_tree.nodes["Principled BSDF"]
    shader.inputs["Emission Color"].default_value = (0.02, 0.48, 0.28, 1)
    shader.inputs["Emission Strength"].default_value = 0.72
    rod(
        "準備灯の導光材",
        [
            (-4.07, -0.47, 0.52),
            (-4.10, -0.33, 0.54),
            (-4.10, 0.48, 0.55),
            (-3.98, 0.71, 0.55),
        ],
        0.035,
        glow,
    )
    for i in range(3):
        x = 3.60 + i * 0.17
        y = -0.65 + i * 0.081
        rod(
            "右端のグリップ",
            [
                (x + 0.03, y - 0.031, 0.20),
                (x + 0.018, y - 0.039, 0.28),
                (x - 0.038, y + 0.014, 0.42),
            ],
            0.029,
            rubber,
        )
    rod(
        "切り欠きのガイド爪",
        [
            (3.10, -0.80, 0.34),
            (3.20, -0.74, 0.38),
            (3.26, -0.66, 0.52),
            (3.30, -0.62, 0.54),
        ],
        0.052,
        metal,
    )

    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, 0))
    bpy.context.object.is_shadow_catcher = True

    camera = bpy.data.objects.new("製品撮影", bpy.data.cameras.new("製品撮影"))
    bpy.context.collection.objects.link(camera)
    camera.location = (0.08, -6.8, 9.5)
    aim = Vector((0, 0.04, 0.46))
    camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 8.96
    scene.camera = camera

    light("天井の大窓", (-3.4, 1.8, 7.6), 580, 9.0, 1.65, (1.0, 0.88, 0.73))
    light("背面の反射板", (1.0, 4.1, 4.5), 385, 8.2, 1.35, (1.0, 0.96, 0.89))
    light("手元の反射板", (0, -4.4, 2.6), 175, 7.1, 2.7, (0.82, 0.91, 1.0))
    light("右縁の照明", (6, 0.4, 2.9), 155, 1.7, 2.1, (0.68, 0.87, 1.0))
    return scene, cap, stem, springs, shader


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--scale", type=float, default=4)
    parser.add_argument("--samples", type=int, default=96)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    width, height = round(WIDTH * args.scale), round(HEIGHT * args.scale)

    scene, cap, stem, springs, glow = build()
    scene.cycles.samples = args.samples
    scene.cycles.use_denoising = True
    scene.render.resolution_percentage = 100
    scene.render.resolution_x, scene.render.resolution_y = width, height
    args.output.parent.mkdir(parents=True, exist_ok=True)

    # 接地影がスプライト端で途切れないよう、部品の外側で透明に戻す。
    x = (np.arange(width) + 0.5) / args.scale
    y = (np.arange(height) + 0.5) / args.scale
    horizontal = np.minimum(x, WIDTH - x) / 8
    vertical = np.minimum(y / 12, (HEIGHT - y) / 6)
    feather = np.clip(np.minimum(vertical[:, None], horizontal[None, :]), 0, 1)
    feather = feather * feather * (3 - 2 * feather)

    with tempfile.TemporaryDirectory(dir=args.output.parent) as temp:
        atlas = np.empty((height, width * 2, 4), dtype=np.float32)
        for index, name in enumerate(("rest", "down")):
            if name == "down":
                cap.location.z = stem.location.z = -0.25
                glow.inputs["Emission Strength"].default_value = 0.28
                for spring in springs:
                    spring.scale.z = 0.06
            frame = Path(temp) / f"{name}.png"
            scene.render.filepath = str(frame)
            bpy.ops.render.render(write_still=True)
            image = bpy.data.images.load(str(frame))
            pixels = np.empty(width * height * 4, dtype=np.float32)
            image.pixels.foreach_get(pixels)
            frame_pixels = pixels.reshape(height, width, 4)
            frame_pixels[:, :, 3] *= feather
            atlas[:, index * width : (index + 1) * width] = frame_pixels
            bpy.data.images.remove(image)

        image = bpy.data.images.new(
            "Igniter", width=width * 2, height=height, alpha=True
        )
        image.pixels.foreach_set(atlas.ravel())
        image.filepath_raw = str(args.output.resolve())
        image.file_format = "PNG"
        image.save()


if __name__ == "__main__":
    main()
