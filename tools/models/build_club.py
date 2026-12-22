"""Builds the arena's retro arcade disco club as .glb models (ART_STYLE section 12). All original designs.

Run headless from the repo root:

    "C:\\Program Files\\Blender Foundation\\Blender 5.2\\blender.exe" -b -P tools/models/build_club.py

Everything is modelled from bevelled primitives and carries material names only (Wall, Panel, Chrome, Dark, Vinyl,
VinylAlt, Wood, Screen, Mirror, Neon*, Bottle*); the game paints them (scripts/fx/ClubMaterials.cs), so there
are no UVs to keep in step. Blender is Z-up; glTF export turns that into Y-up. Fronts face -Y (glTF +Z, the camera).
"""

import math
import os

import bpy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "assets", "models", "club")

PREVIEW = {
    "Wall": (0.09, 0.06, 0.14), "Panel": (0.16, 0.1, 0.24), "Chrome": (0.8, 0.82, 0.88), "Dark": (0.04, 0.03, 0.06),
    "Vinyl": (0.7, 0.08, 0.25), "VinylAlt": (0.1, 0.35, 0.7), "Wood": (0.4, 0.22, 0.14),
    "Screen": (0.2, 0.9, 0.7), "Mirror": (0.85, 0.85, 0.95), "NeonPink": (1.0, 0.2, 0.7), "NeonCyan": (0.2, 0.95, 1.0),
    "NeonYellow": (1.0, 0.85, 0.2), "NeonPurple": (0.65, 0.3, 1.0), "BottleGreen": (0.2, 0.8, 0.4),
    "BottleAmber": (1.0, 0.6, 0.2), "BottleBlue": (0.3, 0.5, 1.0),
}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*PREVIEW[name], 1)
    return mat


def bevel(obj, width=0.03):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = 1
    mod.limit_method = "ANGLE"
    return obj


def box(mat, location, size, rotation=(0, 0, 0), edge=0.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location, rotation=tuple(math.radians(a) for a in rotation))
    obj = bpy.context.active_object
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material(mat))
    return bevel(obj, edge) if edge > 0 else obj


def cylinder(mat, location, radius, depth, vertices=16, rotation=(0, 0, 0), smooth=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location,
                                        rotation=tuple(math.radians(a) for a in rotation))
    obj = bpy.context.active_object
    obj.data.materials.append(material(mat))
    if smooth:
        bpy.ops.object.shade_smooth()
    return obj


def text(mat, body, location, size, depth=0.08, rotation=(90, 0, 0)):
    """Extruded capitals standing upright and facing -Y (the camera)."""
    bpy.ops.object.text_add(location=location, rotation=tuple(math.radians(a) for a in rotation))
    obj = bpy.context.active_object
    obj.data.body = body
    obj.data.size = size
    obj.data.extrude = depth
    obj.data.align_x = "CENTER"
    obj.data.align_y = "CENTER"
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.active_object
    obj.data.materials.clear()
    obj.data.materials.append(material(mat))
    return obj


def tube(mat, points, radius=0.05):
    """A neon tube along a polyline (closed when the first and last points match)."""
    curve = bpy.data.curves.new("Tube", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 2
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    for point, co in zip(spline.points, points):
        point.co = (*co, 1)
    obj = bpy.data.objects.new("Tube", curve)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.active_object
    obj.data.materials.append(material(mat))
    return obj


def export(name, objects):
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = name
    path = os.path.join(OUT, f"{name.lower()}.glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_selection=True, export_apply=True,
                              export_yup=True, export_animations=False, export_cameras=False, export_lights=False)
    evaluated = joined.evaluated_get(bpy.context.evaluated_depsgraph_get())
    tris = sum(len(p.vertices) - 2 for p in evaluated.to_mesh().polygons)
    print(f"{name}: {tris} triangles -> {os.path.relpath(path, ROOT)}")


# ---------------------------------------------------------------- the room

def wall(name, neon, width=12.0, height=7.0):
    """A club wall section, origin at its front-bottom centre: dark panels between chrome pilasters, a neon strip
    along the skirting and another under the cornice."""
    parts = [box("Wall", (0, 0.5, height / 2), (width, 1.0, height), edge=0)]
    panels = 4
    for i in range(panels):
        x = -width / 2 + width / panels * (i + 0.5)
        parts.append(box("Panel", (x, -0.02, height * 0.45), (width / panels - 0.5, 0.06, height * 0.62)))
        # A diamond of neon on alternate panels: the club's signature motif.
        if i % 2 == 0:
            cz = height * 0.45
            parts.append(tube(neon, [(x, -0.08, cz + 0.9), (x + 0.9, -0.08, cz), (x, -0.08, cz - 0.9),
                                     (x - 0.9, -0.08, cz), (x, -0.08, cz + 0.9)], 0.045))
    for i in range(panels + 1):
        x = -width / 2 + width / panels * i
        parts.append(box("Chrome", (x, -0.05, height / 2), (0.16, 0.12, height)))
    parts.append(box("Dark", (0, -0.06, 0.2), (width, 0.14, 0.4)))
    parts.append(box(neon, (0, -0.15, 0.42), (width, 0.05, 0.05), edge=0))
    parts.append(box("Dark", (0, -0.15, height - 0.25), (width, 0.32, 0.5)))
    parts.append(box(neon, (0, -0.33, height - 0.52), (width, 0.05, 0.06), edge=0))
    export(name, parts)


def dj_booth():
    """The DJ stand at the head of the floor: a stepped stage, a console with two decks and a mixer, and a light-up
    front of glowing squares."""
    parts = [box("Dark", (0, 1.4, 0.3), (7.0, 2.8, 0.6))]
    parts.append(box("Chrome", (0, 0.0, 0.62), (7.0, 0.12, 0.06)))
    parts.append(box("NeonYellow", (0, -0.03, 0.3), (7.0, 0.04, 0.05), edge=0))
    # Console desk with a lit grid on its front face.
    parts.append(box("Panel", (0, 1.0, 1.15), (4.2, 1.0, 1.1)))
    parts.append(box("Chrome", (0, 1.0, 1.73), (4.4, 1.15, 0.06)))
    for row in range(2):
        for col in range(9):
            mat = ("NeonPink", "NeonCyan", "NeonPurple")[(row + col) % 3]
            parts.append(box(mat, (-1.8 + col * 0.45, 0.48, 0.85 + row * 0.42), (0.32, 0.04, 0.3), edge=0))
    for x in (-1.25, 1.25):  # Turntables: a chrome plinth, a black platter and a tone arm.
        parts.append(box("Chrome", (x, 1.0, 1.8), (1.2, 0.95, 0.08)))
        parts.append(cylinder("Dark", (x, 1.0, 1.88), 0.42, 0.06, 24))
        parts.append(cylinder("NeonCyan", (x, 1.0, 1.92), 0.08, 0.03, 12))
        parts.append(box("Chrome", (x + 0.38, 0.75, 1.92), (0.04, 0.5, 0.03), rotation=(0, 0, 25), edge=0))
    parts.append(box("Dark", (0, 1.0, 1.85), (0.9, 0.8, 0.16)))  # Mixer with faders.
    for i in range(5):
        parts.append(box(("NeonPink", "NeonYellow")[i % 2], (-0.32 + i * 0.16, 0.85, 1.95), (0.05, 0.2, 0.04), edge=0))
    export("DjBooth", parts)


def speaker(name="Speaker"):
    """A speaker stack: two cabinets, each with a woofer and a horn, edged in chrome."""
    parts = []
    for level, (w, h) in enumerate(((1.5, 1.6), (1.3, 1.3))):
        base = 0 if level == 0 else 1.6
        parts.append(box("Dark", (0, 0.5, base + h / 2), (w, 1.0, h)))
        parts.append(box("Chrome", (0, -0.01, base + h / 2), (w + 0.04, 0.04, h + 0.04), edge=0.01))
        parts.append(box("Panel", (0, -0.03, base + h / 2), (w - 0.1, 0.04, h - 0.1), edge=0.01))
        r = min(w, h) * 0.32
        parts.append(cylinder("Chrome", (0, -0.06, base + h * 0.42), r, 0.06, 24, rotation=(90, 0, 0)))
        parts.append(cylinder("Dark", (0, -0.09, base + h * 0.42), r * 0.82, 0.06, 24, rotation=(90, 0, 0)))
        parts.append(cylinder("NeonPurple", (0, -0.11, base + h * 0.42), r * 0.18, 0.04, 12, rotation=(90, 0, 0)))
        parts.append(box("Chrome", (0, -0.06, base + h * 0.85), (w * 0.4, 0.06, h * 0.12), edge=0.01))
    export(name, parts)


def arcade_cabinet(name, marquee, side):
    """An upright arcade cabinet: side panels in coloured vinyl, a glowing marquee, a screen tilted back in a dark
    bezel, and a control deck with a stick and six buttons."""
    parts = []
    for x in (-0.42, 0.42):  # Side panels with the classic stepped profile.
        parts.append(box(side, (x, 0.45, 0.6), (0.06, 0.9, 1.2)))
        parts.append(box(side, (x, 0.55, 1.45), (0.06, 0.7, 0.5)))
        parts.append(box(side, (x, 0.5, 2.0), (0.06, 0.8, 0.6)))
        parts.append(box(marquee, (x * 1.06, 0.1, 1.2), (0.02, 0.02, 2.2), edge=0))
    parts.append(box("Dark", (0, 0.5, 0.6), (0.8, 0.85, 1.2)))
    parts.append(box("Dark", (0, 0.6, 1.55), (0.8, 0.7, 0.9)))
    parts.append(box("Panel", (0, 0.05, 1.12), (0.82, 0.45, 0.1), rotation=(-12, 0, 0)))  # Control deck.
    parts.append(cylinder("Chrome", (-0.2, 0.0, 1.22), 0.015, 0.12, 8))
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.04, location=(-0.2, 0.0, 1.29))
    parts.append(bpy.context.active_object)
    parts[-1].data.materials.append(material("NeonPink"))
    for i in range(6):
        parts.append(cylinder(("NeonCyan", "NeonYellow", "NeonPink")[i % 3],
                              (0.02 + (i % 3) * 0.1, 0.02 + (i // 3) * 0.08, 1.2), 0.03, 0.03, 10))
    parts.append(box("Dark", (0, 0.32, 1.58), (0.76, 0.08, 0.62), rotation=(-15, 0, 0)))  # Bezel.
    parts.append(box("Screen", (0, 0.27, 1.58), (0.6, 0.02, 0.48), rotation=(-15, 0, 0), edge=0))
    parts.append(box("Dark", (0, 0.45, 2.15), (0.8, 0.7, 0.36)))  # Marquee box.
    parts.append(box(marquee, (0, 0.08, 2.15), (0.72, 0.04, 0.26), edge=0))
    parts.append(box("Chrome", (0, 0.45, 2.34), (0.84, 0.74, 0.04)))
    export(name, parts)


def bar_counter():
    """The bar: a long counter with a wood top and a neon kick strip, and a back bar of glowing bottles on mirrored
    shelves. Origin at the counter's front centre; the back bar stands 1.6 m behind it."""
    length = 10.0
    parts = [box("Panel", (0, 0.4, 0.55), (length, 0.8, 1.1))]
    parts.append(box("Wood", (0, 0.35, 1.14), (length + 0.2, 1.0, 0.08)))
    parts.append(box("Chrome", (0, -0.04, 0.95), (length, 0.05, 0.05)))
    parts.append(box("NeonCyan", (0, -0.03, 0.08), (length, 0.04, 0.05), edge=0))
    for i in range(9):  # Vertical chrome ribs on the counter front.
        parts.append(box("Chrome", (-length / 2 + 0.6 + i * (length - 1.2) / 8, -0.02, 0.55), (0.06, 0.04, 0.9)))
    parts.append(box("Wall", (0, 2.3, 1.6), (length, 0.4, 3.2)))
    parts.append(box("Mirror", (0, 2.08, 1.9), (length - 0.6, 0.04, 2.0), edge=0))
    for level, z in enumerate((1.2, 1.85, 2.5)):
        parts.append(box("Chrome", (0, 1.95, z), (length - 0.4, 0.3, 0.04)))
        for i in range(22):
            x = -length / 2 + 0.5 + i * (length - 1.0) / 21
            mat = ("BottleGreen", "BottleAmber", "BottleBlue")[(i + level) % 3]
            height = 0.32 + 0.08 * ((i * 7 + level) % 3)
            parts.append(cylinder(mat, (x, 1.95, z + height / 2 + 0.02), 0.05, height, 8))
    export("BarCounter", parts)


def stool():
    parts = [cylinder("Chrome", (0, 0, 0.02), 0.22, 0.04, 16), cylinder("Chrome", (0, 0, 0.4), 0.035, 0.76, 8),
             cylinder("Chrome", (0, 0, 0.3), 0.18, 0.025, 16), cylinder("Vinyl", (0, 0, 0.82), 0.24, 0.12, 16)]
    export("Stool", parts)


def booth():
    """A curved lounge booth (a smooth U of padded vinyl, seat and back) round a chrome table with a glowing top."""
    def arc(radius, z):
        return [(math.sin(math.radians(a)) * radius, -math.cos(math.radians(a)) * radius + 0.2, z) for a in range(-120, 121, 10)]

    seat = tube("Vinyl", arc(1.25, 0.3), 0.32)
    seat.scale = (1, 1, 0.7)
    back = tube("Vinyl", arc(1.62, 0.72), 0.2)
    back.scale = (1, 1, 1.6)
    base = tube("Dark", arc(1.3, 0.1), 0.26)
    for obj in (seat, back, base):
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        bpy.ops.object.shade_smooth()
    parts = [seat, back, base]
    parts.append(cylinder("Chrome", (0, 0.2, 0.36), 0.05, 0.7, 8))
    parts.append(cylinder("Chrome", (0, 0.2, 0.02), 0.3, 0.04, 16))
    parts.append(cylinder("NeonPurple", (0, 0.2, 0.73), 0.55, 0.05, 24))
    parts.append(cylinder("Chrome", (0, 0.2, 0.74), 0.58, 0.03, 24))
    export("Booth", parts)

def mirror_ball():
    """The mirror ball on a chrome rod; flat-shaded facets so each one catches the light on its own."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=0.9, location=(0, 0, 0))
    ball = bpy.context.active_object
    ball.data.materials.append(material("Mirror"))
    bpy.ops.object.shade_flat()
    parts = [ball, cylinder("Chrome", (0, 0, 2.0), 0.03, 2.4, 8), cylinder("Chrome", (0, 0, 0.95), 0.12, 0.12, 12)]
    export("MirrorBall", parts)


def floor_sign(name, body, neon, width, height):
    """A neon sign set flat into the carpet: glowing capitals on a dark inlay inside a neon frame. The text's top points
    to +Y (the game's north), so it reads upright to the top-down camera. Origin at its centre."""
    parts = [box("Dark", (0, 0, 0.01), (width, height, 0.02), edge=0)]
    w, h = width / 2 - 0.1, height / 2 - 0.1
    parts.append(tube(neon, [(-w, -h, 0.03), (w, -h, 0.03), (w, h, 0.03), (-w, h, 0.03), (-w, -h, 0.03)], 0.04))
    parts.append(text(neon, body, (0, 0, 0.02), height * 0.7, depth=0.03, rotation=(0, 0, 0)))
    export(name, parts)


def floor_edge():
    """A 4 m length of the dance floor's raised edge: a chrome lip over a neon strip. Origin at its centre."""
    parts = [box("Chrome", (0, 0, 0.06), (4.0, 0.22, 0.12), edge=0.02),
             box("NeonPink", (0, -0.12, 0.05), (4.0, 0.03, 0.04), edge=0)]
    export("FloorEdge", parts)


def main():
    for build in (lambda: wall("WallPink", "NeonPink"), lambda: wall("WallCyan", "NeonCyan"), dj_booth, speaker,
                  lambda: arcade_cabinet("CabinetPink", "NeonPink", "Vinyl"),
                  lambda: arcade_cabinet("CabinetCyan", "NeonCyan", "VinylAlt"),
                  lambda: arcade_cabinet("CabinetYellow", "NeonYellow", "Vinyl"),
                  bar_counter, stool, booth, mirror_ball,
                  lambda: floor_sign("SignDisco", "DISCO", "NeonPink", 6.4, 1.8),
                  lambda: floor_sign("SignArcade", "ARCADE", "NeonCyan", 4.6, 1.1),
                  lambda: floor_sign("SignBar", "BAR", "NeonYellow", 2.4, 1.1),
                  floor_edge):
        reset()
        build()


main()
