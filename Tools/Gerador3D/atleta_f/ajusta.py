"""Encaixa a silhueta da malha na arte: o que a arte mostra mais fino fica mais fino também em 3D."""
import sys; sys.path.insert(0,'/opt/tsg/f/s'); from cor import *; import trimesh
R='/opt/tsg/f/'; b=trimesh.load(R+'corpo.glb',force='mesh',process=False); V=np.array(b.vertices)
for i in range(2):
    f=Vista(R+'frente_rgba.png',V,b.faces); f.fl=cv2.GaussianBlur(f.fl,(0,0),[45,25][i]); d=f.px(V)-f.px0(V); t=np.clip((V[:,1]+.90)/.12,0,1); V[:,0]+=d[:,0]/f.s*t; V[:,1]-=d[:,1]/f.s*t
V[:,2]*=.94
print('fim',Vista(R+'frente_rgba.png',V,b.faces,desl=False).s); b.vertices=V; b.export(R+'corpo_aj.glb')
