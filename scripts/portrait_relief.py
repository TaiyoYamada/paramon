"""試合と同じ彫りの4チャンネルを図鑑撮影の光にも反映する。"""

from pathlib import Path

import bpy

CHANNELS = (
    {1, 2, 5, 6, 11, 14, 21, 22, 23, 24},
    {3, 9, 16, 17, 20},
    {4, 8, 15, 18, 25, 26, 27, 30},
    {7, 10, 12, 13, 19, 28, 29},
)


def apply(species, parts):
    channel = next(i for i, ids in enumerate(CHANNELS) if species in ids)
    art = (
        Path(__file__).resolve().parents[1]
        / "Assets/Game/Actors/Resources/RivalRelief.png"
    )
    relief = bpy.data.images.load(str(art), check_existing=True)
    relief.colorspace_settings.name = "Non-Color"
    relief.alpha_mode = "CHANNEL_PACKED"
    if species == 1:
        rock = bpy.data.images.load(
            str(art.with_name("rock_face_diff_1k.jpg")), check_existing=True
        )
    copies = {}
    for group, mat, obj in parts:
        if (
            mat in ("black", "visor", "blue", "lime", "pink", "amber")
            or mat.startswith("iris_")
            or "Lid" in group
            or group.startswith("Screen")
        ):
            continue
        if mat == "porcelain" and group == "Head" and species not in (5, 8, 26):
            continue
        basalt = species == 1 and (
            mat == "stone" or (mat == "slate" and group != "Head")
        )
        calm_face = species in (2, 3, 16) and group in ("Head", "Jaw")
        key = mat, basalt, calm_face
        if key in copies:
            obj.data.materials[0] = copies[key]
            continue
        material = obj.data.materials[0].copy()
        copies[key] = material
        obj.data.materials[0] = material
        nodes, links = material.node_tree.nodes, material.node_tree.links
        shader = nodes.get("Principled BSDF")
        geom = nodes.new("ShaderNodeNewGeometry")
        mapping = nodes.new("ShaderNodeMapping")
        mapping.inputs["Scale"].default_value = (1.52, 1.52, 1.52)
        links.new(geom.outputs["Position"], mapping.inputs["Vector"])
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = rock if basalt else relief
        texture.projection = "BOX"
        texture.projection_blend = 0.44
        links.new(mapping.outputs["Vector"], texture.inputs["Vector"])
        rgb = nodes.new("ShaderNodeSeparateColor")
        links.new(texture.outputs["Color"], rgb.inputs["Color"])
        sample = texture.outputs["Alpha"] if channel == 3 else rgb.outputs[channel]
        if basalt:
            mapping.inputs["Scale"].default_value = (0.82, 0.82, 0.82)
            sample = rgb.outputs[0]
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Distance"].default_value = (
            0.0009 if calm_face else 0.012 if basalt else 0.004
        )
        bump.inputs["Strength"].default_value = 0.51
        links.new(sample, bump.inputs["Height"])
        links.new(bump.outputs["Normal"], shader.inputs["Normal"])
        tint = nodes.new("ShaderNodeMixRGB")
        tint.inputs[1].default_value = tuple(
            c * (0.89 if calm_face else 0.58) for c in material.diffuse_color[:3]
        ) + (1,)
        tint.inputs[2].default_value = tuple(
            c * (1.11 if calm_face else 1.42) for c in material.diffuse_color[:3]
        ) + (1,)
        links.new(sample, tint.inputs[0])
        links.new(tint.outputs["Color"], shader.inputs["Base Color"])
