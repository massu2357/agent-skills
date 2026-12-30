# Bends a drawn map smoothly onto the real shape of the land (thin plate spline). Quicker than asking for drawing after drawing.
#   uv run --no-project --with numpy --with pillow python map_warp.py drawn.png points.txt underlay.png out.png
# points.txt: a pair a line, "true-x true-y drawn-x drawn-y", both in dots of the underlay (0,0 is the upper left). 30 to 60 pairs, at the middle of places and at bends of ways
# Also writes <out>_check.png with the true edge in yellow. See with your own eyes that the ways lie inside it
import os,sys
import numpy as np
from PIL import Image,ImageFilter
if len(sys.argv)!=5:sys.exit('see the comment at the top of this file')
paint,points,under,out=sys.argv[1:];base=Image.open(under).convert('RGB');w,h=base.size
a=np.array(Image.open(paint).convert('RGB').resize((w,h),Image.LANCZOS)).astype(float)
P=np.loadtxt(points,ndmin=2);assert P.shape[1]==4 and len(P)>=4,'4 pairs or more, 4 numbers a line'
P=np.vstack([P,[(x,y,x,y) for x in np.linspace(0,w-1,7) for y in(0,h-1)],[(x,y,x,y) for y in np.linspace(0,h-1,5)[1:-1] for x in(0,w-1)]])
T,A=P[:,:2]/1000,P[:,2:];U=lambda r:np.where(r>0,r*np.log(r+1e-12),0);n=len(P)
K=U(((T[:,None]-T[None])**2).sum(2))+np.eye(n)*2e-4;Q=np.c_[np.ones(n),T];c=np.linalg.solve(np.block([[K,Q],[Q.T,np.zeros((3,3))]]),np.r_[A,np.zeros((3,2))])
X,Y=np.meshgrid(np.arange(w),np.arange(h));G=np.c_[X.ravel(),Y.ravel()]/1000;at=np.zeros((w*h,2))
for i in range(0,w*h,100000):g=G[i:i+100000];at[i:i+100000]=U(((g[:,None]-T[None])**2).sum(2))@c[:n]+np.c_[np.ones(len(g)),g]@c[n:]
x=np.clip(at[:,0],0,w-1.01);y=np.clip(at[:,1],0,h-1.01);u,v=x.astype(int),y.astype(int);fx,fy=(x-u)[:,None],(y-v)[:,None]
b=((a[v,u]*(1-fx)+a[v,u+1]*fx)*(1-fy)+(a[v+1,u]*(1-fx)+a[v+1,u+1]*fx)*fy).reshape(h,w,3).round().astype(np.uint8);Image.fromarray(b).save(out)
m=np.array(base).astype(int).sum(2)>70;e=np.array(Image.fromarray((m*255).astype(np.uint8)).filter(ImageFilter.FIND_EDGES))>0;b[e]=(255,255,0)
Image.fromarray(b).save(os.path.splitext(out)[0]+'_check.png');print(f'{len(P)-20} pairs -> {out}')
