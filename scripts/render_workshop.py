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


def cylinder(name, center, radius, depth, material, bevel=.02, front=False):
    rotation = (math.pi / 2, 0, 0) if front else (0, 0, 0)
    bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=radius, depth=depth,
                                       location=center, rotation=rotation)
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
    rubber = finish("Rubber sole", "262931", .07, .48)
    orange = finish("Orange enamel", "EC651C", .3, .28, "FFB14E", .25)
    dark = finish("Instrument panel", "282D35", .16, .37)
    steel = finish("Antenna steel", "D0DDE7", .72, .26)
    signal = finish("Warm signal", "FFA820", .26, .26, "FFD271", .6)
    ivory = finish("Ivory markings", "F8E9CE", .12, .36)
    glow(signal, "FFB636", .22)

    plate("Dock sole", (0, .07, -.83), (1.94, 1.22, .24), .11, rubber)
    plate("Dock enamel casting", (0, 0, -.57), (1.99, 1.18, .52), .16, orange)
    plate("Dock recessed fascia", (0, -.565, -.55), (1.57, .13, .34), .06, dark)
    plate("Power display", (-.23, -.635, -.55), (.61, .043, .114), .02, signal)
    for x in (.22, .36, .50):
        plate("Fascia indicator", (x, -.637, -.55), (.05, .042, .09), .018, ivory)
    for x in (-.67, -.51, -.35):
        plate("Heat sink slit", (x, -.04, -.307), (.06, .34, .028), .013, dark)

    cylinder("Antenna socket", (.40, .08, -.26), .25, .14, dark)
    cylinder("Antenna collar", (.40, .08, -.12), .142, .19, steel)
    cylinder("Antenna rod", (.40, .08, .25), .074, .68, dark)
    cylinder("Signal tip", (.40, .08, .61), .105, .17, signal, .043)
    for radius in (.35, .58, .82):
        arc = [
            (.40 + radius * math.cos(angle), .09, .59 + radius * math.sin(angle))
            for angle in np.linspace(math.radians(32), math.radians(151), 52)
        ]
        tube("Cast radio wave", arc, .038, signal)


def radar():
    charcoal = finish("Radar back", "25363D", .22, .39)
    mint = finish("Mint casting", "5FD4BB", .3, .27, "ABF4DC", .23)
    steel = finish("Bezel rim", "CBDCD8", .63, .29)
    glass = finish("Smoked display", "16343B", .27, .25, clear=.32)
    grid = finish("Display scale", "428B7D", .14, .46, "4AA287", .13)
    trail = finish("Scan trail", "245448", .10, .42)
    sweep = finish("Scanning line", "6BFFC6", .12, .29, "52FFA7", .72)
    glow(sweep, "52FFA7", .32)

    plate("Rubber foot", (0, .10, -.93), (1.59, .92, .18), .084, charcoal)
    plate("Stand", (0, .10, -.79), (1.43, .83, .25), .09, mint)
    cylinder("Display case", (0, .04, .13), 1.04, .47, charcoal, .09, front=True)
    cylinder("Mint bezel", (0, -.19, .13), 1.015, .25, mint, .07, front=True)
    cylinder("Inset rim", (0, -.315, .13), .882, .08, steel, .027, front=True)
    cylinder("Glass dial", (0, -.369, .13), .822, .073, glass, .027, front=True)
    sector = [(0, -.409, .13)] + [
        (.73 * math.cos(angle), -.409, .13 + .73 * math.sin(angle))
        for angle in np.linspace(math.radians(30), math.radians(61), 24)
    ]
    mesh = bpy.data.meshes.new("Scan sector")
    mesh.from_pydata(sector, [], [tuple(range(len(sector)))])
    mesh.materials.append(trail)
    obj = bpy.data.objects.new("Scan sector", mesh)
    bpy.context.collection.objects.link(obj)
    for radius in (.26, .50, .74):
        circle = [
            (radius * math.cos(angle), -.410, .13 + radius * math.sin(angle))
            for angle in np.linspace(0, math.tau, 96, endpoint=False)
        ]
        tube("Range ring", circle, .012, grid, loop=True)

    for angle in (0, math.pi / 2, math.pi, 3 * math.pi / 2):
        tube("Radar tick", [(r * math.cos(angle), -.412, .13 + r * math.sin(angle))
                           for r in (.68, .78)], .014, grid)
    tube("Leading scan", [(0, -.420, .13), (.354, -.420, .766)], .023, sweep)
    for x, z in ((-.43, .47), (.29, .23), (.19, -.36)):
        cylinder("Detected signal", (x, -.425, z), .07, .039, sweep, .016, front=True)


def cartridge():
    graphite = finish("Cartridge back", "282C35", .22, .40)
    orange = finish("Cartridge enamel", "E86C24", .30, .31, "FFB66A", .24)
    ivory = finish("Ivory faceplate", "F4E8D3", .08, .38)
    gold = finish("Contacts", "EFC47A", .70, .29)
    cursor = finish("Amber adjustment caps", "F58C33", .24, .28, "FFD18D", .23)

    back = box("Cartridge rear shell", (0, .10, -.04), (1.98, .52, 2.16), .13, graphite)
    shell = box("Cartridge enamel shell", (0, -.125, -.04), (1.96, .41, 2.14), .12, orange)
    for part in (back, shell):
        notch = box("Keyed cutout", (.962, 0, .82), (.43, 1.22, .50), .075, graphite)
        subtract(part, notch)
        normals(part)
    plate("Recessed contact strip", (-.13, -.31, .757), (1.29, .071, .32), .055, graphite)
    for index in range(6):
        plate("Contact", (-.62 + index * .194, -.353, .757), (.122, .043, .212), .027, gold)
    plate("Control faceplate", (-.055, -.342, -.18), (1.51, .13, 1.25), .107, ivory)
    for x, z in ((-.49, -.33), (-.055, .12), (.38, -.09)):
        plate("Slider trough", (x, -.414, -.16), (.13, .043, .82), .035, graphite)
        plate("Adjustment cap", (x, -.46, z), (.272, .10, .185), .05, cursor)
        plate("Cap hash mark", (x, -.515, z), (.126, .025, .027), .011, ivory)
    for x in (-.58, -.35, -.12, .11, .34, .57):
        plate("Molded grip", (x, -.35, -.94), (.10, .078, .071), .031, orange)


def pencil():
    lacquer = finish("Golden lacquer", "FFA723", .16, .31, "FFCC58", .28)
    wood = finish("Cedar", "D7A16A", .01, .53)
    graphite = finish("Graphite tip", "33323C", .25, .36)
    silver = finish("Brushed silver", "DFE5E3", .74, .29)
    coral = finish("Coral eraser", "E45551", .02, .46)
    orientation = Vector((.79, .13, .60)).to_track_quat("Z", "Y")
    prior_objects = set(bpy.context.scene.objects)

    # 六角の軸を削った面が、木と塗装の境目までつながる。
    rings = ((-.78, .21), (-.98, .128), (-1.17, .066), (-1.33, .014),
             (.90, .21))
    vertices = [
        (radius * math.cos(index * math.tau / 6), radius * math.sin(index * math.tau / 6), z)
        for z, radius in rings for index in range(6)
    ]
    sections = ((1, 0, 1), (2, 1, 1), (3, 2, 2), (0, 4, 0))
    faces = []
    materials = []
    for lower, upper, material in sections:
        for index in range(6):
            following = (index + 1) % 6
            faces.append((6 * lower + index, 6 * lower + following,
                          6 * upper + following, 6 * upper + index))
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
    bevel.width = .011
    bevel.segments = 3

    cylinder("Silver ferrule", (0, 0, .85), .216, .36, silver, .024)
    for z in (.72, .79, .94, 1.0):
        cylinder("Crimped ferrule ring", (0, 0, z), .225, .022, silver, .009)
    cylinder("Coral eraser", (0, 0, 1.134), .206, .29, coral, .057)
    for obj in set(bpy.context.scene.objects) - prior_objects:
        obj.location = orientation @ obj.location
        obj.rotation_euler = (orientation @ obj.rotation_euler.to_quaternion()).to_euler()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=512)
    parser.add_argument("--samples", type=int, default=256)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    size = args.size
    OUTPUT.mkdir(parents=True, exist_ok=True)
    atlas = np.empty((2 * size, 2 * size, 4), np.float32)
    for index, (name, model, camera, target, frame) in enumerate((
        ("Beacon", beacon, (2.9, -7, 3.3), (.08, 0, .17), 3.05),
        ("Radar", radar, (2.7, -7, 2.2), (0, 0, .13), 2.80),
        ("Cartridge", cartridge, (2.65, -7, 2.75), (0, 0, -.015), 2.86),
        ("Pencil", pencil, (1.25, -7, 1.6), (0, 0, 0), 2.68),
    )):
        scene = studio(camera, target, frame)
        model()
        path = OUTPUT / f"{name}.png"
        render(scene, size, size, args.samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(size * size * 4, np.float32)
        image.pixels.foreach_get(pixels)
        row = 1 - index // 2
        column = index % 2
        atlas[row * size:(row + 1) * size, column * size:(column + 1) * size] = (
            pixels.reshape(size, size, 4)
        )
    image = bpy.data.images.new("Workshop", width=2 * size, height=2 * size, alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(OUTPUT / "Workshop.png")
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
