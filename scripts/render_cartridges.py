"""相手を選ぶカード用の照明板と、顔をはめ込む金属枠を同じカメラで撮る。"""

import argparse
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from render_chassis import finish, light, shell

# 幅6.4、高さ4.0。上端の反射と下のつまみを含めて1枚。
OUTER = (
    (-3.08, -1.39),
    (-2.68, -1.86),
    (2.64, -1.86),
    (2.93, -1.71),
    (3.09, -1.50),
    (3.09, 1.50),
    (2.76, 1.86),
    (-2.77, 1.86),
    (-3.08, 1.65),
)
WINDOW = (
    (-2.86, -0.20),
    (-2.63, -0.38),
    (2.79, -0.38),
    (2.86, -0.31),
    (2.86, 1.29),
    (2.53, 1.64),
    (-2.68, 1.64),
    (-2.86, 1.48),
)


def photograph(layer):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    bpy.ops.object.camera_add(location=(0, 0, 10))
    camera = bpy.context.object
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 6.4
    scene.camera = camera
    scene.world = bpy.data.worlds.new("スタジオ")
    scene.world.color = (0.22, 0.23, 0.25)
    if layer == 0:
        diffuser = finish("すりガラス", "b3b3b3", 0.61, 0.15)
        shell(
            "顔を照らす反射板",
            WINDOW,
            0.22,
            ((-0.06, 0, 0), (-0.02, 0.2, 0)),
            (diffuser,),
        )
        light("背面の光", (0.25, -1.2, 2.1), (0.2, 0, 0), 128, 3.1, 1.8, (1, 1, 1))
        light("左", (-2.6, 1.55, 1.2), (-2.4, 1.55, 0), 20, 0.8, 1.6, (1, 1, 1))
        # 光源をまたいで走る断面。顔の輪郭の背後が最も明るくなる。
        metal = finish("蒸着層", "bcbcbc", 0.24, 0.36)
        for side, offset in ((-1, 0.09), (1, -0.30)):
            for i, width in enumerate((0.30, 0.085)):
                x = side * (2.01 + 0.52 * i) + offset
                contour = (
                    (x - 0.34, -0.27),
                    (x - 0.34 + width, -0.27),
                    (x + 0.24 + width, 1.53),
                    (x + 0.24, 1.53),
                )
                shell(
                    "偏光膜", contour, 0.04, ((0, 0.21, 0), (0.01, 0.22, 0)), (metal,)
                )
    else:
        selected = layer == 2
        rubber = finish("車体との接合部", "121824", 0.4)
        edge = finish(
            "ヘアラインの側面", "b86b1d" if selected else "536474", 0.33, 0.79
        )
        lip = finish(
            "アルマイトの縁", "ffd24c" if selected else "b2c1c6", 0.29, 0.58, 0.28
        )
        paint = finish("銘板", "ffb422" if selected else "101824", 0.5, 0.14, 0.04)
        if not selected:
            paint.node_tree.nodes["Principled BSDF"].inputs[
                "Specular IOR Level"
            ].default_value = 0.12
        shell(
            "差し込みケース",
            OUTER,
            0.26,
            (
                (0.10, 0, 0),
                (0, 0.05, 0),
                (0.02, 0.18, 1),
                (0.065, 0.245, 2),
                (0.10, 0.29, 2),
                (0.136, 0.31, 3),
                (0.15, 0.31, 3),
            ),
            (rubber, edge, lip, paint),
        )
        matte = bpy.data.materials.new("透過窓")
        tree = matte.node_tree
        tree.links.new(
            tree.nodes.new("ShaderNodeHoldout").outputs[0],
            tree.nodes["Material Output"].inputs["Surface"],
        )
        shell(
            "強化ガラスの押さえ",
            WINDOW,
            0.16,
            (
                (-0.035, 0.315, 0),
                (-0.020, 0.32, 1),
                (0.03, 0.32, 0),
                (0.065, 0.301, 0),
                (0.078, 0.316, 2),
            ),
            (rubber, edge, matte),
        )
        contour = ((-2.50, -1.80), (2.40, -1.80), (2.75, -1.57), (-2.70, -1.57))
        shell(
            "カード止め",
            contour,
            0.075,
            ((0, 0.33, 0), (0.025, 0.38, 1), (0.07, 0.39, 0)),
            (rubber, edge),
        )
        light("天井", (-1.5, 3.3, 5.5), (0, 0, 0.3), 420, 7, 1.9, (1, 0.98, 0.90))
        light("正面", (0, -0.5, 6), (0, 0, 0), 142, 8, 4, (1, 1, 1))
        light("縁", (4.9, 0.6, 2.9), (0, 0, 0), 108, 1.4, 4, (0.72, 0.91, 1))
        light("下", (0, -4.3, 1.5), (0, 0, 0), 81, 7, 1, (0.67, 0.81, 1))

    scene.render.engine = "CYCLES"
    scene.cycles.use_denoising = True
    scene.cycles.adaptive_threshold = 0.009
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    return scene


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--width", type=int, default=640)
    parser.add_argument("--samples", type=int, default=192)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    width, height = args.width, args.width * 5 // 8
    args.output.parent.mkdir(parents=True, exist_ok=True)
    atlas = np.empty((3, width * height * 4), dtype=np.float32)
    with tempfile.TemporaryDirectory(dir=args.output.parent) as folder:
        for layer in range(3):
            scene = photograph(layer)
            scene.cycles.samples = args.samples
            scene.render.resolution_x, scene.render.resolution_y = width, height
            scene.render.resolution_percentage = 100
            scene.render.filepath = str(Path(folder) / f"{layer}.png")
            bpy.ops.render.render(write_still=True)
            image = bpy.data.images.load(scene.render.filepath)
            image.pixels.foreach_get(atlas[layer])
    image = bpy.data.images.new(
        "Cartridges", width=width, height=3 * height, alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(args.output.resolve())
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
