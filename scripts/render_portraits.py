"""敵の顔を立体モデルと同じ原型から撮る。入口は generate_actors.py --portraits。"""

import math

import bpy
from mathutils import Vector

# カードの底に名前を載せても目が隠れないよう、目の間を基準に構図を決める。
# カメラ方位、仰角、傾き、画面幅、顔の左右と上下の余白。
ANGLES = {
    1: (17, 3, 2, 0.76, 0.0, -0.037),
    2: (-20, 8, 1, 1.16, -0.095, -0.073),
    3: (18, 5, -2, 1.22, 0.025, -0.065),
    4: (-16, 12, 7, 0.94, 0.0, 0.014),
    5: (23, 6, -5, 0.69, 0.02, 0.0),
    6: (-23, 8, -7, 0.92, 0.015, -0.03),
    7: (29, 7, 5, 1.02, 0.035, -0.022),
    8: (-18, 4, -4, 0.78, -0.015, -0.03),
    9: (28, 10, 6, 0.94, 0.045, -0.02),
    10: (-16, 9, 5, 0.85, -0.057, -0.037),
    11: (15, 13, 5, 1.07, 0.0, -0.11),
    12: (-22, 4, 7, 0.96, -0.022, -0.008),
    13: (22, 14, -8, 0.96, 0.018, -0.053),
    14: (-19, 4, -6, 1.01, 0.015, -0.055),
    15: (11, 0, 4, 0.99, 0.063, 0.025),
    16: (-14, 7, 0, 0.98, 0.010, -0.095),
    17: (20, 7, 4, 0.88, -0.056, -0.028),
    18: (-15, 6, -4, 0.84, 0.0, -0.053),
    19: (25, 2, 5, 0.91, -0.045, -0.043),
    20: (-26, 9, 6, 1.01, -0.08, -0.058),
    21: (18, 3, -8, 0.8, 0.015, 0.0),
    22: (-17, 6, 5, 1.015, 0.026, -0.074),
    23: (14, 10, -3, 0.985, 0.0, -0.059),
    24: (-17, 5, -7, 0.82, 0.04, -0.06),
    25: (20, 2, 7, 0.9, 0.056, -0.07),
    26: (-13, 1, -5, 0.99, -0.006, -0.016),
    27: (19, 8, -4, 0.97, 0.045, -0.045),
    28: (-13, 6, 7, 1.1, -0.024, -0.025),
    29: (18, 10, -9, 0.9, 0.008, -0.052),
    30: (-21, 11, -7, 1.08, 0.023, -0.036),
}


def draw(species, parts, options):
    import portrait_relief

    portrait_relief.apply(species, parts)
    bpy.context.view_layer.update()
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = options.samples
    scene.cycles.adaptive_threshold = 0.012
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 5
    scene.cycles.diffuse_bounces = 2
    scene.render.film_transparent = True
    scene.render.resolution_percentage = 100
    scene.render.resolution_x = options.size * 2
    scene.render.resolution_y = options.size
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - High Contrast"
    scene.world = bpy.data.worlds.new("Soft ceiling")
    scene.world.color = (0.18, 0.26, 0.4)
    eyes = []
    for group, pigment, obj in parts:
        if group.endswith(("LidUpper", "LidLower", "ScreenRest")):
            obj.hide_render = True
        elif pigment.startswith("iris_") or obj.name.startswith("Pupil"):
            eyes.append(
                obj.matrix_world
                @ (sum((Vector(p) for p in obj.bound_box), Vector()) / 8)
            )
    if not eyes:
        raise ValueError(f"Missing eyes on {species}")
    center = sum(eyes, Vector()) / len(eyes)
    yaw, elevation, roll, width, dx, dy = ANGLES[species]
    direction = Vector(
        (
            math.sin(math.radians(yaw)),
            -math.cos(math.radians(yaw)),
            math.tan(math.radians(elevation)),
        )
    ).normalized()
    rotation = (-direction).to_track_quat("-Z", "Y").to_euler()
    rotation.rotate_axis("Z", math.radians(roll))
    view = rotation.to_matrix()
    target = center + view @ Vector((dx * width, dy * width, 0))
    bpy.ops.object.camera_add(location=target + direction * 5)
    camera = bpy.context.object
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = width * 2
    camera.rotation_euler = rotation
    scene.camera = camera
    # 目の光点を小さな白板で出し、青い背面光で黒い耳や翼の縁を残す。
    lights = (
        ((-2.4, 3.3, 3.7), 465, 2.85, 2.65, (1, 0.84, 0.66)),
        ((2.8, 0.95, 2.7), 138, 1.65, 2.6, (0.67, 0.87, 1)),
        ((1.4, 2.3, -2.4), 415, 1.08, 3.7, (0.43, 0.86, 1)),
        ((-2.3, -0.12, -1.3), 156, 0.35, 3.15, (1, 0.43, 0.16)),
        ((-0.45, 0.84, 2.5), 16, 0.30, 0.75, (1, 0.97, 0.89)),
    )
    for offset, strength, w, h, tint in lights:
        bpy.ops.object.light_add(type="AREA", location=center + view @ Vector(offset))
        lamp = bpy.context.object
        lamp.data.energy = strength
        lamp.data.color = tint
        lamp.data.shape = "RECTANGLE"
        lamp.data.size = w
        lamp.data.size_y = h
        lamp.rotation_euler = (
            (center - lamp.location).to_track_quat("-Z", "Y").to_euler()
        )
    scene.render.filepath = str(options.output.resolve() / f"{species}.png")
    bpy.ops.render.render(write_still=True)
