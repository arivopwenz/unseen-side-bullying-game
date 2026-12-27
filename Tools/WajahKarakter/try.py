import sys
sys.path.insert(0, '.')
from rig import *

POSES = [('diam', {}), ('kedip', {'Kedip_L': 1, 'Kedip_R': 1}), ('setengah', {'Kedip_L': .5, 'Kedip_R': .5}), ('bicara A', {'MulutA': 1}),
         ('kaget O', {'MulutO': 1, 'MataLebar': 1, 'AlisNaik': 1}), ('bicara E', {'MulutE': 1}),
         ('senang', {'MataSenyum': 1, 'Senyum': 1, 'MulutA': .7, 'AlisNaik': .5}), ('marah', {'AlisMarah': 1, 'Cemberut': 1, 'Kedip_L': .2, 'Kedip_R': .2}),
         ('sedih', {'AlisSedih': 1, 'Cemberut': 1, 'Kedip_L': .3, 'Kedip_R': .3}), ('senyum', {'Senyum': 1})]


def prep(n):
    f = Face(n); f.sh = f.shapes(); f.mp, F_, uv = f.overlay(f.sh)
    me = bpy.data.meshes.new('mulut'); me.from_pydata([tuple(x) for x in f.mp['rest']], [], F_)
    f.mo = bpy.data.objects.new('mulut', me); bpy.context.scene.collection.objects.link(f.mo); ul = me.uv_layers.new()
    for l in me.loops: ul.data[l.index].uv = uv[l.vertex_index]
    m = bpy.data.materials.new('mulut'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage')
    t.image = bpy.data.images.load(os.path.abspath(f'atlas/{n}.png')); m.node_tree.links.new(t.outputs[0], m.node_tree.nodes['Principled BSDF'].inputs[0])
    m.node_tree.nodes.active = t; me.materials.append(m)
    for q in me.polygons: q.use_smooth = True
    return f


def pose(f, cb, raw=False):
    if f.k.get('closed') and not raw: cb = {**cb, 'MataBuka': max(0, 1-cb.get('Kedip_L', 0)-cb.get('MataSenyum', 0))}
    if f.k.get('openm') and not raw: cb = {**cb, 'MulutTutup': 1-max(cb.get('MulutA', 0), .7*cb.get('MulutO', 0), .5*cb.get('MulutE', 0))}
    dl = sum((f.sh[a]*b for a, b in cb.items() if a in f.sh), np.zeros((len(f.U), 3)))
    Q = np.stack([f.U+dl[:, 0], f.D+dl[:, 2], f.V+dl[:, 1]], 1)*f.w+f.c; W = np.array(f.o.matrix_world)
    f.o.data.vertices.foreach_set('co', ((Q-W[:3, 3])@np.linalg.inv(W[:3, :3]).T).ravel()); f.o.data.update()
    if hasattr(f, 'ln'):                                       # normal seperti di Unity: normal asli + perubahan akibat bentuk
        me = f.o.data; Wn = W[:3, :3]/np.linalg.norm(W[:3, :3], axis=0); li = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', li); T3 = li.reshape(-1, 3); A = Q[T3]; fn = np.cross(A[:, 1]-A[:, 0], A[:, 2]-A[:, 0]); g = np.zeros_like(Q)
        for j in range(3): np.add.at(g, T3[:, j], fn)
        g /= np.maximum(np.linalg.norm(g, axis=1), 1e-12)[:, None]
        if not hasattr(f, 'g0'): f.g0 = g
        n = f.ln+(g-f.g0)[li]; me.normals_split_custom_set((n/np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]@Wn).tolist())
    p = f.mp['rest'].copy()
    for a, b in cb.items():
        if a in f.mp: p += (f.mp[a]-f.mp['rest'])*b
    f.mo.data.vertices.foreach_set('co', (np.stack([p[:, 0], p[:, 2], p[:, 1]], 1)*f.w+f.c).ravel()); f.mo.data.update()


if __name__ == '__main__':
    for n in sys.argv[sys.argv.index('--')+1:]:
        f = prep(n); c = CAM[n]; camera((c['cx'], 0, c['cz']-.06*c['w']), c['w']*.82, 420)
        pose(f, {}, True)
        for i, (nm, cb) in enumerate(POSES): pose(f, cb); shot(f'try/{n}_{i}.png')
        print('DONE', n, len(f.U), len(f.splits), int(f.live.sum()), int(f.excl.sum()), flush=True)
