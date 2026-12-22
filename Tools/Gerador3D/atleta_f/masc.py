import sys,cv2,numpy as np
src,out=sys.argv[1:3]
im=cv2.imread(src).astype(np.float32); h,w=im.shape[:2]
esq=np.median(im[:,:80],1); dirr=np.median(im[:,-80:],1)
esq=cv2.GaussianBlur(esq[:,None],(1,31),0)[:,0]; dirr=cv2.GaussianBlur(dirr[:,None],(1,31),0)[:,0]
t=np.linspace(0,1,w)[None,:,None]; bgm=esq[:,None]*(1-t)+dirr[:,None]*t
d=np.abs(im-bgm).max(2); cor=im.max(2)-im.min(2)
fg=((d>14)&(cor>9)|(d>45)).astype(np.uint8)
fg=cv2.morphologyEx(fg,cv2.MORPH_OPEN,np.ones((3,3)))
fg=cv2.morphologyEx(fg,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(13,13)))
# munhequeiras brancas: o fundo é claro demais, então o contorno delas é marcado à mão nesta arte
Q={'frente':[[(165,103),(265,160),(205,275),(92,235)],[(413,165),(523,103),(583,238),(480,275)]],'costas':[[(160,88),(252,140),(197,257),(97,220)],[(412,140),(523,85),(583,215),(485,255)]]}['frente' if 'frente' in src else 'costas']
pm=np.zeros((h,w),np.uint8)
for k,q in enumerate(Q): cv2.fillConvexPoly(pm,np.int32([((x-325*k)/2.5+(180,860)[k],y/2.5+760) for x,y in q]),1)
fg|=pm
n,l,s,_=cv2.connectedComponentsWithStats(fg); fg=(l==1+np.argmax(s[1:,4])).astype(np.uint8)
n,l,s,_=cv2.connectedComponentsWithStats(1-fg)
for i in range(1,n):
    if s[i,4]<6000: fg[l==i]=1
fg=(cv2.GaussianBlur(fg*255,(9,9),0)>127).astype(np.uint8)
fg=cv2.erode(fg,np.ones((3,3)))
a=cv2.GaussianBlur(fg*255,(3,3),0)
cv2.imwrite(out,np.dstack([im.astype(np.uint8),a]))
ys,xs=np.where(a>128); print(xs.min(),xs.max(),ys.min(),ys.max())
v=np.full_like(im,(200,60,200)); f=a[...,None]/255.
cv2.imwrite(out+'.v.jpg',cv2.resize((im*f+v*(1-f)).astype(np.uint8),(1000,1500)))
