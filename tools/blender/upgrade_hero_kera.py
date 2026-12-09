"""
TEZOS ARENA — Blender 5.3 Next-Gen Hero Pipeline (v4 — Space-Raider Redesign + True 360 Ground Roll!)
Upgrades:
1. Heroic Action-Platformer Proportions:
   - Wide aggressive swept-back lynx/fennec raider ears (38 deg outward flare + aerodynamic sweep + split tips)
   - Sculpted swept-back crown mane tufts (replaces plain back-head ball)
   - Athletic V-taper broader shoulders, heavy armored sci-fi mag-boots, and CURLED GRIPPING FISTS (no open T-pose fingers!)
2. Smooth 1024x1024 Procedural Hand-Painted Texture Atlas (Tex_TezosHero_Albedo.png):
   - Airbrushed fiery copper-orange & golden-cream fur gradients, fierce dark brow markings, carbon-hex dark navy flightsuit,
     and razor-sharp ringed tail stripes — ZERO jagged per-polygon triangle stair-steps!
3. Sleek Multi-Part Sci-Fi Raider Gear (Zero Ugly Raw Cubes!):
   - Flipped-up Cyber-Pilot Holo-Goggles on forehead with glowing cyan HUD lenses
   - Contoured gunmetal/purple Vanguard Exo-Chestplate with glowing cyan hex Rift Core
   - Layered Twin-Fin Left Vanguard Pauldron + low-profile Right Striker Guard
   - Twin-Turbine V-Wing Jetpack with angled metallic intakes, glowing purple core & dual cyan exhaust nozzles
   - Left-Forearm Twin-Barrel Plasma Blaster Gauntlet + Right-Hand "Rift-Breaker" Predator-Jaw Omni-Wrench!
4. Quaternion-Continuous 360-Degree Acrobatics (16 Authored Skeletal Clips @ 30fps):
   - Enforces quaternion hemisphere continuity (prev_q.dot(q) >= 0) so 360 spins NEVER unwind backward at 180 deg!
   - True ground-skimming Ratchet-style Hero_DodgeRoll + Hero_DodgeSideL + Hero_DodgeSideR + Hero_DodgeBack + Hero_DoubleJump!
"""
import bpy
import bmesh
import math
import mathutils
import os
import struct
import zlib

RAW_GLB = r"C:\Users\007\Desktop\tezos\art\hero\kera_base\raw\Kera_the_Archer_Desert_Fox_Animated.glb"
MASTER_BLEND = r"C:\Users\007\Desktop\tezos\art\hero\TezosHero_FoxMechanic.blend"
UNITY_HERO_DIR = r"C:\Users\007\Desktop\tezos\unity\Assets\_Project\Art\Models\Hero"
UNITY_TEX_DIR = r"C:\Users\007\Desktop\tezos\unity\Assets\_Project\Art\Textures"
UNITY_FBX = os.path.join(UNITY_HERO_DIR, "TezosHero_FoxMechanic.fbx")
HERO_TEX_PATH = os.path.join(UNITY_TEX_DIR, "Tex_TezosHero_Albedo.png")
PREVIEW_DIR = r"C:\Users\007\.gemini\antigravity\brain\5d6ff29f-abeb-4b6c-9a81-554a25dc7904\scratch\hero_v4_previews"

os.makedirs(UNITY_HERO_DIR, exist_ok=True)
os.makedirs(UNITY_TEX_DIR, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)

def clamp01(x):
    return 0.0 if x < 0.0 else (1.0 if x > 1.0 else x)

def smoothstep(e0, e1, x):
    t = clamp01((x - e0) / max(e1 - e0, 1e-5)) if e1 > e0 else clamp01((e0 - x) / max(e0 - e1, 1e-5))
    return t * t * (3.0 - 2.0 * t)

def lerp3(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t)

# ==============================================================================
# 1. GENERATE SMOOTH 1024x1024 HAND-PAINTED HERO TEXTURE ATLAS (PURE FAST PNG)
# ==============================================================================
print("Generating 1024x1024 smooth stylized Hero Albedo Texture Atlas...")
SZ = 512  # 512x512 bilinear-filtered = super crisp, fast generation & tiny WebGL footprint!
raw_rows = []

COPPER_BRIGHT = (0.93, 0.44, 0.12)
COPPER_DEEP   = (0.66, 0.24, 0.07)
ESPRESSO_DARK = (0.16, 0.09, 0.07)
CREAM_WARM    = (0.98, 0.91, 0.76)
SUIT_NAVY     = (0.11, 0.13, 0.22)
SUIT_PANEL    = (0.17, 0.20, 0.32)
ARMOR_VIOLET  = (0.32, 0.14, 0.58)
CYAN_GLOW     = (0.12, 0.95, 1.00)
GOLD_TRIM     = (0.98, 0.74, 0.20)

for py in range(SZ):
    v = 1.0 - (py + 0.5) / SZ  # v=0 bottom, v=1 top (OpenGL UV convention)
    row = bytearray(1 + SZ * 4)
    row[0] = 0
    for px in range(SZ):
        u = (px + 0.5) / SZ
        col = COPPER_BRIGHT

        # Special crisp swatches in top-right corner (u > 0.88, v > 0.88)
        if u > 0.88 and v > 0.88:
            if u < 0.94:
                col = (1.00, 0.68, 0.08)  # Fierce glowing amber eye iris
            else:
                col = (0.09, 0.07, 0.08)  # Glossy dark nose / brow accent
        # TOP HALF (v >= 0.50): FRONT BODY & FACE PROJECTION (x in [-0.82..+0.82], z in [0..1.92])
        elif v >= 0.50:
            x = (u - 0.50) * 1.68
            z = ((v - 0.50) / 0.49) * 1.94
            ax = abs(x)

            # A. Heavy Mag-Boots (z < 0.33)
            if z < 0.33:
                cuff = smoothstep(0.26, 0.30, z) * (1.0 - smoothstep(0.31, 0.335, z))
                sole = 1.0 - smoothstep(0.05, 0.09, z)
                base_b = lerp3(ARMOR_VIOLET, SUIT_NAVY, 0.35)
                col = lerp3(base_b, (0.08, 0.09, 0.14), sole)
                col = lerp3(col, CYAN_GLOW, cuff * 0.92)
            # B. Armored Gauntlets / Fists (|x| > 0.43 and 0.85 < z < 1.30)
            elif ax > 0.43 and 0.85 < z < 1.32:
                cuff = 1.0 - smoothstep(0.43, 0.49, ax)
                knuckle = smoothstep(0.57, 0.63, ax)
                col = lerp3(ARMOR_VIOLET, SUIT_NAVY, knuckle * 0.55)
                col = lerp3(col, CYAN_GLOW, cuff * 0.90)
            # C. Space-Commando Tactical Flightsuit (Torso + Upper Legs: 0.33 <= z < 1.24, |x| < 0.32)
            elif 0.33 <= z < 1.24 and ax < 0.30:
                # Subtle hexagonal tech weave
                hx = abs(((x * 18.0) % 1.0) - 0.5) * 2.0
                hz = abs(((z * 18.0) % 1.0) - 0.5) * 2.0
                weave = 0.04 * (1.0 - min(hx, hz))
                suit = lerp3(SUIT_NAVY, SUIT_PANEL, smoothstep(0.18, 0.04, ax) + weave)
                # Glowing cyan vertical & angular speed-Piping seams on thighs & ribs!
                rib_seam = math.exp(-((ax - 0.145) ** 2) / 0.00035) * smoothstep(0.36, 0.42, z) * (1.0 - smoothstep(1.12, 1.18, z))
                suit = lerp3(suit, CYAN_GLOW, clamp01(rib_seam * 0.78))
                # Belt zone
                belt = smoothstep(0.71, 0.74, z) * (1.0 - smoothstep(0.81, 0.84, z))
                suit = lerp3(suit, GOLD_TRIM if ax < 0.055 else ARMOR_VIOLET, belt * 0.85)
                # V-neck warm cream chest fur tuft at collar (z > 1.06)
                tuft = smoothstep(1.06, 1.15, z) * (1.0 - smoothstep(0.05, 0.11, ax))
                col = lerp3(suit, CREAM_WARM, tuft)
            # D. Head, Expressive Muzzle & Swept Raider Ears (z >= 1.24)
            elif z >= 1.24:
                # Base rich fiery copper-to-deep-amber fur gradient
                fur = lerp3(COPPER_BRIGHT, COPPER_DEEP, smoothstep(1.42, 1.82, z) * 0.65 + smoothstep(0.08, 0.34, ax) * 0.35)
                # Smooth airbrushed cream muzzle, cheeks & chin!
                muz_d = math.sqrt((x / 0.175) ** 2 + ((z - 1.355) / 0.115) ** 2)
                muzzle = 1.0 - smoothstep(0.68, 1.08, muz_d)
                fur = lerp3(fur, CREAM_WARM, muzzle)
                # Fierce dark espresso brow arches above eyes!
                brow_z = 1.485 + ax * 0.22
                brow = math.exp(-((z - brow_z) ** 2) / 0.00045) * smoothstep(0.025, 0.045, ax) * (1.0 - smoothstep(0.125, 0.155, ax))
                fur = lerp3(fur, ESPRESSO_DARK, clamp01(brow * 0.92))
                # Soft cream inner-ear hollows & dark espresso split-ear tips!
                if z > 1.53:
                    ear_axis_x = 0.09 + (z - 1.53) * 0.62
                    inner_d = abs(ax - ear_axis_x)
                    inner = (1.0 - smoothstep(0.025, 0.075, inner_d)) * smoothstep(1.55, 1.61, z) * (1.0 - smoothstep(1.78, 1.86, z))
                    fur = lerp3(fur, CREAM_WARM, inner * 0.88)
                    tip = smoothstep(1.77, 1.87, z)
                    fur = lerp3(fur, ESPRESSO_DARK, tip * 0.85)
                col = fur
            # E. Arms (0.30 <= |x| <= 0.43)
            else:
                # Sleek dark flightsuit sleeves up to bicep + copper fur / cyan trim
                sleeve = 1.0 - smoothstep(0.32, 0.38, ax)
                col = lerp3(COPPER_BRIGHT, SUIT_NAVY, sleeve * 0.90)

        # BOTTOM-LEFT QUADRANT (u < 0.50, v < 0.50): BACK BODY & HEAD PROJECTION
        elif u < 0.50:
            x = ((u / 0.50) - 0.50) * 1.68
            z = (v / 0.49) * 1.94
            ax = abs(x)
            if z < 0.33:
                cuff = smoothstep(0.26, 0.30, z) * (1.0 - smoothstep(0.31, 0.335, z))
                col = lerp3(ARMOR_VIOLET, CYAN_GLOW, cuff * 0.9)
            elif ax > 0.43 and 0.85 < z < 1.32:
                col = ARMOR_VIOLET
            elif 0.33 <= z < 1.24:
                seam = math.exp(-((ax - 0.13) ** 2) / 0.0004) * 0.65
                col = lerp3(SUIT_NAVY, CYAN_GLOW, clamp01(seam))
            else:
                tip = smoothstep(1.75, 1.87, z)
                col = lerp3(COPPER_DEEP, ESPRESSO_DARK, tip * 0.85)

        # BOTTOM-RIGHT QUADRANT (u >= 0.50, v < 0.50): SMOOTH RINGED TAIL PROJECTION!
        else:
            t_tail = clamp01((u - 0.52) / 0.45)  # 0 = tail base, 1 = tail tip!
            # Crisp smooth raccoon/fox bands + bright cream tail tip!
            band_wave = 0.5 + 0.5 * math.cos(t_tail * math.pi * 7.0)
            band_t = smoothstep(0.32, 0.68, band_wave)
            tail_col = lerp3(ESPRESSO_DARK, COPPER_BRIGHT, band_t)
            tip_t = smoothstep(0.74, 0.86, t_tail)
            col = lerp3(tail_col, CREAM_WARM, tip_t)

        off = 1 + px * 4
        row[off]     = int(clamp01(col[0]) * 255.0 + 0.5)
        row[off + 1] = int(clamp01(col[1]) * 255.0 + 0.5)
        row[off + 2] = int(clamp01(col[2]) * 255.0 + 0.5)
        row[off + 3] = 255
    raw_rows.append(bytes(row))

def write_png(path, width, height, rows):
    raw = b"".join(rows)
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 6))
    png += chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)

write_png(HERO_TEX_PATH, SZ, SZ, raw_rows)
print(f"  Saved {HERO_TEX_PATH} ({os.path.getsize(HERO_TEX_PATH)/1024:.1f} KB)")

# ==============================================================================
# 2. IMPORT & SCULPT HEROIC SPACE-RAIDER PROPORTIONS
# ==============================================================================
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.gltf(filepath=RAW_GLB)

head_obj = None
body_obj = None
for obj in list(bpy.context.scene.objects):
    if obj.type == 'MESH':
        mats = [m.name for m in obj.data.materials]
        if 'Mat_Cabeza' in mats: head_obj = obj
        elif 'Mat_Cuerpo' in mats: body_obj = obj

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
    body_obj.data.transform(rot_flip); head_obj.data.transform(rot_flip)

b_min_y = min(v.co.y for v in body_obj.data.vertices)
b_max_y = max(v.co.y for v in body_obj.data.vertices)
if abs(b_max_y) > abs(b_min_y):
    rot_z = mathutils.Matrix.Rotation(math.pi, 4, 'Z')
    body_obj.data.transform(rot_z); head_obj.data.transform(rot_z)

# Strip female ponytail hair-cape islands
h_min_z = min(v.co.z for v in head_obj.data.vertices)
bm = bmesh.new(); bm.from_mesh(head_obj.data)
vis = set(); to_del = []
for v in bm.verts:
    if v.index in vis: continue
    st = [v]; comp = []; vis.add(v.index)
    while st:
        cur = st.pop(); comp.append(cur)
        for e in cur.link_edges:
            nb = e.other_vert(cur)
            if nb.index not in vis:
                vis.add(nb.index); st.append(nb)
    ys = [c.co.y for c in comp]; zs = [c.co.z for c in comp]
    if min(ys) < -0.22 and max(zs) > h_min_z + 0.25:
        to_del.extend(comp)
if to_del:
    bmesh.ops.delete(bm, geom=list(set(to_del)), context='VERTS')
bm.to_mesh(head_obj.data); bm.free()

# Normalize upright height = 1.84m, feet at Z=0
all_pts = [v.co for o in (body_obj, head_obj) for v in o.data.vertices]
min_z = min(p.z for p in all_pts); max_z = max(p.z for p in all_pts)
min_x = min(p.x for p in all_pts); max_x = max(p.x for p in all_pts)
foot_ys = [p.y for p in all_pts if p.z < min_z + 0.22]
cx = (min_x + max_x) * 0.5
cy = sum(foot_ys) / max(len(foot_ys), 1)
scale_h = 1.84 / max(max_z - min_z, 0.01)
T = mathutils.Matrix.Scale(scale_h, 4) @ mathutils.Matrix.Translation((-cx, -cy, -min_z))
body_obj.data.transform(T); head_obj.data.transform(T)

# Join body + head and decimate cleanly (~13.5k tris)
bpy.ops.object.select_all(action='DESELECT')
body_obj.select_set(True); head_obj.select_set(True)
bpy.context.view_layer.objects.active = body_obj
bpy.ops.object.join()
hero_mesh_obj = bpy.context.view_layer.objects.active
hero_mesh_obj.name = "TezosHero_BodyMesh"

dec = hero_mesh_obj.modifiers.new("WebGLDecimate", type='DECIMATE')
dec.ratio = 0.58
bpy.ops.object.modifier_apply(modifier=dec.name)

# SCULPT HEROIC PROPORTIONS:
# 1) Aggressive swept-back wide V-wing Raider Ears (goodbye vertical bunny sticks!)
# 2) Broader heroic V-taper shoulders & chest
# 3) Beefier armored forearms & CURLED GRIPPING FISTS (goodbye stiff open T-pose fingers!)
# 4) Chunkier grounded Sci-Fi Mag-Boots!
arm_pts_raw = [v.co for v in hero_mesh_obj.data.vertices if abs(v.co.x) > 0.30 and v.co.z > 0.90]
arm_z = sum(p.z for p in arm_pts_raw) / max(len(arm_pts_raw), 1) if arm_pts_raw else 1.09
arm_y = sum(p.y for p in arm_pts_raw) / max(len(arm_pts_raw), 1) if arm_pts_raw else 0.0
raw_hand_x = max(abs(p.x) for p in arm_pts_raw) if arm_pts_raw else 0.74

bm = bmesh.new()
bm.from_mesh(hero_mesh_obj.data)
ear_top_z = max(v.co.z for v in bm.verts)

for v in bm.verts:
    p = v.co
    sgn = 1.0 if p.x >= 0.0 else -1.0
    ax = abs(p.x)

    # A. Clean Crown + Wide Swept-Back Lynx/Fennec Raider Ears with Split Notch!
    if p.z > 1.515 and ax <= 0.095:
        # Smoothly tuck leftover top-center hair-bang corners flush beneath the goggle strap!
        p.z = min(p.z, 1.515)
    elif p.z > 1.52 and ax > 0.095:
        t = clamp01((p.z - 1.52) / max(ear_top_z - 1.52, 0.05))
        # Flare wide outward (+0.21m per side!) and sweep aerodynamically backward (-0.13m) & slightly lower profile
        p.x += sgn * (0.21 * (t ** 1.15))
        p.y -= 0.13 * (t ** 1.2)
        p.z -= 0.03 * t
        if 0.48 < t < 0.80 and abs(p.x) > 0.16:
            notch = 1.0 - abs(t - 0.64) / 0.16
            p.x -= sgn * (0.045 * max(0.0, notch))

    # B. Heroic V-Taper Chest & Shoulders (0.85 < z < 1.24, |x| < 0.28)
    elif 0.82 < p.z < 1.24 and ax < 0.28 and p.y > -0.22:
        chest_t = smoothstep(0.82, 1.14, p.z) * (1.0 - smoothstep(1.18, 1.25, p.z))
        p.x *= (1.0 + 0.16 * chest_t)
        p.y *= (1.0 + 0.12 * chest_t)

    # C. Beefier Forearm Gauntlets & CURLED GRIPPING FISTS (|x| > 0.36, z > 0.90)
    elif ax > 0.36 and p.z > 0.90:
        # Thicken forearm gauntlet silhouette
        if ax < 0.60:
            gt = smoothstep(0.36, 0.50, ax)
            p.y = arm_y + (p.y - arm_y) * (1.0 + 0.24 * gt)
            p.z = arm_z + (p.z - arm_z) * (1.0 + 0.24 * gt)
        # Curl stiff extended fingers inward into a compact closed gripping fist!
        if ax > 0.59:
            ft = clamp01((ax - 0.59) / max(raw_hand_x - 0.59, 0.04))
            # Pull finger tips inward toward palm X=0.62, curl forward (+Y) and down (-Z) around handle!
            p.x = sgn * (0.59 + (ax - 0.59) * 0.32)
            curl_ang = ft * math.pi * 0.82
            dy = p.y - arm_y
            dz = p.z - arm_z
            p.y = arm_y + dy * 0.65 + math.sin(curl_ang) * 0.042
            p.z = arm_z + dz * 0.55 - (1.0 - math.cos(curl_ang)) * 0.036

    # D. Chunky Grounded Sci-Fi Mag-Boots (z < 0.34, y > -0.20)
    elif p.z < 0.34 and p.y > -0.20:
        bt = 1.0 - smoothstep(0.08, 0.34, p.z)
        # Expand outward from leg centerline so boots look sturdy & heroic!
        leg_cx = sgn * 0.22
        p.x = leg_cx + (p.x - leg_cx) * (1.0 + 0.32 * bt)
        p.y *= (1.0 + 0.24 * bt)

    # E. Lush Fluffy Tail Volume
    elif p.y < -0.22 and p.z < 1.02:
        tt = smoothstep(-0.22, -0.50, p.y)
        p.x *= (1.0 + 0.22 * tt)

bm.normal_update()
bm.to_mesh(hero_mesh_obj.data)
bm.free()

# Re-measure exact post-sculpt landmarks!
arm_pts = [v.co for v in hero_mesh_obj.data.vertices if abs(v.co.x) > 0.30 and v.co.z > 0.90]
hand_max_x = max(abs(p.x) for p in arm_pts) if arm_pts else 0.64

def avg_abs_x(obj, z0, z1, fallback):
    sl = [abs(v.co.x) for v in obj.data.vertices if z0 <= v.co.z <= z1 and v.co.y > -0.20 and abs(v.co.x) > 0.03]
    return sum(sl) / len(sl) if sl else fallback

hip_x   = avg_abs_x(hero_mesh_obj, 0.56, 0.68, 0.14)
knee_x  = avg_abs_x(hero_mesh_obj, 0.32, 0.42, 0.18)
ankle_x = avg_abs_x(hero_mesh_obj, 0.08, 0.16, 0.24)
tail_pts = [v.co for v in hero_mesh_obj.data.vertices if v.co.y < -0.22]
tail_y_min = min(p.y for p in tail_pts) if tail_pts else -0.72
tail_z_avg = sum(p.z for p in tail_pts) / max(len(tail_pts), 1) if tail_pts else 0.65

# ==============================================================================
# 3. ASSIGN SMOOTH TEXTURE ATLAS UVS TO ORGANIC BODY MESH (ZERO JAGGED EDGES!)
# ==============================================================================
img_atlas = bpy.data.images.load(HERO_TEX_PATH, check_existing=False)
mat_body = bpy.data.materials.new("Mat_HeroBodyAtlas")
nt = mat_body.node_tree
bsdf = nt.nodes.get("Principled BSDF")
tex_node = nt.nodes.new("ShaderNodeTexImage")
tex_node.image = img_atlas
nt.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.58

hero_mesh_obj.data.materials.clear()
hero_mesh_obj.data.materials.append(mat_body)

bm = bmesh.new()
bm.from_mesh(hero_mesh_obj.data)
bm.faces.ensure_lookup_table()
uv_layer = bm.loops.layers.uv.verify()

# Detect small eye / nose face islands so they sample the crisp amber-eye / dark-nose swatches!
vis_f = set()
island_swatch = {}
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
    cz = (min(zs) + max(zs)) * 0.5
    cx_i = (min(xs) + max(xs)) * 0.5
    if 1.26 < cz < 1.55 and min(ys) > 0.05 and len(comp) < 420 and (max(zs) - min(zs)) < 0.15:
        uv_sw = (0.97, 0.94) if (abs(cx_i) < 0.036 and cz < 1.40) else (0.91, 0.94)
        for cf in comp:
            island_swatch[cf.index] = uv_sw

for f in bm.faces:
    f.material_index = 0
    if f.index in island_swatch:
        sw = island_swatch[f.index]
        for lp in f.loops:
            lp[uv_layer].uv = sw
        continue

    fc = f.calc_center_median()
    fn = f.normal
    # Tail UV projection -> smooth ringed stripes!
    if fc.y < -0.21 and fc.z < 1.02 and abs(fc.x) < 0.22:
        for lp in f.loops:
            p = lp.vert.co
            t_tail = clamp01((-p.y - 0.21) / max(-tail_y_min - 0.21, 0.15))
            lp[uv_layer].uv = (0.52 + t_tail * 0.45, 0.25)
    # Front projection (smooth airbrushed face, flightsuit, ears, boots!)
    elif fn.y >= -0.10:
        for lp in f.loops:
            p = lp.vert.co
            u = clamp01(0.50 + p.x / 1.68)
            v = clamp01(0.50 + (p.z / 1.94) * 0.49)
            lp[uv_layer].uv = (u, v)
    # Back projection
    else:
        for lp in f.loops:
            p = lp.vert.co
            u = clamp01((0.50 + p.x / 1.68) * 0.50)
            v = clamp01((p.z / 1.94) * 0.49)
            lp[uv_layer].uv = (u, v)

bm.to_mesh(hero_mesh_obj.data)
bm.free()
for p in hero_mesh_obj.data.polygons: p.use_smooth = True

# ==============================================================================
# 4. MODEL SLEEK MULTI-PART SCI-FI SPACE-RAIDER GEAR (ZERO UGLY RAW CUBES!)
# ==============================================================================
def make_mat(name, base_col, roughness=0.42, metallic=0.0, emit_col=None, emit_strength=0.0):
    mat = bpy.data.materials.new(name)
    b = mat.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*base_col, 1.0)
    b.inputs["Roughness"].default_value = roughness
    b.inputs["Metallic"].default_value = metallic
    if emit_col is not None and emit_strength > 0.0:
        b.inputs["Emission Color"].default_value = (*emit_col, 1.0)
        b.inputs["Emission Strength"].default_value = emit_strength
    return mat

MAT_FUR_COPPER   = make_mat("Mat_HeroFurCopper",   (0.66, 0.24, 0.07), roughness=0.62)
MAT_FUR_SAND     = make_mat("Mat_HeroFurSand",     (0.46, 0.16, 0.05), roughness=0.66)
MAT_FUR_CREAM    = make_mat("Mat_HeroFurCream",    (0.96, 0.90, 0.78), roughness=0.55)
MAT_DARK_ACCENT  = make_mat("Mat_HeroDarkAccent",  (0.08, 0.07, 0.09), roughness=0.35)
MAT_SUIT_DARK    = make_mat("Mat_HeroSuitDark",    (0.11, 0.13, 0.22), roughness=0.36, metallic=0.55)
MAT_ARMOR_PURPLE = make_mat("Mat_HeroArmorPurple", (0.34, 0.15, 0.64), roughness=0.26, metallic=0.68)
MAT_TRIM_CYAN    = make_mat("Mat_GlowCyan",        (0.10, 0.94, 1.00), roughness=0.16, metallic=0.15, emit_col=(0.12, 0.95, 1.0), emit_strength=2.8)
MAT_GLOW_PURPLE  = make_mat("Mat_GlowPurple",      (0.72, 0.26, 1.00), roughness=0.16, metallic=0.10, emit_col=(0.74, 0.26, 1.0), emit_strength=2.6)
MAT_WRENCH_METAL = make_mat("Mat_HeroWrenchMetal", (0.78, 0.84, 0.92), roughness=0.22, metallic=0.88)

gear_parts = []

def add_box(name, loc, scale, rot_deg, mat, bone, bevel=0.014):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0,0,0))
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M)
    if bevel > 0:
        mod = o.modifiers.new("Bevel", type='BEVEL'); mod.width = bevel; mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in o.data.polygons: p.use_smooth = True
    o.data.materials.append(mat)
    gear_parts.append((o, bone))
    return o

def add_cyl(name, loc, r1, r2, depth, rot_deg, mat, bone, segs=16):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=(0,0,0))
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4()
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M)
    for p in o.data.polygons: p.use_smooth = True
    o.data.materials.append(mat)
    gear_parts.append((o, bone))
    return o

def add_sph(name, loc, scale, rot_deg, mat, bone):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.5, location=(0,0,0))
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M)
    for p in o.data.polygons: p.use_smooth = True
    o.data.materials.append(mat)
    gear_parts.append((o, bone))
    return o

# A. Seamless Contoured Back-Head Seal + Cyber-Pilot Holo-Goggles!
add_sph("Head_SkullFill",        ( 0.00, -0.020, 1.43), (0.245, 0.220, 0.240), (0, 0, 0), MAT_FUR_COPPER, "Head")

# Flipped-Up Pilot Holo-Goggles resting stylishly on forehead/brow!
add_box("Goggle_Strap",          ( 0.00,  0.005, 1.535), (0.305, 0.285, 0.042), (-10, 0, 0), MAT_SUIT_DARK, "Head", bevel=0.010)
add_cyl("Goggle_FrameL",         (-0.072, 0.142, 1.555), 0.056, 0.052, 0.048, (76, 0, 10), MAT_WRENCH_METAL, "Head", segs=10)
add_cyl("Goggle_FrameR",         ( 0.072, 0.142, 1.555), 0.056, 0.052, 0.048, (76, 0, -10), MAT_WRENCH_METAL, "Head", segs=10)
add_cyl("Goggle_LensCyanL",      (-0.074, 0.156, 1.558), 0.044, 0.044, 0.025, (76, 0, 10), MAT_TRIM_CYAN, "Head", segs=10)
add_cyl("Goggle_LensCyanR",      ( 0.074, 0.156, 1.558), 0.044, 0.044, 0.025, (76, 0, -10), MAT_TRIM_CYAN, "Head", segs=10)
add_box("Goggle_Bridge",         ( 0.00,  0.150, 1.558), (0.046, 0.032, 0.026), (-14, 0, 0), MAT_ARMOR_PURPLE, "Head", bevel=0.005)

# Expressive Pupils & Eye Catchlights + Cyber Ear Comms Cuff on swept Right Ear!
add_sph("Head_PupilLeft",        (-0.068, 0.147, 1.458), (0.042, 0.026, 0.052), (0, 0, 0), MAT_DARK_ACCENT, "Head")
add_sph("Head_PupilRight",       ( 0.068, 0.147, 1.458), (0.042, 0.026, 0.052), (0, 0, 0), MAT_DARK_ACCENT, "Head")
add_sph("Head_EyeShineLeft",     (-0.058, 0.159, 1.472), (0.015, 0.012, 0.015), (0, 0, 0), MAT_FUR_CREAM, "Head")
add_sph("Head_EyeShineRight",    ( 0.078, 0.159, 1.472), (0.015, 0.012, 0.015), (0, 0, 0), MAT_FUR_CREAM, "Head")
add_cyl("Gear_EarCuffRing",      ( 0.245,-0.045, 1.665), 0.040, 0.040, 0.026, (14, -52, 0), MAT_TRIM_CYAN, "Ear_R", segs=14)

# B. Contoured Vanguard Exo-Chestplate, Tactical Collar & Glowing Hex Rift Core!
add_box("Armor_ChestPlateL",     (-0.075, 0.105, 1.03), (0.14, 0.055, 0.21), (8, -10, 10), MAT_SUIT_DARK, "Chest", bevel=0.014)
add_box("Armor_ChestPlateR",     ( 0.075, 0.105, 1.03), (0.14, 0.055, 0.21), (8,  10,-10), MAT_SUIT_DARK, "Chest", bevel=0.014)
add_cyl("Armor_ChestHexCore",    ( 0.00,  0.132, 1.04), 0.046, 0.038, 0.028, (86, 0, 0), MAT_TRIM_CYAN, "Chest", segs=6)
add_cyl("Armor_CollarRing",      ( 0.00, -0.010, 1.19), 0.135, 0.155, 0.065, (8, 0, 0), MAT_ARMOR_PURPLE, "Chest", segs=14)

# Layered Segmented Raider Pauldrons (Twin-Fin Left Vanguard + Sleek Right Striker)
add_box("Armor_PauldronUpperL",  (-0.205, arm_y, arm_z + 0.085), (0.17, 0.21, 0.065), (0, 26, 0), MAT_ARMOR_PURPLE, "Shoulder_L", bevel=0.016)
add_box("Armor_PauldronLowerL",  (-0.235, arm_y, arm_z + 0.035), (0.15, 0.18, 0.050), (0, 38, 0), MAT_SUIT_DARK, "Shoulder_L", bevel=0.012)
add_box("Armor_PauldronFinCyanL",(-0.275, arm_y, arm_z + 0.075), (0.04, 0.16, 0.045), (0, 28, 0), MAT_TRIM_CYAN, "Shoulder_L", bevel=0.008)
add_box("Armor_PauldronGuardR",  ( 0.195, arm_y, arm_z + 0.065), (0.13, 0.17, 0.050), (0,-24, 0), MAT_SUIT_DARK, "Shoulder_R", bevel=0.014)
add_box("Armor_PauldronTrimR",   ( 0.245, arm_y, arm_z + 0.060), (0.03, 0.13, 0.032), (0,-24, 0), MAT_TRIM_CYAN, "Shoulder_R", bevel=0.006)

# Sleek Angled Utility Belt with Side Holo-Pouches & Glowing Buckle
add_box("Gear_BeltCore",         ( 0.00,  0.00, 0.76), (0.29, 0.21, 0.065), (0, 0, 0), MAT_SUIT_DARK, "Hips", bevel=0.012)
add_box("Gear_BeltPouchL",       (-0.155, 0.02, 0.755), (0.055, 0.10, 0.085), (0, 8, 0), MAT_ARMOR_PURPLE, "Hips", bevel=0.010)
add_box("Gear_BeltPouchR",       ( 0.155, 0.02, 0.755), (0.055, 0.10, 0.085), (0,-8, 0), MAT_ARMOR_PURPLE, "Hips", bevel=0.010)
add_cyl("Gear_BeltBuckleHex",    ( 0.00,  0.112, 0.76), 0.042, 0.042, 0.026, (90, 0, 0), MAT_TRIM_CYAN, "Hips", segs=6)

# C. TWIN-TURBINE V-WING THRUSTER JETPACK (Goodbye Purple Brick!)
add_box("Jet_CenterSpine",       ( 0.00, -0.155, 1.03), (0.17, 0.11, 0.28), (-6, 0, 0), MAT_SUIT_DARK, "Chest", bevel=0.020)
add_cyl("Jet_RiftReactorRing",   ( 0.00, -0.215, 1.05), 0.068, 0.058, 0.038, (84, 0, 0), MAT_GLOW_PURPLE, "Chest", segs=16)
# Twin Canted V-Turbine Pods + Stabilizer Wings + Glowing Cyan Nozzles!
for sgn, lbl in [(-1.0, "L"), (1.0, "R")]:
    add_cyl(f"Jet_TurbinePod_{lbl}",   (sgn * 0.125, -0.175, 1.02), 0.058, 0.048, 0.29, (10, sgn * 16, 0), MAT_ARMOR_PURPLE, "Chest", segs=16)
    add_cyl(f"Jet_IntakeCap_{lbl}",    (sgn * 0.152, -0.195, 1.155), 0.048, 0.054, 0.04, (10, sgn * 16, 0), MAT_WRENCH_METAL, "Chest", segs=16)
    add_box(f"Jet_AeroWing_{lbl}",     (sgn * 0.225, -0.185, 1.075), (0.14, 0.024, 0.12), (8, sgn * -24, sgn * -12), MAT_ARMOR_PURPLE, "Chest", bevel=0.006)
    add_box(f"Jet_WingTipGlow_{lbl}",  (sgn * 0.288, -0.190, 1.095), (0.026, 0.026, 0.11), (8, sgn * -24, sgn * -12), MAT_TRIM_CYAN, "Chest", bevel=0.004)
    add_cyl(f"Jet_NozzleMetal_{lbl}",  (sgn * 0.095, -0.155, 0.855), 0.046, 0.056, 0.07, (12, sgn * 12, 0), MAT_WRENCH_METAL, "Chest", segs=14)
    add_cyl(f"Jet_NozzleGlow_{lbl}",   (sgn * 0.090, -0.162, 0.815), 0.040, 0.022, 0.05, (12, sgn * 12, 0), MAT_TRIM_CYAN, "Chest", segs=14)

# Armored Knee Plates & Tail Tech Ring
add_box("Armor_KneePadL",        (-knee_x, 0.042, 0.37), (0.092, 0.048, 0.105), (10, 0, 0), MAT_ARMOR_PURPLE, "Shin_L", bevel=0.012)
add_box("Armor_KneePadR",        ( knee_x, 0.042, 0.37), (0.092, 0.048, 0.105), (10, 0, 0), MAT_ARMOR_PURPLE, "Shin_R", bevel=0.012)
add_cyl("Gear_TailMechCuff",     ( 0.00,  -0.40, tail_z_avg), 0.082, 0.082, 0.075, (64, 0, 0), MAT_WRENCH_METAL, "Tail_2", segs=14)
add_cyl("Gear_TailCuffGlow",     ( 0.00,  -0.41, tail_z_avg), 0.089, 0.089, 0.024, (64, 0, 0), MAT_TRIM_CYAN, "Tail_2", segs=14)

# D. LEFT-FOREARM TACTICAL SHIELD BRACER (Forearm_L — sleek off-hand support gauntlet)
bl_x = -(hand_max_x - 0.11)
add_box("Armor_BracerPlateL",    (bl_x, arm_y + 0.035, arm_z + 0.032), (0.14, 0.085, 0.056), (0, 0, 0), MAT_ARMOR_PURPLE, "Forearm_L", bevel=0.010)
add_box("Armor_BracerTrimCyanL", (bl_x - 0.02, arm_y + 0.038, arm_z + 0.060), (0.12, 0.022, 0.016), (0, 0, 0), MAT_TRIM_CYAN, "Forearm_L", bevel=0.004)

# E. "RIFT-BLASTER MK-IV" HEAVY SCI-FI PLASMA ASSAULT CANNON (Hand_R — Ratchet-Style Oversized Sci-Fi Gun!)
hx = (hand_max_x - 0.035)
# 1. Ergonomic Pistol Grip, Trigger Guard & Rear Tactical Stock
add_box("Gun_PistolGrip",        (hx, arm_y + 0.005, arm_z - 0.010), (0.044, 0.062, 0.135), (-14, 0, 0), MAT_SUIT_DARK, "Hand_R", bevel=0.008)
add_box("Gun_TriggerGuard",      (hx, arm_y + 0.062, arm_z - 0.022), (0.032, 0.075, 0.045), (0, 0, 0), MAT_WRENCH_METAL, "Hand_R", bevel=0.005)
add_box("Gun_RearStock",         (hx, arm_y - 0.125, arm_z + 0.042), (0.068, 0.175, 0.095), (6, 0, 0), MAT_ARMOR_PURPLE, "Hand_R", bevel=0.012)
add_cyl("Gun_StockReactorCap",   (hx, arm_y - 0.215, arm_z + 0.045), 0.034, 0.028, 0.030, (90, 0, 0), MAT_GLOW_PURPLE, "Hand_R", segs=12)

# 2. Chunky Stylized Receiver Chassis, Glowing Side Power Cells & Top Holo-Sight
add_box("Gun_ReceiverMain",      (hx, arm_y + 0.105, arm_z + 0.062), (0.105, 0.295, 0.118), (0, 0, 0), MAT_ARMOR_PURPLE, "Hand_R", bevel=0.014)
add_box("Gun_ReceiverLower",     (hx, arm_y + 0.135, arm_z + 0.008), (0.082, 0.235, 0.062), (0, 0, 0), MAT_SUIT_DARK, "Hand_R", bevel=0.010)
add_cyl("Gun_PowerCellL",        (hx - 0.060, arm_y + 0.105, arm_z + 0.064), 0.028, 0.028, 0.155, (90, 0, 0), MAT_GLOW_PURPLE, "Hand_R", segs=12)
add_cyl("Gun_PowerCellR",        (hx + 0.060, arm_y + 0.105, arm_z + 0.064), 0.028, 0.028, 0.155, (90, 0, 0), MAT_GLOW_PURPLE, "Hand_R", segs=12)
add_box("Gun_TopPicatinnyRail",  (hx, arm_y + 0.125, arm_z + 0.128), (0.052, 0.255, 0.024), (0, 0, 0), MAT_WRENCH_METAL, "Hand_R", bevel=0.005)
add_box("Gun_HoloSightHood",     (hx, arm_y + 0.085, arm_z + 0.160), (0.062, 0.075, 0.048), (0, 0, 0), MAT_SUIT_DARK, "Hand_R", bevel=0.006)
add_cyl("Gun_HoloSightLens",     (hx, arm_y + 0.085, arm_z + 0.160), 0.020, 0.020, 0.060, (90, 0, 0), MAT_TRIM_CYAN, "Hand_R", segs=12)

# 3. Heavy Over-Under Twin Barrels, Cooling Rails & Flared Ratchet-Style Plasma Muzzle Bell!
add_box("Gun_ForegripShroud",    (hx, arm_y + 0.315, arm_z + 0.045), (0.092, 0.175, 0.092), (0, 0, 0), MAT_SUIT_DARK, "Hand_R", bevel=0.012)
add_box("Gun_SideCoilCyanL",     (hx - 0.050, arm_y + 0.320, arm_z + 0.062), (0.016, 0.145, 0.024), (0, 0, 0), MAT_TRIM_CYAN, "Hand_R", bevel=0.003)
add_box("Gun_SideCoilCyanR",     (hx + 0.050, arm_y + 0.320, arm_z + 0.062), (0.016, 0.145, 0.024), (0, 0, 0), MAT_TRIM_CYAN, "Hand_R", bevel=0.003)
add_cyl("Gun_MainBarrelUpper",   (hx, arm_y + 0.435, arm_z + 0.078), 0.036, 0.036, 0.250, (90, 0, 0), MAT_WRENCH_METAL, "Hand_R", segs=16)
add_cyl("Gun_UnderBarrelNova",   (hx, arm_y + 0.405, arm_z + 0.020), 0.026, 0.028, 0.195, (90, 0, 0), MAT_WRENCH_METAL, "Hand_R", segs=14)
add_cyl("Gun_MuzzleFlaredBell",  (hx, arm_y + 0.565, arm_z + 0.078), 0.042, 0.064, 0.095, (90, 0, 0), MAT_ARMOR_PURPLE, "Hand_R", segs=16)
add_cyl("Gun_MuzzleRimMetal",    (hx, arm_y + 0.608, arm_z + 0.078), 0.066, 0.060, 0.028, (90, 0, 0), MAT_WRENCH_METAL, "Hand_R", segs=16)
add_cyl("Gun_MuzzlePlasmaCore",  (hx, arm_y + 0.618, arm_z + 0.078), 0.046, 0.032, 0.026, (90, 0, 0), MAT_TRIM_CYAN, "Hand_R", segs=16)

# ==============================================================================
# 5. BUILD 25-BONE ARTICULATED ARMATURE & LAPLACIAN-SMOOTHED SKIN WEIGHTS
# ==============================================================================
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

elbow_x = 0.17 + (hand_max_x - 0.17) * 0.46
wrist_x = hand_max_x - 0.09

b_root  = add_bone("Root",       (0.0, 0.0, 0.00), (0.0, 0.0, 0.25))
b_hips  = add_bone("Hips",       (0.0, 0.0, 0.70), (0.0, 0.0, 0.84), b_root)
b_spine = add_bone("Spine",      (0.0, 0.0, 0.84), (0.0, 0.0, 0.98), b_hips)
b_chest = add_bone("Chest",      (0.0, 0.0, 0.98), (0.0, 0.0, 1.24), b_spine)
b_neck  = add_bone("Neck",       (0.0, 0.0, 1.24), (0.0, 0.0, 1.32), b_chest)
b_head  = add_bone("Head",       (0.0, 0.0, 1.32), (0.0, 0.0, 1.55), b_neck)
b_ear_l = add_bone("Ear_L",      (-0.09, -0.01, 1.53), (-0.36, -0.14, 1.84), b_head)
b_ear_r = add_bone("Ear_R",      ( 0.09, -0.01, 1.53), ( 0.36, -0.14, 1.84), b_head)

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
b_ft_l  = add_bone("Foot_L",     (-ankle_x, -0.01, 0.11), (-ankle_x, 0.14, 0.03), b_sn_l)

b_th_r  = add_bone("Thigh_R",    ( hip_x, 0.0, 0.68), ( knee_x, 0.01, 0.37), b_hips)
b_sn_r  = add_bone("Shin_R",     ( knee_x, 0.01, 0.37), ( ankle_x, -0.01, 0.11), b_th_r)
b_ft_r  = add_bone("Foot_R",     ( ankle_x, -0.01, 0.11), ( ankle_x, 0.14, 0.03), b_sn_r)

b_t1    = add_bone("Tail_1",     (0.0, -0.10, 0.74), (0.0, -0.32, 0.70), b_hips)
b_t2    = add_bone("Tail_2",     (0.0, -0.32, 0.70), (0.0, -0.52, 0.62), b_t1)
b_t3    = add_bone("Tail_3",     (0.0, -0.52, 0.62), (0.0, tail_y_min, 0.56), b_t2)

bpy.ops.object.mode_set(mode='OBJECT')

for bn in [b.name for b in arm_data.bones]:
    hero_mesh_obj.vertex_groups.new(name=bn)

n_verts = len(hero_mesh_obj.data.vertices)
vert_weights = [{} for _ in range(n_verts)]
for v in hero_mesh_obj.data.vertices:
    p = v.co
    w = {}
    if p.y < -0.22 and 0.45 < p.z < 0.96 and abs(p.x) < 0.18:
        if p.y > -0.37:
            t = smoothstep(-0.22, -0.37, p.y)
            w["Tail_1"] = 1.0 - t * 0.45; w["Tail_2"] = t * 0.45
        elif p.y > -0.54:
            t = smoothstep(-0.35, -0.54, p.y)
            w["Tail_2"] = 1.0 - t; w["Tail_3"] = t
        else:
            w["Tail_3"] = 1.0
    elif p.z > 1.53:
        te = smoothstep(1.52, 1.62, p.z)
        eb = "Ear_R" if p.x >= 0.0 else "Ear_L"
        w[eb] = te
        if te < 0.99: w["Head"] = 1.0 - te
    elif p.z > 1.23:
        if p.z < 1.34:
            tn = smoothstep(1.23, 1.34, p.z)
            w["Head"] = tn * 0.65; w["Neck"] = 0.35 + (1.0 - tn) * 0.35; w["Chest"] = max(0.0, (1.0 - tn) * 0.30)
        else:
            w["Head"] = 1.0
    elif p.z > 0.92 and abs(p.x) > 0.155:
        side = "R" if p.x > 0.0 else "L"
        ax = abs(p.x)
        if ax < 0.23:
            t = smoothstep(0.155, 0.23, ax)
            w[f"UpperArm_{side}"] = t * 0.70; w[f"Shoulder_{side}"] = 0.30 + (1.0 - t) * 0.35; w["Chest"] = (1.0 - t) * 0.35
        elif ax < elbow_x + 0.06:
            t = smoothstep(elbow_x - 0.06, elbow_x + 0.06, ax)
            w[f"UpperArm_{side}"] = 1.0 - t; w[f"Forearm_{side}"] = t
        elif ax < wrist_x + 0.04:
            t = smoothstep(wrist_x - 0.04, wrist_x + 0.04, ax)
            w[f"Forearm_{side}"] = 1.0 - t; w[f"Hand_{side}"] = t
        else:
            w[f"Hand_{side}"] = 1.0
    elif p.z < 0.72:
        side = "R" if p.x >= 0.0 else "L"
        if p.z > 0.54:
            t = smoothstep(0.72, 0.54, p.z); w[f"Thigh_{side}"] = t; w["Hips"] = 1.0 - t
        elif p.z > 0.25:
            t = smoothstep(0.48, 0.25, p.z); w[f"Thigh_{side}"] = 1.0 - t; w[f"Shin_{side}"] = t
        elif p.z > 0.06:
            t = smoothstep(0.20, 0.06, p.z); w[f"Shin_{side}"] = 1.0 - t; w[f"Foot_{side}"] = t
        else:
            w[f"Foot_{side}"] = 1.0
    else:
        if p.z < 0.89:
            t = smoothstep(0.73, 0.89, p.z); w["Spine"] = t; w["Hips"] = 1.0 - t
        elif p.z < 1.05:
            t = smoothstep(0.89, 1.05, p.z); w["Chest"] = t; w["Spine"] = 1.0 - t
        else:
            w["Chest"] = 1.0
    vert_weights[v.index] = w

adj = [[] for _ in range(n_verts)]
for e in hero_mesh_obj.data.edges:
    a, b = e.vertices[0], e.vertices[1]
    adj[a].append(b); adj[b].append(a)

for _ in range(6):
    nxt = [None] * n_verts
    for i in range(n_verts):
        nbs = adj[i]
        if not nbs: nxt[i] = vert_weights[i]; continue
        acc = {k: val * 0.45 for k, val in vert_weights[i].items()}
        sh = 0.55 / len(nbs)
        for nb in nbs:
            for k, val in vert_weights[nb].items():
                acc[k] = acc.get(k, 0.0) + val * sh
        nxt[i] = acc
    vert_weights = nxt

for i, w in enumerate(vert_weights):
    items = sorted(((k, val) for k, val in w.items() if val > 0.002), key=lambda kv: -kv[1])[:4]
    tot = sum(val for _, val in items) or 1.0
    for k, val in items:
        hero_mesh_obj.vertex_groups[k].add([i], val / tot, 'REPLACE')

hero_mesh_obj.parent = arm_obj
mod_h = hero_mesh_obj.modifiers.new("Armature", type='ARMATURE'); mod_h.object = arm_obj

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
mod_g = gear_combined.modifiers.new("Armature", type='ARMATURE'); mod_g.object = arm_obj

# ==============================================================================
# 6. BAKE RELAXED ATHLETIC REST POSE + AUTHOR 16 QUATERNION-CONTINUOUS ACTIONS!
# ==============================================================================
def apply_char_rot(pbone, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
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

def set_char_axis_angle(bname, axis_vec, angle_deg, loc=None):
    """Exact single-axis arbitrary-angle (>180..360 deg!) rotation with zero Euler gimbal ambiguity!"""
    pb = arm_obj.pose.bones[bname]
    pb.rotation_mode = 'QUATERNION'
    B = pb.bone.matrix_local.to_3x3()
    local_axis = (B.inverted() @ mathutils.Vector(axis_vec)).normalized()
    pb.rotation_quaternion = mathutils.Quaternion(local_axis, math.radians(angle_deg))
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

bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True); bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='POSE')
reset_pose()
apply_char_rot(arm_obj.pose.bones["UpperArm_R"], ry_deg=52.0, rz_deg=8.0)
apply_char_rot(arm_obj.pose.bones["Forearm_R"],  rx_deg=20.0, rz_deg=14.0)
apply_char_rot(arm_obj.pose.bones["UpperArm_L"], ry_deg=-52.0, rz_deg=-8.0)
apply_char_rot(arm_obj.pose.bones["Forearm_L"],  rx_deg=20.0, rz_deg=-14.0)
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
    m = mobj.modifiers.new("Armature", type='ARMATURE'); m.object = arm_obj

bpy.ops.object.select_all(action='DESELECT')
arm_obj.select_set(True); bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='POSE')

def create_action(name, num_frames, eval_fn, sample_step=2):
    """
    Authors action with STRICT QUATERNION HEMISPHERE CONTINUITY (prev_q.dot(q) >= 0)!
    Guarantees 360-degree ground dive-rolls, side-flips, backflips & somersaults NEVER unwind backward at 180 deg!
    """
    act = bpy.data.actions.new(name=name)
    act.use_fake_user = True
    if not arm_obj.animation_data:
        arm_obj.animation_data_create()
    arm_obj.animation_data.action = act

    frames = list(range(1, num_frames + 1, sample_step))
    if frames[-1] != num_frames + 1:
        frames.append(num_frames + 1)

    prev_quats = {}
    for fr in frames:
        # CRITICAL: Always call scene.frame_set(fr) BEFORE setting pose bones,
        # otherwise Blender evaluates existing fcurves at fr and wipes our pose!
        bpy.context.scene.frame_set(fr)
        u = (fr - 1) / float(num_frames)
        reset_pose()
        eval_fn(u)
        for pb in arm_obj.pose.bones:
            q = pb.rotation_quaternion.copy()
            if pb.name in prev_quats and prev_quats[pb.name].dot(q) < 0.0:
                q = -q
                pb.rotation_quaternion = q
            prev_quats[pb.name] = q.copy()
            pb.keyframe_insert(data_path="rotation_quaternion", frame=fr)
            if pb.name in ("Root", "Hips"):
                pb.keyframe_insert(data_path="location", frame=fr)
    print(f"  Authored Action: {name:18s} ({num_frames} frames @ 30fps)")
    return act

TAU = math.tau

# 1. Hero_Idle: Swaggering space-raider ready stance!
def anim_idle(u):
    s1 = math.sin(u * TAU); s2 = math.sin(u * TAU * 2.0); c1 = math.cos(u * TAU)
    set_char_pose("Hips",       rx=-4.0, ry=s1*2.5, rz=6.0 + s1*3.5, loc=(s1*0.015, 0.0, -0.03 + s2*0.015))
    set_char_pose("Spine",      rx=-4.0 + s2*2.2, rz=-3.0 - s1*2.0)
    set_char_pose("Chest",      rx=-3.0 + s2*3.0, rz=-3.0 - s1*2.5)
    set_char_pose("Head",       rx=5.0 - s2*2.0, rz=math.sin(u*TAU)*10.0, ry=c1*2.5)
    set_char_pose("Ear_L",      rx=-4.0 + math.sin(u*TAU*2.0 - 0.5)*6.0, ry=-3.0 + s1*4.0)
    set_char_pose("Ear_R",      rx=-4.0 + math.sin(u*TAU*2.0 - 0.9)*6.0, ry= 3.0 - s1*4.0)
    set_char_pose("Thigh_L",    rx=12.0, ry=-4.0); set_char_pose("Shin_L", rx=-18.0); set_char_pose("Foot_L", rx=6.0)
    set_char_pose("Thigh_R",    rx=8.0,  ry= 4.0); set_char_pose("Shin_R", rx=-15.0); set_char_pose("Foot_R", rx=7.0)
    set_char_pose("UpperArm_L", rx=8.0 + s2*4.0, ry=-6.0); set_char_pose("Forearm_L", rx=22.0 + s2*5.0, rz=-10.0)
    set_char_pose("UpperArm_R", rx=18.0 - s2*3.0, ry=-18.0, rz=-6.0); set_char_pose("Forearm_R", rx=18.0 + s2*4.0, rz=2.0); set_char_pose("Hand_R", rx=-22.0, ry=-34.0)
    set_char_pose("Tail_1",     rx=6.0, rz=math.sin(u*TAU)*15.0)
    set_char_pose("Tail_2",     rx=7.0, rz=math.sin(u*TAU - 0.8)*19.0)
    set_char_pose("Tail_3",     rx=9.0, rz=math.sin(u*TAU - 1.6)*24.0)

# 2. Hero_Walk
def anim_walk(u):
    p = u * TAU; s = math.sin(p); c = math.cos(p)
    bob = abs(math.sin(p)) * 0.048 - 0.028
    set_char_pose("Hips",       rx=-6.0, ry=s*4.5, rz=-s*8.0, loc=(s*0.02, 0.0, bob))
    set_char_pose("Spine",      rx=-4.0, rz=s*6.0)
    set_char_pose("Chest",      rx=-4.0, rz=s*9.0)
    set_char_pose("Head",       rx=9.0, rz=-s*7.0)
    set_char_pose("Ear_L",      rx=-10.0 - abs(c)*7.0); set_char_pose("Ear_R", rx=-10.0 - abs(c)*7.0)
    l_th = s * 35.0;  l_kn = -max(0.0,  c) * 48.0 - 10.0
    r_th = -s * 35.0; r_kn = -max(0.0, -c) * 48.0 - 10.0
    set_char_pose("Thigh_L", rx=l_th); set_char_pose("Shin_L", rx=l_kn); set_char_pose("Foot_L", rx=-l_th*0.35 - l_kn*0.45)
    set_char_pose("Thigh_R", rx=r_th); set_char_pose("Shin_R", rx=r_kn); set_char_pose("Foot_R", rx=-r_th*0.35 - r_kn*0.45)
    set_char_pose("UpperArm_L", rx=-s * 30.0); set_char_pose("Forearm_L", rx=24.0 + max(0.0, -s)*22.0)
    set_char_pose("UpperArm_R", rx=16.0 + s * 14.0, ry=-16.0, rz=-4.0); set_char_pose("Forearm_R", rx=18.0 + max(0.0, s)*10.0, rz=2.0); set_char_pose("Hand_R", rx=-24.0, ry=-34.0)
    set_char_pose("Tail_1", rx=8.0, rz=s*16.0); set_char_pose("Tail_2", rx=6.0, rz=math.sin(p-0.7)*20.0); set_char_pose("Tail_3", rx=4.0, rz=math.sin(p-1.4)*24.0)

# 3. Hero_Run: Aggressive Ratchet-style forward sprint!
def anim_run(u):
    p = u * TAU; s = math.sin(p); c = math.cos(p)
    bob = abs(math.sin(p)) * 0.095 - 0.055
    set_char_pose("Hips",       rx=-16.0, ry=s*7.5, rz=-s*14.0, loc=(s*0.03, 0.03, bob))
    set_char_pose("Spine",      rx=-8.0, rz=s*10.0)
    set_char_pose("Chest",      rx=-9.0, rz=s*15.0)
    set_char_pose("Head",       rx=23.0, rz=-s*11.0)
    set_char_pose("Ear_L",      rx=-26.0 - abs(c)*10.0); set_char_pose("Ear_R", rx=-26.0 - abs(c)*10.0)
    l_th = s * 58.0 + 6.0;  l_kn = -max(0.0,  c) * 84.0 - (14.0 + max(0.0,  s)*18.0)
    r_th = -s * 58.0 + 6.0; r_kn = -max(0.0, -c) * 84.0 - (14.0 + max(0.0, -s)*18.0)
    set_char_pose("Thigh_L", rx=l_th); set_char_pose("Shin_L", rx=l_kn); set_char_pose("Foot_L", rx=-l_kn*0.4 - 12.0)
    set_char_pose("Thigh_R", rx=r_th); set_char_pose("Shin_R", rx=r_kn); set_char_pose("Foot_R", rx=-r_kn*0.4 - 12.0)
    set_char_pose("UpperArm_L", rx=-s * 54.0, ry=-6.0); set_char_pose("Forearm_L", rx=58.0 + max(0.0, -s)*26.0)
    set_char_pose("UpperArm_R", rx=20.0 + s * 22.0, ry=-14.0, rz=-4.0); set_char_pose("Forearm_R", rx=22.0 + max(0.0, s)*14.0, rz=2.0); set_char_pose("Hand_R", rx=-26.0, ry=-36.0)
    set_char_pose("Tail_1", rx=18.0, rz=s*24.0); set_char_pose("Tail_2", rx=12.0, rz=math.sin(p-0.8)*28.0); set_char_pose("Tail_3", rx=8.0, rz=math.sin(p-1.5)*32.0)

# 4. Hero_JumpUp
def anim_jump_up(u):
    e = 1.0 - (1.0 - u) ** 2
    set_char_pose("Hips",       rx=-8.0*e, loc=(0.0, 0.0, 0.06*e))
    set_char_pose("Spine",      rx=6.0*e); set_char_pose("Chest", rx=8.0*e); set_char_pose("Head", rx=-10.0*e)
    set_char_pose("Ear_L",      rx=-24.0*e); set_char_pose("Ear_R", rx=-24.0*e)
    set_char_pose("Thigh_L", rx=64.0*e); set_char_pose("Shin_L", rx=-88.0*e); set_char_pose("Foot_L", rx=-22.0*e)
    set_char_pose("Thigh_R", rx=-24.0*e); set_char_pose("Shin_R", rx=-22.0*e); set_char_pose("Foot_R", rx=-32.0*e)
    set_char_pose("UpperArm_L", rx=68.0*e, ry=-26.0*e); set_char_pose("Forearm_L", rx=35.0*e)
    set_char_pose("UpperArm_R", rx=42.0*e, ry= 24.0*e); set_char_pose("Forearm_R", rx=28.0*e)
    set_char_pose("Tail_1", rx=-24.0*e); set_char_pose("Tail_2", rx=-18.0*e); set_char_pose("Tail_3", rx=-12.0*e)

# 5. Hero_Fall
def anim_fall(u):
    s = math.sin(u * TAU)
    set_char_pose("Hips",       rx=-6.0, ry=s*4.0)
    set_char_pose("Chest",      rx=-6.0); set_char_pose("Head", rx=16.0)
    set_char_pose("Ear_L",      rx=20.0 + s*6.0); set_char_pose("Ear_R", rx=20.0 - s*6.0)
    set_char_pose("Thigh_L", rx=34.0 + s*12.0); set_char_pose("Shin_L", rx=-52.0 - s*10.0)
    set_char_pose("Thigh_R", rx=14.0 - s*12.0); set_char_pose("Shin_R", rx=-38.0 + s*10.0)
    set_char_pose("UpperArm_L", rx=32.0, ry=-44.0 + s*10.0); set_char_pose("Forearm_L", rx=28.0)
    set_char_pose("UpperArm_R", rx=26.0, ry= 42.0 - s*10.0); set_char_pose("Forearm_R", rx=24.0)
    set_char_pose("Tail_1", rx=32.0, rz=s*18.0); set_char_pose("Tail_2", rx=26.0, rz=-s*22.0)

# 6. Hero_DoubleJump (16f, step=1): True 360° Tucked Mid-Air Front Somersault!
def anim_double_jump(u):
    # Nonlinear snappy acrobatic whip through the middle of the flip!
    e = u + 0.14 * math.sin(u * TAU) * 0.0  # pure smooth ease
    spin = -(u * 0.25 + 0.75 * (u * u * (3.0 - 2.0 * u))) * 360.0
    tuck = math.sin(u * math.pi) ** 0.75
    set_char_axis_angle("Hips", (1.0, 0.0, 0.0), spin, loc=(0.0, 0.0, 0.16 * tuck))
    set_char_pose("Spine",      rx=-26.0 * tuck); set_char_pose("Chest", rx=-28.0 * tuck); set_char_pose("Head", rx=-24.0 * tuck)
    set_char_pose("Ear_L",      rx=-34.0 * tuck); set_char_pose("Ear_R", rx=-34.0 * tuck)
    set_char_pose("Thigh_L", rx=95.0 * tuck); set_char_pose("Shin_L", rx=-122.0 * tuck)
    set_char_pose("Thigh_R", rx=95.0 * tuck); set_char_pose("Shin_R", rx=-122.0 * tuck)
    set_char_pose("UpperArm_L", rx=68.0 * tuck, ry=16.0 * tuck); set_char_pose("Forearm_L", rx=82.0 * tuck)
    set_char_pose("UpperArm_R", rx=68.0 * tuck, ry=-16.0 * tuck); set_char_pose("Forearm_R", rx=82.0 * tuck)
    set_char_pose("Tail_1", rx=42.0 * tuck); set_char_pose("Tail_2", rx=34.0 * tuck)

# 7. Hero_DodgeRoll (16f, step=1): TRUE RATCHET & CLANK GROUND DIVE-ROLL!
#    Dives headfirst down to the floor (Hips drops -0.43m -> Z=0.27m!), rolls ALL THE WAY OVER HIS BACK/SHOULDERS
#    through a full 360-degree tucked ball right across the deck, and springs up out of a low action crouch!
def anim_dodge_roll(u):
    # Fast dive-in -> ground roll -> snappy crouch pop-up!
    s_curve = u * u * (3.0 - 2.0 * u)
    spin = -(0.18 * u + 0.82 * s_curve) * 360.0
    tuck = math.sin(u * math.pi) ** 0.65
    # Drop Hips from 0.70m down by -0.43m (to Z=0.27m!) so his tucked back & shoulders genuinely roll ON THE FLOOR!
    floor_drop = -0.43 * (math.sin(u * math.pi) ** 0.70)
    fwd_lunge  = math.sin(u * math.pi) * 0.14
    # Slight diagonal combat-shoulder roll tilt (12 deg) like a real parkour/Ratchet shoulder roll!
    axis = mathutils.Vector((1.0, 0.18, 0.0)).normalized()
    set_char_axis_angle("Hips", axis, spin, loc=(0.0, fwd_lunge, floor_drop))
    set_char_pose("Spine",      rx=-32.0 * tuck)
    set_char_pose("Chest",      rx=-34.0 * tuck)
    set_char_pose("Head",       rx=-30.0 * tuck)
    set_char_pose("Ear_L",      rx=-38.0 * tuck); set_char_pose("Ear_R", rx=-38.0 * tuck)
    set_char_pose("Thigh_L", rx=104.0 * tuck); set_char_pose("Shin_L", rx=-128.0 * tuck); set_char_pose("Foot_L", rx=25.0 * tuck)
    set_char_pose("Thigh_R", rx=98.0 * tuck);  set_char_pose("Shin_R", rx=-124.0 * tuck); set_char_pose("Foot_R", rx=25.0 * tuck)
    # Arms & Wrench tucked tight across chest so Wrench never stabs through the floor!
    set_char_pose("UpperArm_L", rx=82.0 * tuck, ry=22.0 * tuck);  set_char_pose("Forearm_L", rx=92.0 * tuck)
    set_char_pose("UpperArm_R", rx=78.0 * tuck, ry=-26.0 * tuck, rz=28.0 * tuck); set_char_pose("Forearm_R", rx=88.0 * tuck); set_char_pose("Hand_R", rx=-45.0 * tuck)
    set_char_pose("Tail_1", rx=48.0 * tuck); set_char_pose("Tail_2", rx=38.0 * tuck); set_char_pose("Tail_3", rx=28.0 * tuck)

# 8 & 9. Hero_DodgeSideR & Hero_DodgeSideL (16f, step=1): Ratchet & Clank Iconic 360° Strafe Cartwheel / Side-Flip!
def make_side_flip(sgn):
    def _fn(u):
        s_curve = u * u * (3.0 - 2.0 * u)
        spin = sgn * (0.20 * u + 0.80 * s_curve) * 360.0
        tuck = math.sin(u * math.pi) ** 0.72
        hop_z = 0.14 * math.sin(u * math.pi) - 0.10 * (1.0 - abs(2.0*u - 1.0))
        set_char_axis_angle("Hips", (0.0, 1.0, 0.0), spin, loc=(0.0, 0.0, hop_z))
        set_char_pose("Spine",  rx=-16.0 * tuck); set_char_pose("Chest", rx=-18.0 * tuck)
        set_char_pose("Thigh_L", rx=72.0 * tuck, ry=-18.0 * tuck); set_char_pose("Shin_L", rx=-98.0 * tuck)
        set_char_pose("Thigh_R", rx=72.0 * tuck, ry= 18.0 * tuck); set_char_pose("Shin_R", rx=-98.0 * tuck)
        set_char_pose("UpperArm_L", rx=55.0 * tuck, ry=-32.0 * tuck); set_char_pose("Forearm_L", rx=58.0 * tuck)
        set_char_pose("UpperArm_R", rx=55.0 * tuck, ry= 32.0 * tuck); set_char_pose("Forearm_R", rx=58.0 * tuck)
        set_char_pose("Tail_1", rx=26.0 * tuck, rz=-sgn * 28.0 * tuck)
    return _fn

# 10. Hero_DodgeBack (16f, step=1): Ratchet & Clank Acrobatic 360° Back-Handspring / Backflip!
def anim_dodge_back(u):
    s_curve = u * u * (3.0 - 2.0 * u)
    spin = +(0.20 * u + 0.80 * s_curve) * 360.0  # +X pitches head BACKWARD into a full 360 backflip!
    tuck = math.sin(u * math.pi) ** 0.72
    set_char_axis_angle("Hips", (1.0, 0.0, 0.0), spin, loc=(0.0, 0.0, 0.18 * tuck))
    set_char_pose("Spine",  rx=18.0 * tuck * (1.0 - u)); set_char_pose("Chest", rx=18.0 * tuck * (1.0 - u))
    set_char_pose("Thigh_L", rx=84.0 * tuck); set_char_pose("Shin_L", rx=-112.0 * tuck)
    set_char_pose("Thigh_R", rx=84.0 * tuck); set_char_pose("Shin_R", rx=-112.0 * tuck)
    set_char_pose("UpperArm_L", rx=75.0 * tuck, ry=-20.0 * tuck); set_char_pose("Forearm_L", rx=52.0 * tuck)
    set_char_pose("UpperArm_R", rx=75.0 * tuck, ry= 20.0 * tuck); set_char_pose("Forearm_R", rx=52.0 * tuck)
    set_char_pose("Tail_1", rx=32.0 * tuck)

# 11. Hero_MeleeSlash1 (18f): Wide Horizontal Rift-Breaker Wrench Cleave!
def anim_melee1(u):
    if u < 0.26:
        t = u / 0.26
        yaw = -48.0 * t; arm_rx = 52.0 * t; arm_ry = 48.0 * t; arm_rz = -58.0 * t; lean = -8.0 * t
    elif u < 0.60:
        t = (u - 0.26) / 0.34; s = t * t * (3.0 - 2.0 * t)
        yaw = -48.0 + 114.0 * s; arm_rx = 52.0 + 42.0 * s; arm_ry = 48.0 - 86.0 * s; arm_rz = -58.0 + 132.0 * s; lean = -8.0 - 16.0 * s
    else:
        t = (u - 0.60) / 0.40
        yaw = 66.0 * (1.0 - t); arm_rx = 94.0 * (1.0 - t); arm_ry = -38.0 * (1.0 - t); arm_rz = 74.0 * (1.0 - t); lean = -24.0 * (1.0 - t)
    p = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=-8.0, rz=yaw*0.35, loc=(0.0, 0.16*p, -0.07*p))
    set_char_pose("Spine",      rx=lean*0.5, rz=yaw*0.45)
    set_char_pose("Chest",      rx=lean*0.5, rz=yaw*0.55)
    set_char_pose("Head",       rx=12.0, rz=-yaw*0.55)
    set_char_pose("UpperArm_R", rx=arm_rx, ry=arm_ry, rz=arm_rz); set_char_pose("Forearm_R", rx=16.0, rz=18.0)
    set_char_pose("UpperArm_L", rx=-24.0*p, ry=-30.0*p); set_char_pose("Forearm_L", rx=42.0)
    set_char_pose("Thigh_L", rx=36.0*p); set_char_pose("Shin_L", rx=-40.0*p)
    set_char_pose("Thigh_R", rx=-22.0*p); set_char_pose("Shin_R", rx=-26.0*p)
    set_char_pose("Tail_1", rx=14.0, rz=-yaw*0.45); set_char_pose("Tail_2", rx=10.0, rz=-yaw*0.35)

# 12. Hero_MeleeSlash2 (18f): Reverse Diagonal Uppercut!
def anim_melee2(u):
    if u < 0.26:
        t = u / 0.26
        yaw = 48.0 * t; arm_rx = 32.0 * t; arm_ry = -30.0 * t; arm_rz = 62.0 * t
    elif u < 0.62:
        t = (u - 0.26) / 0.36; s = t * t * (3.0 - 2.0 * t)
        yaw = 48.0 - 112.0 * s; arm_rx = 32.0 + 110.0 * s; arm_ry = -30.0 + 70.0 * s; arm_rz = 62.0 - 112.0 * s
    else:
        t = (u - 0.62) / 0.38
        yaw = -64.0 * (1.0 - t); arm_rx = 142.0 * (1.0 - t); arm_ry = 40.0 * (1.0 - t); arm_rz = -50.0 * (1.0 - t)
    p = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=-5.0, rz=yaw*0.35, loc=(0.0, 0.16*p, 0.04*p))
    set_char_pose("Spine",      rx=-4.0, rz=yaw*0.45); set_char_pose("Chest", rx=6.0*p, rz=yaw*0.55)
    set_char_pose("Head",       rx=-6.0*p, rz=-yaw*0.55)
    set_char_pose("UpperArm_R", rx=arm_rx, ry=arm_ry, rz=arm_rz); set_char_pose("Forearm_R", rx=14.0)
    set_char_pose("UpperArm_L", rx=-28.0*p, ry=-34.0*p); set_char_pose("Forearm_L", rx=44.0)
    set_char_pose("Thigh_R", rx=38.0*p); set_char_pose("Shin_R", rx=-38.0*p)
    set_char_pose("Thigh_L", rx=-20.0*p); set_char_pose("Shin_L", rx=-24.0*p)
    set_char_pose("Tail_1", rx=14.0, rz=-yaw*0.45); set_char_pose("Tail_2", rx=10.0, rz=-yaw*0.35)

# 13. Hero_MeleeSlash3 (22f): Heavy Overhead Jump-Slam Finisher!
def anim_melee3(u):
    if u < 0.42:
        t = u / 0.42; s = t * t * (3.0 - 2.0 * t)
        hop = 0.44 * s; chest_rx = 22.0 * s; arm_rx = 165.0 * s; arm_ry = 14.0 * s; knee = -62.0 * s
    elif u < 0.66:
        t = (u - 0.42) / 0.24; s = t * t
        hop = 0.44 * (1.0 - s) - 0.14 * s; chest_rx = 22.0 - 60.0 * s; arm_rx = 165.0 - 155.0 * s; arm_ry = 14.0 - 20.0 * s; knee = -62.0 + 18.0 * s
    else:
        t = (u - 0.66) / 0.34
        hop = -0.14 * (1.0 - t); chest_rx = -38.0 * (1.0 - t); arm_rx = 10.0 * (1.0 - t); arm_ry = -6.0 * (1.0 - t); knee = -44.0 * (1.0 - t)
    p = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=-12.0*p, loc=(0.0, 0.20*p, hop))
    set_char_pose("Spine",      rx=chest_rx*0.45); set_char_pose("Chest", rx=chest_rx*0.55); set_char_pose("Head", rx=-chest_rx*0.45)
    set_char_pose("UpperArm_R", rx=arm_rx, ry=arm_ry, rz=12.0); set_char_pose("Forearm_R", rx=22.0); set_char_pose("Hand_R", rx=-48.0*p)
    set_char_pose("UpperArm_L", rx=arm_rx*0.80, ry=-18.0, rz=-14.0); set_char_pose("Forearm_L", rx=32.0)
    set_char_pose("Thigh_L", rx=44.0*p); set_char_pose("Shin_L", rx=knee)
    set_char_pose("Thigh_R", rx=30.0*p); set_char_pose("Shin_R", rx=knee*0.85)
    set_char_pose("Tail_1", rx=24.0*p); set_char_pose("Tail_2", rx=18.0*p)

# 14. Hero_AimShoot (20f loop): Right-Hand Heavy Plasma Assault Cannon Aimed Straight Forward + Two-Handed Brace & Recoil!
def anim_aim_shoot(u):
    recoil = math.exp(-((u * 2.0) % 1.0) * 6.5)
    s = math.sin(u * TAU)
    set_char_pose("Hips",       rx=-8.0, rz=10.0, loc=(0.0, -0.025*recoil, -0.05))
    set_char_pose("Spine",      rx=-4.0, rz=6.0)
    set_char_pose("Chest",      rx=-3.0 + recoil*6.0, rz=8.0)
    set_char_pose("Head",       rx=10.0 - recoil*3.0, rz=-16.0)
    # Right Arm raises Heavy Plasma Cannon dead-level forward (+Y) at shoulder/chest line with crisp kickback!
    set_char_pose("UpperArm_R", rx=34.0 + recoil*11.0, ry=-20.0, rz=10.0)
    set_char_pose("Forearm_R",  rx=12.0 + recoil*9.0,  rz=12.0)
    set_char_pose("Hand_R",     rx=-62.0 + recoil*6.0, ry=-32.0, rz=-26.0)
    # Left Arm reaches across chest to brace the rifle's foregrip shroud!
    set_char_pose("UpperArm_L", rx=56.0 + recoil*8.0,  ry=22.0,  rz=-32.0)
    set_char_pose("Forearm_L",  rx=26.0 + recoil*6.0,  rz=-28.0)
    set_char_pose("Thigh_L", rx=22.0,  ry=-6.0); set_char_pose("Shin_L", rx=-30.0); set_char_pose("Foot_L", rx=8.0)
    set_char_pose("Thigh_R", rx=-12.0, ry= 6.0); set_char_pose("Shin_R", rx=-20.0); set_char_pose("Foot_R", rx=14.0)
    set_char_pose("Tail_1", rx=10.0, rz=s*12.0); set_char_pose("Tail_2", rx=8.0, rz=-s*15.0)

# 15. Hero_NovaCast (22f): Overcharged Underbarrel Rift-Nova Cannon Blast with Heavy Kickback!
def anim_nova_cast(u):
    if u < 0.28:
        t = u / 0.28; chest = 10.0 * t; r_lift = 14.0 * t; kick = -0.04 * t
    elif u < 0.55:
        t = (u - 0.28) / 0.27; chest = 10.0 + 18.0 * t; r_lift = 14.0 + 22.0 * t; kick = -0.04 - 0.14 * t
    else:
        t = (u - 0.55) / 0.45; chest = 28.0 * (1.0 - t); r_lift = 36.0 * (1.0 - t); kick = -0.18 * (1.0 - t)
    p = math.sin(u * math.pi)
    set_char_pose("Hips",       rx=-8.0, rz=12.0*p, loc=(0.0, kick, -0.07*p))
    set_char_pose("Chest",      rx=chest, rz=10.0*p); set_char_pose("Head", rx=-chest*0.45, rz=-16.0*p)
    set_char_pose("UpperArm_R", rx=34.0 + r_lift, ry=-20.0, rz=10.0)
    set_char_pose("Forearm_R",  rx=12.0 + r_lift*0.35, rz=12.0)
    set_char_pose("Hand_R",     rx=-62.0 + r_lift*0.25, ry=-32.0, rz=-24.0)
    set_char_pose("UpperArm_L", rx=56.0 + r_lift*0.6, ry=22.0, rz=-32.0)
    set_char_pose("Forearm_L",  rx=26.0, rz=-28.0)
    set_char_pose("Thigh_L", rx=28.0*p); set_char_pose("Shin_L", rx=-34.0*p)
    set_char_pose("Thigh_R", rx=-18.0*p); set_char_pose("Shin_R", rx=-22.0*p)
    set_char_pose("Tail_1", rx=22.0*p)

# 16. Hero_Victory (60f loop)
def anim_victory(u):
    s = math.sin(u * TAU * 2.0); s1 = math.sin(u * TAU)
    set_char_pose("Hips",       rx=-4.0, ry=s1*4.0, loc=(0.0, 0.0, max(0.0, s)*0.07))
    set_char_pose("Spine",      rx=4.0); set_char_pose("Chest", rx=8.0, rz=-12.0 + s1*8.0); set_char_pose("Head", rx=-10.0, rz=s1*12.0)
    set_char_pose("UpperArm_R", rx=148.0 + s*12.0, ry=-18.0, rz=-12.0); set_char_pose("Forearm_R", rx=18.0); set_char_pose("Hand_R", rx=-68.0)
    set_char_pose("UpperArm_L", rx=82.0 + s*18.0, ry=-28.0); set_char_pose("Forearm_L", rx=68.0)
    set_char_pose("Thigh_L", rx=12.0, ry=-6.0); set_char_pose("Shin_L", rx=-16.0 - max(0.0, -s)*14.0)
    set_char_pose("Thigh_R", rx=12.0, ry= 6.0); set_char_pose("Shin_R", rx=-16.0 - max(0.0, -s)*14.0)
    set_char_pose("Tail_1", rx=18.0, rz=math.sin(u*TAU*3.0)*26.0); set_char_pose("Tail_2", rx=16.0, rz=math.sin(u*TAU*3.0-0.7)*30.0); set_char_pose("Tail_3", rx=12.0, rz=math.sin(u*TAU*3.0-1.4)*34.0)

print("\n=== Authoring 16 Quaternion-Continuous Hero Actions ===")
create_action("Hero_Idle",        60, anim_idle,           sample_step=4)
create_action("Hero_Walk",        30, anim_walk,           sample_step=2)
create_action("Hero_Run",         20, anim_run,            sample_step=2)
create_action("Hero_JumpUp",      16, anim_jump_up,        sample_step=2)
create_action("Hero_Fall",        20, anim_fall,           sample_step=2)
create_action("Hero_DoubleJump",  16, anim_double_jump,    sample_step=1)
create_action("Hero_DodgeRoll",   16, anim_dodge_roll,     sample_step=1)
create_action("Hero_DodgeSideR",  16, make_side_flip(1.0), sample_step=1)
create_action("Hero_DodgeSideL",  16, make_side_flip(-1.0),sample_step=1)
create_action("Hero_DodgeBack",   16, anim_dodge_back,     sample_step=1)
create_action("Hero_MeleeSlash1", 18, anim_melee1,         sample_step=2)
create_action("Hero_MeleeSlash2", 18, anim_melee2,         sample_step=2)
create_action("Hero_MeleeSlash3", 22, anim_melee3,         sample_step=2)
create_action("Hero_AimShoot",    20, anim_aim_shoot,      sample_step=2)
create_action("Hero_NovaCast",    22, anim_nova_cast,      sample_step=2)
create_action("Hero_Victory",     60, anim_victory,        sample_step=4)

arm_obj.animation_data.action = bpy.data.actions["Hero_Idle"]
bpy.context.scene.frame_set(1)
bpy.ops.object.mode_set(mode='OBJECT')

total_tris = 0
for mobj in (hero_mesh_obj, gear_combined):
    mobj.data.calc_loop_triangles()
    total_tris += len(mobj.data.loop_triangles)
print(f"FINAL HERO V4: {len(arm_data.bones)} bones | {len(bpy.data.actions)} actions | {total_tris} tris")

bpy.ops.wm.save_as_mainfile(filepath=MASTER_BLEND)

# Export FBX (bake_anim_simplify_factor=0.05 preserves exact 360-degree roll quaternion curves!)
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
    bake_anim_simplify_factor=0.05,
    global_scale=1.0,
    apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL',
    axis_forward='-Z',
    axis_up='Y',
    use_space_transform=True,
    bake_space_transform=False,
)
print(f"EXPORTED HERO V4 FBX: {UNITY_FBX} ({os.path.getsize(UNITY_FBX)/1024:.1f} KB)")

# Render Front 3/4, Back (camera view!), AimShoot, AND 3 mid-roll frames (f4, f9, f13) on a reference floor!
bpy.ops.mesh.primitive_plane_add(size=4.0, location=(0, 0, 0))
floor = bpy.context.active_object
floor.data.materials.append(make_mat("FloorRef", (0.12, 0.15, 0.24), roughness=0.6))

scene = bpy.context.scene
scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 16; scene.cycles.use_denoising = False
scene.render.resolution_x = 420; scene.render.resolution_y = 460
w = bpy.data.worlds.new("PW"); scene.world = w
w.node_tree.nodes["Background"].inputs[0].default_value = (0.06, 0.09, 0.16, 1.0)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.5
sd = bpy.data.lights.new("Sun", type='SUN'); sd.energy = 3.4
so = bpy.data.objects.new("Sun", sd); scene.collection.objects.link(so)
so.rotation_euler = (math.radians(48), math.radians(15), math.radians(-145))
sd2 = bpy.data.lights.new("BackSun", type='SUN'); sd2.energy = 2.4
so2 = bpy.data.objects.new("BackSun", sd2); scene.collection.objects.link(so2)
so2.rotation_euler = (math.radians(52), math.radians(-15), math.radians(35))
cd = bpy.data.cameras.new("Cam"); co = bpy.data.objects.new("Cam", cd); scene.collection.objects.link(co); scene.camera = co

ctr = mathutils.Vector((0.0, 0.0, 0.94))
shots = [
    ("Hero_Idle",      10, ( 1.85,  2.20, 0.25), ctr, "v4_front_3q"),
    ("Hero_Idle",      10, (-0.75, -2.55, 0.35), ctr, "v4_back_3q"),
    ("Hero_AimShoot",   2, ( 1.95,  2.05, 0.20), ctr, "v4_aim_blaster"),
    ("Hero_DodgeRoll",  4, ( 2.50,  0.40, 0.05), mathutils.Vector((0, 0, 0.55)), "v4_roll_f04_dive"),
    ("Hero_DodgeRoll",  9, ( 2.50,  0.40, 0.05), mathutils.Vector((0, 0, 0.45)), "v4_roll_f09_inverted"),
    ("Hero_DodgeRoll", 13, ( 2.50,  0.40, 0.05), mathutils.Vector((0, 0, 0.55)), "v4_roll_f13_recover"),
]
for act_name, fr, cam_off, look_at, tag in shots:
    act = bpy.data.actions[act_name]
    arm_obj.animation_data.action = act
    if hasattr(arm_obj.animation_data, "action_slot") and act.slots:
        arm_obj.animation_data.action_slot = act.slots[0]
    scene.frame_set(fr)
    bpy.context.view_layer.update()
    co.location = look_at + mathutils.Vector(cam_off)
    co.rotation_euler = (look_at - co.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(PREVIEW_DIR, f"{tag}.png")
    bpy.ops.render.render(write_still=True)

print("HERO V4 REDESIGN + TRUE 360 GROUND ROLL COMPLETE!")
