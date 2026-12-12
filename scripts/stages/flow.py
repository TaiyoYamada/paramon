"""滝の遮蔽込みの被覆率、落下時間（6秒で1）、筋ごとの位相をRGBに焼く。

縁と霧では、GとBもRと同じ割合で弱まる。
"""

import math
from random import Random

import bpy

ATTRIBUTE = "river_flow"
ENCODED_SECONDS = 6


def mark_streams(mesh, vertices, stream_count, rows, columns, seed):
    colors = mesh.color_attributes.new(ATTRIBUTE, "FLOAT_COLOR", "POINT")
    phases = Random(seed + 8000)
    values = []
    for stream in range(stream_count):
        start = stream * rows * columns
        phase = phases.random()
        for row in range(rows):
            for column in range(columns):
                lip = vertices[start + column].z
                drop = max(0, lip - vertices[start + row * columns + column].z)
                time = min(1, math.sqrt(2 * drop / 9.81) / ENCODED_SECONDS)
                values.extend((1, time, phase, 1))
    colors.data.foreach_set("color", values)


def configure_pass(scene):
    for material in bpy.data.materials:
        if not material.node_tree:
            continue
        nodes = material.node_tree.nodes
        links = material.node_tree.links
        output = nodes["Material Output"]
        if output.inputs["Volume"].is_linked:
            # 飛沫の霧は後ろの水を弱める。霧自身の光はマスクに入れない。
            volume = output.inputs["Volume"].links[0].from_node
            density = volume.inputs["Density"].links[0].from_socket
            absorption = nodes.new("ShaderNodeVolumeAbsorption")
            absorption.inputs["Color"].default_value = (0, 0, 0, 1)
            links.new(density, absorption.inputs["Density"])
            links.new(absorption.outputs[0], output.inputs["Volume"])
            continue
        # 滝以外の表面には属性がないので、手前の遮蔽物が黒になる。
        attribute = nodes.new("ShaderNodeAttribute")
        attribute.attribute_name = ATTRIBUTE
        emission = nodes.new("ShaderNodeEmission")
        links.new(attribute.outputs["Color"], emission.inputs["Color"])
        links.new(emission.outputs[0], output.inputs["Surface"])

    scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0
    scene.cycles.max_bounces = 0
    scene.cycles.use_adaptive_sampling = False
    scene.cycles.use_denoising = False
    scene.view_settings.view_transform = "Raw"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0
    scene.render.image_settings.color_depth = "8"
    scene.render.dither_intensity = 0
