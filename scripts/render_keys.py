"""ボタンの外装と天面を成形し、通常と押下の2列を一緒に書き出す。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

OUTPUT = Path(__file__).resolve().parents[1] / "Logs/ArtDirection/Keys3D"
PAINT = [
    ("slate", "233046", "475777"),
    ("orange", "FF6300", "FFB704"),
    ("white", "BFC0C3", "E4E9E6"),
    ("mint", "1CCBB7", "53F3CF"),
    ("gold", "F8A300", "FFE048"),
    ("coral", "FE644B", "FF9E75"),
    ("disabled", "252B36", "353C4B"),
]


def rgb(value):
    return tuple((int(value[k:k+2],16)/255)**2.2 for k in (0,2,4)) + (1,)


def finish(name, face, steel, rough, upper=None, clear=0):
    mat = bpy.data.materials.new(name)
    nodes = mat.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = rgb(face)
    shader.inputs["Metallic"].default_value = steel
    shader.inputs["Roughness"].default_value = rough
    shader.inputs["Coat Weight"].default_value = clear
    shader.inputs["Coat Roughness"].default_value = .26
    if upper:
        coords=nodes.new("ShaderNodeTexCoord")
        split=nodes.new("ShaderNodeSeparateXYZ")
        shade=nodes.new("ShaderNodeValToRGB")
        shade.color_ramp.elements[0].color=rgb(face)
        shade.color_ramp.elements[1].color=rgb(upper)
        links=mat.node_tree.links
        links.new(coords.outputs["Generated"], split.inputs[0])
        links.new(split.outputs["Y"], shade.inputs[0])
        links.new(shade.outputs[0],shader.inputs["Base Color"])
    return mat


def contour(x,y,shrink,level,shift):
    points=[]
    corners = [(1,1,.235),(-1,1,.326),(-1,-1,.235),(1,-1,.326)]
    for i,(sx,sy,r) in enumerate(corners):
        radius=max(r-shrink,.035)
        for k in range(13):
            theta=(i+k/12)*math.pi*.5
            px=sx*(x-r)+radius*math.cos(theta)
            py=sy*(y-r)+radius*math.sin(theta)
            # 対角の2か所だけ切り欠いてロゴと同じ進行方向をつける。
            if sx==sy:
                extra=max(0,(px*sx+py*sy)-(x+y-.277-shrink*1.4))
                px-=sx*extra*.5
                py-=sy*extra*.5
            points.append((px,py+shift,level))
    return points


def housing(name,mat,x,y,shift,levels):
    rings=[contour(x,y,edge,z,shift) for edge,z in levels]
    n=len(rings[0])
    points=[point for ring in rings for point in ring]
    faces=[tuple(reversed(range(n)))]
    for ring in range(len(rings)-1):
        start=ring*n
        for i in range(n):
            a=start+i
            b=start+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(range(len(points)-n,len(points))))
    drawn=bpy.data.meshes.new(name)
    drawn.from_pydata(points,[],faces)
    drawn.materials.append(mat)
    for p in drawn.polygons:
        p.use_smooth = len(p.vertices)==4
    obj=bpy.data.objects.new(name,drawn)
    bpy.context.collection.objects.link(obj)
    return obj


def inlay(name,paint,form):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(form,[],[tuple(range(len(form)))])
    mesh.materials.append(paint)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)


def key(color,pressed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    name,low,high=color
    scene=bpy.context.scene
    world=bpy.data.worlds.new("Studio")
    world.color=(.1,.11,.14)
    scene.world=world
    bottom=finish("TPE","0D101A",0,.58)
    skirt=finish("Rail","4A4F56",.53,.33)
    seat=finish("Inset","070913",.14,.31)
    shell=finish("Dyed polymer",low,.08,.39,high,.23)
    housing("Foot",bottom,2.357,.902,-.018,[(.05,0),(.018,.01),(0,.03),(0,.06),(.009,.089),(.029,.104)])
    housing("Frame",skirt,2.314,.868,-.021,[(.03,.061),(0,.072),(0,.106),(.009,.126),(.028,.139),(.048,.143),(.08,.143)])
    housing("Inner",seat,2.303,.844,-.064,[(0,.123),(0,.147),(.012,.155)])
    depth=.16 if pressed else .493
    top=.163+depth
    housing("Key",shell,2.224,.735,-.109,[(.038,.143),(.014,.153),(.009,.164),(.008,top-.125),(.004,top-.101),(.001,top-.091),(0,top-.083),(.003,top-.072),(.009,top-.061),(.030,top-.034),(.057,top-.014),(.077,top-.006),(.114,top-.001),(.163,top)])
    if not pressed:
        for sign in (-1,1):
            for k in range(3):
                x=sign*(1.54+k*.116)
                y=-.841
                inlay("Vent",skirt,[(x,y,.225),(x+.058,y,.225),(x+.114,y,.481),(x+.056,y,.481)])
    if name in ("orange","gold"):
        ink=finish("Flake","FF8B12",.22,.39,"FFDB61")
        for side in (-1,1):
            for i in range(2):
                x=side*(1.74+i*.133)
                low_x=x-.153
                high_x=x+.153
                inlay("Stripe",ink,[(low_x-.031,-.625,top+.001),(low_x+.031,-.625,top+.001),(high_x+.031,.406,top+.001),(high_x-.031,.406,top+.001)])
    for at,power,width,height,tint in [
        ((-2.3,3.4,5.6),178,4.9,4.3,(1,.96,.92)),
        ((.2,5.5,1.2),768,7,.43,(1,.88,.68)),
        ((3.1,.8,3.9),111,2.23,4.2,(.82,.93,1)),
        ((-4.7,-2.7,1.6),88,.8,4,(1,.92,.83)),
        ((-1,3.71,2.7),52,3.8,.23,(1,.96,.86)),
        ((0,-4.31,.61),92,6.7,2.1,(1,.95,.88)),
        ((5,-1,.35),25,1.2,2.8,(1,.91,.73)),
    ]:
        bpy.ops.object.light_add(type="AREA",location=at)
        light=bpy.context.object
        light.rotation_euler=(-light.location).to_track_quat("-Z","Y").to_euler()
        light.data.shape="RECTANGLE"
        light.data.size=width
        light.data.size_y=height
        light.data.energy=power*(.74 if pressed else 1)
        light.data.color=tint
    bpy.ops.object.camera_add(location=(0,-3.75,10))
    cam=bpy.context.object
    cam.rotation_euler=(-cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.type="ORTHO"
    cam.data.ortho_scale=4.8
    scene.camera=cam
    return scene


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--height",type=int,default=288)
    parser.add_argument("--samples",type=int,default=192)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    height=args.height
    width=height*5//2
    scheme=PAINT
    atlas=np.zeros((height*len(scheme),width*2,4),np.float32)
    OUTPUT.mkdir(parents=True,exist_ok=True)
    for index,paint in enumerate(scheme):
        row=len(scheme)-index-1
        for depressed in range(2):
            scene=key(paint,depressed)
            scene.render.engine="CYCLES"
            scene.cycles.samples=args.samples
            scene.cycles.use_denoising=True
            scene.cycles.adaptive_threshold=.004
            scene.render.resolution_x=width
            scene.render.resolution_y=height
            scene.render.resolution_percentage=100
            scene.render.film_transparent=True
            scene.render.image_settings.color_mode="RGBA"
            scene.view_settings.view_transform="Standard"
            path=OUTPUT/f"{paint[0]}-{depressed}.png"
            scene.render.filepath=str(path)
            bpy.ops.render.render(write_still=True)
            img=bpy.data.images.load(str(path))
            values=np.empty(width*height*4,np.float32)
            img.pixels.foreach_get(values)
            atlas[row*height:(row+1)*height,depressed*width:(depressed+1)*width] = values.reshape(height,width,4)
    image=bpy.data.images.new("Keys",width=2*width,height=height*len(scheme),alpha=True)
    image.pixels.foreach_set(atlas.ravel())
    image.filepath_raw=str(OUTPUT/"Keys.png")
    image.file_format="PNG"
    image.save()


if __name__=="__main__":
    main()
