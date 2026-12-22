import sys; sys.path.insert(0,'/opt/tsg/run')
from cor import *; from cabeca_cor import *; import trimesh,os
R='/opt/tsg/run/'; K,DY,DZ,CY=.1936,.774,-.008,.645
b=trimesh.load(R+'m1_s42.glb',force='mesh',process=False); V,F=np.array(b.vertices),b.faces
f=limpa(Vista(R+'m1_rgba.png',V,F)); c=limpa(Vista(R+'c1_rgba.png',V,F,True))
h=np.load(R+'cab.npz'); hf=Vista(R+'r1_rgba.png',h['V'],h['F']); liga(hf)
cor_cabeca(hf,h['V'],h['N']); base=(cor_cabeca.t,cor_cabeca.c)
print('peles',f.med,c.med,hf.med)
import scipy.sparse as sp
bn=np.array(b.vertex_normals); vc,vl=pinta(f,c,V,bn); e=b.edges_unique; n_=len(V)
A=sp.coo_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),(n_,n_)).tocsr(); A=sp.diags(1/np.maximum(np.asarray(A.sum(1)).ravel(),1))@A
orig=(vl!=1)&(vl!=0); sx=np.sign(V[:,0]); a0=np.array([.226,.523,-.068]); a1=np.array([.309,.253,-.089])
Q=np.c_[np.abs(V[:,0]),V[:,1:]]; t_=np.clip(((Q-a0)@(a1-a0))/((a1-a0)@(a1-a0)),0,1); da=np.linalg.norm(Q-(a0+t_[:,None]*(a1-a0)),axis=1)
lado=(Q[:,0]<.235)&(V[:,1]>.1)&(V[:,1]<.415)&(bn[:,0]*sx>.15)&(da>.062)
pano=(orig|lado).astype(float); fq=pano.copy()
for _ in range(45): fq=.4*fq+.6*(A@fq)
tp=cKDTree(V); so=orig; tc=cKDTree(V[so]); cc=vc[so]
def corpo(P,N):
    C,l=pinta(f,c,P,N)
    d,j=tp.query(P,k=4); wt=1/(d+1e-4); qq=(fq[j]*wt).sum(1)/wt.sum(1)
    era=(l!=1)&(l!=0); l=l.copy(); a=(qq>.5)&~era; b_=(qq<=.5)&era
    if a.any(): _,j=tc.query(P[a],k=6); C[a]=np.median(cc[j],1); l[a]=2
    C[b_]=f.med; l[b_]=1
    # costura escura fina na borda do pano
    C*=(1-.35*np.exp(-((qq-.56)/.05)**2))[:,None]
    pass; w=1/(1+np.exp(-N[:,2]*14)); med=f.med*w[:,None]+c.med*(1-w[:,None]); s=l==1
    C[s]=C[s]*(hf.med/med[s]); q=C[s]; mx=q.max(1); sat=(mx-q.min(1))/(mx+1e-6); g=(1-ss(.42,.6,sat))[:,None]; lu=(q@[.3,.59,.11])/(hf.med@[.3,.59,.11]); C[s]=q*(1-g)+hf.med*np.clip(lu,.75,1.05)[:,None]*g; return C,l
def cabeca(P,N):
    return cor_cabeca(hf,(P-[0,DY,DZ])/K,N,base)
for nome in('Corpo','Cabeca'):
    p=np.load(R+f'bk_pos_{nome}.npy'); n=np.load(R+f'bk_nor_{nome}.npy'); m=p[...,3]>.5; m&=np.abs(p[...,:3]).sum(-1)>1e-6
    P=p[m][:,:3].astype(np.float64); N=n[m][:,:3]*2-1; N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
    if nome=='Cabeca':
        C,mec=cabeca(P,N); lab=np.where(mec,5,1)
    else:
        C,lab=corpo(P,N); 
    # emenda do pescoço: os dois lados chegam ao mesmo tom
    k=ss(.06,.0,np.abs(P[:,1]-CY))[:,None]*(lab==1)[:,None]*(np.abs(P[:,0])<.13)[:,None]; C=C*(1-k)+hf.med*k
    img=np.zeros((2048,2048,3)); img[m]=C.clip(0,1); L=np.zeros((2048,2048),np.uint8); L[m]=lab
    i=nd.distance_transform_edt(~m,return_distances=False,return_indices=True); img=img[i[0],i[1]]; L=L[i[0],i[1]]
    if os.path.exists(R+f'bk_ao_{nome}.npy'): ao=np.load(R+f'bk_ao_{nome}.npy')[...,:1]; img=img*(1-.45*(1-ao)**1.2)
    cv2.imwrite(R+f'{nome}_cor.png',(img[...,::-1]*255).round().astype(np.uint8)); np.save(R+f'lab_{nome}.npy',L)
    t=np.load(R+f'bk_tan_{nome}.npy')[...,:3]; cv2.imwrite(R+f'{nome}_normal.png',(t[...,::-1]*255).clip(0,255).round().astype(np.uint8)); print(nome,m.mean())
