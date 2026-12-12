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
    (-0.92, 0.97),
    (-0.28, 0.97),
    (-0.03, -0.29),
    (0.35, 0.97),
    (0.92, 0.97),
    (0.29, -0.97),
    (-0.33, -0.97),
]
S = [
    (-0.62, 0.97),
    (0.63, 0.97),
    (0.83, 0.77),
    (0.83, 0.42),
    (0.29, 0.42),
    (0.29, 0.49),
    (-0.26, 0.49),
    (-0.31, 0.44),
    (-0.31, 0.27),
    (-0.25, 0.22),
    (0.59, 0.22),
    (0.83, -0.02),
    (0.83, -0.71),
    (0.57, -0.97),
    (-0.62, -0.97),
    (-0.85, -0.74),
    (-0.85, -0.42),
    (-0.30, -0.42),
    (-0.30, -0.48),
    (0.20, -0.48),
    (0.27, -0.41),
    (0.27, -0.24),
    (0.21, -0.19),
    (-0.62, -0.19),
    (-0.86, 0.05),
    (-0.86, 0.72),
]


def versus():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop")
    scene.world.color = (0.14, 0.16, 0.20)
    keys.studio(scene, False)
    camera = scene.camera
    camera.location = (0.20, -1.30, 10)
    camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.ortho_scale = 5.98

    sole = keys.finish("Charcoal", "171B24", 0.29, 0.34, "343D47")
    cut = keys.finish("Brushed steel", "617181", 0.74, 0.29, "C8D1CE")
    collar = keys.finish("Gunmetal", "141C29", 0.55, 0.29, "354451")
    face = keys.finish("Ivory enamel", "B6A99B", 0.24, 0.28, "FFF3D8", 0.31)
    orange = keys.finish("Copper enamel", "E94706", 0.36, 0.28, "FFB126", 0.25)
    mint = keys.finish("Mint enamel", "087C75", 0.29, 0.26, "81F9D1", 0.27)
    gold = keys.finish("Brass", "F67A12", 0.46, 0.29, "FFDD77", 0.24)

    # 厚みのある炭色の縁で、明るい背景でも文字の形を保つ。
    for letter, outline, center in (("V", V, -1.07), ("S", S, 1.04)):
        points = [(center + x + 0.23 * y, y + 0.075 * center) for x, y in outline]
        plaque(letter + " foot", sole, [points], -0.13, 0.125, 0.14)
        plaque(letter + " edge", cut, [points], 0.014, 0.054, 0.115)
        plaque(letter + " collar", collar, [points], 0.101, 0.053, 0.085)
        plaque(letter + " face", face, [points], 0.190, 0.053, 0.040)

    bolt = [
        (0.43, 1.64),
        (-0.20, 0.21),
        (0.24, 0.21),
        (-0.47, -1.52),
        (0.58, -0.02),
        (0.12, -0.02),
    ]
    plaque("Lightning casting", sole, [bolt], -0.37, 0.082, 0.050)
    plaque("Lightning face", gold, [bolt], -0.268, 0.043, 0.028)

    for name, paint, points in (
        (
            "Copper wing",
            orange,
            [
                (-2.62, -0.91),
                (-1.72, -0.58),
                (-1.23, -0.59),
                (-1.74, -0.88),
                (-2.43, -1.03),
            ],
        ),
        (
            "Copper streak",
            orange,
            [(-2.35, -1.19), (-1.47, -0.93), (-1.22, -0.94), (-1.54, -1.11)],
        ),
        (
            "Mint wing",
            mint,
            [(1.20, 0.61), (1.74, 0.90), (2.62, 1.12), (2.43, 0.92), (1.72, 0.62)],
        ),
        ("Mint streak", mint, [(1.53, 1.12), (1.83, 1.30), (2.35, 1.39), (1.92, 1.18)]),
    ):
        plaque(name + " casting", sole, [points], -0.35, 0.070, 0.040)
        plaque(name, paint, [points], -0.252, 0.041, 0.021)

    return scene


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", action="store_true")
    parser.add_argument("--samples", type=int, default=64)
    options = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    output = PREVIEW if options.preview else RESOURCE
    output.parent.mkdir(parents=True, exist_ok=True)
    width = 360 if options.preview else 1200
    keys.render(versus(), width, width * 2 // 3, options.samples, output)
