"""リプレイのできごとを表示する時刻札を撮影する。"""

import argparse
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_gauges import HEIGHT, UNIT, WIDTH, cut, machined_part, octagon
from render_keys import finish, render, studio

ROOT = Path(__file__).resolve().parents[1]
PREVIEW = ROOT / "Logs/ArtDirection/Timecode/Timecode.png"
RESOURCE = ROOT / "Assets/Game/Presentation/Resources/Timecode.png"
TIMECODE_HEIGHT = 52


def timecode():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop")
    scene.world.color = (0.09, 0.105, 0.12)
    studio(scene, False)
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 2

    # 計器と同じ座標系で作り、札の中央にカメラを合わせる。
    scene.camera.location = (0, (HEIGHT - TIMECODE_HEIGHT) / 2 * UNIT, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = WIDTH * UNIT

    seal = finish("Gasket", "101217", 0.06, 0.62)
    rail = finish("Machined graphite", "424347", 0.58, 0.37)
    bevel = finish("Dark bevel", "303136", 0.42, 0.46)
    face = finish("Matte charcoal", "151820", 0.44, 0.78)
    floor = finish("Timecode well", "0D111A", 0.46, 0.68)
    brass = finish("Anodized gold", "BA914B", 0.42, 0.36)
    outline = [
        (10, 1),
        (439, 1),
        (449, 10),
        (449, 44),
        (441, 51),
        (9, 51),
        (1, 44),
        (1, 10),
    ]
    machined_part(
        "Seal",
        outline,
        [
            (1, 0, 0),
            (0, 1, 0),
            (0, 4, 0),
            (1, 5, 0),
        ],
        [seal],
        False,
    )
    case = machined_part(
        "Case",
        outline,
        [
            (1, 3, 0),
            (1, 6.5, 0),
            (2, 8.5, 1),
            (3.4, 9.5, 1),
            (4.2, 9.7, 2),
        ],
        [bevel, rail, face],
        False,
    )
    cut(
        case,
        "Timecode recess",
        octagon(8, 5.5, 134, 41, 5),
        [
            (3, 6.8, 0),
            (2.3, 7.2, 1),
            (1, 8.7, 2),
            (0.4, 9.3, 1),
            (0, 10.3, 1),
        ],
        [floor, bevel, brass],
        False,
    )
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", action="store_true")
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    path = PREVIEW if args.preview else RESOURCE
    scale = 1 if args.preview else 4
    samples = 32 if args.preview else 384
    path.parent.mkdir(parents=True, exist_ok=True)
    render(timecode(), WIDTH * scale, TIMECODE_HEIGHT * scale, samples, path)


if __name__ == "__main__":
    main()
