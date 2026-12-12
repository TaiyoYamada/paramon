"""選択キー4種の透過アトラスを焼き込む。"""

import argparse
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_adjusters import UNIT, rounded_shell
from render_keys import OUTPUT, finish, inlay, render, studio

WIDTH = 300
HEIGHT = 60


def bench(width, depth, tilt):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Switch bench")
    scene.world.color = (0.14, 0.135, 0.125)
    studio(scene, False)
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 2

    target = Vector((0, 0, depth * UNIT))
    camera = scene.camera
    camera.location = target + Vector((0, -tilt, 10))
    camera.rotation_euler = (
        (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    camera.data.ortho_scale = width * UNIT
    return scene


def switch(selected, pressed):
    scene = bench(WIDTH, 9, 2.35)
    rubber = finish("Carbon rubber", "0D0E12", 0.04, 0.68)
    silver = finish("Champagne satin", "7F786E", 0.63, 0.42, "AEA798", 0.07)
    seal = finish("Recess", "111014", 0.08, 0.58)
    edge = finish("Key wall", "996426" if selected else "1E2025", 0.16, 0.49)
    if selected:
        low, high = ("BE8430", "EABB5D") if pressed else ("E2A43E", "FFD76D")
        face = finish("Golden enamel", low, 0.08, 0.40, high, 0.10)
    else:
        low, high = ("181B23", "282C32") if pressed else ("20232A", "33373D")
        face = finish("Graphite enamel", low, 0.1, 0.55, high, 0.08)
    rounded_shell(
        "Gasket",
        0,
        [
            (146.5, 25.8, 8, 0),
            (148.5, 27.4, 9.6, 1.6),
            (148.5, 27.4, 9.6, 4.3),
            (147.7, 26.6, 9, 6.0),
        ],
        [rubber],
    )
    rounded_shell(
        "Satin frame",
        0,
        [
            (147.7, 26.6, 9, 4.6),
            (148.1, 26.9, 9.4, 5.5),
            (148.0, 26.8, 9.3, 7.9),
            (147.2, 26.0, 8.8, 8.8),
            (146.2, 25.1, 8.1, 9.1),
        ],
        [silver],
    )
    rounded_shell(
        "Recessed seal",
        0,
        [
            (146.1, 25.0, 8.0, 8.6),
            (145.5, 24.3, 7.3, 9.15),
        ],
        [seal],
    )

    top = 10.9 if pressed else 14
    cap = rounded_shell(
        "Key cap",
        0,
        [
            (144.9, 23.9, 7.3, 7),
            (145.0, 24.0, 7.4, top - 2.0),
            (144.6, 23.6, 7.1, top - 1.05),
            (143.6, 22.6, 6.2, top),
        ],
        [edge, face],
        [0, 0, 1],
    )
    if pressed:
        # 斜めの撮影による移動と合わせ、天面が画面上で2pt沈む。
        cap.location.y = -1.33 * UNIT

    for sign in (-1, 1):
        for offset in (0, 2.1):
            x = sign * (139 + offset)
            y = 25.15
            inlay(
                "Frame cut",
                seal,
                [
                    (px * UNIT, py * UNIT, 9.13 * UNIT)
                    for px, py in (
                        (x, y),
                        (x + 0.65, y),
                        (x + 1.2, y + 0.9),
                        (x + 0.55, y + 0.9),
                    )
                ],
            )
    return scene


def save_atlas(name, states, width, height, columns, samples, frames, output):
    rows = len(states) // columns
    atlas = np.zeros((height * rows, width * columns, 4), np.float32)
    for index, (build_scene, args) in enumerate(states):
        path = frames / f"{name}-{index}.png"
        render(build_scene(*args), width, height, samples, path)
        image = bpy.data.images.load(str(path))
        pixels = np.empty(width * height * 4, np.float32)
        image.pixels.foreach_get(pixels)
        bottom = (rows - index // columns - 1) * height
        left = (index % columns) * width
        atlas[bottom : bottom + height, left : left + width] = pixels.reshape(
            height, width, 4
        )

    image = bpy.data.images.new(
        name, width=width * columns, height=height * rows, alpha=True
    )
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw = str(output / f"{name}.png")
    image.file_format = "PNG"
    image.save()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--production", action="store_true")
    parser.add_argument("--samples", type=int)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )

    root = Path(__file__).resolve().parents[1]
    frames = OUTPUT.parent / "Switches" / ("Production" if args.production else "Draft")
    frames.mkdir(parents=True, exist_ok=True)
    output = (
        root / "Assets/Game/Presentation/Resources"
        if args.production
        else frames.parent
    )
    scale = 4 if args.production else 1
    samples = args.samples or (384 if args.production else 48)
    states = [
        (switch, state)
        for state in ((False, False), (True, False), (False, True), (True, True))
    ]
    save_atlas(
        "Switches", states, WIDTH * scale, HEIGHT * scale, 1, samples, frames, output
    )


if __name__ == "__main__":
    main()
