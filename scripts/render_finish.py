"""決着の表示板。勝敗を色だけに頼らず、左側の金属文字と右の顔・カップをUnityで重ねる。"""

import argparse
import importlib
import sys
from pathlib import Path

import bpy
import numpy as np

ROOT = Path(__file__).resolve().parent
sys.path.insert(0,str(ROOT))
studio = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque
OUTPUT = ROOT.parent / "Logs/ArtDirection/Finish"
COLORS = (
    ("Coral","38151F","691514","FD4539","FF9978","5F2523"),
    ("White","0D1D2A","384C63","9CACBF","F2F8FF","47596E"),
    ("Gold","341300","744002","E67400","FFD633","77520D"),
)


def finish(colors):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.color=(.075,.091,.119)
    studio.studio(scene, False)
    scene.camera.location=(0,-.54,10)
    scene.camera.rotation_euler=(-scene.camera.location).to_track_quat("-Z","Y").to_euler()
    scene.camera.data.ortho_scale=6.4
    name,shadow,mid,lit,light,grid=colors
    rubber=studio.finish("Edge","080913",.2,.54)
    chrome=studio.finish("Forged aluminum","36394B",.93,.25,"99A9AC",.21)
    enamel=studio.finish(name,lit,.29,.29,light,.18)
    dark=studio.finish("Powder","0B0D18",.15,.64,"1A2132")
    color=studio.finish("Satin",shadow,.37,.42,mid,.15)
    tile=studio.finish("Inked squares",grid,.29,.46,mid)
    bright=studio.finish("Machined edge",light,.42,.27,"FFEDD0",.12)
    studio.housing("Case",rubber,3.15,.757,-.009,[(0,0),(0,.060),(.02,.093)])
    studio.housing("Rim",chrome,3.125,.730,-.009,[(0,.076),(.007,.105),(.03,.13),(.044,.126),(.054,.115)])
    studio.housing("Socket",dark,3.063,.67,0,[(0,.093),(0,.115),(.017,.128),(.023,.128)])
    studio.housing("Tint",color,3.017,.624,0,[(0,.12),(.013,.137),(.027,.149),(.053,.152)])
    contour=[(-2.76,-.61),(-.53,-.61),(.033,.604),(-2.76,.604),(-2.9,.568),(-2.97,.464),(-2.97,-.406)]
    plaque("Type inset",dark,[contour],.151,.002,.007)

    for row in range(4):
        y=-.587+row*.294
        for i in range(row%2,8,2):
            x=.16+.316*i+y*.36
            studio.inlay("Flag",tile,[(x,y,.155),(x+.309,y,.155),
                                      (x+.416,y+.287,.155),(x+.107,y+.287,.155)])
    for x,width,mat in [(-.504,.14,enamel),(-.291,.035,bright)]:
        plaque("Stripe",mat,[[(x,-.593),(x+width,-.593),(x+width+.551,.593),(x+.551,.593)]],.163,.003,.008)
    for i in range(3):
        x=-2.92+.074*i
        plaque("Signal",enamel,[[(x,-.308),(x+.03,-.308),(x+.19,.308),(x+.16,.308)]],.171,.002,.007)
    return scene


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--height",type=int,default=448)
    parser.add_argument("--samples",type=int,default=192)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    OUTPUT.mkdir(parents=True,exist_ok=True)
    height=args.height
    width=4*height
    atlas=np.zeros((len(COLORS)*height,width,4),np.float32)
    for i, palette in enumerate(COLORS):
        scene=finish(palette)
        path=OUTPUT/(palette[0]+".png")
        studio.render(scene,width,height,args.samples,path)
        image=bpy.data.images.load(str(path))
        pixels=np.empty(width*height*4,np.float32)
        image.pixels.foreach_get(pixels)
        atlas[i*height:(i+1)*height]=pixels.reshape(height,width,4)
    image=bpy.data.images.new("Finish",width=width,height=height*len(COLORS),alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw=str(OUTPUT/"Finish.png")
    image.file_format="PNG"
    image.save()


if __name__ == "__main__":
    main()
