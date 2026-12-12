"""灯火から時計フクロウまでの対戦相手の形状。"""

import math

from __main__ import ellipse, joint, mesh, ocean_skin, panel, rod, shell


def profile(name, group, material, center, rings, lobes=0, relief=0.0, axis="y"):
    vertices = []
    segments = 80
    for height, width, depth, offset in rings:
        for step in range(segments):
            angle = math.tau * step / segments
            rib = 1 + relief * math.cos(lobes * angle)
            u = width * math.cos(angle) * rib
            v = depth * math.sin(angle) * rib
            x, y, z = center
            if axis == "y":
                vertices.append((x + u, y + height, z + v + offset))
            else:
                vertices.append((x + u, y - v + offset, z + height))
    faces = [tuple(range(segments))]
    for row in range(len(rings) - 1):
        for step in range(segments):
            a = row * segments + step
            b = row * segments + (step + 1) % segments
            faces.append((a, a + segments, b + segments, b))
    faces.append(tuple(reversed(range(len(vertices) - segments, len(vertices)))))
    mesh(name, group, material, vertices, faces, True)


def coil(
    name, group, material, origin, start, end, radius, thickness, axis="y", density=18
):
    steps = max(8, int(abs(end - start) * density))
    facets = 12
    vertices = []
    for step in range(steps + 1):
        t = step / steps
        angle = start + (end - start) * t
        distance, height = radius(t)
        width, depth = thickness(t)
        for facet in range(facets):
            around = math.tau * facet / facets
            radial = distance + width * math.cos(around)
            axial = height + depth * math.sin(around)
            u = radial * math.cos(angle)
            v = radial * math.sin(angle)
            x, y, z = origin
            if axis == "y":
                vertices.append((x + u, y + axial, z + v))
            else:
                vertices.append((x + u, y - v, z + axial))
    faces = [tuple(range(facets))]
    for row in range(steps):
        for facet in range(facets):
            a = row * facets + facet
            b = row * facets + (facet + 1) % facets
            faces.append((a, a + facets, b + facets, b))
    faces.append(tuple(reversed(range(steps * facets, len(vertices)))))
    if end > start:
        faces = [tuple(reversed(face)) for face in faces]
    mesh(name, group, material, vertices, faces, True)


def eyes(center, spacing, height, hue, tilt=0, width=0.24):
    x, y, z = center
    for side in (-1, 1):
        eye_x = x + side * spacing
        ellipse(
            "Eye socket",
            "Head",
            "slate",
            (eye_x, y, z),
            (width * 1.14, height * 1.14, 0.115),
            tilt * side,
        )
        ellipse(
            "Eye enamel",
            "Head",
            hue,
            (eye_x, y, z + 0.056),
            (width, height, 0.07),
            tilt * side,
        )
        ellipse(
            "Pupil",
            "Head",
            "black",
            (eye_x + 0.018, y + 0.004, z + 0.091),
            (width * 0.48, height * 0.72, 0.026),
            tilt * side,
        )
        ellipse(
            "Catchlight",
            "Head",
            "porcelain",
            (eye_x - 0.002, y + height * 0.17, z + 0.106),
            (width * 0.13, width * 0.13, 0.016),
        )


def lantern():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.25, 0.31))
    profile(
        "Fire chamber",
        "Body",
        "amber",
        (0, 0, 0),
        [
            (0.64, 0.24, 0.21, 0),
            (0.71, 0.37, 0.32, 0),
            (0.97, 0.48, 0.41, 0),
            (1.24, 0.47, 0.39, 0),
            (1.46, 0.36, 0.31, 0),
            (1.59, 0.24, 0.22, 0),
        ],
        6,
        0.045,
    )
    profile(
        "Ventilated foot",
        "Body",
        "teal",
        (0, 0, 0),
        [
            (0.41, 0.09, 0.09, 0),
            (0.44, 0.23, 0.21, 0),
            (0.51, 0.29, 0.25, 0),
            (0.57, 0.29, 0.25, 0),
            (0.66, 0.48, 0.40, 0),
            (0.70, 0.49, 0.41, 0),
            (0.74, 0.44, 0.37, 0),
        ],
        6,
        0.07,
    )
    profile(
        "Copper pagoda cap",
        "Body",
        "ruby",
        (0, 0, 0),
        [
            (1.48, 0.49, 0.42, 0),
            (1.52, 0.55, 0.46, 0),
            (1.57, 0.44, 0.39, 0),
            (1.68, 0.26, 0.23, 0),
            (1.79, 0.11, 0.10, 0),
            (1.84, 0.10, 0.09, 0),
        ],
        6,
        0.13,
    )
    coil(
        "Suspension handle",
        "Body",
        "gold",
        (0, 1.81, 0),
        -math.pi,
        0,
        lambda t: (0.19, 0),
        lambda t: (0.035, 0.038),
        "z",
    )
    for i in range(6):
        angle = math.tau * i / 6
        sections = [
            ((width * math.cos(angle), y, depth * math.sin(angle)), rib, rib)
            for y, width, depth, rib in [
                (0.66, 0.44, 0.36, 0.026),
                (0.77, 0.47, 0.40, 0.04),
                (0.98, 0.51, 0.43, 0.055),
                (1.24, 0.50, 0.42, 0.038),
                (1.46, 0.42, 0.36, 0.030),
                (1.55, 0.43, 0.37, 0.035),
            ]
        ]
        ocean_skin("Cast bronze cage", "Body", "gold", sections, sides=20)
    eyes((0, 1.19, 0.40), 0.14, 0.157, "porcelain", 9, 0.19)
    for side, name in [(-1, "LeftArm"), (1, "RightArm")]:
        joint(name, "Body", (side * 0.58, 1.02, 0.08))
        profile(
            "Flame tongue",
            name,
            "amber",
            (side * 0.72, 0, 0.08),
            [
                (0.77, 0.01, 0.01, -0.04),
                (0.83, 0.083, 0.065, 0),
                (0.93, 0.128, 0.090, 0.01),
                (1.02, 0.105, 0.07, 0.02),
                (1.12, 0.05, 0.033, -0.02),
                (1.23, 0.004, 0.004, -0.083),
            ],
            3,
            0.14,
        )
        ellipse(
            "Hot core", name, "gold", (side * 0.72, 0.93, 0.15), (0.12, 0.17, 0.065)
        )


def drill():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.47, 0.31))
    joint("Jaw", "Body", (0, 1.03, 0.43))
    profile(
        "Boring machine hull",
        "Body",
        "orange",
        (0, 1.12, 0),
        [
            (-0.62, 0.12, 0.15, -0.03),
            (-0.55, 0.25, 0.23, 0),
            (-0.37, 0.43, 0.32, 0),
            (-0.17, 0.52, 0.44, 0.02),
            (0.14, 0.46, 0.42, 0),
            (0.39, 0.34, 0.32, 0),
            (0.56, 0.25, 0.25, -0.02),
            (0.67, 0.105, 0.13, -0.06),
        ],
        8,
        0.038,
    )
    profile(
        "Spindle seat",
        "Jaw",
        "carbon",
        (0, 1.04, 0),
        [
            (0.24, 0.39, 0.31, 0.03),
            (0.38, 0.42, 0.32, 0.01),
            (0.5, 0.35, 0.29, 0),
            (0.57, 0.29, 0.25, 0),
        ],
        8,
        0.045,
        "z",
    )
    profile(
        "Auger",
        "Jaw",
        "aluminum",
        (0, 1.04, 0),
        [
            (0.49, 0.29, 0.26, 0),
            (0.62, 0.26, 0.22, 0.01),
            (0.85, 0.19, 0.16, -0.02),
            (1.01, 0.11, 0.10, -0.025),
            (1.15, 0.027, 0.027, -0.034),
            (1.19, 0.005, 0.005, -0.04),
        ],
        axis="z",
    )
    for phase in (0, math.pi):
        coil(
            "Cutting flute",
            "Jaw",
            "teal",
            (0, 1.04, 0),
            phase,
            phase + math.tau * 1.45,
            lambda t: (0.31 * (1 - t) + 0.018, 0.53 + 0.61 * t),
            lambda t: (0.055 * (1 - t) + 0.004, 0.032 * (1 - t) + 0.006),
            "z",
        )
    panel(
        "Cockpit brow",
        "Head",
        "carbon",
        [
            (-0.36, 1.50, 0.33),
            (-0.22, 1.65, 0.34),
            (0.22, 1.65, 0.34),
            (0.36, 1.50, 0.33),
            (0.23, 1.38, 0.37),
            (-0.23, 1.38, 0.37),
        ],
        0.15,
        0.028,
    )
    eyes((0, 1.51, 0.35), 0.15, 0.139, "blue", 12, 0.22)
    for side, name in [(-1, "LeftArm"), (1, "RightArm")]:
        joint(name, "Body", (side * 0.40, 1.15, 0))
        ocean_skin(
            "Canted flywheel housing",
            name,
            "slate",
            [
                ((side * 0.43, 1.28, -0.30), 0.13, 0.11),
                ((side * 0.62, 1.19, -0.24), 0.22, 0.21),
                ((side * 0.67, 1.08, 0), 0.19, 0.18),
                ((side * 0.63, 0.95, 0.23), 0.11, 0.11),
            ],
            sides=32,
        )
        for index in range(4):
            y = 1.02 + index * 0.075
            ocean_skin(
                "Cooling louver",
                name,
                "aluminum",
                [
                    ((side * 0.58, y, 0.13), 0.026, 0.015),
                    ((side * 0.70, y + 0.04, 0.075), 0.030, 0.018),
                    ((side * 0.78, y + 0.06, -0.035), 0.014, 0.011),
                ],
                guide=(0, 1, 0),
            )


def magnet():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.47, 0.12))
    profile(
        "Gapped magnetic core",
        "Body",
        "violet",
        (0, 1.18, -0.25),
        [
            (-0.26, 0.19, 0.18, 0),
            (-0.20, 0.40, 0.23, 0),
            (0, 0.54, 0.29, 0),
            (0.22, 0.43, 0.21, 0),
            (0.41, 0.17, 0.12, 0),
        ],
        8,
        0.055,
    )
    profile(
        "Field dial",
        "Head",
        "gold",
        (0, 1.46, 0),
        [
            (-0.16, 0.21, 0.19, 0),
            (-0.02, 0.29, 0.24, 0),
            (0.21, 0.29, 0.24, 0),
            (0.27, 0.24, 0.21, 0),
        ],
        axis="z",
    )
    profile(
        "Insulated face",
        "Head",
        "carbon",
        (0, 1.46, 0),
        [
            (0.25, 0.235, 0.19, 0),
            (0.29, 0.228, 0.18, 0),
            (0.32, 0.19, 0.145, 0),
        ],
        axis="z",
    )
    eyes((0, 1.47, 0.32), 0.101, 0.12, "lime", 0, 0.147)
    coil(
        "Exposed copper winding",
        "Body",
        "gold",
        (0, 1.18, -0.29),
        0,
        3.2 * math.tau,
        lambda t: (0.292, -0.22 + t * 0.39),
        lambda t: (0.032, 0.026),
        "z",
        density=7,
    )
    for side, name, hue in [(-1, "LeftArm", "ruby"), (1, "RightArm", "ocean")]:
        joint(name, "Body", (side * 0.39, 1.17, -0.23))
        ocean_skin(
            "Horseshoe coil arm",
            name,
            hue,
            [
                ((side * 0.25, 0.98, -0.30), 0.14, 0.16),
                ((side * 0.47, 0.74, -0.23), 0.18, 0.20),
                ((side * 0.68, 0.69, -0.02), 0.196, 0.18),
                ((side * 0.76, 0.83, 0.22), 0.193, 0.17),
                ((side * 0.72, 1.04, 0.37), 0.187, 0.168),
                ((side * 0.59, 1.19, 0.43), 0.184, 0.16),
            ],
            guide=(0, 0, 1),
            sides=44,
        )
        ocean_skin(
            "Machined pole end",
            name,
            "aluminum",
            [
                ((side * 0.68, 1.11, 0.40), 0.192, 0.175),
                ((side * 0.61, 1.19, 0.44), 0.198, 0.18),
                ((side * 0.53, 1.27, 0.46), 0.18, 0.16),
                ((side * 0.50, 1.29, 0.47), 0.154, 0.14),
            ],
            sides=42,
        )
        rod(
            "Side terminal",
            name,
            "gold",
            (side * 0.48, 1.24, -0.30),
            (side * 0.78, 1.46, -0.31),
            0.072,
            0.11,
            20,
        )
    for x in (-0.22, 0, 0.22):
        rod(
            "Magnetic circuit tooth",
            "Body",
            "gold",
            (x, 1.42, -0.32),
            (x, 1.94 - abs(x) * 0.65, -0.30),
            0.095,
            0.038,
            18,
        )


def top():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.36, 0.23))
    profile(
        "Ballasted spinning chassis",
        "Body",
        "ocean",
        (0, 0, 0),
        [
            (0.02, 0.046, 0.046, 0),
            (0.10, 0.13, 0.13, 0),
            (0.26, 0.26, 0.26, 0),
            (0.48, 0.48, 0.48, 0),
            (0.66, 0.67, 0.67, 0),
            (0.81, 0.79, 0.79, 0),
            (0.92, 0.83, 0.83, 0),
            (1.02, 0.80, 0.80, 0),
            (1.12, 0.68, 0.68, 0),
            (1.27, 0.52, 0.52, 0),
            (1.38, 0.30, 0.30, 0),
        ],
        5,
        0.038,
    )
    for y, radius, hue in [
        (0.16, 0.17, "gold"),
        (0.49, 0.51, "blue"),
        (0.82, 0.78, "gold"),
        (1.04, 0.76, "aluminum"),
    ]:
        coil(
            "Turned flywheel rim",
            "Body",
            hue,
            (0, y, 0),
            0,
            math.tau,
            lambda t: (radius * (1 + 0.025 * math.cos(t * 5 * math.tau)), 0),
            lambda t: (0.051, 0.035),
        )
    profile(
        "Handle turret",
        "Head",
        "carbon",
        (0, 0, 0),
        [
            (1.27, 0.47, 0.39, 0),
            (1.36, 0.47, 0.40, 0),
            (1.49, 0.30, 0.28, 0),
            (1.60, 0.13, 0.14, 0),
            (1.67, 0.22, 0.20, 0),
            (1.78, 0.23, 0.21, 0),
            (1.83, 0.15, 0.14, 0),
        ],
        5,
        0.07,
    )
    eyes((0, 1.395, 0.34), 0.14, 0.12, "amber", 8, 0.175)
    for i in range(5):
        phase = i * math.tau / 5
        coil(
            "Flywheel vane",
            "Body",
            "ruby",
            (0, 0, 0),
            phase,
            phase + 0.77,
            lambda t: (0.53 + 0.34 * math.sin(t * math.pi * 0.68), 1.145 - 0.36 * t),
            lambda t: (0.03 + 0.044 * math.sin(t * math.pi), 0.04),
        )


def cactus():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.41, 0.21))
    profile(
        "Ribbed saguaro",
        "Body",
        "moss",
        (0, 0, 0),
        [
            (0.025, 0.14, 0.12, -0.04),
            (0.095, 0.25, 0.20, -0.04),
            (0.33, 0.36, 0.30, -0.02),
            (0.64, 0.40, 0.32, 0),
            (0.94, 0.37, 0.30, 0),
            (1.24, 0.40, 0.32, 0),
            (1.48, 0.42, 0.33, 0),
            (1.68, 0.36, 0.29, -0.015),
            (1.84, 0.24, 0.20, -0.045),
            (1.91, 0.09, 0.09, -0.06),
        ],
        11,
        0.091,
    )
    for side, name, lift in [(-1, "LeftArm", 0.09), (1, "RightArm", -0.10)]:
        joint(name, "Body", (side * 0.32, 0.72, 0))
        ocean_skin(
            "Curved saguaro branch",
            name,
            "moss",
            [
                ((side * 0.30, 0.61 + lift, 0), 0.126, 0.13),
                ((side * 0.52, 0.65 + lift, 0.02), 0.135, 0.14),
                ((side * 0.67, 0.79 + lift, 0.025), 0.143, 0.15),
                ((side * 0.73, 1.02 + lift, 0.04), 0.138, 0.14),
                ((side * 0.75, 1.24 + lift, 0.05), 0.111, 0.108),
                ((side * 0.75, 1.33 + lift, 0.06), 0.021, 0.025),
            ],
            guide=(0, 0, 1),
            sides=32,
        )
        for i in range(6):
            y = 0.70 + lift + i * 0.101
            x = side * (0.63 + min(i, 3) * 0.055)
            rod(
                "Branch needle",
                name,
                "sand",
                (x, y, 0.12),
                (x + side * 0.10, y + 0.06, 0.18),
                0.019,
                0.002,
                8,
            )
    for row in range(8):
        y = 0.22 + row * 0.185
        width = min(0.405, 0.30 + row * 0.045)
        depth = min(0.325, 0.23 + row * 0.045)
        for rib in range(11):
            angle = math.tau * rib / 11
            u, v = math.cos(angle), math.sin(angle)
            if row >= 5 and v > 0.55:
                continue
            x, z = u * width * 1.06, v * depth * 1.06
            for delta in (-1, 0, 1):
                rod(
                    "Areole spine",
                    "Body",
                    "sand",
                    (x, y, z),
                    (
                        x + u * 0.093 - delta * v * 0.024,
                        y + 0.035 + delta * 0.036,
                        z + v * 0.08 + delta * u * 0.024,
                    ),
                    0.012,
                    0.001,
                    7,
                )
    eyes((0, 1.43, 0.319), 0.139, 0.161, "lime", 18, 0.19)
    ocean_skin(
        "Dimpled smile",
        "Head",
        "moss",
        [
            ((-0.09, 1.25, 0.326), 0.008, 0.013),
            ((0, 1.224, 0.346), 0.019, 0.015),
            ((0.09, 1.25, 0.326), 0.008, 0.013),
        ],
        guide=(0, 1, 0),
        sides=12,
    )
    for petal in range(8):
        angle = petal * math.tau / 8
        u, v = math.cos(angle), math.sin(angle)
        ocean_skin(
            "Cactus flower petal",
            "Head",
            "pink",
            [
                ((0.07, 1.85, 0), 0.024, 0.014),
                ((0.07 + u * 0.08, 1.91, v * 0.08), 0.052, 0.024),
                ((0.07 + u * 0.16, 1.95, v * 0.16), 0.045, 0.019),
                ((0.07 + u * 0.21, 1.985, v * 0.21), 0.005, 0.004),
            ],
            guide=(0, 1, 0),
        )
    ellipse("Flower center", "Head", "gold", (0.07, 1.923, 0), (0.17, 0.12, 0.17))


def unicorn():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.55, 0.34))
    joint("Tail", "Body", (0, 1.13, -0.58))
    ocean_skin(
        "Horse barrel and quarters",
        "Body",
        "porcelain",
        [
            ((0, 1.06, -0.67), 0.14, 0.13),
            ((0, 1.04, -0.50), 0.30, 0.28),
            ((0, 1.00, -0.24), 0.29, 0.29),
            ((0, 1.00, 0.03), 0.31, 0.30),
            ((0, 1.06, 0.29), 0.30, 0.33),
            ((0, 1.11, 0.43), 0.22, 0.19),
        ],
        sides=44,
    )
    ocean_skin(
        "Arched neck",
        "Body",
        "porcelain",
        [
            ((0, 1.02, 0.27), 0.25, 0.25),
            ((0, 1.23, 0.35), 0.24, 0.23),
            ((0, 1.48, 0.34), 0.179, 0.17),
            ((0, 1.63, 0.32), 0.166, 0.145),
        ],
        sides=44,
    )
    ocean_skin(
        "Forehead and elongated muzzle",
        "Head",
        "porcelain",
        [
            ((0, 1.59, 0.20), 0.13, 0.16),
            ((0, 1.61, 0.36), 0.253, 0.2),
            ((0, 1.57, 0.50), 0.224, 0.177),
            ((0, 1.46, 0.66), 0.16, 0.137),
            ((0, 1.40, 0.81), 0.148, 0.109),
            ((0, 1.40, 0.86), 0.108, 0.080),
        ],
        sides=36,
    )
    eyes((0, 1.58, 0.497), 0.179, 0.122, "ocean", 15, 0.139)
    for side in (-1, 1):
        ocean_skin(
            "Pointed ear",
            "Head",
            "lavender",
            [
                ((side * 0.14, 1.71, 0.30), 0.075, 0.061),
                ((side * 0.216, 1.83, 0.27), 0.064, 0.041),
                ((side * 0.267, 1.94, 0.25), 0.013, 0.009),
            ],
            sides=24,
        )
        ellipse(
            "Nostril",
            "Head",
            "violet",
            (side * 0.088, 1.426, 0.837),
            (0.057, 0.044, 0.036),
            side * 24,
        )
    ocean_skin(
        "Faceted horn",
        "Head",
        "gold",
        [
            ((0, 1.70, 0.459), 0.114, 0.117),
            ((0, 1.85, 0.554), 0.093, 0.092),
            ((0, 2.00, 0.63), 0.056, 0.058),
            ((0, 2.13, 0.72), 0.024, 0.026),
            ((0, 2.19, 0.76), 0.003, 0.004),
        ],
        sides=15,
    )
    for i in range(10):
        t = i / 10
        y, z, radius = 1.735 + t * 0.415, 0.48 + t * 0.25, 0.108 * (1 - t)
        coil(
            "Horn growth seam",
            "Head",
            "sand",
            (0, y, z),
            0,
            math.tau,
            lambda u: (radius, -0.5 * radius * math.sin(u * math.tau)),
            lambda u: (0.008, 0.009),
            density=5,
        )
    for i in range(7):
        t = i / 6
        hue = ("ocean", "teal", "lavender")[i % 3]
        ocean_skin(
            "Wind-swept mane lock",
            "Head" if i < 3 else "Body",
            hue,
            [
                ((-0.02, 1.74 - t * 0.40, 0.27 - t * 0.064), 0.077, 0.065),
                ((-0.10, 1.82 - t * 0.49, 0.17 - t * 0.13), 0.100, 0.081),
                ((-0.212, 1.79 - t * 0.52, 0.06 - t * 0.16), 0.087, 0.048),
                ((-0.31, 1.70 - t * 0.53, -0.02 - t * 0.17), 0.060, 0.033),
                ((-0.38, 1.61 - t * 0.47, -0.12 - t * 0.17), 0.007, 0.009),
            ],
            sides=22,
        )
        wave = math.sin(t * math.tau)
        ocean_skin(
            "Combed tail lock",
            "Tail",
            hue,
            [
                ((t * 0.145 - 0.07, 1.08, -0.57), 0.046, 0.039),
                ((t * 0.23 - 0.04, 1.13, -0.75), 0.067, 0.053),
                ((0.19 + t * 0.23, 0.98 + wave * 0.03, -0.89), 0.062, 0.045),
                ((0.36 + t * 0.13, 0.73 + wave * 0.04, -0.91), 0.049, 0.034),
                ((0.42 + t * 0.12, 0.60 + wave * 0.10, -0.74), 0.003, 0.004),
            ],
            sides=20,
        )
    for side, tag in [(-1, "Left"), (1, "Right")]:
        for rear in [False, True]:
            thigh = tag + ("RearLeg" if rear else "Leg")
            shin = tag + ("RearShin" if rear else "Shin")
            x = side * (0.24 if rear else 0.21)
            z = -0.46 if rear else 0.29
            knee_z = z + (-0.11 if rear else 0.07) + side * 0.025
            heel_z = z + (0.03 if rear else 0.10) + side * 0.050
            joint(thigh, "Body", (x, 1.02, z))
            joint(shin, thigh, (x, 0.47, knee_z))
            ocean_skin(
                "Muscular upper leg",
                thigh,
                "porcelain",
                [
                    ((x, 1.10, z), 0.122, 0.13),
                    ((x, 0.90, z + 0.025), 0.124, 0.147),
                    ((x, 0.67, knee_z + 0.075), 0.071, 0.10),
                    ((x, 0.47, knee_z), 0.071, 0.075),
                    ((x, 0.42, knee_z - 0.005), 0.059, 0.059),
                ],
                sides=24,
            )
            ocean_skin(
                "Tapered shin",
                shin,
                "porcelain",
                [
                    ((x, 0.49, knee_z), 0.066, 0.069),
                    ((x, 0.34, knee_z + 0.045), 0.054, 0.053),
                    ((x, 0.19, heel_z - 0.012), 0.050, 0.051),
                    ((x, 0.105, heel_z), 0.065, 0.068),
                ],
                sides=24,
            )
            shell(
                "Split hoof shoe",
                shin,
                "ocean",
                (x, 0, heel_z),
                [
                    (0.01, 0.083, 0.104, 0.018),
                    (0.034, 0.091, 0.106, 0.018),
                    (0.09, 0.083, 0.095, 0.008),
                    (0.145, 0.061, 0.067, 0),
                ],
                0.68,
            )
            rod(
                "Hoof crest",
                shin,
                "gold",
                (x, 0.04, heel_z + 0.118),
                (x, 0.111, heel_z + 0.085),
                0.013,
                0.006,
            )


def ghost():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.57, 0.21))
    joint("Tail", "Body", (0, 0.93, -0.16))
    profile(
        "Folded spectral cowl",
        "Head",
        "lavender",
        (0, 0, 0),
        [
            (1.13, 0.28, 0.24, 0.03),
            (1.25, 0.42, 0.35, 0.02),
            (1.46, 0.49, 0.373, 0),
            (1.64, 0.46, 0.37, -0.026),
            (1.79, 0.35, 0.32, -0.07),
            (1.92, 0.25, 0.26, -0.13),
            (2.00, 0.12, 0.18, -0.22),
            (2.03, 0.045, 0.055, -0.32),
            (2.01, 0.007, 0.009, -0.40),
        ],
        5,
        0.074,
    )
    profile(
        "Dark cowl opening",
        "Head",
        "wine",
        (0, 1.53, 0),
        [
            (0.25, 0.368, 0.326, 0),
            (0.33, 0.345, 0.308, 0),
            (0.38, 0.304, 0.278, 0.02),
            (0.39, 0.27, 0.24, 0.02),
        ],
        3,
        0.07,
        "z",
    )
    eyes((0, 1.58, 0.394), 0.128, 0.16, "pink", -15, 0.184)
    profile(
        "Cape over shoulders",
        "Body",
        "violet",
        (0, 0, 0),
        [
            (0.80, 0.44, 0.36, -0.19),
            (0.90, 0.54, 0.39, -0.12),
            (1.04, 0.55, 0.36, -0.065),
            (1.18, 0.45, 0.32, 0),
            (1.31, 0.38, 0.29, 0),
        ],
        9,
        0.101,
    )
    for index in range(8):
        angle = index * math.tau / 8
        u, v = math.cos(angle), math.sin(angle)
        ocean_skin(
            "Torn billowing cape tip",
            "Tail",
            "lavender" if index % 2 else "violet",
            [
                ((u * 0.39, 0.96, v * 0.27 - 0.12), 0.135, 0.07),
                ((u * 0.48, 0.78, v * 0.32 - 0.18), 0.135, 0.06),
                ((u * 0.57 + 0.04, 0.61 + u * 0.07, v * 0.35 - 0.26), 0.08, 0.034),
                ((u * 0.56 + 0.11, 0.45 + v * 0.10, v * 0.37 - 0.36), 0.028, 0.019),
                ((u * 0.48 + 0.15, 0.49 + v * 0.10, v * 0.38 - 0.43), 0.003, 0.004),
            ],
            guide=(-v, 0, u),
            sides=28,
        )
    for side, name in [(-1, "LeftArm"), (1, "RightArm")]:
        joint(name, "Body", (side * 0.43, 1.12, 0))
        ocean_skin(
            "Hollow cloak sleeve",
            name,
            "violet",
            [
                ((side * 0.40, 1.17, -0.04), 0.16, 0.16),
                ((side * 0.58, 1.10, 0.075), 0.141, 0.15),
                ((side * 0.68, 1.16, 0.20), 0.115, 0.14),
                ((side * 0.74, 1.26, 0.22), 0.092, 0.108),
            ],
            guide=(0, 0, 1),
            sides=32,
        )
        for j in range(3):
            ocean_skin(
                "Wisp fingers",
                name,
                "lavender",
                [
                    ((side * (0.69 + j * 0.05), 1.225, 0.25), 0.039, 0.028),
                    ((side * (0.73 + j * 0.05), 1.33 + j * 0.035, 0.26), 0.031, 0.027),
                    ((side * (0.71 + j * 0.065), 1.41 + j * 0.025, 0.23), 0.005, 0.006),
                ],
                sides=18,
            )
    rod("Cape clasp", "Body", "gold", (0, 1.14, 0.32), (0, 1.14, 0.38), 0.061, 0.054, 8)


def slime():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.29, 0.27))
    profile(
        "Puddled spring base",
        "Body",
        "teal",
        (0, 0, 0),
        [
            (0.015, 0.33, 0.28, 0),
            (0.034, 0.52, 0.40, 0.04),
            (0.086, 0.65, 0.46, 0.025),
            (0.19, 0.67, 0.49, 0.012),
            (0.35, 0.66, 0.46, 0),
            (0.56, 0.59, 0.45, -0.05),
            (0.80, 0.53, 0.42, -0.06),
            (1.02, 0.54, 0.40, -0.05),
            (1.22, 0.52, 0.37, -0.05),
            (1.34, 0.45, 0.31, -0.055),
            (1.40, 0.37, 0.29, -0.065),
        ],
        5,
        0.075,
    )
    profile(
        "Overhanging gelatin hood",
        "Head",
        "leaf",
        (0, 0, 0),
        [
            (0.97, 0.42, 0.39, -0.04),
            (1.07, 0.54, 0.43, -0.01),
            (1.25, 0.60, 0.45, -0.015),
            (1.42, 0.56, 0.45, -0.03),
            (1.59, 0.42, 0.37, -0.063),
            (1.72, 0.27, 0.27, -0.12),
            (1.83, 0.127, 0.156, -0.22),
            (1.90, 0.054, 0.065, -0.31),
        ],
        5,
        0.082,
    )
    eyes((0, 1.32, 0.422), 0.171, 0.203, "lime", -8, 0.24)
    ocean_skin(
        "Grinning jaw seam",
        "Head",
        "teal",
        [
            ((-0.14, 1.20, 0.405), 0.011, 0.014),
            ((-0.07, 1.151, 0.443), 0.028, 0.018),
            ((0.038, 1.146, 0.453), 0.031, 0.018),
            ((0.15, 1.215, 0.425), 0.012, 0.01),
        ],
        guide=(0, 1, 0),
    )
    for side, name, lift in [(-1, "LeftArm", -0.10), (1, "RightArm", 0.13)]:
        joint(name, "Body", (side * 0.47, 0.53, 0.06))
        ocean_skin(
            "Springing gel flipper",
            name,
            "leaf",
            [
                ((side * 0.39, 0.57, 0.02), 0.109, 0.135),
                ((side * 0.61, 0.51 + lift, 0.155), 0.14, 0.148),
                ((side * 0.77, 0.60 + lift, 0.242), 0.113, 0.109),
                ((side * 0.86, 0.73 + lift, 0.252), 0.011, 0.013),
            ],
            guide=(0, 0, 1),
            sides=32,
        )
    for i in range(7):
        angle = i * math.tau / 7
        u, v = math.cos(angle), math.sin(angle)
        y = 0.34 + 0.12 * math.sin(i * 2.5)
        ocean_skin(
            "Curved compression fold",
            "Body",
            "leaf",
            [
                ((u * 0.60 - v * 0.11, y + 0.24, v * 0.40 + u * 0.07), 0.009, 0.013),
                ((u * 0.625, y + 0.07, v * 0.458), 0.042, 0.033),
                ((u * 0.633 + v * 0.08, y, v * 0.46 - u * 0.07), 0.033, 0.018),
                ((u * 0.61 + v * 0.18, y - 0.042, v * 0.44 - u * 0.13), 0.009, 0.007),
            ],
            guide=(u, 0, v),
            sides=22,
        )
    for x, y, z, size in [
        (0.34, 1.46, 0.30, 0.123),
        (0.40, 1.42, 0.28, 0.058),
        (-0.35, 1.17, 0.31, 0.08),
        (-0.40, 1.12, 0.28, 0.057),
    ]:
        ellipse(
            "Raised gel inclusion",
            "Head",
            "lime",
            (x, y, z),
            (size, size * 0.8, size * 0.42),
        )


def tornado():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.55, 0.21))
    joint("Tail", "Body", (0, 0.88, -0.07))
    profile(
        "Curved funnel",
        "Tail",
        "ocean",
        (0.0, 0, 0),
        [
            (0.41, 0.014, 0.013, -0.29),
            (0.48, 0.077, 0.051, -0.26),
            (0.61, 0.103, 0.093, -0.19),
            (0.79, 0.162, 0.136, -0.16),
            (0.95, 0.248, 0.19, -0.117),
            (1.09, 0.384, 0.265, -0.078),
            (1.25, 0.47, 0.33, -0.016),
            (1.39, 0.50, 0.38, 0.01),
            (1.60, 0.54, 0.43, 0.02),
        ],
        3,
        0.11,
    )
    profile(
        "Storm cloud brow",
        "Head",
        "teal",
        (0, 0, 0),
        [
            (1.30, 0.42, 0.33, 0),
            (1.41, 0.54, 0.385, 0),
            (1.56, 0.59, 0.415, -0.008),
            (1.73, 0.59, 0.44, -0.05),
            (1.88, 0.48, 0.44, -0.12),
            (1.96, 0.30, 0.32, -0.23),
            (1.99, 0.13, 0.16, -0.27),
        ],
        5,
        0.085,
    )
    eyes((0, 1.64, 0.385), 0.15, 0.15, "blue", 22, 0.20)
    for i, hue in enumerate(("teal", "blue", "lavender")):
        phase = i * math.tau / 3
        coil(
            "Separating funnel sheet",
            "Tail",
            hue,
            (0, 0.49, -0.13),
            phase,
            phase + 1.43 * math.tau,
            lambda t: (0.07 + 0.66 * t**1.35, t * 1.22 + 0.05 * math.sin(t * 8)),
            lambda t: (
                0.017 + 0.075 * math.sin(t * math.pi * 0.87),
                0.016 + 0.052 * math.sin(t * math.pi * 0.95),
            ),
        )
    for i in range(3):
        phase = i * math.tau / 3
        coil(
            "Rolled crested gust",
            "Head",
            "lavender",
            (0, 1.78, -0.13),
            phase,
            phase + 1.97,
            lambda t: (0.57 - 0.415 * t, 0.16 * math.sin(t * math.pi) + 0.19 * t),
            lambda t: (
                0.012 + 0.09 * math.sin(t * math.pi),
                0.009 + 0.078 * math.sin(t * math.pi),
            ),
        )
    for side, name in [(-1, "LeftArm"), (1, "RightArm")]:
        joint(name, "Body", (side * 0.46, 1.22, 0))
        ocean_skin(
            "Tumbling gravel",
            name,
            "slate",
            [
                ((side * 0.70, 1.25, 0.09), 0.045, 0.04),
                ((side * 0.76, 1.34, 0.03), 0.088, 0.079),
                ((side * 0.82, 1.42, -0.02), 0.066, 0.051),
                ((side * 0.84, 1.46, -0.04), 0.011, 0.018),
            ],
            sides=8,
        )


def owl():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.59, 0.20))
    profile(
        "Clockwork owl torso",
        "Body",
        "wine",
        (0, 0, 0),
        [
            (0.46, 0.12, 0.14, -0.12),
            (0.53, 0.24, 0.20, -0.08),
            (0.66, 0.34, 0.27, -0.04),
            (0.87, 0.44, 0.38, 0),
            (1.10, 0.50, 0.41, 0),
            (1.36, 0.48, 0.36, -0.05),
            (1.50, 0.33, 0.26, -0.065),
        ],
        5,
        0.024,
    )
    profile(
        "Facial ruff",
        "Head",
        "ruby",
        (0, 0, 0),
        [
            (1.28, 0.32, 0.28, 0),
            (1.41, 0.49, 0.36, 0.005),
            (1.57, 0.55, 0.37, 0.02),
            (1.74, 0.51, 0.358, 0),
            (1.89, 0.37, 0.27, -0.035),
            (1.96, 0.20, 0.20, -0.078),
        ],
        4,
        0.09,
    )
    for side in (-1, 1):
        ocean_skin(
            "Sweep of the owl ear tuft",
            "Head",
            "ruby",
            [
                ((side * 0.33, 1.74, -0.06), 0.16, 0.139),
                ((side * 0.45, 1.88, -0.10), 0.132, 0.098),
                ((side * 0.53, 2.00, -0.16), 0.077, 0.062),
                ((side * 0.57, 2.12, -0.23), 0.008, 0.006),
            ],
            sides=28,
        )
        ellipse(
            "Facial disk",
            "Head",
            "sand",
            (side * 0.223, 1.58, 0.318),
            (0.51, 0.45, 0.176),
            side * -14,
        )
        coil(
            "Scalloped orbital bezel",
            "Head",
            "gold",
            (side * 0.221, 1.585, 0.384),
            0,
            math.tau,
            lambda t: (0.169 + 0.006 * math.cos(t * 12 * math.tau), 0.012),
            lambda t: (0.017, 0.014),
            "z",
        )
    eyes((0, 1.58, 0.410), 0.221, 0.238, "amber", 15, 0.249)
    ocean_skin(
        "Downturned beak",
        "Head",
        "gold",
        [
            ((0, 1.55, 0.434), 0.083, 0.06),
            ((0, 1.49, 0.490), 0.081, 0.056),
            ((0, 1.41, 0.511), 0.044, 0.035),
            ((0, 1.37, 0.465), 0.006, 0.007),
        ],
        sides=20,
    )
    profile(
        "Breast watch dial",
        "Body",
        "carbon",
        (0, 0.98, 0),
        [
            (0.28, 0.25, 0.245, 0),
            (0.38, 0.279, 0.264, 0),
            (0.42, 0.263, 0.248, 0),
            (0.44, 0.233, 0.221, 0),
        ],
        axis="z",
    )
    coil(
        "Watch case",
        "Body",
        "gold",
        (0, 0.98, 0.424),
        0,
        math.tau,
        lambda t: (0.249, 0),
        lambda t: (0.022, 0.027),
        "z",
    )
    for hour in range(12):
        theta = hour * math.tau / 12
        u, v = math.sin(theta), math.cos(theta)
        rod(
            "Embossed hour marker",
            "Body",
            "sand",
            (u * 0.202, 0.98 + v * 0.202, 0.452),
            (u * 0.230, 0.98 + v * 0.230, 0.453),
            0.009,
            0.009,
            8,
        )
    for x, y, hue in [(-0.07, 1.12, "amber"), (0.11, 1.046, "gold")]:
        rod(
            "Pointed clock hand",
            "Body",
            hue,
            (0, 0.98, 0.468),
            (x, y, 0.473),
            0.024,
            0.004,
            8,
        )
    ellipse("Axle head", "Body", "gold", (0, 0.98, 0.477), (0.069, 0.069, 0.039))
    for side, name in [(-1, "LeftWing"), (1, "RightWing")]:
        joint(name, "Body", (side * 0.36, 1.23, -0.07))
        ocean_skin(
            "Shoulder wing cover",
            name,
            "ruby",
            [
                ((side * 0.37, 1.27, -0.13), 0.17, 0.16),
                ((side * 0.56, 1.24, -0.21), 0.179, 0.174),
                ((side * 0.73, 1.15, -0.25), 0.11, 0.14),
                ((side * 0.79, 1.03, -0.27), 0.048, 0.054),
            ],
            guide=(0, 0, 1),
            sides=32,
        )
        for i in range(7):
            t = i / 6
            ocean_skin(
                "Curved wing blade feather",
                name,
                "lavender" if i % 3 == 0 else "wine",
                [
                    (
                        (side * (0.37 + 0.36 * t), 1.20 - 0.06 * t, -0.14 - 0.12 * t),
                        0.061,
                        0.049,
                    ),
                    (
                        (side * (0.40 + 0.41 * t), 1.06 - 0.035 * t, -0.20 - 0.11 * t),
                        0.071,
                        0.037,
                    ),
                    (
                        (side * (0.43 + 0.41 * t), 0.82 + 0.14 * t, -0.26 - 0.12 * t),
                        0.057,
                        0.026,
                    ),
                    (
                        (side * (0.42 + 0.44 * t), 0.62 + 0.26 * t, -0.32 - 0.20 * t),
                        0.004,
                        0.006,
                    ),
                ],
                guide=(1, 0, 0),
                sides=22,
            )
        for toe in range(2):
            x = side * (0.18 + 0.067 * toe)
            ocean_skin(
                "Curved clockwork talon",
                "Body",
                "gold",
                [
                    ((x, 0.65, 0.044), 0.054, 0.044),
                    ((x, 0.49, 0.109), 0.053, 0.038),
                    ((x, 0.48, 0.233), 0.034, 0.032),
                    ((x, 0.44, 0.254), 0.003, 0.005),
                ],
                sides=16,
            )


MODELS = (lantern, drill, magnet, top, cactus, unicorn, ghost, slime, tornado, owl)
