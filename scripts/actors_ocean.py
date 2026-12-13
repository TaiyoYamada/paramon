"""海辺と森に住む対戦相手（モデル11〜20）の造形。"""

from math import cos, pi, radians, sin, tau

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


def radial(name, group, material, rings, lobes=0, ripple=0, segments=96, drape=0):
    vertices = []
    for index in range(len(rings) - 1):
        for step in range(4):
            profile = radial_profile(rings, index, step / 4)
            vertices.extend(radial_ring(profile, lobes, ripple, segments, drape))
    vertices.extend(radial_ring(rings[-1], lobes, ripple, segments, drape))
    faces = [tuple(range(segments))]
    for offset in range(0, len(vertices) - segments, segments):
        for i in range(segments):
            a = offset + i
            b = offset + (i + 1) % segments
            faces.append((a, a + segments, b + segments, b))
    faces.append(tuple(reversed(range(len(vertices) - segments, len(vertices)))))
    mesh(name, group, material, vertices, faces, True)


def radial_profile(rings, index, t):
    start, end = rings[index : index + 2]
    before = rings[max(index - 1, 0)]
    after = rings[min(index + 2, len(rings) - 1)]
    profile = []
    for a, b, c, d in zip(before, start, end, after):
        first = (c - a) / 2
        second = a - 2.5 * b + 2 * c - d / 2
        third = (-a + 3 * b - 3 * c + d) / 2
        profile.append(b + t * (first + t * (second + t * third)))
    return tuple(profile)


def radial_ring(ring, lobes, ripple, segments, drape):
    return [
        radial_point(ring, lobes, ripple, drape, index * tau / segments)
        for index in range(segments)
    ]


def radial_point(ring, lobes, ripple, drape, angle):
    y, rx, rz, z = ring
    radius = 1 + ripple * cos(lobes * angle)
    fold = 0.51 * cos(angle + 0.19) + 0.31 * sin(3 * angle + 0.65)
    fold += 0.18 * cos(5 * angle)
    return (
        rx * radius * cos(angle),
        y + drape * min(rx / 0.72, 1) ** 2 * fold,
        z + rz * radius * sin(angle),
    )


def eye_surface(name, material, center, shape, yaw, slope, pinch):
    x, y, z = center
    width, height, depth = shape
    outward_x, outward_z = cos(yaw), -sin(yaw)
    forward_x, forward_z = sin(yaw), cos(yaw)
    vertices = []
    segments = 24
    for radius, rise in ((1, 0), (0.92, 0.45), (0.70, 0.77), (0.38, 0.94)):
        for index in range(segments):
            angle = index * tau / segments
            across = width * radius * cos(angle)
            vertical = height * radius * sin(angle)
            vertical *= 1 - pinch + pinch * abs(sin(angle))
            vertices.append(
                (
                    x + outward_x * across + forward_x * depth * rise,
                    y + vertical + slope * across,
                    z + outward_z * across + forward_z * depth * rise,
                )
            )
    vertices.append((x + forward_x * depth, y, z + forward_z * depth))
    faces = [tuple(reversed(range(segments)))]
    for row in range(3):
        for index in range(segments):
            a = row * segments + index
            b = row * segments + (index + 1) % segments
            faces.append((a, b, b + segments, a + segments))
    for index in range(segments):
        faces.append(
            (3 * segments + index, 3 * segments + (index + 1) % segments, 4 * segments)
        )
    mesh(name, "Head", material, vertices, faces, True)


def eye(
    side,
    center,
    size,
    rim,
    iris,
    *,
    yaw=12,
    slope=0,
    pinch=0.4,
    pupil=(0.54, 0.73),
    white="porcelain",
    lower=0,
):
    x, y, z = center
    width, height, depth = size
    yaw = side * radians(yaw)
    slope *= side
    eye_surface(
        "Orbital fold",
        rim,
        (side * x, y - height * lower, z),
        (width * 1.20, height * 1.22, depth * 0.67),
        yaw,
        slope,
        pinch,
    )
    eye_surface(
        "Eye surface",
        white,
        (side * x, y, z),
        size,
        yaw,
        slope,
        pinch,
    )
    iris_x = side * (x - width * 0.10) + sin(yaw) * depth * 0.81
    iris_y = y - height * 0.043
    iris_z = z + cos(yaw) * depth * 0.81
    eye_surface(
        "Iris",
        "iris_" + iris,
        (iris_x, iris_y, iris_z),
        (width * 0.74, height * 0.90, depth * 0.32),
        yaw,
        slope * 0.30,
        0.09,
    )
    eye_surface(
        "Pupil",
        "visor",
        (iris_x + sin(yaw) * depth * 0.28, iris_y, iris_z + cos(yaw) * depth * 0.28),
        (width * pupil[0], height * pupil[1], depth * 0.16),
        yaw,
        slope * 0.24,
        0.05,
    )
    ellipse(
        "Corneal highlight",
        "Head",
        "porcelain",
        (
            iris_x + sin(yaw) * depth * 1.1 - width * 0.18,
            iris_y + height * 0.38,
            iris_z + cos(yaw) * depth * 0.48,
        ),
        (width * 0.30, height * 0.32, depth * 0.24),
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
    sweep(
        "Mandible seam",
        "Head",
        "wine",
        [
            (-0.13, 0.95, 0.452, 0.012, 0.009),
            (-0.061, 0.93, 0.474, 0.017, 0.013),
            (0, 0.921, 0.476, 0.017, 0.012),
            (0.072, 0.931, 0.468, 0.016, 0.011),
            (0.13, 0.96, 0.453, 0.009, 0.008),
        ],
        guide=(0, 1, 0),
        sides=16,
    )
    for side, tag in SIDES:
        eye_y = 1.52 + side * 0.032
        sweep(
            "Eyestalk",
            "Head",
            "gold",
            [
                (0.16, 0.99, 0.37, 0.083, 0.074),
                (0.19, 1.17, 0.42, 0.070, 0.057),
                (0.23, 1.36, 0.48, 0.058, 0.056),
                (0.257, eye_y - 0.04, 0.525, 0.079, 0.064),
                (0.266, eye_y + 0.040, 0.557, 0.056, 0.047),
            ],
            side,
        )
        eye(
            side,
            (0.266, eye_y, 0.573),
            (0.075, 0.069, 0.041),
            "ruby",
            "gold",
            yaw=18,
            slope=-0.19,
            pinch=0.16,
            pupil=(0.43, 0.78),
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
                (0.75, 1.06, 0.42, 0.111, 0.106),
                (0.77, 1.16, 0.47, 0.12, 0.131),
            ],
            side,
        )
        sweep(
            "Pincer palm",
            claw,
            "orange",
            [
                (0.75, 1.05, 0.44, 0.095, 0.104),
                (0.79, 1.29, 0.51, 0.22, 0.179),
                (0.79, 1.47, 0.55, 0.204, 0.151),
                (0.775, 1.55, 0.57, 0.143, 0.128),
            ],
            side,
        )
        for x, end, color in ((0.925, 0.755, "orange"), (0.626, 0.738, "ruby")):
            sweep(
                "Hooked pincer finger",
                claw,
                color,
                [
                    (x, 1.41, 0.55, 0.126, 0.129),
                    (x, 1.61, 0.57, 0.108, 0.10),
                    ((2 * x + end) / 3, 1.76, 0.61, 0.069, 0.064),
                    (end, 1.83 if x > 0.7 else 1.73, 0.66, 0.010, 0.012),
                ],
                side,
            )
            for i in range(3):
                sweep(
                    "Pincer tooth",
                    claw,
                    "gold",
                    [
                        (x, 1.52 + i * 0.064, 0.64, 0.042, 0.041),
                        (
                            x + (0.066 if x < 0.7 else -0.073),
                            1.56 + i * 0.061,
                            0.65,
                            0.008,
                            0.010,
                        ),
                    ],
                    side,
                    guide=(0, 0, 1),
                    sides=16,
                )


def jellyfish():
    body((0, 1.56, 0.42))
    radial(
        "Scalloped bell",
        "Head",
        "violet",
        [
            (1.30, 0.44, 0.43, 0),
            (1.33, 0.58, 0.49, 0),
            (1.42, 0.65, 0.55, 0),
            (1.61, 0.61, 0.495, -0.015),
            (1.77, 0.49, 0.394, -0.034),
            (1.89, 0.26, 0.218, -0.06),
            (1.934, 0.035, 0.027, -0.065),
        ],
        8,
        0.047,
        drape=0.018,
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
        8,
        0.048,
        drape=0.018,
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
        8,
        0.105,
        drape=0.013,
    )
    for side, tag in SIDES:
        group = tag + "Arm"
        joint(group, "Body", (side * 0.24, 1.30, 0))
        eye(
            side,
            (0.228, 1.621, 0.451),
            (0.077, 0.060, 0.042),
            "wine",
            "violet",
            yaw=22,
            slope=0.14,
            pinch=0.24,
            pupil=(0.49, 0.72),
        )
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
                    (x + 0.064, 1.18, z + 0.062, 0.077, 0.028),
                    (x + 0.023, 1.02, z + 0.089, 0.052, 0.021),
                    (x - 0.080, 1.28 - length * 0.55, z + 0.04, 0.047, 0.014),
                    (x + 0.01, 1.28 - length * 0.82, z - 0.045, 0.024, 0.014),
                    (x + 0.10, 1.28 - length, z - 0.12, 0.006, 0.005),
                ],
                side,
            )
    for i in range(8):
        angle = i * tau / 8
        wave = cos(angle)
        crest = sin(angle)
        sweep(
            "Bell rib",
            "Head",
            "lavender",
            [
                (0.635 * wave, 1.46, 0.539 * crest - 0.014, 0.019, 0.013),
                (0.575 * wave, 1.60, 0.477 * crest - 0.018, 0.019, 0.010),
                (0.465 * wave, 1.75, 0.395 * crest - 0.035, 0.014, 0.009),
                (0.241 * wave, 1.88, 0.192 * crest - 0.055, 0.006, 0.004),
            ],
            sides=20,
        )
    sweep(
        "Bell smile",
        "Head",
        "wine",
        [
            (-0.080, 1.529, 0.518, 0.010, 0.010),
            (0.008, 1.493, 0.549, 0.014, 0.015),
            (0.091, 1.534, 0.510, 0.009, 0.010),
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
    sweep(
        "Broad upper lip",
        "Head",
        "ocean",
        [
            (-0.248, 1.35, 0.57, 0.029, 0.044),
            (-0.15, 1.34, 0.678, 0.045, 0.049),
            (0, 1.33, 0.725, 0.039, 0.034),
            (0.15, 1.34, 0.678, 0.045, 0.049),
            (0.248, 1.35, 0.57, 0.029, 0.044),
        ],
        guide=(0, 1, 0),
    )
    sweep(
        "Grazing mouth",
        "Head",
        "teal",
        [
            (-0.196, 1.304, 0.652, 0.011, 0.014),
            (-0.107, 1.295, 0.715, 0.020, 0.015),
            (0, 1.29, 0.735, 0.023, 0.017),
            (0.106, 1.296, 0.713, 0.020, 0.014),
            (0.196, 1.307, 0.654, 0.011, 0.012),
        ],
        guide=(0, 1, 0),
        sides=18,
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
                (0.36, 1.35, 0.771, 0.052, 0.052),
                (0.304, 1.413, 0.823, 0.023, 0.025),
            ],
            side,
        )
        sweep(
            "Jugal ridge",
            "Head",
            "ocean",
            [
                (0.139, 1.425, 0.452, 0.062, 0.055),
                (0.203, 1.485, 0.526, 0.079, 0.073),
                (0.254, 1.490, 0.581, 0.067, 0.063),
                (0.330, 1.405, 0.588, 0.044, 0.031),
            ],
            side,
            guide=(0, 1, 0),
        )
        eye(
            side,
            (0.234, 1.514, 0.618),
            (0.086, 0.053, 0.039),
            "ocean",
            "blue",
            yaw=28,
            slope=-0.29,
            pinch=0.58,
            pupil=(0.41, 0.63),
        )
        sweep(
            "Leading edge ray",
            wing,
            "ocean",
            [
                (0.369, 1.39, 0.359, 0.024, 0.032),
                (0.539, 1.47, 0.239, 0.033, 0.026),
                (0.705, 1.60, 0.071, 0.021, 0.018),
                (0.846, 1.747, -0.194, 0.007, 0.009),
            ],
            side,
            guide=(0, 0, 1),
            sides=22,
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
        "Front carapace",
        "Head",
        "sand",
        [
            (0, 0.71, 0.29, 0.233, 0.138),
            (0, 0.80, 0.43, 0.267, 0.175),
            (0, 0.788, 0.55, 0.224, 0.124),
            (0, 0.749, 0.668, 0.132, 0.066),
            (0, 0.736, 0.704, 0.055, 0.026),
        ],
    )
    for side, tag in SIDES:
        sweep(
            "Raised median carapace",
            "Head",
            "wine",
            [
                (0.047, 0.899, 0.459, 0.025, 0.026),
                (0.092, 0.937, 0.531, 0.056, 0.046),
                (0.149, 0.923, 0.588, 0.065, 0.054),
                (0.191, 0.850, 0.623, 0.037, 0.038),
            ],
            side,
            guide=(0, 1, 0),
        )
        eye(
            side,
            (0.136, 0.897, 0.630),
            (0.068, 0.044, 0.036),
            "wine",
            "amber",
            yaw=22,
            slope=0.37,
            pinch=0.57,
            pupil=(0.42, 0.67),
            white="sand",
        )
        sweep(
            "Chelicera",
            "Head",
            "wine",
            [
                (0.141, 0.772, 0.594, 0.046, 0.043),
                (0.102, 0.736, 0.644, 0.045, 0.035),
                (0.074, 0.697, 0.698, 0.039, 0.028),
                (0.045, 0.682, 0.714, 0.015, 0.012),
            ],
            side,
            sides=20,
        )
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
            (1.344, 0.247, 0.263, 0.065),
            (1.358, 0.398, 0.357, 0.048),
            (1.405, 0.62, 0.499, 0.012),
            (1.451, 0.75, 0.628, -0.024),
            (1.496, 0.78, 0.659, -0.031),
        ],
        24,
        0.047,
        drape=0.15,
    )
    rings = [
        (1.456, 0.737, 0.619, -0.021),
        (1.505, 0.811, 0.682, -0.046),
        (1.586, 0.808, 0.688, -0.074),
        (1.704, 0.718, 0.644, -0.11),
        (1.818, 0.576, 0.548, -0.156),
        (1.927, 0.421, 0.403, -0.20),
        (2.018, 0.245, 0.256, -0.228),
        (2.05, 0.028, 0.028, -0.245),
    ]
    radial("Wind-shaped cap", "Head", "ruby", rings, 5, 0.035, drape=0.15)
    for ring, angle, span, rises in (
        (2, 0.70, 0.14, 0.031),
        (2, 2.40, 0.095, 0.025),
        (2, 3.13, 0.113, 0.021),
        (3, 1.45, 0.135, 0.039),
        (3, 4.39, 0.16, 0.033),
        (3, 5.38, 0.12, 0.024),
        (4, 0.22, 0.103, 0.029),
        (4, 2.03, 0.185, 0.038),
        (4, 3.24, 0.116, 0.030),
        (5, 1.05, 0.14, 0.031),
        (5, 4.09, 0.095, 0.023),
        (5, 5.72, 0.182, 0.039),
        (6, 2.72, 0.16, 0.026),
    ):
        sections = []
        flake_profile = (
            (-1, 0.22, 0.37),
            (-0.38, 1, 1),
            (0.38, 0.72, 0.84),
            (1, 0.16, 0.32),
        )
        for delta, width, height in flake_profile:
            theta = angle + delta * span
            x, y, z = radial_point(rings[ring], 5, 0.035, 0.15, theta)
            sections.append(
                (
                    x + rises * cos(theta) * 0.32,
                    y + rises * 0.30,
                    z + rises * sin(theta) * 0.32,
                    rises * width,
                    rises * height,
                )
            )
        sweep(
            "Weathered cap flake",
            "Head",
            "sand",
            sections,
            guide=(0, 1, 0),
            sides=16,
        )
    for side, tag in SIDES:
        eye(
            side,
            (0.143, 1.249 + side * 0.016, 0.303),
            (0.072, 0.061, 0.039),
            "sand",
            "leaf",
            yaw=22,
            slope=-0.17,
            pinch=0.14,
            pupil=(0.49, 0.75),
            white="sand",
        )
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
        for i in range(8):
            t = i / 7
            y = 1.04 + 0.68 * t
            bow = sin(pi * t)
            sweep(
                "Hood scale rib",
                hood,
                "leaf",
                [
                    (0.168, y - 0.015, 0.272 + 0.030 * bow, 0.022, 0.012),
                    (0.36 + 0.103 * bow, y + 0.035, 0.262 + 0.045 * bow, 0.027, 0.012),
                    (0.39 + 0.22 * bow, y + 0.105, 0.245 + 0.035 * bow, 0.008, 0.006),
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
            (0, 1.75, 0.23, 0.17, 0.151),
            (0, 1.767, 0.395, 0.237, 0.139),
            (0, 1.717, 0.548, 0.204, 0.096),
            (0, 1.673, 0.658, 0.154, 0.054),
            (0, 1.66, 0.692, 0.095, 0.031),
        ],
        sides=52,
    )
    sweep(
        "Lower jaw",
        "Jaw",
        "sand",
        [
            (0, 1.61, 0.32, 0.17, 0.079),
            (0, 1.606, 0.521, 0.190, 0.047),
            (0, 1.624, 0.664, 0.137, 0.032),
            (0, 1.639, 0.695, 0.079, 0.018),
        ],
    )
    for side, _ in SIDES:
        sweep(
            "Supraocular scale",
            "Head",
            "moss",
            [
                (0.113, 1.826, 0.555, 0.029, 0.027),
                (0.169, 1.850, 0.530, 0.035, 0.031),
                (0.227, 1.823, 0.465, 0.038, 0.029),
            ],
            side,
            guide=(0, 1, 0),
            sides=22,
        )
        eye(
            side,
            (0.184, 1.789, 0.569),
            (0.084, 0.057, 0.044),
            "leaf",
            "amber",
            yaw=46,
            slope=0.28,
            pinch=0.48,
            pupil=(0.20, 0.82),
            white="leaf",
        )
        sweep(
            "Folded fang",
            "Head",
            "sand",
            [
                (0.112, 1.663, 0.624, 0.021, 0.020),
                (0.115, 1.637, 0.645, 0.019, 0.016),
                (0.109, 1.604, 0.646, 0.011, 0.012),
                (0.099, 1.592, 0.617, 0.005, 0.005),
            ],
            side,
            sides=16,
        )
        ellipse(
            "Nostril",
            "Head",
            "moss",
            (side * 0.084, 1.699, 0.678),
            (0.034, 0.023, 0.026),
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
    shell = [
        (0.68, 0.59, 0.73, -0.08),
        (0.77, 0.67, 0.80, -0.08),
        (0.88, 0.67, 0.79, -0.105),
        (1.17, 0.60, 0.70, -0.137),
        (1.44, 0.44, 0.55, -0.153),
        (1.62, 0.25, 0.34, -0.16),
        (1.69, 0.042, 0.041, -0.149),
    ]
    radial("Carapace under the scutes", "Body", "moss", shell, 8, 0.024)
    corners = (
        (-0.79, -0.66),
        (-0.23, -1.00),
        (0.58, -0.88),
        (1.00, -0.28),
        (0.72, 0.68),
        (0.22, 1.00),
        (-0.64, 0.87),
        (-0.94, 0.29),
    )
    for count, middle, height, rotation in (
        (10, 2.73, 0.84, 0.06),
        (8, 4.08, 0.83, 0.23),
        (5, 5.29, 0.66, 0.4),
    ):
        for index in range(count):
            theta = (index + rotation) * tau / count
            tile_width = pi * 1.14 / count
            vertices = []
            for scale, lift in ((1.02, -0.005), (0.84, 0.020), (0.43, 0.032)):
                for u, v in corners:
                    level = middle + height * v * scale
                    station = int(level)
                    profile = radial_profile(shell, station, level - station)
                    angle = theta + (u + 0.15 * v) * tile_width * scale
                    x, y, z = radial_point(profile, 8, 0.024, 0, angle)
                    vertices.append(
                        (x + lift * cos(angle), y + lift * 0.55, z + lift * sin(angle))
                    )
            size = len(corners)
            faces = []
            for row in range(2):
                for corner in range(size):
                    a = row * size + corner
                    b = row * size + (corner + 1) % size
                    faces.append((a, a + size, b + size, b))
            faces.append(tuple(reversed(range(2 * size, 3 * size))))
            mesh("Contoured shell scute", "Body", "moss", vertices, faces, True)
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
    joint("Jaw", "Head", (0, 0.93, 0.77))
    sweep(
        "Wrinkled neck",
        "Head",
        "moss",
        [
            (0, 0.63, 0.50, 0.227, 0.186),
            (0, 0.75, 0.63, 0.194, 0.207),
            (0, 0.981, 0.76, 0.178, 0.161),
            (0, 1.13, 0.82, 0.177, 0.125),
        ],
    )
    sweep(
        "Hooked beak",
        "Head",
        "leaf",
        [
            (0, 1.126, 0.627, 0.151, 0.140),
            (0, 1.166, 0.795, 0.238, 0.174),
            (0, 1.132, 0.956, 0.203, 0.112),
            (0, 1.083, 1.062, 0.145, 0.061),
            (0, 1.026, 1.123, 0.064, 0.026),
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
    for side, _ in SIDES:
        sweep(
            "Orbital ridge",
            "Head",
            "moss",
            [
                (0.129, 1.252, 0.879, 0.037, 0.031),
                (0.182, 1.287, 0.896, 0.059, 0.059),
                (0.224, 1.259, 0.883, 0.056, 0.045),
                (0.229, 1.211, 0.834, 0.030, 0.027),
            ],
            side,
            guide=(0, 1, 0),
        )
        eye(
            side,
            (0.189, 1.246, 0.934),
            (0.078, 0.064, 0.046),
            "leaf",
            "gold",
            yaw=45,
            slope=-0.19,
            pinch=0.37,
            pupil=(0.48, 0.63),
            white="sand",
            lower=0.18,
        )
        ellipse(
            "Beak nostril",
            "Head",
            "moss",
            (side * 0.068, 1.127, 1.063),
            (0.044, 0.018, 0.021),
            side * 15,
        )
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
    wx, wy, wz = 0.52, 1.89, 0.11
    # 指先に張った翼膜が、指の間で手首側へたわむ。
    boundary = [
        (0.190, 1.443, 0.089),
        (0.323, 1.625, 0.166),
        (0.426, 1.790, 0.153),
        (0.523, 1.987, 0.115),
        (0.653, 1.906, 0.090),
        (0.827, 1.866, 0.048),
        (0.981, 1.728, -0.030),
        (0.855, 1.693, 0.013),
        (0.786, 1.617, 0.073),
        (0.881, 1.442, 0.077),
        (0.741, 1.504, 0.072),
        (0.638, 1.382, 0.120),
        (0.687, 1.157, 0.110),
        (0.548, 1.258, 0.133),
        (0.449, 1.096, 0.148),
        (0.455, 0.835, 0.165),
        (0.348, 0.979, 0.120),
        (0.251, 1.030, 0.089),
        (0.190, 1.204, 0.086),
    ]
    edge = []
    segments = len(boundary)
    for index, point in enumerate(boundary):
        before = boundary[index - 1]
        following = boundary[(index + 1) % segments]
        after = boundary[(index + 2) % segments]
        edge.append(point)
        edge.append(
            tuple(
                (9 * (b + c) - a - d) / 16
                for a, b, c, d in zip(before, point, following, after)
            )
        )

    vertices, faces = [], []
    size = len(edge)
    radii = (0.24, 0.49, 0.74, 1.0)
    for surface in (1, -1):
        center = len(vertices)
        vertices.append((side * wx, wy, wz + surface * 0.027))
        for radius in radii:
            for x, y, z in edge:
                tension = (0.031 + 0.050 * (wx - x)) * sin(radius * pi)
                thickness = 0.007 + 0.020 * (1 - radius)
                vertices.append(
                    (
                        side * (wx + radius * (x - wx)),
                        wy + radius * (y - wy),
                        wz + radius * (z - wz) + tension + surface * thickness,
                    )
                )
        front = surface * side > 0
        for index in range(size):
            offset = (index + 1) % size
            fan = (center, center + 1 + offset, center + 1 + index)
            faces.append(fan if front else fan[::-1])
            for ring in range(len(radii) - 1):
                base = center + 1 + ring * size
                band = (
                    base + index,
                    base + offset,
                    base + size + offset,
                    base + size + index,
                )
                faces.append(band if front else band[::-1])
    span = 1 + len(radii) * size
    outer = span - size
    for index in range(size):
        a = outer + index
        b = outer + (index + 1) % size
        rim = (a, b, b + span, a + span)
        faces.append(rim if side > 0 else rim[::-1])
    mesh("Tensioned flight membrane", group, "wine", vertices, faces, True)

    sweep(
        "Wing forearm",
        group,
        "violet",
        [
            (0.19, 1.36, 0.103, 0.067, 0.060),
            (0.32, 1.58, 0.177, 0.049, 0.049),
            (0.43, 1.744, 0.160, 0.045, 0.041),
            (0.52, 1.889, 0.141, 0.050, 0.044),
            (0.52, 1.98, 0.124, 0.011, 0.015),
        ],
        side,
        guide=(0, 0, 1),
        sides=26,
    )
    for index in (6, 9, 12, 15):
        x, y, z = boundary[index]
        sweep(
            "Wing phalanges",
            group,
            "violet",
            [
                (0.518, 1.888, 0.145, 0.030, 0.033),
                (
                    wx + (x - wx) * 0.29,
                    wy + (y - wy) * 0.28,
                    (wz + z) / 2 + 0.052,
                    0.025,
                    0.026,
                ),
                (
                    wx + (x - wx) * 0.68,
                    wy + (y - wy) * 0.68,
                    wz + 0.68 * (z - wz) + 0.038,
                    0.017,
                    0.020,
                ),
                (x, y, z + 0.010, 0.006, 0.008),
            ],
            side,
            guide=(0, 0, 1),
            sides=20,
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
            "Tucked ankle",
            "Body",
            "slate",
            [
                (0.098, 0.822, -0.010, 0.048, 0.046),
                (0.124, 0.717, 0.047, 0.051, 0.055),
                (0.102, 0.644, 0.112, 0.037, 0.037),
            ],
            side,
            sides=20,
        )
        for spread in (-0.020, 0.020):
            sweep(
                "Hooked toe",
                "Body",
                "slate",
                [
                    (0.102 + spread, 0.658, 0.107, 0.020, 0.021),
                    (0.112 + spread, 0.618, 0.151, 0.018, 0.019),
                    (0.102 + spread, 0.639, 0.179, 0.006, 0.007),
                ],
                side,
                sides=14,
            )
        eye(
            side,
            (0.153, 1.577, 0.405),
            (0.084, 0.076, 0.042),
            "slate",
            "violet",
            yaw=25,
            slope=0.17,
            pinch=0.30,
            pupil=(0.51, 0.77),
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
    sweep(
        "Leaf nose",
        "Head",
        "wine",
        [
            (0, 1.432, 0.457, 0.031, 0.027),
            (0, 1.467, 0.490, 0.064, 0.035),
            (0, 1.506, 0.505, 0.046, 0.029),
            (0, 1.532, 0.472, 0.021, 0.017),
        ],
        sides=22,
    )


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
    sweep(
        "Ink siphon",
        "Head",
        "ruby",
        [
            (0, 1.161, 0.365, 0.098, 0.094),
            (0, 1.116, 0.453, 0.093, 0.075),
            (0, 1.101, 0.558, 0.069, 0.045),
            (0, 1.097, 0.602, 0.053, 0.037),
        ],
        sides=28,
    )
    ellipse("Siphon opening", "Head", "visor", (0, 1.098, 0.604), (0.085, 0.056, 0.031))
    for side, tag in SIDES:
        sweep(
            "Ocular mantle",
            "Head",
            "ruby",
            [
                (0.149, 1.225, 0.486, 0.037, 0.033),
                (0.258, 1.267, 0.425, 0.069, 0.058),
                (0.259, 1.338, 0.373, 0.063, 0.065),
                (0.161, 1.378, 0.313, 0.037, 0.041),
            ],
            side,
            guide=(0, 1, 0),
            sides=26,
        )
        eye(
            side,
            (0.193, 1.302, 0.468),
            (0.088, 0.085, 0.054),
            "wine",
            "amber",
            yaw=38,
            slope=0.02,
            pinch=0.17,
            pupil=(0.48, 0.57),
            white="sand",
        )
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
                "ruby" if i < 3 else "wine",
                [
                    (0.058 + 0.053 * i, 1.17, 0.31 - 0.113 * i, 0.066, 0.069),
                    (0.10 + 0.067 * i, 0.963, 0.369 - 0.116 * i, 0.075, 0.069),
                    (
                        0.19 + 0.077 * i,
                        0.712 + 0.028 * i,
                        0.355 - 0.106 * i,
                        0.056,
                        0.058,
                    ),
                    (
                        0.31 + 0.070 * i,
                        0.580 + 0.051 * i,
                        0.343 - 0.111 * i,
                        0.034,
                        0.032,
                    ),
                    (
                        0.43 + 0.051 * i,
                        0.610 + 0.073 * i,
                        0.307 - 0.112 * i,
                        0.016,
                        0.014,
                    ),
                    (
                        0.47 + 0.056 * i,
                        0.703 + 0.076 * i,
                        0.276 - 0.113 * i,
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
        cups, rims = [], []
        segments = 16
        for i in range(4):
            x = 0.846 + 0.040 * sin(i * 0.54)
            y = 0.622 + 0.057 * i
            z = 0.742 + 0.012 * i
            width = 0.041 - 0.003 * i
            base = len(cups)
            profile = ((1, -0.013), (1.02, 0.008), (0.72, 0.022), (0.41, -0.011))
            for radius, depth in profile:
                for point in range(segments):
                    angle = point * tau / segments
                    u = radius * width * cos(angle)
                    v = radius * 0.028 * sin(angle)
                    cups.append(
                        (
                            side * (x + 0.87 * u - 0.49 * v),
                            y + 0.49 * u + 0.87 * v,
                            z + depth,
                        )
                    )
            for row in range(3):
                for point in range(segments):
                    start = base + row * segments
                    a = start + point
                    b = start + (point + 1) % segments
                    face = (a, b, b + segments, a + segments)
                    rims.append(face if side > 0 else face[::-1])
        mesh("Recessed hunting suckers", arm, "sand", cups, rims, True)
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
            (0, 1.242, 0.54, 0.318, 0.203),
            (0, 1.22, 0.675, 0.288, 0.149),
            (0, 1.215, 0.824, 0.216, 0.088),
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
        sweep(
            "Brow to cheek",
            "Head",
            "ocean",
            [
                (0.198, 1.339, 0.737, 0.039, 0.046),
                (0.264, 1.367, 0.659, 0.057, 0.077),
                (0.309, 1.329, 0.572, 0.076, 0.062),
                (0.324, 1.229, 0.460, 0.056, 0.049),
            ],
            side,
            guide=(0, 1, 0),
            sides=31,
        )
        eye(
            side,
            (0.265, 1.327, 0.680),
            (0.079, 0.050, 0.038),
            "teal",
            "blue",
            yaw=49,
            slope=0.28,
            pinch=0.64,
            pupil=(0.48, 0.70),
            white="teal",
        )
        ellipse(
            "Shark nostril",
            "Head",
            "teal",
            (side * 0.109, 1.214, 0.908),
            (0.057, 0.024, 0.025),
            side * 18,
        )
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


MODELS = (crab, jellyfish, manta, scorpion, mushroom, cobra, turtle, bat, squid, shark)
