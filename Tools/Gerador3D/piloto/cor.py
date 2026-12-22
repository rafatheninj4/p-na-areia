"""Cor por projeção das artes (frente/costas) sobre a malha."""
import numpy as np,cv2
from scipy import ndimage as nd
def silhueta(px,F,shape):
    s=np.zeros(shape,np.uint8)
    for t in np.round(px[F]*16).astype(np.int32): cv2.fillConvexPoly(s,t,255,shift=4)
    return s>0
def sdf(m): return np.clip(nd.distance_transform_edt(m)-nd.distance_transform_edt(~m),-40,40)
class Vista:
    def __init__(s,rgba,V,F,costas=False,desl=True):
        im=cv2.imread(rgba,-1); a=im[...,3]>200; s.costas=costas; s.a=a
        s.hw=a.shape; ys,xs=np.where(a); x=-V[:,0] if costas else V[:,0]
        s.s=(ys.max()-ys.min())/np.ptp(V[:,1]); s.cx=(xs.min()+xs.max())/2; s.mx=(x.min()+x.max())/2; s.y1=ys.max(); s.y0=V[:,1].min()
        sil=silhueta(s.px0(V),F,a.shape)
        A=((sdf(sil)+40)*3.1).astype(np.uint8); B=((sdf(a)+40)*3.1).astype(np.uint8)
        d=cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM); fl=d.calc(A,B,None)
        s.fl=cv2.GaussianBlur(fl,(0,0),12) if desl else fl*0
        mv=cv2.remap(a.astype(np.uint8),*(np.stack(np.meshgrid(np.arange(a.shape[1]),np.arange(a.shape[0])),-1).astype(np.float32)+s.fl).transpose(2,0,1),cv2.INTER_NEAREST)>0
        print('iou antes',(sil&a).sum()/(sil|a).sum(),'depois',(sil&mv).sum()/(sil|mv).sum())
        # estende a cor para fora, partindo de um pouco dentro (evita o contorno claro)
        rgb=im[...,2::-1].astype(np.float32)/255; hsv=cv2.cvtColor(rgb,cv2.COLOR_RGB2HSV)
        s.rgb=rgb; s.hsv=hsv
        dent=nd.distance_transform_edt(a); s.dent=dent
        bom=dent>5; s.ext(bom)
    def ext(s,bom):
        i=nd.distance_transform_edt(~bom,return_distances=False,return_indices=True); s.img=s.rgb[i[0],i[1]]; s.bom=bom
    def px0(s,V):
        x=-V[:,0] if s.costas else V[:,0]
        return np.stack([(x-s.mx)*s.s+s.cx,s.y1-(V[:,1]-s.y0)*s.s],1)
    def px(s,V):
        p=s.px0(V).astype(np.float32)
        f=cv2.remap(s.fl,p[:,0].reshape(-1,1),p[:,1].reshape(-1,1),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE).reshape(-1,2) if len(p)<32000 else np.concatenate([s.fl_(q) for q in np.array_split(p,len(p)//30000+1)])
        return p+f
    def fl_(s,p): return cv2.remap(s.fl,p[:,0].reshape(-1,1),p[:,1].reshape(-1,1),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE).reshape(-1,2)
    def cor(s,V):
        p=s.px(V); return np.stack([nd.map_coordinates(s.img[...,k],[p[:,1],p[:,0]],order=1,mode='nearest') for k in range(3)],1)
def tira_brilho(v):
    """pele com reflexo claro e sem cor -> traz para o tom da pele vizinha"""
    h,sat,val=v.hsv[...,0],v.hsv[...,1],v.hsv[...,2]
    pele=(h>8)&(h<32)&(sat>.45)&(val>.25)&(val<.85)&v.a
    clara=(sat<.45)&(val>.45)&v.a&(nd.uniform_filter(pele.astype(np.float32),41)>.12)
    return pele,clara
TEAL=np.array([18,108,112],np.float32)/255
def limpa(v):
    """classifica (0 fora,1 pele,2 azul,3 laranja,4 branco) e tira reflexos pintados da pele"""
    h,sat,val=v.hsv[...,0],v.hsv[...,1],v.hsv[...,2]; a=v.a; H=a.shape[0]; yy=np.arange(H)[:,None]
    az=a&(h>165)&(h<200)&(sat>.35); la=a&(h>12)&(h<32)&(sat>.74)&(val>.72)
    rp=(az|la)&(yy>H*.14)&(yy<H*.64); rp=nd.binary_opening(rp,iterations=2)
    l,n=nd.label(nd.binary_closing(rp,iterations=4)); t=nd.sum(rp,l,range(1,n+1)); roupa=np.isin(l,1+np.where(t>8000)[0]); roupa=nd.binary_fill_holes(roupa)&a
    faixa=a&(yy>H*.336)&(yy<H*.606); l,n=nd.label(faixa); cx=int(v.cx); ids=set(np.unique(l[int(H*.35):int(H*.52),cx-60:cx+60]))-{0}
    tronco=np.isin(l,list(ids)); roupa|=tronco
    br=a&~roupa&(sat<.16)&(val>.6)&(yy>H*.42)&(yy<H*.51); br=nd.binary_opening(nd.binary_closing(br,iterations=4),iterations=3)
    lab=np.zeros(a.shape,np.uint8); lab[a]=1; lab[roupa]=2; lab[roupa&(h<60)&(sat>.12)]=3; xx=np.arange(a.shape[1])[None]; lab[roupa&(sat<.25)&(val>.6)&(np.abs(xx-v.cx)<55)&(yy>H*.43)&(yy<H*.495)&(not v.costas)]=4; lab[br]=4
    pele=lab==1; bom=pele&(sat>.45)&(v.dent>6)&(yy>H*.16)
    med=np.median(v.rgb[bom],0); L=v.rgb@np.array([.3,.59,.11],np.float32); Lm=np.median(L[bom])
    # sombra/volume suave: mantém o que é escuro, comprime o que é claro; cor puxada para o tom médio
    r=L/Lm; r=np.where(r>1,1+.16*np.tanh((r-1)/.3),1-.62*(1-r)); base=med*r[...,None]
    crom=np.clip((sat-.42)/.18,0,1)[...,None]*np.clip((1.5-L/Lm)/.3,0,1)[...,None]
    im=v.rgb.copy(); misto=base*(1-crom*.55)+v.rgb*crom*.55; corpo=pele&(yy>H*.135)
    im[corpo]=misto[corpo]; v.rgb=im; v.lab=lab; v.med=med
    # cada classe estende só a própria borda
    v.ext(v.dent>4); i=nd.distance_transform_edt(~(v.dent>4),return_distances=False,return_indices=True); v.labx=lab[i[0],i[1]]
    return v
def classe(v,V):
    p=np.round(v.px(V)).astype(int); return v.labx[np.clip(p[:,1],0,v.hw[0]-1),np.clip(p[:,0],0,v.hw[1]-1)]
def pinta(f,c,V,N,ang=14):
    w=1/(1+np.exp(-N[:,2]*ang)); cf,cc=f.cor(V),c.cor(V); lf,lc=classe(f,V),classe(c,V)
    dif=(lf!=lc); w=np.where(dif,(N[:,2]>0).astype(float),w)
    C=cf*w[:,None]+cc*(1-w[:,None]); lab=np.where(w>.5,lf,lc)
    # laterais: a imagem estica; usa a cor chapada da classe
    lado=np.clip((.42-np.abs(N[:,2]))/.2,0,1)[:,None]
    chap=np.stack([f.med*0,(f.med+c.med)/2,TEAL,np.array([.93,.45,.12]),np.array([.88,.88,.87])])[lab]
    return C*(1-lado*.85)+chap*lado*.85,lab
