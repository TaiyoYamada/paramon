"""対戦した相手の顔を縁取る、翼をつけたメタルフレーム。"""

import argparse
import importlib
import sys
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
studio = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque
OUTPUT = ROOT.parent / "Logs/ArtDirection/Crest"


def bevel(width, corner):
    flat = width - corner
    return [
        (flat, width),
        (-flat, width),
        (-width, flat),
        (-width, -flat),
        (-flat, -width),
        (flat, -width),
        (width, -flat),
        (width, flat),
    ]


def crest():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Podium")
    scene.world.color = (0.13, 0.16, 0.19)
    studio.studio(scene, False)
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = 4
    rubber = studio.finish("Edge", "0C0D18", 0.17, 0.51)
    gunmetal = studio.finish("Socket", "343A4E", 0.81, 0.28, "535F74", 0.11)
    silver = studio.finish("Aluminum", "A9BED2", 0.87, 0.25, "B5CEED", 0.32)
    ceramic = studio.finish("Ceramic", "FCF1DF", 0.36, 0.29, "FFFCE2", 0.24)
    enamel = studio.finish("Enamel", "124443", 0.25, 0.32, "1D8E9B", 0.29)
    mint = studio.finish("Insert", "58E4C1", 0.34, 0.24, "49EAC5", 0.73)
    for side in (-1, 1):
        for i in range(3):
            x = 1.88 - 0.22 * i
            top = 0.52 - 0.32 * i
            outline = [
                (0.81, top),
                (x, top),
                (x - 0.187, top - 0.228),
                (0.81, top - 0.228),
            ]
            plaque(
                "Feather",
                rubber,
                [[(side * u, v) for u, v in outline]],
                0.026,
                0.02,
                0.036,
            )
            plaque(
                "Blade",
                silver,
                [[(side * u, v) for u, v in outline]],
                0.091,
                0.016,
                0.025,
            )
            face = [
                (0.83, top - 0.022),
                (x - 0.06, top - 0.022),
                (x - 0.107, top - 0.089),
                (0.83, top - 0.089),
            ]
            plaque(
                "Gleam",
                ceramic,
                [[(side * u, v) for u, v in face]],
                0.135,
                0.002,
                0.006,
            )
            stripe = [
                (1, top - 0.017),
                (1.093, top - 0.017),
                (0.935, top - 0.21),
                (0.849, top - 0.21),
            ]
            plaque(
                "Stripe",
                enamel,
                [[(side * u, v) for u, v in stripe]],
                0.148,
                0.003,
                0.007,
            )

    # 外周だけが残るように、内側は反対向きにする。中央にゲームの立ち絵が入る。
    plaque(
        "Bezel",
        rubber,
        [bevel(0.91, 0.182), bevel(0.711, 0.14)[::-1]],
        0.143,
        0.05,
        0.037,
    )
    plaque(
        "Glass rim",
        silver,
        [bevel(0.895, 0.175), bevel(0.735, 0.15)[::-1]],
        0.219,
        0.029,
        0.025,
    )
    plaque(
        "Border",
        gunmetal,
        [bevel(0.844, 0.159), bevel(0.753, 0.151)[::-1]],
        0.273,
        0.016,
        0.013,
    )
    plaque(
        "Inner edge",
        mint,
        [bevel(0.791, 0.16), bevel(0.76, 0.15)[::-1]],
        0.304,
        0.006,
        0.004,
    )
    for side in (-1, 1):
        for i in range(3):
            x = -0.116 + i * 0.099
            cut = [(x, 0.84), (x + 0.055, 0.84), (x + 0.097, 0.774), (x + 0.041, 0.774)]
            plaque(
                "Grip", ceramic, [[(u, side * y) for u, y in cut]], 0.315, 0.005, 0.004
            )
    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--height", type=int, default=768)
    parser.add_argument("--samples", type=int, default=384)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    OUTPUT.mkdir(parents=True, exist_ok=True)
    studio.render(
        crest(), args.height * 2, args.height, args.samples, OUTPUT / "Crest.png"
    )
