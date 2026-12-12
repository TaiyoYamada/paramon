"""画面が小さくても形で区別できる、炎・氷・雷のエナメル記章を作る。"""

import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy
import numpy as np

BASE = Path(__file__).resolve().parent
sys.path.insert(0,str(BASE))
keys = importlib.import_module("render_keys")
plaque = importlib.import_module("render_mark").plaque
OUTPUT=BASE.parent / "Logs/ArtDirection/Elements"


def fire():
    edge=keys.finish("Tangerine", "990E01", .19,.33,"FF5102",.4)
    middle=keys.finish("Flame", "FF5001", .18,.27,"FF9701",.34)
    inner=keys.finish("Hot", "FFED61",.12,.26,"FFFFE1",.4)
    path=[(-.07,-.954),(-.31,-.918),(-.51,-.818),(-.673,-.651),(-.78,-.43),(-.81,-.2),
          (-.755,.062),(-.645,.229),(-.564,.30),(-.542,.124),(-.463,-.038),(-.388,-.075),
          (-.366,.218),(-.253,.474),(-.113,.654),(-.028,.84),(-.017,.996),(.186,.872),
          (.362,.643),(.446,.365),(.43,.094),(.6,.226),(.65,.407),(.777,.167),(.83,-.084),
          (.801,-.36),(.724,-.546),(.579,-.74),(.354,-.891),(.147,-.95)]
    inside=[(-.03,-.812),(-.238,-.784),(-.397,-.676),(-.484,-.513),(-.46,-.291),
            (-.36,-.4),(-.226,-.44),(-.226,-.224),(-.166,.029),(-.031,.316),(.152,.072),
            (.213,-.124),(.22,-.283),(.335,-.215),(.427,-.125),(.476,-.331),(.445,-.565),
            (.361,-.693),(.21,-.784)]
    core=[(-.182,-.67),(-.19,-.544),(-.035,-.235),(.128,-.435),(.197,-.61),(.1,-.718),(-.055,-.737)]
    plaque("Outer",edge,[path],0,.081,.081)
    plaque("Middle",middle,[inside],.177,.053,.060)
    plaque("Core",inner,[core],.316,.032,.042)


def ice():
    edge=keys.finish("Lapiz","1554AE",.32,.19,"27A6E5",.19)
    crystal=keys.finish("Crystal","34C9FF",.18,.28,"BDFFFF",.28)
    lattice=keys.finish("Snow","D2F2FF",.22,.24,"FFFFFF")
    path=[]
    arms=[(-.124,.38),(-.298,.62),(-.298,.75),(-.108,.582),(-.102,.88),
          (0,1.017),(.102,.88),(.108,.582),(.298,.75),(.298,.62),(.124,.38)]
    for n in range(6):
        a=-math.pi/3*n
        c,s=math.cos(a),math.sin(a)
        path.extend((x*c-y*s,x*s+y*c) for x,y in arms)
    plaque("Outer",edge,[path],0,.057,.044)
    plaque("Inner",crystal,[[(x*.91,y*.91) for x,y in path]],.125,.033,.019)
    for n in range(6):
        a=math.pi/3*n
        c,s=math.cos(a),math.sin(a)
        facet=[(-.031,.173),(-.052,.724),(0,.82),(.052,.724),(.031,.173)]
        plaque("Spine", lattice, [[(x*c-y*s,x*s+y*c) for x,y in facet]],.219,.019,.015)
    hexagon=[(math.cos(a*math.pi/3), math.sin(a*math.pi/3)) for a in range(6)]
    for rad,z,mat in [(.342,.244,edge),(.24,.293,lattice)]:
        plaque("Core",mat,[[(x*rad,y*rad) for x,y in hexagon]],z,.022,.021)


def lightning():
    edge=keys.finish("Violet","4E0CB8",.27,.27,"9F41FA",.32)
    bolt=keys.finish("Spark","A431FF",.18,.25,"E690FF",.33)
    gold=keys.finish("Flash","FFDC44",.16,.22,"FFFAB1",.2)
    path=[(-.013,.902),(.673,.902),(.153,.218),(.72,.218),(-.425,-.974),(-.202,-.142),(-.704,-.142)]
    plaque("Edge",edge,[path],0,.063,.087)
    plaque("Violet",bolt,[path],.149,.055,.039)
    face=[(-.022,.772),(.475,.772),(-.013,.105),(.448,.105),(-.276,-.68),(-.068,-.029),(-.501,-.029)]
    plaque("Gold",gold,[face],.276,.029,.028)


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--size",type=int,default=512)
    parser.add_argument("--samples",type=int,default=256)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    size=args.size
    OUTPUT.mkdir(exist_ok=True,parents=True)
    atlas=np.empty((size,size*3,4),np.float32)
    for i,draw in enumerate([fire,ice,lightning]):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene=bpy.context.scene
        scene.world=bpy.data.worlds.new("Studio")
        scene.world.color=(.155,.16,.19)
        keys.studio(scene,False)
        scene.camera.location=(0,-1,10)
        scene.camera.rotation_euler=(-scene.camera.location).to_track_quat("-Z","Y").to_euler()
        scene.camera.data.ortho_scale=2.37
        draw()
        path=OUTPUT/(draw.__name__+".png")
        keys.render(scene,size,size,args.samples,path)
        img=bpy.data.images.load(str(path))
        pixels=np.empty(size*size*4,np.float32)
        img.pixels.foreach_get(pixels)
        atlas[:,i*size:(i+1)*size] = pixels.reshape(size,size,4)
    result=bpy.data.images.new("Elements",width=3*size,height=size,alpha=True)
    result.pixels.foreach_set(atlas.ravel())
    result.filepath_raw=str(OUTPUT/"Elements.png")
    result.file_format="PNG"
    result.save()


if __name__ == "__main__":
    main()
