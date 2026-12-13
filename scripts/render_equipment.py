"""成績の指標8点または設定の機材4点を2行の透過PNGに焼く。"""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_actions import assembly, casting, disc, enamel, rounded
from render_instruments import studio
from render_keys import render
from render_moves import frame_icon, glaze, orb, smooth_profile, sweep
from render_trophy import crest, trophy


def win_rate():
    trophy()
    objects = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    assembly(objects, angles=(0, -8, 0))


def remaining_hp():
    ruby = glaze(
        "赤い心臓の七宝", "A70C24", "FF5550", metal=0.20, rough=0.22, glow=0.15
    )
    steel = glaze("ハートの白金の縁", "526879", "EFF1E4", metal=0.62, rough=0.24)
    case = glaze("ハートの焼きチタン", "233147", "627986", metal=0.47)
    outline = [
        (0, -1.08),
        (0.44, -0.78),
        (0.78, -0.44),
        (1.02, -0.02),
        (1.04, 0.38),
        (0.88, 0.71),
        (0.56, 0.83),
        (0.25, 0.76),
        (0, 0.51),
        (-0.25, 0.76),
        (-0.56, 0.83),
        (-0.88, 0.71),
        (-1.04, 0.38),
        (-1.02, -0.02),
        (-0.78, -0.44),
        (-0.44, -0.78),
    ]
    frame = casting(
        "鍛造したハートの外殻",
        rounded(outline, 0.45),
        (
            (0.90, 0.18, 0, 0),
            (0.99, 0.09, 0, 0),
            (1, -0.05, 0, 1),
            (0.98, -0.13, 0, 1),
            (0.90, -0.19, 0, 1),
            (0.86, -0.12, 0, 0),
        ),
        (case, steel),
    )
    enamel_heart = crest(
        "外殻の内側で膨らむ七宝",
        [(x * 0.84, z * 0.84) for x, z in outline],
        (0, -0.145, 0),
        0,
        0.34,
        ruby,
    )
    assembly((frame, enamel_heart), angles=(3, -8, 2))


def elapsed_time():
    metal = glaze("計時器の削り出しの縁", "445766", "D9E6E6", metal=0.63, rough=0.24)
    face = glaze("深い藍の文字盤", "0D1C2C", "364D60", metal=0.18, rough=0.31)
    orange = glaze("計時器の橙色のつまみ", "B53A10", "F78C24", metal=0.21, glow=0.15)
    white = glaze("針の乳白色", "9EBDC2", "F8F8DB", rough=0.28, glow=0.32)
    objects = [
        disc(
            "段付きの銀色ベゼル",
            (
                (0.81, 0.22, 1),
                (0.96, 0.15, 0),
                (1.00, 0.06, 0),
                (1.00, -0.16, 0),
                (0.96, -0.25, 0),
                (0.86, -0.26, 0),
                (0.80, -0.21, 1),
                (0.76, -0.18, 1),
            ),
            (metal, face),
        ),
        sweep(
            "押し下げる橙色のつまみ",
            [
                (0, 0.05, 0.89, 0.15, 0.15),
                (0, 0.05, 1.02, 0.16, 0.15),
                (0, 0.05, 1.08, 0.31, 0.20),
                (0, 0.05, 1.24, 0.30, 0.19),
                (0, 0.05, 1.28, 0.25, 0.16),
            ],
            orange,
            sides=32,
        ),
        sweep(
            "先細りの白い針",
            [
                (-0.13, -0.28, -0.14, 0.06, 0.035),
                (0, -0.30, 0, 0.10, 0.060),
                (0.27, -0.29, 0.39, 0.075, 0.039),
                (0.36, -0.28, 0.54, 0.022, 0.020),
            ],
            white,
            sides=24,
        ),
        orb("文字盤の回転軸", (0, -0.33, 0), (0.12, 0.048, 0.12), orange),
    ]
    for angle in range(0, 360, 90):
        x, z = math.sin(math.radians(angle)), math.cos(math.radians(angle))
        objects.append(
            sweep(
                "四方の目盛り",
                [
                    (x * 0.62, -0.219, z * 0.62, 0.066, 0.02),
                    (x * 0.72, -0.219, z * 0.72, 0.062, 0.02),
                ],
                white,
                sides=16,
            )
        )
    assembly(objects, angles=(6, 8, -4))


def attack_count():
    orange = glaze(
        "打撃の朱色の琺瑯", "BC320B", "FF8C22", metal=0.25, rough=0.23, glow=0.14
    )
    gold = glaze("打撃の金の縁", "A95F23", "FDD885", metal=0.58, rough=0.24)
    bronze = glaze("打撃の側面", "5C291F", "A85032", metal=0.39)
    outline = [
        (-0.51, -0.84),
        (-0.36, -0.38),
        (-0.26, 0.10),
        (-0.19, 0.55),
        (-0.08, 0.87),
        (0.09, 1.01),
        (0.32, 1.13),
        (0.44, 0.77),
        (0.42, 0.46),
        (0.24, 0.06),
        (-0.02, -0.37),
    ]
    for x, z, size, slope in (
        (-0.70, 0.24, 0.69, 26),
        (-0.01, 0.02, 1.06, 21),
        (0.68, -0.16, 0.77, 16),
    ):
        mark = casting(
            "打撃を刻む三日月形の稜線",
            rounded(outline, 0.23),
            (
                (0.93, 0.13, 0, 0),
                (1, 0.055, 0.10, 0),
                (1, -0.02, 0.12, 1),
                (0.96, -0.09, 0.18, 1),
                (0.86, -0.14, 0.21, 2),
            ),
            (bronze, gold, orange),
            tip=(0.015, -0.26, 0.17),
        )
        assembly((mark,), position=(x, 0, z), angles=(5, slope, -4), scale=size)


def hit_rate():
    case = glaze("照準器の濃い朱色の外輪", "8B1720", "E7462E", metal=0.31, rough=0.22)
    rim = glaze("照準器の白い金属", "697D89", "E9EFDF", metal=0.47, rough=0.25)
    inset = glaze("照準器の黒いガラス", "152230", "425871", metal=0.22, rough=0.22)
    center = glaze("照準器の赤い焦点", "AA122A", "FF6549", metal=0.17, glow=0.45)
    objects = [
        disc(
            "照準器の二重の環",
            (
                (0.92, 0.16, 0),
                (1.04, 0.08, 0),
                (1.08, -0.13, 0),
                (1.01, -0.25, 1),
                (0.82, -0.27, 1),
                (0.76, -0.20, 0),
                (0.70, -0.16, 2),
            ),
            (case, rim, inset),
        )
    ]
    for angle in (0, 90, 180, 270):
        tongue = enamel(
            "照準器を支える白い爪",
            [
                (-0.14, 0.43),
                (0.14, 0.43),
                (0.16, 1.18),
                (0.08, 1.29),
                (-0.08, 1.29),
                (-0.16, 1.18),
            ],
            rim,
            rim,
            case,
        )
        assembly((tongue,), position=(0, -0.17, 0), angles=(0, angle, 0))
        objects.append(tongue)
    objects.append(orb("照準が重なる点", (0, -0.25, 0), (0.25, 0.12, 0.25), center))
    assembly(objects, angles=(0, -8, 2))


def evade_rate():
    aqua = glaze(
        "回り込む青緑のエナメル", "006D80", "64E7DA", metal=0.17, rough=0.24, glow=0.14
    )
    edge = glaze("回避軌道の銀青の稜線", "327E91", "BEF4E7", metal=0.55, rough=0.23)
    wall = glaze("回避軌道の青い側面", "12384C", "397887", metal=0.39)
    orange = glaze("飛来物の橙色", "B43814", "FFAD40", metal=0.28, glow=0.19)
    sweep(
        "かわした飛来物",
        smooth_profile(
            [
                (-0.43, 0.21, -0.40, 0.035, 0.025),
                (-0.05, 0.15, -0.38, 0.097, 0.07),
                (0.38, 0.10, -0.35, 0.15, 0.10),
                (0.75, 0.06, -0.32, 0.24, 0.146),
                (1.00, 0.03, -0.29, 0.17, 0.11),
                (1.18, 0.02, -0.27, 0.014, 0.016),
            ]
        ),
        orange,
        sides=24,
    )
    arrow = enamel(
        "飛来物をそれる青緑の軌道",
        [
            (-1.26, -0.51),
            (-1.06, -0.71),
            (-0.63, -0.72),
            (-0.28, -0.49),
            (-0.08, -0.04),
            (0.11, 0.27),
            (0.34, 0.42),
            (0.38, 0.04),
            (1.14, 0.69),
            (0.24, 1.10),
            (0.28, 0.76),
            (-0.08, 0.67),
            (-0.37, 0.48),
            (-0.58, 0.06),
            (-0.78, -0.30),
            (-1.00, -0.43),
        ],
        aqua,
        edge,
        wall,
        radius=0.14,
        crown=0.05,
    )
    assembly((arrow,), angles=(-7, 1, 8))


def healing_amount():
    ivory = glaze("救急ケースの乳白色", "BFC8CB", "FFF6DE", rough=0.27)
    edge = glaze("救急ケースの削り出しの縁", "599681", "B9E6CC", metal=0.51)
    green = glaze("緑の救急ケース", "136657", "4DBB9D", metal=0.21, rough=0.25)
    jade = glaze(
        "救急印の翡翠色", "047758", "49DE94", metal=0.20, rough=0.24, glow=0.14
    )
    outline = [
        (-1.11, -0.52),
        (-0.92, -0.77),
        (0.94, -0.77),
        (1.12, -0.52),
        (1.12, 0.44),
        (0.89, 0.65),
        (-0.91, 0.65),
        (-1.11, 0.47),
    ]
    case = enamel(
        "救急ケースの一体成形の外殻", outline, ivory, edge, green, radius=0.34
    )
    handle = sweep(
        "手袋でも握れる収納式の取っ手",
        smooth_profile(
            [
                (-0.40, 0.07, 0.54, 0.12, 0.085),
                (-0.43, 0.07, 0.78, 0.12, 0.09),
                (-0.28, 0.07, 0.94, 0.11, 0.085),
                (0.27, 0.07, 0.94, 0.11, 0.085),
                (0.43, 0.07, 0.78, 0.12, 0.09),
                (0.40, 0.07, 0.54, 0.12, 0.085),
            ]
        ),
        green,
        sides=28,
    )
    stamp = enamel(
        "蓋にはめた救急印",
        [
            (-0.19, -0.48),
            (0.19, -0.48),
            (0.19, -0.23),
            (0.45, -0.23),
            (0.45, 0.10),
            (0.19, 0.10),
            (0.19, 0.36),
            (-0.19, 0.36),
            (-0.19, 0.10),
            (-0.45, 0.10),
            (-0.45, -0.23),
            (-0.19, -0.23),
        ],
        jade,
        edge,
        green,
    )
    stamp.scale.y = 0.38
    stamp.location.y = -0.22
    assembly((case, stamp, handle), angles=(5, -12, 5))


def energy_outages():
    dark = glaze("放電計の暗い溝", "111728", "30364D", rough=0.35)
    alloy = glaze("放電計の紫の合金", "514472", "B0A8D9", metal=0.51, rough=0.26)
    pearl = glaze("放電計の淡色セラミック", "A1A2C3", "ECE7FD", metal=0.19, rough=0.25)
    warning = glaze(
        "残量ゼロを示す朱色の接点", "A61421", "FF5E44", metal=0.17, glow=0.33
    )
    case = casting(
        "空の残量窓と電池の外殻",
        rounded(
            [
                (-0.63, -1.08),
                (0.63, -1.08),
                (0.80, -0.86),
                (0.80, 0.78),
                (0.56, 0.99),
                (-0.56, 0.99),
                (-0.80, 0.78),
                (-0.80, -0.86),
            ],
            0.23,
        ),
        (
            (0.88, 0.24, 0, 0),
            (0.99, 0.14, 0, 0),
            (1, -0.04, 0, 0),
            (0.97, -0.17, 0, 1),
            (0.90, -0.24, 0, 1),
            (0.72, -0.24, 0, 0),
            (0.64, -0.11, 0, 2),
        ),
        (alloy, pearl, dark),
    )
    terminal = enamel(
        "給電端子",
        [
            (-0.32, 0.83),
            (0.32, 0.83),
            (0.32, 1.17),
            (0.22, 1.28),
            (-0.22, 1.28),
            (-0.32, 1.17),
        ],
        alloy,
        pearl,
        dark,
    )
    bar = enamel(
        "空に近い赤の残量表示",
        [
            (-0.48, -0.68),
            (0.48, -0.68),
            (0.48, -0.38),
            (-0.48, -0.38),
        ],
        warning,
        warning,
        dark,
    )
    bar.scale.y = 0.32
    bar.location.y = -0.14
    assembly((case, terminal, bar), angles=(7, 17, -5))


STATS = (
    win_rate,
    remaining_hp,
    elapsed_time,
    attack_count,
    hit_rate,
    evade_rate,
    healing_amount,
    energy_outages,
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--options", action="store_true", help="設定画面の機材を描く")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--size", type=int, default=384)
    parser.add_argument("--samples", type=int, default=160)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    if args.size < 1 or args.samples < 1:
        parser.error("--size と --samples は1以上で指定してください")

    if args.options:
        from icon_audio import headphones, speaker
        from icon_guide import globe, manual

        models = globe, speaker, headphones, manual
    else:
        models = STATS
    columns = len(models) // 2
    output = args.output.resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    scene = studio((0.95, -9, 2.45), (0, 0, 0), 3.8)
    studio_objects = set(scene.objects)
    size = args.size
    atlas = np.zeros((2 * size, columns * size, 4), np.float32)

    with TemporaryDirectory(dir=output.parent) as directory:
        for index, build in enumerate(models):
            build()
            icon_objects = set(scene.objects) - studio_objects
            frame_icon(scene, icon_objects)
            tile = Path(directory) / f"{index:02d}.png"
            render(scene, size, size, args.samples, tile)
            image = bpy.data.images.load(str(tile))
            pixels = np.empty(size * size * 4, np.float32)
            image.pixels.foreach_get(pixels)
            x = index % columns * size
            y = (1 - index // columns) * size
            atlas[y : y + size, x : x + size] = pixels.reshape(size, size, 4)
            bpy.data.images.remove(image)
            for obj in icon_objects:
                data = obj.data
                bpy.data.objects.remove(obj, do_unlink=True)
                bpy.data.meshes.remove(data)
            for material in list(bpy.data.materials):
                if material.users == 0:
                    bpy.data.materials.remove(material)

    result = bpy.data.images.new(
        output.stem, width=columns * size, height=2 * size, alpha=True
    )
    result.pixels.foreach_set(atlas.ravel())
    result.filepath_raw = str(output)
    result.file_format = "PNG"
    result.save()


if __name__ == "__main__":
    main()
