# Gambar mata resolusi tinggi dari karakter donor (dipakai karakter yang matanya tergambar tertutup).
import sys; sys.path.insert(0,'.')
from rig import *
for n in sys.argv[sys.argv.index('--')+1:]:
    f=Face(n); c=CAM[n]; out=[]
    for i,e in enumerate(f.eyes):
        a,b=e['u'][0]-.01,e['u'][-1]+.01; h=max(e['up'].max()-e['lo'].min()+.02,b-a); cy=(e['up'].max()+e['lo'].min())/2; cx=(a+b)/2; w=h
        camera((f.c[0]+cx*f.w,0,f.c[2]+cy*f.w),w*f.w,512); shot(f'atlas/mata_{n}_{i}.png','FLAT'); out.append(dict(u=e['u'].tolist(),up=e['up'].tolist(),lo=e['lo'].tolist(),box=[cx-w/2,cy-w/2,cx+w/2,cy+w/2]))
    json.dump(out,open(f'atlas/mata_{n}.json','w')); print('DONE',n)
