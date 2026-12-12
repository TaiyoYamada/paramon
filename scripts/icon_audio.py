"""音の設定に使うヘッドホンと卓上モニターを造形する。"""

import math

from render_actions import assembly, casting, disc, rounded
from render_instruments import grain, mesh
from render_keys import finish
from render_moves import glaze, orb, smooth_profile, sweep


def headphones():
    lemon = glaze("レモン色の焼付け塗装", "E8BA15", "FFF07A", rough=0.24, glow=0.08)
    nickel = glaze("ヘアライン仕上げの地金", "6C7983", "ECF2EB", metal=0.68, texture=0.008)
    graphite = glaze("耳あての濃い藍色の地金", "192936", "465C6B", metal=0.40, rough=0.32)
    leather = grain(finish("濃紺の柔らかい表皮", "26354D", 0, 0.48, clear=0.12), 79, 0.012)
    lining = grain(finish("吸音布", "121B29", 0, 0.81), 101, 0.021)
    thread = finish("藍色の表皮を縫う糸", "647A91", 0, 0.59)

    bridge = [
        (-0.73, 0.06, -0.20, 0.058, 0.112), (-0.73, 0.06, 0.15, 0.077, 0.145),
        (-0.65, 0.05, 0.52, 0.086, 0.166), (-0.40, 0.025, 0.79, 0.102, 0.182),
        (0, 0, 0.89, 0.107, 0.197),
        (0.40, 0.025, 0.79, 0.102, 0.182), (0.65, 0.05, 0.52, 0.086, 0.166),
        (0.73, 0.06, 0.15, 0.077, 0.145), (0.73, 0.06, -0.20, 0.058, 0.112),
    ]
    pad = [
        (-0.60, 0.037, 0.44, 0.020, 0.091), (-0.52, 0.024, 0.54, 0.063, 0.143),
        (-0.34, 0.006, 0.69, 0.079, 0.170), (0, -0.018, 0.776, 0.081, 0.175),
        (0.34, 0.006, 0.69, 0.079, 0.170), (0.52, 0.024, 0.54, 0.063, 0.143),
        (0.60, 0.037, 0.44, 0.020, 0.091),
    ]
    objects = [
        sweep("頭の上で幅を広げた黄色のバンド", smooth_profile(bridge), lemon, sides=40),
        sweep("バンドの内側のクッション", smooth_profile(pad), leather, sides=36),
    ]
    outline = rounded([
        (-0.20, -0.44), (0.15, -0.46), (0.33, -0.32), (0.38, -0.06),
        (0.35, 0.23), (0.22, 0.41), (-0.04, 0.46), (-0.27, 0.36),
        (-0.38, 0.17), (-0.39, -0.14), (-0.33, -0.33),
    ], 0.46)
    for side in (-1, 1):
        shell = casting("密閉型の耳あてのシェル", outline, (
            (0.72, 0.25, 0, 0), (0.87, 0.236, 0, 0), (0.97, 0.19, 0, 0),
            (1.015, 0.11, 0, 0), (1.014, 0.043, 0, 2), (1.0, -0.018, 0, 2),
            (0.974, -0.061, 0, 1), (0.918, -0.089, 0, 1), (0.87, -0.088, 0, 1),
        ), (lemon, graphite, nickel))
        cushion = casting("耳を覆う袋縫いのパッド", outline, (
            (0.88, -0.073, 0, 0), (0.953, -0.098, 0, 0), (1.005, -0.149, 0, 0),
            (1.013, -0.205, 0, 0), (0.975, -0.272, 0, 0), (0.910, -0.302, 0, 0),
            (0.811, -0.319, 0, 0), (0.698, -0.307, 0, 0), (0.610, -0.280, 0, 0),
            (0.566, -0.233, 0, 0), (0.560, -0.188, 0, 1), (0.52, -0.182, 0, 1),
        ), (leather, lining))
        cups = [shell, cushion]
        for part in cups:
            for face in part.data.polygons:
                face.use_smooth = face.loop_total == 4

        # パッドの丸みが返る位置に糸を置くと、内側のくぼみを光で追える。
        for index in range(0, len(outline), 2):
            x, z = outline[index]
            tx, tz = outline[(index + 1) % len(outline)]
            end_x = 0.91 * (0.36 * x + 0.64 * tx)
            end_z = 0.91 * (0.36 * z + 0.64 * tz)
            cups.append(sweep("耳あての表皮を縫う目", [
                (0.91 * x, -0.304, 0.91 * z, 0.003, 0.003),
                ((0.91 * x + end_x) / 2, -0.310, (0.91 * z + end_z) / 2, 0.008, 0.006),
                (end_x, -0.304, end_z, 0.003, 0.003),
            ], thread, sides=8))

        for branch in (-1, 1):
            cups.append(sweep("耳あてを回せる鍛造フォーク", smooth_profile([
                (0, 0.095, 0.55, 0.075, 0.080),
                (branch * 0.21, 0.175, 0.448, 0.060, 0.067),
                (branch * 0.355, 0.144, 0.284, 0.050, 0.060),
                (branch * 0.391, 0.121, 0.085, 0.078, 0.078),
            ]), nickel, sides=24))
            cups.append(orb("フォーク先端の回転軸", (branch * 0.421, 0.12, 0.08),
                            (0.046, 0.076, 0.078), graphite))
        assembly(cups, position=(side * 0.73, -0.05, -0.44), angles=(0, side * 5, -side * 56))
        objects.extend(cups)
    assembly(objects, angles=(-5, -8, -9))


def speaker():
    paint = glaze("モニターの橙色の琺瑯", "FF6C28", "C5320D", rough=0.23,
                  glow=0.04, texture=0.009)
    edge = glaze("琺瑯の肩に残る明るい橙", "FFA34B", "F27024", rough=0.24, glow=0.06)
    back = glaze("モニターの焼き付け素地", "503233", "8B422B", metal=0.36, rough=0.42)
    alloy = glaze("スピーカーの切削ベゼル", "424B51", "B9C9CB", metal=0.66, rough=0.27)
    rubber = grain(finish("ウーファーを支えるブチルゴム", "1C242B", 0, 0.46), 51, 0.012)
    paper = grain(finish("抄紙したスピーカーコーン", "353E47", 0.09, 0.57), 85, 0.023)
    dust = glaze("コーン中央の布を張ったドーム", "161F2B", "536575", metal=0.20,
                 rough=0.39, glow=0.012, texture=0.012)

    sides = 96
    angles = [index * math.tau / sides for index in range(sides)]
    outline = [
        (0.835 * math.copysign(abs(math.cos(angle)) ** 0.55, math.cos(angle)),
         0.95 * math.copysign(abs(math.sin(angle)) ** 0.53, math.sin(angle)))
        for angle in angles
    ]
    woofer_z = -0.157
    # 外殻の角を丸めた矩形から円い開口へつなぎ、同じ肉厚のケースに見せる。
    rings = (
        (0.77, 0.59, 0, 0), (0.88, 0.54, 0, 0), (0.94, 0.46, 0, 1),
        (0.99, 0.21, 0, 1), (1.00, -0.17, 0, 1), (0.992, -0.36, 0, 1),
        (0.975, -0.442, 0, 2), (0.942, -0.492, 0, 1), (0.908, -0.514, 0, 1),
        (0, -0.518, 0.681, 2), (0, -0.504, 0.651, 0),
        (0, -0.451, 0.635, 0), (0, -0.320, 0.634, 0),
    )
    vertices = []
    for scale, depth, radius, _ in rings:
        if radius:
            vertices.extend((radius * math.cos(a), depth, woofer_z + radius * math.sin(a)) for a in angles)
        else:
            vertices.extend((scale * x, depth, scale * z) for x, z in outline)
    faces = [tuple(reversed(range(sides)))]
    for row in range(len(rings) - 1):
        for index in range(sides):
            start = row * sides + index
            end = row * sides + (index + 1) % sides
            faces.append((start, end, end + sides, start + sides))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    housing = mesh("前面を刳り抜いた琺瑯の筐体", vertices, faces, back)
    housing.data.materials.append(paint)
    housing.data.materials.append(edge)
    for face in housing.data.polygons[1:-1]:
        row = (face.index - 1) // sides
        face.material_index = rings[row][3]
        face.use_smooth = True

    woofer = disc("大口径ウーファーのダンパーと紙のコーン", (
        (0.620, -0.342, 0), (0.638, -0.442, 0), (0.650, -0.492, 0),
        (0.636, -0.530, 0), (0.603, -0.543, 0), (0.586, -0.531, 1),
        (0.571, -0.552, 1), (0.541, -0.563, 1), (0.514, -0.553, 1),
        (0.488, -0.520, 2), (0.433, -0.471, 2), (0.365, -0.434, 2),
        (0.274, -0.395, 2), (0.201, -0.384, 3), (0.166, -0.417, 3),
        (0.110, -0.453, 3), (0.050, -0.469, 3), (0.014, -0.472, 3),
    ), (alloy, rubber, paper, dust))
    woofer.location.z = woofer_z
    tweeter = disc("上部のソフトドームツイーター", (
        (0.143, -0.486, 0), (0.168, -0.508, 0), (0.165, -0.546, 0),
        (0.145, -0.566, 0), (0.119, -0.557, 1), (0.086, -0.541, 1),
        (0.068, -0.563, 2), (0.040, -0.576, 2), (0.012, -0.582, 2),
    ), (alloy, rubber, dust))
    tweeter.location.z = 0.694
    for driver in (woofer, tweeter):
        for face in driver.data.polygons:
            face.use_smooth = face.loop_total == 4

    signal = glaze("通電を知らせるミント色の灯", "3F9980", "BDFFD6", glow=0.48)
    objects = [housing, woofer, tweeter]
    objects.append(orb("点灯する小さな電源ランプ", (-0.401, -0.52, 0.679),
                       (0.045, 0.021, 0.034), signal))
    for x in (-0.52, 0.52):
        for y in (-0.265, 0.32):
            objects.append(orb("机の振動を抑えるゴム足", (x, y, -0.884),
                               (0.146, 0.155, 0.092), rubber))
    assembly(objects, angles=(3, -6, -17))
