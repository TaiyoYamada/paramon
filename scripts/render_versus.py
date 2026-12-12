"""斜体の切り文字で対戦開始の金属バッジをつくる。"""

import argparse
import importlib
import sys
from pathlib import Path

import bpy

SCRIPTS = Path(__file__).resolve().parent
sys.path.insert(0, str(SCRIPTS))
keys = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque
ROOT = SCRIPTS.parent
PREVIEW = ROOT / "Logs/ArtDirection/Versus/Versus.png"
RESOURCE = ROOT / "Assets/Game/Presentation/Resources/Versus.png"

V = [
    (-.92, .97), (-.28, .97), (-.03, -.29), (.35, .97),
    (.92, .97), (.29, -.97), (-.33, -.97),
]
S = [
    (-.62, .97), (.63, .97), (.83, .77), (.83, .42), (.29, .42),
    (.29, .49), (-.26, .49), (-.31, .44), (-.31, .27), (-.25, .22),
    (.59, .22), (.83, -.02), (.83, -.71), (.57, -.97), (-.62, -.97),
    (-.85, -.74), (-.85, -.42), (-.30, -.42), (-.30, -.48),
    (.20, -.48), (.27, -.41), (.27, -.24), (.21, -.19), (-.62, -.19),
    (-.86, .05), (-.86, .72),
]


def versus():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop")
    scene.world.color = (.14, .16, .20)
    keys.studio(scene, False)
    camera = scene.camera
    camera.location = (.20, -1.30, 10)
    camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = 5.98

    sole = keys.finish("Charcoal", "171B24", .29, .34, "343D47")
    cut = keys.finish("Brushed steel", "617181", .74, .29, "C8D1CE")
    collar = keys.finish("Gunmetal", "141C29", .55, .29, "354451")
    face = keys.finish("Ivory enamel", "B6A99B", .24, .28, "FFF3D8", .31)
    orange = keys.finish("Copper enamel", "E94706", .36, .28, "FFB126", .25)
    mint = keys.finish("Mint enamel", "087C75", .29, .26, "81F9D1", .27)
    gold = keys.finish("Brass", "F67A12", .46, .29, "FFDD77", .24)

    # 厚みのある炭色の縁で、明るい背景でも文字の形を保つ。
    for letter, outline, center in (("V", V, -1.07), ("S", S, 1.04)):
        points = [(center + x + .23 * y, y + .075 * center) for x, y in outline]
        plaque(letter + " foot", sole, [points], -.13, .125, .14)
        plaque(letter + " edge", cut, [points], .014, .054, .115)
        plaque(letter + " collar", collar, [points], .101, .053, .085)
        plaque(letter + " face", face, [points], .190, .053, .040)

    bolt = [
        (.43, 1.64), (-.20, .21), (.24, .21), (-.47, -1.52),
        (.58, -.02), (.12, -.02),
    ]
    plaque("Lightning casting", sole, [bolt], -.37, .082, .050)
    plaque("Lightning face", gold, [bolt], -.268, .043, .028)

    for name, paint, points in (
        ("Copper wing", orange, [(-2.62, -.91), (-1.72, -.58), (-1.23, -.59), (-1.74, -.88), (-2.43, -1.03)]),
        ("Copper streak", orange, [(-2.35, -1.19), (-1.47, -.93), (-1.22, -.94), (-1.54, -1.11)]),
        ("Mint wing", mint, [(1.20, .61), (1.74, .90), (2.62, 1.12), (2.43, .92), (1.72, .62)]),
        ("Mint streak", mint, [(1.53, 1.12), (1.83, 1.30), (2.35, 1.39), (1.92, 1.18)]),
    ):
        plaque(name + " casting", sole, [points], -.35, .070, .040)
        plaque(name, paint, [points], -.252, .041, .021)

    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", action="store_true")
    parser.add_argument("--samples", type=int, default=64)
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    output = PREVIEW if options.preview else RESOURCE
    output.parent.mkdir(parents=True, exist_ok=True)
    width = 360 if options.preview else 1200
    keys.render(versus(), width, width * 2 // 3, options.samples, output)
