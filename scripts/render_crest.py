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
        (flat, width), (-flat, width), (-width, flat), (-width, -flat),
        (-flat, -width), (flat, -width), (width, -flat), (width, flat),
    ]


def crest():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Podium")
    scene.world.color = (.13, .16, .19)
    studio.studio(scene, False)
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = 4
    rubber = studio.finish("Edge", "0C0D18", .17, .51)
    gunmetal = studio.finish("Socket", "343A4E", .81, .28, "535F74", .11)
    silver = studio.finish("Aluminum", "A9BED2", .87, .25, "B5CEED", .32)
    ceramic = studio.finish("Ceramic", "FCF1DF", .36, .29, "FFFCE2", .24)
    enamel = studio.finish("Enamel", "124443", .25, .32, "1D8E9B", .29)
    mint = studio.finish("Insert", "58E4C1", .34, .24, "49EAC5", .73)
    for side in (-1, 1):
        for i in range(3):
            x = 1.88 - .22 * i
            top = .52 - .32 * i
            outline = [(.81, top), (x, top), (x - .187, top - .228), (.81, top - .228)]
            plaque("Feather", rubber, [[(side * u, v) for u, v in outline]], .026, .02, .036)
            plaque("Blade", silver, [[(side * u, v) for u, v in outline]], .091, .016, .025)
            face = [(.83, top-.022), (x-.06, top-.022), (x-.107, top-.089), (.83, top-.089)]
            plaque("Gleam", ceramic, [[(side * u, v) for u, v in face]], .135, .002, .006)
            stripe = [(1, top-.017), (1.093, top-.017), (.935, top-.21), (.849, top-.21)]
            plaque("Stripe", enamel, [[(side * u, v) for u, v in stripe]], .148, .003, .007)

    # 外周だけが残るように、内側は反対向きにする。中央にゲームの立ち絵が入る。
    plaque("Bezel", rubber, [bevel(.91, .182), bevel(.711, .14)[::-1]], .143, .05, .037)
    plaque("Glass rim", silver, [bevel(.895, .175), bevel(.735, .15)[::-1]], .219, .029, .025)
    plaque("Border", gunmetal, [bevel(.844, .159), bevel(.753, .151)[::-1]], .273, .016, .013)
    plaque("Inner edge", mint, [bevel(.791, .16), bevel(.76, .15)[::-1]], .304, .006, .004)
    for side in (-1, 1):
        for i in range(3):
            x = -.116 + i * .099
            cut = [(x, .84), (x+.055, .84), (x+.097, .774), (x+.041, .774)]
            plaque("Grip", ceramic, [[(u, side * y) for u, y in cut]], .315, .005, .004)
    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--height", type=int, default=768)
    parser.add_argument("--samples", type=int, default=384)
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:])
    OUTPUT.mkdir(parents=True, exist_ok=True)
    studio.render(crest(), args.height * 2, args.height, args.samples, OUTPUT / "Crest.png")
