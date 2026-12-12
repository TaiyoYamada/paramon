"""対戦相手と練習用の的の色と光沢の変化を頂点に焼き込む。"""

from math import atan2, cos, sin


def coating(species, group, mat, position, normal):
    """直立時のワールド座標と法線から、色倍率と光沢の差分を返す。"""
    if (
        species == 0
        or mat in ("amber", "blue", "lime", "pink", "black", "carbon", "visor")
        or mat.startswith("iris_")
        or (species != 31 and group in ("Head", "ScreenLenses") and mat == "porcelain")
    ):
        return 0.0, 0.0

    x, y, z = position
    nx, ny, nz = normal
    across = abs(x)
    side = abs(nx)
    mottling = 0.56 * sin(18 * x - 14 * y + 19 * z + sin(9 * y + 8 * z)) + 0.44 * sin(
        28 * x + 19 * y - 12 * z
    )

    if species == 31:
        if group == "Head" and z > 0.16 and mat in ("orange", "porcelain"):
            # 正面の柔らかいパッドでは、光沢よりも押し跡の淡い濃淡を残す。
            rubbed = max(0.0, mottling + 0.15)
            return 0.018 * ny + 0.041 * mottling, -0.17 - 0.065 * rubbed
        if mat == "aluminum":
            # 角から先に曇る留め具と、奥に残る磨きの差。
            corner = 1 - max(side, abs(ny), abs(nz))
            abrasion = max(0.0, mottling + 0.20) * min(1.0, 4 * corner)
            return 0.045 * mottling + 0.095 * abrasion, 0.030 - 0.18 * abrasion
        return 0.045 * mottling + 0.025 * ny, 0.052 * mottling - 0.041

    if species == 5:
        # 曲面で斜めを向く面に、塗装が薄くなった領域を広く焼く。
        bevel = 1 - max(side, abs(ny), abs(nz))
        scuff = max(0.0, mottling + 0.30) * min(1.0, 5 * bevel) ** 2
        wash = sin(8 * y + 4 * z + 3 * across)
        light = 0.024 * wash + 0.035 * mottling
        if mat == "aluminum":
            return light + 0.13 * scuff, -0.018 - 0.15 * scuff
        if mat in ("porcelain", "orange"):
            return light + 0.10 * scuff, -0.035 - 0.14 * scuff
        return light, -0.035

    if species == 1 and (mat == "stone" or (mat == "slate" and group != "Head")):
        # 断面が粗い岩では、細いひびよりも広い地層の境目を見せる。
        strata = cos(15 * (y + 0.22 * x - 0.36 * z) + 0.70 * sin(7 * x + 4 * z))
        fissure = max(0.0, strata) ** 3
        return (
            0.06 + 0.09 * abs(ny) - 0.24 * fissure + 0.09 * mottling,
            -0.02 - 0.10 * fissure + 0.07 * mottling,
        )

    if species == 2 and mat == "ocean":
        ridge = cos(6 * z - 7 * y + 3 * across)
        shoulder = max(0.0, 0.8 * side + 0.5 * ny)
        return (
            0.075 * ridge + 0.10 * shoulder + 0.06 * mottling,
            -0.04 + 0.15 * shoulder + 0.05 * mottling,
        )

    if species == 3:
        if mat in ("ruby", "orange") and group.endswith(("Wing", "Outer")):
            # 膜の折り目をまたぐ広い濃淡なら、翼をたたんでも模様が残る。
            fold = cos(10 * (y - 0.62 * across) + 6 * z)
            return 0.12 * fold + 0.07 * (across - 0.7), -0.05 + 0.08 * fold
        if mat == "ruby" and group in ("Body", "Head", "Tail"):
            scale_rows = cos(17 * y + 9 * z + 1.6 * cos(11 * across))
            return (0.09 * scale_rows - 0.05) * side, 0.07 * side

    if species == 4 and mat == "moss" and group in ("Body", "Head"):
        # 殻の断面に沿わせて、正面と側面の両方に縦筋を回す。
        ribs = cos(5 * atan2(x, z) + 0.5 * sin(5 * y))
        ribs *= min(1.0, 6 * (across + abs(z)))
        return 0.055 + 0.26 * ribs, 0.02 + 0.07 * ribs

    if (
        species == 6
        and mat == "gold"
        and (group == "Body" or group.endswith(("Wing", "Outer")))
    ):
        ribbon = max(0.0, cos(8 * across - 4 * z + 0.9 * cos(5 * z))) ** 2
        gleam = ribbon * (0.55 + 0.45 * max(0.0, ny))
        return -0.12 + 0.35 * gleam, -0.07 + 0.25 * gleam

    if species == 7 and (
        (mat == "ocean" and group in ("Body", "Head", "Tail"))
        or (mat in ("teal", "violet") and group.endswith("Wing"))
    ):
        ribbon = cos(15 * (y - 0.10 * z) + 0.95 * sin(5 * z) + 2.2 * across)
        sheen = max(0.0, ribbon) * (0.4 + 0.6 * side)
        return 0.10 * ribbon + 0.07 * sheen, -0.07 + 0.25 * sheen

    if (
        species == 8
        and mat in ("porcelain", "ocean")
        and (group in ("Body", "Tail") or group.endswith(("Wing", "Outer")))
    ):
        sweep = cos(8 * z - 5 * across + 3 * y)
        return 0.075 * sweep + 0.035 * ny, 0.06 + 0.06 * sweep

    if species == 9 and mat in ("moss", "leaf"):
        if group.endswith(("Leg", "Shin")):
            # 太腿の最も広い列を斜めに横切り、正面寄りにも一部を見せる。
            band = cos(22 * (y - 0.68 + 0.60 * z))
            stripe = max(0.0, min(1.0, 0.5 + band))
            return 0.13 - 0.52 * stripe * (0.45 + 0.55 * side), -0.10 * stripe
        if group == "Body":
            # 胴の断面間隔に合わせて斑点を置き、隣の断面にも色を残す。
            front_spot = ((y - 1.07) / 0.17) ** 2 + ((z - 0.13) / 0.15) ** 2
            rear_spot = ((y - 0.89) / 0.15) ** 2 + ((z + 0.16) / 0.17) ** 2
            spots = max(0.0, 1.0 - min(front_spot, rear_spot)) * side
            return 0.11 * side - 0.58 * spots, -0.11 * spots
        if group == "Tail" or (group == "Head" and mat == "leaf"):
            horizontal = cos(13 * z + 5 * across + 0.65 * sin(11 * y))
            vertical = cos(15 * y - 4 * across + 0.70 * sin(9 * z))
            spots = max(0.0, (horizontal + vertical) / 2) * side
            return 0.055 * ny - 0.27 * spots, -0.09 * spots

    if species == 10 and (
        (mat == "wine" and group in ("Body", "Head", "Tail"))
        or (mat == "violet" and group == "Body" and y > 0.91)
    ):
        pearl = max(0.0, 0.87 * side + 0.49 * ny)
        wash = cos(7 * y + 4 * z - 2 * across)
        return 0.07 * wash + 0.09 * pearl, -0.05 + 0.18 * pearl

    flank = min(1.0, 0.5 * side + 0.5 * max(0.0, -ny))
    return 0.06 * mottling - 0.05 * flank, 0.065 * mottling - 0.035 * flank
