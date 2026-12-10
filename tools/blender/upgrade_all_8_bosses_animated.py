"""
TEZOS ARENA — Blender 5.3 Unified 8-Boss Rigging & Animation Pipeline
Rigs, smoothly skin-weights (with topological Laplacian smoothing), shades, and bakes
6 custom keyframed Actions (Boss_Idle, Boss_Stalk, Boss_Attack, Boss_Special, Boss_Hit, Boss_Defeat)
onto ALL EIGHT real 3D World Bosses (complete 1A/1B, 2A/2B, 3A/3B, 4A/4B alternating roster!):

  1A. Boss1A_CaptainScrapbeard   (Steampunk Robot + Pirate Hat + Plasma Cannon + Anchor Claw — 11-bone Heavy Mech)
  1B. JumpingSpiderBoss          (Jumping Spider Monster + preserved 1024px PBR textures — 19-bone 8-Legged Arachnid)
  2A. Boss2A_MagmaHound          (Infernal Magma Hound — 11-bone Quadruped Volcanic Hound)
  2B. Boss2B_EmberHellhound      (Ember Hellhound CC-BY 4.0, Voxel Remesh -> 12k tris — 11-bone Horned Demon Hound)
  3A. Boss3A_IceElemental        (Ice Elemental — 10-bone Glacial Colossus)
  3B. Boss3B_FrostPredator       (Four-Legged Frost Predator CC-BY 4.0 — 12-bone Apex Polar Beast)
  4A. Boss4A_VoidGuardian        (Boss Guardian — 13-bone Floating Winged Monolith + 6 Articulated Laser Wing Pods!)
  4B. Boss4B_MonsterAlien        (Monster Alien — 13-bone Bipedal Alien Overlord)
"""
import bpy
import bmesh
import math
import mathutils
import os

ART_BOSS = r"C:\Users\007\Desktop\tezos\art\bosses"
UNITY_BOSS = r"C:\Users\007\Desktop\tezos\unity\Assets\_Project\Art\Models\Bosses"
PREV_DIR = r"C:\Users\007\.gemini\antigravity\brain\5d6ff29f-abeb-4b6c-9a81-554a25dc7904\scratch\boss8_anim_previews"
os.makedirs(PREV_DIR, exist_ok=True)

TAU = math.tau

# ==============================================================================
# SHARED RIGGING, WEIGHTING, ANIMATION & FBX EXPORT HELPERS
# ==============================================================================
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

def normalize_face_posY(objs, target_height=None, target_width=None, flip_z180=True, ground_z=0.0):
    if flip_z180:
        R = mathutils.Matrix.Rotation(math.pi, 4, 'Z')
        for o in objs:
            o.data.transform(R)
    mn, mx = get_bounds(objs)
    sz = mx - mn
    ctr = (mn + mx) * 0.5
    if target_height is not None:
        s = target_height / max(sz.z, 0.001)
    else:
        s = target_width / max(sz.x, 0.001)
    T = mathutils.Matrix.Translation((0.0, 0.0, ground_z)) @ mathutils.Matrix.Scale(s, 4) @ mathutils.Matrix.Translation((-ctr.x, -ctr.y, -mn.z))
    for o in objs:
        o.data.transform(T)
        for p in o.data.polygons:
            p.use_smooth = True
    return get_bounds(objs)

def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / max(e1 - e0, 1e-5)))
    return t * t * (3.0 - 2.0 * t)

def create_armature(arm_name, bone_specs):
    """bone_specs: list of (name, head_xyz, tail_xyz, parent_name_or_None)"""
    arm_data = bpy.data.armatures.new(arm_name)
    arm_obj = bpy.data.objects.new(arm_name, arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')
    ebones = {}
    for name, head, tail, parent in bone_specs:
        b = arm_data.edit_bones.new(name)
        b.head = mathutils.Vector(head)
        b.tail = mathutils.Vector(tail)
        if parent and parent in ebones:
            b.parent = ebones[parent]
        ebones[name] = b
    bpy.ops.object.mode_set(mode='OBJECT')
    return arm_obj

def bind_smooth_weights(mesh_obj, arm_obj, weight_fn, smooth_passes=4):
    for b in arm_obj.data.bones:
        if b.name not in mesh_obj.vertex_groups:
            mesh_obj.vertex_groups.new(name=b.name)
    n_verts = len(mesh_obj.data.vertices)
    vw = [weight_fn(v.co) for v in mesh_obj.data.vertices]

    if smooth_passes > 0 and n_verts > 0:
        adj = [[] for _ in range(n_verts)]
        for e in mesh_obj.data.edges:
            a, b = e.vertices[0], e.vertices[1]
            adj[a].append(b); adj[b].append(a)
        for _ in range(smooth_passes):
            nxt = [None] * n_verts
            for i in range(n_verts):
                nbs = adj[i]
                if not nbs:
                    nxt[i] = vw[i]; continue
                acc = {k: val * 0.50 for k, val in vw[i].items()}
                sh = 0.50 / len(nbs)
                for nb in nbs:
                    for k, val in vw[nb].items():
                        acc[k] = acc.get(k, 0.0) + val * sh
                nxt[i] = acc
            vw = nxt

    for i, w in enumerate(vw):
        items = sorted(((k, val) for k, val in w.items() if val > 0.002), key=lambda kv: -kv[1])[:4]
        tot = sum(val for _, val in items) or 1.0
        for k, val in items:
            mesh_obj.vertex_groups[k].add([i], val / tot, 'REPLACE')

    mesh_obj.parent = arm_obj
    mod = mesh_obj.modifiers.new("Armature", type='ARMATURE')
    mod.object = arm_obj

def bind_rigid_object(mesh_obj, arm_obj, bone_name):
    vg = mesh_obj.vertex_groups.new(name=bone_name)
    vg.add(list(range(len(mesh_obj.data.vertices))), 1.0, 'REPLACE')
    mesh_obj.parent = arm_obj
    mod = mesh_obj.modifiers.new("Armature", type='ARMATURE')
    mod.object = arm_obj

def set_pose_bone(arm_obj, bname, rx=0.0, ry=0.0, rz=0.0, loc=None):
    pb = arm_obj.pose.bones.get(bname)
    if pb is None: return
    pb.rotation_mode = 'QUATERNION'
    B = pb.bone.matrix_local.to_3x3()
    R_w = mathutils.Euler((math.radians(rx), math.radians(ry), math.radians(rz)), 'XYZ').to_matrix()
    pb.rotation_quaternion = (B.inverted() @ R_w @ B).to_quaternion()
    if loc is not None:
        pb.location = B.inverted() @ mathutils.Vector(loc)
    else:
        pb.location = (0.0, 0.0, 0.0)

def reset_arm_pose(arm_obj):
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)

def bake_boss_actions(arm_obj, action_defs):
    """action_defs: list of (name, num_frames, eval_fn(arm_obj, u), step)"""
    bpy.context.scene.render.fps = 30
    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='POSE')
    if not arm_obj.animation_data:
        arm_obj.animation_data_create()
    for name, num_frames, eval_fn, step in action_defs:
        act = bpy.data.actions.new(name=name)
        act.use_fake_user = True
        arm_obj.animation_data.action = act
        frames = list(range(1, num_frames + 1, step))
        if frames[-1] != num_frames + 1:
            frames.append(num_frames + 1)
        prev_quats = {}
        for fr in frames:
            bpy.context.scene.frame_set(fr)
            u = (fr - 1) / float(num_frames)
            reset_arm_pose(arm_obj)
            eval_fn(arm_obj, u)
            for pb in arm_obj.pose.bones:
                q = pb.rotation_quaternion.copy()
                if pb.name in prev_quats and prev_quats[pb.name].dot(q) < 0.0:
                    q = -q
                    pb.rotation_quaternion = q
                prev_quats[pb.name] = q.copy()
                pb.keyframe_insert(data_path="rotation_quaternion", frame=fr)
                if pb.name in ("Root", "Pelvis", "Hips", "Thorax", "CoreBody"):
                    pb.keyframe_insert(data_path="location", frame=fr)
    arm_obj.animation_data.action = bpy.data.actions["Boss_Idle"]
    if hasattr(arm_obj.animation_data, "action_slot") and arm_obj.animation_data.action.slots:
        arm_obj.animation_data.action_slot = arm_obj.animation_data.action.slots[0]
    bpy.context.scene.frame_set(1)
    bpy.ops.object.mode_set(mode='OBJECT')

def export_animated_boss(arm_obj, mesh_objs, out_folder, base_name, blend_out, preview_action="Boss_Attack", preview_frame=12):
    os.makedirs(out_folder, exist_ok=True)
    fbx_path = os.path.join(out_folder, f"{base_name}.fbx")
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)
    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    for o in mesh_objs: o.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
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
    tris = sum(len(o.data.loop_triangles) if (o.data.calc_loop_triangles() or True) else 0 for o in mesh_objs)
    print(f"  EXPORTED {base_name}.fbx: {os.path.getsize(fbx_path)/1024:.1f} KB | {tris} tris | {len(arm_obj.data.bones)} bones | {len(bpy.data.actions)} clips")

    # Render action-pose preview to visually verify bone deformation!
    if preview_action in bpy.data.actions:
        act = bpy.data.actions[preview_action]
        arm_obj.animation_data.action = act
        if hasattr(arm_obj.animation_data, "action_slot") and act.slots:
            arm_obj.animation_data.action_slot = act.slots[0]
        bpy.context.scene.frame_set(preview_frame)
        bpy.context.view_layer.update()
    mn, mx = get_bounds(mesh_objs)
    ctr = (mn + mx) * 0.5; sz = mx - mn; dist = max(sz.x, sz.y, sz.z) * 1.75
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 12; scene.cycles.use_denoising = False
    scene.render.resolution_x = 380; scene.render.resolution_y = 320
    w = bpy.data.worlds.new("PW"); scene.world = w
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.06, 0.08, 0.14, 1.0)
    w.node_tree.nodes["Background"].inputs[1].default_value = 1.35
    sd = bpy.data.lights.new("Sun", type='SUN'); sd.energy = 3.0
    so = bpy.data.objects.new("Sun", sd); scene.collection.objects.link(so)
    so.rotation_euler = (math.radians(48), math.radians(15), math.radians(-145))
    cd = bpy.data.cameras.new("Cam"); co = bpy.data.objects.new("Cam", cd); scene.collection.objects.link(co); scene.camera = co
    co.location = ctr + mathutils.Vector((-dist * 0.50, dist * 0.95, dist * 0.25))
    co.rotation_euler = (ctr - co.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(PREV_DIR, f"{base_name}_action.png")
    bpy.ops.render.render(write_still=True)

# ==============================================================================
# SHARED REUSABLE QUADRUPED BOSS ANIMATION SET (Magma Hound 2A, Ember Hellhound 2B, Frost Predator 3B)
# Upgraded to 16-Bone Articulated Quadruped (2-joint Upper+Lower legs + Neck + Head fireball-spit whip!)
# ==============================================================================
def build_quadruped_actions(has_tail3=False, scale_bob=0.28, mode="lava"):
    def q_idle(a, u):
        s = math.sin(u * TAU); s2 = math.sin(u * TAU * 2.0)
        set_pose_bone(a, "Pelvis",   rx=-5.0 + s2*4.5, ry=s*3.5, loc=(s*0.08, 0, -0.06 + s2*scale_bob*0.55))
        set_pose_bone(a, "Spine",    rx=s2*6.5, rz=s*8.0)
        set_pose_bone(a, "Chest",    rx=s2*7.5, rz=-s*8.0)
        set_pose_bone(a, "Neck",     rx=-8.0 + s2*8.0, rz=s*14.0)
        set_pose_bone(a, "Head",     rx=10.0 - s2*10.0, rz=s*18.0, ry=math.cos(u*TAU)*6.0)
        set_pose_bone(a, "Leg_FL",   rx=10.0 + s*12.0); set_pose_bone(a, "Leg_FL_Lo", rx=-16.0 - max(0.0, s)*18.0)
        set_pose_bone(a, "Leg_FR",   rx=10.0 - s*12.0); set_pose_bone(a, "Leg_FR_Lo", rx=-16.0 - max(0.0,-s)*18.0)
        set_pose_bone(a, "Leg_BL",   rx=-8.0 - s*10.0); set_pose_bone(a, "Leg_BL_Lo", rx=14.0 + max(0.0,-s)*14.0)
        set_pose_bone(a, "Leg_BR",   rx=-8.0 + s*10.0); set_pose_bone(a, "Leg_BR_Lo", rx=14.0 + max(0.0, s)*14.0)
        set_pose_bone(a, "Tail_1",   rx=12.0 + s2*8.0, rz=math.sin(u*TAU)*28.0)
        set_pose_bone(a, "Tail_2",   rx=14.0, rz=math.sin(u*TAU - 0.8)*36.0)
        if has_tail3: set_pose_bone(a, "Tail_3", rx=16.0, rz=math.sin(u*TAU - 1.5)*42.0)

    def q_stalk(a, u):
        # Full ferocious bounding apex-predator gallop!
        p = u * TAU; s = math.sin(p); c = math.cos(p)
        bound_z = max(0.0, s) * (scale_bob * 1.85) - 0.10
        spine_coil = -c * 18.0
        set_pose_bone(a, "Pelvis",   rx=-6.0 + c*14.0, ry=s*5.0, rz=s*7.0, loc=(0, c*0.18, bound_z))
        set_pose_bone(a, "Spine",    rx=spine_coil, rz=-s*10.0)
        set_pose_bone(a, "Chest",    rx=spine_coil*0.9, rz=s*11.0)
        set_pose_bone(a, "Neck",     rx=-spine_coil*0.7 + 8.0, rz=-s*8.0)
        set_pose_bone(a, "Head",     rx=-spine_coil*0.6 + 6.0, rz=-s*8.0)
        # Asymmetric rotary gallop with bent knees/ankles on recovery!
        fl = math.sin(p + 0.25) * 54.0; fr = math.sin(p - 0.35) * 54.0
        bl = -math.sin(p + 0.15) * 50.0; br = -math.sin(p - 0.45) * 50.0
        set_pose_bone(a, "Leg_FL", rx=fl); set_pose_bone(a, "Leg_FL_Lo", rx=-max(0.0, math.cos(p+0.25))*62.0 - 12.0)
        set_pose_bone(a, "Leg_FR", rx=fr); set_pose_bone(a, "Leg_FR_Lo", rx=-max(0.0, math.cos(p-0.35))*62.0 - 12.0)
        set_pose_bone(a, "Leg_BL", rx=bl); set_pose_bone(a, "Leg_BL_Lo", rx= max(0.0,-math.cos(p+0.15))*54.0 + 10.0)
        set_pose_bone(a, "Leg_BR", rx=br); set_pose_bone(a, "Leg_BR_Lo", rx= max(0.0,-math.cos(p-0.45))*54.0 + 10.0)
        set_pose_bone(a, "Tail_1", rx=18.0 - c*16.0, rz=s*28.0); set_pose_bone(a, "Tail_2", rx=12.0 - c*14.0, rz=math.sin(p-0.7)*34.0)
        if has_tail3: set_pose_bone(a, "Tail_3", rx=8.0, rz=math.sin(p-1.4)*38.0)

    def q_attack(a, u):
        if mode == "frostclaw":
            # 3B GLACIER STALKER: Alternating Front Ice-Claw Horizontal Crescent Slash!
            if u < 0.30:
                t = u / 0.30
                pel_z = 0.25*t; yaw = -32.0*t; fr_rx = 108.0*t; fr_ry = 48.0*t; fl_rx = 24.0*t; fl_ry = -12.0*t; hd_rz = -24.0*t
            elif u < 0.66:
                t = (u - 0.30) / 0.36; s = t*t*(3-2*t)
                pel_z = 0.25 + 0.35*math.sin(t*math.pi); yaw = -32.0 + 72.0*s
                fr_rx = 108.0 - 85.0*s; fr_ry = 48.0 - 88.0*s
                fl_rx = 24.0 + 82.0*math.sin(t*math.pi); fl_ry = -12.0 - 42.0*math.sin(t*math.pi); hd_rz = -24.0 + 52.0*s
            else:
                t = (u - 0.66) / 0.34; e = 1.0 - t
                pel_z = 0.0; yaw = 40.0*e; fr_rx = 23.0*e; fr_ry = -40.0*e; fl_rx = 0.0; fl_ry = 0.0; hd_rz = 28.0*e
            p = math.sin(u * math.pi)
            set_pose_bone(a, "Pelvis", rx=14.0*p, rz=yaw*0.45, loc=(0, 0.75*p, pel_z))
            set_pose_bone(a, "Spine",  rx=12.0*p, rz=yaw*0.55)
            set_pose_bone(a, "Chest",  rx=12.0*p, rz=yaw*0.65)
            set_pose_bone(a, "Neck",   rx=-14.0*p, rz=hd_rz*0.5)
            set_pose_bone(a, "Head",   rx=-16.0*p, rz=hd_rz)
            set_pose_bone(a, "Leg_FR", rx=fr_rx, ry=fr_ry); set_pose_bone(a, "Leg_FR_Lo", rx=-24.0*p)
            set_pose_bone(a, "Leg_FL", rx=fl_rx, ry=fl_ry); set_pose_bone(a, "Leg_FL_Lo", rx=-24.0*p)
            set_pose_bone(a, "Tail_1", rx=24.0*p, rz=-yaw*0.7)
            return

        if mode == "hellfire":
            # 2B EMBER HELLHOUND: Wide-Sweeping Hellfire Flamethrower Jaw Cone!
            p = math.sin(u * math.pi)
            sweep = math.sin((u - 0.22) * math.pi * 2.2) * 36.0 * p
            set_pose_bone(a, "Pelvis", rx=-10.0*p, rz=sweep*0.25, loc=(0, 0.45*p, -0.28*p))
            set_pose_bone(a, "Spine",  rx=-8.0*p,  rz=sweep*0.35)
            set_pose_bone(a, "Chest",  rx=-12.0*p, rz=sweep*0.50)
            set_pose_bone(a, "Neck",   rx=-22.0*p, rz=sweep*0.85)
            set_pose_bone(a, "Head",   rx=-20.0*p, rz=sweep)
            set_pose_bone(a, "Leg_FL", rx=34.0*p, ry=-18.0*p); set_pose_bone(a, "Leg_FL_Lo", rx=-28.0*p)
            set_pose_bone(a, "Leg_FR", rx=34.0*p, ry= 18.0*p); set_pose_bone(a, "Leg_FR_Lo", rx=-28.0*p)
            set_pose_bone(a, "Leg_BL", rx=-24.0*p); set_pose_bone(a, "Leg_BR", rx=-24.0*p)
            set_pose_bone(a, "Tail_1", rx=30.0*p, rz=-sweep*0.6)
            return

        # 2A CINDERFANG MAGMA HOUND: Deep Gullet Heave -> Vomiting Arcing Molten Lava Globs!
        if u < 0.34:
            t = u / 0.34; s = t*t*(3-2*t)
            pel_z = -0.48*s; sp_rx = 28.0*s; nk_rx = 38.0*s; hd_rx = 34.0*s; fl = 44.0*s; fr = 36.0*s; y_shift = -0.58*s
        elif u < 0.64:
            t = (u - 0.34) / 0.30; s = t*t*(3-2*t)
            pel_z = -0.48 + 1.05*s; sp_rx = 28.0 - 52.0*s; nk_rx = 38.0 - 74.0*s; hd_rx = 34.0 - 66.0*s
            fl = 44.0 + 42.0*s; fr = 36.0 + 48.0*s; y_shift = -0.58 + 1.65*s
        else:
            t = (u - 0.64) / 0.36; e = 1.0 - t*t*(3-2*t)
            pel_z = 0.57*e; sp_rx = -24.0*e; nk_rx = -36.0*e; hd_rx = -32.0*e; fl = 86.0*e; fr = 84.0*e; y_shift = 1.07*e
        set_pose_bone(a, "Pelvis",   rx=sp_rx*0.50, loc=(0, y_shift, pel_z))
        set_pose_bone(a, "Spine",    rx=sp_rx*0.60)
        set_pose_bone(a, "Chest",    rx=sp_rx*0.65)
        set_pose_bone(a, "Neck",     rx=nk_rx)
        set_pose_bone(a, "Head",     rx=hd_rx, rz=math.sin(u*TAU*2)*10.0)
        set_pose_bone(a, "Leg_FL", rx=fl, ry=-14.0*math.sin(u*math.pi)); set_pose_bone(a, "Leg_FL_Lo", rx=-32.0*math.sin(u*math.pi))
        set_pose_bone(a, "Leg_FR", rx=fr, ry= 14.0*math.sin(u*math.pi)); set_pose_bone(a, "Leg_FR_Lo", rx=-32.0*math.sin(u*math.pi))
        set_pose_bone(a, "Leg_BL", rx=-fl*0.52); set_pose_bone(a, "Leg_BL_Lo", rx=26.0*math.sin(u*math.pi))
        set_pose_bone(a, "Leg_BR", rx=-fr*0.52); set_pose_bone(a, "Leg_BR_Lo", rx=26.0*math.sin(u*math.pi))
        set_pose_bone(a, "Tail_1", rx=34.0*math.sin(u*math.pi), rz=math.sin(u*TAU)*30.0)
        set_pose_bone(a, "Tail_2", rx=28.0*math.sin(u*math.pi))

    def q_special(a, u):
        if mode == "hellfire":
            # 2B EMBER HELLHOUND: Lowered Blazing Horns -> Ferocious Demon Bull-Charge Gore!
            p = math.sin(u * math.pi)
            g = math.sin(u * TAU * 2.0)
            set_pose_bone(a, "Pelvis", rx=-16.0*p + g*10.0, loc=(0, 1.45*p, abs(g)*0.42*p - 0.18*p))
            set_pose_bone(a, "Spine",  rx=-16.0*p)
            set_pose_bone(a, "Chest",  rx=-22.0*p)
            set_pose_bone(a, "Neck",   rx=-34.0*p)
            set_pose_bone(a, "Head",   rx=-38.0*p)  # Horns aimed dead-level forward for gore ram!
            set_pose_bone(a, "Leg_FL", rx=g*58.0*p); set_pose_bone(a, "Leg_FL_Lo", rx=-max(0.0, g)*62.0*p)
            set_pose_bone(a, "Leg_FR", rx=-g*58.0*p); set_pose_bone(a, "Leg_FR_Lo", rx=-max(0.0,-g)*62.0*p)
            set_pose_bone(a, "Leg_BL", rx=-g*54.0*p); set_pose_bone(a, "Leg_BR", rx=g*54.0*p)
            set_pose_bone(a, "Tail_1", rx=28.0*p, rz=g*24.0*p)
            return

        if mode == "frostclaw":
            # 3B GLACIER STALKER: Deep Panther Crouch -> High Horizontal Throat-Pounce Maul!
            if u < 0.30:
                t = u / 0.30; z = -0.62*t; y = -0.55*t; pitch = -14.0*t; claw = 32.0*t
            elif u < 0.74:
                t = (u - 0.30) / 0.44; arc = math.sin(t * math.pi)
                z = 2.25*arc; y = -0.55 + 2.15*t; pitch = 28.0 - 56.0*t; claw = 94.0*arc
            else:
                t = (u - 0.74) / 0.26; e = 1.0 - t; z = -0.35*e; y = 1.60*e; pitch = -28.0*e; claw = 24.0*e
            set_pose_bone(a, "Pelvis", rx=pitch*0.55, loc=(0, y, z))
            set_pose_bone(a, "Spine",  rx=pitch*0.45)
            set_pose_bone(a, "Neck",   rx=-pitch*0.5)
            set_pose_bone(a, "Head",   rx=-pitch*0.5)
            set_pose_bone(a, "Leg_FL", rx=claw, ry=-26.0*math.sin(u*math.pi)); set_pose_bone(a, "Leg_FL_Lo", rx=-28.0*math.sin(u*math.pi))
            set_pose_bone(a, "Leg_FR", rx=claw, ry= 26.0*math.sin(u*math.pi)); set_pose_bone(a, "Leg_FR_Lo", rx=-28.0*math.sin(u*math.pi))
            set_pose_bone(a, "Leg_BL", rx=-claw*0.65); set_pose_bone(a, "Leg_BR", rx=-claw*0.65)
            return

        # 2A CINDERFANG MAGMA HOUND: Towering Volcanic Eruption Roar -> Seismic Lava Slam!
        if u < 0.44:
            t = u / 0.44; s = t*t*(3-2*t)
            rear = 54.0 * s; lift = 1.38 * s; nk = 32.0 * s; fl = 84.0 * s; fr = 78.0 * s; y_shift = -0.25*s
        elif u < 0.72:
            t = (u - 0.44) / 0.28; arc = math.sin(t * math.pi); s = t*t
            rear = 54.0 - 80.0*s; lift = 1.38*(1-s) + 1.15*arc - 0.42*s; nk = 32.0 - 66.0*s
            fl = 84.0 - 70.0*s; fr = 78.0 - 64.0*s; y_shift = -0.25 + 1.10*s
        else:
            t = (u - 0.72) / 0.28; e = 1.0 - t
            rear = -26.0*e; lift = -0.42*e; nk = -34.0*e; fl = 14.0*e; fr = 14.0*e; y_shift = 0.85*e
        set_pose_bone(a, "Pelvis",   rx=rear*0.65, loc=(0, y_shift, lift))
        set_pose_bone(a, "Spine",    rx=rear*0.38)
        set_pose_bone(a, "Chest",    rx=rear*0.38)
        set_pose_bone(a, "Neck",     rx=nk, rz=math.sin(u*TAU*3)*22.0)
        set_pose_bone(a, "Head",     rx=nk*0.85, rz=math.sin(u*TAU*3)*24.0)
        set_pose_bone(a, "Leg_FL", rx=fl, ry=-24.0*math.sin(u*math.pi)); set_pose_bone(a, "Leg_FL_Lo", rx=-45.0*math.sin(u*math.pi))
        set_pose_bone(a, "Leg_FR", rx=fr, ry= 24.0*math.sin(u*math.pi)); set_pose_bone(a, "Leg_FR_Lo", rx=-45.0*math.sin(u*math.pi))
        set_pose_bone(a, "Leg_BL", rx=-rear*0.48); set_pose_bone(a, "Leg_BR", rx=-rear*0.48)
        set_pose_bone(a, "Tail_1", rx=-30.0*math.sin(u*math.pi), rz=math.sin(u*TAU*2)*26.0)

    def q_hit(a, u):
        p = math.sin(u * math.pi)
        set_pose_bone(a, "Pelvis",   rx=20.0*p, ry=14.0*p, loc=(0, -0.48*p, 0.16*p))
        set_pose_bone(a, "Chest",    rx=22.0*p, rz=24.0*p)
        set_pose_bone(a, "Neck",     rx=24.0*p, rz=-26.0*p)
        set_pose_bone(a, "Head",     rx=22.0*p, rz=-24.0*p)
        set_pose_bone(a, "Leg_FL", rx=36.0*p); set_pose_bone(a, "Leg_FR", rx=-20.0*p)

    def q_defeat(a, u):
        e = u * u * (3.0 - 2.0 * u)
        set_pose_bone(a, "Pelvis",   rx=-14.0*e, ry=84.0*e, loc=(0, -0.45*e, -1.05*e))
        set_pose_bone(a, "Spine",    rx=22.0*e, rz=18.0*e)
        set_pose_bone(a, "Neck",     rx=28.0*e, ry=20.0*e)
        set_pose_bone(a, "Head",     rx=26.0*e, ry=22.0*e)
        set_pose_bone(a, "Leg_FL", rx=48.0*e, ry=28.0*e); set_pose_bone(a, "Leg_FR", rx=-36.0*e)
        set_pose_bone(a, "Leg_BL", rx=42.0*e); set_pose_bone(a, "Leg_BR", rx=-32.0*e)
        set_pose_bone(a, "Tail_1", rx=-28.0*e)

    def q_dash(a, u):
        # Explosive lateral predator flank-bound with banked spine & tucked paws!
        p = math.sin(u * math.pi)
        arc = math.sin(u * math.pi)
        set_pose_bone(a, "Pelvis", rx=10.0*p, ry=22.0*p, rz=-18.0*p, loc=(0, 0.35*p, 0.92*arc - 0.14*(1.0-arc)))
        set_pose_bone(a, "Spine",  rx=-12.0*p, rz=-16.0*p)
        set_pose_bone(a, "Chest",  rx=-10.0*p, rz=14.0*p)
        set_pose_bone(a, "Neck",   rx=14.0*p,  rz=22.0*p)
        set_pose_bone(a, "Head",   rx=12.0*p,  rz=24.0*p)
        set_pose_bone(a, "Leg_FL", rx=48.0*p, ry=-28.0*p); set_pose_bone(a, "Leg_FL_Lo", rx=-52.0*p)
        set_pose_bone(a, "Leg_FR", rx=36.0*p, ry= 22.0*p); set_pose_bone(a, "Leg_FR_Lo", rx=-48.0*p)
        set_pose_bone(a, "Leg_BL", rx=-46.0*p); set_pose_bone(a, "Leg_BL_Lo", rx=42.0*p)
        set_pose_bone(a, "Leg_BR", rx=-38.0*p); set_pose_bone(a, "Leg_BR_Lo", rx=38.0*p)
        set_pose_bone(a, "Tail_1", rx=26.0*p, rz=38.0*p)
        set_pose_bone(a, "Tail_2", rx=18.0*p, rz=42.0*p)
        if has_tail3: set_pose_bone(a, "Tail_3", rx=14.0*p, rz=44.0*p)

    def q_ultimate(a, u):
        p = math.sin(u * math.pi)
        if mode == "hellfire":
            # 2B EMBER HELLHOUND ULTIMATE: 360° Spinning Hellfire Cyclone & Brimstone Spiral!
            set_pose_bone(a, "Pelvis", rx=-10.0*p, rz=u*360.0, loc=(0, 0, 1.05*p))
            set_pose_bone(a, "Spine",  rx=16.0*p)
            set_pose_bone(a, "Chest",  rx=18.0*p)
            set_pose_bone(a, "Neck",   rx=-24.0*p)
            set_pose_bone(a, "Head",   rx=-26.0*p)
            set_pose_bone(a, "Leg_FL", rx=62.0*p, ry=-34.0*p); set_pose_bone(a, "Leg_FR", rx=62.0*p, ry=34.0*p)
            set_pose_bone(a, "Leg_BL", rx=-52.0*p); set_pose_bone(a, "Leg_BR", rx=-52.0*p)
            set_pose_bone(a, "Tail_1", rx=34.0*p, rz=-36.0*p)
            return
        if mode == "frostclaw":
            # 3B GLACIER STALKER ULTIMATE: 360° Arctic Tail-Whip Cyclone & Dual-Claw Tempest!
            set_pose_bone(a, "Pelvis", rx=8.0*p, rz=-u*360.0, loc=(0, 0, 0.95*p))
            set_pose_bone(a, "Spine",  rx=14.0*p)
            set_pose_bone(a, "Neck",   rx=-18.0*p)
            set_pose_bone(a, "Head",   rx=-20.0*p)
            set_pose_bone(a, "Leg_FL", rx=84.0*p, ry=-44.0*p); set_pose_bone(a, "Leg_FR", rx=84.0*p, ry=44.0*p)
            set_pose_bone(a, "Tail_1", rx=12.0*p, rz=48.0*p); set_pose_bone(a, "Tail_2", rz=54.0*p)
            if has_tail3: set_pose_bone(a, "Tail_3", rz=58.0*p)
            return
        # 2A CINDERFANG ULTIMATE: High Sky-Rear Howl -> Cataclysmic Tectonic Belly-Slam!
        if u < 0.48:
            t = u / 0.48; s = t*t*(3-2*t)
            rear = 64.0*s; z = 1.85*s; nk = 42.0*s; fl = 96.0*s
        elif u < 0.72:
            t = (u - 0.48) / 0.24; s = t*t
            rear = 64.0 - 94.0*s; z = 1.85*(1-s) - 0.55*s; nk = 42.0 - 78.0*s; fl = 96.0 - 82.0*s
        else:
            t = (u - 0.72) / 0.28; e = 1.0 - t
            rear = -30.0*e; z = -0.55*e; nk = -36.0*e; fl = 14.0*e
        set_pose_bone(a, "Pelvis", rx=rear*0.65, loc=(0, 0.35*p, z))
        set_pose_bone(a, "Spine",  rx=rear*0.40)
        set_pose_bone(a, "Chest",  rx=rear*0.40)
        set_pose_bone(a, "Neck",   rx=nk, rz=math.sin(u*TAU*3)*24.0)
        set_pose_bone(a, "Head",   rx=nk*0.9, rz=math.sin(u*TAU*3)*26.0)
        set_pose_bone(a, "Leg_FL", rx=fl, ry=-32.0*p); set_pose_bone(a, "Leg_FR", rx=fl, ry=32.0*p)
        set_pose_bone(a, "Leg_BL", rx=-rear*0.50); set_pose_bone(a, "Leg_BR", rx=-rear*0.50)

    return [
        ("Boss_Idle",     48, q_idle,     2),
        ("Boss_Stalk",    24, q_stalk,    1),
        ("Boss_Attack",   26, q_attack,   1),
        ("Boss_Special",  38, q_special,  1),
        ("Boss_Dash",     20, q_dash,     1),
        ("Boss_Ultimate", 42, q_ultimate, 1),
        ("Boss_Hit",      16, q_hit,      1),
        ("Boss_Defeat",   36, q_defeat,   2),
    ]

# ==============================================================================
# 1A. CAPTAIN SCRAPBEARD (Steampunk Robot + Pirate Hat + Cannon Arm — 11-Bone Heavy Mech)
# ==============================================================================
print("\n=== [1/8] Boss1A_CaptainScrapbeard (Rigged & Animated!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "steampunk_pirate", "raw", "Steampunk_Robot.glb"))
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(meshes)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)

body = [o for o in meshes if "Body" in o.name][0]
limb_l = [o for o in meshes if "Limbs L" in o.name][0]
limb_r_bad = [o for o in meshes if "Limbs R" in o.name][0]
bpy.data.objects.remove(limb_r_bad, do_unlink=True)
limb_l.data.transform(mathutils.Matrix.Translation((58.0, 0.0, 0.0)))
limb_r = limb_l.copy(); limb_r.data = limb_l.data.copy(); limb_r.name = "Limbs_R_Fixed"
bpy.context.scene.collection.objects.link(limb_r)
limb_r.data.transform(mathutils.Matrix.Scale(-1.0, 4, (1, 0, 0)))
bm = bmesh.new(); bm.from_mesh(limb_r.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(limb_r.data); bm.free()

robot_parts = [body, limb_l, limb_r]
normalize_face_posY(robot_parts, target_height=5.0, flip_z180=True, ground_z=0.0)

bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "pirate_hat", "raw", "Pirate_hat.glb"))
hat_objs = [o for o in bpy.context.scene.objects if o.type == 'MESH' and o not in robot_parts]
bake_world_transforms(hat_objs)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
hat = hat_objs[0]; hat.name = "CaptainScrapbeard_PirateHat"
normalize_face_posY([hat], target_height=1.05, flip_z180=True, ground_z=0.0)
dome_zs = [v.co.z for v in body.data.vertices if abs(v.co.x) < 0.6]
dome_top_z = max(dome_zs) if dome_zs else 3.9
dome_ys = [v.co.y for v in body.data.vertices if v.co.z > dome_top_z - 0.5]
dome_cy = sum(dome_ys) / max(len(dome_ys), 1) if dome_ys else 0.0
hat.data.transform(mathutils.Matrix.Translation((0.0, dome_cy + 0.05, dome_top_z - 0.10)) @ mathutils.Matrix.Rotation(math.radians(-5), 4, 'Y'))

m_brass   = make_mat("Mat_ScrapbeardBrass", (0.76, 0.53, 0.18), 0.34, 0.78)
m_iron    = make_mat("Mat_ScrapbeardIron",  (0.20, 0.22, 0.28), 0.42, 0.74)
m_hat_lth = make_mat("Mat_ScrapbeardHat",   (0.14, 0.09, 0.08), 0.58, 0.10)
m_gold    = make_mat("Mat_ScrapbeardGold",  (0.95, 0.74, 0.20), 0.26, 0.86)
m_core    = make_mat("Mat_ScrapbeardCore",  (1.00, 0.44, 0.08), 0.18, 0.10, (1.0, 0.46, 0.08), 3.2)
m_cyan    = make_mat("Mat_ScrapbeardCyan",  (0.10, 0.92, 1.00), 0.18, 0.10, (0.12, 0.94, 1.0), 3.0)

body.data.materials.clear()
for m in [m_brass, m_iron, m_core, m_cyan]: body.data.materials.append(m)
bm = bmesh.new(); bm.from_mesh(body.data)
for f in bm.faces:
    c = f.calc_center_median()
    if c.y > 0.65 and 2.5 < c.z < 3.4 and abs(c.x) < 0.45: f.material_index = 2
    elif c.z > 3.15 or abs(c.x) > 0.72: f.material_index = 0
    else: f.material_index = 1
bm.to_mesh(body.data); bm.free()

for o in [limb_l, limb_r]:
    o.data.materials.clear()
    for m in [m_iron, m_brass]: o.data.materials.append(m)
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        f.material_index = 1 if (int(f.calc_center_median().z * 2.2) % 2 == 0) else 0
    bm.to_mesh(o.data); bm.free()

hat.data.materials.clear(); hat.data.materials.append(m_hat_lth); hat.data.materials.append(m_gold)
bm = bmesh.new(); bm.from_mesh(hat.data)
for f in bm.faces:
    c = f.calc_center_median()
    f.material_index = 1 if (c.z < dome_top_z - 0.08 or c.y > dome_cy + 0.75) else 0
bm.to_mesh(hat.data); bm.free()

extras_b1 = []
def add_b1(prim, loc, scale, rot_deg, mat, name, bone):
    if prim == 'CYL': bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=0.5, depth=1.0)
    elif prim == 'SPH': bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.5)
    else: bpy.ops.mesh.primitive_cube_add(size=1.0)
    o = bpy.context.active_object; o.name = name
    M = mathutils.Matrix.Translation(loc) @ mathutils.Euler(tuple(math.radians(a) for a in rot_deg)).to_matrix().to_4x4() @ mathutils.Matrix.Diagonal((*scale, 1.0))
    o.matrix_world = mathutils.Matrix.Identity(4); o.data.transform(M); o.data.materials.append(mat)
    extras_b1.append((o, bone))

# Right Arm (+X) = Heavy Plasma Cannon! Left Arm (-X) = Mechanical Anchor Claw!
add_b1('SPH', (0.0, dome_cy + 0.82, dome_top_z - 0.52), (0.55, 0.24, 0.24), (0, 0, 0), m_cyan, "PirateVisorGlow", "HeadHat")
add_b1('SPH', (0.0, dome_cy + 0.86, 2.55), (0.68, 0.36, 0.68), (0, 0, 0), m_core, "PirateChestCore", "Torso")
add_b1('CYL', ( 2.00, 1.05, 2.65), (0.72, 0.72, 2.05), (90, 0, 0), m_brass, "PiratePlasmaCannon", "Arm_R")
add_b1('CYL', ( 2.00, 2.08, 2.65), (0.52, 0.52, 0.14), (90, 0, 0), m_cyan,  "PirateCannonMuzzle", "Arm_R")
add_b1('BOX', (-2.00, 0.95, 2.35), (0.55, 1.45, 0.35), (0, 0, 0),  m_iron,  "PirateAnchorFluke",  "Arm_L")
add_b1('BOX', (-2.00, 1.65, 2.35), (1.35, 0.35, 0.32), (0, 0, 0),  m_gold,  "PirateAnchorCross",  "Arm_L")

arm1a = create_armature("Scrapbeard_Armature", [
    ("Root",    ( 0.0, 0.0, 0.0), ( 0.0, 0.0, 0.6), None),
    ("Pelvis",  ( 0.0, 0.0, 1.9), ( 0.0, 0.0, 2.3), "Root"),
    ("Torso",   ( 0.0, 0.0, 2.3), ( 0.0, 0.0, 3.6), "Pelvis"),
    ("HeadHat", ( 0.0, 0.0, 3.6), ( 0.0, 0.0, 4.9), "Torso"),
    ("Arm_L",   (-1.3, 0.0, 3.5), (-2.1, 0.3, 2.4), "Torso"),
    ("Arm_R",   ( 1.3, 0.0, 3.5), ( 2.1, 0.3, 2.4), "Torso"),
    ("Leg_L",   (-0.9, 0.0, 1.9), (-1.1, 0.0, 0.9), "Pelvis"),
    ("Shin_L",  (-1.1, 0.0, 0.9), (-1.1, 0.0, 0.0), "Leg_L"),
    ("Leg_R",   ( 0.9, 0.0, 1.9), ( 1.1, 0.0, 0.9), "Pelvis"),
    ("Shin_R",  ( 1.1, 0.0, 0.9), ( 1.1, 0.0, 0.0), "Leg_R"),
])

def w_scrap_body(p):
    if p.z > 3.50:
        t = smoothstep(3.40, 3.85, p.z)
        return {"HeadHat": t, "Torso": 1.0 - t}
    if p.z < 2.05:
        t = smoothstep(2.15, 1.75, p.z)
        return {"Pelvis": t, "Torso": 1.0 - t}
    return {"Torso": 1.0}

def w_scrap_limbs(p):
    side = "R" if p.x >= 0.0 else "L"
    if p.z > 2.20:
        return {f"Arm_{side}": 1.0}
    if p.z > 0.95:
        t = smoothstep(1.25, 0.85, p.z)
        return {f"Leg_{side}": 1.0 - t, f"Shin_{side}": t}
    return {f"Shin_{side}": 1.0}

bind_smooth_weights(body, arm1a, w_scrap_body, 3)
bind_smooth_weights(limb_l, arm1a, w_scrap_limbs, 3)
bind_smooth_weights(limb_r, arm1a, w_scrap_limbs, 3)
bind_rigid_object(hat, arm1a, "HeadHat")
for eo, eb in extras_b1: bind_rigid_object(eo, arm1a, eb)

def sb_idle(a, u):
    s = math.sin(u*TAU); s2 = math.sin(u*TAU*2)
    set_pose_bone(a, "Pelvis",  rx=-4.0, ry=s*4.0, loc=(s*0.08, 0, -0.06 + s2*0.20))
    set_pose_bone(a, "Torso",   rx=-5.0 + s2*7.0, rz=s*16.0)
    set_pose_bone(a, "HeadHat", rx=6.0 - s2*5.0, rz=math.sin(u*TAU)*24.0)
    set_pose_bone(a, "Arm_R",   rx=26.0 + s2*16.0, ry=8.0, rz=-s*10.0)
    set_pose_bone(a, "Arm_L",   rx=-14.0 - s2*16.0, ry=-12.0, rz=s*10.0)
    set_pose_bone(a, "Leg_L",   rx=8.0 + s*6.0); set_pose_bone(a, "Shin_L", rx=-14.0)
    set_pose_bone(a, "Leg_R",   rx=8.0 - s*6.0); set_pose_bone(a, "Shin_R", rx=-14.0)
def sb_stalk(a, u):
    p = u*TAU; s = math.sin(p); c = math.cos(p)
    set_pose_bone(a, "Pelvis", rx=-8.0, ry=s*9.0, rz=-s*14.0, loc=(s*0.12, 0, abs(s)*0.36 - 0.08))
    set_pose_bone(a, "Torso",  rx=-8.0, rz=s*22.0)
    set_pose_bone(a, "HeadHat", rx=8.0, rz=-s*16.0)
    set_pose_bone(a, "Leg_L", rx= s*46.0); set_pose_bone(a, "Shin_L", rx=-max(0, c)*62.0 - 10.0)
    set_pose_bone(a, "Leg_R", rx=-s*46.0); set_pose_bone(a, "Shin_R", rx=-max(0,-c)*62.0 - 10.0)
    set_pose_bone(a, "Arm_L", rx=-s*42.0, ry=-10.0); set_pose_bone(a, "Arm_R", rx=28.0 + s*32.0, ry=8.0)
def sb_attack(a, u):
    # Cannon arm raises high and blasts rapid pirate cannonballs with massive hydraulic recoil + Anchor sweep!
    if u < 0.28:
        t = u/0.28; aim = 74.0*t; kick = 0.0; yaw = -26.0*t; anc = -36.0*t
    elif u < 0.62:
        t = (u-0.28)/0.34; pulse = math.sin(t*math.pi*2.0)**2
        aim = 74.0 + 24.0*pulse; kick = -0.44*math.sin(t*math.pi); yaw = -26.0 + 48.0*t; anc = -36.0 + 110.0*t
    else:
        t = (u-0.62)/0.38; aim = 74.0*(1-t); kick = 0.0; yaw = 22.0*(1-t); anc = 74.0*(1-t)
    set_pose_bone(a, "Pelvis", rx=kick*28.0, rz=yaw*0.45, loc=(0, kick, -0.10*math.sin(u*math.pi)))
    set_pose_bone(a, "Torso",  rx=kick*42.0, rz=yaw)
    set_pose_bone(a, "HeadHat", rx=-kick*20.0, rz=-yaw*0.6)
    set_pose_bone(a, "Arm_R",  rx=aim, ry=12.0)
    set_pose_bone(a, "Arm_L",  rx=anc, ry=-24.0*math.sin(u*math.pi))
def sb_special(a, u):
    # CAPTAIN SCRAPBEARD SIGNATURE: Wind Back Left Pirate Anchor Arm & Hurl Giant Spinning Pirate Anchor!
    if u < 0.40:
        t = u/0.40; s = t*t*(3-2*t)
        yaw = 54.0*s; arm_l_rx = 148.0*s; arm_l_ry = -42.0*s; torso_rx = 22.0*s; y_lunge = -0.35*s
    elif u < 0.68:
        t = (u-0.40)/0.28; s = t*t*(3-2*t)
        yaw = 54.0 - 118.0*s; arm_l_rx = 148.0 - 186.0*s; arm_l_ry = -42.0 + 62.0*s; torso_rx = 22.0 - 54.0*s; y_lunge = -0.35 + 1.25*s
    else:
        t = (u-0.68)/0.32; e = 1.0 - t
        yaw = -64.0*e; arm_l_rx = -38.0*e; arm_l_ry = 20.0*e; torso_rx = -32.0*e; y_lunge = 0.90*e
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Pelvis", rx=torso_rx*0.40, rz=yaw*0.45, loc=(0, y_lunge, -0.18*p))
    set_pose_bone(a, "Torso",  rx=torso_rx*0.60, rz=yaw)
    set_pose_bone(a, "HeadHat", rx=-torso_rx*0.4, rz=-yaw*0.65)
    set_pose_bone(a, "Arm_L",  rx=arm_l_rx, ry=arm_l_ry)
    set_pose_bone(a, "Arm_R",  rx=-32.0*p, ry=28.0*p)
    set_pose_bone(a, "Leg_R",  rx=42.0*p); set_pose_bone(a, "Shin_R", rx=-46.0*p)
    set_pose_bone(a, "Leg_L",  rx=-28.0*p); set_pose_bone(a, "Shin_L", rx=-24.0*p)
def sb_hit(a, u):
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Torso", rx=28.0*p, rz=24.0*p)
    set_pose_bone(a, "HeadHat", rx=22.0*p, ry=-20.0*p)
    set_pose_bone(a, "Arm_L", rx=38.0*p, ry=-28.0*p); set_pose_bone(a, "Arm_R", rx=38.0*p, ry=28.0*p)
def sb_defeat(a, u):
    e = u*u*(3-2*u)
    set_pose_bone(a, "Pelvis", rx=-76.0*e, ry=18.0*e, loc=(0, 0.85*e, -1.55*e))
    set_pose_bone(a, "Torso",  rx=-24.0*e)
    set_pose_bone(a, "HeadHat", rx=-26.0*e, ry=28.0*e)
    set_pose_bone(a, "Arm_L",  rx=58.0*e, ry=-42.0*e); set_pose_bone(a, "Arm_R", rx=64.0*e, ry=44.0*e)
    set_pose_bone(a, "Leg_L",  rx=45.0*e); set_pose_bone(a, "Shin_L", rx=-85.0*e)
    set_pose_bone(a, "Leg_R",  rx=42.0*e); set_pose_bone(a, "Shin_R", rx=-80.0*e)
def sb_dash(a, u):
    # Hydraulic Side-Thruster Evasion Dash with Anchor Guard & Tracking Cannon!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Pelvis",  rx=-12.0*p, ry=20.0*p, loc=(0, 0, 0.55*p - 0.12))
    set_pose_bone(a, "Torso",   rx=-10.0*p, rz=-28.0*p)
    set_pose_bone(a, "HeadHat", rz=28.0*p)
    set_pose_bone(a, "Arm_L",   rx=68.0*p, ry=24.0*p)
    set_pose_bone(a, "Arm_R",   rx=64.0*p, ry=18.0*p)
    set_pose_bone(a, "Leg_L",   rx=38.0*p); set_pose_bone(a, "Shin_L", rx=-52.0*p)
    set_pose_bone(a, "Leg_R",   rx=-26.0*p); set_pose_bone(a, "Shin_R", rx=-34.0*p)
def sb_ultimate(a, u):
    # 360° Dreadnought Broadside Cyclone: Both Cannon & Dread Anchor extended horizontally in a 720° spin!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Pelvis",  rx=-6.0*p, rz=u*720.0, loc=(0, 0, 0.65*p))
    set_pose_bone(a, "Torso",   rx=-8.0*p)
    set_pose_bone(a, "HeadHat", rx=10.0*p)
    set_pose_bone(a, "Arm_R",   rx=88.0*p, ry=52.0*p)
    set_pose_bone(a, "Arm_L",   rx=88.0*p, ry=-52.0*p)
    set_pose_bone(a, "Leg_L",   rx=24.0*p); set_pose_bone(a, "Shin_L", rx=-36.0*p)
    set_pose_bone(a, "Leg_R",   rx=24.0*p); set_pose_bone(a, "Shin_R", rx=-36.0*p)

bake_boss_actions(arm1a, [
    ("Boss_Idle", 48, sb_idle, 2), ("Boss_Stalk", 26, sb_stalk, 1),
    ("Boss_Attack", 26, sb_attack, 1), ("Boss_Special", 38, sb_special, 1),
    ("Boss_Dash", 20, sb_dash, 1), ("Boss_Ultimate", 44, sb_ultimate, 1),
    ("Boss_Hit", 16, sb_hit, 1), ("Boss_Defeat", 36, sb_defeat, 2),
])
all_b1 = robot_parts + [hat] + [eo for eo, _ in extras_b1]
export_animated_boss(arm1a, all_b1, os.path.join(UNITY_BOSS, "CaptainScrapbeard"), "Boss1A_CaptainScrapbeard", os.path.join(ART_BOSS, "steampunk_pirate", "Boss1A_CaptainScrapbeard.blend"), "Boss_Attack", 12)

# ==============================================================================
# 1B. ARACHNO-CORSAIR (Jumping Spider — 19-Bone Articulated 8-Legged Arachnid Rig!)
# ==============================================================================
print("\n=== [2/8] JumpingSpiderBoss (1B — 19-Bone 8-Legged Arachnid Rig!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "jumping_spider_monster", "raw", "Jumping_Spider_Monster.gltf"))
sp_ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(sp_ms)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for m in sp_ms: m.select_set(True)
bpy.context.view_layer.objects.active = sp_ms[0]
if len(sp_ms) > 1: bpy.ops.object.join()
spider = bpy.context.view_layer.objects.active
spider.name = "JumpingSpiderBoss"
mn_sp, mx_sp = normalize_face_posY([spider], target_width=6.4, flip_z180=True, ground_z=0.0)
if spider.data.materials: spider.data.materials[0].name = "Mat_JumpingSpiderBoss"
print(f"  Spider bounds: min={tuple(round(c,2) for c in mn_sp)} max={tuple(round(c,2) for c in mx_sp)}")

# 19-Bone Arachnid Rig: Root, Thorax, Abdomen, HeadFangs + 8 Articulated Legs (Upper+Lower per leg!)
sp_bones = [
    ("Root",      (0.0,  0.0, 0.0), (0.0,  0.0, 0.8), None),
    ("Thorax",    (0.0,  0.2, 1.5), (0.0,  0.9, 1.5), "Root"),
    ("Abdomen",   (0.0, -0.3, 1.6), (0.0, -2.2, 1.8), "Thorax"),
    ("HeadFangs", (0.0,  0.9, 1.4), (0.0,  2.1, 1.3), "Thorax"),
]
leg_angles_y = [1.05, 0.35, -0.35, -1.05]  # 4 legs front-to-back on each side!
for side_sgn, s_lbl in [(-1.0, "L"), (1.0, "R")]:
    for idx, ly in enumerate(leg_angles_y):
        sp_bones.append((f"Leg_{s_lbl}{idx}_Up", (side_sgn*0.85, ly*0.85, 1.45), (side_sgn*2.05, ly*1.55, 2.20), "Thorax"))
        sp_bones.append((f"Leg_{s_lbl}{idx}_Lo", (side_sgn*2.05, ly*1.55, 2.20), (side_sgn*3.00, ly*2.15, 0.05), f"Leg_{s_lbl}{idx}_Up"))

arm1b = create_armature("Spider_Armature", sp_bones)

def w_spider(p):
    ax = abs(p.x)
    # Central body: Abdomen (rear) / Thorax (mid) / HeadFangs (front)
    if ax < 0.95 and -2.6 < p.y < 2.4:
        if p.y < -0.35:
            t = smoothstep(-0.15, -0.65, p.y)
            return {"Abdomen": t, "Thorax": 1.0 - t}
        if p.y > 0.85:
            t = smoothstep(0.70, 1.25, p.y)
            return {"HeadFangs": t, "Thorax": 1.0 - t}
        return {"Thorax": 1.0}
    # 8 radial spider legs mapped to closest leg sector!
    s_lbl = "R" if p.x >= 0.0 else "L"
    # Choose closest leg along Y
    best_i = min(range(4), key=lambda i: abs(p.y - leg_angles_y[i]*1.65))
    up_b = f"Leg_{s_lbl}{best_i}_Up"
    lo_b = f"Leg_{s_lbl}{best_i}_Lo"
    if ax < 1.20:
        t = smoothstep(0.85, 1.20, ax)
        return {up_b: t, "Thorax": 1.0 - t}
    t = smoothstep(1.75, 2.30, ax)
    return {up_b: 1.0 - t, lo_b: t}

bind_smooth_weights(spider, arm1b, w_spider, 3)

def sp_idle(a, u):
    s = math.sin(u*TAU); s2 = math.sin(u*TAU*2)
    set_pose_bone(a, "Thorax",    rx=s*7.0, ry=math.cos(u*TAU)*5.0, loc=(s*0.10, 0, s2*0.24))
    set_pose_bone(a, "Abdomen",   rx=-6.0 + s2*16.0, rz=s*12.0)
    set_pose_bone(a, "HeadFangs", rx=s2*14.0, rz=s*20.0)
    for idx in range(4):
        ph = math.sin(u*TAU*2 + idx*1.2)
        set_pose_bone(a, f"Leg_L{idx}_Up", ry=-8.0 + ph*13.0, rz=ph*10.0)
        set_pose_bone(a, f"Leg_R{idx}_Up", ry= 8.0 - ph*13.0, rz=-ph*10.0)
        set_pose_bone(a, f"Leg_L{idx}_Lo", ry=ph*10.0)
        set_pose_bone(a, f"Leg_R{idx}_Lo", ry=-ph*10.0)
def sp_stalk(a, u):
    # Fast, terrifying 8-leg alternating tripod arachnid scuttle!
    p = u * TAU
    set_pose_bone(a, "Thorax", rx=-6.0, ry=math.sin(p)*8.0, rz=math.cos(p)*6.0, loc=(0, 0, abs(math.sin(p*2))*0.28))
    set_pose_bone(a, "Abdomen", rx=8.0 + math.sin(p*2)*10.0, rz=math.sin(p)*16.0)
    set_pose_bone(a, "HeadFangs", rx=math.cos(p*2)*10.0, rz=-math.sin(p)*14.0)
    for idx in range(4):
        for s_lbl, sgn in [("L", -1.0), ("R", 1.0)]:
            phase = p + (0.0 if (idx + (0 if s_lbl=="L" else 1)) % 2 == 0 else math.pi)
            lift = max(0.0, math.sin(phase)) * 38.0
            swing = math.cos(phase) * 30.0
            set_pose_bone(a, f"Leg_{s_lbl}{idx}_Up", ry=sgn*lift, rz=swing)
            set_pose_bone(a, f"Leg_{s_lbl}{idx}_Lo", ry=-sgn*lift*0.75)
def sp_attack(a, u):
    # Front 4 legs rear high into the air & fangs whip forward spitting toxic venom!
    if u < 0.32:
        t = u/0.32; rear = 36.0*t; z = 0.82*t; y = -0.35*t; fang = 24.0*t
    elif u < 0.64:
        t = (u-0.32)/0.32; s = t*t*(3-2*t); rear = 36.0 - 52.0*s; z = 0.82*(1-s*0.7); y = -0.35 + 1.20*s; fang = 24.0 - 54.0*s
    else:
        t = (u-0.64)/0.36; e = 1-t; rear = -16.0*e; z = 0.25*e; y = 0.85*e; fang = -30.0*e
    p = math.sin(u * math.pi)
    set_pose_bone(a, "Thorax", rx=rear, loc=(0, y, z))
    set_pose_bone(a, "Abdomen", rx=-rear*0.75)
    set_pose_bone(a, "HeadFangs", rx=fang)
    for idx in (0, 1):
        set_pose_bone(a, f"Leg_L{idx}_Up", rx=52.0*p, ry=-52.0*p, rz=-34.0*p)
        set_pose_bone(a, f"Leg_R{idx}_Up", rx=52.0*p, ry= 52.0*p, rz= 34.0*p)
        set_pose_bone(a, f"Leg_L{idx}_Lo", ry=24.0*p)
        set_pose_bone(a, f"Leg_R{idx}_Lo", ry=-24.0*p)
def sp_special(a, u):
    # Signature Jumping Spider Deep Crouch -> Giant 3.4m Sky Leap -> Ground Slam!
    if u < 0.30:
        t = u/0.30; z = -0.72*t; pitch = -18.0*t; leg_splay = 28.0*t
    elif u < 0.74:
        t = (u-0.30)/0.44; arc = math.sin(t*math.pi); z = 3.45*arc; pitch = 32.0 - 60.0*t; leg_splay = -40.0*arc
    else:
        t = (u-0.74)/0.26; z = -0.62*(1-t); pitch = -20.0*(1-t); leg_splay = 32.0*(1-t)
    set_pose_bone(a, "Thorax", rx=pitch, loc=(0, 0, z))
    set_pose_bone(a, "Abdomen", rx=-pitch*0.7)
    for idx in range(4):
        set_pose_bone(a, f"Leg_L{idx}_Up", ry=-leg_splay)
        set_pose_bone(a, f"Leg_R{idx}_Up", ry= leg_splay)
        set_pose_bone(a, f"Leg_L{idx}_Lo", ry= leg_splay*0.85)
        set_pose_bone(a, f"Leg_R{idx}_Lo", ry=-leg_splay*0.85)
def sp_hit(a, u):
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Thorax", rx=22.0*p, ry=16.0*p, loc=(0, -0.45*p, 0.22*p))
    set_pose_bone(a, "Abdomen", rx=24.0*p)
def sp_defeat(a, u):
    e = u*u*(3-2*u)
    set_pose_bone(a, "Thorax", rx=22.0*e, ry=165.0*e, loc=(0, 0, -0.45*e))
    set_pose_bone(a, "Abdomen", rx=-28.0*e)
    for idx in range(4):
        set_pose_bone(a, f"Leg_L{idx}_Up", ry=-42.0*e); set_pose_bone(a, f"Leg_L{idx}_Lo", ry=-76.0*e)
        set_pose_bone(a, f"Leg_R{idx}_Up", ry= 42.0*e); set_pose_bone(a, f"Leg_R{idx}_Lo", ry= 76.0*e)
def sp_dash(a, u):
    # Lightning-fast lateral 8-leg crab-scuttle burst!
    p = math.sin(u*math.pi)
    w = math.sin(u*TAU*2)
    set_pose_bone(a, "Thorax", ry=24.0*p, rz=-14.0*p, loc=(0, 0, 0.72*p))
    set_pose_bone(a, "Abdomen", ry=-18.0*p, rz=16.0*p)
    for idx in range(4):
        set_pose_bone(a, f"Leg_L{idx}_Up", ry=-38.0*p + w*16.0, rz=w*22.0)
        set_pose_bone(a, f"Leg_R{idx}_Up", ry= 22.0*p - w*16.0, rz=-w*22.0)
def sp_ultimate(a, u):
    # Brood-Queen Skyward Abdomen Mortar Launch & Rapid 8-Leg Stomp!
    p = math.sin(u*math.pi)
    pulse = math.sin(u*TAU*3.0) * p
    set_pose_bone(a, "Thorax", rx=-28.0*p + pulse*8.0, loc=(0, -0.25*p, 0.95*p))
    set_pose_bone(a, "Abdomen", rx=62.0*p + pulse*14.0)
    set_pose_bone(a, "HeadFangs", rx=28.0*p, rz=pulse*18.0)
    for idx in range(4):
        ph = math.sin(u*TAU*3.0 + idx*1.4) * p
        set_pose_bone(a, f"Leg_L{idx}_Up", ry=-32.0*p + ph*24.0, rz=ph*18.0)
        set_pose_bone(a, f"Leg_R{idx}_Up", ry= 32.0*p - ph*24.0, rz=-ph*18.0)

bake_boss_actions(arm1b, [
    ("Boss_Idle", 46, sp_idle, 2), ("Boss_Stalk", 20, sp_stalk, 1),
    ("Boss_Attack", 26, sp_attack, 1), ("Boss_Special", 38, sp_special, 1),
    ("Boss_Dash", 18, sp_dash, 1), ("Boss_Ultimate", 42, sp_ultimate, 1),
    ("Boss_Hit", 16, sp_hit, 1), ("Boss_Defeat", 36, sp_defeat, 2),
])
export_animated_boss(arm1b, [spider], os.path.join(UNITY_BOSS, "JumpingSpider"), "JumpingSpiderBoss", os.path.join(ART_BOSS, "jumping_spider_monster", "JumpingSpiderBoss.blend"), "Boss_Attack", 12)

# ==============================================================================
# 2A. CINDERFANG BEHEMOTH (Infernal Magma Hound — 11-Bone Quadruped Rig!)
# ==============================================================================
print("\n=== [3/8] Boss2A_MagmaHound (11-Bone Quadruped Volcanic Hound!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "infernal_magma_hound", "raw", "Infernal_Magma_Hound_-_Free_Lava_Creature_Asset.glb"))
b2 = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b2)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn2, mx2 = normalize_face_posY(b2, target_height=3.9, flip_z180=True, ground_z=0.0)
o2 = b2[0]; o2.name = "Boss2A_MagmaHound"

m_obsid = make_mat("Mat_MagmaObsidian",  (0.10, 0.07, 0.08), 0.44, 0.38)
m_char  = make_mat("Mat_MagmaCharCrust", (0.32, 0.10, 0.05), 0.52, 0.22)
m_lava  = make_mat("Mat_MagmaLavaVeins", (0.95, 0.24, 0.02), 0.24, 0.05, (1.0, 0.26, 0.02), 2.1)
m_flare = make_mat("Mat_MagmaHotCore",   (1.00, 0.58, 0.08), 0.18, 0.00, (1.0, 0.52, 0.06), 2.8)
o2.data.materials.clear()
for m in [m_obsid, m_char, m_lava, m_flare]: o2.data.materials.append(m)
bm = bmesh.new(); bm.from_mesh(o2.data)
for f in bm.faces:
    c = f.calc_center_median()
    n = math.sin(c.x * 6.2 + c.z * 4.6) * math.cos(c.y * 5.2 - c.z * 3.4)
    if c.y > mx2.y - 0.75 and 2.55 < c.z < 3.05 and 0.12 < abs(c.x) < 0.42: f.material_index = 3
    elif c.z < 0.26: f.material_index = 2
    elif c.z > 3.25: f.material_index = 3
    elif n > 0.70: f.material_index = 2
    elif n > 0.22: f.material_index = 1
    else: f.material_index = 0
bm.to_mesh(o2.data); bm.free()

arm2a = create_armature("MagmaHound_Armature", [
    ("Root",       ( 0.0,  0.0, 0.0), ( 0.0,  0.0, 0.6), None),
    ("Pelvis",     ( 0.0, -0.9, 1.9), ( 0.0, -0.3, 2.0), "Root"),
    ("Spine",      ( 0.0, -0.3, 2.0), ( 0.0,  0.6, 2.2), "Pelvis"),
    ("Chest",      ( 0.0,  0.6, 2.2), ( 0.0,  1.2, 2.4), "Spine"),
    ("Neck",       ( 0.0,  1.2, 2.4), ( 0.0,  1.8, 2.7), "Chest"),
    ("Head",       ( 0.0,  1.8, 2.7), ( 0.0,  2.5, 3.0), "Neck"),
    ("Tail_1",     ( 0.0, -1.0, 1.9), ( 0.0, -1.9, 2.1), "Pelvis"),
    ("Tail_2",     ( 0.0, -1.9, 2.1), ( 0.0, -2.7, 2.4), "Tail_1"),
    ("Leg_FL",     (-0.55, 1.0, 1.9), (-0.58, 1.05, 0.92), "Chest"),
    ("Leg_FL_Lo",  (-0.58, 1.05, 0.92), (-0.60, 1.1, 0.0), "Leg_FL"),
    ("Leg_FR",     ( 0.55, 1.0, 1.9), ( 0.58, 1.05, 0.92), "Chest"),
    ("Leg_FR_Lo",  ( 0.58, 1.05, 0.92), ( 0.60, 1.1, 0.0), "Leg_FR"),
    ("Leg_BL",     (-0.55,-0.9, 1.8), (-0.58,-0.95, 0.88), "Pelvis"),
    ("Leg_BL_Lo",  (-0.58,-0.95, 0.88), (-0.60,-1.0, 0.0), "Leg_BL"),
    ("Leg_BR",     ( 0.55,-0.9, 1.8), ( 0.58,-0.95, 0.88), "Pelvis"),
    ("Leg_BR_Lo",  ( 0.58,-0.95, 0.88), ( 0.60,-1.0, 0.0), "Leg_BR"),
])

def make_quad_weight_fn(mn, mx, leg_cut_z, head_y, tail_y, front_leg_y):
    knee_z = leg_cut_z * 0.52
    def wf(p):
        if p.y < tail_y:
            t = smoothstep(tail_y, mn.y + 0.35, p.y)
            return {"Tail_1": 1.0 - t, "Tail_2": t}
        if p.z < leg_cut_z:
            side = "R" if p.x >= 0.0 else "L"
            fb = "F" if p.y >= front_leg_y else "B"
            par = "Chest" if fb == "F" else "Pelvis"
            up_b = f"Leg_{fb}{side}"
            lo_b = f"Leg_{fb}{side}_Lo"
            if p.z > knee_z + 0.15:
                t = smoothstep(leg_cut_z, knee_z + 0.15, p.z)
                return {up_b: t, par: 1.0 - t}
            t = smoothstep(knee_z + 0.20, knee_z - 0.25, p.z)
            return {up_b: 1.0 - t, lo_b: t}
        if p.y > head_y + 0.35:
            t = smoothstep(head_y + 0.20, head_y + 0.70, p.y)
            return {"Head": t, "Neck": 1.0 - t}
        if p.y > head_y - 0.25:
            t = smoothstep(head_y - 0.30, head_y + 0.25, p.y)
            return {"Neck": t, "Chest": 1.0 - t}
        if p.y > front_leg_y:
            t = smoothstep(front_leg_y - 0.35, front_leg_y + 0.40, p.y)
            return {"Chest": t, "Spine": 1.0 - t}
        t = smoothstep(-0.9, 0.15, p.y)
        return {"Spine": t, "Pelvis": 1.0 - t}
    return wf

bind_smooth_weights(o2, arm2a, make_quad_weight_fn(mn2, mx2, leg_cut_z=1.75, head_y=1.35, tail_y=-1.45, front_leg_y=0.15), 4)
bake_boss_actions(arm2a, build_quadruped_actions(has_tail3=False, scale_bob=0.28, mode="lava"))
export_animated_boss(arm2a, [o2], os.path.join(UNITY_BOSS, "MagmaHound"), "Boss2A_MagmaHound", os.path.join(ART_BOSS, "infernal_magma_hound", "Boss2A_MagmaHound.blend"), "Boss_Special", 16)

# ==============================================================================
# 2B. EMBER HELLHOUND (NEW CC-BY 4.0 FROM DOWNLOADS — Voxel Remesh -> 12k tris + 11-Bone Rig!)
# ==============================================================================
print("\n=== [4/8] Boss2B_EmberHellhound (NEW CC-BY 4.0 — Horned Demon Hound!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "ember_hellhound", "raw", "Ember_Hellhound.glb"))
eh_ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(eh_ms)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for m in eh_ms: m.select_set(True)
bpy.context.view_layer.objects.active = eh_ms[0]
bpy.ops.object.join()
o2b = bpy.context.view_layer.objects.active
o2b.name = "Boss2B_EmberHellhound"

# Watertight Voxel Remesh -> Crisp 12,000-tri game-ready WebGL boss mesh!
rem = o2b.modifiers.new("Remesh", type='REMESH')
rem.mode = 'VOXEL'; rem.voxel_size = 0.0068; rem.use_smooth_shade = True
bpy.ops.object.modifier_apply(modifier=rem.name)
o2b.data.calc_loop_triangles()
dec = o2b.modifiers.new("Dec", type='DECIMATE')
dec.ratio = min(1.0, 12000.0 / max(len(o2b.data.loop_triangles), 1))
bpy.ops.object.modifier_apply(modifier=dec.name)
mn2b, mx2b = normalize_face_posY([o2b], target_height=4.2, flip_z180=True, ground_z=0.0)
print(f"  EmberHellhound bounds: min={tuple(round(c,2) for c in mn2b)} max={tuple(round(c,2) for c in mx2b)}")

m_eh_hide  = make_mat("Mat_EmberHide",    (0.11, 0.06, 0.07), 0.48, 0.30)
m_eh_scale = make_mat("Mat_EmberCrimson", (0.44, 0.08, 0.06), 0.42, 0.25)
m_eh_horn  = make_mat("Mat_EmberHorn",    (0.88, 0.22, 0.04), 0.22, 0.15, (1.0, 0.26, 0.04), 2.5)
m_eh_core  = make_mat("Mat_EmberGlow",    (1.00, 0.64, 0.10), 0.16, 0.00, (1.0, 0.60, 0.08), 3.4)
o2b.data.materials.clear()
for m in [m_eh_hide, m_eh_scale, m_eh_horn, m_eh_core]: o2b.data.materials.append(m)
bm = bmesh.new(); bm.from_mesh(o2b.data)
for f in bm.faces:
    c = f.calc_center_median()
    crack = abs(math.sin(c.x * 8.5 + c.y * 5.2 + c.z * 3.0) + math.cos(c.y * 7.4 - c.z * 6.2))
    if c.z > mx2b.z - 0.42 and c.y > 0.5: f.material_index = 2  # Blazing molten horn tips!
    elif c.y > mx2b.y - 0.72 and 2.82 < c.z < 3.06 and 0.14 < abs(c.x) < 0.34: f.material_index = 3  # Piercing demon eyes!
    elif c.z < 0.22: f.material_index = 2  # Molten claw tips
    elif crack < 0.12 and 0.8 < c.z < 2.9: f.material_index = 2  # Thin razor-sharp magma fissures!
    elif c.z > 2.45 and c.y < 1.2: f.material_index = 1  # Scorched crimson dorsal mane & spine ridges
    elif crack < 0.42: f.material_index = 1  # Dark crimson demon plating
    else: f.material_index = 0  # Volcanic black hellhound hide
bm.to_mesh(o2b.data); bm.free()

arm2b = create_armature("EmberHellhound_Armature", [
    ("Root",       ( 0.0,  0.0, 0.0), ( 0.0,  0.0, 0.6), None),
    ("Pelvis",     ( 0.0, -1.0, 1.9), ( 0.0, -0.3, 2.0), "Root"),
    ("Spine",      ( 0.0, -0.3, 2.0), ( 0.0,  0.6, 2.2), "Pelvis"),
    ("Chest",      ( 0.0,  0.6, 2.2), ( 0.0,  1.2, 2.5), "Spine"),
    ("Neck",       ( 0.0,  1.2, 2.5), ( 0.0,  1.8, 2.9), "Chest"),
    ("Head",       ( 0.0,  1.8, 2.9), ( 0.0,  2.6, 3.3), "Neck"),
    ("Tail_1",     ( 0.0, -1.1, 1.9), ( 0.0, -2.0, 1.7), "Pelvis"),
    ("Tail_2",     ( 0.0, -2.0, 1.7), ( 0.0, -2.9, 2.0), "Tail_1"),
    ("Leg_FL",     (-0.55, 1.0, 1.9), (-0.55, 1.0, 0.92), "Chest"),
    ("Leg_FL_Lo",  (-0.55, 1.0, 0.92), (-0.55, 1.0, 0.0), "Leg_FL"),
    ("Leg_FR",     ( 0.55, 1.0, 1.9), ( 0.55, 1.0, 0.92), "Chest"),
    ("Leg_FR_Lo",  ( 0.55, 1.0, 0.92), ( 0.55, 1.0, 0.0), "Leg_FR"),
    ("Leg_BL",     (-0.55,-0.9, 1.8), (-0.55,-0.9, 0.88), "Pelvis"),
    ("Leg_BL_Lo",  (-0.55,-0.9, 0.88), (-0.55,-0.9, 0.0), "Leg_BL"),
    ("Leg_BR",     ( 0.55,-0.9, 1.8), ( 0.55,-0.9, 0.88), "Pelvis"),
    ("Leg_BR_Lo",  ( 0.55,-0.9, 0.88), ( 0.55,-0.9, 0.0), "Leg_BR"),
])
bind_smooth_weights(o2b, arm2b, make_quad_weight_fn(mn2b, mx2b, leg_cut_z=1.70, head_y=1.35, tail_y=-1.40, front_leg_y=0.15), 4)
bake_boss_actions(arm2b, build_quadruped_actions(has_tail3=False, scale_bob=0.30, mode="hellfire"))
export_animated_boss(arm2b, [o2b], os.path.join(UNITY_BOSS, "EmberHellhound"), "Boss2B_EmberHellhound", os.path.join(ART_BOSS, "ember_hellhound", "Boss2B_EmberHellhound.blend"), "Boss_Special", 16)

# ==============================================================================
# 3A. CRYO-LEVIATHAN (Ice Elemental — 10-Bone Glacial Titan Rig!)
# ==============================================================================
print("\n=== [5/8] Boss3A_IceElemental (10-Bone Glacial Titan!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "ice_elemental", "raw", "Ice_Elemental.glb"))
b3 = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b3)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn3, mx3 = normalize_face_posY(b3, target_height=5.2, flip_z180=True, ground_z=0.0)
o3 = b3[0]; o3.name = "Boss3A_IceElemental"

m_ice_deep = make_mat("Mat_CryoDeepGlacier", (0.10, 0.38, 0.72), 0.18, 0.22)
m_ice_mid  = make_mat("Mat_CryoFrostArmor",  (0.42, 0.80, 0.98), 0.22, 0.15)
m_ice_tip  = make_mat("Mat_CryoSnowCrystal", (0.86, 0.97, 1.00), 0.14, 0.10, (0.45, 0.85, 1.0), 1.1)
m_ice_core = make_mat("Mat_CryoEnergyCore",  (0.28, 0.96, 1.00), 0.12, 0.05, (0.24, 0.95, 1.0), 3.8)
o3.data.materials.clear()
for m in [m_ice_deep, m_ice_mid, m_ice_tip, m_ice_core]: o3.data.materials.append(m)
bm = bmesh.new(); bm.from_mesh(o3.data)
for f in bm.faces:
    c = f.calc_center_median()
    n = math.sin(c.x * 3.8 + c.y * 3.2) * math.cos(c.z * 3.5)
    if (2.3 < c.z < 3.6 and abs(c.x) < 0.72 and c.y > 0.15) or (3.6 < c.z < 4.25 and abs(c.x) < 0.45 and c.y > 0.3): f.material_index = 3
    elif c.z > 4.25 or (c.z > 3.4 and abs(c.x) > 1.25): f.material_index = 2
    elif n > 0.15: f.material_index = 1
    else: f.material_index = 0
bm.to_mesh(o3.data); bm.free()

arm3a = create_armature("IceElemental_Armature", [
    ("Root",      ( 0.0, 0.0, 0.0), ( 0.0, 0.0, 0.7), None),
    ("Pelvis",    ( 0.0, 0.0, 1.8), ( 0.0, 0.0, 2.3), "Root"),
    ("Torso",     ( 0.0, 0.0, 2.3), ( 0.0, 0.0, 3.8), "Pelvis"),
    ("HeadCrown", ( 0.0, 0.0, 3.8), ( 0.0, 0.0, 5.0), "Torso"),
    ("Arm_L",     (-1.1, 0.0, 3.7), (-1.8, 0.2, 2.7), "Torso"),
    ("Forearm_L", (-1.8, 0.2, 2.7), (-2.1, 0.4, 1.6), "Arm_L"),
    ("Arm_R",     ( 1.1, 0.0, 3.7), ( 1.8, 0.2, 2.7), "Torso"),
    ("Forearm_R", ( 1.8, 0.2, 2.7), ( 2.1, 0.4, 1.6), "Arm_R"),
    ("Leg_L",     (-0.75, 0.0, 1.8), (-0.85, 0.0, 0.0), "Pelvis"),
    ("Leg_R",     ( 0.75, 0.0, 1.8), ( 0.85, 0.0, 0.0), "Pelvis"),
])

def w_ice(p):
    if p.z > 3.75 and abs(p.x) < 0.85:
        t = smoothstep(3.65, 4.15, p.z)
        return {"HeadCrown": t, "Torso": 1.0 - t}
    if p.z > 1.95 and abs(p.x) > 0.95:
        s = "R" if p.x > 0 else "L"
        ax = abs(p.x)
        if ax < 1.30:
            t = smoothstep(0.95, 1.30, ax)
            return {f"Arm_{s}": t, "Torso": 1.0 - t}
        t = smoothstep(2.90, 2.20, p.z)
        return {f"Arm_{s}": 1.0 - t, f"Forearm_{s}": t}
    if p.z < 1.85:
        s = "R" if p.x >= 0 else "L"
        t = smoothstep(1.90, 1.30, p.z)
        return {f"Leg_{s}": t, "Pelvis": 1.0 - t}
    t = smoothstep(1.85, 2.45, p.z)
    return {"Torso": t, "Pelvis": 1.0 - t}

bind_smooth_weights(o3, arm3a, w_ice, 4)

def ice_idle(a, u):
    s = math.sin(u*TAU); s2 = math.sin(u*TAU*2)
    set_pose_bone(a, "Pelvis", rx=-3.0, ry=s*4.0, loc=(s*0.08, 0, s2*0.24))
    set_pose_bone(a, "Torso", rx=-4.0 + s2*8.0, rz=s*16.0)
    set_pose_bone(a, "HeadCrown", rx=4.0, rz=-s*18.0)
    set_pose_bone(a, "Arm_L", rx=14.0 + s*20.0, ry=-16.0 - s2*10.0); set_pose_bone(a, "Forearm_L", rx=24.0 + s2*12.0)
    set_pose_bone(a, "Arm_R", rx=14.0 - s*20.0, ry=16.0 + s2*10.0); set_pose_bone(a, "Forearm_R", rx=24.0 - s2*12.0)
def ice_stalk(a, u):
    p = u*TAU; s = math.sin(p)
    set_pose_bone(a, "Pelvis", rx=-8.0, ry=s*11.0, rz=-s*12.0, loc=(s*0.14, 0, abs(s)*0.38 - 0.08))
    set_pose_bone(a, "Torso", rx=-8.0, rz=s*24.0)
    set_pose_bone(a, "HeadCrown", rz=-s*16.0)
    set_pose_bone(a, "Leg_L", rx=s*44.0); set_pose_bone(a, "Leg_R", rx=-s*44.0)
    set_pose_bone(a, "Arm_L", rx=-s*50.0, ry=-12.0); set_pose_bone(a, "Arm_R", rx=s*50.0, ry=12.0)
    set_pose_bone(a, "Forearm_L", rx=26.0 + max(0,-s)*24.0); set_pose_bone(a, "Forearm_R", rx=26.0 + max(0,s)*24.0)
def ice_attack(a, u):
    # Heavy Glacial Ice-Shard Hurl & Right Fist Smash!
    if u < 0.34:
        t = u/0.34; arm = 122.0*t; yaw = -44.0*t; lean = 16.0*t
    elif u < 0.64:
        t = (u-0.34)/0.30; s = t*t*(3-2*t); arm = 122.0 - 152.0*s; yaw = -44.0 + 104.0*s; lean = 16.0 - 44.0*s
    else:
        t = (u-0.64)/0.36; arm = -30.0*(1-t); yaw = 60.0*(1-t); lean = -28.0*(1-t)
    set_pose_bone(a, "Pelvis", loc=(0, 0.45*math.sin(u*math.pi), -0.14*math.sin(u*math.pi)))
    set_pose_bone(a, "Torso", rx=lean, rz=yaw)
    set_pose_bone(a, "Arm_R", rx=arm, ry=20.0); set_pose_bone(a, "Forearm_R", rx=28.0)
    set_pose_bone(a, "Arm_L", rx=-32.0*math.sin(u*math.pi), ry=-28.0*math.sin(u*math.pi))
def ice_special(a, u):
    # Dual-Arm Blizzard Supernova Leap-Slam!
    if u < 0.44:
        t = u/0.44; s = t*t*(3-2*t); lift = 156.0*s; torso = 28.0*s; z = 1.65*math.sin(t*math.pi*0.65)
    elif u < 0.70:
        t = (u-0.44)/0.26; s = t*t; lift = 156.0 - 184.0*s; torso = 28.0 - 66.0*s; z = 1.45*(1-s) - 0.45*s
    else:
        t = (u-0.70)/0.30; lift = -28.0*(1-t); torso = -38.0*(1-t); z = -0.45*(1-t)
    set_pose_bone(a, "Pelvis", loc=(0, 0.35*math.sin(u*math.pi), z))
    set_pose_bone(a, "Torso", rx=torso)
    set_pose_bone(a, "Arm_L", rx=lift, ry=-16.0); set_pose_bone(a, "Arm_R", rx=lift, ry=16.0)
    set_pose_bone(a, "Forearm_L", rx=32.0); set_pose_bone(a, "Forearm_R", rx=32.0)
def ice_hit(a, u):
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Torso", rx=28.0*p, rz=-24.0*p)
    set_pose_bone(a, "Arm_L", rx=34.0*p, ry=-30.0*p); set_pose_bone(a, "Arm_R", rx=34.0*p, ry=30.0*p)
def ice_defeat(a, u):
    e = u*u*(3-2*u)
    set_pose_bone(a, "Pelvis", rx=-78.0*e, ry=-22.0*e, loc=(0, 0.9*e, -1.6*e))
    set_pose_bone(a, "Arm_L", rx=65.0*e, ry=-45.0*e); set_pose_bone(a, "Arm_R", rx=58.0*e, ry=45.0*e)
def ice_dash(a, u):
    # Glacial Ice-Skate Lateral Surge with Sweeping Frost Guard!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Pelvis", rx=-10.0*p, ry=24.0*p, loc=(0, 0, 0.48*p - 0.10))
    set_pose_bone(a, "Torso", rx=-12.0*p, rz=-30.0*p)
    set_pose_bone(a, "HeadCrown", rz=26.0*p)
    set_pose_bone(a, "Arm_L", rx=72.0*p, ry=-34.0*p); set_pose_bone(a, "Forearm_L", rx=36.0*p)
    set_pose_bone(a, "Arm_R", rx=44.0*p, ry=28.0*p)
    set_pose_bone(a, "Leg_L", rx=34.0*p); set_pose_bone(a, "Leg_R", rx=-28.0*p)
def ice_ultimate(a, u):
    # Absolute-Zero Blizzard Sky-Summon -> Thunderous Two-Handed Glacial Clap!
    if u < 0.46:
        t = u/0.46; s = t*t*(3-2*t); z = 1.95*s; arm_rx = 135.0*s; arm_ry = 68.0*s; torso = 24.0*s
    elif u < 0.72:
        t = (u-0.46)/0.26; s = t*t*(3-2*t); z = 1.95*(1-s*0.4); arm_rx = 135.0 - 52.0*s; arm_ry = 68.0 - 98.0*s; torso = 24.0 - 46.0*s
    else:
        t = (u-0.72)/0.28; e = 1.0 - t; z = 1.17*e; arm_rx = 83.0*e; arm_ry = -30.0*e; torso = -22.0*e
    set_pose_bone(a, "Pelvis", loc=(0, 0, z))
    set_pose_bone(a, "Torso", rx=torso)
    set_pose_bone(a, "HeadCrown", rx=-torso*0.6)
    set_pose_bone(a, "Arm_L", rx=arm_rx, ry=-arm_ry); set_pose_bone(a, "Forearm_L", rx=28.0)
    set_pose_bone(a, "Arm_R", rx=arm_rx, ry= arm_ry); set_pose_bone(a, "Forearm_R", rx=28.0)

bake_boss_actions(arm3a, [
    ("Boss_Idle", 48, ice_idle, 2), ("Boss_Stalk", 28, ice_stalk, 1),
    ("Boss_Attack", 28, ice_attack, 1), ("Boss_Special", 40, ice_special, 1),
    ("Boss_Dash", 20, ice_dash, 1), ("Boss_Ultimate", 44, ice_ultimate, 1),
    ("Boss_Hit", 16, ice_hit, 1), ("Boss_Defeat", 36, ice_defeat, 2),
])
export_animated_boss(arm3a, [o3], os.path.join(UNITY_BOSS, "IceElemental"), "Boss3A_IceElemental", os.path.join(ART_BOSS, "ice_elemental", "Boss3A_IceElemental.blend"), "Boss_Special", 15)

# ==============================================================================
# 3B. GLACIER STALKER (NEW RECOVERED CC-BY 4.0 FROST PREDATOR — 12-Bone Apex Polar Beast!)
# ==============================================================================
print("\n=== [6/8] Boss3B_FrostPredator (NEW CC-BY 4.0 — 12-Bone Apex Polar Beast!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "frost_predator", "raw", "Four_Legged_Frost_Predator_Full.glb"))
fp_ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(fp_ms)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for m in fp_ms: m.select_set(True)
bpy.context.view_layer.objects.active = fp_ms[0]
bpy.ops.object.join()
o3b = bpy.context.view_layer.objects.active
o3b.name = "Boss3B_FrostPredator"
bm = bmesh.new(); bm.from_mesh(o3b.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.002)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(o3b.data); bm.free()
mn3b, mx3b = normalize_face_posY([o3b], target_height=3.6, flip_z180=True, ground_z=0.0)
print(f"  FrostPredator bounds: min={tuple(round(c,2) for c in mn3b)} max={tuple(round(c,2) for c in mx3b)}")

m_fp_hide  = make_mat("Mat_FrostPredHide",  (0.14, 0.24, 0.42), 0.46, 0.18)
m_fp_fur   = make_mat("Mat_FrostPredFur",   (0.74, 0.90, 0.99), 0.56, 0.05)
m_fp_claw  = make_mat("Mat_FrostPredClaw",  (0.16, 0.88, 1.00), 0.18, 0.30, (0.20, 0.88, 1.0), 2.2)
m_fp_eye   = make_mat("Mat_FrostPredGlow",  (0.45, 0.98, 1.00), 0.12, 0.00, (0.35, 0.98, 1.0), 3.6)
o3b.data.materials.clear()
for m in [m_fp_hide, m_fp_fur, m_fp_claw, m_fp_eye]: o3b.data.materials.append(m)
bm = bmesh.new(); bm.from_mesh(o3b.data)
for f in bm.faces:
    c = f.calc_center_median()
    if c.y > mx3b.y - 1.15 and 1.98 < c.z < 2.22 and 0.22 < abs(c.x) < 0.48: f.material_index = 3  # Two piercing glowing ice-blue predator eyes!
    elif c.z < 0.26 or (c.y > mx3b.y - 0.82 and 1.38 < c.z < 1.72 and abs(c.x) < 0.32): f.material_index = 2  # Razor crystalline ice claws & fangs!
    elif c.z > 2.38 or (c.y < mn3b.y + 1.4 and c.z > 1.3): f.material_index = 1  # Snowy glacier dorsal ridge & tail tip!
    else: f.material_index = 0  # Deep arctic slate predator hide
bm.to_mesh(o3b.data); bm.free()

arm3b = create_armature("FrostPredator_Armature", [
    ("Root",       ( 0.0,  0.0, 0.0), ( 0.0,  0.0, 0.6), None),
    ("Pelvis",     ( 0.0, -0.8, 1.7), ( 0.0,  0.2, 1.9), "Root"),
    ("Spine",      ( 0.0,  0.2, 1.9), ( 0.0,  1.2, 2.3), "Pelvis"),
    ("Chest",      ( 0.0,  1.2, 2.3), ( 0.0,  2.0, 2.4), "Spine"),
    ("Neck",       ( 0.0,  2.0, 2.4), ( 0.0,  2.7, 2.3), "Chest"),
    ("Head",       ( 0.0,  2.7, 2.3), ( 0.0,  3.6, 2.1), "Neck"),
    ("Tail_1",     ( 0.0, -0.9, 1.7), ( 0.0, -2.5, 1.7), "Pelvis"),
    ("Tail_2",     ( 0.0, -2.5, 1.7), ( 0.0, -4.1, 1.4), "Tail_1"),
    ("Tail_3",     ( 0.0, -4.1, 1.4), ( 0.0, -5.6, 1.3), "Tail_2"),
    ("Leg_FL",     (-1.1,  1.7, 1.9), (-1.4,  2.0, 0.92), "Chest"),
    ("Leg_FL_Lo",  (-1.4,  2.0, 0.92), (-1.7, 2.3, 0.0), "Leg_FL"),
    ("Leg_FR",     ( 1.1,  1.7, 1.9), ( 1.4,  2.0, 0.92), "Chest"),
    ("Leg_FR_Lo",  ( 1.4,  2.0, 0.92), ( 1.7, 2.3, 0.0), "Leg_FR"),
    ("Leg_BL",     (-0.8, -0.7, 1.7), (-0.85,-0.65, 0.85), "Pelvis"),
    ("Leg_BL_Lo",  (-0.85,-0.65, 0.85), (-0.9,-0.6, 0.0), "Leg_BL"),
    ("Leg_BR",     ( 0.8, -0.7, 1.7), ( 0.85,-0.65, 0.85), "Pelvis"),
    ("Leg_BR_Lo",  ( 0.85,-0.65, 0.85), ( 0.9,-0.6, 0.0), "Leg_BR"),
])

def w_frost_pred(p):
    if p.y < -1.25:
        if p.y > -2.75:
            t = smoothstep(-1.25, -2.75, p.y)
            return {"Tail_1": 1.0 - t, "Tail_2": t}
        t = smoothstep(-2.75, -4.55, p.y)
        return {"Tail_2": 1.0 - t, "Tail_3": t}
    if p.z < 1.55 or (abs(p.x) > 0.95 and p.y > 0.8):
        side = "R" if p.x >= 0 else "L"
        fb = "F" if p.y >= 0.45 else "B"
        par = "Chest" if fb == "F" else "Pelvis"
        up_b = f"Leg_{fb}{side}"
        lo_b = f"Leg_{fb}{side}_Lo"
        if p.z > 0.95:
            t = max(smoothstep(1.90, 1.05, p.z), smoothstep(0.85, 1.25, abs(p.x)) if fb == "F" else 0.0)
            return {up_b: t, par: 1.0 - t}
        t = smoothstep(1.05, 0.55, p.z)
        return {up_b: 1.0 - t, lo_b: t}
    if p.y > 2.65:
        t = smoothstep(2.45, 3.05, p.y)
        return {"Head": t, "Neck": 1.0 - t}
    if p.y > 1.90:
        t = smoothstep(1.75, 2.35, p.y)
        return {"Neck": t, "Chest": 1.0 - t}
    if p.y > 0.55:
        t = smoothstep(0.45, 1.35, p.y)
        return {"Chest": t, "Spine": 1.0 - t}
    t = smoothstep(-0.95, 0.35, p.y)
    return {"Spine": t, "Pelvis": 1.0 - t}

bind_smooth_weights(o3b, arm3b, w_frost_pred, 4)
bake_boss_actions(arm3b, build_quadruped_actions(has_tail3=True, scale_bob=0.30, mode="frostclaw"))
export_animated_boss(arm3b, [o3b], os.path.join(UNITY_BOSS, "FrostPredator"), "Boss3B_FrostPredator", os.path.join(ART_BOSS, "frost_predator", "Boss3B_FrostPredator.blend"), "Boss_Attack", 14)

# ==============================================================================
# 4A. ASTRAL VOIDLORD (Boss Guardian — 13-Bone Winged Monolith + 6 Articulated Laser Pods!)
# ==============================================================================
print("\n=== [7/8] Boss4A_VoidGuardian (13-Bone Articulated Winged Monolith!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "void_guardian", "raw", "Boss_Guardian.glb"))
b4a = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b4a)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn4a, mx4a = normalize_face_posY(b4a, target_height=5.6, flip_z180=True, ground_z=0.6)

m_void_hull   = make_mat("Mat_VoidObsidianMetal", (0.14, 0.10, 0.24), 0.30, 0.78)
m_void_armor  = make_mat("Mat_VoidPurpleArmor",   (0.38, 0.14, 0.68), 0.34, 0.58)
m_void_violet = make_mat("Mat_VoidNeonViolet",    (0.76, 0.22, 1.00), 0.16, 0.10, (0.76, 0.20, 1.0), 3.5)
m_void_green  = make_mat("Mat_VoidAcidGreen",     (0.18, 1.00, 0.48), 0.16, 0.10, (0.18, 1.00, 0.50), 3.6)

for o in b4a:
    o.data.materials.clear()
    for m in [m_void_hull, m_void_armor, m_void_violet, m_void_green]: o.data.materials.append(m)
    nm = o.name.lower()
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        c = f.calc_center_median()
        if "lasergun" in nm: f.material_index = 3 if (c.y > 0.2 or c.z < 2.2) else 1
        elif "tentacle" in nm: f.material_index = 2
        elif "shield" in nm: f.material_index = 3 if (c.z > 3.2) else 1
        elif "rocks" in nm: f.material_index = 1
        else: f.material_index = 2 if (abs(c.x) < 0.45 and c.y > 0.25 and 2.1 < c.z < 3.6) else 0
    bm.to_mesh(o.data); bm.free()

# Map each modular sub-object to its own articulated bone at its true centroid!
vg_bones = [
    ("Root",     (0.0, 0.0, 0.0), (0.0, 0.0, 0.8), None),
    ("CoreBody", (0.0, 0.0, 3.2), (0.0, 0.0, 4.6), "Root"),
    ("RocksRing",(0.0, 0.0, 3.2), (0.0, 0.0, 4.2), "CoreBody"),
]
obj_to_bone = {}
pod_bones = []
tent_bones = []
shield_bones = []
for o in b4a:
    om, ox = get_bounds([o])
    oc = (om + ox) * 0.5
    nm = o.name.lower()
    if "tentacle" in nm:
        bn = f"Tentacle_{len(tent_bones)}"
        vg_bones.append((bn, (oc.x, oc.y, om.z), (oc.x, oc.y, ox.z), "CoreBody"))
        tent_bones.append(bn); obj_to_bone[o] = bn
    elif "shield" in nm:
        bn = f"Shield_{len(shield_bones)}"
        vg_bones.append((bn, (oc.x, oc.y, oc.z), (oc.x, oc.y + 0.6, oc.z), "CoreBody"))
        shield_bones.append(bn); obj_to_bone[o] = bn
    elif "lasergun" in nm or "_arm" in nm:
        # Pair each laser gun & arm into closest wing pod slot by X/Z!
        bn = f"Pod_{len(pod_bones)}"
        vg_bones.append((bn, (oc.x * 0.6, oc.y, oc.z), (oc.x, oc.y + 0.8, oc.z), "CoreBody"))
        pod_bones.append((bn, 1.0 if oc.x >= 0 else -1.0)); obj_to_bone[o] = bn
    elif "rocks" in nm:
        obj_to_bone[o] = "RocksRing"
    else:
        obj_to_bone[o] = "CoreBody"

arm4a = create_armature("VoidGuardian_Armature", vg_bones)
for o in b4a:
    bind_rigid_object(o, arm4a, obj_to_bone[o])

def vg_idle(a, u):
    s = math.sin(u*TAU); c = math.cos(u*TAU); s2 = math.sin(u*TAU*2)
    set_pose_bone(a, "CoreBody", rx=s*11.0, ry=c*13.0, rz=s*10.0, loc=(s*0.65, 0, 0.65 + s2*0.58))
    set_pose_bone(a, "RocksRing", rz=u*360.0)
    for i, tb in enumerate(tent_bones):
        set_pose_bone(a, tb, rx=math.sin(u*TAU*2 + i*1.5)*30.0, ry=math.cos(u*TAU*2 + i)*26.0)
    for i, sb in enumerate(shield_bones):
        set_pose_bone(a, sb, ry=math.sin(u*TAU + i*math.pi)*24.0, rz=math.cos(u*TAU)*18.0)
    for i, (pb, sgn) in enumerate(pod_bones):
        set_pose_bone(a, pb, rx=math.sin(u*TAU*2 + i*0.8)*22.0, ry=sgn*(12.0 + math.cos(u*TAU + i)*18.0))
def vg_stalk(a, u):
    s = math.sin(u*TAU); c = math.cos(u*TAU)
    set_pose_bone(a, "CoreBody", rx=-18.0, ry=s*20.0, rz=-s*14.0, loc=(s*1.05, 0, 0.95 + c*0.48))
    set_pose_bone(a, "RocksRing", rz=u*360.0)
    for tb in tent_bones: set_pose_bone(a, tb, rx=28.0 + c*18.0)
    for i, (pb, sgn) in enumerate(pod_bones):
        set_pose_bone(a, pb, rx=24.0 + c*12.0, ry=sgn*(22.0 + s*14.0))
def vg_attack(a, u):
    # All 6 articulated laser wing pods fan wide and snap forward firing converging Void Plasma Beams!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "CoreBody", rx=22.0*p, loc=(0, -0.68*p, 0.95 + 0.55*p))
    set_pose_bone(a, "RocksRing", rz=u*720.0)
    for tb in tent_bones: set_pose_bone(a, tb, rx=-42.0*p)
    for i, (pb, sgn) in enumerate(pod_bones):
        set_pose_bone(a, pb, rx=56.0*p, ry=-sgn*48.0*p, rz=-sgn*34.0*p)
def vg_special(a, u):
    # Full 360° Corkscrew Black-Hole Vortex Spin!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "CoreBody", rx=-18.0*p, rz=u*360.0, loc=(0, 0, 2.15*p + 0.55))
    set_pose_bone(a, "RocksRing", rz=-u*720.0)
    for i, (pb, sgn) in enumerate(pod_bones):
        set_pose_bone(a, pb, ry=sgn*68.0*p, rx=28.0*p)
def vg_hit(a, u):
    p = math.sin(u*math.pi)
    set_pose_bone(a, "CoreBody", rx=30.0*p, ry=24.0*p, loc=(0, -0.68*p, 0.55))
def vg_defeat(a, u):
    e = u*u*(3-2*u)
    set_pose_bone(a, "CoreBody", rx=-68.0*e, ry=42.0*e, loc=(0, 0, -2.1*e))
    for i, (pb, sgn) in enumerate(pod_bones):
        set_pose_bone(a, pb, rx=-48.0*e, ry=sgn*65.0*e)
def vg_dash(a, u):
    # High-Speed Phase-Banked Lateral Warp Glide!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "CoreBody", rx=-14.0*p, ry=36.0*p, rz=-22.0*p, loc=(0, 0, 1.35 + 0.55*p))
    set_pose_bone(a, "RocksRing", rz=u*720.0)
    for i, (pb, sgn) in enumerate(pod_bones):
        set_pose_bone(a, pb, rx=34.0*p, ry=sgn*44.0*p)
def vg_ultimate(a, u):
    # Cosmic Supernova Ascension: High Levitation + 720° Spin + 6-Wing Overload Flare!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "CoreBody", rx=24.0*math.sin(u*TAU), rz=u*720.0, loc=(0, 0, 2.85*p + 0.65))
    set_pose_bone(a, "RocksRing", rz=-u*1080.0)
    for tb in tent_bones: set_pose_bone(a, tb, rx=-58.0*p)
    for i, (pb, sgn) in enumerate(pod_bones):
        set_pose_bone(a, pb, rx=74.0*p, ry=sgn*78.0*p)

bake_boss_actions(arm4a, [
    ("Boss_Idle", 48, vg_idle, 2), ("Boss_Stalk", 26, vg_stalk, 1),
    ("Boss_Attack", 26, vg_attack, 1), ("Boss_Special", 38, vg_special, 1),
    ("Boss_Dash", 18, vg_dash, 1), ("Boss_Ultimate", 44, vg_ultimate, 1),
    ("Boss_Hit", 16, vg_hit, 1), ("Boss_Defeat", 36, vg_defeat, 2),
])
export_animated_boss(arm4a, b4a, os.path.join(UNITY_BOSS, "VoidGuardian"), "Boss4A_VoidGuardian", os.path.join(ART_BOSS, "void_guardian", "Boss4A_VoidGuardian.blend"), "Boss_Attack", 12)

# ==============================================================================
# 4B. XENO-STALKER (Monster Alien — 13-Bone Bipedal Alien Overlord!)
# ==============================================================================
print("\n=== [8/8] Boss4B_MonsterAlien (13-Bone Bipedal Alien Overlord!) ===")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ART_BOSS, "monster_alien", "raw", "Monster_Alien.glb"))
b4b = [o for o in bpy.context.scene.objects if o.type == 'MESH']
bake_world_transforms(b4b)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mn4b, mx4b = normalize_face_posY(b4b, target_height=4.8, flip_z180=True, ground_z=0.0)

m_xeno_skin  = make_mat("Mat_XenoChitinDark",  (0.14, 0.09, 0.28), 0.34, 0.38)
m_xeno_plate = make_mat("Mat_XenoVioletCarap", (0.44, 0.16, 0.76), 0.28, 0.52)
m_xeno_glow  = make_mat("Mat_XenoBioGreen",    (0.16, 0.96, 0.46), 0.18, 0.08, (0.16, 0.96, 0.46), 2.2)

for idx, o in enumerate(b4b):
    o.data.materials.clear()
    for m in [m_xeno_skin, m_xeno_plate, m_xeno_glow]: o.data.materials.append(m)
    bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        c = f.calc_center_median()
        if idx == 1: f.material_index = 2 if (c.y < -0.55 or abs(c.x) > 1.50) else 1
        else:
            n = math.sin(c.x * 6.5 + c.z * 5.0) * math.cos(c.y * 5.5)
            if 4.22 < c.z < 4.46 and c.y > 0.20 and 0.05 < abs(c.x) < 0.24: f.material_index = 2
            elif n > 0.78 and 2.2 < c.z < 3.6: f.material_index = 2
            elif c.z > 2.6: f.material_index = 1
            else: f.material_index = 0
    bm.to_mesh(o.data); bm.free()

bpy.ops.object.select_all(action='DESELECT')
for o in b4b: o.select_set(True)
bpy.context.view_layer.objects.active = b4b[0]
if len(b4b) > 1: bpy.ops.object.join()
o4b = bpy.context.view_layer.objects.active
o4b.name = "Boss4B_MonsterAlien"

arm4b = create_armature("MonsterAlien_Armature", [
    ("Root",      ( 0.0, 0.0, 0.0), ( 0.0, 0.0, 0.6), None),
    ("Hips",      ( 0.0, 0.0, 2.2), ( 0.0, 0.0, 2.6), "Root"),
    ("Spine",     ( 0.0, 0.0, 2.6), ( 0.0, 0.0, 3.2), "Hips"),
    ("Chest",     ( 0.0, 0.0, 3.2), ( 0.0, 0.0, 3.9), "Spine"),
    ("Head",      ( 0.0, 0.0, 3.9), ( 0.0, 0.2, 4.7), "Chest"),
    ("Arm_L",     (-0.65, 0.0, 3.7), (-1.45, 0.1, 3.1), "Chest"),
    ("Forearm_L", (-1.45, 0.1, 3.1), (-2.10, 0.4, 2.2), "Arm_L"),
    ("Arm_R",     ( 0.65, 0.0, 3.7), ( 1.45, 0.1, 3.1), "Chest"),
    ("Forearm_R", ( 1.45, 0.1, 3.1), ( 2.10, 0.4, 2.2), "Arm_R"),
    ("Leg_L",     (-0.42, 0.0, 2.1), (-0.52, 0.1, 1.1), "Hips"),
    ("Shin_L",    (-0.52, 0.1, 1.1), (-0.55, 0.0, 0.0), "Leg_L"),
    ("Leg_R",     ( 0.42, 0.0, 2.1), ( 0.52, 0.1, 1.1), "Hips"),
    ("Shin_R",    ( 0.52, 0.1, 1.1), ( 0.55, 0.0, 0.0), "Leg_R"),
])

def w_xeno(p):
    if p.z > 3.85 and abs(p.x) < 0.60:
        t = smoothstep(3.75, 4.15, p.z)
        return {"Head": t, "Chest": 1.0 - t}
    if p.z > 2.35 and abs(p.x) > 0.58:
        s = "R" if p.x > 0 else "L"
        ax = abs(p.x)
        if ax < 0.90:
            t = smoothstep(0.55, 0.90, ax)
            return {f"Arm_{s}": t, "Chest": 1.0 - t}
        t = smoothstep(1.25, 1.65, ax)
        return {f"Arm_{s}": 1.0 - t, f"Forearm_{s}": t}
    if p.z < 2.20:
        s = "R" if p.x >= 0 else "L"
        if p.z > 1.25:
            t = smoothstep(2.25, 1.75, p.z)
            return {f"Leg_{s}": t, "Hips": 1.0 - t}
        t = smoothstep(1.30, 0.85, p.z)
        return {f"Leg_{s}": 1.0 - t, f"Shin_{s}": t}
    if p.z < 3.10:
        t = smoothstep(2.35, 3.05, p.z)
        return {"Spine": t, "Hips": 1.0 - t}
    t = smoothstep(3.05, 3.55, p.z)
    return {"Chest": t, "Spine": 1.0 - t}

bind_smooth_weights(o4b, arm4b, w_xeno, 4)

def xn_idle(a, u):
    s = math.sin(u*TAU); s2 = math.sin(u*TAU*2)
    set_pose_bone(a, "Hips", rx=-12.0, ry=s*5.0, loc=(s*0.10, 0, -0.16 + s2*0.22))
    set_pose_bone(a, "Spine", rx=-10.0 + s2*8.0, rz=s*16.0)
    set_pose_bone(a, "Chest", rx=-8.0 + s2*7.0, rz=-s*16.0)
    set_pose_bone(a, "Head",  rx=18.0 - s2*8.0, rz=math.sin(u*TAU)*26.0)
    set_pose_bone(a, "Arm_L", rx=30.0 + s*22.0, ry=-18.0 - s2*10.0); set_pose_bone(a, "Forearm_L", rx=42.0 + s2*14.0)
    set_pose_bone(a, "Arm_R", rx=30.0 - s*22.0, ry= 18.0 + s2*10.0); set_pose_bone(a, "Forearm_R", rx=42.0 - s2*14.0)
    set_pose_bone(a, "Leg_L", rx=20.0 + s*8.0); set_pose_bone(a, "Shin_L", rx=-28.0)
    set_pose_bone(a, "Leg_R", rx=20.0 - s*8.0); set_pose_bone(a, "Shin_R", rx=-28.0)
def xn_stalk(a, u):
    p = u*TAU; s = math.sin(p); c = math.cos(p)
    set_pose_bone(a, "Hips", rx=-18.0, ry=s*8.0, rz=-s*18.0, loc=(s*0.14, 0, abs(s)*0.36 - 0.14))
    set_pose_bone(a, "Chest", rx=-12.0, rz=s*24.0)
    set_pose_bone(a, "Head", rx=22.0, rz=-s*16.0)
    set_pose_bone(a, "Leg_L", rx= s*54.0 + 12.0); set_pose_bone(a, "Shin_L", rx=-max(0, c)*74.0 - 14.0)
    set_pose_bone(a, "Leg_R", rx=-s*54.0 + 12.0); set_pose_bone(a, "Shin_R", rx=-max(0,-c)*74.0 - 14.0)
    set_pose_bone(a, "Arm_L", rx=22.0 - s*48.0, ry=-14.0); set_pose_bone(a, "Arm_R", rx=22.0 + s*48.0, ry=14.0)
def xn_attack(a, u):
    # Violent Feral Dual-Claw X-Rend & Bio-Plasma Spit Lunge!
    if u < 0.30:
        t = u/0.30; sc = -52.0*t; sp = 66.0*t; y = -0.35*t
    elif u < 0.64:
        t = (u-0.30)/0.34; s = t*t*(3-2*t); sc = -52.0 + 156.0*s; sp = 66.0 - 138.0*s; y = -0.35 + 1.25*s
    else:
        t = (u-0.64)/0.36; sc = 104.0*(1-t); sp = -72.0*(1-t); y = 0.90*(1-t)
    set_pose_bone(a, "Hips", loc=(0, y, -0.15*math.sin(u*math.pi)))
    set_pose_bone(a, "Chest", rx=-24.0*math.sin(u*math.pi))
    set_pose_bone(a, "Head", rx=-16.0*math.sin(u*math.pi))
    set_pose_bone(a, "Arm_L", rx=sc, ry=-sp*0.65, rz=-sp*0.85); set_pose_bone(a, "Forearm_L", rx=44.0)
    set_pose_bone(a, "Arm_R", rx=sc, ry= sp*0.65, rz= sp*0.85); set_pose_bone(a, "Forearm_R", rx=44.0)
def xn_special(a, u):
    # 360° Aerial Corkscrew Slash-Pounce!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Hips", rx=-16.0*p, rz=u*360.0, loc=(0, 0.65*p, 2.15*p))
    set_pose_bone(a, "Chest", rx=24.0*p)
    set_pose_bone(a, "Head",  rx=-28.0*p)
    set_pose_bone(a, "Arm_L", rx=78.0*p, ry=-64.0*p); set_pose_bone(a, "Arm_R", rx=78.0*p, ry=64.0*p)
    set_pose_bone(a, "Leg_L", rx=42.0*p); set_pose_bone(a, "Shin_L", rx=-62.0*p)
    set_pose_bone(a, "Leg_R", rx=42.0*p); set_pose_bone(a, "Shin_R", rx=-62.0*p)
def xn_hit(a, u):
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Chest", rx=30.0*p, rz=28.0*p)
    set_pose_bone(a, "Head", rx=26.0*p, rz=-28.0*p)
def xn_defeat(a, u):
    e = u*u*(3-2*u)
    set_pose_bone(a, "Hips", rx=-78.0*e, ry=35.0*e, loc=(0, 0.7*e, -1.7*e))
    set_pose_bone(a, "Arm_L", rx=60.0*e, ry=-48.0*e); set_pose_bone(a, "Arm_R", rx=54.0*e, ry=48.0*e)
    set_pose_bone(a, "Leg_L", rx=42.0*e); set_pose_bone(a, "Shin_L", rx=-85.0*e)
    set_pose_bone(a, "Leg_R", rx=38.0*e); set_pose_bone(a, "Shin_R", rx=-82.0*e)
def xn_dash(a, u):
    # Feral Acrobatic Lateral Predator Vault!
    p = math.sin(u*math.pi)
    set_pose_bone(a, "Hips", rx=-16.0*p, ry=32.0*p, rz=-24.0*p, loc=(0, 0.25*p, 1.35*p - 0.14))
    set_pose_bone(a, "Chest", rx=-14.0*p, rz=22.0*p)
    set_pose_bone(a, "Head", rx=18.0*p, rz=24.0*p)
    set_pose_bone(a, "Arm_L", rx=66.0*p, ry=-54.0*p); set_pose_bone(a, "Arm_R", rx=66.0*p, ry=54.0*p)
    set_pose_bone(a, "Leg_L", rx=52.0*p); set_pose_bone(a, "Shin_L", rx=-68.0*p)
    set_pose_bone(a, "Leg_R", rx=34.0*p); set_pose_bone(a, "Shin_R", rx=-52.0*p)
def xn_ultimate(a, u):
    # Xeno Overlord Sky-Vault & 720° Hurricane Scythe Storm!
    p = math.sin(u*math.pi)
    slash = math.sin(u*TAU*3.0)*48.0*p
    set_pose_bone(a, "Hips", rx=-12.0*p, rz=u*720.0, loc=(0, 0, 2.55*p))
    set_pose_bone(a, "Chest", rx=20.0*p)
    set_pose_bone(a, "Head", rx=-22.0*p)
    set_pose_bone(a, "Arm_L", rx=88.0*p + slash, ry=-72.0*p); set_pose_bone(a, "Forearm_L", rx=36.0*p)
    set_pose_bone(a, "Arm_R", rx=88.0*p - slash, ry= 72.0*p); set_pose_bone(a, "Forearm_R", rx=36.0*p)
    set_pose_bone(a, "Leg_L", rx=46.0*p); set_pose_bone(a, "Shin_L", rx=-66.0*p)
    set_pose_bone(a, "Leg_R", rx=46.0*p); set_pose_bone(a, "Shin_R", rx=-66.0*p)

bake_boss_actions(arm4b, [
    ("Boss_Idle", 46, xn_idle, 2), ("Boss_Stalk", 22, xn_stalk, 1),
    ("Boss_Attack", 26, xn_attack, 1), ("Boss_Special", 36, xn_special, 1),
    ("Boss_Dash", 18, xn_dash, 1), ("Boss_Ultimate", 42, xn_ultimate, 1),
    ("Boss_Hit", 16, xn_hit, 1), ("Boss_Defeat", 36, xn_defeat, 2),
])
export_animated_boss(arm4b, [o4b], os.path.join(UNITY_BOSS, "MonsterAlien"), "Boss4B_MonsterAlien", os.path.join(ART_BOSS, "monster_alien", "Boss4B_MonsterAlien.blend"), "Boss_Attack", 12)

print("\nALL 8 REAL 3D WORLD BOSSES RIGGED, ANIMATED (8 CLIPS EACH = 64 BOSS ANIMATIONS!), & EXPORTED!")
