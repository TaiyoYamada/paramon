"""3体の読みやすい輪郭を作る。座標はリグを変えず部品単位で調整する。"""

from math import exp

import bpy
from rival_eyes import lens

from __main__ import (
    blender,
    dragon_sweep,
    ellipse,
    material,
    ocean_skin,
    panel,
    rod,
    unity,
    wolf_hull,
)


def saturate(t):
    return max(0.0, min(1.0, t))


def smooth(t):
    t = saturate(t)
    return t * t * (3 - 2 * t)


def base(obj):
    return (
        obj.name.rsplit(".", 1)[0]
        if obj.name.rpartition(".")[2].isdigit()
        else obj.name
    )


def relink(parts, group, coat, obj):
    obj.data.materials[0] = material(coat)
    for i, entry in enumerate(parts):
        if entry[2] == obj:
            parts[i] = (group, coat, obj)
            break


def discard(parts, predicate):
    for entry in parts[:]:
        if predicate(entry[0], base(entry[2])):
            parts.remove(entry)
            bpy.data.objects.remove(entry[2], do_unlink=True)


def fold(obj, mapper):
    world = obj.matrix_world.copy()
    reverse = world.inverted()
    for vertex in obj.data.vertices:
        vertex.co = reverse @ blender(mapper(*unity(world @ vertex.co)))
    obj.data.update()


def wolf(parts, pivots):
    # 青い機体の大きな耳、短い太い吻、丸い胸で救助犬の姿を作る。
    discard(
        parts,
        lambda group, name: (
            name
            in {
                "Nape vane",
                "Upper canine",
                "Backlight",
                "Sensor bezel",
                "Signal",
                "Folding brow",
                "Flank coolant slot",
                "Muzzle slit",
            }
            or name in {"Swept pinion", "Inlaid rachis"}
            and group == "Body"
        ),
    )

    def head(x, y, z):
        join = smooth((z - 0.50) / 0.22) * smooth((y - 1.22) / 0.18)
        jowl = smooth((z - 0.70) / 0.30)
        return (
            x * (1 + 0.21 * join + 0.17 * jowl),
            y + 0.32 * (y - 1.29) * join + 0.027 * jowl,
            z - 0.32 * max(0, z - 0.68),
        )

    for group, coat, obj in parts[:]:
        name = base(obj)
        if group in ("Head", "Jaw"):
            fold(obj, head)
            if name in ("Long muzzle", "Ceramic cheek shield"):
                relink(parts, group, "porcelain", obj)
        elif group.endswith("Ear"):
            hx, hy, hz = pivots[group][1]
            fold(
                obj,
                lambda x, y, z: (
                    hx + (x - hx) * 0.83,
                    hy + (y - hy) * 1.23,
                    hz + (z - hz) * 0.79,
                ),
            )
        elif group == "Body":
            fold(
                obj,
                lambda x, y, z: (
                    x * (1 + 0.21 * exp(-8 * (z - 0.28) ** 2)),
                    y + 0.092 * exp(-13 * (z - 0.25) ** 2) * smooth((y - 0.83) / 0.4),
                    z,
                ),
            )
        elif group == "Tail":
            fold(
                obj,
                lambda x, y, z: (
                    x,
                    y + 0.40 * smooth((-z - 0.66) / 0.86),
                    -0.64 + (z + 0.64) * 0.84,
                ),
            )
        elif group.endswith("Foot"):
            ax, _, az = pivots[group][1]
            fold(obj, lambda x, y, z: (ax + (x - ax) * 1.25, y, az + (z - az) * 1.09))

    for side in (-1, 1):
        c = head(side * 0.147, 1.492, 1.019)
        lens(
            c, (0.103, 0.064), "blue", yaw=side * 29, tilt=side * 0.027, style="signal"
        )
        # 厚みを付けた一枚の目尻の装甲。角を奥へ流して眉と目の間に空間を残す。
        outline = [
            (0.074, 1.554, 1.030),
            (0.127, 1.588, 1.017),
            (0.201, 1.599, 0.937),
            (0.277, 1.547, 0.836),
            (0.285, 1.502, 0.826),
            (0.227, 1.530, 0.915),
            (0.146, 1.556, 1.020),
        ]
        panel(
            "Raised signal trim",
            "Head",
            "teal",
            [head(side * x, y, z) for x, y, z in outline],
            0.02,
            0.009,
        )
        wolf_hull(
            "Round shoulder shield",
            "Body",
            "ocean",
            [
                ((side * 0.305, 1.342, 0.53), 0.028, 0.037),
                ((side * 0.306, 1.323, 0.448), 0.130, 0.078),
                ((side * 0.326, 1.289, 0.283), 0.149, 0.074),
                ((side * 0.320, 1.250, 0.145), 0.100, 0.054),
                ((side * 0.296, 1.238, 0.08), 0.015, 0.018),
            ],
            (0, 0, -1),
            24,
        )
        rod(
            "Shoulder relief seam",
            "Body",
            "aluminum",
            (side * 0.369, 1.374, 0.40),
            (side * 0.390, 1.330, 0.25),
            0.013,
            0.008,
            12,
        )
    rod(
        "Rescue badge edge",
        "Body",
        "gold",
        (0, 1.057, 0.743),
        (0, 1.057, 0.774),
        0.102,
        0.087,
        8,
    )
    rod(
        "Rescue badge center",
        "Body",
        "teal",
        (0, 1.057, 0.773),
        (0, 1.057, 0.780),
        0.070,
        0.065,
        24,
    )
    rod(
        "Rescue badge notch",
        "Body",
        "porcelain",
        (-0.025, 1.052, 0.781),
        (0.024, 1.080, 0.781),
        0.010,
        0.010,
        10,
    )


def dragon(parts, pivots):
    # 丸みのある短い口元、前に張った胸、左右に開く翼の少年竜。
    eye_centers = {
        -1 if x < 0 else 1: (x, y, z)
        for _, _, obj in parts
        if base(obj) == "Matte emblem"
        for x, y, z in [
            unity(
                obj.matrix_world
                @ (
                    sum(
                        (vertex.co for vertex in obj.data.vertices),
                        obj.data.vertices[0].co * 0,
                    )
                    / len(obj.data.vertices)
                )
            )
        ]
    }
    discard(
        parts,
        lambda group, name: (
            name
            in {
                "Fang",
                "Soft muzzle scales",
                "Matte emblem",
                "Painted pupil",
                "Painted reflection",
                "Sweep of the brow",
                "Thumb hook",
            }
            or group == "Head"
            and name in {"Swept pinion", "Inlaid rachis"}
        ),
    )

    def head(x, y, z):
        chin = smooth((y - 1.48) / 0.24)
        cheek = exp(-12 * (y - 1.76) ** 2) * smooth((z - 0.13) / 0.26)
        top = max(0, y - 1.99)
        return (
            x * (1 + 0.18 * cheek + 0.13 * chin),
            y + 0.25 * (y - 1.52) * chin - top * 0.51,
            z - 0.27 * max(0.0, z - 0.28) + 0.037 * cheek,
        )

    for group, coat, obj in parts[:]:
        name = base(obj)
        if group in ("Head", "Jaw"):
            fold(obj, head)
            if group == "Jaw":
                # 回転軸は保ったまま口先だけ持ち上げ、待機時の口を薄く閉じる。
                fold(obj, lambda x, y, z: (x, y + 0.023 * smooth((z - 0.26) / 0.24), z))
            if name == "Soft muzzle":
                relink(parts, group, "sand", obj)
            elif name == "Mouth lining":
                relink(parts, group, "wine", obj)
            elif name == "Cheek fin":
                fold(obj, lambda x, y, z: (x * 0.94, y, z + 0.027))
        elif group == "Body":
            fold(
                obj,
                lambda x, y, z: (
                    x * (1.02 + 0.23 * exp(-13 * (y - 1.20) ** 2)),
                    y - 0.031 * exp(-8 * (y - 1.03) ** 2),
                    z * (1.07 + 0.11 * smooth((y - 0.80) / 0.52)),
                ),
            )
        elif group.endswith(("Wing", "Outer")):
            # 同じ関節から外縁を広げ、翼の下縁を少し切り上げる。
            hx, hy, hz = pivots[group][1]
            fold(
                obj,
                lambda x, y, z: (
                    hx + (x - hx) * (1.03 if group.endswith("Wing") else 1.14),
                    hy + (y - hy) * (0.95 if group.endswith("Wing") else 0.86),
                    hz + (z - hz) * 0.91,
                ),
            )
        elif group.endswith(("Forearm", "Foot")):
            hx, hy, hz = pivots[group][1]
            fold(obj, lambda x, y, z: (hx + (x - hx) * 1.13, y, hz + (z - hz) * 1.09))

    for side in (-1, 1):
        c = head(*eye_centers[side])
        lens(
            c,
            (0.093, 0.067 - 0.008 * side),
            "gold",
            yaw=side * 16,
            tilt=side * 0.056,
            style="oval",
        )
        dragon_sweep(
            "Relaxed brow",
            "Head",
            "orange",
            [
                (head(side * x, y, z), r, d)
                for x, y, z, r, d in (
                    (0.069, 1.875, 0.377, 0.008, 0.010),
                    (0.129, 1.917, 0.390, 0.024, 0.018),
                    (0.195, 1.924, 0.364, 0.024, 0.020),
                    (0.250, 1.893, 0.303, 0.009, 0.010),
                )
            ],
            14,
        )
        for i in range(3):
            c = head(side * (0.153 + 0.038 * i), 1.76 - 0.012 * i, 0.489 - 0.024 * i)
            ellipse(
                "Warm cheek fleck", "Head", "sand", c, (0.025, 0.015, 0.008), -side * 17
            )
        # 眉の色を口元へ繰り返し、閉じた口でも片側の小さい笑みが読める。
        dragon_sweep(
            "Smile corner",
            "Head",
            "wine",
            [
                (head(side * x, y, z), r, d)
                for x, y, z, r, d in (
                    (0.093, 1.639, 0.527, 0.004, 0.006),
                    (0.144, 1.636, 0.505, 0.008, 0.010),
                    (0.198, 1.653, 0.460, 0.009, 0.009),
                    (0.215, 1.673, 0.436, 0.004, 0.006),
                )
            ],
            10,
        )


def cobra(parts, pivots):
    # ずんぐりした前のめりの顔を、左右に広がる葉のフードと輪になった尾で包む。
    discard(
        parts,
        lambda group, name: (
            name
            in {
                "Folded fang",
                "Supraocular scale",
                "Soft orbital ring",
                "Matte emblem",
                "Painted pupil",
                "Painted reflection",
                "Warm eye surround",
                "Colored lens",
                "Hood eye marking",
            }
        ),
    )

    def head(x, y, z):
        chunky = smooth((y - 1.48) / 0.24)
        return (
            x * (1.15 + 0.24 * chunky),
            1.64 + (y - 1.64) * 1.08 - 0.062 * chunky,
            0.39 + (z - 0.39) * 0.83 + 0.061 * chunky,
        )

    for group, coat, obj in parts[:]:
        name = base(obj)
        if group in ("Head", "Jaw"):
            fold(obj, head)
            if name == "Lower jaw":
                relink(parts, group, "leaf", obj)
        elif group.endswith("Wing"):
            hx, hy, hz = pivots[group][1]
            fold(
                obj,
                lambda x, y, z: (
                    hx + (x - hx) * 1.20,
                    hy + (y - hy) * 0.78 - 0.06 * smooth(abs(x) / 0.40),
                    hz + (z - hz) * 0.86 - 0.05 * smooth(abs(x) / 0.49),
                ),
            )
            if name == "Hood scale rib" and sum(ord(c) for c in obj.name) % 3 == 0:
                relink(parts, group, "moss", obj)
        elif group == "Body":
            fold(
                obj,
                lambda x, y, z: (
                    x * (1.12 + 0.14 * (1 - smooth((y - 0.2) / 0.80))),
                    y - 0.09 * smooth((y - 0.38) / 1.30),
                    z,
                ),
            )
            if name == "Ventral scale":
                relink(parts, group, "sand", obj)
        elif group == "Tail":
            hx, hy, hz = pivots[group][1]
            fold(obj, lambda x, y, z: (hx + (x - hx) * 1.10, y, hz + (z - hz) * 1.08))

    ocean_skin(
        "Quiet curved smile",
        "Head",
        "moss",
        [
            (head(x, y, z), r, d)
            for x, y, z, r, d in (
                (-0.136, 1.662, 0.637, 0.004, 0.004),
                (-0.092, 1.642, 0.698, 0.006, 0.005),
                (-0.014, 1.637, 0.714, 0.008, 0.006),
                (0.069, 1.643, 0.699, 0.007, 0.005),
                (0.127, 1.667, 0.649, 0.003, 0.004),
            )
        ],
        (0, 0, 1),
        14,
    )
    for side in (-1, 1):
        c = head(side * 0.170, 1.805 + side * 0.019, 0.601)
        ellipse(
            "Soft jade eye ledge",
            "Head",
            "leaf",
            (c[0], c[1], c[2] - 0.024),
            (0.179, 0.127, 0.060),
            side * 12,
        )
        lens(c, (0.086, 0.053), "lime", yaw=side * 18, tilt=side * 0.055, style="oval")
        ocean_skin(
            "Crescent cheek",
            "Head",
            "gold",
            [
                (head(side * x, y, z), r, d)
                for x, y, z, r, d in (
                    (0.147, 1.676, 0.64, 0.007, 0.005),
                    (0.181, 1.688, 0.610, 0.016, 0.009),
                    (0.214, 1.702, 0.588, 0.014, 0.009),
                    (0.238, 1.707, 0.561, 0.005, 0.005),
                )
            ],
            (0, 0, 1),
            14,
        )
        # 大きなフードの主脈だけを明るくし、まぶたの隣は面を落ち着かせる。
        group = "RightWing" if side == 1 else "LeftWing"
        ocean_skin(
            "Raised hood seam",
            group,
            "leaf",
            [
                ((side * x, y, z), r, d)
                for x, y, z, r, d in (
                    (0.253, 1.130, 0.26, 0.020, 0.017),
                    (0.435, 1.203, 0.29, 0.029, 0.016),
                    (0.595, 1.282, 0.28, 0.029, 0.016),
                    (0.676, 1.341, 0.26, 0.009, 0.007),
                )
            ],
            (0, 0, 1),
            18,
        )


def apply(species, parts, pivots):
    reshape = {2: wolf, 3: dragon, 16: cobra}.get(species)
    if reshape:
        bpy.context.view_layer.update()
        reshape(parts, pivots)
        from rival_personality import REFINEMENTS

        bpy.context.view_layer.update()
        REFINEMENTS[species](parts, pivots, fold, base, discard, relink, smooth)
