"""設定画面のスロットルを、消灯・点灯と通常・押下の透過画像に焼く。"""

import argparse
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

BASE_WIDTH = 560
HANDLE_WIDTH = 52
HEIGHT = 54
PIXELS_PER_UNIT = 10
TRAVEL = 511 / PIXELS_PER_UNIT

BED = (
    (-27.68, -0.92),
    (-26.92, -1.84),
    (-25.56, -1.95),
    (-23.68, -1.67),
    (23.68, -1.67),
    (25.56, -1.95),
    (26.92, -1.84),
    (27.68, -0.92),
    (27.68, 0.81),
    (27.02, 1.76),
    (25.90, 1.94),
    (-25.90, 1.94),
    (-27.02, 1.76),
    (-27.68, 0.81),
)
SHUTTLE = (
    (-2.26, -1.29),
    (-1.76, -1.91),
    (-0.85, -1.99),
    (-0.43, -2.48),
    (0.43, -2.48),
    (0.85, -1.99),
    (1.76, -1.91),
    (2.26, -1.29),
    (2.15, 0.59),
    (1.76, 1.35),
    (1.18, 1.63),
    (-1.18, 1.63),
    (-1.76, 1.35),
    (-2.15, 0.59),
)
SADDLE = (
    (-2.01, -1.23),
    (-1.46, -1.72),
    (-0.78, -1.69),
    (-0.48, -2.11),
    (0.48, -2.11),
    (0.78, -1.69),
    (1.46, -1.72),
    (2.01, -1.23),
    (1.99, -0.20),
    (1.79, 0.62),
    (1.19, 1.54),
    (-1.19, 1.54),
    (-1.79, 0.62),
    (-1.99, -0.20),
)


def linear(color):
    return tuple((int(color[i : i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)) + (1,)


def finish(name, color, roughness, metallic=0, coat=0, brushed=False):
    material = bpy.data.materials.new(name)
    nodes, links = material.node_tree.nodes, material.node_tree.links
    shader = nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = linear(color)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Coat Weight"].default_value = coat
    shader.inputs["Coat Roughness"].default_value = 0.22
    if brushed:
        coords = nodes.new("ShaderNodeTexCoord")
        stretch = nodes.new("ShaderNodeVectorMath")
        stretch.operation = "MULTIPLY"
        stretch.inputs[1].default_value = (0.8, 50, 50)
        noise = nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 5
        noise.inputs["Detail"].default_value = 1
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = 0.2
        bump.inputs["Distance"].default_value = 0.002
        links.new(coords.outputs["Object"], stretch.inputs[0])
        links.new(stretch.outputs["Vector"], noise.inputs["Vector"])
        links.new(noise.outputs["Fac"], bump.inputs["Height"])
        links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return material


def glow(material, color, strength):
    shader = material.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = linear(color)
    shader.inputs["Emission Color"].default_value = linear(color)
    shader.inputs["Emission Strength"].default_value = strength


def round_outline(corners, radius):
    outline = []
    for index, xy in enumerate(corners):
        corner = Vector(xy)
        prev = Vector(corners[index - 1]) - corner
        following = Vector(corners[(index + 1) % len(corners)]) - corner
        before = corner + prev.normalized() * min(radius, prev.length * 0.45)
        after = corner + following.normalized() * min(radius, following.length * 0.45)
        for step in range(6):
            t = step / 5
            outline.append(
                (1 - t) ** 2 * before + 2 * t * (1 - t) * corner + t**2 * after
            )
    return outline


def shell(name, outline, profiles, materials):
    count = len(outline)
    vertices = [
        (x * width, y * depth + shift, height)
        for width, depth, shift, height, _ in profiles
        for x, y in outline
    ]
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(profiles) - 1):
        start = ring * count
        for index in range(count):
            a, b = start + index, start + (index + 1) % count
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


def oblong(name, x, y, z, width, depth, height, radius, material):
    outline = round_outline(
        (
            (-width / 2, -depth / 2),
            (width / 2, -depth / 2),
            (width / 2, depth / 2),
            (-width / 2, depth / 2),
        ),
        radius,
    )
    bevel = min(height * 0.4, width * 0.25, depth * 0.25)
    inner_width, inner_depth = 1 - bevel / width, 1 - bevel / depth
    part = shell(
        name,
        outline,
        (
            (inner_width, inner_depth, 0, 0, 0),
            (1, 1, 0, bevel, 0),
            (1, 1, 0, height - bevel, 0),
            (inner_width, inner_depth, 0, height, 0),
        ),
        (material,),
    )
    part.location = (x, y, z)
    return part


def light(name, location, power, width, height, color):
    data = bpy.data.lights.new(name, "AREA")
    data.shape = "RECTANGLE"
    data.size, data.size_y = width, height
    data.energy, data.color = power, color
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (-obj.location).to_track_quat("-Z", "Y").to_euler()


def studio(width, samples, shadow):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.world = bpy.data.worlds.new("格納庫の環境光")
    ambient = scene.world.node_tree.nodes["Background"]
    ambient.inputs["Color"].default_value = (0.52, 0.61, 0.74, 1)
    ambient.inputs["Strength"].default_value = 0.38

    if shadow:
        bpy.ops.mesh.primitive_plane_add(size=120)
        bpy.context.object.is_shadow_catcher = True

    data = bpy.data.cameras.new("操作面を見下ろすカメラ")
    camera = bpy.data.objects.new(data.name, data)
    bpy.context.collection.objects.link(camera)
    aim = Vector((0, 0, 0.52))
    camera.location = aim + Vector((0, -9.5, 21.2))
    camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
    data.type = "ORTHO"
    data.sensor_fit = "HORIZONTAL"
    data.ortho_scale = width / PIXELS_PER_UNIT
    scene.camera = camera
    return scene


def socket():
    rubber = finish("防振ゴム", "161E24", 0.58)
    graphite = finish("レール底面の硬質皮膜", "17222A", 0.43, 0.28)
    body = finish("暗色の切削アルミ", "536069", 0.36, 0.68, brushed=True)
    edge = finish("面取りしたチタン", "A1A9AA", 0.28, 0.71)
    bearing = finish("磨いた摺動面", "68757B", 0.28, 0.76)
    guide = finish("導光材", "25333E", 0.28, 0.32, 0.22)
    detent = finish("目盛りのレンズ", "A9B9BE", 0.34, 0.20, 0.16)

    outline = round_outline(BED, 0.42)
    shell(
        "パネルと筐体を隔てる防振ゴム",
        outline,
        (
            (0.994, 0.93, -0.02, 0.02, 0),
            (1.001, 0.99, -0.02, 0.11, 0),
            (1.001, 1.00, -0.02, 0.27, 0),
            (0.997, 0.97, -0.01, 0.36, 0),
        ),
        (rubber,),
    )
    shell(
        "摺動部を掘り込んだチタンのソケット",
        outline,
        (
            (0.996, 0.95, 0, 0.21, 0),
            (1.000, 1.00, 0, 0.32, 0),
            (1.000, 1.00, 0, 0.48, 0),
            (0.997, 0.95, 0, 0.65, 1),
            (0.993, 0.88, 0, 0.74, 1),
            (0.985, 0.74, 0, 0.74, 0),
            (0.981, 0.64, 0, 0.68, 0),
            (0.974, 0.58, 0, 0.39, 2),
            (0.971, 0.56, 0, 0.33, 2),
        ),
        (body, edge, graphite),
    )

    oblong("焼入れ鋼の摺動レール", 0, 0.72, 0.35, 52.9, 0.39, 0.25, 0.17, bearing)
    oblong("埋め込んだ導光材の座", 0, -0.23, 0.33, 52.63, 0.48, 0.12, 0.23, rubber)
    oblong("端から端まで通る導光材", 0, -0.23, 0.43, 51.94, 0.20, 0.08, 0.09, guide)

    for step in range(10):
        x = (step / 9 - 0.5) * TRAVEL
        oblong("位置を刻んだレンズの座", x, -0.24, 0.43, 0.64, 1.25, 0.14, 0.20, body)
        oblong("位置を示すレンズ", x, -0.24, 0.55, 0.30, 1.04, 0.08, 0.13, detent)

    # 両端の留め具は、レールからキャリッジを抜くときに外す。
    bolt = [
        (0.41 * math.cos(i * math.tau / 24), 0.41 * math.sin(i * math.tau / 24))
        for i in range(24)
    ]
    for side in (-1, 1):
        oblong(
            "レールの端を保護する止め金",
            side * 26.56,
            0.29,
            0.36,
            1.25,
            1.45,
            0.43,
            0.25,
            body,
        )
        plug = shell(
            "端の留め具",
            bolt,
            (
                (1.0, 1.0, 0, 0, 0),
                (1.0, 1.0, 0, 0.11, 0),
                (0.82, 0.82, 0, 0.16, 1),
                (0.58, 0.58, 0, 0.16, 1),
                (0.51, 0.51, 0, 0.11, 0),
            ),
            (rubber, bearing),
        )
        plug.location = (side * 26.62, -0.67, 0.38)
    light("上面の長いソフトボックス", (0, 4.2, 7.5), 1450, 62, 3.8, (1.0, 0.95, 0.85))
    light("前縁の反射板", (0, -5.2, 3.9), 890, 59, 1.52, (0.87, 0.94, 1.0))
    light("止め具の斜光", (-24, -1.2, 5.5), 29, 3.2, 4.0, (0.75, 0.90, 1.0))
    return guide, detent


def handle():
    rubber = finish("キャリッジのダストシール", "181F27", 0.59)
    sleeve = finish("摺動体の紺灰の硬質皮膜", "344650", 0.35, 0.55)
    titanium = finish("つまみのチタンの縁", "93A0A6", 0.29, 0.71, brushed=True)
    porcelain = finish("乳白セラミックの押し面", "F1EBDD", 0.34, 0.03, 0.23)
    skirt = finish("乳白セラミックの小口", "BFC5C6", 0.38, 0.08, 0.17)
    grip = finish("指を受けるサテンゴム", "505958", 0.56, 0.03)
    ribbed_grip = finish("指のすべりを止める山", "6B716E", 0.54, 0.03)
    pointer = finish("目盛りを指す琥珀色の窓", "FFCC61", 0.28, 0.12, 0.20)
    glow(pointer, "FFBA50", 0.42)

    outline = round_outline(SHUTTLE, 0.29)
    shell(
        "レールを抱く黒いキャリッジ",
        outline,
        (
            (0.76, 0.78, 0.04, 0.32, 0),
            (0.95, 0.94, 0.04, 0.46, 0),
            (1.00, 1.00, 0.02, 0.58, 1),
            (1.00, 1.00, 0.02, 0.72, 1),
            (0.97, 0.96, 0.02, 0.83, 2),
            (0.90, 0.91, 0.02, 0.90, 2),
            (0.86, 0.87, 0.02, 0.92, 0),
        ),
        (rubber, sleeve, titanium),
    )

    for side in (-1, 1):
        oblong(
            "摺動体の軸受け", 1.93 * side, -1.35, 0.72, 0.56, 0.42, 0.19, 0.18, titanium
        )

    outline = round_outline(SADDLE, 0.38)
    stem = shell(
        "上下に動くガイド",
        outline,
        (
            (0.77, 0.83, 0, 0.82, 0),
            (0.78, 0.85, 0, 0.90, 0),
            (0.78, 0.85, 0, 1.58, 0),
            (0.77, 0.83, 0, 1.64, 0),
        ),
        (sleeve,),
    )
    cap = shell(
        "親指に沿ったセラミックのつまみ",
        outline,
        (
            (0.89, 0.92, 0, 1.46, 2),
            (0.97, 0.97, 0, 1.53, 2),
            (1.00, 1.00, 0, 1.62, 2),
            (1.00, 1.00, 0, 1.70, 1),
            (1.00, 1.00, 0, 1.90, 1),
            (0.97, 0.96, 0, 2.10, 0),
            (0.87, 0.86, 0, 2.24, 0),
            (0.74, 0.75, 0, 2.29, 0),
            (0.63, 0.63, 0, 2.25, 0),
            (0.48, 0.49, 0, 2.18, 0),
        ),
        (porcelain, skirt, titanium),
    )
    grip_outline = round_outline(
        (
            (-1.13, -0.30),
            (-0.78, -0.48),
            (0.78, -0.48),
            (1.13, -0.30),
            (1.06, 0.34),
            (0.81, 0.61),
            (-0.81, 0.61),
            (-1.06, 0.34),
        ),
        0.24,
    )
    insert = shell(
        "指を受ける鞍形のパッド",
        grip_outline,
        (
            (0.94, 0.94, 0, 2.18, 0),
            (1.00, 1.00, 0, 2.26, 0),
            (0.96, 0.96, 0, 2.32, 0),
            (0.65, 0.71, 0, 2.28, 0),
        ),
        (grip,),
    )
    front_rib = oblong(
        "ゴムに成形した滑り止めの山",
        0,
        -0.14,
        2.27,
        1.70,
        0.12,
        0.070,
        0.05,
        ribbed_grip,
    )
    rear_rib = oblong(
        "ゴムに成形した滑り止めの山",
        0,
        0.17,
        2.27,
        1.61,
        0.12,
        0.070,
        0.05,
        ribbed_grip,
    )
    index_mount = oblong(
        "指先の下にある照準窓の座", 0, -1.63, 1.95, 0.87, 0.83, 0.25, 0.27, rubber
    )
    index_lamp = oblong(
        "目盛りを指す琥珀色の窓", 0, -1.68, 2.16, 0.42, 0.67, 0.15, 0.17, pointer
    )

    light("つまみに映る大窓", (-2.6, 3.8, 6.5), 310, 6.6, 3.4, (1.0, 0.95, 0.85))
    light("前縁の反射板", (0, -4.9, 3.7), 103, 5.3, 1.7, (0.77, 0.89, 1.0))
    light(
        "チタンの縁をなぞる細長い光", (4.4, 0.8, 3.6), 53, 1.5, 3.4, (0.73, 0.87, 1.0)
    )
    return stem, cap, insert, front_rib, rear_rib, index_mount, index_lamp


def render(scene, width, height, frame):
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(frame)
    bpy.ops.render.render(write_still=True)
    image = bpy.data.images.load(str(frame))
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    pixels = pixels.reshape(height, width, 4)

    # 隣のコマの光や接地影をサンプリングしないようにする。
    x = np.minimum(np.arange(width), np.arange(width)[::-1]) / (width * 0.006)
    y = np.minimum(np.arange(height), np.arange(height)[::-1]) / (height * 0.05)
    fade = np.minimum(x[None, :], y[:, None]).clip(0, 1)
    pixels[:, :, 3] *= fade * fade * (3 - 2 * fade)
    return pixels


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--scale", type=float, default=3)
    parser.add_argument("--samples", type=int, default=96)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])

    base_width = round(BASE_WIDTH * args.scale)
    handle_width = round(HANDLE_WIDTH * args.scale)
    height = round(HEIGHT * args.scale)
    atlas_width = base_width + handle_width
    atlas = np.empty((height * 2, atlas_width, 4), dtype=np.float32)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=args.output.parent) as temp:
        frame = Path(temp) / "Throttle.png"
        scene = studio(BASE_WIDTH, args.samples, shadow=True)
        guide, detent = socket()
        atlas[height:, :base_width] = render(scene, base_width, height, frame)
        glow(guide, "EB7B2D", 0.50)
        glow(detent, "FFC057", 0.75)
        atlas[:height, :base_width] = render(scene, base_width, height, frame)

        scene = studio(HANDLE_WIDTH, args.samples, shadow=False)
        moving = handle()
        for part in moving:
            part.location.z += 0.26
        atlas[height:, base_width:] = render(scene, handle_width, height, frame)
        for part in moving:
            part.location.z -= 0.81
        atlas[:height, base_width:] = render(scene, handle_width, height, frame)

    image = bpy.data.images.new(
        "Throttle", width=atlas_width, height=height * 2, alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output.resolve())
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
