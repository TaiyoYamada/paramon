"""空港の空、雲海と、曲面を使う部品の形を作る。"""

import math

import bpy


def sky():
    world = bpy.context.scene.world
    nodes, links = world.node_tree.nodes, world.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")
    direction = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coords.outputs["Normal"], direction.inputs[0])
    gradient = nodes.new("ShaderNodeMapRange")
    gradient.inputs["From Min"].default_value = -0.23
    gradient.inputs["From Max"].default_value = 0.43
    links.new(direction.outputs["Z"], gradient.inputs[0])
    palette = nodes.new("ShaderNodeValToRGB")
    palette.color_ramp.elements[0].color = (0.004, 0.042, 0.166, 1)
    palette.color_ramp.elements[1].color = (1.07, 0.72, 0.40, 1)
    palette.color_ramp.elements.new(0.22).color = (0.041, 0.246, 0.592, 1)
    palette.color_ramp.elements.new(0.32).color = (0.39, 0.58, 0.78, 1)
    palette.color_ramp.elements.new(0.47).color = (1.88, 0.68, 0.26, 1)
    links.new(gradient.outputs[0], palette.inputs[0])
    background = nodes["Background"]
    background.inputs["Strength"].default_value = 0.77
    # 雲海の縁は空の遠くまで回り込み、水平の切れ目をなくす。
    stretch = nodes.new("ShaderNodeVectorMath")
    stretch.operation = "MULTIPLY"
    stretch.inputs[1].default_value = (4.6, 4.6, 22.6)
    links.new(coords.outputs["Normal"], stretch.inputs[0])
    weather = nodes.new("ShaderNodeTexNoise")
    weather.inputs["Scale"].default_value = 1.8
    weather.inputs["Detail"].default_value = 3.2
    weather.inputs["Roughness"].default_value = 0.59
    links.new(stretch.outputs[0], weather.inputs["Vector"])
    haze = nodes.new("ShaderNodeValToRGB")
    haze.color_ramp.elements[0].position = 0.50
    haze.color_ramp.elements[1].position = 0.71
    haze.color_ramp.elements[1].color = (0.44, 0.44, 0.44, 1)
    haze.color_ramp.interpolation = "EASE"
    links.new(weather.outputs["Fac"], haze.inputs[0])
    air = nodes.new("ShaderNodeMixRGB")
    air.inputs[2].default_value = (1.34, 0.80, 0.52, 1)
    links.new(haze.outputs["Color"], air.inputs[0])
    links.new(palette.outputs["Color"], air.inputs[1])
    # 朝日の方向へ向いた雲の縁を暖色で照らす。
    sun_direction = nodes.new("ShaderNodeVectorMath")
    sun_direction.operation = "DOT_PRODUCT"
    sun_direction.inputs[1].default_value = (-0.114, -0.992592, -0.042)
    links.new(coords.outputs["Normal"], sun_direction.inputs[0])
    aureole = nodes.new("ShaderNodeMapRange")
    aureole.interpolation_type = "SMOOTHERSTEP"
    aureole.inputs["From Min"].default_value = 0.983
    aureole.inputs["From Max"].default_value = 1
    aureole.inputs["To Max"].default_value = 0.65
    links.new(sun_direction.outputs["Value"], aureole.inputs[0])
    glare = nodes.new("ShaderNodeMixRGB")
    glare.inputs[2].default_value = (3.4, 1.06, 0.30, 1)
    links.new(aureole.outputs["Result"], glare.inputs[0])
    links.new(air.outputs[0], glare.inputs[1])
    disk = nodes.new("ShaderNodeMapRange")
    disk.inputs["From Min"].default_value = 0.99968
    disk.inputs["From Max"].default_value = 0.99989
    links.new(sun_direction.outputs["Value"], disk.inputs[0])
    sunrise = nodes.new("ShaderNodeMixRGB")
    sunrise.inputs[2].default_value = (28, 15, 5.6, 1)
    links.new(disk.outputs[0], sunrise.inputs[0])
    links.new(glare.outputs[0], sunrise.inputs[1])
    links.new(sunrise.outputs[0], background.inputs["Color"])


def cloud_deck(name, z, scale, offset, density):
    bpy.ops.mesh.primitive_plane_add(size=2800, location=(0, 0, z))
    plane = bpy.context.object
    plane.name = name
    plane.visible_shadow = False
    material = bpy.data.materials.new(name)
    plane.data.materials.append(material)
    nodes, links = material.node_tree.nodes, material.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")
    flow = nodes.new("ShaderNodeVectorMath")
    flow.operation = "MULTIPLY_ADD"
    flow.inputs[1].default_value = (1.06, 0.44, 1)
    flow.inputs[2].default_value = offset
    links.new(coords.outputs["Object"], flow.inputs[0])
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = scale
    noise.inputs["Detail"].default_value = 3.5
    noise.inputs["Roughness"].default_value = 0.43
    links.new(flow.outputs[0], noise.inputs["Vector"])
    mist = nodes.new("ShaderNodeValToRGB")
    mist.color_ramp.elements[0].position = density
    mist.color_ramp.elements[1].position = density + 0.25
    mist.color_ramp.interpolation = "EASE"
    links.new(noise.outputs["Fac"], mist.inputs[0])
    palette = nodes.new("ShaderNodeValToRGB")
    palette.color_ramp.elements[0].position = 0.33
    palette.color_ramp.elements[0].color = (0.048, 0.094, 0.201, 1)
    palette.color_ramp.elements.new(0.61).color = (0.42, 0.36, 0.46, 1)
    palette.color_ramp.elements[1].position = 0.77
    palette.color_ramp.elements[1].color = (1.62, 0.65, 0.29, 1)
    links.new(noise.outputs["Fac"], palette.inputs[0])
    light = nodes.new("ShaderNodeEmission")
    links.new(palette.outputs["Color"], light.inputs["Color"])
    blend = nodes.new("ShaderNodeMixShader")
    links.new(mist.outputs["Color"], blend.inputs[0])
    links.new(nodes.new("ShaderNodeBsdfTransparent").outputs[0], blend.inputs[1])
    links.new(light.outputs[0], blend.inputs[2])
    links.new(blend.outputs[0], nodes["Material Output"].inputs["Surface"])


def shell(name, material, rows, bevel):
    count = len(rows[0])
    vertices = [vertex for row in rows for vertex in row]
    faces = [
        (
            row * count + index,
            row * count + (index + 1) % count,
            (row + 1) * count + (index + 1) % count,
            (row + 1) * count + index,
        )
        for row in range(len(rows) - 1)
        for index in range(count)
    ]
    faces.extend(
        (
            tuple(range(count - 1, -1, -1)),
            tuple(range(len(vertices) - count, len(vertices))),
        )
    )
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if bevel:
        rim = obj.modifiers.new("Milled edge", "BEVEL")
        rim.width = bevel
        rim.segments = 3
        rim.harden_normals = True
    return obj


def arch(name, coat, y, width, height, profile, start=0, end=180, sweep=0.0, z=-0.42):
    rows = []
    steps = max(4, math.ceil((end - start) / 1.2))
    for step in range(steps + 1):
        angle = math.radians(start + (end - start) * step / steps)
        x, lift = math.cos(angle), math.sin(angle)
        # 肩をわずかに張らせ、同心円だけでは出ない開口の形を作る。
        belly = 1 + 0.14 * lift * abs(x)
        rows.append(
            [
                (
                    (width + radial) * x * belly,
                    y + depth + sweep * lift**2,
                    z + (height + radial) * lift,
                )
                for radial, depth in profile
            ]
        )
    return shell(name, coat, rows, 0.018)


def dock(name, location, size, coats):
    x, y, z = location
    hull, armor, glass = coats
    # 浮力室から上甲板へ出る胴の断面。実寸の奥行きを持たせて遠景にも陰を作る。
    for section, color, profile in (
        (
            "hull",
            hull,
            ((-0.64, 0.18), (-0.50, 0.49), (-0.31, 0.74), (-0.14, 0.86), (0, 0.88)),
        ),
        ("apron", armor, ((0, 0.91), (0.07, 1), (0.16, 0.97), (0.21, 0.77))),
        ("clerestory", glass, ((0.21, 0.66), (0.35, 0.61), (0.39, 0.51))),
        ("canopy", armor, ((0.39, 0.54), (0.45, 0.51), (0.55, 0.27))),
    ):
        rows = []
        for lift, radius in profile:
            rows.append(
                [
                    (
                        x + size * radius * math.cos(angle),
                        y + 0.57 * size * radius * math.sin(angle),
                        z + lift * size,
                    )
                    for angle in (math.tau * n / 64 for n in range(64))
                ]
            )
        obj = shell(f"{name} {section}", color, rows, 0.03)
        for polygon in obj.data.polygons[:-2]:
            polygon.use_smooth = True


def billowing_cloud(name, location, size):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    box = bpy.context.object
    box.name = name
    box.scale = size
    material = bpy.data.materials.new(name)
    box.data.materials.append(material)
    nodes, links = material.node_tree.nodes, material.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")

    falloff = nodes.new("ShaderNodeVectorMath")
    falloff.operation = "DISTANCE"
    falloff.inputs[1].default_value = (0.5, 0.5, 0.49)
    links.new(coords.outputs["Generated"], falloff.inputs[0])
    boundary = nodes.new("ShaderNodeMapRange")
    boundary.inputs["From Min"].default_value = 0.06
    boundary.inputs["From Max"].default_value = 0.49
    boundary.inputs["To Min"].default_value = 1.08
    boundary.inputs["To Max"].default_value = 0
    links.new(falloff.outputs["Value"], boundary.inputs[0])

    convection = nodes.new("ShaderNodeVectorMath")
    convection.operation = "MULTIPLY"
    convection.inputs[1].default_value = (1.32, 1.05, 0.92)
    links.new(coords.outputs["Generated"], convection.inputs[0])
    billows = nodes.new("ShaderNodeTexNoise")
    billows.inputs["Scale"].default_value = 5.7
    billows.inputs["Detail"].default_value = 4.2
    billows.inputs["Roughness"].default_value = 0.59
    links.new(convection.outputs["Vector"], billows.inputs["Vector"])
    body = nodes.new("ShaderNodeMath")
    body.operation = "MULTIPLY"
    links.new(billows.outputs["Fac"], body.inputs[0])
    links.new(boundary.outputs["Result"], body.inputs[1])
    thickness = nodes.new("ShaderNodeMapRange")
    thickness.interpolation_type = "SMOOTHERSTEP"
    thickness.inputs["From Min"].default_value = 0.13
    thickness.inputs["From Max"].default_value = 0.36
    thickness.inputs["To Max"].default_value = 0.53
    links.new(body.outputs[0], thickness.inputs[0])

    volume = nodes.new("ShaderNodeVolumePrincipled")
    volume.inputs["Color"].default_value = (0.99, 0.98, 0.97, 1)
    volume.inputs["Anisotropy"].default_value = 0.37
    volume.inputs["Density Attribute"].default_value = ""
    links.new(thickness.outputs[0], volume.inputs["Density"])
    links.remove(nodes["Material Output"].inputs["Surface"].links[0])
    links.new(volume.outputs[0], nodes["Material Output"].inputs["Volume"])


def control_tower(name, at, size, coats):
    x, y, z = at
    hull, armor, glass = coats
    contours = (
        (-1, -0.50),
        (-0.57, -0.82),
        (0.61, -0.82),
        (1, -0.44),
        (1, 0.47),
        (0.64, 0.82),
        (-0.61, 0.82),
        (-1, 0.51),
    )
    for label, coat, profile in (
        (
            "foundation",
            hull,
            ((0.06, 1.04, 0), (0.27, 0.91, 0), (0.46, 0.66, 0.012)),
        ),
        ("spine", armor, ((0.35, 0.73, 0), (0.65, 0.62, 0.07), (1.36, 0.38, 0.2))),
        (
            "windows",
            glass,
            ((0.72, 0.56, 0.10), (1.38, 0.42, 0.21), (1.44, 0.43, 0.21)),
        ),
        ("brow", armor, ((1.40, 0.43, 0.21), (1.49, 0.44, 0.21), (1.55, 0.22, 0.21))),
        (
            "aerial",
            hull,
            ((1.54, 0.105, 0.21), (1.62, 0.091, 0.22), (1.91, 0.025, 0.23)),
        ),
    ):
        rows = [
            [
                (x + size * (lean + u * radius), y + size * v * radius, z + size * lift)
                for u, v in contours
            ]
            for lift, radius, lean in profile
        ]
        shell(f"{name} {label}", coat, rows, 0.024)
    for u, v in ((-0.69, -0.80), (-0.20, -0.85), (0.28, -0.84), (0.7, -0.72)):
        rows = []
        for lift, radius, lean in (
            (0.62, 0.62, 0.07),
            (1.01, 0.54, 0.12),
            (1.47, 0.43, 0.21),
        ):
            px = x + size * (lean + u * radius)
            py = y + size * v * radius
            pz = z + size * lift
            rows.append(
                [
                    (px + dx * size, py + dy * size, pz)
                    for dx, dy in (
                        (-0.035, -0.027),
                        (0.035, -0.027),
                        (0.032, 0.02),
                        (-0.032, 0.02),
                    )
                ]
            )
        shell(f"{name} glazing fin", armor, rows, 0.012)


def apron_haze():
    # 開口の前に薄い塵があり、奥から入る光が梁の影を空気中にも落とす。
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 7.5, 2.5))
    box = bpy.context.object
    box.name = "Apron light haze"
    box.scale = (10.8, 16.5, 7.4)
    material = bpy.data.materials.new(box.name)
    box.data.materials.append(material)
    nodes, links = material.node_tree.nodes, material.node_tree.links
    volume = nodes.new("ShaderNodeVolumeScatter")
    volume.inputs["Color"].default_value = (0.79, 0.85, 0.88, 1)
    volume.inputs["Density"].default_value = 0.0028
    volume.inputs["Anisotropy"].default_value = 0.42
    links.remove(nodes["Material Output"].inputs["Surface"].links[0])
    links.new(volume.outputs[0], nodes["Material Output"].inputs["Volume"])


def freighter(location, size, coats, beacon):
    x, y, z = location
    hull, armor, glass, markings = coats
    heading = -0.20
    # 左へ向いた丸い機首と、動力部へ細くなる胴を同じ断面から作る。
    profiles = (
        (-0.53, 0.04, 0.025, 0.015),
        (-0.48, 0.19, 0.12, 0.025),
        (-0.34, 0.23, 0.17, 0.013),
        (-0.09, 0.26, 0.19, 0),
        (0.16, 0.25, 0.16, 0.002),
        (0.33, 0.20, 0.119, 0.014),
        (0.38, 0.19, 0.108, 0.016),
        (0.52, 0.11, 0.068, 0.024),
    )
    rows = []
    for length, width, lift, offset in profiles:
        rows.append(
            [
                (
                    x
                    + size
                    * (length * math.cos(heading) - u * width * math.sin(heading)),
                    y
                    + size
                    * (length * math.sin(heading) + u * width * math.cos(heading)),
                    z + size * (v * lift + offset),
                )
                for u, v in (
                    (0.96, 0.14),
                    (0.77, 0.77),
                    (0.27, 1),
                    (-0.27, 1),
                    (-0.77, 0.77),
                    (-0.96, 0.14),
                    (-0.62, -0.60),
                    (-0.25, -0.97),
                    (0.25, -0.97),
                    (0.62, -0.60),
                )
            ]
        )
    ship = shell("High altitude cargo ship", armor, rows, 0.038)
    ship.data.materials.append(hull)
    ship.data.materials.append(glass)
    ship.data.materials.append(markings)
    for polygon in ship.data.polygons[:-2]:
        section, panel = divmod(polygon.index, len(rows[0]))
        if panel in (6, 7, 8):
            polygon.material_index = 1
        if section in (0, 1, 2) and panel in (0, 4):
            polygon.material_index = 2
        if section == 5 and panel in (0, 5, 6, 7, 8, 9):
            polygon.material_index = 3

    tail = []
    for lift, profile in (
        (0.045, ((0.14, -0.061), (0.51, -0.032), (0.52, 0.032), (0.14, 0.061))),
        (0.17, ((0.33, -0.036), (0.52, -0.019), (0.53, 0.019), (0.33, 0.036))),
        (0.29, ((0.465, -0.017), (0.573, -0.007), (0.577, 0.007), (0.465, 0.017))),
    ):
        tail.append(
            [
                (
                    x + size * (length * math.cos(heading) - span * math.sin(heading)),
                    y + size * (length * math.sin(heading) + span * math.cos(heading)),
                    z + size * lift,
                )
                for length, span in profile
            ]
        )
    fin = shell("Swept vertical tail", armor, tail, 0.034)
    fin.data.materials.append(markings)
    for polygon in fin.data.polygons[4:8]:
        polygon.material_index = 1

    exhaust = bpy.data.materials.new("Fading ion exhaust")
    nodes, links = exhaust.node_tree.nodes, exhaust.node_tree.links
    coords = nodes.new("ShaderNodeTexCoord")
    direction = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coords.outputs["Generated"], direction.inputs[0])
    fade = nodes.new("ShaderNodeMapRange")
    fade.interpolation_type = "SMOOTHERSTEP"
    fade.inputs["To Min"].default_value = 0.19
    fade.inputs["To Max"].default_value = 0
    links.new(direction.outputs["X"], fade.inputs[0])
    volume = nodes.new("ShaderNodeVolumePrincipled")
    volume.inputs["Color"].default_value = (0.75, 0.93, 1, 1)
    volume.inputs["Emission Color"].default_value = (0.24, 0.67, 1, 1)
    volume.inputs["Density Attribute"].default_value = ""
    links.new(fade.outputs[0], volume.inputs["Density"])
    links.new(fade.outputs[0], volume.inputs["Emission Strength"])
    links.remove(nodes["Material Output"].inputs["Surface"].links[0])
    links.new(volume.outputs[0], nodes["Material Output"].inputs["Volume"])

    for side in (-1, 1):
        rows = [
            [
                (
                    x
                    + size
                    * (length * math.cos(heading) - side * span * math.sin(heading)),
                    y
                    + size
                    * (length * math.sin(heading) + side * span * math.cos(heading)),
                    z + size * height,
                )
                for length, height in profile
            ]
            for span, profile in (
                (0.16, ((-0.25, -0.12), (0.23, -0.11), (0.34, -0.033), (-0.14, -0.03))),
                (
                    0.31,
                    ((-0.079, -0.12), (0.37, -0.091), (0.4, -0.046), (-0.08, -0.035)),
                ),
                (0.52, ((0.21, -0.10), (0.42, -0.076), (0.43, -0.054), (0.24, -0.052))),
            )
        ]
        if side > 0:
            rows = [row[::-1] for row in rows]
        shell("Cargo ship lifting wing", hull, rows, 0.05)
        for label, material, sections in (
            (
                "Underslung turbine",
                hull,
                ((-0.11, 0.018), (-0.03, 0.057), (0.19, 0.065), (0.42, 0.047)),
            ),
            ("Turbine crown", armor, ((0.35, 0.048), (0.41, 0.053), (0.44, 0.046))),
            ("Thruster lamp", beacon, ((0.438, 0.024), (0.452, 0.020))),
        ):
            rows = []
            for length, radius in sections:
                points = []
                for step in range(24):
                    angle = step * math.tau / 24
                    span = side * 0.32 + radius * math.cos(angle)
                    points.append(
                        (
                            x
                            + size
                            * (length * math.cos(heading) - span * math.sin(heading)),
                            y
                            + size
                            * (length * math.sin(heading) + span * math.cos(heading)),
                            z + size * (-0.135 + radius * math.sin(angle)),
                        )
                    )
                rows.append(points)
            shell(label, material, rows, 0.021)
        trail_x = x + size * (
            0.71 * math.cos(heading) - 0.32 * side * math.sin(heading)
        )
        trail_y = y + size * (
            0.71 * math.sin(heading) + 0.32 * side * math.cos(heading)
        )
        bpy.ops.mesh.primitive_uv_sphere_add(
            segments=32,
            ring_count=12,
            radius=1,
            location=(trail_x, trail_y, z - size * 0.135),
        )
        trail = bpy.context.object
        trail.name = "Tapered ion trail"
        trail.scale = (size * 0.26, size * 0.023, size * 0.017)
        trail.rotation_euler[2] = heading
        trail.data.materials.append(exhaust)


def skybridge(name, start, end, width, coat):
    dx, dy = end[0] - start[0], end[1] - start[1]
    length = math.hypot(dx, dy)
    normal_x, normal_y = -dy / length, dx / length
    rows = []
    for step in range(17):
        t = step / 16
        x, y, z = (
            left + (right - left) * t for left, right in zip(start, end, strict=True)
        )
        z += 0.6 * math.sin(math.pi * t)
        rows.append(
            [
                (x + normal_x * width * side, y + normal_y * width * side, z + height)
                for side, height in (
                    (-0.67, -0.29),
                    (0.67, -0.29),
                    (1, 0.12),
                    (-1, 0.12),
                )
            ]
        )
    shell(name, coat, rows, 0.025)
