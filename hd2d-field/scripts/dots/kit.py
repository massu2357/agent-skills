# Solids: triangles with ramp, step, surface, flags. And cards: pictures that stand on the lattice.
from rule import *
import tiles
SF={n:i for i,n in enumerate(tiles.ORDER)}
class Solids:
    def __init__(s):s.v=[];s.n=[];s.c=[]
    def tri(s,v,n,ramp,level,surf='plain',flag=0): # v: k,3,3
        v=np.asarray(v,float).reshape(-1,3,3);n=np.asarray(n,float).reshape(-1,3,3);s.v.append(v);s.n.append(n);s.c.append(np.tile(np.array([NAME[ramp],level,SF[surf],flag],np.int64),(len(v),1)))
    def quad(s,a,b,c,d,*k,n=None,out=None,**kw): # corners in turn; out: a point inside the body, for the side
        a,b,c,d=(np.asarray(q,float) for q in(a,b,c,d));g=np.cross(b-a,c-a);l=np.linalg.norm(g);g=np.cross(c-a,d-a) if l<1e-9 else g;g=g/max(np.linalg.norm(g),1e-9)
        if out is not None and g@((a+b+c+d)/4-np.asarray(out,float))<0:g=-g
        N=np.array([g]*4) if n is None else np.asarray(n,float);s.tri([[a,b,c],[a,c,d]],[[N[0],N[1],N[2]],[N[0],N[2],N[3]]],*k,**kw)
    def box(s,mid,size,*k,turn=0,tilt=0,lean=0,top=None,**kw): # turn about y, then lean; top: (ramp, level, surface) of its top
        h=np.asarray(size,float)/2;M=rot(turn,tilt,lean);mid=np.asarray(mid,float);P=np.array([[x,y,z] for x in(-1,1) for y in(-1,1) for z in(-1,1)])*h@M.T+mid
        for f in((0,1,3,2),(4,5,7,6),(0,1,5,4),(2,3,7,6),(0,2,6,4),(1,3,7,5)):s.quad(*P[list(f)],*(top if top and f==(2,3,7,6) else k),out=mid,**kw)
    def lathe(s,mid,prof,*k,sides=12,turn=0,tilt=0,lean=0,wob=0,seed=0,cap=True,**kw): # prof: (radius, height) from below
        M=rot(turn,tilt,lean);mid=np.asarray(mid,float);a=np.arange(sides+1)/sides*2*np.pi;ring=np.stack([np.sin(a),0*a,np.cos(a)],-1)
        def P(r,y,i):
            q=ring*r*(1+wob*(rnd(np.arange(sides+1)%sides,i,seed)[:,None]-.5));q[:,1]=y;return q@M.T+mid
        for i in range(len(prof)-1):
            (r0,y0),(r1,y1)=prof[i],prof[i+1];A,B=P(r0,y0,i),P(r1,y1,i+1);sl=np.array([y1-y0,-(r1-r0)]);sl=sl/max(np.linalg.norm(sl),1e-9);N=(ring*sl[0]+np.array([0,sl[1],0]))@M.T
            for j in range(sides):s.quad(A[j],A[j+1],B[j+1],B[j],*k,n=[N[j],N[j+1],N[j+1],N[j]],**kw)
        if cap:
            r,y=prof[-1];A=P(r,y,len(prof)-1);c=np.array([0,y,0])@M.T+mid;u=np.array([0,1,0])@M.T
            for j in range(sides):s.tri([[c,A[j],A[j+1]]],[[u]*3],*k,**kw)
    def tube(s,pts,rad,*k,sides=7,seed=0,wob=0,flat=1,**kw): # along a line; flat <1 makes a blade of it
        pts=np.asarray(pts,float);rad=np.asarray(rad,float);n=len(pts);d=np.gradient(pts,axis=0);d/=np.maximum(np.linalg.norm(d,axis=1,keepdims=True),1e-9);u=np.cross(d,[0.31,.1,.95]);u/=np.linalg.norm(u,axis=1,keepdims=True);w=np.cross(d,u)
        a=np.arange(sides+1)/sides*2*np.pi;R=[];N=[]
        for i in range(n):
            q=np.cos(a)[:,None]*u[i]+np.sin(a)[:,None]*w[i]*flat;z=rad[i]*(1+wob*(rnd(np.arange(sides+1)%sides,i,seed)-.5));R.append(pts[i]+q*z[:,None]);m=np.cos(a)[:,None]*u[i]+np.sin(a)[:,None]*w[i]/flat;N.append(m/np.linalg.norm(m,axis=1,keepdims=True))
        for i in range(n-1):
            for j in range(sides):s.quad(R[i][j],R[i][j+1],R[i+1][j+1],R[i+1][j],*k,n=[N[i][j],N[i][j+1],N[i+1][j+1],N[i+1][j]],**kw)
    def rock(s,mid,size,seed,ramp='stone',level=4,surf='stone',moss=None,sides=9): # a weathered block: a few planes cut from a ball
        mid=np.asarray(mid,float);size=np.asarray(size,float);D=Dice(seed*7919+13);ph=np.linspace(-.35,1.45,6);cuts=[]
        for q in range(11):
            a=D.u(0,6.283);e=D.u(-.15,.95);cuts.append((np.array([math.cos(a)*math.cos(e),math.sin(e),math.sin(a)*math.cos(e)]),D.u(.62,.90)))
        P=[]
        for e in ph:
            for j in range(sides):
                a=j/sides*6.2832+e;v=np.array([math.cos(a)*math.cos(e),math.sin(e),math.sin(a)*math.cos(e)]);r=min([1.]+[d/max(v@n,1e-3) for n,d in cuts if v@n>.05]);P.append(v*r*size+mid)
        P=np.array(P).reshape(len(ph),sides,3)
        def put(a,b,c):
            g=np.cross(b-a,c-a);l=np.linalg.norm(g)
            if l<1e-7:return
            g/=l;g=-g if g@((a+b+c)/3-mid)<0 else g;m=moss and g[1]>.62;s.tri([[a,b,c]],[[g]*3],moss if m else ramp,level-(1 if m else 0),surf)
        for i in range(len(ph)-1):
            for j in range(sides):a,b,c,d=P[i,j],P[i,(j+1)%sides],P[i+1,(j+1)%sides],P[i+1,j];put(a,b,c);put(a,c,d)
        t=P[-1].mean(0)
        for j in range(sides):put(P[-1,j],P[-1,(j+1)%sides],t)
    def done(s):return dict(v=np.concatenate(s.v).reshape(-1,3),n=np.concatenate(s.n).reshape(-1,3),c=np.repeat(np.concatenate(s.c),3,0))
import math
def rot(turn=0,tilt=0,lean=0): # degrees: about y, x, z
    a,b,c=np.radians([turn,tilt,lean]);Y=np.array([[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]]);X=np.array([[1,0,0],[0,np.cos(b),-np.sin(b)],[0,np.sin(b),np.cos(b)]]);Z=np.array([[np.cos(c),-np.sin(c),0],[np.sin(c),np.cos(c),0],[0,0,1]]);return Y@X@Z
class Atlas: # pictures as numbers: ramp (255 = nothing), step
    def __init__(s,n=2048):s.n=n;s.a=np.zeros((n,n,2),np.uint8);s.a[...,0]=255;s.p=[1,1,0];s.at={}
    def add(s,key,r,l): # row 0 on top
        h,w=r.shape
        if s.p[0]+w+1>s.n:s.p[0]=1;s.p[1]+=s.p[2]+1;s.p[2]=0
        x,y=s.p[0],s.p[1];assert y+h<s.n,'the atlas is full';s.p[0]+=w+1;s.p[2]=max(s.p[2],h);s.a[s.n-y-h:s.n-y,x:x+w,0]=r[::-1];s.a[s.n-y-h:s.n-y,x:x+w,1]=l[::-1];s.at[key]=(x,s.n-y-h,w,h);return key
class Cards:
    def __init__(s,atlas):s.A=atlas;s.v=[];s.uv=[];s.t=[];s.c=[]
    # foot x,y,z; the picture stands upright on the lattice. dots: of the picture to the metre (backdrop). frames: how many lie side by side in the atlas
    def put(s,key,x,y,z,offset=0,sway=0,kind=0,flip=False,dots=DOTS,hang=False,frames=1,phase=0,lift=0):
        X,Y,w,h=s.A.at[key];w//=frames;k=h/dots/COS;x0=round((x-w/dots/2)*dots)/dots;V=round(((y-(k if hang else 0))*COS+z*SIN)*dots)/dots;y0=(V-z*SIN)/COS+lift
        for a,b in((0,0),(0,1),(1,1),(1,0)):
            s.v.append((x0+a*w/dots,y0+b*k,z));s.uv.append((X+((1-a) if flip else a)*w,Y+b*h));s.t.append((k,(1-b) if hang else b,w,phase));s.c.append((offset+8,int(sway*255),frames,kind))
    def done(s):return dict(v=np.array(s.v,float),uv=np.array(s.uv,float),t=np.array(s.t,float),c=np.array(s.c,np.int64))
def shade(tris,sun,cards=(),X0=-64.,Z0=-44.,W=4608,H=1350): # what the still things keep from the sun, on the ground y=0
    from PIL import Image,ImageDraw
    im=Image.new('1',(W,H));d=ImageDraw.Draw(im);sx,sz=sun[0]/sun[1],sun[2]/sun[1]
    for t in tris:
        t=t.reshape(-1,3)
        if t[:,1].max()<.12:continue
        y=np.maximum(t[:,1],0);p=[(float((a-b*sx-X0)*DOTS),float((c-b*sz-Z0)*FLATS)) for a,b,c in zip(t[:,0],y,t[:,2])];d.polygon(p,fill=1)
    return np.array(im)
