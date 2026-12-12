"""iPadの空に焼く、全周・仰角30度〜俯角15度の背景を制作する。"""

import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

BASE = Path(__file__).resolve().parent
sys.path[:0] = [str(BASE), str(BASE.parent)]
land = importlib.import_module("land")


def illuminate(scene, world):
    sky = bpy.data.worlds.new("Afternoon")
    scene.world = sky
    nodes = sky.node_tree.nodes
    links = sky.node_tree.links
    source = nodes.new("ShaderNodeTexSky")
    source.sky_type = "MULTIPLE_SCATTERING"
    source.sun_elevation = math.radians(25)
    source.sun_rotation = math.radians(54)
    source.sun_disc = False
    source.altitude = 600
    background = nodes["Background"]
    coordinates = nodes.new("ShaderNodeTexCoord")
    mapping = nodes.new("ShaderNodeVectorMath")
    mapping.operation = "MULTIPLY"
    mapping.inputs[1].default_value = (1, 1, 5)
    links.new(coordinates.outputs["Normal"], mapping.inputs[0])
    cloud = nodes.new("ShaderNodeTexNoise")
    cloud.inputs["Scale"].default_value = 3
    cloud.inputs["Roughness"].default_value = 0.64
    cloud.inputs["Detail"].default_value = 7
    links.new(mapping.outputs[0], cloud.inputs["Vector"])
    density = nodes.new("ShaderNodeValToRGB")
    density.color_ramp.elements[0].position = 0.505
    density.color_ramp.elements[1].position = 0.655
    links.new(cloud.outputs[0], density.inputs["Fac"])
    daylight = nodes.new("ShaderNodeMixRGB")
    links.new(density.outputs[0], daylight.inputs[0])
    links.new(source.outputs[0], daylight.inputs[1])
    daylight.inputs[2].default_value = (10, 9.4, 8.9, 1)
    links.new(daylight.outputs[0], background.inputs["Color"])
    background.inputs["Strength"].default_value = 0.126
    lamp = bpy.data.lights.new("Late sun", "SUN")
    lamp.energy = 5.35 if world == "Grassland" else 4.9
    lamp.angle = math.radians(2.4)
    lamp.color = (1, 0.804, 0.526)
    sun = land.label_object("Sun", lamp)
    sun.rotation_euler = Vector((0.58, 0.79, -0.81)).to_track_quat("-Z", "Y").to_euler()


def haze():
    # 奥の山や建物にだけ空気の層を加え、人物の輪郭と同じ強さにならないようにする。
    for mat in bpy.data.materials:
        if mat.name.startswith("Vista") or not mat.node_tree:
            continue
        nodes = mat.node_tree.nodes
        links = mat.node_tree.links
        if "Material Output" not in nodes:
            continue
        target = nodes["Material Output"].inputs["Surface"]
        if not target.is_linked:
            continue
        base = target.links[0].from_socket
        path = nodes.new("ShaderNodeLightPath")
        shade = nodes.new("ShaderNodeMath")
        shade.operation = "MULTIPLY"
        links.new(path.outputs["Ray Length"], shade.inputs[0])
        links.new(path.outputs["Is Camera Ray"], shade.inputs[1])
        falloff = nodes.new("ShaderNodeMapRange")
        links.new(shade.outputs[0], falloff.inputs["Value"])
        falloff.inputs["From Min"].default_value = 8
        falloff.inputs["From Max"].default_value = 463
        falloff.inputs["To Max"].default_value = 0.84
        glow = nodes.new("ShaderNodeEmission")
        glow.inputs["Color"].default_value = (0.675, 0.64, 0.61, 1)
        mix = nodes.new("ShaderNodeMixShader")
        links.new(falloff.outputs[0], mix.inputs[0])
        links.new(base, mix.inputs[1])
        links.new(glow.outputs[0], mix.inputs[2])
        links.new(mix.outputs[0], target)


def render(args):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    illuminate(scene, args.world)
    pal = land.Palette()
    stage = importlib.import_module(args.world.lower())
    if args.flow:
        stage.build(pal, flow=True)
    else:
        stage.build(pal)
        haze()
    camera = bpy.data.cameras.new("Horizon")
    scene.camera = land.label_object("Horizon", camera, (0, 0, 2.1))
    scene.camera.rotation_euler = (math.pi / 2, 0, -math.radians(args.angle))
    camera.clip_end = 1600
    if args.card:
        # 選択画面の札は横長なので、地面より建物と空に高さを使う。
        azimuth, pitch, field = {
            "Grassland": (-10, 5.5, 72),
            "Ruins": (0, 3.6, 60),
            "Falls": (0, 5.5, 71),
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
    scene.cycles.diffuse_bounces = 2
    scene.cycles.glossy_bounces = 2
    scene.cycles.adaptive_threshold = 0.008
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
