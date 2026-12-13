"""ホームのフライトジャケットと成績ノートを透明な横並びの画像に焼く。"""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))


from render_keys import finish, render

PREVIEWS = Path(__file__).resolve().parents[1] / "Logs/Noon/gear63"


def grain(material, scale, distance):
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = scale
    noise.inputs["Detail"].default_value = 2
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.34
    bump.inputs["Distance"].default_value = distance
    links.new(coords.outputs["Object"], noise.inputs["Vector"])
    links.new(noise.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], nodes.get("Principled BSDF").inputs["Normal"])
    return material


def mesh(name, vertices, faces, material):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    data.materials.append(material)
    return obj


def bevel(obj, width):
    edge = obj.modifiers.new("Round the edges", "BEVEL")
    edge.width = width
    edge.segments = 4
    edge.harden_normals = True
    obj.modifiers.new("Face normals", "WEIGHTED_NORMAL")
    return obj


def block(name, position, dimensions, material, radius):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    return bevel(obj, radius)


def panel(name, points, material, thickness, radius):
    obj = mesh(name, points, [tuple(range(len(points)))], material)
    wall = obj.modifiers.new("Material thickness", "SOLIDIFY")
    wall.thickness = thickness
    wall.offset = 0
    return bevel(obj, radius)


def piping(name, points, radius, material):
    data = bpy.data.curves.new(name, "CURVE")
    data.dimensions = "3D"
    data.resolution_u = 14
    data.bevel_depth = radius
    data.bevel_resolution = 3
    data.use_fill_caps = True
    spline = data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for point, location in zip(spline.bezier_points, points):
        point.co = location
        point.handle_left_type = "AUTO"
        point.handle_right_type = "AUTO"
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    return obj


def fabric(name, profiles, material, wrinkle):
    sides = 48
    vertices = []
    for row, (x, y, z, width, depth) in enumerate(profiles):
        for i in range(sides):
            angle = i * math.tau / sides
            ripple = 1 + wrinkle * (
                0.65 * math.sin(angle * 5 + row * 0.64)
                + 0.35 * math.sin(angle * 9 - row * 1.17)
            )
            vertices.append(
                (
                    x + width * math.cos(angle) * ripple,
                    y + depth * math.sin(angle) * ripple,
                    z,
                )
            )
    faces = [tuple(reversed(range(sides)))]
    for row in range(len(profiles) - 1):
        for i in range(sides):
            a = row * sides + i
            b = row * sides + (i + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    obj = mesh(name, vertices, faces, material)
    for face in obj.data.polygons:
        face.use_smooth = True
    subdivision = obj.modifiers.new("Smooth the drape", "SUBSURF")
    subdivision.levels = 2
    return obj


def studio(camera, target, scale):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Product studio")
    scene.world.color = (0.14, 0.15, 0.17)
    subject = Vector(target)
    for position, power, width, height, color in [
        ((-3.6, -4.7, 6.1), 485, 4.4, 3.1, (1.0, 0.91, 0.79)),
        ((3.1, -2.8, 2.0), 185, 1.8, 3.6, (0.71, 0.86, 1.0)),
        ((2.2, 3.3, 5.5), 610, 2.9, 1.5, (1.0, 0.91, 0.76)),
        ((-3.8, 1.4, 2.0), 145, 0.7, 3.3, (0.67, 0.88, 1.0)),
    ]:
        data = bpy.data.lights.new("Softbox", "AREA")
        data.energy = power
        data.shape = "RECTANGLE"
        data.size = width
        data.size_y = height
        data.color = color
        light = bpy.data.objects.new("Softbox", data)
        bpy.context.collection.objects.link(light)
        light.location = position
        light.rotation_euler = (
            (subject - light.location).to_track_quat("-Z", "Y").to_euler()
        )
    bpy.ops.object.camera_add(location=camera)
    scene.camera = bpy.context.object
    scene.camera.rotation_euler = (
        (subject - scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = scale
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 2
    return scene


def jacket():
    existing = set(bpy.context.scene.objects)
    shell = grain(
        finish("Ivory flight nylon", "E8E8DA", 0.06, 0.48, clear=0.16), 73, 0.015
    )
    lining = grain(finish("Graphite lining", "242E33", 0.02, 0.77), 67, 0.020)
    knit = grain(finish("Charcoal rib knit", "303536", 0, 0.82), 81, 0.018)
    orange = grain(
        finish("Vermilion flight nylon", "F26325", 0.04, 0.54, clear=0.15), 75, 0.019
    )
    seam = finish("Warm grey thread", "A3A49B", 0, 0.78)
    stitch = finish("Ivory thread", "F5E5C6", 0, 0.72)
    titanium = finish("Titanium hardware", "868E94", 0.72, 0.28)
    gold = finish("Amber enamel", "FFAD32", 0.20, 0.27, clear=0.32)

    fabric(
        "Gathered waist",
        [
            (0, 0, z, w, d)
            for z, w, d in [
                (-1.36, 0.72, 0.34),
                (-1.34, 0.84, 0.42),
                (-1.22, 0.86, 0.45),
                (-1.05, 0.86, 0.45),
            ]
        ],
        knit,
        0.045,
    )
    fabric(
        "Wind-filled jacket body",
        [
            (0, y, z, w, d)
            for y, z, w, d in [
                (0.01, -1.21, 0.83, 0.43),
                (0.02, -1.13, 0.91, 0.46),
                (0.03, -0.86, 0.96, 0.48),
                (0.05, -0.45, 0.92, 0.55),
                (0.01, -0.01, 0.97, 0.61),
                (-0.02, 0.42, 1.03, 0.64),
                (0.01, 0.74, 1.08, 0.59),
                (0.03, 0.91, 0.96, 0.51),
                (0.03, 1.01, 0.62, 0.44),
                (0.03, 1.075, 0.39, 0.33),
                (0.05, 0.89, 0.34, 0.28),
                (0.06, 0.78, 0.05, 0.05),
            ]
        ],
        shell,
        0.081,
    )

    for side in (-1, 1):
        fabric(
            "Wind-shaped sleeve",
            [
                (side * x, y, z, w, d)
                for x, y, z, w, d in [
                    (1.53, -0.12, -1.10, 0.24, 0.255),
                    (1.57, -0.04, -0.99, 0.31, 0.31),
                    (1.61, 0.01, -0.70, 0.35, 0.34),
                    (1.55, 0.09, -0.36, 0.36, 0.41),
                    (1.39, 0.04, 0.01, 0.41, 0.39),
                    (1.27, 0.03, 0.38, 0.43, 0.44),
                    (1.09, 0.03, 0.72, 0.48, 0.456),
                    (0.91, 0.02, 0.86, 0.39, 0.39),
                    (0.78, 0.02, 0.78, 0.21, 0.24),
                ]
            ],
            shell,
            0.095,
        )
        fabric(
            "Elastic sleeve cuff",
            [
                (side * x, y, z, w, d)
                for x, y, z, w, d in [
                    (1.46, -0.17, -1.29, 0.19, 0.19),
                    (1.48, -0.15, -1.27, 0.25, 0.23),
                    (1.53, -0.12, -1.19, 0.27, 0.26),
                    (1.56, -0.11, -1.06, 0.27, 0.27),
                ]
            ],
            knit,
            0.035,
        )

        def front(points):
            return [(side * x, y, z) for x, y, z in points]

        lapel = [
            (0.33, -0.32, 1.11),
            (0.49, -0.47, 0.99),
            (0.69, -0.57, 0.79),
            (0.49, -0.72, 0.58),
            (0.34, -0.76, 0.34),
            (0.14, -0.76, 0.53),
            (0.13, -0.67, 0.77),
        ]
        panel("Folded orange collar", front(lapel), orange, 0.105, 0.043)
        piping("Collar bound edge", front(lapel + lapel[:1]), 0.018, stitch)
        piping(
            "Shoulder seam",
            front(
                [
                    (0.54, -0.43, 0.89),
                    (0.90, -0.46, 0.75),
                    (1.15, -0.42, 0.61),
                    (1.31, -0.43, 0.34),
                    (1.43, -0.39, 0.02),
                ]
            ),
            0.021,
            seam,
        )
        panel(
            "Orange upper sleeve insert",
            front(
                [
                    (1.18, -0.40, 0.58),
                    (1.38, -0.36, 0.55),
                    (1.52, -0.32, 0.35),
                    (1.62, -0.28, 0.07),
                    (1.49, -0.39, 0.00),
                    (1.37, -0.45, 0.28),
                ]
            ),
            orange,
            0.060,
            0.038,
        )
        piping(
            "Welt pocket",
            front(
                [
                    (0.40, -0.535, -0.38),
                    (0.53, -0.49, -0.56),
                    (0.68, -0.42, -0.81),
                ]
            ),
            0.061,
            lining,
        )
        piping(
            "Pocket topstitch",
            front(
                [
                    (0.45, -0.568, -0.34),
                    (0.58, -0.516, -0.53),
                    (0.72, -0.448, -0.78),
                ]
            ),
            0.015,
            stitch,
        )
        for i in range(9):
            x = 1.54 + 0.20 * math.cos(math.pi + math.pi * i / 8)
            y = -0.143 + 0.24 * math.sin(math.pi + math.pi * i / 8)
            piping(
                "Rib knit wale",
                front([(x, y, -1.13), (x - 0.04, y - 0.03, -1.24)]),
                0.015,
                seam,
            )

    panel(
        "Neck lining",
        [
            (-0.31, -0.43, 1.12),
            (0, -0.48, 1.055),
            (0.31, -0.43, 1.12),
            (0.23, -0.73, 0.64),
            (0, -0.75, 0.49),
            (-0.23, -0.73, 0.64),
        ],
        lining,
        0.05,
        0.027,
    )
    collar_edge = [
        (-0.48, -0.11, 1.00),
        (-0.43, 0.15, 1.12),
        (-0.24, 0.26, 1.20),
        (0, 0.30, 1.22),
        (0.24, 0.26, 1.20),
        (0.43, 0.15, 1.12),
        (0.48, -0.11, 1.00),
    ]
    collar_wall = collar_edge + [
        (x * 1.04, y * 0.83 - 0.08, z - 0.20) for x, y, z in collar_edge
    ]
    count = len(collar_edge)
    rear_collar = mesh(
        "Standing rear collar",
        collar_wall,
        [(i, i + 1, count + i + 1, count + i) for i in range(count - 1)],
        orange,
    )
    for face in rear_collar.data.polygons:
        face.use_smooth = True
    thickness = rear_collar.modifiers.new("Turned collar wall", "SOLIDIFY")
    thickness.thickness = 0.081
    bevel(rear_collar, 0.030)
    piping("Collar rolled lip", collar_edge, 0.042, orange)
    panel(
        "Neck cavity",
        [
            (-0.33, -0.30, 1.118),
            (0.33, -0.30, 1.118),
            (0.38, 0.12, 1.133),
            (0.22, 0.26, 1.134),
            (-0.22, 0.26, 1.134),
            (-0.38, 0.12, 1.133),
        ],
        lining,
        0.051,
        0.028,
    )
    piping(
        "Zipper facing",
        [
            (0, -0.455, -1.21),
            (0, -0.52, -0.82),
            (0, -0.61, -0.26),
            (0, -0.69, 0.36),
            (0, -0.68, 0.59),
        ],
        0.071,
        lining,
    )
    for i in range(27):
        z = -1.16 + i * 0.063
        y = -0.54 - 0.15 * (z + 1.16)
        block(
            "Zipper tooth",
            ((i % 2 - 0.5) * 0.029, y, z),
            (0.078, 0.052, 0.033),
            titanium,
            0.014,
        )
    block("Zipper slider", (0.005, -0.765, 0.43), (0.16, 0.10, 0.16), titanium, 0.045)
    piping(
        "Zipper pull",
        [
            (0.02, -0.823, 0.42),
            (0.104, -0.866, 0.30),
            (0.10, -0.855, 0.23),
            (0.01, -0.854, 0.25),
            (0.02, -0.823, 0.42),
        ],
        0.023,
        gold,
    )

    shield = [
        (0.54, -0.59, 0.38),
        (0.78, -0.50, 0.40),
        (0.88, -0.46, 0.31),
        (0.82, -0.50, 0.12),
        (0.68, -0.55, 0.07),
        (0.54, -0.59, 0.16),
    ]
    panel("Woven flight patch", shield, lining, 0.05, 0.019)
    piping(
        "Embroidered patch edge",
        [(x, y - 0.035, z) for x, y, z in shield + shield[:1]],
        0.018,
        gold,
    )
    for offset in (0, 0.047):
        piping(
            "Embroidery wing",
            [
                (0.60, -0.632, 0.24 + offset),
                (0.69, -0.605, 0.18 + offset),
                (0.80, -0.548, 0.26 + offset),
            ],
            0.019,
            stitch,
        )

    # 小さく表示しても裾と袖がひと続きに見えないよう、縦にゆとりを持たせる。
    rig = bpy.data.objects.new("Jacket proportions", None)
    bpy.context.collection.objects.link(rig)
    for obj in set(bpy.context.scene.objects) - existing - {rig}:
        obj.parent = rig
    rig.scale.z = 1.15


def notebook():
    leather = grain(
        finish("Pebbled charcoal leather", "242D33", 0.03, 0.63, clear=0.17), 43, 0.050
    )
    binding = grain(finish("Black leather binding", "13191D", 0.05, 0.52), 62, 0.031)
    pages = grain(finish("Cream edge of paper", "C8B995", 0, 0.79), 90, 0.013)
    page_edge = finish("Paper leaf separation", "817252", 0, 0.72)
    paper = finish("Cream battle ticket", "D2BA86", 0, 0.68)
    black = finish("Stamped charcoal", "2E373B", 0.05, 0.71)
    steel = finish("Dark titanium binding", "969D9D", 0.77, 0.29)
    stitch = finish("Waxed saddle thread", "AC9670", 0, 0.76)
    base = finish("Dark emerald setting", "17473F", 0.39, 0.37, clear=0.19)
    emeralds = [
        finish("Deep emerald enamel", "198D65", 0.42, 0.24, clear=0.43),
        finish("Mint emerald enamel", "20C995", 0.40, 0.24, clear=0.43),
        finish("Light emerald enamel", "66E9B1", 0.37, 0.23, clear=0.43),
    ]
    amber = finish("Amber enamel arrow", "FFCF42", 0.38, 0.24, clear=0.49)
    orange = grain(finish("Orange grosgrain ribbon", "F66A26", 0.01, 0.61), 82, 0.021)

    block("Rear cover", (0, 0, 0.08), (2.75, 3.04, 0.17), leather, 0.10)
    block("Page block", (0.01, 0, 0.26), (2.60, 2.87, 0.31), pages, 0.11)
    block("Front cover", (0, 0, 0.48), (2.75, 3.04, 0.20), leather, 0.095)
    block("Rounded spine", (-1.28, 0, 0.31), (0.30, 3.01, 0.55), binding, 0.10)
    for index in range(6):
        z = 0.17 + index * 0.034
        piping(
            "Stacked leaves",
            [
                (-1.12, -1.432, z),
                (-0.22, -1.438, z + 0.007),
                (0.67, -1.438, z - 0.003),
                (1.19, -1.419, z),
                (1.311, -1.30, z),
                (1.313, 0.39, z),
            ],
            0.009,
            page_edge,
        )
    for x in (-1.29, -1.19):
        piping(
            "Bound spine seam",
            [
                (x, -1.45, 0.53),
                (x, -0.91, 0.593),
                (x, 0, 0.595),
                (x, 0.89, 0.593),
                (x, 1.45, 0.53),
            ],
            0.019,
            binding,
        )
    for y in (-0.93, 0.95):
        block("Saddle binding tab", (-1.30, y, 0.31), (0.42, 0.38, 0.64), binding, 0.11)
        for dy in (-0.105, 0.105):
            piping(
                "Titanium clasp",
                [
                    (-1.18, y + dy, 0.616),
                    (-1.44, y + dy, 0.553),
                    (-1.51, y + dy, 0.32),
                    (-1.43, y + dy, 0.072),
                    (-1.21, y + dy, 0.011),
                ],
                0.032,
                steel,
            )
    for index in range(18):
        y = -1.18 + index * 0.139
        piping(
            "Front cover saddle stitch",
            [(1.242, y, 0.577), (1.232, y + 0.059, 0.586)],
            0.011,
            stitch,
        )
    for y in (-1.38, 1.38):
        for index in range(17):
            x = -1.12 + index * 0.135
            piping(
                "End saddle stitch",
                [(x, y, 0.578), (x + 0.063, y * 0.998, 0.585)],
                0.011,
                stitch,
            )

    panel(
        "Cut grosgrain bookmark",
        [
            (-0.53, -1.23, 0.28),
            (-0.27, -1.27, 0.28),
            (-0.18, -1.63, 0.18),
            (-0.09, -1.97, 0.04),
            (-0.25, -1.91, 0.09),
            (-0.36, -2.06, 0.12),
            (-0.47, -1.70, 0.20),
        ],
        orange,
        0.034,
        0.023,
    )

    ticket = [
        (0.67, -0.87, 0.29),
        (1.186, -1.00, 0.29),
        (1.82, -0.72, 0.30),
        (1.86, -0.66, 0.28),
        (1.80, -0.58, 0.30),
        (1.81, -0.48, 0.29),
        (1.75, -0.43, 0.30),
        (1.59, -0.19, 0.34),
        (1.43, -0.20, 0.33),
    ]
    panel("Inserted battle ticket", ticket, paper, 0.042, 0.024)
    piping(
        "Ticket vermilion stripe",
        [(1.41, -0.79, 0.318), (1.60, -0.34, 0.343)],
        0.025,
        orange,
    )
    for y in (-0.69, -0.59, -0.49):
        piping("Ticket stamp", [(1.61, y, 0.33), (1.73, y + 0.057, 0.34)], 0.012, black)

    block(
        "Chart enamel setting", (0.086, -0.32, 0.596), (1.96, 0.96, 0.096), base, 0.045
    )
    for x, height, depth, color in zip(
        (-0.55, 0.04, 0.63), (0.24, 0.54, 0.91), (0.29, 0.49, 0.73), emeralds
    ):
        block(
            "Solid enamel graph column",
            (x, -0.69 + depth / 2, 0.635 + height / 2),
            (0.46, depth, height),
            color,
            0.07,
        )
    outline = [
        (-0.88, 0.19, 0.65),
        (-0.57, 0.21, 0.70),
        (-0.12, 0.27, 0.85),
        (0.34, 0.42, 1.03),
        (0.61, 0.63, 1.26),
        (0.39, 0.73, 1.19),
        (0.90, 1.03, 1.49),
        (1.07, 0.37, 1.38),
        (0.86, 0.46, 1.31),
        (0.48, 0.18, 1.04),
        (-0.05, 0.02, 0.82),
        (-0.54, -0.01, 0.69),
        (-0.84, 0.01, 0.65),
    ]
    panel("Rising cast arrow", outline, amber, 0.124, 0.058)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, default=PREVIEWS / "Instruments.png")
    parser.add_argument("--size", type=int, default=1024)
    parser.add_argument("--samples", type=int, default=160)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    args.output.parent.mkdir(parents=True, exist_ok=True)

    size = args.size
    atlas = np.zeros((size, size * 2, 4), np.float32)
    views = (
        (jacket, (1.65, -9.3, 2.55), (0, 0, -0.01), 4.16),
        (notebook, (3.5, -5.9, 8.6), (0.10, -0.13, 0.35), 4.32),
    )
    with TemporaryDirectory(dir=args.output.parent) as temp:
        for index, (build, camera, target, scale) in enumerate(views):
            scene = studio(camera, target, scale)
            build()
            path = Path(temp) / f"{index}.png"
            render(scene, size, size, args.samples, path)
            image = bpy.data.images.load(str(path))
            pixels = np.empty(size * size * 4, np.float32)
            image.pixels.foreach_get(pixels)
            atlas[:, index * size : (index + 1) * size] = pixels.reshape(size, size, 4)
            bpy.data.images.remove(image)

    result = bpy.data.images.new(
        "Home instrument atlas",
        width=size * 2,
        height=size,
        alpha=True,
    )
    result.pixels.foreach_set(atlas.ravel())
    result.filepath_raw = str(args.output.resolve())
    result.file_format = "PNG"
    result.save()


if __name__ == "__main__":
    main()
