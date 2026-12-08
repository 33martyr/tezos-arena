"""
TEZOS ARENA — Blender 5.3 Asset Pipeline: Jumping Spider Monster Boss
- Imports raw glTF 2.0 Jumping_Spider_Monster.gltf (7,485 tris)
- Merges mesh parts, normalizes boss scale (~6.4m wide, ~3.45m tall), grounds feet at Y=0 (Unity),
  and orients face cleanly along Unity +Z forward so Quaternion.LookRotation tracks the hero accurately.
- Downscales 2K PBR textures -> 1024x1024 and packs a Unity URP Lit MetallicSmoothness map
  (R = Metallic, A = 1 - Roughness) to keep Cloudflare Pages WebGL build well below 25 MiB.
- Saves master .blend and exports Unity-ready .fbx.
"""
import bpy
import math
import mathutils
import os

RAW_DIR = r"C:\Users\007\Desktop\tezos\art\bosses\jumping_spider_monster\raw"
RAW_GLTF = os.path.join(RAW_DIR, "Jumping_Spider_Monster.gltf")
RAW_IMG_DIR = os.path.join(RAW_DIR, "images")
MASTER_BLEND = r"C:\Users\007\Desktop\tezos\art\bosses\jumping_spider_monster\JumpingSpiderBoss.blend"

UNITY_MODEL_DIR = r"C:\Users\007\Desktop\tezos\unity\Assets\_Project\Art\Models\Bosses\JumpingSpider"
UNITY_TEX_DIR = os.path.join(UNITY_MODEL_DIR, "Textures")
UNITY_FBX = os.path.join(UNITY_MODEL_DIR, "JumpingSpiderBoss.fbx")

os.makedirs(UNITY_TEX_DIR, exist_ok=True)

# 1. Fresh empty scene + import raw glTF
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=RAW_GLTF)

meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
if not meshes:
    raise RuntimeError("No meshes imported from Jumping_Spider_Monster.gltf")

# FIRST preserve world transforms from parent empties (Sketchfab_model holds the upright X-rotation!)
bpy.ops.object.select_all(action='DESELECT')
for m in meshes:
    m.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')

# THEN remove leftover non-mesh objects (empties/cameras/lights)
for obj in list(bpy.context.scene.objects):
    if obj.type != 'MESH':
        bpy.data.objects.remove(obj, do_unlink=True)

bpy.ops.object.select_all(action='DESELECT')
for m in meshes:
    m.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

if len(meshes) > 1:
    bpy.ops.object.join()

spider = bpy.context.view_layer.objects.active
spider.name = "JumpingSpiderBoss"
spider.data.name = "JumpingSpiderBoss_Mesh"

# 2. Measure current bounds
def get_world_bounds(obj):
    mn = mathutils.Vector((1e9, 1e9, 1e9))
    mx = mathutils.Vector((-1e9, -1e9, -1e9))
    for v in obj.bound_box:
        w = obj.matrix_world @ mathutils.Vector(v)
        mn.x = min(mn.x, w.x); mn.y = min(mn.y, w.y); mn.z = min(mn.z, w.z)
        mx.x = max(mx.x, w.x); mx.y = max(mx.y, w.y); mx.z = max(mx.z, w.z)
    return mn, mx

mn, mx = get_world_bounds(spider)
size = mx - mn
center = (mn + mx) * 0.5
print(f"RAW BOUNDS: min={tuple(round(c,3) for c in mn)} max={tuple(round(c,3) for c in mx)} size={tuple(round(c,3) for c in size)}")

# Target dramatic Battleplex boss scale: width ~6.4m (height ~3.45m, towering over 1.8m hero!)
target_width = 6.4
scale_factor = target_width / max(size.x, 0.001)

# Center X/Y and place lowest leg tip cleanly on Z=0
spider.location = (-center.x, -center.y, -mn.z)
bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)

spider.scale = (scale_factor, scale_factor, scale_factor)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

# Facing check:
# We visually verified the spider's eyes/fangs face -Y in Blender.
# With Blender FBX export axis_forward='-Z', axis_up='Y' + apply_unit_scale=True + bake_space_transform=True:
#   Blender +Y -> Unity +Z, Blender -Y -> Unity -Z!
# Therefore, rotating +180 deg around Z in Blender turns its face to Blender +Y -> Unity +Z forward!
spider.rotation_euler = (0.0, 0.0, math.pi)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

mn2, mx2 = get_world_bounds(spider)
size2 = mx2 - mn2
spider.data.calc_loop_triangles()
print(f"FINAL BLENDER BOUNDS (+Y=face -> Unity +Z): min={tuple(round(c,3) for c in mn2)} max={tuple(round(c,3) for c in mx2)} size={tuple(round(c,3) for c in size2)} tris={len(spider.data.loop_triangles)}")

# Ensure clean smooth normals / material slot name
if spider.data.materials:
    spider.data.materials[0].name = "Mat_JumpingSpiderBoss"

# 3. Generate WebGL-optimized 1024x1024 Unity URP textures
TEX_SIZE = 1024

def load_resized(filename, target_size, colorspace='sRGB'):
    src = os.path.join(RAW_IMG_DIR, filename)
    img = bpy.data.images.load(src, check_existing=False)
    img.colorspace_settings.name = colorspace
    if img.size[0] != target_size or img.size[1] != target_size:
        img.scale(target_size, target_size)
    return img

def save_png(img, out_name):
    out_path = os.path.join(UNITY_TEX_DIR, out_name)
    img.filepath_raw = out_path
    img.file_format = 'PNG'
    img.save()
    print(f"  Saved texture: {out_name} ({img.size[0]}x{img.size[1]}, {os.path.getsize(out_path)/1024:.1f} KB)")
    return out_path

img_base = load_resized("lambert7_Base_Color.png", TEX_SIZE, 'sRGB')
save_png(img_base, "Tex_JumpingSpider_BaseColor.png")

img_norm = load_resized("lambert7_Normal_DirectX.png_normal_gl.png", TEX_SIZE, 'Non-Color')
save_png(img_norm, "Tex_JumpingSpider_Normal.png")

img_ao = load_resized("lambert7_Mixed_AO.png", TEX_SIZE, 'Non-Color')
save_png(img_ao, "Tex_JumpingSpider_AO.png")

img_emis = load_resized("lambert7_Emissive.png", TEX_SIZE, 'sRGB')
save_png(img_emis, "Tex_JumpingSpider_Emissive.png")

# Pack Unity URP Lit MetallicGlossMap: R = Metallic (glTF B), G = 0, B = 0, A = Smoothness (1 - glTF G Roughness)
img_mr = load_resized("lambert7_Roughness.png_metalrough.png", TEX_SIZE, 'Non-Color')
n_pix = TEX_SIZE * TEX_SIZE
src_px = list(img_mr.pixels)
dst_px = [0.0] * (n_pix * 4)
for i in range(0, n_pix * 4, 4):
    roughness = src_px[i + 1]
    metallic = src_px[i + 2]
    smoothness = max(0.0, min(1.0, 1.0 - roughness))
    dst_px[i + 0] = metallic
    dst_px[i + 1] = 0.0
    dst_px[i + 2] = 0.0
    dst_px[i + 3] = smoothness

img_ms = bpy.data.images.new("Tex_JumpingSpider_MetallicSmoothness", width=TEX_SIZE, height=TEX_SIZE, alpha=True, float_buffer=False)
img_ms.colorspace_settings.name = 'Non-Color'
img_ms.pixels.foreach_set(dst_px)
save_png(img_ms, "Tex_JumpingSpider_MetallicSmoothness.png")

# Save master .blend
bpy.ops.wm.save_as_mainfile(filepath=MASTER_BLEND)
print(f"SAVED MASTER BLEND: {MASTER_BLEND}")

# Export clean Unity FBX (meshes only, baked space transform so Unity import has Identity rotation & Scale=1!)
bpy.ops.object.select_all(action='DESELECT')
spider.select_set(True)
bpy.context.view_layer.objects.active = spider

bpy.ops.export_scene.fbx(
    filepath=UNITY_FBX,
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
    path_mode='AUTO',
    embed_textures=False,
)
print(f"EXPORTED UNITY FBX: {UNITY_FBX} ({os.path.getsize(UNITY_FBX)/1024:.1f} KB)")
