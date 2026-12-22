import bpy,os,shutil
R='/opt/tsg/run/'; D='/home/user/p-na-areia/Assets/Art/Characters/Base/'; bpy.ops.wm.open_mainfile(filepath=R+'rig.blend'); os.makedirs(D+'Piloto_M.fbm',exist_ok=True)
for m in bpy.data.objects['Atleta_M_Corpo'].data.materials:
    for n in m.node_tree.nodes:
        if n.type=='TEX_IMAGE':
            q=D+'Piloto_M.fbm/'+os.path.basename(bpy.path.abspath(n.image.filepath)); shutil.copy(bpy.path.abspath(n.image.filepath),q); n.image.filepath=q
for n in('Corpo','Cabeca'): shutil.copy(R+n+'_mascara.png',D+'Piloto_M.fbm/')
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=D+'Piloto_M.fbx',use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',use_armature_deform_only=True)
