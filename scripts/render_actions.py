"""作戦と対戦で使う12種のアクションを、4列3行の透過PNGに焼く。"""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Euler, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_instruments import mesh, studio
from render_keys import render
from render_moves import arc, blade, frame_icon, glaze, orb, smooth_profile, sweep


def casting(name, outline, rings, materials, *, tip=None, smooth_tip=False):
    """断面ごとの肩と色を指定し、塗装面と地金の光をつなげる。"""
    count = len(outline)
    vertices = [
        (x * scale, depth + bulge * abs(x), z * scale)
        for scale, depth, bulge, _ in rings
        for x, z in outline
    ]
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(rings) - 1):
        for i in range(count):
            a = ring * count + i
            b = ring * count + (i + 1) % count
            faces.append((a, b, b + count, a + count))
    shoulder = len(faces)
    cap = len(vertices) - count
    if tip is None:
        faces.append(tuple(range(cap, len(vertices))))
    else:
        vertices.append(tip)
        faces.extend(
            (cap + i, cap + (i + 1) % count, len(vertices) - 1) for i in range(count)
        )
    obj = mesh(name, vertices, faces, materials[0])
    for material in materials[1:]:
        obj.data.materials.append(material)
    for face in obj.data.polygons[1:shoulder]:
        ring = (face.index - 1) // count
        face.material_index = rings[ring][3]
        face.use_smooth = smooth_tip and ring >= 4
    for face in obj.data.polygons[shoulder:]:
        face.material_index = rings[-1][3]
        face.use_smooth = smooth_tip
    return obj


def rounded(outline, radius):
    smooth = []
    for index, point in enumerate(outline):
        center = Vector(point)
        before = center.lerp(Vector(outline[index - 1]), radius)
        after = center.lerp(Vector(outline[(index + 1) % len(outline)]), radius)
        for step in range(6):
            t = step / 5
            smooth.append(
                tuple((1 - t) ** 2 * before + 2 * t * (1 - t) * center + t**2 * after)
            )
    return smooth


def enamel(name, outline, paint, edge, wall, *, radius=0.15, crown=0):
    return casting(
        name,
        rounded(outline, radius),
        (
            (0.91, 0.21, 0, 0),
            (0.98, 0.16, 0, 0),
            (1, 0.02, crown * 0.33, 0),
            (0.99, -0.055, crown * 0.60, 1),
            (0.962, -0.11, crown * 0.73, 1),
            (0.928, -0.13, crown * 0.87, 0),
            (0.89, -0.19, crown * 0.99, 2),
            (0.83, -0.23, crown, 2),
        ),
        (wall, edge, paint),
    )


def assembly(objects, *, position=(0, 0, 0), angles=(0, 0, 0), scale=1):
    rotation = Euler(tuple(math.radians(angle) for angle in angles)).to_quaternion()
    for obj in objects:
        obj.location = Vector(position) + rotation @ (obj.location * scale)
        obj.rotation_euler = (rotation @ obj.rotation_euler.to_quaternion()).to_euler()
        obj.scale *= scale


def fireball():
    red = glaze("赤熱した外皮", "A5220C", "FF4D10", rough=0.23, glow=0.16)
    flame = glaze("透明な橙の炎", "F24207", "FFA21E", rough=0.21, glow=0.26)
    hot = glaze("金色の炎の縁", "FF9711", "FFDC69", rough=0.23, glow=0.44)
    sweep(
        "先端で丸まった火球",
        smooth_profile(
            [
                (-1.02, 0.12, 0.48, 0.012, 0.022),
                (-0.52, 0.10, 0.23, 0.25, 0.19),
                (-0.12, 0.06, 0.07, 0.54, 0.38),
                (0.35, 0, 0.10, 0.74, 0.57),
                (0.77, -0.07, 0.14, 0.63, 0.47),
                (1.08, -0.08, 0.16, 0.33, 0.29),
                (1.20, -0.09, 0.17, 0.009, 0.01),
            ]
        ),
        flame,
        sides=44,
    )
    for z_offset, y_offset, length, width in (
        (0.50, 0.08, 1.28, 0.22),
        (0.03, -0.22, 1.54, 0.18),
        (-0.46, -0.03, 1.33, 0.24),
    ):
        sweep(
            "火球から引き延ばされた炎",
            smooth_profile(
                [
                    (-length, 0.02 + y_offset, z_offset - 0.09, 0.009, 0.02),
                    (
                        -length * 0.74,
                        -0.02 + y_offset,
                        z_offset + 0.08,
                        width * 0.42,
                        width * 0.41,
                    ),
                    (
                        -0.55,
                        -0.12 + y_offset,
                        z_offset + 0.01,
                        width * 0.74,
                        width * 0.63,
                    ),
                    (-0.13, -0.20 + y_offset, z_offset - 0.09, width, width * 0.88),
                    (
                        0.29,
                        -0.33 + y_offset,
                        z_offset + 0.13,
                        width * 0.63,
                        width * 0.54,
                    ),
                    (0.57, -0.42 + y_offset, z_offset + 0.28, 0.014, 0.012),
                ]
            ),
            red if y_offset < 0 else flame,
            sides=28,
        )
    sweep(
        "火球に巻き込まれる明るい筋",
        smooth_profile(
            [
                (-1.17, -0.19, -0.52, 0.01, 0.01),
                (-0.72, -0.26, -0.51, 0.053, 0.043),
                (-0.28, -0.46, -0.45, 0.094, 0.062),
                (0.09, -0.55, -0.31, 0.08, 0.053),
                (0.38, -0.61, 0.01, 0.01, 0.01),
            ]
        ),
        hot,
        sides=24,
    )


def shield():
    turquoise = glaze("深い青緑のガード面", "006263", "3FDFD4", metal=0.27, rough=0.24)
    silver = glaze("白金の盾枠", "556675", "CCD9DC", metal=0.63, rough=0.28)
    wall = glaze("奥まった藍の鋳肌", "163741", "3E7582", metal=0.36, rough=0.32)
    outline = [
        (0, -1.18),
        (0.40, -0.91),
        (0.71, -0.56),
        (0.89, -0.14),
        (0.96, 0.37),
        (0.96, 0.80),
        (0.59, 0.85),
        (0.28, 0.99),
        (0, 1.20),
        (-0.28, 0.99),
        (-0.59, 0.85),
        (-0.96, 0.80),
        (-0.96, 0.37),
        (-0.89, -0.14),
        (-0.71, -0.56),
        (-0.40, -0.91),
    ]
    outline = rounded(outline, 0.19)
    frame = casting(
        "鍛造した盾の縁",
        outline,
        (
            (0.93, 0.25, 0.10, 0),
            (0.99, 0.15, 0.12, 1),
            (1, -0.035, 0.15, 1),
            (0.98, -0.11, 0.16, 1),
            (0.91, -0.17, 0.18, 1),
            (0.86, -0.13, 0.18, 0),
        ),
        (wall, silver),
    )
    inset = casting(
        "船の舳先をかたどったガード面",
        outline,
        (
            (0.855, -0.105, 0.18, 0),
            (0.83, -0.155, 0.21, 1),
            (0.79, -0.22, 0.25, 1),
        ),
        (wall, turquoise),
        tip=(0, -0.35, 0.10),
    )
    assembly((frame, inset), angles=(4, 7, 0))


def dodge():
    sea = glaze("青緑のエナメル", "006778", "28D9CE", metal=0.14, rough=0.23)
    edge = glaze("磨いた青緑の肩", "4C9DAB", "BFFFF1", metal=0.56, rough=0.23)
    wall = glaze("鋳造した青緑の側面", "073C55", "236778", metal=0.34, rough=0.31)
    outline = [
        (-0.65, -0.80),
        (-0.20, -0.82),
        (0.58, -0.06),
        (0.62, 0.08),
        (-0.02, 0.74),
        (-0.52, 0.87),
        (-0.63, 0.76),
        (-0.15, 0.04),
    ]
    for x, z in ((-0.53, -0.11), (0.59, 0.09)):
        vane = enamel("一体鋳造の回避矢印", outline, sea, edge, wall, crown=0.18)
        assembly((vane,), position=(x, 0, z), angles=(0, 0, -3))


def recovery():
    lime = glaze(
        "ライム色の回復面", "359A14", "B6F13B", metal=0.10, rough=0.25, glow=0.16
    )
    bright = glaze("回復マークの磨き縁", "5EA636", "DEFF8F", metal=0.39, rough=0.23)
    green = glaze("回復マークの深緑の側面", "185222", "4C8C28", metal=0.28)
    outline = [
        (-0.33, -1.04),
        (0.33, -1.04),
        (0.36, -0.34),
        (1.05, -0.34),
        (1.05, 0.33),
        (0.36, 0.35),
        (0.32, 1.06),
        (-0.32, 1.06),
        (-0.36, 0.35),
        (-1.05, 0.33),
        (-1.05, -0.34),
        (-0.36, -0.34),
    ]
    mark = casting(
        "厚い七宝の回復十字",
        rounded(outline, 0.20),
        (
            (0.89, 0.24, 0, 0),
            (0.98, 0.16, 0, 0),
            (1, 0.01, 0, 0),
            (0.985, -0.078, 0, 1),
            (0.967, -0.13, 0, 1),
            (0.917, -0.177, 0, 2),
            (0.85, -0.226, 0, 2),
            (0.75, -0.26, 0, 2),
        ),
        (green, bright, lime),
        tip=(0, -0.33, 0),
        smooth_tip=True,
    )
    assembly((mark,), angles=(3, 7, -8))


def battery():
    graphite = glaze("耐熱ケースの黒", "1F252C", "525B61", metal=0.28, rough=0.35)
    titanium = glaze("電池のチタン枠", "656B69", "F2EBCA", metal=0.59, rough=0.27)
    amber = glaze("満充電の琥珀", "DE6A08", "FFD551", metal=0.12, rough=0.22, glow=0.38)
    brass = glaze("電極の黄銅", "88613E", "EDB656", metal=0.57, rough=0.27)
    ivory = glaze("電池をのぞく透明な窓", "F59C11", "FFE27A", rough=0.18, glow=0.47)
    outline = [
        (-1.13, -0.58),
        (0.73, -0.58),
        (0.94, -0.38),
        (0.94, 0.38),
        (0.73, 0.58),
        (-1.13, 0.58),
        (-1.29, 0.36),
        (-1.29, -0.36),
    ]
    objects = [
        enamel("電池の耐衝撃ケース", outline, graphite, titanium, graphite),
        enamel(
            "電池の陽極キャップ",
            [
                (0.9, -0.26),
                (1.19, -0.26),
                (1.28, -0.12),
                (1.28, 0.12),
                (1.19, 0.26),
                (0.9, 0.26),
            ],
            brass,
            titanium,
            graphite,
        ),
    ]
    for x in (-0.83, -0.18, 0.47):
        charge = enamel(
            "光を蓄えたセル",
            [
                (-0.24, -0.36),
                (0.18, -0.36),
                (0.24, -0.19),
                (0.24, 0.35),
                (-0.15, 0.35),
                (-0.24, 0.22),
            ],
            ivory,
            amber,
            brass,
            radius=0.27,
        )
        charge.location = (x, -0.28, 0)
        charge.scale.y = 0.46
        objects.append(charge)
    assembly(objects, angles=(12, -17, -5))


def glove():
    rubber = glaze("関節を覆う墨色のゴム", "20242A", "596068", rough=0.42)
    ceramic = glaze("グローブの乳白装甲", "B6BDC0", "FFF2D7", rough=0.27)
    red = glaze("グローブの朱色パネル", "B33114", "FF8432", metal=0.14, rough=0.24)
    steel = glaze("グローブの削り出しの縁", "515761", "BFC2C4", metal=0.54)
    objects = [
        sweep(
            "閉じた手の甲と掌",
            smooth_profile(
                [
                    (-0.31, 0.04, -0.84, 0.43, 0.34),
                    (-0.18, 0.07, -0.43, 0.56, 0.38),
                    (0.01, 0.10, 0.03, 0.75, 0.39),
                    (0.05, 0.07, 0.36, 0.63, 0.36),
                ]
            ),
            rubber,
            sides=36,
        ),
        sweep(
            "手首の締め金",
            [
                (-0.31, 0, -1.02, 0.39, 0.35),
                (-0.29, 0, -0.97, 0.46, 0.42),
                (-0.24, 0, -0.68, 0.48, 0.40),
                (-0.23, 0, -0.64, 0.43, 0.37),
            ],
            red,
            sides=32,
        ),
        sweep(
            "手首のチタンの鍔",
            [
                (-0.27, 0, -0.76, 0.47, 0.405),
                (-0.26, 0, -0.71, 0.491, 0.427),
                (-0.25, 0, -0.65, 0.48, 0.411),
            ],
            steel,
            sides=32,
        ),
    ]
    for index, (x, z, width) in enumerate(
        (
            (-0.52, 0.72, 0.23),
            (-0.13, 0.84, 0.23),
            (0.26, 0.77, 0.21),
            (0.60, 0.57, 0.18),
        )
    ):
        objects.append(
            sweep(
                "内へ折り込んだ指の装甲",
                smooth_profile(
                    [
                        (x, 0.28, z - 0.43, width * 0.64, 0.12),
                        (x, 0.14, z - 0.06, width, 0.19),
                        (x, -0.12, z + 0.04, width, 0.21),
                        (x - 0.018, -0.39, z - 0.13, width * 0.89, 0.17),
                        (
                            x - 0.038,
                            -0.46,
                            z - 0.39 + index * 0.012,
                            width * 0.66,
                            0.10,
                        ),
                    ]
                ),
                ceramic,
                sides=24,
            )
        )
    objects.append(
        sweep(
            "人差し指の根を押さえた親指",
            smooth_profile(
                [
                    (-0.57, -0.11, -0.53, 0.18, 0.17),
                    (-0.63, -0.34, -0.17, 0.25, 0.20),
                    (-0.47, -0.50, 0.08, 0.26, 0.19),
                    (-0.22, -0.61, 0.15, 0.21, 0.15),
                    (0.03, -0.59, 0.12, 0.13, 0.10),
                ]
            ),
            red,
            sides=32,
        )
    )
    armor = enamel(
        "グローブの掌に沿う分割装甲",
        [
            (-0.50, -0.53),
            (-0.30, -0.68),
            (0.08, -0.53),
            (0.43, -0.27),
            (0.36, -0.13),
            (0.02, -0.29),
            (-0.34, -0.32),
        ],
        ceramic,
        steel,
        rubber,
        radius=0.24,
    )
    armor.location = (0.14, -0.28, 0.04)
    armor.scale.y = 0.48
    objects.append(armor)
    assembly(objects, angles=(-10, 13, -8))


def boot_section(name, profile, material):
    # 踵とつま先を別の曲率にし、一体成形の靴底と甲を揃える。
    segments = 52
    vertices = []
    for z, center, length, width, toe_lift in profile:
        for i in range(segments):
            angle = i * math.tau / segments
            x = math.cos(angle)
            y = math.sin(angle)
            vertices.append(
                (
                    center + math.copysign(abs(x) ** 0.69, x) * length,
                    math.copysign(abs(y) ** 0.71, y) * width * (1 - 0.14 * x),
                    z + toe_lift * max(0, x) ** 3,
                )
            )
    faces = [tuple(reversed(range(segments)))]
    for row in range(len(profile) - 1):
        for i in range(segments):
            a = row * segments + i
            b = row * segments + (i + 1) % segments
            faces.append((a, b, b + segments, a + segments))
    faces.append(tuple(range(len(vertices) - segments, len(vertices))))
    obj = mesh(name, vertices, faces, material)
    for face in obj.data.polygons[1:-1]:
        face.use_smooth = True
    return obj


def boot():
    charcoal = glaze("ブーツのゴム底", "22262E", "545A61", rough=0.36)
    ivory = glaze("ブーツの乳白色の装甲", "A9B2B8", "FFF1D6", rough=0.27)
    red = glaze("ブーツの朱色のヒールガード", "AA3518", "FC8029", metal=0.14)
    titanium = glaze("ブーツの露出した金属の縁", "454F5D", "B6C4C6", metal=0.52)
    objects = [
        boot_section(
            "床をつかむ一体のゴム底",
            [
                (-0.72, 0.17, 0.95, 0.40, 0.13),
                (-0.68, 0.16, 1.02, 0.44, 0.12),
                (-0.54, 0.17, 1.05, 0.46, 0.09),
                (-0.49, 0.16, 0.98, 0.42, 0.08),
            ],
            charcoal,
        ),
        boot_section(
            "ブーツのつま先から足首まで続く殻",
            [
                (-0.55, 0.16, 1.03, 0.43, 0.10),
                (-0.45, 0.16, 1.04, 0.46, 0.11),
                (-0.33, 0.10, 0.97, 0.44, 0.09),
                (-0.22, 0.03, 0.86, 0.42, 0.06),
                (-0.09, -0.13, 0.73, 0.37, 0.01),
                (0.08, -0.29, 0.57, 0.36, 0),
                (0.37, -0.34, 0.49, 0.37, 0),
                (0.60, -0.39, 0.45, 0.36, 0),
                (0.67, -0.39, 0.40, 0.34, 0),
            ],
            ivory,
        ),
        boot_section(
            "足首を締める朱色の帯",
            [
                (0.24, -0.33, 0.49, 0.39, 0.05),
                (0.28, -0.34, 0.51, 0.40, 0.05),
                (0.40, -0.36, 0.48, 0.40, 0.05),
                (0.43, -0.36, 0.46, 0.39, 0.04),
            ],
            red,
        ),
        boot_section(
            "くるぶしの弾性ライナー",
            [
                (0.61, -0.39, 0.43, 0.36, 0),
                (0.69, -0.39, 0.43, 0.36, 0),
                (0.73, -0.39, 0.36, 0.32, 0),
                (0.69, -0.39, 0.29, 0.24, 0),
                (0.60, -0.39, 0.29, 0.24, 0),
            ],
            charcoal,
        ),
        sweep(
            "つま先を巻くチタンのガード",
            smooth_profile(
                [
                    (0.42, -0.40, -0.42, 0.06, 0.056),
                    (0.73, -0.35, -0.39, 0.10, 0.070),
                    (1.00, -0.26, -0.35, 0.14, 0.080),
                    (1.18, -0.08, -0.34, 0.13, 0.045),
                    (1.15, 0.10, -0.35, 0.11, 0.045),
                ]
            ),
            titanium,
            sides=24,
        ),
    ]
    objects.append(
        sweep(
            "足首の傾斜に沿って曲がる朱色の外殻",
            smooth_profile(
                [
                    (-0.70, -0.17, -0.44, 0.10, 0.031),
                    (-0.57, -0.35, -0.39, 0.22, 0.064),
                    (-0.40, -0.42, -0.21, 0.26, 0.09),
                    (-0.31, -0.41, 0.03, 0.20, 0.065),
                    (-0.25, -0.35, 0.17, 0.07, 0.033),
                ]
            ),
            red,
            sides=24,
        )
    )
    hinge = orb(
        "外側のくるぶしを支えるヒンジ",
        (-0.39, -0.49, -0.18),
        (0.16, 0.055, 0.16),
        charcoal,
    )
    pivot = orb(
        "ヒンジの削り出しの軸頭",
        (-0.37, -0.539, -0.17),
        (0.092, 0.027, 0.092),
        titanium,
    )
    objects.extend((hinge, pivot))
    assembly(objects, angles=(0, -18, -17))
    for z, length in ((0.20, 0.30), (-0.15, 0.30)):
        blade(
            "踏み込んだ足の朱色の軌跡",
            (-0.88, 0.27, z),
            (-1.06, 0.20, z - 0.04),
            (-1.06 - length, 0.27, z - 0.15),
            0.082,
            red,
            thickness=0.65,
        )


def energy():
    shell = glaze(
        "半透明の紫のガラス槽", "7333CE", "B988F7", metal=0.02, rough=0.17, glow=0.05
    )
    shell.node_tree.nodes.get("Principled BSDF").inputs[
        "Transmission Weight"
    ].default_value = 0.62
    inside = glaze(
        "紫の槽に封入した核", "5519A6", "AB4CF8", metal=0.05, rough=0.23, glow=0.18
    )
    light = glaze("核の周りを巻く白紫の光", "913EEA", "E2CBFF", rough=0.23, glow=0.74)
    rim = glaze("紫の磁場を集める外輪", "4A2680", "B994EF", metal=0.48, rough=0.24)
    orb("紫のガラス槽", (0, 0, 0), (0.89, 0.86, 0.89), shell)
    orb("封入した紫の光球", (0, 0, 0), (0.63, 0.58, 0.63), inside)
    spin = Euler((math.radians(20), math.radians(-27), 0)).to_quaternion()
    latitude = []
    for i in range(97):
        radians = i * math.tau / 96
        point = spin @ Vector((1.13 * math.cos(radians), 0.96 * math.sin(radians), 0))
        latitude.append((*point, 0.10, 0.106))
    sweep("光球の周りを囲う磁場の外輪", latitude, rim, sides=24)
    for angle in (15, 153, 266):
        arc(
            "蓄電した紫の渦",
            (0, -0.39, 0.06),
            0.63,
            0.55,
            (angle, angle + 80),
            0.09,
            light,
            taper=0.85,
        )
    blade(
        "紫の渦の白い芯",
        (-0.42, -0.51, -0.23),
        (-0.13, -0.62, -0.05),
        (0.17, -0.56, 0.36),
        0.114,
        light,
    )


def disc(name, radii, materials):
    outline = [
        (math.cos(i * math.tau / 72), math.sin(i * math.tau / 72)) for i in range(72)
    ]
    return casting(
        name,
        outline,
        [(radius, depth, 0, material) for radius, depth, material in radii],
        materials,
    )


def clock(*, duration=False):
    case = glaze("止め時計のガンメタリック", "333A44", "818C91", metal=0.42)
    rim = glaze("時計の削り出しの縁", "747F84", "DFE5D8", metal=0.56, rough=0.26)
    face = glaze("時計の乳白文字盤", "DFE7ED", "FDF9F1", rough=0.32, glow=0.10)
    amber = glaze("橙の針と時刻の縁", "AC3516", "FF9F37", metal=0.27, glow=0.13)
    bezel = amber if duration else rim
    disc(
        "時計のベゼル",
        (
            (0.77, 0.20, 0),
            (0.91, 0.14, 0),
            (0.97, 0.035, 1),
            (0.97, -0.083, 1),
            (0.92, -0.18, 1),
            (0.85, -0.21, 1),
            (0.79, -0.18, 0),
            (0.75, -0.13, 2),
        ),
        (case, bezel, face),
    )
    for index in range(4 if duration else 8):
        angle = index * math.tau / (4 if duration else 8)
        major = index % 2 == 0
        direction = Vector((math.sin(angle), 0, math.cos(angle)))
        outer = direction * 0.66
        inner = direction * (0.45 if duration else 0.49 if major else 0.55)
        outer.y = inner.y = -0.185
        width = 0.071 if duration else 0.053 if major else 0.048
        sweep(
            "文字盤を読むための刻み",
            [(*inner, width, 0.021), (*outer, width, 0.021)],
            case,
        )
    if duration:
        sweep(
            "経過時間を示す短い針",
            [
                (0, -0.23, 0, 0.073, 0.034),
                (0.34, -0.23, 0, 0.073, 0.034),
            ],
            amber,
        )
    blade(
        "時刻を指す橙の長針",
        (-0.12, -0.24, -0.18),
        (0, -0.26, 0),
        (0.05 if duration else 0.41, -0.25, 0.57 if duration else 0.45),
        0.112 if duration else 0.13,
        amber,
    )
    orb("長針の支点", (0, -0.28, 0), (0.105, 0.055, 0.105), case)
    if not duration:
        sweep(
            "押して計測する頭のつまみ",
            [
                (0, 0.03, 0.87, 0.12, 0.12),
                (0, 0.03, 1.03, 0.13, 0.12),
                (0, 0.03, 1.05, 0.25, 0.20),
                (0, 0.03, 1.20, 0.25, 0.20),
                (0, 0.03, 1.25, 0.21, 0.16),
            ],
            rim,
            sides=32,
        )
        sweep(
            "計時のリセットボタン",
            [
                (0.55, 0.04, 0.62, 0.09, 0.09),
                (0.70, 0.04, 0.78, 0.12, 0.13),
                (0.73, 0.04, 0.81, 0.103, 0.12),
            ],
            case,
            sides=24,
        )
        assembly(
            [obj for obj in bpy.context.scene.objects if obj.type == "MESH"],
            angles=(0, 10, -5),
        )


def special():
    edge = glaze("光の彫刻の深い青緑", "116670", "59C1C6", metal=0.31, rough=0.23)
    vivid = glaze("研ぎ出した光", "2AA0AC", "A7FFE7", metal=0.17, rough=0.20, glow=0.23)
    pale = glaze("光の白い稜線", "65CDB7", "E7FFE0", metal=0.18, rough=0.20, glow=0.41)
    outline = [
        (0, 1.27),
        (-0.24, 0.29),
        (-0.96, 0),
        (-0.24, -0.29),
        (0, -1.15),
        (0.24, -0.26),
        (0.97, 0),
        (0.23, 0.29),
    ]
    for index, (x, y, z, size) in enumerate(
        ((0, 0, 0, 1), (0.78, 0.12, 0.75, 0.29), (-0.77, 0.10, -0.64, 0.21))
    ):
        base = [(px * size + x, y, pz * size + z) for px, pz in outline]
        front = [
            (px * size * 0.92 + x, y - 0.09 * size, pz * size * 0.92 + z)
            for px, pz in outline
        ]
        vertices = base + front + [(x - 0.11 * size, y - 0.40 * size, z + 0.08 * size)]
        faces = [tuple(reversed(range(8)))]
        faces.extend((i, (i + 1) % 8, (i + 1) % 8 + 8, i + 8) for i in range(8))
        faces.extend((i + 8, (i + 1) % 8 + 8, 16) for i in range(8))
        stone = mesh("多面に切り出したわざの光", vertices, faces, edge)
        stone.data.materials.append(vivid)
        stone.data.materials.append(pale)
        for face in stone.data.polygons[9:]:
            face.material_index = (
                (2, 2, 1, 0, 1, 1, 2, 1)[face.index - 9] if index == 0 else 2
            )


def duration(symbol):
    scene = bpy.context.scene
    before = set(scene.objects)
    symbol()
    assembly(set(scene.objects) - before, position=(-0.37, 0.06, 0.37), scale=0.79)
    before = set(scene.objects)
    clock(duration=True)
    assembly(set(scene.objects) - before, position=(0.53, -0.55, -0.47), scale=0.65)


def guard_duration():
    duration(shield)


def recovery_duration():
    duration(recovery)


ACTIONS = (
    fireball,
    shield,
    dodge,
    recovery,
    battery,
    glove,
    boot,
    energy,
    clock,
    special,
    guard_duration,
    recovery_duration,
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--size", type=int, default=448)
    parser.add_argument("--samples", type=int, default=160)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    if args.size < 1 or args.samples < 1:
        parser.error("--size と --samples は1以上で指定してください")

    args.output.parent.mkdir(parents=True, exist_ok=True)
    scene = studio((0.95, -9, 2.45), (0, 0, 0), 3.8)
    scene.render.threads = 1
    studio_objects = set(scene.objects)
    size = args.size
    atlas = np.zeros((size * 3, size * 4, 4), np.float32)

    with TemporaryDirectory(dir=args.output.parent) as directory:
        for index, build in enumerate(ACTIONS):
            build()
            icon_objects = set(scene.objects) - studio_objects
            frame_icon(scene, icon_objects)
            tile = Path(directory) / f"{index:02d}.png"
            render(scene, size, size, args.samples, tile)
            image = bpy.data.images.load(str(tile))
            pixels = np.empty(size * size * 4, np.float32)
            image.pixels.foreach_get(pixels)
            x = index % 4 * size
            y = (2 - index // 4) * size
            atlas[y : y + size, x : x + size] = pixels.reshape(size, size, 4)
            bpy.data.images.remove(image)
            for obj in icon_objects:
                data = obj.data
                bpy.data.objects.remove(obj, do_unlink=True)
                bpy.data.meshes.remove(data)
            for material in list(bpy.data.materials):
                if material.users == 0:
                    bpy.data.materials.remove(material)

    result = bpy.data.images.new(
        "Action atlas", width=4 * size, height=3 * size, alpha=True
    )
    result.pixels.foreach_set(atlas.ravel())
    result.filepath_raw = str(args.output.resolve())
    result.file_format = "PNG"
    result.save()


if __name__ == "__main__":
    main()
