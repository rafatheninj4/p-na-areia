# prévia rápida: python ver.py malha.glb saida.jpg
import bpy,sys,math,mathutils
a=sys.argv; glb,out=a[1],a[2]; rosto='rosto' in a
bpy.ops.wm.read_factory_settings(use_empty=True)
(bpy.ops.wm.ply_import(filepath=glb,import_colors='SRGB') if glb.endswith('ply') else bpy.ops.import_scene.gltf(filepath=glb))
obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
S=bpy.context.scene
if 'cinza' in a:
    m=bpy.data.materials.new('c'); m.use_nodes=True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.45,.42,.4,1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.5
    for o in obs: o.data.materials.clear(); o.data.materials.append(m)
if glb.endswith('ply'):
    m=bpy.data.materials.new('v'); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.55
    at=m.node_tree.nodes.new('ShaderNodeVertexColor'); at.layer_name=obs[0].data.color_attributes[0].name; m.node_tree.links.new(at.outputs[0],b.inputs['Base Color'])
    for o in obs: o.data.materials.clear(); o.data.materials.append(m); o.rotation_euler=(math.pi/2,0,0)
    bpy.context.view_layer.update()
for o in obs:
    for p in o.data.polygons: p.use_smooth=True
import numpy as np
P=np.array([o.matrix_world@v.co for o in obs for v in o.data.vertices]); lo,hi=P.min(0),P.max(0); c=(lo+hi)/2; H=hi[2]-lo[2]
root=bpy.data.objects.new('r',None); S.collection.objects.link(root)
angs=[0,35,90,180] if not rosto else [0,35,90,180]
W=(H*.62) if not rosto else H*.24
src=obs; 
for i,g in enumerate(angs):
    for o in src:
        n=o.copy(); S.collection.objects.link(n)
        n.matrix_world=mathutils.Matrix.Translation((i*W,0,0))@mathutils.Matrix.Rotation(math.radians(g),4,'Z')@mathutils.Matrix.Translation((-c[0],-c[1],-lo[2]))@o.matrix_world
for o in src: o.hide_render=True
cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); S.collection.objects.link(co); S.camera=co; cam.type='ORTHO'
cz=H/2 if not rosto else H*.9; hh=H*1.05 if not rosto else H*.24
co.location=((len(angs)-1)*W/2,-10,cz); co.rotation_euler=(math.pi/2,0,0); w=len(angs)*W; cam.ortho_scale=max(w,hh)
S.render.resolution_x=1600; S.render.resolution_y=int(1600*hh/w)
for loc,e,s in(((-4,-6,5),500,3),((5,-5,3),200,4),((2,6,5),500,3)):
    l=bpy.data.lights.new('l','AREA'); l.energy=e*.9; l.size=s; lo_=bpy.data.objects.new('l',l); S.collection.objects.link(lo_); lo_.location=(loc[0]+co.location[0],loc[1],loc[2]); lo_.rotation_euler=(mathutils.Vector((co.location[0],0,H/2))-lo_.location).to_track_quat('-Z','Y').to_euler()
wd=bpy.data.worlds.new('w'); S.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.6,.65,.7,1); wd.node_tree.nodes['Background'].inputs[1].default_value=.5
S.view_settings.view_transform='Standard'
S.render.engine='CYCLES'; S.cycles.samples=24; S.cycles.use_denoising=True; S.render.image_settings.file_format='JPEG'; S.render.filepath=out; bpy.ops.render.render(write_still=True)
