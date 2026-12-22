import sys,time,torch,numpy as np
sys.path[:0]=['/opt/tsg/stub','/opt/tsg/src']
from skimage import measure
from scipy import ndimage as nd
import trimesh, fast_simplification
from triposg.models.autoencoders import TripoSGVAEModel
lat,out,N=sys.argv[1],sys.argv[2],int(sys.argv[3])
v=TripoSGVAEModel.from_pretrained('/opt/tsg/w/vae',torch_dtype=torch.bfloat16).eval()
z=torch.load(lat).to(torch.bfloat16); B=1.005; t0=time.time()
# bf16 na posição perde precisão: embute em float32
emb=v.embedder
@torch.no_grad()
def init():
    global zz; zz=v.post_quant(z)
init(); kv=None
@torch.no_grad()
def f(p):
    global kv; r=np.empty(len(p),np.float32)
    for i in range(0,len(p),50000):
        q=emb(torch.from_numpy(p[i:i+50000]).float()[None]).to(torch.bfloat16)
        o,kv=v.decoder(zz,q,kv); r[i:i+50000]=o[0,:,0].float().numpy()
    return r
n=64; ax=np.linspace(-B,B,n+1,dtype=np.float32)
G=f(np.stack(np.meshgrid(ax,ax,ax,indexing='ij'),-1).reshape(-1,3)).reshape(n+1,n+1,n+1); print(n,time.time()-t0,(G>0).mean(),flush=True)
while n<N:
    up=nd.zoom(G,(2*n+1)/(n+1),order=1,grid_mode=False,mode='nearest'); n*=2
    s=up>0; it=4 if n<=128 else 2
    band=nd.binary_dilation(s,iterations=it)&~nd.binary_erosion(s,iterations=it)
    if n<=128: band|=np.abs(up)<1.5*0+0
    I=np.argwhere(band); up[band]=f((I/n*2*B-B).astype(np.float32)); G=up
    print(n,len(I),round(time.time()-t0,1),flush=True)
V,F,_,_=measure.marching_cubes(G,0); V=V/n*2*B-B
m=trimesh.Trimesh(V,F[:,::-1],process=False); 
cs=sorted(m.split(only_watertight=False),key=lambda c:-len(c.faces)); print([len(c.faces) for c in cs[:6]]); m=trimesh.util.concatenate([c for c in cs if len(c.faces)>500])
if m.volume<0: m.invert()
print(m.bounds,len(m.faces)); m.export(out)
