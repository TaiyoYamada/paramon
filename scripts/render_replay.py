"""リプレイの操作卓を透過PNGに撮影する。"""

import argparse
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_gauges import octagon
from render_keys import finish, render, studio

ROOT = Path(__file__).resolve().parents[1]
PREVIEW = ROOT / "Logs/ArtDirection/ReplayDesk/ReplayDesk.png"
RESOURCE = ROOT / "Assets/Game/Presentation/Resources/ReplayDesk.png"
WIDTH = 1144
HEIGHT = 255
UNIT = 0.007


def shell(name, layers, materials):
    vertices = []
    for x, y, width, height, cut, depth, _ in layers:
        vertices.extend(
            ((px - WIDTH / 2) * UNIT, (HEIGHT / 2 - py) * UNIT, depth * UNIT)
            for px, py in reversed(octagon(x, y, width, height, cut))
        )

    corners = 8
    faces = [tuple(reversed(range(corners)))]
    for layer in range(len(layers) - 1):
        for corner in range(corners):
            a = layer * corners + corner
            b = layer * corners + (corner + 1) % corners
            faces.append((a, b, b + corners, a + corners))
    faces.append(tuple(range(len(vertices) - corners, len(vertices))))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    for material in materials:
        mesh.materials.append(material)
    for face in mesh.polygons[1:-1]:
        face.material_index = layers[(face.index - 1) // corners][6]
    mesh.polygons[-1].material_index = layers[-1][6]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def recess(case, name, layers, materials):
    tool = shell(name, layers, materials)
    carve = case.modifiers.new(name, "BOOLEAN")
    carve.operation = "DIFFERENCE"
    carve.material_mode = "TRANSFER"
    carve.object = tool
    tool.hide_render = True


def replay_desk():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Workshop")
    scene.world.color = (0.09, 0.105, 0.12)
    studio(scene, False)
    scene.camera.location = (0, 0, 10)
    scene.camera.rotation_euler = (0, 0, 0)
    scene.camera.data.ortho_scale = WIDTH * UNIT
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 3

    gasket = finish("Rubber seal", "13151A", 0.06, 0.66)
    side = finish("Dark alloy", "303238", 0.48, 0.46)
    rim = finish("Machined alloy", "545758", 0.65, 0.37)
    lip = finish("Inner lip", "24272C", 0.27, 0.54)
    face = finish("Graphite deck", "282A2F", 0.06, 0.76, "303237")
    glass = finish("Smoked display glass", "0D151E", 0.02, 0.67, clear=0.015)
    glass.node_tree.nodes.get("Principled BSDF").inputs[
        "Specular IOR Level"
    ].default_value = 0.09
    glass_seal = finish("Display seal", "0B0F15", 0.1, 0.71)
    well = finish("Dark milled recess", "131518", 0.04, 0.75)
    bevel = finish("Milled recess bevel", "343538", 0.52, 0.46)

    shell(
        "Rubber base",
        [
            (2, 3, 1140, 250, 14, 0, 0),
            (1, 1, 1142, 253, 14, 1.7, 0),
            (1, 1, 1142, 253, 14, 5, 0),
            (2, 2, 1140, 251, 13, 6.2, 0),
        ],
        [gasket],
    )
    case = shell(
        "Machined deck",
        [
            (2, 1, 1140, 249, 14, 4.9, 0),
            (2, 1, 1140, 249, 14, 8.8, 1),
            (3.4, 2, 1137.2, 247, 13, 11.2, 1),
            (5.6, 3.4, 1132.8, 244.2, 12, 12.7, 2),
            (7.4, 4.6, 1129.2, 241.8, 11, 13.2, 3),
        ],
        [side, rim, lip, face],
    )

    # ガラスの面は目盛りと増減記号を同じ窓に収める。
    recess(
        case,
        "Display well",
        [
            (70, 49, 1047, 104, 5, 9.7, 0),
            (70, 49, 1047, 104, 5, 11.1, 1),
            (68.4, 47.4, 1050.2, 107.2, 5.7, 12.9, 2),
            (67.8, 46.8, 1051.4, 108.4, 6, 14.2, 2),
        ],
        [glass, glass_seal, lip],
    )

    for x in (11, 1125):
        for y in (73, 89, 105, 121, 137):
            recess(
                case,
                "Film sprocket recess",
                [
                    (x + 0.6, y + 0.5, 6.8, 7, 1.1, 11.1, 0),
                    (x, y, 8, 8, 1.8, 13.3, 1),
                    (x, y, 8, 8, 1.8, 14, 1),
                ],
                [well, bevel],
            )

    recess(
        case,
        "Control bank seam",
        [
            (28.8, 180.5, 1086.4, 0.8, 0.22, 12.6, 0),
            (28, 180.15, 1088, 1.5, 0.55, 13.3, 1),
            (28, 180.15, 1088, 1.5, 0.55, 14, 1),
        ],
        [well, bevel],
    )
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", action="store_true")
    parser.add_argument("--samples", type=int)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    scale = 1 if args.preview else 3
    samples = args.samples if args.samples else (32 if args.preview else 512)
    path = PREVIEW if args.preview else RESOURCE
    path.parent.mkdir(parents=True, exist_ok=True)
    render(replay_desk(), WIDTH * scale, HEIGHT * scale, samples, path)


if __name__ == "__main__":
    main()
