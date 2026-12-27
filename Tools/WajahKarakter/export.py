# Menulis data wajah untuk Unity: Wajah/<nama>.wajah (bentuk wajah + lapisan mulut/kelopak) dan Wajah/<nama>.png
import sys; sys.path.insert(0, '.')
import struct, shutil
from rig import *
A = '../../Assets/_Game/'; os.makedirs(A+'Art/Characters/Wajah', exist_ok=True)
def text(s): b = s.encode(); return struct.pack('<i', len(b))+b
for n in sys.argv[sys.argv.index('--')+1:]:
    f = Face(n); sh = f.shapes(); pos, F, uv = f.overlay(sh); W = np.array(f.o.matrix_world); I = np.linalg.inv(W[:3, :3]).T
    vec = lambda d: (d[:, [0, 2, 1]]*f.w)@I                    # selisih (u,v,d) -> koordinat mentah mesh
    point = lambda p: ((p[:, [0, 2, 1]]*f.w+f.c)-W[:3, 3])@I
    Q = (np.stack([f.U, f.D, f.V], 1)*f.w+f.c-f.geser-W[:3, 3])@I; n0 = f.n0; sh = {k: vec(v) for k, v in sh.items()}; w1 = f.w*np.linalg.norm(I, axis=0).mean()
    use = np.zeros(len(Q), bool); act = {k: np.linalg.norm(v, axis=1) > 2e-5*w1 for k, v in sh.items()}
    for a in act.values(): use |= a
    for a, b in f.splits: use[a] = use[b] = True
    use |= np.abs(f.geser).sum(1) > 0
    base = np.where(use[:n0])[0]; idx = np.full(len(Q), -1); idx[base] = np.arange(len(base)); idx[n0:] = len(base)+np.arange(len(Q)-n0)
    o = b'WJH2'+text(n)+struct.pack('<i', len(base))+Q[base].astype('<f4').tobytes()+struct.pack('<i', len(f.splits))
    if f.splits:
        s = np.array(f.splits); mid = Q[n0:]-(Q[s[:, 0]]+Q[s[:, 1]])/2
        o += idx[s].astype('<i4').tobytes()+mid.astype('<f4').tobytes()
    o += struct.pack('<i', len(sh))
    for k, v in sh.items(): i = np.where(act[k])[0]; o += text(k)+struct.pack('<i', len(i))+idx[i].astype('<i4').tobytes()+v[i].astype('<f4').tobytes()
    r = pos['rest']; e = .004; g = np.stack([(f.samp(f.SS, r[:, 0]+e, r[:, 1])-f.samp(f.SS, r[:, 0]-e, r[:, 1]))/(2*e), (f.samp(f.SS, r[:, 0], r[:, 1]+e)-f.samp(f.SS, r[:, 0], r[:, 1]-e))/(2*e)], 1)
    nr = np.stack([g[:, 0], -np.ones(len(g)), g[:, 1]], 1)@W[:3, :3]; nr /= np.linalg.norm(nr, axis=1)[:, None]
    head = [b for b in f.arm.data.bones if b.name.lower().endswith('head')][0].name if f.arm else ''
    F = np.array([t for q_ in F for t in ((q_[0], q_[1], q_[2]), (q_[0], q_[2], q_[3]))[:len(q_)-2]]); q = struct.pack('<ii', len(r), len(F))+point(r).astype('<f4').tobytes()+nr.astype('<f4').tobytes()+uv.astype('<f4').tobytes()+F.astype('<i4').tobytes()+struct.pack('<i', len(pos)-1)
    for k, v in pos.items():
        if k != 'rest': q += text(k)+(point(v)-point(r)).astype('<f4').tobytes()
    tn, tw = f.tidy(); used = np.zeros(len(Q), bool); used[f.F.ravel()] = True; t = np.where((tw > .01) & used & (np.arange(len(Q)) < n0))[0]
    nn = tn[t]@W[:3, :3]; nn /= np.linalg.norm(nn, axis=1)[:, None]                     # normal kulit yang dirapikan, dicocokkan lewat posisi
    q += struct.pack('<i', len(t))+Q[t].astype('<f4').tobytes()+nn.astype('<f4').tobytes()+tw[t].astype('<f4').tobytes()
    if f.splits: ns = tn[n0:]@W[:3, :3]; ns /= np.linalg.norm(ns, axis=1)[:, None]; q += ns.astype('<f4').tobytes()+tw[n0:].astype('<f4').tobytes()
    g = np.where(np.abs(f.geser).sum(1) > 0)[0]; q += struct.pack('<i', len(g))+idx[g].astype('<i4').tobytes()+(f.geser[g]@I).astype('<f4').tobytes()
    open(A+f'Art/Characters/Wajah/{n}.wajah', 'wb').write(o+q); shutil.copy(f'atlas/{n}.png', A+f'Art/Characters/Wajah/{n}.png')
    print('DONE', n, 'titik', len(base), 'belah', len(f.splits), 'KB', len(o)//1024, len(q)//1024, 'kepala', head, flush=True)
