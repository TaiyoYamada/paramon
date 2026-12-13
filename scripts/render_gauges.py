"""対戦とリプレイの計器を、上段オレンジ・下段ミントの透過画像に焼く。"""

import argparse
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_chassis import finish, light, linear, shell
from render_keys import render

WIDTH = 450
HEIGHT = 144
UNIT = 0.013
PALETTES = (
    (False, "AB5735", "BF7047", "422824"),
    (True, "2A786D", "4E9487", "1B3634"),
)


def outline(points, mirrored):
    contour = [
        ((WIDTH / 2 - x if mirrored else x - WIDTH / 2) * UNIT, (HEIGHT / 2 - y) * UNIT)
        for x, y in points
    ]
    return contour if mirrored else contour[::-1]


def part(name, points, radius, sections, materials, mirrored):
    return shell(
        name,
        outline(points, mirrored),
        radius * UNIT,
        [
            (inset * UNIT, height * UNIT, material)
            for inset, height, material in sections
        ],
        materials,
    )


def gauge(palette):
    mirrored, team, bright, tint = palette
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene

    rubber = finish("防振ゴム", "151C27", 0.78)
    cast = finish("チタン鋳物", "353E4B", 0.39, 0.65, 0.08)
    steel = finish("研削したチタンの稜線", "728795", 0.30, 0.73, 0.10, 0.27)
    ceramic = finish("半艶の焼付塗装", team, 0.34, 0.28, 0.22)
    enamel = finish("面取りに見える識別色", bright, 0.31, 0.32, 0.15)
    portrait = finish("肖像窓の裏面塗装", tint, 0.56, 0.10, 0.11)
    rail = finish("HP表示の遮光溝", "101823", 0.57, 0.22)
    glass = finish("反射を抑えた煙色の風防", "222E3B", 0.49, 0.15, 0.08)
    nodes = glass.node_tree.nodes
    links = glass.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")
    axis = nodes.new("ShaderNodeSeparateXYZ")
    shear = nodes.new("ShaderNodeMath")
    shear.operation = "MULTIPLY_ADD"
    shear.inputs[1].default_value = -0.13 if mirrored else 0.13
    gradient = nodes.new("ShaderNodeValToRGB")
    gradient.color_ramp.interpolation = "B_SPLINE"
    gradient.color_ramp.elements[0].color = linear("121B28")
    gradient.color_ramp.elements[1].color = linear("30353B")
    gradient.color_ramp.elements.new(0.50).color = linear("202C38")
    links.new(coords.outputs["Generated"], axis.inputs[0])
    links.new(axis.outputs["X"], shear.inputs[0])
    links.new(axis.outputs["Y"], shear.inputs[2])
    links.new(shear.outputs[0], gradient.inputs["Fac"])
    links.new(gradient.outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])

    # 肖像側の張り出しと表示側の薄い先端を、ひとつの鋳物でつなぐ。
    housing = [
        (23, 1.5),
        (94, 1.5),
        (116, 5),
        (425, 5),
        (447, 22),
        (448.5, 88),
        (440, 117),
        (428, 141),
        (115, 141),
        (97, 142.5),
        (20, 142.5),
        (4, 129),
        (1.5, 104),
        (1.5, 25),
        (6, 14),
    ]
    part(
        "底の防振層",
        housing,
        10,
        [
            (1.6, 0, 0),
            (0, 1.9, 0),
            (0, 3.9, 0),
            (1.2, 5.4, 0),
        ],
        [rubber],
        mirrored,
    )
    part(
        "風防を受けるチタンの筐体",
        housing,
        10,
        [
            (2.5, 3.8, 0),
            (0.9, 5.6, 0),
            (1.2, 8.0, 0),
            (2.4, 10.1, 0),
            (3.0, 11.1, 1),
            (4.0, 11.8, 1),
            (5.7, 11.6, 0),
            (6.5, 10.2, 0),
            (7.4, 8.9, 2),
            (8.0, 8.6, 2),
        ],
        [cast, steel, rubber],
        mirrored,
    )

    screen = [
        (113, 10.5),
        (425, 10.5),
        (442, 21),
        (443, 96),
        (429, 133),
        (420, 138.5),
        (114, 138.5),
        (105, 130),
        (105, 21),
    ]
    part(
        "奥まった煙色の風防",
        screen,
        9,
        [
            (1.0, 8.4, 0),
            (0, 9.0, 0),
            (0.7, 9.9, 1),
            (2.4, 10.6, 1),
        ],
        [rubber, glass],
        mirrored,
    )

    portrait_frame = [
        (25, 6),
        (83, 6),
        (103, 15),
        (106, 37),
        (104, 111),
        (96, 126),
        (83, 138),
        (23, 138),
        (7, 123),
        (7, 32),
        (12, 19),
    ]
    part(
        "肖像窓を固定する塗装済みの座金",
        portrait_frame,
        6.5,
        [
            (1.3, 8.4, 0),
            (0, 10.1, 0),
            (1.1, 12.5, 1),
            (2.4, 14.2, 1),
            (3.7, 14.6, 1),
            (5.1, 14.3, 1),
            (5.8, 13.7, 2),
            (6.3, 12.6, 0),
            (7.6, 10.0, 3),
        ],
        [cast, ceramic, enamel, portrait],
        mirrored,
    )

    # 窓の上肩にかぶせ、筐体との合わせ目を押さえる。
    keeper = [(81, 4.2), (94, 4.2), (111, 10.2), (109, 17.8), (102, 19.5), (95, 12.7)]
    part(
        "肖像窓の上肩を留めるチタン金具",
        keeper,
        3,
        [
            (0.5, 12.3, 0),
            (0, 13.8, 0),
            (0.6, 15.7, 0),
            (1.4, 16.6, 1),
            (2.1, 16.7, 0),
        ],
        [cast, steel],
        mirrored,
    )

    # Unityの321×14の帯と一致させ、わずかに外に金属の溝を残す。
    health = [
        (116, 46),
        (430, 46),
        (436, 50),
        (436, 62),
        (431, 66),
        (116, 66),
        (109, 62),
        (109, 50),
    ]
    part(
        "HP表示を収める遮光溝",
        health,
        4.5,
        [
            (0.9, 10.2, 0),
            (0.0, 10.8, 0),
            (1.2, 12.1, 1),
            (2.2, 12.1, 1),
            (2.9, 10.9, 0),
            (4.0, 10.85, 2),
        ],
        [rubber, cast, rail],
        mirrored,
    )

    scene.world = bpy.data.worlds.new("舞台からの環境光")
    ambient = scene.world.node_tree.nodes["Background"]
    ambient.inputs["Color"].default_value = (0.44, 0.50, 0.58, 1)
    ambient.inputs["Strength"].default_value = 0.34
    light("天井の白い反射", (0, 1.7, 5.5), (0, 0, 0), 164, 7.4, 2.5, (1, 0.94, 0.85))
    light("上辺をなぞる窓", (0, 4.8, 1.6), (0, 0, 0), 179, 7.3, 0.48, (1, 0.92, 0.84))
    light("舞台床からの反射", (0, -4.7, 1.9), (0, 0, 0), 68, 7.2, 1.6, (0.71, 0.86, 1))
    light(
        "左端の縁に映る天井灯",
        (-4.8, 0.3, 2.9),
        (-2.6, 0, 0),
        61,
        1.9,
        2.7,
        (0.79, 0.90, 1),
    )
    light(
        "右端の縁に映る天井灯",
        (4.8, 0.3, 2.9),
        (2.6, 0, 0),
        61,
        1.9,
        2.7,
        (0.79, 0.90, 1),
    )
    camera_data = bpy.data.cameras.new("表示位置を合わせる正射影カメラ")
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = WIDTH * UNIT
    camera = bpy.data.objects.new(camera_data.name, camera_data)
    bpy.context.collection.objects.link(camera)
    camera.location = (0, 0, 10)
    scene.camera = camera
    return scene


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--samples", type=int, default=256)
    parser.add_argument("--scale", type=int, default=4)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    output = args.output.resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    width, height = WIDTH * args.scale, HEIGHT * args.scale
    atlas = np.empty((2 * height, width, 4), dtype=np.float32)
    with TemporaryDirectory(dir=output.parent) as folder:
        for row, palette in enumerate(PALETTES):
            path = Path(folder) / f"{row}.png"
            render(gauge(palette), width, height, args.samples, path)
            image = bpy.data.images.load(str(path))
            pixels = np.empty(width * height * 4, dtype=np.float32)
            image.pixels.foreach_get(pixels)
            bottom = (1 - row) * height
            atlas[bottom : bottom + height] = pixels.reshape(height, width, 4)

        path = Path(folder) / "Gauges.png"
        image = bpy.data.images.new(
            "Gauges", width=width, height=2 * height, alpha=True
        )
        image.pixels.foreach_set(atlas.ravel())
        image.filepath_raw = str(path)
        image.file_format = "PNG"
        image.save()
        path.replace(output)


if __name__ == "__main__":
    main()
