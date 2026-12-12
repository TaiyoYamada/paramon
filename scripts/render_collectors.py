"""相手カード10種の通常・選択状態を4列×5行に焼き込む。"""

import argparse
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_keys import OUTPUT, finish, render, rgb, studio

FRAMES = OUTPUT.parent / "Collectors"
WIDTH = 128
HEIGHT = 100
UNIT = 4.8 / WIDTH

# ParamonMatch.EnemyTints の並び。箔の陰と光で、並べたときに近い色を区別する。
FOILS = (
    ("494364", "8F84BB"),
    ("25445B", "529FC1"),
    ("662D2A", "DD7764"),
    ("284B31", "70A767"),
    ("554723", "B6A560"),
    ("4C2956", "AB72A5"),
    ("1E4549", "539F9C"),
    ("2B3D76", "6C8ECF"),
    ("592F21", "AA7A53"),
    ("3E265F", "9B71C9"),
)


def shell(name, center_y, rings, surface):
    vertices = []
    for width, height, clip, depth, material in rings:
        vertices.extend(
            (x * UNIT, (y + center_y) * UNIT, depth * UNIT)
            for x, y in (
                (width, height - clip),
                (width - clip, height),
                (-width + clip, height),
                (-width, height - clip),
                (-width, -height + clip),
                (-width + clip, -height),
                (width - clip, -height),
                (width, -height + clip),
            )
        )

    count = 8
    faces = [tuple(reversed(range(count)))]
    for ring in range(len(rings) - 1):
        offset = ring * count
        for index in range(count):
            a = offset + index
            b = offset + (index + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range(len(vertices) - count, len(vertices))))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for ring in rings[:-1]:
        mesh.materials.append(ring[-1])
    mesh.materials.append(surface)
    for face in mesh.polygons[1:-1]:
        face.material_index = (face.index - 1) // count
    mesh.polygons[-1].material_index = len(rings) - 1
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)


def foil_material(low, high):
    material = finish("Embossed foil", low, 0.42, 0.49, clear=0.14)
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    shader = nodes.get("Principled BSDF")
    coordinates = nodes.new("ShaderNodeTexCoord")
    wave = nodes.new("ShaderNodeTexWave")
    wave.bands_direction = "DIAGONAL"
    wave.inputs["Scale"].default_value = 1.12
    links.new(coordinates.outputs["Object"], wave.inputs["Vector"])

    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.36
    bump.inputs["Distance"].default_value = 0.014
    links.new(wave.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])

    # 顔の輪郭が暗い色のカードでも読めるよう、肖像の中央に光を寄せる。
    distance = nodes.new("ShaderNodeVectorMath")
    distance.operation = "DISTANCE"
    distance.inputs[1].default_value = (0, 15 * UNIT, 5 * UNIT)
    links.new(coordinates.outputs["Object"], distance.inputs[0])
    falloff = nodes.new("ShaderNodeMath")
    falloff.operation = "MULTIPLY"
    falloff.inputs[1].default_value = 0.62
    links.new(distance.outputs["Value"], falloff.inputs[0])
    halo = nodes.new("ShaderNodeValToRGB")
    halo.color_ramp.interpolation = "EASE"
    halo.color_ramp.elements[0].position = 0.05
    halo.color_ramp.elements[0].color = rgb(high)
    halo.color_ramp.elements[1].position = 1
    halo.color_ramp.elements[1].color = rgb(low)
    links.new(falloff.outputs[0], halo.inputs[0])

    cuts = nodes.new("ShaderNodeValToRGB")
    cuts.color_ramp.elements[0].color = (0.68, 0.68, 0.68, 1)
    cuts.color_ramp.elements[0].position = 0.26
    cuts.color_ramp.elements[1].position = 0.64
    links.new(wave.outputs["Fac"], cuts.inputs[0])
    tint = nodes.new("ShaderNodeMixRGB")
    tint.blend_type = "MULTIPLY"
    tint.inputs[0].default_value = 1
    links.new(halo.outputs["Color"], tint.inputs[1])
    links.new(cuts.outputs["Color"], tint.inputs[2])
    links.new(tint.outputs[0], shader.inputs["Base Color"])
    links.new(tint.outputs[0], shader.inputs["Emission Color"])
    shader.inputs["Emission Strength"].default_value = 0.14
    return material


def card(colors, selected):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Collector studio")
    scene.world.color = (0.09, 0.095, 0.11)

    low, high = colors
    gasket = finish("Graphite gasket", "101017", 0.04, 0.63)
    chamfer = finish("Cut metal", "D89821" if selected else "373B45", 0.57, 0.34)
    rim = finish(
        "Satin frame", "FFCE3B" if selected else "555D6A", 0.43, 0.37, clear=0.12
    )
    lip = finish("Polished rim", "FFE780" if selected else "939CAB", 0.62, 0.31)
    joint = finish("Recess", "241A12" if selected else "14161D", 0.19, 0.50)
    reflection = finish("Tinted foil edge", low, 0.26, 0.41, high, 0.16)
    foil = foil_material(low, high)

    shell(
        "Card body",
        0,
        [
            (62.0, 48.0, 6.0, 0, gasket),
            (63.5, 49.5, 7.0, 1.2, gasket),
            (63.5, 49.5, 7.0, 2.0, chamfer),
            (62.8, 48.8, 6.7, 3.8, chamfer),
            (61.7, 47.7, 6.2, 5.25, lip),
            (60.8, 46.8, 5.7, 5.7, rim),
            (59.1, 45.1, 4.9, 5.7, chamfer),
            (57.9, 43.9, 4.5, 4.9, joint),
            (57.4, 43.4, 4.2, 4.2, joint),
        ],
        joint,
    )
    shell(
        "Foil insert",
        14,
        [
            (57.5, 29.3, 3.9, 4.1, reflection),
            (57.5, 29.3, 3.9, 4.7, reflection),
            (56.2, 28.5, 3.3, 5.05, reflection),
            (55.5, 28, 2.9, 5.1, foil),
        ],
        foil,
    )

    plaque = (
        finish("Gold nameplate", "FFBD25", 0.16, 0.44, "FFDE58", 0.09)
        if selected
        else finish("Graphite nameplate", "171A21", 0.13, 0.51, "2B2F38", 0.07)
    )
    seat = finish("Cut plaque rim", "B97513" if selected else "343944", 0.40, 0.36)
    shell(
        "Recessed nameplate",
        -29.1,
        [
            (57.7, 16.7, 4.2, 4.1, joint),
            (57.7, 16.7, 4.2, 5.0, seat),
            (56.8, 16, 3.7, 5.45, seat),
            (56.2, 15.4, 3.3, 5.25, plaque),
            (55.4, 14.6, 2.9, 4.8, plaque),
        ],
        plaque,
    )

    studio(scene, False)
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = WIDTH * UNIT
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--scale", type=int, default=4)
    parser.add_argument("--samples", type=int, default=384)
    parser.add_argument("--output", type=Path, default=FRAMES / "Collectors.png")
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    args.output.parent.mkdir(parents=True, exist_ok=True)
    frames = FRAMES / f"{args.scale}x"
    frames.mkdir(parents=True, exist_ok=True)
    width, height = WIDTH * args.scale, HEIGHT * args.scale
    columns, rows = 4, 5
    atlas = np.zeros((height * rows, width * columns, 4), np.float32)
    for selected in (False, True):
        for model, colors in enumerate(FOILS):
            index = model + (len(FOILS) if selected else 0)
            path = frames / f"Card-{index:02d}.png"
            render(card(colors, selected), width, height, args.samples, path)
            image = bpy.data.images.load(str(path))
            pixels = np.empty(height * width * 4, np.float32)
            image.pixels.foreach_get(pixels)
            bpy.data.images.remove(image)
            row, column = divmod(index, columns)
            y, x = (rows - row - 1) * height, column * width
            atlas[y : y + height, x : x + width] = pixels.reshape(height, width, 4)

    image = bpy.data.images.new(
        "Collectors", width=columns * width, height=rows * height, alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
