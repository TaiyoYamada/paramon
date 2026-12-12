"""雲海から突き出す飛行都市。"""

import math
from random import Random

from atmosphere import aerial, clouds, hull, material, ring, sky
from land import box, link, mesh, point
from mathutils import Vector


def tower(origin, height, radius, orientation, assets, rng, detail=False):
    dark, ivory, fins, gold, lit = assets
    levels = [
        (-36, radius * 1.1, 0, 0),
        (height * 0.16, radius, 0, 0),
        (height * 0.55, radius * 0.85, radius * 0.12, 0.034),
        (height * 0.9, radius * 0.59, radius * 0.31, 0.13),
        (height, radius * 0.32, radius * 0.49, 0.16),
    ]
    hull("Reflective tapered curtain wall", dark, origin, levels, 8, orientation, 0.77)
    for j in range(8):
        theta = orientation + j * math.tau / 8
        rib = []
        for z, rad, shift, twist in levels:
            offset = Vector(
                (
                    shift + rad * math.cos(theta + twist),
                    rad * math.sin(theta + twist) * 0.77,
                    z,
                )
            )
            rib.append(origin + offset)
        for a, b in zip(rib, rib[1:]):
            link(
                ivory if j % 2 == 0 else fins,
                a,
                b,
                radius * (0.066 if j % 2 == 0 else 0.038),
                0.86,
                6,
            )
    if detail:
        for (za, ra, xa, ta), (zb, rb, xb, tb) in zip(levels, levels[1:]):
            floors = math.ceil((zb - za) / 1.28)
            for floor in range(1, floors):
                if za < 0 and floor < floors // 2:
                    continue
                t = floor / floors
                z = za + (zb - za) * t
                r = ra + (rb - ra) * t
                x = xa + (xb - xa) * t
                twist = ta + (tb - ta) * t
                line = gold if floor % 11 == 0 else fins
                hull(
                    "Recessed floor transom",
                    line,
                    origin,
                    [(z, r * 1.014, x, twist), (z + 0.11, r * 1.014, x, twist)],
                    8,
                    orientation,
                    0.77,
                )
                for side in range(8):
                    if rng.random() > 0.3:
                        continue
                    theta = orientation + (side + 0.5) * math.tau / 8 + twist
                    pos = origin + Vector(
                        (
                            x + r * 0.927 * math.cos(theta),
                            r * 0.714 * math.sin(theta),
                            z + 0.48,
                        )
                    )
                    box(
                        "Warm interior",
                        lit,
                        pos,
                        (r * 0.28, 0.14, 0.39),
                        -math.degrees(theta) + 90,
                        0.01,
                    )
    link(
        ivory,
        origin + Vector((radius * 0.49, 0, height - 0.8)),
        origin + Vector((radius * 0.72, 0, height * 1.15 + 4)),
        radius * 0.078,
        0.14,
        8,
    )
    link(
        lit,
        origin + Vector((radius * 0.71, 0, height * 1.15 + 3)),
        origin + Vector((radius * 0.72, 0, height * 1.15 + 4)),
        radius * 0.035,
        0.66,
        8,
    )


def transit_ring(center, radius, assets):
    dark, ivory, fins, gold, lit = assets
    axis = Vector((0.27, 0.88, -0.42))
    ring(
        "Main annular structure",
        dark,
        center,
        axis,
        radius,
        ((-1.2, -0.7), (1.5, -0.7), (1.7, 0.5), (-1.1, 0.62)),
    )
    ring(
        "Outer silver rim",
        ivory,
        center,
        axis,
        radius + 1.14,
        ((-0.34, -0.88), (0.52, -0.71), (0.46, 0.82), (-0.4, 0.82)),
    )
    ring(
        "Inner copper conduit",
        gold,
        center,
        axis,
        radius - 1.29,
        ((-0.17, -0.74), (0.18, -0.93), (0.21, -0.59), (-0.19, -0.5)),
    )
    for i in range(28):
        start = i * math.tau / 28
        ring(
            "Overlapping heat shield",
            fins if i % 3 else ivory,
            center,
            axis,
            radius,
            ((-0.88, -0.71), (0.9, -0.71), (0.77, -1.13), (-0.69, -1.06)),
            start,
            0.156,
            6,
        )
        ring(
            "Signal inset",
            lit,
            center,
            axis,
            radius - 0.74,
            ((-0.06, -1.13), (0.05, -1.13), (0.05, -1.21), (-0.06, -1.21)),
            start + 0.015,
            0.047,
            4,
        )


def railway(assets):
    glass, porcelain, alloy, bronze, lights = assets

    def route(t):
        return Vector(
            (
                -210 + 455 * t,
                145 + 180 * (t - 0.41) ** 2,
                4 + 21 * t + 4.9 * math.sin(t * math.tau - 0.65),
            )
        )

    section = (
        (-3.1, 0.0),
        (-2.7, 0.55),
        (2.7, 0.55),
        (3.1, 0.0),
        (2.38, -0.32),
        (1.38, -1.2),
        (-1.38, -1.2),
        (-2.38, -0.32),
    )
    vertices = []
    faces = []
    columns = len(section)
    for i in range(97):
        t = i / 96
        center = route(t)
        side = (route(t + 0.001) - center).normalized().cross(Vector((0, 0, 1)))
        for lateral, height in section:
            vertices.append(center + side * lateral + Vector((0, 0, height)))
        if i:
            offset = (i - 1) * columns
            for j in range(columns):
                nxt = (j + 1) % columns
                faces.append(
                    (
                        offset + j,
                        offset + nxt,
                        offset + nxt + columns,
                        offset + j + columns,
                    )
                )
    mesh("Aerodynamic viaduct cross section", porcelain, vertices, faces)
    for i in range(96):
        t = i / 96
        a = route(t)
        b = route(t + 1 / 96)
        side = (b - a).normalized().cross(Vector((0, 0, 1)))
        for shift, rail in ((-2.7, alloy), (2.7, alloy), (-1.3, bronze), (1.3, bronze)):
            offset = side * shift + Vector((0, 0, 0.57))
            link(rail, a + offset, b + offset, 0.12, 1, 5)
        if i % 9 == 0:
            offset = Vector((0, 0, 0.69))
            link(
                lights, a + side * 2.94 + offset, a - side * 2.94 + offset, 0.075, 1, 5
            )
        if i % 17 == 8:
            below = a + Vector((0, 0, -9.7))
            link(alloy, below, a + side * 2.2, 0.57, 0.62, 7)
            link(alloy, below, a - side * 2.2, 0.57, 0.62, 7)
            link(glass, Vector((below.x + 3.2, below.y - 1, -28)), below, 1.5, 0.68, 8)

    for index in range(6):
        t = 0.39 + 0.029 * index
        center = route(t)
        tangent = (route(t + 0.001) - center).normalized()
        side = tangent.cross(Vector((0, 0, 1)))
        profile = (
            (-5.96, 0.44, 0.29),
            (-5.03, 1.05, 1.45),
            (-3.84, 1.5, 2.28),
            (4.72, 1.51, 2.34),
            (5.8, 1.02, 1.69),
        )
        if index not in (0, 5):
            profile = (
                (-5.8, 1.02, 1.69),
                (-4.72, 1.51, 2.34),
                (4.72, 1.51, 2.34),
                (5.8, 1.02, 1.69),
            )
        if index == 5:
            profile = tuple((-x, w, h) for x, w, h in reversed(profile))
        vertices = []
        faces = []
        for row, (along, width, height) in enumerate(profile):
            base = center + tangent * along + Vector((0, 0, 1.17))
            for flank, up in (
                (-0.75, 0),
                (0.75, 0),
                (1, 0.25),
                (0.94, 0.74),
                (0.57, 1),
                (-0.57, 1),
                (-0.94, 0.74),
                (-1, 0.25),
            ):
                vertices.append(
                    base + side * (flank * width) + Vector((0, 0, up * height))
                )
            if row:
                offset = (row - 1) * 8
                for j in range(8):
                    nxt = (j + 1) % 8
                    faces.append(
                        (offset + j, offset + nxt, offset + nxt + 8, offset + j + 8)
                    )
        faces.extend(
            (tuple(reversed(range(8))), tuple(range(len(vertices) - 8, len(vertices))))
        )
        mesh("Rounded maglev carriage", porcelain, vertices, faces)
        for row in range(8):
            local = center + tangent * (-3.55 + row * 0.99) + Vector((0, 0, 2.52))
            for flank in (-1, 1):
                position = local + side * 1.48 * flank
                angle = -math.degrees(math.atan2(tangent.y, tangent.x))
                box(
                    "Tinted carriage window",
                    glass,
                    position,
                    (0.82, 0.1, 0.43),
                    angle,
                    0.065,
                )
                box(
                    "Copper carriage stripe",
                    bronze,
                    position - Vector((0, 0, 0.52)),
                    (0.98, 0.09, 0.12),
                    angle,
                    0.032,
                )


def build(scene):
    rng = Random(641)
    sky(
        scene,
        ("E5D6C2", "F3DBC1", "A6C8D9", "729ECB"),
        (-0.56, 0.81, 0.17),
        "FFF0D7",
        3.65,
        0.68,
    )
    assets = (
        material("Blue steel glazing", "4A6680", 0.58, 0.24),
        material("Glazed ceramic spline", "E3D9C3", 0.18, 0.29),
        material("Anodized titanium", "8696A1", 0.64, 0.29),
        material("Bronze", "AE7340", 0.69, 0.28),
        material("Lit thermal louvers", "FFC273", 0.15, 0.4, 0.94),
    )
    for angle, distance, height, size in (
        (-20, 238, 78, 9.3),
        (-14, 205, 113, 12),
        (-9, 214, 54, 7.3),
        (13, 264, 57, 9),
        (20, 286, 96, 10),
        (25, 277, 72, 7),
        (-40, 292, 96, 10),
        (-45, 315, 156, 16),
        (51, 269, 83, 6),
        (78, 255, 107, 12),
        (128, 222, 75, 13),
        (-145, 271, 131, 12),
    ):
        tower(
            point(angle, distance),
            height,
            size,
            rng.uniform(0.1, 0.7),
            assets,
            rng,
            True,
        )
    for _ in range(195):
        angle = rng.uniform(-180, 180)
        distance = rng.uniform(279, 910)
        if -13 < angle < 12:
            distance += 70
        tower(
            point(angle, distance),
            rng.uniform(10, 93),
            rng.uniform(2.2, 8.5),
            rng.uniform(0, 0.8),
            assets,
            rng,
        )
    railway(assets)
    transit_ring(point(8, 238, 26), 27.5, assets)
    transit_ring(point(-86, 251, 32), 23, assets)
    transit_ring(point(149, 301, 58), 38, assets)
    aerial(assets, "B5C2CA", 807, 0.8)
    clouds("F7E9D4", "758EAA", 1370, -59)
