"""主人公の3Dモデルからアプリアイコンを描く。

実行: Blender -b -t 3 --python scripts/render_app_icon.py
本番: Blender -b -t 3 --python scripts/render_app_icon.py -- --design portrait --size 1024 --samples 96
"""

import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Euler, Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import generate_actors as actor

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/ArtDirection/AppIcon"
DESIGNS = {
    "portrait": {
        "camera": (0.57, 1.76, 2.72),
        "target": (0.007, 1.577, 0.059),
        "lens": 73,
        "body": (0, -4, 5),
        "head": (-4, 2, -9),
        "arms": {},
        "background": ((0.026, 0.068, 0.24), (0.064, 0.645, 0.97)),
    },
    "hello": {
        "camera": (-0.64, 1.95, 2.21),
        "target": (-0.14, 1.76, 0.09),
        "lens": 64,
        "body": (4, 6, 13),
        "head": (0, -3, -19),
        "arms": {"Left": ((-0.82, 0.43, 0.25), (-0.29, 0.96, 0.53))},
        "background": ((0.77, 0.18, 0.04), (1.0, 0.66, 0.30)),
    },
    "victory": {
        "camera": (0.45, 1.53, 2.35),
        "target": (-0.04, 1.69, 0.02),
        "lens": 59,
        "body": (5, -10, -13),
        "head": (-8, 4, 19),
        "arms": {
            "Left": ((-0.65, 0.20, 0.38), (-0.04, 0.97, 0.40)),
            "Right": ((0.67, 0.49, 0.22), (0.21, 0.94, 0.38)),
        },
        "background": ((0.71, 0.10, 0.023), (1.0, 0.56, 0.15)),
    },
    "charge": {
        "camera": (0.99, 1.65, 1.82),
        "target": (0.06, 1.67, 0.13),
        "lens": 65,
        "body": (14, -12, -9),
        "head": (-15, 7, 27),
        "arms": {
            "Left": ((-0.72, -0.30, -0.66), (0.12, 0.52, 0.38)),
            "Right": ((0.45, -0.18, 0.86), (0.52, 0.46, 0.72)),
        },
        "background": ((0.70, 0.12, 0.04), (1.0, 0.48, 0.20)),
    },
}


def build_hero(name):
    design = DESIGNS[name]
    actor.hero()
    pivots = {group: actor.blender(point) for group, (_, point) in actor.pivots.items()}
    rotations = {
        name: Euler(tuple(math.radians(angle) for angle in design[key]))
        .to_matrix()
        .to_4x4()
        for name, key in (("Body", "body"), ("Head", "head"))
    }
    pivots["Body"] = actor.blender((0, 1.27, 0))
    for side, (upper, lower) in design["arms"].items():
        arm = side + "Arm"
        forearm = side + "Forearm"
        elbow_to_fist = actor.blender(
            (0.054 if side == "Right" else -0.054, -0.214, 0.053)
        )
        upper_rotation = (pivots[forearm] - pivots[arm]).rotation_difference(
            actor.blender(upper)
        )
        lower_rotation = elbow_to_fist.rotation_difference(actor.blender(lower))
        rotations[arm] = upper_rotation.to_matrix().to_4x4()
        rotations[forearm] = (
            (upper_rotation.inverted() @ lower_rotation).to_matrix().to_4x4()
        )

    # 帽子と両目も頭部と一緒に動かす。
    poses = {}
    for group, (parent, _) in actor.pivots.items():
        parent_pose = poses[parent] if parent else Matrix.Identity(4)
        if group in rotations:
            pivot = pivots[group]
            poses[group] = (
                parent_pose
                @ Matrix.Translation(pivot)
                @ rotations[group]
                @ Matrix.Translation(-pivot)
            )
        else:
            poses[group] = parent_pose

    bpy.context.view_layer.update()
    for group, _, obj in actor.parts:
        if group.startswith("Wear") and group not in {"Wear01", "Wear52"}:
            obj.hide_render = True
        rest = obj.matrix_world
        if name == "hello" and group == "LeftForearm":
            rest = greeting_hand(obj, rest)
        obj.matrix_world = poses[group] @ rest


def greeting_hand(obj, rest):
    name = obj.name.split(".")[0]
    glove_center = -0.392
    if name == "Glove finger":
        # 指の根元を手袋の中に残して、指先が上へ開く形にする。
        center_x = sum((rest @ vertex.co).x for vertex in obj.data.vertices) / len(
            obj.data.vertices
        )
        spread = (center_x - glove_center) * 0.58
        finger_root = Vector((center_x, -0.089, 0.865))
        extend = Matrix.Diagonal((1, 1, 1.76, 1))
        return (
            Matrix.Translation(Vector((spread, 0.017, -0.026)) + finger_root)
            @ extend
            @ Matrix.Translation(-finger_root)
            @ rest
        )
    if name == "Glove thumb":
        return Matrix.Translation((0.032, 0.015, -0.011)) @ rest
    if name == "Glove knuckle":
        return Matrix.Translation((0, 0.024, -0.017)) @ rest
    return rest


def backdrop(camera, colors):
    bpy.ops.mesh.primitive_plane_add(size=6)
    plane = bpy.context.object
    plane.name = "Orange studio sweep"
    plane.matrix_world = camera.matrix_world @ Matrix.Translation((0, 0, -7))

    material = bpy.data.materials.new("Orange studio sweep")
    plane.data.materials.append(material)
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    uv = nodes.new("ShaderNodeTexCoord")
    distance = nodes.new("ShaderNodeVectorMath")
    distance.operation = "DISTANCE"
    distance.inputs[1].default_value = (0.42, 0.60, 0)
    links.new(uv.outputs["UV"], distance.inputs[0])
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "EASE"
    ramp.color_ramp.elements[0].position = 0.025
    ramp.color_ramp.elements[0].color = (*colors[1], 1)
    ramp.color_ramp.elements[1].position = 0.31
    ramp.color_ramp.elements[1].color = (*colors[0], 1)
    links.new(distance.outputs["Value"], ramp.inputs["Fac"])
    emission = nodes.new("ShaderNodeEmission")
    links.new(ramp.outputs["Color"], emission.inputs["Color"])
    links.new(emission.outputs[0], nodes["Material Output"].inputs["Surface"])
    plane.visible_diffuse = False
    plane.visible_glossy = False
    plane.visible_shadow = False


def render(name, size, samples):
    design = DESIGNS[name]
    actor.clear()
    build_hero(name)
    target = actor.blender(design["target"])
    bpy.ops.object.camera_add(location=actor.blender(design["camera"]))
    camera = bpy.context.object
    camera.data.lens = design["lens"]
    camera.rotation_euler = (
        (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    )
    bpy.context.view_layer.update()
    backdrop(camera, design["background"])

    for at, power, width, height, color in (
        ((0.02, -0.055, 1.5), 52, 1.62, 1.56, (1.0, 0.91, 0.84)),
        ((-1.46, 1.85, 1.21), 152, 1.65, 0.42, (1.0, 0.91, 0.83)),
        ((1.50, 0.32, 0.22), 36, 0.21, 1.54, (0.58, 0.73, 1.0)),
        ((0.82, 0.81, -1.32), 156, 0.75, 0.92, (1.0, 0.53, 0.23)),
        ((-0.59, 0.17, -0.82), 48, 0.48, 0.62, (0.52, 0.72, 1.0)),
    ):
        bpy.ops.object.light_add(type="AREA", location=target + actor.blender(at))
        light = bpy.context.object
        light.rotation_euler = (
            (target - light.location).to_track_quat("-Z", "Y").to_euler()
        )
        light.data.shape = "RECTANGLE"
        light.data.size = width
        light.data.size_y = height
        light.data.energy = power
        light.data.color = color

    scene = bpy.context.scene
    scene.camera = camera
    background = scene.world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (0.39, 0.44, 0.52, 1)
    background.inputs["Strength"].default_value = 0.20
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(OUTPUT / f"{name}-{size}.png")
    bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--design", choices=DESIGNS)
    parser.add_argument("--size", type=int, default=384)
    parser.add_argument("--samples", type=int, default=24)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )
    OUTPUT.mkdir(parents=True, exist_ok=True)
    actor.courier_colors()
    for name in (args.design,) if args.design else DESIGNS:
        render(name, args.size, args.samples)


if __name__ == "__main__":
    main()
