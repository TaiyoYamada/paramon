"""きせかえカードを通常・選択・通常押下・選択押下の順に焼き込む。"""

import argparse
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_adjusters import UNIT
from render_chassis import shell
from render_keys import finish, render, studio

HEIGHT = 174
FRAME_HEIGHT = 512
CARDS = (
    ("Wardrobe", 127, 374, (9, 45, 109, 89)),
    ("Fittings", 264, 776, (10, 16, 118, 142)),
)
STATES = ((False, False), (True, False), (False, True), (True, True))
PROJECT = Path(__file__).resolve().parents[1]
PREVIEWS = PROJECT / "Logs/ArtDirection/Wardrobe"
RESOURCES = PROJECT / "Assets/Game/Presentation/Resources"


def tray_shell(name, profile, radius, sections, materials):
    return shell(
        name,
        [(x * UNIT, y * UNIT) for x, y in profile],
        radius * UNIT,
        [(inset * UNIT, depth * UNIT, material) for inset, depth, material in sections],
        materials,
    )


def socket(card_width, window, shift, top, cloth, binding, metal):
    x, y, width, height = window
    left = x - card_width / 2 - 1.35
    right = left + width + 2.7
    upper = HEIGHT / 2 - y - shift + 1.35
    lower = upper - height - 2.7
    profile = (
        (left + 6, lower),
        (right - 9, lower),
        (right, lower + 9),
        (right, upper - 5),
        (right - 5, upper),
        (left + 9, upper),
        (left, upper - 9),
        (left, lower + 6),
    )
    return tray_shell(
        "衣装を収めるくぼみ",
        profile,
        1.9,
        (
            (2.8, top - 5.0, 0),
            (2.6, top - 4.35, 0),
            (1.45, top - 3.1, 0),
            (0.95, top - 1.9, 1),
            (0.5, top - 0.65, 1),
            (0, top + 0.85, 2),
            (0, top + 3, 2),
        ),
        (cloth, binding, metal),
    )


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
    scene.world.color = (0.075, 0.085, 0.11)

    rubber = finish("防振ゴム", "10151D", 0.02, 0.73)
    casting = finish("黒いチタンの鋳物", "25303B", 0.57, 0.4, "3B4650")
    rail = (
        finish("黄橙の七宝", "CB520B", 0.30, 0.33, "F29329", 0.21)
        if selected
        else finish("燻したニッケルの縁", "323C49", 0.72, 0.32, "626F79", 0.12)
    )
    polished = (
        finish("縁の面取り", "D98430", 0.56, 0.36, "EEA643", 0.13)
        if selected
        else finish("縁の面取り", "626E7A", 0.66, 0.28, "83909A", 0.13)
    )
    slate = (
        finish("焦げ茶の銘板", "2C201A", 0.16, 0.57, "483025", 0.09)
        if selected
        else finish("黒鉛の銘板", "1B232F", 0.22, 0.62, "313947", 0.09)
    )
    cloth = finish("墨色の起毛生地", "20242C", 0.0, 0.89, "38404A")
    nodes = cloth.node_tree.nodes
    links = cloth.node_tree.links
    weave = nodes.new("ShaderNodeTexNoise")
    coords = nodes.new("ShaderNodeTexCoord")
    weave.inputs["Scale"].default_value = 240
    grain = nodes.new("ShaderNodeBump")
    grain.inputs["Strength"].default_value = 0.28
    grain.inputs["Distance"].default_value = 0.0018
    links.new(coords.outputs["Object"], weave.inputs["Vector"])
    links.new(weave.outputs["Fac"], grain.inputs["Height"])
    links.new(grain.outputs["Normal"], nodes["Principled BSDF"].inputs["Normal"])
    binding = finish("内張りの折り返し", "151820", 0.08, 0.78)
    inner_rim = finish("写真窓の面取り", "93663A" if selected else "586472", 0.57, 0.39)
    latch = finish(
        "ラッチのサテン仕上げ", "CD9453" if selected else "6D7780", 0.62, 0.36
    )

    half = width / 2
    profile = (
        (-half + 11, -86),
        (half - 17, -86),
        (half - 0.85, -69.85),
        (half - 0.85, 79),
        (half - 8, 86),
        (-half + 16, 86),
        (-half + 0.85, 70.85),
        (-half + 0.85, -76),
    )
    tray_shell(
        "防振ゴムと固定台",
        profile,
        4.2,
        (
            (1.0, 0, 0),
            (0.2, 1.0, 0),
            (0.2, 2.35, 0),
            (0.5, 3.35, 1),
            (1.58, 4.0, 1),
            (2.5, 4.2, 0),
        ),
        (rubber, casting),
    )
    shift = 2 if pressed else 0
    depth = 2.25 if pressed else 0
    top = 11.7 - depth
    moving_profile = [(x, y * 0.98 - shift) for x, y in profile]
    bezel = tray_shell(
        "削り出しの受け枠",
        moving_profile,
        4.2,
        (
            (1.4, 3.95 - depth, 0),
            (0.7, 5.9 - depth, 0),
            (1.05, 7.35 - depth, 0),
            (1.8, 9.15 - depth, 1),
            (2.4, 10.35 - depth, 1),
            (3.05, top - 0.42, 2),
            (4.0, top, 2),
            (5.2, top - 0.15, 1),
            (5.55, top - 1.3, 1),
        ),
        (casting, rail, polished),
    )
    nameplate = tray_shell(
        "艶消しの表示面",
        moving_profile,
        4.2,
        (
            (4.7, top - 3.2, 0),
            (5.25, top - 1.1, 0),
            (5.9, top - 0.42, 1),
            (6.8, top - 0.15, 1),
        ),
        (binding, slate),
    )

    well = socket(width, window, shift, top, cloth, binding, inner_rim)
    carve(nameplate, well)
    carve(bezel, well)

    # ばね板の根元は銘板に埋め、先端だけ内張りにせり出させる。
    latch_x = window[0] + window[2] + 4 - half if fitting else 0
    latch_y = HEIGHT / 2 - (31 if fitting else 136.7) - shift
    bridge = (
        (-0.5, -9.1),
        (2.9, -9.1),
        (4, -7.4),
        (4, 7.4),
        (2.9, 9.1),
        (-0.5, 9.1),
    )
    if fitting:
        bridge = [(x + latch_x, y + latch_y) for x, y in bridge]
    else:
        bridge = [(y, -x + latch_y) for x, y in bridge]
    tray_shell(
        "ばね板を押さえる台金",
        bridge,
        0.68,
        ((0, top - 0.75, 0), (0.15, top + 0.2, 0), (0.55, top + 0.48, 1)),
        (binding, casting),
    )
    for offset in (-4.1, 4.1):
        finger = (
            (-5.7, -2.05),
            (2.5, -2.05),
            (3.25, -1.05),
            (3.25, 1.05),
            (2.5, 2.05),
            (-4.5, 2.05),
            (-5.7, 0.85),
        )
        if fitting:
            finger = [(x + latch_x, y + latch_y + offset) for x, y in finger]
        else:
            finger = [(y + offset, -x + latch_y) for x, y in finger]
        tray_shell(
            "ばね板の爪",
            finger,
            0.52,
            (
                (0, top - 1.05, 0),
                (0, top + 0.35, 0),
                (0.25, top + 0.95, 1),
                (0.55, top + 1.35 - depth * 0.3, 1),
            ),
            (casting, latch),
        )

    studio(scene, False)
    for light in bpy.data.lights:
        light.energy *= 0.72 if light.energy > 500 else 0.87
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = max(width, HEIGHT) * UNIT
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 1
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--final", action="store_true")
    parser.add_argument("--samples", type=int)
    parser.add_argument("--output-dir", type=Path)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    samples = args.samples if args.samples is not None else (384 if args.final else 48)
    height = FRAME_HEIGHT if args.final else HEIGHT
    destination = args.output_dir or (RESOURCES if args.final else PREVIEWS)
    destination.mkdir(parents=True, exist_ok=True)
    frames = destination if args.output_dir else PREVIEWS
    frames.mkdir(parents=True, exist_ok=True)

    for name, card_width, final_width, window in CARDS:
        width = final_width if args.final else card_width
        atlas = np.zeros((height * len(STATES), width, 4), np.float32)
        for index, (selected, pressed) in enumerate(STATES):
            path = frames / f"{name}-{height}-{index}.png"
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
