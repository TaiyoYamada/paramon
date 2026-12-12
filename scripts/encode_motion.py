"""Macで撮った連番を、時刻と色調を保った無音の確認用動画にする。"""
import sys
from pathlib import Path

import bpy

source, destination = [Path(arg) for arg in sys.argv[sys.argv.index("--")+1:]]
files = sorted(source.glob("*.jpg"))
scene = bpy.context.scene
strips = scene.sequence_editor_create().strips
clip = strips.new_image("PARAMON", str(files[0]), 1, 1)
for path in files[1:]:
    clip.elements.append(path.name)
scene.frame_start = 1
scene.frame_end = len(files)
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x = clip.elements[0].orig_width
scene.render.resolution_y = clip.elements[0].orig_height
scene.render.resolution_percentage = 100
scene.render.fps = 60
scene.render.fps_base = 1
scene.render.image_settings.media_type = "VIDEO"
scene.render.ffmpeg.format = "MPEG4"
scene.render.ffmpeg.codec = "H264"
scene.render.ffmpeg.constant_rate_factor = "HIGH"
scene.render.filepath = str(destination)
bpy.ops.render.render(animation=True)
