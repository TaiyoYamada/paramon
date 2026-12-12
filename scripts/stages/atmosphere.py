"""パノラマの照明、空気、建築部品を組み立てる。"""

import math

import bpy
from land import box, label_object, mesh
from mathutils import Vector


def rgb(value):
    return tuple((int(value[i : i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))


def material(name, tint, metallic=0, roughness=0.4, glow=0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = mat.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*rgb(tint), 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Emission Color"].default_value = (*rgb(tint), 1)
    shader.inputs["Emission Strength"].default_value = glow
    return mat


def lookup(tree, value, stops):
    node = tree.nodes.new("ShaderNodeValToRGB")
    ramp = node.color_ramp
    for i, (position, color) in enumerate(stops):
        stop = ramp.elements[i] if i < 2 else ramp.elements.new(position)
        stop.position = position
        stop.color = (*color, 1)
    tree.links.new(value, node.inputs[0])
    return node.outputs[0]


def signal(tree, name, a, b=0):
    node = tree.nodes.new("ShaderNodeMath")
    node.operation = name
    for i, value in enumerate((a, b)):
        if isinstance(value, (float, int)):
            node.inputs[i].default_value = value
        else:
            tree.links.new(value, node.inputs[i])
    return node.outputs[0]


def mix(tree, a, b, factor, blend="MIX"):
    node = tree.nodes.new("ShaderNodeMixRGB")
    node.blend_type = blend
    for i, value in enumerate((factor, a, b)):
        if isinstance(value, (float, int, tuple)):
            node.inputs[i].default_value = value
        else:
            tree.links.new(value, node.inputs[i])
    return node.outputs[0]


def noise(tree, vector, scale, detail, stretch=(1, 1, 1), roughness=0.6):
    mapping = tree.nodes.new("ShaderNodeVectorMath")
    mapping.operation = "MULTIPLY"
    tree.links.new(vector, mapping.inputs[0])
    mapping.inputs[1].default_value = stretch
    grain = tree.nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = scale
    grain.inputs["Detail"].default_value = detail
    grain.inputs["Roughness"].default_value = roughness
    tree.links.new(mapping.outputs[0], grain.inputs["Vector"])
    return grain.outputs["Fac"]


def sky(scene, palette, direction, main_light, energy, strength, stars=False):
    world = bpy.data.worlds.new("Horizon")
    world.use_nodes = True
    scene.world = world
    tree = world.node_tree
    coords = tree.nodes.new("ShaderNodeTexCoord")
    normal = coords.outputs["Normal"]
    xyz = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(normal, xyz.inputs[0])
    ray_height = signal(tree, "MULTIPLY_ADD", xyz.outputs["Z"], -1.8)
    ray_height.node.inputs[2].default_value = 0.55
    color = lookup(tree, ray_height, [(i / 3, rgb(c)) for i, c in enumerate(palette)])
    aim = tree.nodes.new("ShaderNodeVectorMath")
    aim.operation = "DOT_PRODUCT"
    aim.inputs[1].default_value = -Vector(direction).normalized()
    tree.links.new(normal, aim.inputs[0])
    strength_at_angle = signal(tree, "MAXIMUM", aim.outputs["Value"])
    glow = signal(tree, "POWER", strength_at_angle, 14)
    color = mix(tree, color, (*rgb(main_light), 1), glow, "ADD")
    if stars:
        clouds = noise(tree, normal, 3.2, 7, (1, 1, 2.6))
        nebula = lookup(
            tree,
            clouds,
            ((0.46, (0, 0, 0)), (0.75, rgb("755B91")), (0.91, rgb("A981C0"))),
        )
        color = mix(tree, color, nebula, 0.52, "ADD")
        for scale, radius in ((126, 0.069), (278, 0.059), (392, 0.055)):
            field = tree.nodes.new("ShaderNodeTexVoronoi")
            field.inputs["Scale"].default_value = scale
            tree.links.new(normal, field.inputs["Vector"])
            star = lookup(
                tree,
                field.outputs["Distance"],
                ((0.009, (3.8, 3.5, 4.2)), (radius, (0.0, 0.0, 0.0))),
            )
            color = mix(tree, color, star, 0.83, "ADD")
    else:
        streaks = noise(tree, normal, 8, 6, (0.51, 0.58, 3.3), 0.65)
        cirrus = lookup(
            tree,
            streaks,
            (
                (0.52, (0, 0, 0)),
                (0.64, (0.045, 0.06, 0.073)),
                (0.82, (0.2, 0.22, 0.24)),
            ),
        )
        color = mix(tree, color, cirrus, 0.8, "ADD")
    if energy > 2.5:
        aureole = signal(tree, "POWER", strength_at_angle, 180)
        disc = signal(
            tree, "GREATER_THAN", strength_at_angle, math.cos(math.radians(1.15))
        )
        color = mix(tree, color, (1.7, 1.05, 0.54, 1), aureole, "ADD")
        color = mix(tree, color, (8.0, 5.3, 2.84, 1), disc, "ADD")
    background = tree.nodes["Background"]
    tree.links.new(color, background.inputs[0])
    background.inputs["Strength"].default_value = strength
    lamp = bpy.data.lights.new("Sun", "SUN")
    lamp.energy = energy
    lamp.color = rgb(main_light)
    lamp.angle = math.radians(0.85)
    sun = label_object("Sun", lamp)
    sun.rotation_euler = Vector(direction).to_track_quat("Z", "Y").to_euler()
    if not stars:
        lamp = bpy.data.lights.new("Open-sky bounce", "SUN")
        lamp.energy = 0.48
        lamp.color = (0.63, 0.77, 1)
        lamp.angle = math.radians(18)
        fill = label_object("Open-sky bounce", lamp)
        fill.rotation_euler = (
            Vector((-0.28, -0.9, 0.28)).to_track_quat("Z", "Y").to_euler()
        )


def aerial(materials, haze_color, distance, limit):
    for mat in materials:
        tree = mat.node_tree
        path = tree.nodes.new("ShaderNodeLightPath")
        fade = tree.nodes.new("ShaderNodeMapRange")
        fade.inputs["From Min"].default_value = distance * 0.12
        fade.inputs["From Max"].default_value = distance
        fade.inputs["To Max"].default_value = limit
        tree.links.new(path.outputs["Ray Length"], fade.inputs["Value"])
        camera_fade = signal(
            tree, "MULTIPLY", path.outputs["Is Camera Ray"], fade.outputs[0]
        )
        output = tree.nodes["Material Output"]
        source = output.inputs["Surface"].links[0].from_socket
        atmospheric = tree.nodes.new("ShaderNodeEmission")
        atmospheric.inputs[0].default_value = (*rgb(haze_color), 1)
        layer = tree.nodes.new("ShaderNodeMixShader")
        tree.links.new(camera_fade, layer.inputs[0])
        tree.links.new(source, layer.inputs[1])
        tree.links.new(atmospheric.outputs[0], layer.inputs[2])
        tree.links.new(layer.outputs[0], output.inputs["Surface"])


def hull(name, mat, origin, levels, segments=8, orientation=0, aspect=1):
    vertices = []
    faces = []
    for z, radius, shift, rotation in levels:
        for i in range(segments):
            t = math.tau * i / segments + rotation + orientation
            vertices.append(
                origin
                + Vector(
                    (shift + radius * math.cos(t), radius * math.sin(t) * aspect, z)
                )
            )
    for row in range(len(levels) - 1):
        offset = row * segments
        for i in range(segments):
            j = (i + 1) % segments
            faces.append(
                (offset + i, offset + j, offset + j + segments, offset + i + segments)
            )
    faces.extend(
        (
            tuple(reversed(range(segments))),
            tuple(range(len(vertices) - segments, len(vertices))),
        )
    )
    return mesh(name, mat, vertices, faces)


def ring(name, mat, center, axis, radius, section, start=0, arc=math.tau, count=120):
    normal = Vector(axis).normalized()
    right = (
        normal.cross(Vector((0, 0, 1))).normalized()
        if abs(normal.z) < 0.98
        else Vector((1, 0, 0))
    )
    up = normal.cross(right).normalized()
    vertices = []
    faces = []
    for i in range(count + 1):
        theta = start + arc * i / count
        outward = right * math.cos(theta) + up * math.sin(theta)
        for radial, axial in section:
            vertices.append(center + outward * (radius + radial) + normal * axial)
    columns = len(section)
    for i in range(count):
        for j in range(columns):
            index = i * columns + j
            following = i * columns + (j + 1) % columns
            faces.append((index, index + columns, following + columns, following))
    if arc < math.tau:
        faces.extend(
            (
                tuple(reversed(range(columns))),
                tuple(range(count * columns, len(vertices))),
            )
        )
    return mesh(name, mat, vertices, faces)


def sphere(name, mat, xyz, radius, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=96, ring_count=48, radius=radius, location=xyz
    )
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.data.materials.append(mat)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def clouds(color, shadow, radius, sea_level):
    mat = material("Cloud sea", color)
    tree = mat.node_tree
    output = tree.nodes["Material Output"]
    tree.links.remove(output.inputs["Surface"].links[0])
    position = tree.nodes.new("ShaderNodeTexCoord").outputs["Object"]
    xyz = tree.nodes.new("ShaderNodeSeparateXYZ")
    tree.links.new(position, xyz.inputs[0])
    layer = lookup(
        tree,
        signal(tree, "DIVIDE", xyz.outputs["Z"], 48),
        ((0, (0, 0, 0)), (0.35, (1, 1, 1)), (0.92, (0.8, 0.8, 0.8)), (1, (0, 0, 0))),
    )
    billows = noise(tree, position, 0.022, 5, (1, 1, 1.55), 0.66)
    mask = signal(tree, "MULTIPLY", layer, billows)
    density = signal(tree, "GREATER_THAN", mask, 0.39)
    density = signal(tree, "MULTIPLY", density, signal(tree, "SUBTRACT", mask, 0.39))
    density = signal(tree, "MULTIPLY", density, 0.66)
    volume = tree.nodes.new("ShaderNodeVolumePrincipled")
    tint = lookup(tree, billows, ((0.08, rgb(shadow)), (0.67, rgb(color))))
    tree.links.new(tint, volume.inputs["Color"])
    volume.inputs["Anisotropy"].default_value = 0.36
    volume.inputs["Emission Color"].default_value = (*rgb(color), 1)
    tree.links.new(
        signal(tree, "MULTIPLY", density, 0.11), volume.inputs["Emission Strength"]
    )
    tree.links.new(density, volume.inputs["Density"])
    tree.links.new(volume.outputs[0], output.inputs["Volume"])
    box(
        "Bank of cloud",
        mat,
        (0, 0, sea_level - 1),
        (radius * 2, radius * 2, 96),
        bevel=0,
    )
