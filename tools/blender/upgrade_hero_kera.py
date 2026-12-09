"""
TEZOS ARENA — Blender 5.3 Original Hero Customization Pipeline (v2 — Guaranteed Upright!)
Uses direct mesh.transform() matrices (never UI-selection-dependent transform_apply)
so the hero is 100% mathematically guaranteed upright (feet Z=0, ear tips Z=1.84m, face +Y -> Unity +Z).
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
PREVIEW_DIR = r"C:\Users\007\.gemini\antigravity\brain\5d6ff29f-abeb-4b6c-9a81-554a25dc7904\scratch\hero_upgraded_v2"

os.makedirs(UNITY_HERO_DIR, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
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

# Bake world transform directly into mesh vertices and unparent cleanly
for obj in (body_obj, head_obj):
    mw = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = mathutils.Matrix.Identity(4)
    obj.data.transform(mw)

# Delete everything else (pedestal, bow, arrows, lantern, empties)
for obj in list(bpy.context.scene.objects):
    if obj not in (body_obj, head_obj):
        bpy.data.objects.remove(obj, do_unlink=True)

def z_mean(obj):
    return sum(v.co.z for v in obj.data.vertices) / max(len(obj.data.vertices), 1)

def y_mean(obj):
    return sum(v.co.y for v in obj.data.vertices) / max(len(obj.data.vertices), 1)

print(f"RAW WORLD Z-MEANS: head={z_mean(head_obj):.3f}, body={z_mean(body_obj):.3f}")

# Guarantee HEAD IS ABOVE BODY!
if z_mean(head_obj) < z_mean(body_obj):
    rot_flip = mathutils.Matrix.Rotation(math.pi, 4, 'Y')
    body_obj.data.transform(rot_flip)
    head_obj.data.transform(rot_flip)
    print(f"AFTER FLIP Z-MEANS: head={z_mean(head_obj):.3f}, body={z_mean(body_obj):.3f}")

# Check tail direction (back of body): find extreme Y on body_obj; tail sticks out furthest from spine!
b_min_y = min(v.co.y for v in body_obj.data.vertices)
b_max_y = max(v.co.y for v in body_obj.data.vertices)
print(f"BODY Y RANGE: [{b_min_y:.3f}, {b_max_y:.3f}] (tail is the larger magnitude)")
# We want TAIL in -Y (Unity -Z back) and FACE in +Y (Unity +Z forward)!
if abs(b_max_y) > abs(b_min_y):
    rot_z = mathutils.Matrix.Rotation(math.pi, 4, 'Z')
    body_obj.data.transform(rot_z)
    head_obj.data.transform(rot_z)
    print("Rotated 180 Z so tail is -Y and face is +Y.")

# 2. Remove long female ponytail/hair-cape islands extending behind head (min_y < -0.25 at head height)
h_min_z = min(v.co.z for v in head_obj.data.vertices)
h_max_z = max(v.co.z for v in head_obj.data.vertices)
bm = bmesh.new()
bm.from_mesh(head_obj.data)
vis = set()
to_del = []
for v in bm.verts:
    if v.index in vis:
        continue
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
        print(f"  Removed ponytail island: verts={len(comp)} Y=[{min(ys):.2f},{max(ys):.2f}] Z=[{min(zs):.2f},{max(zs):.2f}]")
if to_del:
    bmesh.ops.delete(bm, geom=list(set(to_del)), context='VERTS')
bm.to_mesh(head_obj.data)
bm.free()

# 3. Normalize upright scale (total height = 1.84m, feet grounded at Z=0, centered X=0, ankle Y=0)
all_pts = [v.co for o in (body_obj, head_obj) for v in o.data.vertices]
min_z = min(p.z for p in all_pts)
max_z = max(p.z for p in all_pts)
min_x = min(p.x for p in all_pts)
max_x = max(p.x for p in all_pts)
foot_ys = [p.y for p in all_pts if p.z < min_z + 0.22]
cx = (min_x + max_x) * 0.5
cy = sum(foot_ys) / max(len(foot_ys), 1)
scale_h = 1.84 / max(max_z - min_z, 0.01)

T = mathutils.Matrix.Scale(scale_h, 4) @ mathutils.Matrix.Translation((-cx, -cy, -min_z))
body_obj.data.transform(T)
head_obj.data.transform(T)

# Verify final landmark coordinates!
h_zs = [v.co.z for v in head_obj.data.vertices]
b_zs = [v.co.z for v in body_obj.data.vertices]
print(f"NORMALIZED UPRIGHT: body Z=[{min(b_zs):.2f}, {max(b_zs):.2f}] | head+arms Z=[{min(h_zs):.2f}, {max(h_zs):.2f}]")

# Measure exact arm height & hand X for perfect wrench + bone placement
arm_pts = [v.co for v in head_obj.data.vertices if abs(v.co.x) > 0.35]
arm_z = sum(p.z for p in arm_pts) / max(len(arm_pts), 1) if arm_pts else 1.08
arm_y = sum(p.y for p in arm_pts) / max(len(arm_pts), 1) if arm_pts else 0.0
hand_max_x = max(abs(p.x) for p in arm_pts) if arm_pts else 0.72
print(f"MEASURED ARMS: arm_z={arm_z:.3f}, arm_y={arm_y:.3f}, hand_span_x={hand_max_x:.3f}")

# Measure exact tail coords
tail_pts = [v.co for v in body_obj.data.vertices if v.co.y < -0.22]
tail_y_min = min(p.y for p in tail_pts) if tail_pts else -0.70
tail_z_avg = sum(p.z for p in tail_pts) / max(len(tail_pts), 1) if tail_pts else 0.65
print(f"MEASURED TAIL: tail_y_min={tail_y_min:.3f}, tail_z_avg={tail_z_avg:.3f}")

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

MAT_FUR_COPPER   = make_mat("Mat_HeroFurCopper",   (0.84, 0.40, 0.13), roughness=0.68, metallic=0.0)
MAT_FUR_SAND     = make_mat("Mat_HeroFurSand",     (0.60, 0.28, 0.10), roughness=0.72, metallic=0.0)
MAT_FUR_CREAM    = make_mat("Mat_HeroFurCream",    (0.95, 0.88, 0.74), roughness=0.68, metallic=0.0)
MAT_EYE_AMBER    = make_mat("Mat_HeroEyeAmber",    (1.00, 0.70, 0.10), roughness=0.12, metallic=0.0, emit_col=(1.0, 0.68, 0.10), emit_strength=1.6)
MAT_DARK_ACCENT  = make_mat("Mat_HeroDarkAccent",  (0.11, 0.08, 0.08), roughness=0.42, metallic=0.0)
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

# 6. Join body + head, light decimation for crisp WebGL performance (~13k tris), assign materials cleanly
bpy.ops.object.select_all(action='DESELECT')
body_obj.select_set(True)
head_obj.select_set(True)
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
    if f.index in vis_f:
        continue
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

    # Eyes & Nose (front of head: Z ~ 1.28..1.52, Y > 0.05)
    if 1.26 < cz_i < 1.54 and min_y > 0.05 and len(comp) < 400 and (max_z - min_z) < 0.14:
        mat_idx = 4 if (abs(cx_i) < 0.035 and cz_i < 1.40) else 3
        for cf in comp: cf.material_index = mat_idx
    # Inner ear fluffs
    elif cz_i > 1.50 and len(comp) < 450 and (max_x - min_x) < 0.24:
        for cf in comp: cf.material_index = 2
    # Boots (bottom feet Z < 0.28)
    elif max_z < 0.30:
        for cf in comp:
            cf.material_index = 7 if cf.calc_center_median().z > 0.19 else 6
    # Gloves / Hands (|X| > 0.42 in T-pose)
    elif abs(cx_i) > 0.42:
        for cf in comp:
            cf.material_index = 7 if abs(cf.calc_center_median().x) < 0.50 else 6
    # Fluffy Striped Tail (Y < -0.22 behind hips)
    elif min_y < -0.22 and cz_i < 1.05:
        for cf in comp:
            py = cf.calc_center_median().y
            if py < tail_y_min + 0.16:
                cf.material_index = 2
            else:
                cf.material_index = 0 if (int(abs(py) * 11.0) % 2 == 0) else 1
    # Main Head & Large Ears
    elif max_z > 1.54:
        for cf in comp:
            c = cf.calc_center_median()
            if c.z < 1.42 and c.y > 0.04 and abs(c.x) < 0.16:
                cf.material_index = 2  # Cream muzzle/cheeks
            elif c.z > 1.72:
                cf.material_index = 1  # Sandy dark split-tip ears
            elif 1.46 < c.z < 1.53 and c.y > 0.10 and 0.025 < abs(c.x) < 0.11:
                cf.material_index = 4  # Expressive dark brows
            else:
                cf.material_index = 0  # Warm copper-orange fur
    # Torso, Flightsuit & Legs
    else:
        for cf in comp:
            c = cf.calc_center_median()
            if 0.64 < c.z < 1.24 and abs(c.x) < 0.24:
                if c.y > 0.08 and abs(c.x) < 0.075 and c.z > 0.90:
                    cf.material_index = 2  # Cream chest fur tuft
                elif 0.70 < c.z < 0.84:
                    cf.material_index = 6  # Purple belt waist
                else:
                    cf.material_index = 5  # Dark purple-slate flightsuit
            elif c.z <= 0.64 and c.y > 0.01 and abs(c.x) < 0.15:
                cf.material_index = 2  # Cream front-leg markings
            else:
                cf.material_index = 0  # Copper-orange fur

bm.to_mesh(hero_mesh_obj.data)
bm.free()

for p in hero_mesh_obj.data.polygons:
    p.use_smooth = True

# 7. Model Custom TEZOS ARENA Sci-Fi Mechanic Gear (precisely matched to measured upright coords!)
gear_parts = []

def add_gear_box(name, loc, scale, rot_deg, mat, bone_name, bevel=0.015):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    o = bpy.context.active_object
    o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4)
    o.data.transform(M)
    if bevel > 0:
        mod = o.modifiers.new("Bevel", type='BEVEL')
        mod.width = bevel; mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.append(mat)
    gear_parts.append((o, bone_name))
    return o

def add_gear_cyl(name, loc, radius, depth, rot_deg, mat, bone_name, segs=16):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segs, radius=radius, depth=depth, location=(0,0,0))
    o = bpy.context.active_object
    o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4()
    o.matrix_world = mathutils.Matrix.Identity(4)
    o.data.transform(M)
    o.data.materials.append(mat)
    gear_parts.append((o, bone_name))
    return o

def add_gear_sphere(name, loc, scale, rot_deg, mat, bone_name):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.5, location=(0,0,0))
    o = bpy.context.active_object
    o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4)
    o.data.transform(M)
    for p in o.data.polygons: p.use_smooth = True
    o.data.materials.append(mat)
    gear_parts.append((o, bone_name))
    return o

# Left shoulder (+X when facing +Y) asymmetrical purple/cyan mechanic pauldron
add_gear_sphere("Gear_AsymPauldron",     (0.19, arm_y, arm_z + 0.08), (0.24, 0.24, 0.20), (0, -18, 0), MAT_ARMOR_PURPLE, "Spine")
add_gear_box("Gear_PauldronCyanTrim",    (0.27, arm_y + 0.02, arm_z + 0.10), (0.05, 0.18, 0.07), (0, -18, 0), MAT_TRIM_CYAN, "Spine", bevel=0.008)

# Diagonal chest mechanic harness + utility belt with glowing cyan buckle
add_gear_box("Gear_DiagHarness",         (0.0, 0.125, 0.96), (0.34, 0.035, 0.065), (0, 34, 0), MAT_ARMOR_PURPLE, "Spine", bevel=0.006)
add_gear_box("Gear_BeltPlate",           (0.0, 0.00, 0.77), (0.32, 0.23, 0.09), (0, 0, 0), MAT_ARMOR_PURPLE, "Hips", bevel=0.012)
add_gear_box("Gear_BeltBuckleCyan",      (0.0, 0.125, 0.77), (0.11, 0.035, 0.065), (0, 0, 0), MAT_TRIM_CYAN, "Hips", bevel=0.006)

# Compact Mechanical Backpack on upper back (-Y)
add_gear_box("Gear_BackpackShell",       (0.0, -0.18, 1.00), (0.30, 0.17, 0.36), (0, 0, 0), MAT_ARMOR_PURPLE, "Spine", bevel=0.025)
add_gear_box("Gear_BackpackFrame",       (0.0, -0.20, 1.00), (0.34, 0.10, 0.26), (0, 0, 0), MAT_SUIT_DARK, "Spine", bevel=0.018)
add_gear_cyl("Gear_BackpackCore",        (0.0, -0.275, 1.04), 0.075, 0.045, (90, 0, 0), MAT_GLOW_PURPLE, "Spine")
add_gear_cyl("Gear_ThrusterNozzleL",     (0.085, -0.19, 0.80), 0.048, 0.10, (12, 0, 0), MAT_WRENCH_METAL, "Spine")
add_gear_cyl("Gear_ThrusterNozzleR",     (-0.085, -0.19, 0.80), 0.048, 0.10, (12, 0, 0), MAT_WRENCH_METAL, "Spine")
add_gear_cyl("Gear_ThrusterGlowL",       (0.085, -0.20, 0.745), 0.038, 0.045, (12, 0, 0), MAT_TRIM_CYAN, "Spine")
add_gear_cyl("Gear_ThrusterGlowR",       (-0.085, -0.20, 0.745), 0.038, 0.045, (12, 0, 0), MAT_TRIM_CYAN, "Spine")

# Mechanical Tail Cuff on striped tail (-Y)
add_gear_cyl("Gear_TailMechCuff",        (0.0, -0.40, tail_z_avg), 0.085, 0.08, (64, 0, 0), MAT_WRENCH_METAL, "Tail_1")
add_gear_cyl("Gear_TailCuffGlow",        (0.0, -0.41, tail_z_avg), 0.092, 0.026, (64, 0, 0), MAT_TRIM_CYAN, "Tail_1")

# Seal back of head cleanly (where removed ponytail used to sit) + sleek copper cranial fur dome + crisp dark pupils!
add_gear_sphere("Head_BackSkullSeal",    (0.0, -0.03, 1.44), (0.31, 0.30, 0.30), (0, 0, 0), MAT_FUR_COPPER, "Head")
add_gear_sphere("Head_BackHairTuft",     (0.0, -0.14, 1.46), (0.19, 0.16, 0.22), (18, 0, 0), MAT_FUR_SAND, "Head")
add_gear_sphere("Head_PupilLeft",        (0.068, 0.146, 1.458), (0.042, 0.026, 0.052), (0, 0, 0), MAT_DARK_ACCENT, "Head")
add_gear_sphere("Head_PupilRight",       (-0.068, 0.146, 1.458), (0.042, 0.026, 0.052), (0, 0, 0), MAT_DARK_ACCENT, "Head")
add_gear_sphere("Head_EyeShineLeft",     (0.078, 0.158, 1.472), (0.015, 0.012, 0.015), (0, 0, 0), MAT_FUR_CREAM, "Head")
add_gear_sphere("Head_EyeShineRight",    (-0.058, 0.158, 1.472), (0.015, 0.012, 0.015), (0, 0, 0), MAT_FUR_CREAM, "Head")

# Cyan Ear Tech Cuff on Right Ear (-X)
add_gear_cyl("Gear_EarCuffRing",         (-0.17, 0.01, 1.66), 0.038, 0.024, (0, 72, 0), MAT_TRIM_CYAN, "Head")

# Oversized Modular Mechanical Omni-Wrench held in Right Hand (-X)
hx = -(hand_max_x - 0.06)
add_gear_cyl("Wrench_Shaft",             (hx, arm_y + 0.24, arm_z), 0.030, 0.76, (90, 0, 0), MAT_WRENCH_METAL, "Arm_R")
add_gear_cyl("Wrench_Grip",              (hx, arm_y - 0.04, arm_z), 0.042, 0.22, (90, 0, 0), MAT_ARMOR_PURPLE, "Arm_R")
add_gear_box("Wrench_HeadBase",          (hx, arm_y + 0.62, arm_z), (0.26, 0.13, 0.085), (0, 0, 0), MAT_WRENCH_METAL, "Arm_R", bevel=0.014)
add_gear_box("Wrench_ProngLeft",         (hx - 0.10, arm_y + 0.76, arm_z), (0.07, 0.22, 0.08), (0, 0, 14), MAT_WRENCH_METAL, "Arm_R", bevel=0.010)
add_gear_box("Wrench_ProngRight",        (hx + 0.10, arm_y + 0.76, arm_z), (0.07, 0.22, 0.08), (0, 0, -14), MAT_WRENCH_METAL, "Arm_R", bevel=0.010)
add_gear_box("Wrench_PlasmaCore",        (hx, arm_y + 0.71, arm_z), (0.13, 0.055, 0.055), (0, 0, 0), MAT_TRIM_CYAN, "Arm_R", bevel=0.008)

# 8. Build Clean 9-Bone Armature & Clean Deterministic Smooth Weights!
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

b_hips  = add_bone("Hips",   (0.0, 0.0, 0.72), (0.0, 0.0, 0.88))
b_spine = add_bone("Spine",  (0.0, 0.0, 0.88), (0.0, 0.0, 1.24), b_hips)
b_head  = add_bone("Head",   (0.0, 0.0, 1.24), (0.0, 0.0, 1.66), b_spine)
b_arm_l = add_bone("Arm_L",  (0.14, arm_y, arm_z), (hand_max_x, arm_y, arm_z), b_spine)
b_arm_r = add_bone("Arm_R",  (-0.14, arm_y, arm_z), (-hand_max_x, arm_y, arm_z), b_spine)
b_leg_l = add_bone("Leg_L",  (0.10, 0.0, 0.70), (0.15, 0.0, 0.05), b_hips)
b_leg_r = add_bone("Leg_R",  (-0.10, 0.0, 0.70), (-0.15, 0.0, 0.05), b_hips)
b_tail1 = add_bone("Tail_1", (0.0, -0.10, 0.74), (0.0, -0.44, tail_z_avg), b_hips)
b_tail2 = add_bone("Tail_2", (0.0, -0.44, tail_z_avg), (0.0, tail_y_min, tail_z_avg - 0.06), b_tail1)
bpy.ops.object.mode_set(mode='OBJECT')

# Deterministic, zero-glitch smooth anatomical vertex weights (never fails on multi-island meshes!)
for bname in ["Hips", "Spine", "Head", "Arm_L", "Arm_R", "Leg_L", "Leg_R", "Tail_1", "Tail_2"]:
    hero_mesh_obj.vertex_groups.new(name=bname)

def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / max(e1 - e0, 1e-5)))
    return t * t * (3.0 - 2.0 * t)

for v in hero_mesh_obj.data.vertices:
    p = v.co
    w = {}
    if p.y < -0.19 and p.z < 1.02:
        t2 = smoothstep(-0.34, -0.54, p.y)
        w["Tail_1"] = 1.0 - t2
        w["Tail_2"] = t2
    elif p.z > 1.22:
        th = smoothstep(1.18, 1.28, p.z)
        w["Head"] = th
        if th < 0.99: w["Spine"] = 1.0 - th
    elif p.z > 0.94 and p.x > 0.15:
        ta = smoothstep(0.14, 0.25, p.x)
        w["Arm_L"] = ta
        if ta < 0.99: w["Spine"] = 1.0 - ta
    elif p.z > 0.94 and p.x < -0.15:
        ta = smoothstep(0.14, 0.25, -p.x)
        w["Arm_R"] = ta
        if ta < 0.99: w["Spine"] = 1.0 - ta
    elif p.z < 0.70:
        tl = smoothstep(0.72, 0.58, p.z)
        leg_b = "Leg_L" if p.x >= 0.0 else "Leg_R"
        w[leg_b] = tl
        if tl < 0.99: w["Hips"] = 1.0 - tl
    else:
        ts = smoothstep(0.76, 0.92, p.z)
        w["Spine"] = ts
        if ts < 0.99: w["Hips"] = 1.0 - ts

    tot = sum(w.values()) or 1.0
    for k, val in w.items():
        if val > 0.001:
            hero_mesh_obj.vertex_groups[k].add([v.index], val / tot, 'REPLACE')

# Bind organic hero mesh to Armature
hero_mesh_obj.parent = arm_obj
mod_h = hero_mesh_obj.modifiers.new("Armature", type='ARMATURE')
mod_h.object = arm_obj

# Join all sci-fi gear parts with exact rigid bone weights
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

# 9. Pose arms DOWN from T-pose into natural athletic combat stance & bake Rest Pose!
bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='POSE')

# Compute exact bone-local rotation from desired world delta rotation!
def apply_world_rot_to_pose_bone(pbone, axis, deg):
    bone_rest = pbone.bone.matrix_local.to_3x3()
    R_world = mathutils.Matrix.Rotation(math.radians(deg), 3, axis)
    R_local = bone_rest.inverted() @ R_world @ bone_rest
    pbone.rotation_mode = 'QUATERNION'
    pbone.rotation_quaternion = R_local.to_quaternion() @ pbone.rotation_quaternion

apply_world_rot_to_pose_bone(arm_obj.pose.bones["Arm_L"], 'Y', 50.0)   # lowers +X arm toward -Z
apply_world_rot_to_pose_bone(arm_obj.pose.bones["Arm_L"], 'Z', 10.0)   # slight forward athletic angle
apply_world_rot_to_pose_bone(arm_obj.pose.bones["Arm_R"], 'Y', -46.0)  # lowers -X arm (with Wrench!) toward -Z
apply_world_rot_to_pose_bone(arm_obj.pose.bones["Arm_R"], 'Z', -16.0)  # angles Omni-Wrench forward ready for combat!
bpy.context.view_layer.update()

bpy.ops.object.mode_set(mode='OBJECT')
for mobj in (hero_mesh_obj, gear_combined):
    bpy.ops.object.select_all(action='DESELECT')
    mobj.select_set(True)
    bpy.context.view_layer.objects.active = mobj
    bpy.ops.object.modifier_apply(modifier="Armature")

bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')

for mobj in (hero_mesh_obj, gear_combined):
    m = mobj.modifiers.new("Armature", type='ARMATURE')
    m.object = arm_obj

total_tris = 0
for mobj in (hero_mesh_obj, gear_combined):
    mobj.data.calc_loop_triangles()
    total_tris += len(mobj.data.loop_triangles)
print(f"FINAL UPRIGHT HERO TRIS: {total_tris}")

bpy.ops.wm.save_as_mainfile(filepath=MASTER_BLEND)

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
    bake_anim=False,
    global_scale=1.0,
    apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_space_transform=True,
    bake_space_transform=False,
)
print(f"EXPORTED HERO UNITY FBX: {UNITY_FBX} ({os.path.getsize(UNITY_FBX)/1024:.1f} KB)")

# Render verification previews (Front +Y, 3/4, Back -Y)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 16; scene.cycles.use_denoising = False
scene.render.resolution_x = 420; scene.render.resolution_y = 480
w = bpy.data.worlds.new("PW"); scene.world = w
w.node_tree.nodes["Background"].inputs[0].default_value = (0.07, 0.10, 0.17, 1.0)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.45
sd = bpy.data.lights.new("Sun", type='SUN'); sd.energy = 3.2
so = bpy.data.objects.new("Sun", sd); scene.collection.objects.link(so)
so.rotation_euler = (math.radians(48), math.radians(15), math.radians(-145))
cd = bpy.data.cameras.new("Cam"); co = bpy.data.objects.new("Cam", cd); scene.collection.objects.link(co); scene.camera = co

ctr = mathutils.Vector((0, 0, 0.94))
for vn, off in [
    ("front", mathutils.Vector((0, 2.75, 0.16))),
    ("three_quarter", mathutils.Vector((-1.90, 2.05, 0.24))),
    ("back", mathutils.Vector((0.60, -2.65, 0.22))),
]:
    co.location = ctr + off
    co.rotation_euler = (ctr - co.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(PREVIEW_DIR, f"hero_{vn}.png")
    bpy.ops.render.render(write_still=True)
print("UPRIGHT HERO V2 DONE!")
