import bpy, math, os, sys, argparse
from mathutils import Vector

"""
NEXUS STRIKE - procedural tactical soldier generator.
Run:
 blender --background --python Tools/Blender/generate_enemy_soldier.py -- --output Resources/Models/Characters/EnemySoldier.glb

Creates a medium-detail procedural character, humanoid armature, rigidly weighted
mesh components, a hand-attached rifle, and six named animation actions.
This is a functional procedural base, not a photorealistic sculpt.
"""

def get_args():
    argv = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--output", default="EnemySoldier.glb")
    p.add_argument("--usdz-output", default=None)
    return p.parse_args(argv)

def mat(name, color, metallic=0.0, rough=0.7):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = (*color, 1)
    bs.inputs["Metallic"].default_value = metallic
    bs.inputs["Roughness"].default_value = rough
    return m

def sphere(name, loc, scale, material, bone, parts):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=loc)
    o = bpy.context.object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    o["weight_bone"] = bone
    parts.append(o)
    return o

def box(name, loc, dims, material, bone, parts, bevel=0.025):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.object
    o.name = name
    o.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    if bevel:
        b = o.modifiers.new("Edge bevel", "BEVEL")
        b.width, b.segments = bevel, 3
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=b.name)
    o["weight_bone"] = bone
    parts.append(o)
    return o

def rod(name, start, end, radius, material, bone, parts):
    a, b = Vector(start), Vector(end)
    d = b-a
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=radius, depth=d.length, location=(a+b)/2)
    o = bpy.context.object
    o.name = name
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0,0,1)).rotation_difference(d.normalized())
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    bevel = o.modifiers.new("Rounded edges", "BEVEL")
    bevel.width, bevel.segments = radius*0.18, 2
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    o["weight_bone"] = bone
    parts.append(o)
    return o

def build_rig():
    data = bpy.data.armatures.new("EnemySoldier_Armature")
    rig = bpy.data.objects.new("EnemySoldier_Rig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = {}
    def add(name, head, tail, parent):
        b = data.edit_bones.new(name)
        b.head, b.tail = head, tail
        if parent:
            b.parent = bones[parent]
        bones[name] = b
    add("root", (0,0,0), (0,0,0.88), None)
    add("pelvis", (0,0,0.88), (0,0,1.04), "root")
    add("spine", (0,0,1.04), (0,0,1.36), "pelvis")
    add("chest", (0,0,1.36), (0,0,1.57), "spine")
    add("neck", (0,0,1.57), (0,0,1.70), "chest")
    add("head", (0,0,1.70), (0,0,1.94), "neck")
    for s, sign in (("L",1),("R",-1)):
        add("clavicle."+s, (0,0,1.52), (sign*.25,0,1.50), "chest")
        add("upper_arm."+s, (sign*.25,0,1.50), (sign*.49,0,1.37), "clavicle."+s)
        add("forearm."+s, (sign*.49,0,1.37), (sign*.70,0,1.24), "upper_arm."+s)
        add("hand."+s, (sign*.70,0,1.24), (sign*.80,-.02,1.22), "forearm."+s)
        add("thigh."+s, (sign*.12,0,.91), (sign*.14,0,.51), "pelvis")
        add("shin."+s, (sign*.14,0,.51), (sign*.14,0,.13), "thigh."+s)
        add("foot."+s, (sign*.14,0,.13), (sign*.14,-.20,.08), "shin."+s)
    bpy.ops.object.mode_set(mode="OBJECT")
    rig.show_in_front = True
    return rig

def create_body(rig):
    olive = mat("Uniform_Olive", (.12,.17,.10))
    dark = mat("Graphite_Gear", (.035,.045,.04), .12)
    tan = mat("PlateCarrier_Coyote", (.27,.21,.14))
    helmet = mat("Helmet_Olive", (.075,.11,.065), .15)
    skin = mat("Skin", (.36,.23,.16))
    metal = mat("Weapon_Metal", (.055,.065,.06), .72, .32)
    polymer = mat("Weapon_Polymer", (.025,.035,.03), .18, .48)
    p=[]
    sphere("Pelvis",(0,0,.94),(.22,.14,.17),olive,"pelvis",p)
    sphere("Torso",(0,0,1.30),(.29,.17,.36),olive,"spine",p)
    sphere("Chest",(0,0,1.48),(.32,.18,.22),olive,"chest",p)
    rod("Neck",(0,0,1.57),(0,0,1.72),.07,skin,"neck",p)
    sphere("Head",(0,-.005,1.79),(.125,.115,.17),skin,"head",p)
    sphere("Helmet",(0,.005,1.91),(.15,.14,.105),helmet,"head",p)
    box("PlateCarrier",(0,-.025,1.38),(.48,.205,.34),tan,"chest",p,.065)
    box("FrontPlate",(0,-.14,1.40),(.30,.035,.22),dark,"chest",p)
    box("Backpack",(0,.17,1.37),(.27,.15,.31),tan,"chest",p,.04)
    box("Belt",(0,-.01,1.04),(.43,.18,.07),dark,"pelvis",p)
    for x in (-.16,-.055,.055,.16):
        box("MagazinePouch",(x,-.145,1.10),(.075,.065,.11),tan,"pelvis",p,.01)
    for s,sgn in (("L",1),("R",-1)):
        sphere("Shoulder_"+s,(sgn*.28,0,1.51),(.13,.14,.14),tan,"upper_arm."+s,p)
        rod("UpperArm_"+s,(sgn*.29,0,1.50),(sgn*.50,0,1.37),.083,olive,"upper_arm."+s,p)
        sphere("Elbow_"+s,(sgn*.50,0,1.37),(.08,.08,.08),olive,"forearm."+s,p)
        rod("Forearm_"+s,(sgn*.50,0,1.37),(sgn*.70,0,1.24),.066,olive,"forearm."+s,p)
        sphere("Glove_"+s,(sgn*.75,-.015,1.22),(.075,.06,.055),dark,"hand."+s,p)
        rod("Thigh_"+s,(sgn*.12,0,.91),(sgn*.14,0,.52),.112,olive,"thigh."+s,p)
        sphere("KneePad_"+s,(sgn*.14,-.075,.52),(.105,.055,.10),tan,"shin."+s,p)
        rod("Shin_"+s,(sgn*.14,0,.50),(sgn*.14,0,.14),.073,olive,"shin."+s,p)
        sphere("Boot_"+s,(sgn*.14,-.09,.09),(.095,.19,.085),dark,"foot."+s,p)
    box("HelmetVisor",(0,-.13,1.88),(.20,.025,.035),dark,"head",p,.01)
    box("Radio",(-.30,.04,1.49),(.075,.09,.15),dark,"chest",p,.01)
    # Rifle is aligned forward (-Y) and placed beside the character's right hand (-X).
    # All weapon parts are weighted to hand.R so they follow the wrist during animation.
    box("RifleReceiver",(-.55,-.24,1.24),(.12,.42,.11),polymer,"hand.R",p,.02)
    rod("RifleBarrel",(-.55,-.43,1.25),(-.55,-.83,1.25),.018,metal,"hand.R",p)
    box("RifleStock",(-.55,.015,1.25),(.105,.22,.095),polymer,"hand.R",p,.02)
    box("RifleMagazine",(-.55,-.24,1.105),(.075,.085,.16),metal,"hand.R",p,.012)
    box("RifleGrip",(-.55,-.13,1.15),(.07,.09,.13),polymer,"hand.R",p,.012)
    box("RifleOptic",(-.55,-.25,1.325),(.07,.12,.055),dark,"hand.R",p,.01)
    rod("RifleFrontSight",(-.55,-.72,1.27),(-.55,-.72,1.32),.008,metal,"hand.R",p)
    # Assign rigid per-part weights, then join all components into one mesh object.
    for o in p:
        vg=o.vertex_groups.new(name=o["weight_bone"])
        vg.add(list(range(len(o.data.vertices))),1.0,"REPLACE")
        o.parent=rig
    bpy.ops.object.select_all(action="DESELECT")
    for o in p: o.select_set(True)
    bpy.context.view_layer.objects.active=p[0]
    bpy.ops.object.join()
    mesh=bpy.context.object
    mesh.name="EnemySoldier_SkinnedMesh"
    mod=mesh.modifiers.new("EnemySoldier_Armature","ARMATURE")
    mod.object=rig
    mesh.parent=rig
    return mesh

def pose_keys(rig, frame, rotations):
    for b in rig.pose.bones:
        b.rotation_mode="XYZ"
        b.rotation_euler=(0,0,0)
    for name, rot in rotations.items():
        b=rig.pose.bones.get(name)
        if b: b.rotation_euler=rot
    for b in rig.pose.bones:
        b.keyframe_insert(data_path="rotation_euler",frame=frame,group=b.name)

def action(rig,name,frames):
    bpy.context.scene.frame_set(1)
    a=bpy.data.actions.new(name)
    rig.animation_data_create()
    rig.animation_data.action=a
    for frame,rot in frames: pose_keys(rig,frame,rot)
    # Blender 4.4+ uses layered/slotted Actions; older versions expose fcurves
    # directly. Support both data models so the generator survives Blender upgrades.
    curves = list(getattr(a, "fcurves", []))
    if not curves and hasattr(a, "layers"):
        slot = getattr(rig.animation_data, "action_slot", None)
        for layer in a.layers:
            for strip in layer.strips:
                if slot is not None and hasattr(strip, "channelbag"):
                    bag = strip.channelbag(slot)
                    if bag is not None:
                        curves.extend(list(bag.fcurves))
    for fc in curves:
        for k in fc.keyframe_points:
            k.interpolation="BEZIER"
            k.handle_left_type="AUTO_CLAMPED"
            k.handle_right_type="AUTO_CLAMPED"
    if not curves:
        raise RuntimeError(f"No animation curves were created for action: {name}")
    a["clip_name"]=name
    # Keep every action attached to the armature. The glTF exporter omits
    # actions that are neither active nor stashed on an NLA track.
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.ops.nla.action_pushdown()
    if not rig.animation_data.nla_tracks or rig.animation_data.nla_tracks[-1].strips[-1].action != a:
        raise RuntimeError(f"Failed to stash animation action: {name}")
    rig.animation_data.nla_tracks[-1].name = name
    rig.animation_data.nla_tracks[-1].strips[-1].name = name
    return a

def animate(rig):
    pi=math.pi
    action(rig,"Idle",[(1,{"spine":(.012,0,0)}),(16,{"spine":(-.012,0,0)}),(32,{"spine":(.012,0,0)})])
    for name,amp in (("Walk",.40),("Run",.72)):
        frames=[]
        for f,ph in ((1,0),(7,pi/2),(13,pi),(19,3*pi/2),(25,2*pi)):
            swing=math.sin(ph)*amp
            frames.append((f,{"thigh.L":(swing,0,0),"thigh.R":(-swing,0,0),
                "shin.L":(max(0,-swing),0,0),"shin.R":(max(0,swing),0,0),
                "upper_arm.L":(-swing*.55,0,0),"upper_arm.R":(swing*.55,0,0),
                "spine":(.025*math.sin(ph*2),0,0)}))
        action(rig,name,frames)
    aim={"upper_arm.R":(-.95,0,.10),"forearm.R":(-.25,0,0),
         "upper_arm.L":(-.72,0,-.10),"forearm.L":(-.18,0,0),"spine":(.04,0,0)}
    action(rig,"Aim",[(1,aim),(12,aim)])
    action(rig,"Fire",[(1,aim),(3,{**aim,"spine":(.13,0,0),"upper_arm.R":(-1.08,0,.10)}),(6,aim)])
    action(rig,"Reload",[
        (1,aim),
        (8,{"upper_arm.L":(-1.12,0,-.25),"forearm.L":(-.90,0,0),"upper_arm.R":(-.70,0,.15)}),
        (16,{"upper_arm.L":(-1.25,0,-.25),"forearm.L":(-1.20,0,0),"upper_arm.R":(-.75,0,.15)}),
        (24,aim)])

def main():
    args=get_args()
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    rig=build_rig()
    mesh=create_body(rig)
    animate(rig)
    scene=bpy.context.scene
    scene.render.fps=30
    scene.frame_start=1
    scene.frame_end=32
    scene.unit_settings.system="METRIC"
    # Export one GLB with the armature, weighted mesh, materials and all actions.
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active=rig
    out=os.path.abspath(args.output)
    os.makedirs(os.path.dirname(out) or ".",exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=out,export_format="GLB",
        use_selection=True,export_apply=True,export_animations=True,
        export_skins=True,export_morph=False,export_materials="EXPORT",
        export_image_format="AUTO",export_animation_mode="NLA_TRACKS",
        export_frame_range=True,export_force_sampling=True)
    print("EXPORTED GLB:",out)
    print("ACTIONS:",[a.name for a in bpy.data.actions])

    # USDZ is the native Apple-platform delivery candidate. Blender 5.x USD
    # export supports armatures/skinned meshes and animation; validate it
    # independently before adding it to the app bundle.
    usd_out=os.path.abspath(args.usdz_output or (os.path.splitext(args.output)[0] + ".usdz"))
    os.makedirs(os.path.dirname(usd_out) or ".",exist_ok=True)
    # Blender changes USD exporter option names between releases. Pass only
    # options supported by the installed Blender build.
    usd_options = {
        "filepath": usd_out,
        "selected_objects_only": True,
        "export_animation": True,
        "export_armatures": True,
        "only_deform_bones": False,
        "export_meshes": True,
        "export_materials": True,
        "export_textures": True,
        "export_textures_mode": "NEW",
        "export_uvmaps": True,
        "export_normals": True,
        "generate_preview_surface": True,
        "usdz_downscale_size": "1024",
        "convert_scene_units": "METERS",
    }
    supported = bpy.ops.wm.usd_export.get_rna_type().properties.keys()
    bpy.ops.wm.usd_export(**{key: value for key, value in usd_options.items() if key in supported})
    if not os.path.isfile(usd_out) or os.path.getsize(usd_out) == 0:
        raise RuntimeError("USDZ export did not create a non-empty file")
    print("EXPORTED USDZ:",usd_out)

if __name__=="__main__":
    main()
