"""Blender で主人公、対戦相手、練習用の的の形状を作る。

実行: Blender -b --python scripts/generate_actors.py
引数: -- hero で主人公のみ。preview で主人公を一枚レンダリングする。
-- --target で練習用の的のみ。
--ao-samples で頂点ごとの光線数、--output でモデルの書き出し先を指定する。
"""

import argparse
import importlib
import math
import random
import struct
import sys
from pathlib import Path
from tempfile import gettempdir

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
actor_paint = importlib.import_module("actor_paint")

ROOT = (
    Path(__file__).resolve().parents[1] / "Assets/Game/Actors/Resources/ParamonActors"
)
PALETTE = {
    "porcelain": ("E8ECE8", 0.32, 0.26, 0),
    "carbon": ("20252B", 0.26, 0.42, 0),
    "black": ("10171D", 0.31, 0.17, 0),
    "aluminum": ("839394", 0.72, 0.24, 0),
    "orange": ("FF681C", 0.20, 0.30, 0),
    "amber": ("FF942B", 0.10, 0.32, 0.95),
    "blue": ("77ECFF", 0.04, 0.22, 1.5),
    "stone": ("696468", 0.03, 0.68, 0),
    "slate": ("38343D", 0.05, 0.71, 0),
    "lavender": ("A19AAC", 0.2, 0.41, 0),
    "ruby": ("742C34", 0.26, 0.36, 0),
    "sand": ("D2AF82", 0.1, 0.43, 0),
    "moss": ("395D3B", 0.06, 0.47, 0),
    "leaf": ("88AB55", 0.04, 0.43, 0),
    "lime": ("D3F583", 0.04, 0.28, 1.1),
    "teal": ("244C57", 0.27, 0.35, 0),
    "violet": ("5F4C89", 0.25, 0.34, 0),
    "gold": ("E0AE53", 0.40, 0.30, 0),
    "ocean": ("294477", 0.31, 0.24, 0),
    "wine": ("502646", 0.22, 0.28, 0),
    "pink": ("FF8FCD", 0.06, 0.28, 1.3),
}
for hue in ("amber", "blue", "gold", "lime", "teal", "leaf", "ocean", "violet"):
    PALETTE["iris_" + hue] = PALETTE[hue]
PALETTE["visor"] = ("080C13", 0.34, 0.115, 0)

parts = []
pivots = {}
materials = {}


def blender(point):
    x, y, z = point
    return Vector((x, -z, y))


def unity(point):
    x, y, z = point
    return x, z, -y


def material(name):
    if name not in materials:
        color, metallic, roughness, emission = PALETTE[name]
        rgb = [int(color[i : i + 2], 16) / 255 for i in (0, 2, 4)]
        linear = tuple(
            ((c + 0.055) / 1.055) ** 2.4 if c > 0.04045 else c / 12.92 for c in rgb
        )
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*linear, 1)
        mat.use_nodes = True
        surface = mat.node_tree.nodes.get("Principled BSDF")
        surface.inputs["Base Color"].default_value = (*linear, 1)
        surface.inputs["Metallic"].default_value = metallic
        surface.inputs["Roughness"].default_value = roughness
        surface.inputs["Emission Color"].default_value = (*linear, 1)
        surface.inputs["Emission Strength"].default_value = emission
        materials[name] = mat
    return materials[name]


def joint(group, parent, point):
    pivots[group] = (parent, point)


def mesh(name, group, mat, vertices, faces, smooth):
    data = bpy.data.meshes.new(name)
    data.from_pydata([tuple(blender(p)) for p in vertices], [], faces)
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material(mat))
    for polygon in obj.data.polygons:
        polygon.use_smooth = smooth
    parts.append((group, mat, obj))
    return obj


def round_box(name, group, mat, center, size, bevel=0.045, angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=blender(center))
    obj = bpy.context.object
    obj.name = name
    obj.scale = (size[0], size[2], size[1])
    obj.rotation_euler.y = math.radians(angle)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    modifier = obj.modifiers.new("Rounded metal edge", "BEVEL")
    modifier.width = bevel
    modifier.segments = 3
    modifier.harden_normals = True
    for face in obj.data.polygons:
        face.use_smooth = True
    modifier = obj.modifiers.new("Machine-polished faces", "WEIGHTED_NORMAL")
    modifier.keep_sharp = True
    obj.data.materials.append(material(mat))
    parts.append((group, mat, obj))
    return obj


def ellipse(name, group, mat, center, size, angle=0):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=24, ring_count=12, location=blender(center)
    )
    obj = bpy.context.object
    obj.name = name
    obj.scale = (size[0] / 2, size[2] / 2, size[1] / 2)
    obj.rotation_euler.y = math.radians(angle)
    for face in obj.data.polygons:
        face.use_smooth = True
    obj.data.materials.append(material(mat))
    parts.append((group, mat, obj))
    return obj


def shell(name, group, mat, center, rings, power=1, segments=28):
    vertices = []
    for height, width, depth, offset in rings:
        for i in range(segments):
            theta = i * 2 * math.pi / segments
            c, s = math.cos(theta), math.sin(theta)
            vertices.append(
                (
                    center[0] + width * math.copysign(abs(c) ** power, c),
                    center[1] + height,
                    center[2] + offset + depth * math.copysign(abs(s) ** power, s),
                )
            )
    faces = [tuple(range(segments))]
    for level in range(len(rings) - 1):
        start = level * segments
        for i in range(segments):
            a, b = start + i, start + (i + 1) % segments
            faces.append((a, a + segments, b + segments, b))
    faces.append(tuple(reversed(range(len(vertices) - segments, len(vertices)))))
    return mesh(name, group, mat, vertices, faces, True)


def rod(name, group, mat, start, end, radius, tip=None, sides=12):
    direction = blender(end) - blender(start)
    bpy.ops.mesh.primitive_cone_add(
        vertices=sides,
        radius1=radius,
        radius2=radius if tip is None else tip,
        depth=direction.length,
        location=blender(start).lerp(blender(end), 0.5),
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) <= 4 and sides > 7
    obj.data.materials.append(material(mat))
    parts.append((group, mat, obj))
    return obj


def panel(name, group, mat, outline, depth, bevel=0.015):
    n = len(outline)
    vertices = outline + [(x, y, z - depth) for x, y, z in outline]
    faces = [tuple(range(n)), tuple(reversed(range(n, 2 * n)))]
    faces.extend((a, a + n, b + n, b) for a, b in ((i, (i + 1) % n) for i in range(n)))
    obj = mesh(name, group, mat, vertices, faces, False)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(obj.data)
    bm.free()
    modifier = obj.modifiers.new("Soft plate edges", "BEVEL")
    modifier.width = bevel
    modifier.segments = 3
    return obj


def mirrored(outline, side):
    return [(x * side, y, z) for x, y, z in outline]


def courier_colors():
    # アイコン撮影用。青い胴体の塗色をUnity側と合わせる。
    surface = material("ocean").node_tree.nodes["Principled BSDF"]
    surface.inputs["Base Color"].default_value = (0.028, 0.085, 0.163, 1)
    surface.inputs["Metallic"].default_value = 0.30
    surface.inputs["Roughness"].default_value = 0.35


def avionics_panel(name, group, mat, center, width, height, depth, profile):
    # 正面輪郭はスケール付きの14点。各層の輪郭で厚い面取りを作る。
    outline = [
        (-0.50, -0.20),
        (-0.46, -0.39),
        (-0.33, -0.48),
        (-0.17, -0.50),
        (0.17, -0.50),
        (0.33, -0.48),
        (0.46, -0.39),
        (0.50, -0.20),
        (0.50, 0.18),
        (0.42, 0.36),
        (0.29, 0.47),
        (0, 0.50),
        (-0.29, 0.47),
        (-0.42, 0.36),
        (-0.50, 0.18),
    ]
    cx, cy, cz = center
    vertices = []
    for z, sx, sy in profile:
        for x, y in outline:
            relief = (0.5 - abs(x)) * 0.12
            vertices.append(
                (cx + x * width * sx, cy + y * height * sy, cz + depth * (z + relief))
            )
    n = len(outline)
    faces = [tuple(reversed(range(n)))]
    for start in range(0, len(vertices) - n, n):
        for i in range(n):
            j = (i + 1) % n
            faces.append((start + i, start + j, start + n + j, start + n + i))
    faces.append(tuple(range(len(vertices) - n, len(vertices))))
    part = mesh(name, group, mat, vertices, faces, False)
    bevel = part.modifiers.new("Machined seams", "BEVEL")
    bevel.width = 0.012
    bevel.segments = 3
    return part


def courier_head():
    # 顔は透明感のある一枚の表示器。目の発光部だけを既存ジョイントで動かす。
    avionics_panel(
        "Molded ceramic head",
        "Head",
        "porcelain",
        (0, 1.59, -0.007),
        0.94,
        0.67,
        0.73,
        [
            (-0.55, 0.66, 0.68),
            (-0.44, 0.93, 0.89),
            (-0.16, 1, 1),
            (0.17, 1, 0.96),
            (0.33, 0.93, 0.88),
            (0.42, 0.79, 0.67),
        ],
    )
    avionics_panel(
        "Display enclosure",
        "Head",
        "ocean",
        (0, 1.565, 0.317),
        0.817,
        0.447,
        0.16,
        [(-0.6, 0.93, 0.93), (-0.30, 1, 1), (0.28, 1, 1), (0.57, 0.92, 0.89)],
    )
    avionics_panel(
        "Display glass",
        "Head",
        "visor",
        (0, 1.565, 0.386),
        0.732,
        0.373,
        0.044,
        [(-0.4, 0.96, 0.97), (0.18, 1, 1), (0.62, 0.96, 0.91)],
    )
    for side in (-1, 1):
        group = "Head"
        for i in range(4):
            x = side * (0.315 + i * 0.021)
            y = 1.375 + 0.027 * i
            rod(
                "Chin cooling slot",
                group,
                "carbon",
                (x, y, 0.295),
                (x, y + 0.012, 0.305),
                0.012,
                sides=12,
            )
        rod(
            "Brow split",
            group,
            "orange",
            (side * 0.13, 1.831, 0.27),
            (side * 0.32, 1.793, 0.294),
            0.017,
            sides=16,
        )
        ellipse(
            "Captured shell screw",
            group,
            "aluminum",
            (side * 0.338, 1.785, 0.311),
            (0.038, 0.038, 0.026),
        )
    round_box(
        "Service status light",
        "Head",
        "blue",
        (0, 1.437, 0.421),
        (0.091, 0.016, 0.008),
        0.004,
    )
    for side, tag in ((-1, "Left"), (1, "Right")):
        x = side * 0.145
        eye = tag + "Eye"
        joint(eye, "Head", (x, 1.59, 0.422))
        round_box(
            "Display eye", eye, "blue", (x, 1.59, 0.422), (0.095, 0.122, 0.012), 0.006
        )
        lx = side * 0.290
        round_box(
            "Glass accent",
            "Head",
            "teal",
            (lx, 1.48, 0.407),
            (0.044, 0.015, 0.008),
            0.004,
        )
        ear = tag + "Ear"
        origin = (side * 0.416, 1.565, 0.014)
        joint(ear, "Head", origin)
        for rad, inner, outer, mat in (
            (0.128, 0.42, 0.469, "carbon"),
            (0.103, 0.469, 0.508, "orange"),
            (0.058, 0.508, 0.521, "ocean"),
            (0.038, 0.521, 0.527, "blue"),
        ):
            rod(
                "Rotary coupling",
                ear,
                mat,
                (side * inner, 1.565, 0.014),
                (side * outer, 1.565, 0.014),
                rad,
                sides=24,
            )
        for i in range(3):
            round_box(
                "Head exhaust",
                "Head",
                "carbon",
                (side * (0.25 + i * 0.054), 1.696, -0.314),
                (0.031, 0.066, 0.027),
                0.008,
            )
    rod(
        "Antenna pedestal",
        "RightEar",
        "ocean",
        (0.427, 1.65, -0.07),
        (0.477, 1.75, -0.10),
        0.045,
        sides=16,
    )
    rod(
        "Receiver aerial",
        "RightEar",
        "carbon",
        (0.477, 1.735, -0.10),
        (0.55, 1.894, -0.13),
        0.022,
        sides=16,
    )
    ellipse(
        "Aerial LED", "RightEar", "amber", (0.55, 1.894, -0.13), (0.063, 0.063, 0.063)
    )


def courier_cap():
    # 脱着式の日よけ。既存の頭装備スロットはそのまま使う。
    group = "Wear01"
    avionics_panel(
        "Solar brow shield",
        group,
        "orange",
        (0, 1.894, 0.157),
        1.013,
        0.185,
        0.664,
        [
            (-0.56, 0.74, 0.68),
            (-0.41, 0.95, 0.9),
            (0.16, 1, 1),
            (0.40, 0.96, 0.85),
            (0.65, 0.74, 0.60),
        ],
    )
    avionics_panel(
        "Antiglare insert",
        group,
        "carbon",
        (0, 1.817, 0.422),
        0.79,
        0.062,
        0.24,
        [(-0.45, 0.85, 0.7), (0.10, 1, 1), (0.47, 0.85, 0.78)],
    )
    for side in (-1, 1):
        round_box(
            "Shield mount",
            group,
            "ocean",
            (side * 0.417, 1.846, 0.12),
            (0.095, 0.086, 0.278),
            0.021,
        )
    for i in range(-2, 3):
        x = i * 0.087
        round_box(
            "Telemeter scale",
            group,
            "blue",
            (x, 1.923, 0.552 - 0.025 * abs(i)),
            (0.039, 0.021, 0.012),
            0.006,
        )


def courier_accessories():
    courier_cap()
    shell(
        "Flight helmet",
        "Wear02",
        "carbon",
        (0, 1.76, -0.015),
        [
            (-0.019, 0.491, 0.437, 0),
            (0.012, 0.516, 0.454, 0),
            (0.055, 0.512, 0.454, 0),
            (0.172, 0.472, 0.412, -0.012),
            (0.267, 0.347, 0.296, -0.025),
            (0.31, 0.20, 0.17, -0.031),
            (0.33, 0.035, 0.041, -0.036),
        ],
        0.84,
        36,
    )
    ellipse(
        "Flight helmet brim",
        "Wear02",
        "porcelain",
        (0, 1.779, 0.28),
        (0.992, 0.088, 0.465),
    )
    for side in (-1, 1):
        for mat, start, end, r in [
            ("carbon", 0.405, 0.501, 0.156),
            ("porcelain", 0.5, 0.522, 0.141),
            ("orange", 0.522, 0.534, 0.088),
        ]:
            rod(
                "Ear cover",
                "Wear02",
                mat,
                (side * start, 1.54, 0.058),
                (side * end, 1.54, 0.058),
                r,
                sides=24,
            )
        for mat, z, w, h, d in [
            ("orange", 0.418, 0.31, 0.25, 0.078),
            ("teal", 0.444, 0.264, 0.201, 0.056),
            ("blue", 0.472, 0.197, 0.036, 0.012),
        ]:
            round_box(
                "Goggles",
                "Wear11",
                mat,
                (side * 0.168, 1.518, z),
                (w, h, d),
                min(0.063, d * 0.42),
                0,
            )
        rod(
            "Buckle",
            "Wear11",
            "orange",
            (side * 0.302, 1.523, 0.413),
            (side * 0.48, 1.55, 0.085),
            0.031,
        )
        rod(
            "Mask strap",
            "Wear12",
            "carbon",
            (side * 0.205, 1.398, 0.395),
            (side * 0.444, 1.465, 0.119),
            0.015,
        )
    round_box(
        "Nose bridge", "Wear11", "orange", (0, 1.523, 0.448), (0.09, 0.045, 0.05), 0.017
    )
    round_box(
        "Wind mask", "Wear12", "ocean", (0, 1.333, 0.357), (0.524, 0.204, 0.214), 0.096
    )
    for i in range(3):
        round_box(
            "Air strips",
            "Wear12",
            "porcelain",
            (0, 1.299 + i * 0.034, 0.467),
            (0.192 + i * 0.014, 0.012, 0.013),
            0.005,
        )


def pilot_fabric(name, group, side, sections, folds, twist):
    steps = 48
    vertices = []
    faces = [tuple(range(steps))]
    rows = []

    # 断面の間隔に合わせて接線を共有し、防具の端にも段差を作らない。
    for i, (a, b) in enumerate(zip(sections, sections[1:])):
        previous = sections[max(0, i - 1)]
        following = sections[min(len(sections) - 1, i + 2)]
        height = b[0] - a[0]
        samples = max(2, math.ceil(height / 0.012))
        for step in range(samples):
            t = step / samples
            eased = t * t * (3 - 2 * t)
            start_tangent = height * t * (1 - t) ** 2 / (b[0] - previous[0])
            end_tangent = height * t * t * (t - 1) / (following[0] - a[0])
            profile = [
                x * (1 - eased)
                + y * eased
                + (y - before) * start_tangent
                + (after - x) * end_tangent
                for before, x, y, after in zip(
                    previous[1:], a[1:], b[1:], following[1:]
                )
            ]
            rows.append((a[0] + height * t, *profile))
    rows.append(sections[-1])

    for y, x, z, width, depth in rows:
        along = (y - rows[0][0]) / (rows[-1][0] - rows[0][0])
        seam_angle = -0.53 + twist * math.sin(math.pi * along) + 0.36 * along
        for i in range(steps):
            angle = math.tau * i / steps
            outer, front = math.cos(angle), math.sin(angle)
            seam = math.remainder(angle - seam_angle, math.tau)
            inset = -0.0027 * math.exp(-((seam / 0.105) ** 2))
            inset += 0.0018 * math.exp(-(((seam - 0.17) / 0.115) ** 2))
            for center, around, length, spread, bias, amplitude in folds:
                across = math.remainder(angle - around, math.tau)
                crease = (y - center - bias * across) / length
                inset += (
                    amplitude
                    * (1 - 2 * crease**2)
                    * math.exp(-(crease**2) - (across / spread) ** 2)
                )
            # 前面は骨と腱、後面は張った筋肉に沿って丸みをずらす。
            contour = 1 + 0.07 * math.sin(2 * angle + along * 1.5)
            vertices.append(
                (
                    (x + (width * contour + inset) * outer) * side,
                    y,
                    z + (depth * contour + inset) * front,
                )
            )

    for row in range(len(rows) - 1):
        for i in range(steps):
            a = row * steps + i
            b = row * steps + (i + 1) % steps
            faces.append((a, a + steps, b + steps, b))
    faces.append(tuple(reversed(range(len(vertices) - steps, len(vertices)))))
    if side < 0:
        faces = [face[::-1] for face in faces]
    return mesh(name, group, "carbon", vertices, faces, True)


# 衣装と素体は同じ中心から広げ、可動部の軸も同じ変換で合わせる。
def fit(groups, center, scale, fixed=()):
    origin = blender(center)
    transform = (
        Matrix.Translation(origin)
        @ Matrix.Diagonal((scale[0], scale[2], scale[1], 1))
        @ Matrix.Translation(-origin)
    )
    for group in groups:
        # 袖とパンツの頂点は胴体を原点としてスキニングする。
        if not group.endswith(("Sleeve", "Trouser")):
            parent, point = pivots[group]
            pivots[group] = parent, unity(transform @ blender(point))
    for group, _, obj in parts:
        if group not in groups or obj.name in fixed:
            continue
        obj.matrix_world = transform @ obj.matrix_world


def hero():
    # 服と関節はこれまでの型紙で合わせてから、ひとまとまりに縮める。
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.294, 0.026))
    joint("Base2", "Body", (0, 0, 0))
    rod(
        "Neck actuator",
        "Body",
        "carbon",
        (0, 1.35, 0.021),
        (0, 1.495, 0.021),
        0.099,
        sides=24,
    )
    ellipse("Hips", "Body", "carbon", (0, 0.961, 0), (0.394, 0.334, 0.306))
    shell(
        "Flight chassis",
        "Base2",
        "ocean",
        (0, 1.234, 0),
        [
            (-0.267, 0.171, 0.149, 0),
            (-0.236, 0.228, 0.172, 0),
            (-0.156, 0.248, 0.191, 0),
            (0.076, 0.264, 0.203, 0),
            (0.161, 0.269, 0.187, -0.01),
            (0.212, 0.222, 0.143, -0.01),
            (0.245, 0.13, 0.091, 0),
        ],
        0.77,
    )
    round_box(
        "Zip", "Base2", "porcelain", (0, 1.24, 0.198), (0.023, 0.391, 0.024), 0.009
    )
    round_box(
        "Zip tab", "Base2", "gold", (0, 1.361, 0.223), (0.044, 0.069, 0.024), 0.008
    )
    round_box(
        "Wing badge",
        "Base2",
        "porcelain",
        (-0.121, 1.314, 0.192),
        (0.109, 0.074, 0.028),
        0.012,
        -12,
    )
    for i in range(2):
        round_box(
            "Badge stripe",
            "Base2",
            "orange",
            (-0.122, 1.302 + i * 0.025, 0.209),
            (0.056 + i * 0.013, 0.011, 0.012),
            0.005,
            -12,
        )
    for side, tag in ((-1, "Left"), (1, "Right")):
        shoulder = (0.245 * side, 1.37, -0.02)
        elbow = (0.338 * side, 1.105, 0.017)
        fist = (0.392 * side, 0.891, 0.07)
        hip = (0.132 * side, 0.92, 0.005)
        knee = (0.166 * side, 0.535, 0.034)
        ankle = (0.173 * side, 0.175, -0.025)
        arm, forearm, leg, shin, foot = (
            tag + name for name in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        joint(arm, "Body", shoulder)
        joint(forearm, arm, elbow)
        joint(leg, "Body", hip)
        joint(shin, leg, knee)
        joint(foot, shin, ankle)
        base_shoe = "Base4" + tag
        joint(base_shoe, foot, ankle)
        sleeve, trouser = tag + "Sleeve", tag + "Trouser"
        joint(sleeve, "Body", (0, 0, 0))
        joint(trouser, "Body", (0, 0, 0))
        for label, group, pivot, end, radius in (
            ("Upper actuator", arm, shoulder, elbow, 0.071),
            ("Forearm actuator", forearm, elbow, fist, 0.076),
            ("Thigh actuator", leg, hip, knee, 0.084),
            ("Shin actuator", shin, knee, ankle, 0.070),
        ):
            rod(label, group, "carbon", pivot, end, radius, radius * 0.78, sides=24)
        for label, group, (x, y, z), radius in (
            ("Elbow servo", forearm, elbow, 0.063),
            ("Knee servo", shin, knee, 0.077),
        ):
            rod(
                label,
                group,
                "orange",
                (x, y, z),
                (x + side * 0.093, y, z),
                radius,
                sides=20,
            )
            rod(
                "Axle cover",
                group,
                "porcelain",
                (x + side * 0.09, y, z),
                (x + side * 0.106, y, z),
                radius * 0.58,
                sides=20,
            )
        for label, group, center, size in (
            ("Thigh shell", leg, (side * 0.145, 0.748, 0.063), (0.171, 0.275, 0.144)),
            ("Shin guard", shin, (side * 0.169, 0.351, 0.057), (0.165, 0.267, 0.155)),
        ):
            avionics_panel(
                label,
                group,
                "porcelain",
                center,
                *size,
                [
                    (-0.56, 0.69, 0.85),
                    (-0.22, 1, 1),
                    (0.35, 0.98, 0.91),
                    (0.55, 0.76, 0.79),
                ],
            )
            for index in range(3):
                y = center[1] - 0.057 + 0.028 * index
                round_box(
                    "Recessed cooling louvre",
                    group,
                    "carbon",
                    (center[0], y, center[2] + size[2] * 0.60),
                    (0.081 - 0.009 * index, 0.012, 0.010),
                    0.004,
                )
            round_box(
                "Limb status strip",
                group,
                "blue",
                (center[0], center[1] + 0.053, center[2] + size[2] * 0.60),
                (0.075, 0.014, 0.010),
                0.004,
            )
        ellipse(
            "Ceramic shoulder",
            arm,
            "porcelain",
            (side * 0.296, 1.264, -0.001),
            (0.198, 0.392, 0.227),
            side * 20,
        )
        rod(
            "Sleeve cuff",
            arm,
            "porcelain",
            (side * 0.331, 1.145, 0.013),
            elbow,
            0.101,
            0.097,
            sides=24,
        )
        rod(
            "Arm",
            forearm,
            "sand",
            elbow,
            (side * 0.381, 0.933, 0.062),
            0.079,
            0.071,
            sides=24,
        )
        rod(
            "Knitted cuff",
            forearm,
            "gold",
            (side * 0.36, 1.041, 0.032),
            (side * 0.385, 0.949, 0.056),
            0.094,
            0.096,
            sides=24,
        )
        hand = tag + "Wrist"
        joint(hand, forearm, (side * 0.381, 0.945, 0.054))
        if side > 0:
            joint("RightFingers", hand, (0.394, 0.884, 0.074))
            joint("RightFingerTips", "RightFingers", (0.396, 0.849, 0.094))
            joint("RightMuzzle", forearm, (0.405, 0.775, 0.102))
        ellipse("Glove", hand, "carbon", fist, (0.213, 0.316, 0.249))
        ellipse(
            "Thumb",
            hand,
            "carbon",
            (side * 0.328, 0.907, 0.152),
            (0.10, 0.162, 0.131),
            side * 35,
        )
        if side < 0:
            round_box(
                "Parcel glove",
                hand,
                "orange",
                (-0.418, 0.866, 0.121),
                (0.239, 0.327, 0.246),
                0.096,
                -12,
            )
            round_box(
                "Parcel patch",
                hand,
                "porcelain",
                (-0.423, 0.874, 0.244),
                (0.116, 0.099, 0.025),
                0.012,
                -12,
            )
            round_box(
                "Parcel stamp",
                hand,
                "ocean",
                (-0.422, 0.88, 0.259),
                (0.071, 0.025, 0.014),
                0.007,
                -12,
            )
        else:
            for dx in (-0.067, -0.021, 0.024, 0.066):
                ellipse(
                    "Finger",
                    "RightFingers",
                    "carbon",
                    (0.396 + dx, 0.814, 0.103),
                    (0.058, 0.129, 0.118),
                )
                ellipse(
                    "Fingertip",
                    "RightFingerTips",
                    "carbon",
                    (0.396 + dx, 0.782, 0.123),
                    (0.057, 0.074, 0.089),
                )
        x = 0.173 * side
        round_box(
            "Rubber sole",
            base_shoe,
            "porcelain",
            (x, 0.061, 0.055),
            (0.260, 0.118, 0.401),
            0.046,
        )
        round_box(
            "High top",
            base_shoe,
            "orange",
            (x, 0.161, 0.042),
            (0.254, 0.205, 0.389),
            0.082,
        )
        ellipse(
            "Trainer collar",
            base_shoe,
            "ocean",
            (x, 0.261, -0.017),
            (0.216, 0.131, 0.202),
        )
        round_box(
            "Toe cap",
            base_shoe,
            "porcelain",
            (x, 0.129, 0.214),
            (0.232, 0.114, 0.082),
            0.039,
        )
        for i in range(2):
            round_box(
                "Trainer lace",
                base_shoe,
                "porcelain",
                (x, 0.266, 0.095 + 0.059 * i),
                (0.136, 0.023, 0.027),
                0.009,
            )
    outfit()
    flight_scarf()
    bpy.context.view_layer.update()
    fit(
        [key for key in pivots if key != "Head" and pivots[key][0] != "Head"],
        (0, 0, 0),
        (1.44, 0.79, 1.34),
    )
    for side, tag in ((-1, "Left"), (1, "Right")):
        fit(
            [
                tag + "Leg",
                tag + "Shin",
                tag + "Trouser",
                tag + "Foot",
                "Wear31" + tag,
                "Wear32" + tag,
                "Wear32Knee" + tag,
                "Base4" + tag,
                "Wear41" + tag,
                "Wear42" + tag,
                "Wear42Top" + tag,
            ],
            (side * 0.214, 0, 0),
            (1.21, 1, 1.19),
        )
    courier_head()
    courier_accessories()


def flight_scarf():
    group = "Base2Scarf"
    joint(group, "Body", (0, 0, 0))
    vertices, faces = [], []
    # 重ねた襟は前に少したるみ、左肩の後ろでひとつに絞る。
    for j in range(13):
        u = j / 12
        for k in range(56):
            a = math.tau * k / 56
            fold = math.sin(13 * u + 1.9 * math.sin(a)) * 0.005
            r = 0.126 + 0.017 * math.sin(math.pi * u) + fold
            vertices.append(
                (
                    r * math.sin(a),
                    1.468
                    + 0.112 * u
                    - 0.052 * max(0, math.cos(a)) ** 3 * (1 - u)
                    + 0.019 * math.sin(a + u),
                    (0.016 + r * 0.88) * math.cos(a),
                )
            )
            if j > 0:
                i = (j - 1) * 56 + k
                n = (j - 1) * 56 + (k + 1) % 56
                faces.append((i, n, n + 56, i + 56))
    item = mesh("Wind collar", group, "orange", vertices, faces, True)
    item.modifiers.new("Folded cuff", "SOLIDIFY").thickness = 0.004
    for tip in range(2):
        vertices, faces = [], []
        for k in range(37):
            t = k / 36
            for j in range(8):
                v = j / 7 - 0.5
                u = t * (1 + 0.115 * v)
                roll = math.sin(u * 5.5 + tip) * 0.81
                w = (0.085 + 0.117 * math.sin(u * 2.26)) * (1 - 0.22 * tip)
                x = (
                    0.084
                    + u * (0.439 - tip * 0.183)
                    + 0.035 * math.sin(u * 7)
                    + w * v * math.sin(roll)
                )
                y = (
                    1.532
                    + 0.065 * math.sin(u * 4.8)
                    - 0.072 * u
                    - tip * 0.126 * u
                    + w * v * math.cos(roll)
                    + math.sin(11 * v + 5 * t) * 0.011
                )
                z = -0.083 - u * (0.642 - 0.11 * tip)
                vertices.append((x, y, z))
                if j * k:
                    i = len(vertices) - 1
                    faces.append((i - 9, i - 1, i, i - 8))
        item = mesh("Pilot streamer", group, "orange", vertices, faces, True)
        item.modifiers.new("Woven edge", "SOLIDIFY").thickness = 0.003


def cloth_front(cloth, point, lift):
    x, y = point
    # 布の曲面に沿わせて、ステッチやテープが浮く隙間をなくす。
    hit, position, _, _ = cloth.ray_cast(blender((x, y, 1)), blender((0, 0, -1)))
    assert hit, (cloth.name, point)
    return x, y, -position.y + lift


def cloth_binding(name, group, mat, cloth, edges, lift, thickness):
    points = [cloth_front(cloth, point, lift) for edge in edges for point in edge]
    faces = [(i, i + 1, i + 3, i + 2) for i in range(0, len(points) - 2, 2)]
    (ax, ay), (bx, by) = edges[0]
    cx, cy = edges[1][0]
    if (bx - ax) * (cy - ay) < (by - ay) * (cx - ax):
        faces = [tuple(reversed(face)) for face in faces]
    obj = mesh(name, group, mat, points, faces, True)
    binding = obj.modifiers.new("Folded binding edge", "SOLIDIFY")
    binding.thickness = thickness


def outfit():
    for slot, parent, point in [
        (0, "Head", pivots["Head"][1]),
        (1, "Head", pivots["Head"][1]),
        (2, "Body", (0, 0, 0)),
        (5, "Body", (0, 0, 0)),
    ]:
        for option in (1, 2):
            joint(f"Wear{slot}{option}", parent, point)
    jacket = shell(
        "Textile jacket",
        "Wear21",
        "carbon",
        (0, 1.24, -0.005),
        [
            (-0.277, 0.164, 0.155, 0),
            (-0.243, 0.207, 0.178, 0),
            (-0.185, 0.214, 0.183, 0.005),
            (-0.157, 0.225, 0.184, 0.009),
            (-0.082, 0.239, 0.2, 0.014),
            (0.053, 0.288, 0.211, 0.011),
            (0.133, 0.307, 0.207, 0.003),
            (0.193, 0.288, 0.185, -0.008),
            (0.246, 0.214, 0.153, -0.017),
            (0.268, 0.133, 0.117, 0.007),
        ],
        0.72,
    )
    shell(
        "Jacket waistband",
        "Wear21",
        "black",
        (0, 0.978, -0.005),
        [
            (-0.027, 0.161, 0.142, 0),
            (-0.021, 0.187, 0.163, 0),
            (-0.009, 0.192, 0.165, 0),
            (0.016, 0.213, 0.178, 0.002),
            (0.024, 0.211, 0.179, 0.002),
            (0.032, 0.205, 0.173, 0),
        ],
        0.73,
    )
    shell(
        "Jacket collar",
        "Wear21",
        "black",
        (0, 1.483, -0.002),
        [
            (-0.021, 0.235, 0.147, -0.016),
            (0.012, 0.179, 0.135, -0.001),
            (0.043, 0.145, 0.121, -0.006),
            (0.059, 0.135, 0.111, -0.007),
        ],
        0.84,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        arm = tag + "Arm"
        sleeve = "Wear21" + tag
        joint(sleeve, arm, pivots[arm][1])
        shell(
            "Jacket sleeve",
            sleeve,
            "carbon",
            (0.312 * side, 1.209, 0.011),
            [
                (-0.07, 0.070, 0.076, 0.002),
                (-0.045, 0.087, 0.088, 0.002),
                (-0.002, 0.093, 0.088, -0.001),
                (0.042, 0.101, 0.093, -0.006),
                (0.097, 0.093, 0.096, -0.014),
                (0.151, 0.078, 0.098, -0.018),
                (0.207, 0.046, 0.071, -0.024),
            ],
            0.87,
            24,
        )
        shell(
            "Jacket sleeve cuff",
            sleeve,
            "black",
            (0.323 * side, 1.155, 0.013),
            [
                (-0.025, 0.067, 0.072, 0),
                (-0.018, 0.079, 0.082, 0),
                (0.012, 0.087, 0.092, -0.002),
                (0.022, 0.082, 0.085, -0.002),
            ],
            0.84,
            24,
        )
        tape = [
            (0.026, 1.389, 1.334),
            (0.066, 1.390, 1.335),
            (0.106, 1.394, 1.339),
            (0.146, 1.400, 1.345),
            (0.186, 1.409, 1.354),
            (0.225, 1.422, 1.370),
            (0.256, 1.440, 1.393),
        ]
        cloth_binding(
            "Jacket shoulder tape",
            "Wear21",
            "orange",
            jacket,
            [((x * side, top), (x * side, bottom)) for x, top, bottom in tape],
            0.008,
            0.012,
        )
        for (x, _, y), (next_x, _, next_y) in zip(tape, tape[1:]):
            start = ((x * 0.9 + next_x * 0.1) * side, y * 0.9 + next_y * 0.1 + 0.010)
            end = ((x * 0.1 + next_x * 0.9) * side, y * 0.1 + next_y * 0.9 + 0.010)
            rod(
                "Jacket tape stitching",
                "Wear21",
                "porcelain",
                cloth_front(jacket, start, 0.010),
                cloth_front(jacket, end, 0.010),
                0.0038,
                sides=6,
            )
        cloth_binding(
            "Jacket pocket welt",
            "Wear21",
            "black",
            jacket,
            [
                ((0.092 * side, 1.103), (0.104 * side, 1.079)),
                ((0.110 * side, 1.133), (0.127 * side, 1.116)),
                ((0.135 * side, 1.165), (0.152 * side, 1.148)),
                ((0.161 * side, 1.186), (0.176 * side, 1.168)),
            ],
            0.012,
            0.020,
        )
        rod(
            "Jacket pocket bartack",
            "Wear21",
            "porcelain",
            cloth_front(jacket, (0.164 * side, 1.177), 0.014),
            cloth_front(jacket, (0.173 * side, 1.170), 0.014),
            0.0034,
            sides=6,
        )
    shell(
        "Protector crash belt",
        "Wear22",
        "carbon",
        (0, 1.003, 0),
        [
            (-0.040, 0.168, 0.116, 0),
            (-0.034, 0.184, 0.134, 0.002),
            (-0.017, 0.189, 0.141, 0.003),
            (0.016, 0.186, 0.141, 0.004),
            (0.029, 0.178, 0.133, 0.003),
        ],
        0.68,
    )
    panel(
        "Protector mechanical buckle",
        "Wear22",
        "aluminum",
        [
            (-0.064, 0.997, 0.143),
            (-0.050, 0.975, 0.146),
            (0.050, 0.975, 0.146),
            (0.064, 0.997, 0.143),
            (0.046, 1.020, 0.147),
            (-0.046, 1.020, 0.147),
        ],
        0.017,
        0.005,
    )
    panel(
        "Protector buckle release",
        "Wear22",
        "orange",
        [
            (-0.034, 0.993, 0.150),
            (0.034, 0.993, 0.150),
            (0.028, 1.007, 0.150),
            (-0.028, 1.007, 0.150),
        ],
        0.010,
        0.003,
    )
    for side in (-1, 1):
        for name, mat, outline, depth in (
            (
                "Protector impact isolator",
                "black",
                [
                    (0.019, 1.468, 0.160),
                    (0.113, 1.453, 0.167),
                    (0.224, 1.415, 0.135),
                    (0.251, 1.350, 0.122),
                    (0.186, 1.255, 0.174),
                    (0.118, 1.198, 0.174),
                    (0.039, 1.242, 0.186),
                ],
                0.034,
            ),
            (
                "Protector floating chest plate",
                "porcelain",
                [
                    (0.028, 1.444, 0.183),
                    (0.112, 1.436, 0.188),
                    (0.210, 1.401, 0.161),
                    (0.228, 1.366, 0.152),
                    (0.182, 1.316, 0.178),
                    (0.091, 1.279, 0.205),
                    (0.045, 1.297, 0.205),
                ],
                0.028,
            ),
            (
                "Protector lower chest plate",
                "aluminum",
                [
                    (0.049, 1.285, 0.199),
                    (0.093, 1.269, 0.200),
                    (0.177, 1.303, 0.169),
                    (0.148, 1.241, 0.175),
                    (0.112, 1.219, 0.183),
                    (0.056, 1.246, 0.193),
                ],
                0.027,
            ),
            (
                "Protector guidance stripe",
                "orange",
                [
                    (0.041, 1.425, 0.194),
                    (0.111, 1.411, 0.196),
                    (0.149, 1.411, 0.187),
                    (0.163, 1.396, 0.186),
                    (0.103, 1.396, 0.199),
                    (0.044, 1.411, 0.199),
                ],
                0.012,
            ),
        ):
            face = panel(name, "Wear22", mat, mirrored(outline, side), depth, 0.005)
            face.modifiers[0].segments = 2
        for y, x, z in (
            (1.075, 0.130, 0.146),
            (1.120, 0.142, 0.153),
            (1.163, 0.154, 0.160),
        ):
            panel(
                "Protector articulated rib",
                "Wear22",
                "carbon",
                mirrored(
                    [
                        (0.034, y - 0.012, z + 0.021),
                        (0.071, y - 0.026, z + 0.021),
                        (x, y - 0.008, z - 0.012),
                        (x + 0.010, y + 0.017, z - 0.011),
                        (0.077, y + 0.001, z + 0.023),
                        (0.035, y + 0.014, z + 0.020),
                    ],
                    side,
                ),
                0.025,
                0.004,
            )
        for x in (0.090, 0.113, 0.136):
            round_box(
                "Protector belt compression slot",
                "Wear22",
                "black",
                (x * side, 0.999, 0.145 - 0.06 * x),
                (0.009, 0.023, 0.008),
                0.002,
                -15 * side,
            )
        for mat, radius, front in (
            ("black", 0.010, 0.212),
            ("aluminum", 0.0055, 0.215),
        ):
            rod(
                "Protector captive fastener",
                "Wear22",
                mat,
                (0.089 * side, 1.331, 0.190),
                (0.089 * side, 1.331, front),
                radius,
                sides=8,
            )

    patch = [
        (-0.175, 1.302),
        (-0.149, 1.287),
        (-0.126, 1.288),
        (-0.103, 1.301),
        (-0.105, 1.271),
        (-0.115, 1.253),
        (-0.138, 1.244),
        (-0.162, 1.254),
        (-0.173, 1.273),
    ]
    panel(
        "Jacket fox patch",
        "Wear21",
        "porcelain",
        [cloth_front(jacket, point, 0.009) for point in patch],
        0.018,
        0.004,
    )
    patch_inset = [(-0.157, 1.274), (-0.138, 1.282), (-0.118, 1.274), (-0.138, 1.254)]
    panel(
        "Jacket fox patch inset",
        "Wear21",
        "carbon",
        [cloth_front(jacket, point, 0.012) for point in patch_inset],
        0.010,
        0.002,
    )
    zipper_heights = (1.001, 1.055, 1.085, 1.158, 1.293, 1.373, 1.433, 1.475)
    for low, high in zip(zipper_heights, zipper_heights[1:]):
        start = cloth_front(jacket, (0, low), 0.007)
        end = cloth_front(jacket, (0, high), 0.007)
        rod("Jacket zipper tape", "Wear21", "black", start, end, 0.013, sides=8)
        rod(
            "Jacket zipper track",
            "Wear21",
            "aluminum",
            (0, start[1], start[2] + 0.011),
            (0, end[1], end[2] + 0.011),
            0.0045,
            sides=8,
        )
    round_box(
        "Jacket zipper pull",
        "Wear21",
        "aluminum",
        cloth_front(jacket, (0.006, 1.388), 0.023),
        (0.027, 0.053, 0.017),
        0.007,
        -12,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        hip = (0.132 * side, 0.92, 0.005)
        knee = (0.166 * side, 0.535, 0.034)
        ankle = (0.173 * side, 0.175, -0.025)
        joint("Wear31" + tag, tag + "Leg", hip)
        joint("Wear32" + tag, tag + "Leg", hip)
        joint("Wear32Knee" + tag, tag + "Shin", knee)
        joint("Wear41" + tag, tag + "Foot", ankle)
        joint("Wear42" + tag, tag + "Foot", ankle)
        joint("Wear42Top" + tag, tag + "Shin", knee)
        short_leg = "Wear31" + tag
        shorts = shell(
            "Running shorts",
            short_leg,
            "carbon",
            (0.146 * side, 0.788, 0.002),
            [
                (-0.092, 0.104, 0.111, 0.012),
                (-0.078, 0.117, 0.119, 0.012),
                (-0.059, 0.129, 0.126, 0.015),
                (-0.032, 0.125, 0.122, 0.011),
                (-0.004, 0.125, 0.129, 0.009),
                (0.038, 0.135, 0.133, 0.005),
                (0.082, 0.130, 0.125, -0.006),
                (0.104, 0.122, 0.123, -0.004),
                (0.125, 0.116, 0.123, -0.002),
                (0.151, 0.103, 0.118, -0.001),
                (0.164, 0.089, 0.107, -0.003),
            ],
            0.76,
        )
        shell(
            "Shorts bound hem",
            short_leg,
            "carbon",
            (0.146 * side, 0.702, 0.014),
            [
                (-0.010, 0.103, 0.111, 0),
                (-0.005, 0.112, 0.117, 0),
                (0.006, 0.123, 0.125, 0.001),
                (0.014, 0.125, 0.127, 0.002),
                (0.021, 0.124, 0.128, 0.002),
                (0.027, 0.119, 0.123, 0.003),
            ],
            0.76,
        )
        facing = [
            (0.233, 0.725, 0.254),
            (0.236, 0.755, 0.259),
            (0.239, 0.785, 0.263),
            (0.245, 0.819, 0.270),
            (0.250, 0.847, 0.273),
            (0.249, 0.874, 0.268),
        ]
        cloth_binding(
            "Shorts side facing",
            short_leg,
            "orange",
            shorts,
            [
                ((inside * side, y), (outside * side, y))
                for inside, y, outside in facing
            ],
            0.007,
            0.012,
        )
        cloth_binding(
            "Shorts contrast piping",
            short_leg,
            "porcelain",
            shorts,
            [((x * side, y), ((x + 0.007) * side, y)) for x, y, _ in facing],
            0.009,
            0.011,
        )
        cloth_binding(
            "Shorts pocket opening",
            short_leg,
            "carbon",
            shorts,
            [
                ((0.192 * side, 0.831), (0.193 * side, 0.819)),
                ((0.213 * side, 0.857), (0.219 * side, 0.845)),
                ((0.234 * side, 0.878), (0.240 * side, 0.867)),
            ],
            0.006,
            0.011,
        )
        cargo = "Wear32" + tag
        cargo_cuff = "Wear32Knee" + tag
        cargo_twill = shell(
            "Cargo compression twill",
            cargo,
            "carbon",
            (0.150 * side, 0.756, 0),
            [
                (-0.185, 0.059, 0.073, 0.024),
                (-0.163, 0.083, 0.097, 0.026),
                (-0.109, 0.087, 0.103, 0.020),
                (-0.036, 0.093, 0.111, 0.014),
                (0.038, 0.104, 0.111, 0.008),
                (0.109, 0.106, 0.110, 0.002),
                (0.146, 0.090, 0.093, 0),
            ],
            0.73,
        )
        cloth_binding(
            "Cargo abrasion facing",
            cargo,
            "black",
            cargo_twill,
            [
                ((0.163 * side, 0.639), (0.194 * side, 0.642)),
                ((0.140 * side, 0.671), (0.211 * side, 0.675)),
                ((0.132 * side, 0.760), (0.236 * side, 0.780)),
                ((0.150 * side, 0.828), (0.237 * side, 0.844)),
                ((0.176 * side, 0.867), (0.223 * side, 0.881)),
            ],
            0.008,
            0.011,
        )
        cloth_binding(
            "Cargo welded pocket",
            cargo,
            "carbon",
            cargo_twill,
            [
                ((0.162 * side, 0.674), (0.224 * side, 0.681)),
                ((0.151 * side, 0.700), (0.235 * side, 0.709)),
                ((0.149 * side, 0.761), (0.239 * side, 0.780)),
                ((0.163 * side, 0.794), (0.240 * side, 0.815)),
            ],
            0.017,
            0.014,
        )
        cloth_binding(
            "Cargo pocket closure",
            cargo,
            "orange",
            cargo_twill,
            [
                ((0.157 * side, 0.791), (0.164 * side, 0.805)),
                ((0.199 * side, 0.800), (0.204 * side, 0.812)),
                ((0.234 * side, 0.811), (0.239 * side, 0.821)),
            ],
            0.020,
            0.010,
        )
        for x in (0.175, 0.203):
            rod(
                "Cargo pocket reinforcement bar",
                cargo,
                "aluminum",
                cloth_front(cargo_twill, (x * side, 0.699), 0.020),
                cloth_front(cargo_twill, ((x + 0.014) * side, 0.713), 0.020),
                0.0033,
                sides=6,
            )
        round_box(
            "Cargo waist strap adjuster",
            cargo,
            "aluminum",
            cloth_front(cargo_twill, (0.185 * side, 0.867), 0.017),
            (0.043, 0.021, 0.015),
            0.003,
            16 * side,
        )
        shin_twill = shell(
            "Cargo shin reinforcement",
            cargo_cuff,
            "carbon",
            (0.172 * side, 0.358, 0),
            [
                (-0.152, 0.061, 0.072, -0.022),
                (-0.103, 0.072, 0.081, -0.011),
                (-0.020, 0.082, 0.093, 0.013),
                (0.036, 0.089, 0.100, 0.019),
                (0.091, 0.083, 0.100, 0.026),
                (0.129, 0.074, 0.093, 0.031),
                (0.176, 0.075, 0.077, 0.027),
            ],
            0.70,
        )
        cloth_binding(
            "Cargo molded shin panel",
            cargo_cuff,
            "black",
            shin_twill,
            [
                ((0.152 * side, 0.311), (0.180 * side, 0.293)),
                ((0.125 * side, 0.371), (0.213 * side, 0.344)),
                ((0.126 * side, 0.433), (0.226 * side, 0.406)),
                ((0.147 * side, 0.458), (0.213 * side, 0.459)),
                ((0.164 * side, 0.467), (0.194 * side, 0.471)),
            ],
            0.010,
            0.014,
        )
        cloth_binding(
            "Cargo shin relief stripe",
            cargo_cuff,
            "orange",
            shin_twill,
            [
                ((0.194 * side, 0.375), (0.203 * side, 0.364)),
                ((0.204 * side, 0.413), (0.216 * side, 0.408)),
                ((0.194 * side, 0.445), (0.204 * side, 0.444)),
            ],
            0.014,
            0.006,
        )
        x = 0.173 * side
        trainer = "Wear41" + tag
        shell(
            "Trainer rubber outsole",
            trainer,
            "carbon",
            (x, 0, 0.071),
            [
                (0.004, 0.098, 0.167, -0.005),
                (0.008, 0.109, 0.180, -0.002),
                (0.018, 0.116, 0.187, 0),
                (0.026, 0.117, 0.189, 0),
                (0.031, 0.114, 0.185, 0),
            ],
            0.64,
        )
        shell(
            "Trainer foam wall",
            trainer,
            "porcelain",
            (x, 0, 0.071),
            [
                (0.027, 0.115, 0.186, 0),
                (0.040, 0.118, 0.190, 0.002),
                (0.057, 0.116, 0.187, 0.004),
                (0.072, 0.110, 0.179, 0.004),
                (0.081, 0.103, 0.170, 0.003),
            ],
            0.64,
        )
        vamp = shell(
            "Trainer vamp",
            trainer,
            "porcelain",
            (x, 0.088, 0.072),
            [
                (-0.021, 0.108, 0.176, 0),
                (-0.002, 0.109, 0.176, 0.003),
                (0.022, 0.104, 0.158, -0.005),
                (0.048, 0.086, 0.120, -0.027),
                (0.074, 0.068, 0.082, -0.062),
                (0.089, 0.064, 0.071, -0.077),
            ],
            0.69,
        )
        cloth_binding(
            "Trainer stitched toe cap",
            trainer,
            "porcelain",
            vamp,
            [
                ((x + dx, height + 0.009), (x + dx, height))
                for dx, height in [
                    (-0.090, 0.093),
                    (-0.067, 0.105),
                    (-0.034, 0.111),
                    (0, 0.113),
                    (0.034, 0.111),
                    (0.067, 0.105),
                    (0.090, 0.093),
                ]
            ],
            0.006,
            0.013,
        )
        tongue = mesh(
            "Trainer textile tongue",
            trainer,
            "carbon",
            [
                (x - 0.042, 0.182, 0.023),
                (x + 0.042, 0.182, 0.023),
                (x + 0.051, 0.168, 0.087),
                (x + 0.044, 0.142, 0.146),
                (x - 0.044, 0.142, 0.146),
                (x - 0.051, 0.168, 0.087),
            ],
            [(3, 2, 5, 4), (2, 1, 0, 5)],
            True,
        )
        tongue.modifiers.new("Padded tongue thickness", "SOLIDIFY").thickness = 0.012
        for i, (z, y) in enumerate(((0.050, 0.180), (0.087, 0.173), (0.122, 0.157))):
            direction = (-1) ** i
            rod(
                "Trainer lacing",
                trainer,
                "porcelain",
                (x - 0.044, y + 0.004 * direction, z - 0.009 * direction),
                (x + 0.044, y - 0.004 * direction, z + 0.009 * direction),
                0.008,
                sides=8,
            )
        # かかと当ての厚さを革の曲面から一定に保つ。
        heel_rows = [
            (0.081, 0.074),
            (0.092, 0.085),
            (0.104, 0.082),
            (0.122, 0.068),
            (0.142, 0.049),
            (0.157, 0.032),
        ]
        columns = 13
        vertices = []
        for height, half_width in heel_rows:
            for column in range(columns):
                across = x + half_width * (2 * column / (columns - 1) - 1)
                hit, position, _, _ = vamp.ray_cast(
                    blender((across, height, -1)), blender((0, 0, 1))
                )
                assert hit, (vamp.name, across, height)
                vertices.append((across, height, -position.y - 0.004))
        faces = [
            (i, i + columns, i + columns + 1, i + 1)
            for row in range(len(heel_rows) - 1)
            for i in range(row * columns, (row + 1) * columns - 1)
        ]
        heel = mesh(
            "Trainer molded heel counter", trainer, "orange", vertices, faces, True
        )
        heel.modifiers.new(
            "Trainer heel counter thickness", "SOLIDIFY"
        ).thickness = 0.006
        round_box(
            "Trainer heel pull",
            trainer,
            "carbon",
            (x, 0.163, -0.076),
            (0.037, 0.039, 0.020),
            0.007,
        )
        # パネルを外側の曲面に沿わせる。
        facing = [
            (0.058, 0.081, 0.103),
            (0.015, 0.082, 0.117),
            (-0.023, 0.085, 0.127),
            (-0.055, 0.089, 0.128),
            (-0.070, 0.101, 0.115),
        ]
        rows = [
            tuple(a + (b - a) * step / 3 for a, b in zip(start, end))
            for start, end in zip(facing, facing[1:])
            for step in range(3)
        ] + [facing[-1]]
        columns = 5
        vertices = []
        for z, bottom, top in rows:
            for column in range(columns):
                height = bottom + (top - bottom) * column / (columns - 1)
                hit, position, _, _ = vamp.ray_cast(
                    blender((x + side, height, z)), blender((-side, 0, 0))
                )
                assert hit, (vamp.name, height, z)
                vertices.append((position.x + 0.006 * side, height, z))
        faces = [
            (i, i + columns, i + columns + 1, i + 1)
            for row in range(len(rows) - 1)
            for i in range(row * columns, (row + 1) * columns - 1)
        ]
        if side < 0:
            faces = [tuple(reversed(face)) for face in faces]
        facing_mesh = mesh(
            "Trainer side facing", trainer, "stone", vertices, faces, True
        )
        facing_mesh.modifiers.new(
            "Trainer facing thickness", "SOLIDIFY"
        ).thickness = 0.007

        boot = "Wear42" + tag
        boot_cuff = "Wear42Top" + tag
        shell(
            "Boot rubber welt",
            boot,
            "carbon",
            (x, 0, 0.050),
            [
                (0.013, 0.108, 0.162, 0),
                (0.027, 0.122, 0.179, 0),
                (0.052, 0.120, 0.180, 0.003),
                (0.062, 0.112, 0.174, 0.004),
            ],
            0.58,
            24,
        )
        for z, width, depth in [
            (-0.085, 0.186, 0.062),
            (-0.017, 0.229, 0.043),
            (0.050, 0.212, 0.042),
            (0.119, 0.233, 0.046),
            (0.182, 0.205, 0.048),
        ]:
            shell(
                "Boot tread lug",
                boot,
                "carbon",
                (x, 0, z),
                [
                    (0.002, width * 0.43, depth * 0.37, 0),
                    (0.010, width / 2, depth / 2, 0),
                    (0.030, width * 0.49, depth * 0.46, 0),
                ],
                0.42,
                12,
            )
        shell(
            "Boot upper",
            boot,
            "carbon",
            (x, 0, 0.048),
            [
                (0.050, 0.112, 0.171, 0.006),
                (0.075, 0.117, 0.175, 0.005),
                (0.112, 0.110, 0.162, 0.005),
                (0.143, 0.104, 0.129, -0.021),
                (0.178, 0.093, 0.088, -0.058),
                (0.196, 0.087, 0.083, -0.064),
            ],
            0.65,
            24,
        )
        shell(
            "Boot molded toe guard",
            boot,
            "aluminum",
            (x, 0, 0.155),
            [
                (0.056, 0.108, 0.068, 0.004),
                (0.074, 0.115, 0.072, 0.005),
                (0.101, 0.109, 0.072, 0.002),
                (0.124, 0.098, 0.062, -0.008),
                (0.135, 0.080, 0.050, -0.021),
            ],
            0.66,
            24,
        )
        shell(
            "Boot padded ankle cuff",
            boot_cuff,
            "carbon",
            (x, 0.213, -0.026),
            [
                (-0.071, 0.092, 0.100, 0.007),
                (-0.043, 0.102, 0.109, 0.005),
                (0.015, 0.111, 0.109, 0.007),
                (0.070, 0.116, 0.120, 0.012),
                (0.095, 0.116, 0.119, 0.014),
                (0.106, 0.103, 0.111, 0.016),
            ],
            0.75,
            24,
        )
        shell(
            "Boot tension strap",
            boot_cuff,
            "orange",
            (x, 0.229, -0.021),
            [
                (-0.020, 0.108, 0.109, 0),
                (-0.014, 0.116, 0.116, 0),
                (0.014, 0.119, 0.113, 0.001),
                (0.019, 0.112, 0.108, 0.001),
            ],
            0.75,
            24,
        )
        round_box(
            "Boot buckle frame",
            boot_cuff,
            "aluminum",
            (x + 0.062 * side, 0.232, 0.092),
            (0.067, 0.056, 0.026),
            0.010,
        )
        round_box(
            "Boot buckle recess",
            boot_cuff,
            "carbon",
            (x + 0.062 * side, 0.232, 0.106),
            (0.044, 0.033, 0.008),
            0.004,
        )
        round_box(
            "Boot buckle roller",
            boot_cuff,
            "orange",
            (x + 0.065 * side, 0.232, 0.112),
            (0.053, 0.012, 0.013),
            0.005,
        )

    pack = shell(
        "Backpack sewn body",
        "Wear51",
        "carbon",
        (0, 1.289, -0.209),
        [
            (-0.200, 0.087, 0.046, -0.019),
            (-0.181, 0.141, 0.082, -0.022),
            (-0.143, 0.178, 0.114, -0.015),
            (-0.073, 0.189, 0.124, -0.010),
            (0.047, 0.191, 0.118, -0.005),
            (0.114, 0.181, 0.105, -0.004),
            (0.165, 0.154, 0.085, -0.004),
            (0.197, 0.108, 0.060, 0.004),
            (0.208, 0.061, 0.034, 0.008),
        ],
        0.82,
    )
    pocket = shell(
        "Backpack rounded pocket",
        "Wear51",
        "orange",
        (0, 1.245, -0.325),
        [
            (-0.124, 0.060, 0.023, 0),
            (-0.108, 0.108, 0.041, 0),
            (-0.078, 0.136, 0.056, -0.002),
            (-0.016, 0.143, 0.064, -0.006),
            (0.046, 0.130, 0.059, -0.002),
            (0.081, 0.103, 0.043, 0.005),
            (0.104, 0.060, 0.024, 0.014),
        ],
        0.84,
    )
    # 背面の縫い目とジップを布の曲面に沿わせる。
    for cloth, name, tape, path, radius in [
        (
            pack,
            "Backpack crown seam",
            "stone",
            [
                (-0.160, 1.299),
                (-0.157, 1.373),
                (-0.123, 1.426),
                (-0.067, 1.454),
                (0, 1.460),
                (0.067, 1.454),
                (0.123, 1.426),
                (0.157, 1.373),
                (0.160, 1.299),
            ],
            0.006,
        ),
        (
            pocket,
            "Backpack pocket zip",
            "carbon",
            [
                (-0.107, 1.273),
                (-0.085, 1.292),
                (-0.046, 1.304),
                (0, 1.307),
                (0.046, 1.304),
                (0.085, 1.292),
                (0.107, 1.273),
            ],
            0.008,
        ),
    ]:
        points = []
        for x, y in path:
            hit, position, _, _ = cloth.ray_cast(
                blender((x, y, -1)), blender((0, 0, 1))
            )
            assert hit, (cloth.name, x, y)
            points.append((x, y, -position.y - 0.001))
        dragon_sweep(
            name,
            "Wear51",
            tape,
            [(point, radius, radius * 0.82) for point in points],
            sides=8,
        )
    for name, mat, outline, faces in [
        (
            "Backpack zipper pull",
            "aluminum",
            [(0.069, 1.256), (0.082, 1.253), (0.092, 1.281), (0.080, 1.285)],
            [(3, 2, 1, 0)],
        ),
        (
            "Backpack stitched emblem",
            "porcelain",
            [
                (-0.031, 1.224),
                (-0.009, 1.241),
                (0.026, 1.241),
                (0.008, 1.211),
                (0, 1.222),
            ],
            [(0, 1, 4), (4, 1, 2), (4, 2, 3)],
        ),
    ]:
        vertices = []
        for x, y in outline:
            hit, position, _, _ = pocket.ray_cast(
                blender((x, y, -1)), blender((0, 0, 1))
            )
            assert hit, (pocket.name, x, y)
            vertices.append((x, y, -position.y - 0.003))
        trim = mesh(name, "Wear51", mat, vertices, faces, False)
        trim.modifiers.new("Pocket trim thickness", "SOLIDIFY").thickness = 0.006
    handle = [
        (-0.064, 1.458, -0.240),
        (-0.058, 1.491, -0.240),
        (-0.050, 1.506, -0.240),
        (-0.035, 1.515, -0.239),
        (-0.018, 1.519, -0.239),
        (0.018, 1.519, -0.239),
        (0.035, 1.515, -0.239),
        (0.050, 1.506, -0.240),
        (0.058, 1.491, -0.240),
        (0.064, 1.458, -0.240),
    ]
    dragon_sweep(
        "Backpack carrying loop",
        "Wear51",
        "carbon",
        [(point, 0.010, 0.014) for point in handle],
        sides=8,
    )

    shell(
        "Booster harness pad",
        "Wear52",
        "carbon",
        (0, 1.295, -0.188),
        [
            (-0.186, 0.085, 0.046, 0),
            (-0.159, 0.141, 0.068, 0),
            (-0.071, 0.176, 0.077, 0),
            (0.056, 0.185, 0.078, 0.002),
            (0.145, 0.151, 0.061, 0.002),
            (0.170, 0.111, 0.041, 0.004),
        ],
        0.83,
    )
    bridge = shell(
        "Booster curved nacelle bridge",
        "Wear52",
        "porcelain",
        (0, 1.31, -0.254),
        [
            (-0.170, 0.045, 0.035, 0),
            (-0.141, 0.101, 0.062, -0.005),
            (-0.066, 0.131, 0.076, -0.007),
            (0.048, 0.131, 0.078, -0.012),
            (0.121, 0.102, 0.060, -0.008),
            (0.159, 0.059, 0.035, -0.004),
        ],
        0.87,
    )

    # 背面から外装に投影し、中央の計器が丸いケースから浮かないようにする。
    def rear_insert(name, mat, outline, lift, thickness):
        vertices = []
        for x, y in outline:
            hit, location, _, _ = bridge.ray_cast(
                blender((x, y, -1)), blender((0, 0, 1))
            )
            assert hit, (name, x, y)
            vertices.append((x, y, -location.y - lift))
        # 正面から見て時計回りに列挙し、裏側（-Z）に面を向ける。
        obj = mesh(name, "Wear52", mat, vertices, [tuple(range(len(vertices)))], False)
        obj.modifiers.new("Recessed trim", "SOLIDIFY").thickness = thickness

    for mat, half_width, top, bottom, lift in (
        ("aluminum", 0.054, 1.398, 1.228, 0.009),
        ("carbon", 0.048, 1.391, 1.235, 0.014),
    ):
        # 横一列ずつ投影することで広いパネルが中央でケースに埋もれない。
        rows = [
            (top, 0.61),
            (top - 0.021, 1.00),
            (1.338, 1.00),
            (1.292, 0.93),
            (bottom + 0.021, 0.83),
            (bottom, 0.40),
        ]
        for (y0, w0), (y1, w1) in zip(rows, rows[1:]):
            for a, b in ((-half_width, 0), (0, half_width)):
                rear_insert(
                    "Booster instrument spine",
                    mat,
                    [(a * w0, y0), (b * w0, y0), (b * w1, y1), (a * w1, y1)],
                    lift,
                    0.009,
                )
    for row in range(4):
        y = 1.36 - row * 0.027
        w = 0.036 - row * 0.002
        for side in (-1, 1):
            corners = [(0, y), (w, y + 0.013), (w, y + 0.002), (0, y - 0.011)]
            if side < 0:
                corners = [(-x, py) for x, py in reversed(corners)]
            rear_insert("Booster charge indicator", "blue", corners, 0.019, 0.008)
    for side in (-1, 1):
        for group, width in [("Wear51", 0.035), ("Wear52", 0.046)]:
            strap = [
                (0.120, 1.435, -0.237, 0.032),
                (0.150, 1.483, -0.156, width),
                (0.165, 1.499, -0.088, width),
                (0.164, 1.497, 0.003, width),
                (0.171, 1.485, 0.096, width),
                (0.183, 1.442, 0.155, width),
                (0.189, 1.370, 0.182, width),
                (0.177, 1.293, 0.177, width * 0.8),
                (0.155, 1.207, 0.157, width * 0.7),
                (0.133, 1.161, 0.115, width * 0.7),
                (0.127, 1.125, 0.015, width * 0.7),
                (0.137, 1.122, -0.121, width * 0.7),
                (0.140, 1.159, -0.207, width * 0.7),
            ]
            vertices = [
                ((x + edge * span / 2) * side, y, z)
                for x, y, z, span in strap
                for edge in (-1, 1)
            ]
            faces = [(i, i + 1, i + 3, i + 2) for i in range(0, len(vertices) - 2, 2)]
            if side > 0:
                faces = [tuple(reversed(face)) for face in faces]
            belt = mesh(
                "Padded shoulder webbing", group, "carbon", vertices, faces, True
            )
            layer = belt.modifiers.new("Woven shoulder strap thickness", "SOLIDIFY")
            layer.thickness = 0.012
            layer.offset = 0
            round_box(
                "Shoulder strap adjuster",
                group,
                "stone",
                (0.181 * side, 1.330, 0.184),
                (width * 1.28, 0.030, 0.021),
                0.006,
            )

        fan_x = 0.165 * side
        shell(
            "Booster rounded fan housing",
            "Wear52",
            "orange",
            (fan_x, 1.289, -0.248),
            [
                (-0.172, 0.045, 0.043, -0.004),
                (-0.145, 0.066, 0.059, -0.009),
                (-0.078, 0.080, 0.078, -0.016),
                (0.002, 0.086, 0.087, -0.025),
                (0.063, 0.083, 0.081, -0.026),
                (0.115, 0.068, 0.062, -0.022),
                (0.144, 0.047, 0.044, -0.016),
                (0.158, 0.022, 0.025, -0.009),
            ],
            0.84,
            24,
        )
        rod(
            "Booster exhaust rim",
            "Wear52",
            "aluminum",
            (fan_x, 1.103, -0.253),
            (fan_x, 1.148, -0.253),
            0.044,
            0.062,
            sides=16,
        )
        rod(
            "Booster recessed exhaust",
            "Wear52",
            "black",
            (fan_x, 1.101, -0.253),
            (fan_x, 1.111, -0.253),
            0.034,
            sides=16,
        )
        rod(
            "Booster exhaust pilot",
            "Wear52",
            "blue",
            (fan_x, 1.100, -0.253),
            (fan_x, 1.108, -0.253),
            0.016,
            sides=12,
        )
        fan_y = 1.323
        rod(
            "Booster fan intake",
            "Wear52",
            "black",
            (fan_x, fan_y, -0.348),
            (fan_x, fan_y, -0.365),
            0.070,
            sides=24,
        )
        # 後ろからファンの羽根が見えるよう、吸気口の縁を中空にする。
        segments = 24
        rim = [
            (0.057, -0.367),
            (0.058, -0.378),
            (0.065, -0.381),
            (0.074, -0.377),
            (0.078, -0.368),
            (0.075, -0.350),
        ]
        vertices = [
            (
                fan_x + radius * math.cos(i * math.tau / segments),
                fan_y + radius * math.sin(i * math.tau / segments),
                z,
            )
            for radius, z in rim
            for i in range(segments)
        ]
        faces = [
            (a + i, a + (i + 1) % segments, b + (i + 1) % segments, b + i)
            for row in range(len(rim))
            for a, b in [(row * segments, (row + 1) % len(rim) * segments)]
            for i in range(segments)
        ]
        mesh("Booster rolled intake lip", "Wear52", "aluminum", vertices, faces, True)
        # 羽根をねじって深さを持たせ、吸気口の奥と金属の前縁を分ける。
        for blade in range(7):
            vertices = []
            for row in range(5):
                t = row / 4
                radius = 0.011 + 0.045 * t
                sweep = 0.68 * t * t
                for u in (0, 0.11, 0.56, 1):
                    angle = blade * math.tau / 7 + side * (
                        sweep + (0.53 + 0.16 * t) * u
                    )
                    z = -0.366 - 0.011 * (1 - u) - 0.002 * math.sin(math.pi * t)
                    vertices.append(
                        (
                            fan_x + radius * math.cos(angle),
                            fan_y + radius * math.sin(angle),
                            z,
                        )
                    )
            for mat, columns in (("aluminum", (0,)), ("stone", (1, 2))):
                faces = [
                    (a, a + 1, a + 5, a + 4)
                    for row in range(4)
                    for column in columns
                    for a in (4 * row + column,)
                ]
                if side < 0:
                    faces = [face[::-1] for face in faces]
                mesh("Booster swept vane", "Wear52", mat, vertices, faces, True)
        for mat, start, end, radius, tip in (
            ("carbon", -0.364, -0.380, 0.019, 0.017),
            ("aluminum", -0.380, -0.384, 0.016, 0.013),
            ("blue", -0.384, -0.385, 0.009, 0.008),
        ):
            rod(
                "Booster fan hub",
                "Wear52",
                mat,
                (fan_x, fan_y, start),
                (fan_x, fan_y, end),
                radius,
                tip,
                sides=16,
            )
        for y, z, length in [(1.214, -0.344, 0.034), (1.232, -0.352, 0.045)]:
            round_box(
                "Booster cooling vent",
                "Wear52",
                "carbon",
                (fan_x, y, z),
                (length, 0.009, 0.012),
                0.003,
                10 * side,
            )


def basalt(name, group, mat, center, size, lean=(0, 0), twist=0):
    rng = random.Random(name)
    fractured = min(size[0], size[2]) >= 0.28 and size[1] >= 0.22
    count = 7 if fractured else 6
    facets = [
        (
            math.tau * (i + 0.5) / count + rng.uniform(-0.20, 0.20),
            rng.uniform(0.85, 1.09),
            rng.uniform(-0.06, 0.06),
        )
        for i in range(count)
    ]
    fracture = rng.randrange(count)
    # 溶岩が冷えて割れた層は、全周を同じ深さでは横切らない。
    rings = [
        (-0.50, 0.64, -0.04),
        (-0.28, 0.96, 0.00),
        (0.23, 1.00, 0.00),
        (0.50, 0.61, 0.04),
    ]
    if fractured:
        rings[2:2] = [(-0.06, 1.00, -0.008), (0.00, 0.98, 0.012)]
    vertices = []
    cos_twist, sin_twist = math.cos(twist), math.sin(twist)
    for ring, (height, radius, shift) in enumerate(rings):
        for i, (angle, width, slope) in enumerate(facets):
            distance = (i - fracture) % count
            cut = 0.0
            if fractured and ring == 3:
                cut = (0.24, 0.15, 0.04, 0.0, 0.0, 0.04, 0.12)[distance]
            y = height + slope + rng.uniform(-0.034, 0.034)
            theta = angle + rng.uniform(-0.11, 0.11)
            radial = radius * width - cut + rng.uniform(-0.06, 0.06)
            x = math.cos(theta) * size[0] * radial * 0.5
            z = math.sin(theta) * size[2] * radial * 0.5
            vertices.append(
                (
                    center[0] + x * cos_twist - z * sin_twist + lean[0] * y,
                    center[1] + y * size[1],
                    center[2] + x * sin_twist + z * cos_twist + lean[1] * y + shift,
                )
            )

    faces = [tuple(range(count))]
    fault_faces = []
    for ring in range(len(rings) - 1):
        for i in range(count):
            a = ring * count + i
            b = ring * count + (i + 1) % count
            c, d = b + count, a + count
            if fractured and (ring in (1, 2, 3) or rng.random() < 0.35):
                recessed = (
                    mat == "stone"
                    and not group.endswith("Leg")
                    and ring == 2
                    and (i - fracture) % count in (0, count - 1)
                )
                surface = fault_faces if recessed else faces
                if (i + ring) % 2:
                    surface.extend(((a, d, b), (d, c, b)))
                else:
                    surface.extend(((a, d, c), (a, c, b)))
            else:
                faces.append((a, d, c, b))
    faces.append(tuple(reversed(range(len(vertices) - count, len(vertices)))))
    if fault_faces:
        mesh(name + " dark fracture", group, "slate", vertices, fault_faces, False)
    return mesh(name, group, mat, vertices, faces, False)


def basalt_plate(name, group, mat, outline, depth, bevel):
    if mat != "stone":
        obj = panel(name, group, mat, outline, depth, bevel)
        obj.modifiers[0].segments = 1
        return

    count = len(outline)
    x_center = sum(x for x, _, _ in outline) / count
    y_center = sum(y for _, y, _ in outline) / count
    z_center = sum(z for _, _, z in outline) / count
    rng = random.Random(name)
    ledge = [
        (
            x + (x_center - x) * rng.uniform(0.18, 0.36),
            y + (y_center - y) * rng.uniform(0.18, 0.36),
            0.55 * z + 0.45 * z_center + rng.uniform(0.025, 0.065),
        )
        for x, y, z in outline
    ]
    vertices = outline + ledge + [(x, y, z - depth) for x, y, z in outline]
    faces = [
        tuple(reversed(range(count, 2 * count))),
        tuple(range(2 * count, 3 * count)),
    ]
    for a in range(count):
        b = (a + 1) % count
        faces.extend(
            (
                (b, a, a + count),
                (b, a + count, b + count),
                (a, b, b + 2 * count, a + 2 * count),
            )
        )
    obj = mesh(name, group, mat, vertices, faces, False)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(obj.data)
    bm.free()


def golem():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.78, 0.05))
    basalt("Pelvic bedrock", "Body", "slate", (0, 0.91, -0.035), (0.77, 0.35, 0.55))
    basalt(
        "Broad basalt thorax", "Body", "stone", (0, 1.36, -0.060), (1.23, 0.75, 0.72)
    )
    basalt("Neck outcrop", "Body", "slate", (0, 1.68, -0.025), (0.57, 0.24, 0.46))
    basalt(
        "Cranium",
        "Head",
        "stone",
        (-0.026, 1.854, 0.066),
        (0.76, 0.44, 0.56),
        (0.09, -0.04),
        0.10,
    )
    basalt_plate(
        "Sheared brow",
        "Head",
        "stone",
        [
            (-0.36, 1.945, 0.255),
            (-0.225, 2.005, 0.315),
            (0.023, 1.978, 0.348),
            (0.212, 1.989, 0.304),
            (0.339, 1.934, 0.257),
            (0.216, 1.886, 0.325),
            (0.084, 1.879, 0.385),
            (-0.01, 1.905, 0.373),
            (-0.175, 1.884, 0.335),
            (-0.291, 1.902, 0.290),
        ],
        0.22,
        0.0,
    )
    basalt(
        "Jaw",
        "Head",
        "stone",
        (0.013, 1.720, 0.233),
        (0.49, 0.143, 0.30),
        (-0.035, 0),
        0.11,
    )

    basalt_plate(
        "Smile carved into jaw",
        "Head",
        "slate",
        [
            (-0.140, 1.749, 0.358),
            (-0.081, 1.717, 0.392),
            (0.013, 1.710, 0.396),
            (0.097, 1.721, 0.388),
            (0.143, 1.750, 0.354),
            (0.090, 1.739, 0.390),
            (0.015, 1.729, 0.400),
            (-0.083, 1.738, 0.394),
        ],
        0.039,
        0.004,
    )
    basalt(
        "Split crown",
        "Head",
        "slate",
        (-0.195, 1.977, 0.062),
        (0.32, 0.205, 0.46),
        (-0.13, -0.035),
        0.42,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        basalt_plate(
            "Recessed orbit",
            "Head",
            "slate",
            mirrored(
                [
                    (0.037, 1.867, 0.374),
                    (0.104, 1.891, 0.381),
                    (0.220, 1.885, 0.335),
                    (0.267, 1.846, 0.301),
                    (0.211, 1.788, 0.343),
                    (0.100, 1.779, 0.384),
                    (0.037, 1.814, 0.381),
                ],
                side,
            ),
            0.12,
            0.014,
        )
        basalt_plate(
            "Amber eye",
            "Head",
            "iris_amber",
            mirrored(
                [
                    (0.068, 1.836, 0.394),
                    (0.115, 1.858, 0.398),
                    (0.165, 1.856, 0.387),
                    (0.180, 1.835, 0.376),
                    (0.144, 1.812, 0.392),
                    (0.106, 1.808, 0.398),
                    (0.079, 1.821, 0.394),
                ],
                side,
            ),
            0.021,
            0.006,
        )
        basalt(
            "Cheek " + tag,
            "Head",
            "stone",
            (0.235 * side, 1.769, 0.245),
            (0.223, 0.185, 0.212),
            (0.10 * side, 0),
        )
        arm, forearm, leg, shin, foot = (
            tag + part for part in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        a = (side * 0.82 * 0.65, 1.57, -0.01)
        b = (side * (0.82 * 0.65 + 0.37 * 0.23), 1.57 - 0.37, 0.020)
        d = (side * 0.82 * 0.32, 0.82, -0.005)
        e = (side * (0.82 * 0.37 + 0.02), 0.82 * 0.57, 0.065)
        f = (side * (0.82 * 0.40 + 0.02), 0.15, -0.043)
        joint(arm, "Body", a)
        joint(forearm, arm, b)
        joint(leg, "Body", d)
        joint(shin, leg, e)
        joint(foot, shin, f)

        for name, group, mat, center, size, lean, twist in [
            (
                "Upper arm",
                arm,
                "slate",
                (0.59, 1.41, 0.02),
                (0.39, 0.40, 0.40),
                (-0.11, -0.02),
                0,
            ),
            (
                "Great shoulder slab",
                arm,
                "stone",
                (0.60, 1.62, 0.00),
                (0.55, 0.33, 0.67),
                (-0.15, -0.08),
                0.10,
            ),
            (
                "Shoulder crest",
                arm,
                "stone",
                (0.58, 1.735, -0.09),
                (0.47, 0.24, 0.56),
                (-0.12, -0.13),
                0.45,
            ),
            (
                "Vein exposed at shoulder",
                arm,
                "slate",
                (0.72, 1.717, -0.185),
                (0.30, 0.29, 0.41),
                (-0.23, -0.15),
                -0.30,
            ),
            (
                "Shoulder face of vein",
                arm,
                "stone",
                (0.77, 1.733, -0.246),
                (0.25, 0.24, 0.35),
                (0.04, -0.23),
                -0.31,
            ),
            (
                "Shoulder scarp",
                arm,
                "slate",
                (0.738, 1.55, -0.05),
                (0.31, 0.24, 0.57),
                (-0.12, 0.10),
                0.20,
            ),
            (
                "Elbow joint",
                forearm,
                "slate",
                (0.62, 1.19, 0.02),
                (0.30, 0.24, 0.29),
                (0, 0),
                0,
            ),
            (
                "Heavy forearm",
                forearm,
                "stone",
                (0.67, 1.06, 0.035),
                (0.46, 0.36, 0.42),
                (-0.10, -0.06),
                -0.16,
            ),
            (
                "Palm",
                forearm,
                "slate",
                (0.70, 0.90, 0.044),
                (0.45, 0.28, 0.39),
                (-0.06, -0.03),
                0.08,
            ),
            (
                "Folded thumb",
                forearm,
                "stone",
                (0.508, 0.92, 0.125),
                (0.17, 0.235, 0.23),
                (0.06, -0.09),
                0.25,
            ),
            (
                "Upper leg",
                leg,
                "stone",
                (0.29, 0.682, 0.025),
                (0.38, 0.405, 0.43),
                (-0.075, -0.07),
                0.12,
            ),
            (
                "Knee joint",
                shin,
                "slate",
                (0.325, 0.445, 0.062),
                (0.33, 0.236, 0.35),
                (0, 0),
                0,
            ),
            (
                "Shin column",
                shin,
                "stone",
                (0.338, 0.279, -0.012),
                (0.36, 0.362, 0.40),
                (-0.05, 0.065),
                -0.18,
            ),
            (
                "Heel",
                foot,
                "slate",
                (0.348, 0.101, 0.026),
                (0.38, 0.175, 0.42),
                (0, -0.05),
                0,
            ),
            (
                "Instep",
                foot,
                "stone",
                (0.348, 0.130, 0.043),
                (0.31, 0.145, 0.25),
                (0, -0.12),
                -0.12,
            ),
        ]:
            if name == "Shoulder crest" and side == -1:
                center = (0.64, 1.763, -0.095)
                size = (0.37, 0.30, 0.49)
                lean = (0.24, -0.17)
                twist = -0.31
            basalt(
                tag + " " + name,
                group,
                mat,
                (center[0] * side, center[1], center[2]),
                size,
                (lean[0] * side, lean[1]),
                twist * side,
            )

        for i, size in enumerate((0.13, 0.15, 0.125)):
            x = (0.584 + i * 0.115) * side
            basalt(
                f"{tag} knuckle {i}",
                forearm,
                "stone",
                (x, 0.882 + 0.015 * i, 0.169 - i * 0.017),
                (size, 0.24 - i * 0.014, 0.22),
                (-0.04 * side, -0.07),
                -0.12 * side,
            )
        for i, width in enumerate((0.14, 0.13, 0.12)):
            basalt(
                f"{tag} toe {i}",
                foot,
                "stone",
                ((0.237 + i * 0.111) * side, 0.071, 0.172 - i * 0.039),
                (width, 0.121, 0.27 - i * 0.027),
                ((i - 1) * side * 0.07, -0.11),
                (i - 1.35) * 0.22 * side,
            )

    # 表面をまたいで描いた線ではなく、割れ目の底に光る鉱脈を入れる。
    for name, outline in [
        (
            "Broken breast shelf",
            [
                (-0.46, 1.50, 0.24),
                (-0.31, 1.62, 0.26),
                (-0.06, 1.64, 0.32),
                (0.09, 1.56, 0.36),
                (0.04, 1.44, 0.42),
                (-0.04, 1.405, 0.436),
                (-0.18, 1.47, 0.36),
                (-0.34, 1.44, 0.30),
            ],
        ),
        (
            "Tilted breast shelf",
            [
                (0.107, 1.57, 0.35),
                (0.26, 1.61, 0.29),
                (0.43, 1.53, 0.25),
                (0.27, 1.43, 0.35),
                (0.14, 1.395, 0.42),
                (0.035, 1.378, 0.452),
            ],
        ),
        (
            "Left abdominal strata",
            [
                (-0.438, 1.438, 0.25),
                (-0.30, 1.397, 0.32),
                (-0.18, 1.439, 0.35),
                (-0.105, 1.371, 0.43),
                (-0.029, 1.35, 0.439),
                (0.038, 1.267, 0.398),
                (-0.028, 1.184, 0.339),
                (-0.24, 1.199, 0.309),
                (-0.40, 1.25, 0.27),
            ],
        ),
        (
            "Right abdominal strata",
            [
                (-0.004, 1.35, 0.442),
                (0.15, 1.365, 0.42),
                (0.29, 1.398, 0.33),
                (0.437, 1.465, 0.25),
                (0.372, 1.247, 0.263),
                (0.21, 1.18, 0.30),
                (0.067, 1.245, 0.383),
            ],
        ),
    ]:
        basalt_plate(name, "Body", "stone", outline, 0.19, 0.0)
    basalt_plate(
        "Light in the central fault",
        "Body",
        "amber",
        [
            (-0.235, 1.464, 0.361),
            (-0.15, 1.412, 0.402),
            (-0.053, 1.401, 0.437),
            (0.025, 1.385, 0.442),
            (0.13, 1.393, 0.422),
            (0.238, 1.444, 0.372),
            (0.155, 1.372, 0.416),
            (0.025, 1.358, 0.441),
            (0.05, 1.298, 0.407),
            (0.053, 1.268, 0.391),
            (0.001, 1.327, 0.421),
            (-0.083, 1.378, 0.426),
            (-0.159, 1.399, 0.397),
        ],
        0.09,
        0.003,
    )
    for i, (x, y, z, size, twist) in enumerate(
        [
            (-0.205, 1.50, -0.270, (0.49, 0.295, 0.25), -0.27),
            (0.175, 1.46, -0.299, (0.51, 0.235, 0.22), 0.29),
            (0.02, 1.275, -0.365, (0.52, 0.25, 0.18), -0.20),
            (-0.20, 1.16, -0.279, (0.38, 0.29, 0.25), 0.33),
            (0.20, 1.17, -0.270, (0.37, 0.30, 0.22), -0.23),
        ]
    ):
        basalt(
            f"Back strata {i}", "Body", "slate", (x, y, z), size, (0.07, 0.09), twist
        )


def wolf_hull(name, group, mat, sections, axis=(0, 0, 1), facets=22):
    direction = Vector(axis).normalized()
    across = Vector((1, 0, 0))
    across = (across - direction * direction.dot(across)).normalized()
    upright = direction.cross(across)
    vertices = []
    faces = []
    for center, width, height in sections:
        for i in range(facets):
            angle = math.tau * (i + 0.5) / facets
            u, v = math.cos(angle), math.sin(angle)
            vertices.append(
                Vector(center) + across * (width * u) + upright * (height * v)
            )
    faces.append(tuple(reversed(range(facets))))
    for level in range(len(sections) - 1):
        start = level * facets
        for i in range(facets):
            a = start + i
            b = start + (i + 1) % facets
            faces.append((a, b, b + facets, a + facets))
    faces.append(tuple(range(len(vertices) - facets, len(vertices))))
    return mesh(name, group, mat, vertices, faces, True)


def wolf():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.31, 0.58))
    joint("Jaw", "Head", (0, 1.25, 0.74))
    joint("Tail", "Body", (0, 1.01, -0.64))
    wolf_hull(
        "Tapered chassis",
        "Body",
        "carbon",
        [
            ((0, 1.00, -0.67), 0.18, 0.145),
            ((0, 1.02, -0.54), 0.272, 0.231),
            ((0, 1.04, -0.30), 0.244, 0.201),
            ((0, 1.07, -0.05), 0.245, 0.245),
            ((0, 1.07, 0.28), 0.327, 0.315),
            ((0, 1.08, 0.51), 0.282, 0.30),
            ((0, 1.16, 0.67), 0.174, 0.196),
        ],
    )
    wolf_hull(
        "Swept dorsal armor",
        "Body",
        "ocean",
        [
            ((0, 1.11, -0.69), 0.135, 0.096),
            ((0, 1.15, -0.53), 0.276, 0.153),
            ((0, 1.18, -0.29), 0.250, 0.129),
            ((0, 1.223, 0.02), 0.285, 0.144),
            ((0, 1.274, 0.32), 0.329, 0.144),
            ((0, 1.28, 0.50), 0.255, 0.134),
            ((0, 1.305, 0.60), 0.148, 0.094),
        ],
    )
    wolf_hull(
        "Chest keel",
        "Body",
        "aluminum",
        [
            ((0, 0.945, 0.22), 0.145, 0.16),
            ((0, 0.975, 0.40), 0.242, 0.224),
            ((0, 1.029, 0.57), 0.219, 0.236),
            ((0, 1.105, 0.673), 0.154, 0.173),
            ((0, 1.124, 0.710), 0.111, 0.136),
        ],
    )
    for i in range(3):
        y = 1.096 - i * 0.078
        z = 0.723 - i * 0.042
        width = 0.177 - i * 0.021
        panel(
            "Chest lamella",
            "Body",
            "ocean",
            [
                (-width, y + 0.073, z - 0.038),
                (0, y + 0.023, z + 0.022),
                (width, y + 0.073, z - 0.038),
                (width * 0.87, y - 0.031, z - 0.061),
                (0, y - 0.092, z + 0.026),
                (-width * 0.87, y - 0.031, z - 0.061),
            ],
            0.056,
            0.012,
        )
    for side in (-1, 1):
        for i in range(3):
            y = 1.083 - i * 0.078
            z = 0.759 - i * 0.042
            rod(
                "Throat light",
                "Body",
                "blue",
                (0, y - 0.045, z),
                (side * (0.126 - i * 0.019), y + 0.01, z - 0.059),
                0.009,
                0.003,
            )
    wolf_hull(
        "Neck coupling",
        "Body",
        "aluminum",
        [
            ((0, 1.184, 0.489), 0.165, 0.154),
            ((0, 1.208, 0.555), 0.191, 0.170),
            ((0, 1.237, 0.622), 0.179, 0.160),
            ((0, 1.254, 0.668), 0.151, 0.137),
        ],
    )
    wolf_hull(
        "Flexible neck",
        "Head",
        "black",
        [
            ((0, 1.270, 0.467), 0.154, 0.123),
            ((0, 1.305, 0.566), 0.177, 0.131),
            ((0, 1.337, 0.680), 0.173, 0.148),
        ],
    )
    wolf_hull(
        "Brow and tapered skull",
        "Head",
        "ocean",
        [
            ((0, 1.413, 0.485), 0.127, 0.148),
            ((0, 1.435, 0.57), 0.242, 0.207),
            ((0, 1.450, 0.72), 0.267, 0.202),
            ((0, 1.429, 0.865), 0.209, 0.143),
            ((0, 1.374, 1.006), 0.155, 0.079),
        ],
    )
    wolf_hull(
        "Long muzzle",
        "Head",
        "aluminum",
        [
            ((0, 1.302, 0.70), 0.181, 0.080),
            ((0, 1.315, 0.83), 0.200, 0.097),
            ((0, 1.313, 1.01), 0.151, 0.076),
            ((0, 1.32, 1.165), 0.120, 0.057),
            ((0, 1.341, 1.204), 0.097, 0.035),
        ],
    )
    wolf_hull(
        "Hinged lower mandible",
        "Jaw",
        "carbon",
        [
            ((0, 1.252, 0.677), 0.144, 0.065),
            ((0, 1.229, 0.815), 0.166, 0.055),
            ((0, 1.230, 0.984), 0.133, 0.038),
            ((0, 1.251, 1.131), 0.104, 0.031),
            ((0, 1.261, 1.162), 0.071, 0.022),
        ],
    )
    wolf_hull(
        "Nose",
        "Head",
        "black",
        [
            ((0, 1.352, 1.138), 0.110, 0.049),
            ((0, 1.350, 1.187), 0.118, 0.048),
            ((0, 1.341, 1.228), 0.101, 0.036),
            ((0, 1.341, 1.241), 0.069, 0.023),
        ],
    )
    wolf_hull(
        "Tail braid",
        "Tail",
        "carbon",
        [
            ((0, 1.016, -0.58), 0.113, 0.094),
            ((0, 0.953, -0.77), 0.116, 0.096),
            ((0, 0.884, -1.00), 0.123, 0.109),
            ((0, 0.862, -1.24), 0.129, 0.112),
            ((0, 0.900, -1.49), 0.085, 0.067),
            ((0, 0.955, -1.62), 0.021, 0.021),
        ],
        (0, 0, -1),
    )
    wolf_hull(
        "Split tail fairing",
        "Tail",
        "ocean",
        [
            ((0, 0.984, -0.76), 0.097, 0.096),
            ((0, 0.934, -0.93), 0.146, 0.137),
            ((0, 0.910, -1.21), 0.159, 0.135),
            ((0, 0.940, -1.43), 0.121, 0.089),
            ((0, 0.985, -1.581), 0.039, 0.031),
        ],
        (0, 0, -1),
    )
    for offset in (0, 0.09):
        wolf_hull(
            "Tail coupling seal",
            "Tail",
            "aluminum",
            [
                ((0, 1.005 - offset * 0.30, -0.640 - offset), 0.111, 0.094),
                ((0, 0.998 - offset * 0.30, -0.666 - offset), 0.128, 0.104),
                ((0, 0.992 - offset * 0.30, -0.683 - offset), 0.113, 0.096),
            ],
            (0, 0, -1),
        )
    wolf_hull(
        "Tail tip",
        "Tail",
        "aluminum",
        [
            ((0, 0.897, -1.335), 0.107, 0.069),
            ((0, 0.921, -1.46), 0.112, 0.070),
            ((0, 0.962, -1.587), 0.066, 0.051),
            ((0, 0.991, -1.661), 0.012, 0.015),
        ],
        (0, 0, -1),
    )

    for side, tag in [(-1, "Left"), (1, "Right")]:
        joint(tag + "Ear", "Head", (side * 0.183, 1.566, 0.57))
        panel(
            "Swept ear casing",
            tag + "Ear",
            "ocean",
            mirrored(
                [
                    (0.088, 1.578, 0.62),
                    (0.113, 1.685, 0.586),
                    (0.231, 1.835, 0.421),
                    (0.262, 1.828, 0.411),
                    (0.280, 1.677, 0.482),
                    (0.258, 1.549, 0.567),
                ],
                side,
            ),
            0.102,
            0.020,
        )
        panel(
            "Ear recess",
            tag + "Ear",
            "carbon",
            mirrored(
                [
                    (0.136, 1.601, 0.618),
                    (0.163, 1.691, 0.565),
                    (0.235, 1.784, 0.469),
                    (0.246, 1.676, 0.519),
                    (0.225, 1.587, 0.600),
                ],
                side,
            ),
            0.023,
            0.012,
        )
        panel(
            "Crown seam",
            "Head",
            "aluminum",
            mirrored(
                [
                    (0.032, 1.581, 0.867),
                    (0.069, 1.65, 0.724),
                    (0.089, 1.65, 0.694),
                    (0.062, 1.592, 0.856),
                    (0.038, 1.5, 0.977),
                    (0.024, 1.482, 0.991),
                ],
                side,
            ),
            0.014,
            0.003,
        )
        for material_name, x, radius in [
            ("carbon", 0.266, 0.078),
            ("aluminum", 0.291, 0.065),
            ("black", 0.303, 0.051),
            ("blue", 0.311, 0.035),
            ("ocean", 0.316, 0.023),
        ]:
            rod(
                "Receiver",
                "Head",
                material_name,
                (side * (x - 0.031), 1.534, 0.616),
                (side * x, 1.534, 0.616),
                radius,
                sides=28,
            )
        for i in range(3):
            z = 0.968 + i * 0.037
            x = 0.163 - i * 0.01
            rod(
                "Muzzle slit",
                "Head",
                "black",
                (side * x, 1.337, z),
                (side * (x - 0.013), 1.305, z + 0.017),
                0.007,
                0.004,
            )
        panel(
            "Ceramic cheek shield",
            "Head",
            "aluminum",
            mirrored(
                [
                    (0.206, 1.410, 0.838),
                    (0.278, 1.427, 0.744),
                    (0.309, 1.400, 0.594),
                    (0.270, 1.319, 0.628),
                    (0.226, 1.274, 0.712),
                    (0.180, 1.315, 0.869),
                ],
                side,
            ),
            0.060,
            0.017,
        )
        # The optic is a rounded, quiet display aligned with the cheek armor.
        from rival_eyes import lens

        lens(
            (side * 0.143, 1.486, 0.993),
            (0.078, 0.044),
            "blue",
            yaw=side * 35,
            tilt=side * 0.10,
            style="signal",
        )
        panel(
            "Folding brow",
            "Head",
            "ocean",
            mirrored(
                [
                    (0.060, 1.496, 1.021),
                    (0.087, 1.542, 0.947),
                    (0.203, 1.595, 0.768),
                    (0.281, 1.581, 0.696),
                    (0.252, 1.542, 0.826),
                    (0.145, 1.517, 0.950),
                ],
                side,
            ),
            0.057,
            0.008,
        )
        for i in range(3):
            x = side * (0.245 + i * 0.023)
            z = 0.801 - i * 0.063
            rod(
                "Cheek vent",
                "Head",
                "black",
                (x, 1.405, z),
                (x - side * 0.022, 1.337, z + 0.041),
                0.014,
                0.009,
                8,
            )
        rod(
            "Signal array",
            tag + "Ear",
            "blue",
            (0.176 * side, 1.654, 0.602),
            (0.235 * side, 1.766, 0.495),
            0.010,
            0.004,
            8,
        )
        # 重なった薄板は首の動きを妨げないよう、根元だけを頭側に固定する。
        for i in range(3):
            h = 1.486 - i * 0.089
            x = 0.272 - i * 0.008
            z = 0.656 - i * 0.026
            wolf_hull(
                "Nape vane",
                "Head",
                "ocean" if i != 1 else "aluminum",
                [
                    ((x * side, h, z), 0.035, 0.050),
                    (((x + 0.006) * side, h + 0.008, z - 0.107), 0.045, 0.073),
                    (((x + 0.063) * side, h + 0.043, z - 0.248), 0.029, 0.044),
                    (((x + 0.114) * side, h + 0.119, z - 0.386), 0.003, 0.004),
                ],
                (0, 0, -1),
                8,
            )
        rod(
            "Upper canine",
            "Head",
            "porcelain",
            (side * 0.145, 1.266, 0.976),
            (side * 0.142, 1.223, 0.967),
            0.027,
            0.008,
            8,
        )
        panel(
            "Dorsal seam",
            "Body",
            "carbon",
            mirrored(
                [
                    (0.079, 1.381, 0.441),
                    (0.091, 1.407, 0.333),
                    (0.148, 1.372, 0.218),
                    (0.138, 1.355, 0.178),
                    (0.072, 1.386, 0.321),
                    (0.061, 1.365, 0.430),
                ],
                side,
            ),
            0.040,
            0.009,
        )
        panel(
            "Rib plate",
            "Body",
            "ocean",
            mirrored(
                [
                    (0.25, 1.240, 0.355),
                    (0.332, 1.227, 0.161),
                    (0.309, 1.107, -0.194),
                    (0.267, 1.026, -0.360),
                    (0.276, 0.957, -0.009),
                    (0.330, 1.041, 0.263),
                ],
                side,
            ),
            0.086,
            0.017,
        )
        for i in range(3):
            z = 0.067 - i * 0.107
            x = side * (0.341 - i * 0.014)
            rod(
                "Flank coolant slot",
                "Body",
                "blue",
                (x, 1.148, z),
                (x * 0.97, 1.066, z + 0.063),
                0.017,
                0.012,
                8,
            )
        for i in range(4):
            base = 0.35 - i * 0.156
            height = 1.395 - i * 0.035
            wolf_hull(
                "Scapular fairing",
                "Body",
                "ocean",
                [
                    ((0.118 * side, height - 0.043, base + 0.085), 0.084, 0.040),
                    ((0.154 * side, height + 0.023, base), 0.11, 0.056),
                    ((0.174 * side, height + 0.035, base - 0.092), 0.098, 0.041),
                    ((0.215 * side, height + 0.079, base - 0.214), 0.051, 0.007),
                ],
                (0, 0, -1),
                8,
            )
            rod(
                "Backlight",
                "Body",
                "blue",
                (0.188 * side, height + 0.062, base),
                (0.237 * side, height + 0.074, base - 0.158),
                0.007,
                0.004,
                8,
            )
        rod(
            "Tail conduit",
            "Tail",
            "blue",
            (side * 0.146, 0.911, -0.991),
            (side * 0.156, 0.911, -1.226),
            0.009,
            0.014,
            8,
        )
        for rear in (False, True):
            thigh = tag + ("RearLeg" if rear else "Leg")
            shin = tag + ("RearShin" if rear else "Shin")
            if rear:
                hip = (side * 0.227, 1.012, -0.505)
                knee = (side * 0.292, 0.583, -0.243)
                hock = (side * 0.305, 0.251, -0.578)
                foot = (side * 0.307, 0.077, -0.503)
            else:
                hip = (side * 0.261, 1.075, 0.387)
                knee = (side * 0.315, 0.578, 0.352)
                hock = (side * 0.327, 0.249, 0.419)
                foot = (side * 0.326, 0.077, 0.454)
            joint(thigh, "Body", hip)
            joint(shin, thigh, knee)
            upper_axis = Vector(knee) - Vector(hip)
            lower_axis = Vector(foot) - Vector(knee)
            wolf_hull(
                "Load-bearing upper link",
                thigh,
                "carbon",
                [
                    (hip, 0.155, 0.190),
                    (Vector(hip).lerp(Vector(knee), 0.31), 0.155, 0.179),
                    (Vector(hip).lerp(Vector(knee), 0.74), 0.088, 0.106),
                    (knee, 0.075, 0.078),
                ],
                upper_axis,
            )
            wolf_hull(
                "Haunch armor" if rear else "Shoulder armor",
                thigh,
                "ocean",
                [
                    (
                        (hip[0] + side * 0.026, hip[1] + 0.093, hip[2] - 0.018),
                        0.134,
                        0.157,
                    ),
                    ((hip[0] + side * 0.049, hip[1] - 0.055, hip[2]), 0.154, 0.206),
                    (
                        Vector(hip).lerp(Vector(knee), 0.57)
                        + Vector((side * 0.038, 0, 0)),
                        0.112,
                        0.127,
                    ),
                    (Vector(hip).lerp(Vector(knee), 0.83), 0.069, 0.068),
                ],
                upper_axis,
            )
            rod(
                "Knee bearing",
                shin,
                "aluminum",
                (knee[0] - side * 0.073, knee[1], knee[2]),
                (knee[0] + side * 0.104, knee[1], knee[2]),
                0.093,
                0.074,
                12,
            )
            rod(
                "Bearing inlay",
                shin,
                "ocean",
                (knee[0] + side * 0.099, knee[1], knee[2]),
                (knee[0] + side * 0.115, knee[1], knee[2]),
                0.041,
                0.034,
                10,
            )
            wolf_hull(
                "Angular running link",
                shin,
                "carbon",
                [
                    (knee, 0.075, 0.085),
                    (Vector(knee).lerp(Vector(hock), 0.47), 0.081, 0.067),
                    (hock, 0.067, 0.084),
                    (foot, 0.060, 0.071),
                ],
                lower_axis,
            )
            wolf_hull(
                "Shin guard",
                shin,
                "ocean",
                [
                    (Vector(knee).lerp(Vector(hock), 0.21), 0.092, 0.082),
                    (Vector(knee).lerp(Vector(hock), 0.46), 0.099, 0.091),
                    (hock, 0.070, 0.077),
                ],
                lower_axis,
            )
            rod(
                "Runner strut",
                shin,
                "aluminum",
                (knee[0] + side * 0.056, knee[1] - 0.080, knee[2] - 0.055),
                (hock[0] + side * 0.055, hock[1], hock[2] - 0.043),
                0.029,
                0.021,
                8,
            )
            # 大きな駆動輪の内側にベアリングと発光リングを積層。
            for center, start, scale, node in (
                (hip, 0.156, 1.0, thigh),
                (knee, 0.088, 0.58, shin),
            ):
                x, y, z = center
                for mat, offset, depth, radius in (
                    ("carbon", 0, 0.070, 0.126),
                    ("aluminum", 0.068, 0.020, 0.097),
                    ("black", 0.085, 0.019, 0.081),
                    ("blue", 0.103, 0.009, 0.061),
                    ("carbon", 0.111, 0.008, 0.048),
                    ("aluminum", 0.119, 0.006, 0.023),
                ):
                    inside = x + side * (start + offset * scale)
                    rod(
                        "Hub",
                        node,
                        mat,
                        (inside, y, z),
                        (inside + side * depth * scale, y, z),
                        radius * scale,
                        sides=6 if radius < 0.03 else 32,
                    )
                if node == thigh:
                    for bolt in range(6):
                        angle = math.tau * bolt / 6
                        center_y = y + math.cos(angle) * 0.109
                        center_z = z + math.sin(angle) * 0.109
                        rod(
                            "Hub bolt",
                            node,
                            "aluminum",
                            (x + side * 0.218, center_y, center_z),
                            (x + side * 0.229, center_y, center_z),
                            0.008,
                            sides=6,
                        )
            brace = Vector((side * 0.099, 0, 0.054 if rear else -0.058))
            upper = Vector(knee).lerp(Vector(hock), 0.14) + brace
            lower = Vector(knee).lerp(Vector(hock), 0.82) + brace * 0.71
            rod("Return damper", shin, "aluminum", upper, lower, 0.021, 0.018, 10)
            rod(
                "Damper sleeve",
                shin,
                "carbon",
                upper.lerp(lower, 0.42),
                lower,
                0.032,
                0.036,
                10,
            )
            rod(
                "Damper seal",
                shin,
                "blue",
                upper.lerp(lower, 0.40),
                upper.lerp(lower, 0.46),
                0.032,
                sides=10,
            )
            x, _, z = foot
            round_box(
                "Traction sole",
                shin,
                "carbon",
                (x, 0.039, z + 0.025),
                (0.255, 0.077, 0.299),
                0.025,
            )
            wolf_hull(
                "Paw guard",
                shin,
                "ocean",
                [
                    ((x, 0.092, z - 0.119), 0.065, 0.038),
                    ((x, 0.109, z - 0.058), 0.118, 0.085),
                    ((x, 0.092, z + 0.066), 0.145, 0.068),
                    ((x, 0.065, z + 0.138), 0.118, 0.035),
                ],
            )
            for digit in (-1, 0, 1):
                rod(
                    "Toe cap",
                    shin,
                    "aluminum",
                    (x + digit * 0.077, 0.072, z + 0.103),
                    (x + digit * 0.079, 0.05, z + 0.202),
                    0.037,
                    0.019,
                    8,
                )

    bpy.context.view_layer.update()
    fit(["Head", "Jaw", "LeftEar", "RightEar"], (0, 1.31, 0.58), (1.105, 1.125, 1.05))


def dragon_sweep(name, group, mat, sections, sides=18):
    centers = [Vector(center) for center, _, _ in sections]
    vertices = []
    previous = None
    for i, (center, width, depth) in enumerate(sections):
        direction = centers[min(i + 1, len(centers) - 1)] - centers[max(0, i - 1)]
        direction.normalize()
        if previous is None:
            axis = (0, 1, 0) if abs(direction.z) > 0.9 else (0, 0, 1)
            across = direction.cross(Vector(axis)).normalized()
        else:
            # 鼻先や顎で曲線が水平を越えても断面が裏返らないようにする。
            across = previous.rotation_difference(direction) @ across
        previous = direction
        normal = direction.cross(across)
        for j in range(sides):
            angle = 2 * math.pi * j / sides
            vertices.append(
                Vector(center)
                + across * (width * math.cos(angle))
                + normal * (depth * math.sin(angle))
            )
    faces = [tuple(reversed(range(sides)))]
    for i in range(len(sections) - 1):
        for j in range(sides):
            a = i * sides + j
            b = i * sides + (j + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    obj = mesh(name, group, mat, vertices, faces, True)
    if name in (
        "Flexible neck",
        "Soft muzzle",
        "Shoulder and upper arm",
        "Gauntlet and palm",
        "Haunch",
        "Hock",
        "Counterweight tail",
    ):
        scales, scale_faces = [], []
        row_index = 0
        for i in range(len(sections) - 1):
            length = (centers[i + 1] - centers[i]).length
            rows = max(1, round(length / 0.043))
            for row in range(rows):
                along = (row + 0.52) / rows
                center = centers[i].lerp(centers[i + 1], along)
                for j in range(sides):
                    column = (j + 0.52 * (row_index % 2)) % sides
                    left = int(column)
                    right = (left + 1) % sides
                    lower = vertices[i * sides + left].lerp(
                        vertices[i * sides + right], column - left
                    )
                    upper = vertices[(i + 1) * sides + left].lerp(
                        vertices[(i + 1) * sides + right], column - left
                    )
                    surface = lower.lerp(upper, along)
                    normal = (surface - center).normalized()
                    tangent = (upper - lower).normalized()
                    across = tangent.cross(normal).normalized()
                    width = (
                        vertices[i * sides + right] - vertices[i * sides + left]
                    ).length
                    width *= 0.41 + 0.045 * math.cos(i * 2.7 + j * 1.9)
                    height = length / rows * 0.54
                    relief = min(width, height) * 0.16
                    first = len(scales)
                    for u, v in (
                        (0, -1),
                        (0.85, -0.42),
                        (1, 0.35),
                        (0, 0.91),
                        (-1, 0.35),
                        (-0.85, -0.42),
                    ):
                        scales.append(
                            surface
                            + across * (u * width)
                            + tangent * (v * height)
                            - normal * 0.003
                        )
                    scales.append(surface - tangent * (height * 0.13) + normal * relief)
                    scale_faces.extend(
                        (first + k, first + (k + 1) % 6, first + 6) for k in range(6)
                    )
                row_index += 1
        mesh(name + " scales", group, mat, scales, scale_faces, True)
    return obj


def dragon_membrane(group, side, knuckle, edge, inner):
    # 膜の根元を厚くし、骨の間で奥へたわませる。
    vertices = []
    for row in range(1, 6):
        reach = row / 5
        for col, point in enumerate(edge):
            angle = col / (len(edge) - 1)
            vertex = Vector(knuckle).lerp(Vector(point), reach)
            vertex.z -= (0.082 + 0.013 * math.sin(angle * math.tau * 3)) * (
                math.sin(math.pi * reach) * math.sin(math.pi * angle)
            )
            vertices.append((side * vertex.x, vertex.y, vertex.z))
    vertices.append((side * knuckle[0], knuckle[1], knuckle[2]))
    width = len(edge)
    faces = [(len(vertices) - 1, j, j + 1) for j in range(width - 1)]
    for row in range(4):
        for col in range(width - 1):
            a = row * width + col
            faces.append((a, a + width, a + width + 1, a + 1))
    # 外縁側を薄くし、骨の前後で膜の厚みを変える。
    front = list(vertices)
    vertices.extend(
        (x, y, z - (0.007 if i >= 4 * width and i != len(front) - 1 else 0.017))
        for i, (x, y, z) in enumerate(front)
    )
    count = len(front)
    faces.extend(tuple(count + index for index in reversed(face)) for face in faces[:])
    border = [count - 1]
    border.extend(row * width for row in range(5))
    border.extend(range(4 * width + 1, 5 * width))
    border.extend(row * width + width - 1 for row in range(3, -1, -1))
    for j, a in enumerate(border):
        b = border[(j + 1) % len(border)]
        faces.append((b, a, a + count, b + count))
    if side < 0:
        faces = [tuple(reversed(face)) for face in faces]
    mesh("Flight membrane", group, "orange" if inner else "ruby", vertices, faces, True)


def dragon():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.65, 0.10))
    joint("Jaw", "Head", (0, 1.55, 0.18))
    joint("Tail", "Body", (0, 0.83, -0.19))
    shell(
        "Chest and hips",
        "Body",
        "ruby",
        (0, 0, 0),
        [
            (0.55, 0.17, 0.15, -0.04),
            (0.64, 0.29, 0.22, -0.045),
            (0.81, 0.31, 0.235, -0.035),
            (0.98, 0.32, 0.245, -0.025),
            (1.19, 0.37, 0.29, -0.02),
            (1.37, 0.38, 0.27, -0.025),
            (1.50, 0.20, 0.19, -0.01),
            (1.57, 0.15, 0.14, 0.025),
        ],
        0.88,
        24,
    )
    dragon_sweep(
        "Flexible neck",
        "Head",
        "ruby",
        [
            ((0, 1.27, 0.015), 0.17, 0.16),
            ((0, 1.43, -0.018), 0.198, 0.18),
            ((0, 1.56, 0.005), 0.202, 0.19),
            ((0, 1.73, 0.095), 0.19, 0.19),
        ],
        20,
    )
    shell(
        "Throat scales",
        "Head",
        "sand",
        (0, 0, 0),
        [
            (1.43, 0.081, 0.045, 0.151),
            (1.49, 0.121, 0.05, 0.163),
            (1.57, 0.154, 0.06, 0.177),
            (1.64, 0.16, 0.057, 0.198),
        ],
        0.85,
        16,
    )
    ellipse("Furnace recess", "Body", "wine", (0, 1.259, 0.235), (0.39, 0.27, 0.09))
    for width, y, z in [
        (0.173, 1.326, 0.269),
        (0.155, 1.258, 0.281),
        (0.125, 1.19, 0.272),
    ]:
        dragon_sweep(
            "Furnace window",
            "Body",
            "amber",
            [
                ((-width, y + 0.02, z - 0.02), 0.005, 0.005),
                ((-width * 0.74, y + 0.014, z), 0.019, 0.021),
                ((0, y - 0.016, z + 0.018), 0.026, 0.026),
                ((width * 0.74, y + 0.014, z), 0.019, 0.021),
                ((width, y + 0.02, z - 0.02), 0.005, 0.005),
            ],
            10,
        )
    for y, width, z in [
        (0.685, 0.132, 0.153),
        (0.773, 0.166, 0.184),
        (0.859, 0.19, 0.195),
        (0.943, 0.202, 0.21),
        (1.029, 0.218, 0.225),
        (1.112, 0.239, 0.234),
    ]:
        dragon_sweep(
            "Overlapping belly scale",
            "Body",
            "sand",
            [
                (
                    (width * t, y - 0.029 + 0.076 * t * t, z - 0.094 * t * t),
                    0.068 - 0.03 * t * t,
                    0.039 - 0.019 * t * t,
                )
                for t in (-1, -0.81, -0.53, -0.27, 0, 0.27, 0.53, 0.81, 1)
            ],
            12,
        )
    for y, z, length in [
        (1.923, 0.193, 0.104),
        (1.954, 0.082, 0.158),
        (1.925, -0.049, 0.132),
    ]:
        dragon_sweep(
            "Crown ridge",
            "Head",
            "orange",
            [
                ((0, y - 0.056, z), 0.084, 0.088),
                ((0, y + 0.015, z - 0.027), 0.061, 0.057),
                ((0, y + length, z - 0.134), 0.002, 0.003),
            ],
            12,
        )
    shell(
        "Drake skull",
        "Head",
        "ruby",
        (0, 0, 0),
        [
            (1.555, 0.154, 0.188, 0.138),
            (1.623, 0.256, 0.223, 0.10),
            (1.732, 0.291, 0.251, 0.125),
            (1.851, 0.281, 0.222, 0.09),
            (1.947, 0.216, 0.188, 0.045),
            (1.977, 0.116, 0.119, 0.009),
        ],
        0.9,
        26,
    )
    dragon_sweep(
        "Soft muzzle",
        "Head",
        "ruby",
        [
            ((0, 1.707, 0.24), 0.19, 0.10),
            ((0, 1.692, 0.38), 0.213, 0.086),
            ((0, 1.687, 0.487), 0.183, 0.068),
            ((0, 1.683, 0.53), 0.125, 0.041),
            ((0, 1.68, 0.546), 0.056, 0.024),
        ],
        20,
    )
    dragon_sweep(
        "Mouth lining",
        "Jaw",
        "black",
        [
            ((0, 1.596, 0.17), 0.184, 0.04),
            ((0, 1.597, 0.37), 0.191, 0.034),
            ((0, 1.602, 0.49), 0.156, 0.028),
            ((0, 1.611, 0.523), 0.1, 0.019),
        ],
        18,
    )
    dragon_sweep(
        "Warm lower jaw",
        "Jaw",
        "sand",
        [
            ((0, 1.567, 0.138), 0.148, 0.063),
            ((0, 1.552, 0.297), 0.198, 0.065),
            ((0, 1.56, 0.437), 0.174, 0.053),
            ((0, 1.573, 0.504), 0.113, 0.035),
            ((0, 1.584, 0.527), 0.044, 0.012),
        ],
        20,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:

        def points(*sections):
            return [
                ((side * x, y, z), width, depth) for (x, y, z), width, depth in sections
            ]

        from rival_eyes import lens

        ellipse(
            "Eye rim",
            "Head",
            "ruby",
            (side * 0.162, 1.814, 0.282),
            (0.215, 0.167, 0.111),
            side * 8,
        )
        lens(
            (side * 0.163, 1.817, 0.338),
            (0.083, 0.058),
            "gold",
            yaw=side * 15,
            tilt=side * 0.05,
            spread=-side * 0.07,
            style="stamp",
        )
        ellipse(
            "Nostril",
            "Head",
            "black",
            (side * 0.103, 1.727, 0.514),
            (0.065, 0.04, 0.038),
            -side * 20,
        )
        dragon_sweep(
            "Sweep of the brow",
            "Head",
            "ruby",
            points(
                ((0.047, 1.841, 0.332), 0.018, 0.026),
                ((0.123, 1.882, 0.321), 0.04, 0.045),
                ((0.223, 1.908, 0.264), 0.055, 0.061),
                ((0.302, 1.945, 0.137), 0.006, 0.009),
            ),
        )
        dragon_sweep(
            "Curved crown horn",
            "Head",
            "sand",
            points(
                ((0.163, 1.9, 0.035), 0.093, 0.081),
                ((0.194, 1.953, -0.001), 0.081, 0.07),
                ((0.204, 1.979, -0.02), 0.084, 0.073),
                ((0.224, 2.002, -0.055), 0.066, 0.063),
                ((0.235, 2.016, -0.076), 0.069, 0.064),
                ((0.264, 2.048, -0.12), 0.061, 0.055),
                ((0.289, 2.123, -0.196), 0.039, 0.035),
                ((0.283, 2.198, -0.221), 0.019, 0.019),
                ((0.263, 2.24, -0.232), 0.002, 0.002),
            ),
        )
        dragon_sweep(
            "Cheek crest",
            "Head",
            "orange",
            points(
                ((0.232, 1.691, 0.134), 0.091, 0.095),
                ((0.295, 1.732, 0.078), 0.077, 0.075),
                ((0.369, 1.785, -0.016), 0.043, 0.056),
                ((0.413, 1.83, -0.102), 0.004, 0.006),
            ),
        )
        for y, length in [(1.644, 0.16), (1.58, 0.11)]:
            dragon_sweep(
                "Cheek fin",
                "Head",
                "ruby",
                points(
                    ((0.196, y, 0.178), 0.076, 0.074),
                    ((0.255, y + 0.024, 0.13), 0.061, 0.062),
                    ((0.261 + length * 0.73, y + length * 0.36, -0.04), 0.003, 0.006),
                ),
                12,
            )
        dragon_sweep(
            "Fang",
            "Head",
            "porcelain",
            points(
                ((0.169, 1.648, 0.42), 0.026, 0.024),
                ((0.177, 1.609, 0.44), 0.024, 0.023),
                ((0.172, 1.584, 0.424), 0.007, 0.007),
            ),
            10,
        )

        arm, forearm, leg, shin, foot = (
            tag + name for name in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        joint(arm, "Body", (side * 0.371, 1.36, -0.01))
        joint(forearm, arm, (side * 0.437, 1.07, 0.02))
        joint(leg, "Body", (side * 0.182, 0.67, -0.005))
        joint(shin, leg, (side * 0.231, 0.382, 0.065))
        joint(foot, shin, (side * 0.248, 0.15, -0.043))
        dragon_sweep(
            "Shoulder and upper arm",
            arm,
            "ruby",
            points(
                ((0.321, 1.402, -0.029), 0.118, 0.131),
                ((0.389, 1.34, -0.038), 0.158, 0.15),
                ((0.448, 1.22, -0.036), 0.117, 0.117),
                ((0.442, 1.08, 0.019), 0.087, 0.086),
            ),
        )
        dragon_sweep(
            "Shoulder crest",
            arm,
            "ruby",
            points(
                ((0.36, 1.379, -0.012), 0.112, 0.123),
                ((0.439, 1.442, -0.046), 0.082, 0.083),
                ((0.474, 1.507, -0.093), 0.017, 0.044),
                ((0.469, 1.535, -0.141), 0.002, 0.004),
            ),
        )
        dragon_sweep(
            "Gauntlet and palm",
            forearm,
            "ruby",
            points(
                ((0.442, 1.154, 0.002), 0.073, 0.077),
                ((0.459, 1.051, 0.03), 0.115, 0.119),
                ((0.473, 0.939, 0.075), 0.119, 0.114),
                ((0.47, 0.844, 0.115), 0.088, 0.08),
            ),
        )
        ellipse(
            "Elbow", forearm, "ruby", (side * 0.441, 1.079, 0.029), (0.201, 0.186, 0.21)
        )
        ellipse(
            "Knee", shin, "ruby", (side * 0.234, 0.379, 0.066), (0.218, 0.201, 0.215)
        )
        for group, x, y, z in [
            (forearm, 0.53, 0.991, 0.008),
            (shin, 0.307, 0.294, -0.041),
            (arm, 0.48, 1.32, -0.072),
        ]:
            dragon_sweep(
                "Spur",
                group,
                "sand",
                points(
                    ((x, y - 0.044, z), 0.05, 0.054),
                    ((x + 0.042, y + 0.024, z - 0.038), 0.043, 0.039),
                    ((x + 0.074, y + 0.119, z - 0.087), 0.003, 0.005),
                ),
                12,
            )
        for finger in (-1, 0, 1):
            x = 0.473 + finger * 0.057
            y = 0.824 + abs(finger) * 0.018
            dragon_sweep(
                "Curled palm claw",
                forearm,
                "sand",
                points(
                    ((x, y + 0.068, 0.126), 0.029, 0.026),
                    ((x, y + 0.005, 0.153), 0.021, 0.022),
                    ((x, y - 0.031, 0.197), 0.003, 0.003),
                ),
                9,
            )
        dragon_sweep(
            "Haunch",
            leg,
            "ruby",
            points(
                ((0.144, 0.729, 0.001), 0.127, 0.126),
                ((0.205, 0.616, 0.002), 0.151, 0.161),
                ((0.245, 0.489, 0.049), 0.119, 0.13),
                ((0.23, 0.384, 0.066), 0.088, 0.094),
            ),
        )
        dragon_sweep(
            "Hock",
            shin,
            "ruby",
            points(
                ((0.23, 0.429, 0.066), 0.089, 0.096),
                ((0.249, 0.334, 0.061), 0.112, 0.108),
                ((0.255, 0.239, -0.003), 0.106, 0.112),
                ((0.248, 0.14, -0.042), 0.078, 0.079),
            ),
        )
        shell(
            "Grounded paw",
            foot,
            "ruby",
            (side * 0.248, 0, 0),
            [
                (0.008, 0.102, 0.153, 0.047),
                (0.029, 0.148, 0.205, 0.061),
                (0.087, 0.156, 0.211, 0.062),
                (0.141, 0.119, 0.158, 0.024),
                (0.187, 0.089, 0.089, -0.026),
            ],
            0.8,
            20,
        )
        for toe in (-1, 0, 1):
            x = 0.248 + toe * 0.087
            z = 0.28 - abs(toe) * 0.034
            dragon_sweep(
                "Front talon",
                foot,
                "sand",
                points(
                    ((x, 0.068, z - 0.062), 0.045, 0.049),
                    ((x + toe * 0.008, 0.052, z), 0.036, 0.04),
                    ((x + toe * 0.015, 0.018, z + 0.069), 0.003, 0.003),
                ),
                10,
            )
        wing, outer = tag + "Wing", tag + "Outer"
        shoulder = (0.254, 1.392, -0.115)
        knuckle = (0.555, 1.865, -0.257)
        hinge = (0.845, 1.997, -0.388)
        crease = (0.714, 1.289, -0.388)
        wrist = (0.397, 1.206, -0.277)
        joint(wing, "Body", (side * 0.26, 1.39, -0.098))
        joint(outer, wing, (side * hinge[0], hinge[1], hinge[2]))
        dragon_membrane(
            wing,
            side,
            knuckle,
            [wrist, (0.51, 1.39, -0.32), (0.615, 1.40, -0.355), crease, hinge],
            False,
        )
        dragon_membrane(
            wing, side, knuckle, [shoulder, (0.329, 1.32, -0.195), wrist], False
        )
        tip = (1.447, 1.773, -0.52)
        outer_points = [
            crease,
            (0.801, 1.439, -0.44),
            (0.93, 1.478, -0.519),
            (1.086, 1.36, -0.638),
            (1.133, 1.538, -0.61),
            (1.23, 1.615, -0.574),
            (1.367, 1.51, -0.553),
            (1.377, 1.639, -0.552),
            tip,
            (1.25, 1.884, -0.499),
            (1.055, 1.954, -0.467),
        ]
        dragon_membrane(outer, side, hinge, outer_points, True)
        for group, point, size in [(wing, knuckle, 0.144), (outer, hinge, 0.132)]:
            x, y, z = point
            ellipse("Wing joint", group, "ruby", (side * x, y, z), (size, size, size))
        for group, start, end, radius in [
            (wing, shoulder, knuckle, 0.085),
            (wing, knuckle, hinge, 0.061),
            (wing, knuckle, wrist, 0.038),
            (wing, hinge, crease, 0.045),
            (outer, hinge, crease, 0.044),
            (outer, hinge, outer_points[3], 0.050),
            (outer, hinge, outer_points[6], 0.045),
            (outer, hinge, tip, 0.057),
        ]:
            mid = Vector(start).lerp(Vector(end), 0.46)
            mid.z += 0.012
            dragon_sweep(
                "Wing spar",
                group,
                "ruby",
                points(
                    (start, radius, radius),
                    (mid, radius * 0.71, radius * 0.75),
                    (end, 0.009, 0.012),
                ),
                10,
            )
        dragon_sweep(
            "Thumb hook",
            outer,
            "sand",
            points(
                (hinge, 0.062, 0.057),
                ((0.86, 2.08, -0.367), 0.041, 0.034),
                ((0.918, 2.105, -0.315), 0.02, 0.022),
                ((0.961, 2.069, -0.301), 0.003, 0.004),
            ),
            10,
        )
    for y, z, length in [
        (1.36, -0.228, 0.21),
        (1.19, -0.251, 0.18),
        (1.02, -0.225, 0.151),
    ]:
        dragon_sweep(
            "Back keel",
            "Body",
            "ruby",
            [
                ((0, y - 0.09, z + 0.02), 0.075, 0.059),
                ((0, y, z - length * 0.35), 0.067, 0.038),
                ((0, y + 0.063, z - length), 0.003, 0.004),
            ],
            12,
        )

    dragon_sweep(
        "Counterweight tail",
        "Tail",
        "ruby",
        [
            ((0, 0.796, -0.142), 0.197, 0.181),
            ((0, 0.715, -0.359), 0.169, 0.162),
            ((0.035, 0.573, -0.598), 0.134, 0.131),
            ((0.104, 0.498, -0.817), 0.099, 0.098),
            ((0.208, 0.527, -1.031), 0.073, 0.078),
            ((0.374, 0.65, -1.174), 0.044, 0.046),
            ((0.483, 0.733, -1.238), 0.016, 0.023),
        ],
        18,
    )
    for x, y, z, width in [
        (0, 0.856, -0.339, 0.087),
        (0.03, 0.692, -0.565, 0.075),
        (0.09, 0.576, -0.767, 0.057),
        (0.181, 0.594, -0.978, 0.044),
    ]:
        dragon_sweep(
            "Dorsal keel",
            "Tail",
            "sand",
            [
                ((x, y, z + 0.084), width, width * 0.65),
                ((x + 0.017, y + width * 1.03, z), width * 0.56, width * 0.53),
                ((x + 0.039, y + width * 1.5, z - 0.096), 0.004, 0.006),
            ],
            10,
        )
    dragon_sweep(
        "Ember tail blade",
        "Tail",
        "orange",
        [
            ((0.329, 0.623, -1.146), 0.051, 0.042),
            ((0.418, 0.705, -1.21), 0.073, 0.101),
            ((0.496, 0.782, -1.251), 0.066, 0.09),
            ((0.576, 0.914, -1.243), 0.034, 0.057),
            ((0.573, 0.993, -1.227), 0.002, 0.002),
        ],
        12,
    )

    bpy.context.view_layer.update()
    fit(["Head", "Jaw"], (0, 1.57, 0.2), (1.16, 1.13, 1.085))
    for side, tag in [(-1, "Left"), (1, "Right")]:
        fit(
            [tag + "Leg", tag + "Shin", tag + "Foot"],
            (side * 0.175, 0, 0),
            (1.19, 1, 1.13),
        )
        fit(
            [tag + "Arm", tag + "Forearm"], (side * 0.337, 1.345, 0), (1.22, 1.08, 1.26)
        )


def plant_growth(name, group, mat, sections, guide=(0, 0, 1), sides=12, vein=False):
    vertices = []
    for i, (center, width, depth) in enumerate(sections):
        previous = Vector(sections[max(0, i - 1)][0])
        following = Vector(sections[min(i + 1, len(sections) - 1)][0])
        tangent = (following - previous).normalized()
        across = tangent.cross(Vector(guide)).normalized()
        outward = across.cross(tangent)
        for j in range(sides):
            angle = math.tau * j / sides
            offset = math.cos(angle)
            rise = depth * math.sin(angle)
            if vein:
                # 主脈を太く残し、縁は薄くそらせる。
                rise *= 1 - 0.6 * abs(offset)
                rise += depth * offset * offset * math.sin(i * 0.71 - 0.9) * 0.5
            vertices.append(Vector(center) + across * (width * offset) + outward * rise)
    faces = [tuple(range(sides))]
    for i in range(len(sections) - 1):
        for j in range(sides):
            a = i * sides + j
            b = i * sides + (j + 1) % sides
            faces.append((a, a + sides, b + sides, b))
    faces.append(tuple(reversed(range(len(vertices) - sides, len(vertices)))))
    mesh(name, group, mat, vertices, faces, True)
    if vein:
        # 葉表の断面を共有し、主脈から斜めに分かれる筋を載せる。
        ridge, bands = [], []
        quarter = sides // 4
        for i in range(len(sections)):
            tip = i * sides + quarter
            offset = Vector(guide).normalized() * 0.0025
            amount = 0.03 if i in (0, len(sections) - 1) else 0.12
            ridge.extend(
                vertices[tip].lerp(vertices[tip + direction], amount) + offset
                for direction in (1, -1)
            )
        bands.extend((i, i + 1, i + 3, i + 2) for i in range(0, len(ridge) - 2, 2))
        for i in range(1, len(sections) - 2):
            for direction in (-1, 1):
                first = len(ridge)
                for j in range(quarter):
                    k = quarter + j * direction
                    a = i * sides + k
                    b = (i + 1) * sides + k
                    t = 0.17 + 0.67 * j / (quarter - 1)
                    offset = Vector(guide).normalized() * 0.002
                    for shift in (-0.035, 0.035):
                        ridge.append(vertices[a].lerp(vertices[b], t + shift) + offset)
                    if j:
                        n = first + j * 2
                        face = (n - 2, n - 1, n + 1, n)
                        bands.append(face if direction > 0 else tuple(reversed(face)))
        mesh(name + " veins", group, "moss", ridge, bands, True)


def plant():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.64, 0.07))
    shell(
        "Seed husk",
        "Body",
        "moss",
        (0, 1.04, -0.04),
        [
            (-0.34, 0.09, 0.08, -0.01),
            (-0.29, 0.25, 0.16, 0),
            (-0.18, 0.35, 0.23, 0.01),
            (-0.02, 0.376, 0.258, 0.025),
            (0.13, 0.34, 0.245, 0.031),
            (0.28, 0.272, 0.198, 0.012),
            (0.38, 0.16, 0.14, -0.01),
            (0.42, 0.085, 0.085, -0.018),
        ],
    )
    ellipse("Calyx socket", "Body", "moss", (0, 1.448, 0.044), (0.28, 0.25, 0.32))
    shell(
        "Bulb",
        "Head",
        "moss",
        (0, 1.65, 0.015),
        [
            (-0.21, 0.10, 0.13, 0.05),
            (-0.18, 0.209, 0.204, 0.023),
            (-0.10, 0.312, 0.245, 0.017),
            (0.025, 0.353, 0.26, 0),
            (0.15, 0.329, 0.24, -0.01),
            (0.25, 0.236, 0.181, -0.033),
            (0.294, 0.134, 0.11, -0.052),
            (0.32, 0.025, 0.035, -0.06),
        ],
    )
    ellipse("Young face", "Head", "leaf", (0, 1.695, 0.217), (0.551, 0.413, 0.244))
    plant_growth(
        "Seed cup",
        "Body",
        "moss",
        [
            ((0, 1.039, 0.229), 0.049, 0.042),
            ((0, 1.131, 0.242), 0.108, 0.066),
            ((0, 1.222, 0.234), 0.128, 0.058),
            ((0, 1.301, 0.228), 0.104, 0.045),
            ((0, 1.354, 0.205), 0.052, 0.026),
        ],
    )
    plant_growth(
        "Seed heart",
        "Body",
        "lime",
        [
            ((-0.016, 1.146, 0.282), 0.016, 0.016),
            ((-0.005, 1.175, 0.290), 0.042, 0.026),
            ((0.002, 1.218, 0.291), 0.058, 0.032),
            ((0.001, 1.261, 0.284), 0.042, 0.026),
            ((-0.010, 1.296, 0.272), 0.014, 0.011),
        ],
        sides=20,
    )
    plant_growth(
        "Smile",
        "Head",
        "black",
        [
            ((-0.087, 1.636, 0.307), 0.005, 0.005),
            ((-0.067, 1.616, 0.322), 0.009, 0.007),
            ((-0.040, 1.601, 0.325), 0.010, 0.009),
            ((0, 1.596, 0.325), 0.011, 0.009),
            ((0.040, 1.601, 0.325), 0.010, 0.009),
            ((0.067, 1.616, 0.322), 0.009, 0.007),
            ((0.087, 1.636, 0.307), 0.005, 0.005),
        ],
        sides=8,
    )
    plant_growth(
        "Unfurling shoot",
        "Head",
        "leaf",
        [
            ((-0.065, 1.895, -0.045), 0.08, 0.052),
            ((-0.076, 1.997, -0.062), 0.092, 0.044),
            ((-0.105, 2.066, -0.049), 0.099, 0.039),
            ((-0.143, 2.120, -0.029), 0.102, 0.032),
            ((-0.216, 2.173, 0.018), 0.074, 0.024),
            ((-0.267, 2.197, 0.041), 0.056, 0.019),
            ((-0.321, 2.208, 0.065), 0.031, 0.012),
            ((-0.382, 2.205, 0.086), 0.003, 0.003),
        ],
        vein=True,
    )
    plant_growth(
        "Flower stalk",
        "Head",
        "moss",
        [
            ((0.015, 1.929, -0.08), 0.051, 0.051),
            ((0.071, 2.009, -0.094), 0.041, 0.04),
            ((0.151, 2.065, -0.079), 0.035, 0.034),
            ((0.228, 2.088, -0.031), 0.044, 0.039),
        ],
    )
    flower = Vector((0.228, 2.09, -0.027))
    flower_normal = Vector((0.16, 0.58, 0.8)).normalized()
    flower_across = flower_normal.cross(Vector((0, 1, 0))).normalized()
    flower_up = flower_across.cross(flower_normal)
    for row, count, length in ((0, 6, 0.157), (1, 5, 0.098)):
        for petal in range(count):
            angle = math.tau * petal / count + 0.31 * row
            radial = flower_across * math.cos(angle) + flower_up * math.sin(angle)
            spread = length * (1 + 0.10 * math.sin(petal * 2.3 + row))
            sections = [
                (flower + radial * 0.015, 0.015, 0.009),
                (
                    flower + radial * (spread * 0.32) + flower_normal * 0.013,
                    0.033,
                    0.009,
                ),
                (
                    flower + radial * (spread * 0.64) + flower_normal * 0.045,
                    0.051,
                    0.011,
                ),
                (
                    flower + radial * (spread * 0.86) + flower_normal * 0.056,
                    0.041,
                    0.007,
                ),
                (flower + radial * spread + flower_normal * 0.04, 0.004, 0.002),
            ]
            plant_growth(
                "Folded corolla",
                "Head",
                "leaf" if row else "gold",
                sections,
                guide=flower_normal,
                sides=12,
            )
    ellipse(
        "Pollen head",
        "Head",
        "gold",
        flower + flower_normal * 0.066,
        (0.101, 0.091, 0.081),
    )
    for floret in range(11):
        angle = floret * 2.4
        distance = 0.012 * math.sqrt(floret)
        position = (
            flower
            + flower_normal * (0.105 - 0.0023 * floret)
            + (flower_across * math.cos(angle) + flower_up * math.sin(angle)) * distance
        )
        plant_growth(
            "Pollen grain",
            "Head",
            "lime",
            [
                (position - flower_normal * 0.015, 0.008, 0.008),
                (position, 0.010, 0.008),
                (position + flower_normal * 0.01, 0.003, 0.003),
            ],
            guide=flower_across,
            sides=8,
        )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        arm, forearm, leg, shin, foot = (
            tag + name for name in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        joint(arm, "Body", (side * 0.403, 1.37, -0.01))
        joint(forearm, arm, (side * 0.4697, 1.08, 0.02))
        joint(leg, "Body", (side * 0.1984, 0.73, -0.005))
        joint(shin, leg, (side * 0.2494, 0.4161, 0.065))
        joint(foot, shin, (side * 0.268, 0.15, -0.043))
        from rival_eyes import lens

        lens(
            (side * 0.119, 1.727, 0.350),
            (0.055, 0.064),
            "leaf",
            yaw=side * 8,
            style="stamp",
        )
        ellipse(
            "Cheek",
            "Head",
            "gold",
            (side * 0.195, 1.648, 0.301),
            (0.073, 0.033, 0.032),
            side * 8,
        )
        lid = tag + "Lid"
        pivot = (side * 0.119, 1.727, 0.319)
        joint(lid, "Head", pivot)
        # 撮影時は眼の中に収め、Poseで眼の縦横比に広げて回す。
        for half, start in (("Upper", 0), ("Lower", -math.pi / 2)):
            group = lid + half
            joint(group, lid, pivot)
            angles = [start + row * math.pi / 16 for row in range(9)]
            if half == "Upper":
                angles = [0] + [
                    0.12 + row * (math.pi / 2 - 0.12) / 7 for row in range(8)
                ]
            vertices = []
            for column in range(13):
                u = 0.997 * (column / 6 - 1)
                arc = math.sqrt(1 - u * u)
                for theta in angles:
                    vertices.append(
                        (
                            pivot[0] + 0.005 * u,
                            pivot[1] + 0.005 * arc * math.sin(theta),
                            pivot[2] + 0.005 * arc * math.cos(theta),
                        )
                    )
            skin, seam = [], []
            for column in range(12):
                for row in range(8):
                    i = column * 9 + row
                    faces = (
                        seam
                        if half == "Upper" and row == 0 and 2 <= column < 10
                        else skin
                    )
                    faces.append((i, i + 9, i + 10, i + 1))
            mesh("Bud eyelid", group, "leaf", vertices, skin, True)
            if seam:
                mesh("Closed eye crease", group, "black", vertices, seam, True)
        for name, group, mat, sections in [
            (
                "Outer sepal",
                "Head",
                "leaf",
                [
                    ((0.067, 1.477, 0.148), 0.041, 0.040),
                    ((0.185, 1.495, 0.177), 0.082, 0.065),
                    ((0.302, 1.59, 0.136), 0.125, 0.062),
                    ((0.384, 1.731, 0.080), 0.113, 0.056),
                    ((0.433, 1.889, 0.049), 0.071, 0.038),
                    ((0.464, 1.974, 0.025), 0.028, 0.019),
                    ((0.470, 2.02, -0.018), 0.003, 0.003),
                ],
            ),
            (
                "Rear sepal",
                "Head",
                "leaf",
                [
                    ((0.045, 1.477, -0.092), 0.024, 0.025),
                    ((0.129, 1.56, -0.166), 0.075, 0.044),
                    ((0.209, 1.668, -0.238), 0.117, 0.061),
                    ((0.239, 1.795, -0.269), 0.093, 0.039),
                    ((0.208, 1.896, -0.271), 0.048, 0.023),
                    ((0.161, 1.974, -0.247), 0.003, 0.003),
                ],
            ),
            (
                "Seed shield",
                "Body",
                "leaf",
                [
                    ((0.028, 0.811, 0.125), 0.027, 0.031),
                    ((0.100, 0.873, 0.194), 0.090, 0.060),
                    ((0.172, 0.981, 0.246), 0.132, 0.068),
                    ((0.199, 1.098, 0.227), 0.129, 0.076),
                    ((0.192, 1.209, 0.232), 0.112, 0.064),
                    ((0.180, 1.302, 0.254), 0.075, 0.045),
                    ((0.126, 1.365, 0.254), 0.041, 0.024),
                    ((0.086, 1.389, 0.237), 0.004, 0.003),
                ],
            ),
            (
                "Shoulder stem",
                arm,
                "moss",
                [
                    ((0.323, 1.390, -0.031), 0.079, 0.077),
                    ((0.394, 1.351, -0.017), 0.127, 0.129),
                    ((0.445, 1.270, 0.014), 0.109, 0.110),
                    ((0.463, 1.185, 0.031), 0.075, 0.081),
                    ((0.469, 1.079, 0.021), 0.056, 0.056),
                ],
            ),
            (
                "Shoulder leaf",
                arm,
                "leaf",
                [
                    ((0.327, 1.227, 0.021), 0.039, 0.021),
                    ((0.436, 1.245, 0.089), 0.12, 0.066),
                    ((0.534, 1.333, 0.072), 0.12, 0.069),
                    ((0.613, 1.439, 0.022), 0.075, 0.048),
                    ((0.666, 1.533, -0.070), 0.024, 0.021),
                    ((0.675, 1.588, -0.107), 0.002, 0.003),
                ],
            ),
            (
                "Folded wrist stem",
                forearm,
                "moss",
                [
                    ((0.466, 1.115, 0.016), 0.055, 0.061),
                    ((0.476, 1.062, 0.028), 0.075, 0.083),
                    ((0.486, 0.995, 0.046), 0.092, 0.082),
                    ((0.490, 0.911, 0.077), 0.073, 0.073),
                ],
            ),
            (
                "Folded leaf mitt",
                forearm,
                "leaf",
                [
                    ((0.454, 1.109, 0.023), 0.061, 0.057),
                    ((0.488, 1.009, 0.061), 0.105, 0.102),
                    ((0.505, 0.900, 0.093), 0.128, 0.122),
                    ((0.514, 0.810, 0.145), 0.121, 0.089),
                    ((0.511, 0.758, 0.189), 0.077, 0.048),
                    ((0.493, 0.739, 0.208), 0.031, 0.026),
                ],
            ),
            (
                "Thigh root",
                leg,
                "moss",
                [
                    ((0.184, 0.787, -0.018), 0.076, 0.077),
                    ((0.193, 0.718, 0.011), 0.116, 0.118),
                    ((0.215, 0.633, 0.043), 0.120, 0.109),
                    ((0.240, 0.546, 0.056), 0.093, 0.082),
                    ((0.247, 0.473, 0.064), 0.073, 0.071),
                    ((0.249, 0.406, 0.069), 0.058, 0.058),
                ],
            ),
            (
                "Downturned thigh leaf",
                leg,
                "leaf",
                [
                    ((0.205, 0.756, 0.055), 0.039, 0.023),
                    ((0.250, 0.690, 0.105), 0.086, 0.041),
                    ((0.269, 0.611, 0.127), 0.087, 0.037),
                    ((0.281, 0.539, 0.121), 0.064, 0.027),
                    ((0.269, 0.477, 0.135), 0.033, 0.017),
                    ((0.235, 0.427, 0.144), 0.004, 0.003),
                ],
            ),
            (
                "Ankle root",
                shin,
                "moss",
                [
                    ((0.249, 0.462, 0.064), 0.061, 0.059),
                    ((0.257, 0.406, 0.066), 0.080, 0.079),
                    ((0.266, 0.346, 0.049), 0.091, 0.091),
                    ((0.278, 0.272, 0.010), 0.080, 0.085),
                    ((0.271, 0.198, -0.030), 0.059, 0.071),
                    ((0.268, 0.132, -0.047), 0.052, 0.053),
                ],
            ),
            (
                "Knee leaf",
                shin,
                "leaf",
                [
                    ((0.293, 0.152, -0.001), 0.007, 0.008),
                    ((0.301, 0.224, 0.048), 0.049, 0.025),
                    ((0.280, 0.305, 0.106), 0.080, 0.031),
                    ((0.260, 0.381, 0.127), 0.094, 0.045),
                    ((0.225, 0.446, 0.118), 0.082, 0.037),
                    ((0.190, 0.483, 0.089), 0.008, 0.008),
                ],
            ),
        ]:
            plant_growth(
                name,
                group,
                mat,
                [
                    ((x * side, y, z), width, depth)
                    for (x, y, z), width, depth in sections
                ],
                vein=name
                in (
                    "Outer sepal",
                    "Seed shield",
                    "Shoulder leaf",
                    "Folded leaf mitt",
                    "Downturned thigh leaf",
                    "Knee leaf",
                ),
            )
        plant_growth(
            "Root thumb",
            forearm,
            "moss",
            [
                ((side * 0.46, 0.958, 0.08), 0.056, 0.054),
                ((side * 0.405, 0.898, 0.15), 0.062, 0.061),
                ((side * 0.398, 0.843, 0.193), 0.049, 0.043),
                ((side * 0.435, 0.815, 0.208), 0.021, 0.018),
            ],
            sides=10,
        )
        shell(
            "Root foot",
            foot,
            "moss",
            (side * 0.268, 0, 0.046),
            [
                (0, 0.125, 0.148, 0.008),
                (0.018, 0.143, 0.174, 0.012),
                (0.065, 0.15, 0.183, 0.018),
                (0.113, 0.137, 0.172, 0.009),
                (0.157, 0.115, 0.133, -0.023),
                (0.201, 0.086, 0.093, -0.070),
                (0.213, 0.062, 0.065, -0.079),
            ],
            segments=20,
        )
        for spread, reach in ((-0.077, 0.266), (0, 0.294), (0.071, 0.237)):
            plant_growth(
                "Spreading root tip",
                foot,
                "leaf",
                [
                    ((side * (0.268 + spread * 0.39), 0.113, 0.087), 0.047, 0.038),
                    ((side * (0.268 + spread * 0.70), 0.084, 0.156), 0.048, 0.042),
                    ((side * (0.268 + spread), 0.060, reach - 0.059), 0.045, 0.034),
                    ((side * (0.273 + spread), 0.037, reach - 0.021), 0.030, 0.023),
                    ((side * (0.281 + spread), 0.035, reach), 0.011, 0.010),
                ],
                guide=(0, 1, 0),
                sides=10,
            )
    plant_growth(
        "Spiral vine",
        "Body",
        "leaf",
        [
            ((-0.20, 0.937, -0.18), 0.033, 0.031),
            ((-0.315, 1.008, -0.196), 0.043, 0.035),
            ((-0.198, 1.101, -0.275), 0.044, 0.034),
            ((0, 1.117, -0.301), 0.045, 0.035),
            ((0.212, 1.187, -0.258), 0.040, 0.035),
            ((0.281, 1.281, -0.172), 0.028, 0.027),
            ((0.221, 1.35, -0.173), 0.017, 0.017),
        ],
        guide=(0, 1, 0),
        sides=10,
    )
    ellipse("Rear seed", "Body", "gold", (0.198, 1.368, -0.173), (0.087, 0.1, 0.086))


def android_casing(name, group, mat, start, end, rings, power=0.65):
    direction = (Vector(end) - Vector(start)).normalized()
    across = direction.cross(Vector((0, 0, 1))).normalized()
    front = across.cross(direction)
    sides = 24
    vertices = []
    for distance, width, depth, offset in rings:
        center = Vector(start).lerp(Vector(end), distance) + front * offset
        for i in range(sides):
            angle = i * 2 * math.pi / sides
            c, s = math.cos(angle), math.sin(angle)
            vertices.append(
                tuple(
                    center
                    + across * (width * math.copysign(abs(c) ** power, c))
                    + front * (depth * math.copysign(abs(s) ** power, s))
                )
            )
    faces = [tuple(range(sides))]
    for level in range(len(rings) - 1):
        for i in range(sides):
            a = level * sides + i
            b = level * sides + (i + 1) % sides
            faces.append((a, a + sides, b + sides, b))
    faces.append(tuple(reversed(range(len(vertices) - sides, len(vertices)))))
    return mesh(name, group, mat, vertices, faces, True)


def android():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.82, 0.012))
    shell(
        "Cast structural chassis",
        "Body",
        "carbon",
        (0, 1.30, -0.027),
        [
            (-0.298, 0.191, 0.132, -0.020),
            (-0.251, 0.257, 0.165, -0.011),
            (-0.130, 0.273, 0.187, 0),
            (0.120, 0.320, 0.214, 0),
            (0.237, 0.309, 0.194, -0.014),
            (0.288, 0.258, 0.157, -0.029),
        ],
        0.52,
        24,
    )
    for side in (-1, 1):
        panel(
            "Pressed chest plate",
            "Body",
            "porcelain",
            mirrored(
                [
                    (0.011, 1.591, 0.112),
                    (0.226, 1.568, 0.151),
                    (0.303, 1.481, 0.178),
                    (0.264, 1.316, 0.170),
                    (0.209, 1.195, 0.145),
                    (0.026, 1.187, 0.172),
                    (0.011, 1.264, 0.193),
                ],
                side,
            ),
            0.052,
            0.014,
        )
        for x, y, z in ((0.202, 1.544, 0.159), (0.209, 1.222, 0.162)):
            rod(
                "Chest captive screw",
                "Body",
                "aluminum",
                (side * x, y, z - 0.023),
                (side * x, y, z),
                0.018,
                0.015,
                6,
            )
    shell(
        "Split bumper at waist",
        "Body",
        "gold",
        (0, 1.035, -0.031),
        [
            (-0.087, 0.173, 0.125, -0.002),
            (-0.055, 0.232, 0.166, 0),
            (0.024, 0.248, 0.182, 0.005),
            (0.041, 0.230, 0.171, 0.003),
        ],
        0.58,
        20,
    )
    round_box(
        "Hip carrier", "Body", "teal", (0, 0.961, -0.024), (0.352, 0.110, 0.223), 0.041
    )
    rod("Turntable", "Body", "carbon", (0, 1.552, 0), (0, 1.700, 0), 0.111, 0.098, 16)
    for y in (1.586, 1.620, 1.654):
        rod(
            "Neck bellows",
            "Body",
            "aluminum",
            (0, y, 0),
            (0, y + 0.012, 0),
            0.109,
            sides=16,
        )

    panel(
        "Recessed charge meter",
        "Body",
        "teal",
        [
            (-0.174, 1.441, 0.218),
            (0.203, 1.441, 0.218),
            (0.207, 1.350, 0.212),
            (0.153, 1.310, 0.198),
            (-0.162, 1.310, 0.198),
            (-0.201, 1.353, 0.208),
        ],
        0.038,
        0.018,
    )
    for i, height in enumerate((0.029, 0.043, 0.057, 0.070)):
        round_box(
            "Energy level window",
            "Body",
            "amber",
            (-0.100 + i * 0.068, 1.345 + height / 2, 0.224),
            (0.044, height, 0.020),
            0.009,
        )
    panel(
        "Recess for the heat exchanger",
        "Body",
        "carbon",
        [
            (-0.198, 1.288, 0.194),
            (0.198, 1.288, 0.194),
            (0.152, 1.165, 0.161),
            (-0.152, 1.165, 0.161),
        ],
        0.049,
        0.010,
    )
    for y, z, half_span in (
        (1.190, 0.171, 0.138),
        (1.214, 0.181, 0.148),
        (1.238, 0.191, 0.158),
        (1.262, 0.201, 0.168),
    ):
        panel(
            "Angled radiator louver",
            "Body",
            "aluminum",
            [
                (-half_span, y + 0.010, z),
                (half_span, y + 0.010, z),
                (half_span - 0.012, y - 0.003, z + 0.012),
                (-half_span + 0.012, y - 0.003, z + 0.012),
            ],
            0.021,
            0.003,
        )

    round_box(
        "Cell cradle", "Body", "teal", (0, 1.306, -0.237), (0.510, 0.488, 0.102), 0.050
    )
    for x, top, radius in ((-0.137, 1.692, 0.105), (0.104, 1.563, 0.090)):
        bottom = 1.055
        shell(
            "Enamel capacitor can",
            "Body",
            "gold",
            (x, bottom, -0.284),
            [
                (0.010, radius * 0.72, radius * 0.69, 0),
                (0.050, radius, radius, 0),
                (top - bottom - 0.063, radius, radius, 0),
                (top - bottom - 0.025, radius * 0.78, radius * 0.78, 0),
            ],
            segments=20,
        )
        for y in (bottom + 0.053, top - 0.091):
            rod(
                "Cell retaining collar",
                "Body",
                "porcelain",
                (x, y, -0.284),
                (x, y + 0.048, -0.284),
                radius * 1.066,
                sides=20,
            )
        rod(
            "Insulated terminal",
            "Body",
            "teal",
            (x, top - 0.036, -0.284),
            (x, top, -0.284),
            radius * 0.69,
            sides=16,
        )
        rod(
            "Live contact",
            "Body",
            "amber",
            (x, top, -0.284),
            (x, top + 0.021, -0.284),
            radius * 0.41,
            sides=14,
        )
    for i in range(3):
        y = 1.235 + i * 0.048
        round_box(
            "Rear charge lights",
            "Body",
            "amber",
            (-0.137, y, -0.392),
            (0.082, 0.022, 0.019),
            0.008,
        )

    shell(
        "Panoramic receiver housing",
        "Head",
        "porcelain",
        (0, 1.868, 0.002),
        [
            (-0.208, 0.154, 0.126, 0.026),
            (-0.178, 0.227, 0.173, 0.024),
            (-0.082, 0.264, 0.209, 0.019),
            (0.099, 0.276, 0.195, -0.005),
            (0.163, 0.237, 0.163, -0.020),
            (0.183, 0.171, 0.113, -0.031),
        ],
        0.48,
        28,
    )
    shell(
        "Gold screen surround",
        "Head",
        "gold",
        (0, 1.868, 0.140),
        [
            (-0.168, 0.167, 0.074, -0.021),
            (-0.137, 0.226, 0.107, -0.006),
            (-0.064, 0.254, 0.123, 0),
            (0.092, 0.263, 0.117, 0.002),
            (0.138, 0.224, 0.085, -0.014),
            (0.147, 0.157, 0.073, -0.024),
        ],
        0.48,
        28,
    )
    round_box(
        "Set-in smoked glass",
        "Head",
        "black",
        (0, 1.876, 0.227),
        (0.433, 0.244, 0.089),
        0.041,
    )
    joint("ScreenLenses", "Head", (0, 1.901, 0.278))
    joint("ScreenRest", "Head", (0, 1.901, 0.230))
    for side in (-1, 1):
        x = side * 0.103
        panel(
            "Machined optical aperture",
            "ScreenLenses",
            "aluminum",
            [
                (x - 0.054, 1.925, 0.286),
                (x - 0.029, 1.951, 0.292),
                (x + 0.041, 1.943, 0.292),
                (x + 0.053, 1.913, 0.287),
                (x + 0.036, 1.861, 0.287),
                (x - 0.032, 1.861, 0.286),
            ],
            0.025,
            0.009,
        )
        from rival_eyes import lens

        lens(
            (x, 1.905, 0.315),
            (0.038, 0.032),
            "teal",
            style="signal",
            group="ScreenLenses",
        )
        round_box(
            "Sleeping pixel row",
            "ScreenRest",
            "iris_blue",
            (x, 1.901, 0.230),
            (0.085, 0.016, 0.010),
            0.004,
        )
    for x in (-0.032, 0, 0.032):
        round_box(
            "Audio transducer grille",
            "Head",
            "blue",
            (x, 1.823, 0.273),
            (0.025, 0.008, 0.010),
            0.002,
        )

    rod(
        "Receiver mount",
        "Head",
        "teal",
        (0.215, 1.902, -0.046),
        (0.291, 1.902, -0.046),
        0.101,
        0.088,
        20,
    )
    rod(
        "Receiver dial",
        "Head",
        "gold",
        (0.290, 1.902, -0.046),
        (0.313, 1.902, -0.046),
        0.067,
        0.060,
        16,
    )
    rod(
        "Receiver stud",
        "Head",
        "porcelain",
        (0.313, 1.902, -0.046),
        (0.328, 1.902, -0.046),
        0.028,
        0.024,
    )
    rod(
        "Telescoping feeler",
        "Head",
        "gold",
        (-0.194, 2.002, -0.109),
        (-0.269, 2.142, -0.141),
        0.027,
        0.015,
    )
    rod(
        "Tuned aerial",
        "Head",
        "aluminum",
        (-0.269, 2.142, -0.141),
        (-0.282, 2.187, -0.150),
        0.015,
        0.010,
    )
    ellipse(
        "Aerial cap", "Head", "amber", (-0.282, 2.184, -0.150), (0.052, 0.056, 0.052)
    )
    for y in (1.845, 1.884, 1.923):
        round_box(
            "Receiver cooling slot",
            "Head",
            "aluminum",
            (0, y, -0.184),
            (0.224, 0.019, 0.021),
            0.007,
        )

    for side, tag in [(-1, "Left"), (1, "Right")]:
        shoulder = (side * 0.3289, 1.57, -0.010)
        elbow = (side * 0.3956, 1.28, 0.020)
        palm = (side * 0.4188, 1.0654, 0.060)
        hip = (side * 0.16192, 0.971, -0.005)
        knee = (side * 0.20722, 0.55347, 0.065)
        ankle = (side * 0.2224, 0.150, -0.043)
        arm, forearm, thigh, shin, foot = (
            tag + name for name in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        joint(arm, "Body", shoulder)
        joint(forearm, arm, elbow)
        joint(thigh, "Body", hip)
        joint(shin, thigh, knee)
        joint(foot, shin, ankle)

        for group, a, b, radius in [
            (arm, shoulder, elbow, 0.075),
            (forearm, elbow, palm, 0.071),
            (thigh, hip, knee, 0.084),
            (shin, knee, ankle, 0.085),
        ]:
            rod("Load-bearing link", group, "teal", a, b, radius, sides=12)
            shaft_a = (a[0] - side * radius * 0.91, a[1], a[2])
            shaft_b = (a[0] + side * radius * 1.31, a[1], a[2])
            rod(
                "Bearing housing",
                group,
                "carbon",
                shaft_a,
                shaft_b,
                radius * 1.05,
                sides=16,
            )
            rod(
                "Bearing race",
                group,
                "aluminum",
                (a[0] + side * radius * 1.24, a[1], a[2]),
                (a[0] + side * radius * 1.41, a[1], a[2]),
                radius * 0.81,
                sides=16,
            )
            rod(
                "Hex axle retainer",
                group,
                "teal",
                (a[0] + side * radius * 1.39, a[1], a[2]),
                (a[0] + side * radius * 1.54, a[1], a[2]),
                radius * 0.48,
                sides=6,
            )
            for section, material, thickness in (
                (0.12, "aluminum", radius * 0.39),
                (0.41, "carbon", radius * 0.24),
            ):
                rear_link = Vector(a).lerp(Vector(b), section)
                rear_tip = Vector(a).lerp(Vector(b), section + 0.31)
                rear_link.z -= radius
                rear_tip.z -= radius
                rod(
                    "Joint damper",
                    group,
                    material,
                    rear_link,
                    rear_tip,
                    thickness,
                    sides=10,
                )

        android_casing(
            "Pressed shoulder shroud",
            arm,
            "gold",
            shoulder,
            elbow,
            [
                (-0.26, 0.079, 0.074, 0),
                (-0.10, 0.126, 0.112, 0),
                (0.16, 0.139, 0.125, 0),
                (0.47, 0.119, 0.112, 0),
                (0.77, 0.084, 0.086, 0),
                (0.81, 0.071, 0.073, 0),
            ],
        )
        android_casing(
            "Shoulder panel lap",
            arm,
            "carbon",
            shoulder,
            elbow,
            [(0.43, 0.125, 0.115, 0), (0.49, 0.121, 0.113, 0)],
            0.65,
        )
        outer = shoulder[0] + side * 0.143
        rod(
            "Shoulder service cap",
            arm,
            "porcelain",
            (outer - side * 0.031, 1.537, 0.004),
            (outer + side * 0.015, 1.537, 0.004),
            0.052,
            0.046,
            16,
        )
        android_casing(
            "Protective gauntlet",
            forearm,
            "porcelain",
            elbow,
            palm,
            [
                (0.17, 0.082, 0.084, 0),
                (0.28, 0.106, 0.116, 0.001),
                (0.53, 0.122, 0.126, 0.009),
                (0.88, 0.108, 0.111, 0.007),
                (1.01, 0.091, 0.085, 0.007),
            ],
        )
        android_casing(
            "Gauntlet panel lap",
            forearm,
            "teal",
            elbow,
            palm,
            [(0.75, 0.116, 0.119, 0.009), (0.80, 0.114, 0.117, 0.009)],
            0.65,
        )
        round_box(
            "Palm grip",
            forearm,
            "teal",
            (palm[0], 1.035, 0.081),
            (0.184, 0.126, 0.162),
            0.036,
            -side * 8,
        )
        for i in range(3):
            round_box(
                "Finger pads",
                forearm,
                "gold",
                (palm[0] + (i - 1) * 0.050, 1.016, 0.148),
                (0.034, 0.063, 0.033),
                0.011,
            )
        round_box(
            "Opposable gripper",
            forearm,
            "teal",
            (palm[0] - side * 0.078, 1.050, 0.142),
            (0.057, 0.082, 0.086),
            0.019,
            side * 16,
        )

        android_casing(
            "Thigh fairing",
            thigh,
            "porcelain",
            hip,
            knee,
            [
                (0.17, 0.082, 0.077, 0),
                (0.27, 0.105, 0.104, 0),
                (0.62, 0.112, 0.119, 0.013),
                (0.83, 0.096, 0.098, 0.009),
                (0.88, 0.080, 0.082, 0),
            ],
        )
        rod(
            "Knee bumper",
            shin,
            "gold",
            (knee[0], knee[1], 0.111),
            (knee[0], knee[1], 0.166),
            0.083,
            0.070,
            14,
        )
        android_casing(
            "Flared ankle shield",
            shin,
            "porcelain",
            knee,
            ankle,
            [
                (0.16, 0.075, 0.070, 0),
                (0.33, 0.096, 0.105, 0.015),
                (0.68, 0.121, 0.118, 0.012),
                (0.89, 0.109, 0.089, -0.003),
                (0.94, 0.084, 0.076, -0.004),
            ],
        )
        android_casing(
            "Ankle shield lap",
            shin,
            "carbon",
            knee,
            ankle,
            [(0.60, 0.118, 0.117, 0.012), (0.66, 0.123, 0.122, 0.012)],
            0.65,
        )
        shell(
            "Cushioned lug sole",
            foot,
            "teal",
            (ankle[0], 0, 0.065),
            [
                (0, 0.133, 0.196, 0),
                (0.023, 0.155, 0.217, 0),
                (0.073, 0.155, 0.216, 0),
                (0.085, 0.132, 0.196, 0),
            ],
            0.42,
            20,
        )
        shell(
            "Formed toe guard",
            foot,
            "gold",
            (ankle[0], 0, 0.065),
            [
                (0.063, 0.140, 0.205, 0),
                (0.115, 0.142, 0.203, 0),
                (0.165, 0.119, 0.176, -0.021),
                (0.194, 0.082, 0.126, -0.039),
            ],
            0.47,
            20,
        )
        for z in (-0.073, 0.019, 0.111, 0.201):
            round_box(
                "Sole grip rib",
                foot,
                "carbon",
                (ankle[0], 0.038, z),
                (0.315, 0.034, 0.037),
                0.009,
            )
        round_box(
            "Instep clip",
            foot,
            "porcelain",
            (ankle[0], 0.162, 0.132),
            (0.218, 0.051, 0.162),
            0.021,
        )

    round_box(
        "Auxiliary charge module",
        "LeftForearm",
        "gold",
        (-0.411, 1.163, 0.159),
        (0.169, 0.133, 0.076),
        0.027,
        -7,
    )
    rod(
        "Auxiliary socket",
        "LeftForearm",
        "teal",
        (-0.411, 1.165, 0.191),
        (-0.411, 1.165, 0.206),
        0.042,
        0.039,
        14,
    )
    rod(
        "Auxiliary socket light",
        "LeftForearm",
        "amber",
        (-0.411, 1.165, 0.205),
        (-0.411, 1.165, 0.213),
        0.024,
        0.021,
        12,
    )


def insect_carapace(name, group, mat, sections, sides=16):
    vertices = []
    for center, width, height in sections:
        for i in range(sides):
            angle = 2 * math.pi * i / sides
            vertices.append(
                (
                    center[0] + width * math.cos(angle),
                    center[1]
                    + height * math.sin(angle) * (1.0 if i <= sides / 2 else 0.72),
                    center[2],
                )
            )
    faces = [tuple(range(sides))]
    for ring in range(len(sections) - 1):
        for i in range(sides):
            a = ring * sides + i
            b = ring * sides + (i + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(reversed(range(len(vertices) - sides, len(vertices)))))
    obj = mesh(name, group, mat, vertices, faces, True)
    data = bmesh.new()
    data.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(data, faces=list(data.faces))
    data.to_mesh(obj.data)
    data.free()


def insect_limb(name, group, mat, sections, guide=(1, 0, 0)):
    sides = 16
    centers = [Vector(center) for center, _, _ in sections]
    reference = Vector(guide).normalized()
    vertices = []
    for row, (center, (_, width, depth)) in enumerate(zip(centers, sections)):
        tangent = (
            centers[min(row + 1, len(centers) - 1)] - centers[max(0, row - 1)]
        ).normalized()
        outer = (reference - tangent * tangent.dot(reference)).normalized()
        lateral = tangent.cross(outer)
        for step in range(sides):
            angle = step * math.tau / sides
            crest = math.cos(angle)
            # 外向きの背には稜をつくり、内側の関節膜は丸く収める。
            relief = crest + 0.20 * max(0, crest) ** 5
            vertices.append(
                center
                + outer * (width * relief)
                + lateral * (depth * math.sin(angle) * (1 - 0.15 * crest))
            )
    faces = [tuple(reversed(range(sides)))]
    for row in range(len(sections) - 1):
        for step in range(sides):
            a = row * sides + step
            b = row * sides + (step + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    mesh(name, group, mat, vertices, faces, True)


def insect():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.21, 1.26 * 0.43))
    joint("Tail", "Body", (0, 0.90, -1.26 * 0.53))
    insect_carapace(
        "Flexible beetle abdomen",
        "Body",
        "carbon",
        [
            ((0, 0.96, -1.00), 0.075, 0.075),
            ((0, 1.00, -0.89), 0.23, 0.155),
            ((0, 1.02, -0.65), 0.355, 0.245),
            ((0, 1.02, -0.31), 0.395, 0.277),
            ((0, 1.02, 0.06), 0.31, 0.228),
            ((0, 1.05, 0.36), 0.265, 0.19),
            ((0, 1.10, 0.53), 0.195, 0.138),
        ],
    )
    insect_carapace(
        "Saffron pronotum",
        "Body",
        "gold",
        [
            ((0, 1.12, -0.26), 0.267, 0.15),
            ((0, 1.19, -0.18), 0.338, 0.168),
            ((0, 1.24, 0.07), 0.373, 0.203),
            ((0, 1.25, 0.29), 0.337, 0.20),
            ((0, 1.25, 0.47), 0.263, 0.151),
            ((0, 1.24, 0.55), 0.189, 0.104),
        ],
    )
    insect_carapace(
        "Retracting tail cap",
        "Tail",
        "teal",
        [
            ((0, 0.93, -1.093), 0.061, 0.035),
            ((0, 0.941, -1.075), 0.135, 0.082),
            ((0, 0.96, -0.99), 0.18, 0.126),
            ((0, 0.98, -0.85), 0.186, 0.131),
        ],
    )
    insect_carapace(
        "Beetle helmet",
        "Head",
        "carbon",
        [
            ((0, 1.27, 0.48), 0.169, 0.143),
            ((0, 1.29, 0.56), 0.253, 0.223),
            ((0, 1.30, 0.72), 0.28, 0.235),
            ((0, 1.29, 0.84), 0.226, 0.184),
            ((0, 1.27, 0.94), 0.145, 0.115),
            ((0, 1.26, 0.965), 0.071, 0.065),
        ],
    )
    insect_carapace(
        "Clypeus",
        "Head",
        "teal",
        [
            ((0, 1.217, 0.845), 0.173, 0.103),
            ((0, 1.217, 0.935), 0.146, 0.093),
            ((0, 1.227, 0.979), 0.090, 0.052),
            ((0, 1.232, 0.988), 0.057, 0.033),
        ],
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        for x, y, z in (
            (0.351, 1.006, -0.19),
            (0.391, 1.007, -0.33),
            (0.368, 1.008, -0.48),
        ):
            ellipse(
                "Abdominal spiracle",
                "Body",
                "teal",
                (side * x, y, z),
                (0.039, 0.052, 0.074),
                side * 22,
            )
        insect_carapace(
            "Folded hindwing beneath the elytron",
            "Body",
            "teal",
            [
                ((side * 0.234, 1.135, -1.084), 0.047, 0.018),
                ((side * 0.296, 1.160, -0.909), 0.116, 0.031),
                ((side * 0.343, 1.186, -0.663), 0.144, 0.041),
                ((side * 0.306, 1.210, -0.390), 0.138, 0.039),
                ((side * 0.256, 1.249, -0.236), 0.060, 0.029),
            ],
        )
        wing = tag + "Wing"
        outer = tag + "Outer"
        root = (side * 0.24, 1.21, -0.31)
        hinge = (side * 0.31, 1.28, -0.59)
        joint(wing, "Body", root)
        joint(outer, wing, hinge)
        ellipse("Wing root membrane", "Body", "carbon", root, (0.20, 0.15, 0.24))
        # 外翼が開いても付け根で内翼と重なるようにする。
        ellipse("Elytron fold", wing, "teal", hinge, (0.188, 0.124, 0.234))
        wing_sections = [
            (
                wing,
                [
                    ((side * 0.304, 1.283, -0.674), 0.107, 0.060),
                    ((side * 0.290, 1.295, -0.585), 0.191, 0.106),
                    ((side * 0.263, 1.318, -0.385), 0.223, 0.154),
                    ((side * 0.228, 1.333, -0.167), 0.193, 0.129),
                    ((side * 0.197, 1.318, 0.015), 0.128, 0.062),
                ],
            ),
            (
                outer,
                [
                    ((side * 0.198, 1.118, -1.188), 0.021, 0.013),
                    ((side * 0.254, 1.151, -1.110), 0.077, 0.046),
                    ((side * 0.302, 1.193, -0.985), 0.143, 0.075),
                    ((side * 0.326, 1.240, -0.780), 0.177, 0.110),
                    ((side * 0.310, 1.275, -0.603), 0.114, 0.094),
                    ((side * 0.303, 1.287, -0.545), 0.069, 0.056),
                ],
            ),
        ]
        for group, sections in wing_sections:
            insect_carapace("Sculpted elytron", group, "gold", sections, sides=24)
            # 鞘翅の断面に沿わせて、隆条が開閉中も殻から離れないようにする。
            for offset, width in ((-0.42, 0.008), (0.26, 0.010), (0.71, 0.007)):
                ridge = [
                    (
                        x + side * offset * radius,
                        y + height * math.sqrt(1 - offset**2) + 0.003,
                        z,
                    )
                    for (x, y, z), radius, height in sections[1:-1]
                ]
                for start, end in zip(ridge, ridge[1:]):
                    rod("Elytron stria", group, "orange", start, end, width, width, 8)

        ear = tag + "Ear"
        joint(ear, "Head", (side * 0.16, 1.41, 0.63))
        antenna = [
            (side * x, y, z)
            for x, y, z in [
                (0.152, 1.44, 0.68),
                (0.194, 1.64, 0.71),
                (0.248, 1.82, 0.77),
                (0.319, 1.93, 0.84),
                (0.368, 1.94, 0.89),
            ]
        ]
        for (start, end), (width, tip) in zip(
            zip(antenna, antenna[1:]),
            [
                (0.047, 0.034),
                (0.034, 0.027),
                (0.027, 0.022),
                (0.022, 0.017),
            ],
        ):
            rod("Swept antenna", ear, "carbon", start, end, width, tip, 10)
        ellipse("Antenna socket", "Head", "gold", antenna[0], (0.144, 0.132, 0.135))
        ellipse(
            "Antennal club", ear, "gold", antenna[-1], (0.085, 0.061, 0.112), side * 43
        )
        ellipse(
            "Antenna marker",
            ear,
            "lime",
            (side * 0.391, 1.966, 0.923),
            (0.047, 0.035, 0.048),
        )

        from rival_eyes import lens

        ellipse(
            "Painted shell rim",
            "Head",
            "gold",
            (side * 0.168, 1.353, 0.872),
            (0.232, 0.238, 0.180),
            -side * 13,
        )
        lens(
            (side * 0.166, 1.357, 0.964),
            (0.085, 0.091),
            "leaf",
            yaw=side * 15,
            style="stamp",
        )
        insect_carapace(
            "Paired rounded mandible",
            "Head",
            "gold",
            [
                ((side * 0.139, 1.200, 0.895), 0.062, 0.051),
                ((side * 0.124, 1.177, 0.948), 0.045, 0.044),
                ((side * 0.088, 1.179, 0.992), 0.032, 0.031),
                ((side * 0.051, 1.192, 1.002), 0.018, 0.016),
            ],
            sides=12,
        )

        arm = tag + "Arm"
        forearm = tag + "Forearm"
        shoulder = (side * 0.302, 1.14, 0.369)
        wrist = (side * 0.57, 1.31, 0.62)
        joint(arm, "Body", shoulder)
        joint(forearm, arm, wrist)
        insect_limb(
            "Flared foreleg coxa",
            arm,
            "gold",
            [
                ((side * 0.237, 1.131, 0.344), 0.066, 0.076),
                ((side * 0.317, 1.163, 0.377), 0.124, 0.108),
                ((side * 0.391, 1.196, 0.427), 0.119, 0.099),
                ((side * 0.473, 1.246, 0.509), 0.081, 0.072),
                ((side * 0.533, 1.289, 0.573), 0.056, 0.058),
                (wrist, 0.048, 0.052),
            ],
            guide=(side * 0.24, 1, 0),
        )
        insect_carapace(
            "Folded digging tibia",
            forearm,
            "gold",
            [
                ((side * 0.550, 1.29, 0.556), 0.062, 0.068),
                ((side * 0.573, 1.268, 0.617), 0.101, 0.098),
                ((side * 0.579, 1.235, 0.702), 0.122, 0.105),
                ((side * 0.552, 1.195, 0.785), 0.124, 0.085),
                ((side * 0.500, 1.164, 0.858), 0.092, 0.060),
                ((side * 0.445, 1.144, 0.893), 0.044, 0.031),
            ],
        )
        insect_limb(
            "Curved foreleg spur",
            forearm,
            "teal",
            [
                ((side * 0.582, 1.218, 0.745), 0.060, 0.055),
                ((side * 0.570, 1.177, 0.833), 0.074, 0.043),
                ((side * 0.545, 1.152, 0.920), 0.051, 0.035),
                ((side * 0.500, 1.152, 0.997), 0.025, 0.020),
                ((side * 0.455, 1.179, 1.038), 0.004, 0.004),
            ],
            guide=(side, 0.3, 0),
        )
        insect_limb(
            "Outer tibial thorn",
            forearm,
            "teal",
            [
                ((side * 0.639, 1.252, 0.714), 0.045, 0.043),
                ((side * 0.677, 1.246, 0.771), 0.043, 0.034),
                ((side * 0.694, 1.250, 0.828), 0.027, 0.021),
                ((side * 0.691, 1.271, 0.888), 0.004, 0.004),
            ],
            guide=(0, 1, 0),
        )

        for rear in (False, True):
            leg = tag + ("RearLeg" if rear else "Leg")
            shin = tag + ("RearShin" if rear else "Shin")
            hip = (side * 0.65 * 0.42, 1.02 - 0.073, (-0.39 if rear else 0.37) * 1.26)
            knee = (side * 0.65 * 0.55, 1.02 * 0.51, (-0.27 if rear else 0.42) * 1.26)
            foot = (side * 0.409, 0.087, (-0.50 if rear else 0.35) * 1.26)
            joint(leg, "Body", hip)
            joint(shin, leg, knee)
            hip_position, knee_position, foot_position = map(Vector, (hip, knee, foot))
            out = Vector((side, 0, 0))
            back = Vector((0, 0, -0.024 if rear else 0.020))
            insect_limb(
                "Chitin skirt and femur",
                leg,
                "gold",
                [
                    (
                        hip_position.lerp(knee_position, -0.19) - out * 0.035,
                        0.062,
                        0.084,
                    ),
                    (hip_position + out * 0.021, 0.108, 0.114),
                    (
                        hip_position.lerp(knee_position, 0.23) + out * 0.047 + back,
                        0.109,
                        0.102,
                    ),
                    (
                        hip_position.lerp(knee_position, 0.53) + out * 0.032 + back,
                        0.087,
                        0.079,
                    ),
                    (
                        hip_position.lerp(knee_position, 0.81) + out * 0.015,
                        0.063,
                        0.059,
                    ),
                    (knee_position, 0.053, 0.050),
                ],
                guide=(side, 0, 0.25),
            )
            insect_limb(
                "Hooked tibial shell",
                shin,
                "teal",
                [
                    (knee_position.lerp(foot_position, -0.11), 0.044, 0.049),
                    (knee_position, 0.066, 0.063),
                    (
                        knee_position.lerp(foot_position, 0.22) + out * 0.020 - back,
                        0.080,
                        0.061,
                    ),
                    (
                        knee_position.lerp(foot_position, 0.48) + out * 0.026 - back,
                        0.068,
                        0.049,
                    ),
                    (
                        knee_position.lerp(foot_position, 0.78) + out * 0.010,
                        0.049,
                        0.042,
                    ),
                    (foot_position, 0.040, 0.035),
                ],
                guide=(side, 0, -0.4),
            )
            pad_x, _, pad_z = foot
            insect_carapace(
                "Tarsal base",
                shin,
                "gold",
                [
                    ((pad_x, 0.059, pad_z - 0.073), 0.057, 0.043),
                    ((pad_x, 0.067, pad_z + 0.001), 0.074, 0.057),
                    ((pad_x, 0.050, pad_z + 0.083), 0.070, 0.045),
                ],
                sides=12,
            )
            for toe in (-1, 1):
                insect_limb(
                    "Tarsal claw",
                    shin,
                    "gold",
                    [
                        ((pad_x + toe * 0.030, 0.059, pad_z + 0.033), 0.030, 0.024),
                        ((pad_x + toe * 0.045, 0.057, pad_z + 0.094), 0.027, 0.020),
                        ((pad_x + toe * 0.056, 0.043, pad_z + 0.143), 0.019, 0.017),
                        ((pad_x + toe * 0.063, 0.019, pad_z + 0.170), 0.009, 0.009),
                    ],
                    guide=(toe, 0, 0),
                )


def ocean_skin(name, group, mat, sections, guide=(1, 0, 0), sides=20):
    keys = [(*center, across, depth) for center, across, depth in sections]
    # 制御点の中間にも断面を足し、ひれの縁をなめらかにする。
    stations = []
    for index in range(len(keys) - 1):
        previous = keys[max(0, index - 1)]
        start, end = keys[index : index + 2]
        following = keys[min(len(keys) - 1, index + 2)]
        stations.append(start)
        stations.append(
            tuple(
                (9 * (p1 + p2) - p0 - p3) / 16
                for p0, p1, p2, p3 in zip(previous, start, end, following)
            )
        )
    stations.append(keys[-1])
    centers = [Vector(station[:3]) for station in stations]
    vertices = []
    across_guide = Vector(guide)
    for index, center in enumerate(centers):
        first_radius, second_radius = stations[index][3:]

        tangent = (
            centers[min(index + 1, len(centers) - 1)] - centers[max(index - 1, 0)]
        ).normalized()
        first = (across_guide - tangent * tangent.dot(across_guide)).normalized()
        second = tangent.cross(first)
        for step in range(sides):
            angle = step * math.tau / sides
            vertices.append(
                centers[index]
                + first * (first_radius * math.cos(angle))
                + second * (second_radius * math.sin(angle))
            )
    faces = [tuple(reversed(range(sides)))]
    for row in range(len(stations) - 1):
        for step in range(sides):
            a = row * sides + step
            b = row * sides + (step + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    return mesh(name, group, mat, vertices, faces, True)


def ocean_photophore(name, group, center, size):
    x, y, z = center
    width, height, depth = (axis / 2 for axis in size)
    ocean_skin(
        name,
        group,
        "blue",
        [
            ((x, y - height, z), width * 0.1, depth * 0.1),
            ((x, y, z), width, depth),
            ((x, y + height, z), width * 0.1, depth * 0.1),
        ],
        sides=12,
    )


def ocean():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.0, 0.5891))
    joint("Tail", "Body", (0, 0.69, -0.7261))
    for side, tag in [(-1, "Left"), (1, "Right")]:
        joint(tag + "Leg", "Body", (side * 0.357, 0.737, 0.5069))
        joint(tag + "Shin", tag + "Leg", (side * 0.4675, 0.4131, 0.5754))
        joint(tag + "RearLeg", "Body", (side * 0.357, 0.737, -0.5343))
        joint(tag + "RearShin", tag + "RearLeg", (side * 0.4675, 0.4131, -0.3699))
    joint("Jaw", "Head", (0, 1.02, 0.84))
    joint("LeftWing", "Body", (-0.285, 1.10, -0.039))
    joint("RightWing", "Body", (0.285, 1.10, -0.039))

    ocean_skin(
        "Reefback mantle",
        "Body",
        "ocean",
        [
            ((0, 0.85, -0.81), 0.072, 0.075),
            ((0, 0.89, -0.68), 0.212, 0.138),
            ((0, 0.96, -0.43), 0.359, 0.215),
            ((0, 0.99, -0.12), 0.494, 0.273),
            ((0, 1.01, 0.18), 0.491, 0.258),
            ((0, 1.03, 0.42), 0.401, 0.205),
            ((0, 1.04, 0.58), 0.315, 0.145),
        ],
        sides=32,
    )
    ocean_skin(
        "Pale ventral keel",
        "Body",
        "teal",
        [
            ((0, 0.83, -0.64), 0.113, 0.065),
            ((0, 0.86, -0.37), 0.269, 0.126),
            ((0, 0.87, 0.01), 0.378, 0.182),
            ((0, 0.89, 0.28), 0.368, 0.166),
            ((0, 0.91, 0.53), 0.248, 0.110),
        ],
    )
    ocean_skin(
        "Rounded forebody",
        "Head",
        "ocean",
        [
            ((0, 1.03, 0.39), 0.276, 0.172),
            ((0, 1.07, 0.53), 0.371, 0.237),
            ((0, 1.09, 0.72), 0.439, 0.258),
            ((0, 1.09, 0.87), 0.411, 0.231),
            ((0, 1.08, 0.98), 0.322, 0.181),
            ((0, 1.085, 1.052), 0.197, 0.114),
            ((0, 1.09, 1.083), 0.030, 0.035),
        ],
        sides=32,
    )
    ocean_skin(
        "Recessed mouth seam",
        "Head",
        "black",
        [
            ((-0.272, 1.037, 1.006), 0.014, 0.012),
            ((-0.200, 1.010, 1.052), 0.019, 0.041),
            ((-0.116, 0.995, 1.076), 0.025, 0.047),
            ((0, 0.991, 1.081), 0.030, 0.054),
            ((0.116, 0.995, 1.076), 0.025, 0.047),
            ((0.200, 1.010, 1.052), 0.019, 0.041),
            ((0.272, 1.037, 1.006), 0.014, 0.012),
        ],
        guide=(0, 1, 0),
        sides=16,
    )
    ocean_skin(
        "Moving lower lip",
        "Jaw",
        "teal",
        [
            ((0, 0.946, 0.75), 0.301, 0.036),
            ((0, 0.942, 0.88), 0.293, 0.092),
            ((0, 0.950, 0.99), 0.253, 0.074),
            ((0, 0.964, 1.076), 0.166, 0.032),
            ((0, 0.977, 1.102), 0.025, 0.012),
        ],
    )
    ocean_skin(
        "Dark mouth floor",
        "Jaw",
        "black",
        [
            ((0, 0.98, 0.805), 0.189, 0.026),
            ((0, 1.007, 0.895), 0.224, 0.025),
            ((0, 0.986, 0.992), 0.201, 0.023),
            ((0, 0.981, 1.078), 0.101, 0.011),
        ],
        sides=14,
    )
    ellipse("Tongue", "Jaw", "violet", (0, 0.989, 1.028), (0.178, 0.036, 0.108))

    ocean_skin(
        "Curved lure",
        "Head",
        "teal",
        [
            ((0, 1.262, 0.57), 0.117, 0.088),
            ((0, 1.355, 0.59), 0.091, 0.062),
            ((0.014, 1.433, 0.66), 0.063, 0.044),
            ((0.038, 1.473, 0.75), 0.037, 0.032),
            ((0.047, 1.469, 0.85), 0.030, 0.028),
            ((0.044, 1.423, 0.94), 0.034, 0.034),
        ],
        sides=12,
    )
    ocean_skin(
        "Lure capsule",
        "Head",
        "teal",
        [
            ((0.045, 1.436, 0.907), 0.029, 0.028),
            ((0.044, 1.414, 0.950), 0.067, 0.059),
            ((0.044, 1.385, 0.991), 0.059, 0.048),
            ((0.044, 1.366, 1.024), 0.018, 0.018),
        ],
        sides=18,
    )
    ocean_skin(
        "Lure photophore",
        "Head",
        "blue",
        [
            ((0.043, 1.420, 0.990), 0.012, 0.010),
            ((0.044, 1.396, 1.013), 0.035, 0.016),
            ((0.044, 1.372, 1.027), 0.025, 0.010),
            ((0.044, 1.361, 1.027), 0.007, 0.005),
        ],
        sides=14,
    )

    ocean_skin(
        "Dorsal sail",
        "Body",
        "teal",
        [
            ((0, 1.245, 0.161), 0.048, 0.017),
            ((0, 1.295, 0.049), 0.065, 0.081),
            ((0, 1.293, -0.107), 0.058, 0.096),
            ((0, 1.224, -0.295), 0.054, 0.105),
            ((0, 1.123, -0.487), 0.044, 0.078),
            ((0, 0.998, -0.647), 0.023, 0.022),
        ],
        sides=14,
    )

    # 腹びれと胸びれを別の関節に分け、上下にあおったときも形を保つ。
    for side, tag in [(-1, "Left"), (1, "Right")]:

        def fin(name, group, mat, sections, sides=20):
            ocean_skin(
                name,
                tag + group,
                mat,
                [
                    ((side * x, y, z), width, thickness)
                    for (x, y, z), width, thickness in sections
                ],
                guide=(0, 0, 1),
                sides=sides,
            )

        fin(
            "Ray hydrofoil",
            "Wing",
            "teal",
            [
                ((0.24, 0.997, 0.035), 0.425, 0.124),
                ((0.40, 1.031, 0.014), 0.461, 0.112),
                ((0.63, 1.038, -0.044), 0.423, 0.093),
                ((0.83, 1.012, -0.130), 0.354, 0.065),
                ((1.01, 0.969, -0.244), 0.279, 0.046),
                ((1.18, 0.952, -0.387), 0.187, 0.030),
                ((1.30, 0.988, -0.504), 0.081, 0.019),
                ((1.33, 1.003, -0.539), 0.012, 0.008),
            ],
        )
        fin(
            "Violet trailing membrane",
            "Wing",
            "violet",
            [
                ((0.32, 1.023, -0.271), 0.153, 0.046),
                ((0.48, 1.042, -0.273), 0.174, 0.058),
                ((0.69, 1.045, -0.301), 0.163, 0.048),
                ((0.88, 1.016, -0.349), 0.147, 0.036),
                ((1.04, 0.974, -0.413), 0.120, 0.028),
                ((1.21, 0.958, -0.487), 0.073, 0.017),
                ((1.31, 0.991, -0.530), 0.021, 0.010),
            ],
        )
        fin(
            "Pectoral trim tab",
            "Leg",
            "ocean",
            [
                ((0.28, 0.83, 0.413), 0.133, 0.054),
                ((0.38, 0.779, 0.367), 0.148, 0.060),
                ((0.505, 0.699, 0.277), 0.112, 0.042),
                ((0.614, 0.669, 0.169), 0.026, 0.013),
            ],
            sides=14,
        )
        fin(
            "Pelvic trim tab",
            "RearLeg",
            "ocean",
            [
                ((0.215, 0.844, -0.416), 0.192, 0.076),
                ((0.329, 0.803, -0.457), 0.179, 0.070),
                ((0.446, 0.765, -0.534), 0.136, 0.049),
                ((0.55, 0.757, -0.654), 0.029, 0.013),
            ],
            sides=14,
        )

        fin(
            "Pectoral leading ridge",
            "Wing",
            "ocean",
            [
                ((0.38, 1.086, 0.290), 0.069, 0.032),
                ((0.55, 1.101, 0.256), 0.061, 0.028),
                ((0.75, 1.069, 0.155), 0.043, 0.024),
                ((0.94, 1.014, 0.004), 0.034, 0.021),
                ((1.12, 0.973, -0.195), 0.019, 0.011),
                ((1.27, 0.982, -0.419), 0.005, 0.006),
            ],
            sides=14,
        )
        fin(
            "Lateral light canal",
            "Wing",
            "ocean",
            [
                ((0.43, 1.134, 0.069), 0.041, 0.012),
                ((0.59, 1.128, 0.046), 0.039, 0.012),
                ((0.74, 1.102, -0.008), 0.036, 0.010),
                ((0.90, 1.053, -0.103), 0.028, 0.009),
                ((1.04, 1.003, -0.219), 0.022, 0.007),
                ((1.17, 0.982, -0.365), 0.013, 0.006),
            ],
            sides=12,
        )
        for index, (x, y, z) in enumerate(
            [
                (0.48, 1.147, 0.066),
                (0.55, 1.146, 0.053),
                (0.62, 1.138, 0.035),
                (0.69, 1.126, 0.013),
                (0.76, 1.110, -0.017),
                (0.83, 1.089, -0.053),
                (0.90, 1.062, -0.103),
                (0.967, 1.038, -0.152),
                (1.030, 1.017, -0.211),
                (1.087, 1.002, -0.266),
                (1.140, 0.992, -0.330),
            ]
        ):
            size = 0.038 - index * 0.0022
            ocean_photophore(
                "Fin photophore",
                tag + "Wing",
                (side * x, y, z),
                (size * 1.12, 0.014, size * 0.72),
            )

        for x, y, z, size in [
            (0.197, 1.254, 0.063, 0.094),
            (0.160, 1.253, -0.047, 0.074),
            (0.129, 1.237, -0.162, 0.059),
            (0.101, 1.207, -0.273, 0.045),
            (0.079, 1.160, -0.387, 0.034),
        ]:
            ocean_photophore(
                "Dorsal photophore",
                "Body",
                (side * x, y, z),
                (size, 0.022, size * 0.49),
            )

        for x, y, z, length in [
            (0.386, 1.040, 0.844, 0.092),
            (0.415, 1.065, 0.777, 0.129),
            (0.433, 1.086, 0.708, 0.151),
        ]:
            ocean_skin(
                "Gill fold",
                "Head",
                "ocean",
                [
                    ((side * (x - 0.003), y + length * 0.52, z - 0.033), 0.006, 0.006),
                    ((side * (x + 0.019), y + length * 0.08, z - 0.011), 0.016, 0.014),
                    ((side * (x + 0.011), y - length * 0.31, z + 0.011), 0.015, 0.010),
                    ((side * (x - 0.010), y - length * 0.55, z + 0.024), 0.004, 0.004),
                ],
                guide=(0, 0, 1),
                sides=12,
            )
            ocean_skin(
                "Gill opening",
                "Head",
                "black",
                [
                    ((side * (x + 0.012), y + length * 0.36, z - 0.021), 0.004, 0.004),
                    ((side * (x + 0.022), y + length * 0.03, z + 0.004), 0.008, 0.005),
                    ((side * x, y - length * 0.46, z + 0.031), 0.004, 0.004),
                ],
                guide=(0, 0, 1),
                sides=10,
            )

        from rival_eyes import lens

        ellipse(
            "Integrated eye roll",
            "Head",
            "ocean",
            (side * 0.265, 1.163, 0.981),
            (0.246, 0.219, 0.170),
            -side * 20,
        )
        lens(
            (side * 0.267, 1.163, 1.066),
            (0.069, 0.073),
            "ocean",
            yaw=side * 23,
            style="stamp",
        )
        for index in range(4):
            ocean_photophore(
                "Subocular photophore",
                "Head",
                (
                    side * (0.296 + index * 0.027),
                    1.064 - index * 0.006,
                    1.003 - index * 0.023,
                ),
                (0.031 - index * 0.004, 0.017, 0.025),
            )

    ocean_skin(
        "Tapering tail",
        "Tail",
        "ocean",
        [
            ((0, 0.848, -0.670), 0.137, 0.111),
            ((0.001, 0.826, -0.807), 0.125, 0.093),
            ((0.003, 0.814, -0.971), 0.092, 0.062),
            ((0.021, 0.863, -1.136), 0.070, 0.049),
            ((0.056, 0.946, -1.277), 0.057, 0.041),
            ((0.072, 1.009, -1.402), 0.041, 0.037),
            ((0.066, 1.028, -1.510), 0.028, 0.029),
        ],
        sides=16,
    )
    ocean_skin(
        "Ventral caudal lobe",
        "Tail",
        "teal",
        [
            ((0.065, 1.039, -1.468), 0.029, 0.030),
            ((0.083, 0.982, -1.507), 0.033, 0.059),
            ((0.102, 0.918, -1.549), 0.022, 0.051),
            ((0.131, 0.889, -1.599), 0.012, 0.026),
            ((0.153, 0.883, -1.632), 0.004, 0.007),
        ],
        sides=14,
    )
    ocean_skin(
        "Tail crown",
        "Tail",
        "teal",
        [
            ((0.067, 0.970, -1.418), 0.028, 0.079),
            ((0.063, 1.024, -1.459), 0.037, 0.147),
            ((0.052, 1.108, -1.450), 0.028, 0.117),
            ((0.043, 1.194, -1.487), 0.019, 0.053),
            ((0.042, 1.220, -1.512), 0.009, 0.015),
        ],
        sides=16,
    )
    ocean_skin(
        "Tail crown light",
        "Tail",
        "blue",
        [
            ((0.072, 1.056, -1.532), 0.009, 0.007),
            ((0.067, 1.103, -1.538), 0.018, 0.013),
            ((0.053, 1.155, -1.523), 0.016, 0.011),
            ((0.044, 1.200, -1.514), 0.008, 0.008),
        ],
        sides=10,
    )


def bird_skin(name, group, mat, sections, guide=(1, 0, 0), sides=16, twist=0, bias=0):
    centers = [Vector(center) for center, _, _ in sections]
    reference = Vector(guide)
    vertices = []
    for index, (center, (_, wide, thick)) in enumerate(zip(centers, sections)):
        tangent = (
            centers[min(index + 1, len(centers) - 1)] - centers[max(0, index - 1)]
        ).normalized()
        across = (reference - tangent * tangent.dot(reference)).normalized()
        up = tangent.cross(across)
        roll = twist * (index / (len(sections) - 1)) ** 1.5
        across, up = (
            across * math.cos(roll) + up * math.sin(roll),
            up * math.cos(roll) - across * math.sin(roll),
        )
        for step in range(sides):
            angle = step * math.tau / sides
            spread = math.cos(angle)
            vertices.append(
                center
                + across * (wide * spread * (1 + bias * spread))
                + up * (thick * math.sin(angle) * (1 - abs(bias * spread)))
            )
    faces = [tuple(reversed(range(sides)))]
    for row in range(len(sections) - 1):
        for step in range(sides):
            a = row * sides + step
            b = row * sides + (step + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    return mesh(name, group, mat, vertices, faces, True)


def bird_vane(
    name, group, mat, start, end, breadth, guide, camber, *, twist=0, bias=0, relief=1
):
    root, tip = Vector(start), Vector(end)
    arc = Vector(camber)
    bird_skin(
        name,
        group,
        mat,
        [
            (root, breadth * 0.51, 0.026 * relief),
            (root.lerp(tip, 0.22) + arc * 0.65, breadth, 0.037 * relief),
            (root.lerp(tip, 0.50) + arc, breadth * 0.88, 0.029 * relief),
            (root.lerp(tip, 0.73) + arc * 0.81, breadth * 0.65, 0.021 * relief),
            (root.lerp(tip, 0.89) + arc * 0.39, breadth * 0.34, 0.011 * relief),
            (tip, 0.004, 0.003 * relief),
        ],
        guide,
        12,
        twist,
        bias,
    )


def bird_lens(name, mat, center, size, gaze):
    location = Vector(center)
    width, height, depth = (axis / 2 for axis in size)
    right = gaze.cross(Vector((0, 1, 0)))
    rings = 8 if width > 0.07 else 6
    sections = []
    for index in range(rings + 1):
        angle = math.pi * index / rings
        radius = max(0.012, math.sin(angle))
        sections.append(
            (
                location - gaze * (depth * math.cos(angle)),
                width * radius,
                height * radius,
            )
        )
    bird_skin(name, "Head", mat, sections, right, 20 if width > 0.07 else 16)


def bird_breast_coverts(surface):
    cross_section = (-1, -0.69, -0.33, 0, 0.33, 0.69, 1)
    profile = (
        (0.00, 0.40, -0.006),
        (0.18, 0.68, 0.002),
        (0.39, 1.00, 0.008),
        (0.61, 0.79, 0.020),
        (0.83, 0.43, 0.027),
        (1.00, 0.04, 0.016),
    )
    vertices, faces = [], []
    for origins, height, breadth, length in (
        ((-0.063, 0.007, 0.066), 1.196, 0.036, 0.155),
        ((-0.119, -0.041, 0.044, 0.118), 1.267, 0.042, 0.152),
        ((-0.080, 0.002, 0.082), 1.327, 0.047, 0.140),
    ):
        for x in origins:
            first = len(vertices)
            for t, radius, relief in profile:
                for spread in cross_section:
                    px = x * (1 - t * 0.25) + 0.015 * t + breadth * radius * spread
                    y = (
                        height
                        - length * t
                        - abs(x) * 0.23
                        + 0.018 * (2 * t - 1) * spread**2
                    )
                    hit, contact, _, _ = surface.ray_cast(
                        blender((px, y, 1)), blender((0, 0, -1))
                    )
                    if not hit:
                        raise ValueError("Chest feather lies outside breast")
                    z = unity(contact)[2] + relief * (1 - 0.38 * spread**2)
                    vertices.append((px, y, z))
            columns = len(cross_section)
            for row in range(len(profile) - 1):
                for column in range(columns - 1):
                    a = first + row * columns + column
                    faces.append((a, a + columns, a + columns + 1, a + 1))
    mesh("Shingled breast coverts", "Body", "porcelain", vertices, faces, True)


def bird():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.50, 0.121))
    bird_skin(
        "Swept ceramic airframe",
        "Body",
        "porcelain",
        [
            ((0, 1.49, 0.160), 0.122, 0.103),
            ((0, 1.405, 0.117), 0.215, 0.153),
            ((0, 1.285, 0.041), 0.301, 0.231),
            ((0, 1.144, -0.035), 0.312, 0.235),
            ((0, 1.006, -0.141), 0.252, 0.165),
            ((0, 0.927, -0.291), 0.125, 0.100),
            ((0, 0.933, -0.366), 0.067, 0.053),
        ],
        sides=24,
    )
    breast = bird_skin(
        "Blue breast fairing",
        "Body",
        "ocean",
        [
            ((0, 1.387, 0.193), 0.079, 0.042),
            ((0, 1.305, 0.224), 0.163, 0.068),
            ((0, 1.193, 0.228), 0.185, 0.065),
            ((0, 1.090, 0.177), 0.157, 0.069),
            ((0, 0.995, 0.077), 0.083, 0.063),
            ((0, 0.947, -0.034), 0.041, 0.044),
        ],
        sides=20,
    )
    bird_breast_coverts(breast)
    bird_skin(
        "Tapered neck",
        "Body",
        "ocean",
        [
            ((0, 1.360, 0.129), 0.187, 0.153),
            ((0, 1.433, 0.123), 0.155, 0.145),
            ((0, 1.497, 0.136), 0.140, 0.128),
            ((0, 1.539, 0.148), 0.137, 0.125),
        ],
        sides=24,
    )

    bird_skin(
        "Rounded falcon helmet",
        "Head",
        "porcelain",
        [
            ((0, 1.414, 0.152), 0.108, 0.101),
            ((0, 1.469, 0.159), 0.205, 0.181),
            ((0, 1.571, 0.144), 0.279, 0.253),
            ((0, 1.686, 0.107), 0.307, 0.267),
            ((0, 1.803, 0.046), 0.254, 0.234),
            ((0, 1.862, 0.001), 0.191, 0.194),
            ((0, 1.897, -0.019), 0.111, 0.131),
            ((0, 1.919, -0.026), 0.028, 0.047),
        ],
        sides=28,
    )
    bird_skin(
        "Lower bill",
        "Head",
        "gold",
        [
            ((0, 1.496, 0.279), 0.072, 0.017),
            ((0, 1.479, 0.384), 0.092, 0.024),
            ((0, 1.484, 0.457), 0.072, 0.022),
            ((0, 1.494, 0.513), 0.021, 0.016),
        ],
    )
    bird_skin(
        "Bill seam",
        "Head",
        "carbon",
        [
            ((0, 1.524, 0.298), 0.074, 0.024),
            ((0, 1.510, 0.382), 0.102, 0.014),
            ((0, 1.517, 0.486), 0.083, 0.016),
            ((0, 1.490, 0.536), 0.036, 0.008),
        ],
    )
    bird_skin(
        "Hooked bill",
        "Head",
        "gold",
        [
            ((0, 1.562, 0.293), 0.084, 0.061),
            ((0, 1.566, 0.372), 0.107, 0.055),
            ((0, 1.556, 0.446), 0.091, 0.044),
            ((0, 1.540, 0.510), 0.074, 0.033),
            ((0, 1.497, 0.569), 0.030, 0.020),
            ((0, 1.454, 0.548), 0.009, 0.010),
        ],
        sides=20,
    )

    for side, tag in [(-1, "Left"), (1, "Right")]:

        def point(x, y, z):
            return (side * x, y, z)

        bird_skin(
            "Falcon cheek shield",
            "Head",
            "ocean",
            [
                (point(0.115, 1.498, 0.307), 0.037, 0.019),
                (point(0.186, 1.523, 0.285), 0.072, 0.043),
                (point(0.260, 1.596, 0.235), 0.080, 0.054),
                (point(0.270, 1.674, 0.203), 0.087, 0.051),
                (point(0.231, 1.764, 0.200), 0.057, 0.030),
                (point(0.179, 1.806, 0.180), 0.016, 0.015),
            ],
            (side, 0, -1),
        )
        gaze = Vector(point(0.65, 0.05, 0.76)).normalized()
        eye_center = Vector(point(0.203, 1.673, 0.313))
        from rival_eyes import lens

        bird_lens(
            "Colored orbital ring", "ocean", eye_center, (0.190, 0.175, 0.107), gaze
        )
        lens(
            eye_center + gaze * 0.066,
            (0.066, 0.067),
            "teal",
            yaw=side * 31,
            tilt=side * 0.04,
            spread=-side * 0.10,
        )
        bird_skin(
            "Brow and upper eyelid",
            "Head",
            "ocean",
            [
                (point(0.098, 1.708, 0.363), 0.010, 0.012),
                (point(0.137, 1.735, 0.374), 0.019, 0.019),
                (point(0.194, 1.759, 0.350), 0.030, 0.027),
                (point(0.248, 1.761, 0.309), 0.026, 0.022),
                (point(0.294, 1.721, 0.245), 0.011, 0.012),
            ],
            (0, 1, 0),
            sides=20,
        )
        bird_vane(
            "Swept crown feather",
            "Head",
            "ocean",
            point(0.134, 1.810, -0.022),
            point(0.217, 1.998, -0.337),
            0.071,
            (side, 0, 0),
            point(0.011, 0.028, 0.014),
        )
        bird_vane(
            "White crown cover",
            "Head",
            "porcelain",
            point(0.181, 1.790, -0.016),
            point(0.258, 1.899, -0.221),
            0.046,
            (side, 0, 0),
            point(0.009, 0.022, 0.013),
        )
        rod(
            "Bill vent",
            "Head",
            "carbon",
            point(0.079, 1.586, 0.420),
            point(0.090, 1.586, 0.390),
            0.008,
            0.011,
            9,
        )

        arm, forearm, leg, shin, foot = (
            tag + part for part in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        shoulder = point(0.312, 1.279, -0.01)
        elbow = point(0.3603, 1.069, 0.020)
        hip = point(0.160, 0.806, -0.051)
        knee = point(0.198, 0.628, 0.043)
        ankle = point(0.216, 0.529, -0.139)
        joint(arm, "Body", shoulder)
        joint(forearm, arm, elbow)
        joint(leg, "Body", hip)
        joint(shin, leg, knee)
        joint(foot, shin, ankle)
        ellipse(
            "Inboard shoulder bearing", arm, "carbon", shoulder, (0.220, 0.217, 0.256)
        )
        bird_skin(
            "Vectoring shoulder",
            arm,
            "ocean",
            [
                (shoulder, 0.102, 0.108),
                (point(0.351, 1.179, 0.007), 0.115, 0.109),
                (elbow, 0.061, 0.067),
            ],
        )
        ellipse("Nozzle gimbal", forearm, "aluminum", elbow, (0.134, 0.128, 0.155))
        bird_skin(
            "White airbrake and nozzle",
            forearm,
            "porcelain",
            [
                (point(0.368, 1.092, 0.052), 0.071, 0.059),
                (point(0.407, 1.010, 0.005), 0.096, 0.074),
                (point(0.437, 0.964, -0.086), 0.093, 0.059),
                (point(0.438, 0.943, -0.190), 0.063, 0.037),
            ],
        )
        ellipse(
            "Airbrake outlet",
            forearm,
            "ocean",
            point(0.438, 0.941, -0.193),
            (0.122, 0.074, 0.042),
        )
        rod(
            "Outlet insert",
            forearm,
            "blue",
            point(0.405, 0.943, -0.213),
            point(0.469, 0.943, -0.213),
            0.011,
            0.009,
        )
        ellipse(
            "Tucked hip sleeve",
            "Body",
            "ocean",
            point(0.171, 0.839, -0.033),
            (0.247, 0.326, 0.245),
            -side * 9,
        )
        bird_skin(
            "Retracted ceramic thigh",
            leg,
            "porcelain",
            [
                (hip, 0.097, 0.093),
                (point(0.169, 0.745, -0.014), 0.086, 0.075),
                (point(0.186, 0.680, 0.041), 0.065, 0.060),
                (knee, 0.042, 0.050),
            ],
        )
        ellipse("Knee coupling", shin, "ocean", knee, (0.135, 0.122, 0.131))
        rod("Exposed shin linkage", shin, "aluminum", knee, ankle, 0.038, 0.032)
        ellipse(
            "Heel housing",
            foot,
            "ocean",
            point(0.216, 0.518, -0.141),
            (0.143, 0.117, 0.167),
        )
        for toe in range(3):
            spread = (toe - 1) * 0.043
            bird_skin(
                "Curled landing claw",
                foot,
                "gold",
                [
                    (point(0.216 + spread * 0.70, 0.508, -0.097), 0.030, 0.023),
                    (point(0.216 + spread, 0.469, -0.050), 0.026, 0.025),
                    (
                        point(
                            0.219 + spread * 1.24, 0.441, -0.064 + 0.012 * (toe == 1)
                        ),
                        0.020,
                        0.021,
                    ),
                    (point(0.220 + spread * 1.30, 0.448, -0.094), 0.006, 0.008),
                ],
                sides=12,
            )

        wing, outer = tag + "Wing", tag + "Outer"
        root = point(0.26, 1.21, -0.098)
        hinge = point(0.86, 1.43, -0.355)
        joint(wing, "Body", root)
        joint(outer, wing, hinge)
        ellipse("Wing root boot", "Body", "ocean", root, (0.294, 0.245, 0.381))
        bird_skin(
            "Sculpted inner lifting surface",
            wing,
            "porcelain",
            [
                (root, 0.126, 0.081),
                (point(0.450, 1.284, -0.179), 0.188, 0.098),
                (point(0.627, 1.387, -0.270), 0.184, 0.087),
                (point(0.765, 1.429, -0.338), 0.140, 0.087),
                (hinge, 0.107, 0.080),
            ],
            (0, 0, 1),
            20,
        )
        # 外翼が大きく回っても内翼との隙間から軸受けが見える。
        ellipse(
            "Rounded wing fold bearing", wing, "ocean", hinge, (0.262, 0.181, 0.256)
        )
        ellipse("Wing lock collar", outer, "aluminum", hinge, (0.177, 0.189, 0.174))
        bird_skin(
            "Swept outer blue backbone",
            outer,
            "ocean",
            [
                (hinge, 0.096, 0.079),
                (point(1.017, 1.470, -0.379), 0.120, 0.067),
                (point(1.199, 1.502, -0.451), 0.111, 0.053),
                (point(1.404, 1.526, -0.591), 0.078, 0.045),
                (point(1.553, 1.520, -0.703), 0.027, 0.022),
            ],
            (0, 0, 1),
            20,
        )
        for index, (start, end, width) in enumerate(
            [
                ((1.304, 1.523, -0.501), (1.747, 1.544, -0.875), 0.088),
                ((1.228, 1.507, -0.541), (1.649, 1.431, -0.960), 0.090),
                ((1.129, 1.482, -0.552), (1.502, 1.337, -1.006), 0.091),
                ((1.037, 1.450, -0.538), (1.354, 1.281, -0.968), 0.093),
                ((0.949, 1.425, -0.494), (1.193, 1.229, -0.902), 0.093),
                ((0.855, 1.405, -0.460), (1.027, 1.165, -0.819), 0.100),
            ]
        ):
            fan = 1 - index / 7
            lift = 0.030 * side * fan
            sweep = 0.059 * (-side) * fan
            end = (end[0] + 0.026 * side * fan, end[1] + lift, end[2] + sweep)
            bird_vane(
                "Primary flight feather",
                outer,
                "porcelain" if index < 2 else "ocean",
                point(*start),
                point(*end),
                width + 0.006,
                (side, 0, 0),
                point(0.041 - index * 0.004, 0.046 + lift * 0.5, -0.021),
                twist=side * (0.29 + 0.12 * fan) + 0.12,
                bias=-0.24,
                relief=0.84,
            )
            root_quill, tip_quill = Vector(start), Vector(end)
            top = root_quill.lerp(tip_quill, 0.69)
            top.y += 0.056
            cover = root_quill.lerp(tip_quill, 0.09)
            cover.y += 0.050
            bird_vane(
                "Primary covert",
                outer,
                "ocean" if index < 2 else "porcelain",
                point(*cover),
                point(*top),
                width * 0.54,
                (side, 0, 0),
                point(0.016, 0.015, -0.010),
                twist=side * 0.22,
                bias=-0.19,
                relief=0.69,
            )
        for index, (start, end, width) in enumerate(
            [
                ((0.787, 1.417, -0.408), (0.850, 1.237, -0.806), 0.110),
                ((0.676, 1.382, -0.380), (0.737, 1.187, -0.747), 0.108),
                ((0.568, 1.342, -0.337), (0.607, 1.144, -0.662), 0.103),
                ((0.465, 1.282, -0.274), (0.464, 1.110, -0.547), 0.095),
            ]
        ):
            bird_vane(
                "Shingled secondary feather",
                wing,
                "ocean" if index in (1, 3) else "porcelain",
                point(*start),
                point(*end),
                width,
                (side, 0, 0),
                point(0.027, 0.047, -0.022),
                twist=side * (0.22 + index * 0.04),
                bias=-0.16,
                relief=0.81,
            )
            bird_vane(
                "Overlapping white wing cover",
                wing,
                "porcelain",
                point(start[0] - 0.032, start[1] + 0.049, start[2] + 0.054),
                point(
                    end[0] - 0.048,
                    (start[1] + end[1]) * 0.5 + 0.029,
                    (start[2] + end[2]) * 0.5 - 0.055,
                ),
                width * 0.73,
                (side, 0, 0),
                point(0.014, 0.026, -0.017),
            )
        bird_vane(
            "Blue leading edge breaks",
            wing,
            "ocean",
            point(0.465, 1.319, -0.044),
            point(0.817, 1.471, -0.236),
            0.051,
            (0, 1, 0),
            point(0.011, 0.010, 0.022),
        )
        rod(
            "Leading edge status light",
            wing,
            "blue",
            point(0.554, 1.388, -0.047),
            point(0.674, 1.433, -0.102),
            0.013,
            0.009,
        )
        bird_vane(
            "White outer wing fairing",
            outer,
            "porcelain",
            point(0.883, 1.486, -0.313),
            point(1.370, 1.564, -0.562),
            0.095,
            (0, 0, 1),
            point(0.017, 0.024, 0.005),
        )

    joint("Tail", "Body", (0, 0.986, -0.179))
    ellipse("Tail swivel", "Tail", "ocean", (0, 0.966, -0.290), (0.263, 0.179, 0.249))
    for index in range(7):
        fan = (index - 3) / 3
        bird_vane(
            "Steering tail feather",
            "Tail",
            "ocean" if index in (0, 3, 6) else "porcelain",
            (fan * 0.081, 0.965 + abs(fan) * 0.036, -0.322),
            (fan * 0.365, 0.708 + abs(fan) * 0.122, -1.096 + abs(fan) * 0.178),
            0.091 - abs(fan) * 0.019,
            (1, 0, 0),
            (fan * 0.051, -0.016, -0.019),
        )
    bird_vane(
        "Tail spine",
        "Tail",
        "porcelain",
        (0, 1.009, -0.252),
        (0, 0.876, -0.779),
        0.108,
        (1, 0, 0),
        (0, 0.014, 0),
    )
    rod(
        "Tail orientation light",
        "Tail",
        "blue",
        (0, 0.982, -0.584),
        (0, 0.932, -0.724),
        0.012,
        0.009,
    )


def dinosaur_form(
    name, group, mat, sections, sides=16, *, scales=(), scale_sides=(-1, 1)
):
    vertices = []
    centers = [Vector(center) for center, _, _ in sections]
    for index, (_, width, depth) in enumerate(sections):
        center = centers[index]
        start = centers[max(0, index - 1)]
        end = centers[min(len(centers) - 1, index + 1)]
        axis = (end - start).normalized()
        across = Vector((1, 0, 0)) - axis * axis.x
        across.normalize()
        upper = axis.cross(across).normalized()
        for step in range(sides):
            angle = math.tau * step / sides
            vertices.append(
                tuple(
                    center
                    + width * math.cos(angle) * across
                    + depth * math.sin(angle) * upper
                )
            )
    patches = {}
    for level, step, width, length in scales:
        for side in scale_sides:
            column = step if side > 0 else sides // 2 - 1 - step
            patches[level, column % sides] = (width, length)
    faces = [tuple(reversed(range(sides)))]
    for level in range(len(sections) - 1):
        start = level * sides
        for i in range(sides):
            current = start + i
            following = start + (i + 1) % sides
            corners = (current, following, following + sides, current + sides)
            if (level, i) not in patches:
                faces.append(corners)
                continue
            width, length = patches[level, i]
            a, b, c, d = (Vector(vertices[index]) for index in corners)
            center = (a + b + c + d) / 4
            normal = (b - d).cross(c - a).normalized()
            rim = len(vertices)
            # 鱗の縁を皮膚と同じ頂点につなぎ、曲面の裏側からも隙間を作らない。
            for u, v in (
                (-0.62, -0.70),
                (0, -1),
                (0.62, -0.70),
                (1, -0.10),
                (0.72, 0.65),
                (0, 1),
                (-0.72, 0.65),
                (-1, -0.10),
            ):
                along = 0.5 + u * width * 0.5
                up = 0.5 + v * length * 0.5
                vertices.append(tuple(a.lerp(b, along).lerp(d.lerp(c, along), up)))
            crown = len(vertices)
            rise = min((b - a).length * width, (d - a).length * length) * 0.22
            vertices.append(tuple(center + normal * rise))
            for edge in range(4):
                left = corners[edge]
                right = corners[(edge + 1) % 4]
                inner_left = rim + edge * 2
                inner_middle = inner_left + 1
                inner_right = rim + (edge * 2 + 2) % 8
                faces.extend(
                    [
                        (left, right, inner_middle),
                        (left, inner_middle, inner_left),
                        (right, inner_right, inner_middle),
                    ]
                )
                faces.extend(
                    [
                        (inner_left, inner_middle, crown),
                        (inner_middle, inner_right, crown),
                    ]
                )
    last = (len(sections) - 1) * sides
    faces.append(tuple(range(last, last + sides)))
    mesh(name, group, mat, vertices, faces, True)


def dinosaur_eye_detail(name, mat, center, size, tilt, yaw):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=16, ring_count=8, location=blender(center)
    )
    obj = bpy.context.object
    obj.name = name
    obj.scale = (size[0] / 2, size[2] / 2, size[1] / 2)
    obj.rotation_euler.y = math.radians(tilt)
    obj.rotation_euler.z = math.radians(yaw)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    obj.data.materials.append(material(mat))
    parts.append(("Head", mat, obj))


def dinosaur():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.46, 0.107))
    joint("Jaw", "Head", (0, 1.39, 0.229))
    joint("Tail", "Body", (0, 0.86, -0.25))
    dinosaur_form(
        "Heavy haunches and rising chest",
        "Body",
        "moss",
        [
            ((0, 0.76, -0.43), 0.13, 0.135),
            ((0, 0.80, -0.34), 0.278, 0.235),
            ((0, 0.86, -0.22), 0.423, 0.317),
            ((0, 0.92, -0.08), 0.441, 0.354),
            ((0, 0.99, 0.085), 0.399, 0.351),
            ((0, 1.045, 0.229), 0.315, 0.296),
            ((0, 1.08, 0.32), 0.218, 0.22),
            ((0, 1.11, 0.376), 0.102, 0.132),
        ],
        24,
        scales=(
            (level, step, 0.82 + 0.14 * math.sin(level * 4.2 + step), 0.80)
            for level in range(1, 7)
            for step in range(-3, 6)
            if (step + level * 2) % 4 != 1
        ),
    )
    dinosaur_form(
        "Bronze belly and throat shield",
        "Body",
        "sand",
        [
            ((0, 0.646, -0.138), 0.056, 0.031),
            ((0, 0.636, 0.035), 0.157, 0.066),
            ((0, 0.699, 0.198), 0.237, 0.093),
            ((0, 0.804, 0.325), 0.257, 0.101),
            ((0, 0.933, 0.405), 0.252, 0.057),
            ((0, 1.069, 0.387), 0.218, 0.048),
            ((0, 1.206, 0.355), 0.171, 0.053),
            ((0, 1.293, 0.306), 0.104, 0.057),
        ],
    )
    dinosaur_form(
        "Rising neck yoke",
        "Body",
        "leaf",
        [
            ((0, 1.008, -0.114), 0.204, 0.18),
            ((0, 1.16, -0.1), 0.285, 0.251),
            ((0, 1.282, -0.025), 0.27, 0.215),
            ((0, 1.398, 0.042), 0.239, 0.159),
            ((0, 1.493, 0.091), 0.167, 0.119),
        ],
        24,
    )
    dinosaur_form(
        "Long skull and rounded muzzle",
        "Head",
        "leaf",
        [
            ((0, 1.536, -0.181), 0.067, 0.095),
            ((0, 1.556, -0.094), 0.205, 0.172),
            ((0, 1.582, 0.049), 0.287, 0.229),
            ((0, 1.597, 0.192), 0.325, 0.233),
            ((0, 1.587, 0.327), 0.313, 0.197),
            ((0, 1.559, 0.452), 0.268, 0.152),
            ((0, 1.529, 0.598), 0.248, 0.127),
            ((0, 1.533, 0.716), 0.252, 0.121),
            ((0, 1.533, 0.779), 0.192, 0.092),
            ((0, 1.531, 0.81), 0.099, 0.058),
        ],
        24,
        scales=(
            (level, step, 0.78, 0.74 + 0.18 * math.sin(level + step * 1.9))
            for level in range(2, 9)
            for step in range(-2, 6)
            if (level < 4 or step >= 2) and (level + step * 2) % 5 != 2
        ),
    )
    dinosaur_form(
        "Deep upper mouth lining",
        "Head",
        "moss",
        [
            ((0, 1.444, 0.193), 0.253, 0.101),
            ((0, 1.427, 0.34), 0.275, 0.065),
            ((0, 1.411, 0.532), 0.221, 0.044),
            ((0, 1.418, 0.704), 0.229, 0.042),
            ((0, 1.435, 0.795), 0.103, 0.038),
        ],
    )
    dinosaur_form(
        "Mandible with rounded chin",
        "Jaw",
        "sand",
        [
            ((0, 1.394, 0.139), 0.131, 0.089),
            ((0, 1.375, 0.218), 0.252, 0.107),
            ((0, 1.347, 0.355), 0.244, 0.087),
            ((0, 1.337, 0.515), 0.221, 0.066),
            ((0, 1.351, 0.661), 0.226, 0.065),
            ((0, 1.374, 0.76), 0.174, 0.056),
            ((0, 1.381, 0.794), 0.088, 0.037),
        ],
        24,
    )
    dinosaur_form(
        "Soft dark inner mouth",
        "Jaw",
        "wine",
        [
            ((0, 1.416, 0.224), 0.175, 0.045),
            ((0, 1.408, 0.359), 0.219, 0.036),
            ((0, 1.394, 0.55), 0.206, 0.023),
            ((0, 1.406, 0.694), 0.199, 0.021),
            ((0, 1.419, 0.759), 0.10, 0.014),
        ],
    )
    dinosaur_form(
        "Muscular counterweight tail",
        "Tail",
        "moss",
        [
            ((0, 0.865, -0.165), 0.168, 0.152),
            ((0, 0.81, -0.321), 0.241, 0.212),
            ((0, 0.748, -0.49), 0.202, 0.176),
            ((0.024, 0.698, -0.682), 0.157, 0.146),
            ((0.071, 0.662, -0.877), 0.123, 0.115),
            ((0.117, 0.652, -1.065), 0.095, 0.092),
            ((0.134, 0.674, -1.245), 0.064, 0.065),
            ((0.107, 0.716, -1.409), 0.032, 0.046),
            ((0.071, 0.747, -1.475), 0.008, 0.013),
        ],
        scales=tuple(
            (level, step, 0.84, 0.76)
            for level in range(1, 7)
            for step in range(-2, 4)
            if (level + step) % 3 != 0
        ),
    )
    for group, x, y, z, width, length, crest in [
        ("Head", 0, 1.767, 0.022, 0.088, 0.174, 0.093),
        ("Body", 0, 1.319, -0.176, 0.108, 0.248, 0.115),
        ("Body", 0, 1.236, -0.315, 0.116, 0.23, 0.135),
        ("Tail", 0, 0.991, -0.42, 0.106, 0.237, 0.137),
        ("Tail", 0.019, 0.866, -0.63, 0.088, 0.219, 0.124),
        ("Tail", 0.063, 0.79, -0.828, 0.065, 0.187, 0.099),
        ("Tail", 0.105, 0.746, -1.016, 0.05, 0.154, 0.079),
        ("Tail", 0.128, 0.737, -1.18, 0.035, 0.126, 0.057),
        ("Tail", 0.11, 0.749, -1.342, 0.024, 0.097, 0.037),
    ]:
        dinosaur_form(
            "Swept fossil scute",
            group,
            "sand",
            [
                ((x, y - 0.019, z + length * 0.22), width * 0.60, length * 0.29),
                ((x, y + crest * 0.21, z), width, length * 0.45),
                ((x, y + crest * 0.49, z - length * 0.17), width * 0.75, length * 0.35),
                ((x, y + crest * 0.81, z - length * 0.25), width * 0.43, length * 0.27),
                ((x, y + crest, z - length * 0.33), width * 0.14, length * 0.12),
            ],
            12,
            scales=((1, 0, 0.95, 0.86), (2, 0, 0.86, 0.76)),
        )
    # 頭を振っても、首の根元は胴の背板につながったままにする。
    for side in (-1, 1):
        for offset, scale in [(0, 1), (0.137, 0.77)]:
            dinosaur_form(
                "Paired nape scute",
                "Body",
                "moss",
                [
                    (
                        (side * 0.15, 1.306 - offset, -0.161 - offset),
                        0.063 * scale,
                        0.052 * scale,
                    ),
                    (
                        (side * 0.163, 1.327 - offset, -0.207 - offset),
                        0.071 * scale,
                        0.051 * scale,
                    ),
                    (
                        (side * 0.164, 1.350 - offset, -0.256 - offset),
                        0.054 * scale,
                        0.041 * scale,
                    ),
                    (
                        (side * 0.143, 1.364 - offset, -0.301 - offset),
                        0.027 * scale,
                        0.02 * scale,
                    ),
                ],
                12,
            )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        arm, forearm, leg, shin, foot = (
            tag + name for name in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        a = (side * 0.73 * 0.65, 1.229, -0.01)
        b = (side * (0.73 * 0.65 + 0.22 * 0.23), 1.229 - 0.22, 0.02)
        d = (side * 0.73 * 0.32, 0.76, -0.005)
        e = (side * (0.73 * 0.37 + 0.02), 0.76 * 0.57, 0.065)
        f = (side * (0.73 * 0.40 + 0.02), 0.15, -0.043)
        joint(arm, "Body", a)
        joint(forearm, arm, b)
        joint(leg, "Body", d)
        joint(shin, leg, e)
        joint(foot, shin, f)
        ellipse(
            "Shoulder socket",
            "Body",
            "moss",
            (side * 0.304, 1.174, -0.019),
            (0.308, 0.27, 0.302),
        )
        dinosaur_form(
            "Compact hunting shoulder",
            arm,
            "moss",
            [
                ((side * 0.388, 1.274, -0.017), 0.041, 0.053),
                ((side * 0.407, 1.243, -0.012), 0.101, 0.116),
                ((side * 0.442, 1.195, -0.009), 0.123, 0.127),
                ((side * 0.492, 1.114, 0.006), 0.102, 0.102),
                (b, 0.075, 0.076),
            ],
        )
        dinosaur_form(
            "Hooked little forearm",
            forearm,
            "leaf",
            [
                ((b[0] - side * 0.014, b[1] + 0.06, b[2] - 0.02), 0.061, 0.068),
                (b, 0.085, 0.085),
                ((side * 0.542, 0.957, 0.102), 0.071, 0.081),
                ((side * 0.553, 0.95, 0.182), 0.077, 0.066),
                ((side * 0.555, 0.947, 0.217), 0.06, 0.044),
            ],
        )
        for finger in (-1, 1):
            x = side * 0.555 + finger * 0.039
            dinosaur_form(
                "Pincer claw",
                forearm,
                "sand",
                [
                    ((x, 0.955, 0.199), 0.028, 0.035),
                    ((x, 0.948, 0.249), 0.027, 0.029),
                    ((x, 0.915, 0.281), 0.018, 0.018),
                    ((x, 0.889, 0.277), 0.005, 0.007),
                ],
                10,
            )
        dinosaur_form(
            "Powerful thigh",
            leg,
            "moss",
            [
                ((d[0], 0.866, -0.043), 0.172, 0.175),
                ((side * 0.28, 0.778, -0.053), 0.233, 0.221),
                ((side * 0.315, 0.658, -0.035), 0.217, 0.246),
                ((side * 0.313, 0.54, 0.016), 0.16, 0.184),
                (e, 0.104, 0.116),
                ((e[0], 0.423, 0.08), 0.083, 0.084),
            ],
            24,
            scales=tuple(
                (level, step, 0.80 + 0.14 * math.sin(level + step * 3.4), 0.83)
                for level in range(1, 5)
                for step in range(-4, 5)
                if (level + step) % 4 != 2
            ),
            scale_sides=(side,),
        )
        dinosaur_form(
            "Tapered runner shin",
            shin,
            "moss",
            [
                ((e[0], e[1] + 0.055, e[2] + 0.012), 0.09, 0.09),
                (e, 0.131, 0.125),
                ((side * 0.31, 0.321, -0.013), 0.118, 0.116),
                ((side * 0.324, 0.209, -0.042), 0.084, 0.085),
                (f, 0.091, 0.087),
            ],
        )
        dinosaur_form(
            "Levering hock",
            foot,
            "moss",
            [
                ((f[0], 0.084, -0.147), 0.071, 0.063),
                ((f[0], 0.104, -0.085), 0.138, 0.105),
                ((f[0], 0.102, 0.014), 0.164, 0.103),
                ((f[0], 0.084, 0.129), 0.179, 0.081),
                ((f[0], 0.072, 0.216), 0.141, 0.068),
            ],
        )
        for digit in (-1, 0, 1):
            length = (0.365, 0.413, 0.352)[digit + 1]
            x = f[0] + digit * 0.106
            dinosaur_form(
                "Weight-bearing toe",
                foot,
                "leaf",
                [
                    ((f[0] + digit * 0.072, 0.071, 0.1), 0.069, 0.069),
                    ((x, 0.072, 0.217), 0.068, 0.066),
                    ((x + digit * 0.023, 0.061, length - 0.095), 0.053, 0.051),
                    ((x + digit * 0.035, 0.046, length - 0.065), 0.04, 0.039),
                ],
                12,
            )
            dinosaur_form(
                "Crowned keratin claw",
                foot,
                "sand",
                [
                    ((x + digit * 0.025, 0.064, length - 0.1), 0.047, 0.054),
                    ((x + digit * 0.036, 0.067, length - 0.063), 0.044, 0.047),
                    ((x + digit * 0.041, 0.055, length - 0.030), 0.033, 0.034),
                    ((x + digit * 0.045, 0.040, length - 0.004), 0.020, 0.024),
                    ((x + digit * 0.046, 0.018, length + 0.012), 0.006, 0.008),
                ],
                12,
            )
        dinosaur_form(
            "Cheek tendon",
            "Head",
            "moss",
            [
                ((side * 0.159, 1.395, 0.041), 0.097, 0.079),
                ((side * 0.224, 1.447, 0.148), 0.116, 0.107),
                ((side * 0.239, 1.479, 0.264), 0.089, 0.091),
                ((side * 0.202, 1.469, 0.376), 0.061, 0.07),
            ],
        )
        from rival_eyes import lens

        dinosaur_eye_detail(
            "Soft rim",
            "leaf",
            (side * 0.285, 1.609, 0.377),
            (0.227, 0.170, 0.119),
            side * 9,
            side * 34,
        )
        lens(
            (side * 0.303, 1.615, 0.434),
            (0.077, 0.059),
            "gold",
            yaw=side * 29,
            tilt=side * 0.035,
            style="stamp",
        )
        for name, mat, center, size in [
            ("Nostril rim", "moss", (0.198, 1.592, 0.719), (0.104, 0.061, 0.066)),
            ("Inset nostril", "black", (0.219, 1.599, 0.739), (0.063, 0.033, 0.028)),
        ]:
            x, y, z = center
            dinosaur_eye_detail(name, mat, (side * x, y, z), size, side * 10, side * 41)
        dinosaur_form(
            "Orbital ridge",
            "Head",
            "moss",
            [
                ((side * 0.176, 1.753, 0.133), 0.040, 0.028),
                ((side * 0.24, 1.727, 0.228), 0.079, 0.051),
                ((side * 0.280, 1.708, 0.315), 0.068, 0.049),
                ((side * 0.271, 1.696, 0.396), 0.054, 0.037),
                ((side * 0.219, 1.674, 0.482), 0.025, 0.018),
            ],
        )
        dinosaur_form(
            "Nasal bridge",
            "Head",
            "leaf",
            [
                ((side * 0.138, 1.707, 0.382), 0.077, 0.022),
                ((side * 0.153, 1.677, 0.464), 0.086, 0.036),
                ((side * 0.187, 1.617, 0.616), 0.066, 0.030),
                ((side * 0.195, 1.609, 0.704), 0.045, 0.023),
            ],
            12,
        )
        for x, y, z, length in [
            (0.214, 1.414, 0.671, 0.064),
            (0.229, 1.404, 0.529, 0.055),
            (0.243, 1.407, 0.399, 0.043),
        ]:
            dinosaur_form(
                "Rounded upper tooth",
                "Head",
                "porcelain",
                [
                    ((side * (x - 0.013), y + 0.029, z), 0.037, 0.033),
                    ((side * x, y, z), 0.036, 0.031),
                    ((side * (x + 0.004), y - length * 0.53, z + 0.003), 0.025, 0.022),
                    ((side * (x - 0.002), y - length, z + 0.014), 0.008, 0.008),
                ],
                10,
            )
        for x, y, z in [(0.221, 1.398, 0.584), (0.23, 1.401, 0.458)]:
            rod(
                "Rounded lower tooth",
                "Jaw",
                "porcelain",
                (side * x, y - 0.016, z),
                (side * x, y + 0.026, z + 0.008),
                0.022,
                0.009,
            )


def alien_curve(name, group, mat, side, sections, guide=(0, 0, 1), sides=14):
    return ocean_skin(
        name,
        group,
        mat,
        [((side * x, y, z), width, depth) for (x, y, z), width, depth in sections],
        (guide[0] * side, guide[1], guide[2]),
        sides=sides,
    )


def alien_bead(name, group, mat, center, size):
    width, height, depth = (axis / 2 for axis in size)
    rings = []
    for step in range(7):
        angle = (step - 3) * math.pi / 6
        radius = max(0.02, math.cos(angle))
        rings.append((height * math.sin(angle), width * radius, depth * radius, 0))
    return shell(name, group, mat, center, rings, segments=12)


def alien_orbit(side, height):
    sides = 32

    def surface(name, mat, rings):
        vertices = []
        for radius, depth in rings:
            for step in range(sides):
                angle = math.tau * step / sides
                out, up = math.cos(angle), math.sin(angle)
                arc = 0.077 * up * (0.75 + 0.25 * abs(up)) + 0.011 * out
                vertices.append(
                    (
                        side * (0.150 + 0.108 * radius * out),
                        height + radius * arc,
                        0.264
                        + depth
                        - radius * (0.037 * max(0, out) + 0.013 * min(0, out)),
                    )
                )
        faces = []
        for row in range(len(rings) - 1):
            for step in range(sides):
                a = row * sides + step
                b = row * sides + (step + 1) % sides
                quad = (a, a + sides, b + sides, b)
                faces.append(quad if side > 0 else tuple(reversed(quad)))
        if rings[0][0] < 0.05:
            faces.append(tuple(range(sides)[::side]))
        mesh(name, "Head", mat, vertices, faces, True)

    surface(
        "Seated sclera",
        "iris_outer",
        [(0.025, 0.045), (0.29, 0.042), (0.53, 0.034), (0.77, 0.019), (1.01, -0.001)],
    )
    # 白目と同じ輪郭を覆い、外縁を眉骨と頬の奥へ埋める。
    surface(
        "Orbital cuticle",
        "violet",
        [(0.91, 0.013), (1.04, 0.016), (1.20, 0.009), (1.40, -0.020), (1.65, -0.082)],
    )


def alien():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.82, 0.038))
    joint("Tail", "Body", (0, 0.85, -0.153))
    shell(
        "Teardrop carapace",
        "Body",
        "wine",
        (0, 0, 0),
        [
            (0.77, 0.104, 0.099, -0.04),
            (0.84, 0.166, 0.129, -0.047),
            (0.99, 0.221, 0.165, -0.08),
            (1.16, 0.269, 0.193, -0.085),
            (1.31, 0.308, 0.188, -0.066),
            (1.43, 0.247, 0.153, -0.039),
            (1.51, 0.117, 0.11, 0.004),
        ],
        segments=24,
    )
    ellipse("Pelvic seal", "Body", "violet", (0, 0.799, -0.038), (0.377, 0.216, 0.284))
    ellipse("Cowl", "Body", "violet", (0, 1.47, 0.015), (0.317, 0.173, 0.272))
    ellipse("Neck lining", "Head", "wine", (0, 1.56, 0.068), (0.253, 0.264, 0.240))
    for side in (-1, 1):
        alien_curve(
            "Vented thorax shell",
            "Body",
            "violet",
            side,
            [
                ((0.074, 1.444, 0.088), 0.051, 0.040),
                ((0.131, 1.393, 0.120), 0.094, 0.063),
                ((0.145, 1.295, 0.133), 0.084, 0.072),
                ((0.107, 1.173, 0.145), 0.064, 0.056),
                ((0.061, 1.069, 0.104), 0.047, 0.042),
                ((0.034, 1.008, 0.074), 0.025, 0.021),
            ],
            sides=18,
        )
        alien_curve(
            "Thorax membrane",
            "Body",
            "pink",
            side,
            [
                ((0.096, 1.417, 0.143), 0.004, 0.007),
                ((0.070, 1.371, 0.168), 0.010, 0.013),
                ((0.058, 1.313, 0.180), 0.012, 0.015),
                ((0.055, 1.247, 0.198), 0.009, 0.012),
                ((0.033, 1.173, 0.170), 0.004, 0.006),
            ],
            sides=10,
        )
    alien_curve(
        "Sternal keel",
        "Body",
        "wine",
        1,
        [
            ((0, 1.420, 0.113), 0.030, 0.031),
            ((0, 1.345, 0.158), 0.051, 0.039),
            ((0, 1.237, 0.184), 0.046, 0.037),
            ((0, 1.142, 0.149), 0.036, 0.037),
            ((0, 1.066, 0.105), 0.027, 0.031),
        ],
    )
    alien_curve(
        "Dorsal stabilizer",
        "Body",
        "violet",
        1,
        [
            ((0, 1.43, -0.152), 0.022, 0.018),
            ((0, 1.365, -0.229), 0.099, 0.047),
            ((0, 1.260, -0.276), 0.109, 0.060),
            ((0, 1.113, -0.265), 0.080, 0.058),
            ((0, 0.954, -0.200), 0.037, 0.026),
        ],
        guide=(1, 0, 0),
    )
    alien_curve(
        "Dorsal charge stripe",
        "Body",
        "pink",
        1,
        [
            ((0, 1.369, -0.268), 0.007, 0.008),
            ((0, 1.301, -0.325), 0.020, 0.009),
            ((0, 1.238, -0.338), 0.025, 0.009),
            ((0, 1.166, -0.328), 0.014, 0.008),
        ],
        guide=(1, 0, 0),
        sides=10,
    )
    shell(
        "Heart-shaped skull",
        "Head",
        "wine",
        (0, 0, 0),
        [
            (1.539, 0.092, 0.096, 0.092),
            (1.568, 0.173, 0.157, 0.104),
            (1.625, 0.245, 0.186, 0.102),
            (1.725, 0.319, 0.217, 0.057),
            (1.843, 0.344, 0.254, 0.020),
            (1.957, 0.304, 0.271, -0.043),
            (2.040, 0.234, 0.236, -0.111),
            (2.081, 0.143, 0.149, -0.123),
            (2.098, 0.056, 0.057, -0.139),
        ],
        0.87,
        segments=32,
    )
    ellipse("Soft muzzle", "Head", "violet", (0, 1.647, 0.232), (0.358, 0.189, 0.193))
    alien_curve(
        "Crooked grin",
        "Head",
        "black",
        1,
        [
            ((-0.111, 1.657, 0.305), 0.008, 0.007),
            ((-0.051, 1.627, 0.328), 0.012, 0.010),
            ((0.021, 1.624, 0.331), 0.012, 0.012),
            ((0.092, 1.640, 0.315), 0.008, 0.010),
            ((0.133, 1.680, 0.291), 0.004, 0.006),
        ],
        sides=10,
    )
    ellipse(
        "Smile tooth",
        "Head",
        "porcelain",
        (0.068, 1.644, 0.324),
        (0.044, 0.026, 0.021),
        12,
    )
    alien_bead("Nose", "Head", "wine", (0, 1.730, 0.334), (0.064, 0.042, 0.048))
    for side, tag in [(-1, "Left"), (1, "Right")]:
        symmetry = 0.015 if side > 0 else 0
        eye = 1.824 + symmetry
        alien_orbit(side, eye - 0.007)
        from rival_eyes import lens

        lens(
            (side * 0.149, eye - 0.010, 0.305),
            (0.076, 0.068),
            "violet",
            yaw=side * 12,
            style="stamp",
        )
        lid = tag + "Lid"
        pivot = (side * 0.150, eye - 0.007, 0.259)
        joint(lid, "Head", pivot)
        # 撮影時は眼の中に収め、Poseで眼の縦横比に広げて回す。
        for half, start in (("Upper", 0), ("Lower", -math.pi / 2)):
            group = lid + half
            joint(group, lid, pivot)
            angles = [start + row * math.pi / 16 for row in range(9)]
            if half == "Upper":
                angles = [0] + [
                    0.095 + row * (math.pi / 2 - 0.095) / 7 for row in range(8)
                ]
            vertices = []
            for column in range(13):
                u = 0.997 * (column / 6 - 1)
                arc = math.sqrt(1 - u * u)
                for theta in angles:
                    vertices.append(
                        (
                            pivot[0] + 0.00445 * u,
                            pivot[1] + 0.00410 * arc * math.sin(theta),
                            pivot[2] + 0.00400 * arc * math.cos(theta),
                        )
                    )
            skin, seam = [], []
            for column in range(12):
                for row in range(8):
                    i = column * 9 + row
                    faces = (
                        seam
                        if half == "Upper" and row == 0 and 2 <= column < 10
                        else skin
                    )
                    faces.append((i, i + 9, i + 10, i + 1))
            mesh("Satin eyelid", group, "wine", vertices, skin, True)
            if seam:
                mesh("Closed eye crease", group, "black", vertices, seam, True)
        alien_curve(
            "Supraorbital crest",
            "Head",
            "wine",
            side,
            [
                ((0.049, eye + 0.063, 0.259), 0.009, 0.018),
                ((0.102, eye + 0.088, 0.258), 0.014, 0.035),
                ((0.171, eye + 0.099, 0.242), 0.021, 0.044),
                ((0.232, eye + 0.086, 0.224), 0.021, 0.039),
                ((0.275, eye + 0.044, 0.197), 0.016, 0.023),
                ((0.294, eye - 0.017, 0.151), 0.014, 0.021),
                ((0.265, eye - 0.074, 0.183), 0.008, 0.015),
            ],
        )
        alien_curve(
            "Cheek sensory plate",
            "Head",
            "violet",
            side,
            [
                ((0.143, 1.651, 0.209), 0.015, 0.020),
                ((0.199, 1.683, 0.228), 0.024, 0.032),
                ((0.243, 1.719, 0.212), 0.041, 0.039),
                ((0.273, 1.756, 0.190), 0.043, 0.041),
                ((0.299, 1.801, 0.148), 0.031, 0.026),
                ((0.302, 1.845, 0.113), 0.012, 0.017),
            ],
        )
        for index in range(3):
            alien_bead(
                "Cheek photophore",
                "Head",
                "pink",
                (
                    side * (0.187 + index * 0.025),
                    1.668 + index * 0.013,
                    0.253 - index * 0.006,
                ),
                (0.014 + index * 0.004, 0.010 + index * 0.002, 0.016),
            )

        ear = tag + "Ear"
        antenna = (side * 0.216, 1.982, -0.03)
        reach = 0.035 if side < 0 else 0
        joint(ear, "Head", antenna)
        alien_curve(
            "Swept sensory horn",
            ear,
            "violet",
            side,
            [
                ((0.198, 1.937, -0.045), 0.082, 0.086),
                ((0.254, 2.000, -0.049), 0.079, 0.071),
                ((0.306, 2.061, -0.070), 0.059, 0.059),
                ((0.342, 2.138, -0.099), 0.039, 0.044),
                ((0.326, 2.214 + reach * 0.65, -0.110), 0.032, 0.030),
                ((0.286, 2.253 + reach, -0.100), 0.021, 0.017),
                ((0.262, 2.272 + reach, -0.086), 0.009, 0.008),
            ],
            sides=18,
        )
        alien_curve(
            "Antenna light canal",
            ear,
            "pink",
            side,
            [
                ((0.317, 2.085, -0.025), 0.006, 0.005),
                ((0.338, 2.142, -0.051), 0.011, 0.008),
                ((0.330, 2.193 + reach * 0.56, -0.067), 0.013, 0.011),
                ((0.299, 2.238 + reach * 0.85, -0.077), 0.010, 0.009),
                ((0.267, 2.265 + reach, -0.079), 0.007, 0.007),
            ],
            sides=10,
        )

        arm, forearm, leg, shin, foot, wing, outer = (
            tag + name
            for name in ("Arm", "Forearm", "Leg", "Shin", "Foot", "Wing", "Outer")
        )
        shoulder = (side * 0.312, 1.39, -0.01)
        elbow = (side * 0.3764, 1.11, 0.020)
        hip = (side * 0.1536, 0.79, -0.005)
        knee = (side * 0.1976, 0.4503, 0.065)
        ankle = (side * 0.212, 0.15, -0.043)
        shoulder_blade = (side * 0.231, 1.275, -0.063)
        wing_hinge = (side * 0.562, 1.429, -0.397)
        joint(arm, "Body", shoulder)
        joint(forearm, arm, elbow)
        joint(leg, "Body", hip)
        joint(shin, leg, knee)
        joint(foot, shin, ankle)
        joint(wing, "Body", shoulder_blade)
        joint(outer, wing, wing_hinge)
        alien_curve(
            "Recurved shoulder cuticle",
            arm,
            "violet",
            side,
            [
                ((0.241, 1.461, -0.050), 0.040, 0.048),
                ((0.305, 1.442, -0.036), 0.090, 0.087),
                ((0.357, 1.386, -0.013), 0.101, 0.090),
                ((0.383, 1.333, 0.019), 0.090, 0.078),
                ((0.392, 1.274, 0.047), 0.065, 0.053),
                ((0.381, 1.214, 0.065), 0.020, 0.025),
            ],
            guide=(1, 0, 0),
            sides=18,
        )
        alien_curve(
            "Elastic upper arm",
            arm,
            "wine",
            side,
            [
                ((0.302, 1.424, -0.017), 0.079, 0.082),
                ((0.340, 1.359, -0.016), 0.099, 0.088),
                ((0.361, 1.290, -0.009), 0.088, 0.088),
                ((0.362, 1.217, 0.004), 0.064, 0.070),
                ((0.370, 1.154, 0.013), 0.053, 0.059),
                ((0.3764, 1.102, 0.021), 0.050, 0.052),
            ],
            guide=(1, 0, 0),
        )
        alien_curve(
            "Guiding forearm",
            forearm,
            "wine",
            side,
            [
                ((0.369, 1.148, 0.003), 0.044, 0.051),
                ((0.380, 1.098, 0.022), 0.062, 0.068),
                ((0.407, 1.027, 0.065), 0.077, 0.075),
                ((0.419, 0.947, 0.084), 0.074, 0.072),
                ((0.425, 0.889, 0.099), 0.091, 0.072),
                ((0.437, 0.820, 0.124), 0.093, 0.055),
            ],
            guide=(1, 0, 0),
        )
        alien_curve(
            "Carpal ridge",
            forearm,
            "violet",
            side,
            [
                ((0.392, 1.075, 0.081), 0.017, 0.020),
                ((0.419, 1.024, 0.116), 0.040, 0.035),
                ((0.445, 0.975, 0.137), 0.049, 0.036),
                ((0.441, 0.913, 0.157), 0.065, 0.041),
                ((0.431, 0.856, 0.165), 0.066, 0.030),
                ((0.422, 0.821, 0.159), 0.029, 0.020),
            ],
            sides=16,
        )
        alien_curve(
            "Palm receptor",
            forearm,
            "pink",
            side,
            [
                ((0.413, 0.948, 0.182), 0.004, 0.006),
                ((0.425, 0.913, 0.201), 0.010, 0.012),
                ((0.428, 0.879, 0.199), 0.011, 0.011),
                ((0.444, 0.850, 0.190), 0.005, 0.007),
            ],
            sides=10,
        )
        for digit, direction in enumerate((0.04, 0.016, -0.024)):
            x = 0.493 - 0.061 * digit
            y = 0.739 - 0.017 * digit
            alien_curve(
                "Curled digit",
                forearm,
                "violet",
                side,
                [
                    ((x, 0.855, 0.121), 0.031, 0.035),
                    ((x + direction, y + 0.045, 0.139), 0.030, 0.031),
                    ((x + direction * 0.85, y + 0.019, 0.177), 0.023, 0.023),
                    ((x + direction * 0.54, y + 0.028, 0.207), 0.011, 0.012),
                ],
                sides=10,
            )
        ellipse(
            "Opposing thumb",
            forearm,
            "violet",
            (side * 0.329, 0.889, 0.152),
            (0.072, 0.121, 0.097),
            side * 28,
        )

        alien_curve(
            "Curved thigh",
            leg,
            "wine",
            side,
            [
                ((0.134, 0.839, -0.029), 0.086, 0.079),
                ((0.169, 0.779, -0.003), 0.102, 0.098),
                ((0.201, 0.687, 0.061), 0.107, 0.105),
                ((0.219, 0.586, 0.077), 0.086, 0.089),
                ((0.205, 0.508, 0.071), 0.062, 0.066),
                ((0.198, 0.441, 0.065), 0.056, 0.059),
            ],
            guide=(1, 0, 0),
        )
        alien_curve(
            "Tapering calf",
            shin,
            "wine",
            side,
            [
                ((0.191, 0.477, 0.064), 0.053, 0.056),
                ((0.202, 0.425, 0.060), 0.073, 0.068),
                ((0.228, 0.361, 0.028), 0.082, 0.082),
                ((0.229, 0.293, -0.010), 0.074, 0.077),
                ((0.218, 0.223, -0.040), 0.051, 0.062),
                ((0.212, 0.150, -0.043), 0.049, 0.052),
            ],
            guide=(1, 0, 0),
        )
        alien_curve(
            "Swept tibial crest",
            shin,
            "violet",
            side,
            [
                ((0.179, 0.506, 0.092), 0.022, 0.024),
                ((0.205, 0.458, 0.113), 0.059, 0.042),
                ((0.235, 0.398, 0.104), 0.068, 0.041),
                ((0.251, 0.330, 0.073), 0.058, 0.036),
                ((0.243, 0.267, 0.033), 0.041, 0.030),
                ((0.226, 0.200, 0.003), 0.016, 0.018),
            ],
            sides=16,
        )
        alien_bead("Ankle seal", foot, "violet", ankle, (0.139, 0.139, 0.163))
        alien_curve(
            "Paddle foot",
            foot,
            "violet",
            side,
            [
                ((0.214, 0.170, -0.077), 0.054, 0.066),
                ((0.216, 0.146, -0.025), 0.090, 0.086),
                ((0.229, 0.101, 0.051), 0.094, 0.066),
                ((0.248, 0.058, 0.117), 0.060, 0.038),
                ((0.257, 0.046, 0.151), 0.020, 0.013),
            ],
            guide=(1, 0, 0),
        )

        alien_curve(
            "Field coil spine",
            wing,
            "violet",
            side,
            [
                ((0.219, 1.25, -0.086), 0.079, 0.086),
                ((0.318, 1.266, -0.191), 0.091, 0.105),
                ((0.435, 1.324, -0.310), 0.109, 0.086),
                ((0.562, 1.429, -0.397), 0.085, 0.073),
            ],
        )
        alien_curve(
            "Hinge cuticle",
            outer,
            "wine",
            side,
            [
                ((0.519, 1.461, -0.368), 0.049, 0.056),
                ((0.559, 1.417, -0.397), 0.094, 0.091),
                ((0.604, 1.365, -0.408), 0.079, 0.064),
                ((0.636, 1.319, -0.439), 0.045, 0.030),
            ],
        )
        alien_curve(
            "Crescent field carapace",
            outer,
            "violet",
            side,
            [
                ((0.526, 1.228, -0.355), 0.010, 0.013),
                ((0.550, 1.112, -0.423), 0.047, 0.041),
                ((0.678, 1.137, -0.499), 0.087, 0.067),
                ((0.748, 1.276, -0.533), 0.110, 0.070),
                ((0.697, 1.427, -0.502), 0.104, 0.066),
                ((0.617, 1.541, -0.420), 0.064, 0.052),
                ((0.590, 1.695, -0.357), 0.011, 0.012),
            ],
        )
        alien_curve(
            "Field gill lip",
            outer,
            "wine",
            side,
            [
                ((0.610, 1.151, -0.425), 0.019, 0.025),
                ((0.686, 1.193, -0.442), 0.036, 0.039),
                ((0.725, 1.262, -0.451), 0.054, 0.038),
                ((0.723, 1.338, -0.454), 0.054, 0.041),
                ((0.681, 1.428, -0.430), 0.047, 0.032),
                ((0.631, 1.540, -0.373), 0.026, 0.023),
                ((0.611, 1.610, -0.361), 0.013, 0.013),
            ],
        )
        for x, y, z, reach in [
            (0.660, 1.201, -0.408, 0.026),
            (0.686, 1.252, -0.410, 0.042),
            (0.688, 1.312, -0.414, 0.052),
            (0.667, 1.376, -0.409, 0.053),
            (0.637, 1.440, -0.379, 0.039),
        ]:
            alien_curve(
                "Field gill",
                outer,
                "pink",
                side,
                [
                    ((x - reach * 0.34, y - 0.018, z - 0.010), 0.003, 0.006),
                    ((x, y, z), 0.007, 0.009),
                    ((x + reach * 0.38, y + 0.010, z - 0.002), 0.009, 0.009),
                    ((x + reach, y + 0.016, z - 0.016), 0.004, 0.006),
                ],
                sides=10,
            )

    alien_curve(
        "Trailing wake",
        "Tail",
        "wine",
        1,
        [
            ((0, 0.85, -0.153), 0.107, 0.094),
            ((0.011, 0.744, -0.283), 0.104, 0.079),
            ((0.091, 0.672, -0.445), 0.087, 0.065),
            ((0.157, 0.703, -0.612), 0.060, 0.047),
            ((0.141, 0.802, -0.747), 0.040, 0.032),
            ((0.085, 0.877, -0.811), 0.022, 0.024),
        ],
        guide=(1, 0, 0),
    )
    alien_curve(
        "Wake tip",
        "Tail",
        "violet",
        1,
        [
            ((0.145, 0.767, -0.715), 0.039, 0.037),
            ((0.115, 0.837, -0.776), 0.049, 0.035),
            ((0.078, 0.892, -0.825), 0.036, 0.027),
            ((0.041, 0.914, -0.844), 0.015, 0.013),
        ],
        guide=(1, 0, 0),
    )
    alien_curve(
        "Wake photophore",
        "Tail",
        "pink",
        1,
        [
            ((0.133, 0.809, -0.749), 0.005, 0.009),
            ((0.100, 0.856, -0.774), 0.013, 0.014),
            ((0.075, 0.883, -0.796), 0.013, 0.010),
            ((0.046, 0.906, -0.816), 0.006, 0.010),
        ],
        guide=(1, 0, 0),
        sides=10,
    )


def clothing(group):
    if group.startswith("Wear"):
        return group[4:6]
    if group.startswith("Base"):
        return group[4] + "0"
    return ""


def bake_openness(meshes, samples):
    # 円盤上に黄金角で点を並べ、コサイン加重の半球に持ち上げる。
    directions = []
    golden_angle = math.pi * (3 - math.sqrt(5))
    for step in range(samples):
        radius_squared = (step + 0.5) / samples
        radius = math.sqrt(radius_squared)
        angle = golden_angle * step
        directions.append(
            (
                radius * math.cos(angle),
                radius * math.sin(angle),
                math.sqrt(1 - radius_squared),
            )
        )

    clothing_groups = {group: clothing(group) for group in pivots}
    joints = {
        group: parent if clothing_groups[group] else group
        for group, (parent, _) in pivots.items()
    }
    positions = {
        key: [
            tuple(p + t for p, t in zip(vertex[:3], pivots[key[0]][1]))
            for vertex in vertices
        ]
        for key, (vertices, _, _) in meshes.items()
    }
    openness = {}
    for outfit_key in sorted({clothing_groups[group] for group, _ in meshes}):
        points, faces, face_joints = [], [], []
        for key, (_, triangles, _) in meshes.items():
            group = key[0]
            # 素体には衣装の影を残さず、衣装は自身と常に表示される部品だけを見る。
            if clothing_groups[group] not in ("", outfit_key):
                continue
            offset = len(points)
            points.extend(positions[key])
            faces.extend(
                tuple(offset + index for index in triangle)
                for triangle in zip(triangles[::3], triangles[1::3], triangles[2::3])
            )
            face_joints.extend([joints[group]] * (len(triangles) // 3))
        tree = BVHTree.FromPolygons(points, faces, all_triangles=True)
        occluding_joints = set(face_joints)

        for key, (vertices, _, _) in meshes.items():
            group = key[0]
            if clothing_groups[group] != outfit_key:
                continue
            joint = joints[group]
            # よく動く関節どうしでは、接触のごく近くだけを焼く。
            distances = dict.fromkeys(occluding_joints, 0.065)
            for other in distances:
                if pivots[other][0] == joint or pivots[joint][0] == other:
                    distances[other] = 0.105
            distances[joint] = 0.18
            values = bytearray()
            for point, vertex in zip(positions[key], vertices):
                normal = Vector(vertex[3:]).normalized()
                tangent = normal.orthogonal().normalized()
                bitangent = normal.cross(tangent)
                origin = Vector(point) + normal * 0.0015
                shade = 0
                for x, y, z in directions:
                    ray = tangent * x + bitangent * y + normal * z
                    _, _, face, distance = tree.ray_cast(origin, ray, 0.18)
                    if face is None:
                        continue
                    reach = distances[face_joints[face]]
                    fade = max(0, 1 - distance / reach)
                    # 鋭い縁では法線をずらしても元の面に当たるため、直近の影を弱める。
                    shade += min(1, distance / 0.006) * fade * fade
                values.append(round(255 * (1 - 0.68 * shade / samples)))
            openness[key] = values
    return openness


def save(index, directory, samples):
    path = directory / f"{index:02d}.bytes"
    skeleton = list(pivots)
    palettes = list(PALETTE)
    output = bytearray(b"PM03")

    def write(fmt, *values):
        output.extend(struct.pack("<" + fmt, *values))

    def name(value):
        data = value.encode("ascii")
        write("B", len(data))
        output.extend(data)

    write("H", len(skeleton))
    for group, (parent, point) in pivots.items():
        name(group)
        old = pivots[parent][1] if parent else (0, 0, 0)
        write(
            "hfff",
            skeleton.index(parent) if parent else -1,
            *(i - j for i, j in zip(point, old)),
        )
    write("H", len(palettes))
    for key, (color, metallic, roughness, emission) in PALETTE.items():
        write("fff", metallic, 1 - roughness, emission)
        write("BBB", *bytes.fromhex(color))
    meshes = {}
    bpy.context.view_layer.update()
    deps = bpy.context.evaluated_depsgraph_get()
    for group, mat, obj in parts:
        vertices, triangles, lookup = meshes.setdefault((group, mat), ([], [], {}))
        evaluated = obj.evaluated_get(deps)
        data = evaluated.to_mesh()
        data.calc_loop_triangles()
        matrix = evaluated.matrix_world
        normal_matrix = matrix.to_3x3().inverted().transposed()
        pivot = pivots[group][1]
        for face in data.loop_triangles:
            for loop in face.loops:
                vertex = data.vertices[data.loops[loop].vertex_index]
                position = tuple(
                    p - t for p, t in zip(unity(matrix @ vertex.co), pivot)
                )
                normal = unity(
                    (normal_matrix @ data.corner_normals[loop].vector).normalized()
                )
                point = tuple(round(v, 5) for v in position + normal)
                tri_index = lookup.get(point)
                if tri_index is None:
                    tri_index = len(vertices)
                    vertices.append(point)
                    lookup[point] = tri_index
                triangles.append(tri_index)
        evaluated.to_mesh_clear()
    # 開眼時に内側へ収納したまぶたの影を、眼球や閉じたまぶたに残さない。
    fixed = {
        key: mesh
        for key, mesh in meshes.items()
        if not key[0].endswith(("LidUpper", "LidLower", "ScreenRest"))
    }
    openness = bake_openness(fixed, samples)
    for key in meshes.keys() - fixed.keys():
        openness[key] = bytes([255]) * len(meshes[key][0])
    write("H", len(meshes))
    for (group, mat), (vertices, triangles, _) in meshes.items():
        write(
            "HHHI",
            skeleton.index(group),
            palettes.index(mat),
            len(vertices),
            len(triangles),
        )
        origin = pivots[group][1]
        for vertex, value in zip(vertices, openness[group, mat]):
            # 直立した姿勢で塗れば、関節をまたぐ大きな模様も同じ位置でつながる。
            point = tuple(p + t for p, t in zip(vertex[:3], origin))
            light, gloss = actor_paint.coating(index, group, mat, point, vertex[3:])
            write(
                "fffhhhBBB",
                *vertex[:3],
                *(round(n * 32767) for n in vertex[3:]),
                round(128 + 254 * light),
                round(128 + 254 * gloss),
                value,
            )
        for triangle in triangles:
            write("H", triangle)
    path.write_bytes(output)
    print(
        f"{path.name}: {sum(len(v) for v, _, _ in meshes.values())} points; {len(meshes)} draw groups",
        flush=True,
    )


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    parts.clear()
    pivots.clear()


def preview(worn, filename="paramon-hero.png"):
    for group, _, obj in parts:
        obj.hide_render = (
            group.startswith("Wear")
            and int(group[5]) != worn
            or group.startswith("Base")
            and worn != 0
        )
    world = bpy.context.scene.world
    world.use_nodes = True
    world.node_tree.nodes.get("Background").inputs[0].default_value = (
        0.27,
        0.35,
        0.42,
        1,
    )
    world.node_tree.nodes.get("Background").inputs[1].default_value = 0.45
    bpy.ops.mesh.primitive_plane_add(size=200)
    bpy.context.object.data.materials.append(material("teal"))
    for at, strength, size, color in [
        ((-3, 4, 5), 420, 4, (1, 0.78, 0.60)),
        ((4, 3, 4), 330, 3, (0.48, 0.70, 1)),
        ((0, 4, -3), 730, 2, (0.85, 0.92, 1)),
    ]:
        bpy.ops.object.light_add(type="AREA", location=blender(at))
        lamp = bpy.context.object
        lamp.data.energy = strength
        lamp.data.shape = "DISK"
        lamp.data.size = size
        lamp.data.color = color
        lamp.rotation_euler = (
            (blender((0, 1.2, 0)) - lamp.location).to_track_quat("-Z", "Y").to_euler()
        )
    bpy.ops.object.camera_add(location=blender((2.25, 1.43, 4.6)))
    camera = bpy.context.object
    camera.rotation_euler = (
        (blender((0, 1.10, 0.015)) - camera.location)
        .to_track_quat("-Z", "Y")
        .to_euler()
    )
    camera.data.lens = 63
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 16
    scene.render.resolution_x = 600
    scene.render.resolution_y = 700
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(Path(gettempdir()) / filename)
    bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("modes", nargs="*", metavar="MODE")
    parser.add_argument("--portraits", action="store_true")
    parser.add_argument("--size", type=int, default=512)
    parser.add_argument("--samples", type=int, default=128)
    parser.add_argument("--ao-samples", type=int, default=4096)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--species", type=int, nargs="+", choices=range(1, 31))
    parser.add_argument("--target", action="store_true")
    options = parser.parse_intermixed_args(args)
    if set(options.modes) - {"hero", "preview", "wear1", "wear2"}:
        parser.error("modes: hero, preview, wear1, wear2")
    if options.ao_samples < 1:
        parser.error("--ao-samples must be positive")
    if options.target and (options.species or options.portraits or options.modes):
        parser.error("--target must be used without actor selection or hero modes")
    if not options.output:
        options.output = (
            ROOT.parents[2] / "Presentation/Resources/Portraits"
            if options.portraits
            else ROOT
        )
    options.output.mkdir(parents=True, exist_ok=True)
    if (options.species or options.portraits) and options.modes:
        parser.error("enemy selection cannot be combined with hero modes")
    if not (options.species or options.portraits or options.target):
        clear()
        hero()
        save(0, options.output, options.ao_samples)
        if "preview" in options.modes:
            preview(
                1 if "wear1" in options.modes else 2 if "wear2" in options.modes else 0
            )
    if "hero" not in options.modes and not options.target:
        enemies = (
            golem,
            wolf,
            dragon,
            plant,
            android,
            insect,
            ocean,
            bird,
            dinosaur,
            alien,
            *importlib.import_module("actors_ocean").MODELS,
            *importlib.import_module("actors_orbit").MODELS,
        )
        for i, build in enumerate(enemies, 1):
            if options.species and i not in options.species:
                continue
            clear()
            eyes = importlib.import_module("rival_eyes")
            PALETTE.update({"iris_" + key: tone for key, tone in eyes.PAINT.items()})
            PALETTE.update(eyes.EXTRA)
            build()
            importlib.import_module("actors_regalia").sculpt(i, parts)
            importlib.import_module("rival_silhouettes").apply(i, parts, pivots)
            if options.portraits:
                import render_portraits

                render_portraits.draw(i, parts, options)
            else:
                save(i, options.output, options.ao_samples)

    if not (options.species or options.portraits or "hero" in options.modes):
        import actor_target

        for hue in ("amber", "blue", "gold", "lime", "teal", "leaf", "ocean", "violet"):
            PALETTE["iris_" + hue] = PALETTE[hue]
        for hue in ("ink", "paper", "mint", "petal", "outer"):
            PALETTE.pop("iris_" + hue, None)
        clear()
        actor_target.build()
        save(actor_target.TARGET_ID, options.output, options.ao_samples)


if __name__ == "__main__":
    main()
