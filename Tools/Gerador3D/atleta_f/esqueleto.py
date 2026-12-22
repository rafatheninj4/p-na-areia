import bpy,json,math,numpy as np
from mathutils import Vector as Ve
R='/opt/tsg/f/'; J=json.load(open(R+'juntas.json')); bpy.ops.wm.open_mainfile(filepath=R+'pronto.blend'); lo=bpy.data.objects['baixo']; lo.name='Atleta_F_Corpo'
c=np.empty(len(lo.data.vertices)*3); lo.data.vertices.foreach_get('co',c); c=c.reshape(-1,3); z0=c[:,2].min(); E=1.80/(c[:,2].max()-z0)
cx=(J['Left']['Arm'][0]+J['Right']['Arm'][0])/2
c=(c-[cx,0,z0])*E; lo.data.vertices.foreach_set('co',c.ravel()); lo.data.update()
q=lambda p:Ve(((p[0]-cx)*E,-p[2]*E,(p[1]-z0)*E))
for k in J['Left']:   # simetria
    a,b=J['Left'][k],J['Right'][k]; dx=((a[0]-cx)-(b[0]-cx))/2; y=(a[1]+b[1])/2; z=(a[2]+b[2])/2; J['Left'][k]=[cx+dx,y,z]; J['Right'][k]=[cx-dx,y,z]
ar=bpy.data.armatures.new('Atleta_F_Rig'); ob=bpy.data.objects.new('Atleta_F_Rig',ar); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active=ob; bpy.ops.object.mode_set(mode='EDIT')
P='mixamorig:'
def osso(n,h,t,pai,con=False):
    b=ar.edit_bones.new(P+n); b.head=h; b.tail=t; b.use_deform=True
    if pai: b.parent=ar.edit_bones[P+pai]; b.use_connect=False
    return b
H,S,S1,S2,N=[q(J[k]) for k in('Hips','Spine','Spine1','Spine2','Neck')]; H.y=S.y=q(J['Hips']).y; 
for v in(H,S,S1,S2,N): v.x=0
N.y=S2.y+.045; N.z-=.0; hd=N+Ve((0,-.03,.10)); top=hd+Ve((0,0,.2))
H=H-Ve((0,0,.03))
osso('Hips',H,S,None); osso('Spine',S,S1,'Hips'); osso('Spine1',S1,S2,'Spine'); osso('Spine2',S2,N,'Spine1'); osso('Neck',N,hd,'Spine2'); osso('Head',hd,top,'Neck')
for L in('Left','Right'):
    d={k:q(v) for k,v in J[L].items()}
    d['Arm'].y-=.012; d['ForeArm'].y+=.0; d['Leg'].y-=.012; d['UpLeg'].y=H.y
    osso(L+'Shoulder',d['Shoulder'],d['Arm'],'Spine2'); osso(L+'Arm',d['Arm'],d['ForeArm'],L+'Shoulder'); osso(L+'ForeArm',d['ForeArm'],d['Hand'],L+'Arm'); osso(L+'Hand',d['Hand'],d['HandEnd'],L+'ForeArm')
    osso(L+'UpLeg',d['UpLeg'],d['Leg'],'Hips'); osso(L+'Leg',d['Leg'],d['Foot'],L+'UpLeg'); d['Toe'].z=.03; d['ToeEnd'].z=.03; d['Toe'].y=-.075;d['ToeEnd'].y=-.14
    osso(L+'Foot',d['Foot'],d['Toe'],L+'Leg'); osso(L+'ToeBase',d['Toe'],d['ToeEnd'],L+'Foot')
bpy.ops.object.mode_set(mode='OBJECT')
for o in bpy.data.objects: o.select_set(o in(lo,ob))
bpy.context.view_layer.objects.active=ob; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
# cabeça rígida: rosto e cabelo não podem deformar
g={v.name:v for v in lo.vertex_groups}; ch=(json.load(open(R+'encaixe.json'))['CY']-z0)*E; semp=0
for v in lo.data.vertices:
    if not v.groups: semp+=1
    t=min(1,max(0,(v.co.z-(ch+.005))/.05))
    if v.co.y<-.06 and v.co.z>ch+.0: t=1
    if t>0 and abs(v.co.x)<.25:
        for x in list(v.groups): lo.vertex_groups[x.group].add([v.index],x.weight*(1-t),'REPLACE')
        g[P+'Head'].add([v.index],t+(1-t)*next((x.weight for x in v.groups if lo.vertex_groups[x.group].name==P+'Head'),0),'REPLACE')
print('sem peso',semp)
bpy.context.view_layer.objects.active=lo; bpy.ops.object.mode_set(mode='WEIGHT_PAINT') if 0 else None
bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
bpy.ops.wm.save_as_mainfile(filepath=R+'rig.blend')
