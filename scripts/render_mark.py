"""手描きの輪郭からPARAMONの銘板を押し出し、ボタンと同じ照明で撮影する。"""
import argparse
import importlib
import math
import sys
from pathlib import Path

import bpy

root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
studio=importlib.import_module("render_keys")


def plaque(name,mat,outlines,z,depth,bevel):
    face=bpy.data.curves.new(name,"CURVE")
    face.dimensions="2D"
    face.fill_mode="BOTH"
    face.extrude=depth
    face.bevel_depth=bevel
    face.bevel_resolution=4
    for points in outlines:
        path=face.splines.new("POLY")
        path.points.add(len(points)-1)
        path.use_cyclic_u=True
        for p,(x,y) in zip(path.points,points):
            p.co=(x,y,0,1)
    obj=bpy.data.objects.new(name,face)
    obj.location.z=z
    obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj


def logo():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.world=bpy.data.worlds.new("Day")
    scene.world.color=(.14,.16,.22)
    studio.studio(scene,False)
    cam=scene.camera
    cam.location=(0,-2,10)
    cam.rotation_euler=(-cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.ortho_scale=7.62
    dark=studio.finish("Shadow","080B15",.15,.32,"101626")
    rim=studio.finish("Chrome","6D7781",.84,.24,"ECE8D7",.23)
    white=studio.finish("Enamel","BFCBDC",.28,.30,"F6F6F4",.29)
    orange=studio.finish("Ember","E52402",.41,.29,"FFA904",.13)
    flash=studio.finish("Solar","FF8B02",.25,.28,"FFDE21")
    inset=studio.finish("Ink","261B14",.25,.35,"A44010")
    bowl=[(.241,.541),(.502,.541),(.567,.605),(.567,.754),(.513,.808),(.241,.808)]
    outlines={
        "P":[[(0,0),(.283,0),(.283,.325),(.7,.325),(.819,.458),(.819,.88),(.693,1),(0,1),(0,.724),(.134,.724),(0,.628)],bowl],
        "A":[[(0,0),(.284,0),(.322,.165),(.547,.165),(.58,0),(.87,0),(.663,1),(.207,1)],
             [(.307,.376),(.438,.845),(.561,.376)]],
        "R":[[(0,0),(.275,0),(.275,.344),(.337,.344),(.546,0),(.86,0),(.637,.347),(.717,.347),(.818,.46),(.818,.881),(.684,1),(0,1)],bowl],
        "M":[[(0,0),(.254,0),(.254,.51),(.464,.207),(.691,.51),(.691,0),(.951,0),(.951,1),(.682,1),(.465,.652),(.263,1),(0,1)]],
        "O":[[(.146,0),(.698,0),(.851,.147),(.851,.852),(.698,1),(.147,1),(0,.852),(0,.145)],
             [(.289,.278),(.289,.711),(.336,.759),(.518,.759),(.564,.713),(.564,.278),(.522,.238),(.328,.238)]],
        "N":[[(0,0),(.268,0),(.268,.48),(.596,0),(.85,0),(.85,1),(.588,1),(.588,.513),(.274,1),(0,1)]]
    }
    widths=[.819,.87,.86,.87,.951,.851,.85]
    gaps=[-.047,.077,.063,.075,.088,.077,0]
    width=sum(widths)+sum(gaps)
    start=-width/2
    skew=.236
    for j,(letter,w) in enumerate(zip("PARAMON",widths)):
        mid=start+w*.5
        lean=mid*.023
        shift=.086*(mid/3)**2
        shift-=.046
        def local(x,y):
            a=x-w*.5
            b=(y-.5)*(1+abs(mid)*.027)
            return mid+a+skew*b,b+lean*a+shift
        paths=[[local(x,y) for x,y in loop] for loop in outlines[letter]]
        outer=paths[:1]
        face=orange if j>=4 else white
        for mat,edge,down,level in [(rim,.111,-.061,-.259),(dark,.091,-.061,-.193),(dark,.077,0,-.112)]:
            edge_points=outer[0][:8] if letter=="P" else outer[0]
            outline=[[(x,y+down) for x,y in edge_points]]
            plaque(letter,mat,outline,level,.049,edge)
        plaque(letter,inset if j>=4 else dark,[outer[0][:8]] if letter=="P" else paths,-.013,.044,.043)
        plaque(letter,face,paths,.073,.064,.028)
        if letter=="O":
            for side in (-1,1):
                ear=[local(x if side<0 else w-x,y) for x,y in [(-.065,1.388),(.33,1.002),(.09,.827)]]
                plaque("Fox ear",dark,[ear],-.27,.055,.045)
                plaque("Fox ear",white,[ear],-.175,.042,.021)
                inset_ear=[local(x if side<0 else w-x,y) for x,y in [(.019,1.246),(.276,.952),(.11,.87)]]
                plaque("Fox ear",orange,[inset_ear],-.083,.035,.01)
            inner=[[local(x,y) for x,y in ((.204,.256),(.19,.709),(.286,.81),(.563,.81),(.677,.706),(.669,.26),(.57,.186),(.291,.186))]]
            plaque("Eye",dark,inner,.165,.013,.02)
            for y,x,rx,ry,mat,z in ((.5,.428,.165,.237,flash,.21),(.5,.429,.117,.177,dark,.245),(.594,.363,.042,.05,white,.273)):
                glint=[local(x+rx*math.cos(i*math.pi/12),y+ry*math.sin(i*math.pi/12)) for i in range(24)]
                plaque("Iris",mat,[glint],z,.012,.006)
        start+=w+gaps[j]
    ribbon=[(-3.34,-.93),(-1.95,-.87),(2.30,-.87),(2.21,-.962),(-3.13,-1.119)]
    plaque("Stripe",dark,[ribbon],-.223,.043,.014)
    plaque("Stripe",flash,[ribbon],.031,.025,.012)
    for i in range(3):
        x=2.351+.186*i
        plaque("Fletching",flash,[[(x,-.974),(x+.112,-.974),(x+.212,-.82),(x+.1,-.82)]],-.021,.046,.011)
    return scene


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--width",type=int,default=2016)
    parser.add_argument("--samples",type=int,default=128)
    opts=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    studio.render(logo(),opts.width,opts.width//3,opts.samples,root.parent/"Logs/ArtDirection/Mark.png")
