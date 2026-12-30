# The floor and the land about it, one drawn picture: ramp, step, flag (0 plain, 1 in the shade of what stands, 3 shines, 64.. water and how deep).
from rule import *
X0,Z0,W,H=-64.,-44.,4608,1350
def grid():
    z,x=np.meshgrid((np.arange(H)+.5)/FLATS+Z0,(np.arange(W)+.5)/DOTS+X0,indexing='ij');return x,z,np.hypot(x,z),np.degrees(np.arctan2(x,z))%360
def fbm(x,z,s,seed):return noise(x/s,z/s,seed)*.55+noise(x/s*2.1,z/s*2.1,seed+1)*.29+noise(x/s*4.7,z/s*4.7,seed+2)*.16
class Pic:
    def __init__(s,ramp,level):s.r=np.full((H,W),NAME[ramp],np.uint8);s.l=np.full((H,W),level,np.int64);s.b=np.zeros((H,W),np.uint8)
    def set(s,m,ramp=None,level=None,add=0,flag=None):
        if ramp is not None:s.r[m]=NAME[ramp]
        if level is not None:s.l[m]=level[m] if isinstance(level,np.ndarray) else level
        s.l[m]+=add
        if flag is not None:s.b[m]=flag
def slabs(P,x,z,r,a,r0,r1,n,rowsize,ramp,level,seed,seam=1.3,tones=(-1,0,0,0,0,1),bevel=True,joint=2):
    # courses of cut stone that run round. n: stones in a course at r0
    m=(r>=r0)&(r<r1);k=max(1,round((r1-r0)/rowsize));t=(r-r0)/(r1-r0)*k;row=np.floor(t).astype(int);fr=(t-row)*(r1-r0)/k # metres in from the lower edge
    row=np.clip(row,0,k-1);rad=r0+(row+.5)*(r1-r0)/k;cnt=np.maximum(8,np.round(n*rad/max(r0,1e-9)/4)*4) if r0>0 else np.full(r.shape,8.);u=a/360*cnt+(row%2)*.5;col=np.floor(u).astype(int);fu=(u-col)*2*np.pi*r/cnt
    wide=2*np.pi*r/cnt;deep=(r1-r0)/k;tone=np.array(tones)[(h32(row,col%cnt.astype(int),seed)%np.uint32(len(tones))).astype(int)]
    lv=level+tone;d=seam/DOTS # dots across; in depth a dot is 2.67 times as long, so the line must be at least that wide there
    dz=seam/FLATS;c,s_=np.abs(np.cos(np.radians(a))),np.abs(np.sin(np.radians(a)));er=d*s_+dz*c;eu=d*c+dz*s_
    e1=np.minimum(fr,deep-fr);e2=np.minimum(fu,wide-fu)
    if bevel:
        lit=((fr>deep-er*1.5)&(np.cos(np.radians(a))>.2))|((fr<er*1.5)&(np.cos(np.radians(a))<-.2)); # the edge that faces away from us catches the light
        lv=np.where(lit,lv+1,lv)
    lv=np.where((e1<er*.5)|(e2<eu*.5),level-joint,lv);corner=(e1<er*1.6)&(e2<eu*1.6);lv=np.where(corner,level-joint,lv)
    P.set(m,ramp,lv,flag=0);return m
def band(P,r,r0,r1,ramp,level,edge=None,ed=1.2):
    m=(r>=r0)&(r<r1);P.set(m,ramp,level,flag=0)
    return m
def line(P,dist,wide_dots,x,z,m,ramp,level,flag=None): # dist: metres to the line, as measured; drawn at least wide_dots thick on the screen both ways
    gz,gx=np.gradient(dist);w=np.abs(gx)+np.abs(gz)  # change per dot
    q=(np.abs(dist)<w*wide_dots/2)&m;P.set(q,ramp,level,flag=flag);return q
def cracks(P,x,z,r,seed,where,ramp,down=2,n=26,flag=None,level=None):
    for i in range(n):
        D=Dice(seed*1000+i*37);a=D.u(0,6.283);q=D.u(*where);px,pz=np.cos(a)*q,np.sin(a)*q;h=D.u(0,6.283)
        for s in range(int(D.u(40,120))):
            j=int((pz-Z0)*FLATS);k=int((px-X0)*DOTS)
            if 0<=j<H and 0<=k<W-1 and np.hypot(px,pz)<25.6:
                if ramp:P.r[j,k]=NAME[ramp]
                if level is not None:P.l[j,k]=level
                else:P.l[j,k]-=down
                if flag is not None:P.b[j,k]=flag
                
            h+=D.u(-.30,.30)+(0 if s%14 else D.u(-.9,.9));px+=np.cos(h)/DOTS;pz+=np.sin(h)/FLATS
def soften(P,least=4): # no lonely dots on the land
    k=P.r.astype(np.int64)*8+np.clip(P.l,0,7);return k
def finish(P):
    P.l=np.clip(P.l,0,7);return P.r,P.l.astype(np.uint8),P.b
