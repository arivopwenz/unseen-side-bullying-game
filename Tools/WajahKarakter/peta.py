# Simpan peta segitiga wajah (uv tekstur -> posisi wajah) untuk bersihtekstur.py
import sys; sys.path.insert(0, '.')
from rig import *
for n in sys.argv[sys.argv.index('--')+1:]:
    f = Face(n); _, w = f.tidy(); me = f.o.data; me.calc_loop_triangles(); m = len(me.loop_triangles)
    F = np.empty(m*3, int); me.loop_triangles.foreach_get('vertices', F); L = np.empty(m*3, int); me.loop_triangles.foreach_get('loops', L)
    uv = np.empty(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv', uv)
    os.makedirs('tmp/tek', exist_ok=True)
    np.savez_compressed(f'tmp/tek/{n}.npz', F=F.reshape(-1, 3), uv=uv.reshape(-1, 2)[L].reshape(-1, 3, 2), U=f.U, V=f.V, w=w, ex=f.excl|f.kumis, rel=f.rel, N=f.N, skin=f.skin)
    print('DONE', n, m)
