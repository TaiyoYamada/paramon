"""海辺と森に住む対戦相手（モデル11〜20）の造形。"""

from math import cos, pi, sin, tau

from __main__ import ellipse, joint, mesh, ocean_skin


SIDES = ((-1, "Left"), (1, "Right"))


def body(head):
    joint("Body", "", (0, 0, 0))
    joint("Head", "Body", head)


def sweep(name, group, material, sections, side=1, guide=(1, 0, 0), sides=32):
    ocean_skin(
        name,
        group,
        material,
        [((side * x, y, z), width, depth) for x, y, z, width, depth in sections],
        guide=guide,
        sides=sides,
    )


def radial(name, group, material, rings, lobes=0, ripple=0, segments=96):
    vertices = []
    for index in range(len(rings) - 1):
        a, b = rings[index : index + 2]
        before = rings[max(index - 1, 0)]
        after = rings[min(index + 2, len(rings) - 1)]
        for step in range(4):
            t = step / 4
            vertices.extend(
                radial_ring(
                    tuple(
                        q + t * ((r - p) / 2 + t * (p - 2.5 * q + 2 * r - s / 2
                                                     + t * (-p + 3 * q - 3 * r + s) / 2))
                        for p, q, r, s in zip(before, a, b, after)
                    ),
                    lobes,
                    ripple,
                    segments,
                )
            )
    vertices.extend(radial_ring(rings[-1], lobes, ripple, segments))
    faces = [tuple(range(segments))]
    for offset in range(0, len(vertices) - segments, segments):
        for i in range(segments):
            a = offset + i
            b = offset + (i + 1) % segments
            faces.append((a, a + segments, b + segments, b))
    faces.append(tuple(reversed(range(len(vertices) - segments, len(vertices)))))
    mesh(name, group, material, vertices, faces, True)


def radial_ring(ring, lobes, ripple, segments):
    y, rx, rz, z = ring
    points = []
    for i in range(segments):
        angle = i * tau / segments
        radius = 1 + ripple * cos(lobes * angle)
        points.append((rx * radius * cos(angle), y, z + rz * radius * sin(angle)))
    return points


def eyes(x, y, z, size, rim, iris, angle=0):
    for side, tag in SIDES:
        ellipse(tag + " eye socket", "Head", rim, (side * x, y, z), (
            size * 1.25, size * .98, size * .66
        ), side * angle)
        ellipse(tag + " sclera", "Head", "porcelain", (side * x, y, z + size * .097), (
            size, size * .74, size * .58
        ), side * angle)
        ellipse(tag + " iris", "Head", "iris_" + iris, (
            side * (x - size * .08), y - size * .028, z + size * .345
        ), (size * .51, size * .58, size * .23))
        ellipse(tag + " pupil", "Head", "visor", (
            side * (x - size * .10), y - size * .03, z + size * .439
        ), (size * .29, size * .43, size * .115))
        ellipse(tag + " reflection", "Head", "porcelain", (
            side * (x - size * .15), y + size * .075, z + size * .49
        ), (size * .12, size * .13, size * .065))


def armored_legs(hip, knee, foot, main, edge, toes):
    for side, tag in SIDES:
        for rear in (False, True):
            direction = -1 if rear else 1
            upper = tag + ("RearLeg" if rear else "Leg")
            lower = tag + ("RearShin" if rear else "Shin")
            x0, y0, z0 = hip
            x1, y1, z1 = knee
            x2, y2, z2 = foot
            joint(upper, "Body", (side * x0, y0, direction * z0))
            joint(lower, upper, (side * x1, y1, direction * z1))
            sweep("Carapace on thigh", upper, main, [
                (x0, y0, direction * z0, .082, .105),
                ((x0 + x1) / 2, (y0 + y1) / 2, direction * (z0 + z1) / 2, .078, .114),
                (x1, y1, direction * z1, .064, .070),
            ], side)
            sweep("Tarsus", lower, edge, [
                (x1, y1 + .03, direction * z1, .066, .078),
                (x1 - .015, y1 * .67, direction * (z1 + z2) / 2, .083, .073),
                (x2, max(y2, .025), direction * z2, .074, .045),
                (x2, .019, direction * z2 + .055, .060, .018),
            ], side)
            for i in range(toes):
                dx = (i - (toes - 1) / 2) * .044
                sweep("Toe claw", lower, "sand", [
                    (x2 + dx, .040, direction * z2, .028, .030),
                    (x2 + dx, .025, direction * z2 + .072, .022, .021),
                    (x2 + dx, .008, direction * z2 + .111, .007, .007),
                ], side, sides=18)


def middle_legs(hip_y, knee_x, main, edge):
    for side, tag in SIDES:
        for direction, suffix in ((1, ""), (-1, "Rear")):
            sweep("Middle leg armor", tag + suffix + "Leg", main, [
                (.25, hip_y, direction * .073, .080, .071),
                (.48, hip_y + .04, direction * .104, .077, .076),
                (knee_x, .48, direction * .16, .052, .059),
            ], side, guide=(0, 0, 1))
            sweep("Middle walking claw", tag + suffix + "Shin", edge, [
                (knee_x, .49, direction * .16, .052, .061),
                (knee_x + .026, .32, direction * .19, .046, .057),
                (knee_x - .018, .135, direction * .23, .032, .041),
                (knee_x - .048, .033, direction * .263, .010, .013),
            ], side)


def crab():
    body((0, 1.12, .28))
    armored_legs((.31, .64, .24), (.75, .55, .39), (.69, .047, .42), "ruby", "wine", 2)
    middle_legs(.63, .78, "orange", "ruby")
    radial("Ribbed carapace", "Body", "orange", [
        (.57, .30, .26, -.10), (.64, .49, .37, -.05), (.77, .60, .47, -.04),
        (.97, .58, .45, -.05), (1.13, .43, .37, -.08), (1.20, .19, .21, -.10),
        (1.21, .025, .025, -.10),
    ], 10, .047)
    radial("Serrated lip", "Body", "ruby", [
        (.72, .51, .41, -.04), (.77, .61, .48, -.04), (.84, .605, .475, -.04),
        (.90, .57, .45, -.04),
    ], 10, .058)
    sweep("Mouth plate", "Head", "ruby", [
        (0, .71, .34, .11, .05), (0, .83, .42, .24, .074), (0, 1.0, .39, .20, .079),
        (0, 1.06, .32, .10, .04),
    ])
    for side, tag in SIDES:
        sweep("Eyestalk", "Head", "gold", [
            (.17, .95, .39, .065, .07), (.23, 1.16, .43, .061, .067),
            (.28, 1.32, .45, .086, .076),
        ], side)
        claw = tag + "Arm"
        joint(claw, "Body", (side * .44, .82, .24))
        sweep("Raised pincer arm", claw, "ruby", [
            (.43, .81, .25, .103, .108), (.69, .88, .36, .124, .113),
            (.72, 1.06, .48, .111, .106), (.69, 1.16, .57, .12, .131),
        ], side)
        sweep("Pincer palm", claw, "orange", [
            (.69, 1.05, .53, .095, .104), (.70, 1.29, .63, .22, .194),
            (.69, 1.47, .67, .204, .151), (.67, 1.55, .69, .143, .128),
        ], side)
        for x, end, color in ((.83, .67, "orange"), (.53, .62, "ruby")):
            sweep("Hooked pincer finger", claw, color, [
                (x, 1.41, .67, .126, .129), (x, 1.61, .69, .108, .10),
                ((2 * x + end) / 3, 1.76, .73, .069, .064),
                (end, 1.83 if x > .7 else 1.73, .78, .010, .012),
            ], side)
            for i in range(3):
                sweep("Pincer tooth", claw, "gold", [
                    (x, 1.52 + i * .064, .76, .042, .041),
                    (x + (.066 if x < .7 else -.073), 1.56 + i * .061, .77, .008, .010),
                ], side, guide=(0, 0, 1), sides=16)
    eyes(.28, 1.32, .46, .157, "wine", "gold", -9)


def jellyfish():
    body((0, 1.56, .42))
    radial("Scalloped bell", "Head", "violet", [
        (1.30, .44, .43, 0), (1.33, .62, .52, 0), (1.42, .65, .55, 0),
        (1.63, .57, .47, -.015), (1.83, .41, .33, -.034),
        (1.95, .24, .20, -.03), (1.98, .028, .024, -.02),
    ], 12, .045)
    radial("Charged rim", "Head", "pink", [
        (1.31, .56, .48, 0), (1.35, .65, .55, 0), (1.39, .66, .555, .0),
        (1.42, .63, .53, 0),
    ], 12, .046)
    radial("Gill crown", "Body", "ocean", [
        (1.21, .18, .19, -.016), (1.28, .45, .43, 0), (1.34, .47, .44, 0),
        (1.39, .30, .30, 0),
    ], 12, .105)
    for side, tag in SIDES:
        group = tag + "Arm"
        joint(group, "Body", (side * .24, 1.30, 0))
        for i in range(6):
            angle = (i + .5) * pi / 6
            x, z = .42 * sin(angle), .37 * cos(angle)
            length = .63 + .25 * sin(i * 2.4) ** 2
            sweep("Scalloped ribbon", group, "ocean" if i % 2 else "lavender", [
                (x, 1.34, z, .054, .033), (x + .064, 1.18, z + .062, .066, .031),
                (x + .023, 1.02, z + .089, .052, .021),
                (x - .050, 1.28 - length * .55, z + .04, .044, .017),
                (x + .01, 1.28 - length * .82, z - .045, .024, .014),
                (x + .10, 1.28 - length, z - .12, .006, .005),
            ], side)
    for i in range(12):
        angle = i * tau / 12
        wave = cos(angle)
        crest = sin(angle)
        sweep("Bell rib", "Head", "lavender", [
            (.56 * wave, 1.55, .48 * crest - .014, .026, .017),
            (.45 * wave, 1.73, .39 * crest - .029, .024, .015),
            (.32 * wave, 1.87, .273 * crest - .030, .013, .009),
            (.18 * wave, 1.95, .15 * crest - .025, .005, .004),
        ], sides=20)
    eyes(.23, 1.63, .43, .175, "wine", "violet", -7)
    sweep("Bell smile", "Head", "wine", [
        (-.10, 1.53, .508, .014, .014), (0, 1.50, .521, .019, .017),
        (.10, 1.53, .508, .014, .014),
    ], guide=(0, 1, 0))


def manta():
    body((0, 1.29, .30))
    joint("Tail", "Body", (0, 1.28, -.48))
    sweep("Flattened ray body", "Body", "ocean", [
        (0, 1.26, -.59, .055, .028), (0, 1.26, -.38, .208, .105),
        (0, 1.28, -.10, .404, .166), (0, 1.33, .25, .356, .179),
        (0, 1.35, .59, .235, .095), (0, 1.34, .72, .13, .026),
    ], sides=64)
    sweep("Ivory belly", "Body", "porcelain", [
        (0, 1.20, -.45, .134, .034), (0, 1.17, -.10, .31, .084),
        (0, 1.21, .25, .32, .085), (0, 1.28, .61, .22, .058),
        (0, 1.31, .72, .12, .023),
    ], sides=48)
    sweep("Trailing whip", "Tail", "teal", [
        (0, 1.27, -.48, .079, .040), (0, 1.23, -.68, .06, .041),
        (.09, 1.13, -.87, .039, .031), (.22, 1.18, -1.04, .023, .022),
        (.36, 1.35, -1.11, .021, .025), (.40, 1.56, -1.08, .008, .009),
    ])
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * .26, 1.28, .07))
        sweep("Swept pectoral fin", wing, "ocean", [
            (.25, 1.29, -.04, .450, .139), (.46, 1.30, -.079, .424, .106),
            (.63, 1.43, -.113, .343, .067), (.80, 1.62, -.21, .255, .049),
            (.94, 1.83, -.36, .107, .026), (.968, 1.96, -.478, .009, .012),
        ], side, guide=(0, 0, 1), sides=64)
        sweep("Fin underside", wing, "porcelain", [
            (.28, 1.22, .01, .389, .083), (.47, 1.22, -.055, .358, .060),
            (.66, 1.38, -.109, .276, .050), (.81, 1.59, -.203, .192, .030),
            (.93, 1.78, -.35, .081, .012), (.96, 1.93, -.46, .008, .006),
        ], side, guide=(0, 0, 1), sides=48)
        sweep("Cephalic lobe", "Head", "teal", [
            (.24, 1.30, .52, .073, .096), (.33, 1.32, .65, .085, .072),
            (.34, 1.37, .77, .058, .056), (.27, 1.47, .81, .023, .025),
        ], side)
        for i in range(4):
            z = .13 + i * .097
            sweep("Gill slit", "Head", "teal", [
                (.108, 1.125 + .016 * i, z, .012, .008),
                (.193, 1.132 + .020 * i, z - .046, .009, .012),
                (.242, 1.144 + .023 * i, z - .051, .006, .006),
            ], side, guide=(0, 1, 0), sides=16)
    eyes(.21, 1.44, .60, .148, "teal", "blue", 9)


def scorpion():
    body((0, .83, .43))
    armored_legs((.23, .57, .28), (.62, .55, .41), (.55, .047, .54), "wine", "slate", 1)
    middle_legs(.58, .65, "gold", "wine")
    sweep("Ventral armor", "Body", "slate", [
        (0, .62, -.57, .088, .096), (0, .63, -.42, .258, .179),
        (0, .66, -.15, .351, .226), (0, .70, .19, .347, .228),
        (0, .71, .50, .239, .153),
    ], sides=60)
    for i in range(7):
        z = .29 - i * .123
        width = .34 - .16 * (i / 6) ** 2
        sweep("Overlapping saddle", "Body", "sand" if i % 3 == 0 else "gold", [
            (0, .74, z - .110, width * .90, .092),
            (0, .75, z - .051, width, .173),
            (0, .72, z + .071, width * .94, .134),
        ], sides=48)
    tail = [
        (0, .72, -.46), (0, .86, -.68), (0, 1.10, -.85),
        (.06, 1.38, -.90), (.11, 1.69, -.79), (.15, 1.88, -.53),
        (.13, 1.89, -.29), (.089, 1.82, -.15),
    ]
    joint("Tail", "Body", tail[0])
    sweep("Tail tendons", "Tail", "slate", [
        (*point, .106 - i * .009, .111 - i * .010)
        for i, point in enumerate(tail)
    ])
    for i, (a, b) in enumerate(zip(tail, tail[1:])):
        radius = .133 - .009 * i
        sweep("Segmented metasoma", "Tail", "gold", [
            (*a, radius * .74, radius * .71),
            (*(p * .60 + q * .40 for p, q in zip(a, b)), radius, radius),
            (*(p * .12 + q * .88 for p, q in zip(a, b)), radius * .85, radius * .79),
            (*b, radius * .61, radius * .62),
        ])
    sweep("Recurved sting", "Tail", "ruby", [
        (.14, 1.87, -.25, .099, .090), (.078, 1.83, -.105, .084, .074),
        (.04, 1.73, -.055, .057, .059), (.008, 1.61, -.11, .012, .011),
    ])
    sweep("Visored head", "Head", "sand", [
        (0, .69, .30, .22, .12), (0, .81, .43, .256, .17),
        (0, .81, .58, .19, .105), (0, .73, .63, .105, .03),
    ])
    for side, tag in SIDES:
        claw = tag + "Arm"
        joint(claw, "Body", (side * .25, .68, .27))
        sweep("Claw foreleg", claw, "gold", [
            (.24, .68, .28, .068, .086), (.53, .65, .47, .103, .078),
            (.58, .73, .66, .115, .113), (.53, .86, .79, .139, .096),
        ], side, guide=(0, 1, 0))
        for offset in (-.09, .09):
            sweep("Blade pincer", claw, "wine", [
                (.53 + offset / 2, .84, .75, .076, .072),
                (.52 + offset, .92, .96, .062, .057),
                (.50 + offset, .94, 1.06, .043, .039),
                (.48 + offset / 4, .88, 1.14, .007, .009),
            ], side)
    eyes(.118, .875, .57, .129, "wine", "amber", 19)


def mushroom():
    body((0, 1.40, .37))
    radial("Pleated stem", "Body", "sand", [
        (.42, .08, .10, 0), (.45, .22, .20, -.08), (.59, .30, .31, -.075),
        (.85, .29, .28, 0), (1.11, .27, .25, .07), (1.37, .31, .29, .07),
        (1.45, .23, .24, .06),
    ], 7, .11)
    radial("Folded gills", "Head", "lavender", [
        (1.29, .27, .25, .07), (1.34, .45, .36, .02), (1.41, .68, .54, -.01),
        (1.46, .79, .65, -.02), (1.53, .76, .62, -.012),
    ], 32, .051)
    radial("Fly agaric cap", "Head", "ruby", [
        (1.43, .704, .58, -.02), (1.50, .80, .66, -.02), (1.62, .82, .67, -.04),
        (1.77, .74, .61, -.08), (1.94, .55, .47, -.14), (2.05, .31, .30, -.19),
        (2.10, .026, .028, -.23),
    ], 5, .065)
    for i in range(17):
        angle = i * 2.39996
        level = (i % 3) / 2
        x = (.62 - .32 * level) * cos(angle)
        z = -.08 - .10 * level + (.5 - .26 * level) * sin(angle)
        y = 1.835 + .182 * level
        size = .095 + .073 * sin(i * 3.3) ** 2
        ellipse("Cap scale", "Head", "sand", (x, y, z), (size, size * .40, size * .80), 19 * cos(angle))
    for side, tag in SIDES:
        arm = tag + "Arm"
        joint(arm, "Body", (side * .22, .88, .01))
        sweep("Root arm", arm, "sand", [
            (.20, .88, .01, .131, .142), (.33, .86, .04, .114, .126),
            (.49, .92, .16, .092, .107), (.57, 1.09, .26, .074, .074),
            (.52, 1.20, .31, .026, .031),
        ], side, guide=(0, 0, 1))
        for i in range(3):
            sweep("Rootlet", "Body", "gold", [
                (.17 + i * .054, .65, .095 - i * .13, .049, .048),
                (.25 + i * .059, .54, .16 - i * .13, .049, .043),
                (.34 + i * .063, .46, .19 - i * .15, .015, .015),
            ], side, sides=18)
    eyes(.142, 1.24, .315, .167, "wine", "leaf", -6)
    sweep("Stem smile", "Head", "wine", [
        (-.074, 1.101, .342, .011, .011), (0, 1.081, .351, .016, .012),
        (.083, 1.112, .341, .011, .010),
    ], guide=(0, 1, 0))


def cobra():
    body((0, 1.68, .36))
    joint("Tail", "Body", (-.39, .16, -.42))
    joint("Jaw", "Head", (0, 1.60, .40))
    sweep("Ground coil and raised neck", "Body", "moss", [
        (-.46, .14, -.52, .11, .123), (-.61, .18, -.10, .14, .16),
        (-.37, .17, .37, .17, .148), (.19, .16, .38, .19, .148),
        (.57, .18, .03, .166, .145), (.38, .21, -.37, .17, .145),
        (.02, .42, -.24, .176, .158), (-.13, .72, -.03, .162, .15),
        (-.10, 1.05, .13, .175, .17), (-.035, 1.39, .19, .217, .173),
        (0, 1.68, .29, .231, .179), (0, 1.83, .35, .178, .135),
    ], guide=(0, 0, 1), sides=64)
    sweep("Tapered coil tip", "Tail", "moss", [
        (-.43, .15, -.50, .101, .105), (-.18, .11, -.69, .083, .092),
        (.19, .086, -.79, .066, .079), (.41, .073, -.76, .05, .065),
        (.58, .091, -.58, .016, .021), (.56, .11, -.48, .007, .008),
    ], guide=(0, 1, 0))
    for side, tag in SIDES:
        hood = tag + "Wing"
        joint(hood, "Body", (side * .12, 1.30, .18))
        sweep("Expanded hood", hood, "moss", [
            (.11, 1.33, .173, .455, .143), (.28, 1.37, .19, .432, .135),
            (.45, 1.41, .213, .349, .077), (.58, 1.44, .24, .227, .041),
            (.64, 1.49, .27, .115, .02), (.66, 1.52, .28, .022, .008),
        ], side, guide=(0, 1, 0), sides=64)
        for i in range(11):
            t = i / 10
            y = 1.04 + .68 * t
            sweep("Hood scale rib", hood, "leaf", [
                (.19, y, .30, .019, .017), (.38 + .12 * sin(pi * t), y + .05, .31, .02, .019),
                (.40 + .22 * sin(pi * t), y + .092, .285, .009, .009),
            ], side, guide=(0, 0, 1), sides=18)
        sweep("Hood eye marking", hood, "gold", [
            (.332, 1.39, .312, .021, .02), (.384, 1.49, .326, .047, .023),
            (.46, 1.53, .31, .055, .025), (.522, 1.52, .302, .021, .015),
        ], side)
    for i in range(12):
        y = .63 + .077 * i
        z = .064 + .27 * sin((i + 2) * .108)
        sweep("Ventral scale", "Body", "gold", [
            (-.226, y + .027, z, .026, .015), (-.082, y, z + .081, .044, .026),
            (.036, y - .005, z + .078, .038, .029), (.112, y + .025, z + .005, .025, .014),
        ], guide=(0, 1, 0), sides=20)
    sweep("Brow and snout", "Head", "leaf", [
        (0, 1.76, .22, .172, .154), (0, 1.76, .37, .253, .167),
        (0, 1.70, .55, .208, .10), (0, 1.67, .64, .134, .055),
    ], sides=52)
    sweep("Lower jaw", "Jaw", "sand", [
        (0, 1.61, .32, .17, .079), (0, 1.59, .51, .197, .056),
        (0, 1.62, .64, .126, .034),
    ])
    eyes(.135, 1.75, .555, .145, "moss", "amber", 18)
    for side, _ in SIDES:
        ellipse("Nostril", "Head", "moss", (side * .069, 1.706, .64), (.033, .024, .025))


def turtle():
    body((0, 1.02, .64))
    armored_legs((.34, .52, .35), (.57, .43, .49), (.56, .040, .59), "moss", "teal", 3)
    radial("Plastron", "Body", "sand", [
        (.36, .26, .38, -.08), (.40, .47, .59, -.09), (.56, .64, .76, -.085),
        (.72, .65, .77, -.08), (.77, .62, .72, -.08),
    ], 8, .019)
    radial("Carapace", "Body", "moss", [
        (.68, .59, .73, -.08), (.77, .67, .80, -.08), (.88, .67, .79, -.105),
        (1.17, .60, .70, -.137), (1.44, .44, .55, -.153),
        (1.62, .25, .34, -.16), (1.69, .042, .041, -.149),
    ], 8, .024)
    radial("Shell lip", "Body", "gold", [
        (.71, .628, .763, -.08), (.744, .674, .793, -.078),
        (.795, .683, .806, -.094), (.87, .666, .79, -.103),
    ], 8, .027)
    for i in range(10):
        angle = i * tau / 10
        x, z = cos(angle), sin(angle)
        sweep("Shell seam", "Body", "teal", [
            (.661 * x, .860, -.105 + .79 * z, .019, .013),
            (.611 * x, 1.163, -.137 + .704 * z, .020, .018),
            (.457 * x, 1.444, -.157 + .562 * z, .024, .013),
            (.238 * x, 1.634, -.164 + .326 * z, .016, .013),
            (.123 * x, 1.680, -.153 + .143 * z, .010, .008),
        ], guide=(0, 1, 0), sides=24)
        x, z = cos(angle + .21), sin(angle + .21)
        sweep("Raised scute", "Body", "leaf", [
            (.542 * x, 1.14, -.141 + .649 * z, .025, .019),
            (.505 * x, 1.295, -.148 + .607 * z, .081, .052),
            (.405 * x, 1.460, -.155 + .473 * z, .073, .046),
            (.282 * x, 1.584, -.162 + .368 * z, .013, .009),
        ], guide=(-z, 0, x), sides=34)
    joint("Jaw", "Head", (0, .93, .77))
    sweep("Wrinkled neck", "Head", "moss", [
        (0, .63, .50, .227, .186), (0, .75, .63, .194, .207),
        (0, .99, .73, .192, .168), (0, 1.11, .80, .154, .128),
    ])
    sweep("Hooked beak", "Head", "leaf", [
        (0, 1.13, .63, .153, .138), (0, 1.14, .79, .241, .185),
        (0, 1.12, .94, .224, .137), (0, 1.08, 1.07, .159, .078),
        (0, 1.025, 1.12, .052, .032),
    ], sides=52)
    sweep("Horn lower beak", "Jaw", "sand", [
        (0, 1.00, .72, .154, .105), (0, .978, .92, .182, .053),
        (0, 1.015, 1.095, .103, .03),
    ])
    eyes(.158, 1.173, .945, .144, "moss", "gold", 14)
    joint("Tail", "Body", (0, .54, -.66))
    sweep("Turtle tail", "Tail", "teal", [
        (0, .54, -.68, .142, .118), (0, .47, -.89, .084, .061),
        (.063, .51, -1.09, .029, .034), (.12, .56, -1.13, .009, .010),
    ])


def bat_membrane(group, side):
    # 指先の間で後縁が食い込み、各指の輪郭が残る。
    edges = [
        (.19, 1.47, .84, .11), (.36, 1.68, .72, .23),
        (.47, 1.88, 1.03, .20), (.58, 2.01, .94, .13),
        (.69, 1.94, 1.36, .14), (.80, 1.86, 1.24, .10),
        (.88, 1.77, 1.56, .035), (.96, 1.643, 1.627, -.015),
    ]
    vertices = []
    for x, leading, trailing, z in edges:
        vertices.extend((side * x, y, z + inset) for y, inset in (
            (leading, 0), ((leading + trailing) / 2, .080), (trailing, 0),
            (trailing, -.014), ((leading + trailing) / 2, .054), (leading, -.015),
        ))
    faces = [tuple(reversed(range(6)))]
    for offset in range(0, len(vertices) - 6, 6):
        for i in range(6):
            a = offset + i
            b = offset + (i + 1) % 6
            faces.append((a, b, b + 6, a + 6))
    faces.append(tuple(range(len(vertices) - 6, len(vertices))))
    if side < 0:
        faces = [tuple(reversed(face)) for face in faces]
    mesh("Scalloped flight membrane", group, "wine", vertices, faces, True)
    for finger in (1, 3, 5, 7):
        x, leading, trailing, z = edges[finger]
        sweep("Wing finger", group, "violet", [
            (.23, 1.44, .166, .043, .036),
            (.23 + (x - .23) * .55, (leading + trailing) / 2 + .13, z + .075, .030, .027),
            (x * .93, trailing + .115, z + .073, .019, .019),
            (x, trailing, z, .007 if finger == 7 else .014, .008 if finger == 7 else .014),
        ], side, guide=(0, 0, 1), sides=24)
    sweep(
        "Wing leading tendon", group, "lavender",
        [(x, y, z, .049 - i * .006, .048 - i * .005) for i, (x, y, _, z) in enumerate(edges)],
        side, guide=(0, 0, 1),
    )


def bat():
    body((0, 1.52, .16))
    joint("Jaw", "Head", (0, 1.39, .27))
    radial("Fur mantle", "Body", "slate", [
        (.57, .015, .026, -.055), (.65, .142, .13, -.089), (.90, .225, .19, -.068),
        (1.20, .29, .22, -.033), (1.39, .253, .232, .012),
        (1.50, .138, .113, .032),
    ], 9, .044, 64)
    radial("Throat ruff", "Head", "lavender", [
        (1.15, .105, .129, .094), (1.22, .185, .177, .120),
        (1.34, .262, .225, .147), (1.43, .22, .191, .14),
    ], 8, .071, 64)
    sweep("Short bat muzzle", "Head", "violet", [
        (0, 1.51, .097, .214, .224), (0, 1.54, .260, .279, .225),
        (0, 1.51, .391, .192, .141), (0, 1.46, .472, .105, .060),
    ], sides=50)
    sweep("Soft lower lip", "Jaw", "slate", [
        (0, 1.352, .28, .131, .079), (0, 1.349, .412, .129, .053),
        (0, 1.388, .478, .083, .035),
    ])
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * .19, 1.33, .045))
        bat_membrane(wing, side)
        ear = tag + "Ear"
        joint(ear, "Head", (side * .15, 1.68, .23))
        sweep("Long ear shell", ear, "violet", [
            (.164, 1.63, .225, .105, .081), (.228, 1.79, .224, .123, .077),
            (.268, 1.96, .199, .101, .063), (.251, 2.095, .165, .062, .043),
            (.19, 2.151, .188, .020, .016),
        ], side)
        sweep("Acoustic ear lining", ear, "lavender", [
            (.205, 1.74, .277, .073, .041), (.248, 1.87, .276, .088, .034),
            (.255, 2.013, .253, .068, .024), (.194, 2.115, .205, .015, .013),
        ], side)
        sweep("Bat fang", "Head", "porcelain", [
            (.096, 1.419, .459, .027, .030), (.102, 1.37, .46, .019, .020),
            (.095, 1.334, .443, .007, .007),
        ], side, sides=20)
    eyes(.150, 1.570, .410, .181, "slate", "violet", 8)
    ellipse("Nose", "Head", "wine", (0, 1.477, .493), (.122, .089, .053))


def squid():
    body((0, 1.27, .34))
    radial("Arrow mantle", "Body", "ruby", [
        (1.21, .20, .20, .07), (1.35, .27, .25, .02), (1.55, .285, .275, -.03),
        (1.78, .254, .233, -.18), (1.98, .149, .163, -.35),
        (2.105, .022, .037, -.52),
    ], 5, .021, 80)
    sweep("Ocular hood", "Head", "wine", [
        (0, 1.36, -.137, .138, .131), (0, 1.30, .082, .271, .196),
        (0, 1.27, .29, .291, .216), (0, 1.23, .48, .232, .156),
        (0, 1.19, .58, .122, .073),
    ], sides=60)
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * .16, 1.80, -.25))
        sweep("Mantle wing", wing, "ruby", [
            (.14, 1.83, -.244, .235, .090), (.285, 1.845, -.29, .245, .062),
            (.415, 1.868, -.345, .238, .037), (.553, 1.85, -.390, .154, .025),
            (.686, 1.79, -.426, .072, .015), (.748, 1.732, -.453, .011, .008),
        ], side, guide=(0, 1, .65), sides=48)
        arm = tag + "Arm"
        joint(arm, "Body", (side * .17, 1.13, .28))
        for i in range(4):
            sweep("Short recurved arm", arm, "ruby" if i % 2 else "gold", [
                (.058 + .053 * i, 1.17, .31 - .113 * i, .066, .069),
                (.10 + .067 * i, .963, .426 - .123 * i, .075, .069),
                (.19 + .077 * i, .712 + .028 * i, .496 - .126 * i, .056, .058),
                (.31 + .070 * i, .580 + .051 * i, .489 - .133 * i, .034, .032),
                (.43 + .051 * i, .610 + .073 * i, .445 - .14 * i, .016, .014),
                (.47 + .056 * i, .703 + .076 * i, .394 - .149 * i, .006, .007),
            ], side)
        sweep("Long hunting tentacle", arm, "wine", [
            (.22, 1.18, .223, .08, .091), (.36, 1.02, .36, .079, .075),
            (.54, .76, .52, .065, .059), (.69, .54, .64, .052, .048),
            (.84, .60, .70, .082, .058), (.909, .79, .74, .076, .047),
            (.879, .93, .76, .017, .014),
        ], side)
        for i in range(5):
            ellipse("Hunting cup", arm, "sand", (side * (.849 + .031 * sin(i * .62)), .623 + .048 * i, .748 + .009 * i), (.061, .043, .032), side * 28)
    eyes(.145, 1.312, .465, .218, "wine", "amber", 12)
    sweep("Beaked mouth", "Head", "visor", [
        (-.075, 1.182, .568, .016, .016), (0, 1.167, .581, .026, .019),
        (.075, 1.194, .568, .013, .013),
    ], guide=(0, 1, 0))


def shark():
    body((0, 1.17, .39))
    joint("Jaw", "Head", (0, 1.00, .46))
    joint("Tail", "Body", (0, 1.17, -.60))
    sweep("Hydrodynamic trunk", "Body", "ocean", [
        (0, 1.14, -.86, .070, .078), (0, 1.16, -.68, .109, .132),
        (0, 1.17, -.44, .202, .195), (0, 1.19, -.14, .317, .278),
        (0, 1.24, .16, .361, .331), (0, 1.25, .40, .345, .287),
        (0, 1.22, .57, .286, .185),
    ], sides=72)
    sweep("White shark belly", "Body", "porcelain", [
        (0, 1.091, -.76, .072, .039), (0, 1.057, -.58, .141, .072),
        (0, 1.016, -.24, .244, .118), (0, 1.012, .08, .305, .123),
        (0, 1.004, .35, .301, .095), (0, 1.021, .55, .262, .069),
    ], sides=54)
    sweep("Pointed shark snout", "Head", "ocean", [
        (0, 1.27, .29, .339, .278), (0, 1.25, .54, .318, .218),
        (0, 1.23, .67, .303, .156), (0, 1.235, .83, .243, .103),
        (0, 1.218, .932, .112, .059), (0, 1.216, .942, .025, .020),
    ], sides=62)
    sweep("Mouth recess", "Head", "wine", [
        (0, 1.056, .42, .281, .096), (0, 1.066, .64, .29, .094),
        (0, 1.086, .79, .245, .054), (0, 1.119, .864, .14, .036),
    ], sides=44)
    sweep("Lower white jaw", "Jaw", "porcelain", [
        (0, 1.011, .36, .306, .089), (0, 1.002, .54, .302, .085),
        (0, .993, .68, .26, .056), (0, 1.012, .806, .16, .045),
        (0, 1.037, .854, .083, .028),
    ], sides=54)
    for i in range(-4, 5):
        x = .054 * i
        z = .836 - .163 * (i / 4) ** 2
        y = 1.122 - .066 * abs(i / 4)
        sweep("Triangular tooth", "Head", "porcelain", [
            (x, y, z, .028, .016), (x, y - .018, z - .008, .025, .015),
            (x + .002, y - .048, z - .018, .006, .006),
        ], sides=18)
    sweep("Sickle dorsal fin", "Body", "ocean", [
        (0, 1.41, -.19, .318, .116), (0, 1.59, -.22, .260, .067),
        (0, 1.78, -.294, .196, .047), (0, 1.94, -.399, .115, .03),
        (0, 2.074, -.506, .011, .010),
    ], guide=(0, 0, 1), sides=48)
    sweep("Caudal stem", "Tail", "ocean", [
        (0, 1.16, -.60, .113, .129), (.07, 1.15, -.79, .088, .118),
        (.159, 1.15, -.974, .058, .130), (.204, 1.18, -1.104, .033, .105),
    ], sides=42)
    for direction, height in ((1, .69), (-1, .55)):
        sweep("Forked caudal fin", "Tail", "ocean", [
            (.163, 1.16, -1.006, .177, .052),
            (.206, 1.16 + direction * height * .30, -1.082, .178, .058),
            (.287, 1.16 + direction * height * .65, -1.165, .133, .044),
            (.368, 1.16 + direction * height * .92, -1.269, .055, .022),
            (.421, 1.16 + direction * height, -1.328, .009, .010),
        ], guide=(0, 0, 1), sides=48)
    for side, tag in SIDES:
        wing = tag + "Wing"
        joint(wing, "Body", (side * .259, 1.10, .16))
        sweep("Pectoral fin", wing, "teal", [
            (.252, 1.06, .20, .251, .081), (.426, .978, .101, .245, .067),
            (.62, .869, -.064, .183, .044), (.795, .776, -.248, .116, .027),
            (.92, .740, -.394, .012, .012),
        ], side, guide=(0, 0, 1), sides=56)
        for i in range(5):
            z = .05 + i * .061
            sweep("Gill", "Body", "teal", [
                (.323 + .005 * i, 1.172 + .016 * i, z, .014, .017),
                (.339 + .003 * i, 1.116, z + .018, .017, .017),
                (.302 + .008 * i, 1.044, z + .035, .011, .014),
            ], side, sides=20)
    eyes(.221, 1.28, .715, .154, "teal", "blue", 19)


MODELS = (crab, jellyfish, manta, scorpion, mushroom, cobra, turtle, bat, squid, shark)
