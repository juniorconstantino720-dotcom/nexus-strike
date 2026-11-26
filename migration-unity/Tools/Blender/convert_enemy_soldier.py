import bpy
import os
import sys

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if len(args) != 2:
    raise SystemExit("usage: blender --background --python convert_enemy_soldier.py -- input.glb output.usdz")
source, destination = map(os.path.abspath, args)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=source)
bpy.ops.object.select_all(action="DESELECT")
for obj in bpy.context.scene.objects:
    if obj.type in {"MESH", "ARMATURE", "EMPTY"}:
        obj.select_set(True)
bpy.context.view_layer.objects.active = next((o for o in bpy.context.scene.objects if o.type == "ARMATURE"), None)
os.makedirs(os.path.dirname(destination), exist_ok=True)
supported = bpy.ops.wm.usd_export.get_rna_type().properties.keys()
options = {
    "filepath": destination,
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
bpy.ops.wm.usd_export(**{k: v for k, v in options.items() if k in supported})
if not os.path.isfile(destination) or os.path.getsize(destination) == 0:
    raise RuntimeError("USDZ conversion did not produce a non-empty file")
print("Converted EnemySoldier GLB to USDZ:", destination)
