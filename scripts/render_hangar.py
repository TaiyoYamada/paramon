"""PARAMON の発着場を Blender で組み、ホーム背景用に光と反射を焼く。"""

import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
BACKDROP = ROOT / "scripts/stages/art"
DEGREES = math.pi / 180
pieces = {}


def finish(name, tint, steel=0.0, roughness=0.45, glow=0):
    mat = bpy.data.materials.new(name)
    shader = mat.node_tree.nodes.get("Principled BSDF")
    color = tuple((int(tint[i : i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4))
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = steel
    shader.inputs["Roughness"].default_value = roughness
    if glow:
        shader.inputs["Emission Color"].default_value = (*color, 1)
        shader.inputs["Emission Strength"].default_value = glow
    return mat


def scuff(mat, scale, spacing, strength):
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    grain = nodes.new("ShaderNodeTexNoise")
    coords = nodes.new("ShaderNodeTexCoord")
    grain.inputs["Scale"].default_value = scale
    grain.inputs["Detail"].default_value = 5
    grain.inputs["Roughness"].default_value = 0.68
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Distance"].default_value = spacing
    bump.inputs["Strength"].default_value = strength
    links.new(coords.outputs["Object"], grain.inputs["Vector"])
    links.new(grain.outputs["Fac"], bump.inputs["Height"])
    shader = nodes.get("Principled BSDF")
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.10, 0.10, 0.10, 1)
    ramp.color_ramp.elements[1].color = (0.59, 0.59, 0.59, 1)
    links.new(grain.outputs["Fac"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], shader.inputs["Roughness"])


def part(name, mat, xyz, size, edge=0.024, rotation=(0, 0, 0)):
    key = (mat, size, edge)
    if key not in pieces:
        shape = bpy.data.meshes.new(name)
        x, y, z = [d / 2 for d in size]
        shape.from_pydata(
            [(i*x,j*y,k*z) for k in (-1,1) for j in (-1,1) for i in (-1,1)],
            [],
            [(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]
        )
        shape.materials.append(mat)
        obj = bpy.data.objects.new(name, shape)
        if edge:
            bevel = obj.modifiers.new("Edge", "BEVEL")
            bevel.width = min(edge,min(size)*0.45)
            bevel.segments = 3
            bevel.harden_normals = True
        pieces[key] = obj
    else:
        obj = pieces[key].copy()
    bpy.context.collection.objects.link(obj)
    obj.location = xyz
    obj.rotation_euler = tuple(r * DEGREES for r in rotation)
    return obj


def lit(name, source, aim, power, size, color):
    data = bpy.data.lights.new(name, type="AREA")
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = source
    obj.rotation_euler = (Vector(aim)-Vector(source)).to_track_quat("-Z","Y").to_euler()
    data.shape = "RECTANGLE"
    data.size, data.size_y = size
    data.energy = power
    data.color = color
    return obj


def outside(bench):
    # 遠景と室内を同じ太陽の向きに合わせる。
    image = bpy.data.images.load(str(BACKDROP / "Grassland.png"))
    bpy.ops.mesh.primitive_plane_add(size=2,location=(0,30,4.5),rotation=(math.pi/2,0,0))
    view = bpy.context.object
    view.scale = (23.5,11.75,1)
    view.visible_shadow = False
    mat = bpy.data.materials.new("Outside")
    nodes,links = mat.node_tree.nodes,mat.node_tree.links
    sample = nodes.new("ShaderNodeTexImage")
    sample.image = image
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 2.48 if bench else 1.48
    links.new(sample.outputs["Color"],emission.inputs["Color"])
    links.new(emission.outputs[0],nodes.get("Material Output").inputs["Surface"])
    view.data.materials.append(mat)
    # 両端のポールは、遠景と手前の距離を読める大きさに揃える。
    part("Concrete", runway, (0,12,-.13), (30,11,.20))
    for x in (-2.8,2.8):
        for i in range(6):
            part("Markers", yellow, (x,7+i*1.8,-.026),(.14,1.28,.01),0)
    for x in (-1.8,4.2,6.6):
        part("Bollard",black,(x,10.9,.3),(.19,.19,.68))
        part("Bollard",yellow,(x,10.9,.5),(.20,.2,.12))
        part("Bollard",white,(x,10.9,.68),(.2,.2,.065))


    for x in (1.82, 4.61, 7.4):
        for k in (0,1,2):
            part("Fence rail",pale,(x+1.36,15,.18+k*.26),(2.74,.075,.053))
        part("Fence",metal,(x,15,.36),(.105,.11,.86))
        part("Beacon",warm,(x,15,.817),(.11,.12,.046))
    for i in range(3):
        x = 3.53 + i * 1.53
        height=2.67+i*.21
        part("Banner post",metal,(x,14,height/2),(.042,.042,height))
        part("Cap",white,(x,14,height),(.062,.053,.12))
        part("Fabric",orange if i==1 else charcoal,(x+.208,14,height-.944),(.382,.019,1.76))
        for k in range(2):
            part("Wing",cream,(x+.214,13.975,height-.48-.176*k),(.343,.01,.082),0,(0,-24,0))


def floor():
    part("Foundation",black,(0,0,-.20),(21,14,.2))
    for i in range(-4,5):
        for j in range(-2,4):
            x,y = 2.75*i,2.2*j-.83
            part("Steel floor",deck,(x,y,-.069),(2.742,2.192,.138),.007)
            for u in (-1,1):
                if abs(x)>5 or y < -1.5:
                    continue
                part("Recess",black,(x+1.22*u,y+1.015,.001),(.16,.042,.004),.002)
                part("Grip",metal,(x+1.22*u,y+1.015,.003),(.13,.024,.004),.001)
    for side in (-1,1):
        part("Lane",yellow,(side*1.67,1.5,.001),(.079,9,.002),0)
        part("Lane",cream,(side*1.77,1.5,.001),(.025,9,.002),0)
        for n in range(25):
            part("Tick",cream,(side*1.54,-.8+n*.27,.001),(.11 if n%5==0 else .055,.026,.002),0)
        for n in range(5):
            part("Chevrons",yellow,(side*2.17,1.31+n*.27,.001),(.55,.14,.002),0,(0,0,21*side))
        for i in range(3):
            part("Threshold",black,(0,5.52+i*.17,.002),(15,.065,.009))
    part("Threshold",cream,(0,5.32,.002),(15,.085,.004))


    for i in range(12):
        x = 2.235 + i * .068
        part("Drain",black,(x,0,.0035),(.04,1.17,.007),.002)
        part("Vane",metal,(x,.01,.006),(.009,1.16,.008),.002)


def cabinet(x,y,z):
    part("Cart",black,(x,y,z+.57),(1.24,.69,1.02),.05)
    for sign in (-1,1):
        part("Bumper",orange,(x+.57*sign,y-.35,z+.55),(.11,.15,.99))
        part("Wheel",rubber,(x+.48*sign,y-.16,z+.09),(.17,.12,.18),.05)
    for n in range(4):
        part("Drawer",metal,(x,y-.361,z+.21+n*.21),(.985,.06,.18),.012)
        part("Pull",black,(x,y-.417,z+.25+n*.21),(.64,.068,.038),.009)
    part("Workbench",pale,(x,y,z+1.125),(1.35,.77,.095),.028)


    part("Broom",black,(x,y+.08,z+1.54),(1.18,.089,.841))
    part("Tool board",metal,(x,y,z+1.54),(1.11,.08,.753))
    for i in range(9):
        u=x-.445+i*.112
        blade=.412-i*.026
        part("Tool",black,(u,y-.071,z+1.49),(.055,.042,blade))
        part("Tool grip",orange if i%3==0 else pale,(u,y-.094,z+1.38),(.069,.074,.193))
    part("Board cover",charcoal,(x,y-.09,z+1.91),(1.16,.33,.07))
    part("Board light",warm,(x,y-.211,z+1.85),(.91,.037,.028))
    lit("Bench",(x,y-.219,z+1.837),(x,y,z+1.22),14,(.828,.153),(1,.66,.32))


def case(x,y,z,material):
    part("Case",material,(x,y,z+.31),(1.12,.75,.62),.08)
    for sign in (-1,1):
        part("Strap",rubber,(x+.4*sign,y,z+.31),(.12,.78,.658))
        part("Clasp",metal,(x+.4*sign,y-.39,z+.40),(.132,.046,.16))
        part("Catch",black,(x+.4*sign,y-.42,z+.39),(.091,.036,.086))
    part("Seal",black,(x,y,z+.414),(1.12,.763,.035))
    part("Label",cream,(x-.13,y-.385,z+.245),(.25,.015,.11),.005)
    for i in range(7):
        part("ID",rubber,(x-.215+i*.027,y-.395,z+.248),(.019 if i%3==0 else .009,.009,.058),.002)
    for sign in (-1,1):
        part("Rail",black,(x+sign*.29,y-.378,z+.192),(.05,.037,.273),.016)
        for u in (.071,.561):
            part("Guard",black,(x+sign*.505,y-.347,z+u),(.113,.12,.117))
    part("Lift",rubber,(x,y-.391,z+.52),(.3,.032,.075))


def architecture():
    part("Overhead",black,(0,0,5.35),(20,14,.21))
    for x in (-6,6):
        part("Side",charcoal,(x,0,2.65),(.34,15,5.3))
        for y in (-2,0,2,4):
            part("Rib",metal,(x*.956,y,2.6),(.4,.24,5.2))
            part("Truss",pale,(x*.84,y,4.43),(2.21,.26,.28),.035,(0,-45 if x<0 else 45,0))
            part("Truss",charcoal,(0,y,4.98),(12,.44,.38))
            part("Rail",metal,(x*.61,y,4.69),(.21,2.07,.49))
            part("Tube",white,(x*.61,y,4.39),(.131,1.63,.13))
    for x in (-2.16,4.15):
        side=1 if x<0 else -1
        part("Pier",charcoal,(x,5.32,2.44),(.6,1.45,4.9),.09)
        part("Orange spine",orange,(x,4.59,2.32),(.48,.23,4.51),.045)
        part("Skid",rubber,(x,4.48,.45),(.67,.43,.9),.06)
        part("Safety",yellow,(x,4.248,.56),(.65,.035,.14),.012)
        part("Strip",white,(x+.237*side,4.36,2.34),(.045,.036,2.22))
        part("Arch",metal,(x+.48*side,4.63,3.95),(.70,1.06,2.2),.06,(0,side*40,0))
        part("Highlight",warm,(x+.71*side,4.075,3.85),(.092,.057,1.68),.018,(0,side*40,0))
        for n in range(2):
            part("Guide",metal,(x+.263*side,4.39,1.02+n*2.35),(.12,.11,.091))
            part("Cap",cream,(x-.153*side,4.449,1.14+n*1.998),(.062,.038,.057))
        for n in range(6):
            part("Grille",black,(x,4.451,2.28+n*.1),(.285,.06,.05),.014)
    part("Opening",metal,(1,5,4.71),(7.5,1.2,1))
    part("Opening",black,(1,4.36,4.38),(5.8,.45,.32))
    part("Opening",white,(1,4.09,4.36),(3.75,.06,.072))
    for i in range(4):
        x=-2.95-i
        part("Panel",orange if i<3 else charcoal,(x,5.58,2.55),(.982,.37,5.14))
        part("Kick",charcoal,(x,5.25,.7),(.98,.35,1.44))
        part("Guide",warm,(x,5.02,1.55),(.88,.09,.048))
    for i in range(2):
        part("Racing stripe",cream,(-3.54-i*.54,5.36,2.95),(.31,.06,3.11),.014,(0,32,0))
    part("Wall",pale,(5.32,5.54,2.5),(1.92,.5,5))
    for i in range(4):
        part("Pad",charcoal,(5.2,5.2,.62+i*1.1),(1.56,.3,1.04))
    for i in range(7):
        part("Step light",warm,(3.925,4.23,1.6+i*.28),(.076,.073,.12))
    part("Warehouse door",black,(4.7,4.8,2.1),(.71,.18,3.73))
    for i in range(3):
        part("Ridges",metal,(4.45+i*.11,4.62,2.1),(.04,.16,3.6))
    for side in (-1,1):
        x=-2.16 if side<0 else 4.15
        for i in range(2):
            part("Mount",pale,(x,4.445,1.17+2.22*i),(.35,.09,.105))
            for k in range(2):
                part("Stud",metal,(x-.115+k*.23,4.391,1.17+2.22*i),(.049,.042,.053))
        part("Status",black,(x,4.4,1.48),(.25,.172,.3),.045)
        for i in range(3):
            part("Status light",warm if i==2 else metal,(x,4.292,1.4+i*.074),(.142,.052,.036))
    cabinet(-2.92,3.65,0)
    case(-4.1,2,0,charcoal)
    case(-4.2,2.03,.665,orange)
    case(3.13,3.61,0,orange)
    case(3.23,3.76,.665,charcoal)
    case(4.32,3.27,0,pale)


def reflection_back_wall():
    # 発着口の反対側は背景カメラに写らず、壁がない。
    part("Rear wall", charcoal, (0, -6.8, 2.65), (12, .24, 5.3))
    part("Rear kick plate", black, (0, -6.64, .43), (12, .13, .86))
    for x in (-4, 0, 4):
        part("Rear wall panel", pale, (x, -6.61, 2.63), (3.76, .19, 3.44), .055)
        part("Rear wall rail", metal, (x, -6.5, 1.19), (3.79, .12, .17))
    for x in (-3.66, 3.66):
        for y in (-5.5, -3.9):
            part("Rear ceiling rail", metal, (x, y, 4.69), (.21, 1.61, .49))
            part("Rear ceiling tube", white, (x, y, 4.39), (.09, 1.34, .08))
    lit("Rear ceiling bounce", (0, -4.7, 4.4), (0, -6.5, 2.4), 140, (4, 1), (1, .88, .75))


def light_stage(bench, reflection=False):
    bpy.context.scene.world.color = (.095,.071,.084) if bench else (.38,.43,.53)
    lit("Skylight",(0,1,4.6),(0,.6,0),74 if bench else 420,(4,3),(.82,.88,1))
    lit("Door",(1,6.4,2.99),(0,-2,.1),250 if bench else 680,(4.1,3.5),(1,.74,.52))
    lit("Windows",(-4,0,3),(0,2,1),270,(2,3),(1,.59,.28))
    lit("Rim",(4.8,1.4,3),(0,.8,0),80 if bench else 390,(2,3),(.58,.79,1))
    bpy.ops.object.light_add(type="SUN",location=(5,8,5))
    sun=bpy.context.object
    sun.rotation_euler = Vector((-.064,-1,-.189) if bench else (-.68,-1,-.435)).to_track_quat("-Z","Y").to_euler()
    sun.data.angle = .084
    sun.data.color = (1,.374,.098) if bench else (1,.75,.47)
    sun.data.energy = 10.8 if bench else 7.2
    if reflection:
        sun.data.angle = .15
        sun.data.energy = 4.8


def workshop():
    # ホームの発着口を右に見ながら、格納庫の西側にある整備机を写す。
    for i in range(3):
        y = 3.725 - i * 1.865
        part("Locker back", charcoal, (-5.51, y, 1.79), (.58, 1.55, 3.58), .036)
        for side in (-1, 1):
            center = y + side * .38
            part("Locker door", metal if i == 0 else charcoal, (-5.149, center, 1.72), (.125, .73, 3.21), .036)
            for slot in range(5):
                part("Louver", black, (-5.075, center, 2.7 + .066 * slot), (.025, .463, .041), .006)
            part("Handle", charcoal, (-5.052, center - .25, 1.63), (.095, .075, .45), .014)
            part("Plate", orange, (-5.070, center, 2.46), (.032, .38, .116), .01)
        part("Valance", charcoal, (-5.176, y, 3.51), (.57, 1.57, .183), .042)
        part("Under light", warm, (-4.921, y, 3.407), (.087, 1.29, .045), .012)
        lit("Task", (-4.854,y,3.361),(-5.071,y,1.721),42,(.24,1.29),(1,.55,.23))

    for i in range(4):
        y = -.49 + 1.82 * i
        part("Runner", black, (-2.38, y, 4.494), (4.02, .242, .28), .034)
        part("Duct", metal, (-2.38, y, 4.364), (3.83, .155, .098), .021)
        part("Light", warm, (-2.38, y, 4.292), (3.62, .12, .076), .019)
    for i in range(5):
        x = -4.28 + i * .75
        part("Mullion", metal, (x, 3.602, 4.604), (.07, .08, .835), .01, (0, -46, 0))
    part("Band", orange, (-1.699, 3.575, 4.343), (5.56, .215, .201))
    lit("Apron",(-1.42,3.389,4.175),(-2.385,.725,0),226,(4.72,.215),(1,.578,.227))
    lit("Glancing", (1.202,6.92,1.594),(-2.66,-2.994,.37),661,(2.13,1.37),(1,.33,.065))


    # 戸口の向こうの夕日。光輪も床のつやに映り込む。
    bpy.ops.mesh.primitive_plane_add(size=21,location=(.49,23,6.147),rotation=(math.pi/2,0,0))
    disk = bpy.context.object
    disk.visible_shadow = False
    amber=finish("Dusk","FF9F46")
    disk.data.materials.append(amber)
    nodes,links=amber.node_tree.nodes,amber.node_tree.links
    uv=nodes.new("ShaderNodeTexCoord")
    distance=nodes.new("ShaderNodeVectorMath")
    distance.operation="DISTANCE"
    distance.inputs[1].default_value=(.5,.5,0)
    links.new(uv.outputs["UV"],distance.inputs[0])
    ramp=nodes.new("ShaderNodeValToRGB")
    stops=ramp.color_ramp.elements
    stops[0].position=.019
    stops[0].color=(1,1,1,1)
    stops[1].position=.454
    stops[1].color=(0,0,0,1)
    for r,v in ((.021,.125),(.048,.054),(.126,.016),(.225,.005)):
        stops.new(r).color=(v,v,v,1)
    links.new(distance.outputs["Value"],ramp.inputs[0])
    glow=nodes.new("ShaderNodeEmission")
    glow.inputs["Color"].default_value=(1,.249,.032,1)
    glow.inputs["Strength"].default_value=118
    clear=nodes.new("ShaderNodeBsdfTransparent")
    fade=nodes.new("ShaderNodeMixShader")
    links.new(ramp.outputs[0],fade.inputs[0])
    links.new(clear.outputs[0],fade.inputs[1])
    links.new(glow.outputs[0],fade.inputs[2])
    links.new(fade.outputs[0],nodes["Material Output"].inputs[0])


def render(width,samples,output,bench,reflection,preview,launch):
    position = (1.44,-4.34,.966) if bench else (.05,-5.82,1.31)
    target = Vector((-2.74,3.487,1.32) if bench else (.05,0,.965))
    bpy.ops.object.camera_add(location=(0, 0, 1.4) if reflection else position)
    camera = bpy.context.object
    if reflection:
        # Unityの正距円筒図法は中央が+X、左から1/4が+Z（Blenderの+Y）。
        camera.rotation_euler = (math.pi / 2, 0, -math.pi / 2)
        camera.data.type = "PANO"
        camera.data.panorama_type = "EQUIRECTANGULAR"
    else:
        camera.rotation_euler = (target-camera.location).to_track_quat("-Z","Y").to_euler()
        camera.data.sensor_fit = "VERTICAL"
        camera.data.angle_y = (43 if bench else 38)*DEGREES
        camera.data.dof.use_dof = True
        camera.data.dof.focus_distance = 3.383 if bench else 5.83
        camera.data.dof.aperture_fstop = .71 if bench else .8
        if launch:
            # 起動画面は中央に等倍表示される。縦向きからの起動にも備えて上下を描き足す。
            # 高さ900ポイントの範囲でゲームと同じ縦画角32度になるよう絞り径を保つ。
            half_field = math.tan(16 * DEGREES) * 1440 / 900
            camera.data.angle_y = 2 * math.atan(half_field)
            camera.data.dof.aperture_fstop = .8 * math.tan(19 * DEGREES) / half_field
    scene=bpy.context.scene
    scene.camera=camera
    scene.render.engine="CYCLES"
    scene.cycles.samples=samples
    scene.cycles.use_denoising=True
    scene.cycles.adaptive_threshold = .007
    scene.render.resolution_x=width
    scene.render.resolution_y=width * 3 // 4 if bench else width * 9 // 16
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format="PNG"
    scene.render.image_settings.color_mode="RGB"
    scene.view_settings.exposure = -.96 if bench else 0
    scene.view_settings.view_transform="AgX"
    scene.view_settings.look="AgX - Medium High Contrast"
    if launch:
        scene.render.resolution_y = width
    if reflection:
        scene.render.resolution_y = width // 2
        scene.render.image_settings.file_format = "OPEN_EXR"
        scene.render.image_settings.color_mode = "RGB"
        scene.render.image_settings.color_depth = "16"
    scene.render.filepath=str(output)
    bpy.ops.render.render(write_still=True)
    if preview:
        scene.render.image_settings.file_format = "PNG"
        scene.render.image_settings.color_depth = "8"
        bpy.data.images["Render Result"].save_render(str(preview), scene=scene)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--width",type=int,default=1024)
    parser.add_argument("--samples",type=int,default=8)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--workshop",action="store_true")
    mode.add_argument("--reflection", action="store_true")
    mode.add_argument("--launch", action="store_true")
    parser.add_argument("--output",type=Path)
    parser.add_argument("--preview", type=Path)
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    if args.reflection and (args.width < 2 or args.width % 2):
        parser.error("--reflection requires a positive even --width")
    if args.preview and not args.reflection:
        parser.error("--preview requires --reflection")
    output = args.output
    if args.launch and not output:
        output = ROOT / "Logs/ArtDirection/Launch.png"
    if output is None:
        output = ROOT / "Logs/ArtDirection" / ("Light/Studio.exr" if args.reflection else "Hangar.png")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.world = bpy.data.worlds.new("Day")
    orange=finish("Marigold","EF5209",.18,.33)
    metal=finish("Gunmetal","5B626A",.62,.32)
    charcoal=finish("Charcoal","30363E",.41)
    pale=finish("Ceramic","D3D8D4",.38)
    cream=finish("Paint","FFF0D6",.08)
    rubber=finish("Rubber","1D1B22")
    black=finish("Pitch","191E27",.22)
    yellow=finish("Warning","FFB121",.16)
    white=finish("Tube","FFB55B" if args.workshop else "FFF3D9",glow=1.4 if args.workshop else 6)
    warm=finish("Lamp","FFAE4A",glow=4)
    deck=finish("Deck","545360",.47)
    runway=finish("Runway","848385")
    scuff(deck,4,.01,.36)
    scuff(runway,11,.02,.41)
    scuff(orange,18,.005,.23)
    outside(args.workshop)
    floor()
    architecture()
    light_stage(args.workshop, args.reflection)
    if args.reflection:
        reflection_back_wall()
    if args.workshop:
        workshop()
    render(args.width, args.samples, output, args.workshop, args.reflection, args.preview, args.launch)
