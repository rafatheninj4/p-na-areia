import bpy,os,shutil
R='/opt/tsg/run/'; D='/home/user/p-na-areia/Assets/Art/Characters/Base/'; bpy.ops.wm.open_mainfile(filepath=R+'rig.blend'); os.makedirs(D+'Piloto_M.fbm',exist_ok=True)
for m in bpy.data.objects['Atleta_M_Corpo'].data.materials:
    for n in m.node_tree.nodes:
        if n.type=='TEX_IMAGE':
            q=D+'Piloto_M.fbm/'+os.path.basename(bpy.path.abspath(n.image.filepath)); shutil.copy(bpy.path.abspath(n.image.filepath),q); n.image.filepath=q
for n in('Corpo','Cabeca'): shutil.copy(R+n+'_mascara.png',D+'Piloto_M.fbm/')
for o in bpy.data.objects: o.select_set(True)
# triângulos finos demais na borda do pescoço pegavam na textura a cor da roupa vizinha: passam a usar um ponto de pele
import numpy as np
def limpa_pescoco(ob,masc,z0):
    me=ob.data; im=bpy.data.images.load(masc,check_existing=False); im.colorspace_settings.name='Non-Color'; L=im.size[0]; a=np.array(im.pixels[:],np.float32).reshape(L,L,-1)[...,:3]; bpy.data.images.remove(im)
    uv=me.uv_layers.active.data; k=[m.name.split('.')[0] for m in me.materials].index('Corpo'); z=lambda q:a[min(max(int(q[1]*L),0),L-1),min(max(int(q[0]*L),0),L-1)]
    faces=[p for p in me.polygons if p.material_index==k and p.center.z>z0-.04 and abs(p.center.x)<.075]; bons=[]; ruins=[]
    alto=sorted(faces,key=lambda p:-p.center.z)[:25]; eixo=sum(p.center.y for p in alto)/25; raio=max(((p.center.x)**2+(p.center.y-eixo)**2)**.5 for p in alto)*1.02; dentro=lambda c:(c.x**2+(c.y-eixo)**2)**.5<raio; print('eixo',eixo,'raio',raio)
    for p in faces:
        q=[np.array(uv[i].uv) for i in p.loop_indices]; pts=q+[sum(q)/len(q)]+[(q[i]+q[i-1])/2 for i in range(len(q))]; e1,e2=q[1]-q[0],q[2]-q[0]; area=abs(e1[0]*e2[1]-e1[1]*e2[0])*L*L/2
        t=max(max(z(x)[0],z(x)[1]) for x in pts); (ruins if (t>.04 and p.center.z>z0 and dentro(p.center)) or (area<.6 and p.center.z>z0-.02) else bons).append((p,q))
    c=np.array([p.center[:] for p,_ in bons if p.center.z>z0-.02 ]); b=[x for x in bons if x[0].center.z>z0-.02]
    for p,_ in ruins:
        q=b[int(((c-np.array(p.center[:]))**2).sum(1).argmin())][1]; m=sum(q)/len(q)
        for i in p.loop_indices: uv[i].uv=m
    print('pescoço:',len(ruins),'de',len(faces))
limpa_pescoco(bpy.data.objects['Atleta_M_Corpo'],'/opt/tsg/run/'+'Corpo_mascara.png',1.53)
bpy.ops.export_scene.fbx(filepath=D+'Piloto_M.fbx',use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',use_armature_deform_only=True)
