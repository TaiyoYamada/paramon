"""草原の向こうに伸びる飛行場と高原の街。"""

import math
from functools import lru_cache
from pathlib import Path
from random import Random

import bpy
from land import (
    box,
    grass,
    hills,
    label_object,
    leaves,
    link,
    meadow,
    mesh,
    point,
    random,
    rng,
    rock,
    surface,
    tree,
    vista,
    wire,
)
from mathutils import Vector


@lru_cache(None)
def tuft(material, variant):
    seed = Random(312 + variant)
    vs = []
    fs = []
    for _ in range(110):
        angle = seed.uniform(0, 360)
        base = point(angle, seed.random() ** 0.5)
        blade = point(angle + 90, seed.uniform(0.008, 0.035))
        height = seed.uniform(0.35, 0.9)
        top = base + point(angle, seed.uniform(0.22, 0.65), height)
        mid = base.lerp(top, 0.43) + Vector((0, 0, height * 0.17))
        k = len(vs)
        vs.extend((base - blade, base + blade, mid + blade, mid - blade, top))
        fs.extend(((k, k + 1, k + 2, k + 3), (k + 3, k + 2, k + 4)))
    data = bpy.data.meshes.new("Brush")
    data.from_pydata(vs, [], fs)
    data.materials.append(material)
    return data


def verge(pal):
    dry = surface("Straw", "A49039", "E4C779", 1.6, 0.016)
    spring = surface("Blade", "546124", "A2AA3B", 1.8, 0.016)
    rose = surface("Meadow buds", "A44016", "FFB041", 4, 0.015)
    for _ in range(280):
        path = random(-180, 180)
        radius = random(17, 37)
        mat = rng.choice([pal.olive, pal.moss, spring, spring, dry])
        for _ in range(rng.randint(5, 17)):
            root = point(path + random(-4, 4), radius + random(-1.8, 1.8), -0.34)
            size = random(0.53, 1.18)
            obj = label_object("Brush", tuft(mat, rng.randrange(4)), root)
            obj.scale = (size, size * 0.73, size)
            obj.rotation_euler.z = random(-math.pi, math.pi)
    for j in range(94):
        center = point(random(-180, 180), random(21, 44), -0.31)
        color = rng.choice((pal.forest, pal.olive, spring))
        for k in range(7):
            pos = center + point(k * 55, random(0.16, 1.24), 0.26)
            size = random(0.56, 1.53)
            item = label_object("Thicket", leaves(color, rng.randrange(6)), pos)
            item.scale = (size, size * 0.75, size * random(0.54, 1.32))
            if k == 1 and j % 3 == 0:
                item = label_object(
                    "Buds", leaves(rose, k), pos + Vector((0, 0, size * 0.33))
                )
                item.scale = (size * 0.71, size * 0.71, size * 0.42)


def outpost(pal, angle, dist):
    origin = point(angle, dist)
    right = point(angle + 90, 1)
    depth = point(angle, 1)

    def pos(x, y, z):
        return origin + right * x + depth * y + Vector((0, 0, z))

    for i in range(-5, 6):
        x = i * 2.2
        link(pal.slate, pos(x, 0, -0.64), pos(x, 0, 0.85), 0.078, 1, 8)
        link(pal.chalk, pos(x, 0, 0.86), pos(x, 0, 0.96), 0.087, 1, 8)
        if i % 3 == 0:
            link(pal.lamp, pos(x, 0, 0.96), pos(x, 0, 1.03), 0.068, 1, 8)
        if i < 5:
            for h in (0.35, 0.74):
                link(pal.tin, pos(x, 0, h), pos(x + 2.2, 0, h), 0.042)
    for i in range(3):
        p = pos(-9.8 + 1.4 * i, 0.57, 0)
        h = 2.8 + i * 0.47
        link(pal.tin, p - Vector((0, 0, 0.56)), p + Vector((0, 0, h)), 0.049)
        link(pal.chalk, p + Vector((0, 0, h)), p + Vector((0, 0, h + 0.078)), 0.077)
        for j, material in enumerate(
            (
                pal.orange if i % 2 else pal.slate,
                pal.chalk,
                pal.orange if i % 2 else pal.slate,
            )
        ):
            z = (h - 0.32, h - 0.59, h - 1.47)[j]
            span = (0.37, 0.13, 1.6)[j]
            box(
                "Pennant",
                material,
                p + right * 0.293 + Vector((0, 0, z)),
                (0.52, 0.033, span),
                angle,
                0.012,
            )
    for j in range(4):
        x = 6 + j % 3 * 0.86
        y = 1.2 + j % 2 * 1.35
        box(
            "Cargo",
            pal.orange if j % 3 else pal.chalk,
            pos(x, y, 0.35),
            (0.83, 1.14, 0.86),
            angle,
            0.065,
        )
        for h in (0.21, 0.63):
            box("Strap", pal.slate, pos(x, y, h), (0.85, 1.16, 0.09), angle, 0.017)
        box("Grip", pal.tin, pos(x, y - 0.58, 0.45), (0.33, 0.032, 0.16), angle, 0.01)


def terminal(pal, degrees, distance, units):
    origin = point(degrees, distance)
    right = point(degrees + 90, 1)
    depth = point(degrees, 1)

    def pos(x, y, z):
        return origin + right * x + depth * y + Vector((0, 0, z))

    def slab(mat, xyz, size, bevel=0.045):
        return box("Hangar", mat, pos(*xyz), size, degrees, bevel)

    for i in range(units):
        x = i * 15.3
        slab(pal.slate, (x, 4, 3), (14.8, 10, 8), 0.7)
        slab(pal.rubber, (x, -1.24, 2.22), (11.35, 0.46, 5.74), 0.12)
        slab(pal.tin, (x, 2, 7), (10, 5, 1), 0.24)
        slab(pal.slate, (x, 2, 7.54), (9.3, 4.6, 0.16))
        for j in range(12):
            slab(pal.tin, (x - 4.25 + j * 0.77, 2, 7.66), (0.12, 4.4, 0.11))
        for j in range(15):
            slab(
                pal.tin if i % 2 == 0 else pal.slate,
                (x, -1.49, -0.2 + j * 0.35),
                (10.86, 0.08, 0.33),
                0.018,
            )
        for s in (-1, 1):
            slab(pal.chalk, (x + 6.59 * s, 3.38, 2.49), (1.86, 11.1, 7), 0.14)
            for z in (0.7, 1.25, 1.8):
                slab(pal.orange, (x + s * 6.53, -2.23, z), (1.87, 0.18, 0.32))
            slab(pal.tin, (x + s * 6.57, -2.16, 3.8), (1.21, 0.26, 2.29))
            slab(pal.lamp, (x + s * 6.57, -2.32, 3.82), (0.19, 0.08, 1.87))
            slab(pal.orange, (x + s * 5.61, -1.87, 2.21), (0.22, 0.58, 5.6))
            for j in range(3):
                link(
                    pal.tin,
                    pos(x + s * (4.35 + j * 0.25), -0.8, 6),
                    pos(x + s * (4.35 + j * 0.25), -0.8, 7.75 + j * 0.44),
                    0.048,
                )
            for j in range(6):
                slab(
                    pal.orange if j == 0 else pal.chalk,
                    (x + s * (6.96 - 0.273 * j), 3.38, 5.78 + 0.268 * j),
                    (0.88, 11.18, 0.91),
                )
        slab(pal.chalk, (x, 3.41, 7.04), (11.1, 11.14, 1.49), 0.18)
        slab(pal.orange, (x, -2, 6.57), (9, 0.61, 0.32))
        slab(pal.glass, (x, -2.06, 7.19), (7.3, 0.5, 0.53))
        for k in range(-3, 4):
            slab(pal.chalk, (x + k * 1.003, -2.33, 7.12), (0.092, 0.13, 0.722))
        slab(pal.orange, (x, -1.77, 5.16), (11.4, 0.7, 0.34))
        slab(pal.rubber, (x, -2.05, 5.8), (11.28, 0.24, 0.92))
        for k in range(-4, 5):
            slab(pal.tin, (x + k * 1.16, -2.24, 5.78), (0.045, 0.14, 0.86))
            slab(pal.lamp, (x + k * 1.16 + 0.37, -2.28, 5.48), (0.57, 0.09, 0.062))
        slab(pal.tin, (x, -6.5, -0.08), (14.73, 9, 0.14))
        for k in range(8):
            slab(pal.yellow, (x, -10.5 + k * 1.1, 0.004), (0.13, 0.7, 0.025), 0)


def windsock(pal, angle, distance):
    root = point(angle, distance)
    apex = root + Vector((0, 0, 6))
    link(pal.slate, root - Vector((0, 0, 1)), apex, 0.095, 0.61)
    link(pal.chalk, apex, apex + Vector((0, 0, 0.4)), 0.05)
    link(pal.lamp, apex + Vector((0, 0, 0.4)), apex + Vector((0, 0, 0.57)), 0.069)
    last = apex + Vector((0.29, 0.12, -0.05))
    for i in range(7):
        tip = last + Vector((0.46, 0.14, -0.083 - 0.017 * i))
        link(
            pal.orange if i % 2 == 0 else pal.chalk,
            last,
            tip,
            0.46 - 0.033 * i,
            0.925,
            16,
        )
        last = tip


def city(pal):
    for i in range(95):
        angle = random(61, 105)
        base = point(angle, random(110, 174), -3)
        height = random(9, 32) * (1.42 - abs(82 - angle) / 21)
        width = random(2.8, 7.6)
        box(
            "Tower",
            rng.choice((pal.chalk, pal.tin, pal.glass)),
            base + Vector((0, 0, height / 2)),
            (width, width, height + 6),
            angle,
            0.33,
        )
        for floor in range(1, int(height / 2)):
            if i % 3 and floor % 3 == 0:
                continue
            box(
                "Window",
                pal.glass,
                base + Vector((0, 0, floor * 2)),
                (width + 0.05, width + 0.05, 0.97),
                angle,
                0.35,
            )
        for j in range(2):
            box(
                "Crown",
                pal.glass if j == 0 else pal.chalk,
                base + Vector((0, 0, height + 3 + j)),
                (width - 0.5 * j, width - 0.5 * j, 1),
                angle,
                0.13,
            )
    for i in range(3):
        h = 43 - i * 11
        p = point(79 + i * 4, 140)
        link(pal.chalk, p, p + Vector((0, 0, h)), 5, 0.18, 7)
        link(
            pal.glass, p + Vector((1, -1, 0)), p + Vector((1, -1, h * 0.89)), 5, 0.14, 7
        )
        link(
            pal.chalk, p + Vector((0, 0, h)), p + Vector((0, 0, h + 6)), 0.29, 0.035, 7
        )
    for i in range(18):
        p = point(54 + i * 3.7, 82)
        q = point(57.7 + i * 3.7, 82)
        top = Vector((0, 0, 4.78))
        link(pal.tin, p - Vector((0, 0, 2)), p + top, 0.57, 0.72)
        link(pal.rubber, p + top, q + top, 0.42)
        link(pal.chalk, p + top * 1.12, q + top * 1.12, 0.51)


def turbine(pal, angle, distance, height, turn):
    base = point(angle, distance, -2)
    top = base + Vector((0, 0, height))
    link(pal.chalk, base, top, 1.05, 0.45, 24)
    link(pal.orange, top - Vector((0, 0, 2)), top, 0.52)
    link(pal.tin, top + Vector((0, 1.58, 0)), top + Vector((0, -0.88, 0)), 0.82)
    hub = top - Vector((0, 1.05, 0))
    link(pal.chalk, hub + Vector((0, 0.17, 0)), hub - Vector((0, 1, 0)), 0.96, 0.19, 16)
    for wing in range(3):
        theta = math.radians(turn + 120 * wing)
        direction = Vector((math.sin(theta), 0, math.cos(theta)))
        side = Vector((math.cos(theta), 0.15, -math.sin(theta)))
        profile = [
            (0.01, 0, 0.12),
            (0.16, -0.12, 0.9),
            (0.53, -0.82, 0.58),
            (0.61, -1.21, 0.095),
        ]
        vs = []
        for reach, c, w in profile:
            for shift in (c - w, c + w):
                vs.append(hub + direction * height * reach + side * shift)
        mesh("Rotor", pal.chalk, vs, [(0, 1, 3, 2), (2, 3, 5, 4), (4, 5, 7, 6)])


def build(pal):
    ridge = surface("Ridge", "43494A", "959D91", 0.11, 0.78)
    hills(ridge, 216, 170, 121, -18, 2)
    hills(pal.forest, 126, 96, 47, -10, 7)
    ground = surface("Grass", "76713B", "AD9D59", 0.56, 0.29)
    meadow(ground, 130, 1.8, 4)
    art = Path(__file__).resolve().parent / "art/Grassland.png"
    vista(art, 4, 109, 45, 0.383, 87, 1.22, top=0.79)
    for angle in (
        -164,
        -157,
        -133,
        -125,
        -61,
        -51,
        -26,
        -20,
        17,
        32,
        39,
        47,
        99,
        127,
        139,
        151,
        178,
    ):
        tree(pal, point(angle, random(24, 41), -0.52), random(4.6, 10))
    for _ in range(66):
        angle = random(-180, 180)
        if abs(angle) < 18:
            continue
        tree(pal, point(angle, random(49, 77), -1.1), random(4.2, 10.5))
    for angle in (-47, -39, 41, 51, 139, 171):
        tree(pal, point(angle, random(20, 36), -0.6), random(10, 14), pal.olive)
    for i in range(33):
        a = random(-180, 180)
        r = random(21, 36)
        for k in range(rng.randint(3, 11)):
            scale = random(0.19, 1.24)
            rock(
                pal.stone if k % 4 else pal.moss,
                point(a + random(-5, 5), r + random(-1.2, 1.2), -0.32),
                (scale * 1.21, scale * 0.86, scale * 0.74),
            )
    grass(pal, 16, 14, 8800)
    terminal(pal, -43, 42, 1)
    terminal(pal, -103, 45, 2)
    terminal(pal, 115, 48, 1)
    windsock(pal, -28, 29)
    windsock(pal, 112, 31)
    windsock(pal, -124, 40)
    city(pal)
    for k in range(6):
        turbine(pal, 143 + k * 7, random(71, 108), random(19, 30), random(-30, 30))
    previous = None
    for j in range(9):
        p = point(-99 + j * 6, 27)
        top = p + Vector((0, 0, 2.7))
        link(pal.tin, p - Vector((0, 0, 0.6)), top, 0.069)
        if previous:
            wire(
                pal.slate,
                [previous, previous.lerp(top, 0.5) - Vector((0, 0, 0.31)), top],
                0.021,
            )
        previous = top
    verge(pal)
    for direction, dist in [(-6, 31), (-79, 29), (-135, 36), (73, 32), (174, 28)]:
        outpost(pal, direction, dist)
