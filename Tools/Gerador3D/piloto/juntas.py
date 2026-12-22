import numpy as np,trimesh,json,sys
sys.path.insert(0,'/opt/tsg/run'); from cor import *
R='/opt/tsg/run/'; m=trimesh.load(R+'m1_s42.glb',force='mesh',process=False); V=np.array(m.vertices)
f=Vista(R+'m1_rgba.png',V,m.faces,desl=False)
def p3(x,y,larg=.02):
    # x,y na imagem de 1000x1500 -> malha; z no meio da seção
    X=(x*1.2-f.cx)/f.s+f.mx; Y=(f.y1-y*1.2)/f.s+f.y0
    q=V[(abs(V[:,0]-X)<larg)&(abs(V[:,1]-Y)<.012)]; return [X,Y,float((q[:,2].min()+q[:,2].max())/2)]
J={}
for lado,s in(('Left',1),('Right',-1)):
    c=497; g=lambda dx,y,l=.02:p3(c+s*dx,y,l)
    J[lado]=dict(Shoulder=g(32,300),Arm=g(170,345),ForeArm=g(232,548),Hand=g(310,712),HandEnd=g(335,800),UpLeg=g(62,735),Leg=g(120,1035),Foot=g(160,1378),Toe=g(195,1432),ToeEnd=g(212,1446))
J['Hips']=p3(c,690); J['Spine']=p3(c,630); J['Spine1']=p3(c,560); J['Spine2']=p3(c,460); J['Neck']=p3(c,290); 
for k in J: print(k,J[k])
print('pe z', V[V[:,1]<-.9][:,2].min(),V[V[:,1]<-.9][:,2].max()); json.dump(J,open(R+'juntas.json','w'))
