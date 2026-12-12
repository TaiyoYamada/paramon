"""3つの会場の遠景用。原点から +Y を正面、+Z を上とし、1 m を1単位にする。"""

import math
from functools import lru_cache

import bpy
from mathutils import Vector
from render_hangar import part


def point(angle, radius, z=0):
    radians = math.radians(angle)
    return Vector((radius * math.sin(radians), radius * math.cos(radians), z))


def label_object(name, data, xyz=(0, 0, 0)):
    item = bpy.data.objects.new(name, data)
    item.location = xyz
    bpy.context.collection.objects.link(item)
    return item


def mesh(name, mat, vertices, faces):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.materials.append(mat)
    return label_object(name, data)


def box(name, mat, xyz, size, angle=0, bevel=0.025):
    return part(name, mat, xyz, size, bevel, (0, 0, -angle))


@lru_cache(None)
def cylinder(mat, sides, taper):
    vertices = []
    faces = []
    for z, radius in ((0, 1), (1, taper)):
        for i in range(sides):
            t = i * math.tau / sides
            vertices.append((math.cos(t) * radius, math.sin(t) * radius, z))
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, j + sides, i + sides))
    faces.extend([tuple(reversed(range(sides))), tuple(range(sides, sides * 2))])
    data = bpy.data.meshes.new("Column")
    data.from_pydata(vertices, [], faces)
    data.materials.append(mat)
    return data


def link(mat, start, end, radius, taper=1, sides=12):
    ray = Vector(end) - Vector(start)
    item = label_object("Strut", cylinder(mat, sides, taper), start)
    item.rotation_euler = ray.to_track_quat("Z", "Y").to_euler()
    item.scale = radius, radius, ray.length
    return item
