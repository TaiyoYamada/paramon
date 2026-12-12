"""エネルギー補充と特技の記章を、左から順に透過PNGへ書き出す。"""

import argparse
import math
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from render_conditions import studio
from render_keys import finish, render, rgb
from render_mark import plaque

OUTPUT = (
    Path(__file__).resolve().parents[1]
    / "Logs/ArtDirection/BattleBadges/BattleBadges.png"
)
CELL = 2.48


def battery():
    graphite = finish("Graphite shell", "222733", 0.38, 0.31, "444F5E", 0.3)
    silver = finish("Polished battery rim", "8794A4", 0.58, 0.23, "EFF3F3", 0.3)
    black = finish("Smoked gauge", "111621", 0.15, 0.42)
    gold = finish("Gold charge", "F9870B", 0.21, 0.25, "FFCF50", 0.36)
    shader = gold.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Emission Color"].default_value = rgb("FFAA20")
    shader.inputs["Emission Strength"].default_value = 0.34

    parts = [
        ("Positive terminal", 0.80, 0.24, 0.35, 0.10, -0.01, 0.12, 0.039, silver),
        ("Grip", -0.10, 1.76, 1.22, 0.23, 0, 0.115, 0.058, graphite),
        ("Silver rim", -0.10, 1.69, 1.14, 0.22, 0.12, 0.051, 0.041, silver),
        ("Gauge well", -0.10, 1.48, 0.93, 0.15, 0.20, 0.027, 0.026, black),
    ]
    for index, x in enumerate((-0.57, -0.10, 0.37), 1):
        parts.append(
            (f"Charge bar {index}", x, 0.32, 0.67, 0.08, 0.25, 0.033, 0.023, gold)
        )

    for name, x, width, height, radius, z, depth, bevel, material in parts:
        outline = []
        for corner, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            for step in range(9):
                angle = (corner + step / 8) * math.pi / 2
                px = x + sx * (width / 2 - radius) + radius * math.cos(angle)
                py = sy * (height / 2 - radius) + radius * math.sin(angle)
                outline.append((px, py))
        obj = plaque(name, material, [outline], z, depth, bevel)
        obj.location.x = -CELL / 2
        obj.rotation_euler.z = math.radians(10)


def special():
    edge = finish("Deep jade edge", "147464", 0.42, 0.23, "49CBAA", 0.40)
    facet_colors = (
        "C8FFE5",
        "66E8C0",
        "288C7C",
        "A0F6D4",
        "61DBB9",
        "27978C",
        "89EFC1",
        "DBFFED",
    )
    sparkle = finish("Mint glint", "75DBB5", 0.17, 0.23, "DFFFF2", 0.42)
    outline = [
        (0, 0.99),
        (-0.24, 0.28),
        (-0.79, 0),
        (-0.24, -0.25),
        (0, -0.95),
        (0.24, -0.25),
        (0.79, 0),
        (0.24, 0.28),
    ]
    center_x = CELL / 2 - 0.025
    gem_outline = [(x * 0.92, y * 0.92) for x, y in outline]
    backing = plaque("Jade perimeter", edge, [gem_outline], 0, 0.093, 0.052)
    backing.location.x = center_x

    # 山の頂点をずらし、光の当たり方が違う8つの面を作る。
    vertices = [(x * 0.98, y * 0.98, 0.108) for x, y in gem_outline]
    vertices.append((-0.055, 0.077, 0.34))
    faces = [
        (index, (index + 1) % len(outline), len(outline))
        for index in range(len(outline))
    ]
    mesh = bpy.data.meshes.new("Cut jade")
    mesh.from_pydata(vertices, [], faces)
    gem = bpy.data.objects.new("Cut jade", mesh)
    gem.location.x = center_x
    bpy.context.collection.objects.link(gem)
    for index, color in enumerate(facet_colors):
        mesh.materials.append(
            finish(f"Jade facet {index + 1}", color, 0.2, 0.21, clear=0.42)
        )
        mesh.polygons[index].material_index = index

    for x, y, scale in ((0.69, 0.62, 0.23), (-0.66, -0.59, 0.15)):
        points = [(x + px * scale, y + py * scale) for px, py in outline]
        glint = plaque("Mint glint", sparkle, [points], 0.08, 0.04, 0.019)
        glint.location.x = center_x


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--size", type=int, default=768)
    parser.add_argument("--samples", type=int, default=384)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )

    scene = studio((0, -1.18, 10), (0, 0, 0.07), CELL * 2)
    battery()
    special()
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    render(scene, 2 * args.size, args.size, args.samples, OUTPUT)


if __name__ == "__main__":
    main()
