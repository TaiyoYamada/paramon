"""見出し用の天板を作る。戻るキーの縁と右の留め具の内側は横に伸縮できる。"""
import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT))
studio = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque


def make_header():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.world=bpy.data.worlds.new("Workbench")
    scene.world.color=(.072,.077,.084)
    studio.studio(scene,False)
    scene.camera.location=(0,-.14,10)
    scene.camera.rotation_euler=(-scene.camera.location).to_track_quat("-Z","Y").to_euler()
    scene.camera.data.ortho_scale=6
    rubber=studio.finish("Rubber","05080F",.03,.67)
    paint=studio.finish("Black enamel","060B13",.15,.68,"192433",.06)
    rim=studio.finish("Brushed metal","282D37",.71,.37,"687788",.12)
    orange=studio.finish("Copper","D83601",.39,.26,"FF8D05",.18)
    solar=studio.finish("Sun","FA9408",.17,.24,"FFD31E",.24)
    port=studio.finish("Groove","050913",.34,.36)
    steel=studio.finish("Fastener","748293",.84,.28,"AAB0B9")

    corners=[(-2.54,-.331),(2.636,-.331),(2.876,-.089),(2.876,.251),(2.799,.332),(-2.54,.332)]
    for name,mat,z,thickness,bevel,dy in [
        ("Seat",rubber,-.22,.046,.092,-.044),
        ("Lip",rim,-.085,.012,.067,0),
        ("Seal",port,-.03,.018,.043,0),
        ("Enamel",paint,.044,.022,.023,0),
    ]:
        plaque(name,mat,[[(x,y+dy) for x,y in corners]],z,thickness,bevel)
    x,y=2.738,.195
    for z,rad,mat,sides in [(.094,.061,rubber,36),(.102,.048,steel,36),(.116,.024,port,6)]:
        points=[(x+rad*math.cos(2*math.pi*i/sides),y+rad*math.sin(2*math.pi*i/sides)) for i in range(sides)]
        plaque("Pin",mat,[points],z,.002,.004)
    for x,mat in [(-1.632,orange),(-1.471,solar)]:
        points=[(x-.126,-.250),(x-.048,-.250),(x+.126,.250),(x+.048,.250)]
        plaque("Channel",port,[points],.095,.001,.032)
        plaque("Stripe",mat,[points],.117,.004,.011)
    for i in range(2):
        x=2.478+i*.09
        points=[(x-.022,-.393),(x+.029,-.393),(x+.060,-.359),(x+.010,-.359)]
        plaque("Lock",orange,[points],.035,.004,.002)
    return scene


if __name__ == "__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--height",type=int,default=320)
    parser.add_argument("--samples",type=int,default=192)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    path=ROOT.parent/"Logs/ArtDirection/Controls/Header.png"
    path.parent.mkdir(parents=True,exist_ok=True)
    studio.render(make_header(),args.height*6,args.height,args.samples,path)
