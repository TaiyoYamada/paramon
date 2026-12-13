"""雲海から突き出す飛行都市。"""

import math
from random import Random

from atmosphere import (
    aerial,
    hull,
    lookup,
    material,
    mix,
    noise,
    rgb,
    ring,
    signal,
    sky,
)
from land import box, link, mesh, point
from mathutils import Vector
from render_skyport import shell


def tower(origin, height, radius, orientation, assets, detail=False):
    glass, ceramic, alloy, bronze, lights = assets
    base = height * -0.82
    levels = [
        (base, radius * 0.24, -radius * 0.53, -0.14),
        (height * -0.42, radius * 0.63, -radius * 0.2, -0.04),
        (height * -0.15, radius, 0, 0),
        (height * 0.23, radius * 0.94, radius * 0.11, 0.04),
        (height * 0.63, radius * 0.72, radius * 0.28, 0.08),
        (height * 0.9, radius * 0.5, radius * 0.5, 0.16),
        (height, radius * 0.22, radius * 0.62, 0.2),
    ]
    segments = 12 if detail else 8
    aspect = 0.64
    hull(
        "Tapered concourse glazing",
        glass,
        origin,
        levels,
        segments,
        orientation,
        aspect,
    )
    if not detail:
        hull(
            "Ceramic roof of remote concourse",
            ceramic,
            origin,
            levels[-3:],
            segments,
            orientation + 0.04,
            aspect * 1.016,
        )
        return

    for side in range(segments):
        angle = orientation + side * math.tau / segments
        vertices = []
        faces = []
        width = 0.162 if side % 3 == 0 else 0.037
        for row, (z, rad, shift, twist) in enumerate(levels):
            for angular, depth in ((-width, 1), (0, 1.07), (width, 1)):
                theta = angle + twist + angular
                vertices.append(
                    origin
                    + Vector(
                        (
                            shift + rad * math.cos(theta) * depth,
                            rad * math.sin(theta) * depth * aspect,
                            z,
                        )
                    )
                )
            if row:
                offset = (row - 1) * 3
                faces.extend(
                    (
                        (offset, offset + 1, offset + 4, offset + 3),
                        (offset + 1, offset + 2, offset + 5, offset + 4),
                    )
                )
        mesh(
            "Folded compression spar",
            ceramic if side % 3 == 0 else alloy,
            vertices,
            faces,
        )

    for row, ((za, ra, xa, ta), (zb, rb, xb, tb)) in enumerate(zip(levels, levels[1:])):
        count = max(2, math.ceil((zb - za) / 2.35))
        for i in range(1, count):
            t = i / count
            z = za + (zb - za) * t
            rad = ra + (rb - ra) * t
            shift = xa + (xb - xa) * t
            twist = ta + (tb - ta) * t
            belt = i == count // 2 and row in (2, 4)
            depth = 0.48 if belt else 0.075
            hull(
                "Structural belt" if belt else "Recessed glazing transom",
                ceramic if belt else alloy,
                origin,
                [(z, rad * 1.01, shift, twist), (z + depth, rad * 1.01, shift, twist)],
                segments,
                orientation,
                aspect,
            )

    hull(
        "Roof access crown",
        alloy,
        origin,
        [
            (height * 0.93, radius * 0.39, radius * 0.53, 0.16),
            levels[-1],
            (height + 0.8, radius * 0.11, radius * 0.64, 0.23),
        ],
        segments,
        orientation,
        aspect,
    )
    top = origin + Vector((radius * 0.71, 0, height))
    tip = top + Vector((radius * 0.3, 0, height * 0.11 + 2))
    link(bronze, top, tip, radius * 0.083, 0.16, 8)
    link(lights, tip - Vector((0.1, 0, 0.5)), tip, 0.12, 0.54, 8)


def harbor(origin, radius, aspect, assets):
    glass, ceramic, alloy, bronze, lights = assets
    vertical = Vector((0, 0, 1))
    hull(
        "Keel of the airport platform",
        alloy,
        origin,
        [
            (-radius * 0.79, radius * 0.15, radius * 0.29, -0.12),
            (-radius * 0.47, radius * 0.64, radius * 0.17, -0.08),
            (-radius * 0.15, radius * 0.98, 0, 0),
            (0, radius, 0, 0),
            (radius * 0.055, radius * 0.91, 0, 0),
        ],
        40,
        0,
        aspect,
    )
    hull(
        "Cantilevered apron",
        ceramic,
        origin,
        [
            (-radius * 0.13, radius * 0.99, 0, 0),
            (-radius * 0.09, radius * 1.043, 0, 0),
            (-radius * 0.035, radius * 1.027, 0, 0),
            (0.0, radius, 0, 0),
        ],
        40,
        0,
        aspect,
    )
    hull(
        "Ventilated service gallery",
        glass,
        origin,
        [(radius * 0.019, radius * 0.94, 0, 0), (radius * 0.067, radius * 0.92, 0, 0)],
        40,
        0,
        aspect,
    )
    for i in range(14):
        theta = i * math.tau / 14
        out = Vector((math.cos(theta), aspect * math.sin(theta), 0))
        sill = origin + out * radius * 1.01
        root = origin + (out * 0.39 - vertical * 0.51) * radius
        elbow = origin + (out * 0.78 - vertical * 0.32) * radius
        link(ceramic, root, elbow, radius * 0.031, 1.26, 6)
        link(ceramic, elbow, sill, radius * 0.039, 0.42, 6)
        link(bronze, sill - vertical * radius * 0.079, sill, radius * 0.013, 0.88, 6)
        link(lights, sill + vertical * radius * 0.025, sill, radius * 0.008, 0.72, 6)


def concourse(origin, radius, assets):
    glass, ceramic, alloy, bronze, lights = assets
    profiles = (
        (-0.88, 0.03, 0.11),
        (-0.76, 0.09, 0.14),
        (-0.39, 0.18, 0.22),
        (0.21, 0.174, 0.23),
        (0.69, 0.09, 0.16),
        (0.83, 0.035, 0.12),
    )
    section = (
        (-1, 0.22),
        (-0.78, 0),
        (0.78, 0),
        (1, 0.22),
        (0.84, 0.63),
        (0.46, 0.92),
        (-0.46, 0.92),
        (-0.84, 0.63),
    )
    rows = [
        [
            origin + radius * Vector((distance, side * width, up * height))
            for side, up in section
        ]
        for distance, width, height in profiles
    ]
    terminal = shell("Arrivals concourse", ceramic, rows, 0.12)
    for coat in (glass, alloy, bronze):
        terminal.data.materials.append(coat)
    for face in terminal.data.polygons[:-2]:
        bay, side = divmod(face.index, 8)
        if side in (0, 1, 2):
            face.material_index = 2
        elif bay in (1, 2, 3) and side in (3, 4, 6, 7):
            face.material_index = 1
        elif bay == 4 and side in (3, 4, 6, 7):
            face.material_index = 3

    for station in (-0.6, -0.26, 0.15, 0.58):
        root = origin + radius * Vector((station, 0, -0.10))
        for side in (-1, 1):
            top = root + radius * Vector((0.13, side * 0.16, 0.145))
            link(alloy, root, top, radius * 0.026, 0.68, 6)
    for x in (-0.75, 0.67):
        start = origin + radius * Vector((x, -0.07, 0.16))
        link(
            lights,
            start,
            start + radius * Vector((0, 0, 0.026)),
            radius * 0.009,
            0.62,
            6,
        )


def transit_ring(center, radius, axis, dock, assets):
    dark, ivory, fins, gold, lit = assets
    axis = Vector(axis).normalized()
    right = axis.cross(Vector((0, 0, 1))).normalized()
    down = axis.cross(right)
    for side in (-1, 1):
        socket = center + radius * (right * (side * 0.54) + down * 0.842)
        foot = dock + Vector((side * 4.8, 0, 0))
        shoulder = socket.lerp(foot, 0.43) + Vector((side * 3.4, 0, 0))
        link(fins, foot, shoulder, radius * 0.078, 0.7, 8)
        link(ivory, shoulder, socket, radius * 0.055, 0.58, 8)
        link(gold, shoulder, socket + axis * 1.4, radius * 0.021, 0.62, 6)
    ring(
        "Main annular structure",
        dark,
        center,
        axis,
        radius,
        ((-1.2, -0.7), (1.5, -0.7), (1.7, 0.5), (-1.1, 0.62)),
    )
    ring(
        "Outer silver rim",
        ivory,
        center,
        axis,
        radius + 1.14,
        ((-0.34, -0.88), (0.52, -0.71), (0.46, 0.82), (-0.4, 0.82)),
    )
    ring(
        "Inner copper conduit",
        gold,
        center,
        axis,
        radius - 1.29,
        ((-0.23, -0.9), (0.27, -1.27), (0.29, -0.59), (-0.25, -0.5)),
    )
    for i in range(28):
        start = i * math.tau / 28
        ring(
            "Overlapping heat shield",
            fins if i % 3 else ivory,
            center,
            axis,
            radius,
            ((-0.88, -0.71), (0.9, -0.71), (0.77, -1.13), (-0.69, -1.06)),
            start,
            0.156,
            6,
        )
        ring(
            "Signal inset",
            lit,
            center,
            axis,
            radius - 0.74,
            ((-0.06, -1.13), (0.05, -1.13), (0.05, -1.21), (-0.06, -1.21)),
            start + 0.015,
            0.047,
            4,
        )


def railway(assets):
    glass, porcelain, alloy, bronze, lights = assets

    def route(t):
        return Vector(
            (
                -330 + 730 * t,
                180 + 540 * (t - 0.13) ** 2,
                -37 + 53 * t + 3.1 * math.sin(t * math.tau - 0.65),
            )
        )

    section = (
        (-3.1, 0.0),
        (-2.7, 0.55),
        (2.7, 0.55),
        (3.1, 0.0),
        (2.38, -0.32),
        (1.38, -1.2),
        (-1.38, -1.2),
        (-2.38, -0.32),
    )
    vertices = []
    faces = []
    columns = len(section)
    for i in range(97):
        t = i / 96
        center = route(t)
        side = (route(t + 0.001) - center).normalized().cross(Vector((0, 0, 1)))
        for lateral, height in section:
            vertices.append(center + side * lateral + Vector((0, 0, height)))
        if i:
            offset = (i - 1) * columns
            for j in range(columns):
                nxt = (j + 1) % columns
                faces.append(
                    (
                        offset + j,
                        offset + nxt,
                        offset + nxt + columns,
                        offset + j + columns,
                    )
                )
    mesh("Aerodynamic viaduct cross section", porcelain, vertices, faces)
    for i in range(96):
        t = i / 96
        a = route(t)
        b = route(t + 1 / 96)
        side = (b - a).normalized().cross(Vector((0, 0, 1)))
        for shift, rail in ((-2.7, alloy), (2.7, alloy), (-1.3, bronze), (1.3, bronze)):
            offset = side * shift + Vector((0, 0, 0.57))
            link(rail, a + offset, b + offset, 0.12, 1, 5)
        if i % 9 == 0:
            offset = Vector((0, 0, 0.69))
            link(
                lights, a + side * 2.94 + offset, a - side * 2.94 + offset, 0.075, 1, 5
            )
        if i % 17 == 8:
            below = a + Vector((0, 0, -9.7))
            link(alloy, below, a + side * 2.2, 0.57, 0.62, 7)
            link(alloy, below, a - side * 2.2, 0.57, 0.62, 7)
            pier = Vector((below.x + 3.2, below.y - 1, -101))
            link(glass, pier, below, 1.72, 0.59, 8)
            link(alloy, pier + side * 0.9, below + side * 0.71, 0.27, 0.72, 6)

    for index in range(6):
        t = 0.37 + 0.0147 * index
        center = route(t)
        tangent = (route(t + 0.001) - center).normalized()
        side = tangent.cross(Vector((0, 0, 1)))
        profile = (
            (-5.96, 0.44, 0.29),
            (-5.03, 1.05, 1.45),
            (-3.84, 1.5, 2.28),
            (4.72, 1.51, 2.34),
            (5.71, 1.02, 1.69),
        )
        if index not in (0, 5):
            profile = (
                (-5.8, 1.02, 1.69),
                (-4.72, 1.51, 2.34),
                (4.72, 1.51, 2.34),
                (5.8, 1.02, 1.69),
            )
        if index == 5:
            profile = tuple((-x, w, h) for x, w, h in reversed(profile))
        vertices = []
        faces = []
        for row, (along, width, height) in enumerate(profile):
            base = center + tangent * along + Vector((0, 0, 1.17))
            for flank, up in (
                (-0.75, 0),
                (0.75, 0),
                (1, 0.25),
                (0.94, 0.74),
                (0.57, 1),
                (-0.57, 1),
                (-0.94, 0.74),
                (-1, 0.25),
            ):
                vertices.append(
                    base + side * (flank * width) + Vector((0, 0, up * height))
                )
            if row:
                offset = (row - 1) * 8
                for j in range(8):
                    nxt = (j + 1) % 8
                    faces.append(
                        (offset + j, offset + nxt, offset + nxt + 8, offset + j + 8)
                    )
        faces.extend(
            (tuple(reversed(range(8))), tuple(range(len(vertices) - 8, len(vertices))))
        )
        mesh("Rounded maglev carriage", porcelain, vertices, faces)
        for row in range(8):
            local = center + tangent * (-3.55 + row * 0.99) + Vector((0, 0, 2.52))
            for flank in (-1, 1):
                position = local + side * 1.48 * flank
                angle = -math.degrees(math.atan2(tangent.y, tangent.x))
                box(
                    "Tinted carriage window",
                    glass,
                    position,
                    (0.82, 0.1, 0.43),
                    angle,
                    0.065,
                )
                box(
                    "Copper carriage stripe",
                    bronze,
                    position - Vector((0, 0, 0.52)),
                    (0.98, 0.09, 0.12),
                    angle,
                    0.032,
                )


def shuttle(center, heading, length, assets):
    glass, ceramic, alloy, bronze, lights = assets
    axis = Vector((math.cos(heading), math.sin(heading), 0))
    side = Vector((-axis.y, axis.x, 0))
    up = Vector((0, 0, 1))
    profiles = (
        (-0.53, 0.02, 0.023, 0.0),
        (-0.46, 0.11, 0.052, 0.015),
        (-0.28, 0.18, 0.083, 0.025),
        (0.04, 0.20, 0.09, 0.02),
        (0.24, 0.176, 0.081, 0.01),
        (0.46, 0.11, 0.052, -0.008),
        (0.51, 0.081, 0.044, -0.012),
    )
    outline = (
        (-1, 0),
        (-0.8, -0.58),
        (-0.44, -1),
        (0.44, -1),
        (0.8, -0.58),
        (1, 0),
        (0.66, 0.86),
        (0, 1),
        (-0.66, 0.86),
    )
    rows = [
        [
            center
            + length
            * (axis * station + side * (lateral * beam) + up * (lift + vertical * rise))
            for lateral, vertical in outline
        ]
        for station, beam, rise, lift in profiles
    ]
    fuselage = shell("Harbor approach shuttle", ceramic, rows, 0.045)
    for mat in (glass, alloy, bronze):
        fuselage.data.materials.append(mat)
    for face in fuselage.data.polygons[:-2]:
        bay, panel = divmod(face.index, len(outline))
        if panel in (1, 2, 3):
            face.material_index = 2
        elif bay in (1, 2) and panel in (5, 6, 7, 8):
            face.material_index = 1
        elif bay == 4 and panel in (4, 5, 8, 0):
            face.material_index = 3

    for flank in (-1, 1):
        root = center + length * up * -0.025
        wing = [
            root + length * (axis * station + side * (span * flank) + up * lift)
            for station, span, lift in (
                (-0.04, 0.11, 0),
                (0.29, 0.31, -0.024),
                (0.45, 0.30, -0.022),
                (0.38, 0.12, -0.027),
                (0.12, 0.15, 0.024),
                (0.33, 0.27, 0.0),
            )
        ]
        mesh(
            "Swept lift foil",
            alloy,
            wing,
            ((0, 4, 5, 1), (1, 5, 2), (2, 5, 4, 3), (0, 1, 2, 3), (0, 3, 4)),
        )
        engine = root + length * (axis * 0.25 + side * flank * 0.17)
        outlet = engine + axis * length * 0.18
        link(bronze, engine, outlet, length * 0.043, 0.64, 12)
        link(lights, outlet, outlet + axis * length * 0.013, length * 0.024, 0.7, 12)
        link(lights, wing[1], wing[1] + axis * length * 0.025, length * 0.009, 0.84, 8)


def high_clouds(scene):
    tree = scene.world.node_tree
    background = tree.nodes["Background"]
    base = background.inputs["Color"].links[0].from_socket
    normal = tree.nodes.new("ShaderNodeTexCoord").outputs["Normal"]
    axes = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(normal, axes.inputs[0])
    altitude = signal(tree, "MULTIPLY", axes.outputs["Z"], -1)
    distance = signal(tree, "DIVIDE", 1, signal(tree, "MAXIMUM", altitude, 0.10))
    projection = tree.nodes.new("ShaderNodeVectorMath")
    projection.operation = "SCALE"
    tree.links.new(normal, projection.inputs[0])
    tree.links.new(distance, projection.inputs["Scale"])
    shear = noise(tree, projection.outputs["Vector"], 0.54, 4, (0.71, 1.35, 1), 0.57)
    openings = noise(tree, normal, 3.5, 3, (0.71, 0.71, 1.22), 0.5)
    deck = signal(tree, "MULTIPLY", shear, openings)
    outline = lookup(
        tree,
        deck,
        ((0.26, (0, 0, 0)), (0.36, (0.24, 0.24, 0.24)), (0.5, (0.6, 0.6, 0.6))),
    )
    coverage = lookup(
        tree,
        altitude,
        ((0.066, (0, 0, 0)), (0.15, (0.54, 0.54, 0.54)), (0.32, (1, 1, 1))),
    )
    tint = lookup(
        tree,
        shear,
        ((0.28, (0.73, 0.72, 0.62)), (0.68, (1.58, 1.46, 1.29))),
    )
    factor = signal(tree, "MULTIPLY", outline, coverage)
    # 雲の散乱光には元の空を使い、カメラから見える薄雲だけを世界に重ねる。
    visible_sky = tree.nodes.new("ShaderNodeBackground")
    visible_sky.inputs["Strength"].default_value = background.inputs[
        "Strength"
    ].default_value
    tree.links.new(mix(tree, base, tint, factor), visible_sky.inputs["Color"])
    camera = tree.nodes.new("ShaderNodeLightPath")
    layers = tree.nodes.new("ShaderNodeMixShader")
    tree.links.new(camera.outputs["Is Camera Ray"], layers.inputs[0])
    tree.links.new(background.outputs[0], layers.inputs[1])
    tree.links.new(visible_sky.outputs[0], layers.inputs[2])
    tree.links.new(layers.outputs[0], tree.nodes["World Output"].inputs["Surface"])


def mid_clouds():
    cloud = material("Sunlit banks around the terminal", "E3E9E6")
    tree = cloud.node_tree
    output = tree.nodes["Material Output"]
    tree.links.remove(output.inputs["Surface"].links[0])
    position = tree.nodes.new("ShaderNodeTexCoord").outputs["Generated"]
    falloff = tree.nodes.new("ShaderNodeVectorMath")
    falloff.operation = "DISTANCE"
    tree.links.new(position, falloff.inputs[0])
    falloff.inputs[1].default_value = (0.5, 0.5, 0.5)
    edge = lookup(
        tree, falloff.outputs["Value"], ((0.14, (1, 1, 1)), (0.48, (0, 0, 0)))
    )
    billows = noise(tree, position, 3.7, 3, (1.75, 0.81, 0.86), 0.56)
    broken = signal(tree, "SUBTRACT", billows, 0.275)
    body = signal(tree, "MULTIPLY", edge, broken)
    density = lookup(
        tree,
        body,
        ((0.035, (0, 0, 0)), (0.22, (0.18, 0.18, 0.18)), (0.52, (0.37, 0.37, 0.37))),
    )
    volume = tree.nodes.new("ShaderNodeVolumePrincipled")
    height = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(position, height.inputs[0])
    tint = lookup(
        tree,
        height.outputs["Z"],
        ((0.22, rgb("B3C9D3")), (0.55, rgb("FFF2E2")), (0.78, rgb("FFFAED"))),
    )
    tree.links.new(tint, volume.inputs["Color"])
    tree.links.new(tint, volume.inputs["Emission Color"])
    volume.inputs["Anisotropy"].default_value = 0.36
    light = signal(tree, "MULTIPLY_ADD", height.outputs["Z"], 0.98)
    light.node.inputs[2].default_value = 0.18
    tree.links.new(
        signal(tree, "MULTIPLY", density, light), volume.inputs["Emission Strength"]
    )
    tree.links.new(density, volume.inputs["Density"])
    tree.links.new(volume.outputs[0], output.inputs["Volume"])
    for angle, distance, altitude, size in (
        (-14, 588, 24, (158, 29, 53)),
        (7, 715, 59, (174, 36, 41)),
        (30, 412, -60, (136, 75, 54)),
        (77, 490, -21, (184, 54, 56)),
        (145, 545, 32, (172, 51, 49)),
        (-110, 518, 5, (156, 53, 57)),
    ):
        box(
            "Ragged cloud bank", cloud, point(angle, distance, altitude), size, angle, 0
        )


def cloud_sea():
    cloud = material("Cloud sea above the airport", "ECF5F6")
    tree = cloud.node_tree
    output = tree.nodes["Material Output"]
    tree.links.remove(output.inputs["Surface"].links[0])
    position = tree.nodes.new("ShaderNodeTexCoord").outputs["Object"]
    xyz = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(position, xyz.inputs[0])
    height = signal(tree, "MULTIPLY_ADD", xyz.outputs["Z"], 1 / 116)
    height.node.inputs[2].default_value = 0.5

    # 雲粒の密度だけを変えると平らな霧になるので、厚みと上端を別々の大きさで崩す。
    main = noise(tree, position, 0.015, 4, (1.1, 1, 1.75), 0.57)
    detail = noise(tree, position, 0.047, 3, (1, 1, 1.3), 0.61)
    body = signal(tree, "MULTIPLY_ADD", detail, 0.21)
    tree.links.new(main, body.node.inputs[2])
    vertical = lookup(
        tree,
        height,
        (
            (0, (0.42, 0.42, 0.42)),
            (0.36, (0.76, 0.76, 0.76)),
            (0.55, (1, 1, 1)),
            (0.73, (0.91, 0.91, 0.91)),
            (1, (0, 0, 0)),
        ),
    )
    cover = signal(tree, "MULTIPLY", body, vertical)
    density = signal(tree, "SUBTRACT", cover, 0.43)
    density = signal(tree, "MAXIMUM", density)
    density = signal(tree, "MULTIPLY", density, 0.94)

    volume = tree.nodes.new("ShaderNodeVolumePrincipled")
    tint = lookup(tree, main, ((0.28, rgb("A2BFCF")), (0.75, rgb("F4F9FA"))))
    tree.links.new(tint, volume.inputs["Color"])
    volume.inputs["Anisotropy"].default_value = 0.32
    volume.inputs["Emission Color"].default_value = (*rgb("D9E9ED"), 1)
    tree.links.new(
        signal(tree, "MULTIPLY", density, 0.43), volume.inputs["Emission Strength"]
    )
    tree.links.new(density, volume.inputs["Density"])
    tree.links.new(volume.outputs[0], output.inputs["Volume"])
    box("Highland cloud bank", cloud, (0, 0, -113), (2840, 2840, 116), bevel=0)


def build(scene):
    rng = Random(641)
    sky(
        scene,
        ("BCD4DD", "C5DAD5", "7EBCD3", "5396BD"),
        (-0.69, -0.47, 0.55),
        "FFE6CA",
        2.65,
        0.77,
    )
    high_clouds(scene)
    assets = (
        material("Blue-grey glazing", "365660", 0.48, 0.28),
        material("Matte porcelain enamel", "CAC8B9", 0.25, 0.29),
        material("Anodized titanium", "56666D", 0.61, 0.26),
        material("Copper aircraft fittings", "AC6439", 0.58, 0.27),
        material("Approach lights", "FFE6B5", 0.15, 0.4, 0.74),
    )

    # 中央の空路をあけ、建物の全景は左右の街区に見せる。
    for azimuth, distance, altitude, radius, aspect, spires in (
        (-25, 246, -3, 53, 0.52, ((-0.28, 1.38, 0.26), (0.30, 0.66, 0.18))),
        (27, 338, -10, 57, 0.64, ((0.07, 1.18, 0.21), (0.57, 0.65, 0.12))),
        (90, 295, 12, 53, 0.88, ((-0.28, 0.63, 0.30), (0.36, 0.43, 0.24))),
        (149, 330, -8, 60, 0.63, ((-0.40, 1.18, 0.19), (-0.01, 1.47, 0.22))),
        (-151, 299, -15, 45, 0.79, ((-0.44, 0.43, 0.14), (0.52, 1.59, 0.16))),
        (-88, 314, 3, 60, 0.61, ((0.21, 0.69, 0.32),)),
    ):
        platform = point(azimuth, distance, altitude)
        harbor(platform, radius, aspect, assets)
        concourse(
            platform + Vector((0, -radius * aspect * 0.75, radius * 0.075)),
            radius * 0.9,
            assets,
        )
        for lateral, height, width in spires:
            tower(
                platform + Vector((radius * lateral, 3, radius * 0.04)),
                radius * height,
                radius * width,
                rng.uniform(0.1, 0.7),
                assets,
                True,
            )

    for azimuth in (
        -175,
        -151,
        -119,
        -94,
        -63,
        -36,
        -22,
        22,
        36,
        60,
        91,
        115,
        143,
        170,
    ):
        for _ in range(6):
            angle = azimuth + rng.uniform(-9, 9)
            distance = rng.uniform(492, 1080)
            tower(
                point(angle, distance, rng.uniform(-22, 4)),
                rng.uniform(22, 83),
                rng.uniform(6.5, 15),
                rng.uniform(0, 0.8),
                assets,
            )

    railway(assets)
    transit_ring(
        point(18, 319, 28), 28, (0.43, 0.83, -0.45), point(21, 325, -7), assets
    )
    transit_ring(
        point(-105, 305, 54), 28, (-0.91, -0.2, -0.31), point(-93, 307, 5), assets
    )
    transit_ring(
        point(158, 343, 58), 30, (0.38, -0.9, -0.28), point(154, 332, -5), assets
    )

    shuttle(point(-10, 246, 31), -0.36, 27, assets)
    shuttle(point(1, 674, 43), 0.38, 24, assets)
    shuttle(point(76, 249, 41), 0.74, 26, assets)
    shuttle(point(-145, 421, 88), 2.26, 23, assets)
    aerial(assets, "AFC8D2", 1120, 0.84)
    cloud_sea()
    mid_clouds()
