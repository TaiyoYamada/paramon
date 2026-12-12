"""通信と設定保存の機材を、透過PNGの2行2列に書き出す。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from render_conditions import box, normals, studio, subtract
from render_keys import finish, render, rgb

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/ArtDirection/Workshop"


def plate(name, center, dimensions, radius, material):
    obj = box(name, center, dimensions, radius, material)
    normals(obj)
    return obj


def cylinder(name, center, radius, depth, material, bevel=0.02, front=False):
    rotation = (math.pi / 2, 0, 0) if front else (0, 0, 0)
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=64, radius=radius, depth=depth, location=center, rotation=rotation
    )
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    modifier = obj.modifiers.new("Rounded edge", "BEVEL")
    modifier.width = bevel
    modifier.segments = 4
    normals(obj)
    return obj


def tube(name, coordinates, radius, material, loop=False):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 6
    curve.use_fill_caps = True
    spline = curve.splines.new("POLY")
    spline.points.add(len(coordinates) - 1)
    spline.use_cyclic_u = loop
    spline.use_smooth = True
    for point, coordinate in zip(spline.points, coordinates):
        point.co = (*coordinate, 1)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    curve.materials.append(material)


def glow(material, color, strength):
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Emission Color"].default_value = rgb(color)
    shader.inputs["Emission Strength"].default_value = strength


def beacon():
    rubber = finish("Rubber sole", "262931", 0.07, 0.48)
    orange = finish("Orange enamel", "EC651C", 0.3, 0.28, "FFB14E", 0.25)
    dark = finish("Instrument panel", "282D35", 0.16, 0.37)
    steel = finish("Antenna steel", "D0DDE7", 0.72, 0.26)
    signal = finish("Warm signal", "FFA820", 0.26, 0.26, "FFD271", 0.6)
    ivory = finish("Ivory markings", "F8E9CE", 0.12, 0.36)
    glow(signal, "FFB636", 0.22)

    plate("Dock sole", (0, 0.07, -0.83), (1.94, 1.22, 0.24), 0.11, rubber)
    plate("Dock enamel casting", (0, 0, -0.57), (1.99, 1.18, 0.52), 0.16, orange)
    plate("Dock recessed fascia", (0, -0.565, -0.55), (1.57, 0.13, 0.34), 0.06, dark)
    plate("Power display", (-0.23, -0.635, -0.55), (0.61, 0.043, 0.114), 0.02, signal)
    for x in (0.22, 0.36, 0.50):
        plate("Fascia indicator", (x, -0.637, -0.55), (0.05, 0.042, 0.09), 0.018, ivory)
    for x in (-0.67, -0.51, -0.35):
        plate("Heat sink slit", (x, -0.04, -0.307), (0.06, 0.34, 0.028), 0.013, dark)

    cylinder("Antenna socket", (0.40, 0.08, -0.26), 0.25, 0.14, dark)
    cylinder("Antenna collar", (0.40, 0.08, -0.12), 0.142, 0.19, steel)
    cylinder("Antenna rod", (0.40, 0.08, 0.25), 0.074, 0.68, dark)
    cylinder("Signal tip", (0.40, 0.08, 0.61), 0.105, 0.17, signal, 0.043)
    for radius in (0.35, 0.58, 0.82):
        arc = [
            (0.40 + radius * math.cos(angle), 0.09, 0.59 + radius * math.sin(angle))
            for angle in np.linspace(math.radians(32), math.radians(151), 52)
        ]
        tube("Cast radio wave", arc, 0.038, signal)


def radar():
    charcoal = finish("Radar back", "25363D", 0.22, 0.39)
    mint = finish("Mint casting", "5FD4BB", 0.3, 0.27, "ABF4DC", 0.23)
    steel = finish("Bezel rim", "CBDCD8", 0.63, 0.29)
    glass = finish("Smoked display", "16343B", 0.27, 0.25, clear=0.32)
    grid = finish("Display scale", "428B7D", 0.14, 0.46, "4AA287", 0.13)
    trail = finish("Scan trail", "245448", 0.10, 0.42)
    sweep = finish("Scanning line", "6BFFC6", 0.12, 0.29, "52FFA7", 0.72)
    glow(sweep, "52FFA7", 0.32)

    plate("Rubber foot", (0, 0.10, -0.93), (1.59, 0.92, 0.18), 0.084, charcoal)
    plate("Stand", (0, 0.10, -0.79), (1.43, 0.83, 0.25), 0.09, mint)
    cylinder("Display case", (0, 0.04, 0.13), 1.04, 0.47, charcoal, 0.09, front=True)
    cylinder("Mint bezel", (0, -0.19, 0.13), 1.015, 0.25, mint, 0.07, front=True)
    cylinder("Inset rim", (0, -0.315, 0.13), 0.882, 0.08, steel, 0.027, front=True)
    cylinder("Glass dial", (0, -0.369, 0.13), 0.822, 0.073, glass, 0.027, front=True)
    sector = [(0, -0.409, 0.13)] + [
        (0.73 * math.cos(angle), -0.409, 0.13 + 0.73 * math.sin(angle))
        for angle in np.linspace(math.radians(30), math.radians(61), 24)
    ]
    mesh = bpy.data.meshes.new("Scan sector")
    mesh.from_pydata(sector, [], [tuple(range(len(sector)))])
    mesh.materials.append(trail)
    obj = bpy.data.objects.new("Scan sector", mesh)
    bpy.context.collection.objects.link(obj)
    for radius in (0.26, 0.50, 0.74):
        circle = [
            (radius * math.cos(angle), -0.410, 0.13 + radius * math.sin(angle))
            for angle in np.linspace(0, math.tau, 96, endpoint=False)
        ]
        tube("Range ring", circle, 0.012, grid, loop=True)

    for angle in (0, math.pi / 2, math.pi, 3 * math.pi / 2):
        tube(
            "Radar tick",
            [
                (r * math.cos(angle), -0.412, 0.13 + r * math.sin(angle))
                for r in (0.68, 0.78)
            ],
            0.014,
            grid,
        )
    tube("Leading scan", [(0, -0.420, 0.13), (0.354, -0.420, 0.766)], 0.023, sweep)
    for x, z in ((-0.43, 0.47), (0.29, 0.23), (0.19, -0.36)):
        cylinder(
            "Detected signal", (x, -0.425, z), 0.07, 0.039, sweep, 0.016, front=True
        )


def cartridge():
    graphite = finish("Cartridge back", "282C35", 0.22, 0.40)
    orange = finish("Cartridge enamel", "E86C24", 0.30, 0.31, "FFB66A", 0.24)
    ivory = finish("Ivory faceplate", "F4E8D3", 0.08, 0.38)
    gold = finish("Contacts", "EFC47A", 0.70, 0.29)
    cursor = finish("Amber adjustment caps", "F58C33", 0.24, 0.28, "FFD18D", 0.23)

    back = box(
        "Cartridge rear shell", (0, 0.10, -0.04), (1.98, 0.52, 2.16), 0.13, graphite
    )
    shell = box(
        "Cartridge enamel shell", (0, -0.125, -0.04), (1.96, 0.41, 2.14), 0.12, orange
    )
    for part in (back, shell):
        notch = box(
            "Keyed cutout", (0.962, 0, 0.82), (0.43, 1.22, 0.50), 0.075, graphite
        )
        subtract(part, notch)
        normals(part)
    plate(
        "Recessed contact strip",
        (-0.13, -0.31, 0.757),
        (1.29, 0.071, 0.32),
        0.055,
        graphite,
    )
    for index in range(6):
        plate(
            "Contact",
            (-0.62 + index * 0.194, -0.353, 0.757),
            (0.122, 0.043, 0.212),
            0.027,
            gold,
        )
    plate(
        "Control faceplate", (-0.055, -0.342, -0.18), (1.51, 0.13, 1.25), 0.107, ivory
    )
    for x, z in ((-0.49, -0.33), (-0.055, 0.12), (0.38, -0.09)):
        plate("Slider trough", (x, -0.414, -0.16), (0.13, 0.043, 0.82), 0.035, graphite)
        plate("Adjustment cap", (x, -0.46, z), (0.272, 0.10, 0.185), 0.05, cursor)
        plate("Cap hash mark", (x, -0.515, z), (0.126, 0.025, 0.027), 0.011, ivory)
    for x in (-0.58, -0.35, -0.12, 0.11, 0.34, 0.57):
        plate("Molded grip", (x, -0.35, -0.94), (0.10, 0.078, 0.071), 0.031, orange)


def pencil():
    lacquer = finish("Golden lacquer", "FFA723", 0.16, 0.31, "FFCC58", 0.28)
    wood = finish("Cedar", "D7A16A", 0.01, 0.53)
    graphite = finish("Graphite tip", "33323C", 0.25, 0.36)
    silver = finish("Brushed silver", "DFE5E3", 0.74, 0.29)
    coral = finish("Coral eraser", "E45551", 0.02, 0.46)
    orientation = Vector((0.79, 0.13, 0.60)).to_track_quat("Z", "Y")
    prior_objects = set(bpy.context.scene.objects)

    # 六角の軸を削った面が、木と塗装の境目までつながる。
    rings = (
        (-0.78, 0.21),
        (-0.98, 0.128),
        (-1.17, 0.066),
        (-1.33, 0.014),
        (0.90, 0.21),
    )
    vertices = [
        (
            radius * math.cos(index * math.tau / 6),
            radius * math.sin(index * math.tau / 6),
            z,
        )
        for z, radius in rings
        for index in range(6)
    ]
    sections = ((1, 0, 1), (2, 1, 1), (3, 2, 2), (0, 4, 0))
    faces = []
    materials = []
    for lower, upper, material in sections:
        for index in range(6):
            following = (index + 1) % 6
            faces.append(
                (
                    6 * lower + index,
                    6 * lower + following,
                    6 * upper + following,
                    6 * upper + index,
                )
            )
            materials.append(material)
    faces.extend((tuple(range(23, 17, -1)), tuple(range(24, 30))))
    materials.extend((2, 0))
    mesh = bpy.data.meshes.new("Sharpened pencil")
    mesh.from_pydata(vertices, [], faces)
    body = bpy.data.objects.new("Cedar and lacquer pencil", mesh)
    bpy.context.collection.objects.link(body)
    for material in (lacquer, wood, graphite):
        mesh.materials.append(material)
    for polygon, material in zip(mesh.polygons, materials):
        polygon.material_index = material
    bevel = body.modifiers.new("Soft lacquer edges", "BEVEL")
    bevel.width = 0.011
    bevel.segments = 3

    cylinder("Silver ferrule", (0, 0, 0.85), 0.216, 0.36, silver, 0.024)
    for z in (0.72, 0.79, 0.94, 1.0):
        cylinder("Crimped ferrule ring", (0, 0, z), 0.225, 0.022, silver, 0.009)
    cylinder("Coral eraser", (0, 0, 1.134), 0.206, 0.29, coral, 0.057)
    for obj in set(bpy.context.scene.objects) - prior_objects:
        obj.location = orientation @ obj.location
        obj.rotation_euler = (
            orientation @ obj.rotation_euler.to_quaternion()
        ).to_euler()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=512)
    parser.add_argument("--samples", type=int, default=256)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    size = args.size
    OUTPUT.mkdir(parents=True, exist_ok=True)
    atlas = np.empty((2 * size, 2 * size, 4), np.float32)
    for index, (name, model, camera, target, frame) in enumerate(
        (
            ("Beacon", beacon, (2.9, -7, 3.3), (0.08, 0, 0.17), 3.05),
            ("Radar", radar, (2.7, -7, 2.2), (0, 0, 0.13), 2.80),
            ("Cartridge", cartridge, (2.65, -7, 2.75), (0, 0, -0.015), 2.86),
            ("Pencil", pencil, (1.25, -7, 1.6), (0, 0, 0), 2.68),
        )
    ):
        scene = studio(camera, target, frame)
        model()
        path = OUTPUT / f"{name}.png"
        render(scene, size, size, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(size * size * 4, np.float32)
        image.pixels.foreach_get(pixels)
        row = 1 - index // 2
        column = index % 2
        atlas[row * size : (row + 1) * size, column * size : (column + 1) * size] = (
            pixels.reshape(size, size, 4)
        )
    image = bpy.data.images.new("Workshop", width=2 * size, height=2 * size, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(OUTPUT / "Workshop.png")
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
