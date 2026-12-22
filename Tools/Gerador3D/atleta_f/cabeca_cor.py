"""Cabeça da atleta: tira reflexos da pele, alisa olhos e sobrancelhas da malha e pinta cabelo, coque e nuca."""
import sys; sys.path.insert(0,'/opt/tsg/f/s')
from cor import *; import trimesh,scipy.sparse as sp
from scipy.spatial import cKDTree
R='/opt/tsg/f/'; OLHOS=((469,714),(712,714)); LX,LY=66,27
ss=lambda a,b,x: (lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
CAB=np.array([.165,.105,.080]); LOIRO=np.array([.88,.66,.32])
def liga(v):
    h_,sat,val=v.hsv[...,0],v.hsv[...,1],v.hsv[...,2]; H,W=v.hw; yy,xx=np.mgrid[:H,:W]
    L=v.rgb@np.array([.3,.59,.11],np.float32)
    v.cabelo=v.a&(yy<700)&((val<.42)|((h_>30)&(h_<60)&(yy<440))|(yy<440)); v.cabelo&=~((yy>560)&(xx>360)&(xx<800)); v.cabelo&=~((yy>455)&(xx>415)&(xx<765))
    pele=v.a&~v.cabelo&(h_>8)&(h_<34)&(sat>.5)&(val>.35)&(yy>470); med=np.median(v.rgb[pele&(yy<950)],0); Lm=np.median(L[pele&(yy<950)])
    olhos=np.zeros((H,W),np.float32)
    for cx,cy in OLHOS: olhos[(np.abs(yy-cy)<36)&(np.abs(xx-cx)<74)]=1
    clara=v.a&(yy>455)&~v.cabelo&(((sat<.6)&(val>.5))|(L>Lm*1.15))
    f=cv2.GaussianBlur(clara.astype(np.float32),(0,0),3); f=np.maximum(f,cv2.GaussianBlur(f,(0,0),14)*(L>Lm*.9))*(1-cv2.GaussianBlur(olhos,(0,0),4))*(1-v.cabelo); f=f[...,None]
    alvo=med*np.clip(1+.10*np.tanh((L/Lm-1)/.4),.8,1.1)[...,None]
    v.rgb=v.rgb*(1-f)+alvo*f
    # sombras largas pintadas no rosto: quem ilumina é o jogo, então ficam só os detalhes finos
    L=v.rgb@np.array([.3,.59,.11],np.float32); fino=(L<Lm*.45)|(olhos>0); k=(v.a&~v.cabelo&~fino&(yy>440)).astype(np.float32)
    baixa=cv2.GaussianBlur(L*k,(0,0),26)/(cv2.GaussianBlur(k,(0,0),26)+1e-3); g=np.clip(Lm/np.maximum(baixa,.05),.75,1.9)**.75; k2=cv2.GaussianBlur(k,(0,0),4)*(cv2.GaussianBlur(k,(0,0),26)>.05)
    v.rgb=np.clip(v.rgb*(1+(g-1)*k2)[...,None],0,1)
    v.med=med; v.ext(v.dent>7); return v
def viz(F,n):
    e=trimesh.Trimesh(np.zeros((n,3)),F,process=False).edges_unique; A=sp.coo_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),(n,n)).tocsr(); return sp.diags(1/np.maximum(np.asarray(A.sum(1)).ravel(),1))@A
def rosto_liso(V,F,f):
    p=f.px(V); V=V.copy(); fr=V[:,2]>.15; A=viz(F,len(V))
    # sobrancelha: metade do relevo, a pintura faz o resto
    w=np.zeros(len(V))
    for x0,x1 in((365,570),(610,815)): w=np.maximum(w,ss(x0-25,x0+5,p[:,0])*ss(x1+25,x1-5,p[:,0])*ss(560,585,p[:,1])*ss(700,672,p[:,1])*fr)
    w=np.maximum(w,ss(34,16,np.hypot(p[:,0]-776,p[:,1]-748))*fr)
    S=V.copy()
    for _ in range(400): S+=(A@S-S)*w[:,None]*.9
    V=V*(1-.6*w[:,None])+S*.6*w[:,None]
    # nariz e sorriso: o gerador exagera os vincos
    w=ss(400,450,p[:,0])*ss(780,730,p[:,0])*ss(750,790,p[:,1])*ss(990,950,p[:,1])*fr; S=V.copy()
    for _ in range(150): S+=(A@S-S)*w[:,None]*.9
    V=V*(1-.55*w[:,None])+S*.55*w[:,None]
    for cx,cy in OLHOS:
        d=np.sqrt(((p[:,0]-cx)/(LX*1.15))**2+((p[:,1]-cy)/(LY*1.25))**2); s=fr&(d<1); s&=V[:,2]>np.median(V[s&(d<.8),2])-.12
        X=np.c_[np.ones(s.sum()),V[s,:2],V[s,0]**2,V[s,1]**2,V[s,0]*V[s,1]]; k=np.linalg.lstsq(X,V[s,2],rcond=None)[0]
        w_=1-ss(.7,1.,d[s]); V[s,2]=V[s,2]*(1-w_)+(X@k+.010*(1-d[s]**2))*w_
    return V
def relevo(V,F,N,it=220):
    A=viz(F,len(V)); S=V.copy()
    for _ in range(it): S=.3*S+.7*(A@S)
    return ((V-S)*N).sum(1)
def cor_cabeca(f,V,N,base=None):
    """base=(árvore, relevo) da malha densa"""
    x,y,z=V.T; C=f.cor(V); nz=N[:,2]; p=np.round(f.px(V)).astype(int); ax=np.abs(x)
    im_cab=f.cabelo[p[:,1].clip(0,f.hw[0]-1),p[:,0].clip(0,f.hw[1]-1)]
    linha=np.interp(z,[-.30,-.164,-.02,.146,.22,.32,.39,.50,.61],[-.50,-.49,-.31,-.13,-.10,.055,.115,.20,.27])
    orelha=(ax>.40)&(((z-.07)/.13)**2+((y+.265)/.165)**2<1)|(ax>.45)&(y>-.45)&(y<-.09)
    regra=(y>linha)&~orelha; frente=(nz>.45)&(z>.12); mecha=np.where(frente,im_cab|(y>.29),regra)&~orelha
    d,j=base[0].query(V,k=4); w=1/(d+1e-4); rl=(base[1][j]*w).sum(1)/w.sum(1)
    pes=(ss(-.50,-.64,y)*.85)[:,None]; C=C*(1-pes)+f.med*pes
    sk=np.repeat(f.med[None],len(V),0); wp=ss(.15,.55,nz); wp=np.where(orelha,ss(-.4,.2,nz),wp); wp=np.where(z<-.05,np.where(orelha,wp,0),wp); pele=C*wp[:,None]+sk*(1-wp[:,None])
    coque=y>.60+(z-.07)*.75
    ponta=ss(.0045,.012,rl)*coque; anel=np.abs((y-.55)*.8-(z-.07)*.6); anel=ss(.042,.028,anel)*(ax<.36)*(z<.10)*ss(-.30,-.20,z)
    lo=np.maximum(ponta,anel); cab=CAB*(1+22*np.clip(rl,-.012,.012))[:,None]; cab=cab*(1-lo[:,None])+LOIRO*(1+8*np.clip(rl,-.02,.02))[:,None]*lo[:,None]
    wf=(ss(.35,.65,nz)*(im_cab|(y>.29)))[:,None]; cab=cab*(1-wf)+C*wf
    m=mecha[:,None].astype(float); return pele*(1-m)+cab*m,mecha
if __name__=='__main__':
    h=trimesh.load(R+'rosto.glb',force='mesh',process=False); h=max(h.split(only_watertight=False),key=lambda c:len(c.faces)); V,F=np.array(h.vertices),h.faces
    f=Vista(R+'rosto_rgba.png',V,F); liga(f); V=rosto_liso(V,F,f); N=trimesh.Trimesh(V,F,process=False).vertex_normals; rl=relevo(V,F,N); print('relevo',np.quantile(rl,[.02,.2,.5,.8,.98]))
    np.savez(R+'cab.npz',V=V,F=F,N=N,rl=rl)
    C,_=cor_cabeca(f,V,N,(cKDTree(V),rl))
    trimesh.Trimesh(V,F,vertex_colors=np.c_[C.clip(0,1)*255,np.full(len(C),255)].astype(np.uint8),process=False).export(R+'cab_vc.ply')
    b=trimesh.load(R+'corpo_aj.glb',force='mesh',process=False); B=np.array(b.vertices); g=Vista(R+'frente_rgba.png',B,b.faces,desl=False)
    K=f.s/3.5/g.s; X=lambda u:(420+u/3.5-g.cx)/g.s+g.mx; Yb=lambda v:(g.y1-(20+v/3.5))/g.s+g.y0
    DX=X(f.cx)-f.mx*K; DY=Yb(f.y1)-f.y0*K; CY=Yb(1095); a=B[(np.abs(B[:,1]-CY)<.006)&(np.abs(B[:,0]-g.mx)<.12)]; q=V*K+[DX,DY,0]; q=q[np.abs(q[:,1]-CY)<.004]
    DZ=(a[:,2].min()+a[:,2].max()-q[:,2].min()-q[:,2].max())/2; print('K,DX,DY,DZ,CY',K,DX,DY,DZ,CY,'pescoço corpo',a.min(0),a.max(0),'cabeça',q.min(0),q.max(0))
    __import__('json').dump(dict(K=K,DX=DX,DY=DY,DZ=DZ,CY=CY),open(R+'encaixe.json','w'))
