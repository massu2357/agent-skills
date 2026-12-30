# python3 check.py <folder of stills> <name> [<name>...]   Reads <folder>/<name>_bare_*.png: stills with only the drawn ground and things, no lens, no people, pink where nothing stands.
# Is every point one of the 128 colours? The palette in the game holds other lights for the same colours, so out/<name>_Ink.txt counts (128 lines "r g b", linear); without that file the colours of rule.py.
import sys,glob
from rule import *
from PIL import Image
if len(sys.argv)<3:sys.exit('usage: check.py <folder> <name> ...')
d=sys.argv[1];bad=0
for n in sys.argv[2:]:
    ink=f'{OUT}/{n}_Ink.txt';P=np.clip(np.rint(srgb(np.array([[float(v) for v in l.split()] for l in open(ink) if l.strip()]))*255),0,255).astype(int) if os.path.exists(ink) else PAL.reshape(-1,3).astype(int)
    if not glob.glob(f'{d}/{n}_bare_*.png'):print('no stills of',n);bad+=1
    for f in sorted(glob.glob(f'{d}/{n}_bare_*.png')):
        a=np.array(Image.open(f).convert('RGB')).reshape(-1,3).astype(int);u,c=np.unique(a,axis=0,return_counts=True);e=np.abs(u[:,None]-P[None]).max(2).min(1);off=c[e>1].sum()/len(a);pink=c[(u==[255,0,255]).all(1)].sum()/len(a);bad+=off-pink>1e-5;print(f.split('/')[-1],f'colours {len(u)}, outside {100*(off-pink):.4f}%, nothing there {100*pink:.3f}%')
print('OK' if not bad else 'BAD');sys.exit(bool(bad))
