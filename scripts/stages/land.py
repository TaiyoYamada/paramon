"""3つの会場の遠景用。原点から +Y を正面、+Z を上とし、1 m を1単位にする。"""

import math
from functools import lru_cache
from random import Random

import bpy
from mathutils import Vector
from mathutils.noise import noise, turbulence
from render_hangar import finish, part, scuff

rng = Random(227)
rad = math.radians
random = rng.uniform


def point(angle, radius, z=0):
    return Vector((radius * math.sin(rad(angle)), radius * math.cos(rad(angle)), z))


def label_object(name, data, xyz=(0, 0, 0)):
    item = bpy.data.objects.new(name, data)
    item.location = xyz
    bpy.context.collection.objects.link(item)
    return item


def mesh(name, mat, vertices, faces, smooth=False):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.materials.append(mat)
    if smooth:
        for p in data.polygons:
            p.use_smooth = True
    return label_object(name, data)


def surface(name, tint, secondary, scale=1, relief=0.03, roughness=0.81):
    mat = finish(name, tint, 0, roughness)
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")
    signal = nodes.new("ShaderNodeTexNoise")
    signal.inputs["Scale"].default_value = scale
    signal.inputs["Detail"].default_value = 6
    signal.inputs["Roughness"].default_value = 0.68
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.31
    ramp.color_ramp.elements[1].position = 0.7
    for color, stop in zip((tint, secondary), ramp.color_ramp.elements):
        stop.color = tuple(
            (int(color[i : i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)
        ) + (1,)
    shader = nodes["Principled BSDF"]
    links.new(coords.outputs["Object"], signal.inputs["Vector"])
    links.new(signal.outputs["Fac"], ramp.inputs[0])
    links.new(ramp.outputs[0], shader.inputs["Base Color"])
    if relief:
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = 0.62
        bump.inputs["Distance"].default_value = relief
        links.new(signal.outputs["Fac"], bump.inputs["Height"])
        links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def box(name, mat, xyz, size, angle=0, bevel=0.025):
    return part(name, mat, xyz, size, bevel, (0, 0, -angle))


@lru_cache(None)
def cylinder(mat, sides, taper):
    vertices = []
    faces = []
    for z, radius in ((0, 1), (1, taper)):
        for i in range(sides):
            t = i * math.tau / sides
            vertices.append((math.cos(t) * radius, math.sin(t) * radius, z))
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, j + sides, i + sides))
    faces.extend([tuple(reversed(range(sides))), tuple(range(sides, sides * 2))])
    data = bpy.data.meshes.new("Column")
    data.from_pydata(vertices, [], faces)
    data.materials.append(mat)
    return data


def link(mat, start, end, radius, taper=1, sides=12):
    ray = Vector(end) - Vector(start)
    item = label_object("Strut", cylinder(mat, sides, taper), start)
    item.rotation_euler = ray.to_track_quat("Z", "Y").to_euler()
    item.scale = radius, radius, ray.length
    return item


def wire(mat, positions, radius):
    data = bpy.data.curves.new("Cable", "CURVE")
    data.dimensions = "3D"
    data.resolution_u = 6
    data.bevel_depth = radius
    data.bevel_resolution = 1
    data.materials.append(mat)
    line = data.splines.new("BEZIER")
    line.bezier_points.add(len(positions) - 1)
    for p, xyz in zip(line.bezier_points, positions):
        p.co = xyz
        p.handle_left_type = p.handle_right_type = "AUTO"
    return label_object("Cable", data)


@lru_cache(None)
def rock_data(mat, variant):
    seed = Random(variant)
    n = 8
    rings = [(-0.81, 0.76), (-0.43, 1), (0.44, 0.95), (0.79, 0.73), (1, 0.48)]
    vs = []
    faces = []
    for r, (z, scale) in enumerate(rings):
        for i in range(n):
            t = (
                i * math.tau / n
                + 0.125 * math.sin(variant + i * 2)
                + seed.uniform(-0.08, 0.08)
            )
            radius = scale * seed.uniform(0.82, 1.18)
            vs.append(
                (
                    radius * math.cos(t) + 0.13 * z,
                    radius * math.sin(t),
                    z + seed.uniform(-0.16, 0.16),
                )
            )
            if r:
                left = (r - 1) * n + i
                right = (r - 1) * n + (i + 1) % n
                faces.extend([(left, right, right + n), (left, right + n, left + n)])
    faces.append(tuple(range(len(vs) - n, len(vs))))
    faces.append(tuple(reversed(range(n))))
    data = bpy.data.meshes.new("Stone")
    data.from_pydata(vs, [], faces)
    data.materials.append(mat)
    return data


def rock(mat, xyz, size, tilt=0.3):
    obj = label_object("Stone", rock_data(mat, rng.randrange(18)), xyz)
    obj.scale = size
    obj.rotation_euler = (
        random(-tilt, tilt),
        random(-tilt, tilt),
        random(-math.pi, math.pi),
    )
    return obj


def hills(mat, radius, width, height, offset, seed):
    # 内側は低く、尾根沿いにだけ細かい起伏を残して空との境界を作る。
    rows = 58
    n = 960
    vs = []
    fs = []
    for i in range(rows + 1):
        ratio = i / rows
        dist = radius + ratio * width
        envelope = math.sin(ratio * math.pi) ** 0.62
        for j in range(n):
            p = point(j * 360 / n, dist)
            f = (p.x / radius, p.y / radius, seed)
            ridge = (
                0.65
                + noise(Vector(f) * 3) * 0.44
                + turbulence(Vector(f) * 7, 5, False) * 0.36
            )
            p.z = offset + height * (ridge * envelope - 0.13) + noise(p * 0.23) * 1.8
            vs.append(p)
            if i:
                k = (i - 1) * n + j
                m = (i - 1) * n + (j + 1) % n
                fs.append((k, m, m + n, k + n))
    mesh("Ridge", mat, vs, fs, True)


def meadow(mat, radius, height, seed):
    n = 224
    vs = []
    fs = []
    for y in range(n + 1):
        for x in range(n + 1):
            p = Vector(((x / n - 0.5) * radius * 2, (y / n - 0.5) * radius * 2, 0))
            z = max(0, min(1, (p.length - 15) / 12))
            p.z = (
                height
                * z
                * (
                    noise(p * 0.081 + Vector((0, 0, seed)))
                    + 0.25 * turbulence(p * 0.3, 4, False)
                )
                - 0.12
            )
            vs.append(p)
            if x and y:
                v = y * (n + 1) + x
                fs.append((v - n - 2, v - n - 1, v, v - 1))
    mesh("Meadow", mat, vs, fs, True)


class Palette:
    def __init__(self):
        self.chalk = finish("Chalk", "E4D6BA", 0.22, 0.49)
        self.orange = finish("Paint", "E85B1D", 0.19, 0.37)
        self.tin = finish("Steel", "667078", 0.61, 0.38)
        self.slate = finish("Charcoal", "343840", 0.32, 0.54)
        self.glass = finish("Glass", "354758", 0.65, 0.18)
        self.yellow = finish("Ochre", "ED9C1A", 0.21, 0.48)
        self.lamp = finish("Lamp", "FFDDA6", glow=4)
        self.rubber = finish("Rubber", "151C23", 0, 0.81)
        self.stone = surface("Shale", "474139", "8A8073", 1.1, 0.07)
        self.moss = surface("Lichen", "424221", "8F8C49", 2, 0.037)
        self.sandstone = surface("Ochre rock", "5F4C40", "AC9778", 0.74, 0.115)
        self.bark = surface("Bark", "392B24", "70624B", 3, 0.052)
        self.forest = surface("Forest", "223A2B", "677236", 1.8, 0.028)
        self.olive = surface("Olive", "4D5E22", "A0A345", 2, 0.034)
        self.gold = surface("Late summer", "847027", "DDAB41", 3, 0.018)
        scuff(self.chalk, 1.2, 0.002, 0.19)
        scuff(self.orange, 2, 0.006, 0.2)


@lru_cache(None)
def leaves(material, variant):
    seed = Random(variant + 33)
    vs = []
    fs = []
    for _ in range(380):
        radial = seed.random() ** 0.33
        z = seed.uniform(-1, 1)
        side = math.sqrt(1 - z * z)
        theta = seed.uniform(0, math.tau)
        start = Vector((math.sin(theta) * side, math.cos(theta) * side, z)) * radial
        width = seed.uniform(0.032, 0.112)
        tangent = (
            Vector((math.cos(theta), -math.sin(theta), seed.uniform(-0.8, 0.8))) * width
        )
        tip = (
            Vector((math.sin(theta), math.cos(theta), seed.uniform(-1.2, 0.72)))
            * width
            * 1.7
        )
        k = len(vs)
        vs.extend((start, start + tangent, start + tip, start - tangent))
        fs.append((k, k + 1, k + 2, k + 3))
    data = bpy.data.meshes.new("Leaves")
    data.from_pydata(vs, [], fs)
    data.materials.append(material)
    return data


def tree(pal, base, height, foliage=None):
    base = Vector(base)
    width = height * random(0.026, 0.046)
    reach = height * random(0.27, 0.42)
    side = random(-0.08, 0.08)
    bend = base + Vector((side, 0.008, 0.39)) * height
    link(pal.bark, base, bend, width, 0.72)
    end = bend + Vector((-side * 0.34, 0.018, 0.4)) * height
    link(pal.bark, bend, end, width * 0.74, 0.53)
    pick = foliage or rng.choice((pal.forest, pal.olive, pal.olive, pal.gold))
    for i in range(13):
        branch = bend.lerp(end, i / 13)
        theta = i * 137.5 + random(-17, 17)
        dist = reach * random(0.68, 1.05) * (1 - i / 19)
        tip = branch + point(theta, dist, random(0.16, 0.24) * height)
        elbow = branch.lerp(tip, 0.58) - Vector((0, 0, height * 0.054))
        link(pal.bark, branch, elbow, width * 0.48, 0.73, 7)
        link(pal.bark, elbow, tip, width * 0.35, 0.25, 7)
        for j in range(3):
            twig = tip + point(
                theta + j * 120,
                dist * random(0.22, 0.49),
                height * random(-0.036, 0.084),
            )
            link(pal.bark, elbow.lerp(tip, 0.65), twig, width * 0.17, 0.25, 6)
            item = label_object("Canopy", leaves(pick, rng.randrange(9)), twig)
            breadth = random(0.135, 0.20) * height
            item.scale = (breadth, breadth * 0.81, breadth * random(0.47, 0.86))
            item.rotation_euler.z = random(-3, 3)


def grass(pal, distance, width, count, scale=1):
    vertices = []
    faces = []
    for _ in range(count):
        start = point(random(-180, 180), random(distance, distance + width), -0.27)
        material_scale = random(0.31, 1.22) * scale
        for i in range(10):
            shift = point(i * 36, random(0.02, 0.23))
            p = start + shift
            half = point(i * 36 + 90, random(0.008, 0.026) * scale)
            h = random(0.26, 0.62) * material_scale
            k = len(vertices)
            vertices.extend([p - half, p + half, p + shift * 1.1 + Vector((0, 0, h))])
            faces.append((k, k + 1, k + 2))
    mesh("Stems", pal.olive, vertices, faces)


def vista(
    image, direction, span, height, horizon=0.393, distance=94, strength=1.32, top=1
):
    """原画の見せ場だけを遠くの円筒面に投影し、両端は実景に溶かす。"""
    panel = bpy.data.materials.new("Vista")
    nodes, links = panel.node_tree.nodes, panel.node_tree.links
    sample = nodes.new("ShaderNodeTexImage")
    sample.image = bpy.data.images.load(str(image), check_existing=True)
    sample.extension = "EXTEND"
    glow = nodes.new("ShaderNodeEmission")
    glow.inputs["Strength"].default_value = strength
    links.new(sample.outputs["Color"], glow.inputs["Color"])
    uv = nodes.new("ShaderNodeTexCoord")
    gradient = nodes.new("ShaderNodeSeparateXYZ")
    links.new(uv.outputs["UV"], gradient.inputs[0])
    ramps = []
    for axis, low, high in (("X", 0.125, 0.875), ("Y", 0.08, 0.89)):
        mask = nodes.new("ShaderNodeValToRGB")
        mask.color_ramp.interpolation = "EASE"
        mask.color_ramp.elements[1].color = (0, 0, 0, 1)
        if axis == "Y":
            mask.color_ramp.elements[1].position = top
            high = min(high, top - 0.14)
        for k in (low, high):
            mask.color_ramp.elements.new(k).color = (1, 1, 1, 1)
        links.new(gradient.outputs[axis], mask.inputs[0])
        ramps.append(mask)
    amount = nodes.new("ShaderNodeMath")
    amount.operation = "MULTIPLY"
    for i, ramp in enumerate(ramps):
        links.new(ramp.outputs[0], amount.inputs[i])
    clear = nodes.new("ShaderNodeBsdfTransparent")
    fade = nodes.new("ShaderNodeMixShader")
    links.new(amount.outputs[0], fade.inputs[0])
    links.new(clear.outputs[0], fade.inputs[1])
    links.new(glow.outputs[0], fade.inputs[2])
    links.new(fade.outputs[0], nodes["Material Output"].inputs[0])
    vs = []
    fs = []
    coords = []
    count = 96
    for k in range(count + 1):
        t = k / count
        for v in (0, 1):
            vs.append(
                point(
                    direction + (t - 0.5) * span,
                    distance,
                    2.1 + distance * math.tan(rad((v - horizon) * height)),
                )
            )
            coords.append((t, v))
        if k:
            v = k * 2
            fs.append((v - 2, v, v + 1, v - 1))
    screen = mesh("Painted distance", panel, vs, fs)
    screen.visible_shadow = False
    screen.visible_diffuse = False
    tex = screen.data.uv_layers.new()
    for corner in screen.data.loops:
        tex.data[corner.index].uv = coords[corner.vertex_index]
