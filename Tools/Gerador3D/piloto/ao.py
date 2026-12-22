import bpy,numpy as np
R='/opt/tsg/run/'; bpy.ops.wm.open_mainfile(filepath=R+'baixo.blend'); S=bpy.context.scene; lo=bpy.data.objects['baixo']
bpy.context.view_layer.objects.active=lo; lo.select_set(True); S.render.engine='CYCLES'; S.cycles.samples=32
w=bpy.data.worlds.new('w'); S.world=w; w.light_settings.distance=.12
for m in lo.data.materials:
    im=bpy.data.images.new('ao'+m.name,2048,2048,float_buffer=True); m.node_tree.nodes['alvo'].image=im
S.render.bake.margin=12; bpy.ops.object.bake(type='AO')
for m in lo.data.materials:
    a=np.empty(2048*2048*4,np.float32); m.node_tree.nodes['alvo'].image.pixels.foreach_get(a); np.save(R+f'bk_ao_{m.name}.npy',a.reshape(2048,2048,4)[::-1])
