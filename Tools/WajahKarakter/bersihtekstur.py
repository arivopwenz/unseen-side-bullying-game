# Bersihkan noda pada gambar tekstur di area kulit wajah. python bersihtekstur.py <nama...>   (jalankan dulu: bash run.sh peta.py <nama...>; hasil di tmp/tek/baru)
import sys, json, os, subprocess
import numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0, '.')
from marks import K
T = json.load(open('tex.json')); R = '../../Assets/_Game/Art/Characters/Model/'; G = 640; E = .56
# noda.json, per karakter dalam piksel foto wajah 900: 'kulit' = kotak yang selalu dibersihkan, 'cat' = bagian mata/bibir yang dilukis ulang
MORE = json.load(open('noda.json')) if os.path.exists('noda.json') else {}

def blur(a, s):
    r = int(3*s)+1; k = np.exp(-.5*(np.arange(-r, r+1)/s)**2); k /= k.sum(); n = a.shape[0]+2*r; m = 2**int(np.ceil(np.log2(n)))
    fk = np.fft.rfft(k, m)
    for ax in (0, 1):
        b = np.moveaxis(a, ax, -1); c = np.fft.irfft(np.fft.rfft(b, m)*fk, m)[..., r:r+a.shape[ax]]; a = np.moveaxis(c, -1, ax)
    return a

def label(M):
    """Nomor pulau tiap piksel (8 tetangga)."""
    L = np.where(M, np.arange(M.size).reshape(M.shape), M.size)
    while True:
        Q = L
        for ax in (0, 1):
            for d in (1, -1):
                S = np.roll(Q, d, ax); Q = np.where(M, np.minimum(Q, S), M.size)
        flat = np.append(Q.ravel(), M.size); Q = np.where(M, flat[Q], M.size)
        if (Q == L).all(): return L
        L = Q

def texels(z, w, h):
    """Posisi wajah tiap texel dari segitiga wajah; juga daftar texel yang dipakai bagian lain."""
    F, uv, U, V, W = z['F'], z['uv'], z['U'], z['V'], z['w']
    P = np.zeros((h, w, 3), np.float32); own = np.zeros((h, w), bool); used = np.zeros((h, w), bool)
    good = (W[F] > .02).all(1) & ~z['ex'][F].any(1)
    xy = np.stack([uv[..., 0]*w-.5, (1-uv[..., 1])*h-.5], 2); lo = np.floor(xy.min(1)).astype(int); sz = (np.ceil(xy.max(1)).astype(int)-lo).max(1)+1
    A = np.stack([U[F], V[F], W[F]], 2)
    for a, b in ((0, 3), (3, 6), (6, 12), (12, 30), (30, 80), (80, 400)):
        idx = np.where((sz > a) & (sz <= b))[0]
        for q in range(0, len(idx), max(1, 6000000//(b*b))):
            i = idx[q:q+max(1, 6000000//(b*b))]; g = np.arange(b); gx, gy = np.meshgrid(g, g); X = lo[i, 0, None]+gx.ravel(); Y = lo[i, 1, None]+gy.ravel()
            p0, p1, p2 = xy[i, 0], xy[i, 1], xy[i, 2]; d = (p1[:, 0]-p0[:, 0])*(p2[:, 1]-p0[:, 1])-(p2[:, 0]-p0[:, 0])*(p1[:, 1]-p0[:, 1]); d = np.where(np.abs(d) < 1e-9, 1e-9, d)[:, None]
            dx, dy = X-p0[:, 0, None], Y-p0[:, 1, None]; b1 = (dx*(p2-p0)[:, 1, None]-dy*(p2-p0)[:, 0, None])/d; b2 = (dy*(p1-p0)[:, 0, None]-dx*(p1-p0)[:, 1, None])/d; b0 = 1-b1-b2
            size = np.sqrt(np.abs(d))+1; e = -.9/size; ok = (b0 >= e) & (b1 >= e) & (b2 >= e) & (X >= 0) & (X < w) & (Y >= 0) & (Y < h)
            inn = ok & (b0 >= 0) & (b1 >= 0) & (b2 >= 0); gd = np.broadcast_to(good[i, None], X.shape); m = inn & ~gd; used[Y[m], X[m]] = True
            for m in (ok & gd & ~inn & ~own[np.clip(Y, 0, h-1), np.clip(X, 0, w-1)], inn & gd):
                r, c = np.where(m); B = np.stack([b0[r, c], b1[r, c], b2[r, c]], 1); P[Y[r, c], X[r, c]] = (B[:, :, None]*A[i[r]]).sum(1); own[Y[r, c], X[r, c]] = True
    return P, own & ~used, own | used

def inside(p, x, y):
    r = np.zeros(len(x), bool)
    for (a, b), (c, d) in zip(p, p[1:]+p[:1]):
        if b != d: r ^= ((b > y) != (d > y)) & (x < (c-a)*(y-b)/(d-b)+a)
    return r

def curve(p, x):
    """Garis lengkung halus lewat titik-titik p."""
    a, b = np.array(p, float).T; h = np.diff(a); s = np.diff(b)/h; m = np.concatenate([s[:1], (s[1:]*h[:-1]+s[:-1]*h[1:])/(h[1:]+h[:-1]), s[-1:]])
    i = np.clip(np.searchsorted(a, x)-1, 0, len(h)-1); t = np.clip((x-a[i])/h[i], 0, 1)
    return b[i]*(1+2*t)*(1-t)**2+m[i]*h[i]*t*(1-t)**2+b[i+1]*t*t*(3-2*t)+m[i+1]*h[i]*t*t*(t-1)

def paint(ops, col, skin, x, y):
    st = lambda t: np.clip(t, 0, 1)**2*(3-2*np.clip(t, 0, 1))
    for o in ops:
        if 'iris' in o:                                        # bola iris: gelap di atas, cokelat di bawah, satu kilau
            cx, cy, r = o['iris']; d = np.hypot(x-cx, y-cy); t = (y-cy)/r; q = st((t-.3)/.6)[:, None]; k = np.array([24, 6, 5])*(1-q)+np.array([112, 68, 8])*q
            k = k*(1-.55*st((d-r*.8)/(r*.2)))[:, None]; hx, hy, hr = o['sorot']; w = st(1.6-np.hypot(x-hx, y-hy)/hr)[:, None]; k = k*(1-w)+245*w
            l0, l1, l2 = o['kelopak']; a = np.clip(r+.5-d, 0, 1)*np.clip(y-(l0+np.maximum((x-l1)*l2, 0)), 0, 1)*np.clip(cy+r-1.5-y, 0, 1)
        elif 'atas' in o:                                      # pita di antara dua garis lengkung, tepinya halus
            q = o.get('lembut', .8); a = np.clip((y-curve(o['atas'], x))/q+.5, 0, 1)*np.clip((curve(o['bawah'], x)-y)/q+.5, 0, 1)*((x >= o['atas'][0][0]) & (x <= o['atas'][-1][0]))
            k = skin*255 if o['warna'] == 'kulit' else np.array(o['warna'], float)[None]
        else:
            m = inside(o['poli'], x, y); a = m.astype(float)
            if o.get('bila') == 'biru': a = a*(col[:, 2] > .6*col[:, 0])   # hanya bagian yang kebiruan/keabuan
            k = skin*255 if o.get('warna') == 'kulit' else np.array(o.get('warna', [0, 0, 0]), float)[None]
            if 'lingkar' in o:
                cx, cy, r = o['lingkar']; d = np.hypot(x-cx, y-cy); a = a*(d < r); k = np.zeros((len(x), 3)); lo = -1
                for e, w in o['cincin']: k[(d > lo) & (d <= e)] = w; lo = e
        col = col+(k/255-col)*a[:, None]
    return col

def original(n):
    """Gambar asli sebelum dibersihkan, diambil dari commit 7777d00."""
    t = json.load(open('tex.json'))[n]; p = f'tmp/tek/asli/{n}'+os.path.splitext(t)[1]
    if not os.path.exists(p):
        os.makedirs('tmp/tek/asli', exist_ok=True); path = os.path.normpath('Assets/_Game/Art/Characters/Model/'+t).replace(os.sep, '/')
        open(p, 'wb').write(subprocess.run(['git', 'show', '7777d00:'+path], cwd='../..', capture_output=True, check=True).stdout)
    return p


def run(n, test=False):
    k = K[n]; z = np.load(f'tmp/tek/{n}.npz'); src = original(n); im = Image.open(src); mode = im.mode; A = np.asarray(im.convert('RGB')).astype(np.float32)/255; h, w = A.shape[:2]
    P, own, cover = texels(z, w, h); Y, X = np.where(own); u, v, wt = P[Y, X].T; c = A[Y, X]
    gx = np.clip(((u+E)/(2*E)*G).astype(int), 0, G-1); gy = np.clip(((E-v)/(2*E)*G).astype(int), 0, G-1); cell = gy*G+gx
    N = np.bincount(cell, minlength=G*G).reshape(G, G).astype(float); C = np.stack([np.bincount(cell, c[:, q], G*G).reshape(G, G) for q in range(3)], 2)/np.maximum(N, 1)[..., None]
    has = N > 0; yy, xx = np.mgrid[:G, :G]; fx = ((xx+.5)/G*2*E-E)*900+450; fy = 450-(E-(yy+.5)/G*2*E)*900
    def rect(a, b, m, r=10): return (fx > a[0]-m) & (fx < a[2]+m) & (fy > a[1]-m) & (fy < a[3]+m)
    keep = np.zeros((G, G), bool); mt = (k['ml'][0]-14, min(k['mt'], k['ml'][1], k['mr'][1])-9, k['mr'][0]+14, k['mb']+12)
    for e in k['eyes']: keep |= rect(e, 0, 15)
    for b in k['brows']: keep |= rect(b, 0, 13)
    ekeep = keep.copy(); keep |= rect(mt, 0, 0)
    if 'kumis' in k: keep |= rect(k['kumis'], 0, 22)
    if MORE.get(n, {}).get('tipis'): ekeep |= rect(mt, 0, 0)
    ny = (max(e[3] for e in k['eyes'])+k['mc'])/2; mx = (k['ml'][0]+k['mr'][0])/2; nose = ((fx-mx)/75)**2+((fy-ny)/55)**2 < 1
    more = np.zeros((G, G), bool)
    for r in MORE.get(n, {}).get('kulit', []): more |= rect(r, 0, 0)
    skin = np.median(C[has & ~keep & (np.linalg.norm(C-z['skin'], axis=2) < .25)], 0); inl = has & ~keep & ~more & (np.linalg.norm(C-skin, axis=2) < .3)
    for s, t in ((22, .16), (14, .10), (10, .07), (10, .055)):
        m = inl.astype(float); b = 0; tot = 0; base = None                       # rata-rata kulit, melebar bila kosong
        for q in (1, 2.5, 6):
            B, M = blur(C*m[..., None], s*q), blur(m, s*q); est = B/np.maximum(M, 1e-6)[..., None]; a = np.clip(M/.2, 0, 1)[..., None]
            base = est if base is None else base*tot+est*(1-tot) ; tot = a if q == 1 else np.maximum(tot, a)
        inl = has & ~keep & ~more & (np.linalg.norm(C-base, axis=2) < t)
    dev = np.linalg.norm(C-base, axis=2); dark = has & (dev > .16); L = label(dark | (keep & has & (dev > .16))); cnt = np.bincount(L.ravel(), minlength=G*G+1); big = dark & (cnt[L] > 900)   # rambut, bulu mata: biarkan
    ker = lambda M, r: blur(M.astype(float), r)
    guard = np.clip(ker(big, 2.5)*5, 0, 1); zone = 1-np.clip(ker(keep, 2)*1.6-.3, 0, 1); zone = zone*(1-guard)
    amt = 1-np.clip(ker(nose, 4), 0, 1); zone = np.maximum(zone*amt, np.clip(ker(more, 2), 0, 1)*(1-guard*(~more)))
    fu, fv = np.clip((u+E)/(2*E)*G-.5, 0, G-1.01), np.clip((E-v)/(2*E)*G-.5, 0, G-1.01); i, j = fu.astype(int), fv.astype(int); a, b = (fu-i)[:, None], (fv-j)[:, None]
    S = lambda M: (M[j, i]*(1-a)*(1-b)+M[j, i+1]*a*(1-b)+M[j+1, i]*(1-a)*b+M[j+1, i+1]*a*b)
    f = S(zone[..., None])*np.clip(wt/.25, 0, 1)[:, None]; tgt = S(base); d = np.linalg.norm(c-tgt, axis=1)[:, None]; top = min(b[1] for b in k['brows']); mid = ((u*900+450-mx)/250)**2+((450-v*900-(top+k['mb']+90)/2)/((k['mb']+90-top)/2+25))**2 < 1; mid |= more[gy, gx]; f = np.where(mid[:, None], f, f*np.clip((.2-d)/.06, 0, 1))   # di luar tengah wajah, kain dan rambut dibiarkan
    f = np.maximum(f, np.clip((.10-d)/.03, 0, 1)*S(blur(ekeep.astype(float), 1.5)[..., None])*np.clip(wt/.25, 0, 1)[:, None])   # bintik tipis di sekitar mata
    if MORE.get(n, {}).get('bintik'):                           # titik sebesar 1-2 piksel di tepi mata: pakai warna tengah tetangganya
        C3 = np.where(has[..., None], C, np.nan); med = np.nanmedian(np.stack([np.roll(C3, (p, q), (0, 1)) for p in range(-2, 3) for q in range(-2, 3)]), 0); eye = np.zeros((G, G), bool)
        for e in k['eyes']: eye |= rect(e, 0, 12)
        mt_ = med[gy, gx]; m = eye[gy, gx] & (np.linalg.norm(c-mt_, axis=1) > .12) & np.isfinite(mt_[:, 0]); c = np.where(m[:, None], mt_, c)
    soft = tgt+(c-tgt)*.25*np.clip(1-d/.06, 0, 1)   # sisakan sedikit tekstur halus
    new = paint(MORE.get(n, {}).get('cat', []), c+(soft-c)*f, tgt, u*900+450, 450-v*900); out = A.copy(); out[Y, X] = new; done = np.zeros((h, w), bool); done[Y, X] = (f[:, 0] > .3) | (np.abs(new-c).max(1) > .05); free = ~cover
    if 'timbul' in MORE.get(n, {}) or MORE.get(n, {}).get('sambungan'):                             # bagian yang menonjol dari kulit (bingkai kacamata, bulu mata, alis) diberi warnanya sendiri
        zt = {q: z[q] for q in ('F', 'uv', 'U', 'V')}; zt['w'] = np.clip(.5-z['rel'], .03, .97); zt['ex'] = np.zeros(len(z['U']), bool)
        P2, own2, _ = texels(zt, w, h); Y2, X2 = np.where(own2); u2, v2, r2 = P2[Y2, X2].T; x2, y2 = u2*900+450, 450-v2*900; c2 = out[Y2, X2]
        if MORE[n].get('sambungan'):                            # titik di sambungan tekstur yang terlewat ikut dicat
            m = ~own[Y2, X2] & (np.abs(r2-.5) < .1) & (np.abs(u2) < .4); i = np.clip(((u2+E)/(2*E)*G).astype(int), 0, G-1); j = np.clip(((E-v2)/(2*E)*G).astype(int), 0, G-1); e = c2.copy()
            c2[m] = paint(MORE[n]['cat'], c2[m], base[j[m], i[m]], x2[m], y2[m]); done[Y2, X2] |= np.abs(c2-e).max(1) > .05
        for o in MORE[n].get('timbul', []):
            q = o['kotak']; m = (x2 > q[0]) & (x2 < q[2]) & (y2 > q[1]) & (y2 < q[3]); t = np.clip((r2-.5-o['batas'])/.003+.5, 0, 1)*np.clip((c2.mean(1)-.14)/.08, 0, 1)*m
            if o.get('datar'): t = (r2-.5 < o['batas'])*(c2.mean(1) < .5)*m*1.   # goresan gelap di kulit
            c2 = c2+(np.array(o['warna'])/255-c2)*t[:, None]; done[Y2, X2] |= t > .3
        out[Y2, X2] = c2
    for _ in range(4):                                          # luberkan ke piksel kosong di tepi supaya warna lama tidak merembes
        N_ = sum(np.roll(done, q, (0, 1)) for q in ((1, 0), (-1, 0), (0, 1), (0, -1))); m = free & ~done & (N_ > 0)
        S_ = sum(np.roll(np.where(done[..., None], out, 0), q, (0, 1)) for q in ((1, 0), (-1, 0), (0, 1), (0, -1))); out[m] = S_[m]/N_[m][:, None]; done |= m
    for o in MORE.get(n, {}).get('piksel', []): x0, y0, x1, y1 = o['kotak']; out[y0:y1+1, x0:x1+1] = np.array(o['warna'])/255   # piksel tekstur langsung
    O = Image.fromarray((np.clip(out, 0, 1)*255+.5).astype(np.uint8)); os.makedirs('tmp/tek/baru', exist_ok=True); dst = 'tmp/tek/baru/'+os.path.basename(src)
    if mode != 'RGB': O = Image.merge(mode, list(O.split())+[im.split()[-1]]) if mode == 'RGBA' else O.convert(mode)
    O.save(dst, quality=97, subsampling=0) if dst.endswith('jpg') else O.save(dst, compress_level=6)
    o = out[Y, X]; C2 = np.stack([np.bincount(cell, o[:, q], G*G).reshape(G, G) for q in range(3)], 2)/np.maximum(N, 1)[..., None]
    Image.fromarray((np.clip(np.concatenate([np.where(has[..., None], C, .5), np.where(has[..., None], C2, .5), np.repeat(zone[..., None], 3, 2)], 1), 0, 1)*255).astype(np.uint8)).save(f'tmp/tek/{n}.jpg', quality=90); print('DONE', n, f'{100*(f > .5).mean():.0f}%', flush=True)

for n in sys.argv[1:]: run(n)
