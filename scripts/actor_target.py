"""調整画面で使う浮遊式の練習用の的。"""

import math

from __main__ import joint, mesh, rod

TARGET_ID = 31


def turned(
    name,
    group,
    material,
    center,
    profile,
    segments,
    *,
    arc=None,
    vertical=False,
    closed_section=True,
):
    """断面の丸みは保ち、部分形状では留め具の両端を閉じる。"""
    start, sweep = arc if arc else (0, math.tau)
    columns = segments + (arc is not None)
    x, y, z = center
    vertices = []
    for radius, depth in profile:
        for step in range(columns):
            angle = start + sweep * step / segments
            u = radius * math.cos(angle)
            v = radius * math.sin(angle)
            if vertical:
                vertices.append((x + u, y + depth, z - v))
            else:
                vertices.append((x + u, y + v, z + depth))

    faces = []
    for row in range(len(profile) if closed_section else len(profile) - 1):
        current = row * columns
        following = (current + columns) % len(vertices)
        for step in range(segments):
            next_step = (step + 1) % columns
            faces.append(
                (
                    current + step,
                    current + next_step,
                    following + next_step,
                    following + step,
                )
            )
    if not closed_section:
        faces.append(tuple(reversed(range(columns))))
        faces.append(tuple(range(len(vertices) - columns, len(vertices))))
    if arc is not None:
        faces.append(tuple(range(0, len(vertices), columns)))
        faces.append(tuple(reversed(range(columns - 1, len(vertices), columns))))
    mesh(name, group, material, vertices, faces, True)


def build():
    center = (0, 0.92, 0)
    joint("Body", None, (0, 0, 0))
    joint("Head", "Body", center)

    # 裏面を段付きのシェルにすると、横からも交換用パッドの厚みが見える。
    turned(
        "Spun ceramic back", "Head", "porcelain", center,
        (
            (0.241, -0.205), (0.247, -0.216), (0.263, -0.221),
            (0.304, -0.221), (0.337, -0.211), (0.385, -0.197),
            (0.437, -0.175), (0.489, -0.146), (0.528, -0.114),
            (0.563, -0.077), (0.585, -0.043), (0.599, -0.014),
            (0.605, 0.012), (0.603, 0.039), (0.593, 0.056),
            (0.576, 0.060), (0.550, 0.032), (0.241, -0.170),
        ),
        120,
    )
    turned(
        "Replaceable shock liner", "Head", "carbon", center,
        (
            (0.486, -0.025), (0.570, -0.025), (0.587, 0.005),
            (0.600, 0.041), (0.609, 0.079), (0.610, 0.122),
            (0.607, 0.154), (0.598, 0.187), (0.586, 0.207),
            (0.573, 0.218), (0.559, 0.221), (0.545, 0.210),
            (0.522, 0.186), (0.486, 0.164),
        ),
        120,
    )
    turned(
        "Wraparound field marking", "Head", "orange", center,
        (
            (0.600, 0.056), (0.605, 0.056), (0.610, 0.060),
            (0.612, 0.070), (0.615, 0.095), (0.615, 0.124),
            (0.611, 0.139), (0.606, 0.142), (0.598, 0.142),
        ),
        120,
    )
    turned(
        "Rolled edge of padding", "Head", "porcelain", center,
        (
            (0.534, 0.173), (0.557, 0.171), (0.570, 0.184),
            (0.576, 0.201), (0.577, 0.215), (0.573, 0.229),
            (0.568, 0.237), (0.557, 0.239), (0.551, 0.236),
            (0.543, 0.221), (0.534, 0.210),
        ),
        120,
    )
    turned(
        "Continuous red backing between pads", "Head", "ruby", center,
        ((0.012, 0.182), (0.537, 0.182), (0.553, 0.207), (0.548, 0.225),
         (0.460, 0.238), (0.350, 0.253), (0.240, 0.266), (0.012, 0.269)),
        112,
        closed_section=False,
    )

    # 低い丸みで光を拾い、外周と中心で色の境目がつぶれにくくする。
    pad_section = (
        (0.037, -0.036), (0.91, -0.036), (0.98, -0.022),
        (1.0, -0.005), (0.985, 0.004), (0.95, 0.009),
        (0.87, 0.013), (0.66, 0.017), (0.36, 0.017),
        (0.13, 0.012), (0.034, 0.007), (0.0, 0.002),
    )
    for low, high, material in (
        (0.432, 0.551, "orange"),
        (0.318, 0.429, "porcelain"),
        (0.204, 0.315, "orange"),
        (0.096, 0.201, "porcelain"),
        (0.000, 0.093, "orange"),
    ):
        section = pad_section
        if low == 0:
            section = pad_section[:-4] + ((0.35, 0.018), (0.008, 0.019))
        profile = []
        for across, relief in section:
            radius = low + (high - low) * across
            depth = 0.271 - 0.156 * radius * radius
            profile.append((radius, depth + relief))
        turned(
            "Molded target pad", "Head", material, center, profile, 116,
            closed_section=low > 0,
        )

    # 四隅の留め具は外周の連続した色を残しながら、裏側までつかむ。
    for degrees in (45, 135, 225, 315):
        angle = math.radians(degrees)
        turned(
            "Latch isolation gasket", "Head", "black", center,
            (
                (0.550, -0.081), (0.579, -0.080), (0.613, -0.037),
                (0.629, 0.058), (0.630, 0.147), (0.618, 0.194),
                (0.598, 0.211), (0.566, 0.211), (0.565, 0.176),
            ),
            28,
            arc=(angle - 0.20, 0.40),
        )
        turned(
            "Forged latch bridge", "Head", "aluminum", center,
            (
                (0.551, -0.087), (0.557, -0.097), (0.579, -0.094),
                (0.595, -0.075), (0.624, -0.022), (0.634, 0.033),
                (0.638, 0.111), (0.633, 0.159), (0.622, 0.189),
                (0.604, 0.207), (0.583, 0.213), (0.572, 0.207),
                (0.575, 0.186), (0.602, 0.165), (0.614, 0.113),
                (0.602, 0.016), (0.567, -0.052),
            ),
            32,
            arc=(angle - 0.135, 0.27),
        )
        turned(
            "Release lever", "Head", "orange", center,
            (
                (0.519, -0.103), (0.524, -0.134), (0.535, -0.145),
                (0.567, -0.146), (0.580, -0.137), (0.588, -0.115),
                (0.582, -0.097), (0.565, -0.090), (0.529, -0.096),
            ),
            20,
            arc=(angle - 0.084, 0.168),
        )
        x = 0.575 * math.cos(angle)
        y = center[1] + 0.575 * math.sin(angle)
        rod("Captive stud", "Head", "black", (x, y, 0.184), (x, y, 0.216), 0.018)
        rod("Recessed fastener", "Head", "aluminum", (x, y, 0.208), (x, y, 0.219), 0.011, sides=8)

    turned(
        "Rear load spreader", "Head", "aluminum", center,
        (
            (0.055, -0.254), (0.242, -0.254), (0.266, -0.245),
            (0.277, -0.224), (0.278, -0.202), (0.262, -0.194),
            (0.227, -0.190), (0.055, -0.190),
        ),
        96,
        closed_section=False,
    )
    turned(
        "Inset electronics cover", "Head", "teal", center,
        (
            (0.008, -0.283), (0.123, -0.283), (0.161, -0.280),
            (0.189, -0.274), (0.217, -0.267), (0.233, -0.255),
            (0.239, -0.240), (0.235, -0.219), (0.008, -0.219),
        ),
        96,
        closed_section=False,
    )
    for step in range(6):
        angle = step * math.tau / 6
        turned(
            "Rear heat sink channels", "Head", "carbon", center,
            (
                (0.146, -0.279), (0.154, -0.290), (0.179, -0.285),
                (0.209, -0.278), (0.223, -0.268), (0.225, -0.255),
                (0.188, -0.257), (0.151, -0.272),
            ),
            20,
            arc=(angle + 0.07, 0.91),
        )

    # 的の下に機関を置き、垂直スイベルの接続を見せる。
    motor = (0, 0.30, -0.095)
    turned(
        "Ceramic lift motor nacelle", "Body", "porcelain", motor,
        (
            (0.132, -0.093), (0.168, -0.091), (0.192, -0.079),
            (0.210, -0.055), (0.221, -0.026), (0.222, 0.001),
            (0.215, 0.026), (0.202, 0.045), (0.176, 0.069),
            (0.151, 0.082), (0.116, 0.095), (0.092, 0.097),
            (0.076, 0.085), (0.090, 0.043), (0.115, -0.049),
        ),
        100,
        vertical=True,
    )
    turned(
        "Swivel bearing", "Body", "aluminum", motor,
        (
            (0.033, 0.052), (0.100, 0.052), (0.111, 0.067),
            (0.111, 0.084), (0.104, 0.096), (0.080, 0.104),
            (0.073, 0.116), (0.074, 0.144), (0.069, 0.153),
            (0.033, 0.153),
        ),
        72,
        vertical=True,
    )
    turned(
        "Recessed downward nozzle", "Body", "carbon", motor,
        (
            (0.065, -0.056), (0.081, -0.105), (0.103, -0.128),
            (0.134, -0.133), (0.159, -0.125), (0.165, -0.098),
            (0.163, -0.080), (0.155, -0.068), (0.121, -0.060),
            (0.093, -0.045), (0.065, -0.041),
        ),
        96,
        vertical=True,
    )
    turned(
        "Lift coil", "Body", "blue", motor,
        (
            (0.087, -0.104), (0.102, -0.121), (0.112, -0.123),
            (0.122, -0.118), (0.126, -0.109), (0.118, -0.101),
            (0.100, -0.096),
        ),
        96,
        vertical=True,
    )
    for step in range(7):
        angle = step * math.tau / 7
        turned(
            "Nozzle lip rib", "Body", "aluminum", motor,
            (
                (0.113, -0.115), (0.122, -0.135), (0.148, -0.139),
                (0.165, -0.132), (0.176, -0.113), (0.173, -0.092),
                (0.155, -0.080), (0.132, -0.099),
            ),
            12,
            arc=(angle, 0.22),
            vertical=True,
        )

    sensor = (0.084, 0.279, 0.084)
    turned(
        "Height sensor housing", "Body", "black", sensor,
        (
            (0.005, -0.036), (0.053, -0.036), (0.061, -0.020),
            (0.063, 0.003), (0.058, 0.021), (0.049, 0.029),
            (0.038, 0.030), (0.031, 0.012), (0.005, 0.012),
        ),
        56,
        closed_section=False,
    )
    turned(
        "Single rangefinder lens", "Body", "teal", sensor,
        ((0.003, 0.007), (0.035, 0.007), (0.036, 0.016), (0.032, 0.022),
         (0.022, 0.025), (0.003, 0.027)),
        48,
        closed_section=False,
    )
    rod("Ready lamp", "Body", "blue", (-0.050, 0.296, 0.105), (-0.050, 0.296, 0.122), 0.009)
