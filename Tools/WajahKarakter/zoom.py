import sys; sys.path.insert(0,'.')
import importlib.util; sp=importlib.util.spec_from_file_location('try_','try.py'); t=importlib.util.module_from_spec(sp); sp.loader.exec_module(t)
from rig import *
n=sys.argv[sys.argv.index('--')+1]; f=t.prep(n); c=CAM[n]; k=f.k; x=(k['ml'][0]+k['mr'][0])/2; u,v=f.px(x,k['mc'])
camera((f.c[0]+u*f.w,0,f.c[2]+v*f.w),.36*f.w,520); t.pose(f,{},True)
for i,cb in enumerate([None,{},{'MulutA':1},{'Cemberut':1}]): t.pose(f,cb or {},cb is None); shot(f'try/z_{n}_{i}.png')
m=f.o.data; ca=m.color_attributes.new('c','FLOAT_COLOR','POINT'); col=np.ones((len(f.U),4),np.float32); col[:,:3]=f.C; col[~f.live]=(0,0,1,1); col[f.excl]=(1,0,0,1); col[f.kumis]=(0,1,0,1); ca.data.foreach_set('color',col.ravel()); m.color_attributes.active_color=ca; t.pose(f,{},True); shot(f'try/z_{n}_4.png','FLAT','VERTEX'); print('DONE',n)
