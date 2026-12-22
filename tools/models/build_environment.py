"""Builds the arena's street set as .glb models (ART_STYLE section 11). All original designs.

Run headless from the repo root:

    "C:\\Program Files\\Blender Foundation\\Blender 5.2\\blender.exe" -b -P tools/models/build_environment.py

Buildings, railings and street furniture are modelled from bevelled primitives so edges catch the light. They carry
material names only (Stone, Brick, Plaster, Roof, Brass, Iron, Wood, Cloth, Glow, Dark); the game paints them with
the hand-painted textures in world space (scripts/fx/StreetMaterials.cs), so there are no UVs to keep in step and
texel density matches the floor. Blender is Z-up; glTF export turns that into Y-up. Fronts face -Y (glTF +Z).
"""

import math
import os

import bpy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "assets", "models", "street")

PREVIEW = {
    "Stone": (0.8, 0.72, 0.6), "Brick": (0.45, 0.22, 0.2), "Plaster": (0.3, 0.52, 0.52), "Roof": (0.27, 0.5, 0.45),
    "Brass": (0.8, 0.6, 0.3), "Iron": (0.15, 0.15, 0.18), "Wood": (0.5, 0.33, 0.2), "Cloth": (0.75, 0.25, 0.25),
    "ClothAlt": (0.2, 0.45, 0.6), "Leaves": (0.25, 0.45, 0.28), "RoofSlate": (0.35, 0.37, 0.43), "RoofClay": (0.62, 0.32, 0.22), "Glow": (1.0, 0.8, 0.45), "GlowTeal": (0.45, 0.95, 0.9), "Dark": (0.05, 0.05, 0.07),
}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*PREVIEW[name], 1)
    return mat


def bevel(obj, width=0.04):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = 1
    mod.limit_method = "ANGLE"
    return obj


def box(name, mat, location, size, rotation=(0, 0, 0), edge=0.04):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location, rotation=tuple(math.radians(a) for a in rotation))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material(mat))
    return bevel(obj, edge) if edge > 0 else obj


def cylinder(name, mat, location, radius, depth, vertices=10, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location,
                                        rotation=tuple(math.radians(a) for a in rotation))
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(material(mat))
    bpy.ops.object.shade_smooth()
    return obj


def prism_roof(name, mat, center, width, depth, base_z, height, inset):
    """A mansard: a box roof whose top face is pulled in by `inset`, giving four sloped sides."""
    obj = box(name, mat, (center[0], center[1], base_z + height / 2), (width, depth, height), edge=0.03)
    mesh = obj.data
    for vertex in mesh.vertices:
        if vertex.co.z > 0:
            vertex.co.x *= (width - 2 * inset) / width
            vertex.co.y *= (depth - 2 * inset) / depth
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


# ---------------------------------------------------------------- buildings

def building(name, wall, width, depth, floors_height=8.0, style=0):
    """A two-storey shop building whose front faces -Y, origin at the front-centre of its footprint at street level."""
    parts = []
    half_d = depth / 2
    cy = half_d  # The footprint runs from y=0 (front) to y=depth (back).
    # Ground floor set back half a metre under the upper floor, with piers at the corners.
    parts.append(box(f"{name}Ground", wall, (0, cy + 0.5, 1.6), (width - 0.6, depth - 1.0, 3.2)))
    for x in (-width / 2 + 0.3, width / 2 - 0.3):
        parts.append(box(f"{name}Pier", wall, (x, cy, 1.6), (0.6, depth, 3.2)))
    parts.append(box(f"{name}Upper", wall, (0, cy, 3.2 + (floors_height - 3.2) / 2), (width, depth, floors_height - 3.2)))
    # Bands: a stone string course over the shops and a heavy cornice under the roof.
    parts.append(box(f"{name}Course", "Stone", (0, cy - 0.12, 3.3), (width + 0.2, depth + 0.24, 0.25)))
    parts.append(box(f"{name}Cornice", "Stone", (0, cy - 0.2, floors_height - 0.15), (width + 0.4, depth + 0.4, 0.4)))
    parts.append(box(f"{name}CorniceTrim", "Brass", (0, cy - 0.32, floors_height - 0.42), (width + 0.3, 0.12, 0.12)))
    # Shop: a glowing window behind a dark frame, a door, and a striped awning on brass brackets.
    parts.append(box(f"{name}ShopFrame", "Dark", (-width * 0.12, 0.45, 1.5), (width * 0.55, 0.1, 2.0)))
    parts.append(box(f"{name}ShopGlass", "Glow", (-width * 0.12, 0.42, 1.5),
                     (width * 0.5, 0.08, 1.8), edge=0))
    parts.append(box(f"{name}Door", "Wood", (width * 0.3, 0.45, 1.25), (1.0, 0.1, 2.5)))
    awning = box(f"{name}Awning", "Cloth" if style != 2 else "ClothAlt", (-width * 0.12, -0.35, 2.95),
                 (width * 0.62, 1.3, 0.08), rotation=(-18, 0, 0), edge=0.02)
    parts.append(awning)
    for x in (-width * 0.4, width * 0.16):
        parts.append(box(f"{name}Bracket", "Brass", (x, -0.3, 2.75), (0.06, 1.1, 0.06), rotation=(-18, 0, 0), edge=0))
    # Upper windows: recessed glowing panes with stone sills and lintels.
    for i in range(3 if width >= 9 else 2):
        x = -width / 2 + width * (i + 0.5) / (3 if width >= 9 else 2)
        parts.append(box(f"{name}WinRecess", "Dark", (x, -0.04, 5.5), (1.4, 0.1, 2.2)))
        parts.append(box(f"{name}WinGlass", "Glow" if (i + style) % 3 else "GlowTeal", (x, -0.02, 5.5), (1.2, 0.06, 2.0), edge=0))
        parts.append(box(f"{name}WinSill", "Stone", (x, -0.16, 4.35), (1.7, 0.32, 0.14)))
        parts.append(box(f"{name}WinLintel", "Stone", (x, -0.12, 6.7), (1.6, 0.24, 0.2)))
    if style == 0:  # A wrought-iron balcony on the upper floor.
        parts.append(box(f"{name}Balcony", "Stone", (0, -0.55, 4.25), (width * 0.5, 1.1, 0.16)))
        parts.append(box(f"{name}BalconyRail", "Iron", (0, -1.05, 4.75), (width * 0.5, 0.05, 0.05), edge=0))
        for k in range(7):
            x = -width * 0.25 + width * 0.5 * k / 6
            parts.append(box(f"{name}Baluster", "Iron", (x, -1.05, 4.5), (0.04, 0.04, 0.5), edge=0))
    if style == 1:  # A hanging sign on a brass arm.
        parts.append(box(f"{name}SignArm", "Brass", (width / 2 - 0.4, -0.6, 4.2), (0.06, 1.2, 0.06), edge=0))
        parts.append(box(f"{name}Sign", "Wood", (width / 2 - 0.4, -1.05, 3.75), (0.08, 0.8, 0.6)))
    # Roof: a patina mansard with dormers, brick chimneys and copper pipes.
    roof = ("Roof", "RoofSlate", "RoofClay")[style]
    parts.append(prism_roof(f"{name}Roof", roof, (0, cy), width + 0.2, depth + 0.2, floors_height, 2.2, 1.1))
    for i in range(2):
        x = -width / 4 + i * width / 2
        parts.append(box(f"{name}Dormer", wall, (x, 0.7, floors_height + 0.9), (1.4, 1.0, 1.2)))
        parts.append(box(f"{name}DormerGlass", "Glow", (x, 0.18, floors_height + 0.85), (0.8, 0.05, 0.7), edge=0))
        parts.append(prism_roof(f"{name}DormerCap", roof, (x, 0.7), 1.6, 1.2, floors_height + 1.5, 0.45, 0.6))
    # A ridge along the roof top and glazed roof lights, so the roofs carry detail seen from above.
    parts.append(box(f"{name}Ridge", "Iron", (0, cy, floors_height + 2.25), (width - 2.0, 0.22, 0.12), edge=0.02))
    for i in range(3):
        x = -width / 3 + i * width / 3
        parts.append(box(f"{name}RoofLight", "Iron", (x, depth * 0.62, floors_height + 1.75), (1.1, 1.3, 0.16), rotation=(-26, 0, 0)))
        parts.append(box(f"{name}RoofGlass", "GlowTeal", (x, depth * 0.62 - 0.02, floors_height + 1.85), (0.9, 1.1, 0.06), rotation=(-26, 0, 0), edge=0))
    for x, y in ((width / 2 - 1.2, depth - 1.3), (-width / 2 + 1.6, depth - 1.0)):
        parts.append(box(f"{name}Chimney", "Brick", (x, y, floors_height + 1.8), (0.8, 0.8, 2.4)))
        parts.append(box(f"{name}ChimneyCap", "Stone", (x, y, floors_height + 3.05), (1.0, 1.0, 0.16)))
    parts.append(cylinder(f"{name}Pipe", "Brass", (width / 2 - 0.25, -0.2, floors_height / 2), 0.09, floors_height))
    if style == 2:  # A copper water tank on legs.
        parts.append(cylinder(f"{name}Tank", "Roof", (0, depth * 0.6, floors_height + 2.7), 0.9, 1.6, vertices=12))
        for dx, dy in ((-0.6, -0.6), (0.6, -0.6), (-0.6, 0.6), (0.6, 0.6)):
            parts.append(box(f"{name}Leg", "Iron", (dx, depth * 0.6 + dy, floors_height + 1.6), (0.08, 0.08, 1.0), edge=0))
    export(name, parts)


# ---------------------------------------------------------------- street furniture

def railing():
    """4 m of iron railing along X: posts with brass caps every 2 m, top and bottom rails, thin bars between."""
    parts = []
    for x in (-2.0, 0.0, 2.0):
        parts.append(box("Post", "Iron", (x, 0, 0.45), (0.14, 0.14, 0.9)))
        parts.append(cylinder("Cap", "Brass", (x, 0, 0.95), 0.1, 0.12, vertices=8))
    for z, h in ((0.85, 0.08), (0.12, 0.08)):
        parts.append(box("Rail", "Iron", (0, 0, z), (4.0, 0.08, h), edge=0.015))
    parts.append(box("Handrail", "Brass", (0, 0, 0.9), (4.0, 0.12, 0.05), edge=0.015))
    for k in range(-4, 5):
        if k % 5:
            parts.append(box("Bar", "Iron", (k * 0.4 + (0.2 if k < 0 else -0.2), 0, 0.48), (0.04, 0.04, 0.72), edge=0))
    parts.append(box("Plinth", "Stone", (0, 0, 0.04), (4.0, 0.3, 0.08), edge=0.02))
    export("Railing", parts)


def lamp():
    """A cast-iron lamp post with a brass cage holding a glowing arcane crystal."""
    parts = [
        box("Base", "Iron", (0, 0, 0.2), (0.45, 0.45, 0.4)),
        cylinder("Pole", "Iron", (0, 0, 2.2), 0.08, 3.6, vertices=8),
        cylinder("Collar", "Brass", (0, 0, 0.45), 0.13, 0.1, vertices=8),
        cylinder("Collar2", "Brass", (0, 0, 3.9), 0.12, 0.1, vertices=8),
        cylinder("CageTop", "Brass", (0, 0, 4.75), 0.32, 0.08, vertices=8),
        cylinder("CageBottom", "Brass", (0, 0, 4.0), 0.26, 0.08, vertices=8),
    ]
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        parts.append(box("CageBar", "Brass", (math.cos(a) * 0.27, math.sin(a) * 0.27, 4.38), (0.04, 0.04, 0.72), edge=0))
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.22, location=(0, 0, 4.38))
    crystal = bpy.context.active_object
    crystal.scale = (0.75, 0.75, 1.4)
    bpy.ops.object.transform_apply(scale=True)
    crystal.data.materials.append(material("GlowTeal"))
    parts.append(crystal)
    export("Lamp", parts)


def crates():
    parts = []
    for name, location, size, turn in (("CrateA", (0, 0, 0.45), 0.9, 0), ("CrateB", (1.0, 0.2, 0.4), 0.8, 12),
                                       ("CrateC", (0.3, 0.1, 1.3), 0.8, -8)):
        parts.append(box(name, "Wood", location, (size, size, size), rotation=(0, 0, turn), edge=0.05))
        parts.append(box(name + "Band", "Iron", location, (size + 0.03, size + 0.03, 0.08), rotation=(0, 0, turn), edge=0))
    for k, (x, y) in enumerate(((-1.0, -0.2), (-1.1, 0.75))):
        parts.append(cylinder(f"Barrel{k}", "Wood", (x, y, 0.55), 0.42, 1.1, vertices=12))
        for z in (0.2, 0.9):
            parts.append(cylinder(f"Hoop{k}", "Iron", (x, y, z), 0.44, 0.07, vertices=12))
    export("Crates", parts)


def stall():
    """A market stall: a wooden counter with goods, four posts and a striped canvas roof."""
    parts = [box("Counter", "Wood", (0, 0, 0.5), (2.6, 1.0, 1.0)),
             box("CounterTop", "Wood", (0, -0.05, 1.03), (2.8, 1.2, 0.08))]
    for x in (-1.3, 1.3):
        for y in (-0.55, 0.55):
            parts.append(box("Post", "Wood", (x, y, 1.25), (0.1, 0.1, 2.5), edge=0.02))
    for k in range(4):
        x = -1.05 + k * 0.7
        parts.append(box(f"Stripe{k}", "Cloth" if k % 2 == 0 else "ClothAlt", (x, 0, 2.55), (0.7, 1.6, 0.08),
                         rotation=(0, 8 if k < 2 else -8, 0), edge=0.02))
    for k, x in enumerate((-0.9, -0.3, 0.35, 0.9)):
        parts.append(box(f"Goods{k}", "Brass" if k % 2 else "Cloth", (x, -0.2, 1.22), (0.35, 0.35, 0.3), edge=0.05))
    export("Stall", parts)


def tree():
    """A street tree: a leaning trunk, two boughs and a clustered canopy that reads as soft painted foliage from above."""
    parts = [cylinder("Trunk", "Wood", (0, 0, 1.6), 0.18, 3.2, vertices=8, rotation=(4, 3, 0))]
    for angle, length in ((35, 1.4), (-40, 1.2)):
        parts.append(cylinder("Bough", "Wood", (math.sin(math.radians(angle)) * 0.5, 0, 3.1), 0.09, length, vertices=6,
                              rotation=(0, angle, 0)))
    for x, y, z, r in ((0, 0, 4.2, 1.5), (0.9, 0.3, 3.8, 1.1), (-0.8, -0.4, 3.9, 1.15), (0.2, -0.9, 4.0, 1.0),
                       (-0.3, 0.8, 4.4, 1.0), (0.4, 0.2, 5.0, 0.9)):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r, location=(x, y, z))
        blob = bpy.context.active_object
        blob.scale = (1, 1, 0.82)
        bpy.ops.object.transform_apply(scale=True)
        bpy.ops.object.shade_smooth()
        blob.data.materials.append(material("Leaves"))
        parts.append(blob)
    parts.append(cylinder("Grate", "Iron", (0, 0, 0.02), 0.75, 0.04, vertices=12))
    export("Tree", parts)


def bench():
    parts = [box("Seat", "Wood", (0, 0, 0.45), (1.8, 0.45, 0.08)), box("Back", "Wood", (0, 0.22, 0.8), (1.8, 0.06, 0.4))]
    for x in (-0.75, 0.75):
        parts.append(box("Leg", "Iron", (x, 0, 0.22), (0.08, 0.45, 0.44), edge=0.01))
    export("Bench", parts)


def main():
    builders = [
        lambda: building("BuildingStone", "Stone", 8.0, 6.0, style=0),
        lambda: building("BuildingBrick", "Brick", 10.0, 6.0, style=1),
        lambda: building("BuildingPlaster", "Plaster", 8.0, 6.0, style=2),
        railing, lamp, crates, stall, bench, tree,
    ]
    for build in builders:
        reset()
        build()


main()
