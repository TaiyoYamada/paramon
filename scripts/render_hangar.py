"""PARAMON の発着場を Blender で組み、ホーム背景用に光と反射を焼く。"""

import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
BACKDROP = ROOT / "scripts/stages/art"
sys.path.insert(0, str(Path(__file__).resolve().parent))
skyport = importlib.import_module("render_skyport")
DEGREES = math.pi / 180
pieces = {}


def finish(name, tint, steel=0.0, roughness=0.45, glow=0):
    mat = bpy.data.materials.new(name)
    shader = mat.node_tree.nodes.get("Principled BSDF")
    color = tuple((int(tint[i : i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = steel
    shader.inputs["Roughness"].default_value = roughness
    if glow:
        shader.inputs["Emission Color"].default_value = (*color, 1)
        shader.inputs["Emission Strength"].default_value = glow
    return mat


def scuff(mat, scale, spacing, strength):
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    grain = nodes.new("ShaderNodeTexNoise")
    coords = nodes.new("ShaderNodeTexCoord")
    grain.inputs["Scale"].default_value = scale
    grain.inputs["Detail"].default_value = 5
    grain.inputs["Roughness"].default_value = 0.68
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Distance"].default_value = spacing
    bump.inputs["Strength"].default_value = strength
    links.new(coords.outputs["Object"], grain.inputs["Vector"])
    links.new(grain.outputs["Fac"], bump.inputs["Height"])
    shader = nodes.get("Principled BSDF")
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.10, 0.10, 0.10, 1)
    ramp.color_ramp.elements[1].color = (0.59, 0.59, 0.59, 1)
    links.new(grain.outputs["Fac"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], shader.inputs["Roughness"])


def part(name, mat, xyz, size, edge=0.024, rotation=(0, 0, 0)):
    key = (mat, size, edge)
    if key not in pieces:
        shape = bpy.data.meshes.new(name)
        x, y, z = [d / 2 for d in size]
        shape.from_pydata(
            [(i * x, j * y, k * z) for k in (-1, 1) for j in (-1, 1) for i in (-1, 1)],
            [],
            [
                (0, 2, 3, 1),
                (4, 5, 7, 6),
                (0, 1, 5, 4),
                (2, 6, 7, 3),
                (0, 4, 6, 2),
                (1, 3, 7, 5),
            ],
        )
        shape.materials.append(mat)
        obj = bpy.data.objects.new(name, shape)
        if edge:
            bevel = obj.modifiers.new("Edge", "BEVEL")
            bevel.width = min(edge, min(size) * 0.45)
            bevel.segments = 3
            bevel.harden_normals = True
        pieces[key] = obj
    else:
        obj = pieces[key].copy()
    bpy.context.collection.objects.link(obj)
    obj.location = xyz
    obj.rotation_euler = tuple(r * DEGREES for r in rotation)
    return obj


def lit(name, source, aim, power, size, color):
    data = bpy.data.lights.new(name, type="AREA")
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = source
    obj.rotation_euler = (
        (Vector(aim) - Vector(source)).to_track_quat("-Z", "Y").to_euler()
    )
    data.shape = "RECTANGLE"
    data.size, data.size_y = size
    data.energy = power
    data.color = color
    return obj


def outside(bench):
    # 遠景と室内を同じ太陽の向きに合わせる。
    image = bpy.data.images.load(str(BACKDROP / "Grassland.png"))
    bpy.ops.mesh.primitive_plane_add(
        size=2, location=(0, 30, 4.5), rotation=(math.pi / 2, 0, 0)
    )
    view = bpy.context.object
    view.scale = (19.65, 9.825, 1)
    view.visible_shadow = False
    mat = bpy.data.materials.new("Outside")
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    sample = nodes.new("ShaderNodeTexImage")
    sample.image = image
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 2.48 if bench else 1.48
    links.new(sample.outputs["Color"], emission.inputs["Color"])
    links.new(emission.outputs[0], nodes.get("Material Output").inputs["Surface"])
    view.data.materials.append(mat)
    # 近景の通路から雲海に向かって、発着用のレールと磁気コイルを並べる。
    part("Transfer bridge", deck, (0, 11.75, -0.16), (5.9, 11, 0.24))
    for sign in (-1, 1):
        for i in range(8):
            y = 6.98 + i * 1.31
            part("Rail case", charcoal, (sign * 2.87, y, 0.083), (0.42, 1.29, 0.30))
            part("Apron", pale, (sign * 2.87, y, 0.244), (0.37, 1.27, 0.046))
            part("Running light", cool, (sign * 2.638, y, 0.16), (0.049, 1.027, 0.053))
            part(
                "Inlaid guide",
                white,
                (sign * 1.50, y, -0.033),
                (0.058, 1.23, 0.01),
                0.003,
            )
            part("Cable", metal, (sign * 2.75, y, 0.48), (0.057, 1.31, 0.073))
            part(
                "Cable stay",
                metal,
                (sign * 2.77, y, 0.36),
                (0.093, 0.085, 0.415),
                0.01,
                (0, -12 * sign, 0),
            )
    # 外側は環の両端を通路より下まで回す。継ぎ目をずらして奥の発光帯を覗かせる。
    for y, radius, count in ((10.3, 3.84, 44), (16.85, 4.65, 52)):
        for n in range(count):
            a = 2 * math.pi * n / count
            length = 2 * radius * math.tan(math.pi / count)

            def segment(mat, inset, depth, thick, span, shift=0):
                r = radius + inset
                part(
                    "Flux ring",
                    mat,
                    (r * math.sin(a), y + shift, 0.53 + r * math.cos(a)),
                    (length * span, depth, thick),
                    0.016,
                    (0, math.degrees(a), 0),
                )

            segment(metal, 0, 0.24, 0.20, 1.02)
            segment(pale if n % 7 else orange, 0.155, 0.37, 0.14, 0.965)
            segment(black, -0.12, 0.19, 0.092, 0.948, -0.055)
            segment(cool if n % 7 else warm, -0.155, 0.073, 0.055, 0.804, -0.15)
            if n % 4 == 2:
                segment(charcoal, 0.264, 0.43, 0.22, 0.35)
                segment(cream, 0.369, 0.48, 0.089, 0.49)
                segment(warm, 0.369, 0.03, 0.045, 0.27, -0.249)


def docking_arm(side, arm_scale=1, at=(0, 0, 0)):
    existing = set(bpy.context.collection.objects)

    # 肩・肘のモーターケースと、ケースを挟んで走るケーブル。
    def pivot(x, z, radius):
        for offset, scale, coat in (
            (0, 1, black),
            (-0.11, 0.83, metal),
            (-0.14, 0.66, charcoal),
            (-0.16, 0.36, cool),
            (-0.175, 0.28, black),
        ):
            bpy.ops.mesh.primitive_cylinder_add(
                vertices=48,
                radius=radius * scale,
                depth=0.17,
                location=(x * side, 3.4 + offset, z),
                rotation=(math.pi / 2, 0, 0),
            )
            wheel = bpy.context.object
            wheel.data.materials.append(coat)
            edge = wheel.modifiers.new("Machined edge", "BEVEL")
            edge.width = 0.012
            edge.segments = 3

    part("Cradle", rubber, (3.49 * side, 3.5, 0.148), (1.44, 1.21, 0.29), 0.06)
    part("Mount", metal, (3.52 * side, 3.5, 0.36), (1.18, 1.06, 0.20), 0.035)
    part("Signal", cool, (3.52 * side, 2.963, 0.35), (0.71, 0.02, 0.036))
    for x, z, angle, length in ((3.615, 1.13, 24, 1.45), (3.345, 2.09, -57, 1.34)):
        part(
            "Drive",
            charcoal,
            (x * side, 3.5, z),
            (0.42, 0.44, length),
            0.067,
            (0, angle * side, 0),
        )
        part(
            "Cowl",
            pale,
            (x * side, 3.29, z),
            (0.32, 0.16, length * 0.67),
            0.046,
            (0, angle * side, 0),
        )
        part(
            "Edge",
            orange,
            (x * side, 3.19, z),
            (0.115, 0.04, length * 0.64),
            0.018,
            (0, angle * side, 0),
        )
        for d in (0.22, 0.28):
            s = math.cos(math.radians(angle)) * d
            t = -math.sin(math.radians(angle)) * d
            part(
                "Cable",
                rubber,
                ((x + s) * side, 3.39, z + t),
                (0.044, 0.043, length * 0.89),
                0.018,
                (0, angle * side, 0),
            )
    pivot(3.32, 0.49, 0.33)
    pivot(3.91, 1.78, 0.36)
    pivot(2.80, 2.46, 0.25)
    part(
        "Receiver",
        charcoal,
        (side * 2.50, 3.38, 2.24),
        (0.48, 0.59, 0.463),
        0.068,
        (0, side * 27, 0),
    )
    for k in (-1, 0, 1):
        part(
            "Heat sink",
            metal,
            (side * (2.50 + 0.115 * k), 3.06, 2.24 - 0.058 * k),
            (0.06, 0.06, 0.303),
            0.01,
            (0, side * 27, 0),
        )
    lit(
        "Scanner",
        (side * 2.37, 3.32, 1.95),
        (side * 0.35, 1.4, 0.18),
        90,
        (0.45, 0.23),
        (0.27, 0.83, 1),
    )

    arm = bpy.data.objects.new("Service arm assembly", None)
    for obj in bpy.context.collection.objects:
        if obj not in existing:
            obj.parent = arm
    bpy.context.collection.objects.link(arm)
    arm.location = at
    arm.scale = (arm_scale,) * 3


def floor():
    part("Foundation", black, (0, 0, -0.20), (21, 14, 0.2))
    for i in range(-4, 5):
        for j in range(-2, 4):
            x, y = 2.75 * i, 2.2 * j - 0.83
            part("Steel floor", deck, (x, y, -0.069), (2.742, 2.192, 0.138), 0.007)
            for u in (-1, 1):
                if abs(x) > 5 or y < -1.5:
                    continue
                part(
                    "Recess",
                    black,
                    (x + 1.22 * u, y + 1.015, 0.001),
                    (0.16, 0.042, 0.004),
                    0.002,
                )
                part(
                    "Grip",
                    metal,
                    (x + 1.22 * u, y + 1.015, 0.003),
                    (0.13, 0.024, 0.004),
                    0.001,
                )
    for side in (-1, 1):
        part("Lane", yellow, (side * 1.67, 1.5, 0.001), (0.079, 9, 0.002), 0)
        part("Lane", cream, (side * 1.77, 1.5, 0.001), (0.025, 9, 0.002), 0)
        for n in range(25):
            part(
                "Tick",
                cream,
                (side * 1.54, -0.8 + n * 0.27, 0.001),
                (0.11 if n % 5 == 0 else 0.055, 0.026, 0.002),
                0,
            )
        for n in range(5):
            part(
                "Chevrons",
                yellow,
                (side * 2.17, 1.31 + n * 0.27, 0.001),
                (0.55, 0.14, 0.002),
                0,
                (0, 0, 21 * side),
            )
        for i in range(3):
            part("Threshold", black, (0, 5.52 + i * 0.17, 0.002), (15, 0.065, 0.009))
    part("Threshold", cream, (0, 5.32, 0.002), (15, 0.085, 0.004))

    for i in range(12):
        x = 2.235 + i * 0.068
        part("Drain", black, (x, 0, 0.0035), (0.04, 1.17, 0.007), 0.002)
        part("Vane", metal, (x, 0.01, 0.006), (0.009, 1.16, 0.008), 0.002)


def cabinet(x, y, z):
    part("Cart", black, (x, y, z + 0.57), (1.24, 0.69, 1.02), 0.05)
    for sign in (-1, 1):
        part(
            "Bumper", orange, (x + 0.57 * sign, y - 0.35, z + 0.55), (0.11, 0.15, 0.99)
        )
        part(
            "Wheel",
            rubber,
            (x + 0.48 * sign, y - 0.16, z + 0.09),
            (0.17, 0.12, 0.18),
            0.05,
        )
    for n in range(4):
        part(
            "Drawer",
            metal,
            (x, y - 0.361, z + 0.21 + n * 0.21),
            (0.985, 0.06, 0.18),
            0.012,
        )
        part(
            "Pull",
            black,
            (x, y - 0.417, z + 0.25 + n * 0.21),
            (0.64, 0.068, 0.038),
            0.009,
        )
    part("Workbench", pale, (x, y, z + 1.125), (1.35, 0.77, 0.095), 0.028)

    part("Broom", black, (x, y + 0.08, z + 1.54), (1.18, 0.089, 0.841))
    part("Tool board", metal, (x, y, z + 1.54), (1.11, 0.08, 0.753))
    for i in range(9):
        u = x - 0.445 + i * 0.112
        blade = 0.412 - i * 0.026
        part("Tool", black, (u, y - 0.071, z + 1.49), (0.055, 0.042, blade))
        part(
            "Tool grip",
            orange if i % 3 == 0 else pale,
            (u, y - 0.094, z + 1.38),
            (0.069, 0.074, 0.193),
        )
    part("Board cover", charcoal, (x, y - 0.09, z + 1.91), (1.16, 0.33, 0.07))
    part("Board light", warm, (x, y - 0.211, z + 1.85), (0.91, 0.037, 0.028))
    lit(
        "Bench",
        (x, y - 0.219, z + 1.837),
        (x, y, z + 1.22),
        14,
        (0.828, 0.153),
        (1, 0.66, 0.32),
    )


def case(x, y, z, material):
    part("Case", material, (x, y, z + 0.31), (1.12, 0.75, 0.62), 0.08)
    for sign in (-1, 1):
        part("Strap", rubber, (x + 0.4 * sign, y, z + 0.31), (0.12, 0.78, 0.658))
        part("Clasp", metal, (x + 0.4 * sign, y - 0.39, z + 0.40), (0.132, 0.046, 0.16))
        part(
            "Catch", black, (x + 0.4 * sign, y - 0.42, z + 0.39), (0.091, 0.036, 0.086)
        )
    part("Seal", black, (x, y, z + 0.414), (1.12, 0.763, 0.035))
    part("Label", cream, (x - 0.13, y - 0.385, z + 0.245), (0.25, 0.015, 0.11), 0.005)
    for i in range(7):
        part(
            "ID",
            rubber,
            (x - 0.215 + i * 0.027, y - 0.395, z + 0.248),
            (0.019 if i % 3 == 0 else 0.009, 0.009, 0.058),
            0.002,
        )
    for sign in (-1, 1):
        part(
            "Rail",
            black,
            (x + sign * 0.29, y - 0.378, z + 0.192),
            (0.05, 0.037, 0.273),
            0.016,
        )
        for u in (0.071, 0.561):
            part(
                "Guard",
                black,
                (x + sign * 0.505, y - 0.347, z + u),
                (0.113, 0.12, 0.117),
            )
    part("Lift", rubber, (x, y - 0.391, z + 0.52), (0.3, 0.032, 0.075))


def architecture():
    part("Overhead", black, (0, 0, 5.35), (20, 14, 0.21))
    for x in (-6, 6):
        part("Side", charcoal, (x, 0, 2.65), (0.34, 15, 5.3))
        for y in (-2, 0, 2, 4):
            part("Rib", metal, (x * 0.956, y, 2.6), (0.4, 0.24, 5.2))
            part(
                "Truss",
                pale,
                (x * 0.84, y, 4.43),
                (2.21, 0.26, 0.28),
                0.035,
                (0, -45 if x < 0 else 45, 0),
            )
            part("Truss", charcoal, (0, y, 4.98), (12, 0.44, 0.38))
            part("Rail", metal, (x * 0.61, y, 4.69), (0.21, 2.07, 0.49))
            part("Tube", white, (x * 0.61, y, 4.39), (0.131, 1.63, 0.13))
    for x in (-2.16, 4.15):
        side = 1 if x < 0 else -1
        part("Pier", charcoal, (x, 5.32, 2.44), (0.6, 1.45, 4.9), 0.09)
        part("Orange spine", orange, (x, 4.59, 2.32), (0.48, 0.23, 4.51), 0.045)
        part("Skid", rubber, (x, 4.48, 0.45), (0.67, 0.43, 0.9), 0.06)
        part("Safety", yellow, (x, 4.248, 0.56), (0.65, 0.035, 0.14), 0.012)
        part("Strip", white, (x + 0.237 * side, 4.36, 2.34), (0.045, 0.036, 2.22))
        part(
            "Arch",
            metal,
            (x + 0.48 * side, 4.63, 3.95),
            (0.70, 1.06, 2.2),
            0.06,
            (0, side * 40, 0),
        )
        part(
            "Highlight",
            warm,
            (x + 0.71 * side, 4.075, 3.85),
            (0.092, 0.057, 1.68),
            0.018,
            (0, side * 40, 0),
        )
        for n in range(2):
            part(
                "Guide",
                metal,
                (x + 0.263 * side, 4.39, 1.02 + n * 2.35),
                (0.12, 0.11, 0.091),
            )
            part(
                "Cap",
                cream,
                (x - 0.153 * side, 4.449, 1.14 + n * 1.998),
                (0.062, 0.038, 0.057),
            )
        for n in range(6):
            part(
                "Grille", black, (x, 4.451, 2.28 + n * 0.1), (0.285, 0.06, 0.05), 0.014
            )
    part("Opening", metal, (1, 5, 4.71), (7.5, 1.2, 1))
    part("Opening", black, (1, 4.36, 4.38), (5.8, 0.45, 0.32))
    part("Opening", white, (1, 4.09, 4.36), (3.75, 0.06, 0.072))
    for i in range(4):
        x = -2.95 - i
        part(
            "Panel", orange if i < 3 else charcoal, (x, 5.58, 2.55), (0.982, 0.37, 5.14)
        )
        part("Kick", charcoal, (x, 5.25, 0.7), (0.98, 0.35, 1.44))
        part("Guide", warm, (x, 5.02, 1.55), (0.88, 0.09, 0.048))
    for i in range(2):
        part(
            "Racing stripe",
            cream,
            (-3.54 - i * 0.54, 5.36, 2.95),
            (0.31, 0.06, 3.11),
            0.014,
            (0, 32, 0),
        )
    part("Wall", pale, (5.32, 5.54, 2.5), (1.92, 0.5, 5))
    for i in range(4):
        part("Pad", charcoal, (5.2, 5.2, 0.62 + i * 1.1), (1.56, 0.3, 1.04))
    for i in range(7):
        part("Step light", warm, (3.925, 4.23, 1.6 + i * 0.28), (0.076, 0.073, 0.12))
    part("Warehouse door", black, (4.7, 4.8, 2.1), (0.71, 0.18, 3.73))
    for i in range(3):
        part("Ridges", metal, (4.45 + i * 0.11, 4.62, 2.1), (0.04, 0.16, 3.6))
    for side in (-1, 1):
        x = -2.16 if side < 0 else 4.15
        for i in range(2):
            part("Mount", pale, (x, 4.445, 1.17 + 2.22 * i), (0.35, 0.09, 0.105))
            for k in range(2):
                part(
                    "Stud",
                    metal,
                    (x - 0.115 + k * 0.23, 4.391, 1.17 + 2.22 * i),
                    (0.049, 0.042, 0.053),
                )
        part("Status", black, (x, 4.4, 1.48), (0.25, 0.172, 0.3), 0.045)
        for i in range(3):
            part(
                "Status light",
                warm if i == 2 else metal,
                (x, 4.292, 1.4 + i * 0.074),
                (0.142, 0.052, 0.036),
            )
    docking_arm(1)
    cabinet(-2.92, 3.65, 0)
    case(-4.1, 2, 0, charcoal)
    case(-4.2, 2.03, 0.665, orange)
    case(4.32, 3.27, 0, pale)


def flight_bay(opening=False):
    if not opening:
        skyport.sky()
        skyport.apron_haze()
        skyport.cloud_deck("Cloud sea", -13, 0.10, (7, 11, 0), 0.31)
        skyport.cloud_deck("Cloud banks", -5.8, 0.08, (-14, 8, 0), 0.45)
        for location, size in (
            ((-26, 72, 1.1), (43, 32, 17)),
            ((24, 81, -0.5), (27, 37, 12)),
            ((14, 92, -1.2), (23, 29, 9)),
            ((1, 134, -3.2), (32, 36, 12)),
            ((-8.8, 108, -5), (42, 33, 19)),
            ((31, 137, 6.6), (51, 35, 16)),
        ):
            skyport.billowing_cloud("Weather bank", location, size)

    haze = (0.57, 0.75, 0.78)
    for depth, location, size in (
        (0.30, (-9.6, 61, -1.2), 4.3),
        (0.34, (-19.0, 71, -0.82), 5.9),
        (0.55, (-27.2, 88, -1.6), 6.3),
        (0.65, (-36.0, 126, -1.35), 7.5),
        (0.64, (25.0, 114, 3.1), 6.5),
    ):
        coats = []
        for label, pigment, metalness, roughness in (
            ("Shale", (0.047, 0.121, 0.16), 0.28, 0.44),
            ("Ivory", (0.63, 0.68, 0.64), 0.13, 0.41),
            ("Glazing", (0.032, 0.122, 0.177), 0.68, 0.19),
        ):
            coat = finish(f"{label} in haze {depth}", "FFFFFF", metalness, roughness)
            tint = tuple(
                channel * (1 - depth) + air * depth
                for channel, air in zip(pigment, haze, strict=True)
            )
            shader = coat.node_tree.nodes["Principled BSDF"]
            shader.inputs["Base Color"].default_value = (*pigment, 1)
            shader.inputs["Emission Color"].default_value = (*tint, 1)
            shader.inputs["Emission Strength"].default_value = 0.085 + depth * 0.40
            coats.append(coat)
        skyport.dock("Sky terminal", location, size, coats)
        if size > 4:
            x, y, z = location
            skyport.control_tower(
                "Air traffic control",
                (x + 0.21 * size, y, z + 0.35 * size),
                size * (0.64 if depth < 0.35 else 0.49),
                coats,
            )
            for offset, height in ((-0.51, 0.18), (-0.22, 0.26)):
                skyport.control_tower(
                    "Terminal service",
                    (x + size * offset, y + size * 0.15, z + size * height),
                    size * 0.30,
                    coats,
                )

    bridge_material = finish("Weathered airside concrete", "ADBFB4", roughness=0.53)
    skyport.skybridge(
        "Terminal access bridge",
        (-16.3, 68.6, -0.03),
        (-11.3, 62.65, -0.44),
        0.83,
        bridge_material,
    )
    skyport.skybridge(
        "Terminal freight bridge",
        (-25.7, 85.75, -0.92),
        (-20.5, 73.61, -0.10),
        0.65,
        bridge_material,
    )
    skyport.freighter(
        (27.4, 88, 6.6),
        7.4,
        (
            finish("Cargo hull", "40555F", 0.23),
            finish("Cargo paint", "D0D5BA", 0.15),
            finish("Cargo glazing", "244954", 0.34),
            finish("Cargo insignia paint", "C85822", 0.15),
        ),
        finish("Cargo propulsion", "B3F9FF", roughness=0.32, glow=7.5),
    )

    part("Transfer bridge", deck, (0, 13.4, -0.29), (5.65, 14.4, 0.44), 0.12)
    part("Ceramic flight deck", pale, (0, 13.3, -0.061), (4.87, 14.19, 0.12), 0.045)
    for side in (-1, 1):
        x = side * 2.63
        part("Guideway", charcoal, (x, 13.3, 0.045), (0.35, 14.18, 0.19))
        for rail_x in (x - 0.102, x + 0.102):
            part(
                "Titanium guide rail", metal, (rail_x, 13.3, 0.14), (0.048, 14.2, 0.07)
            )
        for y in (7.85, 10.95, 14.05, 17.15, 19.5):
            part("Guideway mount", rubber, (x, y, -0.025), (0.52, 0.66, 0.19))
            part("Guide indicator", cool, (x, y, 0.152), (0.058, 0.57, 0.065))
        part(
            "Apron marking", yellow, (side * 1.97, 13.25, 0.003), (0.052, 14.02, 0.008)
        )

    for i in range(11):
        y = 6.72 + i * 1.28
        part("Deck joint", metal, (0, y, 0.001), (4.85, 0.027, 0.006), 0.002)
        for side in (-1, 1):
            part("Edge drain", charcoal, (side * 2.23, y, 0.004), (0.26, 0.98, 0.012))
            part("Approach light", white, (side * 2.23, y, 0.012), (0.085, 0.43, 0.008))
            part(
                "Turnout",
                cream,
                (side * 1.02, y, 0.006),
                (0.68, 0.097, 0.005),
                0,
                (0, 0, -26 * side),
            )

    # 桟橋を支柱の手前で広げ、荷重を床下の張り出しに落とす。
    for side, y in ((1, 15.1), (-1, 16.6)):
        rows = []
        x = 2.54
        for length, width in ((-2.4, 0.27), (-1.35, 1.58), (0.85, 2.48), (1.85, 2.13)):
            rows.append(
                [
                    (side * x, y + length, -0.03),
                    (side * (x + width), y + length, -0.03),
                    (side * (x + width * 0.9), y + length, -0.25),
                    (side * (x + width * 0.45), y + length, -0.63),
                    (side * x, y + length, -0.68),
                ]
            )
        if side == -1:
            rows = [row[::-1] for row in rows]
        skyport.shell("Launch outrigger", metal, rows, 0.065)
        part(
            "Guide anchor",
            charcoal,
            (side * 4.55, y + 0.32, 0.01),
            (1.10, 1.63, 0.29),
            0.08,
        )
        part(
            "Guide foot brace",
            metal,
            (side * 3.76, y + 0.11, -0.01),
            (2.68, 0.73, 0.34),
            0.08,
            (0, 4 * side, -5 * side),
        )
        part(
            "Guide pier down into clouds",
            charcoal,
            (side * 4.38, y + 0.54, -2.31),
            (0.66, 1.04, 4.87),
            0.12,
            (0, -5 * side, 0),
        )
        part(
            "Guide diagonal footing",
            metal,
            (side * 3.74, y + 0.64, -1.27),
            (0.40, 0.46, 2.78),
            0.08,
            (0, 29 * side, 0),
        )

    # 桁の内側だけを発光させ、進行方向に向かって3つのゲートを並べる。
    for gate, y in enumerate((8.6, 14.9, 20.1)):
        width = 3.75 + gate * 0.18
        height = 5.40 + gate * 0.69
        skyport.arch(
            "Launch frame",
            charcoal,
            y,
            width,
            height,
            ((0, -0.31), (0.23, -0.39), (0.61, -0.27), (0.68, 0.33), (0.03, 0.39)),
            sweep=1.02,
        )
        for base in range(0, 180, 15):
            skyport.arch(
                "Flight ring shroud",
                orange if base in (15, 150) else metal,
                y,
                width,
                height,
                ((0.19, -0.47), (0.53, -0.45), (0.64, -0.27), (0.21, -0.18)),
                base + 0.6,
                base + 14.4,
                sweep=1.02,
            )
            skyport.arch(
                "Gate light",
                cool if gate != 1 else warm,
                y,
                width,
                height,
                ((0.042, -0.38), (0.102, -0.39), (0.103, -0.29), (0.042, -0.28)),
                base + 0.6,
                base + 14.4,
                sweep=1.02,
            )
        for side in (-1, 1):
            x = side * (width + 0.35)
            part("Ring stabilizer", charcoal, (x, y, 0.16), (1.09, 1.62, 0.64), 0.08)
            part("Ring flange", metal, (x, y, 0.53), (0.93, 1.42, 0.15), 0.04)
            part("Position light", warm, (x, y - 0.82, 0.22), (0.52, 0.05, 0.08))


def flight_architecture():
    # 開口を覆わない肋材。屋根の先端でせり出し、床では厚い台座に降りる。
    ribs = (
        (-1.8, 5.0, 4.72, 0, 180),
        (2.45, 4.86, 5.25, 0, 84),
        (5.2, 4.48, 5.47, 85, 180),
    )
    for y, width, height, start, end in ribs:
        skyport.arch(
            "Roof casting",
            metal,
            y,
            width,
            height,
            (
                (0, -0.44),
                (0.20, -0.61),
                (0.55, -0.53),
                (0.98, -0.05),
                (0.91, 0.5),
                (0.13, 0.59),
            ),
            start,
            end,
            sweep=1.02,
        )
        for panel_start, panel_end in ((9, 53), (54, 92), (93, 126), (127, 171)):
            first, last = max(start, panel_start), min(end, panel_end)
            if last - first < 8:
                continue
            skyport.arch(
                "Nacelle cladding",
                orange if y == 5.2 and panel_start == 127 else pale,
                y,
                width,
                height,
                (
                    (0.26, -0.66),
                    (0.48, -0.63),
                    (0.85, -0.31),
                    (0.91, -0.16),
                    (0.42, -0.26),
                ),
                first,
                last,
                sweep=1.02,
            )
        for lamp_start, lamp_end in ((11, 60), (120, 169)):
            first, last = max(start, lamp_start), min(end, lamp_end)
            if last <= first:
                continue
            skyport.arch(
                "Apron lamp",
                warm,
                y,
                width,
                height,
                ((0.068, -0.55), (0.12, -0.55), (0.12, -0.51), (0.068, -0.51)),
                first,
                last,
                sweep=1.02,
            )
        for side, angle in ((-1, 180), (1, 0)):
            if start <= angle <= end:
                part(
                    "Rib anchor",
                    charcoal,
                    (side * (width + 0.28), y, 0.19),
                    (1.24, 1.63, 0.42),
                    0.105,
                )

    for side in (-1, 1):
        # 桁の上には配線を通し、開口側に向いた点検蓋だけをオレンジで見せる。
        for tier in range(2):
            rows = []
            for y, x, z in ((-2.8, 4.88, 3.94), (2.0, 4.51, 4.01), (4.82, 4.37, 4.13)):
                height = z + tier * 0.22
                rows.append(
                    [
                        (side * (x - 0.3), y, height - 0.07),
                        (side * (x + 0.6), y, height - 0.05),
                        (side * (x + 0.52), y, height + 0.07),
                        (side * (x - 0.21), y, height + 0.06),
                    ]
                )
            if side > 0:
                rows = [row[::-1] for row in rows]
            skyport.shell("Longitudinal service spar", metal, rows, 0.018)
            part(
                "Service spar cover",
                orange,
                (side * 4.4, 4.8, 4.13 + tier * 0.22),
                (0.69, 0.085, 0.13),
                0.025,
            )
        part("Hangar wall", charcoal, (side * 5.97, -0.78, 2.84), (0.44, 12.2, 5.7))
        part(
            "Low service raceway", black, (side * 5.26, -0.71, 0.38), (0.75, 12.3, 0.7)
        )
        part("Raceway guard", orange, (side * 4.93, -0.71, 0.41), (0.11, 12.3, 0.12))
    part("Ceiling", charcoal, (0, -1.31, 5.92), (12.5, 12.5, 0.25))
    for side in (-1, 1):
        for i in range(4):
            x = side * (2.06 + i * 0.09)
            part("Floor channel", black, (x, 3.1, 0.006), (0.084, 5.3, 0.022))
            for j in range(6):
                part(
                    "Lane beacon",
                    cool if i == 0 else metal,
                    (x, 1.0 + j * 0.81, 0.019),
                    (0.039, 0.63, 0.009),
                )
        part("Dock barrier", charcoal, (side * 3.86, 6.04, 0.38), (2.12, 0.18, 0.12))
        part("Dock strip", warm, (side * 3.86, 5.93, 0.38), (1.76, 0.05, 0.031))
        for x in (2.92, 4.81):
            part("Safety post", metal, (side * x, 6.04, 0.19), (0.13, 0.18, 0.38))
        lit(
            "Side wash",
            (side * 2.8, 3, 1.2),
            (side * 1.8, 0, 0),
            62,
            (0.24, 2.4),
            (0.23, 0.71, 1.0),
        )
    docking_arm(1, 0.82, (1.05, 0.90, 0))
    cabinet(-3.63, 3.87, 0)
    case(-4.03, 2.4, 0, orange)
    case(4.03, 3.32, 0, pale)
    lit(
        "Flight deck bounce",
        (2.35, 6.2, 3.2),
        (0, -1.3, 0),
        115,
        (4.2, 3.65),
        (1, 0.82, 0.63),
    )
    lit(
        "Ceramic fill",
        (-2.7, -2.1, 3.25),
        (-4.0, 4.65, 1.6),
        65,
        (2.88, 3.1),
        (0.71, 0.86, 1),
    )


def reflection_back_wall():
    # 発着口の反対側は背景カメラに写らず、壁がない。
    part("Rear wall", charcoal, (0, -6.8, 2.65), (12, 0.24, 5.3))
    part("Rear kick plate", black, (0, -6.64, 0.43), (12, 0.13, 0.86))
    for x in (-4, 0, 4):
        part("Rear wall panel", pale, (x, -6.61, 2.63), (3.76, 0.19, 3.44), 0.055)
        part("Rear wall rail", metal, (x, -6.5, 1.19), (3.79, 0.12, 0.17))
    for x in (-3.66, 3.66):
        for y in (-5.5, -3.9):
            part("Rear ceiling rail", metal, (x, y, 4.69), (0.21, 1.61, 0.49))
            part("Rear ceiling tube", white, (x, y, 4.39), (0.09, 1.34, 0.08))
    lit(
        "Rear ceiling bounce",
        (0, -4.7, 4.4),
        (0, -6.5, 2.4),
        140,
        (4, 1),
        (1, 0.88, 0.75),
    )


def light_stage(bench, reflection=False):
    bpy.context.scene.world.color = (
        (0.095, 0.071, 0.084) if bench else (0.38, 0.43, 0.53)
    )
    lit(
        "Skylight",
        (0, 1, 4.6),
        (0, 0.6, 0),
        74 if bench else 58,
        (4, 3),
        (0.82, 0.88, 1),
    )
    lit(
        "Door",
        (1, 6.4, 2.99),
        (0, -2, 0.1),
        250 if bench else 110,
        (4.1, 3.5),
        (1, 0.74, 0.52),
    )
    lit(
        "Windows",
        (-4, 0, 3),
        (0, 2, 1),
        270 if bench else 89,
        (2, 3),
        (1, 0.59, 0.28),
    )
    lit("Rim", (4.8, 1.4, 3), (0, 0.8, 0), 80 if bench else 86, (2, 3), (0.58, 0.79, 1))
    bpy.ops.object.light_add(type="SUN", location=(5, 8, 5))
    sun = bpy.context.object
    sun.rotation_euler = (
        Vector((-0.064, -1, -0.189) if bench else (-0.14, -1, -0.09))
        .to_track_quat("-Z", "Y")
        .to_euler()
    )
    sun.data.angle = 0.084 if bench else 0.026
    sun.data.color = (1, 0.374, 0.098) if bench else (1, 0.44, 0.20)
    sun.data.energy = 10.8 if bench else 6.2
    if reflection:
        sun.data.angle = 0.15
        sun.data.energy = 4.8


def workshop():
    # ホームの発着口を右に見ながら、格納庫の西側にある整備机を写す。
    for i in range(3):
        y = 3.725 - i * 1.865
        part("Locker back", charcoal, (-5.51, y, 1.79), (0.58, 1.55, 3.58), 0.036)
        for side in (-1, 1):
            center = y + side * 0.38
            part(
                "Locker door",
                metal if i == 0 else charcoal,
                (-5.149, center, 1.72),
                (0.125, 0.73, 3.21),
                0.036,
            )
            for slot in range(5):
                part(
                    "Louver",
                    black,
                    (-5.075, center, 2.7 + 0.066 * slot),
                    (0.025, 0.463, 0.041),
                    0.006,
                )
            part(
                "Handle",
                charcoal,
                (-5.052, center - 0.25, 1.63),
                (0.095, 0.075, 0.45),
                0.014,
            )
            part("Plate", orange, (-5.070, center, 2.46), (0.032, 0.38, 0.116), 0.01)
        part("Valance", charcoal, (-5.176, y, 3.51), (0.57, 1.57, 0.183), 0.042)
        part("Under light", warm, (-4.921, y, 3.407), (0.087, 1.29, 0.045), 0.012)
        lit(
            "Task",
            (-4.854, y, 3.361),
            (-5.071, y, 1.721),
            42,
            (0.24, 1.29),
            (1, 0.55, 0.23),
        )

    for i in range(4):
        y = -0.49 + 1.82 * i
        part("Runner", black, (-2.38, y, 4.494), (4.02, 0.242, 0.28), 0.034)
        part("Duct", metal, (-2.38, y, 4.364), (3.83, 0.155, 0.098), 0.021)
        part("Light", warm, (-2.38, y, 4.292), (3.62, 0.12, 0.076), 0.019)
    for i in range(5):
        x = -4.28 + i * 0.75
        part(
            "Mullion", metal, (x, 3.602, 4.604), (0.07, 0.08, 0.835), 0.01, (0, -46, 0)
        )
    part("Band", orange, (-1.699, 3.575, 4.343), (5.56, 0.215, 0.201))
    lit(
        "Apron",
        (-1.42, 3.389, 4.175),
        (-2.385, 0.725, 0),
        226,
        (4.72, 0.215),
        (1, 0.578, 0.227),
    )
    lit(
        "Glancing",
        (1.202, 6.92, 1.594),
        (-2.66, -2.994, 0.37),
        661,
        (2.13, 1.37),
        (1, 0.33, 0.065),
    )

    # 戸口の向こうの夕日。光輪も床のつやに映り込む。
    bpy.ops.mesh.primitive_plane_add(
        size=21, location=(0.49, 23, 6.147), rotation=(math.pi / 2, 0, 0)
    )
    disk = bpy.context.object
    disk.visible_shadow = False
    amber = finish("Dusk", "FF9F46")
    disk.data.materials.append(amber)
    nodes, links = amber.node_tree.nodes, amber.node_tree.links
    uv = nodes.new("ShaderNodeTexCoord")
    distance = nodes.new("ShaderNodeVectorMath")
    distance.operation = "DISTANCE"
    distance.inputs[1].default_value = (0.5, 0.5, 0)
    links.new(uv.outputs["UV"], distance.inputs[0])
    ramp = nodes.new("ShaderNodeValToRGB")
    stops = ramp.color_ramp.elements
    stops[0].position = 0.019
    stops[0].color = (1, 1, 1, 1)
    stops[1].position = 0.454
    stops[1].color = (0, 0, 0, 1)
    for r, v in ((0.021, 0.125), (0.048, 0.054), (0.126, 0.016), (0.225, 0.005)):
        stops.new(r).color = (v, v, v, 1)
    links.new(distance.outputs["Value"], ramp.inputs[0])
    glow = nodes.new("ShaderNodeEmission")
    glow.inputs["Color"].default_value = (1, 0.249, 0.032, 1)
    glow.inputs["Strength"].default_value = 118
    clear = nodes.new("ShaderNodeBsdfTransparent")
    fade = nodes.new("ShaderNodeMixShader")
    links.new(ramp.outputs[0], fade.inputs[0])
    links.new(clear.outputs[0], fade.inputs[1])
    links.new(glow.outputs[0], fade.inputs[2])
    links.new(fade.outputs[0], nodes["Material Output"].inputs[0])


def render(width, samples, output, bench, reflection, preview, launch, opening=False):
    position = (1.44, -4.34, 0.966) if bench else (0.05, -5.82, 1.31)
    target = Vector((-2.74, 3.487, 1.32) if bench else (0.05, 0, 0.965))
    bpy.ops.object.camera_add(location=(0, 0, 1.4) if reflection else position)
    camera = bpy.context.object
    if not bench:
        camera.data.clip_end = 1800
    if reflection:
        # Unityの正距円筒図法は中央が+X、左から1/4が+Z（Blenderの+Y）。
        camera.rotation_euler = (math.pi / 2, 0, -math.pi / 2)
        camera.data.type = "PANO"
        camera.data.panorama_type = "EQUIRECTANGULAR"
    else:
        camera.rotation_euler = (
            (target - camera.location).to_track_quat("-Z", "Y").to_euler()
        )
        camera.data.sensor_fit = "VERTICAL"
        camera.data.angle_y = (43 if bench else 38) * DEGREES
        camera.data.dof.use_dof = True
        camera.data.dof.focus_distance = 3.383 if bench else 5.83
        camera.data.dof.aperture_fstop = 0.71 if bench else 1.22
        if launch:
            # 起動画面は中央に等倍表示される。縦向きからの起動にも備えて上下を描き足す。
            # 高さ900ポイントの範囲でゲームと同じ縦画角29.4度になるよう絞り径を保つ。
            half_field = math.tan(14.7 * DEGREES) * 1440 / 900
            camera.data.angle_y = 2 * math.atan(half_field)
            camera.data.dof.aperture_fstop = 1.22 * math.tan(19 * DEGREES) / half_field
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.adaptive_threshold = 0.018 if bench else 0.014
    scene.cycles.max_bounces = 5
    scene.cycles.diffuse_bounces = 2
    scene.cycles.glossy_bounces = 3
    if not bench:
        scene.cycles.volume_bounces = 3
        scene.cycles.volume_step_rate = 1.1
    scene.cycles.sample_clamp_indirect = 5
    scene.render.resolution_x = width
    scene.render.resolution_y = width * 3 // 4 if bench else width * 9 // 16
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.view_settings.exposure = -0.96 if bench else -0.56
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    if launch:
        scene.render.resolution_y = width
    if reflection:
        scene.render.resolution_y = width // 2
        scene.render.image_settings.file_format = "OPEN_EXR"
        scene.render.image_settings.color_mode = "RGB"
        scene.render.image_settings.color_depth = "16"
    if opening:
        # 排気の立体は噴流の範囲なので、船体と同じ黒を被せる前に隠す。
        for obj in scene.objects:
            if obj.type == "LIGHT" or (
                obj.type == "MESH"
                and any(
                    material.node_tree.nodes["Material Output"]
                    .inputs["Volume"]
                    .is_linked
                    for material in obj.data.materials
                )
            ):
                obj.hide_render = True
        mask = bpy.data.materials.new("Opening silhouette")
        nodes, links = mask.node_tree.nodes, mask.node_tree.links
        emission = nodes.new("ShaderNodeEmission")
        emission.inputs["Color"].default_value = (0, 0, 0, 1)
        links.new(emission.outputs[0], nodes["Material Output"].inputs["Surface"])
        bpy.context.view_layer.material_override = mask
        background = scene.world.node_tree.nodes["Background"]
        background.inputs["Color"].default_value = (1, 1, 1, 1)
        background.inputs["Strength"].default_value = 1
        scene.cycles.max_bounces = 0
        scene.cycles.use_adaptive_sampling = False
        scene.cycles.use_denoising = False
        scene.view_settings.view_transform = "Raw"
        scene.view_settings.look = "None"
        scene.view_settings.exposure = 0
        scene.render.dither_intensity = 0
        scene.render.image_settings.color_mode = "BW"
        scene.render.image_settings.color_depth = "8"
    scene.render.filepath = str(output)
    bpy.ops.render.render(write_still=True)
    if preview:
        scene.render.image_settings.file_format = "PNG"
        scene.render.image_settings.color_depth = "8"
        bpy.data.images["Render Result"].save_render(str(preview), scene=scene)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--width", type=int, default=1024)
    parser.add_argument("--samples", type=int, default=8)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--workshop", action="store_true")
    mode.add_argument("--reflection", action="store_true")
    mode.add_argument("--launch", action="store_true")
    mode.add_argument("--opening", action="store_true")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--preview", type=Path)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    if args.reflection and (args.width < 2 or args.width % 2):
        parser.error("--reflection requires a positive even --width")
    if args.preview and not args.reflection:
        parser.error("--preview requires --reflection")
    output = args.output
    if args.launch and not output:
        output = ROOT / "Logs/ArtDirection/Launch.png"
    if args.opening and not output:
        output = ROOT / "Logs/ArtDirection/Opening.png"
    if output is None:
        output = (
            ROOT
            / "Logs/ArtDirection"
            / ("Light/Studio.exr" if args.reflection else "Hangar.png")
        )
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.world = bpy.data.worlds.new("Day")
    orange = finish("Marigold", "EF5209", 0.18, 0.33)
    metal = finish("Gunmetal", "5B626A", 0.62, 0.32)
    charcoal = finish("Charcoal", "30363E", 0.41)
    pale = finish("Ceramic", "D3D8D4", 0.38)
    cream = finish("Paint", "FFF0D6", 0.08)
    rubber = finish("Rubber", "1D1B22")
    black = finish("Pitch", "191E27", 0.22)
    yellow = finish("Warning", "FFB121", 0.16)
    white = finish(
        "Tube",
        "FFB55B" if args.workshop else "FFF3D9",
        glow=1.4 if args.workshop else 6,
    )
    cool = finish("Ion strip", "66F4FF" if args.workshop else "79F5DA", glow=5.2)
    warm = finish("Lamp", "FFAE4A", glow=4)
    deck = finish("Deck", "545360" if args.workshop else "2C4057", 0.56)
    runway = finish("Runway", "848385")
    scuff(deck, 4, 0.01, 0.36)
    scuff(runway, 11, 0.02, 0.41)
    scuff(orange, 18, 0.005, 0.23)
    floor()
    light_stage(args.workshop, args.reflection)
    if args.workshop:
        outside(True)
        architecture()
    else:
        scuff(pale, 28, 0.0018, 0.13)
        flight_bay(args.opening)
        flight_architecture()
    if args.reflection:
        reflection_back_wall()
    if args.workshop:
        workshop()
    render(
        args.width,
        args.samples,
        output,
        args.workshop,
        args.reflection,
        args.preview,
        args.launch,
        args.opening,
    )
