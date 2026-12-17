"""3体の大きな形と色面を設計し直す。動く部品は既存の関節に固定する。"""

import math

from mathutils.bvhtree import BVHTree

from __main__ import (
    blender,
    dragon_sweep,
    ellipse,
    mesh,
    ocean_skin,
    rod,
    unity,
    wolf_hull,
)


# wheel-to-wheel: body, legs and tail still use the same animated pivots.
def scout(parts, pivots, fold, base, discard, relink, smooth):
    discard(
        parts,
        lambda group, name: (
            name
            in {
                "Scapular fairing",
                "Dorsal seam",
                "Cheek vent",
                "Ceramic cheek shield",
                "Rescue badge notch",
                "Shoulder relief seam",
            }
        ),
    )

    # 頭から胸へ続く白い曲面と青い保護殻。大きな前足で短く踏ん張る形にする。
    for group, _, obj in parts[:]:
        name = base(obj)
        if group == "Body":
            fold(
                obj,
                lambda x, y, z: (
                    x * (1 + 0.19 * math.exp(-9 * (z - 0.32) ** 2)),
                    y - 0.060 * smooth((y - 1.07) / 0.38),
                    z,
                ),
            )
        elif group in ("Head", "Jaw") and name in (
            "Long muzzle",
            "Hinged lower mandible",
            "Nose",
        ):
            fold(
                obj,
                lambda x, y, z: (
                    x * (1 + 0.11 * smooth((z - 0.63) / 0.24)),
                    y + 0.020 * smooth((z - 0.67) / 0.22),
                    z,
                ),
            )
        elif group.endswith("Foot"):
            hx, _, hz = pivots[group][1]
            fore = "Rear" not in group
            fold(
                obj,
                lambda x, y, z: (
                    hx + (x - hx) * (1.18 if fore else 1.09),
                    y * (1.21 if fore else 1.06),
                    hz + (z - hz) * (1.15 if fore else 1.07),
                ),
            )
            if fore and name == "Paw guard":
                relink(parts, group, "porcelain", obj)
        if group.endswith("Ear") and name == "Ear recess":
            relink(parts, group, "teal", obj)

    wolf_hull(
        "Rescue pack shell",
        "Body",
        "teal",
        [
            ((0, 1.300, -0.63), 0.124, 0.035),
            ((0, 1.341, -0.52), 0.238, 0.098),
            ((0, 1.378, -0.26), 0.262, 0.142),
            ((0, 1.407, 0.030), 0.247, 0.129),
            ((0, 1.397, 0.244), 0.205, 0.103),
            ((0, 1.345, 0.393), 0.129, 0.058),
        ],
        (0, 0, 1),
        32,
    )
    for side in (-1, 1):
        wolf_hull(
            "Ivory cheek pad",
            "Head",
            "porcelain",
            [
                ((side * 0.155, 1.377, 0.901), 0.037, 0.046),
                ((side * 0.225, 1.385, 0.830), 0.065, 0.067),
                ((side * 0.254, 1.386, 0.747), 0.075, 0.062),
                ((side * 0.241, 1.400, 0.647), 0.050, 0.047),
                ((side * 0.210, 1.423, 0.592), 0.016, 0.026),
            ],
            (0, 0, -1),
            23,
        )
        wolf_hull(
            "Shoulder identification stripe",
            "Body",
            "gold",
            [
                ((side * 0.373, 1.384, 0.396), 0.014, 0.014),
                ((side * 0.396, 1.357, 0.330), 0.047, 0.014),
                ((side * 0.411, 1.315, 0.223), 0.039, 0.015),
                ((side * 0.386, 1.280, 0.143), 0.011, 0.013),
            ],
            (0, 0, -1),
            16,
        )
    rod(
        "Rescue badge vertical",
        "Body",
        "porcelain",
        (0, 0.998, 0.788),
        (0, 1.083, 0.788),
        0.009,
        0.010,
        10,
    )
    rod(
        "Rescue badge horizontal",
        "Body",
        "porcelain",
        (-0.037, 1.040, 0.788),
        (0.037, 1.040, 0.788),
        0.009,
        0.009,
        10,
    )
    # 小さいハッチで、装甲を増やさず後ろからも救助犬の配色を読める。
    wolf_hull(
        "Rescue pack hatch",
        "Body",
        "porcelain",
        [
            ((0, 1.460, -0.442), 0.105, 0.015),
            ((0, 1.497, -0.329), 0.139, 0.025),
            ((0, 1.523, -0.195), 0.142, 0.022),
            ((0, 1.531, -0.091), 0.106, 0.011),
        ],
        (0, 0, 1),
        24,
    )


def ember(parts, pivots, fold, base, discard, relink, smooth):
    discard(
        parts,
        lambda group, name: (
            name
            in {
                "Warm cheek fleck",
                "Back keel",
                "Dorsal keel",
                "Front talon",
                "Overlapping belly scale",
                "Shoulder crest",
                "Spur",
            }
        ),
    )

    def mask(x, y, z):
        face = smooth((y - 1.44) / 0.41)
        return (x * (1 + 0.24 * face), y + 0.044 * face, z + 0.037 * face)

    for group, _, obj in parts[:]:
        name = base(obj)
        if group in ("Head", "Jaw"):
            fold(obj, mask)
            if name == "Mouth lining":
                # 黒い塊に見えない程度に口角を上げ、顎の回転軸は動かさない。
                fold(
                    obj,
                    lambda x, y, z: (
                        x * 0.98,
                        y + 0.013 * smooth(abs(x) / 0.22),
                        z - 0.013 * smooth((z - 0.26) / 0.30),
                    ),
                )
            if name == "Curved crown horn":
                fold(
                    obj,
                    lambda x, y, z: (
                        x + 0.022 * (1 if x > 0 else -1) * smooth((y - 2.0) / 0.29),
                        y - 0.22 * max(0, y - 2.01),
                        z,
                    ),
                )
        elif group == "Body":
            fold(
                obj,
                lambda x, y, z: (
                    x * (1 + 0.19 * math.exp(-10 * (y - 0.99) ** 2)),
                    y - 0.057 * smooth((y - 1.12) / 0.47),
                    z + 0.048 * smooth((z - 0.04) / 0.38),
                ),
            )
        elif group.endswith(("Arm", "Forearm", "Leg", "Shin")):
            hx, _, hz = pivots[group][1]
            shoulder = (
                -0.037
                * (1 if hx > 0 else -1)
                * smooth((y_center(group, pivots) - 0.84) / 0.4)
            )
            fold(
                obj,
                lambda x, y, z: (
                    hx + (x - hx) * 1.13 + shoulder,
                    y - 0.065 * smooth((y - 0.24) / 1.15),
                    hz + (z - hz) * 1.12,
                ),
            )
        elif group.endswith("Foot"):
            hx, _, hz = pivots[group][1]
            fold(
                obj,
                lambda x, y, z: (hx + (x - hx) * 1.26, y * 1.31, hz + (z - hz) * 1.16),
            )
        elif group.endswith("Outer"):
            hx, hy, hz = pivots[group][1]
            fold(
                obj,
                lambda x, y, z: (
                    hx + (x - hx) * 1.08,
                    hy + (y - hy) * 0.92 + 0.077 * smooth(abs(x - hx) / 0.70),
                    hz + (z - hz) * 0.81,
                ),
            )
        if name == "Warm lower jaw":
            relink(parts, group, "sand", obj)

    dragon_sweep(
        "Inset throat support",
        "Head",
        "ruby",
        [
            ((0, 1.320, 0.152), 0.087, 0.077),
            ((0, 1.388, 0.150), 0.143, 0.117),
            ((0, 1.495, 0.176), 0.173, 0.135),
            ((0, 1.594, 0.203), 0.178, 0.146),
            ((0, 1.696, 0.211), 0.142, 0.118),
        ],
        28,
    )
    # 広い腹の一枚面を伸ばし、上から下へ小さくなる切り替えを三段だけ彫る。
    dragon_sweep(
        "Cream belly bib",
        "Body",
        "sand",
        [
            ((0, 0.58, 0.176), 0.015, 0.025),
            ((0, 0.67, 0.245), 0.142, 0.053),
            ((0, 0.84, 0.284), 0.214, 0.060),
            ((0, 1.03, 0.299), 0.229, 0.065),
            ((0, 1.19, 0.303), 0.178, 0.052),
            ((0, 1.31, 0.281), 0.060, 0.030),
            ((0, 1.36, 0.266), 0.008, 0.016),
        ],
        34,
    )
    for i, (y, z, width) in enumerate(
        ((0.736, 0.297, 0.145), (0.936, 0.345, 0.204), (1.116, 0.349, 0.189))
    ):
        dragon_sweep(
            "Belly seam",
            "Body",
            "gold",
            [
                ((-width, y + 0.007, z - 0.034), 0.007, 0.008),
                ((-width * 0.53, y - 0.014, z + 0.012), 0.011, 0.009),
                ((0, y - 0.017, z + 0.018), 0.012, 0.010),
                ((width * 0.53, y - 0.014, z + 0.012), 0.011, 0.009),
                ((width, y + 0.007, z - 0.034), 0.007, 0.008),
            ],
            16,
        )
    for side in (-1, 1):
        # 頬の面は広く静かにし、片側に小さなそばかすを寄せる。
        for j in range(3):
            c = mask(side * (0.194 + 0.032 * j), 1.804 - 0.022 * j, 0.490 - 0.019 * j)
            ellipse(
                "Ember freckles", "Head", "orange", c, (0.022, 0.020, 0.010), -side * 18
            )


def y_center(group, pivots):
    return pivots[group][1][1]


def sprout(parts, pivots, fold, base, discard, relink, smooth):
    discard(
        parts,
        lambda group, name: (
            name
            in {
                "Hood scale rib",
                "Raised hood seam",
                "Crescent cheek",
                "Ventral scale",
            }
        ),
    )

    def body(x, y, z):
        taper = smooth((y - 0.45) / 1.2)
        return (
            x * (1.12 - 0.06 * taper),
            y - 0.17 * taper,
            z + 0.11 * math.exp(-13 * (y - 0.99) ** 2),
        )

    for group, _, obj in parts[:]:
        name = base(obj)
        if group == "Body":
            fold(obj, body)
        elif group in ("Head", "Jaw"):
            fold(obj, lambda x, y, z: (x * 1.13, y - 0.151, z + 0.030))
        elif group.endswith("Wing"):
            hx, hy, hz = pivots[group][1]
            fold(
                obj,
                lambda x, y, z: (
                    hx + (x - hx) * 1.16,
                    hy + (y - hy) * 0.80 - 0.078,
                    hz + (z - hz) * 0.95 + 0.024,
                ),
            )
            if name == "Expanded hood":
                relink(parts, group, "leaf", obj)
        elif group == "Tail":
            hx, _, hz = pivots[group][1]
            fold(obj, lambda x, y, z: (hx + (x - hx) * 1.10, y, hz + (z - hz) * 1.06))

    # 胸色は面に密着させる。法線の奥へ潜り込む板を置かず、胴の表面の輪郭をなぞる。
    spine = next(
        obj
        for group, _, obj in parts
        if group == "Body" and base(obj) == "Ground coil and raised neck"
    )
    tree = BVHTree.FromPolygons(
        [spine.matrix_world @ v.co for v in spine.data.vertices],
        [tuple(face.vertices) for face in spine.data.polygons],
    )

    def painted_point(x, y, separation):
        # 外から正面を探し、胴へ密着するように押し跡の厚みだけ外に置く。
        hit, _, _, _ = tree.ray_cast(blender((x, y, 1.2)), blender((0, 0, -1)), 2)
        if hit is None:
            return None
        return (x, y, unity(hit)[2] + separation)

    # 高さ - 横の中心 - 半幅。頭に近い段は丸く閉じる。
    sections = (
        (0.48, -0.036, 0.012),
        (0.56, -0.083, 0.075),
        (0.71, -0.130, 0.111),
        (0.91, -0.132, 0.136),
        (1.10, -0.091, 0.151),
        (1.28, -0.050, 0.156),
        (1.40, -0.009, 0.130),
        (1.49, 0, 0.068),
        (1.53, 0, 0.013),
    )

    def section(index):
        p = index * (len(sections) - 1) / 40
        i = min(len(sections) - 2, int(p))
        return tuple(
            a + (b - a) * (p - i) for a, b in zip(sections[i], sections[i + 1])
        )

    points = []
    for j in range(41):
        y, cx, w = section(j)
        for k in range(25):
            scale = k / 12 - 1
            x = cx + w * scale
            point = painted_point(x, y, 0.004)
            # 振りの大きな領域の端で胴が細くなった場合にも、輪郭の外に出さない。
            if point is None:
                for amount in (0.88, 0.72, 0.55, 0.36, 0.14, 0):
                    point = painted_point(cx + w * scale * amount, y, 0.004)
                    if point is not None:
                        break
            if point is None:
                raise ValueError("Cobra bib is outside the body")
            points.append(point)
    quads = [
        (r * 25 + k, r * 25 + k + 1, (r + 1) * 25 + k + 1, (r + 1) * 25 + k)
        for r in range(40)
        for k in range(24)
    ]
    mesh("Cream chest inlay", "Body", "sand", points, quads, True)
    for index in (9, 17, 25, 33):
        y, cx, w = section(index)
        parts_line = []
        for k in range(7):
            scale = (k - 3) / 3
            point = painted_point(
                cx + scale * w * 0.82, y - 0.024 * (1 - scale**2), 0.009
            )
            if point:
                parts_line.append((point, 0.004 + 0.004 * (1 - abs(scale)), 0.005))
        if len(parts_line) > 2:
            ocean_skin("Cream segment line", "Body", "gold", parts_line, (0, 1, 0), 12)
    for side in (-1, 1):
        group = "RightWing" if side == 1 else "LeftWing"
        for y, width in ((1.02, 0.53), (1.16, 0.65), (1.32, 0.70)):
            ocean_skin(
                "Laurel ridge",
                group,
                "moss",
                [
                    ((side * 0.24, y - 0.034, 0.234), 0.012, 0.012),
                    ((side * 0.41, y - 0.012, 0.299), 0.025, 0.013),
                    ((side * width * 0.85, y + 0.035, 0.301), 0.023, 0.014),
                    ((side * width, y + 0.089, 0.268), 0.008, 0.008),
                ],
                (0, 0, 1),
                17,
            )


REFINEMENTS = {2: scout, 3: ember, 16: sprout}
