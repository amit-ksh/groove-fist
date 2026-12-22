"""Builds every Ronin Rumble character as a rigged, animated .glb.

Run headless from the repo root:

    "C:\\Program Files\\Blender Foundation\\Blender 5.2\\blender.exe" -b -P tools/models/build_models.py

Characters are low-poly primitives with rigid skinning: each part is bound to one bone and all parts
are joined into a single skinned mesh, so a character costs one draw per material. Material names are
the contract with the game: scripts/fx/ToonMaterials.cs maps each name to its palette colour and shading.
Blender is Z-up and characters face -Y; glTF export turns that into Y-up, facing +Z.
"""

import math
import os

import bpy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "assets", "models")
FPS = 30

PREVIEW = {  # Only for Blender previews; the game colours materials by name.
    "Gi": (0.9, 0.93, 1.0), "Hakama": (0.05, 0.04, 0.08), "Scarf": (0.01, 0.63, 0.45),
    "Mask": (0.01, 0.008, 0.012), "EyeGlow": (0.6, 1.0, 0.95), "Blade": (0.3, 1.0, 0.85),
    "Hilt": (0.015, 0.01, 0.015), "Body": (0.015, 0.01, 0.014), "AttireLeft": (0.8, 0.1, 0.4),
    "AttireRight": (0.1, 0.3, 0.9), "EyeWhite": (0.9, 0.92, 1.0), "Pupil": (0.003, 0.002, 0.006),
    "Armor": (0.04, 0.03, 0.05), "Ghost": (0.4, 0.42, 0.48),
    "Robe": (0.1, 0.008, 0.02), "Trim": (1.0, 0.55, 0.08), "WardenEye": (1.0, 0.1, 0.08),
}


# ---------------------------------------------------------------- building blocks

class Character:
    def __init__(self, name):
        self.name = name
        self.parts = []
        self.groups = {}  # Detachable parts joined into their own mesh, e.g. armour that breaks off.
        self.bones = []  # (name, head, parent)

    def bone(self, name, head, parent=None):
        self.bones.append((name, head, parent))

    def part(self, kind, bone, material, location, scale=(1, 1, 1), rotation=(0, 0, 0), segments=12, rings=8,
             group=None):
        rotation = tuple(math.radians(a) for a in rotation)
        if kind == "sphere":
            bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1, location=location,
                                                 rotation=rotation)
        elif kind == "cylinder":
            bpy.ops.mesh.primitive_cylinder_add(vertices=segments, radius=1, depth=1, location=location,
                                                rotation=rotation)
        elif kind == "cone":
            bpy.ops.mesh.primitive_cone_add(vertices=segments, radius1=1, radius2=0.72, depth=1, location=location,
                                            rotation=rotation)
        elif kind == "box":
            bpy.ops.mesh.primitive_cube_add(size=1, location=location, rotation=rotation)
        elif kind == "torus":
            bpy.ops.mesh.primitive_torus_add(major_segments=segments, minor_segments=6, major_radius=1,
                                             minor_radius=0.22, location=location, rotation=rotation)
        else:
            raise ValueError(kind)
        obj = bpy.context.active_object
        obj.scale = scale
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        if kind != "box":
            bpy.ops.object.shade_smooth()
        obj.data.materials.append(get_material(material))
        weights = obj.vertex_groups.new(name=bone)
        weights.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
        (self.groups.setdefault(group, []) if group else self.parts).append(obj)
        return obj

    @staticmethod
    def join(parts, name):
        bpy.ops.object.select_all(action="DESELECT")
        for obj in parts:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = parts[0]
        bpy.ops.object.join()
        mesh = bpy.context.active_object
        mesh.name = name
        return mesh

    def build(self):
        mesh = self.join(self.parts, self.name)
        extras = [self.join(parts, f"{self.name}{group}") for group, parts in self.groups.items()]

        bpy.ops.object.armature_add(enter_editmode=True, location=(0, 0, 0))
        rig = bpy.context.active_object
        rig.name = f"{self.name}Rig"
        edit_bones = rig.data.edit_bones
        for bone in list(edit_bones):
            edit_bones.remove(bone)
        for name, head, parent in self.bones:
            # Every bone points up with zero roll: local X = world X (pitch), local Y = up (yaw), local Z = back.
            bone = edit_bones.new(name)
            bone.head = head
            bone.tail = (head[0], head[1], head[2] + 0.1)
            bone.roll = 0
            if parent:
                bone.parent = edit_bones[parent]
        bpy.ops.object.mode_set(mode="OBJECT")

        for skinned in [mesh, *extras]:
            skinned.parent = rig
            modifier = skinned.modifiers.new("Armature", "ARMATURE")
            modifier.object = rig
        self.extras = extras
        for bone in rig.pose.bones:
            bone.rotation_mode = "XYZ"
        self.rig = rig
        self.mesh = mesh
        return self

    def animate(self, name, length, keys):
        """keys: {bone: [(time, (rx, ry, rz) degrees, (x, y, z) local offset)]}. Unkeyed bones hold rest."""
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        self.rig.animation_data_create()
        self.rig.animation_data.action = action
        end = round(length * FPS)
        for bone in self.rig.pose.bones:
            for frame in (0, end):
                set_pose(bone, (0, 0, 0), (0, 0, 0), frame)
        for bone_name, frames in keys.items():
            bone = self.rig.pose.bones[bone_name]
            for time, rotation, location in frames:
                set_pose(bone, rotation, location, round(time * FPS))
        self.rig.animation_data.action = None

    def export(self):
        os.makedirs(OUT, exist_ok=True)
        tris = sum(len(p.vertices) - 2 for m in [self.mesh, *self.extras] for p in m.data.polygons)
        path = os.path.join(OUT, f"{self.name.lower()}.glb")
        bpy.ops.object.select_all(action="DESELECT")
        for obj in [self.mesh, *self.extras, self.rig]:
            obj.select_set(True)
        bpy.ops.export_scene.gltf(
            filepath=path, export_format="GLB", use_selection=True, export_animations=True,
            export_animation_mode="ACTIONS", export_anim_slide_to_zero=True, export_force_sampling=True,
            export_skins=True, export_morph=False, export_cameras=False, export_lights=False,
            export_apply=False, export_yup=True)
        print(f"{self.name}: {tris} triangles -> {os.path.relpath(path, ROOT)}")


def set_pose(bone, rotation, location, frame):
    bone.rotation_euler = tuple(math.radians(a) for a in rotation)
    bone.location = location
    bone.keyframe_insert("rotation_euler", frame=frame)
    bone.keyframe_insert("location", frame=frame)


def get_material(name):
    material = bpy.data.materials.get(name)
    if material is None:
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*PREVIEW[name], 1)
        if material.node_tree is None:
            material.use_nodes = True
        shader = material.node_tree.nodes.get("Principled BSDF")
        if shader is not None:
            shader.inputs["Base Color"].default_value = (*PREVIEW[name], 1)
    return material


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS


def loop(times, values):
    """Pairs times with (rotation, location) values; keeps looping keyframes readable."""
    return [(time, rotation, location) for time, (rotation, location) in zip(times, values)]


# ---------------------------------------------------------------- hero

def hero():
    c = Character("Hero")
    c.bone("root", (0, 0, 0))
    c.bone("hips", (0, 0, 0.5), "root")
    c.bone("chest", (0, 0, 0.62), "hips")
    c.bone("head", (0, 0, 0.98), "chest")
    c.bone("scarf1", (0, 0.2, 0.96), "chest")
    c.bone("scarf2", (0, 0.5, 0.94), "scarf1")
    c.bone("scarf3", (0, 0.8, 0.92), "scarf2")
    c.bone("arm_l", (-0.27, 0, 0.9), "chest")
    c.bone("arm_r", (0.27, 0, 0.9), "chest")
    c.bone("hand_r", (0.3, -0.04, 0.6), "arm_r")
    c.bone("leg_l", (-0.12, 0, 0.48), "hips")
    c.bone("leg_r", (0.12, 0, 0.48), "hips")

    for side, x in (("l", -0.12), ("r", 0.12)):
        c.part("cylinder", f"leg_{side}", "Hakama", (x, 0, 0.3), (0.1, 0.1, 0.36), segments=8)
        c.part("box", f"leg_{side}", "Hilt", (x, -0.05, 0.06), (0.17, 0.28, 0.11))
    c.part("cone", "hips", "Hakama", (0, 0, 0.47), (0.26, 0.24, 0.22), segments=10)
    c.part("cone", "chest", "Gi", (0, 0, 0.75), (0.25, 0.21, 0.36), rotation=(180, 0, 0), segments=10)
    c.part("torus", "chest", "Scarf", (0, 0, 0.58), (0.24, 0.24, 0.24), segments=12)
    c.part("torus", "chest", "Scarf", (0, 0, 0.95), (0.19, 0.19, 0.32), segments=12)
    # Head: white hood with a dark mask, glowing eye slits and a top knot.
    c.part("sphere", "head", "Gi", (0, 0, 1.2), (0.28, 0.28, 0.27), segments=14, rings=9)
    c.part("sphere", "head", "Mask", (0, -0.1, 1.18), (0.22, 0.2, 0.17), segments=12, rings=8)
    for x in (-0.085, 0.085):
        c.part("box", "head", "EyeGlow", (x, -0.29, 1.2), (0.09, 0.02, 0.028), rotation=(0, -12 if x < 0 else 12, 0))
    c.part("sphere", "head", "Mask", (0, 0.08, 1.48), (0.08, 0.08, 0.08), segments=8, rings=6)
    for index, (y, width) in enumerate(((0.35, 0.13), (0.65, 0.11), (0.92, 0.09)), start=1):
        c.part("box", f"scarf{index}", "Scarf", (0, y, 0.95 - index * 0.02), (width * 2, 0.32, 0.04))
    for side, x in (("l", -0.31), ("r", 0.31)):
        c.part("cylinder", f"arm_{side}", "Gi", (x, 0, 0.75), (0.075, 0.075, 0.3), segments=8)
    c.part("sphere", "arm_l", "Hilt", (-0.32, -0.02, 0.58), (0.085, 0.085, 0.085), segments=8, rings=6)
    c.part("sphere", "hand_r", "Hilt", (0.32, -0.02, 0.58), (0.085, 0.085, 0.085), segments=8, rings=6)
    # Oversized katana trailing back and down from the right hand, so it reads from the high camera
    # and its tip stays above the floor.
    hand, back = (0.32, -0.02, 0.58), (0.0, 0.906, -0.423)
    along = lambda d: tuple(h + b * d for h, b in zip(hand, back))
    blade_angle = (-115, 0, 0)
    c.part("cylinder", "hand_r", "Hilt", along(-0.1), (0.03, 0.03, 0.26), rotation=blade_angle, segments=6)
    c.part("cylinder", "hand_r", "Scarf", along(0.04), (0.08, 0.08, 0.02), rotation=blade_angle, segments=10)
    c.part("box", "hand_r", "Blade", along(0.62), (0.025, 0.08, 1.1), rotation=blade_angle)
    c.build()

    idle_times = (0, 0.6, 1.2)
    c.animate("Idle", 1.2, {
        "chest": loop(idle_times, [((0, 0, 0), (0, 0, 0)), ((-3, 0, 0), (0, 0.015, 0)), ((0, 0, 0), (0, 0, 0))]),
        "head": loop(idle_times, [((0, 0, 0), (0, 0, 0)), ((2, 0, 0), (0, 0, 0)), ((0, 0, 0), (0, 0, 0))]),
        "scarf1": loop((0, 0.3, 0.6, 0.9, 1.2), [((0, 0, 0), (0, 0, 0)), ((0, 6, 0), (0, 0, 0)), ((0, 0, 0), (0, 0, 0)),
                                                ((0, -6, 0), (0, 0, 0)), ((0, 0, 0), (0, 0, 0))]),
        "scarf2": loop((0, 0.3, 0.6, 0.9, 1.2), [((0, 0, 0), (0, 0, 0)), ((5, 8, 0), (0, 0, 0)), ((0, 0, 0), (0, 0, 0)),
                                                ((-5, -8, 0), (0, 0, 0)), ((0, 0, 0), (0, 0, 0))]),
        "scarf3": loop((0, 0.3, 0.6, 0.9, 1.2), [((0, 0, 0), (0, 0, 0)), ((8, 12, 0), (0, 0, 0)), ((0, 0, 0), (0, 0, 0)),
                                                ((-8, -12, 0), (0, 0, 0)), ((0, 0, 0), (0, 0, 0))]),
        "arm_r": loop(idle_times, [((-8, 0, 0), (0, 0, 0)), ((-11, 0, 0), (0, 0, 0)), ((-8, 0, 0), (0, 0, 0))]),
    })
    # Dash: crouch, lean in and draw the blade back (0.12 s), then Slash sweeps it across (0.22 s).
    c.animate("Dash", 0.12, {
        "hips": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (0, 0, 0), (0, -0.08, 0))],
        "chest": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (28, -30, 0), (0, 0, 0))],
        "arm_r": [(0, (-8, 0, 0), (0, 0, 0)), (0.12, (-20, -40, -70), (0, 0, 0))],
        "arm_l": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (30, 0, 20), (0, 0, 0))],
        "scarf1": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (-25, 0, 0), (0, 0, 0))],
        "scarf2": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (-15, 0, 0), (0, 0, 0))],
        "leg_l": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (-35, 0, 0), (0, 0, 0))],
        "leg_r": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (30, 0, 0), (0, 0, 0))],
    })
    c.animate("Slash", 0.22, {
        "hips": [(0, (0, 0, 0), (0, -0.08, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "chest": [(0, (28, -30, 0), (0, 0, 0)), (0.07, (20, 45, 0), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "arm_r": [(0, (-20, -40, -70), (0, 0, 0)), (0.07, (-95, 60, -20), (0, 0, 0)), (0.22, (-8, 0, 0), (0, 0, 0))],
        "hand_r": [(0, (0, 0, 0), (0, 0, 0)), (0.07, (-40, 0, 0), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "arm_l": [(0, (30, 0, 20), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "scarf1": [(0, (-25, 0, 0), (0, 0, 0)), (0.1, (10, -25, 0), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "scarf2": [(0, (-15, 0, 0), (0, 0, 0)), (0.1, (15, -30, 0), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "scarf3": [(0, (0, 0, 0), (0, 0, 0)), (0.12, (20, -35, 0), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "leg_l": [(0, (-35, 0, 0), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
        "leg_r": [(0, (30, 0, 0), (0, 0, 0)), (0.22, (0, 0, 0), (0, 0, 0))],
    })
    # Spin: chord kills whirl the blade out in a full circle.
    c.animate("Spin", 0.3, {
        "root": [(0, (0, 0, 0), (0, 0, 0)), (0.15, (0, 180, 0), (0, 0.05, 0)), (0.3, (0, 360, 0), (0, 0, 0))],
        "arm_r": [(0, (-8, 0, 0), (0, 0, 0)), (0.06, (-90, 0, -85), (0, 0, 0)), (0.24, (-90, 0, -85), (0, 0, 0)),
                  (0.3, (-8, 0, 0), (0, 0, 0))],
        "arm_l": [(0, (0, 0, 0), (0, 0, 0)), (0.06, (0, 0, 60), (0, 0, 0)), (0.3, (0, 0, 0), (0, 0, 0))],
        "scarf1": [(0, (0, 0, 0), (0, 0, 0)), (0.15, (15, 40, 0), (0, 0, 0)), (0.3, (0, 0, 0), (0, 0, 0))],
        "scarf3": [(0, (0, 0, 0), (0, 0, 0)), (0.15, (25, 60, 0), (0, 0, 0)), (0.3, (0, 0, 0), (0, 0, 0))],
    })
    c.animate("Hit", 0.35, {
        "hips": [(0, (0, 0, 0), (0, 0, 0)), (0.06, (-12, 0, 0), (0, 0, 0.12)), (0.35, (0, 0, 0), (0, 0, 0))],
        "chest": [(0, (0, 0, 0), (0, 0, 0)), (0.06, (-25, 0, 8), (0, 0, 0)), (0.35, (0, 0, 0), (0, 0, 0))],
        "head": [(0, (0, 0, 0), (0, 0, 0)), (0.06, (-20, 0, 0), (0, 0, 0)), (0.35, (0, 0, 0), (0, 0, 0))],
        "arm_l": [(0, (0, 0, 0), (0, 0, 0)), (0.06, (-40, 0, 35), (0, 0, 0)), (0.35, (0, 0, 0), (0, 0, 0))],
        "arm_r": [(0, (-8, 0, 0), (0, 0, 0)), (0.06, (-40, 0, -35), (0, 0, 0)), (0.35, (-8, 0, 0), (0, 0, 0))],
    })
    # Death: stagger back, drop to the knees and slump; holds the last pose.
    c.animate("Death", 0.9, {
        "hips": [(0, (0, 0, 0), (0, 0, 0)), (0.2, (-10, 0, 0), (0, 0, 0.1)), (0.6, (10, 0, 0), (0, -0.3, -0.05)),
                 (0.9, (12, 0, 0), (0, -0.3, -0.05))],
        "chest": [(0, (0, 0, 0), (0, 0, 0)), (0.2, (-20, 0, 0), (0, 0, 0)), (0.6, (35, 0, 0), (0, 0, 0)),
                  (0.9, (40, 0, 0), (0, 0, 0))],
        "head": [(0, (0, 0, 0), (0, 0, 0)), (0.6, (25, 0, 0), (0, 0, 0)), (0.9, (30, 0, 0), (0, 0, 0))],
        "leg_l": [(0, (0, 0, 0), (0, 0, 0)), (0.6, (-90, 0, 0), (0, 0, 0)), (0.9, (-90, 0, 0), (0, 0, 0))],
        "leg_r": [(0, (0, 0, 0), (0, 0, 0)), (0.6, (-90, 0, 0), (0, 0, 0)), (0.9, (-90, 0, 0), (0, 0, 0))],
        "arm_l": [(0, (0, 0, 0), (0, 0, 0)), (0.9, (-20, 0, 10), (0, 0, 0))],
        "arm_r": [(0, (-8, 0, 0), (0, 0, 0)), (0.6, (10, 0, -15), (0, 0, 0)), (0.9, (12, 0, -15), (0, 0, 0))],
        "scarf1": [(0, (0, 0, 0), (0, 0, 0)), (0.9, (35, 0, 0), (0, 0, 0))],
        "scarf2": [(0, (0, 0, 0), (0, 0, 0)), (0.9, (30, 0, 0), (0, 0, 0))],
    })
    return c


# ---------------------------------------------------------------- enemies

def eyes(c, bone, z, y, spread, size):
    for x in (-spread, spread):
        c.part("sphere", bone, "EyeWhite", (x, y, z), (size, size * 0.7, size), segments=8, rings=6)
        c.part("sphere", bone, "Pupil", (x * 1.05, y - size * 0.55, z), (size * 0.5, size * 0.3, size * 0.55),
               segments=6, rings=4)


def waddle(c, length, bob, sway, legs, body="body"):
    half = length / 2
    keys = {
        body: [(0, (0, 0, sway), (0, 0, 0)), (half / 2, (0, 0, 0), (0, bob, 0)), (half, (0, 0, -sway), (0, 0, 0)),
               (half * 1.5, (0, 0, 0), (0, bob, 0)), (length, (0, 0, sway), (0, 0, 0))],
    }
    for name, phase in legs:
        swing = 28 if phase == 0 else -28
        keys[name] = [(0, (swing, 0, 0), (0, 0, 0)), (half, (-swing, 0, 0), (0, 0, 0)), (length, (swing, 0, 0), (0, 0, 0))]
    c.animate("Walk", length, keys)


def gremlin():
    c = Character("Gremlin")
    c.bone("root", (0, 0, 0))
    c.bone("body", (0, 0, 0.2), "root")
    c.bone("leg_l", (-0.18, 0, 0.18), "root")
    c.bone("leg_r", (0.18, 0, 0.18), "root")
    c.part("sphere", "body", "Body", (0, 0, 0.5), (0.45, 0.43, 0.42), segments=14, rings=9)
    # Attire: a big two-tone hood over the top half, one colour per side for chords.
    # Set back so the dark face and big eyes show in front of it.
    c.part("sphere", "body", "AttireLeft", (-0.19, 0.08, 0.74), (0.31, 0.36, 0.27), segments=10, rings=7)
    c.part("sphere", "body", "AttireRight", (0.19, 0.08, 0.74), (0.31, 0.36, 0.27), segments=10, rings=7)
    eyes(c, "body", 0.56, -0.36, 0.15, 0.13)
    for side, x in (("l", -0.18), ("r", 0.18)):
        c.part("cylinder", f"leg_{side}", "Body", (x, 0, 0.1), (0.08, 0.08, 0.18), segments=6)
        c.part("sphere", f"leg_{side}", "Body", (x, -0.05, 0.03), (0.11, 0.15, 0.06), segments=8, rings=4)
    c.build()
    waddle(c, 0.5, 0.06, 6, (("leg_l", 0), ("leg_r", 1)))
    return c


def dasher():
    c = Character("Dasher")
    c.bone("root", (0, 0, 0))
    c.bone("body", (0, 0, 0.75), "root")
    c.bone("leg_l", (-0.12, 0, 0.75), "root")
    c.bone("leg_r", (0.12, 0, 0.75), "root")
    c.part("sphere", "body", "Body", (0, 0.05, 1.0), (0.24, 0.36, 0.26), rotation=(20, 0, 0), segments=12, rings=8)
    c.part("sphere", "body", "AttireLeft", (-0.1, 0.12, 1.08), (0.2, 0.32, 0.18), rotation=(20, 0, 0), segments=8, rings=6)
    c.part("sphere", "body", "AttireRight", (0.1, 0.12, 1.08), (0.2, 0.32, 0.18), rotation=(20, 0, 0), segments=8, rings=6)
    c.part("cone", "body", "Body", (0, -0.34, 1.0), (0.1, 0.1, 0.22), rotation=(90, 0, 0), segments=6)
    eyes(c, "body", 1.08, -0.24, 0.09, 0.07)
    for side, x in (("l", -0.12), ("r", 0.12)):
        c.part("cylinder", f"leg_{side}", "Body", (x, 0, 0.4), (0.045, 0.045, 0.75), segments=6)
        c.part("box", f"leg_{side}", "Body", (x, -0.06, 0.03), (0.09, 0.2, 0.05))
    c.build()
    waddle(c, 0.36, 0.08, 3, (("leg_l", 0), ("leg_r", 1)))
    return c


def brute():
    c = Character("Brute")
    c.bone("root", (0, 0, 0))
    c.bone("body", (0, 0, 0.35), "root")
    c.bone("leg_l", (-0.3, 0, 0.35), "root")
    c.bone("leg_r", (0.3, 0, 0.35), "root")
    c.part("sphere", "body", "Body", (0, 0, 0.85), (0.62, 0.55, 0.58), segments=14, rings=9)
    # Armour breaks off when the first phase is cleared (a separate mesh the game hides).
    c.part("cylinder", "body", "Armor", (0, -0.08, 0.78), (0.64, 0.56, 0.36), segments=12, group="Armor")
    c.part("box", "body", "Armor", (0, -0.44, 1.06), (0.72, 0.16, 0.22), group="Armor")
    c.part("sphere", "body", "Armor", (0, 0.02, 1.32), (0.4, 0.38, 0.16), segments=10, rings=6, group="Armor")
    # Attire: heavy shoulder plates.
    c.part("sphere", "body", "AttireLeft", (-0.52, 0, 1.12), (0.3, 0.34, 0.26), segments=10, rings=7)
    c.part("sphere", "body", "AttireRight", (0.52, 0, 1.12), (0.3, 0.34, 0.26), segments=10, rings=7)
    eyes(c, "body", 1.2, -0.46, 0.12, 0.08)
    for side, x in (("l", -0.3), ("r", 0.3)):
        c.part("cylinder", f"leg_{side}", "Body", (x, 0, 0.2), (0.16, 0.16, 0.36), segments=8)
        c.part("box", f"leg_{side}", "Body", (x, -0.06, 0.05), (0.3, 0.38, 0.1))
    c.build()
    waddle(c, 0.8, 0.05, 4, (("leg_l", 0), ("leg_r", 1)))
    return c


def splitter():
    c = Character("Splitter")
    c.bone("root", (0, 0, 0))
    c.bone("body", (0, 0, 0.2), "root")
    c.bone("head_l", (-0.24, 0, 0.75), "body")
    c.bone("head_r", (0.24, 0, 0.75), "body")
    c.part("sphere", "body", "Body", (0, 0, 0.42), (0.52, 0.42, 0.38), segments=14, rings=9)
    for side, x in (("l", -0.24), ("r", 0.24)):
        head = f"head_{side}"
        c.part("sphere", head, "Body", (x, -0.02, 0.85), (0.24, 0.24, 0.24), segments=10, rings=7)
        c.part("sphere", head, "AttireLeft" if side == "l" else "AttireRight", (x, 0.02, 0.98),
               (0.26, 0.28, 0.16), segments=10, rings=6)
        c.part("sphere", head, "EyeWhite", (x, -0.21, 0.86), (0.08, 0.05, 0.08), segments=8, rings=6)
        c.part("sphere", head, "Pupil", (x, -0.25, 0.86), (0.04, 0.03, 0.045), segments=6, rings=4)
    c.build()
    c.animate("Walk", 0.6, {
        "body": [(0, (0, 0, 0), (0, 0, 0)), (0.15, (0, 0, 0), (0, 0.07, 0)), (0.3, (0, 0, 0), (0, 0, 0)),
                 (0.45, (0, 0, 0), (0, 0.07, 0)), (0.6, (0, 0, 0), (0, 0, 0))],
        "head_l": [(0, (0, 0, 10), (0, 0, 0)), (0.3, (0, 0, -6), (0, 0, 0)), (0.6, (0, 0, 10), (0, 0, 0))],
        "head_r": [(0, (0, 0, -6), (0, 0, 0)), (0.3, (0, 0, 10), (0, 0, 0)), (0.6, (0, 0, -6), (0, 0, 0))],
    })
    return c


def ghost():
    c = Character("Ghost")
    c.bone("root", (0, 0, 0))
    c.bone("body", (0, 0, 0.3), "root")
    c.part("sphere", "body", "Ghost", (0, 0, 0.75), (0.42, 0.4, 0.45), segments=14, rings=9)
    c.part("cone", "body", "Ghost", (0, 0, 0.38), (0.42, 0.4, 0.4), rotation=(180, 0, 0), segments=10)
    eyes(c, "body", 0.85, -0.34, 0.13, 0.08)
    c.build()
    c.animate("Walk", 1.2, {
        "body": [(0, (0, 0, 4), (0, 0.15, 0)), (0.6, (0, 0, -4), (0, 0.25, 0)), (1.2, (0, 0, 4), (0, 0.15, 0))],
    })
    return c


def warden():
    """Mini-boss: a tall hooded sorcerer in a crimson robe with gold trim, a staff and glowing red eyes."""
    c = Character("Warden")
    c.bone("root", (0, 0, 0))
    c.bone("body", (0, 0, 0.1), "root")
    c.bone("head", (0, 0, 1.45), "body")
    c.bone("arm_l", (-0.36, 0, 1.3), "body")
    c.bone("arm_r", (0.36, 0, 1.3), "body")
    c.part("cone", "body", "Robe", (0, 0, 0.7), (0.58, 0.5, 1.3), rotation=(180, 0, 0), segments=14)
    c.part("torus", "body", "Trim", (0, 0, 0.08), (0.6, 0.52, 0.4), segments=14)
    c.part("torus", "body", "Trim", (0, 0, 1.22), (0.32, 0.28, 0.3), segments=12)
    c.part("box", "body", "Trim", (0, -0.36, 0.7), (0.1, 0.04, 1.0), rotation=(-12, 0, 0))
    # Attire: heavy mantles on both shoulders, the parts the high camera sees most.
    c.part("sphere", "body", "AttireLeft", (-0.3, 0.02, 1.33), (0.3, 0.34, 0.22), segments=10, rings=7)
    c.part("sphere", "body", "AttireRight", (0.3, 0.02, 1.33), (0.3, 0.34, 0.22), segments=10, rings=7)
    c.part("sphere", "head", "Robe", (0, 0.02, 1.62), (0.33, 0.35, 0.33), segments=12, rings=8)
    c.part("cone", "head", "Robe", (0, 0.16, 1.96), (0.2, 0.2, 0.42), rotation=(-25, 0, 0), segments=8)
    c.part("sphere", "head", "Mask", (0, -0.12, 1.6), (0.24, 0.22, 0.22), segments=10, rings=7)
    for x in (-0.08, 0.08):
        c.part("sphere", "head", "WardenEye", (x, -0.33, 1.62), (0.055, 0.03, 0.035), segments=6, rings=4)
    for side, x in (("l", -0.42), ("r", 0.42)):
        c.part("cylinder", f"arm_{side}", "Robe", (x, -0.02, 1.08), (0.11, 0.11, 0.48), segments=8)
        c.part("sphere", f"arm_{side}", "Mask", (x, -0.04, 0.82), (0.09, 0.09, 0.09), segments=6, rings=4)
    c.part("cylinder", "arm_r", "Trim", (0.46, -0.08, 0.95), (0.03, 0.03, 1.6), segments=6)
    c.part("sphere", "arm_r", "WardenEye", (0.46, -0.08, 1.8), (0.11, 0.11, 0.11), segments=8, rings=6)
    c.build()
    c.animate("Walk", 1.6, {
        "body": [(0, (0, 0, 2), (0, 0.04, 0)), (0.4, (3, 0, 0), (0, 0.08, 0)), (0.8, (0, 0, -2), (0, 0.04, 0)),
                 (1.2, (3, 0, 0), (0, 0.08, 0)), (1.6, (0, 0, 2), (0, 0.04, 0))],
        "head": [(0, (0, 0, 0), (0, 0, 0)), (0.8, (4, 0, 0), (0, 0, 0)), (1.6, (0, 0, 0), (0, 0, 0))],
        "arm_r": [(0, (-6, 0, 0), (0, 0, 0)), (0.8, (-10, 0, 0), (0, 0, 0)), (1.6, (-6, 0, 0), (0, 0, 0))],
    })
    # Cast: raise the staff and the free hand to summon, then settle.
    c.animate("Cast", 0.7, {
        "body": [(0, (0, 0, 0), (0, 0, 0)), (0.25, (-10, 0, 0), (0, 0.1, 0)), (0.7, (0, 0, 0), (0, 0, 0))],
        "arm_r": [(0, (-6, 0, 0), (0, 0, 0)), (0.25, (-60, 0, -15), (0, 0.15, 0)), (0.7, (-6, 0, 0), (0, 0, 0))],
        "arm_l": [(0, (0, 0, 0), (0, 0, 0)), (0.25, (-150, 0, 20), (0, 0, 0)), (0.7, (0, 0, 0), (0, 0, 0))],
        "head": [(0, (0, 0, 0), (0, 0, 0)), (0.25, (-15, 0, 0), (0, 0, 0)), (0.7, (0, 0, 0), (0, 0, 0))],
    })
    return c


def main():
    for build in (hero, gremlin, dasher, brute, splitter, ghost, warden):
        reset()
        build().export()


main()
