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
# a regata embaixo do braço acompanha o tronco: senão estica como asa quando o braço sobe
def solta_regata(ob,rig,masc):
    me=ob.data; im=bpy.data.images.load(masc,check_existing=False); im.colorspace_settings.name='Non-Color'; L=im.size[0]; a=np.array(im.pixels[:],np.float32).reshape(L,L,-1)[...,:3]; bpy.data.images.remove(im)
    k=[m.name.split('.')[0] for m in me.materials].index('Corpo'); uv=me.uv_layers.active.data; n=len(me.vertices); pano=np.zeros(n)
    for p in me.polygons:
        if p.material_index!=k: continue
        for i in p.loop_indices: q=uv[i].uv; c=a[min(int(q[1]*L),L-1),min(int(q[0]*L),L-1)]; v=me.loops[i].vertex_index; pano[v]=max(pano[v],min(1,c[0]+c[1]))
    co=np.array([v.co for v in me.vertices]); ed=np.array([e.vertices[:] for e in me.edges])
    # vértices separados pela costura da UV ocupam o mesmo lugar: contam como um só
    _,ig=np.unique(np.round(co,4),axis=0,return_inverse=True); ig=ig.ravel(); m=ig.max()+1; pn=np.zeros(m); np.maximum.at(pn,ig,pano); cg=np.zeros((m,3)); cg[ig]=co; eg=ig[ed]; eg=eg[eg[:,0]!=eg[:,1]]
    # só o maior pedaço contínuo de pano: respingos da máscara no braço puxariam a mão junto
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    pp=(pn>.5); e2=eg[pp[eg].all(1)]; _,ilha=connected_components(coo_matrix((np.ones(len(e2)),(e2[:,0],e2[:,1])),shape=(m,m)),directed=False); pn=np.where(ilha==np.bincount(ilha[pp]).argmax(),pn,0)
    grau=np.zeros(m); np.add.at(grau,eg.ravel(),1); vg={g.name:g for g in ob.vertex_groups}; W={g.index:np.zeros(n) for g in ob.vertex_groups}
    for v in me.vertices:
        for g in v.groups: W[g.group][v.index]=g.weight
    alvo=W[vg['mixamorig:Spine2'].index]; muda=np.zeros(n)
    for lado in('Left','Right'):
        zA=rig.data.bones['mixamorig:'+lado+'Arm'].head_local.z; t=np.clip((zA-.03-cg[:,2])/.09,0,1); f=pn*t*t*(3-2*t)
        for _ in range(4):
            s=np.zeros(m); np.add.at(s,eg[:,0],f[eg[:,1]]); np.add.at(s,eg[:,1],f[eg[:,0]]); f=np.where(pn>.5,np.maximum(f*.5+.5*s/np.maximum(grau,1),f*.8),f*.6+.4*s/np.maximum(grau,1))
        for osso in('Arm','ForeArm','Hand'):
            i=vg['mixamorig:'+lado+osso].index; d=W[i]*np.where(cg[:,2]<zA,f,0)[ig]; W[i]-=d; muda+=d
    alvo+=muda; mexe=np.nonzero(muda>1e-4)[0]
    for g in ob.vertex_groups:
        for i in mexe:
            if W[g.index][i]>1e-4: g.add([int(i)],float(W[g.index][i]),'REPLACE')
            else: g.remove([int(i)])
    print('regata: pesos mudados em',len(mexe))
solta_regata(bpy.data.objects['Atleta_M_Corpo'],bpy.data.objects['Atleta_M_Rig'],'/opt/tsg/run/Corpo_mascara.png')
limpa_pescoco(bpy.data.objects['Atleta_M_Corpo'],'/opt/tsg/run/'+'Corpo_mascara.png',1.53)
bpy.ops.export_scene.fbx(filepath=D+'Piloto_M.fbx',use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE',use_armature_deform_only=True)
