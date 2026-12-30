# Checks a plan file (plan.json) before Unity bakes it. Mistakes found here save baking again.
#   uv run --no-project --with numpy --with pillow python plan_check.py plan.json [--out folder] [--boss 15]
# --out  writes plan.png (the plan to look at) and underlay.png (to draw a map on; no text)
# --boss radius in metres that a place for a large enemy needs
# Exit code 1 when there is any BAD. A WARN may stay if you can say why
import argparse,json,os,sys
import numpy as np
from collections import deque
WAY,LOST=8.0,1.2 # walkable width to aim for, and what edges and tall grass take away (measured in a finished field)
def shape(plan,q=.5):
    """Distance of every cell to the edge of the nearest way (negative inside) and the number of that way"""
    w,s,e,n=plan['bounds'];X,Z=np.meshgrid(np.arange(w,e,q)+q/2,np.arange(s,n,q)+q/2);best=np.full(X.shape,1e9);who=np.zeros(X.shape,int)
    for i,v in enumerate(plan['ways']):
        (ax,az),(bx,bz)=v['from'],v['to'];dx,dz=bx-ax,bz-az;t=np.clip(((X-ax)*dx+(Z-az)*dz)/max(dx*dx+dz*dz,1e-6),0,1)
        d=np.hypot(X-ax-dx*t,Z-az-dz*t)-(v['half'][0]+(v['half'][1]-v['half'][0])*t);k=d<best;best[k]=d[k];who[k]=i
    for p in plan.get('pools',[]):
        k=np.hypot((X-p['at'][0])/p['rx'],(Z-p['at'][1])/p['rz'])<1.12;best[k]=np.maximum(best[k],.5)
    if plan.get('hearth'):
        x,z=plan['hearth'];k=np.hypot((X-x-16.4)/2.1,(Z-z-4.6)/1.6)<1.12;best[k]=np.maximum(best[k],.5)
    return X,Z,best,who
def flood(ok,at):
    seen=np.zeros(ok.shape,bool);h,w=ok.shape
    if not ok[at]:return seen
    seen[at]=1;Q=deque([at])
    while Q:
        y,x=Q.popleft()
        for a,b in((y+1,x),(y-1,x),(y,x+1),(y,x-1)):
            if 0<=a<h and 0<=b<w and ok[a,b] and not seen[a,b]:seen[a,b]=1;Q.append((a,b))
    return seen
def far(ok,q):
    """Distance to where one cannot walk, in steps of 0.5 m"""
    d=np.zeros(ok.shape);r=q
    while r<=24:
        n=int(np.ceil(r/q));yy,xx=np.mgrid[-n:n+1,-n:n+1];ring=[(a,b) for a,b in zip(yy.ravel(),xx.ravel()) if r-q*1.1<np.hypot(a,b)*q<=r]
        ok2=np.ones(ok.shape,bool);P=np.pad(ok,n)
        for a,b in ring:ok2&=P[n+a:n+a+ok.shape[0],n+b:n+b+ok.shape[1]]
        ok2&=ok&((d>=r-q-1e-6)|(r<=q));
        if not ok2.any():break
        d[ok2]=r;r+=q
    return d
def main():
    a=argparse.ArgumentParser();a.add_argument('plan');a.add_argument('--out');a.add_argument('--boss',type=float,default=15);a.add_argument('--font',help='a font file for the names on plan.png');o=a.parse_args()
    P=json.load(open(o.plan));bad=[];warn=[];q=.5;W,S,E,N=P['bounds'];kinds={k['name']:k for k in P['kinds']}
    for v in P['ways']:
        if v['kind'] not in kinds:sys.exit(f"BAD no such kind: {v['kind']}")
    X,Z,d,who=shape(P,q);ok=d<-.15;cell=lambda x,z:(int((z-S)/q),int((x-W)/q));seen=flood(ok,cell(*P['start']))
    name=lambda i:f"way {i} ({P['ways'][i]['kind']} {P['ways'][i]['from']} -> {P['ways'][i]['to']})"
    # sizes
    for i,v in enumerate(P['ways']):
        L=np.hypot(v['to'][0]-v['from'][0],v['to'][1]-v['from'][1]);w=2*min(v['half'])-LOST
        if w<WAY:bad.append(f"{name(i)}: about {w:.1f} m to walk on. Make half at least {(WAY+LOST)/2:.1f}")
        if L>1 and abs(v['height'][1]-v['height'][0])/L>.25:bad.append(f"{name(i)}: too steep ({abs(v['height'][1]-v['height'][0])/L:.2f}). Make it longer or lower")
        if min(v['height'])<.28 and kinds[v['kind']].get('water')!='over':warn.append(f"{name(i)}: height {min(v['height'])}. Below 0.28 the ground turns into the pale shore")
        for x,z,r in((*v['from'],v['half'][0]),(*v['to'],v['half'][1])):
            if min(x-r-W,E-x-r,z-r-S,N-z-r)<14:bad.append(f"{name(i)}: too near the border. Widen bounds and leave about 25 m outside")
        for j,u in enumerate(P['ways'][:i]):
            for x,z,hh in((*v['from'],v['height'][0]),(*v['to'],v['height'][1])):
                (ax,az),(bx,bz)=u['from'],u['to'];dx,dz=bx-ax,bz-az;t=np.clip(((x-ax)*dx+(z-az)*dz)/max(dx*dx+dz*dz,1e-6),0,1)
                if np.hypot(x-ax-dx*t,z-az-dz*t)<u['half'][0] and abs(u['height'][0]+(u['height'][1]-u['height'][0])*t-hh)>.6:bad.append(f"{name(i)} and way {j}: heights do not meet")
    # resting place
    if not P.get('hearth'):warn.append('no resting place (hearth)')
    else:
        x,z=P['hearth'];c=[v for v in P['ways'] if kinds[v['kind']]['ground']=='camp']
        if not any(min(v['half'])>=13 and v['from'][0]<=x-7 and v['to'][0]>=x+7 and abs(v['from'][1]-z)<1 and abs(v['to'][1]-z)<1 for v in c):bad.append('resting place: put a way of kind camp there, west to east, 7 m to each side of the fire and half 13 (Camp.cs builds on it)')
        if not 2.5<np.hypot(P['start'][0]-x,P['start'][1]-z)<12:bad.append('put the start 3 to 12 m from the fire')
    # areas
    D=far(seen,q);rows=[];arenas=0
    for A in P['areas']:
        x,z=A['at'];y0,x0=cell(x,z);r=int(A['radius']/q);box=(slice(max(0,y0-r),y0+r),slice(max(0,x0-r),x0+r));wide=D[box].max() if D[box].size else 0;reach=seen[max(0,y0-6):y0+7,max(0,x0-6):x0+7].any()
        if not reach:bad.append(f"{A['name']}: cannot be reached from the start")
        if A.get('arena'):
            arenas+=wide>=o.boss
            if wide<o.boss:bad.append(f"{A['name']}: an arena, but the largest circle in it has a radius of {wide:.1f} m (needs {o.boss:.0f})")
        rows.append((A['name'],'arena' if A.get('arena') else '',f'{wide:.1f}m',A.get('theme') or '-',A.get('landmark') or '-'))
        if not A.get('landmark') and P.get('hearth') and np.hypot(x-P['hearth'][0],z-P['hearth'][1])>12:warn.append(f"{A['name']}: no landmark. Fine if you build one by hand in Places.cs")
    if arenas<1:bad.append('no arena is large enough for the enemy given by --boss')
    kindat=lambda A:P['ways'][who[cell(*A['at'])]]['kind']
    for i,A in enumerate(P['areas']):
        near=min((B for B in P['areas'] if B is not A),key=lambda B:np.hypot(A['at'][0]-B['at'][0],A['at'][1]-B['at'][1]),default=None)
        if not near:continue
        fog=np.abs(np.subtract(A.get('fog') or [0]*3,near.get('fog') or [0]*3)).max()>.06;same=[kindat(A)==kindat(near),A.get('theme')==near.get('theme'),A.get('landmark')==near.get('landmark'),not fog]
        if sum(same)>2:warn.append(f"{A['name']} and {near['name']}: change two or more of ground, things, landmark and light")
    # ways that form a loop = large islands inside the walkable area
    rest=~seen;loops=0;left=rest.copy();edge=[(0,0)]
    border=flood(np.pad(rest,1,constant_values=True),(0,0))[1:-1,1:-1];left&=~border
    while left.any():
        k=tuple(np.argwhere(left)[0]);f=flood(left,k);left&=~f;loops+=f.sum()*q*q>=100
    if loops<2:(warn if len(P['areas'])<4 else bad).append(f'{loops} loops. Fewer dead ends: make it 2 or more')
    print(f"walkable {seen.sum()*q*q:.0f}m2, areas {len(P['areas'])}, arenas {arenas}, loops {loops}")
    for r in rows:print('  '+' / '.join(r))
    for m in warn:print('WARN',m)
    for m in bad:print('BAD',m)
    print('plan:', 'BAD' if bad else 'OK')
    if o.out:
        from PIL import Image,ImageDraw,ImageFont
        os.makedirs(o.out,exist_ok=True);col={'camp':(226,160,84),'path':(176,164,150),'grass':(92,150,130),'rock':(150,72,88)};base=np.zeros((*ok.shape,3),np.uint8)+np.array([16,14,26],np.uint8)
        names=list(kinds);tone=lambda n:np.clip(np.array(col[kinds[n]['ground']])*(1-.12*(names.index(n)%3)),0,255).astype(np.uint8)
        for i,v in enumerate(P['ways']):base[(who==i)&(d<0)]=tone(v['kind'])
        for p in P.get('pools',[]):base[np.hypot((X-p['at'][0])/p['rx'],(Z-p['at'][1])/p['rz'])<1]=(64,132,160)
        im=Image.fromarray(base[::-1]);k=1660/im.width;im=im.resize((1660,round(im.height*k)),0);im.save(os.path.join(o.out,'underlay.png'))
        g=ImageDraw.Draw(im);px=lambda x,z:((x-W)/q*k,im.height-(z-S)/q*k)
        try:font=ImageFont.truetype(o.font,26) if o.font else ImageFont.load_default(26)
        except OSError:font=ImageFont.load_default()
        for i,v in enumerate(P['ways']):g.line([px(*v['from']),px(*v['to'])],fill=(255,255,255),width=2);m=px((v['from'][0]+v['to'][0])/2,(v['from'][1]+v['to'][1])/2);g.text(m,f'{i}',fill=(255,240,120),font=font)
        for A in P['areas']:g.text(px(*(A.get('label') or A['at'])),A['name'],fill=(255,255,255),font=font,anchor='mm',stroke_width=3,stroke_fill=(20,16,30))
        for p,c in((P['start'],(80,255,120)),(P.get('hearth') or P['start'],(255,150,40))):x,y=px(*p);g.ellipse([x-8,y-8,x+8,y+8],fill=c)
        im.save(os.path.join(o.out,'plan.png'))
    sys.exit(1 if bad else 0)
if __name__=='__main__':main()
