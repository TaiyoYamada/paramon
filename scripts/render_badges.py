"""既存のホーム用アイコンと同じ順で、透過 PNG のアトラスを作る。

Blender -b --python-exit-code 1 --python scripts/render_badges.py -- --size 768 --samples 96
"""

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import generate_actors as actor

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/ArtDirection/Badges"


def set_finish(material, *, sheen=0, coat=0):
    surface = material.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Sheen Weight"].default_value = sheen
    surface.inputs["Coat Weight"].default_value = coat
    surface.inputs["Coat Roughness"].default_value = 0.25
    return surface


def fabric(name, color, roughness):
    actor.PALETTE[name] = (color, 0, roughness, 0)
    material = actor.material(name)
    surface = set_finish(material, sheen=0.44)
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    coordinates = nodes.new("ShaderNodeTexCoord")
    grain = nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = 180
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.22
    bump.inputs["Distance"].default_value = 0.004
    links.new(coordinates.outputs["Object"], grain.inputs["Vector"])
    links.new(grain.outputs["Fac"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], surface.inputs["Normal"])
    return material


def outfit():
    textile = fabric("jacket textile", "363943", 0.74)
    binding = fabric("rib knit", "15181F", 0.82)
    jersey = fabric("orange jersey", "FF6711", 0.65)
    actor.PALETTE["zipper metal"] = ("CFD3C7", 0.36, 0.32, 0)
    actor.hero()
    bpy.context.view_layer.update()
    for group, material, obj in actor.parts:
        if not group.startswith("Wear21"):
            obj.hide_render = True
            continue
        cloth = {"carbon": textile, "black": binding, "orange": jersey}.get(material)
        if group in {"Wear21Left", "Wear21Right"}:
            side = -1 if group.endswith("Left") else 1
            center = actor.blender((0.315 * side, 1.21, 0.015))
            obj.matrix_world = (
                Matrix.Translation(
                    center + actor.blender((-0.015 * side, 0.085, 0.023))
                )
                @ Matrix.Rotation(math.radians(27 * side), 4, "Y")
                @ Matrix.Diagonal((1.1, 1.1, 1.43, 1.0))
                @ Matrix.Translation(-center)
                @ obj.matrix_world
            )
            if material == "carbon":
                cloth = jersey
        if obj.name.startswith("Jacket zipper track"):
            cloth = actor.material("zipper metal")
            obj.location.y -= 0.004
            obj.scale.x *= 1.65
        if cloth is not None:
            obj.data.materials[0] = cloth
    return (0.22, 1.62, 4.5), (0, 1.25, 0), 1.01


def chart():
    actor.PALETTE.update(
        {
            "graph low": ("168F7D", 0.14, 0.42, 0),
            "graph middle": ("3DBFA1", 0.10, 0.38, 0),
            "graph high": ("65DBB8", 0.08, 0.33, 0),
            "arrow enamel": ("FF8114", 0.09, 0.34, 0),
        }
    )
    for name in ("graph low", "graph middle", "graph high", "arrow enamel"):
        set_finish(actor.material(name), coat=0.23)
    for x, height, paint in zip(
        (-0.56, 0, 0.56),
        (0.37, 0.67, 0.99),
        ("graph low", "graph middle", "graph high"),
    ):
        actor.round_box(
            "Extruded bar",
            "",
            paint,
            (x, height / 2 - 0.64, -0.015),
            (0.46, height, 0.43),
            0.079,
        )
    arrow = actor.panel(
        "Rising arrow",
        "",
        "arrow enamel",
        [
            (-0.78, -0.19, 0.24),
            (-0.46, -0.08, 0.24),
            (-0.10, 0.11, 0.24),
            (0.23, 0.38, 0.24),
            (0.40, 0.58, 0.24),
            (0.23, 0.60, 0.24),
            (0.67, 0.77, 0.24),
            (0.67, 0.31, 0.24),
            (0.55, 0.46, 0.24),
            (0.31, 0.22, 0.24),
            (-0.04, -0.01, 0.24),
            (-0.43, -0.18, 0.24),
            (-0.76, -0.28, 0.24),
        ],
        0.12,
        0.027,
    )
    arrow.location.z += 0.16
    return (-0.60, 0.60, 4.5), (0, 0.075, 0.01), 1.87


def sliders():
    actor.PALETTE.update(
        {
            "track bezel": ("566068", 0.27, 0.39, 0),
            "track inset": ("232A30", 0.16, 0.60, 0),
            "vermilion": ("F64217", 0.13, 0.40, 0),
            "tangerine": ("FF8406", 0.13, 0.40, 0),
            "saffron": ("FFD219", 0.13, 0.40, 0),
        }
    )
    for paint in ("vermilion", "tangerine", "saffron"):
        set_finish(actor.material(paint), coat=0.21)
    for y, x, paint in zip(
        (0.46, 0, -0.46),
        (-0.35, 0.34, -0.12),
        ("vermilion", "tangerine", "saffron"),
    ):
        actor.round_box(
            "Track rim", "", "track bezel", (0, y, -0.06), (1.55, 0.33, 0.19), 0.094
        )
        actor.round_box(
            "Recess", "", "track inset", (0, y, 0.026), (1.37, 0.15, 0.06), 0.029
        )
        actor.round_box(
            "Knob gasket", "", "black", (x, y, 0.083), (0.42, 0.34, 0.09), 0.044
        )
        actor.round_box(
            "Enamel knob", "", paint, (x, y, 0.15), (0.39, 0.36, 0.14), 0.067
        )
        for groove in (-0.08, 0, 0.08):
            actor.round_box(
                "Grip insert",
                "",
                "carbon",
                (x + groove, y, 0.219),
                (0.028, 0.17, 0.012),
                0.006,
            )
    return (-0.55, 0.66, 4.5), (0, 0, 0), 1.79


def players():
    actor.PALETTE.update(
        {
            "warm enamel": ("FF510C", 0.16, 0.35, 0),
            "warm ceramic": ("FFE8D4", 0.16, 0.35, 0),
            "mint ceramic": ("D6F3E7", 0.16, 0.35, 0),
            "mint enamel": ("23C68C", 0.18, 0.35, 0),
            "mint iris": ("88FFD9", 0.04, 0.31, 1.3),
        }
    )
    set_finish(actor.material("black"), coat=0.24)
    actor.hero()
    bpy.context.view_layer.update()
    for group, material, obj in actor.parts:
        is_head = group in {
            "Head",
            "LeftEar",
            "RightEar",
            "LeftEye",
            "RightEye",
            "Wear01",
        }
        if not is_head or obj.name == "Cap badge":
            obj.hide_render = True
            continue
        original = obj.matrix_world.copy()
        for side, x, y, depth, pitch in [
            (-1, -0.292, -0.066, 0.13, -7),
            (1, 0.276, 0.057, -0.07, 10),
        ]:
            if side < 0:
                head_part = obj
                colors = {"porcelain": "warm ceramic", "orange": "warm enamel"}
            else:
                head_part = obj.copy()
                head_part.data = obj.data.copy()
                bpy.context.collection.objects.link(head_part)
                colors = {
                    "porcelain": "mint ceramic",
                    "orange": "mint enamel",
                    "amber": "mint iris",
                }
            if material in colors:
                head_part.data.materials[0] = actor.material(colors[material])
            head_part.matrix_world = (
                Matrix.Translation(actor.blender((x, y, depth)))
                @ Matrix.Rotation(math.radians(12 * side), 4, "Z")
                @ Matrix.Rotation(math.radians(pitch), 4, "Y")
                @ Matrix.Translation(Vector((0, 0, -1.84)))
                @ original
            )
    return (0.0, 0.36, 4.5), (0, 0.028, 0.04), 1.31


def render(build, path, size, samples):
    actor.clear()
    camera_at, target_at, width = build()
    bpy.context.view_layer.update()
    target = actor.blender(target_at)
    for at, power, diameter, color in (
        ((-2.7, 3.7, 3.6), 510, 3.4, (1.0, 0.83, 0.68)),
        ((2.8, 1.7, 3.5), 220, 3.2, (0.74, 0.87, 1.0)),
        ((0.5, 3.0, -2.7), 420, 2.9, (1.0, 0.90, 0.74)),
    ):
        bpy.ops.object.light_add(type="AREA", location=target + actor.blender(at))
        light = bpy.context.object
        light.rotation_euler = (
            (target - light.location).to_track_quat("-Z", "Y").to_euler()
        )
        light.data.shape = "DISK"
        light.data.size = diameter
        light.data.energy = power
        light.data.color = color
    bpy.ops.object.camera_add(location=actor.blender(camera_at))
    camera = bpy.context.object
    camera.rotation_euler = (
        (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = width
    scene = bpy.context.scene
    scene.camera = camera
    background = scene.world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (0.39, 0.44, 0.52, 1)
    background.inputs["Strength"].default_value = 0.38
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--size", type=int, default=256)
    parser.add_argument("--samples", type=int, default=24)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    if min(args.size, args.samples) < 1:
        parser.error("サイズとサンプル数は 1 以上を指定してください。")
    OUTPUT.mkdir(parents=True, exist_ok=True)
    size = args.size
    pixels = np.zeros((size * 2, size * 2, 4), dtype=np.float32)
    for build, row, column in [
        (outfit, 1, 0),
        (chart, 1, 1),
        (sliders, 0, 0),
        (players, 0, 1),
    ]:
        path = OUTPUT / f"{build.__name__}.png"
        render(build, path, size, args.samples)
        tile = bpy.data.images.load(str(path))
        values = np.empty(size * size * 4, dtype=np.float32)
        tile.pixels.foreach_get(values)
        pixels[row * size : (row + 1) * size, column * size : (column + 1) * size] = (
            values.reshape(size, size, 4)
        )
        bpy.data.images.remove(tile)
    atlas = bpy.data.images.new("Badges", width=size * 2, height=size * 2, alpha=True)
    atlas.pixels.foreach_set(pixels.ravel())
    atlas.file_format = "PNG"
    atlas.filepath_raw = str(OUTPUT / "Badges.png")
    atlas.save()


if __name__ == "__main__":
    main()
