"""きせかえカードを通常・選択・通常押下・選択押下の順に焼き込む。"""

import argparse
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_adjusters import UNIT, rounded_shell
from render_keys import OUTPUT, finish, render, studio

HEIGHT = 174
FRAME_HEIGHT = 512
CARDS = (
    ("Wardrobe", 127, 374, (9, 45, 109, 89)),
    ("Fittings", 264, 776, (10, 16, 118, 142)),
)
STATES = ((False, False), (True, False), (False, True), (True, True))
PREVIEWS = OUTPUT.parent / "Wardrobe"
RESOURCES = OUTPUT.parents[2] / "Assets/Game/Presentation/Resources"


def socket(card_width, window, shift, top, cushion, binding):
    x, y, width, height = window
    cutter = rounded_shell(
        "Photo recess",
        x + width / 2 - card_width / 2,
        [
            (width / 2 - 1.35, height / 2 - 1.35, 3.1, top - 2.9),
            (width / 2 - 0.8, height / 2 - 0.8, 3.65, top - 2.35),
            (width / 2 + 0.7, height / 2 + 0.7, 5.15, top - 0.35),
            (width / 2 + 1.15, height / 2 + 1.15, 5.6, top + 1.2),
            (width / 2 + 1.15, height / 2 + 1.15, 5.6, top + 3.5),
        ],
        [cushion, binding],
        [0, 1, 1, 1],
    )
    cutter.location.y = (HEIGHT / 2 - y - height / 2 - shift) * UNIT
    return cutter


def carve(surface, cutter):
    recess = surface.modifiers.new(cutter.name, "BOOLEAN")
    recess.operation = "DIFFERENCE"
    recess.object = cutter
    recess.material_mode = "TRANSFER"
    cutter.hide_render = True


def card(width, window, selected, pressed, fitting):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Wardrobe studio")
    scene.world.color = (0.1, 0.11, 0.14)

    rubber = finish("Graphite rubber", "0E1014", 0.04, 0.66)
    steel = finish("Burnished sole", "383F47", 0.64, 0.43, "4D555D", 0.09)
    shoulder = finish(
        "Machined shoulder", "76461D" if selected else "272D34", 0.52, 0.49
    )
    edge = (
        finish("Champagne edge", "A76627", 0.50, 0.36, "DFAA52", 0.16)
        if selected
        else finish("Smoked nickel edge", "39414A", 0.62, 0.42, "707A80", 0.11)
    )
    slate = (
        finish("Amber nameplate", "2C1D11", 0.07, 0.69, "49321D", 0.08)
        if selected
        else finish("Graphite nameplate", "192029", 0.07, 0.72, "2D333B", 0.08)
    )
    cushion = (
        finish("Oiled saddle cloth", "33291F", 0.02, 0.86, "564533")
        if selected
        else finish("Warm charcoal cloth", "252A2E", 0.02, 0.88, "424543")
    )
    binding = finish("Recess binding", "1F1712" if selected else "161B20", 0.24, 0.57)

    half = width / 2
    rounded_shell(
        "Rubber footing",
        0,
        [
            (half - 2.6, 84.6, 10.2, 0),
            (half - 1, 86, 11.8, 1.3),
            (half - 1, 86, 11.8, 3.0),
            (half - 1.6, 85.4, 11.2, 4.3),
            (half - 2.9, 84.1, 9.9, 5.0),
        ],
        [rubber, steel],
        [0, 0, 0, 1],
    )

    shift = 2 if pressed else 0
    top = 8.2 if pressed else 11.3
    offset = (1.45 - shift) * UNIT
    bezel = rounded_shell(
        "Metal shoulder and rim",
        0,
        [
            (half - 1.7, 84.25, 10.4, 4.4),
            (half - 1.5, 84.45, 10.6, top - 2.6),
            (half - 1.9, 84.05, 10.2, top - 1.5),
            (half - 2.9, 83.05, 9.2, top),
            (half - 3.5, 82.45, 8.6, top + 0.03),
        ],
        [shoulder, edge],
        [0, 0, 1, 1],
    )
    bezel.location.y = offset

    nameplate = rounded_shell(
        "Graphite nameplate",
        0,
        [
            (half - 3.1, 82.85, 9.1, top - 0.65),
            (half - 3.8, 82.15, 8.4, top + 0.06),
            (half - 4.45, 81.5, 7.75, top + 0.74),
        ],
        [binding, slate],
        [0, 0],
    )
    nameplate.location.y = offset

    # 底まで削り、透明な装備写真の周りにも窓の影が残るようにする。
    well = socket(width, window, shift, top, cushion, binding)
    carve(nameplate, well)
    carve(bezel, well)

    if fitting:
        thread = finish("Waxed thread", "80684B" if selected else "707068", 0.04, 0.73)
        x, y, window_width, window_height = window
        for side in (x + 3.9, x + window_width - 3.9):
            for row in range(y + 10, y + window_height - 9, 5):
                stitch = rounded_shell(
                    "Saddle stitch",
                    side - width / 2,
                    [
                        (0.31, 1.22, 0.24, top - 2.94),
                        (0.47, 1.52, 0.34, top - 2.78),
                        (0.27, 1.37, 0.23, top - 2.64),
                    ],
                    [thread],
                )
                stitch.location.y = (HEIGHT / 2 - row - shift) * UNIT
    else:
        for center in (-half + 2.2, half - 2.2):
            for y in (32.1, 34.6):
                notch = rounded_shell(
                    "Rim relief cut",
                    center,
                    [
                        (1.64, 0.31, 0.17, top - 0.95),
                        (1.76, 0.51, 0.27, top - 0.68),
                        (1.86, 0.59, 0.28, top + 0.9),
                    ],
                    [binding],
                )
                notch.location.y = (HEIGHT / 2 - y - shift) * UNIT
                carve(bezel, notch)

    studio(scene, False)
    for light in bpy.data.lights:
        light.energy *= 0.79
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = max(width, HEIGHT) * UNIT
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 2
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--final", action="store_true")
    parser.add_argument("--samples", type=int)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    samples = args.samples if args.samples is not None else (384 if args.final else 48)
    PREVIEWS.mkdir(parents=True, exist_ok=True)
    height = FRAME_HEIGHT if args.final else HEIGHT
    destination = RESOURCES if args.final else PREVIEWS

    for name, card_width, final_width, window in CARDS:
        width = final_width if args.final else card_width
        atlas = np.zeros((height * len(STATES), width, 4), np.float32)
        for index, (selected, pressed) in enumerate(STATES):
            path = PREVIEWS / f"{name}-{height}-{index}.png"
            scene = card(card_width, window, selected, pressed, name == "Fittings")
            render(scene, width, height, samples, path)
            image = bpy.data.images.load(str(path))
            pixels = np.empty(height * width * 4, np.float32)
            image.pixels.foreach_get(pixels)
            bottom = (len(STATES) - index - 1) * height
            atlas[bottom : bottom + height] = pixels.reshape(height, width, 4)

        image = bpy.data.images.new(
            name, width=width, height=height * len(STATES), alpha=True
        )
        image.pixels.foreach_set(atlas.ravel())
        image.filepath_raw = str(destination / f"{name}.png")
        image.file_format = "PNG"
        image.save()


if __name__ == "__main__":
    main()
