"""対戦ログの金属プレートを A、B、未選択の順で透過アトラスに焼く。"""

import argparse
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from render_chassis import finish, light, shell

CARD_WIDTH = 307
CARD_HEIGHT = 96
PIXELS_PER_UNIT = 48
COLORS = (
    ("FF9330", "FFD18B"),
    ("5EEAD2", "A3F5EA"),
    ("343F4C", "687D8D"),
)


def outline(*points):
    return tuple(
        (
            (x - CARD_WIDTH / 2) / PIXELS_PER_UNIT,
            (CARD_HEIGHT / 2 - y) / PIXELS_PER_UNIT,
        )
        for x, y in reversed(points)
    )


def photograph(color, glint):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    bpy.ops.object.camera_add(location=(0, 0, 10))
    camera = bpy.context.object
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = CARD_WIDTH / PIXELS_PER_UNIT
    scene.camera = camera
    scene.world = bpy.data.worlds.new("スタジオ")
    scene.world.color = (0.18, 0.19, 0.21)

    casting = finish("黒染めしたチタン", "242F3C", 0.43, 0.72)
    enamel = finish("焼き付け塗装", color, 0.36, 0.16, 0.21)
    reflection = finish("研磨した細い稜線", glint, 0.32, 0.27, 0.25)
    face = finish("ヘアラインの黒鉛", "182331", 0.55, 0.42, 0.02)
    tree = face.node_tree
    coords = tree.nodes.new("ShaderNodeTexCoord")
    stretch = tree.nodes.new("ShaderNodeVectorMath")
    stretch.operation = "MULTIPLY"
    stretch.inputs[1].default_value = (7, 250, 1)
    grain = tree.nodes.new("ShaderNodeTexNoise")
    grain.inputs["Scale"].default_value = 1
    grain.inputs["Detail"].default_value = 1
    bump = tree.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.17
    bump.inputs["Distance"].default_value = 0.00032
    tree.links.new(coords.outputs["Generated"], stretch.inputs[0])
    tree.links.new(stretch.outputs["Vector"], grain.inputs["Vector"])
    tree.links.new(grain.outputs["Fac"], bump.inputs["Height"])
    tree.links.new(
        bump.outputs["Normal"], tree.nodes["Principled BSDF"].inputs["Normal"]
    )

    contour = outline(
        (8, 1),
        (295, 1),
        (306, 9),
        (306, 87),
        (298, 95),
        (8, 95),
        (1, 89),
        (1, 8),
    )
    shell(
        "薄板の折り返しと色付きの外周",
        contour,
        0.075,
        (
            (0.012, 0, 0),
            (0, 0.025, 0),
            (0.010, 0.061, 1),
            (0.030, 0.084, 1),
            (0.056, 0.092, 2),
            (0.068, 0.089, 1),
            (0.088, 0.072, 0),
            (0.105, 0.058, 0),
            (0.107, 0.024, 0),
        ),
        (casting, enamel, reflection),
    )

    panel = shell(
        "文字が載る天板",
        contour,
        0.075,
        (
            (0.107, 0.027, 0),
            (0.100, 0.058, 0),
            (0.119, 0.073, 0),
        ),
        (face,),
    )

    rim = outline(
        (14, 43), (46, 43), (52, 49), (52, 81), (46, 87), (14, 87), (8, 81), (8, 49)
    )
    cutter = shell(
        "顔のくぼみの切削範囲",
        rim,
        0.060,
        (
            (0, 0.039, 0),
            (0, 0.17, 0),
        ),
        (face,),
    )
    pocket = panel.modifiers.new("顔の切削", "BOOLEAN")
    pocket.operation = "DIFFERENCE"
    pocket.object = cutter
    cutter.hide_render = True

    seal = finish("窓を押さえる黒い金属", "394955", 0.40, 0.6)
    backing = finish("窓の底", "101923", 0.64, 0.10)
    shell(
        "顔の凹型の受け座",
        rim,
        0.060,
        (
            (0.005, 0.052, 0),
            (0.013, 0.076, 0),
            (0.027, 0.077, 0),
            (0.042, 0.060, 0),
            (0.0625, 0.043, 1),
        ),
        (seal, backing),
    )

    latch = outline((295, 3), (303, 9), (303, 15), (301, 16), (301, 10), (294, 5))
    shell(
        "隅の押さえ金",
        latch,
        0.012,
        (
            (0, 0.087, 0),
            (0.009, 0.104, 0),
        ),
        (casting,),
    )

    light(
        "天井の細長い反射",
        (-0.8, 1.95, 3.65),
        (0, 0.8, 0),
        200,
        7,
        0.8,
        (1, 0.97, 0.92),
    )
    light("文字面の光", (0.4, -0.8, 5.8), (0, 0, 0), 105, 7, 4, (0.83, 0.9, 1))
    light("端面の光", (4.1, -0.65, 2.5), (1, 0, 0), 53, 1.2, 2.6, (0.72, 0.88, 1))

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
    parser.add_argument("--width", type=int, default=1228)
    parser.add_argument("--samples", type=int, default=256)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])

    width = args.width
    height = round(width * CARD_HEIGHT / CARD_WIDTH)
    output = args.output.resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    atlas = np.empty((len(COLORS), width * height * 4), dtype=np.float32)
    with tempfile.TemporaryDirectory(dir=output.parent) as folder:
        for row, (color, glint) in enumerate(COLORS):
            scene = photograph(color, glint)
            scene.cycles.samples = args.samples
            scene.render.resolution_x = width
            scene.render.resolution_y = height
            scene.render.resolution_percentage = 100
            scene.render.filepath = str(Path(folder) / f"{row}.png")
            bpy.ops.render.render(write_still=True)
            image = bpy.data.images.load(scene.render.filepath)
            # Blender のピクセル配列は画像の下段から始まる。
            image.pixels.foreach_get(atlas[-1 - row])

    image = bpy.data.images.new(
        "Records", width=width, height=len(COLORS) * height, alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(output)
    image.file_format = "PNG"
    image.save()


if __name__ == "__main__":
    main()
