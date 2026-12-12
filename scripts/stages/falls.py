"""発電設備から、峡谷の奥へ降る光のカーテン。"""

import math
from random import Random

from atmosphere import aerial, clouds, lookup, material, noise, rgb, ring, sky
from flow import mark_streams
from land import box, link, mesh, point
from mathutils import Vector


def falling_light():
    mat = material("Ionized filaments", "9CF8FF", roughness=0.32, glow=1.78)
    tree = mat.node_tree
    xyz = tree.nodes.new("ShaderNodeTexCoord").outputs["Object"]
    filaments = noise(tree, xyz, 2.1, 4, (1.9, 1.25, 0.036), 0.52)
    color = lookup(
        tree,
        filaments,
        (
            (0.14, rgb("125183")),
            (0.43, rgb("288BAE")),
            (0.64, rgb("84E8F9")),
            (0.83, (1.48, 2.18, 2.45)),
        ),
    )
    shader = tree.nodes["Principled BSDF"]
    tree.links.new(color, shader.inputs["Emission Color"])
    tree.links.new(color, shader.inputs["Base Color"])
    return mat


def curtain(mat, origin, angle, width, top, bottom, seed):
    rng = Random(seed)
    right = point(angle + 90, 1)
    forward = point(angle, 1)
    vertices = []
    faces = []
    columns, rows = 4, 22
    streams = max(17, int(width * 1.6))
    for i in range(streams):
        fraction = (i + 0.5) / streams
        x = (fraction - 0.5) * width
        ribbon = width / streams * rng.uniform(0.48, 0.76)
        phase = rng.uniform(-math.pi, math.pi)
        depth = rng.uniform(-0.8, 1.4)
        head = top + 1.3 * math.cos(fraction * math.tau * 1.4)
        base = bottom + rng.uniform(-8.4, 1)
        for j in range(rows):
            drop = j / (rows - 1)
            sway = 0.56 * math.sin(phase + drop * 3.8) * drop
            spread = drop**2.6 * (x * 0.22 + math.sin(phase) * 1.8)
            start = len(vertices)
            for k in range(columns):
                flank = k / (columns - 1) - 0.5
                pos = origin + right * (x + sway + spread + flank * ribbon)
                pos += forward * (
                    depth - drop**1.8 * 11 + 0.52 * math.sin(drop * 10 + phase)
                )
                pos.z += head + (base - head) * drop
                vertices.append(pos)
                if j and k:
                    index = start + k
                    faces.append(
                        (index - columns - 1, index - 1, index, index - columns)
                    )
    item = mesh("Trailing luminous fibers", mat, vertices, faces)
    mark_streams(item.data, vertices, streams, rows, columns, seed)


def skeletal_terrace(sides, origin, angle, width, height, front, structure):
    enamel, basalt, plate, white, cyan = structure
    right = point(angle + 90, 1)
    forward = point(angle, 1)

    def pos(x, y, z):
        return origin + right * x + forward * y + Vector((0, 0, z))

    box(
        "Sill flange", plate, pos(0, 5, height + 1.1), (width + 20, 14, 4.2), angle, 0.6
    )
    box(
        "Ceramic lintel",
        enamel,
        pos(0, 5.9, height + 3.7),
        (width + 15, 10.5, 1.52),
        angle,
        0.42,
    )
    box(
        "Continuous utility spine",
        basalt,
        pos(0, 8.4, height + 4.9),
        (width + 5, 4.6, 1.9),
        angle,
        0.32,
    )
    box(
        "Precision slot feed",
        cyan,
        pos(0, -1.06, height + 0.91),
        (width + 3.5, 0.65, 0.7),
        angle,
        0.12,
    )
    for i in range(sides):
        x = ((i + 0.5) / sides - 0.5) * (width + 15)
        box(
            "Emitter head",
            basalt,
            pos(x, -0.27, height + 1.12),
            (0.55, 2.8, 2.48),
            angle,
            0.15,
        )
        box(
            "Emitter status inset",
            white,
            pos(x, -1.68, height + 1.64),
            (0.16, 0.08, 0.72),
            angle,
            0.035,
        )
        if i % 3 == 0:
            link(
                plate,
                pos(x, 3.8, height + 2),
                pos(x, 11.2, height + 7.5),
                0.37,
                0.68,
                6,
            )
    for side in (-1, 1):
        edge = side * (width * 0.5 + 7)
        box(
            "Load column",
            basalt,
            pos(edge, 7, height * 0.51),
            (5.8, 15, height + 38),
            angle,
            0.85,
        )
        box(
            "Outer armor skin",
            enamel,
            pos(edge - side * 2.4, -0.7, (height - 5) * 0.45),
            (1.1, 0.95, height + 32),
            angle,
            0.25,
        )
        link(
            plate,
            pos(edge, 7, height + 5),
            pos(edge + side * 9, 7, height - 22),
            0.73,
            0.84,
            6,
        )
        for j in range(5):
            box(
                "Column attachment",
                plate,
                pos(edge, -0.54, height - j * 8.7),
                (6.25, 2.67, 1.06),
                angle,
                0.21,
            )
            box(
                "Service access light",
                cyan,
                pos(edge, -2.03, height - j * 8.7),
                (1.4, 0.44, 0.31),
                angle,
                0.09,
            )
    if front:
        for i in range(9):
            x = (i - 4) * (width / 8.4)
            box(
                "Antenna housing",
                basalt,
                pos(x, 10.1, height + 7.5),
                (1.5, 1.45, 2.8),
                angle,
                0.14,
            )
            link(
                enamel,
                pos(x, 10.1, height + 7.8),
                pos(x, 10.1, height + 12.8 + (i % 3) * 0.7),
                0.1,
                0.5,
                6,
            )


def aqueduct(start, end, structure, amber):
    start_angle, start_distance, _, start_height, _ = start
    end_angle, end_distance, _, end_height, _ = end
    enamel, basalt, titanium, _, _ = structure
    vertices = []
    faces = []
    sections = 48
    profile = (
        (-1.00, 0.28, 2),
        (-0.95, 0.54, 0),
        (-0.75, 0.57, 2),
        (-0.68, 0.38, 1),
        (-0.60, 0.02, 1),
        (-0.42, -0.22, 1),
        (0.42, -0.22, 1),
        (0.60, 0.02, 1),
        (0.68, 0.38, 2),
        (0.75, 0.57, 0),
        (0.95, 0.54, 2),
        (1.00, 0.28, 2),
        (0.82, -0.30, 1),
        (0.54, -0.65, 1),
        (-0.54, -0.65, 1),
        (-0.82, -0.30, 2),
    )
    columns = len(profile)
    for i in range(sections + 1):
        t = i / sections
        bow = math.sin(math.pi * t) ** 2
        angle = start_angle + (end_angle - start_angle) * t
        distance = start_distance + (end_distance - start_distance) * t
        height = start_height + (end_height - start_height) * t
        center = point(angle, distance + 10 + bow * 27, height + 5 - bow * 8)
        across = point(angle, 1)
        width = 3.4 + bow * 1.8
        for offset, elevation, _ in profile:
            vertices.append(
                center + across * (width * offset) + Vector((0, 0, 3 * elevation))
            )
        if i:
            row = i * columns
            for j in range(columns):
                k = (j + 1) % columns
                faces.append((row - columns + j, row + j, row + k, row - columns + k))
        if 0 < i < sections and i % 6 == 0:
            box(
                "Aqueduct inspection light",
                amber,
                center - across * (width * 1.005) + Vector((0, 0, 0.95)),
                (1.25, 0.24, 0.30),
                angle,
                0.08,
            )
    channel = mesh("Suspended recirculation channel", basalt, vertices, faces)
    channel.data.materials.append(enamel)
    channel.data.materials.append(titanium)
    for face in channel.data.polygons:
        face.material_index = profile[face.index % columns][2]


def cistern(bay, side, radius, structure, amber):
    angle, distance, width, height, _ = bay
    enamel, basalt, titanium, _, _ = structure
    right = point(angle + 90, 1)
    forward = point(angle, 1)
    center = point(angle, distance + 13, height + 10) + right * (side * width * 0.57)
    # 開口部を上流側に残し、吐出スロットの上へ張り出す。
    start = math.radians(145 - angle)
    span = math.radians(250)
    ring(
        "Cistern rolled exterior",
        titanium,
        center,
        (0, 0, 1),
        radius,
        (
            (-8, -6.8),
            (-5.9, -7.4),
            (-3.2, -6.3),
            (0, -3.1),
            (0.8, -0.9),
            (0.4, 0.2),
            (-0.7, 0.5),
            (-1.8, -1.1),
            (-3.8, -4.1),
            (-8, -5.4),
        ),
        start,
        span,
        72,
    )
    ring(
        "Cistern enamel coping",
        enamel,
        center,
        (0, 0, 1),
        radius,
        ((-0.88, 0.18), (0.36, 0.18), (0.2, 0.62), (-0.7, 0.65)),
        start,
        span,
        72,
    )
    ring(
        "Cistern filter bed",
        basalt,
        center,
        (0, 0, 1),
        radius,
        ((-9.2, -6), (-3.8, -4.3), (-3.5, -4.1), (-9.2, -4.8)),
        start,
        span,
        72,
    )
    for offset in (-0.72, 0, 0.72):
        seat = point(angle, distance + 7, height + 1) + right * (
            offset * (width * 0.5 + 7)
        )
        mount = center + right * (offset * (radius - 6)) - forward * (radius * 0.38)
        mount.z -= 5.8
        link(basalt, seat, mount, 1.32, 0.55, 8)
    for fraction in (0.07, 0.21, 0.35, 0.49, 0.63, 0.77, 0.91):
        theta = start + span * fraction
        ring(
            "Cistern rim service marker",
            amber,
            center,
            (0, 0, 1),
            radius,
            ((0.46, -0.68), (0.74, -0.68), (0.74, -0.39), (0.42, -0.39)),
            theta,
            1.3 / radius,
            3,
        )


def build(scene):
    rng = Random(131)
    sky(
        scene,
        ("27394D", "3A5267", "23516D", "11253A"),
        (0.51, -0.28, 0.72),
        "BBE3F1",
        2.3,
        0.77,
    )
    structure = (
        material("Pale ceramic edge", "8CA6AB", 0.32, 0.29),
        material("Graphite structural frame", "344652", 0.49, 0.36),
        material("Titanium exterior grill", "627B87", 0.54, 0.29),
        material("White door illumination", "D8FBFF", 0, 0.31, 2),
        material("Cyan live bus", "5CD4EA", 0.16, 0.31, 2.2),
    )
    water = falling_light()
    scenes = (
        (-8.7, 147, 32, 31, -44),
        (10, 194, 19, 19, -49),
        (28, 279, 44, 40, -52),
        (-29, 273, 21, 17.5, -48),
        (-46, 301, 38, 49.6, -62),
        (68, 321, 43, 61.6, -62),
        (123, 233, 48, 38, -53),
        (-117, 303, 46, 53, -72),
        (173, 249, 44, 40, -51),
        (-72, 335, 46, 52, -63),
    )
    for i, (angle, distance, width, top, bottom) in enumerate(scenes):
        origin = point(angle, distance)
        skeletal_terrace(
            18 if i < 4 else 13, origin, angle, width, top, i < 4, structure
        )
        curtain(water, origin, angle, width, top, bottom, rng.randrange(8192))
        if i % 2 == 1:
            offset = origin + point(angle + 90, width * 0.28, top * 0.56)
            ring(
                "Thermal exhaust rim",
                structure[2],
                offset,
                point(angle, 1),
                width * 0.68,
                ((-0.68, -0.35), (0.65, -0.37), (0.63, 0.42), (-0.65, 0.36)),
                2.7,
                2.7,
                42,
            )
    for i in range(36):
        angle = rng.uniform(-180, 180)
        distance = rng.uniform(380, 1120)
        width = rng.uniform(9, 27)
        height = rng.uniform(40, 95)
        origin = point(angle, distance)
        skeletal_terrace(6, origin, angle, width, height, False, structure)
        curtain(water, origin, angle, width, height, -62, rng.randrange(8192))
    amber = material("Amber inspection glass", "DE9754", 0.16, 0.37, 1.4)
    for start, end in ((0, 1), (4, 3), (2, 5), (6, 8), (7, 9)):
        aqueduct(scenes[start], scenes[end], structure, amber)
    for index, side, radius in ((0, -1, 23), (5, 1, 27), (7, -1, 25), (8, 1, 27)):
        cistern(scenes[index], side, radius, structure, amber)
    clouds("4B8FA7", "233B50", 1080, -75)
    aerial(structure, "4E6A7D", 1020, 0.81)
    aerial((amber,), "4E6A7D", 820, 0.88)
    aerial([water], "547F8D", 1360, 0.72)
