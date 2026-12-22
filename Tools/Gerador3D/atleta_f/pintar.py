"""Pinta as texturas do atleta: pele e cabelo vêm da arte; a roupa é uma cor lisa por região (principal, detalhe, branco),
com as regiões da frente e das costas costuradas pelas laterais. Também grava Corpo_mascara.png (R principal, G detalhe, B pele) para a cor do time e o tom de pele."""
import sys,os; sys.path.insert(0,'/opt/tsg/f/s')
from cor import *; from cabeca_cor import *; import trimesh,scipy.sparse as sp
from scipy.sparse.linalg import cg
R='/opt/tsg/f/'; E_=__import__('json').load(open(R+'encaixe.json')); K,DX,DY,DZ,CY=[E_[k] for k in('K','DX','DY','DZ','CY')]
AZUL=np.array([.075,.47,.50]); LARANJA=np.array([.95,.47,.16]); BRANCO=np.array([.90,.90,.89]); LUZ_PELE=.93
b=trimesh.load(R+'corpo_aj.glb',force='mesh',process=False); V,F=np.array(b.vertices),b.faces; bn=np.array(b.vertex_normals)
f=limpa(Vista(R+'frente_rgba.png',V,F)); c=limpa(Vista(R+'costas_rgba.png',V,F,True))
h=np.load(R+'cab.npz'); hf=Vista(R+'rosto_rgba.png',h['V'],h['F']); liga(hf)
base=(cKDTree(h['V']),h['rl'])
_,vl=pinta(f,c,V,bn)
# malha agrupada em células de ~4 mm: grafo leve que respeita a superfície
_,g=np.unique(np.floor(V/.004).astype(np.int64)@np.array([1,4096,4096**2]),return_inverse=True); g=g.ravel(); n=g.max()+1; ct=np.bincount(g)
med_=lambda a:np.stack([np.bincount(g,a[:,k])/ct for k in range(a.shape[1])],1)
P0=med_(V); N0=med_(bn); N0/=np.linalg.norm(N0,axis=1,keepdims=True)+1e-9; freq=np.stack([np.bincount(g,vl==k,minlength=n)/ct for k in range(5)],1)
e=g[b.edges_unique]; e=e[e[:,0]!=e[:,1]]; A=sp.coo_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),(n,n)).tocsr(); A.data[:]=1; D=sp.diags(np.asarray(A.sum(1)).ravel())
def campo(valor,conf): return cg(D-A+sp.diags(conf+1e-6),conf*valor,x0=valor,rtol=1e-5,maxiter=4000)[0]
J=__import__('json').load(open(R+'juntas.json')); X,Y,Z=P0.T; ax=np.abs(X); nz=np.abs(N0[:,2])
def seg(P,a,b_):
    a,b_=np.array(a),np.array(b_); t=np.clip((P-a)@(b_-a)/((b_-a)@(b_-a)),0,1); return t,np.linalg.norm(P-a-t[:,None]*(b_-a),axis=1)
def braco(P):
    d=np.full(len(P),9.)
    for L in('Left','Right'):
        j=J[L]
        for a,b_ in(('Arm','ForeArm'),('ForeArm','Hand'),('Hand','HandEnd')): d=np.minimum(d,seg(P,j[a],j[b_])[1])
    return d
da=braco(P0); pl=freq[:,2:].sum(1)
# barra do calção, medida nas partes de frente e de costas
xs=np.linspace(.03,.25,12); s=(pl>.6)&(nz>.6)&(Y<-.05)&(da>.09); hb=np.array([np.quantile(Y[s&(np.abs(ax-x)<.02)],.02) if (s&(np.abs(ax-x)<.02)).sum()>20 else np.nan for x in xs]); ok=~np.isnan(hb); barra=np.interp(ax,xs[ok],hb[ok]); print('barra',hb.round(3))
conf=.06*ss(.3,.6,nz)*(1-freq[:,0]); al=Y>.47; conf[al]=.35*ss(.06,.25,nz[al])*(1-freq[al,0]); val=(pl>.5).astype(float)
lado=(ax<.235)&(Y>-.02)&(Y<.335)&(N0[:,0]*np.sign(X)>.15)&(da>.075)
cal=(ax<.29)&(Y<.02)&(Y>barra+.012)&(da>.085)
val[lado|cal]=1; conf[lado|cal]=.1
nao=((Y<barra-.012)&(Y<-.1))|((ax>.24)&(da<.085)); baixo=(N0[:,1]<-.3)&(Y>barra-.014)&(Y<barra+.03)&(ax<.29)&(da>.085); nao&=~baixo; val[nao]=0; conf[nao]=.1; val[baixo]=1; conf[baixo]=.3
S=campo(val,conf)
r=freq[:,3]/(freq[:,2]+freq[:,3]+1e-6); ca=.8*ss(.28,.6,nz)*(freq[:,2]+freq[:,3]>.6); T=campo(r,ca)
# munhequeira: anel perfeito em volta do antebraço
an={}
for L in('Left','Right'):
    a,b_=np.array(J[L]['ForeArm']),np.array(J[L]['Hand']); b_=a+(b_-a)*1.35; t,d=seg(P0,a,b_); m=(freq[:,4]>.6)&(d<.08)&(nz>.4); an[L]=(a,b_,*np.quantile(t[m],[.06,.94])); print(L,an[L][2:],m.sum())
tp=cKDTree(P0)
LV=pinta(f,c,V[::9],bn[::9]); LT={k:np.median((LV[0]@[.3,.59,.11])[(LV[1]==k)&(np.abs(bn[::9,2])>.6)]) for k in(2,3)}; print(LT)
def corpo(P,N):
    C,l=pinta(f,c,P,N); d,j=tp.query(P,k=12); w=np.exp(-(d/.0045)**2)+1e-9; w/=w.sum(1,keepdims=True); q=(S[j]*w).sum(1); o=(T[j]*w).sum(1)
    lu0=C@[.3,.59,.11]
    # pele
    w=1/(1+np.exp(-N[:,2]*14)); med=f.med*w[:,None]+c.med*(1-w[:,None]); W=[.3,.59,.11]
    C=C*(hf.med/med); mx=C.max(1); sat=(mx-C.min(1))/(mx+1e-6); lu=(C@W)/(hf.med@W); suj=np.maximum(1-ss(.42,.6,sat),np.maximum(ss(.06,.2,q),(l!=1)))[:,None]
    pele=C*(1-suj)+hf.med*np.clip(lu,.85,1.05)[:,None]*suj
    # roupa: cores lisas, costura na borda
    k=ss(.44,.56,o)[:,None]; pano=AZUL*(1-k)+LARANJA*k
    # dobras do pano que a arte pintou (claro e escuro em volta do tom médio de cada cor)
    lt=np.where(l==3,LT[3],LT[2]); dob=np.clip(lu0/lt,.62,1.22); dob=1+(dob-1)*(ss(.25,.6,np.abs(N[:,2]))*((l==2)|(l==3)))*ss(.6,.8,q)*ss(.12,.49,np.abs(o-.5)); pano=pano*dob[:,None]; cost=(1-.30*np.exp(-((q-.60)/.035)**2))[:,None]; pano=pano*cost
    cad=(np.abs(P[:,0]-J['Hips'][0])<.055)&(P[:,1]<.14)&(P[:,1]>-.05)&(N[:,2]>-.1); br=ss(.42,.62,pinta(f,c,P,N)[0].min(1))*cad; pano=pano*(1-br[:,None])+BRANCO*br[:,None]
    gola=CY-.045+9*P[:,0]**2; q=q*ss(gola+.008,gola-.008,P[:,1])   # decote em curva: no pescoço só há pele, as alças passam por fora
    m=ss(.46,.54,q)[:,None]; out=pele*(1-m)+pano*m; R_=m[:,0]*(1-k[:,0])*(1-br); G_=m[:,0]*k[:,0]*(1-br)
    for L,(a,b_,t0,t1) in an.items():
        t,dd=seg(P,a,b_); u=(ss(t0-.006,t0+.006,t)*ss(t1+.006,t1-.006,t)*(dd<.085)*(P[:,0]*a[0]>0)); lin=1-.12*np.exp(-((np.minimum(t-t0,t1-t)-.03)/.008)**2)
        out=out*(1-u[:,None])+BRANCO*lin[:,None]*u[:,None]; R_*=1-u; G_*=1-u
    punho=np.zeros(len(P))
    for L,(a,b_,t0,t1) in an.items():
        t,dd=seg(P,a,b_); punho=np.maximum(punho,ss(t0-.006,t0+.006,t)*ss(t1+.006,t1-.006,t)*(dd<.085)*(P[:,0]*a[0]>0))
    return out,(m[:,0]<.5),np.c_[R_,G_,(1-m[:,0])*(1-punho)]
def cabeca(P,N):
    Pl=(P-[DX,DY,DZ])/K; C,mec=cor_cabeca(hf,Pl,N,base); p=hf.px(Pl); o=np.zeros(len(P))
    for cx,cy in OLHOS: o=np.maximum(o,ss(1.1,.75,np.sqrt(((p[:,0]-cx)/LX)**2+((p[:,1]-cy)/24)**2)))
    o*=(N[:,2]>.1)
    # o branco do olho não pode cair no degrau da pálpebra
    mx=C.max(1); deg=(o>0)&(np.abs(N[:,1])>.5)&((mx-C.min(1))/(mx+1e-6)<.4)&(mx>.35)&(p[:,1]>722); C[deg]=hf.med*.8; o[deg]=0; C=C*(1+.32*o[:,None]); rosto=ss(.1,.5,N[:,2])*(~mec)*(Pl[:,1]<.25)
    return C,mec,o,rosto
for nome in('Corpo','Cabeca'):
    p=np.load(R+f'bk_pos_{nome}.npy'); nn=np.load(R+f'bk_nor_{nome}.npy'); m=p[...,3]>.5; m&=np.abs(p[...,:3]).sum(-1)>1e-6
    P=p[m][:,:3].astype(np.float64); N=nn[m][:,:3]*2-1; N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9; livre=np.zeros(len(P)); suave=np.zeros(len(P)); M=None
    if nome=='Cabeca': C,mec,livre,suave=cabeca(P,N); pele=~mec; mxc=C.max(1); M=np.c_[C*0][:,:3]; mn=C.min(1); sat_=(mxc-mn)/(mxc+1e-6); mat=60*(C[:,1]-mn)/(mxc-mn+1e-6); tom=ss(.24,.38,mxc)*ss(.38,.52,sat_)*ss(33,28,mat)*(C[:,0]>=C[:,1]); M[:,2]=np.where(pele,np.maximum((1-livre)*ss(.22,.36,mxc)*ss(.2,.4,sat_),tom),tom*(N[:,2]>.2))
    else: C,pele,M=corpo(P,N)
    k=ss(.06,.0,np.abs(P[:,1]-CY))[:,None]*pele[:,None]*(np.abs(P[:,0])<.13)[:,None]; C=C*(1-k)+hf.med*k
    C=np.where(pele[:,None],C.clip(0,1)**LUZ_PELE,C)
    i=nd.distance_transform_edt(~m,return_distances=False,return_indices=True)
    def cheio(a): 
        im=np.zeros((2048,2048)+a.shape[1:],np.float32); im[m]=a; return im[i[0],i[1]]
    img=cheio(C.clip(0,1)); ao=np.load(R+f'bk_ao_{nome}.npy')[...,:1]; img=img*(1-.45*(1-ao)**1.2*(1-cheio(livre))[...,None])
    cv2.imwrite(R+f'{nome}_cor.png',(img[...,::-1]*255).round().astype(np.uint8))
    if M is not None: cv2.imwrite(R+f'{nome}_mascara.png',cv2.resize((np.dstack([cheio(M[:,2]),cheio(M[:,1]),cheio(M[:,0])])*255).round().astype(np.uint8),(1024,1024),interpolation=cv2.INTER_AREA))
    t=np.load(R+f'bk_tan_{nome}.npy')[...,:3]; t=np.where(t[...,2:]<.3,np.array([.5,.5,1]),t); s=cheio(np.maximum(suave*.45,livre*.9))[...,None]; t=t*(1-s)+np.array([.5,.5,1])*s; cv2.imwrite(R+f'{nome}_normal.png',(t[...,::-1]*255).clip(0,255).round().astype(np.uint8)); print(nome,m.mean())
