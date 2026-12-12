"""惑星の光を受ける軌道研究所。"""

import math
from random import Random

from atmosphere import (
    aerial,
    hull,
    lookup,
    material,
    mix,
    noise,
    ring,
    signal,
    sky,
    sphere,
)
from land import box, link, mesh, point
from mathutils import Vector


PLANET_TILT = (0.53, -0.31, -0.17)
RING_RADII = (545, 864)
RING_OPACITY = 0.91


def planet_rings(center):
    inner, outer = RING_RADII
    ice = material("Ice and dust in the equatorial rings", "8E7D99", roughness=0.94)
    tree = ice.node_tree
    position = tree.nodes.new("ShaderNodeTexCoord").outputs["Object"]
    length = tree.nodes.new("ShaderNodeVectorMath")
    length.operation = "LENGTH"
    tree.links.new(position, length.inputs[0])
    distance = signal(tree, "SUBTRACT", length.outputs["Value"], inner)
    radial = signal(tree, "DIVIDE", distance, outer - inner)
    tint = lookup(
        tree,
        radial,
        (
            (0.0, (0.090, 0.068, 0.105)),
            (0.21, (0.180, 0.139, 0.191)),
            (0.37, (0.285, 0.226, 0.268)),
            (0.55, (0.218, 0.173, 0.219)),
            (0.66, (0.127, 0.104, 0.167)),
            (0.82, (0.200, 0.170, 0.239)),
            (1.0, (0.110, 0.090, 0.147)),
        ),
    )
    bands = (
        (0.00, 0.00),
        (0.06, 0.21),
        (0.14, 0.36),
        (0.19, 0.10),
        (0.27, 0.49),
        (0.33, 0.72),
        (0.43, 0.84),
        (0.45, 0.59),
        (0.51, 0.83),
        (0.57, 0.70),
        (0.60, 0.04),
        (0.64, 0.05),
        (0.66, 0.51),
        (0.73, 0.55),
        (0.76, 0.29),
        (0.81, 0.61),
        (0.90, 0.37),
        (0.93, 0.09),
        (1.00, 0.00),
    )
    density = lookup(tree, radial, [(offset, (value,) * 3) for offset, value in bands])
    phase = signal(tree, "MULTIPLY", radial, 148)
    wave = signal(tree, "SINE", phase)
    fine_rings = signal(tree, "ADD", 0.77, signal(tree, "MULTIPLY", wave, 0.23))
    grain = noise(tree, position, 0.015, 3, (1, 1, 1), 0.58)
    gravel = signal(tree, "ADD", 0.73, signal(tree, "MULTIPLY", grain, 0.27))
    opacity = signal(tree, "MULTIPLY", density, fine_rings)
    opacity = signal(tree, "MULTIPLY", opacity, gravel)
    opacity = signal(tree, "MULTIPLY", opacity, RING_OPACITY)
    shader = tree.nodes["Principled BSDF"]
    tree.links.new(tint, shader.inputs["Base Color"])
    tree.links.new(tint, shader.inputs["Emission Color"])
    shader.inputs["Emission Strength"].default_value = 0.64
    scattering = tree.nodes.new("ShaderNodeBsdfTranslucent")
    tree.links.new(tint, scattering.inputs["Color"])
    layer = tree.nodes.new("ShaderNodeMixShader")
    layer.inputs[0].default_value = 0.44
    tree.links.new(shader.outputs[0], layer.inputs[1])
    tree.links.new(scattering.outputs[0], layer.inputs[2])
    blend = tree.nodes.new("ShaderNodeMixShader")
    tree.links.new(opacity, blend.inputs[0])
    transparent = tree.nodes.new("ShaderNodeBsdfTransparent")
    tree.links.new(transparent.outputs[0], blend.inputs[1])
    tree.links.new(layer.outputs[0], blend.inputs[2])
    tree.links.new(blend.outputs[0], tree.nodes["Material Output"].inputs["Surface"])

    # 一枚の円盤を透かすことで、空と惑星の影が細い縞の間に残る。
    segments = 384
    vertices = []
    for i in range(segments):
        angle = math.tau * i / segments
        for radius in (inner, outer):
            vertices.append((radius * math.cos(angle), radius * math.sin(angle), 0))
    faces = []
    for i in range(segments):
        current = i * 2
        following = (i + 1) % segments * 2
        faces.append((current, current + 1, following + 1, following))
    disc = mesh("Equatorial dust and ice", ice, vertices, faces)
    disc.location = center
    disc.rotation_euler = PLANET_TILT


def planet(center):
    ground = material("Ice giant", "8179A1", roughness=0.88)
    tree = ground.node_tree
    coords = tree.nodes.new("ShaderNodeTexCoord")
    vector = coords.outputs["Generated"]
    bands = noise(tree, vector, 4.1, 5, (0.6, 0.68, 5.8), 0.63)
    weather = noise(tree, vector, 9.4, 7, (0.84, 0.92, 1.23), 0.66)
    bands = mix(tree, bands, weather, 0.31)
    tint = lookup(
        tree,
        bands,
        (
            (0.25, (0.009, 0.006, 0.018)),
            (0.48, (0.18, 0.142, 0.21)),
            (0.61, (0.41, 0.32, 0.34)),
            (0.78, (0.86, 0.77, 0.82)),
        ),
    )
    shader = tree.nodes["Principled BSDF"]
    tree.links.new(tint, shader.inputs["Base Color"])
    tree.links.new(tint, shader.inputs["Emission Color"])
    shader.inputs["Emission Strength"].default_value = 0.028
    globe = sphere(
        "Cloud bands of the gas giant", ground, center, 482, (1.07, 1.07, 0.93)
    )
    globe.rotation_euler = PLANET_TILT

    air = material("High atmosphere", "B6A6F9")
    tree = air.node_tree
    output = tree.nodes["Material Output"]
    facing = tree.nodes.new("ShaderNodeLayerWeight")
    glow = tree.nodes.new("ShaderNodeEmission")
    glow.inputs[0].default_value = (0.45, 0.29, 0.79, 1)
    glow.inputs["Strength"].default_value = 1.18
    blend = tree.nodes.new("ShaderNodeMixShader")
    rim = lookup(
        tree,
        facing.outputs["Facing"],
        ((0.5, (0, 0, 0)), (0.85, (0.1, 0.1, 0.1)), (1, (0.8, 0.8, 0.8))),
    )
    tree.links.new(rim, blend.inputs[0])
    tree.links.new(
        tree.nodes.new("ShaderNodeBsdfTransparent").outputs[0], blend.inputs[1]
    )
    tree.links.new(glow.outputs[0], blend.inputs[2])
    tree.links.new(blend.outputs[0], output.inputs["Surface"])
    shell = sphere("Atmospheric limb", air, center, 487, (1.07, 1.07, 0.93))
    shell.rotation_euler = globe.rotation_euler
    planet_rings(center)


def panel(name, center, tangent, normal, size, dark, frame, glass):
    width, length = size
    rotation = -math.degrees(math.atan2(tangent.y, tangent.x))
    box(name, frame, center, (width, length, 0.14), rotation, 0.065)
    top = center + Vector((0, 0, 0.095))
    box(
        "Cell substrate",
        dark,
        top,
        (width * 0.985, length * 0.977, 0.08),
        rotation,
        0.025,
    )
    for j in range(8):
        for i in range(4):
            position = (
                top
                + tangent * (width * (i - 1.5) / 4)
                + normal * (length * (j - 3.5) / 8)
            )
            position.z += 0.048
            box(
                "Photovoltaic cell",
                glass,
                position,
                (width * 0.238, length * 0.116, 0.023),
                rotation,
                0.014,
            )


def station(origin, heading, size, assets):
    alloy, shield, frame, glass, diode, warm = assets
    axis = point(heading, 1)
    transverse = point(heading + 90, 1)
    spine = origin + Vector((0, 0, 0.9 * size))
    aft = spine - axis * size * 2.3
    tip = spine + axis * size * 3.3
    link(frame, aft, tip, size * 0.084, 0.54)
    for i in range(6):
        t = i / 5
        center = aft.lerp(tip, t)
        length = size * (0.55 if i % 2 else 0.79)
        radius = size * (0.17 if i in (0, 5) else 0.24)
        start = center - axis * length * 0.5
        end = center + axis * length * 0.5
        link(alloy, start, end, radius, 0.97, 16)
        link(shield, start - axis * 0.3, start + axis * 0.48, radius * 1.035, 1, 16)
        link(shield, end - axis * 0.56, end + axis * 0.36, radius * 1.025, 1, 16)
        for j in range(12):
            radial = transverse * math.cos(j * math.tau / 12)
            radial.z = math.sin(j * math.tau / 12)
            offset = radial * radius
            link(frame, start + offset, end + offset, radius * 0.044, 1, 5)
            for k in range(3):
                p = center + offset * 1.015 + axis * ((k - 1) * length * 0.19)
                link(
                    warm if j % 4 == 0 else glass,
                    p - axis * length * 0.05,
                    p + axis * length * 0.05,
                    radius * 0.037,
                    1,
                    5,
                )
        if i not in (2, 5):
            for side in (-1, 1):
                wing = center + transverse * side * size * 1.62
                link(shield, center, wing, radius * 0.092, 0.61)
                for j in range(3):
                    p = center.lerp(wing, 0.42 + 0.25 * j)
                    p.z += side * 2.3
                    panel(
                        "Cooling and solar array",
                        p,
                        transverse,
                        axis,
                        (size * 0.43, size * 0.66),
                        frame,
                        alloy,
                        glass,
                    )
                link(diode, wing, wing + transverse * side, 0.22, 0.36)

    hub = spine + axis * size * 0.24
    section = ((-1.4, -0.88), (1.2, -0.88), (1.72, 0.1), (1.0, 1.07), (-1.4, 1.07))
    ring("Research carousel", alloy, hub, axis, size * 0.85, section)
    for side in (-1, 1):
        rim = hub + axis * 0.96 * side
        ring(
            "Observation rail",
            shield,
            rim,
            axis,
            size * 0.85,
            ((-0.25, -0.21), (0.38, -0.21), (0.38, 0.21), (-0.25, 0.21)),
        )
    for i in range(28):
        theta = i * math.tau / 28
        outward = transverse * math.cos(theta) + Vector((0, 0, math.sin(theta)))
        end = hub + outward * size * 0.85
        if i % 4 == 0:
            link(frame, hub - axis * 1.6, end, size * 0.025, 0.45, 6)
            link(shield, hub + axis * 0.8, end + axis * 0.8, size * 0.021, 0.63, 6)
        ring(
            "Carousel sector marker",
            diode if i % 4 == 0 else glass,
            hub - axis * 1.01,
            axis,
            size * 0.85,
            ((-0.43, -0.12), (0.41, -0.12), (0.4, 0), (-0.4, 0)),
            theta,
            0.09,
            3,
        )


def collector(origin, heading, span, assets):
    alloy, shield, frame, glass, _, _ = assets
    axis = point(heading, 1, 0.29).normalized()
    right = point(heading + 90, 1)
    up = right.cross(axis)
    receiver = origin + axis * (span * 0.47)
    link(frame, origin - axis * 8, receiver, 2.0, 0.37)
    link(alloy, receiver - axis * 3, receiver + axis * 3, 3.3, 0.55, 16)

    # 受光面は中央が深く、巻き込んだ先端を持つ六枚の鏡でできている。
    rows = (
        (0.14, 0.06),
        (0.32, 0.117),
        (0.56, 0.191),
        (0.81, 0.19),
        (0.98, 0.08),
        (1.00, 0.018),
    )
    for index in range(6):
        angle = math.tau * (index + 0.1) / 6
        outward = right * math.cos(angle) + up * math.sin(angle)
        across = -right * math.sin(angle) + up * math.cos(angle)
        vertices = []
        faces = []
        for distance, width in rows:
            for edge in (-1, 0, 1):
                depth = 0.26 * distance**2 + 0.027 * edge**2
                offset = outward * distance + across * (width * edge) + axis * depth
                vertices.append(origin + span * offset)
        for i in range(len(rows) - 1):
            for col in range(2):
                base = i * 3 + col
                faces.append((base, base + 1, base + 4, base + 3))
        petal = mesh("Fold-out reflector", glass, vertices, faces)
        shell = petal.modifiers.new("Reflector backing", "SOLIDIFY")
        shell.thickness = 0.7
        for i in range(len(rows) - 1):
            for col in (0, 2):
                base = i * 3 + col
                link(shield, vertices[base], vertices[base + 3], 0.58, 0.83, 6)
        pivot = origin - axis * 6 + outward * (span * 0.17)
        truss = vertices[3 * 3 + 1] - axis
        link(frame, pivot, truss, 0.89, 0.58, 8)
        link(alloy, truss, receiver, 0.4, 0.61, 6)


def lift_terminal(origin, heading, assets):
    alloy, shield, frame, glass, _, warm = assets
    crossbeam = point(heading + 90, 1)
    vertical = Vector((0, 0, 1))
    hub = origin + vertical * 11
    base = origin - vertical * 67
    crown = origin + vertical * 56
    hull(
        "Orbital lift transfer terminal",
        alloy,
        origin,
        (
            (-29, 4, 0, 0),
            (-14, 8, 0, 0),
            (-4, 17, 0, 0),
            (12, 15, 0, 0),
            (28, 6, 0, 0),
            (37, 4, 0, 0),
        ),
        12,
    )
    link(frame, base, crown, 1.7, 0.49, 10)
    for side in (-1, 1):
        dock = hub + crossbeam * (side * 26) - vertical * 3
        sling = hub + crossbeam * (side * 4) + vertical * 28
        link(shield, hub, dock, 2.3, 0.68, 10)
        link(frame, dock, sling, 1.15, 0.52, 8)
        link(frame, dock, origin - vertical * 25, 1.15, 0.57, 8)
        hull(
            "Lift docking pod",
            shield,
            dock,
            ((-6, 2.2, 0, 0), (-3.3, 4.3, 0, 0), (3.3, 4, 0, 0), (6.1, 2.3, 0, 0)),
            10,
            aspect=0.68,
        )
        window = dock + point(heading, 3) + vertical * 1.45
        link(warm, window - crossbeam * 2, window + crossbeam * 2, 0.35, 1, 6)
    for height, radius in ((-3, 16.8), (8, 16.0), (19, 11.5)):
        ring(
            "Terminal observation galleries",
            glass,
            origin + vertical * height,
            vertical,
            radius,
            ((-0.4, -0.65), (0.4, -0.65), (0.4, 0.65), (-0.4, 0.65)),
            count=28,
        )


def build(scene):
    rng = Random(6304)
    sky(
        scene,
        ("0B0920", "191323", "20163A", "060817"),
        (-0.68, -0.48, 0.66),
        "F1D6FA",
        3.7,
        0.63,
        stars=True,
    )
    assets = (
        material("Orbital ceramic cladding", "8F9AAE", 0.64, 0.31),
        material("Brushed hull trim", "BBB5C7", 0.43, 0.33),
        material("Bare carbon boom", "302F46", 0.42, 0.37),
        material("Indigo photovoltaic tile", "2E437C", 0.38, 0.25, 0.075),
        material("Cool direction marker", "8EDAFF", 0.06, 0.3, 2.45),
        material("Amber cabin lighting", "FFBD8F", 0.16, 0.35, 1.7),
    )
    planet(point(10, 2480, 460))
    station(point(-13, 295, -11), -46, 24, assets)
    station(point(95, 330, 1.8), 45, 20, assets)
    station(point(-115, 400, -14), -55, 32, assets)
    for angle, distance, scale in (
        (-50, 455, 4.6),
        (48, 667, 6.7),
        (146, 710, 9),
        (-172, 920, 9.4),
    ):
        station(point(angle, distance, rng.uniform(-23, 67)), angle - 57, scale, assets)
    for i in range(26):
        angle = rng.uniform(-180, 180)
        origin = point(angle, rng.uniform(440, 1040), rng.uniform(-98, 115))
        scale = rng.uniform(2.0, 7)
        levels = [
            (z * scale, radius * scale, 0, 0)
            for z, radius in ((-1, 0.35), (-0.72, 0.7), (0.77, 0.66), (1.2, 0.38))
        ]
        hull("Survey drone", assets[i % 2], origin, levels, 6, aspect=0.65)
        antenna = origin + Vector((0, 0, scale))
        end = antenna + point(angle + 90, scale * 0.52, scale * 0.62)
        link(assets[2], antenna, end, scale * 0.04, 0.58, 6)
        link(assets[4], end, end + Vector((0, 0, 0.4)), scale * 0.022, 0.83, 6)
    collector(point(67, 640, 121), -130, 43, assets)
    lift_terminal(point(-151, 565, 110), 29, assets)
    aerial(assets, "413756", 1120, 0.41)
