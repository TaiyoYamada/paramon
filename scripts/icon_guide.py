"""設定画面に並べる地球儀と取り扱い説明書の原型。"""

import math

from mathutils import Vector
from mathutils.geometry import tessellate_polygon

from render_actions import assembly, casting, disc, rounded
from render_instruments import mesh, panel
from render_moves import glaze, orb, smooth_profile, sweep


def raised_land(name, outline, ivory):
    points = [Vector(point) for point in rounded(outline, 0.24)]
    faces = tessellate_polygon([points])
    coast = {(i, i + 1) for i in range(len(points) - 1)}
    coast.add((0, len(points) - 1))
    # 海岸だけを分割すると内陸の三角形が球の中に沈む。
    for _ in range(2):
        midpoints = {}
        divided = []
        for a, b, c in faces:
            mids = []
            for start, end in ((a, b), (b, c), (c, a)):
                edge = (min(start, end), max(start, end))
                if edge not in midpoints:
                    midpoints[edge] = len(points)
                    points.append((points[start] + points[end]) * 0.5)
                mids.append(midpoints[edge])
            ab, bc, ca = mids
            divided.extend(((a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)))
        coast = {
            (end, midpoints[(a, b)]) for a, b in coast for end in (a, b)
        }
        faces = divided

    shore = {index for edge in coast for index in edge}
    vertices = []
    for index, (x, z) in enumerate(points):
        radius = 0.814 if index in shore else 0.836
        vertices.append((radius * x, -radius * math.sqrt(1 - x * x - z * z), radius * z))
    outward = [
        (a, b, c) if (points[b] - points[a]).cross(points[c] - points[a]) > 0 else (a, c, b)
        for a, b, c in faces
    ]
    land = mesh(name, vertices, outward, ivory)
    land.modifiers.new("海面まで埋める浮彫の厚み", "SOLIDIFY").thickness = 0.048
    for face in land.data.polygons:
        face.use_smooth = True
    return land


def globe():
    water = glaze("地球儀の青緑の七宝", "1C747B", "41B5AE", metal=0.24, rough=0.29, texture=0.006)
    ivory = glaze("海岸を浮かせた乳白色の陶磁", "D6C8A7", "FFF5D8", rough=0.35, glow=0.1)
    copper = glaze("地球儀の赤銅", "77402D", "CF784F", metal=0.66, rough=0.30, texture=0.012)
    gold = glaze("子午儀の磨いた縁", "AB6844", "F0AB64", metal=0.58, rough=0.27)
    oxide = glaze("台座のくぼみに残る酸化膜", "422923", "78513E", metal=0.48, rough=0.40)

    center = (0, 0, 0.24)
    orb("七宝仕上げの海", center, (0.8, 0.8, 0.8), water)
    outlines = (
        ("二つの半島が連なる西の大陸", [
            (-0.73, 0.33), (-0.66, 0.54), (-0.46, 0.67), (-0.23, 0.61), (-0.13, 0.49),
            (-0.24, 0.35), (-0.18, 0.22), (-0.30, 0.13), (-0.41, 0.15), (-0.43, 0.04),
            (-0.31, -0.05), (-0.16, -0.08), (-0.09, -0.23), (-0.19, -0.38),
            (-0.29, -0.45), (-0.35, -0.64), (-0.46, -0.71), (-0.50, -0.48),
            (-0.49, -0.24), (-0.58, -0.08), (-0.60, 0.09), (-0.72, 0.19),
        ]),
        ("湾に囲まれた東の大陸", [
            (-0.11, 0.06), (-0.10, 0.18), (0.06, 0.23), (0.16, 0.38), (0.04, 0.44),
            (0.25, 0.61), (0.45, 0.60), (0.66, 0.53), (0.78, 0.36), (0.71, 0.20),
            (0.59, 0.25), (0.56, 0.11), (0.45, 0.16), (0.33, 0.08), (0.27, -0.02),
            (0.34, -0.13), (0.26, -0.31), (0.12, -0.42), (0.01, -0.31), (-0.02, -0.10),
        ]),
        ("南の大きな島", [
            (0.34, -0.44), (0.42, -0.31), (0.54, -0.26), (0.70, -0.34), (0.65, -0.48),
            (0.54, -0.48), (0.44, -0.55),
        ]),
    )
    lands = [raised_land(name, outline, ivory) for name, outline in outlines]
    assembly(lands, position=center, angles=(-12, 20, -3))

    arc = []
    polished_edge = []
    for step in range(49):
        fraction = step / 48
        theta = math.radians(66 + 180 * fraction)
        x, z = math.cos(theta), math.sin(theta)
        width = 0.044 + 0.012 * math.sin(math.pi * fraction)
        arc.append((0.95 * x, 0, center[2] + 0.95 * z, width, 0.071))
        polished_edge.append((0.976 * x, -0.059, center[2] + 0.976 * z, 0.012, 0.012))
    sweep("鋳造した弓形の子午儀", arc, copper, sides=20)
    sweep("子午儀の磨いた外肩", polished_edge, gold)
    for angle in range(110, 222, 14):
        theta = math.radians(angle)
        x, z = math.cos(theta), math.sin(theta)
        sweep("子午儀の彫り目盛り", [
            (radius * x, -0.069, center[2] + radius * z, 0.009, 0.005)
            for radius in (0.921, 0.957)
        ], oxide, sides=10)

    theta = math.radians(66)
    for sign in (-1, 1):
        x, z = sign * math.cos(theta), sign * math.sin(theta)
        sweep("地軸を受ける軸金", [
            (radius * x, 0, center[2] + radius * z, width, width)
            for radius, width in ((0.78, 0.050), (0.89, 0.055), (0.92, 0.092), (0.96, 0.065))
        ], gold, sides=24)

    sweep("赤銅台座の挽き物", [
        (-0.12, 0, z, width, depth) for z, width, depth in (
            (-1.08, 0.53, 0.41), (-1.06, 0.63, 0.47), (-1.01, 0.66, 0.49),
            (-0.96, 0.63, 0.47), (-0.93, 0.56, 0.42), (-0.90, 0.43, 0.34),
            (-0.87, 0.35, 0.28), (-0.84, 0.26, 0.22), (-0.83, 0.10, 0.08),
        )
    ], copper, sides=48)
    sweep("台座の裾の刃先", [
        (-0.12, 0, -1.044, 0.639, 0.479), (-0.12, 0, -1.030, 0.652, 0.485),
        (-0.12, 0, -1.019, 0.654, 0.487),
    ], gold, sides=48)
    sweep("地球儀を支える首", smooth_profile([
        (-0.12, 0, -0.89, 0.25, 0.22), (-0.16, 0, -0.81, 0.18, 0.17),
        (-0.22, 0, -0.75, 0.11, 0.13), (-0.31, 0, -0.70, 0.09, 0.10),
        (-0.37, 0, -0.63, 0.092, 0.09),
    ]), copper, sides=32)


def manual():
    cloth = glaze("表紙の青緑の製本クロス", "14797C", "3DACA5", rough=0.43, glow=0, texture=0.020)
    spine = glaze("背をくるむ深い青緑の革", "135053", "299082", rough=0.37, glow=0, texture=0.015)
    shoulder = glaze("クロスの折り返し", "2D8D86", "63BBB2", rough=0.39, glow=0)
    paper = glaze("厚い本文用紙の小口", "D6C49E", "FFF0CA", rough=0.62, glow=0.04)
    seam = glaze("折丁と折丁の間", "A18C6B", "CEB893", rough=0.72, glow=0)
    amber = glaze("琥珀色の織り栞", "A74F13", "FFBF47", rough=0.43, glow=0.04, texture=0.013)
    porcelain = glaze("案内記号の白磁", "ECE5CD", "FFFBED", rough=0.26, glow=0.11)

    board = rounded([
        (-0.72, -0.97), (0.60, -0.97), (0.71, -0.90), (0.71, 0.90),
        (0.61, 0.98), (-0.68, 0.98), (-0.77, 0.87), (-0.77, -0.86),
    ], 0.30)
    board_rings = (
        (0.965, 0.292, 0, 1), (0.995, 0.282, 0, 0), (1, 0.254, 0, 0),
        (0.997, 0.228, 0, 2), (0.977, 0.213, 0, 1),
    )
    objects = [casting("後ろの表紙", board, board_rings, (cloth, spine, shoulder))]
    front_rings = [(scale, y - 0.54, bulge, mat) for scale, y, bulge, mat in board_rings]
    front_rings[-1] = (0.977, -0.334, 0, 0)
    objects.append(casting("角をくるんだ前表紙", board, front_rings, (cloth, spine, shoulder)))

    leaf = rounded([
        (-0.67, -0.91), (0.57, -0.91), (0.64, -0.86), (0.65, 0.85),
        (0.59, 0.92), (-0.67, 0.92), (-0.70, 0.83), (-0.70, -0.85),
    ], 0.37)
    signatures = []
    for index in range(5):
        back = 0.219 - index * 0.088
        signatures.extend(((0.994, back, 0, 0), (1, back - 0.010, 0, 0),
                           (1, back - 0.078, 0, 1)))
    signatures.append((0.990, -0.237, 0, 0))
    objects.append(casting("五つの折丁を綴じた本文", leaf, signatures, (paper, seam)))

    objects.append(sweep("丸背のふくらみ", smooth_profile([
        (-0.65, 0, -0.98, 0.112, 0.238), (-0.68, 0, -0.92, 0.134, 0.252),
        (-0.68, 0, -0.82, 0.145, 0.291), (-0.68, 0, 0.82, 0.149, 0.295),
        (-0.67, 0, 0.93, 0.133, 0.255), (-0.65, 0, 0.98, 0.101, 0.230),
    ]), spine, sides=32))
    objects.append(sweep("表紙の開き溝", [
        (-0.58, -0.331, z, width, 0.009) for z, width in (
            (-0.90, 0.009), (-0.84, 0.020), (0.85, 0.020), (0.92, 0.009),
        )
    ], spine, sides=16))

    stem = rounded([
        (-0.20, -0.51), (0.23, -0.51), (0.23, -0.40), (0.12, -0.38),
        (0.12, 0.20), (-0.15, 0.15), (-0.15, 0.04), (-0.09, 0.02),
        (-0.09, -0.38), (-0.20, -0.42),
    ], 0.26)
    objects.append(casting("表紙に象嵌した白磁の案内記号", stem, (
        (1.06, -0.326, 0, 0), (1.06, -0.339, 0, 0),
        (1.00, -0.348, 0, 1), (0.94, -0.377, 0, 1), (0.84, -0.383, 0, 1),
    ), (spine, porcelain)))
    dot = disc("案内記号の丸い白磁", (
        (0.146, -0.326, 0), (0.143, -0.343, 0), (0.132, -0.347, 1),
        (0.121, -0.378, 1), (0.101, -0.385, 1),
    ), (spine, porcelain))
    dot.location = (-0.005, 0, 0.412)
    objects.append(dot)
    objects.append(panel("小口の奥から垂れる琥珀色の織り栞", [
        (0.33, -0.16, -0.84), (0.34, -0.20, -0.97), (0.36, -0.29, -1.22),
        (0.47, -0.31, -1.16), (0.56, -0.32, -1.24), (0.57, -0.23, -0.98),
        (0.53, -0.16, -0.85),
    ], amber, 0.025, 0.009))
    assembly(objects, angles=(1, -7, -17))
