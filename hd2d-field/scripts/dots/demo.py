# The least there is: a round floor of slabs, a pillar, a rock and one flat picture, drawn twice (must be the same) and seen from three sides. Start here for a place of your own.
#   uv run --with numpy,scipy,pillow,moderngl python demo.py     writes out/demo_*.png below the folder it is started in (or DOTS_OUT)
from kit import *
import ground as G
SUN=np.array([-.74,.60,-.30]);SUN/=np.linalg.norm(SUN)
def make():
    x,z,r,a=G.grid();P=G.Pic('grass',4);P.set(G.fbm(x,z,3.,21)>.55,level=5)
    G.slabs(P,x,z,r,a,0,12.,8,1.2,'stone',5,7);P.set(np.abs(r-8)<.17,'blue',3) # stones one step apart at most, joints two steps down, one thin ring
    S=Solids();S.box((5,.35,6),(2,.7,2),'stone',5,'stone');S.lathe((5,.7,6),[(.7,0),(.62,4.)],'plaster',5,sides=14);S.rock((-5,.3,6),(1.2,1.,1.),3,moss='grass');S=S.done()
    A=Atlas();A.add('flag',np.full((40,14),NAME['blue'],np.uint8),np.tile(np.array([2,3,4,4,5,4,3]).repeat(2),(40,1)).astype(np.uint8));C=Cards(A);C.put('flag',-2,0,7,kind=0);C=C.done()
    g=G.finish(P);b=g[2].copy();b[shade(S['v'].reshape(-1,3,3),SUN)&(b==0)]=1 # the shadow of what stands still is a mark in the ground
    return dict(ground=(g[0],g[1],b),solid=S,card=C,far=C,atlas=A.a,sun=SUN,place=dict(water=('teal',5),deep=('blue',3),drift=(.42,.17,.66),moon=(14.,7.,0.,'plaster'),lamps=[]))
if __name__=='__main__':
    D,E=make(),make();same=all((p==q).all() for p,q in zip(D['ground'],E['ground'])) and all((D[k][j]==E[k][j]).all() for k in('solid','card') for j in D[k]);print('the same twice:',same)
    from view import View
    V=View(D,960,540) # half the pixels of the screen, then twice as large with no blending: every dot is 2 x 2 pixels. At full size the outlines and the ground fall between the dots (dot_check.py: 49%)
    for n,(x,z) in dict(south=(0,-6),mid=(3,2),west=(-7,0)).items():V.shot(x,z,men=[(x,.9,z,.45)]).resize((1920,1080),0).save(f'{OUT}/demo_bare_{n}.png')
    import sys;sys.exit(not same)
