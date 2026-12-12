"""侵食された岩棚と滝壺の遠景。"""

import math
from random import Random

import bpy
from land import grass, hills, mesh, point, rock, surface, tree
from mathutils import Vector
from mathutils.noise import noise


def stretched_surface(name, colors, scale, relief, roughness, stretch_vector):
    material = surface(name, *colors, scale, relief, roughness)
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    coordinates = nodes["Texture Coordinate"].outputs["Object"]
    stretch = nodes.new("ShaderNodeVectorMath")
    stretch.operation = "MULTIPLY"
    stretch.inputs[1].default_value = stretch_vector
    links.new(coordinates, stretch.inputs[0])
    links.new(stretch.outputs[0], nodes["Noise Texture"].inputs["Vector"])
    return material


def ledge_height(angle, radius):
    edge = 26 + 4 * math.sin(math.radians(angle * 3 + 35))
    edge += 3 * math.sin(math.radians(angle * 5 - 30))
    drop = min(1, max(0, (radius - edge) / 11))
    return (
        -0.12
        - drop * 4
        + noise(point(angle, radius) * 0.22) * 0.55 * min(1, radius / 19)
    )


def terrain(material):
    # 戦闘床と同じ高さの岬から、18 m より奥だけを滝壺へ下げる。
    vertices = []
    faces = []
    sectors = 192
    for layer in range(48):
        for sector in range(sectors):
            angle = 360 * sector / sectors
            radius = 0.1 + layer * 1.15
            p = point(angle, radius)
            p.z = ledge_height(angle, radius)
            vertices.append(p)
            if layer:
                here = (layer - 1) * sectors + sector
                following = (layer - 1) * sectors + (sector + 1) % sectors
                faces.append((here, following, following + sectors, here + sectors))
    mesh("Moss on the promontory", material, vertices, faces, True)


def cliff(materials, angle, span, distance, height, seed):
    rng = Random(seed)
    vertices = []
    faces = []
    slots = []
    plants = []
    columns = math.ceil(span * 2.5)
    shelf_depths = (
        3,
        0.25,
        -2.8,
        -2.25,
        0.35,
        -0.5,
        -2.9,
        -1.6,
        0.5,
        -0.25,
        2.6,
        6.8,
        11,
    )
    shelf_heights = (-5, -0.8, 1, 3.2, 3.8, 6.2, 6.55, 8.6, 9.17, 12, 14.45, 15.2, 14.8)
    for k, (depth, z) in enumerate(zip(shelf_depths, shelf_heights)):
        for j in range(columns + 1):
            t = j / columns
            heading = angle + span * (t - 0.5)
            uplift = 1 + 0.067 * math.sin(t * 14 + seed) + 0.09 * math.cos(t * 7)
            clefts = 1.95 * math.sin(t * 25 + seed) + 1.28 * math.sin(t * 57)
            clefts += 0.83 * math.sin(t * 100 + k * 0.66)
            end = max(0, 1 - min(t, 1 - t) / 0.21) ** 1.15
            q = point(
                heading, distance + depth + clefts + 13 * end + rng.uniform(-0.35, 0.35)
            )
            q.z = z * height / 15 * uplift * (1 - end * 0.46)
            q.z += 0.3 * math.sin(t * 30 + k * 0.47) + rng.uniform(-0.29, 0.29)
            vertices.append(q)
            if k in (2, 6, 10) and j % 2 == 0 and rng.random() < 0.49:
                plants.append((q + point(heading, -0.32), heading, k))
            if k and j:
                i = k * (columns + 1) + j
                faces.append((i - columns - 2, i - columns - 1, i, i - 1))
                cover = math.sin(t * 37 + seed) + 0.45 * math.cos(t * 69 + k)
                if k >= 11 or (k in (4, 7, 8) and cover > 0.72):
                    slots.append(3)
                elif k in (4, 5, 8) and cover < 0.6:
                    slots.append(1)
                elif k < 4 or cover < -0.73:
                    slots.append(2)
                else:
                    slots.append(0)
    wall = mesh("Eroded sediment beds", materials[0], vertices, faces, True)
    for material in materials[1:]:
        wall.data.materials.append(material)
    for face, slot in zip(wall.data.polygons, slots):
        face.material_index = slot
    return vertices[-columns - 1 :], plants


def arch(materials, angle, distance, width, height, seed):
    rng = Random(seed)
    center = point(angle, distance)
    right = point(angle + 90, 1)
    forward = point(angle, 1)
    vertices = []
    faces = []
    rings, sides = 60, 20
    for i in range(rings + 1):
        t = math.pi * i / rings
        radial = right * math.cos(t) + Vector((0, 0, math.sin(t)))
        axis = center + right * (math.cos(t) * width)
        axis.z = -4 + math.sin(t) ** 0.88 * height
        for j in range(sides):
            s = math.tau * j / sides
            thickness = 4.8 + 3.1 * abs(math.cos(t)) ** 4
            thickness *= 1 + 0.12 * math.sin(t * 19) + rng.uniform(-0.12, 0.12)
            q = (
                axis
                + radial * (math.cos(s) * thickness)
                + forward * (math.sin(s) * thickness * 0.85)
            )
            vertices.append(q)
            if i:
                a = (i - 1) * sides + j
                b = (i - 1) * sides + (j + 1) % sides
                faces.append((a, b, b + sides, a + sides))
    bridge = mesh("Natural rock bridge", materials[0], vertices, faces, True)
    bridge.data.materials.append(materials[3])
    for polygon in bridge.data.polygons:
        if polygon.center.z > height - 4 and rng.random() < 0.4:
            polygon.material_index = 1
    return [
        center
        + right * (math.cos(t) * width)
        + Vector((0, 0, math.sin(t) ** 0.88 * height + 0.2))
        for t in (1.18, 1.5, 1.87, 2.14)
    ]


def cataract(materials, center, angle, width, height, seed, bottom=-2.8, flow=False):
    rng = Random(seed)
    right = point(angle + 90, 1)
    toward = point(angle, -1)
    water, foam = materials
    vertices = []
    faces = []
    slots = []
    # 独立した筋を折り重ね、落ちるほど間に岩肌が見えるようにする。
    stream_count = max(4, math.ceil(width * 2.35))
    for i in range(stream_count):
        x = width * (i / (stream_count - 1) - 0.5) + rng.uniform(-0.16, 0.16)
        depth = rng.uniform(-0.37, 0.49)
        spread = rng.uniform(0.84, 1.21)
        wave = rng.uniform(0, math.tau)
        half = width / stream_count * rng.uniform(0.58, 1.4)
        crest = 0.39 * math.sin(i * 0.88 + seed) + rng.uniform(-0.22, 0.23)
        rows, columns = 40, 7
        start = len(vertices)
        for j in range(rows):
            t = j / (rows - 1)
            rounded_lip = 4.8 * (1 - math.exp(-t * 10)) - 2.85
            sweep = x * (1 + (spread - 1) * t) + 0.43 * math.sin(t * 5 + wave) * t
            sweep += 0.52 * math.sin(seed * 0.79) * t * t
            z = height + crest - (height - bottom) * t**1.24
            for k in range(columns):
                u = 2 * k / (columns - 1) - 1
                ripples = 0.075 * math.sin(t * 37 - u * 5 + wave)
                sheet_width = half * (1.15 - 0.38 * t + 0.79 * t**4 + ripples)
                q = center + right * (sweep + u * sheet_width)
                q += toward * (
                    rounded_lip
                    + depth
                    + 0.53 * math.sin(t * 16 + wave) * t
                    + 0.15 * (1 - u * u)
                    + 1.44 * t**3
                    + ripples
                )
                q.z = z + 0.14 * math.sin(wave + u * 3 + t * 18)
                vertices.append(q)
                if j and k:
                    a = start + j * columns + k
                    faces.append((a - columns - 1, a - 1, a, a - columns))
                    slots.append(int((i % 5 == 0 or t > 0.79) and k in (2, 3, 4)))
    sheet = mesh("Cascading water and foam", water, vertices, faces, True)
    sheet.data.materials.append(foam)
    for polygon, slot in zip(sheet.data.polygons, slots):
        polygon.material_index = slot
    if flow:
        from flow import mark_streams

        mark_streams(sheet.data, vertices, stream_count, rows, columns, seed)


def spray_material():
    material = bpy.data.materials.new("Water spray")
    material.use_nodes = True
    material.cycles.volume_step_rate = 3
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.remove(nodes["Principled BSDF"])
    coordinates = nodes.new("ShaderNodeTexCoord")
    radius = nodes.new("ShaderNodeVectorMath")
    radius.operation = "DISTANCE"
    radius.inputs[1].default_value = (0.5, 0.5, 0.5)
    falloff = nodes.new("ShaderNodeMapRange")
    falloff.inputs["From Min"].default_value = 0.15
    falloff.inputs["From Max"].default_value = 0.49
    falloff.inputs["To Min"].default_value = 0.5
    falloff.inputs["To Max"].default_value = 0
    eddies = nodes.new("ShaderNodeTexNoise")
    eddies.inputs["Scale"].default_value = 6
    eddies.inputs["Detail"].default_value = 3
    density = nodes.new("ShaderNodeMath")
    density.operation = "MULTIPLY"
    shader = nodes.new("ShaderNodeVolumePrincipled")
    shader.inputs["Color"].default_value = (0.79, 0.85, 0.77, 1)
    shader.inputs["Anisotropy"].default_value = 0.15
    shader.inputs["Emission Color"].default_value = (0.64, 0.69, 0.66, 1)
    glow = nodes.new("ShaderNodeMath")
    glow.operation = "MULTIPLY"
    glow.inputs[1].default_value = 0.25
    links.new(coordinates.outputs["Generated"], radius.inputs[0])
    links.new(radius.outputs["Value"], falloff.inputs["Value"])
    links.new(coordinates.outputs["Generated"], eddies.inputs["Vector"])
    links.new(eddies.outputs["Fac"], density.inputs[0])
    links.new(falloff.outputs[0], density.inputs[1])
    links.new(density.outputs[0], shader.inputs["Density"])
    links.new(density.outputs[0], glow.inputs[0])
    links.new(glow.outputs[0], shader.inputs["Emission Strength"])
    links.new(shader.outputs[0], nodes["Material Output"].inputs["Volume"])
    return material


def droplets(material, landing, angle, width, rng):
    vertices = []
    faces = []
    for _ in range(int(50 * width)):
        side = rng.gauss(0, width * 0.41)
        lift = rng.random() ** 2.5 * rng.uniform(0.25, 3.0)
        origin = landing + point(angle + 90, side)
        origin += point(angle + 180, rng.uniform(-1.1, 3.3) * (1 - lift * 0.19))
        origin.z = -2.44 + lift
        size = rng.uniform(0.016, 0.077) * (1 - lift * 0.13)
        k = len(vertices)
        vertices.extend(
            origin + Vector(offset) * size
            for offset in (
                (0, 0, 1.9),
                (-1, 0, 0),
                (0, 1, 0),
                (1, 0, 0),
                (0, -1, 0),
                (0, 0, -1),
            )
        )
        for j in range(4):
            a = k + 1 + j
            b = k + 1 + (j + 1) % 4
            faces.extend(((k, b, a), (k + 5, a, b)))
    mesh("Wind caught spray", material, vertices, faces, True)


def cliff_vines(material, roots, rng):
    vertices = []
    faces = []
    for root, heading, level in roots:
        right = point(heading + 90, 1)
        outward = point(heading, -1)
        for stem in range(rng.randint(2, 5)):
            length = rng.uniform(0.6, 2.8) if level > 2 else rng.uniform(0.45, 1.1)
            sway = rng.uniform(-1, 1)
            base = root + right * (stem * 0.21) + outward * 0.22
            leaflets = max(5, math.ceil(length * 9))
            stem_faces = []
            for k in range(leaflets):
                t = k / leaflets
                p = base + right * (sway * t + 0.13 * math.sin(t * 7))
                p += outward * (0.5 * math.sin(t * 3.3) + 0.12)
                p.z -= t * length
                stem_faces.append(len(vertices))
                stem_width = 0.039 * (1 - 0.85 * t)
                vertices.extend((p - right * stem_width, p + right * stem_width))
                side = -1 if k % 2 else 1
                spread = rng.uniform(0.17, 0.46) * (1 - 0.72 * t)
                tip = p + right * (spread * side) + outward * (0.53 * spread)
                tip.z -= spread * 0.6
                rib = p.lerp(tip, 0.45)
                v = len(vertices)
                vertices.extend(
                    (
                        p,
                        rib + Vector((0, 0, spread * 0.46)),
                        tip,
                        rib + Vector((0, 0, -spread * 0.31)),
                    )
                )
                faces.append((v, v + 1, v + 2, v + 3))
            faces.extend(
                (a, a + 1, b + 1, b) for a, b in zip(stem_faces, stem_faces[1:])
            )
    mesh("Hanging cliff plants", material, vertices, faces)


def wakes(material, landing, angle, width, rng):
    vertices = []
    faces = []
    for band in range(15):
        heading = angle + rng.uniform(68, 292)
        sweep = rng.uniform(12, 65)
        distance = rng.uniform(0.8, width * 0.63 + 3.5)
        breadth = rng.uniform(0.025, 0.26) * (1 - distance / 12)
        for i in range(17):
            t = i / 16
            radial = heading + sweep * (t - 0.5)
            reach = distance + 0.14 * math.sin(t * 9 + band)
            origin = landing + point(radial, reach)
            origin.z = -2.64 + 0.018 * math.sin(t * 14)
            edge = point(radial, breadth * math.sin(math.pi * t))
            v = len(vertices)
            vertices.extend((origin + edge, origin - edge))
            if i:
                faces.append((v - 2, v, v + 1, v - 1))
    mesh("Broken lines of foam", material, vertices, faces)


def ferns(material, bases, rng):
    vertices = []
    faces = []
    for base, size in bases:
        for j in range(7):
            angle = rng.uniform(30, 48) + j * 51.4
            forward = point(angle, 1)
            right = point(angle + 90, 1)
            length = size * rng.uniform(0.58, 1.16)
            arch_height = rng.uniform(0.45, 0.75)
            for row in range(3, 22):
                t = row / 23
                root = base + forward * (length * t)
                root.z += math.sin(t * 2.4) * length * arch_height
                feather = length * math.sin(t * math.pi) ** 0.68 * 0.22
                for side in (-1, 1):
                    tip = root + right * (feather * side) + forward * (feather * 0.72)
                    tip.z -= feather * 0.24
                    rib = root.lerp(tip, 0.43)
                    k = len(vertices)
                    vertices.extend(
                        (
                            root,
                            rib - forward * feather * 0.24,
                            tip,
                            rib + forward * feather * 0.27,
                        )
                    )
                    faces.append((k, k + 1, k + 2, k + 3))
    mesh("Fern leaflets", material, vertices, faces)


def build(pal, flow=False):
    rng = Random(7302)
    bedding = (0.44, 0.46, 2.65)
    basalt = stretched_surface(
        "Cold gray strata", ("383935", "79786A"), 1.4, 0.13, 0.77, bedding
    )
    seams = stretched_surface(
        "Iron oxide bedding", ("442B20", "956951"), 1.4, 0.13, 0.77, bedding
    )
    wet = stretched_surface(
        "Water darkened clefts", ("293632", "54665C"), 1.4, 0.13, 0.46, bedding
    )
    materials = basalt, seams, wet, pal.moss
    water = stretched_surface(
        "Water with broken streaks",
        ("46777B", "DCE5E1"),
        1.8,
        0.04,
        0.31,
        (1.55, 1.55, 0.35),
    )
    foam = stretched_surface(
        "Air in the brighter rivulets",
        ("91B5AE", "F6F2E8"),
        2.8,
        0.047,
        0.49,
        (1.5, 1.5, 0.42),
    )
    pool = stretched_surface(
        "Deep green plunge pool", ("2A4D44", "759185"), 0.72, 0.095, 0.22, (0.8, 2.6, 1)
    )
    turf = surface("Lake bank turf", "414D32", "7D8754", 1.6, 0.034)
    terrain(turf)
    surface_radius = 174
    shore = [point(i * 360 / 120, surface_radius, -2.65) for i in range(120)]
    mesh("Basin surface", pool, shore, [tuple(reversed(range(len(shore))))])
    hills(pal.forest, 151, 81, 37, -5, 2.3)
    hills(basalt, 226, 207, 94, -12, 6.4)

    crowns = []
    roots = []
    for section in (
        (15, 44, 69, 17.4),
        (43, 29, 77, 24),
        (67, 29, 91, 24),
        (106, 46, 80, 26),
        (137, 25, 66, 12),
        (176, 32, 69, 17),
        (-151, 32, 84, 23),
        (-118, 28, 106, 14),
        (-86, 34, 65, 17),
        (-53, 33, 69, 19),
        (-34, 17, 80, 12),
        (-18, 22, 101, 6.5),
        (-15, 28, 148, 11),
        (159, 22, 118, 9),
    ):
        angle = section[0]
        strata = materials
        if 120 < angle < 180:
            strata = wet, basalt, wet, pal.forest
        elif angle < -108:
            strata = basalt, wet, pal.forest, pal.moss
        crest, plants = cliff(strata, *section, rng.randrange(8000))
        crowns.extend(crest[::5])
        roots.extend(plants)
    crowns.extend(arch(materials, -20, 133, 33, 28, 55))
    arch(materials, -21, 198, 26, 27, 63)
    crowns.extend(arch(materials, 156, 112, 22, 27, 52))

    for angle, distance, radius, height in (
        (144, 137, 6.7, 26),
        (151, 154, 6.4, 19),
        (-128, 126, 8.1, 27),
        (-120, 138, 6.3, 22),
        (-112, 145, 5.3, 32),
        (-103, 138, 8.4, 22),
        (-26, 154, 7.6, 18),
        (-16, 183, 6.2, 26),
    ):
        origin = point(angle, distance, height * 0.24)
        rock(basalt, origin, (radius, radius * 0.77, height * 0.69), 0.11)
        rock(
            pal.forest,
            origin + Vector((radius * 0.29, 0.4, height * 0.1)),
            (radius * 0.8, radius * 0.88, height * 0.65),
            0.16,
        )

    vapor = spray_material()
    falls = (
        (5.1, 66.8, 5.3, 14.3),
        (10, 65.5, 7.1, 15.5),
        (16.8, 66.9, 4.8, 15.9),
        (24, 67, 2.4, 13.9),
        (34, 71.2, 1.2, 16.8),
        (-0.5, 66.5, 1.3, 11.5),
        (-42, 64, 3.2, 17.7),
        (-54, 63.2, 1.5, 15.8),
        (97, 74, 6.4, 24.2),
        (103.5, 75, 3.1, 23.3),
        (113, 75, 1.7, 22.2),
        (-152, 77, 8.6, 22),
        (-143, 77, 2.1, 19),
        (-79, 60, 3.8, 15.4),
        (-18, 97, 2.1, 5.4),
        (-13.5, 97, 1.1, 5.4),
        (157, 114, 2.8, 7.8),
    )
    for angle, distance, width, height in falls:
        landing = point(angle, distance - 4, -1.0)
        cataract(
            (water, foam),
            point(angle, distance),
            angle,
            width,
            height,
            rng.randrange(8000),
            flow=flow,
        )
        if width > 2:
            cloud = rock(vapor, landing, (width * 1.06 + 2.4, 5.6, 2.9), tilt=0.04)
            cloud.rotation_euler.z = math.radians(-angle)
        if width > 3:
            wakes(foam, landing, angle, width, rng)
            droplets(foam, landing, angle, width, rng)
            for i in range(4):
                offset = point(angle + 70 + i * 67, width * rng.uniform(0.49, 0.95))
                offset.z = -1.8
                size = rng.uniform(0.3, width * 0.22)
                rock(wet, landing + offset, (size * 1.7, size, size * 0.6), 0.15)

    for angle, distance, width, lip, bottom in (
        (-4, 68.4, 1.8, 10.9, 5.4),
        (-4.5, 66.2, 2.6, 5.6, -2.8),
        (29, 70, 1.5, 11.4, 5.8),
        (28.5, 68, 2.3, 5.9, -2.8),
        (107, 77.4, 2.1, 18, 8.4),
        (108, 74.2, 2.8, 8.7, -2.8),
    ):
        cataract(
            (water, foam),
            point(angle, distance),
            angle,
            width,
            lip,
            rng.randrange(8000),
            bottom,
            flow=flow,
        )
    vines = [
        item
        for item in roots
        if all(
            abs(((item[1] - angle + 180) % 360) - 180)
            > math.degrees(width * 0.66 / distance)
            for angle, distance, width, _ in falls
        )
    ]
    cliff_vines(pal.forest, vines, rng)
    cliff_vines(pal.olive, vines[::5], rng)

    for crown in crowns:
        if rng.random() < 0.67:
            crown.z -= 0.28
            tree(
                pal,
                crown,
                rng.uniform(2.3, 5.2),
                rng.choice((pal.forest, pal.olive, pal.olive)),
            )

    for angle, distance, scale in (
        (-28, 69, 4.6),
        (-25, 75, 3),
        (-24, 81, 2.3),
        (-12, 85, 2.4),
        (-9.6, 88, 2.7),
        (155, 83, 4.3),
    ):
        bank = point(angle, distance, -2)
        rock(wet, bank, (scale * 2.3, scale * 1.17, scale * 0.64), 0.31)
        upper = bank + Vector((0.57, 0.1, scale * 0.45))
        rock(pal.moss, upper, (scale * 1.64, scale * 0.97, scale * 0.27), 0.28)
        tree(
            pal,
            upper + Vector((-0.54, 0.3, 0.4)),
            scale * rng.uniform(0.68, 1.02),
            pal.forest,
        )

    fern_bases = []
    for j in range(160):
        angle = rng.uniform(-180, 180)
        radius = rng.uniform(20, 38)
        position = point(angle, radius, ledge_height(angle, radius))
        size = rng.uniform(0.26, 1.5)
        rock(
            rng.choice((pal.moss, basalt, basalt, seams)),
            position,
            (size * 1.55, size * 0.83, size * rng.uniform(0.35, 0.85)),
            0.21,
        )
        if j % 3 == 0:
            fern_bases.append(
                (position + Vector((0.27, 0.0, size * 0.55)), rng.uniform(0.55, 1.4))
            )
    ferns(pal.olive, fern_bases, rng)
    for angle, radius, height in (
        (-31, 22.8, 8.8),
        (-64, 24, 6.4),
        (-97, 24, 6),
        (-124, 27, 7),
        (-167, 27, 5.4),
        (167, 24, 7.4),
        (137, 23, 5.8),
        (83, 25, 6.3),
        (63, 22, 7.7),
        (30, 24, 6.8),
    ):
        tree(pal, point(angle, radius, ledge_height(angle, radius) - 0.1), height)
    grass(pal, 18, 7, 1700, 0.64)
