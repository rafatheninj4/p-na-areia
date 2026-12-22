import bpy,math,numpy as np,time,sys
t0=time.time(); R='/opt/tsg/f/'; CY=__import__('json').load(open(R+'encaixe.json'))['CY']; ALT=1.86
TC,TB=int(sys.argv[1]),int(sys.argv[2])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.ply_import(filepath=R+'alto.ply'); hi=bpy.context.object; hi.name='alto'
co=np.empty(len(hi.data.vertices)*3,np.float32); hi.data.vertices.foreach_get('co',co); co=co.reshape(-1,3)
hi.data.polygons.foreach_set('use_smooth',np.ones(len(hi.data.polygons),bool))
lo=hi.copy(); lo.data=hi.data.copy(); lo.name='baixo'; bpy.context.scene.collection.objects.link(lo)
def dec(sel,alvo):
    me=lo.data; c=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',c); c=c.reshape(-1,3); m=sel(c)
    F=np.empty(len(me.polygons)*3,np.int32); me.polygons.foreach_get('vertices',F); nf=m[F.reshape(-1,3)].all(1).sum(); tot=len(me.polygons)
    g=lo.vertex_groups.new(name='g'); g.add(np.where(m)[0].tolist(),1.0,'REPLACE')
    d=lo.modifiers.new('d','DECIMATE'); d.vertex_group='g'; d.vertex_group_factor=1000; d.ratio=(tot-nf+alvo)/tot
    bpy.context.view_layer.objects.active=lo; bpy.ops.object.modifier_apply(modifier='d'); lo.vertex_groups.clear(); print(tot,'->',len(lo.data.polygons),time.time()-t0,flush=True)
dec(lambda c:c[:,1]<=CY,TB); 
# rosto e orelhas pesam mais que as mechas
dec(lambda c:(c[:,1]>CY)&~((c[:,1]<.81)&(c[:,2]>-.02)),TC*6//10); dec(lambda c:(c[:,1]>CY)&(c[:,1]<.81)&(c[:,2]>-.02),TC*4//10)
me=lo.data; me.materials.clear()
for n in('Corpo','Cabeca'): me.materials.append(bpy.data.materials.new(n))
for p in me.polygons: p.material_index=int(p.center.y>CY+.004); p.use_smooth=True
for o in bpy.data.objects: o.select_set(False)
lo.select_set(True); bpy.context.view_layer.objects.active=lo
me.uv_layers.new(name='UVMap')
for i in(0,1):
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); lo.active_material_index=i; bpy.ops.object.material_slot_select()
    bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.004,area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT')
print('uv',time.time()-t0,flush=True)
S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.samples=1; S.cycles.device='CPU'
hi.select_set(True); b=S.render.bake; b.use_selected_to_active=True; b.cage_extrusion=.012; b.max_ray_distance=.03; b.margin=12
hi.data.materials.clear(); hm=bpy.data.materials.new('h'); hi.data.materials.append(hm)
def bake(tipo,nome,flt,**k):
    ims=[]
    for m in me.materials:
        m.use_nodes=True; nt=m.node_tree; im=bpy.data.images.new(nome+m.name,2048,2048,float_buffer=flt,alpha=True); im.colorspace_settings.name='Non-Color'
        n=nt.nodes.get('alvo') or nt.nodes.new('ShaderNodeTexImage'); n.name='alvo'; n.image=im; nt.nodes.active=n; ims.append(im)
    bpy.ops.object.bake(type=tipo,**k); print(nome,time.time()-t0,flush=True)
    for m,im in zip(me.materials,ims):
        a=np.empty(2048*2048*4,np.float32); im.pixels.foreach_get(a); np.save(R+f'bk_{nome}_{m.name}.npy',a.reshape(2048,2048,4)[::-1])
bake('POSITION','pos',True)
S.cycles.samples=1; bake('NORMAL','nor',True,normal_space='OBJECT')
S.cycles.samples=4; bake('NORMAL','tan',False,normal_space='TANGENT')
b.use_selected_to_active=False
bpy.data.objects.remove(hi); bpy.ops.wm.save_as_mainfile(filepath=R+'baixo.blend'); print(len(me.polygons),time.time()-t0)
