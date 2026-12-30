# Surfaces of 4 m x 4 m, drawn as steps up and down the ramp of the thing they lie on. Upper part (128 rows): on what stands. Lower part (48 rows): on what lies flat.
# R: step + 8. G: 0, or 1 + ramp that takes over there (moss). B: level there.
from rule import *
from PIL import Image
W=4*DOTS;HF=int(4*FLATS)
def wrap_noise(w,h,cx,cy,seed):y,x=np.mgrid[0:h,0:w];return noise(x*cx/w,y*cy/h,seed,(cx,cy))
def blank(h):return np.zeros((h,W),dtype=np.int64)
def masonry(h,rows,wide,seed,seam=1):
    # courses of stones that go round at the edges
    s=blank(h);ys=[0]
    k=0
    while ys[-1]<h:
        ys.append(ys[-1]+rows[0]+int(h32(k,seed)%np.uint32(rows[1]-rows[0]+1)));k+=1
    if h-ys[-2]<rows[0]:ys.pop(-2)
    ys[-1]=h
    for r,(a,b) in enumerate(zip(ys,ys[1:])):
        x=int(h32(r,seed,5)%np.uint32(W));end=x+W;q=0
        while x<end:
            w=wide[0]+int(h32(r,q,seed,9)%np.uint32(wide[1]-wide[0]+1));w=end-x if end-x-w<wide[0] else w;q+=1
            tone=[-1,0,0,0,1][int(h32(r,q,seed,3)%np.uint32(5))]
            for j in range(a,b):
                for i in range(x,x+w):
                    u,v=i-x,j-a;hh=b-a-seam;ww=w-seam
                    if u>=ww or v>=hh:e=-4
                    elif (u in(0,ww-1)) and (v in(0,hh-1)):e=-3 # worn corners
                    elif v==hh-1 or u==0:e=tone+1      # light comes from the upper left
                    elif v==0 or u==ww-1:e=tone-1
                    else:e=tone
                    s[j,i%W]=e
            # two or three marks of the chisel
            for m in range(2):
                if hh>5 and ww>9:
                    mx=x+2+int(h32(r,q,m,seed,21)%np.uint32(ww-6));my=a+2+int(h32(r,q,m,seed,22)%np.uint32(max(1,hh-4)));L=2+int(h32(r,q,m,seed,23)%np.uint32(3))
                    for i in range(mx,mx+L):s[my,i%W]=tone-1
                    s[my-1 if my-1>a else my,(mx+1)%W]=max(s[my-1,(mx+1)%W],tone+(1 if m else 0))
            x+=w
    return s
def patches(h,cx,cy,seed,cuts,least=5):
    n=wrap_noise(W,h,cx,cy,seed)*.62+wrap_noise(W,h,cx*3,cy*3,seed+1)*.38;s=blank(h)
    for c,v in cuts:s=np.where(n>c,v,s)
    return clean(s+8,least)-8
def rock(h,flat,seed): # weathered stone: slanting chips in three tones
    y,x=np.mgrid[0:h,0:W];k=1 if not flat else 2.67
    n=noise((x+y*k)*24/W,(y*k-x*.0)*12/(W if not flat else W),seed,(24,12))*.55+wrap_noise(W,h,9,9,seed+3)*.45
    s=np.where(n>.64,1,np.where(n<.37,-1,0));return clean(s+8,6)-8
def planks(h,row,seed,seam):
    s=blank(h)
    for r in range((h+row-1)//row):
        a=r*row;b=min(h,a+row);tone=[-1,0,0,1][int(h32(r,seed)%np.uint32(4))]
        s[a:b]=tone;s[b-1 if seam else b-1]=tone+1
        if seam:s[a:a+seam]=-3
        for q in range(max(3,3*(b-a)//3)): # grain
            y=a+seam+1+int(h32(r,q,seed,1)%np.uint32(max(1,b-a-seam-2)));x=int(h32(r,q,seed,2)%np.uint32(W));L=7+int(h32(r,q,seed,3)%np.uint32(20));v=tone+(-1 if h32(r,q,seed,4)%np.uint32(3) else 1)
            if y<b:s[y,np.arange(x,x+L)%W]=v
        j=int(h32(r,seed,7)%np.uint32(W)) # butt joint
        if seam:s[a+seam:b,j]=-3;s[a+seam:b,(j+1)%W]=tone+1
    return s
def grain(h,seed): # beams: long streaks only
    s=blank(h)
    for q in range(h*2):
        y=int(h32(q,seed,1)%np.uint32(h));x=int(h32(q,seed,2)%np.uint32(W));L=5+int(h32(q,seed,3)%np.uint32(16));s[y,np.arange(x,x+L)%W]=-1 if q%3 else 1
    return s
def shingle(h,seed): # a roof tile has its own shape already: a worn spot here and there
    s=patches(h,12,12 if h==W else 12,seed,[(.70,-1)],6);t=patches(h,14,14,seed+9,[(.76,1)],4);return np.where((s==0)&(t>0),1,s)
def weave(h,seed): # cloth: folds
    y,x=np.mgrid[0:h,0:W];n=noise(x*20/W,y*4/h,seed,(20,4));s=np.where(n>.68,1,np.where(n<.30,-1,0));return clean(s+8,5)-8
def blades(h,seed):
    s=blank(h)
    for q in range(h*W//26):
        x=int(h32(q,seed,1)%np.uint32(W));y=int(h32(q,seed,2)%np.uint32(h));L=2+int(h32(q,seed,3)%np.uint32(3))
        for k in range(L):s[(y+k)%h,x]=1
        s[(y-1)%h,x]=-1
    return s
SURF={'rubble':(masonry(W,(8,11),(11,25),3),masonry(HF,(5,7),(12,24),4)),
'stone':(rock(W,0,11),rock(HF,1,12)),
'plaster':(patches(W,9,9,21,[(.72,-1)],10),patches(HF,6,7,22,[(.66,-1)],8)),
'timber':(grain(W,31),planks(HF,6,32,1)),
'board':(planks(W,9,33,1),planks(HF,6,32,1)),
'tile':(shingle(W,41),shingle(HF,42)),
'cloth':(weave(W,51),weave(HF,52)),
'straw':(blades(W,61),blades(HF,62)),
'plain':(blank(W),blank(HF)),
'bark':(np.roll(grain(W,71).T,3,0),grain(HF,72))}
ORDER=list(SURF)
def build():
    A=np.zeros((len(ORDER)*(W+HF),W,3),np.uint8)
    for i,n in enumerate(ORDER):
        s=np.concatenate(SURF[n]);A[i*(W+HF):(i+1)*(W+HF),:,0]=np.clip(s+8,0,15)
    Image.fromarray(A[::-1]).save(OUT+'/Surfaces.png') # Unity counts rows from below
    return A
if __name__=='__main__':
    a=build();print(a.shape);r=PAL[NAME['stone']];ims=[]
    for n,rp in(('rubble','stone'),('stone','slate'),('plaster','plaster'),('timber','timber'),('board','timber'),('tile','teal'),('cloth','red'),('straw','straw'),('bark','timber')):
        s=np.concatenate(SURF[n]);ims.append(PAL[NAME[rp]][np.clip(s+4,0,7)][::-1])
    Image.fromarray(np.concatenate(ims,1)).resize((128*9*2,176*2),0).save(OUT+'/tiles.png')
