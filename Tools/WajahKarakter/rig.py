# Bentuk wajah (shape key) dari mesh asli. Koordinat kerja: u kanan, v atas, d kedalaman, dibagi lebar foto wajah.
import sys
sys.path.insert(0, '.')
from collections import deque
from common import *
from marks import K, CAM

G, EXT = 300, .56
OPEN = {'MulutA': (.062, .008, .78, 2.2), 'MulutO': (.048, .010, .46, 2), 'MulutE': (.030, .008, .90, 2.6)}  # turun, naik, lebar, bentuk


def blur(a, s):
    r = int(3*s)+1
    k = np.exp(-.5*(np.arange(-r, r+1)/s)**2); k /= k.sum()
    for ax in (0, 1):
        a = np.apply_along_axis(lambda m: np.convolve(np.pad(m, r, mode='edge'), k, 'valid'), ax, a)
    return a


def ss(t):
    t = np.clip(t, 0, 1)
    return t*t*(3-2*t)


def pixels(path):
    im = bpy.data.images.load(os.path.abspath(path), check_existing=True)
    a = np.empty(im.size[0]*im.size[1]*4, np.float32); im.pixels.foreach_get(a)
    return a.reshape(im.size[1], im.size[0], 4)[:, :, :3]


def flood(M, cy, cx):
    seen = np.zeros(M.shape, bool); q = deque([(cy, cx)]); seen[cy, cx] = True
    while q:
        y, x = q.popleft()
        for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            yy, xx = y+a, x+b
            if 0 <= yy < M.shape[0] and 0 <= xx < M.shape[1] and M[yy, xx] and not seen[yy, xx]:
                seen[yy, xx] = True; q.append((yy, xx))
    return seen


class Face:
    def __init__(s, n):
        s.n = n; s.k = K[n]
        s.o, s.arm, P, s.H, s.hp, s.top = load(n)
        c = CAM[n]; s.w = c['w']; s.c = np.array([c['cx'], 0, c['cz']])
        s.n0 = len(P); s.splits = []; P = s.dice(P) if len(P) < 70000 else P
        s.geser = np.zeros_like(P)                             # titik mesh yang mencuat digeser (noda.json 'geser': x, y, x baru, y baru)
        for x, y, x2, y2 in (json.load(open('noda.json')).get(n, {}) if os.path.exists('noda.json') else {}).get('geser', []):
            Q = (P-s.c)/s.w; X, Y = Q[:, 0]*900+450, 450-Q[:, 2]*900; i = np.where(np.hypot(X-x, Y-y) < 1.6)[0]; i = i[Q[i, 1] < Q[i, 1].min()+.02]
            j = np.argsort(np.where(Q[:, 1] < Q[i, 1].min()+.05, np.hypot(X-x2, Y-y2)+1e3*np.isin(np.arange(len(P)), i), 1e9))[:3]; g = 1/(np.hypot(X-x2, Y-y2)[j]+.1)
            s.geser[i] = np.array([(x2-450)/900*s.w+s.c[0], (P[j, 1]*g).sum()/g.sum(), (450-y2)/900*s.w+s.c[2]])-P[i]; print('geser', n, len(i))
        P = P+s.geser; Q = (P-s.c)/s.w; s.U, s.V, s.D = Q[:, 0], Q[:, 2], Q[:, 1]
        me = s.o.data; W = np.array(s.o.matrix_world)[:3, :3]; W = W/np.linalg.norm(W, axis=0)
        N = np.empty(len(P)*3); me.vertices.foreach_get('normal', N); s.N = N.reshape(-1, 3)@W.T
        uv = np.empty(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
        li = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', li)
        vu = np.zeros((len(P), 2)); vu[li] = uv
        px = pixels(R+'Model/'+T[n]); h, w = px.shape[:2]
        s.C = px[np.clip(vu[:, 1] % 1*h, 0, h-1).astype(int), np.clip(vu[:, 0] % 1*w, 0, w-1).astype(int)]
        s.pre()

    def dice(s, P):
        """Padatkan segitiga di mata, alis, dan mulut (mesh ringan) dengan membelah rusuk terpanjang."""
        import heapq
        me = s.o.data; assert all(len(p.vertices) == 3 for p in me.polygons), 'mesh harus segitiga'
        F = np.empty(len(me.polygons)*3, int); me.polygons.foreach_get('vertices', F)
        uv = np.empty(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv', uv); W = np.array(s.o.matrix_world); Wn = W[:3, :3]/np.linalg.norm(W[:3, :3], axis=0)
        cn = np.empty(len(me.loops)*3); me.corner_normals.foreach_get('vector', cn); uv = np.concatenate([uv.reshape(-1, 3, 2), (cn.reshape(-1, 3)@Wn.T).reshape(-1, 3, 3)], 2)
        _, a, inv = np.unique(np.round(P/s.w, 6), axis=0, return_index=True, return_inverse=True); F = a[inv.ravel()][F].reshape(-1, 3)   # titik kembar disatukan
        ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]); F, uv = F[ok], uv[ok]   # segitiga kosong dibuang
        k = s.k; R_ = []
        def add(x0, y0, x1, y1, t): a_, t_ = s.px(x0, y0); c_, b_ = s.px(x1, y1); R_.append((a_, c_, b_, t_, t))
        for e, b in zip(k['eyes'], k['brows']): add(e[0]-25, b[1]-15, e[2]+25, e[3]+25, .012); add(b[0]-30, b[1]-70, b[2]+30, b[3]+20, .016); add(e[0]-30, e[3], e[2]+30, e[3]+130, .024)
        add(k['ml'][0]-50, k['mt']-45, k['mr'][0]+50, k['mb']+70, .013); add(k['ml'][0]-90, k['mt']-80, k['mr'][0]+90, k['mb']+170, .026)
        add(110, 300, 790, 900, .034)                          # seluruh wajah, supaya cahaya tidak bergaris segitiga
        Q = [tuple(q) for q in (P-s.c)/s.w]
        Nn = np.zeros_like(P); ph = k.get('phong', 0)
        for j in range(3): np.add.at(Nn, F[:, j], uv[:, j, 2:])
        Nn = [tuple(q) for q in Nn/np.maximum(np.linalg.norm(Nn, axis=1), 1e-12)[:, None]]
        def curve(a, b):
            """Titik baru mengikuti lengkung permukaan (Phong), bukan dataran segitiga."""
            p, q, m, n = (np.array(x) for x in (Q[a], Q[b], Nn[a], Nn[b])); c = (p+q)/2; n2 = m+n; Nn.append(tuple(n2/max(np.linalg.norm(n2), 1e-9)))
            d = -.5*ph*(m*np.dot(c-p, m)+n*np.dot(c-q, n)) if ph and np.dot(m, n) > .3 else 0*c; L, g = np.linalg.norm(p-q), np.linalg.norm(d); d = d*min(1, .12*L/max(g, 1e-12)); return c+d, d
        s.bulge = []; T_ = [tuple(map(int, f)) for f in F]; Uv = [tuple(map(tuple, u)) for u in uv]; E = {}; dead = set()
        def ek(a, b): return (a, b) if a < b else (b, a)
        def length(a, b): p, q = Q[a], Q[b]; return ((p[0]-q[0])**2+(p[1]-q[1])**2+(p[2]-q[2])**2)**.5
        def need(a, b):
            p, q = Q[a], Q[b]; mx, mz = (p[0]+q[0])/2, (p[2]+q[2])/2; t = min([r[4] for r in R_ if r[0] < mx < r[1] and r[2] < mz < r[3]], default=9)
            L = sum((x-y)**2 for x, y in zip(p, q))**.5; return L/t if L > t else 0
        def front(f): p, q, r = (Q[i] for i in f); return (q[2]-p[2])*(r[0]-p[0])-(q[0]-p[0])*(r[2]-p[2]) < 0
        H = []; fr = {}
        def reg(i):
            f = T_[i]; ok = front(f)
            for j in range(3):
                e = ek(f[j], f[(j+1) % 3]); E.setdefault(e, []).append(i)
                if ok and e not in fr:
                    n = need(*e); fr[e] = n
                    if n: heapq.heappush(H, (-n, e))
        for i in range(len(T_)): reg(i)
        while H:
            pr, e0 = heapq.heappop(H); e = e0
            if not any(i not in dead for i in E.get(e, [])): continue
            while True:                                        # belah rusuk terpanjang dulu supaya segitiga tidak makin pipih
                l0 = length(*e); up_ = None
                for i in E[e]:
                    if i in dead: continue
                    for j in range(3):
                        o = ek(T_[i][j], T_[i][(j+1) % 3]); lo_ = length(*o)
                        if lo_ > l0*1.0001: up_, l0 = o, lo_
                if up_ is None: break
                e = up_
            if e != e0: heapq.heappush(H, (pr, e0))
            a, b = e; ts = [i for i in E.pop(e, []) if i not in dead]
            c = len(Q); cp, d = curve(a, b); Q.append(tuple(map(float, cp))); s.bulge.append(d); s.splits.append((a, b))
            for i in ts:
                f, u = T_[i], Uv[i]; j = next(j for j in range(3) if ek(f[j], f[(j+1) % 3]) == (a, b)); p, q, r = f[j], f[(j+1) % 3], f[(j+2) % 3]; up, uq, ur = u[j], u[(j+1) % 3], u[(j+2) % 3]
                um = tuple((x+y)/2 for x, y in zip(up, uq)); dead.add(i)
                for nf, nu in (((p, c, r), (up, um, ur)), ((c, q, r), (um, uq, ur))): T_.append(nf); Uv.append(nu); reg(len(T_)-1)
        keep = [i for i in range(len(T_)) if i not in dead]; P = np.array(Q)*s.w+s.c; L = (P-W[:3, 3])@np.linalg.inv(W[:3, :3]).T
        me.clear_geometry(); me.from_pydata(L.tolist(), [], [T_[i] for i in keep]); s.o.modifiers.clear(); s.o.vertex_groups.clear()
        al = np.array([Uv[i] for i in keep]).reshape(-1, 5); s.ln = al[:, 2:]/np.maximum(np.linalg.norm(al[:, 2:], axis=1), 1e-9)[:, None]; me.uv_layers.new().data.foreach_set('uv', al[:, :2].ravel()); me.polygons.foreach_set('use_smooth', [True]*len(keep)); me.update(); return P

    def px(s, x, y): return (x-450)/900, (450-y)/900

    def grid(s, sel, smooth):
        from mathutils.bvhtree import BVHTree
        if not hasattr(s, 'F'):
            me = s.o.data; me.calc_loop_triangles(); F = np.empty(len(me.loop_triangles)*3, int); me.loop_triangles.foreach_get('vertices', F); s.F = F.reshape(-1, 3)
        ids, F = np.unique(s.F[sel[s.F].all(1)], return_inverse=True); F = F.reshape(-1, 3); y0 = float(s.D[sel].min())-.1
        t = BVHTree.FromPolygons(np.stack([s.U, s.D, s.V], 1)[ids].tolist(), F.tolist()); g = np.full((G, G), np.inf); c = (np.arange(G)+.5)*2*EXT/G-EXT
        for j in range(G):                                     # permukaan terdepan, dipindai dari depan
            for i in range(G):
                h = t.ray_cast((c[i], y0, c[j]), (0, 1, 0))
                if h[0]: g[j, i] = h[0][1]
        m = np.isfinite(g).astype(float); g[~np.isfinite(g)] = 0; out = tot = None
        for sg in (smooth, smooth*2.5, smooth*7, smooth*22):
            a, b = blur(g*m, sg), blur(m, sg); est = a/np.maximum(b, 1e-9); c = np.clip(b/.25, 0, 1)
            if out is None: out, tot = est, c
            else: out = np.where(b > 1e-6, out*tot+est*(1-tot), out); tot = np.maximum(tot, c)
        return out

    def samp(s, g, u, v):
        x = np.clip((u+EXT)/(2*EXT)*G-.5, 0, G-1.001); y = np.clip((v+EXT)/(2*EXT)*G-.5, 0, G-1.001)
        i, j = x.astype(int), y.astype(int); a, b = x-i, y-j
        return g[j, i]*(1-a)*(1-b)+g[j, i+1]*a*(1-b)+g[j+1, i]*(1-a)*b+g[j+1, i+1]*a*b

    def pre(s):
        k = s.k; box = (np.abs(s.U) < EXT*.98) & (np.abs(s.V) < EXT*.98)
        cu, cv = s.px((k['ml'][0]+k['mr'][0])/2, (max(e[3] for e in k['eyes'])+k['mc'])/2)
        near = box & (np.abs(s.U-cu) < .12) & (np.abs(s.V-cv) < .03) & (s.N[:, 1] < -.05)
        front = np.percentile(s.D[near], 20); inb = box & (s.N[:, 1] < -.05) & (s.D < front+.32)
        nc = s.C[near]; s.skin = np.median(nc[nc.mean(1) > .4] if (nc.mean(1) > .4).mean() > .1 else nc, 0); isk = np.linalg.norm(s.C-s.skin, axis=1) < .27
        S0 = s.grid(inb & isk, 3); p = s.samp(S0, s.U, s.V)-s.D
        s.excl = box & ~isk & (p > k.get('pt', .020))          # rambut, kacamata, kumis: tidak ikut bergerak
        def zone(x0, y0, x1, y1):
            a, t = s.px(x0, y0); c, b = s.px(x1, y1); return box & (s.U > a) & (s.U < c) & (s.V > b) & (s.V < t)
        s.p = p; s.keepbrows()
        if 'browline' in k:                                    # alis yang menempel ke bingkai kacamata
            for x0, yt, x1, yb in k['brows']: s.excl &= ~zone(x0-14, yt-25, x1+14, k['browline'])
        kumis = zone(*k['kumis']) & s.excl if 'kumis' in k else np.zeros(len(s.U), bool); s.excl &= ~kumis
        ez = np.zeros(len(s.U), bool)                          # iris dan bibir selalu ikut bergerak
        for x0, yt, x1, yb in k['eyes']: g = 0 if k.get('kaca') else 7; ez |= zone(x0-g, yt-g, x1+g, yb+g)
        mz = (zone(k['ml'][0]-20, k['mt']-10, k['mr'][0]+20, k['mb']+25) | zone(k['ml'][0]-60, k['mb'], k['mr'][0]+60, k['mb']+170)) & ~kumis; s.kumis = kumis
        if 'dahi' in k: ez |= zone(*k['dahi'])
        s.excl &= ~(ez | mz)
        if k.get('kaca'):                                      # bingkai kacamata diam walau menempel di pipi
            br = np.zeros(len(s.U), bool)
            for x0, yt, x1, yb in k['brows']: br |= zone(x0-14, yt-25, x1+14, k.get('browline', yb+3))
            s.excl |= box & (s.C.mean(1) < .2) & ~ez & ~br & ~kumis & (s.V > s.px(0, k['mt']-60)[1])
        ok = inb & ~s.excl & ~kumis & ((p < .05) | isk)
        s.S = s.grid(ok, 3.2); s.SS = blur(s.S, 9)             # SS: permukaan halus untuk alis dan mulut
        s.rel = s.D-s.samp(s.S, s.U, s.V)
        gy, gx = np.gradient(s.SS, 2*EXT/G); s.face = ss((1/np.sqrt(1+blur(gx, 3)**2+blur(gy, 3)**2)-.42)/.3)   # tepi wajah yang membelok ke samping tidak digeser
        s.live = box & ~s.excl & ((np.abs(s.rel) < .1) | kumis | (mz & (np.abs(s.rel) < .16)))
        s.eyes = [s.shut(e) for e in k['eyes']] if k.get('closed') else [s.outline(e) for e in k['eyes']]

    def tidy(s):
        """Arah cahaya kulit wajah yang halus: rata-rata normal kulit di sekitarnya (radius r), hidung lebih tajam. Hasil: normal, bobot 0..1."""
        k = s.k; box = (np.abs(s.U) < EXT*.98) & (np.abs(s.V) < EXT*.98); isk = np.linalg.norm(s.C-s.skin, axis=1) < .27
        x0, x1 = k['ml'][0], k['mr'][0]; mu, mv = s.px((x0+x1)/2, k['mc']); nv = s.px(0, (max(e[3] for e in k['eyes'])+k['mc'])/2)[1]
        def zone(x0, y0, x1, y1):
            a, t = s.px(x0, y0); c, b = s.px(x1, y1); return box & (s.U > a) & (s.U < c) & (s.V > b) & (s.V < t)
        mouth = zone(x0-30, k['mt']-18, x1+30, k['mb']+22) & ~s.kumis
        eyes = np.zeros(len(s.U), bool)
        for a, b, c, d in k['eyes']: eyes |= zone(a-4, b-4, c+4, d+4)
        if k.get('kaca'): eyes[:] = False
        front = s.N[:, 1] < .7
        ok = box & front & ~s.excl & ~s.kumis & (s.D < s.samp(s.S, s.U, s.V)+.35) & (isk | mouth | eyes | ((np.abs(s.rel) < .012) & (s.C.mean(1) > .3)))
        spot = np.zeros(len(s.U), bool)                         # noda di noda.json: ikut dihaluskan walau warnanya bukan kulit
        for r in (json.load(open('noda.json')).get(s.n, {}) if os.path.exists('noda.json') else {}).get('kulit', []): spot |= zone(*r) & front & (np.abs(s.rel) < .03)
        hid = box & front & ~s.excl & ~s.kumis & (((s.U-mu)/.085)**2+((s.V-nv)/.075)**2 < 1) & (np.abs(s.rel) < .16) & (('kumis' not in k) | (s.C.mean(1) > .3)); ok |= hid; ok |= spot   # lubang dan bawah hidung ikut halus
        if k.get('kain'):                                       # kerudung pucat mirip warna kulit: bedakan dari rona, bukan terang; lipatannya dibiarkan
            inner = eyes | mouth | hid
            for a, b, c, d in k['brows']: inner |= zone(a-6, b-6, c+6, d+6)
            ok &= inner | (s.C[:, 0]-s.C[:, 2] > k['kain']*(s.skin[0]-s.skin[2]))
        src = ok & isk & ~mouth & (np.abs(s.rel) < .06)
        F = s.F; E = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); E = E[ok[E].all(1)]; E = np.unique(np.sort(E, 1), axis=0)
        Q = np.stack([s.U, s.D, s.V], 1); L2 = np.maximum(((Q[E[:, 0]]-Q[E[:, 1]])**2).sum(1), 1e-7); i, j = np.concatenate([E[:, 0], E[:, 1]]), np.concatenate([E[:, 1], E[:, 0]]); L2 = np.concatenate([L2, L2])
        nn = len(s.U); deg = max(np.bincount(i, minlength=nn)[ok].mean(), 1); d = np.where(src, 1., .002)
        def soft(r):
            """Selesaikan (d + r*r*L) n = d*n0 dengan gradien konjugat."""
            c = r*r*2/(deg*L2); dg = d+np.bincount(i, c, nn); A = lambda x: dg*x-np.bincount(i, c*x[j], nn); out = []
            for q in range(3):
                b = d*s.N[:, q]; x = s.N[:, q].copy(); g = b-A(x); z = g/dg; h = z.copy(); gz = g@z; stop = 1e-6*np.linalg.norm(b)
                for _ in range(400):
                    if np.linalg.norm(g) < stop: break
                    Ah = A(h); al = gz/(h@Ah); x += al*h; g -= al*Ah; z = g/dg; g2 = g@z; h = z+g2/gz*h; gz = g2
                out.append(x)
            n = np.stack(out, 1); return n/np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
        big, small = soft(k.get('halus', .085)), soft(.012)
        nose = np.exp(-((s.U-mu)/.075)**2-((s.V-nv)/.07)**2); m = (np.clip(1.25*nose, 0, 1)*k.get('hidung', 1)*ss((s.V-s.px(0, k['mt']-18)[1])/.035))[:, None]   # memudar sebelum garis mulut
        n = big*(1-m)+small*m; n /= np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
        w = ok*ss((s.V-(mv-.30))/.10)*ss((EXT*.95-np.maximum(np.abs(s.U), np.abs(s.V)))/.05)*ss((.5-big[:, 1])/.4)
        w[~mouth & ~hid & (np.abs(s.rel) > .07)] = 0
        return n, w

    def keepbrows(s):
        """Pulau kecil di kotak alis adalah alis, bukan rambut."""
        me = s.o.data; E = np.empty(len(me.edges)*2, int); me.edges.foreach_get('vertices', E); E = E.reshape(-1, 2)
        E = E[s.excl[E].all(1)]; lab = np.arange(len(s.U))
        while True:
            m = np.minimum(lab[E[:, 0]], lab[E[:, 1]]); n = lab.copy(); np.minimum.at(n, E[:, 0], m); np.minimum.at(n, E[:, 1], m); n = n[n]
            if (n == lab).all(): break
            lab = n
        for x0, yt, x1, yb in s.k['brows']:
            a, t = s.px(x0-14, yt-14); c, b = s.px(x1+14, yb+14); inside = (s.U > a) & (s.U < c) & (s.V > b) & (s.V < t)
            out = np.zeros(len(lab), bool); out[lab[s.excl & ~inside]] = True
            s.excl &= ~(inside & (~out[lab] | (s.p < s.k.get('browp', .045))))

    def outline(s, e):
        """Kelopak atas dan bawah sebagai fungsi u, dibaca dari mata yang tergambar."""
        im = pixels(f'look/{s.n}_face.png')[::-1]; x0, yt, x1, yb = e; m = 5
        sk = np.median(im[yb+6:yb+18, x0+20:x1-20].reshape(-1, 3), 0)
        M = np.linalg.norm(im[yt-m:yb+m, x0:x1+1]-sk, axis=2) > .22
        seen = flood(M, (yb-yt)//2+m, (x1-x0)//2)
        cols = [x for x in range(M.shape[1]) if seen[:, x].any()]
        t = np.array([(np.where(seen[:, x])[0][0], np.where(seen[:, x])[0][-1]) for x in cols], float)
        u, _ = s.px(np.array(cols)+x0, 0); up = s.px(0, t[:, 0]+yt-m)[1]; lo = s.px(0, t[:, 1]+yt-m)[1]
        z = (u-u.mean())/((u[-1]-u[0])/2); good = t[:, 0] > m-3; n = 6 if good.mean() > .97 else 3   # kolom yang bocor ke alis tidak dipakai
        up, lo = np.polyval(np.polyfit(z[good], up[good], n), z), np.polyval(np.polyfit(z, lo, 6), z)
        lift = np.zeros(len(up))                               # bulu mata di atas garis kelopak ikut dihitung
        for j, (x, v) in enumerate(zip(cols, up)):
            y = int(450-v*900); c = np.linalg.norm(im[max(0, y-16):y+1, x+x0]-sk, axis=1)[::-1] > .3; run = len(c) if c.all() else int(np.argmin(c)); lift[j] = run if run < 15 else 0
        w = max(2, len(lift)//14); g = np.pad(lift, w, mode='edge'); lift = np.array([g[i:i+2*w+1].max() for i in range(len(lift))])
        up = up+np.convolve(np.pad(lift, w, mode='edge'), np.ones(2*w+1)/(2*w+1), 'valid')/900
        gap = []                                               # jarak kulit kosong di atas kelopak
        for x, v in zip(cols, up):
            y = int(450-v*900)-4; c = np.linalg.norm(im[max(0, y-90):y, x+x0]-sk, axis=1)[::-1] > .3
            gap.append((np.argmax(c) if c.any() else 90)/900)
        w = max(3, len(gap)//10); g = np.pad(np.array(gap), w, mode='edge'); gap = np.array([g[i:i+2*w+1].min() for i in range(len(gap))])
        gap = np.convolve(np.pad(gap, w, mode='edge'), np.ones(2*w+1)/(2*w+1), 'valid')
        lum = im[yt-m:yb+m, x0:x1+1].mean(2); th = []
        for x, (a, b) in zip(cols, t.astype(int)):
            a2 = int(max(0, 450-up[len(th)]*900-(yt-m))); dk = lum[a2:b, x] < .33; a2 += int(np.argmax(dk)) if dk[:14].any() else 0; c = lum[a2:b, x] > .33; th.append(((np.argmax(c) if c.any() else b-a2)+a2)/900+up[len(th)]-.5+(yt-m)/900)
        hh = np.percentile(up-lo, 95); th = np.clip(np.array(th), .035*hh, .2*hh); w = max(3, len(th)//8)
        th = np.convolve(np.pad(th, w, mode='edge'), np.ones(2*w+1)/(2*w+1), 'valid')
        mid = (up+lo)/2; bad = up < lo; up[bad] = lo[bad] = mid[bad]
        return dict(u=u, up=up, lo=lo, th=th, gap=np.maximum(gap, .006), h=float(np.percentile(up-lo, 95)), um=(u[0]+u[-1])/2, hw=(u[-1]-u[0])/2)

    def shut(s, e):
        a, t = s.px(e[0], e[1]); c, b = s.px(e[2], e[3]); u = np.linspace(a, c, 9); o = np.ones(9)
        return dict(u=u, up=o*(t+.012), lo=o*b, th=o*.01, gap=o*.03, h=t-b, um=(a+c)/2, hw=(c-a)/2)

    def lids(s, e, U):
        return np.interp(U, e['u'], e['up']), np.interp(U, e['u'], e['lo']), np.clip(1-(np.abs(U-e['um'])-e['hw'])/.03, 0, 1)

    def finish(s, u2, v2, extra=0, S=None):
        """Gerakan di bidang wajah; kedalaman mengikuti permukaan wajah di tempat baru."""
        extra = np.broadcast_to(extra, s.U.shape)
        a = s.live & ((np.abs(u2-s.U) > 1e-5) | (np.abs(v2-s.V) > 1e-5) | (np.abs(extra) > 1e-5))
        S = s.SS if S is None else S; dd = s.samp(S, u2, v2)-s.samp(S, s.U, s.V)
        lim = .9*np.hypot(u2-s.U, v2-s.V); dd = np.clip(dd, -lim, lim)+extra
        return np.stack([np.where(a, x, 0) for x in (u2-s.U, v2-s.V, dd)], 1)

    def close(s, i, happy=False):
        e = s.eyes[i]; U, V = s.U, s.V; up, lo, o = s.lids(e, U); h = up-lo; tp = np.clip(h/e['h'], 0, 1)
        b = np.interp(U, e['u'], e['th'])*np.sqrt(tp); x = np.clip((U-e['um'])/e['hw'], -1, 1)
        if happy:
            ca = np.interp(U, [e['u'][3], e['u'][-4]], [(e['up'][j]+e['lo'][j])/2 for j in (3, -4)])
            yc = np.clip(ca-.06*e['h']+.35*e['h']*(1-x*x), lo, np.maximum(up-b, lo))
        else: yc = lo+.2*h
        gap = np.minimum(np.interp(U, e['u'], e['gap']), .8*e['h']); gl = (s.k.get('gl', .95) if happy else .55)*e['h']
        s1, s2 = up-b-yc, yc-lo; act = o > 0; v2 = V.copy(); ex = np.zeros_like(V)
        a = act & (V >= up-b) & (V < up+gap)                    # kulit kelopak turun
        v2 = np.where(a, V-s1*(1-ss((V-up)/gap)), v2); ex = np.where(a, -.004*(1-np.clip((V-up)/gap, 0, 1))*tp, ex)
        c = act & (V < up-b) & (V > lo); t = np.clip((V-lo)/np.maximum(up-b-lo, 1e-5), 0, 1)
        v2 = np.where(c, yc-.004*(1-t)*tp, v2); ex = np.where(c, .035*np.sin(np.pi*t)*tp, ex)   # bola mata terlipat ke dalam
        l = act & (V <= lo) & (V > lo-gl); v2 = np.where(l, V+s2*(1-ss((lo-V)/gl)), v2)
        return s.finish(U, V+(v2-V)*o, ex*o, s.S)

    def wide(s, i):
        e = s.eyes[i]; up, lo, o = s.lids(e, s.U); h = np.maximum(up-lo, 1e-5)
        gap = np.minimum(np.interp(s.U, e['u'], e['gap']), .8*e['h'])
        d = np.where(s.V > up, (1-ss((s.V-up)/gap))*np.minimum(.10*h, .6*gap), np.where(s.V < lo, -(1-ss((lo-s.V)/(.4*e['h'])))*.04*h, -.04*h+(np.minimum(.10*h, .6*gap)+.04*h)*(s.V-lo)/h))
        return s.finish(s.U, s.V+d*o, 0, s.S)

    def brow(s, i, kind):
        x0, yt, x1, yb = s.k['brows'][i]; a, c = s.px(x0, 0)[0], s.px(x1, 0)[0]; top, bot = s.px(0, yt)[1], s.px(0, yb)[1]
        inner, outer = (c, a) if i == 0 else (a, c); t = np.clip((s.U-inner)/(outer-inner), -.2, 1.2); m = .055
        sg = np.sign(outer-inner); e = s.eyes[i]; cl = min(.08, (s.px(0, s.k.get('atap', 0))[1]-top)); f = s.k.get('bup', 1)
        side = np.maximum(np.abs(s.U-e['um'])-e['hw'], 0); lid = np.interp(s.U, e['u'], e['up'])-side; room = np.maximum(np.interp(s.U, e['u'], e['gap']), .012)+side*1.3   # kelopak tidak ikut tertarik
        if s.k.get('kaca'): lid, room = s.px(0, min(yb, s.k.get('browline', yb))+5)[1], .018
        W = ss((s.U-(a-m))/m)*ss(((c+m)-s.U)/m)*ss((s.V-lid)/room)*ss((top+cl-s.V)/cl)*s.samp(s.face, s.U, s.V)
        dv, du = {'up': (.045-.008*t, 0*t), 'angry': (-.036+.05*t, -.012*sg*(1-t)), 'sad': (.036-.055*t, -.006*sg*(1-t))}[kind]
        dv = np.where(dv > 0, dv*f, np.maximum(dv, -(room+.014)))
        return s.finish(s.U+W*du, s.V+W*dv)

    def mouthframe(s, U):
        a, ya = s.px(*s.k['ml']); b, yb = s.px(*s.k['mr']); m, hw = (a+b)/2, (b-a)/2; x = (U-m)/hw
        ends = ya+(yb-ya)*np.clip((x+1)/2, 0, 1); cy = s.px(0, s.k['mc'])[1]
        return x, ends+(cy-(ya+yb)/2)*(1-np.clip(x*x, 0, 1)), m, hw

    def corners(s, U, V, dv, du):
        x, ln, m, hw = s.mouthframe(U); ax = np.abs(x); hw = max(hw, .06); far = np.exp(-np.clip((ax-1)*hw/.06, 0, 9)**2)
        w = far*np.exp(-((V-ln)/.075)**2); return np.clip(x, -1, 1)*du*w, dv*(1.2*np.clip(ax, 0, 1)**2-.25)*w

    def jaw(s, U, V, op, up, wd=.8, r=2.2):
        """Bibir bawah mengikuti bentuk rongga mulut; makin ke dagu makin lembut."""
        x, ln, m, hw = s.mouthframe(U); hw = max(hw, .075); q = np.abs(U-m)/(hw*wd); prof = (1-np.clip(q, 0, 1)**r)**(.5 if r <= 2 else .6)
        soft = np.exp(-np.clip(np.abs(U-m)/max(hw, .09), 0, 9)**2.6*.9)*.85; d = ln-V; k = ss(np.abs(d)/.075); wx = prof*(1-k)+soft*k; lip = (s.k['mb']-s.k['mc'])/900
        return -op*wx*np.where(d >= 0, 1-ss((d-lip)/.17), 0)+up*wx*np.where(d < 0, 1-ss(-d/.07), 0)

    def smile(s, a):
        du, dv = s.corners(s.U, s.V, .030*a, .014*a); return s.finish(s.U+du, s.V+dv)

    def pucker(s):
        x, ln, m, hw = s.mouthframe(s.U); w = np.exp(-(np.abs(x)/1.35)**4-((s.V-ln)/.06)**2)
        return s.finish(s.U-(s.U-m)*.38*w, s.V)

    def mopen(s, *a): return s.finish(s.U, s.V+s.jaw(s.U, s.V, *a)*s.samp(s.face, s.U, s.V))

    def closemouth(s):
        """Mulut yang tergambar terbuka ditutup jadi senyum rapat."""
        x, _, m, hw = s.mouthframe(s.U); a, ya = s.px(*s.k['ml']); b, yb = s.px(*s.k['mr']); q = 1-np.clip(x*x, 0, 1)
        base = ya+(yb-ya)*np.clip((x+1)/2, 0, 1); mid = (ya+yb)/2; V = s.V
        tp = base+(s.px(0, s.k['mt'])[1]-mid)*q; bt = base+(s.px(0, s.k['mb'])[1]-mid)*np.sqrt(q); lo = tp+(bt-tp)*.42
        bd = .007*np.sqrt(q); o = ss(1-(np.abs(x)-1)/.6); v2 = V.copy(); ex = 0*V
        t = np.clip((V-bt)/np.maximum(tp-bt, 1e-5), 0, 1)
        v2 = np.where((V > tp) & (V < tp+.11), V+(lo-tp)*(1-ss((V-tp)/.11)), v2)
        i = (V <= tp) & (V > bt+bd); v2 = np.where(i, lo-.001*(1-t), v2); ex = np.where(i, .03*np.sin(np.pi*t)*q, ex)
        v2 = np.where((V <= bt+bd) & (V > bt-.13), V+(lo-bt-bd)*(1-ss((bt-V)/.13)), v2)
        return s.finish(s.U, V+(v2-V)*o, ex*o)

    def shapes(s):
        z = np.zeros((len(s.U), 3)); k = s.k; cl, om = k.get('closed') or k.get('kaca'), k.get('openm'); r = {}
        r['Kedip_L'] = z if cl else s.close(0); r['Kedip_R'] = z if cl else s.close(1)
        r['MataSenyum'] = z if cl else s.close(0, True)+s.close(1, True); r['MataLebar'] = z if cl else s.wide(0)+s.wide(1)
        for nm, kd in (('AlisNaik', 'up'), ('AlisMarah', 'angry'), ('AlisSedih', 'sad')): r[nm] = s.brow(0, kd)+s.brow(1, kd)
        r['Senyum'] = s.smile(1); r['Cemberut'] = s.smile(-.5 if om else -1)
        r['MulutA'] = z if om else s.mopen(*OPEN['MulutA']); r['MulutO'] = z if om else s.pucker()+s.mopen(*OPEN['MulutO'])
        r['MulutE'] = z if om else s.mopen(*OPEN['MulutE']); r['MulutTutup'] = s.closemouth() if om else z
        return r

    def front(s, u, v, dl=None):
        """Kedalaman tepat di depan kulit yang sudah berubah bentuk (di bawah kumis)."""
        from mathutils.bvhtree import BVHTree
        if not hasattr(s, 'near'):
            s.near = s.D < s.samp(s.S, s.U, s.V)+.14; s.dk = s.kumis & (s.C.mean(1) < .3) & (s.V > s.mouthframe(s.U)[1]+.006)
            if s.k.get('kaca'): s.near &= ~(s.excl & (s.C.mean(1) < .2))
        m = s.near & (s.U > u.min()-.08) & (s.U < u.max()+.08) & (s.V > v.min()-.08) & (s.V < v.max()+.08); F = s.F[m[s.F].all(1) & ~s.dk[s.F].all(1)]
        Q = np.stack([s.U, s.D, s.V], 1)
        if dl is not None: Q = Q+dl[:, [0, 2, 1]]
        ids, F = np.unique(F, return_inverse=True); F = F.reshape(-1, 3); t = BVHTree.FromPolygons([tuple(x) for x in Q[ids]], [tuple(map(int, x)) for x in F]); base = s.samp(s.S, u, v); d = []
        for a, b, c in zip(u, v, base):
            h = t.ray_cast((a, c-.3, b), (0, 1, 0), .5); d.append(h[0][1] if h[0] and abs(h[0][1]-c) < .14 else c)
        return np.array(d)-.004

    def ahead(s, u, v, nx, ny, dl=None):
        """Seperti front, tetapi titik antar-kisi pun tidak tertembus kulit."""
        d = np.pad(s.front(u, v, dl).reshape(ny+1, nx+1), 1, mode='edge')
        return np.min([d[1+a:ny+2+a, 1+b:nx+2+b] for a in (-1, 0, 1) for b in (-1, 0, 1)], 0).ravel()-.001-s.k.get('depan', 0)

    def mouthpart(s, sh, nx=28, ny=8):
        """Rongga mulut kecil: gigi, lidah, gelap. Setinggi nol saat mulut tertutup."""
        x = np.linspace(-1, 1, nx+1); _, _, m, hw = s.mouthframe(np.zeros(1)); hw = max(hw, .075); tt = np.linspace(0, 1, ny+1)[:, None]; pos = {}
        for nm, (op, up, wd, r) in {'rest': (0, 0, .8, 2.2), **OPEN}.items():
            u = m+x*hw*wd*1.04; ln = s.mouthframe(u)[1]; prof = (1-np.abs(x)**r)**(.5 if r <= 2 else .6)
            g = .003 if op else 0; v = (ln+(up+g+(s.k.get('atas', 0) if op else 0))*prof)*(1-tt)+(ln-(op+g)*prof)*tt; u = np.broadcast_to(u, v.shape).ravel(); v = v.ravel()
            pos[nm] = np.stack([u, v, s.ahead(u, v, nx, ny, sh.get(nm))], 1)
        u, v, _ = pos['rest'].T
        for nm, a in (('Senyum', 1), ('Cemberut', -1)):
            du, dv = s.corners(u, v, .030*a, .014*a); pos[nm] = np.stack([u+du, v+dv, s.front(u+du, v+dv, sh[nm])], 1)
        return pos, nx, ny, np.array([(.5*i/nx, .5-.5*j/ny) for j in range(ny+1) for i in range(nx+1)])

    def lidpart(s, i, nx=24):
        """Kelopak tambahan untuk mata di balik kacamata: turun menutup bola mata, garis bulu mata di bawahnya."""
        e = s.eyes[i]; f = np.linspace(-1, 1, nx+1); u = e['um']+f*e['hw']*1.03; up = np.interp(u, e['u'], e['up'])+.003; lo = np.interp(u, e['u'], e['lo'])-.003; h = up-lo; q = np.sqrt(np.clip(1-f*f, 0, 1)); pos = {}
        T_ = np.array([0, .25, .5, .75, 1]); ny = 10; b = .010*q; vt = np.array([.03, .2, .4, .6, .74, .84, .86, .88, .91, .94, .97])
        def rows(y): return np.stack([up+(y+b/2-up)*t for t in T_]+[y-b/2, y-b/2-.0005]+[(y-b/2)*(1-t)+lo*t for t in (.25, .5, .75, 1)])
        um, vm = e['um'], float((up+lo).mean()/2); fit = lambda a, b_: np.stack([np.ones_like(a), a-um, b_-vm, (a-um)**2, (a-um)*(b_-vm), (b_-vm)**2], 1)
        gu, gv = (x.ravel() for x in np.meshgrid(np.linspace(-.92, .92, 24)*e['hw']+um, np.linspace(.08, .92, 14))); gv = np.interp(gu, e['u'], e['lo'])*(1-gv)+np.interp(gu, e['u'], e['up'])*gv
        fd = s.front(gu, gv); ok_ = np.ones(len(fd), bool)
        for _ in range(3): co = np.linalg.lstsq(fit(gu, gv)[ok_], fd[ok_], rcond=None)[0]; e_ = fit(gu, gv)@co-fd; ok_ = np.abs(e_) < 2.2*e_[ok_].std()+1e-6
        co[0] -= np.percentile(e_[ok_], 99)+.001                # kelopak mulus di depan bola mata
        def put(v): U_ = np.broadcast_to(u, v.shape).ravel(); v = v.ravel(); return np.stack([U_, v, fit(U_, v)@co], 1)
        pos['rest'] = put(np.broadcast_to(up, (ny+1, nx+1))); pos['Kedip_'+'LR'[i]] = put(rows(lo+.16*h)); ends = (up+lo)/2
        pos['MataSenyum'] = put(rows(np.clip(ends-.1*e['h']+.32*e['h']*(1-f*f), lo+b, up-b)))
        return pos, nx, ny, np.array([(.5+.5*(a+.5)/(nx+1), .5-.5*w) for w in vt for a in range(nx+1)])

    def eyepart(s, i, nx=30, ny=16):
        """Mata terbuka untuk karakter yang matanya tergambar tertutup; gambarnya dari karakter bergaya sama."""
        d = json.load(open(f"atlas/mata_{s.k['donor']}.json"))[i]; x0, yt, x1, yb = s.k['eyes'][i]; a, t = s.px(x0, yt); c, b = s.px(x1, yb)
        f = np.linspace(0, 1, nx+1); du = np.array(d['u']); dw = du[-1]-du[0]; sc = (c-a)/dw*s.k.get('ms', 1); g = du[0]+f*dw; up, lo = np.interp(g, du, d['up']), np.interp(g, du, d['lo']); cy = (up.max()+lo.min())/2
        um, vm = (a+c)/2, (t+b)/2+s.k.get('my', .012); u = um+(g-(du[0]+du[-1])/2)*sc; tt = np.linspace(0, 1, ny+1)[:, None]; G_ = (up*(1-tt)+lo*tt); v = vm+(G_-cy)*sc; U_ = np.broadcast_to(u, v.shape).ravel(); pos = {}
        im = pixels(f'look/{s.n}_face.png')[::-1]; sk = np.median(im[yb+8:yb+20, x0+20:x1-20].reshape(-1, 3), 0); arc = []   # garis mata tertutup yang tergambar
        for x in np.clip(450+u*900, x0+2, x1-2).astype(int):
            w = np.maximum(np.linalg.norm(im[yt-4:yb+4, x]-sk, axis=1)-.2, 0); arc.append((450-(yt-4+(w*np.arange(len(w))).sum()/w.sum()))/900 if w.sum() > .05 else np.nan)
        arc = np.array(arc); ok = np.isfinite(arc); arc = np.polyval(np.polyfit(f[ok], arc[ok], 4), f)
        def fit(u, v): return np.stack([np.ones_like(u), u-um, v-vm, (u-um)**2, (u-um)*(v-vm), (v-vm)**2], 1)
        fd = s.front(U_, v.ravel()); co = np.linalg.lstsq(fit(U_, v.ravel()), fd, rcond=None)[0]; co[0] -= np.percentile(fit(U_, v.ravel())@co-fd, 99)+s.k.get('mdepan', 0)   # bola mata mulus, tidak mengikuti lekuk kelopak tertutup
        put = lambda v: np.stack([U_, v.ravel(), fit(U_, v.ravel())@co], 1)
        pos['rest'] = put(np.broadcast_to(arc, v.shape)); pos['MataBuka'] = put(v)
        box = d['box']; uv = np.stack([(np.broadcast_to(g, v.shape).ravel()-box[0])/(box[2]-box[0]), (G_.ravel()-box[1])/(box[3]-box[1])], 1)*.5+[.5*i, .5]
        return pos, nx, ny, uv

    def overlay(s, sh):
        """Satu mesh kecil (mulut + kelopak/mata tambahan) dan gambarnya."""
        k = s.k; parts = [s.mouthpart(sh)] if not k.get('openm') else []
        parts += [s.lidpart(i) for i in (0, 1)] if k.get('kaca') else [s.eyepart(i) for i in (0, 1)] if k.get('closed') else []
        names = sorted({n for p in parts for n in p[0]}); pos = {n: np.concatenate([p[0].get(n, p[0]['rest']) for p in parts]) for n in names}; F = []; b = 0
        for _, nx, ny, uv in parts: F += [(b+j*(nx+1)+i, b+(j+1)*(nx+1)+i, b+(j+1)*(nx+1)+i+1, b+j*(nx+1)+i+1) for j in range(ny) for i in range(nx)]; b += len(uv)
        A = np.ones((1024, 1024, 4), np.float32); A[:512, :512, :3] = pixels('mulut.png')
        if k.get('kaca'):
            im = pixels(f'look/{s.n}_face.png')[::-1]; e = k['eyes'][0]; x = (k['eyes'][0][2]+k['eyes'][1][0])//2; sk = np.median(im[e[1]-60:e[1]-30, x-15:x+15].reshape(-1, 3), 0); w = 1-(np.arange(512)+.5)/512
            c = sk*(1-.10*np.clip(w/.74, 0, 1))[:, None]; c[(w > .74) & (w < .85)] = (.05, .04, .04); c[w >= .85] = sk; A[:512, 512:, :3] = c[:, None]
        if k.get('closed'): A[512:, :, :3] = np.concatenate([pixels(f"atlas/mata_{k['donor']}_{i}.png") for i in (0, 1)], 1)
        im = bpy.data.images.new('atlas', 1024, 1024); im.pixels.foreach_set(A.ravel()); im.filepath_raw = os.path.abspath(f'atlas/{s.n}.png'); im.file_format = 'PNG'; im.save()
        return pos, F, np.concatenate([p[3] for p in parts])
