"""Blender で主人公と対戦相手の形状を作る。

実行: Blender -b --python scripts/generate_actors.py
引数: -- hero で主人公のみ。preview で主人公を一枚レンダリングする。
"""

import math
import random
import struct
import sys
from pathlib import Path
from tempfile import gettempdir

import bmesh
import bpy
from mathutils import Vector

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


def hero_tail_plate(name, mat, rings):
    sides = 20
    vertices = []
    for height, depth, width, thickness, slope in rings:
        normal_y = 1 / math.hypot(1, slope)
        normal_z = slope * normal_y
        for i in range(sides):
            angle = math.tau * i / sides
            offset = thickness * math.sin(angle)
            vertices.append(
                (
                    width * math.cos(angle),
                    height + normal_y * offset,
                    depth + normal_z * offset,
                )
            )
    faces = [tuple(range(sides))]
    for ring in range(len(rings) - 1):
        for i in range(sides):
            left = ring * sides + i
            right = ring * sides + (i + 1) % sides
            faces.append((left, left + sides, right + sides, right))
    faces.append(tuple(reversed(range(len(vertices) - sides, len(vertices)))))
    mesh(name, "Tail", mat, vertices, faces, True)


def hero():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.65, 0.03))
    joint("Tail", "Body", (0, 0.98, -0.17))
    joint("Base2", "Body", (0, 0, 0))
    shell(
        "Torso ceramic shell",
        "Body",
        "porcelain",
        (0, 1.25, -0.015),
        [
            (-0.258, 0.124, 0.103, -0.006),
            (-0.222, 0.166, 0.132, -0.006),
            (-0.12, 0.184, 0.149, 0),
            (-0.022, 0.225, 0.175, 0.012),
            (0.092, 0.268, 0.191, 0.003),
            (0.153, 0.272, 0.174, -0.010),
            (0.208, 0.226, 0.143, -0.018),
            (0.248, 0.163, 0.109, -0.025),
            (0.271, 0.103, 0.084, -0.009),
        ],
        0.67,
    )
    shell(
        "Waist gasket",
        "Body",
        "carbon",
        (0, 0.98, 0),
        [
            (-0.09, 0.15, 0.105, 0),
            (-0.055, 0.205, 0.133, 0),
            (0.06, 0.191, 0.126, 0),
            (0.095, 0.13, 0.10, 0),
        ],
        0.75,
    )
    shell(
        "Fixed collar",
        "Body",
        "carbon",
        (0, 1.5, 0.005),
        [
            (-0.04, 0.128, 0.105, -0.014),
            (-0.016, 0.153, 0.118, -0.010),
            (0.027, 0.143, 0.111, 0),
            (0.044, 0.118, 0.098, 0),
        ],
        0.84,
    )
    ellipse("Floating collar bearing", "Head", "aluminum", (0, 1.546, 0.010), (0.214, 0.113, 0.203))
    ellipse("Neck gaiter", "Head", "carbon", (0, 1.57, 0.026), (0.199, 0.175, 0.191))
    panel(
        "Sternal armor",
        "Base2",
        "carbon",
        [
            (-0.16, 1.36, 0.193),
            (-0.113, 1.18, 0.193),
            (0, 1.14, 0.215),
            (0.113, 1.18, 0.193),
            (0.16, 1.36, 0.193),
            (0.09, 1.44, 0.184),
            (-0.09, 1.44, 0.184),
        ],
        0.033,
    )
    panel(
        "Sternal light",
        "Base2",
        "amber",
        [
            (-0.098, 1.36, 0.213),
            (-0.073, 1.32, 0.222),
            (0, 1.30, 0.230),
            (0.073, 1.32, 0.222),
            (0.098, 1.36, 0.213),
            (0, 1.34, 0.239),
        ],
        0.010,
        0.006,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        shoulder = (0.245 * side, 1.37, -0.02)
        elbow = (0.338 * side, 1.105, 0.017)
        fist = (0.392 * side, 0.891, 0.070)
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
        ellipse("Shoulder bearing", arm, "carbon", shoulder, (0.22, 0.222, 0.21))
        shell(
            "Swept shoulder cover",
            arm,
            "porcelain",
            (0.29 * side, 1.355, 0),
            [
                (-0.086, 0.028, 0.045, 0.005),
                (-0.071, 0.074, 0.077, 0.01),
                (-0.015, 0.103, 0.111, 0.012),
                (0.038, 0.098, 0.108, 0.006),
                (0.063, 0.069, 0.082, -0.001),
                (0.077, 0.027, 0.044, -0.006),
            ],
            0.92,
            24,
        )
        ellipse(
            "Shoulder shell fastener",
            arm,
            "orange",
            (0.317 * side, 1.360, 0.119),
            (0.068, 0.056, 0.040),
            -18 * side,
        )
        rod("Upper arm linkage", arm, "carbon", shoulder, elbow, 0.064)
        ellipse(
            "Upper arm guard",
            arm,
            "aluminum",
            (0.303 * side, 1.202, 0.012),
            (0.146, 0.159, 0.131),
            15 * side,
        )
        ellipse("Elbow socket", forearm, "orange", elbow, (0.135, 0.132, 0.15))
        shell(
            "Forearm shell",
            forearm,
            "porcelain",
            (0.362 * side, 1.01, 0.044),
            [
                (-0.077, 0.055, 0.054, 0.014),
                (-0.054, 0.078, 0.072, 0.012),
                (0.047, 0.082, 0.085, -0.005),
                (0.080, 0.057, 0.054, -0.014),
            ],
            0.77,
        )
        ellipse(
            "Glove palm",
            forearm,
            "carbon",
            (fist[0], fist[1] + 0.018, fist[2] - 0.012),
            (0.136, 0.141, 0.146),
            12 * side,
        )
        ellipse(
            "Glove thumb",
            forearm,
            "carbon",
            (fist[0] - 0.057 * side, fist[1] - 0.004, fist[2] + 0.036),
            (0.052, 0.083, 0.065),
            -21 * side,
        )
        for i, drop in enumerate((0.028, 0.041, 0.044, 0.033)):
            x = fist[0] + (i - 1.5) * 0.029 * side
            shell(
                "Glove finger",
                forearm,
                "carbon",
                (x, fist[1] - drop, fist[2] + 0.021),
                [
                    (-0.039, 0.009, 0.018, 0.005),
                    (-0.027, 0.016, 0.031, 0.005),
                    (-0.012, 0.018, 0.040, 0.002),
                    (0.024, 0.017, 0.038, -0.003),
                    (0.040, 0.012, 0.024, -0.005),
                ],
                segments=12,
            )
            round_box(
                "Glove knuckle",
                forearm,
                "aluminum",
                (x, fist[1] - drop + 0.02, fist[2] + 0.057),
                (0.024, 0.039, 0.020),
                0.007,
                10 * side,
            )
        rod(
            "Glove wrist ring",
            forearm,
            "black",
            (0.381 * side, 0.936, 0.062),
            (0.376 * side, 0.957, 0.059),
            0.063,
            sides=20,
        )
        rod("Thigh joint", leg, "carbon", hip, knee, 0.062)
        shell(
            "Thigh shell",
            leg,
            "porcelain",
            (0.145 * side, 0.714, 0.006),
            [
                (-0.124, 0.064, 0.067, 0.015),
                (-0.104, 0.088, 0.086, 0.013),
                (0.04, 0.111, 0.101, 0),
                (0.108, 0.096, 0.087, -0.004),
                (0.132, 0.071, 0.067, -0.008),
            ],
            0.83,
        )
        ellipse("Knee hinge", shin, "carbon", knee, (0.176, 0.170, 0.16))
        round_box(
            "Knee plate",
            shin,
            "orange",
            (0.168 * side, 0.535, 0.110),
            (0.136, 0.12, 0.058),
            0.034,
            side * 7,
        )
        rod("Lower shin gasket", shin, "carbon", knee, ankle, 0.046)
        shell(
            "Shin shell",
            shin,
            "porcelain",
            (0.172 * side, 0.338, 0),
            [
                (-0.133, 0.063, 0.071, -0.022),
                (-0.098, 0.089, 0.072, -0.014),
                (0.07, 0.097, 0.096, 0.026),
                (0.129, 0.072, 0.074, 0.031),
            ],
            0.74,
        )
        round_box(
            "Flexible foot",
            base_shoe,
            "carbon",
            (0.173 * side, 0.095, 0.040),
            (0.199, 0.17, 0.28),
            0.055,
        )
        round_box(
            "Toe cover",
            base_shoe,
            "porcelain",
            (0.173 * side, 0.078, 0.108),
            (0.181, 0.117, 0.208),
            0.047,
        )
        for toe in range(2):
            round_box(
                "Toe seam",
                base_shoe,
                "carbon",
                ((0.146 + 0.054 * toe) * side, 0.093, 0.208),
                (0.009, 0.049, 0.014),
                0.003,
            )
        ear = tag + "Ear"
        joint(ear, "Head", (0.208 * side, 1.888, -0.045))
        panel(
            "Ceramic ear shell",
            ear,
            "porcelain",
            mirrored(
                [
                    (0.123, 1.873, -0.041),
                    (0.246, 1.858, -0.049),
                    (0.290, 1.954, -0.065),
                    (0.328, 2.105, -0.095),
                    (0.312, 2.173, -0.098),
                    (0.285, 2.180, -0.092),
                    (0.226, 2.130, -0.077),
                    (0.167, 2.036, -0.052),
                ],
                side,
            ),
            0.104,
            0.023,
        )
        panel(
            "Ear lining",
            ear,
            "carbon",
            mirrored(
                [
                    (0.166, 1.909, -0.031),
                    (0.235, 1.904, -0.039),
                    (0.268, 1.968, -0.053),
                    (0.301, 2.100, -0.077),
                    (0.292, 2.145, -0.077),
                    (0.244, 2.104, -0.063),
                    (0.205, 2.041, -0.045),
                ],
                side,
            ),
            0.014,
            0.015,
        )
        panel(
            "Ear inlay",
            ear,
            "orange",
            mirrored(
                [
                    (0.198, 1.946, -0.023),
                    (0.232, 1.941, -0.033),
                    (0.269, 2.029, -0.050),
                    (0.287, 2.115, -0.063),
                    (0.252, 2.086, -0.052),
                    (0.219, 2.029, -0.039),
                ],
                side,
            ),
            0.010,
            0.011,
        )
        ellipse(
            "Cheek gasket",
            "Head",
            "carbon",
            (0.218 * side, 1.713, 0.090),
            (0.165, 0.140, 0.230),
            13 * side,
        )
        ellipse(
            "Ceramic cheek pod",
            "Head",
            "porcelain",
            (0.218 * side, 1.711, 0.148),
            (0.155, 0.110, 0.170),
            13 * side,
        )
        for vent in range(2):
            round_box(
                "Cheek air slot",
                "Head",
                "aluminum",
                (
                    (0.220 + vent * 0.022) * side,
                    1.709 + vent * 0.008,
                    0.232 - 0.004 * vent,
                ),
                (0.009, 0.024, 0.008),
                0.002,
                13 * side,
            )
        eye = tag + "Eye"
        center = (0.114 * side, 1.819, 0.263)
        joint(eye, "Head", center)
        ellipse("Amber iris", eye, "amber", center, (0.110, 0.106, 0.056))
        ellipse(
            "Dark pupil",
            eye,
            "black",
            (0.108 * side, 1.819, 0.283),
            (0.080, 0.083, 0.026),
        )
        ellipse(
            "Primary eye reflection",
            eye,
            "porcelain",
            (0.108 * side - 0.016, 1.837, 0.294),
            (0.020, 0.021, 0.010),
        )
        ellipse(
            "Secondary eye reflection",
            eye,
            "porcelain",
            (0.108 * side + 0.014, 1.808, 0.295),
            (0.009, 0.009, 0.008),
        )
    shell(
        "Cranial ceramic",
        "Head",
        "porcelain",
        (0, 1.765, 0),
        [
            (-0.194, 0.095, 0.12, 0.027),
            (-0.163, 0.20, 0.176, 0.05),
            (-0.078, 0.273, 0.20, 0.022),
            (0.066, 0.278, 0.218, -0.005),
            (0.145, 0.228, 0.17, -0.034),
            (0.184, 0.148, 0.121, -0.038),
            (0.195, 0.070, 0.067, -0.038),
        ],
        0.86,
    )
    shell(
        "Gloss visor",
        "Head",
        "black",
        (0, 1.799, 0.119),
        [
            (-0.084, 0.127, 0.099, 0.004),
            (-0.059, 0.196, 0.117, 0.012),
            (0.014, 0.233, 0.134, 0.015),
            (0.080, 0.200, 0.131, 0.013),
            (0.102, 0.137, 0.093, 0.008),
        ],
        0.78,
    )
    panel(
        "Forehead sweep",
        "Head",
        "orange",
        [
            (-0.102, 1.913, 0.15),
            (-0.055, 1.928, 0.176),
            (-0.028, 1.954, 0.098),
            (0.030, 1.954, 0.098),
            (0.055, 1.928, 0.176),
            (0.102, 1.913, 0.15),
            (0, 1.903, 0.216),
        ],
        0.018,
        0.007,
    )
    ellipse("Muzzle", "Head", "porcelain", (0, 1.667, 0.191), (0.250, 0.157, 0.244))
    ellipse(
        "Black ceramic nose",
        "Head",
        "black",
        (0, 1.709, 0.300),
        (0.090, 0.056, 0.064),
    )
    upper_lip = []
    lower_lip = []
    for i in range(15):
        across = (i - 7) / 7
        x = 0.073 * across
        y = 1.641 + 0.019 * across**2 + 0.004 * across
        half_width = 0.007 * math.cos(across * math.pi / 2) + 0.0005
        for lip, edge in [(upper_lip, y + half_width), (lower_lip, y - half_width)]:
            # 継ぎ目を頬の曲面に沿わせ、横から見ても浮かせない。
            front = 0.191 + 0.122 * math.sqrt(
                1 - (x / 0.125) ** 2 - ((edge - 1.667) / 0.0785) ** 2
            )
            lip.append((x, edge, front + 0.003))
    smile_faces = [(i, i + 15, i + 16, i + 1) for i in range(14)]
    mesh("Smile seam", "Head", "carbon", upper_lip + lower_lip, smile_faces, True)
    rod(
        "Tail root",
        "Tail",
        "carbon",
        (0, 0.994, -0.152),
        (0, 0.946, -0.343),
        0.093,
        0.103,
    )
    hero_tail_plate(
        "Ceramic tail housing",
        "porcelain",
        [
            (0.951, -0.290, 0.078, 0.073, -0.13),
            (0.949, -0.335, 0.094, 0.091, -0.03),
            (0.953, -0.394, 0.113, 0.108, 0.10),
            (0.970, -0.475, 0.121, 0.114, 0.29),
            (1.003, -0.548, 0.114, 0.108, 0.47),
            (1.039, -0.612, 0.099, 0.091, 0.56),
            (1.057, -0.640, 0.087, 0.080, 0.62),
            (1.063, -0.650, 0.081, 0.074, 0.65),
        ],
    )
    hero_tail_plate(
        "Tail gasket",
        "carbon",
        [
            (1.060, -0.644, 0.078, 0.072, 0.63),
            (1.076, -0.669, 0.077, 0.071, 0.65),
        ],
    )
    hero_tail_plate(
        "Orange tail cap",
        "orange",
        [
            (1.073, -0.664, 0.078, 0.072, 0.65),
            (1.080, -0.675, 0.080, 0.074, 0.66),
            (1.106, -0.716, 0.071, 0.067, 0.65),
            (1.126, -0.751, 0.053, 0.051, 0.58),
            (1.139, -0.781, 0.032, 0.032, 0.53),
            (1.145, -0.795, 0.013, 0.016, 0.51),
            (1.146, -0.799, 0.004, 0.006, 0.48),
        ],
    )
    outfit()


def outfit():
    for slot, parent, point in [
        (0, "Head", (0, 1.65, 0.03)),
        (1, "Head", (0, 1.65, 0.03)),
        (2, "Body", (0, 0, 0)),
        (5, "Body", (0, 0, 0)),
    ]:
        for option in (1, 2):
            joint(f"Wear{slot}{option}", parent, point)
    shell(
        "Cap crown",
        "Wear01",
        "orange",
        (0, 1.91, -0.021),
        [
            (-0.018, 0.231, 0.172, 0),
            (0.014, 0.237, 0.178, -0.004),
            (0.064, 0.215, 0.170, -0.009),
            (0.109, 0.164, 0.139, -0.017),
            (0.133, 0.100, 0.093, -0.020),
            (0.142, 0.028, 0.034, -0.023),
        ],
        0.89,
    )
    shell(
        "Cap sweatband",
        "Wear01",
        "carbon",
        (0, 1.91, -0.021),
        [
            (-0.022, 0.226, 0.172, 0),
            (-0.017, 0.234, 0.174, 0),
            (-0.001, 0.236, 0.178, -0.002),
            (0.005, 0.231, 0.172, 0),
        ],
        0.89,
    )
    ellipse("Cap bill piping", "Wear01", "orange", (0, 1.891, 0.157), (0.413, 0.039, 0.350))
    ellipse("Cap bill", "Wear01", "carbon", (0, 1.898, 0.157), (0.408, 0.039, 0.347))
    ellipse("Cap button", "Wear01", "carbon", (0, 2.052, -0.044), (0.047, 0.021, 0.040))
    panel(
        "Cap badge",
        "Wear01",
        "porcelain",
        [
            (-0.067, 1.953, 0.150),
            (0, 1.938, 0.157),
            (0.067, 1.953, 0.150),
            (0.067, 1.981, 0.134),
            (0, 1.968, 0.153),
            (-0.067, 1.981, 0.134),
        ],
        0.012,
        0.005,
    )
    shell(
        "Helmet shell",
        "Wear02",
        "carbon",
        (0, 1.89, -0.036),
        [
            (-0.058, 0.252, 0.188, -0.003),
            (-0.03, 0.268, 0.200, 0),
            (0.067, 0.250, 0.181, 0),
            (0.125, 0.184, 0.128, -0.015),
            (0.149, 0.135, 0.095, -0.020),
            (0.159, 0.054, 0.056, -0.022),
        ],
        0.78,
    )
    panel(
        "Helmet chevron",
        "Wear02",
        "orange",
        [
            (-0.166, 1.883, 0.176),
            (0, 1.93, 0.200),
            (0.166, 1.883, 0.176),
            (0.139, 1.938, 0.164),
            (0, 1.965, 0.184),
            (-0.139, 1.938, 0.164),
        ],
        0.030,
    )
    for side in (-1, 1):
        ellipse(
            "Helmet earpiece",
            "Wear02",
            "orange",
            (0.269 * side, 1.828, -0.012),
            (0.096, 0.155, 0.144),
        )
        ellipse(
            "Goggle frame",
            "Wear11",
            "orange",
            (0.121 * side, 1.826, 0.254),
            (0.244, 0.152, 0.109),
            9 * side,
        )
        ellipse(
            "Goggle lens",
            "Wear11",
            "teal",
            (0.127 * side, 1.829, 0.284),
            (0.197, 0.119, 0.074),
            9 * side,
        )
        round_box(
            "Goggle glint",
            "Wear11",
            "blue",
            (0.125 * side, 1.849, 0.316),
            (0.097, 0.010, 0.013),
            0.004,
            9 * side,
        )
    round_box(
        "Goggle bridge", "Wear11", "carbon", (0, 1.826, 0.277), (0.084, 0.028, 0.035)
    )
    panel(
        "Filter mask",
        "Wear12",
        "carbon",
        [
            (-0.172, 1.706, 0.300),
            (-0.130, 1.592, 0.299),
            (0, 1.566, 0.350),
            (0.130, 1.592, 0.299),
            (0.172, 1.706, 0.300),
            (0.115, 1.75, 0.348),
            (0, 1.735, 0.400),
            (-0.115, 1.75, 0.348),
        ],
        0.052,
        0.021,
    )
    for side in (-1, 1):
        rod(
            "Mask orange filter",
            "Wear12",
            "orange",
            (0.112 * side, 1.645, 0.302),
            (0.117 * side, 1.645, 0.344),
            0.061,
            0.048,
        )
        round_box(
            "Mask vents",
            "Wear12",
            "aluminum",
            (0.119 * side, 1.645, 0.342),
            (0.059, 0.016, 0.018),
            0.005,
        )
    shell(
        "Textile jacket",
        "Wear21",
        "carbon",
        (0, 1.24, -0.005),
        [
            (-0.277, 0.164, 0.155, 0),
            (-0.243, 0.207, 0.178, 0),
            (-0.157, 0.216, 0.184, 0.009),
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
            (-0.021, 0.181, 0.160, 0),
            (0.016, 0.207, 0.173, 0),
            (0.028, 0.205, 0.173, 0),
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
                (0.097, 0.096, 0.090, -0.011),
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
            ((0.027, 1.387, 0.219), (0.027, 1.331, 0.230)),
            ((0.091, 1.388, 0.218), (0.091, 1.333, 0.227)),
            ((0.160, 1.394, 0.197), (0.160, 1.342, 0.210)),
            ((0.211, 1.408, 0.171), (0.211, 1.359, 0.183)),
            ((0.251, 1.424, 0.132), (0.251, 1.381, 0.147)),
        ]
        sections = mirrored([point for edge in tape for point in edge], side)
        faces = []
        for i in range(0, len(sections) - 2, 2):
            face = (i, i + 1, i + 3, i + 2)
            faces.append(face if side > 0 else tuple(reversed(face)))
        stripe = mesh("Jacket shoulder tape", "Wear21", "orange", sections, faces, True)
        stripe.modifiers.new("Woven tape thickness", "SOLIDIFY").thickness = 0.009
        panel(
            "Jacket pocket welt",
            "Wear21",
            "black",
            mirrored(
                [
                    (0.118, 1.089, 0.195),
                    (0.166, 1.153, 0.192),
                    (0.183, 1.150, 0.177),
                    (0.137, 1.082, 0.184),
                ],
                side,
            ),
            0.018,
            0.006,
        )
        for (_, a), (_, b) in zip(tape, tape[1:]):
            start, end = mirrored([
                (a[0] + (b[0] - a[0]) * 0.13, a[1] + 0.008, a[2] + 0.005),
                (b[0] - (b[0] - a[0]) * 0.13, b[1] + 0.008, b[2] + 0.005),
            ], side)
            rod("Jacket tape stitching", "Wear21", "porcelain", start, end, 0.0035, sides=8)
        panel(
            "Chest protector",
            "Wear22",
            "porcelain",
            mirrored(
                [
                    (0.018, 1.452, 0.202),
                    (0.205, 1.403, 0.157),
                    (0.234, 1.312, 0.166),
                    (0.118, 1.207, 0.210),
                    (0.029, 1.242, 0.227),
                ],
                side,
            ),
            0.056,
            0.024,
        )
        round_box(
            "Chest protector hinge",
            "Wear22",
            "orange",
            (0.158 * side, 1.392, 0.196),
            (0.060, 0.073, 0.040),
            0.016,
        )
    for start, end in [
        ((0, 1.000, 0.173), (0, 1.073, 0.188)),
        ((0, 1.073, 0.188), (0, 1.158, 0.209)),
        ((0, 1.158, 0.209), (0, 1.299, 0.224)),
        ((0, 1.299, 0.224), (0, 1.409, 0.208)),
        ((0, 1.409, 0.208), (0, 1.476, 0.150)),
    ]:
        rod("Jacket zipper tape", "Wear21", "black", start, end, 0.013, sides=8)
        rod(
            "Jacket zipper track", "Wear21", "aluminum",
            (0, start[1], start[2] + 0.011), (0, end[1], end[2] + 0.011),
            0.0045, sides=8,
        )
    round_box(
        "Jacket zipper pull",
        "Wear21",
        "orange",
        (0, 1.386, 0.223),
        (0.027, 0.054, 0.018),
        0.007,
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
        shell(
            "Running shorts",
            short_leg,
            "orange",
            (0.146 * side, 0.788, 0.002),
            [
                (-0.092, 0.104, 0.111, 0.012),
                (-0.078, 0.117, 0.119, 0.012),
                (-0.053, 0.129, 0.124, 0.015),
                (-0.004, 0.124, 0.126, 0.009),
                (0.038, 0.135, 0.130, 0.005),
                (0.092, 0.127, 0.126, -0.006),
                (0.125, 0.110, 0.114, -0.006),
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
                (0.010, 0.122, 0.123, 0.001),
                (0.016, 0.122, 0.123, 0.002),
            ],
            0.76,
        )
        panel(
            "Shorts side facing",
            short_leg,
            "carbon",
            mirrored(
                [
                    (0.276, 0.855, 0.056),
                    (0.253, 0.849, 0.104),
                    (0.230, 0.724, 0.118),
                    (0.255, 0.711, 0.087),
                    (0.273, 0.723, 0.047),
                ],
                side,
            ),
            0.016,
            0.005,
        )
        start, middle, end = mirrored(
            [(0.251, 0.842, 0.111), (0.242, 0.784, 0.120), (0.231, 0.726, 0.125)],
            side,
        )
        rod("Shorts contrast piping", short_leg, "porcelain", start, middle, 0.0065, sides=8)
        rod("Shorts contrast piping", short_leg, "porcelain", middle, end, 0.0065, sides=8)
        shell(
            "Cargo twill",
            "Wear32" + tag,
            "carbon",
            (0.150 * side, 0.756, 0),
            [
                (-0.162, 0.083, 0.098, 0.023),
                (-0.132, 0.111, 0.118, 0.017),
                (0.084, 0.130, 0.124, 0.01),
                (0.146, 0.115, 0.111, 0.003),
            ],
            0.79,
        )
        round_box(
            "Cargo pocket",
            "Wear32" + tag,
            "orange",
            (0.239 * side, 0.751, 0.063),
            (0.106, 0.146, 0.142),
            0.025,
        )
        shell(
            "Cargo cuff",
            "Wear32Knee" + tag,
            "carbon",
            (0.172 * side, 0.358, 0),
            [
                (-0.152, 0.073, 0.092, -0.022),
                (-0.102, 0.101, 0.098, -0.011),
                (-0.020, 0.106, 0.107, 0.013),
                (0.068, 0.117, 0.107, 0.023),
                (0.096, 0.116, 0.110, 0.025),
                (0.119, 0.102, 0.101, 0.024),
            ],
            0.76,
        )
        x = 0.173 * side
        trainer = "Wear41" + tag
        shell(
            "Trainer outsole",
            trainer,
            "carbon",
            (x, 0.034, 0.071),
            [
                (-0.030, 0.100, 0.167, 0),
                (-0.021, 0.116, 0.187, 0),
                (0.010, 0.117, 0.190, 0),
                (0.018, 0.112, 0.186, 0),
            ],
            0.60,
        )
        shell(
            "Trainer foam midsole",
            trainer,
            "orange",
            (x, 0.052, 0.071),
            [
                (-0.014, 0.114, 0.184, 0),
                (0.002, 0.118, 0.190, 0.001),
                (0.027, 0.113, 0.184, 0.002),
                (0.036, 0.108, 0.178, 0.003),
            ],
            0.62,
        )
        shell(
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
        round_box(
            "Trainer heel pull", trainer, "carbon", (x, 0.151, -0.094),
            (0.048, 0.071, 0.023), 0.008,
        )
        round_box(
            "Boot outsole",
            "Wear42" + tag,
            "carbon",
            (x, 0.031, 0.049),
            (0.233, 0.061, 0.360),
            0.025,
        )
        round_box(
            "Boot toe armor",
            "Wear42" + tag,
            "aluminum",
            (x, 0.096, 0.116),
            (0.217, 0.148, 0.227),
            0.048,
        )
        shell(
            "Boot ankle cuff",
            "Wear42Top" + tag,
            "carbon",
            (x, 0.213, -0.026),
            [
                (-0.071, 0.092, 0.103, 0.007),
                (-0.046, 0.108, 0.116, 0.005),
                (0.088, 0.119, 0.123, 0.013),
                (0.106, 0.103, 0.115, 0.016),
            ],
            0.76,
        )
        round_box(
            "Boot buckle",
            "Wear42Top" + tag,
            "orange",
            (x, 0.242, 0.103),
            (0.143, 0.051, 0.035),
            0.014,
        )
    round_box(
        "Sport backpack",
        "Wear51",
        "carbon",
        (0, 1.27, -0.246),
        (0.391, 0.418, 0.245),
        0.064,
    )
    round_box(
        "Backpack front pocket",
        "Wear51",
        "orange",
        (0, 1.25, -0.366),
        (0.302, 0.250, 0.072),
        0.036,
    )
    for side in (-1, 1):
        rod(
            "Backpack stitch",
            "Wear51",
            "porcelain",
            (0.108 * side, 1.18, -0.401),
            (0.108 * side, 1.30, -0.401),
            0.009,
        )
        rod(
            "Shoulder strap",
            "Wear51",
            "carbon",
            (0.19 * side, 1.454, -0.129),
            (0.198 * side, 1.425, 0.135),
            0.026,
        )
        rod(
            "Booster casing",
            "Wear52",
            "carbon",
            (0.207 * side, 1.06, -0.271),
            (0.154 * side, 1.52, -0.271),
            0.094,
            0.075,
        )
        rod(
            "Booster heat shield",
            "Wear52",
            "orange",
            (0.197 * side, 1.143, -0.271),
            (0.156 * side, 1.494, -0.271),
            0.101,
            0.077,
        )
        rod(
            "Booster nozzle",
            "Wear52",
            "aluminum",
            (0.211 * side, 1.012, -0.271),
            (0.207 * side, 1.104, -0.271),
            0.066,
            0.091,
        )
        rod(
            "Booster core",
            "Wear52",
            "blue",
            (0.212 * side, 1.004, -0.271),
            (0.213 * side, 1.029, -0.271),
            0.044,
        )
    round_box(
        "Booster spine",
        "Wear52",
        "porcelain",
        (0, 1.283, -0.234),
        (0.235, 0.381, 0.173),
        0.041,
    )


def torso(group, mat, center, width, height, depth, power=0.85):
    shell(
        "Carapace",
        group,
        mat,
        center,
        [
            (-height * 0.50, width * 0.51, depth * 0.58, 0),
            (-height * 0.37, width * 0.79, depth * 0.83, 0),
            (-height * 0.12, width * 0.96, depth * 0.97, 0),
            (height * 0.23, width, depth, 0),
            (height * 0.44, width * 0.80, depth * 0.79, 0),
            (height * 0.50, width * 0.48, depth * 0.50, 0),
        ],
        power,
    )


def humanoid(wide, hip, shoulder, fore, skull, colors):
    plate, inset, glow = colors
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", skull)
    torso(
        "Body",
        plate,
        (0, (hip + shoulder) / 2, -0.026),
        wide * 0.65,
        shoulder - hip + 0.14,
        wide * 0.39,
    )
    ellipse(
        "Waist bearing", "Body", "carbon", (0, hip, -0.009), (wide * 0.99, 0.24, 0.37)
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        a = (side * wide * 0.65, shoulder, -0.01)
        b = (side * (wide * 0.65 + fore * 0.23), shoulder - fore, 0.020)
        c = (side * (wide * 0.65 + fore * 0.31), shoulder - fore * 1.74, 0.06)
        d = (side * wide * 0.32, hip, -0.005)
        e = (side * (wide * 0.37 + 0.02), hip * 0.57, 0.065)
        f = (side * (wide * 0.40 + 0.02), 0.15, -0.043)
        arm, forearm, leg, shin, foot = (
            tag + name for name in ("Arm", "Forearm", "Leg", "Shin", "Foot")
        )
        joint(arm, "Body", a)
        joint(forearm, arm, b)
        joint(leg, "Body", d)
        joint(shin, leg, e)
        joint(foot, shin, f)
        for group, origin, end, radius in [
            (arm, a, b, 0.15),
            (forearm, b, c, 0.14),
            (leg, d, e, 0.145),
            (shin, e, f, 0.124),
        ]:
            rod("Joint piston", group, "carbon", origin, end, radius * 0.68)
            ellipse(
                "Joint cap",
                group,
                inset,
                origin,
                (radius * 1.79, radius * 1.64, radius * 1.80),
            )
            center = tuple(0.42 * x + 0.58 * y for x, y in zip(origin, end))
            ellipse(
                "Molded armor",
                group,
                plate,
                center,
                (radius * 1.69, 0.37, radius * 1.91),
                side * 10,
            )
        round_box(
            "Hand armor", forearm, plate, c, (0.19, 0.19, 0.235), 0.058, -side * 12
        )
        for i in range(3):
            round_box(
                "Hand pads",
                forearm,
                inset,
                (c[0] + (i - 1) * 0.054, c[1] - 0.055, c[2] + 0.093),
                (0.038, 0.077, 0.038),
                0.011,
            )
        round_box(
            "Sole", foot, "carbon", (f[0], 0.054, 0.074), (0.258, 0.101, 0.386), 0.030
        )
        round_box(
            "Foot armor",
            foot,
            plate,
            (f[0], 0.119, 0.071),
            (0.254, 0.133, 0.345),
            0.053,
        )
        rod(
            "Signal blade",
            arm,
            glow,
            (a[0] * 1.20, a[1] + 0.041, 0.086),
            (a[0] * 1.22, a[1] - 0.127, 0.103),
            0.014,
        )


def basalt(name, group, mat, center, size, lean=(0, 0), twist=0):
    rng = random.Random(name)
    count = 6
    angles = [
        math.tau * (i + 0.5) / count + rng.uniform(-0.085, 0.085) for i in range(count)
    ]
    widths = [rng.uniform(0.90, 1.06) for _ in angles]
    cuts = [rng.uniform(-0.13, 0.13) for _ in angles]
    vertices = []
    for height, radius, shift in [
        (-0.50, 0.65, -0.04),
        (-0.34, 0.94, 0.02),
        (0.24, 1, 0.00),
        (0.50, 0.64, 0.05),
    ]:
        for theta, width, cut in zip(angles, widths, cuts):
            y = height + cut * (1 - abs(height))
            x = math.cos(theta) * size[0] * radius * width * 0.5
            z = math.sin(theta) * size[2] * radius * width * 0.5
            vertices.append(
                (
                    center[0] + x * math.cos(twist) - z * math.sin(twist) + lean[0] * y,
                    center[1] + y * size[1],
                    center[2]
                    + x * math.sin(twist)
                    + z * math.cos(twist)
                    + lean[1] * y
                    + shift,
                )
            )
    faces = [tuple(range(count))]
    for ring in range(3):
        for i in range(count):
            a = ring * count + i
            b = ring * count + (i + 1) % count
            faces.append((a, a + count, b + count, b))
    faces.append(tuple(reversed(range(len(vertices) - count, len(vertices)))))
    return mesh(name, group, mat, vertices, faces, False)


def basalt_plate(name, group, mat, outline, depth, bevel):
    obj = panel(name, group, mat, outline, depth, bevel)
    obj.modifiers[0].segments = 1


def golem():
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, 1.78, 0.05))
    basalt("Pelvic bedrock", "Body", "slate", (0, 0.91, -0.035), (0.77, 0.35, 0.55))
    basalt(
        "Broad basalt thorax", "Body", "stone", (0, 1.36, -0.060), (1.23, 0.75, 0.72)
    )
    basalt("Neck outcrop", "Body", "slate", (0, 1.68, -0.025), (0.57, 0.24, 0.46))
    basalt("Cranium", "Head", "stone", (0, 1.845, 0.085), (0.77, 0.45, 0.61))
    basalt(
        "Brow ledge",
        "Head",
        "stone",
        (0, 1.918, 0.27),
        (0.69, 0.154, 0.30),
        (0.035, -0.060),
    )
    basalt("Jaw", "Head", "stone", (0, 1.722, 0.228), (0.49, 0.137, 0.27))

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
            "amber",
            mirrored(
                [
                    (0.075, 1.836, 0.395),
                    (0.107, 1.865, 0.399),
                    (0.154, 1.865, 0.386),
                    (0.183, 1.842, 0.373),
                    (0.162, 1.810, 0.384),
                    (0.105, 1.803, 0.398),
                ],
                side,
            ),
            0.028,
            0.012,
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
                ((0.237 + i * 0.111) * side, 0.070, 0.155 - i * 0.026),
                (width, 0.121, 0.29 - i * 0.030),
                (0, -0.07),
                -0.11 * side,
            )

    for name, outline in [
        (
            "Upper chest stratum",
            [
                (-0.424, 1.504, 0.240),
                (-0.270, 1.612, 0.259),
                (-0.044, 1.622, 0.315),
                (0.205, 1.590, 0.301),
                (0.389, 1.505, 0.276),
                (0.226, 1.438, 0.358),
                (0.132, 1.390, 0.393),
                (0.045, 1.355, 0.417),
                (-0.033, 1.385, 0.407),
                (-0.125, 1.379, 0.390),
                (-0.177, 1.453, 0.362),
                (-0.282, 1.438, 0.300),
                (-0.329, 1.471, 0.285),
            ],
        ),
        (
            "Lower chest stratum",
            [
                (-0.432, 1.435, 0.240),
                (-0.276, 1.395, 0.317),
                (-0.182, 1.429, 0.348),
                (-0.153, 1.352, 0.367),
                (-0.034, 1.330, 0.417),
                (0.010, 1.292, 0.407),
                (0.101, 1.255, 0.353),
                (0.076, 1.329, 0.402),
                (0.168, 1.343, 0.368),
                (0.256, 1.383, 0.299),
                (0.426, 1.449, 0.243),
                (0.357, 1.245, 0.251),
                (0.232, 1.176, 0.291),
                (0.035, 1.160, 0.334),
                (-0.267, 1.189, 0.282),
                (-0.413, 1.247, 0.254),
            ],
        ),
    ]:
        basalt_plate(name, "Body", "stone", outline, 0.17, 0.009)
    basalt_plate(
        "Amber seam",
        "Body",
        "amber",
        [
            (-0.178, 1.461, 0.351),
            (-0.127, 1.388, 0.393),
            (-0.034, 1.375, 0.419),
            (0.043, 1.350, 0.424),
            (0.135, 1.375, 0.397),
            (0.186, 1.395, 0.378),
            (0.139, 1.353, 0.402),
            (0.071, 1.337, 0.428),
            (0.086, 1.286, 0.373),
            (0.098, 1.256, 0.351),
            (0.053, 1.311, 0.401),
            (-0.035, 1.337, 0.419),
            (-0.154, 1.360, 0.378),
        ],
        0.12,
        0.004,
    )
    basalt(
        "Amber heart",
        "Body",
        "amber",
        (0.015, 1.348, 0.407),
        (0.118, 0.113, 0.071),
        (0.05, 0.03),
        0.13,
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


def quadruped(name, height, width, length, plate, inset, glow):
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", (0, height + 0.19, length * 0.43))
    joint("Tail", "Body", (0, height - 0.12, -length * 0.53))
    ellipse(
        "Axial frame",
        "Body",
        "carbon",
        (0, height, 0.013),
        (width, height * 0.58, length * 1.4),
    )
    round_box(
        "Dorsal armor",
        "Body",
        plate,
        (0, height + 0.09, 0),
        (width * 0.94, height * 0.36, length),
        0.13,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        for rear in (False, True):
            suffix = "RearLeg" if rear else "Leg"
            shin_suffix = "RearShin" if rear else "Shin"
            d = (
                side * width * 0.42,
                height - 0.073,
                (-0.39 if rear else 0.37) * length,
            )
            e = (side * width * 0.55, height * 0.51, (-0.27 if rear else 0.42) * length)
            f = (side * width * 0.57, 0.129, (-0.50 if rear else 0.35) * length)
            joint(tag + suffix, "Body", d)
            joint(tag + shin_suffix, tag + suffix, e)
            coat = 1.35 if name == "ocean" else 1
            ellipse(
                "Quadruped shoulder",
                tag + suffix,
                inset,
                d,
                (0.31 * coat, 0.38, 0.36 * coat),
            )
            rod(
                "Quadruped upper limb",
                tag + suffix,
                plate,
                d,
                e,
                0.138 * coat,
                0.091 * coat,
            )
            rod(
                "Quadruped tibia",
                tag + shin_suffix,
                "carbon",
                e,
                f,
                0.092 * coat,
                0.059 * coat,
            )
            ellipse(
                "Tibial bearing",
                tag + shin_suffix,
                inset,
                e,
                (0.195 * coat, 0.193, 0.20),
            )
            round_box(
                "Foot palm",
                tag + shin_suffix,
                plate,
                (f[0], 0.085, f[2] + 0.033),
                (0.228 * coat, 0.147, 0.303),
                0.045,
            )
            for digit in (-1, 0, 1):
                rod(
                    "Foot claw",
                    tag + shin_suffix,
                    inset,
                    (f[0] + digit * 0.055, 0.075, f[2] + 0.147),
                    (f[0] + digit * 0.062, 0.047, f[2] + 0.203),
                    0.022,
                    0.010,
                )
        x = side * width * 0.47
        for i in range(4):
            rod(
                "Flank seam",
                "Body",
                glow,
                (x, height + 0.097, (0.22 - i * 0.14) * length),
                (x, height - 0.041, (0.27 - i * 0.14) * length),
                0.014,
            )


def wolf():
    quadruped("wolf", 1.09, 0.61, 1.35, "ocean", "aluminum", "blue")
    torso("Head", "ocean", (0, 1.35, 0.69), 0.288, 0.444, 0.263, 0.75)
    joint("Jaw", "Head", (0, 1.24, 0.77))
    panel(
        "Upper muzzle",
        "Head",
        "aluminum",
        [
            (-0.230, 1.37, 0.785),
            (-0.12, 1.249, 1.025),
            (0.12, 1.249, 1.025),
            (0.230, 1.37, 0.785),
            (0.116, 1.423, 0.942),
            (-0.116, 1.423, 0.942),
        ],
        0.19,
        0.036,
    )
    round_box(
        "Lower jaw", "Jaw", "carbon", (0, 1.22, 0.891), (0.288, 0.075, 0.347), 0.037
    )
    round_box("Nose", "Head", "black", (0, 1.328, 1.025), (0.195, 0.077, 0.069), 0.027)
    for side, tag in [(-1, "Left"), (1, "Right")]:
        joint(tag + "Ear", "Head", (side * 0.20, 1.52, 0.56))
        panel(
            "Wolf ear",
            tag + "Ear",
            "ocean",
            mirrored(
                [
                    (0.102, 1.51, 0.586),
                    (0.26, 1.49, 0.539),
                    (0.31, 1.83, 0.356),
                    (0.244, 1.829, 0.369),
                    (0.171, 1.672, 0.493),
                ],
                side,
            ),
            0.135,
            0.020,
        )
        panel(
            "Wolf lens",
            "Head",
            "blue",
            mirrored(
                [
                    (0.078, 1.453, 0.956),
                    (0.222, 1.474, 0.891),
                    (0.245, 1.434, 0.883),
                    (0.116, 1.403, 0.959),
                ],
                side,
            ),
            0.031,
            0.008,
        )
    for i in range(6):
        a = (0, 0.97 - i * 0.030, -0.61 - i * 0.134)
        b = (0, 0.96 - i * 0.030, -0.76 - i * 0.134)
        rod(
            "Flex tail",
            "Tail",
            "aluminum" if i % 2 else "ocean",
            a,
            b,
            0.12 - i * 0.014,
            0.110 - i * 0.016,
            8,
        )


def wing_pair(plate, inner, glow, dragon):
    height = 1.39 if dragon else 1.21
    for side, tag in [(-1, "Left"), (1, "Right")]:
        g = tag + "Wing"
        outer = tag + "Outer"
        joint(g, "Body", (side * 0.26, height, -0.098))
        joint(outer, g, (side * 0.86, height + 0.22, -0.355))
        if dragon:
            pts = [
                (0.23, height, -0.13),
                (0.59, height + 0.40, -0.20),
                (0.96, height + 0.48, -0.30),
                (1.44, height + 0.315, -0.42),
                (1.18, height + 0.05, -0.49),
                (0.99, height - 0.32, -0.47),
                (0.74, height - 0.17, -0.30),
                (0.40, height - 0.30, -0.24),
            ]
            panel("Wing membrane", g, inner, mirrored(pts[:3] + pts[6:], side), 0.057)
            panel("Outer wing membrane", outer, inner, mirrored(pts[2:7], side), 0.048)
            for i, j in [(0, 1), (1, 2), (2, 6), (1, 7), (2, 3), (3, 4), (3, 5)]:
                rod(
                    "Cast wing spar",
                    outer if i >= 2 and j < 6 else g,
                    plate,
                    *mirrored([pts[i], pts[j]], side),
                    0.055 if i < 2 else 0.038,
                    0.019,
                    9,
                )
            rod(
                "Wing node",
                outer,
                glow,
                *mirrored([pts[2], pts[3]], side),
                0.023,
                0.014,
            )
        else:
            for i in range(8):
                length = 0.58 + 0.079 * i
                x = 0.37 + 0.053 * i
                y = height + 0.19 - 0.038 * i
                group = g if i < 4 else outer
                panel(
                    "Ceramic flight feather",
                    group,
                    plate if i % 3 else inner,
                    mirrored(
                        [
                            (x, y + 0.08, -0.09),
                            (x + 0.29, y + 0.15, -0.23),
                            (x + length, y + 0.22 - 0.041 * i, -0.34),
                            (x + length - 0.07, y + 0.091 - 0.044 * i, -0.37),
                            (x + 0.15, y - 0.039, -0.19),
                        ],
                        side,
                    ),
                    0.06,
                    0.021,
                )
            rod(
                "Flight light",
                g,
                glow,
                (side * 0.32, height + 0.263, -0.119),
                (side * 0.81, height + 0.41, -0.272),
                0.027,
                0.017,
            )


def dragon():
    humanoid(0.57, 0.67, 1.36, 0.29, (0, 1.65, 0.10), ("ruby", "sand", "amber"))
    wing_pair("sand", "ruby", "amber", True)
    joint("Tail", "Body", (0, 0.83, -0.19))
    joint("Jaw", "Head", (0, 1.55, 0.18))
    ellipse("Neck scales", "Head", "ruby", (0, 1.53, -0.020), (0.359, 0.50, 0.39), 7)
    shell(
        "Drake skull",
        "Head",
        "ruby",
        (0, 1.75, 0.123),
        [
            (-0.157, 0.163, 0.24, 0.08),
            (-0.105, 0.211, 0.249, 0.073),
            (0.044, 0.239, 0.23, 0.023),
            (0.126, 0.168, 0.176, 0),
            (0.155, 0.099, 0.13, -0.045),
        ],
        0.78,
    )
    round_box(
        "Lower snout", "Jaw", "sand", (0, 1.592, 0.275), (0.37, 0.099, 0.351), 0.038
    )
    round_box(
        "Armored nasal face",
        "Head",
        "ruby",
        (0, 1.661, 0.421),
        (0.33, 0.127, 0.21),
        0.045,
    )
    for side in (-1, 1):
        rod(
            "Crown horn",
            "Head",
            "sand",
            (side * 0.155, 1.835, 0.037),
            (side * 0.279, 2.082, -0.177),
            0.077,
            0.014,
            8,
        )
        rod(
            "Curved horn tip",
            "Head",
            "sand",
            (side * 0.279, 2.082, -0.177),
            (side * 0.267, 2.203, -0.271),
            0.023,
            0.004,
        )
        panel(
            "Drake pupil",
            "Head",
            "amber",
            mirrored(
                [
                    (0.089, 1.813, 0.376),
                    (0.217, 1.844, 0.288),
                    (0.222, 1.800, 0.322),
                    (0.142, 1.774, 0.377),
                ],
                side,
            ),
            0.032,
            0.010,
        )
        for i in range(4):
            rod(
                "Tooth",
                "Jaw",
                "porcelain",
                (side * 0.136, 1.626, 0.25 + 0.046 * i),
                (side * 0.139, 1.672 - 0.004 * i, 0.26 + 0.047 * i),
                0.017,
                0.001,
            )
    for i in range(7):
        z = -0.184 - i * 0.137
        y = 0.76 - 0.054 * i + 0.008 * i * i
        rod(
            "Tail scale",
            "Tail",
            "ruby",
            (0, y, z),
            (0, y + 0.016, z - 0.153),
            0.158 - i * 0.017,
            0.144 - i * 0.018,
        )
        rod(
            "Tail thorn",
            "Tail",
            "sand",
            (0, y + 0.116 - 0.017 * i, z - 0.026),
            (0, y + 0.219 - 0.017 * i, z - 0.115),
            0.064 - i * 0.006,
            0.004,
            7,
        )


def plant():
    humanoid(0.62, 0.73, 1.37, 0.29, (0, 1.64, 0.07), ("moss", "leaf", "lime"))
    torso("Head", "moss", (0, 1.691, 0.036), 0.294, 0.484, 0.233)
    ellipse("Plant core", "Head", "lime", (0, 1.674, 0.218), (0.304, 0.247, 0.130))
    for side, tag in [(-1, "Left"), (1, "Right")]:
        panel(
            "Petal guard",
            "Head",
            "leaf",
            mirrored(
                [
                    (0.043, 1.534, 0.219),
                    (0.276, 1.635, 0.193),
                    (0.312, 1.828, 0.126),
                    (0.238, 1.997, 0.071),
                    (0.137, 1.856, 0.247),
                    (0.089, 1.603, 0.280),
                ],
                side,
            ),
            0.077,
            0.020,
        )
        for i in range(4):
            offset = i * 0.064
            panel(
                "Leaf armor blade",
                tag + "Arm",
                "leaf" if i % 2 else "moss",
                mirrored(
                    [
                        (0.355, 1.19 + offset, 0.070),
                        (0.48, 1.22 + offset, 0.045),
                        (0.65 + i * 0.040, 1.52 + offset, -0.031 - i * 0.024),
                        (0.467, 1.40 + offset, -0.015),
                    ],
                    side,
                ),
                0.039,
                0.019,
            )
        for i in range(3):
            x = 0.071 + i * 0.052
            panel(
                "Leaf bib",
                "Body",
                "leaf" if i % 2 == 0 else "moss",
                mirrored(
                    [
                        (x, 1.345, 0.262),
                        (x + 0.06, 1.280, 0.269),
                        (x + 0.076, 1.146 + 0.019 * i, 0.248),
                        (x + 0.012, 1.184, 0.274),
                        (x - 0.026, 1.269, 0.268),
                    ],
                    side,
                ),
                0.056,
                0.014,
            )
            rod(
                "Leaf rib",
                "Body",
                "lime",
                (side * x, 1.311, 0.275),
                (side * (x + 0.054), 1.194 + 0.017 * i, 0.274),
                0.010,
                0.002,
            )
        for i in range(5):
            rod(
                "Root fingers",
                tag + "Forearm",
                "moss",
                (0.46 * side, 0.96, 0.018),
                ((0.42 + i * 0.023) * side, 0.70 + i * 0.028, 0.20 - 0.037 * i),
                0.053,
                0.018,
            )
            z = -0.075 - i * 0.070
            rod(
                "Shoot stem",
                "Head",
                "moss",
                (side * 0.138, 1.77, z),
                (side * (0.225 + i * 0.026), 2.152 - 0.033 * i, z - 0.059),
                0.035,
                0.011,
            )
            ellipse(
                "Growing seed",
                "Head",
                "lime",
                (side * (0.225 + i * 0.026), 2.145 - 0.032 * i, z - 0.053),
                (0.067, 0.092, 0.067),
            )
    for i in range(5):
        x = (i - 2) * 0.055
        rod(
            "Bioluminescent ribs",
            "Body",
            "lime",
            (x, 1.22, 0.226),
            (x * 1.21, 1.35, 0.230),
            0.016,
            0.008,
        )


def android():
    humanoid(0.506, 0.971, 1.57, 0.29, (0, 1.82, 0.012), ("aluminum", "violet", "blue"))
    round_box(
        "Android hex helmet",
        "Head",
        "aluminum",
        (0, 1.859, 0.026),
        (0.383, 0.416, 0.389),
        0.081,
    )
    round_box(
        "Android face glass",
        "Head",
        "black",
        (0, 1.839, 0.189),
        (0.303, 0.299, 0.101),
        0.045,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        ellipse(
            "Headset",
            "Head",
            "violet",
            (side * 0.190, 1.854, 0.015),
            (0.049, 0.230, 0.208),
        )
        rod(
            "Headset antenna",
            "Head",
            "aluminum",
            (side * 0.197, 1.919, -0.036),
            (side * 0.241, 2.160, -0.055),
            0.021,
            0.011,
        )
        ellipse(
            "Antenna receiver",
            "Head",
            "blue",
            (side * 0.241, 2.160, -0.055),
            (0.055, 0.053, 0.053),
        )
        round_box(
            "Diode eye",
            "Head",
            "blue",
            (side * 0.075, 1.874, 0.249),
            (0.106, 0.041, 0.019),
            0.014,
            8 * side,
        )
        rod(
            "Underarm cable",
            tag + "Arm",
            "violet",
            (side * 0.375, 1.6, -0.061),
            (side * 0.428, 1.287, -0.086),
            0.034,
        )
    rod(
        "Circular processor",
        "Body",
        "violet",
        (0, 1.418, 0.180),
        (0, 1.416, 0.242),
        0.137,
        0.124,
    )
    rod(
        "Processor core",
        "Body",
        "blue",
        (0, 1.416, 0.239),
        (0, 1.416, 0.254),
        0.063,
        0.052,
        9,
    )


def insect():
    quadruped("insect", 1.02, 0.65, 1.26, "gold", "carbon", "lime")
    for side, tag in [(-1, "Left"), (1, "Right")]:
        joint(tag + "Wing", "Body", (side * 0.24, 1.21, -0.31))
        joint(tag + "Arm", "Body", (side * 0.302, 1.14, 0.369))
        joint(tag + "Forearm", tag + "Arm", (side * 0.57, 1.31, 0.62))
        start = (side * 0.302, 1.14, 0.369)
        mid = (side * 0.57, 1.31, 0.62)
        rod("Mandible strut", tag + "Arm", "carbon", start, mid, 0.105)
        ellipse("Mandible cam", tag + "Forearm", "gold", mid, (0.25, 0.22, 0.28))
        panel(
            "Scythe claw",
            tag + "Forearm",
            "gold",
            mirrored(
                [
                    (0.49, 1.43, 0.54),
                    (0.64, 1.34, 0.76),
                    (0.612, 1.22, 1.02),
                    (0.37, 1.16, 1.18),
                    (0.425, 1.25, 0.98),
                    (0.433, 1.36, 0.72),
                ],
                side,
            ),
            0.11,
            0.023,
        )
        ellipse(
            "Beetle elytron",
            tag + "Wing",
            "gold",
            (side * 0.229, 1.26, -0.36),
            (0.385, 0.356, 1.01),
        )
        joint(tag + "Ear", "Head", (side * 0.16, 1.41, 0.63))
        rod(
            "Insect antenna",
            tag + "Ear",
            "carbon",
            (side * 0.15, 1.38, 0.65),
            (side * 0.237, 1.77, 0.79),
            0.027,
            0.009,
        )
        rod(
            "Antenna tip",
            tag + "Ear",
            "lime",
            (side * 0.237, 1.77, 0.79),
            (side * 0.282, 1.87, 0.89),
            0.012,
            0.008,
        )
        side_x = 0.235 * side
        ellipse(
            "Compound eye",
            "Head",
            "lime",
            (side_x, 1.326, 0.736),
            (0.149, 0.194, 0.186),
        )
        for i in range(3):
            rod(
                "Eye cell separator",
                "Head",
                "moss",
                (side_x - 0.05, 1.285 + i * 0.041, 0.814),
                (side_x + 0.065, 1.302 + i * 0.041, 0.807),
                0.008,
                0.005,
                6,
            )
    ellipse(
        "Insect head shield", "Head", "carbon", (0, 1.301, 0.679), (0.493, 0.362, 0.414)
    )
    for i in range(4):
        z = -0.40 - i * 0.132
        ellipse(
            "Abdominal segment",
            "Body",
            "gold" if i % 2 == 0 else "carbon",
            (0, 0.997 - i * 0.041, z),
            (0.686 - i * 0.069, 0.49 - i * 0.060, 0.332),
        )
    rod(
        "Abdominal spur",
        "Tail",
        "carbon",
        (0, 0.87, -0.88),
        (0, 0.668, -1.19),
        0.121,
        0.013,
        8,
    )


def ocean():
    quadruped("ocean", 0.81, 0.85, 1.37, "teal", "ocean", "blue")
    ellipse("Deep diver shell", "Body", "ocean", (0, 1.04, -0.056), (1.09, 0.530, 1.40))
    ellipse("Diver facemask", "Head", "teal", (0, 1.151, 0.637), (0.71, 0.59, 0.67))
    ellipse(
        "Diver face glass", "Head", "black", (0, 1.173, 0.903), (0.595, 0.444, 0.258)
    )
    rod(
        "Analytic lamp housing",
        "Head",
        "aluminum",
        (0, 1.333, 0.882),
        (0, 1.348, 0.985),
        0.097,
        0.088,
    )
    rod(
        "Analytic lamp",
        "Head",
        "blue",
        (0, 1.348, 0.985),
        (0, 1.348, 1.006),
        0.077,
        0.068,
    )
    joint("Jaw", "Head", (0, 1.02, 0.84))
    round_box(
        "Air exchanger", "Jaw", "carbon", (0, 1.018, 0.93), (0.427, 0.121, 0.19), 0.045
    )
    for i in range(5):
        round_box(
            "Air slot",
            "Jaw",
            "aluminum",
            ((i - 2) * 0.068, 1.016, 1.023),
            (0.021, 0.057, 0.014),
            0.007,
        )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        joint(tag + "Wing", "Body", (side * 0.285, 1.10, -0.039))
        panel(
            "Ray fin",
            tag + "Wing",
            "teal",
            mirrored(
                [
                    (0.29, 0.94, 0.321),
                    (0.55, 1.142, -0.019),
                    (0.94, 1.268, -0.305),
                    (1.14, 1.117, -0.563),
                    (0.84, 0.965, -0.59),
                    (0.442, 0.92, -0.47),
                ],
                side,
            ),
            0.109,
            0.035,
        )
        for i in range(4):
            rod(
                "Fin photophore",
                tag + "Wing",
                "blue",
                (side * (0.488 + i * 0.125), 1.086 + i * 0.019, -0.185 - i * 0.097),
                (side * (0.542 + i * 0.133), 1.101 + i * 0.023, -0.189 - i * 0.10),
                0.022,
                0.017,
            )
        rod(
            "Glass eye",
            "Head",
            "blue",
            (side * 0.113, 1.18, 0.991),
            (side * 0.206, 1.21, 0.986),
            0.027,
            0.022,
        )
    for i in range(5):
        rod(
            "Ray tail segment",
            "Tail",
            "teal",
            (0, 0.93 + i * 0.056, -0.57 - i * 0.174),
            (0, 0.963 + i * 0.057, -0.78 - i * 0.174),
            0.127 - 0.019 * i,
            0.118 - 0.019 * i,
        )
    rod(
        "Ray tail tip",
        "Tail",
        "blue",
        (0, 1.20, -1.441),
        (0, 1.31, -1.663),
        0.036,
        0.011,
    )


def bird():
    humanoid(0.48, 0.697, 1.279, 0.21, (0, 1.50, 0.121), ("porcelain", "ocean", "blue"))
    wing_pair("porcelain", "ocean", "blue", False)
    joint("Tail", "Body", (0, 0.986, -0.179))
    for i in range(5):
        x = (i - 2) * 0.078
        rod(
            "Tail vane",
            "Tail",
            "ocean",
            (x * 0.55, 1.03, -0.212),
            (x * 1.84, 0.848 + abs(x), -0.846 + abs(x)),
            0.082,
            0.031,
            7,
        )
    ellipse(
        "Raptor crown", "Head", "porcelain", (0, 1.587, 0.159), (0.571, 0.457, 0.506)
    )
    shell(
        "Hooked beak",
        "Head",
        "gold",
        (0, 1.493, 0.375),
        [
            (-0.145, 0.045, 0.039, 0.16),
            (-0.095, 0.084, 0.067, 0.117),
            (-0.041, 0.145, 0.133, 0.066),
            (0.049, 0.170, 0.148, 0.018),
            (0.121, 0.109, 0.101, -0.009),
            (0.148, 0.052, 0.057, -0.017),
        ],
        0.83,
    )
    for side in (-1, 1):
        panel(
            "Raptor brow",
            "Head",
            "ocean",
            mirrored(
                [
                    (0.063, 1.651, 0.382),
                    (0.203, 1.699, 0.318),
                    (0.269, 1.665, 0.258),
                    (0.172, 1.597, 0.365),
                    (0.097, 1.598, 0.398),
                ],
                side,
            ),
            0.041,
        )
        rod(
            "Raptor eye",
            "Head",
            "blue",
            (side * 0.124, 1.626, 0.405),
            (side * 0.208, 1.646, 0.357),
            0.022,
            0.016,
        )
        for i in range(2):
            rod(
                "Feather crest",
                "Head",
                "ocean",
                (side * (0.122 + i * 0.052), 1.741, 0.039),
                (side * (0.177 + i * 0.083), 1.991 - i * 0.045, -0.186 - i * 0.028),
                0.069,
                0.011,
                8,
            )


def dinosaur():
    humanoid(0.73, 0.76, 1.229, 0.22, (0, 1.46, 0.107), ("moss", "sand", "amber"))
    joint("Jaw", "Head", (0, 1.39, 0.229))
    joint("Tail", "Body", (0, 0.86, -0.25))
    torso("Head", "moss", (0, 1.537, 0.249), 0.333, 0.54, 0.37, 0.73)
    round_box(
        "Thunder lizard snout",
        "Head",
        "moss",
        (0, 1.505, 0.516),
        (0.586, 0.248, 0.559),
        0.095,
    )
    round_box(
        "Thunder lizard mandible",
        "Jaw",
        "sand",
        (0, 1.332, 0.456),
        (0.505, 0.143, 0.600),
        0.071,
    )
    for side in (-1, 1):
        panel(
            "Lizard brow shield",
            "Head",
            "sand",
            mirrored(
                [
                    (0.12, 1.628, 0.646),
                    (0.282, 1.655, 0.634),
                    (0.343, 1.624, 0.373),
                    (0.226, 1.699, 0.422),
                ],
                side,
            ),
            0.050,
            0.022,
        )
        ellipse(
            "Lizard lens",
            "Head",
            "amber",
            (side * 0.306, 1.610, 0.470),
            (0.113, 0.099, 0.154),
        )
        for i in range(5):
            rod(
                "Lizard tooth",
                "Jaw",
                "porcelain",
                (side * 0.205, 1.389, 0.308 + 0.091 * i),
                (side * 0.212, 1.456 - 0.005 * i, 0.351 + 0.086 * i),
                0.032,
                0.004,
            )
    for i in range(7):
        y = 0.83 - 0.079 * i + 0.007 * i * i
        z = -0.17 - i * 0.204
        ellipse(
            "Armored tail segment",
            "Tail",
            "moss",
            (0, y, z),
            (0.414 - 0.048 * i, 0.361 - 0.041 * i, 0.37),
        )
        rod(
            "Tail blade",
            "Tail",
            "sand",
            (0, y + 0.13 - i * 0.015, z),
            (0, y + 0.3 - 0.022 * i, z - 0.158),
            0.079,
            0.010,
            6,
        )
    for i in range(3):
        rod(
            "Dorsal plate",
            "Body",
            "sand",
            (0, 1.289 - i * 0.15, -0.213),
            (0, 1.372 - i * 0.134, -0.545),
            0.112,
            0.016,
            6,
        )


def alien():
    humanoid(0.48, 0.79, 1.39, 0.28, (0, 1.82, 0.038), ("wine", "violet", "pink"))
    joint("Tail", "Body", (0, 0.85, -0.153))
    rod(
        "Alien cervical coupling",
        "Head",
        "black",
        (0, 1.379, -0.025),
        (0, 1.688, 0.044),
        0.089,
        0.106,
    )
    for i in range(4):
        ellipse(
            "Cervical link",
            "Head",
            "violet",
            (0, 1.438 + i * 0.052, -0.014 + i * 0.016),
            (0.209, 0.040, 0.208),
        )
    shell(
        "Alien pressure skull",
        "Head",
        "wine",
        (0, 1.843, 0.035),
        [
            (-0.226, 0.126, 0.156, 0.07),
            (-0.167, 0.19, 0.196, 0.088),
            (-0.064, 0.309, 0.247, 0.018),
            (0.078, 0.368, 0.290, -0.045),
            (0.207, 0.332, 0.261, -0.139),
            (0.267, 0.224, 0.195, -0.209),
            (0.293, 0.116, 0.091, -0.217),
        ],
        0.83,
    )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        panel(
            "Alien eye glass",
            "Head",
            "black",
            mirrored(
                [
                    (0.036, 1.779, 0.263),
                    (0.102, 1.855, 0.292),
                    (0.188, 1.933, 0.251),
                    (0.274, 1.936, 0.174),
                    (0.263, 1.855, 0.199),
                    (0.143, 1.778, 0.268),
                ],
                side,
            ),
            0.040,
            0.013,
        )
        rod(
            "Alien eye fiber",
            "Head",
            "pink",
            (side * 0.074, 1.812, 0.296),
            (side * 0.254, 1.918, 0.231),
            0.018,
            0.013,
        )
        joint(tag + "Wing", "Body", (side * 0.231, 1.275, -0.063))
        joint(tag + "Outer", tag + "Wing", (side * 0.562, 1.429, -0.397))
        for i in range(4):
            x = 0.23 + i * 0.087
            rod(
                "Dorsal feeler",
                tag + "Wing",
                "violet",
                (side * x, 1.23, -0.085 - i * 0.062),
                (side * (x + 0.185), 1.582 + 0.047 * i, -0.269 - 0.037 * i),
                0.061,
                0.024,
            )
            rod(
                "Feeler emitter",
                tag + "Outer",
                "pink",
                (side * (x + 0.185), 1.582 + 0.047 * i, -0.269 - 0.037 * i),
                (side * (x + 0.250), 1.645 + 0.061 * i, -0.407 - 0.068 * i),
                0.022,
                0.008,
            )
        for i in range(4):
            rod(
                "Floating palm tendril",
                tag + "Forearm",
                "violet",
                (side * (0.373 + 0.028 * i), 0.985, 0.081),
                (side * (0.44 + 0.044 * i), 0.784 - 0.04 * i, 0.17 - 0.027 * i),
                0.028,
                0.010,
            )
    for i in range(5):
        rod(
            "Tail barb",
            "Tail",
            "wine",
            (0, 0.855 - 0.023 * i, -0.12 - 0.138 * i),
            (0, 0.829 - 0.023 * i, -0.271 - 0.138 * i),
            0.086 - 0.013 * i,
            0.074 - 0.013 * i,
        )


def save(index):
    path = ROOT / f"{index:02d}.bytes"
    skeleton = list(pivots)
    palettes = list(PALETTE)
    output = bytearray()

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
    for color, metallic, roughness, emission in PALETTE.values():
        write("BBBfff", *bytes.fromhex(color), metallic, 1 - roughness, emission)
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
    write("H", len(meshes))
    for (group, mat), (vertices, triangles, _) in meshes.items():
        write(
            "HHHI",
            skeleton.index(group),
            palettes.index(mat),
            len(vertices),
            len(triangles),
        )
        for vertex in vertices:
            write("fffhhh", *vertex[:3], *(round(n * 32767) for n in vertex[3:]))
        for triangle in triangles:
            write("H", triangle)
    path.write_bytes(output)
    print(
        f"{path.name}: {sum(len(v) for v, _, _ in meshes.values())} points; {len(meshes)} draw groups"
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
    clear()
    hero()
    save(0)
    if "preview" in args:
        preview(1 if "wear1" in args else 2 if "wear2" in args else 0)
    if "hero" not in args:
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
        )
        for i, build in enumerate(enemies, 1):
            clear()
            build()
            save(i)


if __name__ == "__main__":
    main()
