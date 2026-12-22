import bpy,sys,math
R='/opt/tsg/run/'; bpy.ops.wm.open_mainfile(filepath=R+'baixo.blend'); lo=bpy.data.objects['baixo']
for m in lo.data.materials:
    nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],o.inputs[0]); b.inputs['Roughness'].default_value=.62
    c=nt.nodes.new('ShaderNodeTexImage'); c.image=bpy.data.images.load(R+m.name+'_cor.png'); nt.links.new(c.outputs[0],b.inputs['Base Color'])
    n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(R+m.name+'_normal.png'); n.image.colorspace_settings.name='Non-Color'
    k=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],k.inputs['Color']); nt.links.new(k.outputs[0],b.inputs['Normal'])
lo.data.transform(__import__('mathutils').Matrix.Rotation(math.pi/2,4,'X')); lo.rotation_euler=(0,0,0)
for x in list(bpy.data.objects):
    if x is not lo: bpy.data.objects.remove(x)
bpy.ops.wm.save_as_mainfile(filepath=R+'pronto.blend')
bpy.ops.export_scene.gltf(filepath=R+'pronto.glb',export_format='GLB',export_tangents=True)
