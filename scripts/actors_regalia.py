"""種ごとの飾り羽、装甲と稜線。ゲームと図鑑は同じ輪郭を使う。"""

from math import cos, pi, sin, tau

from mathutils import Vector

from __main__ import mesh

# 関節、付け根、先端へのベクトル、膨らみ、半幅、段数、外殻と象嵌の配色。
# 付け根を胴・頭の既存の面に埋め、先端は動く別の関節へ跨がせない。
CRESTS = {
    1: (
        "Head",
        (0.145, 1.97, 0.165),
        (0.21, 0.235, -0.18),
        0.04,
        0.096,
        3,
        "slate",
        "amber",
    ),
    2: (
        "Body",
        (0.21, 1.32, 0.34),
        (0.17, 0.18, -0.55),
        0.025,
        0.077,
        3,
        "ocean",
        "blue",
    ),
    3: (
        "Head",
        (0.25, 1.77, 0.14),
        (0.245, 0.148, -0.32),
        0.034,
        0.087,
        3,
        "ruby",
        "gold",
    ),
    4: (
        "Body",
        (0.13, 1.33, 0.115),
        (0.27, 0.115, 0.046),
        0.055,
        0.115,
        3,
        "leaf",
        "lime",
    ),
    5: (
        "Head",
        (0.2, 1.965, 0.036),
        (0.207, 0.125, -0.129),
        0.036,
        0.058,
        2,
        "porcelain",
        "gold",
    ),
    6: (
        "Head",
        (0.115, 1.492, 0.716),
        (0.136, 0.155, -0.25),
        0.062,
        0.064,
        2,
        "gold",
        "teal",
    ),
    7: (
        "Head",
        (0.342, 1.126, 0.78),
        (0.315, 0.12, -0.399),
        0.054,
        0.09,
        3,
        "teal",
        "blue",
    ),
    8: (
        "Head",
        (0.204, 1.815, 0.04),
        (0.21, 0.16, -0.304),
        0.082,
        0.07,
        3,
        "ocean",
        "porcelain",
    ),
    9: (
        "Head",
        (0.14, 1.76, 0.213),
        (0.16, 0.171, -0.292),
        0.024,
        0.085,
        3,
        "moss",
        "gold",
    ),
    10: (
        "Head",
        (0.145, 1.991, 0.062),
        (0.021, 0.161, -0.309),
        0.066,
        0.064,
        1,
        "violet",
        "pink",
    ),
    11: (
        "Body",
        (0.36, 1.047, 0.095),
        (0.239, 0.257, -0.124),
        0.036,
        0.09,
        3,
        "ruby",
        "orange",
    ),
    12: (
        "Head",
        (0.344, 1.785, 0.061),
        (0.35, 0.117, -0.14),
        0.073,
        0.083,
        3,
        "violet",
        "pink",
    ),
    13: (
        "Body",
        (0.147, 1.42, 0.141),
        (0.111, 0.25, -0.474),
        0.05,
        0.068,
        2,
        "teal",
        "blue",
    ),
    14: (
        "Head",
        (0.167, 0.873, 0.408),
        (0.144, 0.16, -0.215),
        0.022,
        0.054,
        3,
        "wine",
        "gold",
    ),
    15: (
        "Head",
        (0.134, 1.91, 0.123),
        (0.31, 0.219, -0.077),
        0.068,
        0.088,
        2,
        "gold",
        "sand",
    ),
    16: (
        "Head",
        (0.109, 1.836, 0.41),
        (0.18, 0.129, -0.19),
        0.052,
        0.065,
        2,
        "moss",
        "gold",
    ),
    17: (
        "Body",
        (0.19, 1.551, 0.15),
        (0.18, 0.294, -0.198),
        0.043,
        0.12,
        3,
        "teal",
        "lime",
    ),
    18: (
        "Head",
        (0.172, 1.377, 0.315),
        (0.175, 0.045, -0.045),
        0.043,
        0.058,
        3,
        "lavender",
        "porcelain",
    ),
    19: (
        "Body",
        (0.18, 1.55, 0.026),
        (0.211, 0.345, -0.233),
        0.052,
        0.091,
        2,
        "ruby",
        "pink",
    ),
    20: (
        "Head",
        (0.239, 1.249, 0.463),
        (0.179, 0.169, -0.365),
        0.037,
        0.061,
        3,
        "ocean",
        "porcelain",
    ),
    21: (
        "Body",
        (0.365, 1.563, 0.045),
        (0.365, 0.172, -0.06),
        -0.089,
        0.06,
        2,
        "ruby",
        "gold",
    ),
    22: (
        "Body",
        (0.299, 1.501, 0.068),
        (0.16, 0.203, -0.21),
        0.012,
        0.088,
        3,
        "carbon",
        "orange",
    ),
    23: (
        "Head",
        (0.245, 1.584, 0.063),
        (0.222, 0.109, -0.155),
        0.041,
        0.06,
        3,
        "gold",
        "blue",
    ),
    24: (
        "Body",
        (0.431, 1.125, 0.11),
        (0.31, 0.17, -0.39),
        -0.058,
        0.053,
        3,
        "ocean",
        "gold",
    ),
    25: (
        "Body",
        (0.195, 1.737, 0.07),
        (0.172, 0.24, -0.03),
        0.041,
        0.081,
        3,
        "leaf",
        "pink",
    ),
    26: (
        "Body",
        (0.197, 1.257, 0.007),
        (0.27, 0.341, -0.482),
        0.026,
        0.109,
        4,
        "porcelain",
        "gold",
    ),
    27: (
        "Body",
        (0.275, 1.182, 0.115),
        (0.286, 0.229, -0.17),
        -0.062,
        0.096,
        3,
        "violet",
        "lavender",
    ),
    28: (
        "Body",
        (0.148, 1.467, -0.038),
        (0.141, 0.291, -0.087),
        0.104,
        0.107,
        2,
        "leaf",
        "lime",
    ),
    29: (
        "Head",
        (0.38, 1.741, -0.07),
        (0.359, 0.174, -0.198),
        -0.088,
        0.117,
        3,
        "teal",
        "lavender",
    ),
    30: (
        "Head",
        (0.377, 1.505, 0.193),
        (0.258, 0.019, -0.145),
        0.044,
        0.081,
        3,
        "ruby",
        "sand",
    ),
}

# 断面は、装甲の面取り、羽根の片刃、海生種の薄い縁の順。
PLATES = {1, 2, 5, 6, 9, 11, 14, 17, 21, 22, 23, 24}
FINS = {7, 10, 12, 13, 19, 20, 27, 28, 29}


def loft(name, group, material, stations, sides, power, rake):
    vertices, faces = [], []
    for i, (center, lateral, normal, w, h) in enumerate(stations):
        for j in range(sides):
            phase = tau * j / sides
            u, v = cos(phase), sin(phase)
            a = abs(u) ** power * (1 if u >= 0 else -1)
            b = abs(v) ** power * (1 if v >= 0 else -1)
            # 細い稜線を残した凸レンズ断面。裏側は凹ませて薄くする。
            b *= 1 - rake * abs(a)
            vertices.append(tuple(center + lateral * (w * a) + normal * (h * b)))
            if i:
                k = (i - 1) * sides
                x, y = k + j, k + (j + 1) % sides
                faces.append((x, y, y + sides, x + sides))
    faces.extend(
        [
            tuple(reversed(range(sides))),
            tuple(range(len(vertices) - sides, len(vertices))),
        ]
    )
    mesh(name, group, material, vertices, faces, True)


def quill(species, group, root, vector, bow, width, coat, trim, side, layer):
    plate = species in PLATES
    fin = species in FINS
    # 正面寄りから読める面に稜線を向ける。長い飾り羽は先へ行くほど外へねじる。
    view = Vector((0.34 * side, 0.27, 1.0))
    if abs(vector.normalized().dot(view.normalized())) > 0.9:
        view = Vector((0.42 * side, 1, 0.27))
    runs = 8 if plate else 13
    sections, spine = [], []
    lift = Vector((0, bow, 0.24 * bow))
    for j in range(runs + 1):
        t = j / runs
        chord = root + t * vector + (4 * t * (1 - t)) * lift
        tangent = (vector + (4 - 8 * t) * lift).normalized()
        cross = view.cross(tangent).normalized()
        out = tangent.cross(cross).normalized()
        turn = side * (0.16 + (0.16 if plate else 0.61) * t)
        across = cross * cos(turn) + out * sin(turn)
        face = tangent.cross(across).normalized()
        if plate:
            taper = min(1, 0.72 + 1.9 * t, 0.09 + (1 - t) * 1.41)
        elif fin:
            taper = 0.046 + (1 - t) ** 0.61 * (0.36 + 0.93 * sin(pi * t))
        else:
            taper = 0.037 + (1 - t) ** 0.77 * (0.5 + 0.98 * sin(pi * t))
        w = width * taper
        h = w * (0.48 if plate else 0.32 if fin else 0.24)
        sections.append((chord, across, face, w, h))
        if 0 < j < runs:
            # 縁をなぞる帯の半分を羽の中へ沈める。
            a = (0.24 if plate else 0.06) * side
            lip = chord + face * (h * 0.895) + across * (a * w)
            line = w * (0.17 if plate else 0.115) * min(1, (1 - t) * 8)
            spine.append((lip, across, face, line, line * 0.67))
    loft(
        "Swept pinion",
        group,
        coat,
        sections,
        10 if plate else 12,
        0.58 if plate else 1,
        0.18 if plate else 0.59,
    )
    if not layer or trim not in ("pink", "lime", "amber", "blue"):
        loft("Inlaid rachis", group, trim, spine, 6, 0.76, 0.1)


def sculpt(species, parts):
    # 保護シェルは青銅の瞳より大きく、爬虫類の瞳孔は縦線より丸みを強くする。
    for group, _, obj in parts:
        if group != "Head":
            continue
        name = obj.name.split(".")[0]
        if species == 3 and name == "Drake pupil":
            obj.scale.x *= 1.59
        elif species == 3 and name == "Fang":
            top = max(v.co.z for v in obj.data.vertices)
            for v in obj.data.vertices:
                v.co.z = top + (v.co.z - top) * 0.76
        elif species == 10 and name in ("Iris", "Pupil"):
            obj.scale.x *= 1.13
            obj.scale.z *= 1.05
    group, center, delta, bow, width, count, coat, inlay = CRESTS[species]
    for side in (-1, 1):
        for layer in range(count):
            u = layer / max(count - 1, 1)
            x, y, z = center
            dx, dy, dz = delta
            slope = width * u * (1.54 if count > 2 else 0.9)
            root = Vector((side * (x + slope * 0.23), y - slope, z - slope * 0.54))
            vector = Vector(
                (side * dx * (1 - 0.13 * u), dy - u * width * 1.64, dz * (1 - 0.3 * u))
            )
            quill(
                species,
                group,
                root,
                vector,
                bow * (1 - 0.24 * u),
                width * (1 - 0.29 * u),
                coat,
                inlay,
                side,
                layer,
            )
