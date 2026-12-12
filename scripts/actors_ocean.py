"""海辺と森に住む対戦相手（モデル11〜20）の造形。"""

from math import cos, pi, sin, tau

from __main__ import ellipse, joint, mesh, ocean_skin

SIDES = ((-1, "Left"), (1, "Right"))


def body(head):
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", head)


def sweep(name, group, material, sections, side=1, guide=(1, 0, 0), sides=32):
    ocean_skin(
        name,
        group,
        material,
        [((side * x, y, z), width, depth) for x, y, z, width, depth in sections],
        guide=guide,
        sides=sides,
    )


def radial(name, group, material, rings, lobes=0, ripple=0, segments=96):
    vertices = []
    for index in range(len(rings) - 1):
        a, b = rings[index : index + 2]
        before = rings[max(index - 1, 0)]
        after = rings[min(index + 2, len(rings) - 1)]
        for step in range(4):
            t = step / 4
            vertices.extend(
                radial_ring(
                    tuple(
                        q
                        + t
                        * (
                            (r - p) / 2
                            + t
                            * (
                                p
                                - 2.5 * q
                                + 2 * r
                                - s / 2
                                + t * (-p + 3 * q - 3 * r + s) / 2
                            )
                        )
                        for p, q, r, s in zip(before, a, b, after)
                    ),
                    lobes,
                    ripple,
                    segments,
                )
            )
    vertices.extend(radial_ring(rings[-1], lobes, ripple, segments))
    faces = [tuple(range(segments))]
    for offset in range(0, len(vertices) - segments, segments):
        for i in range(segments):
            a = offset + i
            b = offset + (i + 1) % segments
            faces.append((a, a + segments, b + segments, b))
    faces.append(tuple(reversed(range(len(vertices) - segments, len(vertices)))))
    mesh(name, group, material, vertices, faces, True)


def radial_ring(ring, lobes, ripple, segments):
    y, rx, rz, z = ring
    points = []
    for i in range(segments):
        angle = i * tau / segments
        radius = 1 + ripple * cos(lobes * angle)
        points.append((rx * radius * cos(angle), y, z + rz * radius * sin(angle)))
    return points


def eyes(x, y, z, size, rim, iris, angle=0):
    for side, tag in SIDES:
        ellipse(
            tag + " eye socket",
            "Head",
            rim,
            (side * x, y, z),
            (size * 1.25, size * 0.98, size * 0.66),
            side * angle,
        )
        ellipse(
            tag + " sclera",
            "Head",
            "porcelain",
            (side * x, y, z + size * 0.097),
            (size, size * 0.74, size * 0.58),
            side * angle,
        )
        ellipse(
            tag + " iris",
            "Head",
            "iris_" + iris,
            (side * (x - size * 0.08), y - size * 0.028, z + size * 0.345),
            (size * 0.51, size * 0.58, size * 0.23),
        )
        ellipse(
            tag + " pupil",
            "Head",
            "visor",
            (side * (x - size * 0.10), y - size * 0.03, z + size * 0.439),
            (size * 0.29, size * 0.43, size * 0.115),
        )
        ellipse(
            tag + " reflection",
            "Head",
            "porcelain",
            (side * (x - size * 0.15), y + size * 0.075, z + size * 0.49),
            (size * 0.12, size * 0.13, size * 0.065),
        )


def armored_legs(hip, knee, foot, main, edge, toes):
    for side, tag in SIDES:
        for rear in (False, True):
            direction = -1 if rear else 1
            upper = tag + ("RearLeg" if rear else "Leg")
            lower = tag + ("RearShin" if rear else "Shin")
            x0, y0, z0 = hip
            x1, y1, z1 = knee
            x2, y2, z2 = foot
            joint(upper, "Body", (side * x0, y0, direction * z0))
            joint(lower, upper, (side * x1, y1, direction * z1))
            sweep(
                "Carapace on thigh",
                upper,
                main,
                [
                    (x0, y0, direction * z0, 0.082, 0.105),
                    (
                        (x0 + x1) / 2,
                        (y0 + y1) / 2,
                        direction * (z0 + z1) / 2,
                        0.078,
                        0.114,
                    ),
                    (x1, y1, direction * z1, 0.064, 0.070),
                ],
                side,
            )
            sweep(
                "Tarsus",
                lower,
                edge,
                [
                    (x1, y1 + 0.03, direction * z1, 0.066, 0.078),
                    (x1 - 0.015, y1 * 0.67, direction * (z1 + z2) / 2, 0.083, 0.073),
                    (x2, max(y2, 0.025), direction * z2, 0.074, 0.045),
                    (x2, 0.019, direction * z2 + 0.055, 0.060, 0.018),
                ],
                side,
            )
            for i in range(toes):
                dx = (i - (toes - 1) / 2) * 0.044
                sweep(
                    "Toe claw",
                    lower,
                    "sand",
                    [
                        (x2 + dx, 0.040, direction * z2, 0.028, 0.030),
                        (x2 + dx, 0.025, direction * z2 + 0.072, 0.022, 0.021),
                        (x2 + dx, 0.008, direction * z2 + 0.111, 0.007, 0.007),
                    ],
                    side,
                    sides=18,
                )


def middle_legs(hip_y, knee_x, main, edge):
    for side, tag in SIDES:
        for direction, suffix in ((1, ""), (-1, "Rear")):
            sweep(
                "Middle leg armor",
                tag + suffix + "Leg",
                main,
                [
                    (0.25, hip_y, direction * 0.073, 0.080, 0.071),
                    (0.48, hip_y + 0.04, direction * 0.104, 0.077, 0.076),
                    (knee_x, 0.48, direction * 0.16, 0.052, 0.059),
                ],
                side,
                guide=(0, 0, 1),
            )
            sweep(
                "Middle walking claw",
                tag + suffix + "Shin",
                edge,
                [
                    (knee_x, 0.49, direction * 0.16, 0.052, 0.061),
                    (knee_x + 0.026, 0.32, direction * 0.19, 0.046, 0.057),
                    (knee_x - 0.018, 0.135, direction * 0.23, 0.032, 0.041),
                    (knee_x - 0.048, 0.033, direction * 0.263, 0.010, 0.013),
                ],
                side,
            )


def crab():
    body((0, 1.12, 0.28))
    armored_legs(
        (0.31, 0.64, 0.24), (0.75, 0.55, 0.39), (0.69, 0.047, 0.42), "ruby", "wine", 2
    )
    middle_legs(0.63, 0.78, "orange", "ruby")
    radial(
        "Ribbed carapace",
        "Body",
        "orange",
        [
            (0.57, 0.30, 0.26, -0.10),
            (0.64, 0.49, 0.37, -0.05),
            (0.77, 0.60, 0.47, -0.04),
            (0.97, 0.58, 0.45, -0.05),
            (1.13, 0.43, 0.37, -0.08),
            (1.20, 0.19, 0.21, -0.10),
            (1.21, 0.025, 0.025, -0.10),
        ],
        10,
        0.047,
    )
    radial(
        "Serrated lip",
        "Body",
        "ruby",
        [
            (0.72, 0.51, 0.41, -0.04),
            (0.77, 0.61, 0.48, -0.04),
            (0.84, 0.605, 0.475, -0.04),
            (0.90, 0.57, 0.45, -0.04),
        ],
        10,
        0.058,
    )
    sweep(
        "Mouth plate",
        "Head",
        "ruby",
        [
            (0, 0.71, 0.34, 0.11, 0.05),
            (0, 0.83, 0.42, 0.24, 0.074),
            (0, 1.0, 0.39, 0.20, 0.079),
            (0, 1.06, 0.32, 0.10, 0.04),
        ],
    )
    for side, tag in SIDES:
        sweep(
            "Eyestalk",
            "Head",
            "gold",
            [
                (0.17, 0.95, 0.39, 0.065, 0.07),
                (0.23, 1.16, 0.43, 0.061, 0.067),
                (0.28, 1.32, 0.45, 0.086, 0.076),
            ],
            side,
        )
        claw = tag + "Arm"
        joint(claw, "Body", (side * 0.44, 0.82, 0.24))
        sweep(
            "Raised pincer arm",
            claw,
            "ruby",
            [
                (0.43, 0.81, 0.25, 0.103, 0.108),
                (0.69, 0.88, 0.36, 0.124, 0.113),
                (0.72, 1.06, 0.48, 0.111, 0.106),
                (0.69, 1.16, 0.57, 0.12, 0.131),
            ],
            side,
        )
        sweep(
            "Pincer palm",
            claw,
            "orange",
            [
                (0.69, 1.05, 0.53, 0.095, 0.104),
                (0.70, 1.29, 0.63, 0.22, 0.194),
                (0.69, 1.47, 0.67, 0.204, 0.151),
                (0.67, 1.55, 0.69, 0.143, 0.128),
            ],
            side,
        )
        for x, end, color in ((0.83, 0.67, "orange"), (0.53, 0.62, "ruby")):
            sweep(
                "Hooked pincer finger",
                claw,
                color,
                [
                    (x, 1.41, 0.67, 0.126, 0.129),
                    (x, 1.61, 0.69, 0.108, 0.10),
                    ((2 * x + end) / 3, 1.76, 0.73, 0.069, 0.064),
                    (end, 1.83 if x > 0.7 else 1.73, 0.78, 0.010, 0.012),
                ],
                side,
            )
            for i in range(3):
                sweep(
                    "Pincer tooth",
                    claw,
                    "gold",
                    [
                        (x, 1.52 + i * 0.064, 0.76, 0.042, 0.041),
                        (
                            x + (0.066 if x < 0.7 else -0.073),
                            1.56 + i * 0.061,
                            0.77,
                            0.008,
                            0.010,
                        ),
                    ],
                    side,
                    guide=(0, 0, 1),
                    sides=16,
                )
    eyes(0.28, 1.32, 0.46, 0.157, "wine", "gold", -9)


def jellyfish():
    body((0, 1.56, 0.42))
    radial(
        "Scalloped bell",
        "Head",
        "violet",
        [
            (1.30, 0.44, 0.43, 0),
            (1.33, 0.62, 0.52, 0),
            (1.42, 0.65, 0.55, 0),
            (1.63, 0.57, 0.47, -0.015),
            (1.83, 0.41, 0.33, -0.034),
            (1.95, 0.24, 0.20, -0.03),
            (1.98, 0.028, 0.024, -0.02),
        ],
        12,
        0.045,
    )
    radial(
        "Charged rim",
        "Head",
        "pink",
        [
            (1.31, 0.56, 0.48, 0),
            (1.35, 0.65, 0.55, 0),
            (1.39, 0.66, 0.555, 0.0),
            (1.42, 0.63, 0.53, 0),
        ],
        12,
        0.046,
    )
    radial(
        "Gill crown",
        "Body",
        "ocean",
        [
            (1.21, 0.18, 0.19, -0.016),
            (1.28, 0.45, 0.43, 0),
            (1.34, 0.47, 0.44, 0),
            (1.39, 0.30, 0.30, 0),
        ],
        12,
        0.105,
    )
    for side, tag in SIDES:
        group = tag + "Arm"
        joint(group, "Body", (side * 0.24, 1.30, 0))
        for i in range(6):
            angle = (i + 0.5) * pi / 6
            x, z = 0.42 * sin(angle), 0.37 * cos(angle)
            length = 0.63 + 0.25 * sin(i * 2.4) ** 2
            sweep(
                "Scalloped ribbon",
                group,
                "ocean" if i % 2 else "lavender",
                [
                    (x, 1.34, z, 0.054, 0.033),
                    (x + 0.064, 1.18, z + 0.062, 0.066, 0.031),
                    (x + 0.023, 1.02, z + 0.089, 0.052, 0.021),
                    (x - 0.050, 1.28 - length * 0.55, z + 0.04, 0.044, 0.017),
                    (x + 0.01, 1.28 - length * 0.82, z - 0.045, 0.024, 0.014),
                    (x + 0.10, 1.28 - length, z - 0.12, 0.006, 0.005),
                ],
                side,
            )
    for i in range(12):
        angle = i * tau / 12
        wave = cos(angle)
        crest = sin(angle)
        sweep(
            "Bell rib",
            "Head",
            "lavender",
            [
                (0.56 * wave, 1.55, 0.48 * crest - 0.014, 0.026, 0.017),
                (0.45 * wave, 1.73, 0.39 * crest - 0.029, 0.024, 0.015),
                (0.32 * wave, 1.87, 0.273 * crest - 0.030, 0.013, 0.009),
                (0.18 * wave, 1.95, 0.15 * crest - 0.025, 0.005, 0.004),
            ],
            sides=20,
        )
    eyes(0.23, 1.63, 0.43, 0.175, "wine", "violet", -7)
    sweep(
        "Bell smile",
        "Head",
        "wine",
        [
            (-0.10, 1.53, 0.508, 0.014, 0.014),
            (0, 1.50, 0.521, 0.019, 0.017),
            (0.10, 1.53, 0.508, 0.014, 0.014),
        ],
        guide=(0, 1, 0),
    )


def manta():
    body((0, 1.29, 0.30))
    joint("Tail", "Body", (0, 1.28, -0.48))
    sweep(
        "Flattened ray body",
        "Body",
        "ocean",
        [
            (0, 1.26, -0.59, 0.055, 0.028),
            (0, 1.26, -0.38, 0.208, 0.105),
            (0, 1.28, -0.10, 0.404, 0.166),
            (0, 1.33, 0.25, 0.356, 0.179),
            (0, 1.35, 0.59, 0.235, 0.095),
            (0, 1.34, 0.72, 0.13, 0.026),
        ],
        sides=64,
    )
    sweep(
        "Ivory belly",
        "Body",
        "porcelain",
        [
            (0, 1.20, -0.45, 0.134, 0.034),
            (0, 1.17, -0.10, 0.31, 0.084),
            (0, 1.21, 0.25, 0.32, 0.085),
            (0, 1.28, 0.61, 0.22, 0.058),
            (0, 1.31, 0.72, 0.12, 0.023),
        ],
        sides=48,
    )
    sweep(
        "Trailing whip",
        "Tail",
        "teal",
        [
            (0, 1.27, -0.48, 0.079, 0.040),
            (0, 1.23, -0.68, 0.06, 0.041),
            (0.09, 1.13, -0.87, 0.039, 0.031),
            (0.22, 1.18, -1.04, 0.023, 0.022),
            (0.36, 1.35, -1.11, 0.021, 0.025),
            (0.40, 1.56, -1.08, 0.008, 0.009),
        ],
    )
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * 0.26, 1.28, 0.07))
        sweep(
            "Swept pectoral fin",
            wing,
            "ocean",
            [
                (0.25, 1.29, -0.04, 0.450, 0.139),
                (0.46, 1.30, -0.079, 0.424, 0.106),
                (0.63, 1.43, -0.113, 0.343, 0.067),
                (0.80, 1.62, -0.21, 0.255, 0.049),
                (0.94, 1.83, -0.36, 0.107, 0.026),
                (0.968, 1.96, -0.478, 0.009, 0.012),
            ],
            side,
            guide=(0, 0, 1),
            sides=64,
        )
        sweep(
            "Fin underside",
            wing,
            "porcelain",
            [
                (0.28, 1.22, 0.01, 0.389, 0.083),
                (0.47, 1.22, -0.055, 0.358, 0.060),
                (0.66, 1.38, -0.109, 0.276, 0.050),
                (0.81, 1.59, -0.203, 0.192, 0.030),
                (0.93, 1.78, -0.35, 0.081, 0.012),
                (0.96, 1.93, -0.46, 0.008, 0.006),
            ],
            side,
            guide=(0, 0, 1),
            sides=48,
        )
        sweep(
            "Cephalic lobe",
            "Head",
            "teal",
            [
                (0.24, 1.30, 0.52, 0.073, 0.096),
                (0.33, 1.32, 0.65, 0.085, 0.072),
                (0.34, 1.37, 0.77, 0.058, 0.056),
                (0.27, 1.47, 0.81, 0.023, 0.025),
            ],
            side,
        )
        for i in range(4):
            z = 0.13 + i * 0.097
            sweep(
                "Gill slit",
                "Head",
                "teal",
                [
                    (0.108, 1.125 + 0.016 * i, z, 0.012, 0.008),
                    (0.193, 1.132 + 0.020 * i, z - 0.046, 0.009, 0.012),
                    (0.242, 1.144 + 0.023 * i, z - 0.051, 0.006, 0.006),
                ],
                side,
                guide=(0, 1, 0),
                sides=16,
            )
    eyes(0.21, 1.44, 0.60, 0.148, "teal", "blue", 9)


def scorpion():
    body((0, 0.83, 0.43))
    armored_legs(
        (0.23, 0.57, 0.28), (0.62, 0.55, 0.41), (0.55, 0.047, 0.54), "wine", "slate", 1
    )
    middle_legs(0.58, 0.65, "gold", "wine")
    sweep(
        "Ventral armor",
        "Body",
        "slate",
        [
            (0, 0.62, -0.57, 0.088, 0.096),
            (0, 0.63, -0.42, 0.258, 0.179),
            (0, 0.66, -0.15, 0.351, 0.226),
            (0, 0.70, 0.19, 0.347, 0.228),
            (0, 0.71, 0.50, 0.239, 0.153),
        ],
        sides=60,
    )
    for i in range(7):
        z = 0.29 - i * 0.123
        width = 0.34 - 0.16 * (i / 6) ** 2
        sweep(
            "Overlapping saddle",
            "Body",
            "sand" if i % 3 == 0 else "gold",
            [
                (0, 0.74, z - 0.110, width * 0.90, 0.092),
                (0, 0.75, z - 0.051, width, 0.173),
                (0, 0.72, z + 0.071, width * 0.94, 0.134),
            ],
            sides=48,
        )
    tail = [
        (0, 0.72, -0.46),
        (0, 0.86, -0.68),
        (0, 1.10, -0.85),
        (0.06, 1.38, -0.90),
        (0.11, 1.69, -0.79),
        (0.15, 1.88, -0.53),
        (0.13, 1.89, -0.29),
        (0.089, 1.82, -0.15),
    ]
    joint("Tail", "Body", tail[0])
    sweep(
        "Tail tendons",
        "Tail",
        "slate",
        [
            (*point, 0.106 - i * 0.009, 0.111 - i * 0.010)
            for i, point in enumerate(tail)
        ],
    )
    for i, (a, b) in enumerate(zip(tail, tail[1:])):
        radius = 0.133 - 0.009 * i
        sweep(
            "Segmented metasoma",
            "Tail",
            "gold",
            [
                (*a, radius * 0.74, radius * 0.71),
                (*(p * 0.60 + q * 0.40 for p, q in zip(a, b)), radius, radius),
                (
                    *(p * 0.12 + q * 0.88 for p, q in zip(a, b)),
                    radius * 0.85,
                    radius * 0.79,
                ),
                (*b, radius * 0.61, radius * 0.62),
            ],
        )
    sweep(
        "Recurved sting",
        "Tail",
        "ruby",
        [
            (0.14, 1.87, -0.25, 0.099, 0.090),
            (0.078, 1.83, -0.105, 0.084, 0.074),
            (0.04, 1.73, -0.055, 0.057, 0.059),
            (0.008, 1.61, -0.11, 0.012, 0.011),
        ],
    )
    sweep(
        "Visored head",
        "Head",
        "sand",
        [
            (0, 0.69, 0.30, 0.22, 0.12),
            (0, 0.81, 0.43, 0.256, 0.17),
            (0, 0.81, 0.58, 0.19, 0.105),
            (0, 0.73, 0.63, 0.105, 0.03),
        ],
    )
    for side, tag in SIDES:
        claw = tag + "Arm"
        joint(claw, "Body", (side * 0.25, 0.68, 0.27))
        sweep(
            "Claw foreleg",
            claw,
            "gold",
            [
                (0.24, 0.68, 0.28, 0.068, 0.086),
                (0.53, 0.65, 0.47, 0.103, 0.078),
                (0.58, 0.73, 0.66, 0.115, 0.113),
                (0.53, 0.86, 0.79, 0.139, 0.096),
            ],
            side,
            guide=(0, 1, 0),
        )
        for offset in (-0.09, 0.09):
            sweep(
                "Blade pincer",
                claw,
                "wine",
                [
                    (0.53 + offset / 2, 0.84, 0.75, 0.076, 0.072),
                    (0.52 + offset, 0.92, 0.96, 0.062, 0.057),
                    (0.50 + offset, 0.94, 1.06, 0.043, 0.039),
                    (0.48 + offset / 4, 0.88, 1.14, 0.007, 0.009),
                ],
                side,
            )
    eyes(0.118, 0.875, 0.57, 0.129, "wine", "amber", 19)


def mushroom():
    body((0, 1.40, 0.37))
    radial(
        "Pleated stem",
        "Body",
        "sand",
        [
            (0.42, 0.08, 0.10, 0),
            (0.45, 0.22, 0.20, -0.08),
            (0.59, 0.30, 0.31, -0.075),
            (0.85, 0.29, 0.28, 0),
            (1.11, 0.27, 0.25, 0.07),
            (1.37, 0.31, 0.29, 0.07),
            (1.45, 0.23, 0.24, 0.06),
        ],
        7,
        0.11,
    )
    radial(
        "Folded gills",
        "Head",
        "lavender",
        [
            (1.29, 0.27, 0.25, 0.07),
            (1.34, 0.45, 0.36, 0.02),
            (1.41, 0.68, 0.54, -0.01),
            (1.46, 0.79, 0.65, -0.02),
            (1.53, 0.76, 0.62, -0.012),
        ],
        32,
        0.051,
    )
    radial(
        "Fly agaric cap",
        "Head",
        "ruby",
        [
            (1.43, 0.704, 0.58, -0.02),
            (1.50, 0.80, 0.66, -0.02),
            (1.62, 0.82, 0.67, -0.04),
            (1.77, 0.74, 0.61, -0.08),
            (1.94, 0.55, 0.47, -0.14),
            (2.05, 0.31, 0.30, -0.19),
            (2.10, 0.026, 0.028, -0.23),
        ],
        5,
        0.065,
    )
    for i in range(17):
        angle = i * 2.39996
        level = (i % 3) / 2
        x = (0.62 - 0.32 * level) * cos(angle)
        z = -0.08 - 0.10 * level + (0.5 - 0.26 * level) * sin(angle)
        y = 1.835 + 0.182 * level
        size = 0.095 + 0.073 * sin(i * 3.3) ** 2
        ellipse(
            "Cap scale",
            "Head",
            "sand",
            (x, y, z),
            (size, size * 0.40, size * 0.80),
            19 * cos(angle),
        )
    for side, tag in SIDES:
        arm = tag + "Arm"
        joint(arm, "Body", (side * 0.22, 0.88, 0.01))
        sweep(
            "Root arm",
            arm,
            "sand",
            [
                (0.20, 0.88, 0.01, 0.131, 0.142),
                (0.33, 0.86, 0.04, 0.114, 0.126),
                (0.49, 0.92, 0.16, 0.092, 0.107),
                (0.57, 1.09, 0.26, 0.074, 0.074),
                (0.52, 1.20, 0.31, 0.026, 0.031),
            ],
            side,
            guide=(0, 0, 1),
        )
        for i in range(3):
            sweep(
                "Rootlet",
                "Body",
                "gold",
                [
                    (0.17 + i * 0.054, 0.65, 0.095 - i * 0.13, 0.049, 0.048),
                    (0.25 + i * 0.059, 0.54, 0.16 - i * 0.13, 0.049, 0.043),
                    (0.34 + i * 0.063, 0.46, 0.19 - i * 0.15, 0.015, 0.015),
                ],
                side,
                sides=18,
            )
    eyes(0.142, 1.24, 0.315, 0.167, "wine", "leaf", -6)
    sweep(
        "Stem smile",
        "Head",
        "wine",
        [
            (-0.074, 1.101, 0.342, 0.011, 0.011),
            (0, 1.081, 0.351, 0.016, 0.012),
            (0.083, 1.112, 0.341, 0.011, 0.010),
        ],
        guide=(0, 1, 0),
    )


def cobra():
    body((0, 1.68, 0.36))
    joint("Tail", "Body", (-0.39, 0.16, -0.42))
    joint("Jaw", "Head", (0, 1.60, 0.40))
    sweep(
        "Ground coil and raised neck",
        "Body",
        "moss",
        [
            (-0.46, 0.14, -0.52, 0.11, 0.123),
            (-0.61, 0.18, -0.10, 0.14, 0.16),
            (-0.37, 0.17, 0.37, 0.17, 0.148),
            (0.19, 0.16, 0.38, 0.19, 0.148),
            (0.57, 0.18, 0.03, 0.166, 0.145),
            (0.38, 0.21, -0.37, 0.17, 0.145),
            (0.02, 0.42, -0.24, 0.176, 0.158),
            (-0.13, 0.72, -0.03, 0.162, 0.15),
            (-0.10, 1.05, 0.13, 0.175, 0.17),
            (-0.035, 1.39, 0.19, 0.217, 0.173),
            (0, 1.68, 0.29, 0.231, 0.179),
            (0, 1.83, 0.35, 0.178, 0.135),
        ],
        guide=(0, 0, 1),
        sides=64,
    )
    sweep(
        "Tapered coil tip",
        "Tail",
        "moss",
        [
            (-0.43, 0.15, -0.50, 0.101, 0.105),
            (-0.18, 0.11, -0.69, 0.083, 0.092),
            (0.19, 0.086, -0.79, 0.066, 0.079),
            (0.41, 0.073, -0.76, 0.05, 0.065),
            (0.58, 0.091, -0.58, 0.016, 0.021),
            (0.56, 0.11, -0.48, 0.007, 0.008),
        ],
        guide=(0, 1, 0),
    )
    for side, tag in SIDES:
        hood = tag + "Wing"
        joint(hood, "Body", (side * 0.12, 1.30, 0.18))
        sweep(
            "Expanded hood",
            hood,
            "moss",
            [
                (0.11, 1.33, 0.173, 0.455, 0.143),
                (0.28, 1.37, 0.19, 0.432, 0.135),
                (0.45, 1.41, 0.213, 0.349, 0.077),
                (0.58, 1.44, 0.24, 0.227, 0.041),
                (0.64, 1.49, 0.27, 0.115, 0.02),
                (0.66, 1.52, 0.28, 0.022, 0.008),
            ],
            side,
            guide=(0, 1, 0),
            sides=64,
        )
        for i in range(11):
            t = i / 10
            y = 1.04 + 0.68 * t
            sweep(
                "Hood scale rib",
                hood,
                "leaf",
                [
                    (0.19, y, 0.30, 0.019, 0.017),
                    (0.38 + 0.12 * sin(pi * t), y + 0.05, 0.31, 0.02, 0.019),
                    (0.40 + 0.22 * sin(pi * t), y + 0.092, 0.285, 0.009, 0.009),
                ],
                side,
                guide=(0, 0, 1),
                sides=18,
            )
        sweep(
            "Hood eye marking",
            hood,
            "gold",
            [
                (0.332, 1.39, 0.312, 0.021, 0.02),
                (0.384, 1.49, 0.326, 0.047, 0.023),
                (0.46, 1.53, 0.31, 0.055, 0.025),
                (0.522, 1.52, 0.302, 0.021, 0.015),
            ],
            side,
        )
    for i in range(12):
        y = 0.63 + 0.077 * i
        z = 0.064 + 0.27 * sin((i + 2) * 0.108)
        sweep(
            "Ventral scale",
            "Body",
            "gold",
            [
                (-0.226, y + 0.027, z, 0.026, 0.015),
                (-0.082, y, z + 0.081, 0.044, 0.026),
                (0.036, y - 0.005, z + 0.078, 0.038, 0.029),
                (0.112, y + 0.025, z + 0.005, 0.025, 0.014),
            ],
            guide=(0, 1, 0),
            sides=20,
        )
    sweep(
        "Brow and snout",
        "Head",
        "leaf",
        [
            (0, 1.76, 0.22, 0.172, 0.154),
            (0, 1.76, 0.37, 0.253, 0.167),
            (0, 1.70, 0.55, 0.208, 0.10),
            (0, 1.67, 0.64, 0.134, 0.055),
        ],
        sides=52,
    )
    sweep(
        "Lower jaw",
        "Jaw",
        "sand",
        [
            (0, 1.61, 0.32, 0.17, 0.079),
            (0, 1.59, 0.51, 0.197, 0.056),
            (0, 1.62, 0.64, 0.126, 0.034),
        ],
    )
    eyes(0.135, 1.75, 0.555, 0.145, "moss", "amber", 18)
    for side, _ in SIDES:
        ellipse(
            "Nostril",
            "Head",
            "moss",
            (side * 0.069, 1.706, 0.64),
            (0.033, 0.024, 0.025),
        )


def turtle():
    body((0, 1.02, 0.64))
    armored_legs(
        (0.34, 0.52, 0.35), (0.57, 0.43, 0.49), (0.56, 0.040, 0.59), "moss", "teal", 3
    )
    radial(
        "Plastron",
        "Body",
        "sand",
        [
            (0.36, 0.26, 0.38, -0.08),
            (0.40, 0.47, 0.59, -0.09),
            (0.56, 0.64, 0.76, -0.085),
            (0.72, 0.65, 0.77, -0.08),
            (0.77, 0.62, 0.72, -0.08),
        ],
        8,
        0.019,
    )
    radial(
        "Carapace",
        "Body",
        "moss",
        [
            (0.68, 0.59, 0.73, -0.08),
            (0.77, 0.67, 0.80, -0.08),
            (0.88, 0.67, 0.79, -0.105),
            (1.17, 0.60, 0.70, -0.137),
            (1.44, 0.44, 0.55, -0.153),
            (1.62, 0.25, 0.34, -0.16),
            (1.69, 0.042, 0.041, -0.149),
        ],
        8,
        0.024,
    )
    radial(
        "Shell lip",
        "Body",
        "gold",
        [
            (0.71, 0.628, 0.763, -0.08),
            (0.744, 0.674, 0.793, -0.078),
            (0.795, 0.683, 0.806, -0.094),
            (0.87, 0.666, 0.79, -0.103),
        ],
        8,
        0.027,
    )
    for i in range(10):
        angle = i * tau / 10
        x, z = cos(angle), sin(angle)
        sweep(
            "Shell seam",
            "Body",
            "teal",
            [
                (0.661 * x, 0.860, -0.105 + 0.79 * z, 0.019, 0.013),
                (0.611 * x, 1.163, -0.137 + 0.704 * z, 0.020, 0.018),
                (0.457 * x, 1.444, -0.157 + 0.562 * z, 0.024, 0.013),
                (0.238 * x, 1.634, -0.164 + 0.326 * z, 0.016, 0.013),
                (0.123 * x, 1.680, -0.153 + 0.143 * z, 0.010, 0.008),
            ],
            guide=(0, 1, 0),
            sides=24,
        )
        x, z = cos(angle + 0.21), sin(angle + 0.21)
        sweep(
            "Raised scute",
            "Body",
            "leaf",
            [
                (0.542 * x, 1.14, -0.141 + 0.649 * z, 0.025, 0.019),
                (0.505 * x, 1.295, -0.148 + 0.607 * z, 0.081, 0.052),
                (0.405 * x, 1.460, -0.155 + 0.473 * z, 0.073, 0.046),
                (0.282 * x, 1.584, -0.162 + 0.368 * z, 0.013, 0.009),
            ],
            guide=(-z, 0, x),
            sides=34,
        )
    joint("Jaw", "Head", (0, 0.93, 0.77))
    sweep(
        "Wrinkled neck",
        "Head",
        "moss",
        [
            (0, 0.63, 0.50, 0.227, 0.186),
            (0, 0.75, 0.63, 0.194, 0.207),
            (0, 0.99, 0.73, 0.192, 0.168),
            (0, 1.11, 0.80, 0.154, 0.128),
        ],
    )
    sweep(
        "Hooked beak",
        "Head",
        "leaf",
        [
            (0, 1.13, 0.63, 0.153, 0.138),
            (0, 1.14, 0.79, 0.241, 0.185),
            (0, 1.12, 0.94, 0.224, 0.137),
            (0, 1.08, 1.07, 0.159, 0.078),
            (0, 1.025, 1.12, 0.052, 0.032),
        ],
        sides=52,
    )
    sweep(
        "Horn lower beak",
        "Jaw",
        "sand",
        [
            (0, 1.00, 0.72, 0.154, 0.105),
            (0, 0.978, 0.92, 0.182, 0.053),
            (0, 1.015, 1.095, 0.103, 0.03),
        ],
    )
    eyes(0.158, 1.173, 0.945, 0.144, "moss", "gold", 14)
    joint("Tail", "Body", (0, 0.54, -0.66))
    sweep(
        "Turtle tail",
        "Tail",
        "teal",
        [
            (0, 0.54, -0.68, 0.142, 0.118),
            (0, 0.47, -0.89, 0.084, 0.061),
            (0.063, 0.51, -1.09, 0.029, 0.034),
            (0.12, 0.56, -1.13, 0.009, 0.010),
        ],
    )


def bat_membrane(group, side):
    # 指先の間で後縁が食い込み、各指の輪郭が残る。
    edges = [
        (0.19, 1.47, 0.84, 0.11),
        (0.36, 1.68, 0.72, 0.23),
        (0.47, 1.88, 1.03, 0.20),
        (0.58, 2.01, 0.94, 0.13),
        (0.69, 1.94, 1.36, 0.14),
        (0.80, 1.86, 1.24, 0.10),
        (0.88, 1.77, 1.56, 0.035),
        (0.96, 1.643, 1.627, -0.015),
    ]
    vertices = []
    for x, leading, trailing, z in edges:
        vertices.extend(
            (side * x, y, z + inset)
            for y, inset in (
                (leading, 0),
                ((leading + trailing) / 2, 0.080),
                (trailing, 0),
                (trailing, -0.014),
                ((leading + trailing) / 2, 0.054),
                (leading, -0.015),
            )
        )
    faces = [tuple(reversed(range(6)))]
    for offset in range(0, len(vertices) - 6, 6):
        for i in range(6):
            a = offset + i
            b = offset + (i + 1) % 6
            faces.append((a, b, b + 6, a + 6))
    faces.append(tuple(range(len(vertices) - 6, len(vertices))))
    if side < 0:
        faces = [tuple(reversed(face)) for face in faces]
    mesh("Scalloped flight membrane", group, "wine", vertices, faces, True)
    for finger in (1, 3, 5, 7):
        x, leading, trailing, z = edges[finger]
        sweep(
            "Wing finger",
            group,
            "violet",
            [
                (0.23, 1.44, 0.166, 0.043, 0.036),
                (
                    0.23 + (x - 0.23) * 0.55,
                    (leading + trailing) / 2 + 0.13,
                    z + 0.075,
                    0.030,
                    0.027,
                ),
                (x * 0.93, trailing + 0.115, z + 0.073, 0.019, 0.019),
                (
                    x,
                    trailing,
                    z,
                    0.007 if finger == 7 else 0.014,
                    0.008 if finger == 7 else 0.014,
                ),
            ],
            side,
            guide=(0, 0, 1),
            sides=24,
        )
    sweep(
        "Wing leading tendon",
        group,
        "lavender",
        [
            (x, y, z, 0.049 - i * 0.006, 0.048 - i * 0.005)
            for i, (x, y, _, z) in enumerate(edges)
        ],
        side,
        guide=(0, 0, 1),
    )


def bat():
    body((0, 1.52, 0.16))
    joint("Jaw", "Head", (0, 1.39, 0.27))
    radial(
        "Fur mantle",
        "Body",
        "slate",
        [
            (0.57, 0.015, 0.026, -0.055),
            (0.65, 0.142, 0.13, -0.089),
            (0.90, 0.225, 0.19, -0.068),
            (1.20, 0.29, 0.22, -0.033),
            (1.39, 0.253, 0.232, 0.012),
            (1.50, 0.138, 0.113, 0.032),
        ],
        9,
        0.044,
        64,
    )
    radial(
        "Throat ruff",
        "Head",
        "lavender",
        [
            (1.15, 0.105, 0.129, 0.094),
            (1.22, 0.185, 0.177, 0.120),
            (1.34, 0.262, 0.225, 0.147),
            (1.43, 0.22, 0.191, 0.14),
        ],
        8,
        0.071,
        64,
    )
    sweep(
        "Short bat muzzle",
        "Head",
        "violet",
        [
            (0, 1.51, 0.097, 0.214, 0.224),
            (0, 1.54, 0.260, 0.279, 0.225),
            (0, 1.51, 0.391, 0.192, 0.141),
            (0, 1.46, 0.472, 0.105, 0.060),
        ],
        sides=50,
    )
    sweep(
        "Soft lower lip",
        "Jaw",
        "slate",
        [
            (0, 1.352, 0.28, 0.131, 0.079),
            (0, 1.349, 0.412, 0.129, 0.053),
            (0, 1.388, 0.478, 0.083, 0.035),
        ],
    )
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * 0.19, 1.33, 0.045))
        bat_membrane(wing, side)
        ear = tag + "Ear"
        joint(ear, "Head", (side * 0.15, 1.68, 0.23))
        sweep(
            "Long ear shell",
            ear,
            "violet",
            [
                (0.164, 1.63, 0.225, 0.105, 0.081),
                (0.228, 1.79, 0.224, 0.123, 0.077),
                (0.268, 1.96, 0.199, 0.101, 0.063),
                (0.251, 2.095, 0.165, 0.062, 0.043),
                (0.19, 2.151, 0.188, 0.020, 0.016),
            ],
            side,
        )
        sweep(
            "Acoustic ear lining",
            ear,
            "lavender",
            [
                (0.205, 1.74, 0.277, 0.073, 0.041),
                (0.248, 1.87, 0.276, 0.088, 0.034),
                (0.255, 2.013, 0.253, 0.068, 0.024),
                (0.194, 2.115, 0.205, 0.015, 0.013),
            ],
            side,
        )
        sweep(
            "Bat fang",
            "Head",
            "porcelain",
            [
                (0.096, 1.419, 0.459, 0.027, 0.030),
                (0.102, 1.37, 0.46, 0.019, 0.020),
                (0.095, 1.334, 0.443, 0.007, 0.007),
            ],
            side,
            sides=20,
        )
    eyes(0.150, 1.570, 0.410, 0.181, "slate", "violet", 8)
    ellipse("Nose", "Head", "wine", (0, 1.477, 0.493), (0.122, 0.089, 0.053))


def squid():
    body((0, 1.27, 0.34))
    radial(
        "Arrow mantle",
        "Body",
        "ruby",
        [
            (1.21, 0.20, 0.20, 0.07),
            (1.35, 0.27, 0.25, 0.02),
            (1.55, 0.285, 0.275, -0.03),
            (1.78, 0.254, 0.233, -0.18),
            (1.98, 0.149, 0.163, -0.35),
            (2.105, 0.022, 0.037, -0.52),
        ],
        5,
        0.021,
        80,
    )
    sweep(
        "Ocular hood",
        "Head",
        "wine",
        [
            (0, 1.36, -0.137, 0.138, 0.131),
            (0, 1.30, 0.082, 0.271, 0.196),
            (0, 1.27, 0.29, 0.291, 0.216),
            (0, 1.23, 0.48, 0.232, 0.156),
            (0, 1.19, 0.58, 0.122, 0.073),
        ],
        sides=60,
    )
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * 0.16, 1.80, -0.25))
        sweep(
            "Mantle wing",
            wing,
            "ruby",
            [
                (0.14, 1.83, -0.244, 0.235, 0.090),
                (0.285, 1.845, -0.29, 0.245, 0.062),
                (0.415, 1.868, -0.345, 0.238, 0.037),
                (0.553, 1.85, -0.390, 0.154, 0.025),
                (0.686, 1.79, -0.426, 0.072, 0.015),
                (0.748, 1.732, -0.453, 0.011, 0.008),
            ],
            side,
            guide=(0, 1, 0.65),
            sides=48,
        )
        arm = tag + "Arm"
        joint(arm, "Body", (side * 0.17, 1.13, 0.28))
        for i in range(4):
            sweep(
                "Short recurved arm",
                arm,
                "ruby" if i % 2 else "gold",
                [
                    (0.058 + 0.053 * i, 1.17, 0.31 - 0.113 * i, 0.066, 0.069),
                    (0.10 + 0.067 * i, 0.963, 0.426 - 0.123 * i, 0.075, 0.069),
                    (
                        0.19 + 0.077 * i,
                        0.712 + 0.028 * i,
                        0.496 - 0.126 * i,
                        0.056,
                        0.058,
                    ),
                    (
                        0.31 + 0.070 * i,
                        0.580 + 0.051 * i,
                        0.489 - 0.133 * i,
                        0.034,
                        0.032,
                    ),
                    (
                        0.43 + 0.051 * i,
                        0.610 + 0.073 * i,
                        0.445 - 0.14 * i,
                        0.016,
                        0.014,
                    ),
                    (
                        0.47 + 0.056 * i,
                        0.703 + 0.076 * i,
                        0.394 - 0.149 * i,
                        0.006,
                        0.007,
                    ),
                ],
                side,
            )
        sweep(
            "Long hunting tentacle",
            arm,
            "wine",
            [
                (0.22, 1.18, 0.223, 0.08, 0.091),
                (0.36, 1.02, 0.36, 0.079, 0.075),
                (0.54, 0.76, 0.52, 0.065, 0.059),
                (0.69, 0.54, 0.64, 0.052, 0.048),
                (0.84, 0.60, 0.70, 0.082, 0.058),
                (0.909, 0.79, 0.74, 0.076, 0.047),
                (0.879, 0.93, 0.76, 0.017, 0.014),
            ],
            side,
        )
        for i in range(5):
            ellipse(
                "Hunting cup",
                arm,
                "sand",
                (
                    side * (0.849 + 0.031 * sin(i * 0.62)),
                    0.623 + 0.048 * i,
                    0.748 + 0.009 * i,
                ),
                (0.061, 0.043, 0.032),
                side * 28,
            )
    eyes(0.145, 1.312, 0.465, 0.218, "wine", "amber", 12)
    sweep(
        "Beaked mouth",
        "Head",
        "visor",
        [
            (-0.075, 1.182, 0.568, 0.016, 0.016),
            (0, 1.167, 0.581, 0.026, 0.019),
            (0.075, 1.194, 0.568, 0.013, 0.013),
        ],
        guide=(0, 1, 0),
    )


def shark():
    body((0, 1.17, 0.39))
    joint("Jaw", "Head", (0, 1.00, 0.46))
    joint("Tail", "Body", (0, 1.17, -0.60))
    sweep(
        "Hydrodynamic trunk",
        "Body",
        "ocean",
        [
            (0, 1.14, -0.86, 0.070, 0.078),
            (0, 1.16, -0.68, 0.109, 0.132),
            (0, 1.17, -0.44, 0.202, 0.195),
            (0, 1.19, -0.14, 0.317, 0.278),
            (0, 1.24, 0.16, 0.361, 0.331),
            (0, 1.25, 0.40, 0.345, 0.287),
            (0, 1.22, 0.57, 0.286, 0.185),
        ],
        sides=72,
    )
    sweep(
        "White shark belly",
        "Body",
        "porcelain",
        [
            (0, 1.091, -0.76, 0.072, 0.039),
            (0, 1.057, -0.58, 0.141, 0.072),
            (0, 1.016, -0.24, 0.244, 0.118),
            (0, 1.012, 0.08, 0.305, 0.123),
            (0, 1.004, 0.35, 0.301, 0.095),
            (0, 1.021, 0.55, 0.262, 0.069),
        ],
        sides=54,
    )
    sweep(
        "Pointed shark snout",
        "Head",
        "ocean",
        [
            (0, 1.27, 0.29, 0.339, 0.278),
            (0, 1.25, 0.54, 0.318, 0.218),
            (0, 1.23, 0.67, 0.303, 0.156),
            (0, 1.235, 0.83, 0.243, 0.103),
            (0, 1.218, 0.932, 0.112, 0.059),
            (0, 1.216, 0.942, 0.025, 0.020),
        ],
        sides=62,
    )
    sweep(
        "Mouth recess",
        "Head",
        "wine",
        [
            (0, 1.056, 0.42, 0.281, 0.096),
            (0, 1.066, 0.64, 0.29, 0.094),
            (0, 1.086, 0.79, 0.245, 0.054),
            (0, 1.119, 0.864, 0.14, 0.036),
        ],
        sides=44,
    )
    sweep(
        "Lower white jaw",
        "Jaw",
        "porcelain",
        [
            (0, 1.011, 0.36, 0.306, 0.089),
            (0, 1.002, 0.54, 0.302, 0.085),
            (0, 0.993, 0.68, 0.26, 0.056),
            (0, 1.012, 0.806, 0.16, 0.045),
            (0, 1.037, 0.854, 0.083, 0.028),
        ],
        sides=54,
    )
    for i in range(-4, 5):
        x = 0.054 * i
        z = 0.836 - 0.163 * (i / 4) ** 2
        y = 1.122 - 0.066 * abs(i / 4)
        sweep(
            "Triangular tooth",
            "Head",
            "porcelain",
            [
                (x, y, z, 0.028, 0.016),
                (x, y - 0.018, z - 0.008, 0.025, 0.015),
                (x + 0.002, y - 0.048, z - 0.018, 0.006, 0.006),
            ],
            sides=18,
        )
    sweep(
        "Sickle dorsal fin",
        "Body",
        "ocean",
        [
            (0, 1.41, -0.19, 0.318, 0.116),
            (0, 1.59, -0.22, 0.260, 0.067),
            (0, 1.78, -0.294, 0.196, 0.047),
            (0, 1.94, -0.399, 0.115, 0.03),
            (0, 2.074, -0.506, 0.011, 0.010),
        ],
        guide=(0, 0, 1),
        sides=48,
    )
    sweep(
        "Caudal stem",
        "Tail",
        "ocean",
        [
            (0, 1.16, -0.60, 0.113, 0.129),
            (0.07, 1.15, -0.79, 0.088, 0.118),
            (0.159, 1.15, -0.974, 0.058, 0.130),
            (0.204, 1.18, -1.104, 0.033, 0.105),
        ],
        sides=42,
    )
    for direction, height in ((1, 0.69), (-1, 0.55)):
        sweep(
            "Forked caudal fin",
            "Tail",
            "ocean",
            [
                (0.163, 1.16, -1.006, 0.177, 0.052),
                (0.206, 1.16 + direction * height * 0.30, -1.082, 0.178, 0.058),
                (0.287, 1.16 + direction * height * 0.65, -1.165, 0.133, 0.044),
                (0.368, 1.16 + direction * height * 0.92, -1.269, 0.055, 0.022),
                (0.421, 1.16 + direction * height, -1.328, 0.009, 0.010),
            ],
            guide=(0, 0, 1),
            sides=48,
        )
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * 0.259, 1.10, 0.16))
        sweep(
            "Pectoral fin",
            wing,
            "teal",
            [
                (0.252, 1.06, 0.20, 0.251, 0.081),
                (0.426, 0.978, 0.101, 0.245, 0.067),
                (0.62, 0.869, -0.064, 0.183, 0.044),
                (0.795, 0.776, -0.248, 0.116, 0.027),
                (0.92, 0.740, -0.394, 0.012, 0.012),
            ],
            side,
            guide=(0, 0, 1),
            sides=56,
        )
        for i in range(5):
            z = 0.05 + i * 0.061
            sweep(
                "Gill",
                "Body",
                "teal",
                [
                    (0.323 + 0.005 * i, 1.172 + 0.016 * i, z, 0.014, 0.017),
                    (0.339 + 0.003 * i, 1.116, z + 0.018, 0.017, 0.017),
                    (0.302 + 0.008 * i, 1.044, z + 0.035, 0.011, 0.014),
                ],
                side,
                sides=20,
            )
    eyes(0.221, 1.28, 0.715, 0.154, "teal", "blue", 19)


MODELS = (crab, jellyfish, manta, scorpion, mushroom, cobra, turtle, bat, squid, shark)
