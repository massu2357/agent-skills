# The narrowest place of every way and where it is, measured on the baked map (alpha = where one can really walk).
#   python3 field_width.py --map Baked/map.png --plan plan.json [--least 8]
#   A field without a plan file: --map picture --world west,south,east,north --cs file.cs
#     (reads the entries new(ax,az,bx,bz, ra,rb, ha,hb, kind) of a list of ways in the .cs)
# A narrow place usually has a lantern or a pillar in it. Look at the coordinates and move the thing off the way.
import argparse,json,re,sys
import numpy as np
from PIL import Image
p=argparse.ArgumentParser();p.add_argument('--map',required=True);p.add_argument('--plan');p.add_argument('--world');p.add_argument('--cs');p.add_argument('--least',type=float,default=8);o=p.parse_args()
if o.plan:
    P=json.load(open(o.plan));world=P['bounds'];ways=[(*v['from'],*v['to'],*v['half'],v['kind']) for v in P['ways']]
elif o.cs and o.world:
    world=[float(v) for v in o.world.split(',')];s=open(o.cs).read();n=r'(-?[\d.]+)f?'
    ways=[(*map(float,m.groups()[:6]),m.group(9)) for m in re.finditer(r'new\('+','.join([n]*8)+r',\w+\.(\w+)\)',s)]
else:sys.exit('give --plan, or --world and --cs')
W,S,E,N=world;a=np.asarray(Image.open(o.map).convert('RGBA').getchannel('A'))>127;h,w=a.shape
if a.all():sys.exit('this picture holds no walkable area. Give the one in Baked, not the one in Art')
def ok(x,z):
    i=((N-z)/(N-S)*h).astype(int);j=((x-W)/(E-W)*w).astype(int);r=(i>=0)&(i<h)&(j>=0)&(j<w);return r&a[np.clip(i,0,h-1),np.clip(j,0,w-1)]
low=0
for k,(ax,az,bx,bz,ra,rb,kind) in enumerate(ways):
    L=np.hypot(bx-ax,bz-az)
    if L<3:continue
    dx,dz=(bx-ax)/L,(bz-az)/L;best=(99,0,0)
    for t in np.arange(0,L+.1,.5):
        r=ra+(rb-ra)*t/L;u=np.arange(-r-4,r+4,.1);run=most=0
        for f in ok(ax+dx*t-dz*u,az+dz*t+dx*u):run=run+.1 if f else 0;most=max(most,run)
        best=min(best,(round(most,1),round(ax+dx*t),round(az+dz*t)))
    narrow=best[0]<o.least;low+=narrow
    print(f"{'narrow' if narrow else '      '} {k:2d} {kind:8s} plan {2*min(ra,rb):4.1f}m -> measured {best[0]:4.1f}m  at ({best[1]}, {best[2]})")
print(f"walkable {a.sum()*(E-W)*(N-S)/w/h:.0f}m2, ways below {o.least:g} m: {low}")
