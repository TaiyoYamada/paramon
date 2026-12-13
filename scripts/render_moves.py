"""敵の固有技を、敵番号順の5列6行の透過アトラスに焼く。"""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))


from render_instruments import bevel, grain, mesh, studio
from render_keys import finish, render, rgb


def glaze(name, base, tip=None, *, metal=0.12, rough=0.28, glow=0.06, texture=0):
    mat = finish(name, base, metal, rough, upper=tip, clear=0.3)
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Emission Color"].default_value = rgb(tip or base)
    shader.inputs["Emission Strength"].default_value = glow
    if texture:
        grain(mat, 14, texture)
    return mat


def sweep(name, profile, material, *, sides=16, ridge=0, facets=False):
    """断面の横幅と厚みを変えながら、中心線を立体にする。"""
    points = [Vector(row[:3]) for row in profile]
    vertices = []
    for i, (_, _, _, width, depth) in enumerate(profile):
        tangent = (
            points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]
        ).normalized()
        right = tangent.cross(Vector((0, -1, 0))).normalized()
        front = tangent.cross(right)
        for k in range(sides):
            angle = k * math.tau / sides
            detail = 1 + ridge * math.cos(angle * 3 + i * 0.8)
            vertex = points[i] + detail * (
                right * width * math.cos(angle) + front * depth * math.sin(angle)
            )
            vertices.append(vertex)

    faces = [tuple(reversed(range(sides)))]
    for i in range(len(profile) - 1):
        for k in range(sides):
            a = i * sides + k
            b = i * sides + (k + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    obj = mesh(name, vertices, faces, material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = not facets
    return obj


def orb(name, xyz, radii, material):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, location=xyz)
    obj = bpy.context.object
    obj.name = name
    obj.scale = radii
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def smooth_profile(profile):
    # 幅と厚みも補間し、尖った先端の手前に角が立たないようにする。
    rows = []
    for i in range(len(profile) - 1):
        a, b, c, d = (
            profile[max(i - 1, 0)],
            profile[i],
            profile[i + 1],
            profile[min(i + 2, len(profile) - 1)],
        )
        for step in range(5):
            t = step / 5
            row = tuple(
                0.5
                * (
                    2 * q
                    + (-p + r) * t
                    + (2 * p - 5 * q + 4 * r - s) * t**2
                    + (-p + 3 * q - 3 * r + s) * t**3
                )
                for p, q, r, s in zip(a, b, c, d)
            )
            rows.append((*row[:3], max(0.005, row[3]), max(0.005, row[4])))
    rows.append(profile[-1])
    return rows


def blade(name, root, mid, tip, width, material, *, thickness=0.55, faceted=False):
    a, b, c = map(Vector, (root, mid, tip))
    profile = [
        (*a, width * 0.32, width * thickness * 0.44),
        (*a.lerp(b, 0.53), width * 0.79, width * thickness * 0.86),
        (*b, width, width * thickness),
        (*b.lerp(c, 0.48), width * 0.69, width * thickness * 0.62),
        (*b.lerp(c, 0.82), width * 0.23, width * thickness * 0.33),
        (*c, 0.006, 0.006),
    ]
    return sweep(
        name,
        profile if faceted else smooth_profile(profile),
        material,
        sides=7 if faceted else 16,
        ridge=0.06,
        facets=faceted,
    )


def arc(
    name,
    center,
    horizontal,
    vertical,
    angles,
    width,
    material,
    *,
    taper=0,
    corrugation=0,
):
    x, y, z = center
    profile = []
    for i in range(41):
        t = i / 40
        angle = math.radians(angles[0] + (angles[1] - angles[0]) * t)
        radius = width * (1 - taper + taper * math.sin(math.pi * t))
        shake = corrugation * math.sin(angle * 11 + 0.8)
        profile.append(
            (
                x + (horizontal + shake) * math.cos(angle),
                y + 0.30 * math.sin(angle + 0.5),
                z + (vertical + shake) * math.sin(angle),
                radius,
                radius * 0.73,
            )
        )
    sweep(name, profile, material, sides=12)


def splinters(name, origin, count, radius, colors, *, length=0.27, start=0):
    x, y, z = origin
    for i in range(count):
        angle = start + i * math.tau / count
        dx, dz = math.cos(angle), math.sin(angle)
        reach = radius * (0.8 + i % 3 * 0.13)
        tip = reach + length * (0.62 + 0.2 * (i % 4))
        d = y + 0.10 * math.sin(i * 2.75)
        blade(
            name,
            (x + dx * reach, d, z + dz * reach),
            (
                x + dx * (0.28 * tip + 0.72 * reach),
                d - 0.09,
                z + dz * (0.28 * tip + 0.72 * reach),
            ),
            (x + dx * tip, d - 0.10, z + dz * tip),
            0.09 + 0.02 * (i % 4),
            colors[i % len(colors)],
            faceted=True,
        )


def fissure():
    slate = glaze("割れた岩盤", "55545B", "8B8077", rough=0.69, texture=0.072)
    earth = glaze("新しい岩の断面", "765E54", "AB8775", rough=0.58, texture=0.031)
    sand = glaze("地割れの光", "D88C32", "FFE1A1", glow=0.52)
    fault = [
        (-1.3, -0.61),
        (-0.73, -0.40),
        (-0.51, 0.01),
        (-0.15, -0.12),
        (0.23, 0.42),
        (0.46, 0.33),
        (1.17, 0.83),
    ]
    for direction in [-1, 1]:
        inner = [(x, -0.2, z + 0.065 * direction) for x, z in fault]
        outer = [
            (
                x + 0.04 * math.sin(i * 3),
                0.2 + 0.3 * math.sin(i * 3 + 1),
                z + direction * (0.18 + 0.52 * math.sin(i / 6 * math.pi)),
            )
            for i, (x, z) in enumerate(fault)
        ]
        bottom = [(x, 0.35, z) for x, _, z in inner]
        vertices = inner + outer + bottom
        faces = []
        for i in range(6):
            faces.extend(
                [(i, i + 1, i + 8), (i, i + 8, i + 7), (i, i + 14, i + 15, i + 1)]
            )
        slab = mesh("断層を挟む岩", vertices, faces, slate)
        slab.data.materials.append(earth)
        for polygon in slab.data.polygons:
            polygon.material_index = int(polygon.index % 3 == 2)
        bevel(slab, 0.034)
        for i in range(5):
            x, _, z = inner[i + 1]
            rise = 0.18 + math.sin(i * 2.43) * 0.16
            blade(
                "断面から持ち上がる岩塊",
                (x - 0.17, 0.02, z + 0.09 * direction),
                (x - 0.03, -0.10, z + 0.24 * direction),
                (x + 0.21, 0.18, z + (0.30 + rise) * direction),
                0.17,
                slate if i % 2 else earth,
                thickness=0.84,
                faceted=True,
            )
    sweep("底を走る光", [(x, 0.12, z, 0.105, 0.08) for x, z in fault], sand, sides=7)
    splinters(
        "地割れから飛び散る破片", (0, 0.2, 0.06), 6, 0.83, [slate, earth], start=0.25
    )


def pounce():
    edge = glaze("研ぎ出した爪痕", "637F94", "F4F8EA", metal=0.46)
    speed = glaze("白い踏み込みの軌跡", "667E99", "E6F2F6", glow=0.2)
    for i in range(3):
        d = i * 0.41
        sweep(
            "先が曲がった三連の爪痕",
            [
                (-1.23 + d, 0.24, -0.82 - d * 0.32, 0.006, 0.012),
                (-0.58 + d, 0.15, -0.43 - d * 0.24, 0.066, 0.037),
                (0.32 + d, 0.03, 0.27 - d * 0.32, 0.14, 0.075),
                (0.56 + d, -0.16, 0.70 - d * 0.41, 0.15, 0.082),
                (0.38 + d, -0.30, 0.96 - d * 0.39, 0.005, 0.01),
            ],
            edge,
            ridge=0.17,
        )
    blade(
        "跳躍の残像",
        (-1.38, 0.38, -0.38),
        (-0.68, 0.31, 0.08),
        (0.10, 0.17, 0.90),
        0.069,
        speed,
    )


def fire_breath():
    ember = glaze("火炎の赤い外縁", "B4311E", "FF6327", glow=0.23)
    flame = glaze("橙の火炎", "E24819", "FFD062", glow=0.41)
    hot = glaze("白熱した芯", "FF9739", "FFF2B8", glow=0.75)
    for i, (height, length, thickness) in enumerate(
        [(-0.68, 1, 0.30), (-0.17, 1.3, 0.38), (0.56, 1.09, 0.39), (0.93, 0.77, 0.28)]
    ):
        depth = -0.13 + i * 0.13
        sweep(
            "扇状に広がり巻き上がる火",
            smooth_profile(
                [
                    (-1.26, depth + 0.14, -0.46, 0.055, 0.060),
                    (
                        -0.56,
                        depth + 0.06,
                        -0.44 + height * 0.29,
                        thickness * 0.65,
                        thickness * 0.53,
                    ),
                    (0.08, depth, height * 0.86 - 0.25, thickness, thickness * 0.76),
                    (
                        length * 0.77,
                        depth - 0.14,
                        height - 0.05,
                        thickness * 0.71,
                        thickness * 0.62,
                    ),
                    (length, depth - 0.10, height + 0.34, 0.035, 0.029),
                    (length - 0.11, depth + 0.06, height + 0.49, 0.006, 0.007),
                ]
            ),
            flame if i % 2 else ember,
            ridge=0.13,
        )
    blade(
        "ブレスの光る根",
        (-1.39, -0.14, -0.48),
        (-0.68, -0.34, -0.38),
        (0.62, -0.21, 0.20),
        0.24,
        hot,
    )
    splinters(
        "舞い上がる火の粉", (0.56, -0.10, 0.24), 5, 0.57, [ember, hot], length=0.20
    )


def seed_burst():
    husk = glaze("乾いた種皮", "386F32", "97BA4B", rough=0.44, texture=0.028)
    seed = glaze("割れた種の胚", "E2BF62", "FFF0A4", glow=0.22)
    leaf = glaze("種からはじける緑光", "48A35A", "CBF98F", glow=0.29)
    orb("胚", (0, 0.06, 0.11), (0.32, 0.32, 0.60), seed)
    for side in [-1, 1]:
        sweep(
            "割れて丸まった種皮",
            [
                (side * 0.16, -0.06, -0.68, 0.10, 0.09),
                (side * 0.30, -0.2, -0.36, 0.24, 0.13),
                (side * 0.56, -0.23, 0.01, 0.25, 0.14),
                (side * 0.77, -0.11, 0.42, 0.18, 0.10),
                (side * 0.98, 0.0, 0.55, 0.03, 0.028),
            ],
            husk,
            ridge=0.15,
        )
    splinters(
        "割れた種皮と光", (0, 0.20, 0.17), 8, 0.75, [leaf, husk, seed], start=0.25
    )


def laser():
    ruby = glaze("レーザーの赤い外周", "C92154", "FF6099", glow=0.39)
    pulse = glaze("発光するレーザーの芯", "FF638B", "FFCACA", glow=0.67)
    sweep(
        "真っ直ぐな光の外周",
        [
            (-1.38, 0.04, -0.82, 0.12, 0.12),
            (-1.04, 0.04, -0.61, 0.30, 0.25),
            (-0.68, 0.07, -0.39, 0.20, 0.21),
            (0.97, 0.20, 0.61, 0.16, 0.19),
            (1.39, 0.24, 0.86, 0.035, 0.06),
        ],
        ruby,
    )
    sweep(
        "直進する高密度の光",
        [
            (-1.34, -0.12, -0.80, 0.09, 0.11),
            (-0.89, -0.14, -0.52, 0.12, 0.13),
            (0.56, -0.11, 0.41, 0.10, 0.13),
            (1.35, -0.04, 0.90, 0.024, 0.035),
        ],
        pulse,
    )
    arc(
        "照射地点の光のひずみ",
        (-0.96, 0.01, -0.46),
        0.36,
        0.53,
        (48, 312),
        0.073,
        ruby,
        taper=0.72,
    )
    blade(
        "細い反射光",
        (-1.18, -0.20, -0.49),
        (0.03, -0.16, 0.26),
        (1.10, 0.12, 0.93),
        0.041,
        pulse,
    )


def hornet_volley():
    amber = glaze("琥珀色の針", "8F421A", "FFCC55", metal=0.28)
    barb = glaze("磨かれた針先", "B67C38", "FFEBBD", glow=0.16)
    for i, (x, z, size) in enumerate(
        [(-0.63, 0.42, 0.78), (-0.07, -0.05, 1), (0.47, -0.63, 0.79)]
    ):
        sweep(
            "速度差のあるトゲ",
            [
                (x - 0.79 * size, 0.24, z - 0.49 * size, 0.023, 0.021),
                (x - 0.52 * size, 0.16, z - 0.33 * size, 0.11 * size, 0.12 * size),
                (x - 0.12 * size, 0.02, z - 0.075 * size, 0.10 * size, 0.10 * size),
                (x + 0.09 * size, -0.02, z + 0.057 * size, 0.20 * size, 0.18 * size),
                (x + 0.67 * size, -0.14, z + 0.42 * size, 0.008, 0.008),
            ],
            amber,
            sides=10,
            ridge=0.13,
        )
        blade(
            "針先の光",
            (x + 0.09 * size, -0.17, z + 0.06 * size),
            (x + 0.25 * size, -0.17, z + 0.16 * size),
            (x + 0.67 * size, -0.14, z + 0.42 * size),
            0.061,
            barb,
            faceted=True,
        )


def ice_wave():
    blue = glaze("氷柱の青い芯", "165686", "68CCE2", rough=0.19, metal=0.27)
    ice = glaze("氷の明るい断面", "449ECD", "D1FBFA", rough=0.22, glow=0.12)
    snow = glaze("砕けた霜", "90CADC", "F0FFF3", rough=0.46)
    for i in range(6):
        x = -1.21 + i * 0.42
        z = -0.74 + i * 0.055
        height = [0.64, 1.07, 1.56, 1.38, 1.03, 0.73][i]
        blade(
            "押し寄せる氷柱",
            (x, -0.03, z),
            (x + 0.03, 0.04, z + height * 0.35),
            (x + 0.38, 0.14, z + height),
            0.29,
            [ice, blue, ice][i % 3],
            faceted=True,
        )
        blade(
            "氷柱の白い稜線",
            (x, -0.20, z),
            (x + 0.03, -0.20, z + height * 0.30),
            (x + 0.38, 0.05, z + height),
            0.11,
            snow,
            faceted=True,
        )
    arc(
        "手前に砕ける氷の波頭",
        (0.0, -0.16, -0.27),
        1.36,
        0.47,
        (172, 353),
        0.16,
        blue,
        taper=0.7,
    )
    splinters("霜の破片", (0.09, -0.37, -0.06), 7, 1.0, [ice, snow], length=0.19)


def feather_shower():
    blue = glaze("風切羽の藍", "255684", "6DB8D7", rough=0.35, texture=0.015)
    plume = glaze("羽軸と縁の淡いブルー", "7FB8CB", "E4F8F4", rough=0.32)
    for i in range(2):
        direction = 1 - i * 2
        root = Vector((direction * 1.16, 0.21, 1.01 - i * 0.15))
        mid = Vector((direction * 0.69, -0.10 + i * 0.19, 0.34 - i * 0.17))
        tip = Vector((direction * 0.19, -0.20 + i * 0.19, -0.87 + i * 0.08))
        blade("羽枝をつなぐ中央の羽弁", root, mid, tip, 0.17, blue, thickness=0.47)
        sweep(
            "しなる羽軸",
            [
                (*root, 0.025, 0.028),
                (*(mid + Vector((0, -0.13, 0))), 0.044, 0.04),
                (*(tip + Vector((0, -0.01, 0))), 0.009, 0.008),
            ],
            plume,
        )
        path = tip - root
        cross = Vector((-path.z, 0, path.x)).normalized()
        for side in (-1, 1):
            for j in range(7):
                t = j / 7
                point = root.lerp(tip, 0.22 + 0.59 * t)
                spread = math.sin(math.pi * (0.22 + 0.73 * t))
                edge = point + cross * (
                    side * (0.21 + 0.11 * (side == direction)) * spread
                )
                edge += path * (0.17 - t * 0.10)
                edge.y -= 0.08
                blade(
                    "根元から先へ重なる羽枝",
                    point,
                    point.lerp(edge, 0.57),
                    edge,
                    0.13 * spread,
                    plume if j % 4 == 0 else blue,
                    thickness=0.40,
                )


def bite():
    jaw = glaze("琥珀色の顎の軌跡", "85412E", "E49A43", rough=0.43, texture=0.025)
    enamel = glaze("厚みのある牙", "C2884D", "FFF3C5", rough=0.29)
    for side in (-1, 1):
        arc(
            "上下の噛み跡",
            (0, 0.07, side * 0.45),
            1.10,
            0.31,
            (10, 171) if side == 1 else (189, 350),
            0.19,
            jaw,
            taper=0.65,
        )
        for i in range(5):
            x = (i - 2) * 0.40 + 0.07 * side
            z = side * (0.66 - x * x * 0.20)
            blade(
                "内側へ湾曲した牙",
                (x, -0.12, z),
                (x + 0.03, -0.25, z - side * 0.23),
                (x + 0.09, -0.31, z - side * (0.40 + 0.12 * (i % 2))),
                0.16,
                enamel,
            )
    splinters("噛み合わせの火花", (0.06, -0.30, -0.02), 3, 0.21, [enamel], length=0.17)


def homing_orb():
    shell = glaze("追尾弾の紫の殻", "4A2A86", "B483F2", rough=0.22, metal=0.20)
    core = glaze("追尾球を包む光", "A77BF7", "F4DDFF", glow=0.58)
    trail = glaze("曲がって追う航跡", "3A57AE", "CB9AFD", glow=0.32)
    orb("追尾する大きな球", (0.60, 0.04, 0.46), (0.64, 0.59, 0.62), shell)
    arc(
        "球の回転を示す光",
        (0.57, -0.36, 0.46),
        0.70,
        0.41,
        (-25, 272),
        0.084,
        core,
        taper=0.56,
    )
    sweep(
        "急に曲がる追尾軌道",
        [
            (-1.38, 0.38, 0.60, 0.012, 0.02),
            (-1.16, 0.34, 0.14, 0.065, 0.079),
            (-0.91, 0.26, -0.37, 0.12, 0.11),
            (-0.43, 0.06, -0.62, 0.17, 0.12),
            (0.20, 0.02, -0.32, 0.25, 0.20),
            (0.52, 0.03, 0.14, 0.27, 0.20),
        ],
        trail,
        ridge=0.17,
    )


def double_pincer():
    coral = glaze("鉗の赤い甲殻", "932D38", "F47B6B", rough=0.34, texture=0.019)
    ridge = glaze("鉗のつやのある腹側", "CF572F", "FFC68A", rough=0.42)
    for side in [-1, 1]:
        lift = 0.10 * side
        orb(
            "ハサミの付け根",
            (side * 0.66, 0.17, -0.61 + lift),
            (0.34, 0.30, 0.35),
            ridge,
        )
        sweep(
            "鎌形の外側のハサミ",
            [
                (side * 0.66, 0.04, -0.62 + lift, 0.28, 0.25),
                (side * 0.98, 0.03, -0.24 + lift, 0.30, 0.28),
                (side * 1.12, -0.05, 0.27 + lift, 0.27, 0.24),
                (side * 0.99, -0.14, 0.75 + lift, 0.18, 0.14),
                (side * 0.60, -0.20, 1.01 + lift, 0.01, 0.01),
            ],
            coral,
            ridge=0.095,
        )
        blade(
            "閉じる内側の爪",
            (side * 0.67, -0.10, -0.59 + lift),
            (side * 0.38, -0.23, -0.17 + lift),
            (side * 0.70, -0.32, 0.49 + lift),
            0.23,
            ridge,
        )


def electric_ring():
    violet = glaze("電撃の外輪", "5A47BE", "BB98EF", glow=0.33)
    spark = glaze("走る放電", "958DFF", "F2D8FF", glow=0.94)
    arc(
        "広がった電撃の輪",
        (0, 0.04, 0),
        1.15,
        0.87,
        (0, 360),
        0.19,
        violet,
        corrugation=0.059,
    )
    for i in range(3):
        start = 15 + 120 * i
        arc(
            "太く白い放電の縁",
            (0, -0.24, 0.03),
            1.28,
            0.88,
            (start, start + 79),
            0.106,
            spark,
            taper=0.68,
            corrugation=0.10,
        )
    splinters(
        "輪から離れる火花", (0, -0.21, 0), 6, 1.12, [spark], length=0.21, start=0.30
    )


def cross_beam():
    jade = glaze("交差するビームの緑", "159277", "79EABA", glow=0.36)
    ray = glaze("交差する閃光の芯", "79DEC3", "EAFFF0", glow=0.93)
    for i in range(2):
        side = 1 - i * 2
        d = i * -0.25
        blade(
            "開いて交差するビーム",
            (-1.24, d + 0.19, -0.90 * side),
            (0, d, 0),
            (1.24, d - 0.19, 0.90 * side),
            0.32,
            jade,
            faceted=True,
        )
        blade(
            "細い光条",
            (-1.22, d - 0.14, -0.88 * side),
            (0, d - 0.19, 0.01),
            (1.26, d - 0.26, 0.92 * side),
            0.12,
            ray,
        )
    orb("いちばん明るい交点", (0, -0.36, 0), (0.27, 0.24, 0.25), ray)


def venom_sting():
    plates = glaze("折れ曲がる尾の甲殻", "744926", "C18958", metal=0.23, texture=0.018)
    tip = glaze("毒にぬれた針", "73632E", "CBDB6B", rough=0.21)
    poison = glaze("地面に落ちる毒", "729A2A", "C8F079", glow=0.15)
    tail = [
        (-1.12, 0.01, -0.49),
        (-1.08, 0.0, -0.07),
        (-0.99, -0.03, 0.30),
        (-0.75, -0.06, 0.63),
        (-0.40, -0.09, 0.86),
        (-0.03, -0.12, 0.90),
        (0.32, -0.16, 0.73),
    ]
    for i in range(len(tail) - 1):
        a = Vector(tail[i])
        b = Vector(tail[i + 1])
        radius = 0.30 - 0.020 * i
        sweep(
            "重なり合う尾の装甲",
            smooth_profile(
                [
                    (*a.lerp(b, -0.13), radius * 0.82, radius * 0.68),
                    (*a.lerp(b, 0.16), radius, radius * 0.78),
                    (*a.lerp(b, 0.66), radius * 0.96, radius * 0.76),
                    (*b, radius * 0.69, radius * 0.62),
                ]
            ),
            plates,
            ridge=0.10,
        )
    blade(
        "下向きの毒針",
        (0.30, -0.18, 0.70),
        (0.59, -0.25, 0.54),
        (0.65, -0.25, 0.11),
        0.22,
        tip,
    )
    blade(
        "滴る毒",
        (0.65, -0.17, 0.13),
        (0.53, -0.29, -0.27),
        (0.70, -0.28, -0.50),
        0.18,
        poison,
    )
    arc("毒の着弾", (0.60, 0, -0.66), 0.51, 0.16, (0, 282), 0.11, poison, taper=0.59)
    splinters("毒の飛沫", (0.60, 0.01, -0.54), 4, 0.38, [poison], length=0.17)


def spore_bomb():
    cap = glaze("胞子弾の赤い傘", "9D313E", "E98B8A", rough=0.41, texture=0.022)
    gills = glaze("裂けた傘の裏", "BD976B", "F8DDAB", rough=0.49)
    mote = glaze("飛び出す緑の胞子", "418165", "B5F9AC", glow=0.48)
    for i, (x, z, s) in enumerate(
        [(0.0, -0.31, 1.0), (-0.84, 0.44, 0.53), (0.85, 0.53, 0.48)]
    ):
        y = 0.12 + i * 0.08
        orb(
            "胞子の芯",
            (x, y - 0.04, z - 0.18 * s),
            (0.31 * s, 0.30 * s, 0.39 * s),
            mote,
        )
        orb(
            "傘の裂け目の裏",
            (x, y, z + 0.10 * s),
            (0.55 * s, 0.42 * s, 0.19 * s),
            gills,
        )
        orb(
            "飛びながら開く傘",
            (x, y + 0.05, z + 0.25 * s),
            (0.59 * s, 0.43 * s, 0.30 * s),
            cap,
        )
        for j in range(3):
            orb(
                "浮いた胞子",
                (x + (j - 1) * s * 0.28, y - 0.39 * s, z - 0.30 * s + j * 0.04),
                (0.076 * s, 0.046 * s, 0.073 * s),
                mote,
            )
    splinters(
        "分かれる胞子の軌道", (0, 0.30, -0.22), 4, 0.74, [mote], length=0.30, start=0.45
    )


def winding_poison():
    tar = glaze("緑色の毒液の影", "465E2F", "90B53F", rough=0.24)
    acid = glaze("毒液の透き通る縁", "78A138", "E2F68F", glow=0.32)
    profile = []
    for i in range(37):
        t = i / 36
        radius = 0.025 + 0.24 * t
        profile.append(
            (
                -1.29 + 2.43 * t,
                0.18 - 0.31 * t,
                -0.52 + 1.02 * t + 0.43 * math.sin(t * math.tau * 1.18),
                radius,
                radius * 0.84,
            )
        )
    sweep("蛇行する毒液", profile, tar, ridge=0.13)
    sweep(
        "S字の光沢",
        [(x, y - 0.15, z + 0.06, r * 0.29, d * 0.36) for x, y, z, r, d in profile],
        acid,
        ridge=0.14,
    )
    orb("毒弾の重い頭", (1.07, -0.07, 0.82), (0.30, 0.27, 0.32), acid)
    for x, z in [(-0.83, 0.07), (-0.1, -0.64), (0.53, -0.17)]:
        orb("跳ねた毒の滴", (x, -0.04, z), (0.102, 0.066, 0.15), acid)


def shell_spin():
    rim = glaze("厚い金褐色の甲羅の縁", "8A582B", "D2A257", rough=0.42, texture=0.023)
    gold = glaze("回転が巻き上げる砂", "AC7740", "F9D790", glow=0.11, rough=0.42)
    olive = glaze("分厚い甲板の緑", "386957", "9AC477", rough=0.41, texture=0.023)
    seam = glaze("甲板の目地", "243B38", "6F8B52", rough=0.62)
    orb("甲羅の縁", (0.03, 0.03, -0.24), (1.02, 0.64, 0.27), rim)
    orb("甲羅の丸い面", (0.03, 0.08, 0.04), (0.91, 0.58, 0.65), olive)
    for i in range(5):
        x = (i - 2) * 0.29
        sweep(
            "曲面に沿う甲板の目地",
            [
                (x * 1.36, -0.49 + abs(x) * 0.31, -0.21, 0.028, 0.032),
                (x * 1.13, -0.45 + abs(x) * 0.24, 0.26, 0.025, 0.028),
                (x * 0.75, -0.28 + abs(x) * 0.20, 0.52, 0.023, 0.023),
                (x * 0.55, -0.02, 0.64 - abs(x) * 0.15, 0.020, 0.020),
            ],
            seam,
        )
    arc(
        "甲羅が回る砂の帯",
        (0, -0.33, -0.19),
        1.28,
        0.45,
        (139, 385),
        0.147,
        gold,
        taper=0.82,
    )
    arc(
        "巻き込まれた砂の帯",
        (0, 0.06, -0.06),
        1.20,
        0.36,
        (-14, 153),
        0.082,
        gold,
        taper=0.77,
    )
    splinters(
        "甲羅の勢いで飛ぶ砂", (0.06, -0.28, -0.38), 5, 1.07, [rim, gold], length=0.12
    )


def double_echo():
    body = glaze("押し出された音の波面", "38528C", "8BB7E2", glow=0.16)
    edge = glaze("音波の太い縁", "59A4C5", "E2F9FF", glow=0.48)
    for i in range(2):
        x = -0.48 + i * 0.88
        arc(
            "離れて届く二つの音波",
            (x, -0.08 + i * 0.13, -0.04 + i * 0.17),
            0.48 + 0.23 * i,
            0.65 + 0.32 * i,
            (-82, 82),
            0.20,
            body,
            taper=0.72,
        )
        arc(
            "少し遅れて続く反響の縁",
            (x + 0.17, -0.27 + i * 0.13, -0.04 + i * 0.17),
            0.46 + 0.23 * i,
            0.64 + 0.32 * i,
            (-76, 76),
            0.104,
            edge,
            taper=0.81,
        )
    blade(
        "音波を追う短い軌跡",
        (-1.14, 0.27, -0.28),
        (-0.75, 0.08, -0.18),
        (-0.34, 0.05, -0.07),
        0.13,
        edge,
    )


def ink_pool():
    ink = glaze("濡れた濃紺の墨", "241744", "5E3CA0", rough=0.18)
    sheen = glaze("紫に光る墨の表面", "3B246C", "AE86DD", rough=0.21, glow=0.16)
    skin = glaze("墨だまりの縁", "41307D", "815ABF", rough=0.25, glow=0.12)
    orb("たまった墨の本体", (0, 0.03, -0.48), (1.12, 0.84, 0.21), ink)
    arc(
        "厚みのある染みの縁",
        (0, -0.24, -0.46),
        1.14,
        0.30,
        (10, 355),
        0.13,
        skin,
        corrugation=0.071,
    )
    for x, z, height, width in [
        (-0.70, -0.47, 0.67, 0.26),
        (0.28, -0.28, 1.19, 0.42),
        (0.70, -0.41, 0.70, 0.26),
    ]:
        blade(
            "巻き上がる重い墨",
            (x, 0, z),
            (x + 0.23, -0.20, z + height * 0.49),
            (x - 0.23, -0.11, z + height),
            width,
            ink,
        )
        blade(
            "墨の反射",
            (x - 0.12, -0.40, z),
            (x + 0.10, -0.51, z + height * 0.30),
            (x - 0.20, -0.23, z + height * 0.86),
            width * 0.33,
            sheen,
        )
    for x, z in [(-1.13, 0.23), (-0.50, 0.70), (0.59, 0.87), (1.10, 0.23)]:
        orb("浮いた墨のしずく", (x, -0.19, z), (0.10, 0.11, 0.15), sheen)


def breach():
    water = glaze("逆光を受ける水", "154C81", "58B3DD", rough=0.22)
    foam = glaze("波しぶきの白", "61C3DD", "E9FFF7", rough=0.30, glow=0.14)
    fin = glaze("水を切る背びれ", "244561", "78ADC0", metal=0.19, texture=0.018)
    blade(
        "斜めに水を切る背びれ",
        (-0.51, 0.12, -0.14),
        (0.10, -0.13, 0.24),
        (0.76, 0.12, 1.35),
        0.49,
        fin,
        thickness=0.54,
    )
    blade(
        "持ち上がる水の壁",
        (-1.45, 0.23, -0.61),
        (-0.46, 0.04, -0.16),
        (1.19, -0.04, 0.82),
        0.46,
        water,
    )
    blade(
        "崩れる水の稜線",
        (-1.45, -0.21, -0.54),
        (-0.43, -0.29, -0.20),
        (1.21, -0.05, 0.52),
        0.18,
        foam,
    )
    arc(
        "水面を走る引き波",
        (-0.02, 0.10, -0.39),
        1.35,
        0.41,
        (205, 404),
        0.115,
        water,
        taper=0.75,
    )
    splinters("走るしぶき", (0.03, -0.39, 0.02), 7, 1.01, [foam, water], length=0.24)


def orbit_lights():
    amber = glaze("灯りの熱い球", "DB6027", "FFBE56", glow=0.58)
    core = glaze("暖かな灯芯", "F5A143", "FFF2A0", glow=1.1)
    trail = glaze("灯りを回す橙の軌跡", "A64727", "EFB05B", glow=0.26)
    for i, (x, y, z, s) in enumerate(
        [(-0.86, -0.49, -0.43, 1.0), (0.82, 0.25, 0.43, 0.8)]
    ):
        arc(
            "二つの灯りが残す回転軌道",
            (0, y + 0.25, 0.09),
            1.18,
            0.54,
            (178 + 180 * i, 291 + 180 * i),
            0.15,
            trail,
            taper=0.82,
        )
        orb("軌道を回る灯", (x, y, z), (0.35 * s, 0.30 * s, 0.37 * s), amber)
        blade(
            "炎のはね",
            (x, y - 0.18, z - 0.10 * s),
            (x + 0.08, y - 0.15, z + 0.29 * s),
            (x + 0.23, y + 0.07, z + 0.86 * s),
            0.23 * s,
            amber,
        )
        blade(
            "白く光る灯芯",
            (x, y - 0.38 * s, z - 0.16 * s),
            (x + 0.06, y - 0.37 * s, z + 0.08 * s),
            (x + 0.12, y - 0.27 * s, z + 0.40 * s),
            0.18 * s,
            core,
        )


def drill_rush():
    steel = glaze("切削された鋼", "4E5961", "B1B8B8", metal=0.73, rough=0.32)
    edge = glaze("高温の切削刃", "A86F51", "FFE0A8", metal=0.63, rough=0.24)
    recess = glaze("溝の深い鋼", "354049", "66747B", metal=0.54, rough=0.41)
    tail = Vector((-1.06, 0.05, -0.71))
    nose = Vector((1.27, -0.03, 0.90))
    axis = (nose - tail).normalized()
    right = axis.cross(Vector((0, -1, 0))).normalized()
    front = axis.cross(right)
    sweep(
        "ドリルの根元と芯",
        [
            (*tail, 0.34, 0.34),
            (*tail.lerp(nose, 0.06), 0.49, 0.49),
            (*tail.lerp(nose, 0.20), 0.46, 0.46),
            (*tail.lerp(nose, 0.82), 0.16, 0.16),
            (*nose, 0.01, 0.01),
        ],
        steel,
    )
    for offset, material, width in [(0, edge, 0.114), (0.55, recess, 0.080)]:
        profile = []
        for i in range(85):
            t = i / 84
            phase = 0.7 + offset + 17.5 * t
            radius = 0.55 * (1 - t) + 0.02
            vertex = tail.lerp(nose, 0.11 + t * 0.86) + radius * (
                right * math.cos(phase) + front * math.sin(phase)
            )
            size = width * (1 - 0.80 * t)
            profile.append((*vertex, size, size * 0.83))
        sweep("螺旋状の刃と溝", profile, material, ridge=0.06)
    splinters("前へ飛ぶ切削片", (0.20, 0.04, 0.35), 5, 0.85, [edge, steel], length=0.25)


def magnetic_pull():
    dark = glaze(
        "磁石の焼結金属", "3B4961", "7D8CAC", metal=0.48, rough=0.37, texture=0.029
    )
    rose = glaze("赤い磁極の七宝", "B7354F", "FC8792", metal=0.34)
    indigo = glaze("青い磁極の七宝", "514392", "9EA9F8", metal=0.30)
    spark = glaze("引き寄せる紫の磁界", "6F57C7", "E4C9FF", glow=0.60)
    profile = [
        (-0.86, 0.10, 0.84, 0.29, 0.27),
        (-0.82, 0.02, 0.10, 0.27, 0.25),
        (-0.65, -0.03, -0.42, 0.28, 0.28),
        (-0.32, -0.08, -0.64, 0.30, 0.27),
        (0.13, -0.13, -0.66, 0.30, 0.27),
        (0.52, -0.17, -0.43, 0.30, 0.27),
        (0.70, -0.22, 0.02, 0.28, 0.26),
        (0.79, -0.21, 0.69, 0.30, 0.27),
    ]
    sweep("開いた磁石の芯", profile, dark)
    for side, material in [(-1, indigo), (1, rose)]:
        x = -0.82 if side == -1 else 0.75
        y = 0.06 if side == -1 else -0.22
        z = 0.74 if side == -1 else 0.62
        sweep(
            "異なる色の磁極",
            [
                (x, y, z - 0.33, 0.31, 0.29),
                (x + 0.01, y, z - 0.28, 0.33, 0.30),
                (x + 0.035, y, z + 0.11, 0.33, 0.30),
                (x + 0.041, y, z + 0.15, 0.30, 0.27),
            ],
            material,
            sides=12,
        )
    for i in range(2):
        arc(
            "磁極をまたぐフィールド",
            (-0.03, -0.26, 0.61),
            0.65,
            0.24 + i * 0.24,
            (13 + i * 16, 160 - i * 15),
            0.071 - i * 0.012,
            spark,
            taper=0.75,
        )
    splinters(
        "磁石へ集まる金属片", (-0.05, -0.20, 0.16), 4, 0.28, [spark, dark], length=0.16
    )


def bouncing_top():
    enamel = glaze("コマの赤紫の表面", "963957", "E7899C", metal=0.38)
    steel = glaze("削り出しの支軸", "334A68", "9AB0CB", metal=0.64)
    edge = glaze("回るコマの暖色の縁", "D5803C", "FFE4A0", metal=0.37, glow=0.20)
    kick = glaze("跳ね返る瞬間の火花", "CF4F6E", "FFB9BF", glow=0.43)
    sweep(
        "ふくらんだ回転胴",
        [
            (-0.20, -0.15, -0.47, 0.11, 0.13),
            (-0.08, -0.03, -0.29, 0.40, 0.38),
            (0.04, 0.09, -0.03, 0.75, 0.66),
            (0.09, 0.12, 0.16, 0.75, 0.67),
            (0.21, 0.14, 0.37, 0.46, 0.43),
            (0.29, 0.16, 0.47, 0.13, 0.15),
        ],
        enamel,
        sides=40,
        ridge=0.04,
    )
    sweep(
        "上下に突き出す軸",
        [
            (-0.29, -0.24, -0.72, 0.04, 0.04),
            (-0.21, -0.18, -0.47, 0.17, 0.17),
            (0.24, 0.14, 0.37, 0.19, 0.19),
            (0.44, 0.27, 0.87, 0.17, 0.17),
            (0.46, 0.28, 0.92, 0.12, 0.12),
        ],
        steel,
        sides=24,
    )
    arc(
        "回転の縁", (0.10, -0.20, 0.05), 0.80, 0.23, (181, 365), 0.098, edge, taper=0.74
    )
    blade(
        "床を蹴る折れた軌道",
        (-1.18, 0.11, -0.39),
        (-0.57, 0.09, -0.85),
        (-0.33, -0.12, -0.69),
        0.14,
        kick,
    )
    splinters(
        "弾いたときの火花", (-0.62, -0.05, -0.67), 4, 0.36, [edge, kick], length=0.21
    )


def thorn_scatter():
    green = glaze("トゲの深い緑", "356B43", "A4CB49", rough=0.38)
    point = glaze("黄色く硬い棘の稜線", "8A9B36", "E8E889", rough=0.31, glow=0.11)
    for i in range(8):
        angle = i * math.tau / 8 + 0.22
        x, z = math.cos(angle), math.sin(angle)
        reach = 1.38 if i % 4 < 2 else 1.19
        y = 0.32 * math.cos(i * 2.39)
        root = (x * 0.37, y, z * 0.37)
        middle = (x * 0.72, y - 0.10, z * 0.72)
        end = (x * reach, y - 0.23, z * reach)
        blade(
            "八方へばらまく針",
            root,
            middle,
            end,
            0.15 if i % 2 else 0.19,
            green if i % 2 else point,
            faceted=True,
        )
    splinters(
        "針の根元の割れた繊維", (0, -0.05, 0), 4, 0.19, [green, point], length=0.17
    )


def horn_strike():
    ivory = glaze("角の乳白色の鉱質", "BEB4A2", "FFF0C5", rough=0.32, texture=0.018)
    stripe = glaze("巻いた角の琥珀の溝", "AA8050", "DBB778", rough=0.35)
    charge = glaze("白い直進の光", "98BBD2", "FFFFEA", glow=0.44)
    tail = Vector((-1.06, -0.13, -0.61))
    nose = Vector((1.37, 0.12, 0.87))
    axis = (nose - tail).normalized()
    right = axis.cross(Vector((0, -1, 0))).normalized()
    front = axis.cross(right)
    profile = []
    for i in range(33):
        t = i / 32
        vertex = tail.lerp(nose, t) + Vector((0, 0, 0.31 * math.sin(t * math.pi)))
        size = 0.48 * (1 - t) ** 1.26 + 0.009
        profile.append((*vertex, size, size * 0.92))
    sweep("しなる白い一本角", profile, ivory, sides=30, ridge=0.045)
    spiral = []
    for i in range(91):
        t = i / 91 * 0.88
        phase = 1.65 + 24.6 * t
        vertex = tail.lerp(nose, t) + Vector((0, 0, 0.31 * math.sin(t * math.pi)))
        radius = 0.49 * (1 - t) ** 1.33
        vertex += radius * (right * math.cos(phase) + front * 0.85 * math.sin(phase))
        size = 0.052 - 0.043 * t
        spiral.append((*vertex, size, size * 0.82))
    sweep("角の厚い根元から連なる縞", spiral, stripe)
    arc(
        "突きを包む発光帯",
        (-0.74, -0.34, -0.38),
        0.50,
        0.79,
        (72, 290),
        0.102,
        charge,
        taper=0.88,
    )
    blade(
        "角の先から走る光",
        (0.53, -0.17, 0.16),
        (1.04, -0.14, 0.63),
        (1.52, 0.15, 1.00),
        0.079,
        charge,
    )


def ghost_warp():
    mint = glaze("ワープの青緑の外縁", "196D73", "78E7C8", glow=0.26)
    mist = glaze("消える輪郭の淡い光", "5BA9A5", "E0FFEC", glow=0.56)
    shade = glaze("ゆがむ空間の濃い縁", "36567F", "89ABC9", rough=0.25, glow=0.15)
    for i in range(2):
        x = -0.63 + i * 1.24
        z = -0.30 + i * 0.63
        arc(
            "現れる地点と消える地点",
            (x, 0.19 - i * 0.25, z),
            0.44 + i * 0.24,
            0.54 + i * 0.18,
            (34 + 37 * i, 310 + 40 * i),
            0.17 if i else 0.12,
            mint if i else shade,
            taper=0.86,
            corrugation=0.05,
        )
        arc(
            "ちぎれる輪郭",
            (x + 0.07, -0.05 - i * 0.27, z + 0.05),
            0.38 + i * 0.29,
            0.50 + i * 0.20,
            (182, 342),
            0.10 if i else 0.073,
            mist,
            taper=0.87,
        )
    for i in range(3):
        z = -0.38 + i * 0.24
        blade(
            "途切れた場所をつなぐ光",
            (-0.83, 0.08, z - 0.16),
            (-0.20, -0.06, z + 0.38),
            (0.66, -0.30, z + 0.32),
            0.084 - i * 0.012,
            mist,
        )
    splinters("移動先の火花", (0.52, -0.20, 0.35), 4, 0.67, [mist, mint], length=0.19)


def jelly_jump():
    jelly = glaze("跳ねて伸びた黄緑のゼリー", "3E8A58", "BCEC7E", rough=0.22)
    skin = glaze("ゼリーの明るい稜線", "67C468", "DEF9B0", glow=0.13, rough=0.24)
    ripple = glaze("着地で広がる緑光", "33AA65", "9AEBA2", glow=0.33)
    sweep(
        "先に地面へ伸びるゼリー",
        [
            (-0.19, -0.19, -0.70, 0.41, 0.34),
            (-0.13, -0.11, -0.54, 0.54, 0.51),
            (-0.02, -0.01, -0.25, 0.51, 0.48),
            (0.11, 0.07, 0.13, 0.39, 0.38),
            (0.25, 0.13, 0.55, 0.29, 0.23),
            (0.47, 0.24, 0.98, 0.08, 0.07),
            (0.64, 0.39, 1.23, 0.012, 0.012),
        ],
        jelly,
        sides=28,
        ridge=0.10,
    )
    blade(
        "ゼリーの白い反射",
        (-0.38, -0.53, -0.48),
        (-0.14, -0.47, -0.15),
        (0.41, 0.0, 0.92),
        0.115,
        skin,
    )
    arc(
        "着地の波紋",
        (-0.08, -0.03, -0.61),
        1.24,
        0.37,
        (4, 355),
        0.12,
        ripple,
        taper=0.48,
        corrugation=0.05,
    )
    for x, z, size in [(-0.96, -0.27, 0.15), (-0.68, 0.34, 0.11), (0.92, -0.21, 0.18)]:
        orb(
            "ぷるんと離れた飛沫", (x, -0.29, z), (size, size * 0.82, size * 1.25), jelly
        )


def zigzag_twister():
    blue = glaze("渦の奥の青", "276F99", "82BCD1", glow=0.13)
    spray = glaze("風の波頭の白", "78BDCD", "EBFFF9", glow=0.36)
    for offset, material, size in [(0, blue, 0.15), (0.52, spray, 0.10)]:
        profile = []
        for i in range(113):
            t = i / 112
            phase = t * 3.2 * math.tau + offset + 0.33
            radius = 0.12 + 0.91 * t**1.23
            width = 0.014 + size * math.sin(t * math.pi * 0.92)
            profile.append(
                (
                    0.28 * math.sin(t * 8.6) + radius * math.cos(phase),
                    radius * 0.70 * math.sin(phase),
                    -1.15 + 2.37 * t,
                    width,
                    width * 0.74,
                )
            )
        sweep("左右へ蛇行する竜巻の渦", profile, material, sides=12)
    splinters(
        "旋風がさらう破片", (0.08, 0.06, 0.57), 5, 0.90, [blue, spray], length=0.20
    )


def delayed_hand():
    brass = glaze("時針の真鍮", "936138", "E8B760", rough=0.30, metal=0.61)
    index = glaze(
        "光を受ける刻み", "AB7438", "FFDC87", rough=0.29, metal=0.44, glow=0.12
    )
    recess = glaze("彫り込みの墨色", "504046", "96734F", metal=0.48, rough=0.39)
    arc(
        "背後に残る時計の目盛り",
        (-0.39, 0.11, -0.43),
        0.87,
        0.79,
        (-8, 236),
        0.096,
        brass,
        taper=0.45,
    )
    for i in range(6):
        angle = math.radians(32 + 34 * i)
        x, z = math.cos(angle), math.sin(angle)
        sweep(
            "太い刻み",
            [
                (-0.39 + x * 0.68, -0.11, -0.43 + z * 0.62, 0.029, 0.034),
                (-0.39 + x * 0.83, -0.13, -0.43 + z * 0.76, 0.042, 0.043),
                (-0.39 + x * 0.94, -0.12, -0.43 + z * 0.87, 0.021, 0.024),
            ],
            index,
            sides=8,
        )
    for x, z, w, y in [(0.47, 1.13, 0.15, -0.27), (0.79, 0.04, 0.22, -0.15)]:
        blade(
            "異なる角度の長針と短針",
            (-0.49, y, -0.49),
            (-0.11, y, -0.10),
            (x, y + 0.12, z),
            w,
            index if w < 0.20 else brass,
            faceted=True,
        )
        blade(
            "針の彫り込み",
            (-0.42, y - 0.10, -0.45),
            (-0.09, y - 0.13, -0.11),
            (x * 0.75, y - 0.035, z * 0.75),
            w * 0.36,
            recess,
            faceted=True,
        )
    orb("軸の金色の鋲", (-0.40, -0.36, -0.43), (0.23, 0.16, 0.23), index)


# 敵番号と同じ順序。上段左を1、下段右を30にする。
MOVES = (
    fissure,
    pounce,
    fire_breath,
    seed_burst,
    laser,
    hornet_volley,
    ice_wave,
    feather_shower,
    bite,
    homing_orb,
    double_pincer,
    electric_ring,
    cross_beam,
    venom_sting,
    spore_bomb,
    winding_poison,
    shell_spin,
    double_echo,
    ink_pool,
    breach,
    orbit_lights,
    drill_rush,
    magnetic_pull,
    bouncing_top,
    thorn_scatter,
    horn_strike,
    ghost_warp,
    jelly_jump,
    zigzag_twister,
    delayed_hand,
)


def frame_icon(scene, objects):
    """同じカメラ角度で、輪郭の長辺をタイルの86%に収める。"""
    bpy.context.view_layer.update()
    evaluated = bpy.context.evaluated_depsgraph_get()
    rotation = scene.camera.rotation_euler.to_quaternion()
    inverse = rotation.inverted()
    points = []
    for obj in objects:
        visible = obj.evaluated_get(evaluated)
        points.extend(
            inverse @ (visible.matrix_world @ Vector(vertex))
            for vertex in visible.bound_box
        )
    minimum = Vector(tuple(min(point[i] for point in points) for i in range(3)))
    maximum = Vector(tuple(max(point[i] for point in points) for i in range(3)))
    center = (minimum + maximum) * 0.5
    scene.camera.location = rotation @ (center + Vector((0, 0, 8)))
    scene.camera.data.ortho_scale = (
        max(maximum.x - minimum.x, maximum.y - minimum.y) / 0.86
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--size", type=int, default=320)
    parser.add_argument("--samples", type=int, default=80)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    if args.size < 1 or args.samples < 1:
        parser.error("--size と --samples は1以上で指定してください")

    args.output.parent.mkdir(parents=True, exist_ok=True)
    scene = studio((2.2, -9.0, 3.0), (0, 0, 0), 3.8)
    scene.render.threads = 1
    studio_objects = set(scene.objects)
    size = args.size
    atlas = np.zeros((size * 6, size * 5, 4), np.float32)
    with TemporaryDirectory(dir=args.output.parent) as directory:
        for index, build in enumerate(MOVES):
            build()
            icon_objects = set(scene.objects) - studio_objects
            frame_icon(scene, icon_objects)
            tile = Path(directory) / f"{index + 1:02d}.png"
            render(scene, size, size, args.samples, tile)
            image = bpy.data.images.load(str(tile))
            pixels = np.empty(size * size * 4, np.float32)
            image.pixels.foreach_get(pixels)
            column = index % 5 * size
            row = (5 - index // 5) * size
            atlas[row : row + size, column : column + size] = pixels.reshape(
                size, size, 4
            )
            bpy.data.images.remove(image)
            for obj in icon_objects:
                data = obj.data
                bpy.data.objects.remove(obj, do_unlink=True)
                bpy.data.meshes.remove(data)
            for material in list(bpy.data.materials):
                if material.users == 0:
                    bpy.data.materials.remove(material)

    result = bpy.data.images.new(
        "Enemy move atlas", width=5 * size, height=6 * size, alpha=True
    )
    result.pixels.foreach_set(atlas.ravel())
    result.filepath_raw = str(args.output.resolve())
    result.file_format = "PNG"
    result.save()


if __name__ == "__main__":
    main()
