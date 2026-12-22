import numpy as np,trimesh,json,sys
sys.path.insert(0,'/opt/tsg/f/s'); from cor import *
R='/opt/tsg/f/'; m=trimesh.load(R+'corpo_aj.glb',force='mesh',process=False); V=np.array(m.vertices)
f=Vista(R+'frente_rgba.png',V,m.faces,desl=False)
def p3(x,y,larg=.02):
    # x,y na imagem de 1000x1500 -> malha; z no meio da seção
    X=(x*1.2-f.cx)/f.s+f.mx; Y=(f.y1-y*1.2)/f.s+f.y0
    q=V[(abs(V[:,0]-X)<larg)&(abs(V[:,1]-Y)<.012)]; return [X,Y,float((q[:,2].min()+q[:,2].max())/2)]
J={}
for lado,s in(('Left',1),('Right',-1)):
    c=488; g=lambda dx,y,l=.02:p3(c+s*dx,y,l)
    J[lado]=dict(Shoulder=g(28,318),Arm=g(128,362),ForeArm=g(190,522),Hand=g(286,712),HandEnd=g(306,805),UpLeg=g(62,745),Leg=g(126,1028),Foot=g(182,1372),Toe=g(200,1424),ToeEnd=g(207,1436))
J['Hips']=p3(c,700); J['Spine']=p3(c,640); J['Spine1']=p3(c,565); J['Spine2']=p3(c,455); J['Neck']=p3(c,292); 
for k in J: print(k,J[k])
print('pe z', V[V[:,1]<-.9][:,2].min(),V[V[:,1]<-.9][:,2].max()); json.dump(J,open(R+'juntas.json','w'))

import cv2
im=cv2.imread(R+'arte_frente.png')
def pr(p): return (int((p[0]-f.mx)*f.s+f.cx),int(f.y1-(p[1]-f.y0)*f.s))
for L in('Left','Right'):
    q=[pr(J[L][k]) for k in('Shoulder','Arm','ForeArm','Hand','HandEnd')]; w=[pr(J[L][k]) for k in('UpLeg','Leg','Foot','Toe','ToeEnd')]
    for a in(q,w): cv2.polylines(im,[np.int32(a)],False,(0,0,255),4); [cv2.circle(im,x,9,(255,0,255),-1) for x in a]
for k in('Hips','Spine','Spine1','Spine2','Neck'): cv2.circle(im,pr(J[k]),9,(0,255,0),-1)
sil=silhueta(f.px0(V),m.faces,f.a.shape); ct,_=cv2.findContours(sil.astype(np.uint8),0,2); cv2.drawContours(im,ct,-1,(0,0,0),3); cv2.imwrite(R+'j.jpg',cv2.resize(im,(800,1200)))
