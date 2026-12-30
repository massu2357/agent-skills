# The numbers of the pixel art, for every field. All else reads them from here. Whole-number dice only: the same picture on every computer, at every run.
import numpy as np,os
HERE=os.path.dirname(os.path.abspath(__file__));OUT=os.environ.get('DOTS_OUT') or os.path.join(os.getcwd(),'out');os.makedirs(OUT,exist_ok=True)
DOTS=36          # dots a metre: one dot = two pixels of a screen 1080 high, at the distance of the hero
SIN,COS=.375,.927 # the camera looks down by 22 degrees
FLATS=DOTS*SIN   # 13.5 dots a metre in depth on the ground: squares on the screen
LEVELS=8
FLOOR=0.
# An example of a palette: 16 ramps of 8 steps, dark and cool to light and warm. For a work of your own, change the colours here (keep the number of ramps and steps, or change DotCore.hlsl too).
RAMPS=[('grass','0b2a36 0f3e41 165644 1f6f42 35893d 58a53e 8bc145 c6de63'),
('leaf','0a2130 0f343f 164a4a 206253 317e5d 519c67 84bc77 bfdc95'),
('gold','3b2523 603b1f 8b5a19 b57c17 d89f1f efbe34 fada5c fff0a2'),
('earth','2a2b48 44405c 645465 846c6a a58773 bf a17f'.replace('bf a17f','bfa17f')+' d7bc95 ebd9b4'),
('stone','22273f 383f59 545b70 737985 94979a b3b3ac d1cebf ebe6d4'),
('slate','1c2643 2e3f60 485e7b 657d95 859bac a5b8c0 c6d3d1 e5ebe1'),
('plaster','39406a 59638f 8089ad a6a9bf c9c3c6 e5dbcc f6edd9 fffaed'),
('timber','19141f 2a1d25 412a28 5b3b2c 795134 986c43 b98b58 d8b07a'),
('teal','0b1f3a 0e3352 124b65 186472 25807f 429d8e 73bba0 b0dbba'),
('red','2b1031 50173b 7f213d ad2d3b d2463d e8704f f6a176 fbd0a9'),
('blue','0c1845 122b6c 1a4591 2866b4 408ccf 69b2e0 a0d4ec ddf4fa'),
('violet','22173f 3a2662 563888 7651aa 9a73c8 bb99dc dac1ed f3e5fa'),
('straw','39292c 5d4131 856039 ac8345 cda759 e4c678 f3e0a0 fdf3d0'),
('lamp','5a2412 964011 cb6a14 ef982c ffbf4c ffdb7a fff0b0 fffbe2'),
('iron','0b0d1a 161a2b 232a3f 343e55 4b586f 67768a 8b9aa8 b8c4c9'),
('orange','3b1522 692522 9b3d1f c85b1f e77f29 f5a540 fcc96e ffe7aa')]
NAME={n:i for i,(n,_) in enumerate(RAMPS)}
PAL=np.array([[[int(h[i:i+2],16) for i in(0,2,4)] for h in r.split()] for _,r in RAMPS],dtype=np.uint8) # ramp, level, rgb
assert PAL.shape==(len(RAMPS),LEVELS,3)
def lin(c):c=np.asarray(c,dtype=np.float64);return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def srgb(c):c=np.clip(c,0,1);return np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-12)**(1/2.4)-.055)
def lab(rgb8): # Oklab, for "which colour is nearest"
    c=lin(np.asarray(rgb8,dtype=np.float64)/255);l=.4122214708*c[...,0]+.5363325363*c[...,1]+.0514459929*c[...,2];m=.2119034982*c[...,0]+.6806995451*c[...,1]+.1073969566*c[...,2];s=.0883024619*c[...,0]+.2817188376*c[...,1]+.6299787005*c[...,2]
    l,m,s=np.cbrt(l),np.cbrt(m),np.cbrt(s);return np.stack([.2104542553*l+.7936177850*m-.0040720468*s,1.9779984951*l-2.4285922050*m+.4505937099*s,.0259040371*l+.7827717662*m-.8086757660*s],-1)
_L=lab(PAL).reshape(-1,3)
def nearest(rgb8,ramps=None): # -> ramp, level
    a=lab(rgb8);sh=a.shape[:-1];a=a.reshape(-1,3);keep=np.arange(len(_L)) if ramps is None else np.array([NAME[r]*LEVELS+k for r in ramps for k in range(LEVELS)])
    best=np.empty(len(a),dtype=np.int64)
    for i in range(0,len(a),65536):
        d=((a[i:i+65536,None]-_L[keep][None])**2*np.array([1.,2.2,2.2])).sum(-1);best[i:i+65536]=keep[d.argmin(1)]
    return (best//LEVELS).reshape(sh),(best%LEVELS).reshape(sh)
# Dice for one after the other; for whole pictures use rnd() and noise() below.
class Dice: # mulberry32
    def __init__(s,k):s.k=k&0xffffffff
    def r(s):
        s.k=(s.k+0x6D2B79F5)&0xffffffff;t=s.k;t=((t^(t>>15))*(t|1))&0xffffffff;t^=(t+(((t^(t>>7))*(t|61))&0xffffffff))&0xffffffff;return ((t^(t>>14))&0xffffffff)/4294967296
    def u(s,a,b):return a+(b-a)*s.r()
    def i(s,a,b):return a+int(s.r()*(b-a))
    def n(s):return (s.r()+s.r()+s.r()+s.r()-2)*1.7
# Chance that is the same on every computer and in every version: whole numbers only.
def h32(*k):
    x=np.uint32(2166136261)
    with np.errstate(over='ignore'):
        for v in k:
            x=(x^np.asarray(np.asarray(v,dtype=np.int64)&0xffffffff,dtype=np.uint32))*np.uint32(16777619);x=x^(x>>np.uint32(15));x=x*np.uint32(2246822519);x=x^(x>>np.uint32(13));x=x*np.uint32(3266489917);x=x^(x>>np.uint32(16))
    return x
def rnd(*k):return h32(*k).astype(np.float64)/4294967296.
def noise(x,y,seed,wrap=None): # smooth value noise 0..1
    x=np.asarray(x,dtype=np.float64);y=np.asarray(y,dtype=np.float64);i=np.floor(x).astype(np.int64);j=np.floor(y).astype(np.int64);f=x-i;g=y-j;f=f*f*(3-2*f);g=g*g*(3-2*g)
    def r(a,b):
        if wrap:a=a%wrap[0];b=b%wrap[1]
        return rnd(a,b,seed)
    return (r(i,j)*(1-f)+r(i+1,j)*f)*(1-g)+(r(i,j+1)*(1-f)+r(i+1,j+1)*f)*g
def clean(a,least): # no lonely dots: clusters smaller than `least` take the value around them
    from scipy.ndimage import label
    a=a.copy()
    for v in np.unique(a):
        l,n=label(a==v);c=np.bincount(l.ravel());small=c<least;small[0]=False;m=small[l]
        if m.any():
            js,is_=np.nonzero(m)
            for j,i in zip(js,is_):
                b=a[max(0,j-1):j+2,max(0,i-1):i+2].ravel();b=b[b!=v]
                if len(b):a[j,i]=np.bincount(b).argmax()
    return a
# One lattice for everything: across x*DOTS, up (y*COS+z*SIN)*DOTS.
def rows(y,z):return ((np.asarray(y)-FLOOR)*COS+np.asarray(z)*SIN)*DOTS
def majority(r,l,b): # half the size, by vote of four dots: never a new colour
    h,w=r.shape[0]//2*2,r.shape[1]//2*2;k=(r.astype(np.int64)*65536+l.astype(np.int64)*256+b)[:h,:w];q=np.sort(np.stack([k[0::2,0::2],k[0::2,1::2],k[1::2,0::2],k[1::2,1::2]]),0)
    v=np.where(q[2]==q[1],q[1],np.where(q[3]==q[2],q[2],np.where(q[1]==q[0],q[0],k[0::2,0::2])));return (v>>16).astype(np.uint8),(v>>8&255).astype(np.uint8),(v&255).astype(np.uint8)
