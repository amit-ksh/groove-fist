"""Builds every Groove Fist character as a rigged, animated .glb: low-poly people in a PS1-era style.

Run headless from the repo root:

    "C:\\Program Files\\Blender Foundation\\Blender 5.2\\blender.exe" -b -P tools/models/build_models.py
    ... -P tools/models/build_models.py -- --preview C:/some/folder   (also renders a look-check PNG per character)
    ... -P tools/models/build_models.py -- --only dancer               (rebuilds only the matching builders)

Characters are low-poly primitives with rigid skinning: each part is bound to one bone and all parts are joined
into a single skinned mesh, so a character costs one draw per material. Material names are the contract with
the game: scripts/fx/ToonMaterials.cs maps each name to its palette colour and shading, and AttireLeft /
AttireRight carry the key colours. Blender is Z-up and characters face -Y; glTF export turns that into Y-up,
facing +Z.

Every body shares one humanoid plan (`human`): two-bone arms and legs, a two-piece torso split down the middle
so a chord's two colours read as the two halves of a jacket, and a slightly large head for readability at play
scale. Bones point up with zero roll, so a positive X rotation tips a bone's top forward and swings a hanging
limb backward.
"""

import math
import os
import sys

import bpy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "assets", "models")
FPS = 30

PREVIEW = {  # Only for Blender previews; the game colours materials by name.
    "Gi": (0.92, 0.94, 1.0), "Hakama": (0.12, 0.1, 0.18), "Scarf": (0.05, 0.75, 0.62), "Hair": (0.05, 0.04, 0.06),
    "Skin": (0.85, 0.58, 0.42), "SkinTan": (0.66, 0.42, 0.28), "SkinDark": (0.42, 0.25, 0.17),
    "Blade": (0.45, 1.0, 0.9), "Hilt": (0.06, 0.04, 0.05), "Pupil": (0.02, 0.01, 0.02),
    "EyeWhite": (0.92, 0.94, 1.0), "AttireLeft": (0.9, 0.1, 0.45), "AttireRight": (0.1, 0.4, 0.95),
    "Jeans": (0.22, 0.28, 0.42), "Boots": (0.12, 0.08, 0.08), "Shirt": (0.9, 0.88, 0.84),
    "Track": (0.16, 0.17, 0.28), "Sneaker": (0.95, 0.95, 0.95), "Armor": (0.18, 0.13, 0.17),
    "Ghost": (0.55, 0.58, 0.66), "Robe": (0.36, 0.06, 0.12), "Trim": (1.0, 0.72, 0.25),
    "WardenEye": (1.0, 0.2, 0.15),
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

    def part(self, kind, bone, material, location, scale=(1, 1, 1), rotation=(0, 0, 0), segments=8, rings=6,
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
            bpy.ops.mesh.primitive_torus_add(major_segments=segments, minor_segments=5, major_radius=1,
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

    def limb(self, bone, material, top, bottom, radius, segments=8):
        """A vertical cylinder from `top` down to `bottom` (world points with the same x and y), bound to `bone`."""
        mid = tuple((a + b) / 2 for a, b in zip(top, bottom))
        return self.part("cylinder", bone, material, mid, (radius, radius, abs(top[2] - bottom[2])), (0, 0, 0),
                         segments)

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
            # Every bone points up with zero roll: local X = world X (pitch), local Y = up (yaw).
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
        self.actions = {}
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
        self.actions[name] = (action, end)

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

    def preview(self, folder, action_name, at):
        """Renders the character from the game's camera pitch (32 degrees down), at rest and mid-action."""
        scene = bpy.context.scene
        scene.render.engine = "BLENDER_WORKBENCH"
        scene.display.shading.light = "STUDIO"
        scene.display.shading.color_type = "MATERIAL"
        scene.display.shading.show_object_outline = True
        scene.render.resolution_x, scene.render.resolution_y = 360, 360
        world = bpy.data.worlds.new("Preview")
        world.color = (0.32, 0.3, 0.36)
        scene.world = world
        height = max(v.co.z for v in self.mesh.data.vertices)
        distance = 10
        pitch = math.radians(32)
        yaw = math.radians(25)
        target = (0, 0, height * 0.5)
        location = (target[0] + distance * math.cos(pitch) * math.sin(yaw),
                    target[1] - distance * math.cos(pitch) * math.cos(yaw),
                    target[2] + distance * math.sin(pitch))
        bpy.ops.object.camera_add(location=location, rotation=(math.radians(90) - pitch, 0, yaw))
        camera = bpy.context.active_object
        camera.data.type = "ORTHO"
        camera.data.ortho_scale = max(2.4, height * 1.5)
        scene.camera = camera
        self.rig.animation_data_create()
        for label, action in (("rest", None), (action_name, self.actions.get(action_name))):
            if label != "rest" and action is None:
                continue
            self.rig.animation_data.action = action[0] if action else None
            if action is None:
                for bone in self.rig.pose.bones:
                    bone.rotation_euler = (0, 0, 0)
                    bone.location = (0, 0, 0)
            scene.frame_set(round(action[1] * at) if action else 0)
            scene.render.filepath = os.path.join(folder, f"{self.name.lower()}-{label}.png")
            bpy.ops.render.render(write_still=True)
        self.rig.animation_data.action = None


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


# ---------------------------------------------------------------- the shared human

class Body:
    """Joint positions of one human, so costumes and animations can find shoulders, hips and the head."""

    def __init__(self, prefix, x, s, g, shoulder):
        self.prefix, self.x, self.s, self.g, self.shoulder = prefix, x, s, g, shoulder
        self.hip_z, self.knee_z, self.chest_z = 0.92 * s, 0.5 * s, 1.0 * s
        self.shoulder_z, self.elbow_z, self.wrist_z = 1.4 * s, 1.13 * s, 0.88 * s
        self.neck_z, self.head_z = 1.47 * s, 1.64 * s
        self.head_r = 0.145 * s

    def n(self, name):
        return f"{self.prefix}{name}"

    def side_x(self, side, offset):
        return self.x + (-offset if side == "l" else offset)


def human(c, prefix="", x=0.0, s=1.0, g=1.0, shoulder=0.21, skin="Skin", torso=("AttireLeft", "AttireRight"),
          sleeves=("AttireLeft", "AttireRight"), forearms=None, hands=None, legs="Jeans", feet="Boots", parent="root", eyes="Pupil"):
    """Adds the bones and body of one person and returns its Body. `forearms` and `hands` default to `skin`."""
    b = Body(prefix, x, s, g, shoulder * g)
    forearms = forearms or (skin, skin)
    hands = hands or skin
    c.bone(b.n("hips"), (x, 0, b.hip_z), parent)
    c.bone(b.n("chest"), (x, 0, b.chest_z), b.n("hips"))
    c.bone(b.n("head"), (x, 0, b.neck_z), b.n("chest"))
    for side in ("l", "r"):
        c.bone(b.n(f"upperarm_{side}"), (b.side_x(side, b.shoulder), 0, b.shoulder_z), b.n("chest"))
        c.bone(b.n(f"forearm_{side}"), (b.side_x(side, b.shoulder + 0.01), 0, b.elbow_z), b.n(f"upperarm_{side}"))
        c.bone(b.n(f"thigh_{side}"), (b.side_x(side, 0.1 * g), 0, b.hip_z), b.n("hips"))
        c.bone(b.n(f"shin_{side}"), (b.side_x(side, 0.1 * g), 0, b.knee_z), b.n(f"thigh_{side}"))

    for index, side in enumerate(("l", "r")):
        hx, sx = b.side_x(side, 0.1 * g), b.side_x(side, b.shoulder + 0.01)
        # Leg: thigh, knee cap, shin and a foot pointing forward (-Y).
        c.limb(b.n(f"thigh_{side}"), legs, (hx, 0, b.hip_z), (hx, 0, b.knee_z), 0.078 * g)
        c.part("sphere", b.n(f"shin_{side}"), legs, (hx, 0, b.knee_z), (0.07 * g, 0.07 * g, 0.07 * g))
        c.limb(b.n(f"shin_{side}"), legs, (hx, 0, b.knee_z), (hx, 0, 0.1 * s), 0.062 * g)
        c.part("box", b.n(f"shin_{side}"), feet, (hx, -0.05 * s, 0.045 * s), (0.12 * g, 0.27 * s, 0.09 * s))
        # Arm: shoulder ball, upper arm, forearm, hand.
        sleeve = sleeves[index]
        c.part("sphere", b.n(f"upperarm_{side}"), sleeve, (sx, 0, b.shoulder_z), (0.075 * g, 0.075 * g, 0.075 * g))
        c.limb(b.n(f"upperarm_{side}"), sleeve, (sx, 0, b.shoulder_z), (sx, 0, b.elbow_z), 0.056 * g)
        c.limb(b.n(f"forearm_{side}"), forearms[index], (sx, 0, b.elbow_z), (sx, 0, b.wrist_z), 0.047 * g)
        c.part("sphere", b.n(f"forearm_{side}"), hands, (sx, -0.01, b.wrist_z - 0.045 * s),
               (0.052 * g, 0.045 * g, 0.06 * s))
    # Pelvis and a torso in two halves: the left and right of the jacket.
    c.part("box", b.n("hips"), legs, (x, 0, b.hip_z + 0.02 * s), (0.32 * g, 0.2 * g, 0.16 * s))
    for index, sign in enumerate((-1, 1)):
        c.part("box", b.n("chest"), torso[index], (x + sign * 0.085 * g, 0, 1.08 * s), (0.17 * g, 0.19 * g, 0.2 * s))
        c.part("box", b.n("chest"), torso[index], (x + sign * 0.1 * g, 0, 1.3 * s), (0.2 * g, 0.22 * g, 0.26 * s))
    c.limb(b.n("head"), skin, (x, 0, b.neck_z + 0.07 * s), (x, 0, b.neck_z - 0.04 * s), 0.05 * g)
    c.part("sphere", b.n("head"), skin, (x, 0, b.head_z), (b.head_r * 0.92, b.head_r, b.head_r * 1.08), segments=10, rings=7)
    for ex in (-0.045 * s, 0.045 * s):  # Eyes: two dark pixels on the face.
        c.part("box", b.n("head"), eyes, (x + ex, -b.head_r * 0.93, b.head_z + 0.01 * s),
               (0.032 * s, 0.02, 0.026 * s))
    return b


def hair_cap(c, b, material="Hair", back=0.02, top=0.04, scale=1.07):
    r = b.head_r * scale
    c.part("sphere", b.n("head"), material, (b.x, back * b.s, b.head_z + top * b.s), (r * 0.95, r, r * 0.86), segments=10, rings=6)


def loop(times, values):
    return [(t, rot, loc) for t, (rot, loc) in zip(times, values)]


def walk(c, bodies, length, stride=26, knee=38, arm=22, bob=0.03, lean=5, name="Walk"):
    """A looping walk for every Body in `bodies` (twins walk in step). The left leg leads at t=0."""
    q = length / 4
    times = (0, q, 2 * q, 3 * q, length)
    still = (0, 0, 0)
    keys = {}
    for b in bodies:
        keys[b.n("hips")] = loop(times, [(still, still), (still, (0, -bob, 0)), (still, still),
                                         (still, (0, -bob, 0)), (still, still)])
        keys[b.n("chest")] = loop(times, [((lean, -4, 0), still), ((lean, 0, 0), still), ((lean, 4, 0), still),
                                          ((lean, 0, 0), still), ((lean, -4, 0), still)])
        for side, phase in (("l", 1), ("r", -1)):
            # Negative X swings a hanging limb forward: the left thigh starts forward, the right one back.
            swing = [-stride * phase, 0, stride * phase, 0, -stride * phase]
            keys[b.n(f"thigh_{side}")] = loop(times, [((a, 0, 0), still) for a in swing])
            # Each knee folds while its leg passes under the body on the way forward.
            bend = [6, knee, 6, 6, 6] if phase == -1 else [6, 6, 6, knee, 6]
            keys[b.n(f"shin_{side}")] = loop(times, [((a, 0, 0), still) for a in bend])
            keys[b.n(f"upperarm_{side}")] = loop(times, [((-a * arm / max(1, stride), 0, 0), still) for a in swing])
            keys[b.n(f"forearm_{side}")] = loop(times, [((-18, 0, 0), still)] * 5)
    c.animate(name, length, keys)


ATTACK_SECONDS = 0.45
ATTACK_IMPACT = 0.2  # EnemyController.AttackImpactSeconds: the frame the blow lands.


def attack(c, bodies, reach=0.18):
    """Reaching the hero: rear back (0.12 s), lunge in with a right hook that lands at ATTACK_IMPACT, recover."""
    still = (0, 0, 0)
    wind, hit, end = 0.12, ATTACK_IMPACT, ATTACK_SECONDS
    keys = {}
    for b in bodies:
        def pose(bone, back, impact):
            keys[b.n(bone)] = [(0, still, still), (wind, *back), (hit, *impact), (end, still, still)]
        pose("hips", (still, (0, 0, -0.06)), (still, (0, -0.04, reach)))
        pose("chest", ((-10, -30, 0), still), ((22, 35, 0), still))
        pose("head", ((-6, 15, 0), still), ((8, -20, 0), still))
        pose("upperarm_r", ((40, 0, -35), still), ((-95, 0, -10), still))
        pose("forearm_r", ((-85, 0, 0), still), ((-8, 0, 0), still))
        pose("upperarm_l", ((-35, 0, 20), still), ((25, 0, 15), still))
        pose("forearm_l", ((-70, 0, 0), still), ((-50, 0, 0), still))
        pose("thigh_l", ((-10, 0, 0), still), ((-38, 0, 0), still))
        pose("shin_l", ((12, 0, 0), still), ((30, 0, 0), still))
        pose("thigh_r", ((8, 0, 0), still), ((22, 0, 0), still))
        pose("shin_r", ((10, 0, 0), still), ((20, 0, 0), still))
    c.animate("Attack", end, keys)


# ---------------------------------------------------------------- hero

def hero():
    """The ronin: a swordswoman in a white gi and dark hakama, a teal scarf and headband, a long black ponytail
    and a glowing katana trailing back from her right hand."""
    c = Character("Hero")
    c.bone("root", (0, 0, 0))
    b = human(c, s=1.0, g=1.0, shoulder=0.2, skin="Skin", torso=("Gi", "Gi"), sleeves=("Gi", "Gi"),
              forearms=("Gi", "Gi"), hands="Hilt", legs="Hakama", feet="Hilt")
    c.bone("hand_r", (b.side_x("r", b.shoulder + 0.01), 0, b.wrist_z), "forearm_r")
    for i, (y, z) in enumerate(((0.14, 1.66), (0.24, 1.52), (0.3, 1.36)), start=1):
        c.bone(f"tail{i}", (0, y, z), "head" if i == 1 else f"tail{i - 1}")
    for i, (y, z) in enumerate(((0.12, 1.47), (0.32, 1.42), (0.52, 1.37)), start=1):
        c.bone(f"scarf{i}", (0, y, z), "chest" if i == 1 else f"scarf{i - 1}")

    # Wide hakama legs flaring to the ankle, an obi sash, and the gi's crossed collar.
    for side in ("l", "r"):
        c.part("cone", f"shin_{side}", "Hakama", (b.side_x(side, 0.1), 0, 0.3), (0.11, 0.12, 0.42), segments=8)
    c.part("cone", "hips", "Hakama", (0, 0, 0.86), (0.2, 0.15, 0.22), segments=8)
    c.part("torus", "chest", "Scarf", (0, 0, 0.99), (0.21, 0.16, 0.3), segments=10)
    c.part("box", "chest", "Hakama", (0, -0.112, 1.34), (0.05, 0.01, 0.16), rotation=(0, 30, 0))
    # Hair: a black cap, a teal headband and the ponytail chain.
    hair_cap(c, b, top=0.035)
    c.part("torus", "head", "Scarf", (0, 0.005, b.head_z + 0.035), (0.132, 0.132, 0.12), segments=12)
    c.part("sphere", "head", "Hair", (0, 0.13, 1.69), (0.06, 0.06, 0.06))
    for i, (y, z, r) in enumerate(((0.19, 1.6, 0.055), (0.26, 1.45, 0.048), (0.31, 1.3, 0.038)), start=1):
        c.part("sphere", f"tail{i}", "Hair", (0, y, z), (r, r, r * 1.9))
    # Scarf tails streaming back from the neck.
    c.part("torus", "chest", "Scarf", (0, 0, 1.46), (0.1, 0.1, 0.22), segments=10)
    for i, (y, z, w) in enumerate(((0.22, 1.45, 0.1), (0.42, 1.4, 0.085), (0.6, 1.35, 0.07)), start=1):
        c.part("box", f"scarf{i}", "Scarf", (0, y, z), (w, 0.22, 0.03))
    # Oversized katana trailing back and down from the right hand, so it reads from the high camera.
    hand = (b.side_x("r", b.shoulder + 0.01), -0.02, b.wrist_z - 0.04)
    back = (0.0, 0.906, -0.423)
    along = lambda d: tuple(h + k * d for h, k in zip(hand, back))
    blade_angle = (-115, 0, 0)
    c.part("cylinder", "hand_r", "Hilt", along(-0.08), (0.025, 0.025, 0.22), rotation=blade_angle, segments=6)
    c.part("cylinder", "hand_r", "Scarf", along(0.04), (0.07, 0.07, 0.02), rotation=blade_angle, segments=8)
    c.part("box", "hand_r", "Blade", along(0.6), (0.022, 0.07, 1.05), rotation=blade_angle)
    c.build()

    still = (0, 0, 0)
    idle_t = (0, 0.6, 1.2)
    stance = {  # A ready stance: knees soft, blade hand low and forward, the free hand up.
        "thigh_l": (-14, 0, 4), "shin_l": (18, 0, 0), "thigh_r": (10, 0, -4), "shin_r": (14, 0, 0),
        "upperarm_r": (-22, 0, -8), "forearm_r": (-30, 0, 0), "upperarm_l": (-18, 0, 12), "forearm_l": (-55, 0, 0),
    }
    keys = {bone: loop(idle_t, [(rot, still)] * 3) for bone, rot in stance.items()}
    keys["hips"] = loop(idle_t, [(still, (0, -0.03, 0)), (still, (0, -0.045, 0)), (still, (0, -0.03, 0))])
    keys["chest"] = loop(idle_t, [((4, -8, 0), still), ((1, -8, 0), (0, 0.01, 0)), ((4, -8, 0), still)])
    keys["head"] = loop(idle_t, [((-2, 8, 0), still), ((0, 8, 0), still), ((-2, 8, 0), still)])
    sway = (0, 0.3, 0.6, 0.9, 1.2)
    for i, amount in enumerate((5, 8, 11), start=1):
        keys[f"tail{i}"] = loop(sway, [(still, still), ((amount, 0, amount), still), (still, still),
                                        ((amount, 0, -amount), still), (still, still)])
        keys[f"scarf{i}"] = loop(sway, [(still, still), ((0, amount, 0), still), (still, still),
                                         ((0, -amount, 0), still), (still, still)])
    c.animate("Idle", 1.2, keys)

    # Dash: crouch, lean in and draw the blade back (0.12 s), then Slash sweeps it across (0.22 s).
    draw = {
        "hips": ((0, 0, 0), (0, -0.1, 0)), "chest": ((26, -30, 0), still),
        "upperarm_r": ((-20, -40, -70), still), "forearm_r": ((-20, 0, 0), still),
        "upperarm_l": ((30, 0, 20), still), "forearm_l": ((-40, 0, 0), still),
        "thigh_l": ((-55, 0, 0), still), "shin_l": ((40, 0, 0), still),
        "thigh_r": ((30, 0, 0), still), "shin_r": ((45, 0, 0), still),
        "tail1": ((-30, 0, 0), still), "tail2": ((-20, 0, 0), still),
        "scarf1": ((-25, 0, 0), still), "scarf2": ((-15, 0, 0), still),
    }
    start = {bone: (rot, still) for bone, rot in stance.items()}
    c.animate("Dash", 0.12, {bone: [(0, *start.get(bone, (still, still))), (0.12, *pose)]
                             for bone, pose in draw.items()})
    swing = {"chest": ((20, 45, 0), still), "upperarm_r": ((-95, 60, -20), still), "forearm_r": ((-10, 0, 0), still),
             "scarf1": ((10, -25, 0), still), "scarf2": ((15, -30, 0), still), "tail1": ((10, -30, 0), still),
             "tail2": ((10, -35, 0), still)}
    slash = {}
    for bone, pose in draw.items():
        mid = swing.get(bone)
        slash[bone] = [(0, *pose)] + ([(0.07, *mid)] if mid else []) + [(0.22, *start.get(bone, (still, still)))]
    slash["hand_r"] = [(0, still, still), (0.07, (-40, 0, 0), still), (0.22, still, still)]
    c.animate("Slash", 0.22, slash)
    # Spin: chord kills whirl the blade out in a full circle.
    c.animate("Spin", 0.3, {
        "root": [(0, still, still), (0.15, (0, 180, 0), (0, 0.05, 0)), (0.3, (0, 360, 0), still)],
        "upperarm_r": [(0, (-22, 0, -8), still), (0.06, (-90, 0, -85), still), (0.24, (-90, 0, -85), still),
                       (0.3, (-22, 0, -8), still)],
        "forearm_r": [(0, (-30, 0, 0), still), (0.06, still, still), (0.3, (-30, 0, 0), still)],
        "upperarm_l": [(0, (-18, 0, 12), still), (0.06, (0, 0, 60), still), (0.3, (-18, 0, 12), still)],
        "tail1": [(0, still, still), (0.15, (-40, 0, 30), still), (0.3, still, still)],
        "tail2": [(0, still, still), (0.15, (-30, 0, 30), still), (0.3, still, still)],
        "scarf1": [(0, still, still), (0.15, (15, 40, 0), still), (0.3, still, still)],
        "scarf3": [(0, still, still), (0.15, (25, 60, 0), still), (0.3, still, still)],
    })
    c.animate("Hit", 0.35, {
        "hips": [(0, still, still), (0.06, (-10, 0, 0), (0, 0, 0.12)), (0.35, still, still)],
        "chest": [(0, still, still), (0.06, (-25, 0, 8), still), (0.35, still, still)],
        "head": [(0, still, still), (0.06, (-22, 0, 0), still), (0.35, still, still)],
        "upperarm_l": [(0, still, still), (0.06, (-50, 0, 35), still), (0.35, still, still)],
        "upperarm_r": [(0, still, still), (0.06, (-40, 0, -35), still), (0.35, still, still)],
        "forearm_l": [(0, still, still), (0.06, (-60, 0, 0), still), (0.35, still, still)],
        "tail1": [(0, still, still), (0.06, (25, 0, 0), still), (0.35, still, still)],
    })
    # Whiff: a wrong key. The blade swings through empty air, she overbalances a step forward and recovers (0.32 s).
    c.animate("Whiff", 0.32, {
        "hips": [(0, still, still), (0.08, (0, -20, 0), (0, -0.05, 0.1)), (0.18, (0, -12, 0), (0, -0.07, 0.14)),
                 (0.32, still, still)],
        "chest": [(0, (4, -8, 0), still), (0.08, (30, 50, 0), still), (0.18, (22, 40, -10), still),
                  (0.32, (4, -8, 0), still)],
        "head": [(0, (-2, 8, 0), still), (0.08, (15, -30, 0), still), (0.32, (-2, 8, 0), still)],
        "upperarm_r": [(0, (-22, 0, -8), still), (0.08, (-100, 70, -20), still), (0.18, (-70, 80, -10), still),
                       (0.32, (-22, 0, -8), still)],
        "forearm_r": [(0, (-30, 0, 0), still), (0.08, (-5, 0, 0), still), (0.32, (-30, 0, 0), still)],
        "upperarm_l": [(0, (-18, 0, 12), still), (0.08, (20, 0, 70), still), (0.18, (10, 0, 55), still),
                       (0.32, (-18, 0, 12), still)],
        "thigh_l": [(0, (-14, 0, 4), still), (0.12, (-45, 0, 4), still), (0.32, (-14, 0, 4), still)],
        "shin_l": [(0, (18, 0, 0), still), (0.12, (35, 0, 0), still), (0.32, (18, 0, 0), still)],
        "thigh_r": [(0, (10, 0, -4), still), (0.12, (28, 0, -4), still), (0.32, (10, 0, -4), still)],
        "tail1": [(0, still, still), (0.12, (-25, 0, -25), still), (0.32, still, still)],
        "tail2": [(0, still, still), (0.12, (-20, 0, -30), still), (0.32, still, still)],
        "scarf1": [(0, still, still), (0.12, (15, -35, 0), still), (0.32, still, still)],
        "scarf2": [(0, still, still), (0.12, (20, -40, 0), still), (0.32, still, still)],
    })
    # Death: stagger back, drop to the knees and slump forward; holds the last pose.
    knees = b.knee_z - 0.06
    c.animate("Death", 0.9, {
        "hips": [(0, still, still), (0.2, (-10, 0, 0), (0, 0, 0.1)), (0.6, (8, 0, 0), (0, -knees, 0)),
                 (0.9, (10, 0, 0), (0, -knees, 0))],
        "thigh_l": [(0, still, still), (0.6, (-8, 0, 0), still), (0.9, (-8, 0, 0), still)],
        "thigh_r": [(0, still, still), (0.6, (-8, 0, 0), still), (0.9, (-8, 0, 0), still)],
        "shin_l": [(0, still, still), (0.6, (95, 0, 0), still), (0.9, (95, 0, 0), still)],
        "shin_r": [(0, still, still), (0.6, (95, 0, 0), still), (0.9, (95, 0, 0), still)],
        "chest": [(0, still, still), (0.2, (-20, 0, 0), still), (0.6, (35, 0, 0), still), (0.9, (42, 0, 0), still)],
        "head": [(0, still, still), (0.6, (25, 0, 0), still), (0.9, (32, 0, 0), still)],
        "upperarm_l": [(0, still, still), (0.9, (-25, 0, 10), still)],
        "upperarm_r": [(0, still, still), (0.6, (-15, 0, -15), still), (0.9, (-18, 0, -15), still)],
        "tail1": [(0, still, still), (0.9, (-35, 0, 0), still)],
        "scarf1": [(0, still, still), (0.9, (35, 0, 0), still)],
    })
    return c, "Dash", 1.0


# ---------------------------------------------------------------- the street gang

def gremlin():
    """Punk: the rank-and-file street thug. Two-tone jacket in the key colours, jeans, boots and a black mohawk."""
    c = Character("Gremlin")
    c.bone("root", (0, 0, 0))
    b = human(c, s=0.95, g=1.0, skin="SkinTan")
    for i in range(5):  # Mohawk: a ridge of spikes from brow to nape.
        c.part("box", "head", "Hair", (0, -0.09 + i * 0.05, b.head_z + b.head_r * 0.95 - abs(i - 2) * 0.01),
               (0.035, 0.045, 0.09))
    c.part("box", "chest", "Shirt", (0, -0.102, 1.3 * b.s), (0.08, 0.02, 0.18))  # T-shirt under the open jacket.
    c.build()
    walk(c, [b], 0.62, stride=26, arm=24, lean=6)
    attack(c, [b])
    return c, "Attack", 0.44


def dasher():
    """Runner: a tall, lean sprinter in a two-tone tracksuit top, white headband and white sneakers."""
    c = Character("Dasher")
    c.bone("root", (0, 0, 0))
    b = human(c, s=1.1, g=0.85, skin="SkinDark", forearms=("AttireLeft", "AttireRight"), legs="Track",
              feet="Sneaker")
    hair_cap(c, b, top=0.03, scale=1.03)
    c.part("torus", "head", "Shirt", (0, 0, b.head_z + 0.03), (0.135, 0.135, 0.1), segments=10)
    for side in ("l", "r"):  # Track-pant side stripes.
        c.part("box", f"thigh_{side}", "Shirt", (b.side_x(side, 0.1 * b.g + 0.065), 0, 0.72 * b.s),
               (0.012, 0.02, 0.4))
    c.build()
    walk(c, [b], 0.46, stride=34, knee=55, arm=34, bob=0.05, lean=14)
    attack(c, [b], reach=0.24)
    return c, "Attack", 0.44


def brute():
    """Bruiser: a huge bald biker. Key-coloured jacket; a riveted vest, shoulder guards and helmet are the armour
    that breaks off when the first phase is cleared."""
    c = Character("Brute")
    c.bone("root", (0, 0, 0))
    b = human(c, s=1.08, g=1.55, shoulder=0.2, skin="Skin", legs="Jeans", feet="Boots")
    c.part("box", "head", "Hair", (0, -b.head_r * 0.6, b.head_z - b.head_r * 0.55), (0.15, 0.09, 0.09))  # Beard.
    # Armour (its own mesh, hidden by the game when phase 1 clears): a vest open down the middle, so the jacket's
    # two colours still show between and around the plates.
    for sign, side in ((-1, "l"), (1, "r")):
        c.part("box", "chest", "Armor", (sign * 0.2, -0.01, 1.24 * b.s), (0.2, 0.37, 0.44), group="Armor")
        c.part("sphere", f"upperarm_{side}", "Armor", (sign * (b.shoulder + 0.02), 0, b.shoulder_z + 0.05),
               (0.13, 0.13, 0.09), group="Armor")
    c.part("sphere", "head", "Armor", (0, 0.01, b.head_z + 0.03), (b.head_r * 1.12, b.head_r * 1.15, b.head_r * 0.95),
           segments=10, rings=6, group="Armor")
    c.part("box", "head", "Pupil", (0, -b.head_r * 1.0, b.head_z + 0.035), (0.2, 0.03, 0.035), group="Armor")
    c.build()
    walk(c, [b], 0.9, stride=20, knee=30, arm=14, bob=0.04, lean=8)
    attack(c, [b], reach=0.12)
    return c, "Attack", 0.44


def splitter():
    """Twins: two small siblings shoulder to shoulder, one in each key colour. They split apart when struck."""
    c = Character("Splitter")
    c.bone("root", (0, 0, 0))
    left = human(c, prefix="a_", x=-0.24, s=0.8, g=0.95, skin="Skin", torso=("AttireLeft", "AttireLeft"),
                 sleeves=("AttireLeft", "AttireLeft"))
    right = human(c, prefix="b_", x=0.24, s=0.8, g=0.95, skin="SkinTan", torso=("AttireRight", "AttireRight"),
                  sleeves=("AttireRight", "AttireRight"))
    for b in (left, right):  # Matching caps worn backwards.
        hair_cap(c, b, top=0.03)
        c.part("box", b.n("head"), "Shirt", (b.x, 0.1, b.head_z + 0.06), (0.11, 0.08, 0.025))
    c.build()
    walk(c, [left, right], 0.5, stride=28, arm=26, bob=0.04, lean=4)
    attack(c, [left, right])
    return c, "Attack", 0.44


def ghost():
    """Phantom: a translucent hooded ninja. Only the eyes are solid. Strike it and you lose your streak."""
    c = Character("Ghost")
    c.bone("root", (0, 0, 0))
    b = human(c, s=1.0, g=0.95, skin="Ghost", torso=("Ghost", "Ghost"), sleeves=("Ghost", "Ghost"), legs="Ghost",
              feet="Ghost", hands="Ghost")
    c.part("sphere", "head", "Ghost", (0, 0.03, b.head_z + 0.02), (b.head_r * 1.15, b.head_r * 1.2, b.head_r * 1.15),
           segments=10, rings=6)
    for ex in (-0.045, 0.045):
        c.part("box", "head", "EyeWhite", (ex, -b.head_r * 1.12, b.head_z + 0.01), (0.04, 0.02, 0.02))
    c.build()
    walk(c, [b], 0.8, stride=18, knee=26, arm=10, bob=0.08, lean=10)
    return c, "Walk", 0.25


def warden():
    """Mini-boss: the gang's boss. Tall, in a long crimson coat with gold trim, a glowing red visor, slicked hair
    and a cane topped with a red stone. Key-coloured mantles and sleeves."""
    c = Character("Warden")
    c.bone("root", (0, 0, 0))
    b = human(c, s=1.12, g=1.2, skin="Skin", torso=("Robe", "Robe"), sleeves=("AttireLeft", "AttireRight"),
              forearms=("Robe", "Robe"), hands="Hilt", legs="Robe", feet="Boots")
    # The long coat skirt hangs from the waist to the shins, with a gold hem and front trim.
    c.part("cone", "hips", "Robe", (0, 0.02, 0.62 * b.s), (0.26, 0.21, 0.6 * b.s), segments=10)
    c.part("torus", "hips", "Trim", (0, 0.02, 0.33 * b.s), (0.26, 0.21, 0.2), segments=10)
    c.part("box", "chest", "Trim", (0, -0.135 * b.g, 1.2 * b.s), (0.04, 0.01, 0.5))
    c.part("torus", "chest", "Trim", (0, 0, 1.45 * b.s), (0.17, 0.15, 0.3), segments=10)
    for side in ("l", "r"):  # Mantles over the shoulders: the parts the camera sees most.
        c.part("sphere", f"upperarm_{side}", "AttireLeft" if side == "l" else "AttireRight",
               (b.side_x(side, b.shoulder), 0.01, b.shoulder_z + 0.03), (0.13, 0.15, 0.09), segments=10, rings=6)
    hair_cap(c, b, top=0.02, back=0.03)
    c.part("box", "head", "WardenEye", (0, -b.head_r * 0.92, b.head_z + 0.015), (0.2, 0.03, 0.04))
    cane_x = b.side_x("r", b.shoulder + 0.01)
    c.part("cylinder", "forearm_r", "Trim", (cane_x, -0.1, 0.55), (0.022, 0.022, 1.15), segments=6)
    c.part("sphere", "forearm_r", "WardenEye", (cane_x, -0.1, 1.14), (0.06, 0.06, 0.06))
    c.build()
    walk(c, [b], 1.3, stride=16, knee=22, arm=8, bob=0.02, lean=2)
    attack(c, [b], reach=0.15)
    # Cast: raise the cane and the free hand to summon, then settle.
    c.animate("Cast", 0.7, {
        "chest": [(0, (0, 0, 0), (0, 0, 0)), (0.25, (-12, 0, 0), (0, 0.06, 0)), (0.7, (0, 0, 0), (0, 0, 0))],
        "upperarm_r": [(0, (0, 0, 0), (0, 0, 0)), (0.25, (-70, 0, -15), (0, 0, 0)), (0.7, (0, 0, 0), (0, 0, 0))],
        "upperarm_l": [(0, (0, 0, 0), (0, 0, 0)), (0.25, (-160, 0, 20), (0, 0, 0)), (0.7, (0, 0, 0), (0, 0, 0))],
        "head": [(0, (0, 0, 0), (0, 0, 0)), (0.25, (-15, 0, 0), (0, 0, 0)), (0.7, (0, 0, 0), (0, 0, 0))],
    })
    return c, "Cast", 0.36


# ---------------------------------------------------------------- the crowd (Step 35)

BEAT = 60 / 140  # The run music's tempo (AUDIO.md), so the crowd bounces on the beat.


def held(bones_poses, times):
    """{bone: [pose per time]} -> animate() keys; each pose is (rotation, location)."""
    return {bone: [(t, rot, loc) for t, (rot, loc) in zip(times, poses)] for bone, poses in bones_poses.items()}


def dance(c, b):
    """Five looping club clips for one Body: Bounce, Arms, Sway, Point (the disco point) and Play (at a cabinet)."""
    o = (0, 0, 0)
    down, up = (0, -0.07, 0), o
    # Bounce: knees dip on every beat, elbows bent, arms pumping in turn, a nod.
    t = (0, BEAT / 2, BEAT, BEAT * 1.5, BEAT * 2)
    c.animate("Bounce", BEAT * 2, held({
        b.n("hips"): [(o, down), (o, up), (o, down), (o, up), (o, down)],
        b.n("chest"): [((6, -10, 0), o), ((2, 0, 0), o), ((6, 10, 0), o), ((2, 0, 0), o), ((6, -10, 0), o)],
        b.n("head"): [((12, 0, 0), o), ((0, 0, 0), o), ((12, 0, 0), o), ((0, 0, 0), o), ((12, 0, 0), o)],
        b.n("thigh_l"): [((-20, 0, 0), o), ((-4, 0, 0), o), ((-20, 0, 0), o), ((-4, 0, 0), o), ((-20, 0, 0), o)],
        b.n("thigh_r"): [((-20, 0, 0), o), ((-4, 0, 0), o), ((-20, 0, 0), o), ((-4, 0, 0), o), ((-20, 0, 0), o)],
        b.n("shin_l"): [((34, 0, 0), o), ((6, 0, 0), o), ((34, 0, 0), o), ((6, 0, 0), o), ((34, 0, 0), o)],
        b.n("shin_r"): [((34, 0, 0), o), ((6, 0, 0), o), ((34, 0, 0), o), ((6, 0, 0), o), ((34, 0, 0), o)],
        b.n("upperarm_l"): [((-45, 0, -10), o), ((-10, 0, -10), o), ((5, 0, -10), o), ((-10, 0, -10), o), ((-45, 0, -10), o)],
        b.n("upperarm_r"): [((5, 0, 10), o), ((-10, 0, 10), o), ((-45, 0, 10), o), ((-10, 0, 10), o), ((5, 0, 10), o)],
        b.n("forearm_l"): [((-90, 0, 0), o)] * 5,
        b.n("forearm_r"): [((-90, 0, 0), o)] * 5,
    }, t))
    # Arms: both hands up in a V, waving side to side, hips swaying, a small dip on each beat.
    t = tuple(BEAT * k / 2 for k in range(9))
    sway = [0.06, 0.0, -0.06, 0.0, 0.06, 0.0, -0.06, 0.0, 0.06]
    wave = [-15, 0, 15, 0, -15, 0, 15, 0, -15]
    c.animate("Arms", BEAT * 4, held({
        b.n("hips"): [(o, (x, -0.04 if k % 2 == 0 else 0, 0)) for k, x in enumerate(sway)],
        b.n("chest"): [((0, 0, -w * 0.4), o) for w in wave],
        b.n("upperarm_l"): [((-160, 0, -25 + w), o) for w in wave],
        b.n("upperarm_r"): [((-160, 0, 25 + w), o) for w in wave],
        b.n("forearm_l"): [((-20, 0, 0), o)] * 9,
        b.n("forearm_r"): [((-20, 0, 0), o)] * 9,
        b.n("shin_l"): [((18 if k % 2 == 0 else 4, 0, 0), o) for k in range(9)],
        b.n("shin_r"): [((18 if k % 2 == 0 else 4, 0, 0), o) for k in range(9)],
        b.n("thigh_l"): [((-10 if k % 2 == 0 else -2, 0, 0), o) for k in range(9)],
        b.n("thigh_r"): [((-10 if k % 2 == 0 else -2, 0, 0), o) for k in range(9)],
    }, t))
    # Sway: a side step each two beats, shoulders rolling, elbows bent and snapping.
    t = (0, BEAT, BEAT * 2, BEAT * 3, BEAT * 4)
    c.animate("Sway", BEAT * 4, held({
        b.n("hips"): [(o, (0.09, 0, 0)), (o, (0.02, -0.05, 0)), (o, (-0.09, 0, 0)), (o, (-0.02, -0.05, 0)), (o, (0.09, 0, 0))],
        b.n("chest"): [((4, 0, 8), o), ((6, 0, 0), o), ((4, 0, -8), o), ((6, 0, 0), o), ((4, 0, 8), o)],
        b.n("head"): [((0, 0, -6), o), ((6, 0, 0), o), ((0, 0, 6), o), ((6, 0, 0), o), ((0, 0, -6), o)],
        b.n("upperarm_l"): [((-30, 0, -15), o), ((-15, 0, -10), o), ((-35, 0, -20), o), ((-15, 0, -10), o), ((-30, 0, -15), o)],
        b.n("upperarm_r"): [((-35, 0, 20), o), ((-15, 0, 10), o), ((-30, 0, 15), o), ((-15, 0, 10), o), ((-35, 0, 20), o)],
        b.n("forearm_l"): [((-75, 0, 0), o), ((-95, 0, 0), o), ((-75, 0, 0), o), ((-95, 0, 0), o), ((-75, 0, 0), o)],
        b.n("forearm_r"): [((-95, 0, 0), o), ((-75, 0, 0), o), ((-95, 0, 0), o), ((-75, 0, 0), o), ((-95, 0, 0), o)],
        b.n("thigh_l"): [((-6, 0, -6), o), ((-14, 0, 0), o), ((-6, 0, 4), o), ((-14, 0, 0), o), ((-6, 0, -6), o)],
        b.n("thigh_r"): [((-6, 0, -4), o), ((-14, 0, 0), o), ((-6, 0, 6), o), ((-14, 0, 0), o), ((-6, 0, -4), o)],
        b.n("shin_l"): [((10, 0, 0), o), ((24, 0, 0), o), ((10, 0, 0), o), ((24, 0, 0), o), ((10, 0, 0), o)],
        b.n("shin_r"): [((10, 0, 0), o), ((24, 0, 0), o), ((10, 0, 0), o), ((24, 0, 0), o), ((10, 0, 0), o)],
    }, t))
    # Point: right hand up to the mirror ball for two beats, then down across the body; left hand on the hip.
    t = (0, BEAT * 0.25, BEAT * 1.75, BEAT * 2.25, BEAT * 3.75, BEAT * 4)
    upr, dnr = ((-155, 0, 30), o), ((-35, 0, -35), o)
    c.animate("Point", BEAT * 4, held({
        b.n("upperarm_r"): [dnr, upr, upr, dnr, dnr, dnr],
        b.n("forearm_r"): [((-10, 0, 0), o)] * 6,
        b.n("upperarm_l"): [((10, 0, -40), o)] * 6,
        b.n("forearm_l"): [((-100, 0, 0), o)] * 6,
        b.n("hips"): [(o, (0.05, -0.05, 0)), (o, (-0.06, 0, 0)), (o, (-0.06, -0.05, 0)), (o, (0.06, 0, 0)),
                       (o, (0.06, -0.05, 0)), (o, (0.05, -0.05, 0))],
        b.n("chest"): [((0, 15, -6), o), ((0, -12, 8), o), ((0, -12, 8), o), ((0, 15, -6), o), ((0, 15, -6), o), ((0, 15, -6), o)],
        b.n("head"): [((10, -10, 0), o), ((-15, 10, 0), o), ((-15, 10, 0), o), ((10, -10, 0), o), ((10, -10, 0), o), ((10, -10, 0), o)],
        b.n("thigh_l"): [((-12, 0, 0), o)] * 6,
        b.n("shin_l"): [((20, 0, 0), o)] * 6,
    }, t))
    # Play: hands on the controls, the right hand jiggling the stick, head bobbing.
    t = (0, BEAT / 2, BEAT, BEAT * 1.5, BEAT * 2)
    c.animate("Play", BEAT * 2, held({
        b.n("chest"): [((14, 0, 0), o), ((10, 0, 0), o), ((14, 0, 0), o), ((10, 0, 0), o), ((14, 0, 0), o)],
        b.n("head"): [((10, 0, 0), o), ((2, 0, 0), o), ((10, 0, 0), o), ((2, 0, 0), o), ((10, 0, 0), o)],
        b.n("upperarm_l"): [((-50, 0, 10), o)] * 5,
        b.n("upperarm_r"): [((-50, 0, -10), o), ((-58, 0, -4), o), ((-50, 0, -14), o), ((-58, 0, -6), o), ((-50, 0, -10), o)],
        b.n("forearm_l"): [((-45, 0, 0), o), ((-52, 0, 0), o), ((-45, 0, 0), o), ((-52, 0, 0), o), ((-45, 0, 0), o)],
        b.n("forearm_r"): [((-45, 0, 0), o), ((-38, 0, 0), o), ((-45, 0, 0), o), ((-38, 0, 0), o), ((-45, 0, 0), o)],
        b.n("hips"): [(o, (0, -0.03, 0)), (o, o), (o, (0, -0.03, 0)), (o, o), (o, (0, -0.03, 0))],
    }, t))


# Clubbers wear one top colour on both sides and dark eyes from the hair material: every material is a draw call
# (two with the outline), and twenty-odd of them dance at once.
CLUBBER = dict(torso=("AttireLeft", "AttireLeft"), sleeves=("AttireLeft", "AttireLeft"), eyes="Hair")


def dancer_a():
    """Clubber with a big afro and hoop earrings. The top takes a party colour from the game."""
    c = Character("DancerA")
    c.bone("root", (0, 0, 0))
    b = human(c, s=0.98, g=0.9, skin="SkinDark", legs="Track", feet="Sneaker", **CLUBBER)
    r = b.head_r
    c.part("sphere", "head", "Hair", (0, 0.1, b.head_z + 0.08), (r * 1.6, r * 1.35, r * 1.4), segments=10, rings=6)
    for ex in (-1, 1):
        c.part("torus", "head", "Trim", (ex * r * 0.98, 0, b.head_z - r * 0.55), (0.05, 0.05, 0.12), segments=8,
               rotation=(0, 90, 0))
    c.build()
    dance(c, b)
    return c, "Arms", 0.3


def dancer_b():
    """Clubber in an open-collar shirt with a gold chain and slicked hair."""
    c = Character("DancerB")
    c.bone("root", (0, 0, 0))
    b = human(c, s=1.05, g=1.05, skin="Skin", legs="Jeans", feet="Boots", **CLUBBER)
    hair_cap(c, b, top=0.02, back=0.03)
    c.part("box", "chest", "Shirt", (0, -0.108, 1.36 * b.s), (0.1, 0.02, 0.12))  # The open collar.
    c.part("torus", "chest", "Trim", (0, -0.02, 1.43 * b.s), (0.11, 0.11, 0.2), segments=10, rotation=(18, 0, 0))
    c.build()
    dance(c, b)
    return c, "Point", 0.3


def dancer_c():
    """Clubber in a backwards cap, track pants and white sneakers."""
    c = Character("DancerC")
    c.bone("root", (0, 0, 0))
    b = human(c, s=0.94, g=0.95, skin="SkinTan", legs="Track", feet="Sneaker", **CLUBBER)
    hair_cap(c, b, top=0.03)
    c.part("box", "head", "Sneaker", (0, 0.1, b.head_z + 0.06), (0.11, 0.08, 0.025))
    c.build()
    dance(c, b)
    return c, "Bounce", 0.25


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    preview = argv[argv.index("--preview") + 1] if "--preview" in argv else None
    # "--only dancer" rebuilds just the builders whose names contain the word, leaving the other GLBs untouched.
    only = argv[argv.index("--only") + 1] if "--only" in argv else ""
    for build in (hero, gremlin, dasher, brute, splitter, ghost, warden, dancer_a, dancer_b, dancer_c):
        if only not in build.__name__:
            continue
        reset()
        character, action, at = build()
        character.export()
        if preview:
            character.preview(preview, action, at)


main()
