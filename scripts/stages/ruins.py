"""森に残る観測所と、谷を越える連絡橋。"""

import math
from pathlib import Path
from random import Random

import bpy
from land import (
    box,
    hills,
    label_object,
    leaves,
    link,
    meadow,
    mesh,
    point,
    rock,
    surface,
    tree,
    vista,
    wire,
)
from mathutils import Vector
from render_hangar import lit


def redwood(pal, rng, base, height, width):
    base = Vector(base)
    count = 72
    base_scale = min(1, height / 12)
    rings = (
        (-0.5, 1.52),
        (0.17 * base_scale, 1.34),
        (0.43 * base_scale, 1.23),
        (0.92 * base_scale, 1.12),
        (1.7 * base_scale, 1.03),
        (3 * base_scale, 0.98),
        (4.5 * base_scale, 0.93),
        (height * 0.42, 0.71),
        (height * 0.64, 0.54),
        (height * 0.84, 0.34),
        (height, 0.03),
    )
    ribs = [rng.uniform(0.86, 1.21) for _ in range(count)]
    vertices = []
    faces = []
    lean = rng.uniform(-0.07, 0.07)
    for level, (z, radius) in enumerate(rings):
        for i, rib in enumerate(ribs):
            theta = math.tau * i / count + 0.06 * math.sin(z * 0.21)
            flare = 1 + 0.24 * math.sin(theta * 7) ** 4 * math.exp(-max(0, z) * 0.46)
            r = width * radius * rib * flare
            vertices.append(
                base + Vector((r * math.cos(theta) + z * lean, r * math.sin(theta), z))
            )
            if level:
                lower = (level - 1) * count + i
                following = (level - 1) * count + (i + 1) % count
                faces.append((lower, following, following + count, lower + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    trunk = mesh("Fluted redwood bark", pal.bark, vertices, faces, True)
    trunk.data.materials.append(pal.moss)
    patch = rng.uniform(0, math.tau)
    for polygon in trunk.data.polygons[: count * 5]:
        ring, rib = divmod(polygon.index, count)
        theta = math.tau * rib / count
        coverage = math.sin(theta * 2 + patch) + 0.35 * math.sin(theta * 13 + patch)
        if coverage > (0.12 + ring * 0.34):
            polygon.material_index = 1
    if base.length < 33 and width > 1.36:
        front = math.atan2(-base.y, -base.x)
        foliage = []
        ivy_faces = []
        for offset in (-0.47, 0.31):
            nodes = []
            side = front + offset
            outward = Vector((math.cos(side), math.sin(side), 0))
            cross = Vector((-outward.y, outward.x, 0))
            for i in range(8):
                rib = round(count * (side + i * 0.046) / math.tau) % count
                nodes.append(vertices[i * count + rib] + outward * 0.095)
            wire(pal.olive, nodes, 0.032)
            for i in range(1, len(nodes)):
                for j in range(5):
                    origin = nodes[i - 1].lerp(nodes[i], (j + 0.4) / 5)
                    tip = (
                        origin
                        + cross * ((-1) ** j * (0.22 + i * 0.012))
                        + Vector((0, 0, -0.18))
                    )
                    k = len(foliage)
                    leaf = tip - origin
                    foliage.extend(
                        (
                            origin,
                            origin + leaf * 0.58 + Vector((0, 0, 0.089)),
                            tip,
                            origin
                            + leaf * 0.62
                            - Vector((0, 0, 0.094))
                            + outward * 0.04,
                        )
                    )
                    ivy_faces.append((k, k + 1, k + 2, k + 3))
        mesh("Ivy climbing the living bark", pal.olive, foliage, ivy_faces, True)
    for i in range(7):
        theta = i * 360 / 7 + rng.uniform(-18, 18)
        root = base + point(theta, width * rng.uniform(2, 3.4), -0.38)
        shoulder = base + point(theta, width * 0.55, rng.uniform(0.6, 1.5))
        elbow = shoulder.lerp(root, 0.45) + Vector((0, 0, 0.25))
        link(pal.bark, shoulder, elbow, width * 0.32, 0.57)
        link(pal.bark, elbow, root, width * 0.19, 0.06)
    for i in range(16):
        ratio = 0.29 + i * 0.043
        theta = i * 137.5 + rng.uniform(-24, 24)
        origin = base + Vector((height * ratio * lean, 0, height * ratio))
        length = height * rng.uniform(0.18, 0.29) * (1.13 - ratio)
        elbow = origin + point(theta, length * 0.57, -length * 0.19)
        tip = origin + point(theta + 7, length, length * 0.075)
        link(pal.bark, origin, elbow, width * 0.3 * (1 - ratio), 0.42, 9)
        link(pal.bark, elbow, tip, width * 0.125 * (1 - ratio), 0.12, 8)
        for j in range(4):
            center = tip.lerp(elbow, j * 0.21) + point(
                theta + (-1) ** j * 66, length * 0.19, 0.14
            )
            material = rng.choice((pal.forest, pal.forest, pal.olive, pal.gold))
            cluster = label_object(
                "Redwood needles", leaves(material, rng.randrange(6)), center
            )
            spread = length * rng.uniform(0.32, 0.54)
            cluster.scale = (spread * 1.5, spread * 0.91, spread * 0.43)
            cluster.rotation_euler.z = math.radians(-theta + 90)
    for ratio, spread in ((0.89, 0.082), (0.95, 0.061), (0.997, 0.041)):
        crown = base + Vector(
            (height * ratio * lean, rng.uniform(-0.25, 0.25), height * ratio)
        )
        cluster = label_object(
            "Redwood crown", leaves(pal.forest, rng.randrange(6)), crown
        )
        cluster.scale = (
            height * spread,
            height * spread * 0.85,
            height * spread * 0.86,
        )


def ivy(pal, rng, ledges):
    vertices = []
    faces = []
    for x, y, z, length in ledges:
        phase = rng.uniform(0, math.tau)
        stem = []
        for step in range(8):
            fraction = step / 7
            stem.append(
                (
                    x + 0.22 * math.sin(phase + fraction * 7) * fraction,
                    y - 0.13,
                    z - length * fraction,
                )
            )
        wire(pal.bark, stem, 0.028)
        for i in range(24):
            fraction = i / 24
            center = Vector(
                (
                    x + 0.22 * math.sin(phase + fraction * 7) * fraction,
                    y - 0.16,
                    z - length * fraction,
                )
            )
            spread = rng.uniform(0.1, 0.27) * (1 - 0.62 * fraction)
            direction = Vector(
                ((-1) ** i * spread, rng.uniform(-0.21, 0.08), -spread * 0.49)
            )
            cross = Vector((direction.z * 0.46, 0.045, -direction.x * 0.58))
            k = len(vertices)
            vertices.extend(
                (
                    center,
                    center + direction * 0.55 + cross,
                    center + direction,
                    center + direction * 0.55 - cross,
                    center + direction * 0.53 + Vector((0, -0.06, 0)),
                )
            )
            faces.extend((k + j, k + (j + 1) % 4, k + 4) for j in range(4))
    mesh("Ivy over the eaves", pal.olive, vertices, faces, True)


def ferns(pal, rng, bases):
    vertices = []
    faces = []
    for x, y, z, size in bases:
        base = Vector((x, y, z))
        for frond in range(7):
            heading = frond * 137.5 + rng.uniform(-22, 22)
            length = size * rng.uniform(0.66, 1.18)
            for j in range(1, 11):
                t = j / 11
                start = base + point(
                    heading, length * t, length * (1.65 * t - 1.36 * t * t)
                )
                tip = start + point(heading, length * 0.12, length * (0.15 - 0.21 * t))
                spread = length * 0.23 * math.sin(math.pi * t) ** 0.65
                for sign in (-1, 1):
                    side = start + point(heading + sign * 71, spread, spread * 0.13)
                    k = len(vertices)
                    vertices.extend(
                        (
                            start,
                            side,
                            tip + point(heading + sign * 85, spread * 0.65),
                            tip,
                        )
                    )
                    faces.append((k, k + 1, k + 2, k + 3))
    mesh("Fern banks", pal.olive, vertices, faces, True)


def observatory(pal, rng, concrete, blue, brass):
    x, y = -10.8, 37
    link(concrete, (x, y, -1), (x, y, 7.5), 3.75, 0.93, 18)
    link(pal.slate, (x, y, 6.85), (x, y, 7.68), 3.91, 1, 24)
    link(brass, (x, y, 7.61), (x, y, 7.78), 3.99, 1, 24)
    link(pal.slate, (x, y, 1.32), (x, y, 1.57), 3.83, 0.99, 18)
    link(concrete, (x, y, 2.74), (x, y, 2.93), 3.76, 0.99, 18)
    link(concrete, (x, y, 6.2), (x, y, 6.4), 3.68, 0.99, 18)
    for i in range(18):
        p = point(i * 20, 3.66)
        link(
            pal.tin,
            (x + p.x, y + p.y, 0.28),
            (x + p.x * 0.956, y + p.y * 0.956, 6.82),
            0.19,
            1,
            6,
        )
        if i % 3 == 1:
            box(
                "Tower inset window",
                blue,
                (x + p.x, y + p.y, 4.53),
                (0.94, 0.24, 2.7),
                i * 20,
                0.089,
            )

    vertices = []
    faces = []
    rings = ((0, 1), (0.25, 0.98), (0.5, 0.87), (0.72, 0.69), (0.9, 0.46), (1, 0.14))
    count = 20
    for row, (height, radius) in enumerate(rings):
        for j in range(count):
            theta = math.tau * (j + 0.5 * (row % 2)) / count
            vertices.append(
                (
                    x + 3.52 * radius * math.cos(theta),
                    y + 3.52 * radius * math.sin(theta),
                    7.77 + 3.54 * height,
                )
            )
            if row:
                low = (row - 1) * count + j
                following = (row - 1) * count + (j + 1) % count
                high = row * count + j
                next_high = row * count + (j + 1) % count
                if row % 2:
                    faces.extend(((low, following, high), (high, following, next_high)))
                else:
                    faces.extend(((low, next_high, high), (low, following, next_high)))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))
    dome = mesh("Segmented observatory dome", concrete, vertices, faces)
    dome.data.materials.append(blue)
    dome.data.materials.append(brass)
    for polygon in dome.data.polygons:
        if 32 <= polygon.index <= 175 and 27 <= polygon.index % 40 <= 31:
            polygon.material_index = 1
        elif polygon.index in (14, 115, 123, 187):
            polygon.material_index = 2
    edges = set()
    for face in faces[:-1]:
        for i, j in zip(face, face[1:] + face[:1]):
            edges.add(tuple(sorted((i, j))))
    for i, j in sorted(edges):
        link(pal.tin, vertices[i], vertices[j], 0.032, 1, 6)
    ivy(
        pal,
        rng,
        [
            (
                x + i * 0.48,
                y - math.sqrt(3.9**2 - (i * 0.48) ** 2),
                7.46,
                rng.uniform(0.9, 3.9),
            )
            for i in (-7, -6, -2, -1, 0, 1, 5, 6)
        ],
    )


def receiver(pal, concrete, blue, brass):
    x, y = 11.8, 45
    link(concrete, (x, y, -1), (x, y, 7.05), 2.72, 0.86, 16)
    for i in range(10):
        d = point(i * 36, 2.6)
        link(
            blue,
            (x + d.x, y + d.y, 0.58),
            (x + d.x * 0.92, y + d.y * 0.92, 6.6),
            0.18,
            0.8,
            8,
        )
    link(pal.slate, (x, y, 6.71), (x, y, 7.46), 3.0, 0.95, 18)
    link(brass, (x, y, 7.39), (x, y, 7.54), 2.99, 1, 18)
    link(pal.tin, (x, y, 7.52), (x, y, 9.72), 0.66, 0.7, 14)
    center = Vector((x, y, 9.61))
    across = Vector((0.94, 0.34, 0))
    up = Vector((-0.25, 0.69, 0.68)).normalized()
    axis = across.cross(up)
    radius = 3.3
    sides = 36
    rings = 7
    vertices = [center]
    faces = []
    for row in range(1, rings + 1):
        frac = row / rings
        for i in range(sides):
            theta = i * math.tau / sides
            vertices.append(
                center
                + radius * frac * (across * math.cos(theta) + up * math.sin(theta))
                + axis * 1.19 * frac**2
            )
            current = 1 + (row - 1) * sides + i
            following = 1 + (row - 1) * sides + (i + 1) % sides
            faces.append(
                (0, current, following)
                if row == 1
                else (current - sides, current, following, following - sides)
            )
    mesh("Parabolic radio receiver", concrete, vertices, faces, True)
    for i in range(0, sides, 3):
        wire(
            pal.tin,
            [center] + [vertices[1 + row * sides + i] for row in range(rings)],
            0.042,
        )
    for i in range(sides):
        last = 1 + (rings - 1) * sides
        link(brass, vertices[last + i], vertices[last + (i + 1) % sides], 0.067, 1, 8)
    focus = center + axis * 2.38
    for i in (0, 12, 24):
        link(pal.tin, vertices[1 + (rings - 2) * sides + i], focus, 0.063, 1, 8)
    link(brass, focus - axis * 0.42, focus + axis * 0.19, 0.22, 0.57, 10)


def bridge(pal, rng, concrete, blue, brass):
    y = 55
    for x, near in ((-10.8, 39.5), (11.8, 46.5)):
        span = y - near
        midpoint = (near + y) / 2
        box(
            "Tower gallery deck",
            concrete,
            (x, midpoint, 4.76),
            (2.65, span, 0.73),
            bevel=0.13,
        )
        box(
            "Tower gallery roof",
            concrete,
            (x, midpoint, 7.29),
            (2.82, span, 0.43),
            bevel=0.12,
        )
        box(
            "Tower gallery windows",
            blue,
            (x, midpoint, 6.1),
            (2.52, span, 2.07),
            bevel=0.055,
        )
        for sign in (-1, 1):
            for fraction in (0.17, 0.39, 0.63, 0.83):
                box(
                    "Gallery window frame",
                    pal.tin,
                    (x + sign * 1.28, near + span * fraction, 6.1),
                    (0.13, 0.14, 2.17),
                )
    box("Bridge deck", concrete, (0, y, 4.77), (33, 2.6, 0.7), bevel=0.12)
    box("Bridge roof", concrete, (0, y, 7.28), (33.5, 2.89, 0.39), bevel=0.14)
    for x in (-12.2, -7.3, 6.8, 11.5):
        box("Bridge pier", concrete, (x, y, 1.92), (1.12, 2.81, 5.75), bevel=0.11)
        for side in (-1, 1):
            link(pal.tin, (x, y, 3.25), (x + side * 1.62, y, 4.58), 0.32, 0.74, 6)
    for i in range(-9, 10):
        x = i * 1.75
        for side in (-1, 1):
            box("Bridge mullion", blue, (x, y + side * 1.22, 6.13), (0.13, 0.15, 1.99))
        if i in (-9, -8, -4, -3, 3, 4, 8):
            box(
                "Weathered bridge panel",
                blue,
                (x + 0.68, y - 1.19, 6.16),
                (1.38, 0.05, 1.92),
            )
    for z in (5.22, 6.11, 7.05):
        box("Bridge continuous rail", brass, (0, y - 1.28, z), (32.9, 0.11, 0.11))
    for i in (-8, -6, -4, -1, 1, 3, 6, 8):
        x = i * 1.75
        link(pal.tin, (x, y - 1.22, 5.25), (x + 0.78, y - 1.22, 6.04), 0.042, 1, 6)
        box(
            "Fastener joining a bridge panel",
            concrete,
            (x, y - 1.33, 5.2),
            (0.24, 0.16, 0.19),
            bevel=0.025,
        )
    for x in (-9.6, -3.5, 3.5, 9.6):
        box(
            "Lamp recess under the bridge",
            blue,
            (x, y - 1.1, 4.4),
            (0.84, 0.28, 0.33),
            bevel=0.069,
        )
        box(
            "Warm bridge lamp",
            pal.lamp,
            (x, y - 1.23, 4.4),
            (0.52, 0.08, 0.088),
            bevel=0.031,
        )
    for x in (-9.3, -2.5, 4.3, 9.4):
        wire(
            blue,
            [
                (x - 1.1, y - 1.22, 4.52),
                (x, y - 1.38, 4.26),
                (x + 1.45, y - 1.22, 4.51),
            ],
            0.046,
        )
    for x in (-12.2, -7.3, 6.8, 11.5):
        box(
            "Bracket footing",
            concrete,
            (x, y - 0.02, 0.25),
            (1.69, 3.23, 0.61),
            bevel=0.12,
        )
        box(
            "Bridge pier head",
            concrete,
            (x, y - 0.02, 4.38),
            (2.48, 3.02, 0.49),
            bevel=0.1,
        )
        box(
            "Pier inspection cover",
            blue,
            (x, y - 1.45, 1.72),
            (0.55, 0.11, 0.87),
            bevel=0.04,
        )
    ivy(
        pal,
        rng,
        [
            (rng.uniform(-16, 16), y - 1.5, 7.45, rng.uniform(0.72, 4.1))
            for _ in range(64)
        ],
    )


def quarters(pal, rng, concrete, blue, brass):
    for index in range(5):
        y = 27 + index * 3.75
        x = -21 - index * 0.8
        box("Workshop footwall", concrete, (x, y, 0.32), (8.9, 3.82, 0.83), bevel=0.17)
        box("Gallery canopy", concrete, (x, y, 3.85), (10, 3.88, 0.63), bevel=0.18)
        box("Workshop glazing", blue, (x - 0.34, y, 2.29), (8.6, 3.8, 2.67), bevel=0.1)
        box(
            "Workshop column",
            concrete,
            (x + 4.43, y - 1.77, 1.86),
            (0.64, 0.55, 3.75),
            bevel=0.089,
        )
        box("Window sill", brass, (x + 4.34, y, 1.41), (0.25, 3.65, 0.22))
        box("Shutter", pal.tin, (x + 4.02, y + 0.79, 2.23), (0.31, 0.8, 2.53))
        box(
            "Warm doorway lamp",
            pal.lamp,
            (x + 4.22, y - 1.07, 3.25),
            (0.15, 0.33, 0.13),
        )
        ivy(
            pal,
            rng,
            [
                (x + 4.86, y - 0.6, 4.03, rng.uniform(0.9, 2.66)),
                (x + 4.96, y - 0.4, 4.07, rng.uniform(0.4, 3.36)),
            ],
        )
    for x, y, z in (
        (-15.7, 32, 0.61),
        (-16.3, 33, 0.4),
        (12.2, 25, 0.39),
        (14, 26, 0.39),
        (-2, -25, 0.44),
    ):
        box("Survey supply case", brass, (x, y, z), (0.94, 0.78, 0.88), bevel=0.087)
        box("Case lid", concrete, (x, y, z + 0.4), (1.02, 0.81, 0.18), bevel=0.037)
        box("Case latch", blue, (x, y - 0.41, z + 0.23), (0.17, 0.06, 0.15))
    x, y = -14.1, 32.5
    for theta in (0, 120, 240):
        foot = point(theta, 0.72)
        link(pal.tin, (x + foot.x, y + foot.y, 0.11), (x, y, 1.43), 0.051, 0.81, 8)
    box("Tripod survey camera", brass, (x, y, 1.51), (0.6, 0.45, 0.37), bevel=0.077)
    link(blue, (x, y - 0.58, 1.51), (x, y - 0.16, 1.51), 0.154, 0.87, 14)
    link(pal.glass, (x, y - 0.605, 1.51), (x, y - 0.564, 1.51), 0.114, 1, 14)


def outposts(pal, rng, concrete, blue, brass):
    # 受信塔の反対側には、谷の気象を記録した小さな観測所が残る。
    base = Vector((37.5, 7.6, -0.25))
    top = base + Vector((0, 0, 7.8))
    feet = [base + point(theta, 2.32) for theta in (0, 120, 240)]
    joints = [top + point(theta, 0.42) for theta in (0, 120, 240)]
    for foot, joint in zip(feet, joints):
        pad = foot + Vector((0, 0, 0.27))
        box("Survey mast footing", concrete, pad, (1.17, 1.16, 0.7), bevel=0.11)
        link(blue, pad, joint, 0.135, 0.73, 8)
    for level in (0.23, 0.48, 0.71, 0.93):
        for j in range(3):
            following = (j + 1) % 3
            start = feet[j].lerp(joints[j], level)
            end = feet[following].lerp(joints[following], level)
            link(pal.tin, start, end, 0.078, 1, 8)
            if level < 0.8:
                link(
                    brass,
                    start,
                    feet[following].lerp(joints[following], level + 0.2),
                    0.075,
                    0.93,
                    8,
                )
    link(pal.tin, top - Vector((0, 0, 0.8)), top + Vector((0, 0, 0.5)), 0.14, 0.8, 10)
    for theta in (0, 120, 240):
        arm = top + point(theta, 1.12, 0.48)
        link(brass, top + Vector((0, 0, 0.48)), arm, 0.068, 1, 8)
        link(blue, arm, arm + Vector((0, 0, 0.3)), 0.27, 0.92, 9)
    shelter = base + Vector((1.8, -5.4, 1.25))
    box("Weather station cabinet", concrete, shelter, (1.85, 3.63, 2.55), bevel=0.12)
    box(
        "Insulated cabinet roof",
        brass,
        shelter + Vector((0, 0, 1.29)),
        (2.27, 3.96, 0.38),
        bevel=0.1,
    )
    for y in (-1.03, -0.36, 0.31, 0.98):
        box(
            "Cabinet louver",
            blue,
            shelter + Vector((-0.94, y, 0.28)),
            (0.14, 0.49, 0.48),
            bevel=0.028,
        )
    ivy(
        pal,
        rng,
        [
            (shelter.x + x, shelter.y - 1.83, 2.83, rng.uniform(0.49, 1.87))
            for x in (-0.83, -0.59, -0.42, 0.14, 0.28, 0.48)
        ],
    )
    for i in range(13):
        y = -18 + i * 2.69
        x = -30 + math.sin(i * 0.54) * 1.95
        z = rng.uniform(0.3, 1.0)
        scale = rng.uniform(0.87, 1.52)
        rock(pal.stone, (x, y, z), (scale * 2.1, scale * 1.75, scale * 1.72))
        if i % 3 != 2:
            rock(
                pal.moss,
                (x + scale * 0.31, y, z + scale * 1.13),
                (scale * 1.59, scale * 1.24, scale * 0.68),
            )
    for i in range(9):
        box(
            "Disused hillside stair",
            concrete,
            (-24.6 - i * 0.47, -12, i * 0.17 - 0.17),
            (0.66, 2.9, 0.47 + i * 0.13),
            bevel=0.095,
        )


def escarpment(pal, rng):
    strata = (pal.sandstone, pal.stone, pal.sandstone, pal.stone, pal.moss)
    lengths = (1.8, 1.15, 1.55, 0.74, 0.6)
    heights = (0, 1.8, 2.95, 4.5, 5.24)
    for layer, (material, thickness, elevation) in enumerate(
        zip(strata, lengths, heights)
    ):
        vertices = []
        faces = []
        for i in range(24):
            y = 22 + i * 2
            bend = math.sin(i * 0.48) * 1.8 + math.sin(i * 0.9) * 0.82
            x = -24.4 - i * 0.39 + max(0, i - 10) * 0.53 + bend - layer * 0.92
            z = elevation + max(0, y - 25) * 0.19 + math.sin(i * 0.39) * 0.94
            for u, v in ((0, 0), (0.24, 0.63), (-0.23, 1), (-5.6, 1)):
                vertices.append(
                    (
                        x + u + rng.uniform(-0.18, 0.18),
                        y + rng.uniform(-0.27, 0.27),
                        z + v * thickness,
                    )
                )
            if i:
                for j in range(3):
                    first = (i - 1) * 4 + j
                    faces.append((first, first + 4, first + 5, first + 1))
        mesh("Exposed weathered cliff bed", material, vertices, faces)
    for i in range(35):
        y = rng.uniform(24, 61)
        x = -23 - (y - 22) * 0.36 + rng.uniform(-2.4, 1.5)
        scale = rng.uniform(0.43, 1.6)
        rock(
            pal.stone,
            (x, y, rng.uniform(0.2, 1.9)),
            (scale, scale * 1.29, scale * 0.73),
        )


def tussocks(pal, rng):
    for material, count in ((pal.olive, 590), (pal.forest, 330), (pal.gold, 121)):
        vertices = []
        faces = []
        for _ in range(count):
            heading = rng.uniform(-180, 180)
            distance = rng.uniform(18.2, 57)
            if abs(heading) < 16:
                distance += 13
            base = point(heading, distance, -0.31)
            size = rng.uniform(0.52, 1.14)
            for i in range(14):
                theta = rng.uniform(0, 360)
                lean = point(theta, rng.uniform(0.18, 0.38) * size)
                origin = base + point(theta, rng.uniform(0.06, 0.32))
                height = rng.uniform(0.39, 0.82) * size
                width = point(theta + 90, rng.uniform(0.018, 0.057) * size)
                tip = origin + lean + Vector((0, 0, height))
                bend = origin + lean * 0.23 + Vector((0, 0, height * 0.64))
                first = len(vertices)
                vertices.extend(
                    (
                        origin - width * 0.5,
                        origin + width * 0.5,
                        bend - width,
                        bend + width,
                        tip,
                    )
                )
                faces.extend(
                    (
                        (first, first + 1, first + 3, first + 2),
                        (first + 2, first + 3, first + 4),
                    )
                )
        mesh("Forest grasses and dry seed stems", material, vertices, faces)


def build(pal):
    rng = Random(493)
    ground = surface("Needles over loam", "263520", "566441", 0.83, 0.068)
    concrete = surface("Weathered limestone concrete", "5F5B4B", "B6AF99", 1.13, 0.061)
    nodes = concrete.node_tree.nodes
    links = concrete.node_tree.links
    streak = nodes.new("ShaderNodeVectorMath")
    streak.operation = "MULTIPLY"
    streak.inputs[1].default_value = (1.65, 1.65, 0.32)
    links.new(nodes["Texture Coordinate"].outputs["Object"], streak.inputs[0])
    links.new(streak.outputs["Vector"], nodes["Noise Texture"].inputs["Vector"])
    blue = surface("Worn indigo panels", "263B44", "4E616B", 2.4, 0.011, 0.51)
    brass = surface("Aged mustard enamel", "645033", "B79B5C", 2.1, 0.027, 0.52)
    mountain = surface("Rocky mountain ridge", "4A585B", "737D78", 0.22, 0.34)
    meadow(ground, 162, 0.73, 41)
    hills(pal.forest, 75, 44, 8, -2, 42)
    hills(pal.forest, 105, 70, 21, -7, 74)
    hills(mountain, 153, 112, 53, -8, 85)
    hills(mountain, 245, 171, 93, -21, 112)
    art = Path(__file__).resolve().parent / "art/Ruins.png"
    vista(art, 1.8, 23, 14.4, 0.048, 113, 0.88)
    panel = bpy.data.materials["Vista"]
    nodes, links = panel.node_tree.nodes, panel.node_tree.links
    crop = nodes.new("ShaderNodeVectorMath")
    crop.operation = "MULTIPLY_ADD"
    crop.inputs[1].default_value = (0.178, 0.287, 1)
    crop.inputs[2].default_value = (0.566, 0.557, 0)
    links.new(nodes["Texture Coordinate"].outputs["UV"], crop.inputs[0])
    links.new(crop.outputs["Vector"], nodes["Image Texture"].inputs["Vector"])
    lit(
        "Sunlight through the east canopy",
        (19, 50, 23),
        (11, 33, 2),
        9000,
        (18, 18),
        (1, 0.78, 0.49),
    )
    observatory(pal, rng, concrete, blue, brass)
    receiver(pal, concrete, blue, brass)
    bridge(pal, rng, concrete, blue, brass)
    quarters(pal, rng, concrete, blue, brass)
    escarpment(pal, rng)
    outposts(pal, rng, concrete, blue, brass)

    for x, y, height, width in (
        (-14.3, 22, 24, 1.55),
        (14.8, 24, 23, 1.72),
        (-26, 47, 31, 1.8),
        (21, 38, 27, 1.42),
        (23, 46, 26, 1.24),
        (-23, 61, 34, 2.28),
        (32, 61, 38, 2.38),
        (21, 81, 29, 1.71),
        (-20, 81, 34, 1.39),
    ):
        redwood(pal, rng, (x, y, -0.4), height, width)
    for i in range(12):
        x = -22 + i * 4 + rng.uniform(-1.8, 1.8)
        redwood(
            pal,
            rng,
            (x, rng.uniform(90, 125), -0.7),
            rng.uniform(8, 16),
            rng.uniform(0.36, 0.66),
        )
    for row in range(3):
        for i in range(15 + row * 7):
            angle = (i + 0.19 * row) * 360 / (15 + row * 7) + rng.uniform(-6, 6)
            direction = (angle + 180) % 360 - 180
            if abs(direction) < (44, 27, 15)[row]:
                continue
            radius = rng.uniform(23, 35) + row * 19
            redwood(
                pal,
                rng,
                point(angle, radius, -0.45),
                rng.uniform(18, 31),
                rng.uniform(0.64, 1.52),
            )
    for angle, distance, height in (
        (-166, 37, 7.1),
        (-146, 54, 9.5),
        (-137, 28, 6.2),
        (-116, 47, 9.4),
        (-92, 61, 11.3),
        (-76, 35, 7.8),
        (-51, 68, 11.5),
        (-39, 46, 8.9),
        (39, 69, 10.7),
        (53, 41, 8.3),
        (67, 57, 10.9),
        (113, 47, 8.6),
        (132, 31, 6.3),
        (159, 53, 10.4),
        (177, 68, 11.1),
    ):
        tree(
            pal,
            point(angle, distance, -0.25),
            height,
            pal.olive if distance < 50 else pal.forest,
        )

    # 南の保守道に、使われなくなった資材置き場が残る。
    for i in range(9):
        theta = 151 + i * 7
        base = point(theta, 34 + rng.uniform(-3, 1))
        link(
            concrete,
            base - Vector((0, 0, 0.3)),
            base + Vector((0, 0, rng.uniform(0.5, 1.25))),
            0.36,
            0.91,
            8,
        )
        rock(pal.moss, base, (0.94, 0.65, 0.48))
    for i in range(8):
        p = point(166 + i * 3, 39)
        box(
            "Service yard wall",
            concrete,
            (p.x, p.y, 1.11),
            (2.9, 0.67, 2.61),
            angle=-14 + i * 3,
            bevel=0.12,
        )
    bases = []
    for _ in range(370):
        angle = rng.uniform(-180, 180)
        distance = rng.uniform(19, 83)
        if abs(angle) < 15 and distance < 48:
            distance += 33
        pos = point(angle, distance, -0.19)
        size = rng.uniform(0.28, 1.06)
        bases.append((*pos, size))
        if rng.random() < 0.57:
            scale = rng.uniform(0.22, 1.2)
            rock(pal.stone, pos, (scale * 1.33, scale, scale * 0.74))
            if rng.random() < 0.48:
                rock(
                    pal.moss,
                    pos + Vector((0, 0, scale * 0.53)),
                    (scale * 0.94, scale * 0.78, scale * 0.25),
                )
    for x, y in ((-14.1, 22), (14.8, 24), (-13.8, 36), (-16, 29), (14, 45), (9.5, 57)):
        for _ in range(6):
            shift = point(rng.uniform(0, 360), rng.uniform(1.7, 4))
            canopy = label_object(
                "Low bracken",
                leaves(pal.olive, rng.randrange(5)),
                (x + shift.x, y + shift.y, 0.32),
            )
            breadth = rng.uniform(0.35, 1.04)
            canopy.scale = (breadth * 1.24, breadth, breadth * 0.41)
        for _ in range(28):
            shift = point(rng.uniform(0, 360), rng.uniform(0.7, 4.7))
            scale = rng.uniform(0.39, 0.9)
            pos = Vector((x + shift.x, y + shift.y, -0.15))
            bases.append((*pos, scale))
            if rng.random() < 0.42:
                stone = rock(pal.moss, pos, (scale * 1.45, scale * 0.91, scale * 0.65))
                stone.location.z += 0.15
    ferns(pal, rng, bases)
    tussocks(pal, rng)
