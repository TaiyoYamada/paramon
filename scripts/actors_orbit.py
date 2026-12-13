"""灯火から時計フクロウまでの対戦相手の形状。"""

import math

from __main__ import ellipse, joint, mesh, ocean_skin, rod, shell


def profile(
    name, group, material, center, rings, lobes=0, relief=0.0, axis="y", lean=0.0
):
    vertices = []
    segments = 56
    for height, width, depth, offset in rings:
        for step in range(segments):
            angle = math.tau * step / segments
            rib = 1 + relief * math.cos(lobes * angle)
            u = width * math.cos(angle) * rib
            v = depth * math.sin(angle) * rib
            x, y, z = center
            if axis == "y":
                vertices.append((x + u + lean * height, y + height, z + v + offset))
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
    name,
    group,
    material,
    origin,
    start,
    end,
    radius,
    thickness,
    axis="y",
    density=18,
    cutting_edge=0,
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
            c, s = math.cos(around), math.sin(around)
            radial = distance + width * c
            edge = s * (1 - cutting_edge * max(0, c)) + cutting_edge * c
            axial = height + depth * edge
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


def eye(
    side,
    center,
    size,
    tones,
    *,
    pitch=0,
    yaw=0,
    pinch=0.38,
    pupil=(0.59, 0.75),
    glint=None,
):
    x, y, z = center
    width, lower, upper = size
    surround, recess, iris = tones
    yaw = math.radians(yaw)

    def surface(
        name,
        pigment,
        rings,
        aperture=(1.0, 1.0),
        gaze=0.0,
        lift=0.0,
        shape=pinch,
        segments=40,
    ):
        vertices = []
        for radius, depth in rings:
            for step in range(segments):
                theta = step * math.tau / segments
                c, s = math.cos(theta), math.sin(theta)
                u = width * (gaze + radius * aperture[0] * c)
                v = (upper if s > 0 else lower) * s
                v *= aperture[1] * radius * (1 - shape * c * c)
                vertices.append(
                    (
                        x + side * u * math.cos(yaw),
                        y + v + pitch * u + lift * upper,
                        z + depth * width - u * math.sin(yaw),
                    )
                )
        faces = [tuple(reversed(range(segments)))]
        for row in range(len(rings) - 1):
            for step in range(segments):
                a = row * segments + step
                b = row * segments + (step + 1) % segments
                faces.append((a, b, b + segments, a + segments))
        faces.append(tuple(range(len(vertices) - segments, len(vertices))))
        if side < 0:
            faces = [tuple(reversed(face)) for face in faces]
        mesh(name, "Head", pigment, vertices, faces, True)

    # 骨格側は眼の縁から離れるほど埋め、眼全体が球として浮き出るのを防ぐ。
    surface(
        "Orbital ridge",
        surround,
        [(1.38, -0.74), (1.33, -0.32), (1.13, 0.10), (1.0, 0.16), (0.95, -0.16)],
    )
    surface("Eye aperture", recess, [(1.02, -0.24), (1.00, 0.105), (0.025, 0.10)])
    surface(
        "Curved iris",
        iris,
        [(0.92, 0.056), (0.91, 0.15), (0.72, 0.241), (0.38, 0.30), (0.02, 0.32)],
    )
    surface(
        "Pupil",
        "black",
        [(1.0, 0.17), (1.0, 0.292), (0.67, 0.335), (0.02, 0.345)],
        pupil,
        -0.065,
        shape=pinch * 0.26,
    )
    if glint:
        surface(
            "Optical reflection",
            glint,
            [(1.0, 0.321), (0.93, 0.348), (0.03, 0.356)],
            (0.13, 0.145),
            -0.075 - side * 0.18,
            lift=0.24,
            shape=0.14,
            segments=16,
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
            (0.89, 0.45, 0.37, 0),
            (1.08, 0.48, 0.397, 0),
            (1.27, 0.44, 0.39, 0),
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
            (0.44, 0.20, 0.18, 0),
            (0.48, 0.29, 0.25, 0),
            (0.51, 0.29, 0.25, 0),
            (0.55, 0.245, 0.21, 0),
            (0.60, 0.35, 0.30, 0),
            (0.65, 0.47, 0.39, 0),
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
    for side in (-1, 1):
        eye(
            side,
            (side * 0.132, 1.205, 0.407),
            (0.109, 0.065, 0.047),
            ("amber", "black", "iris_gold"),
            pitch=0.12,
            yaw=15,
            pupil=(0.51, 0.65),
            glint="iris_gold",
        )
    for side, name in [(-1, "LeftArm"), (1, "RightArm")]:
        joint(name, "Body", (side * 0.58, 1.02, 0.08))
        lift = 0.04 * side
        ocean_skin(
            "Curling pilot flame",
            name,
            "amber",
            [
                ((side * 0.78, 0.73 + lift, 0.12), 0.006, 0.004),
                ((side * 0.73, 0.81 + lift, 0.13), 0.093, 0.069),
                ((side * 0.66, 0.97 + lift, 0.13), 0.116, 0.086),
                ((side * 0.70, 1.08 + lift, 0.085), 0.079, 0.055),
                ((side * 0.77, 1.19 + lift, 0.03), 0.038, 0.026),
                ((side * 0.73, 1.32 + lift, -0.065), 0.003, 0.005),
            ],
            sides=24,
        )
        ocean_skin(
            "Pilot flame heart",
            name,
            "gold",
            [
                ((side * 0.766, 0.783 + lift, 0.169), 0.009, 0.006),
                ((side * 0.706, 0.886 + lift, 0.197), 0.064, 0.023),
                ((side * 0.664, 0.966 + lift, 0.205), 0.066, 0.023),
                ((side * 0.692, 1.056 + lift, 0.151), 0.023, 0.020),
                ((side * 0.748, 1.143 + lift, 0.098), 0.004, 0.004),
            ],
            sides=16,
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
            (-0.62, 0.076, 0.12, -0.17),
            (-0.57, 0.24, 0.23, -0.11),
            (-0.44, 0.40, 0.33, -0.02),
            (-0.21, 0.515, 0.44, 0.02),
            (0.04, 0.542, 0.43, 0.01),
            (0.26, 0.49, 0.39, -0.025),
            (0.44, 0.34, 0.30, -0.05),
            (0.56, 0.24, 0.21, -0.085),
            (0.64, 0.13, 0.13, -0.14),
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
            (0.24, 0.42, 0.34, 0.03),
            (0.36, 0.43, 0.33, 0.01),
            (0.42, 0.40, 0.302, 0.01),
            (0.46, 0.34, 0.275, 0),
            (0.50, 0.365, 0.27, 0),
            (0.55, 0.35, 0.25, 0),
            (0.58, 0.29, 0.224, 0),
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
            cutting_edge=0.68,
        )
    for side, name in [(-1, "LeftArm"), (1, "RightArm")]:
        ocean_skin(
            "Rolled steel jaw to brow",
            "Head",
            "carbon",
            [
                ((side * 0.062, 1.602, 0.29), 0.068, 0.058),
                ((side * 0.190, 1.621, 0.265), 0.073, 0.066),
                ((side * 0.33, 1.552, 0.239), 0.089, 0.073),
                ((side * 0.406, 1.448, 0.145), 0.089, 0.068),
                ((side * 0.425, 1.324, 0.113), 0.037, 0.035),
            ],
            guide=(0, 1, 0),
            sides=24,
        )
        eye(
            side,
            (side * 0.162, 1.532, 0.357),
            (0.128, 0.076, 0.048),
            ("carbon", "black", "iris_blue"),
            pitch=0.29,
            yaw=15,
            pupil=(0.62, 0.82),
        )
        joint(name, "Body", (side * 0.40, 1.15, 0))
        ocean_skin(
            "Canted flywheel housing",
            name,
            "slate",
            [
                ((side * 0.38, 1.22, -0.19), 0.079, 0.091),
                ((side * 0.48, 1.18, -0.22), 0.18, 0.17),
                ((side * 0.61, 1.17, -0.23), 0.205, 0.176),
                ((side * 0.70, 1.08, -0.09), 0.19, 0.16),
                ((side * 0.67, 1.02, 0.105), 0.142, 0.126),
                ((side * 0.58, 0.984, 0.275), 0.055, 0.063),
            ],
            sides=32,
        )
        for index in range(3):
            y = 1.004 + index * 0.079
            ocean_skin(
                "Cooling louver",
                name,
                "aluminum",
                [
                    ((side * 0.601, y, 0.164), 0.013, 0.009),
                    ((side * 0.759, y + 0.028, 0.097), 0.023, 0.012),
                    ((side * 0.818, y + 0.037, -0.041), 0.009, 0.007),
                ],
                guide=(0, 1, 0),
            )


def magnet():
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", (0, 1.47, 0.12))
    ocean_skin(
        "Arched return yoke",
        "Body",
        "violet",
        [
            ((-0.52, 1.04, -0.28), 0.11, 0.126),
            ((-0.37, 1.16, -0.31), 0.164, 0.18),
            ((-0.20, 1.28, -0.27), 0.22, 0.23),
            ((0, 1.31, -0.26), 0.232, 0.255),
            ((0.21, 1.28, -0.28), 0.235, 0.212),
            ((0.39, 1.16, -0.31), 0.166, 0.171),
            ((0.53, 1.04, -0.28), 0.116, 0.128),
        ],
        guide=(0, 1, 0),
        sides=32,
    )
    ocean_skin(
        "Cast brass field bridge",
        "Head",
        "gold",
        [
            ((-0.34, 1.38, -0.19), 0.097, 0.092),
            ((-0.29, 1.47, -0.04), 0.133, 0.16),
            ((-0.174, 1.50, 0.063), 0.205, 0.185),
            ((0, 1.475, 0.087), 0.206, 0.22),
            ((0.173, 1.50, 0.065), 0.20, 0.185),
            ((0.286, 1.47, -0.048), 0.147, 0.154),
            ((0.338, 1.36, -0.188), 0.083, 0.085),
        ],
        guide=(0, 1, 0),
        sides=36,
    )
    ocean_skin(
        "Continuous optical trough",
        "Head",
        "carbon",
        [
            ((-0.26, 1.473, 0.186), 0.045, 0.029),
            ((-0.164, 1.461, 0.235), 0.124, 0.041),
            ((0, 1.437, 0.278), 0.117, 0.041),
            ((0.16, 1.480, 0.235), 0.13, 0.039),
            ((0.264, 1.52, 0.185), 0.041, 0.026),
        ],
        guide=(0, 1, 0),
        sides=32,
    )
    for side in (-1, 1):
        eye(
            side,
            (side * 0.112, 1.472 + 0.012 * side, 0.319),
            (0.094, 0.057, 0.044 + 0.017 * side),
            ("carbon", "black", "iris_lime"),
            pitch=0.22 * side,
            yaw=16,
            pinch=0.2,
            pupil=(0.52, 0.72),
        )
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
        ocean_skin(
            "Return strap",
            name,
            "gold",
            [
                ((side * 0.35, 1.26, -0.37), 0.037, 0.032),
                ((side * 0.52, 1.17, -0.39), 0.081, 0.039),
                ((side * 0.65, 1.00, -0.33), 0.091, 0.042),
                ((side * 0.716, 0.84, -0.23), 0.047, 0.025),
            ],
            guide=(0, 0, 1),
            sides=20,
        )
    ocean_skin(
        "Split field crest",
        "Body",
        "gold",
        [
            ((-0.23, 1.81, -0.40), 0.026, 0.042),
            ((-0.27, 1.67, -0.35), 0.052, 0.056),
            ((-0.18, 1.515, -0.32), 0.075, 0.058),
            ((0, 1.48, -0.35), 0.062, 0.066),
            ((0.18, 1.54, -0.38), 0.077, 0.061),
            ((0.238, 1.70, -0.42), 0.057, 0.052),
            ((0.19, 1.88, -0.49), 0.024, 0.024),
        ],
        guide=(0, 0, 1),
        sides=24,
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
            (1.27, 0.493, 0.442, -0.035),
            (1.38, 0.30, 0.285, -0.03),
        ],
        5,
        0.038,
    )
    for y, radius, hue in [
        (0.16, 0.17, "gold"),
        (0.49, 0.51, "teal"),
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
            (1.23, 0.476, 0.39, 0.028),
            (1.35, 0.457, 0.42, 0.015),
            (1.455, 0.388, 0.383, 0.026),
            (1.53, 0.291, 0.327, 0.027),
            (1.60, 0.147, 0.175, 0.016),
            (1.66, 0.125, 0.142, -0.022),
            (1.70, 0.214, 0.186, -0.025),
            (1.775, 0.247, 0.196, -0.03),
            (1.81, 0.212, 0.173, -0.031),
            (1.84, 0.151, 0.14, -0.026),
        ],
        5,
        0.07,
    )
    for side in (-1, 1):
        eye(
            side,
            (side * 0.149, 1.476 + 0.016 * side, 0.425),
            (0.112, 0.049 + 0.010 * side, 0.067 + 0.013 * side),
            ("carbon", "slate", "iris_amber"),
            pitch=-0.23,
            yaw=15,
            pinch=0.64,
            pupil=(0.55, 0.69),
        )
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
            (1.67, 0.382, 0.31, -0.024),
            (1.79, 0.306, 0.25, -0.043),
            (1.89, 0.194, 0.167, -0.069),
            (1.92, 0.084, 0.077, -0.086),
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
        for i, (x, y, z) in enumerate(
            [
                (0.57, 0.69, 0.12),
                (0.75, 0.83, 0.12),
                (0.81, 1.02, 0.11),
                (0.81, 1.21, 0.095),
            ]
        ):
            rod(
                "Branch needle",
                name,
                "sand",
                (side * x, y + lift, z),
                (side * (x + 0.058), y + lift + 0.045 + 0.012 * i, z + 0.057),
                0.013,
                0.002,
                8,
            )
    for y, width, depth in [
        (0.25, 0.324, 0.265),
        (0.47, 0.377, 0.307),
        (0.70, 0.388, 0.312),
        (0.92, 0.373, 0.302),
        (1.14, 0.392, 0.319),
        (1.39, 0.406, 0.326),
        (1.60, 0.394, 0.317),
        (1.78, 0.307, 0.254),
    ]:
        for rib in range(11):
            angle = math.tau * rib / 11
            u, v = math.cos(angle), math.sin(angle)
            if y > 1.12 and v > 0.46:
                continue
            x, z = u * width * 1.06, v * depth * 1.06
            for delta in (-1, 1):
                rod(
                    "Areole spine",
                    "Body",
                    "sand",
                    (x, y, z),
                    (
                        x + u * 0.077 - delta * v * 0.027,
                        y + 0.038 + delta * 0.030,
                        z + v * 0.072 + delta * u * 0.027,
                    ),
                    0.012,
                    0.001,
                    7,
                )
    for side in (-1, 1):
        eye(
            side,
            (side * 0.142, 1.442 - 0.008 * side, 0.337),
            (0.11, 0.074, 0.066),
            ("moss", "teal", "iris_lime"),
            pitch=-0.22,
            yaw=24,
            pinch=0.55,
            pupil=(0.66, 0.68),
            glint="porcelain",
        )
    ocean_skin(
        "Dimpled smile",
        "Head",
        "teal",
        [
            ((-0.091, 1.274, 0.328), 0.007, 0.006),
            ((-0.021, 1.25, 0.336), 0.021, 0.008),
            ((0.039, 1.253, 0.338), 0.02, 0.009),
            ((0.107, 1.291, 0.325), 0.006, 0.004),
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
            ((0, 1.035, -0.705), 0.097, 0.113),
            ((0, 1.095, -0.60), 0.237, 0.244),
            ((0, 1.07, -0.44), 0.308, 0.269),
            ((0, 0.99, -0.23), 0.268, 0.29),
            ((0, 1.025, 0.054), 0.305, 0.32),
            ((0, 1.09, 0.256), 0.284, 0.352),
            ((0, 1.12, 0.412), 0.21, 0.243),
            ((0, 1.14, 0.505), 0.107, 0.125),
        ],
        sides=44,
    )
    ocean_skin(
        "Arched neck",
        "Body",
        "porcelain",
        [
            ((0, 1.04, 0.255), 0.241, 0.254),
            ((0, 1.23, 0.296), 0.233, 0.25),
            ((0, 1.435, 0.345), 0.172, 0.215),
            ((0, 1.577, 0.346), 0.156, 0.181),
            ((0, 1.642, 0.333), 0.132, 0.135),
        ],
        sides=44,
    )
    ocean_skin(
        "Forehead and elongated muzzle",
        "Head",
        "porcelain",
        [
            ((0, 1.575, 0.202), 0.13, 0.158),
            ((0, 1.600, 0.323), 0.207, 0.204),
            ((0, 1.553, 0.446), 0.224, 0.193),
            ((0, 1.518, 0.558), 0.185, 0.164),
            ((0, 1.436, 0.707), 0.137, 0.125),
            ((0, 1.403, 0.797), 0.153, 0.105),
            ((0, 1.399, 0.865), 0.125, 0.083),
            ((0, 1.404, 0.895), 0.053, 0.055),
        ],
        sides=36,
    )
    for side in (-1, 1):
        eye(
            side,
            (side * 0.176, 1.604, 0.554),
            (0.105, 0.064, 0.056),
            ("porcelain", "violet", "iris_ocean"),
            pitch=0.16,
            yaw=61,
            pinch=0.53,
            pupil=(0.72, 0.58),
            glint="porcelain",
        )
        ocean_skin(
            "Pointed ear",
            "Head",
            "porcelain",
            [
                ((side * 0.14, 1.71, 0.30), 0.075, 0.061),
                ((side * 0.216, 1.83, 0.27), 0.064, 0.041),
                ((side * 0.267, 1.94, 0.25), 0.013, 0.009),
            ],
            sides=24,
        )
        ocean_skin(
            "Ear concha",
            "Head",
            "lavender",
            [
                ((side * 0.172, 1.77, 0.337), 0.023, 0.013),
                ((side * 0.223, 1.837, 0.309), 0.042, 0.017),
                ((side * 0.256, 1.901, 0.274), 0.018, 0.01),
            ],
            sides=12,
        )
        ellipse(
            "Nostril",
            "Head",
            "violet",
            (side * 0.095, 1.445, 0.862),
            (0.062, 0.044, 0.032),
            side * 24,
        )
        ocean_skin(
            "Lower lip crease",
            "Head",
            "lavender",
            [
                ((side * 0.14, 1.36, 0.714), 0.006, 0.006),
                ((side * 0.141, 1.356, 0.794), 0.009, 0.009),
                ((side * 0.106, 1.348, 0.868), 0.010, 0.01),
                ((0, 1.35, 0.888), 0.008, 0.006),
            ],
            guide=(0, 1, 0),
            sides=12,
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
    for i in range(6):
        t = i / 6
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
        hue = "lavender" if i == 0 else "ocean"
        flick = 0.036 * math.sin(t * math.tau * 1.15)
        ocean_skin(
            "Wind-swept mane lock",
            "Head" if i < 3 else "Body",
            hue,
            [
                ((-0.02, 1.74 - t * 0.40, 0.27 - t * 0.064), 0.077, 0.065),
                ((-0.10, 1.82 - t * 0.49, 0.17 - t * 0.13), 0.118, 0.076),
                ((-0.212, 1.79 - t * 0.51 + flick, 0.06 - t * 0.16), 0.125, 0.046),
                (
                    (-0.31 - t * 0.031, 1.70 - t * 0.52 + flick, -0.02 - t * 0.17),
                    0.066,
                    0.031,
                ),
                (
                    (
                        -0.38 - t * 0.048,
                        1.61 - t * 0.47,
                        -0.12 - t * 0.23 + 1.8 * flick,
                    ),
                    0.005,
                    0.004,
                ),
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
            upper = x + side * (0.027 if rear else 0.014)
            ocean_skin(
                "Muscular upper leg",
                thigh,
                "porcelain",
                [
                    ((x, 1.158 if rear else 1.123, z), 0.112, 0.124),
                    ((upper, 0.995 if rear else 1.028, z - 0.020), 0.153, 0.165),
                    ((upper, 0.855, z + (0.065 if rear else -0.020)), 0.112, 0.145),
                    ((x, 0.66, knee_z + 0.076), 0.064, 0.099),
                    ((x, 0.505, knee_z + 0.009), 0.074, 0.080),
                    ((x, 0.425, knee_z - 0.006), 0.053, 0.059),
                ],
                sides=24,
            )
            ocean_skin(
                "Tapered shin",
                shin,
                "porcelain",
                [
                    ((x, 0.525, knee_z), 0.064, 0.072),
                    ((x, 0.430, knee_z + 0.011), 0.063, 0.066),
                    ((x, 0.315, knee_z + 0.039), 0.041, 0.053),
                    ((x, 0.201, heel_z - 0.020), 0.045, 0.052),
                    ((x, 0.111, heel_z), 0.069, 0.077),
                ],
                sides=24,
            )
            shell(
                "Hoof heel and crown",
                shin,
                "ocean",
                (x, 0, heel_z),
                [
                    (0.014, 0.074, 0.078, -0.004),
                    (0.036, 0.086, 0.090, -0.003),
                    (0.09, 0.079, 0.094, 0.008),
                    (0.142, 0.059, 0.067, -0.008),
                ],
                0.68,
            )
            for toe in (-1, 1):
                shell(
                    "Cleft hoof wall",
                    shin,
                    "ocean",
                    (x + toe * 0.033, 0, heel_z + 0.061),
                    [
                        (0.01, 0.038, 0.053, 0.016),
                        (0.027, 0.041, 0.063, 0.016),
                        (0.073, 0.041, 0.055, 0.004),
                        (0.105, 0.035, 0.042, -0.017),
                    ],
                    0.78,
                    segments=20,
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
            (1.126, 0.248, 0.24, 0.027),
            (1.266, 0.416, 0.363, 0.038),
            (1.432, 0.518, 0.389, 0.012),
            (1.633, 0.478, 0.388, -0.028),
            (1.784, 0.397, 0.342, -0.065),
            (1.901, 0.256, 0.249, -0.127),
            (1.977, 0.153, 0.153, -0.225),
            (2.019, 0.063, 0.077, -0.33),
            (2.014, 0.009, 0.011, -0.414),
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
            (0.249, 0.376, 0.342, 0),
            (0.348, 0.339, 0.306, -0.026),
            (0.382, 0.31, 0.234, -0.021),
            (0.412, 0.253, 0.193, -0.012),
            (0.425, 0.139, 0.103, 0.008),
        ],
        3,
        0.07,
        "z",
    )
    for side in (-1, 1):
        eye(
            side,
            (side * 0.132, 1.575 + 0.019 * side, 0.414),
            (0.101, 0.055 + 0.008 * side, 0.079 - 0.01 * side),
            ("wine", "black", "pink"),
            pitch=0.13 * side,
            yaw=13,
            pinch=0.67,
            pupil=(0.54, 0.73),
        )
        ocean_skin(
            "Turned cloth edge",
            "Head",
            "lavender",
            [
                ((side * 0.052, 1.783 + side * 0.019, 0.285), 0.049, 0.031),
                ((side * 0.245, 1.745 + side * 0.016, 0.334), 0.089, 0.034),
                ((side * 0.344, 1.605, 0.339), 0.072, 0.033),
                ((side * 0.358, 1.426, 0.317), 0.063, 0.037),
                ((side * 0.261, 1.287, 0.258), 0.079, 0.04),
            ],
            guide=(0, 0, 1),
            sides=20,
        )
    ocean_skin(
        "Wisp smile",
        "Head",
        "lavender",
        [
            ((-0.104, 1.446, 0.386), 0.005, 0.007),
            ((-0.049, 1.422, 0.426), 0.012, 0.010),
            ((0.038, 1.429, 0.429), 0.017, 0.011),
            ((0.097, 1.460, 0.423), 0.008, 0.007),
        ],
        guide=(0, 1, 0),
        sides=14,
    )
    for x, y, z in [
        (0.314, 1.704, 0.361),
        (0.331, 1.668, 0.365),
        (0.344, 1.632, 0.371),
        (0.357, 1.596, 0.371),
    ]:
        rod(
            "Repair stitch on the turn of the hood",
            "Head",
            "sand",
            (x - 0.014, y - 0.009, z),
            (x + 0.014, y + 0.012, z + 0.003),
            0.0045,
            0.0045,
            8,
        )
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
    for index in range(7):
        angle = index * math.tau / 7
        u, v = math.cos(angle), math.sin(angle)
        drop = 0.095 * math.sin(3 * angle - 0.28)
        ocean_skin(
            "Torn billowing cape tip",
            "Tail",
            "violet",
            [
                ((u * 0.39, 0.96, v * 0.27 - 0.12), 0.135, 0.07),
                ((u * 0.48, 0.78, v * 0.32 - 0.18), 0.135, 0.06),
                ((u * 0.56 + 0.05, 0.614 + drop, v * 0.315 - 0.26), 0.113, 0.032),
                ((u * 0.52 + 0.11, 0.475 + drop, v * 0.34 - 0.36), 0.047, 0.016),
                ((u * 0.47 + 0.16, 0.422 + drop, v * 0.35 - 0.453), 0.003, 0.004),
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
    # 胴を一続きにして、首を振ったときもゲルの側面に継ぎ目が出ないようにする。
    profile(
        "Slumped gel droplet",
        "Body",
        "leaf",
        (0, 0, 0),
        [
            (0.015, 0.452, 0.35, 0.062),
            (0.045, 0.662, 0.479, 0.086),
            (0.110, 0.747, 0.543, 0.047),
            (0.235, 0.708, 0.547, 0.042),
            (0.36, 0.678, 0.522, 0.032),
            (0.556, 0.667, 0.484, 0.012),
            (0.726, 0.652, 0.472, 0.012),
            (0.866, 0.642, 0.467, 0.014),
            (1.010, 0.628, 0.464, 0.013),
            (1.129, 0.606, 0.463, 0.009),
            (1.269, 0.553, 0.447, -0.006),
            (1.394, 0.462, 0.402, -0.018),
            (1.494, 0.358, 0.323, -0.044),
            (1.568, 0.233, 0.217, -0.076),
            (1.606, 0.109, 0.111, -0.097),
            (1.618, 0.008, 0.01, -0.101),
        ],
        5,
        0.073,
        lean=0.078,
    )
    for side in (-1, 1):
        eye(
            side,
            (0.090 + side * 0.178, 1.226 + 0.042 * side, 0.461),
            (0.135 - 0.013 * side, 0.091, 0.068 + 0.013 * side),
            ("leaf", "moss", "iris_lime"),
            pitch=-0.17,
            yaw=14,
            pinch=0.25,
            pupil=(0.60, 0.75),
            glint="porcelain",
        )
    ocean_skin(
        "Grinning jaw seam",
        "Body",
        "teal",
        [
            ((-0.15, 1.06, 0.434), 0.006, 0.010),
            ((-0.063, 1.015, 0.465), 0.029, 0.017),
            ((0.043, 0.983, 0.484), 0.044, 0.018),
            ((0.167, 1.015, 0.478), 0.034, 0.020),
            ((0.262, 1.084, 0.453), 0.010, 0.010),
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
    for angle in (0.75, 1.62, 2.96, 4.53):
        u, v = math.cos(angle), math.sin(angle)
        y = 0.306 + 0.07 * math.sin(angle * 1.7)
        ocean_skin(
            "Curved compression fold",
            "Body",
            "leaf",
            [
                ((u * 0.64 - v * 0.13, y + 0.111, v * 0.46 + u * 0.10), 0.004, 0.008),
                ((u * 0.68, y + 0.038, v * 0.535 + 0.021), 0.040, 0.036),
                ((u * 0.704 + v * 0.12, y, v * 0.54 - u * 0.078), 0.046, 0.024),
                ((u * 0.685 + v * 0.24, y - 0.020, v * 0.51 - u * 0.166), 0.004, 0.006),
            ],
            guide=(u, 0, v),
            sides=22,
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
            (0.61, 0.110, 0.093, -0.205),
            (0.79, 0.188, 0.151, -0.184),
            (0.95, 0.241, 0.199, -0.120),
            (1.09, 0.366, 0.284, -0.07),
            (1.25, 0.453, 0.349, -0.034),
            (1.39, 0.504, 0.382, -0.016),
            (1.50, 0.492, 0.354, -0.016),
        ],
        3,
        0.11,
        lean=-0.083,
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
    for side in (-1, 1):
        eye(
            side,
            (side * 0.17, 1.625 + side * 0.022, 0.419),
            (0.151, 0.067, 0.076),
            ("teal", "ocean", "iris_blue"),
            pitch=0.36,
            yaw=19,
            pinch=0.55,
            pupil=(0.58, 0.77),
        )
    for phase, height, hue in [(-2.0, 0.53, "lavender"), (1.0, 0.43, "teal")]:
        coil(
            "Separating funnel sheet",
            "Tail",
            hue,
            (-0.079, height, -0.13),
            phase,
            phase + 1.76 * math.tau,
            lambda t: (0.057 + 0.594 * t**1.37, t * 0.81 + 0.037 * math.sin(t * 9)),
            lambda t: (
                0.012 + 0.056 * math.sin(t * math.pi * 0.87),
                0.012 + 0.045 * math.sin(t * math.pi * 0.95),
            ),
            density=14,
        )
    for phase, scale in [(2.7, 1.0), (4.8, 0.85)]:
        coil(
            "Rolled crested gust",
            "Head",
            "lavender",
            (0, 1.79, -0.20),
            phase,
            phase + 2.15,
            lambda t: (
                (0.61 - 0.475 * t) * scale,
                0.195 * math.sin(t * math.pi) + 0.176 * t,
            ),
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
        profile(
            "Feathered facial disk",
            "Head",
            "sand",
            (side * 0.222, 1.563, 0),
            [
                (0.226, 0.246, 0.252, 0),
                (0.284, 0.258, 0.277, 0.025),
                (0.325, 0.241, 0.259, 0.023),
                (0.374, 0.205, 0.219, 0.014),
                (0.400, 0.172, 0.163, 0.008),
                (0.417, 0.138, 0.11, -0.004),
            ],
            12,
            0.031,
            "z",
        )
        for angle in (-1.39, -0.91, -0.44, 0.03, 0.50, 0.98, 1.38):
            u, v = math.cos(angle), math.sin(angle)
            ocean_skin(
                "Swept tip of the face feather",
                "Head",
                "sand",
                [
                    (
                        (side * (0.22 + u * 0.144), 1.566 + v * 0.151, 0.367),
                        0.022,
                        0.037,
                    ),
                    (
                        (side * (0.22 + u * 0.188), 1.568 + v * 0.205, 0.346),
                        0.028,
                        0.049,
                    ),
                    (
                        (side * (0.235 + u * 0.237), 1.574 + v * 0.247, 0.326),
                        0.016,
                        0.032,
                    ),
                    (
                        (side * (0.250 + u * 0.25), 1.579 + v * 0.257, 0.299),
                        0.004,
                        0.005,
                    ),
                ],
                guide=(0, 0, 1),
                sides=12,
            )
        eye(
            side,
            (side * 0.214, 1.608, 0.412),
            (0.151, 0.133, 0.124),
            ("sand", "wine", "iris_amber"),
            pitch=0.23,
            yaw=15,
            pinch=0.31,
            pupil=(0.64, 0.66),
            glint="porcelain",
        )
    ocean_skin(
        "Downturned beak",
        "Head",
        "gold",
        [
            ((0, 1.562, 0.427), 0.064, 0.063),
            ((0, 1.492, 0.498), 0.084, 0.067),
            ((0, 1.431, 0.547), 0.064, 0.045),
            ((0, 1.382, 0.543), 0.036, 0.031),
            ((0, 1.347, 0.513), 0.005, 0.006),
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
                ((side * 0.352, 1.263, -0.032), 0.152, 0.157),
                ((side * 0.498, 1.259, -0.096), 0.189, 0.186),
                ((side * 0.638, 1.212, -0.173), 0.162, 0.175),
                ((side * 0.774, 1.122, -0.204), 0.125, 0.122),
                ((side * 0.834, 1.0, -0.245), 0.055, 0.059),
            ],
            guide=(0, 0, 1),
            sides=32,
        )
        for i in range(7):
            t = i / 6
            ocean_skin(
                "Curved wing blade feather",
                name,
                "wine",
                [
                    (
                        (side * (0.39 + 0.36 * t), 1.225 - 0.071 * t, -0.08 - 0.13 * t),
                        0.059,
                        0.045,
                    ),
                    (
                        (
                            side * (0.41 + 0.41 * t),
                            1.095 - 0.052 * t,
                            -0.064 - 0.174 * t,
                        ),
                        0.085,
                        0.04,
                    ),
                    (
                        (
                            side * (0.448 + 0.434 * t),
                            0.852 - 0.039 * t,
                            -0.149 - 0.18 * t,
                        ),
                        0.072,
                        0.019,
                    ),
                    (
                        (
                            side * (0.469 + 0.48 * t),
                            0.737 - 0.035 * t,
                            -0.217 - 0.162 * t,
                        ),
                        0.055,
                        0.018,
                    ),
                    (
                        (
                            side * (0.471 + 0.494 * t),
                            0.654 + 0.051 * t,
                            -0.273 - 0.176 * t,
                        ),
                        0.005,
                        0.004,
                    ),
                ],
                guide=(1, 0, 0),
                sides=18,
            )
        for i in range(5):
            t = i / 4
            ocean_skin(
                "Layered wing covert",
                name,
                "ruby",
                [
                    (
                        (side * (0.4 + 0.33 * t), 1.22 - 0.07 * t, 0.03 - 0.12 * t),
                        0.075,
                        0.043,
                    ),
                    (
                        (side * (0.45 + 0.34 * t), 1.097 - 0.069 * t, 0.058 - 0.13 * t),
                        0.075,
                        0.033,
                    ),
                    (
                        (
                            side * (0.483 + 0.366 * t),
                            0.924 - 0.023 * t,
                            -0.071 - 0.12 * t,
                        ),
                        0.059,
                        0.020,
                    ),
                    (
                        (
                            side * (0.493 + 0.391 * t),
                            0.86 - 0.047 * t,
                            -0.114 - 0.132 * t,
                        ),
                        0.005,
                        0.003,
                    ),
                ],
                sides=16,
            )
        ocean_skin(
            "Grasping hock",
            "Body",
            "sand",
            [
                ((side * 0.228, 0.677, 0.006), 0.105, 0.094),
                ((side * 0.224, 0.54, 0.044), 0.070, 0.068),
                ((side * 0.226, 0.473, 0.124), 0.079, 0.052),
                ((side * 0.231, 0.443, 0.18), 0.065, 0.031),
            ],
            sides=18,
        )
        for toe in (-1, 0, 1):
            x = side * 0.231 + 0.061 * toe
            reach = 0.027 * abs(toe)
            ocean_skin(
                "Curved clockwork talon",
                "Body",
                "gold",
                [
                    ((x, 0.50, 0.13), 0.041, 0.041),
                    ((x + 0.013 * toe, 0.464, 0.203 - reach), 0.039, 0.035),
                    ((x + 0.027 * toe, 0.442, 0.271 - reach), 0.032, 0.023),
                    ((x + 0.026 * toe, 0.415, 0.293 - reach), 0.023, 0.019),
                    ((x + 0.019 * toe, 0.376, 0.259 - reach), 0.003, 0.005),
                ],
                sides=16,
            )


MODELS = (lantern, drill, magnet, top, cactus, unicorn, ghost, slime, tornado, owl)
