"""対戦用のヘルメットと作戦用の操作盤を、横並びの透過画像にする。"""

import argparse
import importlib
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
actor = importlib.import_module("generate_actors")
throttle = importlib.import_module("render_throttle")

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/Noon/charm69/Companions.png"


def lamp(name, location, target, power, width, height, color):
    light = bpy.data.lights.new(name, "AREA")
    light.shape = "RECTANGLE"
    light.size = width
    light.size_y = height
    light.energy = power
    light.color = color
    obj = bpy.data.objects.new(name, light)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (
        (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()
    )


def studio(camera_position, target, scale, lamps):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("格納庫の環境光")
    world = scene.world.node_tree.nodes["Background"]
    world.inputs["Color"].default_value = (0.52, 0.61, 0.71, 1)
    world.inputs["Strength"].default_value = 0.27
    for setup in lamps:
        lamp(*setup)
    camera = bpy.data.cameras.new("商品撮影用カメラ")
    camera.type = "ORTHO"
    camera.ortho_scale = scale
    scene.camera = bpy.data.objects.new(camera.name, camera)
    bpy.context.collection.objects.link(scene.camera)
    scene.camera.location = camera_position
    scene.camera.rotation_euler = (
        (Vector(target) - scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    return scene


def glare(scene):
    tree = bpy.data.node_groups.new(
        "バイザーににじむセンサーの光", "CompositorNodeTree"
    )
    scene.compositing_node_group = tree
    tree.interface.new_socket(
        name="Image", in_out="OUTPUT", socket_type="NodeSocketColor"
    )
    source = tree.nodes.new("CompositorNodeRLayers")
    bloom = tree.nodes.new("CompositorNodeGlare")
    bloom.inputs["Type"].default_value = "Fog Glow"
    bloom.inputs["Quality"].default_value = "High"
    bloom.inputs["Threshold"].default_value = 1.0
    bloom.inputs["Size"].default_value = 0.28
    bloom.inputs["Strength"].default_value = 0.43
    output = tree.nodes.new("NodeGroupOutput")
    tree.links.new(source.outputs["Image"], bloom.inputs["Image"])
    tree.links.new(bloom.outputs["Image"], output.inputs["Image"])


def helmets():
    scene = studio(
        (-0.062, -3.5, 0.42),
        (-0.062, 0, 0),
        1.012,
        (
            (
                "乳白の天井照明",
                (-0.80, -0.95, 1.05),
                (-0.13, 0, 0),
                48,
                0.92,
                0.51,
                (1, 0.91, 0.82),
            ),
            (
                "暖かい縁の反射",
                (-0.93, 0.42, 0.31),
                (-0.20, 0, 0),
                23,
                0.18,
                0.88,
                (1, 0.53, 0.29),
            ),
            (
                "ミントの縁の反射",
                (0.79, 0.69, 0.98),
                (0.22, 0, 0.12),
                66,
                0.78,
                0.20,
                (0.52, 1, 0.86),
            ),
            (
                "バイザーに映る側面灯",
                (1.02, -0.70, 0.42),
                (0.16, 0, 0),
                20,
                0.23,
                0.84,
                (0.71, 0.84, 1),
            ),
            (
                "顎を照らす反射板",
                (0.12, -1.11, -0.58),
                (0, 0, -0.08),
                8,
                1.27,
                0.42,
                (1, 0.88, 0.74),
            ),
        ),
    )
    glare(scene)
    ceramic = throttle.finish("白磁の装甲", "DEDCD0", 0.23, 0.14, 0.34)
    enamel = throttle.finish("朱色のエナメル", "F56627", 0.25, 0.30, 0.42)
    titanium = throttle.finish("切削チタン", "959DA3", 0.28, 0.77, brushed=True)
    smoked = throttle.finish("積層スモークレンズ", "091017", 0.19, 0.20, 0.43)
    amber = throttle.finish("琥珀色の光学部品", "F9A12C", 0.24, 0.10, 0.22)
    throttle.glow(amber, "FF9A28", 1.78)
    dark = throttle.finish("青墨の装甲", "293F48", 0.28, 0.37, 0.40)
    cool_white = throttle.finish("冷白色の装甲縁", "C7D9D5", 0.25, 0.21, 0.35)
    jade = throttle.finish("翡翠色のエナメル", "38C9A2", 0.26, 0.31, 0.42)
    mint = throttle.finish("薄荷色の光学部品", "66F5BD", 0.22, 0.08, 0.22)
    throttle.glow(mint, "6DFDC2", 1.32)

    pivot = Vector((0, 0, 1.80))
    for rear, position, scale, roll in (
        (True, (0.164, 0.160, 0.081), 0.99, -6),
        (False, (-0.174, -0.132, -0.106), 1.09, 4),
    ):
        actor.parts.clear()
        actor.helmet()
        bpy.context.view_layer.update()
        transform = (
            Matrix.Translation(position)
            @ Matrix.Rotation(math.radians(15), 4, "Z")
            @ Matrix.Rotation(math.radians(roll), 4, "Y")
            @ Matrix.Scale(scale, 4)
            @ Matrix.Translation(-pivot)
        )
        paints = {
            "porcelain": cool_white if rear else ceramic,
            "orange": jade if rear else enamel,
            "aluminum": titanium,
            "visor": smoked,
            "amber": mint if rear else amber,
        }
        for group, mat, obj in actor.parts:
            if rear and obj.name == "Molded ceramic helmet":
                obj.data.materials[0] = dark
            elif mat in paints:
                obj.data.materials[0] = paints[mat]
            if group.endswith("Eye"):
                # 縮小しても瞳が消えないよう、元の曲面の上で縦幅を補う。
                points = obj.data.vertices
                for index in range(0, len(points), 3):
                    center = points[index + 1].co.z
                    for vertex in (points[index], points[index + 2]):
                        vertex.co.z = center + (vertex.co.z - center) * 1.27
                obj.data.update()
            obj.matrix_world = transform @ obj.matrix_world
    return scene


def controls():
    scene = studio(
        (0.725, -2.303, 3.845),
        (0.025, -0.083, 0.185),
        2.99,
        (
            (
                "操作面の大きな反射",
                (-1.58, -2.47, 4.17),
                (0, 0, 0),
                246,
                2.76,
                2.01,
                (1, 0.94, 0.83),
            ),
            (
                "チタンの斜光",
                (0.77, 2.29, 3.64),
                (0, 0, 0),
                322,
                2.33,
                0.57,
                (0.77, 0.91, 1),
            ),
            (
                "面取りに映る縦長の照明",
                (2.85, -1.15, 1.04),
                (0, 0, 0),
                126,
                0.69,
                2.53,
                (0.78, 0.90, 1),
            ),
            (
                "下枠を照らす反射板",
                (-2.47, -1.91, 0.49),
                (0, 0, 0),
                57,
                0.91,
                2.37,
                (1, 0.70, 0.44),
            ),
        ),
    )
    rubber = throttle.finish("防振ゴム", "141D24", 0.61)
    gunmetal = throttle.finish("鋳造した暗色チタン", "43535D", 0.29, 0.74)
    steel = throttle.finish("研磨した肩と摺動部", "89989D", 0.26, 0.77, brushed=True)
    ivory = throttle.finish("焼き付けた白磁", "DBDCCD", 0.29, 0.11, 0.28)
    recess = throttle.finish("摺動部の藍墨色", "283F47", 0.42, 0.45)
    amber = throttle.finish("指掛けの朱色エナメル", "F34B09", 0.27, 0.21, 0.34)
    pale = throttle.finish("信号用の黄白色エナメル", "EBA936", 0.26, 0.15, 0.31)
    jade = throttle.finish("薄荷色エナメル", "27BB91", 0.25, 0.19, 0.33)
    guide = throttle.finish("導光材", "A1DEC9", 0.31, 0.08)
    throttle.glow(guide, "8ADDB7", 0.38)

    contour = throttle.round_outline(
        (
            (-1.19, -0.91),
            (-0.92, -1.05),
            (0.84, -1.05),
            (1.16, -0.80),
            (1.17, 0.75),
            (0.99, 1.02),
            (-0.65, 1.02),
            (-1.19, 0.69),
        ),
        0.15,
    )
    throttle.shell(
        "板バネを包む防振台座",
        contour,
        (
            (0.83, 0.88, -0.02, -0.04, 0),
            (0.96, 0.99, -0.01, 0.01, 1),
            (1, 1, 0, 0.08, 0),
            (1, 1, 0, 0.18, 0),
            (0.977, 0.979, 0, 0.215, 2),
            (0.934, 0.956, 0, 0.238, 2),
        ),
        (gunmetal, rubber, steel),
    )
    deck = throttle.shell(
        "レールを掘った白磁の手前板",
        contour,
        (
            (0.935, 0.932, 0, 0.195, 0),
            (0.941, 0.939, 0, 0.28, 0),
            (0.919, 0.924, 0, 0.344, 1),
            (0.885, 0.895, 0, 0.357, 1),
        ),
        (gunmetal, ivory),
    )
    latch = throttle.round_outline(
        (
            (-0.49, -1.025),
            (0.43, -1.025),
            (0.52, -0.943),
            (0.39, -0.888),
            (-0.42, -0.888),
            (-0.54, -0.953),
        ),
        0.045,
    )
    throttle.shell(
        "整備で開けるエナメルの留め具",
        latch,
        (
            (0.81, 0.83, -0.185, 0.085, 0),
            (0.96, 0.97, -0.083, 0.093, 0),
            (1, 1, -0.055, 0.138, 1),
            (0.92, 0.95, -0.100, 0.163, 1),
        ),
        (gunmetal, amber),
    )
    grip_outline = throttle.round_outline(
        (
            (-0.23, -0.162),
            (0.20, -0.162),
            (0.27, -0.076),
            (0.242, 0.12),
            (0.15, 0.174),
            (-0.15, 0.174),
            (-0.25, 0.09),
        ),
        0.06,
    )
    for y, x, width, height, paint in (
        (0.54, -0.48, 0.88, 0.082, jade),
        (0.00, 0.30, 1.38, 0.182, amber),
        (-0.54, -0.13, 0.94, 0.097, pale),
    ):
        opening = throttle.oblong(
            "彫り込み用の型", 0, y, 0.18, 1.82, 0.329, 0.34, 0.139, rubber
        )
        pocket = deck.modifiers.new("レールの彫り込み", "BOOLEAN")
        pocket.object = opening
        opening.hide_render = True
        opening.hide_set(True)
        throttle.oblong(
            "くぼみの底の防振ゴム", 0, y, 0.222, 1.81, 0.305, 0.054, 0.129, rubber
        )
        throttle.oblong(
            "スライダーの摺動レール", 0, y, 0.269, 1.65, 0.213, 0.045, 0.094, recess
        )
        for lip_y in (y - 0.095, y + 0.095):
            throttle.oblong(
                "レールの金属縁", 0, lip_y, 0.305, 1.61, 0.027, 0.024, 0.010, steel
            )
        for detent_x in (-0.75, -0.50, -0.25, 0, 0.25, 0.50, 0.75):
            throttle.oblong(
                "位置を示す光の目盛り",
                detent_x,
                y,
                0.312,
                0.020,
                0.054,
                0.010,
                0.007,
                guide,
            )
        grip = throttle.shell(
            "角を払ったエナメルのレバー",
            grip_outline,
            (
                (width * 0.83, 0.72, 0, 0.282, 0),
                (width, 0.97, 0, 0.335, 0),
                (width, 1.00, 0, 0.377, 1),
                (width, 1.04, 0, 0.405, 2),
                (width * 0.94, 0.91, 0.012, 0.426 + height * 0.62, 2),
                (width * 0.78, 0.72, 0.027, 0.430 + height, 2),
            ),
            (rubber, steel, paint),
        )
        grip.location = (x, y, 0)
        for rib_x in (x - 0.095, x, x + 0.095):
            throttle.oblong(
                "指先を支える溝付きグリップ",
                rib_x,
                y + 0.025,
                0.429 + height,
                0.032,
                0.128,
                0.025,
                0.012,
                recess,
            )
    return scene


def render(scene, size, samples, path):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.adaptive_threshold = 0.008
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--size", type=int, default=1024)
    parser.add_argument("--samples", type=int, default=160)
    parser.add_argument("--output", type=Path, default=OUTPUT)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    if args.size < 1 or args.samples < 1:
        parser.error("--size と --samples は正の数を指定してください。")
    output = args.output.resolve()
    output.parent.mkdir(parents=True, exist_ok=True)

    atlas = np.empty((args.size, args.size * 2, 4), np.float32)
    with TemporaryDirectory(dir=output.parent) as directory:
        for index, build in enumerate((helmets, controls)):
            path = Path(directory) / f"{index}.png"
            render(build(), args.size, args.samples, path)
            layer = bpy.data.images.load(str(path))
            pixels = np.empty(args.size * args.size * 4, np.float32)
            layer.pixels.foreach_get(pixels)
            atlas[:, index * args.size : (index + 1) * args.size] = pixels.reshape(
                args.size, args.size, 4
            )
            bpy.data.images.remove(layer)

    result = bpy.data.images.new(
        "対戦相手と作戦盤", args.size * 2, args.size, alpha=True
    )
    result.pixels.foreach_set(atlas.ravel())
    result.filepath_raw = str(output)
    result.file_format = "PNG"
    result.save()


if __name__ == "__main__":
    main()
