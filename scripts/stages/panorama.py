"""iPadの空に焼く、全周・仰角30度〜俯角15度の背景を制作する。"""

import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy

BASE = Path(__file__).resolve().parent
sys.path[:0] = [str(BASE), str(BASE.parent)]
land = importlib.import_module("land")


def highlights(scene, world):
    tree = bpy.data.node_groups.new("Bloom", "CompositorNodeTree")
    scene.compositing_node_group = tree
    tree.interface.new_socket(
        name="Image", in_out="OUTPUT", socket_type="NodeSocketColor"
    )
    source = tree.nodes.new("CompositorNodeRLayers")
    output = tree.nodes.new("NodeGroupOutput")
    glare = tree.nodes.new("CompositorNodeGlare")
    glare.inputs["Type"].default_value = "Fog Glow"
    glare.inputs["Quality"].default_value = "Low"
    glare.inputs["Threshold"].default_value = 0.75 if world == "Falls" else 1.4
    glare.inputs["Strength"].default_value = 0.54 if world == "Falls" else 0.34
    glare.inputs["Size"].default_value = 0.61
    tree.links.new(source.outputs["Image"], glare.inputs["Image"])
    tree.links.new(glare.outputs["Image"], output.inputs["Image"])


def render(args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    stage = importlib.import_module(args.world.lower())
    stage.build(scene)
    camera = bpy.data.cameras.new("Horizon")
    scene.camera = land.label_object("Horizon", camera, (0, 0, 2.1))
    scene.camera.rotation_euler = (math.pi / 2, 0, -math.radians(args.angle))
    camera.clip_end = 8000
    if args.card:
        # 選択画面の札は横長なので、地面より建物と空に高さを使う。
        azimuth, pitch, field = {
            "Grassland": (-4, 9, 68),
            "Ruins": (-4, 7, 61),
            "Falls": (0, 7, 67),
        }[args.world]
        scene.camera.rotation_euler = (
            math.radians(90 + pitch),
            0,
            -math.radians(azimuth),
        )
        camera.type = "PERSP"
        camera.angle = math.radians(field)
    elif args.field:
        camera.type = "PERSP"
        camera.angle = math.radians(args.field)
    else:
        camera.type = "PANO"
        camera.panorama_type = "EQUIRECTANGULAR"
        camera.latitude_min = math.radians(-15)
        camera.latitude_max = math.radians(30)
    scene.render.engine = "CYCLES"
    scene.cycles.samples = args.samples
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 4
    scene.cycles.volume_step_rate = 1.25
    scene.cycles.volume_max_steps = 96
    scene.cycles.diffuse_bounces = 2
    scene.cycles.glossy_bounces = 2
    scene.cycles.adaptive_threshold = 0.025
    scene.cycles.sample_clamp_indirect = 4
    scene.render.resolution_x = args.width
    scene.render.resolution_y = (
        args.width * 2 // 5 if args.card else args.width // (2 if args.field else 8)
    )
    scene.render.resolution_percentage = 100
    scene.render.image_settings.color_mode = "RGB"
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = 0.13
    if args.flow:
        from flow import configure_pass

        configure_pass(scene)
    elif args.world != "Grassland":
        highlights(scene, args.world)
    scene.render.filepath = str(args.output)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("world", choices=["Grassland", "Ruins", "Falls"])
    parser.add_argument("--width", type=int, default=4096)
    parser.add_argument("--field", type=float, default=0)
    parser.add_argument("--card", action="store_true")
    parser.add_argument("--flow", action="store_true")
    parser.add_argument("--angle", type=float, default=0)
    parser.add_argument("--samples", type=int, default=8)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    if args.flow and (args.world != "Falls" or args.card or args.field):
        parser.error("--flow requires the Falls panorama")
    render(args)
