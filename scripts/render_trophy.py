"""勝利カップの回転を4列4行の透過アトラスに焼く。"""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_instruments import grain, mesh, studio
from render_keys import finish, render, rgb
from render_moves import smooth_profile, sweep

ANGLES = (
    -45,
    -34,
    -23,
    -12,
    -2,
    6,
    11.8,
    14.9,
    14.4,
    11.6,
    7.7,
    3.2,
    0.4,
    -1.3,
    -0.8,
    0,
)


def surface(name, rings, materials, finish_indices):
    count = len(rings[0])
    faces = [tuple(reversed(range(count)))]
    for row in range(len(rings) - 1):
        for slot in range(count):
            a = row * count + slot
            b = row * count + (slot + 1) % count
            faces.append((a, b, b + count, a + count))
    faces.append(tuple(range((len(rings) - 1) * count, len(rings) * count)))
    obj = mesh(name, [point for ring in rings for point in ring], faces, materials[0])
    for material in materials[1:]:
        obj.data.materials.append(material)
    for face in obj.data.polygons[1:-1]:
        face.use_smooth = True
        face.material_index = finish_indices[(face.index - 1) // count]
    return obj


def vessel(name, profile, materials):
    rings = []
    for z, width, depth, rise, exponent, _ in profile:
        ring = []
        for i in range(128):
            angle = math.tau * i / 128
            c, s = math.cos(angle), math.sin(angle)
            x = math.copysign(abs(c) ** exponent, c)
            y = math.copysign(abs(s) ** exponent, s)
            ring.append(
                (width * x, depth * y, z + rise * (0.42 * x * x + 0.58 * (1 + y) / 2))
            )
        rings.append(ring)
    return surface(name, rings, materials, [row[-1] for row in profile[:-1]])


def crest(name, outline, center, curve, depth, material):
    # 紋章の縁を曲面に沿わせ、中央に向けて厚みを出す。
    points = []
    keys = list(reversed(outline))
    for i, b in enumerate(keys):
        a, c, d = keys[i - 1], keys[(i + 1) % len(keys)], keys[(i + 2) % len(keys)]
        for j in range(8):
            t = j / 8
            points.append(
                tuple(
                    0.5
                    * (
                        2 * q
                        + (-p + r) * t
                        + (2 * p - 5 * q + 4 * r - s) * t**2
                        + (-p + 3 * q - 3 * r + s) * t**3
                    )
                    for p, q, r, s in zip(a, b, c, d)
                )
            )
    rings = []
    for scale, projection in [
        (0.98, -0.20),
        (1, 0),
        (0.985, 0.30),
        (0.93, 0.62),
        (0.77, 0.84),
        (0.51, 0.96),
        (0.24, 1),
        (0.012, 1),
    ]:
        ring = []
        for x, z in points:
            x = center[0] + scale * x
            z = center[2] + scale * z
            y = center[1] + curve * x * x - depth * projection
            ring.append((x, y, z))
        rings.append(ring)
    return surface(name, rings, [material], [0] * (len(rings) - 1))


def trophy():
    gold = finish("磨いた淡金", "F0AA42", 0.79, 0.244, clear=0.24)
    satin = finish("鋳肌を磨き残した金", "C58B3C", 0.78, 0.32, clear=0.14)
    edge = finish("切削面の金", "F6BF5B", 0.85, 0.205, clear=0.23)
    pale = finish("シャンパンゴールドの紋章", "F9D38B", 0.73, 0.27, clear=0.19)
    dark_gold = finish("内周の銅金", "A05B28", 0.85, 0.29)
    black = grain(finish("台座の黒曜焼結材", "252A31", 0.27, 0.42), 103, 0.0018)
    footing = finish("台座の焼きチタン", "505A61", 0.79, 0.23)
    red = finish("朱の七宝", "F04119", 0.15, 0.285, clear=0.45)
    visor = finish("黒ガラスのバイザー", "151F2D", 0.18, 0.34, clear=0.14)
    visor.node_tree.nodes.get("Principled BSDF").inputs[
        "Specular IOR Level"
    ].default_value = 0.35
    eye = finish("淡金の目", "FFD286", 0.31, 0.24, clear=0.22)
    shader = eye.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Emission Color"].default_value = rgb("FFA039")
    shader.inputs["Emission Strength"].default_value = 0.23
    vessel(
        "接地面から腰までの台座",
        [
            (0.00, 0.70, 0.49, 0, 0.66, 1),
            (0.018, 0.76, 0.54, 0, 0.66, 0),
            (0.043, 0.78, 0.56, 0, 0.66, 0),
            (0.11, 0.785, 0.565, 0, 0.66, 0),
            (0.13, 0.78, 0.56, 0, 0.66, 2),
            (0.15, 0.778, 0.558, 0, 0.66, 1),
            (0.168, 0.77, 0.55, 0, 0.66, 0),
            (0.25, 0.715, 0.51, 0, 0.67, 0),
            (0.30, 0.657, 0.46, 0, 0.70, 1),
            (0.315, 0.62, 0.43, 0, 0.70, 1),
        ],
        [black, footing, red],
    )

    # 縁で折り返して内面まで彫り出し、斜めからも器の厚みが見えるようにする。
    vessel(
        "一体鋳造の杯",
        [
            (0.30, 0.54, 0.36, 0, 0.77, 2),
            (0.32, 0.56, 0.37, 0, 0.77, 2),
            (0.37, 0.54, 0.35, 0, 0.79, 0),
            (0.40, 0.47, 0.32, 0, 0.83, 1),
            (0.44, 0.40, 0.28, 0, 0.89, 0),
            (0.50, 0.345, 0.25, 0, 0.92, 0),
            (0.57, 0.31, 0.24, 0, 0.94, 0),
            (0.65, 0.32, 0.24, 0, 0.94, 0),
            (0.73, 0.36, 0.27, 0, 0.94, 0),
            (0.82, 0.44, 0.32, 0, 0.92, 0),
            (0.94, 0.56, 0.39, 0, 0.89, 0),
            (1.09, 0.69, 0.45, 0.01, 0.86, 0),
            (1.25, 0.80, 0.51, 0.018, 0.82, 0),
            (1.43, 0.89, 0.56, 0.033, 0.81, 0),
            (1.63, 0.951, 0.591, 0.07, 0.80, 0),
            (1.82, 0.986, 0.607, 0.14, 0.79, 0),
            (1.97, 1.019, 0.627, 0.24, 0.80, 1),
            (2.015, 1.044, 0.64, 0.27, 0.80, 2),
            (2.036, 1.071, 0.653, 0.29, 0.80, 2),
            (2.069, 1.072, 0.655, 0.30, 0.80, 2),
            (2.082, 1.056, 0.640, 0.30, 0.80, 2),
            (2.084, 1.019, 0.614, 0.30, 0.80, 2),
            (2.064, 0.996, 0.594, 0.29, 0.80, 0),
            (2.018, 0.980, 0.581, 0.27, 0.80, 3),
            (1.90, 0.948, 0.55, 0.22, 0.80, 3),
            (1.73, 0.89, 0.51, 0.13, 0.81, 1),
            (1.53, 0.812, 0.464, 0.07, 0.83, 1),
            (1.33, 0.69, 0.39, 0.03, 0.86, 1),
            (1.16, 0.53, 0.3, 0.01, 0.88, 1),
            (1.04, 0.35, 0.22, 0, 0.92, 1),
            (0.98, 0.20, 0.13, 0, 1.0, 1),
            (0.97, 0.055, 0.036, 0, 1.0, 1),
        ],
        [gold, satin, edge, dark_gold],
    )

    wing = [
        (0.73, 0.126, 1.91, 0.082, 0.083),
        (1.02, 0.13, 1.95, 0.100, 0.13),
        (1.29, 0.20, 2.01, 0.116, 0.153),
        (1.56, 0.35, 2.135, 0.091, 0.112),
        (1.74, 0.52, 2.28, 0.040, 0.056),
        (1.80, 0.60, 2.32, 0.012, 0.024),
    ]
    brace = [
        (1.55, 0.36, 2.118, 0.040, 0.051),
        (1.46, 0.29, 1.92, 0.060, 0.064),
        (1.33, 0.20, 1.69, 0.053, 0.056),
        (1.145, 0.10, 1.48, 0.055, 0.064),
        (0.88, 0.03, 1.38, 0.078, 0.084),
        (0.77, 0.0, 1.39, 0.061, 0.07),
    ]
    inlay = [
        (1.19, 0.037, 1.964, 0.010, 0.009),
        (1.31, 0.063, 1.996, 0.028, 0.021),
        (1.44, 0.133, 2.052, 0.029, 0.023),
        (1.56, 0.231, 2.12, 0.022, 0.022),
        (1.66, 0.371, 2.196, 0.012, 0.012),
    ]
    for side in (-1, 1):
        for name, profile, material in (
            ("後退翼の握り手", wing, edge),
            ("翼の下を支える鋳出し", brace, gold),
            ("翼の朱の焼き付け", inlay, red),
        ):
            sweep(
                name,
                smooth_profile(
                    [
                        (side * (0.72 + (x - 0.72) * 0.76), y, z, width, thickness)
                        for x, y, z, width, thickness in profile
                    ]
                ),
                material,
                sides=24,
            )

    crest(
        "ヘルメットの鋳造紋章",
        [
            (-0.57, 0.18),
            (-0.59, 0.43),
            (-0.46, 0.31),
            (-0.32, 0.35),
            (0, 0.389),
            (0.32, 0.35),
            (0.46, 0.31),
            (0.59, 0.43),
            (0.57, 0.18),
            (0.54, -0.05),
            (0.38, -0.242),
            (0.22, -0.32),
            (0, -0.35),
            (-0.22, -0.32),
            (-0.38, -0.242),
            (-0.54, -0.05),
        ],
        (0, -0.62, 1.59),
        0.32,
        0.132,
        pale,
    )
    crest(
        "バイザーをはめ込んだ黒ガラス",
        [
            (-0.492, 0.125),
            (-0.37, 0.20),
            (0, 0.236),
            (0.37, 0.20),
            (0.492, 0.125),
            (0.428, -0.05),
            (0.26, -0.145),
            (0, -0.195),
            (-0.26, -0.145),
            (-0.428, -0.05),
        ],
        (0, -0.748, 1.655),
        0.43,
        0.040,
        visor,
    )
    eye_shape = [
        (0.055, 0),
        (0.18, 0.055),
        (0.34, 0.11),
        (0.409, 0.102),
        (0.34, 0.066),
        (0.20, 0.018),
    ]
    for side in (-1, 1):
        outline = [(side * (x - 0.225), z) for x, z in eye_shape]
        if side < 0:
            outline.reverse()
        crest(
            "細くせり上がる瞳", outline, (side * 0.225, -0.79, 1.668), 0.37, 0.018, eye
        )

    for side in (-1, 1):
        outline = [
            (side * x, z)
            for x, z in (
                (0.04, -0.008),
                (0.15, 0.010),
                (0.26, 0.062),
                (0.32, 0.106),
                (0.27, 0.012),
                (0.17, -0.035),
                (0.06, -0.041),
            )
        ]
        if side < 0:
            outline.reverse()
        crest(
            "ヘルメットの頬の刻み", outline, (0, -0.746, 1.334), 0.48, 0.018, dark_gold
        )

    crest(
        "朱を焼きつけたスカーフの紋",
        [
            (-0.375, 0.11),
            (-0.20, 0.022),
            (0.01, 0.002),
            (0.24, 0.05),
            (0.43, 0.17),
            (0.52, 0.21),
            (0.45, 0.075),
            (0.29, -0.03),
            (0.41, -0.018),
            (0.49, -0.066),
            (0.28, -0.12),
            (0.05, -0.18),
            (-0.17, -0.168),
            (-0.31, -0.084),
        ],
        (0, -0.543, 1.171),
        0.37,
        0.09,
        red,
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--size", type=int, default=448)
    parser.add_argument("--samples", type=int, default=128)
    parser.add_argument("--angle", type=float, help="試写用。指定角度の1コマを出力")
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    if args.size < 1 or args.samples < 1:
        parser.error("--size と --samples は1以上で指定してください")

    args.output.parent.mkdir(parents=True, exist_ok=True)
    scene = studio((0, -9.3, 3.76), (0, 0, 1.31), 3.84)
    key, fill, rim, kicker = [obj for obj in scene.objects if obj.type == "LIGHT"]
    key.location = (-3.8, -4.7, 4.9)
    key.data.energy = 535
    fill.location = (3.1, -3.7, 1.8)
    fill.data.energy = 320
    fill.data.color = (0.83, 0.91, 1.0)
    rim.data.energy = 410
    kicker.data.energy = 165
    for lamp in (key, fill, rim, kicker):
        lamp.rotation_euler = (
            (Vector((0, 0, 1.35)) - lamp.location).to_track_quat("-Z", "Y").to_euler()
        )
    scene.render.threads = 1
    studio_objects = set(scene.objects)
    trophy()
    turntable = bpy.data.objects.new("勝利カップの回転軸", None)
    scene.collection.objects.link(turntable)
    for obj in set(scene.objects) - studio_objects - {turntable}:
        obj.parent = turntable

    turntable.scale.z = 1.11

    size = args.size
    if args.angle is not None:
        turntable.rotation_euler.z = math.radians(args.angle)
        render(scene, size, size, args.samples, args.output.resolve())
        return

    atlas = np.zeros((4 * size, 4 * size, 4), np.float32)
    with TemporaryDirectory(dir=args.output.parent) as directory:
        for index, angle in enumerate(ANGLES):
            turntable.rotation_euler.z = math.radians(angle)
            tile = Path(directory) / f"{index:02d}.png"
            render(scene, size, size, args.samples, tile)
            image = bpy.data.images.load(str(tile))
            pixels = np.empty(size * size * 4, np.float32)
            image.pixels.foreach_get(pixels)
            column = index % 4 * size
            row = (3 - index // 4) * size
            atlas[row : row + size, column : column + size] = pixels.reshape(
                size, size, 4
            )
            bpy.data.images.remove(image)

    output = bpy.data.images.new(
        "Victory cup atlas", width=4 * size, height=4 * size, alpha=True
    )
    output.pixels.foreach_set(atlas.ravel())
    output.filepath_raw = str(args.output.resolve())
    output.file_format = "PNG"
    output.save()


if __name__ == "__main__":
    main()
