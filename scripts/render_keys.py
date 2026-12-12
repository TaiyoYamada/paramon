"""操作部品の制作で使う共通の撮影環境。"""

import math
from pathlib import Path

import bpy

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/ArtDirection/Keys3D"


def rgb(value):
    return tuple((int(value[k : k + 2], 16) / 255) ** 2.2 for k in (0, 2, 4)) + (1,)


def finish(name, face, steel, rough, upper=None, clear=0):
    mat = bpy.data.materials.new(name)
    nodes = mat.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = rgb(face)
    shader.inputs["Metallic"].default_value = steel
    shader.inputs["Roughness"].default_value = rough
    shader.inputs["Coat Weight"].default_value = clear
    shader.inputs["Coat Roughness"].default_value = 0.26
    if upper:
        coords = nodes.new("ShaderNodeTexCoord")
        split = nodes.new("ShaderNodeSeparateXYZ")
        shade = nodes.new("ShaderNodeValToRGB")
        shade.color_ramp.elements[0].color = rgb(face)
        shade.color_ramp.elements[1].color = rgb(upper)
        links = mat.node_tree.links
        links.new(coords.outputs["Generated"], split.inputs[0])
        links.new(split.outputs["Y"], shade.inputs[0])
        links.new(shade.outputs[0], shader.inputs["Base Color"])
    return mat


def contour(x, y, shrink, level, shift):
    points = []
    corners = [(1, 1, 0.235), (-1, 1, 0.326), (-1, -1, 0.235), (1, -1, 0.326)]
    for i, (sx, sy, r) in enumerate(corners):
        radius = max(r - shrink, 0.035)
        for k in range(13):
            theta = (i + k / 12) * math.pi * 0.5
            px = sx * (x - r) + radius * math.cos(theta)
            py = sy * (y - r) + radius * math.sin(theta)
            # 対角の2か所だけ切り欠いてロゴと同じ進行方向をつける。
            if sx == sy:
                extra = max(0, (px * sx + py * sy) - (x + y - 0.277 - shrink * 1.4))
                px -= sx * extra * 0.5
                py -= sy * extra * 0.5
            points.append((px, py + shift, level))
    return points


def housing(name, mat, x, y, shift, levels):
    rings = [contour(x, y, edge, z, shift) for edge, z in levels]
    n = len(rings[0])
    points = [point for ring in rings for point in ring]
    faces = [tuple(reversed(range(n)))]
    for ring in range(len(rings) - 1):
        start = ring * n
        for i in range(n):
            a = start + i
            b = start + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    faces.append(tuple(range(len(points) - n, len(points))))
    drawn = bpy.data.meshes.new(name)
    drawn.from_pydata(points, [], faces)
    drawn.materials.append(mat)
    for p in drawn.polygons:
        p.use_smooth = len(p.vertices) == 4
    obj = bpy.data.objects.new(name, drawn)
    bpy.context.collection.objects.link(obj)
    return obj


def inlay(name, paint, form):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(form, [], [tuple(range(len(form)))])
    mesh.materials.append(paint)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)


def studio(scene, pressed):
    for at, power, width, height, tint in [
        ((-2.3, 3.4, 5.6), 178, 4.9, 4.3, (1, 0.96, 0.92)),
        ((0.2, 5.5, 1.2), 768, 7, 0.43, (1, 0.88, 0.68)),
        ((3.1, 0.8, 3.9), 111, 2.23, 4.2, (0.82, 0.93, 1)),
        ((-4.7, -2.7, 1.6), 88, 0.8, 4, (1, 0.92, 0.83)),
        ((-1, 3.71, 2.7), 52, 3.8, 0.23, (1, 0.96, 0.86)),
        ((0, -4.31, 0.61), 92, 6.7, 2.1, (1, 0.95, 0.88)),
        ((5, -1, 0.35), 25, 1.2, 2.8, (1, 0.91, 0.73)),
    ]:
        bpy.ops.object.light_add(type="AREA", location=at)
        light = bpy.context.object
        light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
        light.data.shape = "RECTANGLE"
        light.data.size = width
        light.data.size_y = height
        light.data.energy = power * (0.74 if pressed else 1)
        light.data.color = tint
    bpy.ops.object.camera_add(location=(0, -3.75, 10))
    cam = bpy.context.object
    cam.rotation_euler = (-cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 4.8
    scene.camera = cam
    return scene


def render(scene, width, height, samples, path):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.adaptive_threshold = 0.004
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
