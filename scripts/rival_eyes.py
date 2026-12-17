"""対戦相手の眼を、薄い彩色レンズとして同じ形状から試合とカードに描く。"""

import math

from __main__ import mesh

# 目の曲面はマット。顔の種類ごとに異なる彩色で、白い球や虹彩の筋は置かない。
PAINT = {
    "amber": ("FFD69B", 0.0, 0.66, 0.12),
    "blue": ("73B9D7", 0.0, 0.64, 0.08),
    "gold": ("F6D494", 0.0, 0.68, 0.0),
    "lime": ("C4DE95", 0.0, 0.68, 0.09),
    "teal": ("A1E4D7", 0.0, 0.70, 0.1),
    "leaf": ("AFD091", 0.0, 0.70, 0.0),
    "ocean": ("8ABBD6", 0.0, 0.65, 0.0),
    "violet": ("CBB7E4", 0.0, 0.67, 0.04),
}
EXTRA = {
    "iris_ink": ("2F334A", 0.0, 0.79, 0.0),
    "iris_paper": ("FAF0DB", 0.0, 0.76, 0.0),
    "iris_mint": ("C1EBE1", 0.0, 0.72, 0.0),
    "iris_petal": ("E9C0CF", 0.0, 0.74, 0.11),
    "iris_outer": ("62586C", 0.0, 0.77, 0.0),
}


def lens(
    center, size, color, *, yaw=0, tilt=0, style="natural", spread=0.0, group="Head"
):
    """Build matte overlapping rings along one curve, not stacked eyeballs."""
    x, y, z = center
    width, height = size
    angle = math.radians(yaw)
    ca, sa = math.cos(angle), math.sin(angle)
    power = 0.66 if style in ("signal", "stamp") else 1.0
    depth = min(width, height) * 0.28
    n = 40

    def panel(role, pigment, across, up, shift_x, shift_y, offset):
        vertices = []
        for r in (1, 0.76, 0.46, 0.02):
            for step in range(n):
                a = step * math.tau / n
                c, s = math.cos(a), math.sin(a)
                u = across * r * math.copysign(abs(c) ** power, c) + shift_x
                v = up * r * math.copysign(abs(s) ** power, s) + shift_y
                d = depth * (1 - min(1.22, (u / width) ** 2 + (v / height) ** 2))
                d += offset
                vertices.append(
                    (x + ca * u + sa * d, y + v + tilt * u, z - sa * u + ca * d)
                )
        faces = [tuple(reversed(range(n)))]
        for row in range(3):
            for j in range(n):
                a = row * n + j
                b = row * n + (j + 1) % n
                faces.append((a, b, b + n, a + n))
        faces.append(tuple(range(n * 3, n * 4)))
        mesh(role, group, pigment, vertices, faces, True)

    pigment = "iris_" + ("petal" if color == "pink" else color)
    if style == "signal":
        panel("Sensor bezel", "iris_outer", width * 1.09, height * 1.13, 0, 0, -0.001)
        panel("Signal", pigment, width * 0.79, height * 0.77, 0, 0, 0.004)
    elif style in ("stamp", "oval", "spark"):
        panel("Matte emblem", pigment, width, height, 0, 0, 0.002)
        if style in ("stamp", "oval"):
            panel(
                "Painted pupil", "iris_ink", width * 0.70, height * 0.77, 0, 0, 0.0045
            )
            panel(
                "Painted reflection",
                "iris_paper",
                width * 0.11,
                height * 0.11,
                -0.19 * width,
                0.32 * height,
                0.007,
            )
    else:
        panel("Warm eye surround", "iris_paper", width, height, 0, 0, 0.001)
        panel(
            "Colored lens",
            pigment,
            width * 0.74,
            height * 0.89,
            spread * width,
            -0.035 * height,
            0.004,
        )
        panel(
            "Painted pupil",
            "iris_ink",
            width * 0.52,
            height * 0.66,
            spread * width,
            -0.041 * height,
            0.007,
        )
        panel(
            "Painted reflection",
            "iris_mint",
            width * 0.12,
            height * 0.13,
            (spread - 0.16) * width,
            0.28 * height,
            0.01,
        )
