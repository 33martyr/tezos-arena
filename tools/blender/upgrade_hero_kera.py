"""
TEZOS ARENA — Blender 5.3 Original Hero Customization & Full 23-Bone Animation Pipeline (v3)
- Guaranteed upright orientation (feet Z=0, ear tips Z=1.84m, face +Y -> Unity +Z, +X=Right hand w/ Omni-Wrench, -X=Left w/ Asym Pauldron)
- Full 23-bone articulated skeleton:
    Root, Hips, Spine, Chest, Neck, Head, Ear_L, Ear_R,
    Shoulder_L, UpperArm_L, Forearm_L, Hand_L,
    Shoulder_R, UpperArm_R, Forearm_R, Hand_R,
    Thigh_L, Shin_L, Foot_L, Thigh_R, Shin_R, Foot_R,
    Tail_1, Tail_2, Tail_3  (25 bones total with Root!)
- 13 authored console-grade keyframed Actions exported directly into TezosHero_FoxMechanic.fbx:
    Hero_Idle, Hero_Walk, Hero_Run, Hero_JumpUp, Hero_Fall, Hero_DoubleJump, Hero_DodgeRoll,
    Hero_MeleeSlash1, Hero_MeleeSlash2, Hero_MeleeSlash3, Hero_AimShoot, Hero_NovaCast, Hero_Victory
"""
import bpy
import bmesh
import math
import mathutils
import os

RAW_GLB = r"C:\Users\007\Desktop\tezos\art\hero\kera_base\raw\Kera_the_Archer_Desert_Fox_Animated.glb"
MASTER_BLEND = r"C:\Users\007\Desktop\tezos\art\hero\TezosHero_FoxMechanic.blend"
UNITY_HERO_DIR = r"C:\Users\007\Desktop\tezos\unity\Assets\_Project\Art\Models\Hero"
UNITY_FBX = os.path.join(UNITY_HERO_DIR, "TezosHero_FoxMechanic.fbx")
PREVIEW_DIR = r"C:\Users\007\.gemini\antigravity\brain\5d6ff29f-abeb-4b6c-9a81-554a25dc7904\scratch\hero_anim_v3"

os.makedirs(UNITY_HERO_DIR, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.gltf(filepath=RAW_GLB)

# 1. Keep ONLY Mat_Cuerpo (body+legs+tail) and Mat_Cabeza (head+ears+arms)
head_obj = None
body_obj = None
for obj in list(bpy.context.scene.objects):
    if obj.type == 'MESH':
        mats = [m.name for m in obj.data.materials]
        if 'Mat_Cabeza' in mats:
            head_obj = obj
        elif 'Mat_Cuerpo' in mats:
            body_obj = obj

if head_obj is None or body_obj is None:
    raise RuntimeError("Missing Mat_Cabeza or Mat_Cuerpo in Kera GLB")

for obj in (body_obj, head_obj):
    mw = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = mathutils.Matrix.Identity(4)
    obj.data.transform(mw)

for obj in list(bpy.context.scene.objects):
    if obj not in (body_obj, head_obj):
        bpy.data.objects.remove(obj, do_unlink=True)

def z_mean(obj):
    return sum(v.co.z for v in obj.data.vertices) / max(len(obj.data.vertices), 1)

if z_mean(head_obj) < z_mean(body_obj):
    rot_flip = mathutils.Matrix.Rotation(math.pi, 4, 'Y')
    body_obj.data.transform(rot_flip)
    head_obj.data.transform(rot_flip)

# Orient TAIL to -Y (back) and FACE to +Y (forward) -> +X is Hero RIGHT, -X is Hero LEFT!
b_min_y = min(v.co.y for v in body_obj.data.vertices)
b_max_y = max(v.co.y for v in body_obj.data.vertices)
if abs(b_max_y) > abs(b_min_y):
    rot_z = mathutils.Matrix.Rotation(math.pi, 4, 'Z')
    body_obj.data.transform(rot_z)
    head_obj.data.transform(rot_z)

# 2. Remove long ponytail island behind head
h_min_z = min(v.co.z for v in head_obj.data.vertices)
bm = bmesh.new()
bm.from_mesh(head_obj.data)
vis = set()
to_del = []
for v in bm.verts:
    if v.index in vis: continue
    st = [v]; comp = []; vis.add(v.index)
    while st:
        cur = st.pop(); comp.append(cur)
        for e in cur.link_edges:
            nb = e.other_vert(cur)
            if nb.index not in vis:
                vis.add(nb.index); st.append(nb)
    ys = [c.co.y for c in comp]
    zs = [c.co.z for c in comp]
    if min(ys) < -0.22 and max(zs) > h_min_z + 0.25:
        to_del.extend(comp)
if to_del:
    bmesh.ops.delete(bm, geom=list(set(to_del)), context='VERTS')
bm.to_mesh(head_obj.data)
bm.free()

# 3. Normalize upright scale (total height = 1.84m, feet grounded at Z=0, centered X=0, ankle Y=0)
all_pts = [v.co for o in (body_obj, head_obj) for v in o.data.vertices]
min_z = min(p.z for p in all_pts); max_z = max(p.z for p in all_pts)
min_x = min(p.x for p in all_pts); max_x = max(p.x for p in all_pts)
foot_ys = [p.y for p in all_pts if p.z < min_z + 0.22]
cx = (min_x + max_x) * 0.5
cy = sum(foot_ys) / max(len(foot_ys), 1)
scale_h = 1.84 / max(max_z - min_z, 0.01)

T = mathutils.Matrix.Scale(scale_h, 4) @ mathutils.Matrix.Translation((-cx, -cy, -min_z))
body_obj.data.transform(T)
head_obj.data.transform(T)

# Measure exact T-pose arm, leg & tail landmarks BEFORE posing!
arm_pts = [v.co for v in head_obj.data.vertices if abs(v.co.x) > 0.30]
arm_z = sum(p.z for p in arm_pts) / max(len(arm_pts), 1) if arm_pts else 1.08
arm_y = sum(p.y for p in arm_pts) / max(len(arm_pts), 1) if arm_pts else 0.0
hand_max_x = max(abs(p.x) for p in arm_pts) if arm_pts else 0.72

def avg_abs_x(obj, z0, z1, fallback):
    sl = [abs(v.co.x) for v in obj.data.vertices if z0 <= v.co.z <= z1 and v.co.y > -0.20 and abs(v.co.x) > 0.03]
    return sum(sl) / len(sl) if sl else fallback

hip_x   = avg_abs_x(body_obj, 0.56, 0.68, 0.13)
knee_x  = avg_abs_x(body_obj, 0.32, 0.42, 0.18)
ankle_x = avg_abs_x(body_obj, 0.08, 0.16, 0.24)
tail_pts = [v.co for v in body_obj.data.vertices if v.co.y < -0.22]
tail_y_min = min(p.y for p in tail_pts) if tail_pts else -0.70
tail_z_avg = sum(p.z for p in tail_pts) / max(len(tail_pts), 1) if tail_pts else 0.65
print(f"LANDMARKS: arm_z={arm_z:.3f} hand_max_x={hand_max_x:.3f} | hip_x={hip_x:.3f} knee_x={knee_x:.3f} ankle_x={ankle_x:.3f} | tail_y_min={tail_y_min:.3f}")

# 4. Sculpt distinctive SPLIT-TIP EAR NOTCHES on both large ears!
bm = bmesh.new()
bm.from_mesh(head_obj.data)
ear_top_z = max(v.co.z for v in bm.verts)
for v in bm.verts:
    if v.co.z > ear_top_z - 0.34 and abs(v.co.x) > 0.06:
        t = (v.co.z - (ear_top_z - 0.34)) / 0.34
        v.co.x *= (1.0 + 0.14 * t)
        v.co.z += 0.04 * t
        if 0.45 < t < 0.78 and abs(v.co.x) > 0.13:
            notch = 1.0 - abs(t - 0.61) / 0.17
            v.co.x *= (1.0 - 0.28 * max(0.0, notch))
bm.to_mesh(head_obj.data)
bm.free()

# 5. Create Rich Stylized TEZOS ARENA Materials
def make_mat(name, base_col, roughness=0.55, metallic=0.0, emit_col=None, emit_strength=0.0):
    mat = bpy.data.materials.new(name)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_col, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emit_col is not None and emit_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = (*emit_col, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    return mat

MAT_FUR_COPPER   = make_mat("Mat_HeroFurCopper",   (0.84, 0.40, 0.13), roughness=0.68)
MAT_FUR_SAND     = make_mat("Mat_HeroFurSand",     (0.60, 0.28, 0.10), roughness=0.72)
MAT_FUR_CREAM    = make_mat("Mat_HeroFurCream",    (0.95, 0.88, 0.74), roughness=0.68)
MAT_EYE_AMBER    = make_mat("Mat_HeroEyeAmber",    (1.00, 0.70, 0.10), roughness=0.12, emit_col=(1.0, 0.68, 0.10), emit_strength=1.6)
MAT_DARK_ACCENT  = make_mat("Mat_HeroDarkAccent",  (0.11, 0.08, 0.08), roughness=0.42)
MAT_SUIT_DARK    = make_mat("Mat_HeroSuitDark",    (0.14, 0.12, 0.24), roughness=0.45, metallic=0.28)
MAT_ARMOR_PURPLE = make_mat("Mat_HeroArmorPurple", (0.38, 0.16, 0.66), roughness=0.30, metallic=0.52)
MAT_TRIM_CYAN    = make_mat("Mat_GlowCyan",        (0.10, 0.92, 1.00), roughness=0.18, metallic=0.15, emit_col=(0.12, 0.94, 1.0), emit_strength=2.6)
MAT_GLOW_PURPLE  = make_mat("Mat_GlowPurple",      (0.68, 0.28, 1.00), roughness=0.18, metallic=0.10, emit_col=(0.72, 0.26, 1.0), emit_strength=2.4)
MAT_WRENCH_METAL = make_mat("Mat_HeroWrenchMetal", (0.76, 0.81, 0.88), roughness=0.24, metallic=0.84)

ALL_MATS = [
    MAT_FUR_COPPER, MAT_FUR_SAND, MAT_FUR_CREAM, MAT_EYE_AMBER,
    MAT_DARK_ACCENT, MAT_SUIT_DARK, MAT_ARMOR_PURPLE, MAT_TRIM_CYAN,
    MAT_GLOW_PURPLE, MAT_WRENCH_METAL
]

# 6. Join body + head, decimate cleanly (~13k tris), assign vibrant stylized materials
bpy.ops.object.select_all(action='DESELECT')
body_obj.select_set(True); head_obj.select_set(True)
bpy.context.view_layer.objects.active = body_obj
bpy.ops.object.join()
hero_mesh_obj = bpy.context.view_layer.objects.active
hero_mesh_obj.name = "TezosHero_BodyMesh"

dec = hero_mesh_obj.modifiers.new("WebGLDecimate", type='DECIMATE')
dec.ratio = 0.56
bpy.ops.object.modifier_apply(modifier=dec.name)

hero_mesh_obj.data.materials.clear()
for m in ALL_MATS:
    hero_mesh_obj.data.materials.append(m)

bm = bmesh.new()
bm.from_mesh(hero_mesh_obj.data)
bm.faces.ensure_lookup_table()
vis_f = set()
for f in bm.faces:
    if f.index in vis_f: continue
    st = [f]; comp = []; vis_f.add(f.index)
    while st:
        cur = st.pop(); comp.append(cur)
        for e in cur.edges:
            for nf in e.link_faces:
                if nf.index not in vis_f:
                    vis_f.add(nf.index); st.append(nf)
    pts = [v.co for cf in comp for v in cf.verts]
    xs = [p.x for p in pts]; ys = [p.y for p in pts]; zs = [p.z for p in pts]
    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    min_z, max_z = min(zs), max(zs)
    cx_i = (min_x + max_x) * 0.5
    cz_i = (min_z + max_z) * 0.5

    if 1.26 < cz_i < 1.54 and min_y > 0.05 and len(comp) < 400 and (max_z - min_z) < 0.14:
        mat_idx = 4 if (abs(cx_i) < 0.035 and cz_i < 1.40) else 3
        for cf in comp: cf.material_index = mat_idx
    elif cz_i > 1.50 and len(comp) < 450 and (max_x - min_x) < 0.24:
        for cf in comp: cf.material_index = 2
    elif max_z < 0.30:
        for cf in comp:
            cf.material_index = 7 if cf.calc_center_median().z > 0.19 else 6
    elif abs(cx_i) > 0.42:
        for cf in comp:
            cf.material_index = 7 if abs(cf.calc_center_median().x) < 0.50 else 6
    elif min_y < -0.22 and cz_i < 1.05:
        for cf in comp:
            py = cf.calc_center_median().y
            if py < tail_y_min + 0.16:
                cf.material_index = 2
            else:
                cf.material_index = 0 if (int(abs(py) * 11.0) % 2 == 0) else 1
    elif max_z > 1.54:
        for cf in comp:
            c = cf.calc_center_median()
            if c.z < 1.42 and c.y > 0.04 and abs(c.x) < 0.16:
                cf.material_index = 2
            elif c.z > 1.72:
                cf.material_index = 1
            elif 1.46 < c.z < 1.53 and c.y > 0.10 and 0.025 < abs(c.x) < 0.11:
                cf.material_index = 4
            else:
                cf.material_index = 0
    else:
        for cf in comp:
            c = cf.calc_center_median()
            if 0.64 < c.z < 1.24 and abs(c.x) < 0.24:
                if c.y > 0.08 and abs(c.x) < 0.075 and c.z > 0.90:
                    cf.material_index = 2
                elif 0.70 < c.z < 0.84:
                    cf.material_index = 6
                else:
                    cf.material_index = 5
            elif c.z <= 0.64 and c.y > 0.01 and abs(c.x) < 0.15:
                cf.material_index = 2
            else:
                cf.material_index = 0

bm.to_mesh(hero_mesh_obj.data)
bm.free()
for p in hero_mesh_obj.data.polygons: p.use_smooth = True

# 7. Model Custom TEZOS ARENA Sci-Fi Mechanic Gear (+X = RIGHT hand w/ Omni-Wrench, -X = LEFT shoulder w/ Pauldron!)
gear_parts = []

def add_gear_box(name, loc, scale, rot_deg, mat, bone_name, bevel=0.015):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0,0,0))
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M)
    if bevel > 0:
        mod = o.modifiers.new("Bevel", type='BEVEL'); mod.width = bevel; mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.append(mat)
    gear_parts.append((o, bone_name))
    return o

def add_gear_cyl(name, loc, radius, depth, rot_deg, mat, bone_name, segs=16):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segs, radius=radius, depth=depth, location=(0,0,0))
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4()
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M)
    o.data.materials.append(mat)
    gear_parts.append((o, bone_name))
    return o

def add_gear_sphere(name, loc, scale, rot_deg, mat, bone_name):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.5, location=(0,0,0))
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M)
    for p in o.data.polygons: p.use_smooth = True
    o.data.materials.append(mat)
    gear_parts.append((o, bone_name))
    return o

# Left shoulder (-X) asymmetrical purple/cyan mechanic pauldron
add_gear_sphere("Gear_AsymPauldron",     (-0.19, arm_y, arm_z + 0.08), (0.24, 0.24, 0.20), (0, 18, 0), MAT_ARMOR_PURPLE, "Shoulder_L")
add_gear_box("Gear_PauldronCyanTrim",    (-0.27, arm_y + 0.02, arm_z + 0.10), (0.05, 0.18, 0.07), (0, 18, 0), MAT_TRIM_CYAN, "Shoulder_L", bevel=0.008)

# Diagonal chest mechanic harness + utility belt with glowing cyan buckle
add_gear_box("Gear_DiagHarness",         (0.0, 0.105, 0.98), (0.31, 0.028, 0.055), (0, -34, 0), MAT_ARMOR_PURPLE, "Chest", bevel=0.006)
add_gear_box("Gear_BeltPlate",           (0.0, 0.00, 0.76), (0.32, 0.23, 0.09), (0, 0, 0), MAT_ARMOR_PURPLE, "Hips", bevel=0.012)
add_gear_box("Gear_BeltBuckleCyan",      (0.0, 0.125, 0.76), (0.11, 0.035, 0.065), (0, 0, 0), MAT_TRIM_CYAN, "Hips", bevel=0.006)

# Compact Mechanical Backpack on upper back (-Y -> Chest bone!)
add_gear_box("Gear_BackpackShell",       (0.0, -0.18, 1.02), (0.30, 0.17, 0.36), (0, 0, 0), MAT_ARMOR_PURPLE, "Chest", bevel=0.025)
add_gear_box("Gear_BackpackFrame",       (0.0, -0.20, 1.02), (0.34, 0.10, 0.26), (0, 0, 0), MAT_SUIT_DARK, "Chest", bevel=0.018)
add_gear_cyl("Gear_BackpackCore",        (0.0, -0.275, 1.06), 0.075, 0.045, (90, 0, 0), MAT_GLOW_PURPLE, "Chest")
add_gear_cyl("Gear_ThrusterNozzleL",     (-0.085, -0.19, 0.82), 0.048, 0.10, (12, 0, 0), MAT_WRENCH_METAL, "Chest")
add_gear_cyl("Gear_ThrusterNozzleR",     (0.085, -0.19, 0.82), 0.048, 0.10, (12, 0, 0), MAT_WRENCH_METAL, "Chest")
add_gear_cyl("Gear_ThrusterGlowL",       (-0.085, -0.20, 0.765), 0.038, 0.045, (12, 0, 0), MAT_TRIM_CYAN, "Chest")
add_gear_cyl("Gear_ThrusterGlowR",       (0.085, -0.20, 0.765), 0.038, 0.045, (12, 0, 0), MAT_TRIM_CYAN, "Chest")

# Mechanical Tail Cuff on striped tail (-Y -> Tail_2!)
add_gear_cyl("Gear_TailMechCuff",        (0.0, -0.40, tail_z_avg), 0.085, 0.08, (64, 0, 0), MAT_WRENCH_METAL, "Tail_2")
add_gear_cyl("Gear_TailCuffGlow",        (0.0, -0.41, tail_z_avg), 0.092, 0.026, (64, 0, 0), MAT_TRIM_CYAN, "Tail_2")

# Back-skull seal + sleek hair tuft + crisp dark pupils + eye catchlights
add_gear_sphere("Head_BackSkullSeal",    (0.0, -0.03, 1.44), (0.31, 0.30, 0.30), (0, 0, 0), MAT_FUR_COPPER, "Head")
add_gear_sphere("Head_BackHairTuft",     (0.0, -0.14, 1.46), (0.19, 0.16, 0.22), (18, 0, 0), MAT_FUR_SAND, "Head")
add_gear_sphere("Head_PupilLeft",        (-0.068, 0.146, 1.458), (0.042, 0.026, 0.052), (0, 0, 0), MAT_DARK_ACCENT, "Head")
add_gear_sphere("Head_PupilRight",       (0.068, 0.146, 1.458), (0.042, 0.026, 0.052), (0, 0, 0), MAT_DARK_ACCENT, "Head")
add_gear_sphere("Head_EyeShineLeft",     (-0.058, 0.158, 1.472), (0.015, 0.012, 0.015), (0, 0, 0), MAT_FUR_CREAM, "Head")
add_gear_sphere("Head_EyeShineRight",    (0.078, 0.158, 1.472), (0.015, 0.012, 0.015), (0, 0, 0), MAT_FUR_CREAM, "Head")

# Cyan Ear Tech Cuff on Right Ear (+X -> Ear_R!)
add_gear_cyl("Gear_EarCuffRing",         (0.17, 0.01, 1.67), 0.038, 0.024, (0, -72, 0), MAT_TRIM_CYAN, "Ear_R")

# Oversized Modular Mechanical Omni-Wrench held in RIGHT Hand (+X -> Hand_R!)
hx = (hand_max_x - 0.06)
add_gear_cyl("Wrench_Shaft",             (hx, arm_y + 0.24, arm_z), 0.030, 0.78, (90, 0, 0), MAT_WRENCH_METAL, "Hand_R")
add_gear_cyl("Wrench_Grip",              (hx, arm_y - 0.05, arm_z), 0.042, 0.22, (90, 0, 0), MAT_ARMOR_PURPLE, "Hand_R")
add_gear_box("Wrench_HeadBase",          (hx, arm_y + 0.63, arm_z), (0.26, 0.13, 0.085), (0, 0, 0), MAT_WRENCH_METAL, "Hand_R", bevel=0.014)
add_gear_box("Wrench_ProngLeft",         (hx - 0.10, arm_y + 0.77, arm_z), (0.07, 0.22, 0.08), (0, 0, 14), MAT_WRENCH_METAL, "Hand_R", bevel=0.010)
add_gear_box("Wrench_ProngRight",        (hx + 0.10, arm_y + 0.77, arm_z), (0.07, 0.22, 0.08), (0, 0, -14), MAT_WRENCH_METAL, "Hand_R", bevel=0.010)
add_gear_box("Wrench_PlasmaCore",        (hx, arm_y + 0.72, arm_z), (0.13, 0.055, 0.055), (0, 0, 0), MAT_TRIM_CYAN, "Hand_R", bevel=0.008)

# 8. Build FULL 25-Bone Articulated Armature (Elbows, Knees, Ankles, Ears, 3-Seg Tail, Neck, Chest!)
arm_data = bpy.data.armatures.new("TezosHero_Armature")
arm_obj = bpy.data.objects.new("TezosHero_Armature", arm_data)
bpy.context.scene.collection.objects.link(arm_obj)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='EDIT')

def add_bone(name, head, tail, parent=None):
    b = arm_data.edit_bones.new(name)
    b.head = mathutils.Vector(head)
    b.tail = mathutils.Vector(tail)
    if parent: b.parent = parent
    return b

elbow_x = 0.17 + (hand_max_x - 0.17) * 0.45
wrist_x = hand_max_x - 0.12

b_root  = add_bone("Root",       (0.0, 0.0, 0.00), (0.0, 0.0, 0.25))
b_hips  = add_bone("Hips",       (0.0, 0.0, 0.70), (0.0, 0.0, 0.84), b_root)
b_spine = add_bone("Spine",      (0.0, 0.0, 0.84), (0.0, 0.0, 0.98), b_hips)
b_chest = add_bone("Chest",      (0.0, 0.0, 0.98), (0.0, 0.0, 1.24), b_spine)
b_neck  = add_bone("Neck",       (0.0, 0.0, 1.24), (0.0, 0.0, 1.32), b_chest)
b_head  = add_bone("Head",       (0.0, 0.0, 1.32), (0.0, 0.0, 1.56), b_neck)
b_ear_l = add_bone("Ear_L",      (-0.08, 0.00, 1.54), (-0.18, -0.02, 1.88), b_head)
b_ear_r = add_bone("Ear_R",      ( 0.08, 0.00, 1.54), ( 0.18, -0.02, 1.88), b_head)

b_sh_l  = add_bone("Shoulder_L", (-0.07, arm_y, arm_z), (-0.17, arm_y, arm_z), b_chest)
b_ua_l  = add_bone("UpperArm_L", (-0.17, arm_y, arm_z), (-elbow_x, arm_y, arm_z), b_sh_l)
b_fa_l  = add_bone("Forearm_L",  (-elbow_x, arm_y, arm_z), (-wrist_x, arm_y, arm_z), b_ua_l)
b_ha_l  = add_bone("Hand_L",     (-wrist_x, arm_y, arm_z), (-hand_max_x, arm_y, arm_z), b_fa_l)

b_sh_r  = add_bone("Shoulder_R", ( 0.07, arm_y, arm_z), ( 0.17, arm_y, arm_z), b_chest)
b_ua_r  = add_bone("UpperArm_R", ( 0.17, arm_y, arm_z), ( elbow_x, arm_y, arm_z), b_sh_r)
b_fa_r  = add_bone("Forearm_R",  ( elbow_x, arm_y, arm_z), ( wrist_x, arm_y, arm_z), b_ua_r)
b_ha_r  = add_bone("Hand_R",     ( wrist_x, arm_y, arm_z), ( hand_max_x, arm_y, arm_z), b_fa_r)

b_th_l  = add_bone("Thigh_L",    (-hip_x, 0.0, 0.68), (-knee_x, 0.01, 0.37), b_hips)
b_sn_l  = add_bone("Shin_L",     (-knee_x, 0.01, 0.37), (-ankle_x, -0.01, 0.11), b_th_l)
b_ft_l  = add_bone("Foot_L",     (-ankle_x, -0.01, 0.11), (-ankle_x, 0.13, 0.03), b_sn_l)

b_th_r  = add_bone("Thigh_R",    ( hip_x, 0.0, 0.68), ( knee_x, 0.01, 0.37), b_hips)
b_sn_r  = add_bone("Shin_R",     ( knee_x, 0.01, 0.37), ( ankle_x, -0.01, 0.11), b_th_r)
b_ft_r  = add_bone("Foot_R",     ( ankle_x, -0.01, 0.11), ( ankle_x, 0.13, 0.03), b_sn_r)

b_t1    = add_bone("Tail_1",     (0.0, -0.10, 0.74), (0.0, -0.32, 0.70), b_hips)
b_t2    = add_bone("Tail_2",     (0.0, -0.32, 0.70), (0.0, -0.52, 0.62), b_t1)
b_t3    = add_bone("Tail_3",     (0.0, -0.52, 0.62), (0.0, tail_y_min, 0.56), b_t2)

bpy.ops.object.mode_set(mode='OBJECT')

ALL_BONES = [b.name for b in arm_data.bones]
for bn in ALL_BONES:
    hero_mesh_obj.vertex_groups.new(name=bn)

def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / max(e1 - e0, 1e-5)))
    return t * t * (3.0 - 2.0 * t)

# Smooth, glitch-free multi-joint anatomical weights + pure-Python topological Laplacian smoothing!
n_verts = len(hero_mesh_obj.data.vertices)
vert_weights = [{} for _ in range(n_verts)]
for v in hero_mesh_obj.data.vertices:
    p = v.co
    w = {}
    # 1. Tail ONLY (strictly behind hips and centered |X| < 0.17 so thighs NEVER attach to tail!)
    if p.y < -0.22 and 0.45 < p.z < 0.96 and abs(p.x) < 0.17:
        if p.y > -0.37:
            t = smoothstep(-0.22, -0.37, p.y)
            w["Tail_1"] = 1.0 - t * 0.45
            w["Tail_2"] = t * 0.45
        elif p.y > -0.54:
            t = smoothstep(-0.35, -0.54, p.y)
            w["Tail_2"] = 1.0 - t
            w["Tail_3"] = t
        else:
            w["Tail_3"] = 1.0
    # 2. Ears (above skull top Z > 1.54)
    elif p.z > 1.54:
        te = smoothstep(1.53, 1.63, p.z)
        eb = "Ear_R" if p.x >= 0.0 else "Ear_L"
        w[eb] = te
        if te < 0.99: w["Head"] = 1.0 - te
    # 3. Head & Neck
    elif p.z > 1.23:
        if p.z < 1.34:
            tn = smoothstep(1.23, 1.34, p.z)
            w["Head"] = tn * 0.65
            w["Neck"] = 0.35 + (1.0 - tn) * 0.35
            w["Chest"] = max(0.0, (1.0 - tn) * 0.30)
        else:
            w["Head"] = 1.0
    # 4. Arms (Shoulder -> UpperArm -> Forearm -> Hand along |X| in T-pose)
    elif p.z > 0.93 and abs(p.x) > 0.145:
        side = "R" if p.x > 0.0 else "L"
        ax = abs(p.x)
        if ax < 0.22:
            t = smoothstep(0.145, 0.22, ax)
            w[f"UpperArm_{side}"] = t * 0.70
            w[f"Shoulder_{side}"] = 0.30 + (1.0 - t) * 0.35
            w["Chest"] = (1.0 - t) * 0.35
        elif ax < elbow_x + 0.07:
            t = smoothstep(elbow_x - 0.07, elbow_x + 0.07, ax)
            w[f"UpperArm_{side}"] = 1.0 - t
            w[f"Forearm_{side}"] = t
        elif ax < wrist_x + 0.05:
            t = smoothstep(wrist_x - 0.05, wrist_x + 0.05, ax)
            w[f"Forearm_{side}"] = 1.0 - t
            w[f"Hand_{side}"] = t
        else:
            w[f"Hand_{side}"] = 1.0
    # 5. Legs (Hips -> Thigh -> Shin -> Foot with generous smooth knee/ankle overlap!)
    elif p.z < 0.72:
        side = "R" if p.x >= 0.0 else "L"
        if p.z > 0.54:
            t = smoothstep(0.72, 0.54, p.z)
            w[f"Thigh_{side}"] = t
            w["Hips"] = 1.0 - t
        elif p.z > 0.25:
            t = smoothstep(0.48, 0.25, p.z)
            w[f"Thigh_{side}"] = 1.0 - t
            w[f"Shin_{side}"] = t
        elif p.z > 0.06:
            t = smoothstep(0.20, 0.06, p.z)
            w[f"Shin_{side}"] = 1.0 - t
            w[f"Foot_{side}"] = t
        else:
            w[f"Foot_{side}"] = 1.0
    # 6. Torso (Hips -> Spine -> Chest)
    else:
        if p.z < 0.89:
            t = smoothstep(0.73, 0.89, p.z)
            w["Spine"] = t
            w["Hips"] = 1.0 - t
        elif p.z < 1.05:
            t = smoothstep(0.89, 1.05, p.z)
            w["Chest"] = t
            w["Spine"] = 1.0 - t
        else:
            w["Chest"] = 1.0
    vert_weights[v.index] = w

# Pure-Python topological Laplacian smoothing (6 passes) so knees, elbows & hips bend like butter!
adj = [[] for _ in range(n_verts)]
for e in hero_mesh_obj.data.edges:
    a, b = e.vertices[0], e.vertices[1]
    adj[a].append(b); adj[b].append(a)

for _ in range(6):
    nxt = [None] * n_verts
    for i in range(n_verts):
        nbs = adj[i]
        if not nbs:
            nxt[i] = vert_weights[i]
            continue
        acc = {}
        for k, val in vert_weights[i].items():
            acc[k] = val * 0.45
        share = 0.55 / len(nbs)
        for nb in nbs:
            for k, val in vert_weights[nb].items():
                acc[k] = acc.get(k, 0.0) + val * share
        nxt[i] = acc
    vert_weights = nxt

for i, w in enumerate(vert_weights):
    items = sorted(((k, val) for k, val in w.items() if val > 0.002), key=lambda kv: -kv[1])[:4]
    tot = sum(val for _, val in items) or 1.0
    for k, val in items:
        hero_mesh_obj.vertex_groups[k].add([i], val / tot, 'REPLACE')

hero_mesh_obj.parent = arm_obj
mod_h = hero_mesh_obj.modifiers.new("Armature", type='ARMATURE')
mod_h.object = arm_obj

gear_objs = []
for g_obj, bname in gear_parts:
    vg = g_obj.vertex_groups.new(name=bname)
    vg.add(list(range(len(g_obj.data.vertices))), 1.0, 'REPLACE')
    gear_objs.append(g_obj)

bpy.ops.object.select_all(action='DESELECT')
for g in gear_objs: g.select_set(True)
bpy.context.view_layer.objects.active = gear_objs[0]
bpy.ops.object.join()
gear_combined = bpy.context.view_layer.objects.active
gear_combined.name = "TezosHero_MechanicGear"
gear_combined.parent = arm_obj
mod_g = gear_combined.modifiers.new("Armature", type='ARMATURE')
mod_g.object = arm_obj

# 9. Helper: apply intuitive world/character-space Euler delta to any pose bone cleanly!
def apply_char_rot(pbone, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
    """
    Blender character space (+Y forward, +Z up, +X right):
      rx_deg (+): pitches -Z limbs FORWARD (+Y), +Z spine BACKWARD (-Y)
      ry_deg (+): rolls +Z right (+X), raises -X left arm UP / lowers +X right arm DOWN!
      rz_deg (+): yaws +Y LEFT (-X); rz_deg (-): yaws +Y RIGHT (+X)
    """
    B = pbone.bone.matrix_local.to_3x3()
    R_world = mathutils.Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), 'XYZ').to_matrix()
    R_local = B.inverted() @ R_world @ B
    pbone.rotation_mode = 'QUATERNION'
    pbone.rotation_quaternion = R_local.to_quaternion() @ pbone.rotation_quaternion

def set_char_pose(bname, rx=0.0, ry=0.0, rz=0.0, loc=None):
    pb = arm_obj.pose.bones[bname]
    pb.rotation_mode = 'QUATERNION'
    B = pb.bone.matrix_local.to_3x3()
    R_world = mathutils.Euler((math.radians(rx), math.radians(ry), math.radians(rz)), 'XYZ').to_matrix()
    pb.rotation_quaternion = (B.inverted() @ R_world @ B).to_quaternion()
    if loc is not None:
        pb.location = B.inverted() @ mathutils.Vector(loc)
    else:
        pb.location = (0.0, 0.0, 0.0)

def reset_pose():
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)

# Bake natural relaxed athletic Rest Pose (arms lowered from T-pose, elbows softly angled!)
bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='POSE')
reset_pose()
# +X is Right arm: ry > 0 rotates +X downward toward -Z! (-X Left arm: ry < 0 rotates -X downward toward -Z!)
apply_char_rot(arm_obj.pose.bones["UpperArm_R"], ry_deg=54.0, rz_deg=8.0)
apply_char_rot(arm_obj.pose.bones["Forearm_R"],  rx_deg=18.0, rz_deg=14.0)
apply_char_rot(arm_obj.pose.bones["UpperArm_L"], ry_deg=-54.0, rz_deg=-8.0)
apply_char_rot(arm_obj.pose.bones["Forearm_L"],  rx_deg=18.0, rz_deg=-14.0)
bpy.context.view_layer.update()

bpy.ops.object.mode_set(mode='OBJECT')
for mobj in (hero_mesh_obj, gear_combined):
    bpy.ops.object.select_all(action='DESELECT')
    mobj.select_set(True); bpy.context.view_layer.objects.active = mobj
    bpy.ops.object.modifier_apply(modifier="Armature")

bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True); bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')

for mobj in (hero_mesh_obj, gear_combined):
    m = mobj.modifiers.new("Armature", type='ARMATURE')
    m.object = arm_obj

# 10. AUTHOR ALL 13 CONSOLE-GRADE KEYFRAMED ACTIONS (30 FPS)!
bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True); bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='POSE')

def create_action(name, num_frames, eval_fn, sample_step=2):
    """Samples eval_fn(u in [0..1]) cleanly across frames 1..num_frames+1 with smooth Bezier interpolation."""
    act = bpy.data.actions.new(name=name)
    act.use_fake_user = True
    if not arm_obj.animation_data:
        arm_obj.animation_data_create()
    arm_obj.animation_data.action = act

    frames = list(range(1, num_frames + 1, sample_step))
    if frames[-1] != num_frames + 1:
        frames.append(num_frames + 1)

    for fr in frames:
        u = (fr - 1) / float(num_frames)
        reset_pose()
        eval_fn(u)
        bpy.context.scene.frame_set(fr)
        for pb in arm_obj.pose.bones:
            pb.keyframe_insert(data_path="rotation_quaternion", frame=fr)
            if pb.name in ("Root", "Hips"):
                pb.keyframe_insert(data_path="location", frame=fr)
    print(f"  Authored Action: {name:18s} ({num_frames} frames @ 30fps = {num_frames/30.0:.2f}s)")
    return act

TAU = math.tau

# --- 1. Hero_Idle (60f loop): Breathing, weight shift, alert head look, bouncy split-tip ears, fluid 3-seg tail! ---
def anim_idle(u):
    s1 = math.sin(u * TAU)
    s2 = math.sin(u * TAU * 2.0)
    c1 = math.cos(u * TAU)
    set_char_pose("Hips",       rx=-3.0, ry=s1*2.2, rz=s1*3.5, loc=(s1*0.015, 0.0, -0.025 + s2*0.014))
    set_char_pose("Spine",      rx=-4.0 + s2*2.2, rz=-s1*2.0)
    set_char_pose("Chest",      rx=-3.0 + s2*3.0, rz=-s1*2.5)
    set_char_pose("Head",       rx=4.0 - s2*2.0, rz=math.sin(u*TAU)*9.0, ry=c1*2.5)
    set_char_pose("Ear_L",      rx=-6.0 + math.sin(u*TAU*2.0 - 0.5)*7.0, ry=-4.0 + s1*4.0)
    set_char_pose("Ear_R",      rx=-6.0 + math.sin(u*TAU*2.0 - 0.9)*7.0, ry=4.0 - s1*4.0)
    # Athletic slight knee bend
    set_char_pose("Thigh_L",    rx=10.0, ry=-3.0); set_char_pose("Shin_L", rx=-16.0); set_char_pose("Foot_L", rx=6.0)
    set_char_pose("Thigh_R",    rx=8.0,  ry=3.0);  set_char_pose("Shin_R", rx=-14.0); set_char_pose("Foot_R", rx=6.0)
    # Relaxed ready arms (Right holds Omni-Wrench ready!)
    set_char_pose("UpperArm_L", rx=6.0 + s2*4.0, ry=-4.0)
    set_char_pose("Forearm_L",  rx=18.0 + s2*5.0, rz=-8.0)
    set_char_pose("UpperArm_R", rx=14.0 - s2*4.0, ry=5.0)
    set_char_pose("Forearm_R",  rx=24.0 + s2*5.0, rz=10.0)
    # Fluid 3-segment tail S-wave
    set_char_pose("Tail_1",     rx=5.0, rz=math.sin(u*TAU)*14.0)
    set_char_pose("Tail_2",     rx=6.0, rz=math.sin(u*TAU - 0.8)*18.0)
    set_char_pose("Tail_3",     rx=8.0, rz=math.sin(u*TAU - 1.6)*22.0)

# --- 2. Hero_Walk (30f loop): Confident rhythmic stride with crisp knee bend, arm swing & ear bob! ---
def anim_walk(u):
    p = u * TAU
    s = math.sin(p); c = math.cos(p)
    bob = abs(math.sin(p)) * 0.045 - 0.025
    set_char_pose("Hips",       rx=-6.0, ry=s*4.5, rz=-s*8.0, loc=(s*0.02, 0.0, bob))
    set_char_pose("Spine",      rx=-4.0, rz=s*6.0)
    set_char_pose("Chest",      rx=-4.0, rz=s*9.0)
    set_char_pose("Head",       rx=9.0, rz=-s*7.0)
    set_char_pose("Ear_L",      rx=-12.0 - abs(c)*8.0, ry=-4.0)
    set_char_pose("Ear_R",      rx=-12.0 - abs(c)*8.0, ry=4.0)
    # Legs with realistic swing + knee flexion during forward pass!
    l_th = s * 34.0
    l_kn = -max(0.0, -c) * 48.0 - 10.0
    r_th = -s * 34.0
    r_kn = -max(0.0, c) * 48.0 - 10.0
    set_char_pose("Thigh_L", rx=l_th); set_char_pose("Shin_L", rx=l_kn); set_char_pose("Foot_L", rx=-l_th*0.35 - l_kn*0.45)
    set_char_pose("Thigh_R", rx=r_th); set_char_pose("Shin_R", rx=r_kn); set_char_pose("Foot_R", rx=-r_th*0.35 - r_kn*0.45)
    # Opposite arm swing with elbow bend
    set_char_pose("UpperArm_L", rx=-s * 30.0); set_char_pose("Forearm_L", rx=22.0 + max(0.0, -s)*22.0)
    set_char_pose("UpperArm_R", rx= s * 26.0); set_char_pose("Forearm_R", rx=24.0 + max(0.0,  s)*18.0)
    set_char_pose("Tail_1", rx=8.0, rz=s*16.0)
    set_char_pose("Tail_2", rx=6.0, rz=math.sin(p - 0.7)*20.0)
    set_char_pose("Tail_3", rx=4.0, rz=math.sin(p - 1.4)*24.0)

# --- 3. Hero_Run (20f loop): Ratchet-style energetic heroic forward sprint! ---
def anim_run(u):
    p = u * TAU
    s = math.sin(p); c = math.cos(p)
    bob = abs(math.sin(p)) * 0.095 - 0.055
    set_char_pose("Hips",       rx=-15.0, ry=s*7.5, rz=-s*14.0, loc=(s*0.03, 0.03, bob))
    set_char_pose("Spine",      rx=-8.0, rz=s*10.0)
    set_char_pose("Chest",      rx=-8.0, rz=s*14.0)
    set_char_pose("Head",       rx=22.0, rz=-s*11.0)
    # Ears stream dynamically back in the slipstream!
    set_char_pose("Ear_L",      rx=-32.0 - abs(c)*12.0, ry=-10.0)
    set_char_pose("Ear_R",      rx=-32.0 - abs(c)*12.0, ry=10.0)
    # Big athletic knee drive & rear kickback!
    l_th = s * 56.0 + 6.0
    l_kn = -max(0.0, -c) * 82.0 - (14.0 + max(0.0, -s)*30.0)
    r_th = -s * 56.0 + 6.0
    r_kn = -max(0.0, c) * 82.0 - (14.0 + max(0.0,  s)*30.0)
    set_char_pose("Thigh_L", rx=l_th); set_char_pose("Shin_L", rx=l_kn); set_char_pose("Foot_L", rx=-l_kn*0.4 - 12.0)
    set_char_pose("Thigh_R", rx=r_th); set_char_pose("Shin_R", rx=r_kn); set_char_pose("Foot_R", rx=-r_kn*0.4 - 12.0)
    # Pumping sprint arms (Right arm sweeps Omni-Wrench heroically!)
    set_char_pose("UpperArm_L", rx=-s * 52.0, ry=-6.0); set_char_pose("Forearm_L", rx=56.0 + max(0.0, -s)*26.0)
    set_char_pose("UpperArm_R", rx= s * 44.0 - 8.0, ry=10.0); set_char_pose("Forearm_R", rx=38.0 + max(0.0, s)*22.0)
    # Streaming horizontal tail whip
    set_char_pose("Tail_1", rx=18.0, rz=s*24.0)
    set_char_pose("Tail_2", rx=12.0, rz=math.sin(p - 0.8)*28.0)
    set_char_pose("Tail_3", rx=8.0,  rz=math.sin(p - 1.5)*32.0)

# --- 4. Hero_JumpUp (16f): Explosive upward launch pose ---
def anim_jump_up(u):
    e = 1.0 - (1.0 - u) ** 2
    set_char_pose("Hips",       rx=-8.0*e, loc=(0.0, 0.0, 0.06*e))
    set_char_pose("Spine",      rx=6.0*e)
    set_char_pose("Chest",      rx=8.0*e)
    set_char_pose("Head",       rx=-10.0*e)
    set_char_pose("Ear_L",      rx=-28.0*e, ry=-12.0*e)
    set_char_pose("Ear_R",      rx=-28.0*e, ry=12.0*e)
    # Left knee tucked high, right leg extended down (classic platformer jump silhouette!)
    set_char_pose("Thigh_L", rx=62.0*e); set_char_pose("Shin_L", rx=-85.0*e); set_char_pose("Foot_L", rx=-22.0*e)
    set_char_pose("Thigh_R", rx=-24.0*e); set_char_pose("Shin_R", rx=-22.0*e); set_char_pose("Foot_R", rx=-32.0*e)
    set_char_pose("UpperArm_L", rx=68.0*e, ry=-26.0*e); set_char_pose("Forearm_L", rx=35.0*e)
    set_char_pose("UpperArm_R", rx=42.0*e, ry=24.0*e);  set_char_pose("Forearm_R", rx=28.0*e)
    set_char_pose("Tail_1", rx=-24.0*e); set_char_pose("Tail_2", rx=-18.0*e); set_char_pose("Tail_3", rx=-12.0*e)

# --- 5. Hero_Fall (20f loop): Dynamic airborne fall with arms balancing & ears swept UP! ---
def anim_fall(u):
    s = math.sin(u * TAU)
    set_char_pose("Hips",       rx=-6.0, ry=s*4.0)
    set_char_pose("Chest",      rx=-6.0)
    set_char_pose("Head",       rx=16.0)
    set_char_pose("Ear_L",      rx=24.0 + s*6.0, ry=-16.0)
    set_char_pose("Ear_R",      rx=24.0 - s*6.0, ry=16.0)
    set_char_pose("Thigh_L", rx=34.0 + s*12.0); set_char_pose("Shin_L", rx=-52.0 - s*10.0)
    set_char_pose("Thigh_R", rx=14.0 - s*12.0); set_char_pose("Shin_R", rx=-38.0 + s*10.0)
    set_char_pose("UpperArm_L", rx=32.0, ry=-48.0 + s*10.0); set_char_pose("Forearm_L", rx=28.0)
    set_char_pose("UpperArm_R", rx=26.0, ry= 46.0 - s*10.0); set_char_pose("Forearm_R", rx=24.0)
    set_char_pose("Tail_1", rx=32.0, rz=s*18.0); set_char_pose("Tail_2", rx=26.0, rz=-s*22.0)

# --- 6. Hero_DoubleJump (18f): Acrobatic tucked 360° mid-air front somersault! ---
def anim_double_jump(u):
    spin = -u * 360.0  # Forward somersault around X (top pitches toward +Y!)
    tuck = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=spin, loc=(0.0, 0.0, 0.16 * tuck))
    set_char_pose("Spine",      rx=-24.0 * tuck)
    set_char_pose("Chest",      rx=-26.0 * tuck)
    set_char_pose("Head",       rx=-22.0 * tuck)
    set_char_pose("Ear_L",      rx=-40.0 * tuck); set_char_pose("Ear_R", rx=-40.0 * tuck)
    set_char_pose("Thigh_L", rx=88.0 * tuck); set_char_pose("Shin_L", rx=-115.0 * tuck)
    set_char_pose("Thigh_R", rx=88.0 * tuck); set_char_pose("Shin_R", rx=-115.0 * tuck)
    set_char_pose("UpperArm_L", rx=62.0 * tuck, ry=18.0 * tuck); set_char_pose("Forearm_L", rx=72.0 * tuck)
    set_char_pose("UpperArm_R", rx=62.0 * tuck, ry=-18.0 * tuck); set_char_pose("Forearm_R", rx=72.0 * tuck)
    set_char_pose("Tail_1", rx=35.0 * tuck); set_char_pose("Tail_2", rx=30.0 * tuck)

# --- 7. Hero_DodgeRoll (18f): High-speed tactical combat dive-roll! ---
def anim_dodge_roll(u):
    spin = -u * 360.0
    tuck = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=spin, rz=14.0 * tuck, loc=(0.0, 0.10*tuck, -0.18 * tuck))
    set_char_pose("Spine",      rx=-28.0 * tuck)
    set_char_pose("Chest",      rx=-30.0 * tuck)
    set_char_pose("Head",       rx=-26.0 * tuck)
    set_char_pose("Thigh_L", rx=82.0 * tuck); set_char_pose("Shin_L", rx=-110.0 * tuck)
    set_char_pose("Thigh_R", rx=76.0 * tuck); set_char_pose("Shin_R", rx=-105.0 * tuck)
    set_char_pose("UpperArm_L", rx=75.0 * tuck); set_char_pose("Forearm_L", rx=78.0 * tuck)
    set_char_pose("UpperArm_R", rx=68.0 * tuck); set_char_pose("Forearm_R", rx=65.0 * tuck)
    set_char_pose("Tail_1", rx=30.0 * tuck)

# --- 8. Hero_MeleeSlash1 (18f): Combo Hit 1 — Wide Right-to-Left Horizontal Omni-Wrench Cleave! ---
def anim_melee1(u):
    # 0.0..0.28 windup -> 0.28..0.62 explosive cleave -> 0.62..1.0 recover
    if u < 0.28:
        t = u / 0.28
        yaw = -42.0 * t; arm_rx = 48.0 * t; arm_ry = 48.0 * t; arm_rz = -55.0 * t; lean = -8.0 * t
    elif u < 0.62:
        t = (u - 0.28) / 0.34
        s = t * t * (3.0 - 2.0 * t)
        yaw = -42.0 + 104.0 * s; arm_rx = 48.0 + 42.0 * s; arm_ry = 48.0 - 82.0 * s; arm_rz = -55.0 + 125.0 * s; lean = -8.0 - 14.0 * s
    else:
        t = (u - 0.62) / 0.38
        yaw = 62.0 * (1.0 - t); arm_rx = 90.0 * (1.0 - t); arm_ry = -34.0 * (1.0 - t); arm_rz = 70.0 * (1.0 - t); lean = -22.0 * (1.0 - t)
    set_char_pose("Hips",       rx=-8.0, rz=yaw*0.35, loc=(0.0, 0.14*math.sin(u*math.pi), -0.07*math.sin(u*math.pi)))
    set_char_pose("Spine",      rx=lean*0.5, rz=yaw*0.45)
    set_char_pose("Chest",      rx=lean*0.5, rz=yaw*0.55)
    set_char_pose("Head",       rx=12.0, rz=-yaw*0.55)
    set_char_pose("Ear_L",      rx=-22.0, rz=-yaw*0.2); set_char_pose("Ear_R", rx=-22.0, rz=-yaw*0.2)
    set_char_pose("UpperArm_R", rx=arm_rx, ry=arm_ry, rz=arm_rz)
    set_char_pose("Forearm_R",  rx=16.0, rz=18.0)
    set_char_pose("UpperArm_L", rx=-22.0*math.sin(u*math.pi), ry=-28.0*math.sin(u*math.pi)); set_char_pose("Forearm_L", rx=42.0)
    set_char_pose("Thigh_L", rx=34.0*math.sin(u*math.pi)); set_char_pose("Shin_L", rx=-38.0*math.sin(u*math.pi))
    set_char_pose("Thigh_R", rx=-22.0*math.sin(u*math.pi)); set_char_pose("Shin_R", rx=-26.0*math.sin(u*math.pi))
    set_char_pose("Tail_1", rx=12.0, rz=-yaw*0.4); set_char_pose("Tail_2", rx=10.0, rz=-yaw*0.35)

# --- 9. Hero_MeleeSlash2 (18f): Combo Hit 2 — Snappy Reverse Left-to-Right Diagonal Uppercut! ---
def anim_melee2(u):
    if u < 0.26:
        t = u / 0.26
        yaw = 48.0 * t; arm_rx = 32.0 * t; arm_ry = -30.0 * t; arm_rz = 62.0 * t
    elif u < 0.62:
        t = (u - 0.26) / 0.36
        s = t * t * (3.0 - 2.0 * t)
        yaw = 48.0 - 110.0 * s; arm_rx = 32.0 + 108.0 * s; arm_ry = -30.0 + 68.0 * s; arm_rz = 62.0 - 110.0 * s
    else:
        t = (u - 0.62) / 0.38
        yaw = -62.0 * (1.0 - t); arm_rx = 140.0 * (1.0 - t); arm_ry = 38.0 * (1.0 - t); arm_rz = -48.0 * (1.0 - t)
    p = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=-5.0, rz=yaw*0.35, loc=(0.0, 0.16*p, 0.04*p))
    set_char_pose("Spine",      rx=-4.0, rz=yaw*0.45)
    set_char_pose("Chest",      rx=6.0*p, rz=yaw*0.55)
    set_char_pose("Head",       rx=-6.0*p, rz=-yaw*0.55)
    set_char_pose("UpperArm_R", rx=arm_rx, ry=arm_ry, rz=arm_rz); set_char_pose("Forearm_R", rx=14.0)
    set_char_pose("UpperArm_L", rx=-28.0*p, ry=-34.0*p); set_char_pose("Forearm_L", rx=44.0)
    set_char_pose("Thigh_R", rx=38.0*p); set_char_pose("Shin_R", rx=-38.0*p)
    set_char_pose("Thigh_L", rx=-20.0*p); set_char_pose("Shin_L", rx=-24.0*p)
    set_char_pose("Tail_1", rx=14.0, rz=-yaw*0.45); set_char_pose("Tail_2", rx=10.0, rz=-yaw*0.35)

# --- 10. Hero_MeleeSlash3 (22f): Combo Hit 3 — Heavy Overhead Jump-Slam Finisher! ---
def anim_melee3(u):
    if u < 0.42:
        t = u / 0.42
        s = t * t * (3.0 - 2.0 * t)
        hop = 0.42 * s; chest_rx = 22.0 * s; arm_rx = 165.0 * s; arm_ry = 14.0 * s; knee = -62.0 * s
    elif u < 0.66:
        t = (u - 0.42) / 0.24
        s = t * t
        hop = 0.42 * (1.0 - s) - 0.12 * s; chest_rx = 22.0 - 58.0 * s; arm_rx = 165.0 - 155.0 * s; arm_ry = 14.0 - 20.0 * s; knee = -62.0 + 18.0 * s
    else:
        t = (u - 0.66) / 0.34
        hop = -0.12 * (1.0 - t); chest_rx = -36.0 * (1.0 - t); arm_rx = 10.0 * (1.0 - t); arm_ry = -6.0 * (1.0 - t); knee = -44.0 * (1.0 - t)
    set_char_pose("Hips",       rx=-12.0*math.sin(u*math.pi), loc=(0.0, 0.20*math.sin(u*math.pi), hop))
    set_char_pose("Spine",      rx=chest_rx*0.45)
    set_char_pose("Chest",      rx=chest_rx*0.55)
    set_char_pose("Head",       rx=-chest_rx*0.45)
    set_char_pose("Ear_L",      rx=-32.0*math.sin(u*math.pi)); set_char_pose("Ear_R", rx=-32.0*math.sin(u*math.pi))
    set_char_pose("UpperArm_R", rx=arm_rx, ry=arm_ry, rz=12.0); set_char_pose("Forearm_R", rx=22.0)
    set_char_pose("UpperArm_L", rx=arm_rx*0.85, ry=-18.0, rz=-14.0); set_char_pose("Forearm_L", rx=32.0)
    set_char_pose("Thigh_L", rx=42.0*math.sin(u*math.pi)); set_char_pose("Shin_L", rx=knee)
    set_char_pose("Thigh_R", rx=28.0*math.sin(u*math.pi)); set_char_pose("Shin_R", rx=knee*0.85)
    set_char_pose("Tail_1", rx=24.0*math.sin(u*math.pi)); set_char_pose("Tail_2", rx=18.0*math.sin(u*math.pi))

# --- 11. Hero_AimShoot (20f loop): Tactical Over-The-Shoulder Blaster Aim + Crisp Recoil Pulse! ---
def anim_aim_shoot(u):
    recoil = math.exp(-((u * 2.0) % 1.0) * 6.0)
    s = math.sin(u * TAU)
    set_char_pose("Hips",       rx=-10.0, rz=16.0, loc=(0.0, -0.02*recoil, -0.06))
    set_char_pose("Spine",      rx=-5.0, rz=8.0)
    set_char_pose("Chest",      rx=-4.0 + recoil*4.5, rz=10.0)
    set_char_pose("Head",       rx=12.0, rz=-28.0)
    set_char_pose("Ear_L",      rx=-16.0 + recoil*8.0, ry=-8.0)
    set_char_pose("Ear_R",      rx=-16.0 + recoil*8.0, ry=8.0)
    # Right arm extended forward aiming + punchy recoil kick; wrist pitches wrench dead-level forward!
    set_char_pose("UpperArm_R", rx=74.0 + recoil*12.0, ry=-12.0, rz=-14.0)
    set_char_pose("Forearm_R",  rx=12.0 + recoil*8.0, rz=12.0)
    set_char_pose("Hand_R",     rx=-62.0, ry=6.0)
    set_char_pose("UpperArm_L", rx=62.0, ry=18.0, rz=-28.0)
    set_char_pose("Forearm_L",  rx=42.0, rz=-18.0)
    # Wide low tactical combat stance
    set_char_pose("Thigh_L", rx=28.0, ry=-8.0); set_char_pose("Shin_L", rx=-34.0); set_char_pose("Foot_L", rx=6.0)
    set_char_pose("Thigh_R", rx=-14.0, ry=8.0); set_char_pose("Shin_R", rx=-22.0); set_char_pose("Foot_R", rx=14.0)
    set_char_pose("Tail_1", rx=10.0, rz=s*12.0); set_char_pose("Tail_2", rx=8.0, rz=-s*15.0)

# --- 12. Hero_NovaCast (22f): Heroic Rift Nova Rocket Special Launch! ---
def anim_nova_cast(u):
    if u < 0.30:
        t = u / 0.30
        chest = 14.0 * t; r_arm = 96.0 * t; kick = -0.04 * t
    elif u < 0.55:
        t = (u - 0.30) / 0.25
        chest = 14.0 + 18.0 * t; r_arm = 96.0 + 30.0 * t; kick = -0.04 - 0.14 * t
    else:
        t = (u - 0.55) / 0.45
        chest = 32.0 * (1.0 - t); r_arm = 126.0 * (1.0 - t); kick = -0.18 * (1.0 - t)
    p = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=-8.0, rz=18.0*p, loc=(0.0, kick, -0.08*p))
    set_char_pose("Chest",      rx=chest, rz=14.0*p)
    set_char_pose("Head",       rx=-chest*0.5, rz=-24.0*p)
    set_char_pose("Ear_L",      rx=-36.0*p); set_char_pose("Ear_R", rx=-36.0*p)
    set_char_pose("UpperArm_R", rx=r_arm, ry=8.0, rz=-12.0); set_char_pose("Forearm_R", rx=10.0)
    set_char_pose("UpperArm_L", rx=74.0*p, ry=-24.0*p); set_char_pose("Forearm_L", rx=38.0*p)
    set_char_pose("Thigh_L", rx=32.0*p); set_char_pose("Shin_L", rx=-38.0*p)
    set_char_pose("Thigh_R", rx=-22.0*p); set_char_pose("Shin_R", rx=-24.0*p)
    set_char_pose("Tail_1", rx=22.0*p)

# --- 13. Hero_Victory (60f loop): Triumphant Mechanic Wrench Raise & Fist Pump! ---
def anim_victory(u):
    s = math.sin(u * TAU * 2.0)
    s1 = math.sin(u * TAU)
    set_char_pose("Hips",       rx=-4.0, ry=s1*4.0, loc=(0.0, 0.0, max(0.0, s)*0.07))
    set_char_pose("Spine",      rx=4.0)
    set_char_pose("Chest",      rx=8.0, rz=-12.0 + s1*8.0)
    set_char_pose("Head",       rx=-10.0, rz=s1*12.0)
    set_char_pose("Ear_L",      rx=12.0 + s*10.0, ry=-12.0)
    set_char_pose("Ear_R",      rx=12.0 + s*10.0, ry=12.0)
    # Right arm raises Omni-Wrench triumphantly overhead, Left arm fist-pumps!
    set_char_pose("UpperArm_R", rx=148.0 + s*12.0, ry=-18.0, rz=-12.0); set_char_pose("Forearm_R", rx=18.0); set_char_pose("Hand_R", rx=-72.0)
    set_char_pose("UpperArm_L", rx=82.0 + s*18.0, ry=-28.0); set_char_pose("Forearm_L", rx=68.0)
    set_char_pose("Thigh_L", rx=12.0, ry=-6.0); set_char_pose("Shin_L", rx=-16.0 - max(0.0, -s)*14.0)
    set_char_pose("Thigh_R", rx=12.0, ry=6.0);  set_char_pose("Shin_R", rx=-16.0 - max(0.0, -s)*14.0)
    set_char_pose("Tail_1", rx=18.0, rz=math.sin(u*TAU*3.0)*26.0)
    set_char_pose("Tail_2", rx=16.0, rz=math.sin(u*TAU*3.0 - 0.7)*30.0)
    set_char_pose("Tail_3", rx=12.0, rz=math.sin(u*TAU*3.0 - 1.4)*34.0)

print("\n=== Authoring 13 Console-Grade Hero Animations ===")
create_action("Hero_Idle",        60, anim_idle,        sample_step=4)
create_action("Hero_Walk",        30, anim_walk,        sample_step=2)
create_action("Hero_Run",         20, anim_run,         sample_step=2)
create_action("Hero_JumpUp",      16, anim_jump_up,     sample_step=2)
create_action("Hero_Fall",        20, anim_fall,        sample_step=2)
create_action("Hero_DoubleJump",  18, anim_double_jump, sample_step=2)
create_action("Hero_DodgeRoll",   18, anim_dodge_roll,  sample_step=2)
create_action("Hero_MeleeSlash1", 18, anim_melee1,      sample_step=2)
create_action("Hero_MeleeSlash2", 18, anim_melee2,      sample_step=2)
create_action("Hero_MeleeSlash3", 22, anim_melee3,      sample_step=2)
create_action("Hero_AimShoot",    20, anim_aim_shoot,   sample_step=2)
create_action("Hero_NovaCast",    22, anim_nova_cast,   sample_step=2)
create_action("Hero_Victory",     60, anim_victory,     sample_step=4)

# Set Hero_Idle as active default action for clean preview & FBX default pose
arm_obj.animation_data.action = bpy.data.actions["Hero_Idle"]
bpy.context.scene.frame_set(1)
bpy.ops.object.mode_set(mode='OBJECT')

total_tris = 0
for mobj in (hero_mesh_obj, gear_combined):
    mobj.data.calc_loop_triangles()
    total_tris += len(mobj.data.loop_triangles)
print(f"FINAL HERO V3: {len(arm_data.bones)} bones | {len(bpy.data.actions)} actions | {total_tris} tris")

bpy.ops.wm.save_as_mainfile(filepath=MASTER_BLEND)

# Export FBX WITH ALL 13 BAKED ACTIONS!
bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True); hero_mesh_obj.select_set(True); gear_combined.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.export_scene.fbx(
    filepath=UNITY_FBX,
    use_selection=True,
    object_types={'ARMATURE', 'MESH'},
    use_mesh_modifiers=True,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.6,
    global_scale=1.0,
    apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_space_transform=True,
    bake_space_transform=False,
)
print(f"EXPORTED ANIMATED HERO FBX: {UNITY_FBX} ({os.path.getsize(UNITY_FBX)/1024:.1f} KB)")

# Render 4 dramatic key-pose verification shots so we verify every joint visually!
scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 14; scene.cycles.use_denoising = False
scene.render.resolution_x = 380; scene.render.resolution_y = 440
w = bpy.data.worlds.new("PW"); scene.world = w
w.node_tree.nodes["Background"].inputs[0].default_value = (0.06, 0.09, 0.16, 1.0)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.45
sd = bpy.data.lights.new("Sun", type='SUN'); sd.energy = 3.2
so = bpy.data.objects.new("Sun", sd); scene.collection.objects.link(so)
so.rotation_euler = (math.radians(48), math.radians(15), math.radians(-145))
cd = bpy.data.cameras.new("Cam"); co = bpy.data.objects.new("Cam", cd); scene.collection.objects.link(co); scene.camera = co

ctr = mathutils.Vector((0.0, 0.0, 0.96))
co.location = ctr + mathutils.Vector((1.95, 2.25, 0.28))
co.rotation_euler = (ctr - co.location).to_track_quat('-Z', 'Y').to_euler()

for act_name, frame_num, tag in [
    ("Hero_Idle",        15, "pose_idle"),
    ("Hero_Run",          6, "pose_run"),
    ("Hero_MeleeSlash1", 11, "pose_melee1"),
    ("Hero_AimShoot",     3, "pose_aim"),
    ("Hero_Victory",     15, "pose_victory"),
]:
    arm_obj.animation_data.action = bpy.data.actions[act_name]
    scene.frame_set(frame_num)
    bpy.context.view_layer.update()
    scene.render.filepath = os.path.join(PREVIEW_DIR, f"{tag}.png")
    bpy.ops.render.render(write_still=True)

print("HERO V3 RIG + 13 ANIMATIONS + PREVIEWS COMPLETE!")
