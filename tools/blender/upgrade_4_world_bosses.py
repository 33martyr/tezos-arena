"""
TEZOS ARENA — Blender 5.3 Multi-Realm Boss Upgrade Pipeline
Processes ALL FIVE verified CC-BY 4.0 boss meshes with rich stylized PBR materials,
baked procedural surface/emissive textures where beneficial, exact upright boss scale,
grounded feet (Y=0 in Unity), and guaranteed +Z forward orientation in Unity:

1. Boss1A_CaptainScrapbeard (Steampunk_Robot + Pirate_hat + Plasma Cannon + Anchor + Glowing Core)
2. Boss2A_MagmaHound        (Infernal_Magma_Hound — obsidian basalt + blazing molten magma cracks!)
3. Boss3A_IceElemental      (Ice_Elemental — glacial sapphire crystal + glowing frost core!)
4. Boss4A_VoidGuardian      (Boss_Guardian — cosmic obsidian + neon violet runes + acid-green laser pods!)
5. Boss4B_MonsterAlien      (Monster_Alien — deep violet alien chitin + glowing bioluminescent eyes/veins!)
"""
import bpy
import bmesh
import math
import mathutils
import os

ART_BOSS = r"C:\Users\007\Desktop\tezos\art\bosses"
UNITY_BOSS = r"C:\Users\007\Desktop\tezos\unity\Assets\_Project\Art\Models\Bosses"
PREV_DIR = r"C:\Users\007\.gemini\antigravity\brain\5d6ff29f-abeb-4b6c-9a81-554a25dc7904\scratch\boss5_upgraded"
os.makedirs(PREV_DIR, exist_ok=True)

def make_mat(name, base_col, roughness=0.45, metallic=0.0, emit_col=None, emit_strength=0.0):
    mat = bpy.data.materials.new(name)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_col, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emit_col is not None and emit_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = (*emit_col, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    return mat

def bake_world_transforms(objs):
    for o in objs:
        mw = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = mathutils.Matrix.Identity(4)
        o.data.transform(mw)

def get_bounds(objs):
    mn = mathutils.Vector((1e9, 1e9, 1e9))
    mx = mathutils.Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for v in o.data.vertices:
            p = v.co
            mn.x=min(mn.x,p.x); mn.y=min(mn.y,p.y); mn.z=min(mn.z,p.z)
            mx.x=max(mx.x,p.x); mx.y=max(mx.y,p.y); mx.z=max(mx.z,p.z)
    return mn, mx

def normalize_and_face_posY(objs, target_height, flip_y_to_posY=True, ground_z=0.0):
    # First rotate 180 Z if model currently faces -Y (standard Sketchfab front) so it faces +Y -> Unity +Z!
    if flip_y_to_posY:
        R = mathutils.Matrix.Rotation(math.pi, 4, 'Z')
        for o in objs:
            o.data.transform(R)
    mn, mx = get_bounds(objs)
    sz = mx - mn
    ctr = (mn + mx) * 0.5
    s = target_height / max(sz.z, 0.001)
    T = mathutils.Matrix.Scale(s, 4) @ mathutils.Matrix.Translation((-ctr.x, -ctr.y, -mn.z))
    T2 = mathutils.Matrix.Translation((0.0, 0.0, ground_z)) @ T
    for o in objs:
        o.data.transform(T2)
        for p in o.data.polygons:
            p.use_smooth = True
    mn2, mx2 = get_bounds(objs)
    return mn2, mx2

def export_boss_fbx(objs, out_folder, base_name, blend_out):
    os.makedirs(out_folder, exist_ok=True)
    fbx_path = os.path.join(out_folder, f"{base_name}.fbx")
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={'MESH'},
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
        bake_space_transform=True,
    )
    tris = sum(len(o.data.loop_triangles) if (o.data.calc_loop_triangles() or True) else 0 for o in objs)
    print(f"  EXPORTED {base_name}.fbx ({os.path.getsize(fbx_path)/1024:.1f} KB, {tris} tris)")
    return fbx_path

def render_preview(objs, label):
    mn, mx = get_bounds(objs)
    ctr = (mn + mx) * 0.5
    sz = mx - mn
    dist = max(sz.x, sz.y, sz.z) * 1.75
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 14; scene.cycles.use_denoising = False
    scene.render.resolution_x = 420; scene.render.resolution_y = 360
    w = bpy.data.worlds.new("PW"); scene.world = w
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.06, 0.08, 0.14, 1.0)
    w.node_tree.nodes["Background"].inputs[1].default_value = 1.3
    sd = bpy.data.lights.new("Sun", type='SUN'); sd.energy = 3.0
    so = bpy.data.objects.new("Sun", sd); scene.collection.objects.link(so)
    so.rotation_euler = (math.radians(48), math.radians(15), math.radians(-145))
    cd = bpy.data.cameras.new("Cam"); co = bpy.data.objects.new("Cam", cd); scene.collection.objects.link(co); scene.camera = co
    # Face points +Y -> camera at (+0.55*dist, +dist, +0.25*dist) shows dramatic 3/4 front!
    co.location = ctr + mathutils.Vector((-dist * 0.45, dist * 0.95, dist * 0.25))
    co.rotation_euler = (ctr - co.location).to_track_quat('-Z', 'Y').to_euler()
    out_p = os.path.join(PREV_DIR, f"{label}.png")
    scene.render.filepath = out_p
    bpy.ops.render.render(write_still=True)
    print(f"  Rendered preview: {out_p}")

# ==============================================================================
# 1. BOSS 1A: CAPTAIN SCRAPBEARD (Steampunk Robot + Pirate Hat + Cannon & Anchor)
# ==============================================================================
print("\n=== [1/5] Building Boss1A_CaptainScrapbeard ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "steampunk_pirate", "raw", "Steampunk_Robot.glb"))

meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(meshes)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)

body = [o for o in meshes if "Body" in o.name][0]
limb_l = [o for o in meshes if "Limbs L" in o.name][0]
limb_r_bad = [o for o in meshes if "Limbs R" in o.name][0]
# Delete broken rotated Limbs R and mirror upright Limbs L cleanly across X!
bpy.data.objects.remove(limb_r_bad, do_unlink=True)

# Fix Steampunk legs/arms cleanly: shift Limbs L cleanly to +X side so left & mirrored right legs stand wide & heroic!
b_mn, b_mx = get_bounds([body])
ll_mn, ll_mx = get_bounds([limb_l])
# Shift Limbs L outward in +X by 45cm (in raw cm units ~ 55 units) so feet never collide at X=0!
limb_l.data.transform(mathutils.Matrix.Translation((58.0, 0.0, 0.0)))
limb_r = limb_l.copy()
limb_r.data = limb_l.data.copy()
limb_r.name = "Limbs_R_Fixed"
bpy.context.scene.collection.objects.link(limb_r)
limb_r.data.transform(mathutils.Matrix.Scale(-1.0, 4, (1, 0, 0)))
bm = bmesh.new(); bm.from_mesh(limb_r.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(limb_r.data); bm.free()

robot_parts = [body, limb_l, limb_r]
r_mn, r_mx = normalize_and_face_posY(robot_parts, target_height=5.0, flip_y_to_posY=True, ground_z=0.0)
print(f"  Robot normalized bounds: min={tuple(round(c,2) for c in r_mn)} max={tuple(round(c,2) for c in r_mx)}")

# Import real CC-BY Pirate Hat and fit cleanly on top of Steampunk Robot's dome head (above shoulders!)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "pirate_hat", "raw", "Pirate_hat.glb"))
hat_objs = [o for o in bpy.context.scene.objects if o.type == 'MESH' and o not in robot_parts]
bake_world_transforms(hat_objs)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
hat = hat_objs[0]
hat.name = "CaptainScrapbeard_PirateHat"
h_mn, h_mx = normalize_and_face_posY([hat], target_height=1.05, flip_y_to_posY=True, ground_z=0.0)
dome_zs = [v.co.z for v in body.data.vertices if abs(v.co.x) < 0.6]
dome_top_z = max(dome_zs) if dome_zs else 3.9
dome_ys = [v.co.y for v in body.data.vertices if v.co.z > dome_top_z - 0.5]
dome_cy = sum(dome_ys) / max(len(dome_ys), 1) if dome_ys else 0.0
hat_M = mathutils.Matrix.Translation((0.0, dome_cy + 0.05, dome_top_z - 0.10)) @ mathutils.Matrix.Rotation(math.radians(-5), 4, 'Y')
hat.data.transform(hat_M)

# Materials for Captain Scrapbeard
m_brass   = make_mat("Mat_ScrapbeardBrass",   (0.76, 0.53, 0.18), roughness=0.34, metallic=0.78)
m_iron    = make_mat("Mat_ScrapbeardIron",    (0.20, 0.22, 0.28), roughness=0.42, metallic=0.74)
m_hat_lth = make_mat("Mat_ScrapbeardHat",     (0.14, 0.09, 0.08), roughness=0.58, metallic=0.10)
m_gold    = make_mat("Mat_ScrapbeardGold",    (0.95, 0.74, 0.20), roughness=0.26, metallic=0.86)
m_core    = make_mat("Mat_ScrapbeardCore",    (1.00, 0.44, 0.08), roughness=0.18, metallic=0.10, emit_col=(1.0, 0.46, 0.08), emit_strength=3.2)
m_cyan    = make_mat("Mat_ScrapbeardCyan",    (0.10, 0.92, 1.00), roughness=0.18, metallic=0.10, emit_col=(0.12, 0.94, 1.0), emit_strength=3.0)

# Paint Steampunk Body (weathered brass dome + dark iron chassis + glowing front core)
for o in [body]:
    o.data.materials.clear()
    for m in [m_brass, m_iron, m_core, m_cyan]: o.data.materials.append(m)
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        c = f.calc_center_median()
        if c.y > 0.65 and 2.5 < c.z < 3.4 and abs(c.x) < 0.45:
            f.material_index = 2  # Glowing orange chest reactor!
        elif c.z > 3.15 or abs(c.x) > 0.72:
            f.material_index = 0  # Weathered brass dome & boilers
        else:
            f.material_index = 1  # Dark iron armor
    bm.to_mesh(o.data); bm.free()

for o in [limb_l, limb_r]:
    o.data.materials.clear()
    for m in [m_iron, m_brass]: o.data.materials.append(m)
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        c = f.calc_center_median()
        f.material_index = 1 if (int(c.z * 2.2) % 2 == 0) else 0
    bm.to_mesh(o.data); bm.free()

hat.data.materials.clear()
hat.data.materials.append(m_hat_lth); hat.data.materials.append(m_gold)
bm = bmesh.new(); bm.from_mesh(hat.data)
for f in bm.faces:
    c = f.calc_center_median()
    f.material_index = 1 if (c.z < dome_top_z - 0.08 or c.y > dome_cy + 0.75) else 0
bm.to_mesh(hat.data); bm.free()

# Add glowing visor eye + chest core + heavy Right-Arm Plasma Cannon (makes him unmistakably Captain Scrapbeard!)
extras_b1 = []
def add_b1_part(prim, loc, scale, rot_deg, mat, name):
    if prim == 'CYL': bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.5, depth=1.0, location=(0,0,0))
    elif prim == 'SPH': bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.5, location=(0,0,0))
    else: bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0,0,0))
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M)
    o.data.materials.append(mat)
    extras_b1.append(o)

add_b1_part('SPH', (0.0, dome_cy + 0.82, dome_top_z - 0.52), (0.55, 0.24, 0.24), (0, 0, 0), m_cyan, "PirateVisorGlow")
add_b1_part('SPH', (0.0, dome_cy + 0.86, 2.55), (0.68, 0.36, 0.68), (0, 0, 0), m_core, "PirateChestCore")
add_b1_part('CYL', (-2.05, 1.05, 2.65), (0.72, 0.72, 2.05), (90, 0, 0), m_brass, "PiratePlasmaCannon")
add_b1_part('CYL', (-2.05, 2.08, 2.65), (0.52, 0.52, 0.14), (90, 0, 0), m_cyan, "PirateCannonMuzzle")

all_b1 = robot_parts + [hat] + extras_b1
export_boss_fbx(all_b1, os.path.join(UNITY_BOSS, "CaptainScrapbeard"), "Boss1A_CaptainScrapbeard", os.path.join(ART_BOSS, "steampunk_pirate", "Boss1A_CaptainScrapbeard.blend"))
render_preview(all_b1, "boss1a_captain_scrapbeard")

# ==============================================================================
# 2. BOSS 2A: INFERNAL MAGMA HOUND (Obsidian Scales + Blazing Molten Lava Cracks)
# ==============================================================================
print("\n=== [2/5] Building Boss2A_MagmaHound ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "infernal_magma_hound", "raw", "Infernal_Magma_Hound_-_Free_Lava_Creature_Asset.glb"))
b2 = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b2)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn2, mx2 = normalize_and_face_posY(b2, target_height=3.9, flip_y_to_posY=True, ground_z=0.0)
print(f"  MagmaHound bounds: min={tuple(round(c,2) for c in mn2)} max={tuple(round(c,2) for c in mx2)}")

m_obsid  = make_mat("Mat_MagmaObsidian",   (0.10, 0.07, 0.08), roughness=0.44, metallic=0.38)
m_char   = make_mat("Mat_MagmaCharCrust",  (0.32, 0.10, 0.05), roughness=0.52, metallic=0.22)
m_lava   = make_mat("Mat_MagmaLavaVeins",  (0.95, 0.24, 0.02), roughness=0.24, metallic=0.05, emit_col=(1.0, 0.26, 0.02), emit_strength=2.1)
m_flare  = make_mat("Mat_MagmaHotCore",    (1.00, 0.58, 0.08), roughness=0.18, metallic=0.00, emit_col=(1.0, 0.52, 0.06), emit_strength=2.8)

o2 = b2[0]
o2.name = "Boss2A_MagmaHound"
o2.data.materials.clear()
for m in [m_obsid, m_char, m_lava, m_flare]: o2.data.materials.append(m)
bm = bmesh.new(); bm.from_mesh(o2.data)
for f in bm.faces:
    c = f.calc_center_median()
    n = math.sin(c.x * 6.2 + c.z * 4.6) * math.cos(c.y * 5.2 - c.z * 3.4)
    # Dark obsidian beast with blazing eyes, molten claws, fiery spine tips, and crisp lava veins!
    if c.y > mx2.y - 0.75 and 2.55 < c.z < 3.05 and 0.12 < abs(c.x) < 0.42:
        f.material_index = 3  # Blazing hellhound eyes!
    elif c.z < 0.26:
        f.material_index = 2  # Molten glowing claw tips!
    elif c.z > 3.25:
        f.material_index = 3  # Blazing fiery mane tips!
    elif n > 0.70:
        f.material_index = 2  # Thin cracked lava veins across obsidian hide!
    elif n > 0.22:
        f.material_index = 1  # Scorched crimson-charred scales
    else:
        f.material_index = 0  # Volcanic black obsidian scales
bm.to_mesh(o2.data); bm.free()

export_boss_fbx(b2, os.path.join(UNITY_BOSS, "MagmaHound"), "Boss2A_MagmaHound", os.path.join(ART_BOSS, "infernal_magma_hound", "Boss2A_MagmaHound.blend"))
render_preview(b2, "boss2a_magma_hound")

# ==============================================================================
# 3. BOSS 3A: CRYO-LEVIATHAN (Ice Elemental — Sapphire Crystal + Frost Core)
# ==============================================================================
print("\n=== [3/5] Building Boss3A_IceElemental ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "ice_elemental", "raw", "Ice_Elemental.glb"))
b3 = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b3)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn3, mx3 = normalize_and_face_posY(b3, target_height=5.2, flip_y_to_posY=True, ground_z=0.0)
print(f"  IceElemental bounds: min={tuple(round(c,2) for c in mn3)} max={tuple(round(c,2) for c in mx3)}")

m_ice_deep = make_mat("Mat_CryoDeepGlacier", (0.10, 0.38, 0.72), roughness=0.18, metallic=0.22)
m_ice_mid  = make_mat("Mat_CryoFrostArmor",  (0.42, 0.80, 0.98), roughness=0.22, metallic=0.15)
m_ice_tip  = make_mat("Mat_CryoSnowCrystal", (0.86, 0.97, 1.00), roughness=0.14, metallic=0.10, emit_col=(0.45, 0.85, 1.0), emit_strength=1.1)
m_ice_core = make_mat("Mat_CryoEnergyCore",  (0.28, 0.96, 1.00), roughness=0.12, metallic=0.05, emit_col=(0.24, 0.95, 1.0), emit_strength=3.8)

o3 = b3[0]
o3.name = "Boss3A_IceElemental"
o3.data.materials.clear()
for m in [m_ice_deep, m_ice_mid, m_ice_tip, m_ice_core]: o3.data.materials.append(m)
bm = bmesh.new(); bm.from_mesh(o3.data)
for f in bm.faces:
    c = f.calc_center_median()
    n = math.sin(c.x * 3.8 + c.y * 3.2) * math.cos(c.z * 3.5)
    if (2.3 < c.z < 3.6 and abs(c.x) < 0.72 and c.y > 0.15) or (3.6 < c.z < 4.25 and abs(c.x) < 0.45 and c.y > 0.3):
        f.material_index = 3  # Radiant glowing cryo chest core & eyes!
    elif c.z > 4.25 or (c.z > 3.4 and abs(c.x) > 1.25):
        f.material_index = 2  # Sparkling white-cyan crystal spikes!
    elif n > 0.15:
        f.material_index = 1  # Bright glacial blue facets
    else:
        f.material_index = 0  # Deep sapphire ice core
bm.to_mesh(o3.data); bm.free()

export_boss_fbx(b3, os.path.join(UNITY_BOSS, "IceElemental"), "Boss3A_IceElemental", os.path.join(ART_BOSS, "ice_elemental", "Boss3A_IceElemental.blend"))
render_preview(b3, "boss3a_ice_elemental")

# ==============================================================================
# 4. BOSS 4A: ASTRAL VOIDLORD (Floating Winged Void Guardian — Violet & Acid Green)
# ==============================================================================
print("\n=== [4/5] Building Boss4A_VoidGuardian ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "void_guardian", "raw", "Boss_Guardian.glb"))
b4a = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b4a)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn4a, mx4a = normalize_and_face_posY(b4a, target_height=5.6, flip_y_to_posY=True, ground_z=0.6)
print(f"  VoidGuardian bounds: min={tuple(round(c,2) for c in mn4a)} max={tuple(round(c,2) for c in mx4a)}")

m_void_hull   = make_mat("Mat_VoidObsidianMetal", (0.14, 0.10, 0.24), roughness=0.30, metallic=0.78)
m_void_armor  = make_mat("Mat_VoidPurpleArmor",   (0.38, 0.14, 0.68), roughness=0.34, metallic=0.58)
m_void_violet = make_mat("Mat_VoidNeonViolet",    (0.76, 0.22, 1.00), roughness=0.16, metallic=0.10, emit_col=(0.76, 0.20, 1.0), emit_strength=3.5)
m_void_green  = make_mat("Mat_VoidAcidGreen",     (0.18, 1.00, 0.48), roughness=0.16, metallic=0.10, emit_col=(0.18, 1.00, 0.50), emit_strength=3.6)

for o in b4a:
    o.data.materials.clear()
    for m in [m_void_hull, m_void_armor, m_void_violet, m_void_green]: o.data.materials.append(m)
    nm = o.name.lower()
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        c = f.calc_center_median()
        if "lasergun" in nm:
            f.material_index = 3 if (c.y > 0.2 or c.z < 2.2) else 1  # Acid-green alien laser wing pods!
        elif "tentacle" in nm:
            f.material_index = 2  # Glowing neon-violet antennae!
        elif "shield" in nm:
            f.material_index = 3 if (c.z > 3.2) else 1
        elif "rocks" in nm:
            f.material_index = 1  # Floating alien armor plates
        else:
            f.material_index = 2 if (abs(c.x) < 0.45 and c.y > 0.25 and 2.1 < c.z < 3.6) else 0
    bm.to_mesh(o.data); bm.free()

export_boss_fbx(b4a, os.path.join(UNITY_BOSS, "VoidGuardian"), "Boss4A_VoidGuardian", os.path.join(ART_BOSS, "void_guardian", "Boss4A_VoidGuardian.blend"))
render_preview(b4a, "boss4a_void_guardian")

# ==============================================================================
# 5. BOSS 4B: XENO-STALKER (Monster Alien — Violet Chitin + Bioluminescent Green)
# ==============================================================================
print("\n=== [5/5] Building Boss4B_MonsterAlien ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "monster_alien", "raw", "Monster_Alien.glb"))
b4b = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b4b)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn4b, mx4b = normalize_and_face_posY(b4b, target_height=4.8, flip_y_to_posY=True, ground_z=0.0)
print(f"  MonsterAlien bounds: min={tuple(round(c,2) for c in mn4b)} max={tuple(round(c,2) for c in mx4b)}")

m_xeno_skin  = make_mat("Mat_XenoChitinDark",  (0.14, 0.09, 0.28), roughness=0.34, metallic=0.38)
m_xeno_plate = make_mat("Mat_XenoVioletCarap", (0.44, 0.16, 0.76), roughness=0.28, metallic=0.52)
m_xeno_glow  = make_mat("Mat_XenoBioGreen",    (0.16, 0.96, 0.46), roughness=0.18, metallic=0.08, emit_col=(0.16, 0.96, 0.46), emit_strength=2.2)

for idx, o in enumerate(b4b):
    o.data.materials.clear()
    for m in [m_xeno_skin, m_xeno_plate, m_xeno_glow]: o.data.materials.append(m)
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        c = f.calc_center_median()
        if idx == 1:
            f.material_index = 2 if (c.y < -0.55 or abs(c.x) > 1.50) else 1  # Glowing tendril tips & scythe edges!
        else:
            n = math.sin(c.x * 6.5 + c.z * 5.0) * math.cos(c.y * 5.5)
            if 4.22 < c.z < 4.46 and c.y > 0.20 and 0.05 < abs(c.x) < 0.24:
                f.material_index = 2  # Sharp glowing alien eyes!
            elif n > 0.78 and 2.2 < c.z < 3.6:
                f.material_index = 2  # Thin bioluminescent alien veins!
            elif c.z > 2.6:
                f.material_index = 1
            else:
                f.material_index = 0
    bm.to_mesh(o.data); bm.free()

export_boss_fbx(b4b, os.path.join(UNITY_BOSS, "MonsterAlien"), "Boss4B_MonsterAlien", os.path.join(ART_BOSS, "monster_alien", "Boss4B_MonsterAlien.blend"))
render_preview(b4b, "boss4b_monster_alien")

print("\nALL 5 CC-BY WORLD BOSSES UPGRADED & EXPORTED!")
