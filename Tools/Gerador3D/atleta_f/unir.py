import sys; sys.path.insert(0,'/opt/tsg/f/s')
import numpy as np,trimesh,time
from scipy.spatial import cKDTree
from cabeca_cor import ss
t=time.time()
b=trimesh.load('/opt/tsg/f/corpo_aj.glb',force='mesh',process=False); b.merge_vertices()
h=np.load('/opt/tsg/f/cab.npz'); E=__import__('json').load(open('/opt/tsg/f/encaixe.json')); K,DX,DY,DZ,CY=[E[k] for k in('K','DX','DY','DZ','CY')]
HV=h['V']*K+[DX,DY,DZ]; H=trimesh.Trimesh(HV,h['F'],process=False); H.merge_vertices()
corte=lambda m,y,s: trimesh.intersections.slice_mesh_plane(m,[0,s,0],[0,y,0],cap=True,engine='manifold')
maior=lambda m: max(m.split(only_watertight=False),key=lambda c:len(c.faces))
H=maior(H); 
H=corte(H,CY-.012,1); B=corte(b,CY+.012,-1)
# encosta o pescoço da cabeça no do corpo
v=np.array(H.vertices); bv=np.array(b.vertices); bv=bv[(bv[:,1]>CY-.04)&(bv[:,1]<CY+.06)&(np.abs(bv[:,0])<.16)]; tr=cKDTree(bv)
w=ss(CY+.045,CY+.004,v[:,1])*ss(.075,.045,v[:,2])*(np.hypot(v[:,0],v[:,2]+.03)>.05)
i=w>0; d,j=tr.query(v[i]); a=bv[j]; a[:,1]=v[i][:,1]; v[i]+= (a-v[i])*w[i][:,None]; H.vertices=v
print('pedaços',len(H.faces),len(B.faces),H.is_watertight,B.is_watertight,time.time()-t)
U=trimesh.boolean.union([B,H],engine='manifold',check_volume=False); U=maior(U); print('uniao',len(U.faces),U.is_watertight)
# alisa a emenda
v=np.array(U.vertices); e=U.edges_unique; band=ss(.028,.012,np.abs(v[:,1]-CY))*(np.abs(v[:,0])<.16)
import scipy.sparse as sp
n=len(v); A=sp.coo_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),(n,n)).tocsr(); dg=np.asarray(A.sum(1)).ravel()
for _ in range(60): v+=((A@v)/dg[:,None]-v)*(band*.6)[:,None]
U=trimesh.Trimesh(v,U.faces,process=False)
U.export('/opt/tsg/f/alto.ply'); print(U.bounds,time.time()-t)
