import bpy,math,sys
from mathutils import Vector as Ve,Euler,Matrix
R='/opt/tsg/run/'; bpy.ops.wm.open_mainfile(filepath=R+'rig.blend'); S=bpy.context.scene
ob=bpy.data.objects['Atleta_M_Rig']; lo=bpy.data.objects['Atleta_M_Corpo']; P='mixamorig:'
def gira(n,eixo,g):
    b=ob.pose.bones[P+n]; bpy.context.view_layer.update(); m=b.matrix.copy(); h=m.to_translation(); r=Matrix.Rotation(math.radians(g),4,eixo)
    b.matrix=Matrix.Translation(h)@r@Matrix.Translation(-h)@m; bpy.context.view_layer.update()
poses={'base':[],
 'agacha':[('LeftUpLeg','X',-65),('LeftLeg','X',85),('LeftFoot','X',-20),('RightUpLeg','X',-65),('RightLeg','X',85),('RightFoot','X',-20),('Spine','X',25),('LeftArm','X',-40),('RightArm','X',-40),('LeftForeArm','X',-50),('RightForeArm','X',-50),('Head','X',-20)],
 'chute':[('RightUpLeg','X',-105),('RightLeg','X',35),('LeftUpLeg','X',8),('Spine','X',-14),('LeftArm','Y',-55),('RightArm','Y',45),('LeftForeArm','X',-35),('RightForeArm','X',-25)],
 'corre':[('LeftUpLeg','X',-55),('LeftLeg','X',70),('RightUpLeg','X',25),('RightLeg','X',45),('Spine','X',12),('LeftArm','Y',25),('RightArm','Y',-25),('LeftArm','X',45),('RightArm','X',-45),('LeftForeArm','X',-80),('RightForeArm','X',-80)],
 'pose':[('Hips','Z',12),('LeftArm','Y',14),('RightArm','Y',-12),('RightForeArm','X',-22),('LeftForeArm','X',-18),('LeftUpLeg','Y',4),('RightUpLeg','Y',-2),('Head','Z',-14),('Spine1','Y',3)]}
def limpa():
    for b in ob.pose.bones: b.matrix_basis=Matrix()
copias=[]
nomes=sys.argv[2].split(','); saida=sys.argv[1]; giro=float(sys.argv[3]) if len(sys.argv)>3 else 25; perto='perto' in sys.argv
for i,n in enumerate(nomes):
    limpa(); [gira(*a) for a in poses[n]]; dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(lo.evaluated_get(dg)); o=bpy.data.objects.new(n,me); S.collection.objects.link(o)
    z=min(v.co.z for v in me.vertices); o.matrix_world=Matrix.Translation((i*1.35,0,-z))@Matrix.Rotation(math.radians(giro),4,'Z')
lo.hide_render=ob.hide_render=True
k=len(nomes); mx=(k-1)*1.35/2
pl=bpy.data.meshes.new('p'); pl.from_pydata([(-40,-40,0),(40,-40,0),(40,40,0),(-40,40,0)],[],[(0,1,2,3)]); po=bpy.data.objects.new('p',pl); S.collection.objects.link(po)
m=bpy.data.materials.new('a'); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(.62,.47,.32,1); b.inputs['Roughness'].default_value=.95; pl.materials.append(m)
cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); S.collection.objects.link(co); S.camera=co; cam.lens=70
if perto: alvo=Ve((mx,0,1.60)); co.location=(mx,-3.1,1.60); S.render.resolution_x,S.render.resolution_y=1200,1200; cam.lens=135
else: alvo=Ve((mx,0,.93)); co.location=(mx,-max(5.0,2.75*k),1.15); S.render.resolution_x,S.render.resolution_y=(1000,1400) if k==1 else (1700,900)
if k==1 and not perto: cam.lens=78
co.rotation_euler=(alvo-co.location).to_track_quat('-Z','Y').to_euler()
def luz(l,e,s,c):
    x=bpy.data.lights.new('l','AREA'); x.energy=e; x.size=s; x.color=c; y=bpy.data.objects.new('l',x); S.collection.objects.link(y); y.location=Ve(l)+Ve((mx,0,0)); y.rotation_euler=(Ve((mx,0,1.1))-y.location).to_track_quat('-Z','Y').to_euler()
luz((-3,-3.5,3.6),330,1.6,(1,.92,.82)); luz((3.5,-2.5,2),90,2.5,(.75,.85,1)); luz((2.6,3,2.8),420,1.2,(1,.72,.45)); luz((-2.8,3,2.2),260,1.2,(.55,.8,1))
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.62,.78,1); w.node_tree.nodes['Background'].inputs[1].default_value=.55
S.view_settings.view_transform='AgX'; S.view_settings.look='AgX - Medium High Contrast'
S.render.engine='CYCLES'; S.cycles.samples=48; S.cycles.use_denoising=True; S.render.image_settings.file_format='JPEG'; S.render.image_settings.quality=92; S.render.filepath=saida; bpy.ops.render.render(write_still=True)
