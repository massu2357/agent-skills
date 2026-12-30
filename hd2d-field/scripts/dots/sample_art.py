# Draws every picture that ships with the kit and the template, by count: only the 128 colours of rule.py, no smoothing, the same at every run.
#   uv run --no-project --with numpy --with scipy --with pillow python sample_art.py [--kit package/com.hd2dfield.kit/Art] [--template template/Art] [--sheet sheet.png] [--check]
# Without arguments it writes both folders of this skill. --check writes nothing and compares with the files that are there.
# They are plain samples to start with and to replace. A picture of your own keeps the name and the size, or change the code that uses it.
# The light comes from the upper left. One dot is one pixel of the file; the icons of the map are drawn at half size and doubled.
import argparse,math,pathlib,sys
from rule import *
import tiles
from PIL import Image,ImageDraw
R=NAME;tiles.W=T=128;LIGHT=np.array([-.5,-.68,.54]) # x to the right, y down, z towards us
class Pic:
    def __init__(s,w,h,ramp=None,level=0):s.w,s.h=w,h;s.r=np.full((h,w),255 if ramp is None else R[ramp],np.int64);s.l=np.full((h,w),level,np.int64);s.y,s.x=np.mgrid[:h,:w]
    def put(s,m,ramp,level):
        s.r[m]=R[ramp] if isinstance(ramp,str) else ramp[m];s.l[m]=level[m] if isinstance(level,np.ndarray) else level;return s
    def mask(s,pts,wide=None):
        im=Image.new('1',(s.w,s.h));d=ImageDraw.Draw(im);pts=[(round(x),round(y)) for x,y in pts]
        if wide is None:d.polygon(pts,fill=1)
        else:d.line(pts,fill=1,width=wide)
        return np.array(im)
    def poly(s,pts,ramp,level):return s.put(s.mask(pts),ramp,level)
    def line(s,pts,ramp,level,wide=1):return s.put(s.mask(pts,wide),ramp,level)
    def box(s,x0,y0,x1,y1,ramp,level,edge=1): # both ends included; lit above and left, dark below and right
        m=(s.x>=x0)&(s.x<=x1)&(s.y>=y0)&(s.y<=y1);s.put(m,ramp,level)
        if edge:s.put(m&((s.y==y0)|(s.x==x0)),ramp,min(7,level+edge));s.put(m&((s.y==y1)|(s.x==x1)),ramp,max(0,level-edge))
        return s
    def ball(s,cx,cy,rx,ry,ramp,level,deep=2.2,seed=None,only=None):
        u,v=(s.x-cx)/rx,(s.y-cy)/ry;q=u*u+v*v;m=q<=1
        if only is not None:m=m&only
        f=u*LIGHT[0]+v*LIGHT[1]+np.sqrt(np.clip(1-q,0,1))*LIGHT[2]
        if seed is not None:f=f+(noise(s.x/3.,s.y/3.,seed)-.5)*.5
        return s.put(m,ramp,np.clip(level+np.rint(f*deep-.5).astype(int),0,7))
    def leaves(s,blobs,ramp,level,seed,size=(3,5),many=1.,flat=1.,deep=2.6,bits=.06): # crowns and bushes: clusters, dark ones first, each lit by its place on the large blob
        L=[]
        for k,(cx,cy,rx,ry) in enumerate(blobs):
            D=Dice(seed*131+k*17)
            for i in range(int(many*rx*ry/3.2)):
                a,q=D.u(0,6.2832),math.sqrt(D.r());u,v=math.cos(a)*q,math.sin(a)*q;z=math.sqrt(max(0,1-u*u-v*v));f=u*LIGHT[0]+v*LIGHT[1]+z*LIGHT[2];L.append((f+D.u(-.18,.18)+cy*-.001,cx+u*rx,cy+v*ry,D.i(size[0],size[1]+1),D.i(0,3)))
        for f,x,y,r,k in sorted(L):
            dx,dy=s.x-round(x),(s.y-round(y))/flat;m=dx*dx+dy*dy<=r*r*.8;b=level+int(round(f*deep-.8))
            t=np.where(dx+1.5*dy<-r*.55,b+1,np.where(dx+dy<r*.55,b,b-1));s.put(m,ramp,np.clip(t,0,7))
        return s
    def outline(s,down=2,floor=0): # the side away from the light gets a darker rim of its own colour
        m=s.r!=255;p=np.pad(m,1);e=m&(~p[2:,1:-1]|~p[1:-1,2:]);s.l[e]=np.maximum(s.l[e]-down,floor);return s
    def rim(s,ramp='iron',level=0): # icons: a dark line around everything
        m=s.r!=255;p=np.pad(m,1);e=~m&(p[2:,1:-1]|p[:-2,1:-1]|p[1:-1,2:]|p[1:-1,:-2]);return s.put(e,ramp,level)
    def rgba(s,double=1):
        a=np.zeros((s.h,s.w,4),np.uint8);m=s.r!=255;a[m,:3]=PAL[s.r[m],np.clip(s.l[m],0,7)];a[m,3]=255;return a.repeat(double,0).repeat(double,1)
    def step(s,by):s.l=np.clip(s.l+by,0,7);return s
def full(ramp,level,by):return Pic(T,T,ramp,level).step(by)
def near(p,m): # dots beside the area m
    q=np.pad(m,1);return ~m&(q[2:,1:-1]|q[:-2,1:-1]|q[1:-1,2:]|q[1:-1,:-2])
def cells(w,h,nx,ny,seed,shift=.32,odd=0): # stones of any shape, repeating: number of the stone, distance to the joint, place inside
    y,x=np.mgrid[:h,:w];C=[]
    for j in range(ny):
        for i in range(nx):C.append(((i+.5+(j%2)*odd+(rnd(i,j,seed)-.5)*2*shift)*w/nx,(j+.5+(rnd(i,j,seed+1)-.5)*2*shift)*h/ny))
    C=np.array(C);dx=(x[...,None]-C[:,0]+w/2)%w-w/2;dy=(y[...,None]-C[:,1]+h/2)%h-h/2;d=np.hypot(dx,dy*nx/ny*h/w);o=np.argsort(d,2,kind='stable');a=np.take_along_axis(d,o[...,:2],2);k=o[...,0]
    return k,a[...,1]-a[...,0],np.take_along_axis(dx,k[...,None],2)[...,0],np.take_along_axis(dy,k[...,None],2)[...,0]
def paving(ramp,level,nx,ny,seed,joint=1.6,ramps=(),odd=0,shift=.32):
    k,g,dx,dy=cells(T,T,nx,ny,seed,shift,odd);tone=np.array([-1,0,0,0,1])[(h32(k,seed+5)%np.uint32(5)).astype(int)];p=Pic(T,T,ramp,level);rr=np.array([R[r] for r in (ramps or (ramp,))])[(h32(k,seed+6)%np.uint32(len(ramps) or 1)).astype(int)];p.r=rr
    n=tiles.patches(T,9,9,seed+7,[(.68,-1)],5);l=level+tone+n;rim=g<joint+1.7;l=np.where(rim&(dx+dy<0),level+tone+1,np.where(rim&(dx+dy>0),level+tone-1,l));p.l=np.clip(np.where(g<joint,max(level-3,0),l),0,7);return p
def tufts(p,seed,count,ramp,levels,long=(3,6),where=None): # blades over a tile, going round at its edges
    for i in range(count):
        x,y=int(h32(i,seed)%np.uint32(p.w)),int(h32(i,seed,1)%np.uint32(p.h))
        if where is not None and not where[y,x]:continue
        for b in range(-2,3):
            L=long[0]+int(h32(i,b,seed,2)%np.uint32(long[1]-long[0]+1))-abs(b)
            for k in range(max(1,L)):xx=(x+b+(b>0)*(k>2)-(b<0)*(k>2))%p.w;yy=(y-k)%p.h;p.r[yy,xx]=R[ramp];p.l[yy,xx]=levels[min(len(levels)-1,k*len(levels)//max(1,L))]
    return p
def pebbles(p,seed,count,ramp,level):
    for i in range(count):
        x,y,w=int(h32(i,seed)%np.uint32(p.w)),int(h32(i,seed,1)%np.uint32(p.h)),3+int(h32(i,seed,2)%np.uint32(4));h=2+(w>4)
        for b in range(h):
            for a in range((b==0),w-(b==0)):p.r[(y+b)%p.h,(x+a)%p.w]=R[ramp];p.l[(y+b)%p.h,(x+a)%p.w]=level+(1 if b==0 else 0)-(1 if a==w-1 else 0)
        for a in range(1,w+1):p.l[(y+h)%p.h,(x+a)%p.w]=max(0,p.l[(y+h)%p.h,(x+a)%p.w]-2)
    return p
def stains(p,seed,cut,ramp,down=0,cx=5): # moss and lichen take over in patches, keeping the light and dark
    n=tiles.wrap_noise(p.w,p.h,cx,cx,seed)*.65+tiles.wrap_noise(p.w,p.h,cx*4,cx*4,seed+1)*.35;m=clean((n>cut).astype(int),6)>0;p.r[m]=R[ramp];p.l[m]=np.clip(p.l[m]-down,0,7);return p
# ---- tiles, 128 x 128 and repeating
def cliff(ramp,level,seed,other=None): # broken rock: large faces that lean one way or another, small chips on them, cracks only in the shade
    k,g,dx,dy=cells(T,T,5,4,seed,.45,.5);K,G,ex,ey=cells(T,T,13,11,seed+20,.45,.5);t=np.array([-1,0,0,1,1])[(h32(k,seed+5)%np.uint32(5)).astype(int)];c=np.array([-1,0,0,0,0,1])[(h32(K,seed+6)%np.uint32(6)).astype(int)]
    f=np.where(dx*.8+dy*1.1<-5,1,np.where(dx*.7+dy>9,-1,0));l=level+t+c+f-1;l=np.where((g<1.3)&(dx+dy>0),l-1,np.where((g<1.5)&(dx+dy<0)&(ex<2),l+1,l));l=np.where((G<.8)&(c<0),l-1,l)
    p=full(ramp,0,np.clip(l,1,7));p.l=clean(p.l,3);return stains(p,seed+9,.60,other) if other else p
def soil(ramp,level,seed,stones=0,stone='stone'):
    p=full(ramp,level,tiles.patches(T,5,5,seed,[(.60,-1),(.72,-2)],7));p.step(np.where((p.l==level)&(tiles.patches(T,8,16,seed+5,[(.70,1)],3)>0),1,0));return pebbles(p,seed+9,stones,stone,level) if stones else p
def lawn(ramp,level,seed,count=420,bare=None):
    p=full(ramp,level,tiles.patches(T,5,5,seed,[(.58,-1)],8));w=None
    if bare:n=tiles.wrap_noise(T,T,3,3,seed+3)*.7+tiles.wrap_noise(T,T,12,12,seed+4)*.3;m=clean((n>.52).astype(int),12)>0;q=soil(*bare,seed+6);p.put(m,q.r,q.l);p.l[near(p,m)]=level-2;w=~m
    return tufts(p,seed+7,count,ramp,(level-1,level,level+1,level+1),where=w)
def roof():
    p=Pic(T,T,'orange',3);u,v=p.x%16,p.y%16;tone=np.array([-1,0,0,0,1])[(h32(p.x//16,p.y//16,81)%np.uint32(5)).astype(int)]
    l=np.array([1,2,4,5,5,5,4,4,3,3,2,2,1,1,0,0])[u]+tone;l=np.where(v>13,l-2,np.where(v==13,l+1,l));l=np.where((v==0)&(u<13),l-1,l);p.l=np.clip(l,0,6);return p
def clouds(): # brightness of the sky that water mirrors
    y,x=np.mgrid[:256,:256];n=sum(noise(x*c/256,y*c*1.5/256,90+c,(c,int(c*1.5)))*w for c,w in((2,.5),(4,.27),(8,.15),(16,.08)));p=Pic(256,256,'slate',3);p.l=clean(np.digitize(n,[.38,.45,.51,.56,.62]),9)+2;return p
def beam(w,h,f): # white, only the alpha changes, in 8 steps
    y,x=np.mgrid[:h,:w];a=np.full((h,w,4),255,np.uint8);a[...,3]=np.rint(np.clip(f((x+.5)/w*2-1,(y+.5)/h*2-1),0,1)*8)/8*255;return a
# ---- things
def tree(w,h,trunk,crown,ramp,level,seed,bark='timber',size=(3,5),wide=9,branches=()):
    p=Pic(w,h);cx=w//2;m=np.zeros((h,w),bool)
    for y in range(trunk,h):
        t=(y-trunk)/(h-trunk);half=wide/2*(1+.25*(1-t)*0+max(0,t-.8)*3);c=cx+1.5*math.sin(t*3.1);m[y,max(0,round(c-half)):min(w,round(c+half)+1)]=1
    p.leaves([(a,b+3,c*.94,d*.94) for a,b,c,d in crown],ramp,level-2,seed+1,size)
    for a,b,wd in branches:m|=p.mask([(cx,trunk+10),a,b],wd)
    e=p.x-cx;st=noise(p.x/1.3,p.y/9.,seed+4);p.put(m,bark,np.clip(np.where(e<-wide*.22,5,np.where(e<wide*.2,4,2))+np.where(st>.66,1,np.where(st<.3,-1,0)),1,6));return p.leaves(crown,ramp,level,seed,size,many=.8).outline(1)
def beech():return tree(103,160,78,[(51,24,24,22),(30,42,26,20),(73,42,26,20),(51,48,34,24),(24,58,20,14),(80,60,19,14),(52,68,24,12)],'leaf',4,301,wide=8,branches=[((38,72),(28,60),3),((64,74),(76,60),3)])
def plane():return tree(162,160,88,[(80,24,32,22),(44,40,34,24),(118,40,34,24),(80,50,46,28),(28,68,25,19),(133,70,25,19),(58,76,28,16),(104,76,28,16)],'grass',4,302,bark='plaster',size=(3,6),wide=15,branches=[((60,92),(36,74),6),((104,92),(126,74),6)]).fix('plaster','earth')
def fix(s,a,b):s.r[s.r==R[a]]=R[b];return s
Pic.fix=fix
def cypress():
    p=Pic(36,160);p.box(15,146,20,159,'timber',3);p.leaves([(18,16,5,14),(18,36,9,20),(18,62,12,26),(18,92,14,30),(18,120,14,28),(18,136,11,14)],'leaf',3,303,(2,4),1.5,1.7);return p.outline(1)
def bush():
    p=Pic(50,32);p.leaves([(13,21,12,9),(37,21,12,9),(25,14,15,12),(25,23,20,8)],'grass',4,304,(2,4),1.7);p.r[31]=255;return p.outline(2)
def boulder(w=64,h=47,ramp='stone',level=4,seed=305,moss='grass',base=None):
    p=Pic(w,h);D=Dice(seed);top=[(.02,.98),(.0,.70),(.09,.44),(.24,.17),(.45,.02),(.66,.06),(.83,.28),(.96,.60),(1.,.98)];m=p.mask([(a*(w-1),b*(h-1)) for a,b in top])
    k,g,dx,dy=cells(w,h,3,2,seed,.4,.5);f=[(D.u(-.5,.5),D.u(-.4,.4)) for i in range(6)];u=(p.x/w-.5)*1.5+np.array([q[0] for q in f])[k]*.8;v=(p.y/h-.45)*1.3+np.array([q[1] for q in f])[k]*.8
    q=u*LIGHT[0]+v*LIGHT[1]+np.sqrt(np.clip(1-u*u-v*v,0,1))*LIGHT[2];l=level+np.rint(q*3.4-1.1).astype(int);l=np.where((g<.9)&(dx+dy<0),l+1,l)-(clean((noise(p.x/3.,p.y/2.,seed+3)>.72).astype(int),3)>0);p.put(m,ramp,np.clip(l,1,7))
    if moss:q=m&(noise(p.x/6.,p.y/4.,seed+8)>.56)&(p.y<h*.42)&(noise(p.x/2.,p.y/2.,seed+9)>.3);p.put(q,moss,np.clip(l-1,1,6))
    return p.outline(2)
def stones():
    p=Pic(50,12)
    for x,w,h,sd in((0,13,7,1),(37,13,6,2),(8,17,10,3),(23,19,12,4)):q=boulder(w,h,seed=310+sd,moss=None);m=np.zeros((12,50),bool);m[12-h:,x:x+w]=q.r!=255;p.r[12-h:,x:x+w][q.r!=255]=q.r[q.r!=255];p.l[12-h:,x:x+w][q.r!=255]=q.l[q.r!=255]
    return p
def plant(w,h,seed,ramp,levels,blades,flower=None,heads=(),lean=0,x0=0,p=None,spread=.5,big=0): # blades from one foot; flowers on the tips
    p=p or Pic(w,h);D=Dice(seed);c=x0+w/2;tips=[]
    for i in range(blades):
        a=D.u(-1,1);H=h*D.u(.5,1)*(1-.35*abs(a))*(.62 if flower else .95);f=c+a*w*.22;q=a*w*spread*.55+lean;n=int(H)
        for k in range(n):
            t=k/max(1,n);x=int(f+q*t*t);y=p.h-1-k
            if x0<=x<x0+w and y>=0:p.r[y,x]=R[ramp];p.l[y,x]=levels[min(len(levels)-1,int(t*len(levels)))]
        tips.append((int(f+q),p.h-n-1))
    return p,tips
def flowers():
    p,_=plant(39,14,321,'grass',(2,3,4,5),46,spread=.9);D=Dice(322)
    for i,c in enumerate(('red','straw','violet','straw','red','violet','straw','red')):x=3+i*4+D.i(0,3);y=D.i(1,6);p.line([(x,y),(x,9)],'grass',4);p.put((abs(p.x-x)+abs(p.y-y)<=1),c,5);p.put((p.x==x)&(p.y==y),'lamp',6)
    return p
def tuft():p,_=plant(15,16,323,'grass',(2,3,4,5,6),17,spread=.9);return p
def meadow_tuft():p,_=plant(56,30,324,'gold',(2,3,4,5,6),120,lean=9,spread=.75);p.leaves([(26,26,20,4)],'gold',3,325,(1,2),1.6);return p
def bloom():
    p=Pic(64,26);_,t=plant(30,26,331,'teal',(2,3,4,5),30,flower=1,p=p,spread=.8);D=Dice(332)
    for x,y in((6,12),(14,4),(22,8),(11,15),(19,17),(26,14)):
        p.line([(x,y),(15,25)],'teal',3);p.ball(x,y,3.6,3.2,'blue',5);p.put(abs(p.x-x)+abs(p.y-y)<=1,'lamp',6)
    p.leaves([(49,22,14,4)],'teal',3,333,(1,2),1.6)
    for i in range(9):x=37+i*3;y=17+D.i(0,6);p.put((abs(p.x-x)+abs(p.y-y)<=1),'blue',6 if i%2 else 5);p.put((p.x==x)&(p.y==y),'plaster',7)
    return p
def lily(): # three plants with drooping star flowers, in the cells the shader reads
    p=Pic(128,64)
    for x0,w,h,heads in((0,32,36,((9,10),(21,6),(26,15))),(36,32,36,((8,15),(18,9),(25,18))),(72,48,54,((10,18),(24,7),(38,13),(17,29)))):
        plant(w,int(h*.62),340+x0,'teal',(2,3,4),16,x0=x0,p=p,spread=.9)
        for hx,hy in heads:
            X,Y=x0+hx,64-h+hy;p.line([(x0+w/2,63),(x0+w/2+(hx-w/2)*.5,Y+(64-Y)*.4),(X,Y)],'teal',4)
            for a,b in((-6,-1),(-5,3),(-3,-4),(0,-5),(3,-4),(5,3),(6,-1),(-2,4),(2,4)):p.line([(X,Y),(X+a*.6,Y+b*.6-1),(X+a,Y+b)],'violet',7 if b<1 else 6)
            p.put(abs(p.x-X)+abs(p.y-Y)<=1,'red',5)
    return p
def reed():
    p=Pic(96,68)
    for x0,H,sd in((0,56,351),(48,68,352)):
        q,_=plant(46,H,sd,'teal',(1,2,3,4,5),30,x0=x0,p=p,spread=.95);D=Dice(sd+9)
        for i in range(5):
            a=-1+i*.5+D.u(-.1,.1);n=int(H*(1-.22*abs(a)))-3;X=x0+22
            for k in range(n):
                t=k/n;x=int(X+a*17*t**2);y=67-k;p.put((p.x==x)&(p.y==y),'teal',4)
                if t>.62:w=2.6*math.sin((t-.62)/.38*3.1416)+.6;p.put((abs(p.x-x-.5)<=w)&(p.y==y),'plaster',np.where(p.x<=x,6,4))
    return p
def crystal(): # two groups
    p=Pic(128,64)
    def shard(x,y,w,h,lean):
        a=[(x-w/2,y),(x-w/2+lean*.8,y-h*.72),(x+lean,y-h),(x+w/2+lean*.8,y-h*.66),(x+w/2,y)];p.poly(a,'red',3);p.poly([a[0],a[1],a[2],(x+lean*.9-w*.05,y-h*.6),(x-w*.05,y)],'red',4);p.line([a[1],a[2]],'red',6);p.line([a[2],(x+lean*.9-w*.05,y-h*.6),(x-w*.05,y)],'red',5);p.poly([a[3],a[4],(x+w*.25,y),(x+w*.3+lean*.8,y-h*.6)],'red',2)
    for q in((14,63,12,36,-7),(44,63,12,32,8),(28,63,16,54,1),(20,63,9,24,-3),(37,63,10,26,3),(82,63,9,16,-5),(104,63,9,15,6),(93,63,12,25,1),(110,63,6,9,3)):shard(*q)
    return p.outline(1)
def barrel():
    p=Pic(26,34)
    for y in range(34):
        half=9.4+3.1*math.sin(3.1416*(y+1)/35);m=(abs(p.x-12.5)<=half)&(p.y==y);u=(p.x-12.5)/half;l=np.where(u<-.75,3,np.where(u<-.2,5,np.where(u<.35,4,np.where(u<.75,3,2))));l=np.where(np.floor((u+1)*3.5+.05)!=np.floor((u-1/half+1)*3.5+.05),l-1,l);p.put(m,'timber',l)
        if y in(6,7,8,25,26,27):p.put(m,'iron',np.where(u<-.6,4,np.where(u<.1,6,np.where(u<.6,4,3)))-(y in(8,27)))
    p.put((p.y<2)&(p.r!=255),'timber',6);return p.outline(1)
def crate():
    p=Pic(29,30);p.box(0,0,28,29,'timber',3)
    for x in range(4,25,5):p.put((p.x==x)&(p.y>3)&(p.y<26),'timber',2)
    p.line([(4,25),(24,4)],'timber',2,5);p.line([(4,25),(24,4)],'timber',5,3);p.line([(4,25),(24,4)],'timber',4,1)
    for b in((0,0,28,4),(0,25,28,29),(0,0,4,29),(24,0,28,29)):p.box(*b,'timber',4)
    for x in(2,26):
        for y in(2,27):p.put((p.x==x)&(p.y==y),'iron',6)
    return p
def door():
    p=Pic(32,67);p.box(2,0,29,62,'teal',2);p.box(5,3,26,62,'teal',4)
    for b in((8,6,23,22),(8,28,14,42),(17,28,23,42),(8,47,23,58)):p.box(*b,'teal',3,-1)
    p.box(10,8,21,20,'blue',2,0);p.poly([(10,14),(15,8),(18,8),(10,17)],'blue',5);p.put(((p.x==15)|(p.y==14))&(p.x>8)&(p.x<23)&(p.y>6)&(p.y<22),'teal',5);p.box(24,32,25,37,'gold',5);p.box(0,62,31,66,'stone',5);return p
WINDOW=((19,5,25,16),(29,5,35,16),(19,19,25,30),(29,19,35,30))
def window():
    p=Pic(54,38)
    for x in(0,39):
        p.box(x,2,x+14,32,'grass',3)
        for y in range(5,30,3):p.box(x+2,y,x+12,y+1,'grass',4,0);p.put((p.y==y)&(p.x>=x+2)&(p.x<=x+12),'grass',5)
    p.box(15,0,38,34,'plaster',5);p.box(17,3,36,32,'timber',4)
    for a,b,c,d in WINDOW:p.box(a,b,c,d,'blue',2,0);p.poly([(a,b+5),(a+5,b),(a+2,b),(a,b+2)],'blue',5)
    p.box(12,33,41,37,'stone',6);return p
def window_lit():
    p=Pic(54,38)
    for a,b,c,d in WINDOW:m=(p.x>=a)&(p.x<=c)&(p.y>=b)&(p.y<=d);p.put(m,'lamp',np.clip(3+(p.y-3)//9,3,5));p.poly([(a,b+4),(a+4,b),(a+2,b),(a,b+2)],'lamp',6)
    return p
def lamp():
    p=Pic(17,96);p.box(7,22,9,89,'iron',4);p.box(5,86,11,90,'iron',4);p.box(3,91,13,95,'stone',5);p.box(5,26,11,27,'iron',5)
    p.poly([(3,9),(13,9),(11,21),(5,21)],'iron',3);p.poly([(5,11),(11,11),(10,19),(6,19)],'lamp',5);p.put((p.x==8)&(p.y>10)&(p.y<20),'iron',4);p.poly([(1,9),(8,2),(15,9)],'iron',4);p.line([(1,9),(8,2)],'iron',6);p.box(7,0,9,3,'iron',5);p.box(4,20,12,22,'iron',4);return p
def lamp_lit():p=Pic(17,96);q=lamp();return p.put(q.r==R['lamp'],'lamp',np.where(p.y<14,6,5))
def hero(): # a plain traveller in a blue coat, 29 x 52 in the middle of the file
    p=Pic(64,59);c=31.5
    for x,l in((25,3),(33,2)):p.box(x,44,x+5,54,'timber',l);p.box(x-1,53,x+6,58,'timber',l-1,1)               # legs, boots
    p.poly([(21,29),(42,29),(45,49),(18,49)],'slate',3);p.poly([(21,29),(28,29),(24,49),(18,49)],'slate',4);p.poly([(37,29),(42,29),(45,49),(40,49)],'slate',2) # cape
    p.poly([(24,28),(39,28),(40,47),(23,47)],'blue',3);p.poly([(24,28),(29,28),(28,47),(23,47)],'blue',4);p.line([(31,31),(31,47)],'blue',2);p.box(23,39,40,41,'timber',5);p.box(30,39,33,41,'gold',6) # coat, belt
    for x,l in((19,4),(40,3)):p.box(x,29,x+4,39,'blue',l);p.box(x,40,x+4,43,'earth',5)                       # arms, hands
    p.poly([(21,27),(42,27),(39,31),(24,31)],'orange',4);p.line([(21,27),(39,27)],'orange',6);p.poly([(38,29),(41,30),(42,39),(39,38)],'orange',3) # scarf
    p.ball(c,18.5,10.6,9.6,'earth',5,1.6);p.put((p.y>16)&(p.y<26)&(abs(p.x-c)<8),'earth',6);p.put((p.y==25)&(abs(p.x-c)<7),'earth',5)              # face
    p.ball(c,14,12.6,9.6,'timber',4,3.,only=(p.y<15)|(abs(p.x-c)>8.6)&(p.y<23));D=Dice(361)
    for i in range(9):x=20+i*2.9;p.poly([(x-2,12),(x+3,12),(x+D.u(-1,1.5),17+D.i(0,3))],'timber',4 if i<5 else 3)
    for i in range(6):x=22+i*3.6;p.poly([(x-3,10),(x+3,9),(x-1+i*.5,3+abs(i-2.5))],'timber',5 if i<4 else 4)
    for x in(26,36):p.box(x,19,x+1,22,'iron',1,0);p.put((p.x==x)&(p.y==19),'plaster',7)
    return p.outline(2)
def shade_blob():a=np.zeros((8,16,4),np.uint8);y,x=np.mgrid[:8,:16];a[(((x-7.5)/8)**2+((y-3.5)/4)**2)<=1]=(0,0,0,255);return a
def petal():p=Pic(8,8);p.poly([(0,5),(2,2),(6,0),(7,1),(6,4),(3,7),(1,7)],'violet',7);p.line([(2,5),(6,1)],'violet',6);return p
# ---- cloth for the camp: two rugs, a quilt, a panel (quarters, from the upper left). Only shapes made of lines, diamonds and stars
def fabric():
    p=Pic(256,256)
    def quarter(ox,oy,f):
        x,y=p.x-ox,p.y-oy;m=(x>=0)&(x<128)&(y>=0)&(y<128);a,b=np.minimum(x,127-x),np.minimum(y,127-y);f(m,x,y,np.minimum(a,b),a,b)
    dia=lambda x,y,n:abs(x%n-n//2)+abs(y%n-n//2)
    def rug(m,x,y,e,a,b):
        p.put(m,'blue',2);p.put(m&(e<14),'plaster',5);p.put(m&(e>=3)&(e<11)&(dia(np.where(a<b,y,x),e*0+4,8)<3),'blue',2);p.put(m&(e>=14)&(e<16),'gold',4)
        for r,c,l in((38,'gold',5),(34,'blue',3),(25,'red',3),(18,'gold',5),(15,'blue',2)):p.put(m&(abs(x-63.5)+abs(y-63.5)<r),c,l)
        s=np.minimum(abs(x-63.5),abs(y-63.5));p.put(m&(s<2)&(np.maximum(abs(x-63.5),abs(y-63.5))<13),'plaster',6);p.put(m&(abs(x-63.5)<34)&(abs(y-63.5)<34)&(abs(x-63.5)+abs(y-63.5)>50),'gold',4)
    def bands(m,x,y,e,a,b):
        p.put(m,'red',2);k=y//16;p.put(m&(k%2==1),'red',3);p.put(m&(y%16<1),'gold',5);d=dia(x,y,16);p.put(m&(k%2==0)&(d<6),'gold',5);p.put(m&(k%2==0)&(d<4),'red',1);p.put(m&(k%2==1)&(abs((x%8)-4)==abs(y%16-8)%4),'plaster',5);p.put(m&(e<5),'violet',1);p.put(m&(e==5),'gold',5)
    def quilt(m,x,y,e,a,b):
        k=(h32(x//26,y//26,371)%np.uint32(5)).astype(int)
        for i,(c,l) in enumerate((('violet',2),('red',3),('gold',4),('plaster',5),('blue',3))):p.put(m&(k==i),c,l)
        d=dia(x,y,26);q=(h32(x//26,y//26,372)%np.uint32(3)).astype(int);o=p.r==R['plaster'];p.put(m&(q==0)&(d<8),'gold',5);p.put(m&(q==0)&(d<8)&(k==2),'red',2);p.put(m&(q==1)&(x%6<2),'plaster',6);p.put(m&(q==1)&(x%6<2)&(k==3),'violet',3);edge=(x%26==0)|(y%26==0);p.put(m&edge&((x+y)%4<2),'plaster',6);p.put(m&edge&((x+y)%4>1),'timber',2)
    def panel(m,x,y,e,a,b):
        p.put(m,'straw',6);p.put(m&((x%4==0)|(y%4==0)),'straw',5);u,v=x-63.5,y-60.5;r=np.hypot(u,v);g=np.degrees(np.arctan2(u,-v))%45;star=np.minimum(g,45-g)
        p.put(m&(r<42)&(r>39),'gold',3);p.put(m&(r<36-star*1.15),'gold',4);p.put(m&(r<36-star*1.15)&(np.degrees(np.arctan2(u,-v))%45<22.5),'gold',3);p.put(m&(r<9),'straw',6);p.put(m&(r<6),'gold',4);p.put(m&(b<8)&(dia(x,b,16)<5),'gold',4)
    quarter(0,0,rug);quarter(128,0,bands);quarter(0,128,quilt);quarter(128,128,panel);return p
def linen():p=full('plaster',5,0);w=np.where((p.x+p.y*1)%2==0,0,0);n=tiles.wrap_noise(T,T,3,64,381);k=tiles.wrap_noise(T,T,64,3,382);p.l=5+np.where(n>.72,1,0)-np.where(k>.74,1,0)+w;p.fix('plaster','stone');p.l=np.clip(p.l,4,7);return p
# ---- the map: icons at 64 x 64, doubled; the ring at 256 x 256, doubled
def icon(f):p=Pic(64,64);f(p);return p.rim().rgba(2)
def i_arch(p):
    for a in range(0,181,15):t=math.radians(a);p.ball(32-math.cos(t)*19,30-math.sin(t)*19,5.6,5.6,'stone',5)
    for x in(13,51):
        for y in(34,42,50):p.box(x-6,y,x+5,y+7,'stone',4+(x<30))
    p.put((np.hypot(p.x-32,p.y-30)<14)|(abs(p.x-32)<14)&(p.y>=30)&(p.y<58),'iron',1);p.put((np.hypot(p.x-32,p.y-30)<10)&(p.y<30)|(abs(p.x-32)<10)&(p.y>=30)&(p.y<58),'iron',0);p.leaves([(8,54,7,5),(56,54,7,5),(12,14,5,4)],'grass',4,401,(2,3),2)
def i_camp(p):
    p.poly([(30,8),(4,50),(56,50)],'straw',3);p.poly([(30,8),(4,50),(20,50)],'straw',5);p.poly([(30,8),(20,50),(42,50)],'timber',1);p.line([(30,8),(20,50)],'straw',6);p.line([(30,8),(42,50)],'straw',2);p.line([(30,8),(27,4)],'timber',4,2);p.line([(30,8),(33,4)],'timber',4,2)
    p.line([(22,56),(42,51)],'timber',4,4);p.line([(22,51),(42,56)],'timber',3,4);p.poly([(25,52),(26,42),(31,33),(35,41),(39,52)],'orange',4);p.poly([(28,52),(31,40),(36,52)],'lamp',5)
def i_crystal(p):
    q=crystal();s=q.r[8:64,0:58];l=q.l[8:64,0:58];m=np.zeros((64,64),bool);m[4:60,3:61]=s!=255;p.r[4:60,3:61][s!=255]=s[s!=255];p.l[4:60,3:61][s!=255]=l[s!=255]
    for x,y,r in((10,57,7),(24,59,8),(40,59,8),(54,57,7)):p.ball(x,y,r,5,'iron',4)
def i_beast(p): # a horned head from the front
    for s in(-1,1):
        X=lambda x:32+s*x;p.poly([(X(8),20),(X(16),18),(X(26),4),(X(28),12),(X(21),26),(X(12),28)],'iron',5 if s<0 else 4);p.poly([(X(12),30),(X(27),30),(X(16),40)],'slate',3 if s<0 else 2);p.poly([(X(0),14),(X(13),20),(X(16),34),(X(8),50),(X(5),60),(X(0),62)],'slate',4 if s<0 else 3);p.poly([(X(4),32),(X(13),28),(X(10),36)],'red',5);p.line([(X(4),29),(X(14),25)],'slate',6 if s<0 else 5,2);p.put((p.x==X(3))&(p.y>50)&(p.y<54),'iron',0)
    p.line([(32,14),(32,48)],'slate',5,2)
def i_hero(p):p.poly([(32,2),(8,58),(32,46)],'gold',6);p.poly([(32,2),(56,58),(32,46)],'gold',4);p.line([(32,4),(32,46)],'gold',7);p.line([(8,58),(32,46)],'gold',3,2);p.line([(56,58),(32,46)],'gold',2,2)
def i_nest(p):
    D=Dice(411);p.put(((p.x-32)/27.)**2+((p.y-38)/11.)**2<=1,'timber',1);p.ball(24,30,8,11,'red',4);p.ball(39,31,8,11,'red',4)
    for i in range(46):a=D.u(-.35,3.5);x,y=32+math.cos(a)*24,40+math.sin(a)*9;b=D.u(-.5,.5);p.line([(x-9*math.cos(b),y-7*math.sin(b)-2*(abs(x-32)>16)),(x+9*math.cos(b),y+7*math.sin(b)-2*(abs(x-32)>16))],'straw' if i%3 else 'timber',2+D.i(0,4),2)
def i_tomb(p):
    p.box(30,2,34,16,'stone',6);p.box(26,6,38,9,'stone',6);p.poly([(8,30),(32,14),(56,30)],'stone',5);p.line([(8,30),(32,14)],'stone',7);p.box(12,30,51,54,'stone',4);p.box(12,30,17,54,'stone',5);p.box(46,30,51,54,'stone',3);p.box(8,53,55,58,'stone',5)
    p.put((np.hypot(p.x-32,p.y-40)<8)|(abs(p.x-32)<8)&(p.y>=40)&(p.y<54),'iron',0);p.put((p.x%4==0)&(abs(p.x-32)<8)&(p.y>=34)&(p.y<54),'iron',5)
def i_tree(p):
    def limb(x,y,a,n,w,D):
        X,Y=x+math.sin(a)*n,y-math.cos(a)*n;p.line([(x,y),(X,Y)],'timber',5 if a<0 else 4,w)
        if n>6:
            for s in(-1,1):limb(X,Y,a+s*D.u(.35,.75),n*D.u(.62,.78),max(1,w-2),D)
    p.poly([(26,34),(36,34),(37,50),(44,60),(20,60),(27,50)],'timber',4);limb(28,40,-.55,15,6,Dice(425));limb(34,40,.5,15,6,Dice(427));limb(31,36,.03,14,5,Dice(431));p.line([(29,36),(28,56)],'timber',6)
def ring():
    p=Pic(256,256);u,v=p.x-127.5,p.y-127.5;r=np.hypot(u,v);a=np.degrees(np.arctan2(u,-v))%360;f=(u*LIGHT[0]+v*LIGHT[1])/np.maximum(r,1);out=np.rint(f*1.6).astype(int)
    p.put((r<117)&(r>100),'iron',2);p.put((r<118)&(r>=114),'stone',np.clip(4+out,1,7));p.put((r<=103)&(r>=99),'stone',np.clip(4-out,1,7));k=a%7.5;p.put((r<112)&(r>105)&(abs(k-3.75)*1.9+abs(r-108.5)<3.6),'stone',np.clip(3+out,2,6))
    for i in range(4):
        cx,cy=127.5+math.sin(i*math.pi/2)*109,127.5-math.cos(i*math.pi/2)*109;d=abs(p.x-cx)+abs(p.y-cy);q=np.minimum(abs(p.x-cx),abs(p.y-cy))*3+np.maximum(abs(p.x-cx),abs(p.y-cy));p.put(q<18,'stone',np.where((p.x-cx)+(p.y-cy)<0,6,3));p.put(d<7,'iron',1);p.put(d<6,'red',np.where((p.x-cx)+(p.y-cy)<0,5,3))
    for i in range(4):
        t=math.pi/4+i*math.pi/2;cx,cy=127.5+math.sin(t)*109,127.5-math.cos(t)*109;p.ball(cx,cy,9,9,'stone',4);p.ball(cx,cy,5,5,'iron',4)
    return p.rim().rgba(2)
KIT={'Nature/Basalt':lambda:stains(full('iron',3,tiles.masonry(T,(12,20),(14,34),501)),502,.66,'slate',1),
'Nature/Beech':beech,'Nature/DetailMoss':lambda:lawn('grass',3,503,520),'Nature/DetailTrail':lambda:pebbles(soil('earth',5,504),505,60,'earth',5),
'Nature/Moss':lambda:stains(lawn('grass',4,506,300),507,.62,'straw',0),
'Nature/QuarryLichen':lambda:stains(full('slate',2,tiles.rock(T,0,508)),509,.70,'leaf',0),'Nature/Trail':lambda:soil('earth',6,510),
'Sprites/HD2D_Barrel':barrel,'Sprites/HD2D_Boulder':boulder,'Sprites/HD2D_Bush':bush,'Sprites/HD2D_Crate':crate,'Sprites/HD2D_Cypress':cypress,'Sprites/HD2D_DoorBlue':door,'Sprites/HD2D_Flowers':flowers,'Sprites/HD2D_Hero':hero,'Sprites/HD2D_Lamp':lamp,'Sprites/HD2D_Pebbles':stones,'Sprites/HD2D_Plane':plane,'Sprites/HD2D_ShadowBlob':shade_blob,'Sprites/HD2D_Tuft':tuft,'Sprites/HD2D_WinShutter':window,
'Textures/HD2D_CloudSky':clouds,'Textures/HD2D_LampLit':lamp_lit,'Textures/HD2D_Planks':lambda:full('timber',4,tiles.planks(T,8,511,1)),
'Textures/HD2D_RockCliff':lambda:cliff('stone',4,512,'earth'),'Textures/HD2D_Roof':roof,
'Textures/HD2D_Shaft':lambda:beam(16,128,lambda x,y:(1-x*x)**2*(1-y*y)),'Textures/HD2D_SoftDot':lambda:beam(16,16,lambda x,y:np.clip(1-np.hypot(x,y),0,1)),
'Textures/HD2D_TileGrass':lambda:lawn('grass',4,513,380,('earth',5)),'Textures/HD2D_TileHarbor':lambda:paving('stone',4,6,7,514,1.8,('stone','stone','stone','earth')),
'Textures/HD2D_TileStreet':lambda:paving('stone',5,12,14,515,1.5,('stone','stone','earth'),.5,.16),'Textures/HD2D_WallPlaster':lambda:full('plaster',6,tiles.patches(T,7,7,516,[(.66,-1),(.80,-2)],8)),
'Textures/HD2D_WallStone':lambda:stains(full('stone',4,tiles.masonry(T,(10,15),(14,34),517)),518,.74,'leaf',1),'Textures/HD2D_WinShutterLit':window_lit}
FIELD={'Ashlar':lambda:full('slate',3,tiles.masonry(T,(16,16),(22,38),601)),'Bark':lambda:Pic(64,64).put(np.ones((64,64),bool),'timber',np.clip(3+np.where((v:=tiles.wrap_noise(64,64,11,4,602)*.75+tiles.wrap_noise(64,64,22,9,603)*.25)>.6,1,np.where(v<.42,-1,0))-(v<.3),1,6)),
'Bloom':bloom,'Crystal':crystal,'Fabric':fabric,'Flags':lambda:full('slate',3,tiles.masonry(T,(24,28),(30,46),604)),'Lily':lily,'Petal':petal,'Reed':reed,'Tuft':meadow_tuft,
'Rock':lambda:cliff('stone',4,605,'earth'),'Salt':lambda:full('plaster',7,tiles.patches(T,6,6,606,[(.60,-1)],8)),'Soil':lambda:soil('straw',4,607,26,'straw'),'Turf':lambda:lawn('straw',4,608,460),'Weave':linen,
**{'Map/'+n:(lambda f=f:icon(f)) for n,f in dict(Arch=i_arch,Camp=i_camp,Crystal=i_crystal,Dragon=i_beast,Hero=i_hero,Nest=i_nest,Tomb=i_tomb,Tree=i_tree).items()},'Map/Frame':ring}
def main():
    here=pathlib.Path(HERE).parents[1];p=argparse.ArgumentParser();p.add_argument('--kit',default=here/'package/com.hd2dfield.kit/Art');p.add_argument('--template',default=here/'template/Art');p.add_argument('--sheet');p.add_argument('--check',action='store_true');o=p.parse_args();bad=0;done=[]
    for root,names in((o.kit,KIT),(o.template,FIELD)):
        for n,f in names.items():
            a=f();a=a.rgba() if isinstance(a,Pic) else a;q=pathlib.Path(root)/(n+'.png');done.append((n,a))
            if o.check:
                same=q.is_file() and np.array_equal(np.array(Image.open(q).convert('RGBA')),a);bad+=not same
                if not same:print('DIFFERS',q)
            else:q.parent.mkdir(parents=True,exist_ok=True);Image.fromarray(a).save(q)
    if o.sheet:
        S=Image.new('RGB',(8*170,(len(done)+7)//8*184),(70,90,110));d=ImageDraw.Draw(S)
        for i,(n,a) in enumerate(done):k=max(1,170//max(a.shape[:2]));m=Image.fromarray(a);m=m.resize((m.width*k,m.height*k),0) if max(m.size)<=170 else m.resize((170,170),0);x,y=i%8*170,i//8*184;S.paste(m,(x,y+12),m);d.text((x+2,y),n.split('/')[-1],fill=(255,255,255))
        S.save(o.sheet)
    print(f'{len(done)} pictures,',f'{bad} differ' if o.check else 'written');sys.exit(bool(bad))
if __name__=='__main__':main()
