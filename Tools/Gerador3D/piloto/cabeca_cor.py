import sys; sys.path.insert(0,'/opt/tsg/run')
from cor import *; import trimesh
from scipy.spatial import cKDTree
ss=lambda a,b,x: (lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
CAB=np.array([.150,.100,.080]); LOIRO=np.array([.86,.69,.33]); RASPADO=np.array([.235,.165,.130])
def liga(v):
    h_,sat,val=v.hsv[...,0],v.hsv[...,1],v.hsv[...,2]; H,W=v.hw; yy,xx=np.mgrid[:H,:W]
    L=v.rgb@np.array([.3,.59,.11],np.float32)
    pele=v.a&(h_>8)&(h_<34)&(sat>.5)&(val>.35)&(yy>255); med=np.median(v.rgb[pele&(yy<800)],0); Lm=np.median(L[pele&(yy<800)])
    olhos=((np.abs(yy-475)<34)&((np.abs(xx-508)<66)|(np.abs(xx-735)<66))).astype(np.float32)
    clara=v.a&(yy>262)&(((sat<.6)&(val>.5))|(L>Lm*1.15))&~((h_>150)&(h_<220))
    clara&=~((yy<470)&((xx<395)|(xx>845)))
    f=cv2.GaussianBlur(clara.astype(np.float32),(0,0),3); f=np.maximum(f,cv2.GaussianBlur(f,(0,0),14)*(L>Lm*.9))*(1-cv2.GaussianBlur(olhos,(0,0),4)); f=f[...,None]
    alvo=med*np.clip(1+.10*np.tanh((L/Lm-1)/.4),.8,1.1)[...,None]
    v.rgb=v.rgb*(1-f)+alvo*f; v.med=med; v.ext(v.dent>5); return v
def olhos_lisos(V,f):
    p=f.px(V); V=V.copy(); fr=V[:,2]>V[:,2].max()-.75
    for cx,cy in((509,477),(734,476)):
        d=np.sqrt(((p[:,0]-cx)/66)**2+((p[:,1]-cy)/27)**2); s=fr&(d<1.0)&(V[:,2]>np.median(V[fr&(d<.8),2])-.12)
        X=np.c_[np.ones(s.sum()),V[s,:2],V[s,0]**2,V[s,1]**2,V[s,0]*V[s,1]]; k=np.linalg.lstsq(X,V[s,2],rcond=None)[0]
        w=1-ss(.72,1.,d[s]); V[s,2]=V[s,2]*(1-w)+(X@k+.012*(1-d[s]**2))*w
    return V
def cor_cabeca(f,V,N,base=None):
    """base=(pontos,normais) da malha densa para propagar a cor do cabelo"""
    x,y,z=V.T; C=f.cor(V); nz=N[:,2]
    # elipsoide do crânio: o que sai dele acima da linha do cabelo é mecha
    linha=np.where(z>.2,.40,.40-.34*ss(.2,-.45,z)); 
    r=np.sqrt((x/.56)**2+((y-.18)/.50)**2+((z+.02)/.60)**2)
    mecha=(y>linha-.0)&((r>1.03)|(y>.52)); cr=C.mean(1)
    pes=(ss(-.40,-.50,y)*.6)[:,None]; C=C*(1-pes)+f.med*pes
    # frente do cabelo vem da arte
    frente_cab=(y>.40)&(nz>.3)
    # raspado: atrás da linha da têmpora e acima da nuca
    tz=np.interp(y,[.05,.09,.34,.5],[.10,.13,.29,.33]); ny=np.interp(z,[-.45,-.12,.1],[-.235,-.15,-.02])
    rasp=ss(.02,-.02,z-tz)*ss(-.02,.16,y-ny)
    sk=np.repeat(f.med[None],len(V),0)
    grao=1+.10*np.sin(x*911)*np.sin(y*877+z*953)
    lado=sk*(1-rasp[:,None]*.92)+RASPADO*grao[:,None]*rasp[:,None]*.92
    orelha=(np.abs(x)>.47)&(y>-.17)&(y<.27)&(z<.16)&(z>-.12)
    w=ss(.12,.5,nz); w=np.where(orelha,ss(-.5,.1,nz),w); w=np.where(z<-.05,np.where(orelha,w,0),w)
    out=C*w[:,None]+lado*(1-w[:,None])
    # mechas
    loi=ss(1.13,1.21,r+.02*np.sin(x*23)+.02*np.sin(y*31))*ss(-.2,-.32,z); loi*=1-(np.abs(x)<.17)*(y<.44)
    cab=CAB*(1-loi[:,None])+LOIRO*loi[:,None]; cab=cab*(1+.06*np.sin(z*61+x*47+y*83))[:,None]
    fonte=np.where((y>.40)&(nz>.55)&(z>-.35))[0]; fonte=fonte[::max(1,len(fonte)//60000)]
    if len(fonte): 
        cor_cabeca.t=cKDTree(V[fonte]) if base is None else base[0]; cor_cabeca.c=C[fonte] if base is None else base[1]
    d,i=cor_cabeca.t.query(V); k=ss(.11,.03,d)[:,None]*(z>-.42)[:,None]
    cab=cab*(1-k)+cor_cabeca.c[i]*k; wf=(ss(.25,.55,nz)*(z>-.3))[:,None]; cab=cab*(1-wf)+C*wf
    mecha&=~orelha
    m=mecha[:,None].astype(float); out=out*(1-m)+cab*m
    return out,mecha
if __name__=='__main__':
    h=trimesh.load('/opt/tsg/run/r1_s7.glb',force='mesh',process=False)
    V,F=np.array(h.vertices),h.faces
    f=Vista('/opt/tsg/run/r1_rgba.png',V,F); liga(f); V=olhos_lisos(V,f); N=trimesh.Trimesh(V,F,process=False).vertex_normals
    np.savez('/opt/tsg/run/cab.npz',V=V,F=F,N=N)
    C,_=cor_cabeca(f,V,N)
    trimesh.Trimesh(V,F,vertex_colors=np.c_[C.clip(0,1)*255,np.full(len(C),255)].astype(np.uint8),process=False).export('/opt/tsg/run/cab_vc.ply')
