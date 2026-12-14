"""Run with Blender 5.1 --background --factory-startup --python build.py."""
import bpy, math, random, numpy as np
from mathutils import Matrix, Vector, Euler
from pathlib import Path
from math import radians as rad
src=Path(__file__).resolve().parent
work=src.parents[2]/'Library'/'P3Workshop'
work.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=6
sc.cycles.use_denoising=True
sc.render.resolution_x=960
sc.render.resolution_y=860
sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new('Sky')
sc.world.color=(.65,.75,.9)
random.seed(15)
parts=[]
def group(name):
    global coll
    coll=bpy.data.collections.new(name)
    sc.collection.children.link(coll)
def pose(loc,rot=(0,0,0)):
    return Matrix.Translation(loc) @ Euler(tuple(map(rad,rot))).to_matrix().to_4x4()
base=Matrix.Identity(4)
import bmesh
def blank(cyl):
    bm=bmesh.new()
    if cyl: bmesh.ops.create_cone(bm,cap_ends=True,segments=10,radius1=.5,radius2=.5,depth=1)
    else: bmesh.ops.create_cube(bm,size=1)
    data=bpy.data.meshes.new('Base')
    bm.to_mesh(data)
    bm.free()
    return data
templates=[blank(False),blank(True)]
def part(name, loc, dim, swatch, edge=.012, rot=(0,0,0), cyl=False):
    ob=bpy.data.objects.new(name,templates[int(cyl)].copy())
    ob.data.transform(Matrix.Diagonal((*dim,1)))
    ob.matrix_world=base @ pose(loc,rot)
    if edge:
        m=ob.modifiers.new('Soft cut','BEVEL')
        m.width=min(edge,min(dim)*.34)
        m.segments=2 if edge>.015 else 1
        m.harden_normals=True
        m=ob.modifiers.new('Face normals','WEIGHTED_NORMAL')
        m.keep_sharp=True
    coll.objects.link(ob)
    parts.append((ob,swatch,dim))
    return ob
def peg(x,y,z,r=.016,side=False):
    part('Rivet',(x,y,z),(r*2,r*2,.009),10,.002,(0,90,0) if side else (90,0,0),True)
def beam(name,p,q,width,depth,swatch,edge=.009):
    a,b=Vector(p),Vector(q)
    ob=part(name,(a+b)*.5,(width,depth,(b-a).length),swatch,edge)
    ob.rotation_euler=(base.to_3x3() @ (b-a).to_track_quat('Z','Y').to_matrix()).to_euler()
def boarddeck(y,z,w,d,n,cols=(0,1,2),th=.09):
    for i in range(n):
        part('Papan jati',(0,y-d/2+(i+.5)*d/n,z-th/2),(w,d/n-.008,th),cols[i%len(cols)],.014)
def badge(x,y,z,size=1):
    part('Nomor inventaris',(x,y,z),(.30*size,.012,.105*size),14,.004)
def chevrons(y,z):
    for i in range(2):
        h=z+i*.104
        for side in (-1,1):
            part('Petunjuk naik',(.105*side,y,h),(.255,.018,.065),7,.006,(0,side*26,0))
def crate(x,y,z,w,d,h,shade):
    global base
    save=base
    base=save @ pose((x,y,z))
    part('Rangka peti',(0,0,h*.5),(w-.105,d-.105,h-.075),4,.012)
    for i in range(4):
        dz=.04+(i+.5)*(h-.08)/4
        for s in (-1,1):
            part('Peti sisi',(s*(w/2-.05),0,dz),(.047,d-.11,(h-.08)/4-.01),[shade,1,2,shade][i])
            part('Peti depan',(0,s*(d/2-.05),dz),(w-.1,.047,(h-.08)/4-.01),[1,shade,2,shade][i])
    for s in (-1,1):
        for j in (-1,1):
            part('Sudut peti',(s*(w/2-.065),j*(d/2-.065),h/2),(.123,.123,h),3)
            for zz in (.073,h-.073):
                part('Siku baja',(s*(w/2-.068),j*(d/2-.068),zz),(.135,.135,.095),6,.008)
                if j==-1: peg(s*(w/2-.068),-d/2-.003,zz)
        for zz in (.065,h-.065):
            part('Reng',(0,s*(d/2-.035),zz),(w-.24,.07,.119),0)
            part('Reng',(s*(w/2-.035),0,zz),(.07,d-.24,.119),0)
        beam('Penguat silang',(s*(w/2-.178),-d/2+.011,.148),(-s*(w/2-.178),-d/2+.011,h-.148),.112,.043,0)
        beam('Penguat samping',(s*(w/2-.018),-d/2+.176,.145),(s*(w/2-.018),d/2-.176,h-.145),.108,.048,0)
    base=save
def carton(x,y,z,w,d,h,rot=0):
    global base
    save=base
    base=save @ pose((x,y,z),(0,0,rot))
    part('Kardus arsip',(0,0,h*.5),(w,d,h),11,.016)
    part('Tutup arsip',(0,0,h-.044),(w+.018,d+.018,.09),12,.009)
    part('Lakban',(0,0,h/2),(.094,d+.024,h+.004),13,.004)
    part('Label',(w*.21,-d/2-.002,h*.44),(.16,.009,.074),14,.002)
    base=save
def chair(x,y,z,rot,paint=5):
    global base
    save=base
    base=save @ pose((x,y,z),rot)
    for s in (-1,1):
        for j in (-1,1):
            beam('Kaki kursi',(.32*s,.293*j,.032),(.254*s,.212*j,.59),.047,.047,paint)
            part('Karet kaki',(.319*s,.29*j,.042),(.061,.064,.083),9,.008)
        beam('Tiang sandaran',(.254*s,.21,.55),(.254*s,.337,1.188),.045,.044,paint)
        part('Pengikat kursi',(.26*s,0,.535),(.055,.50,.069),paint)
        part('Tutup sandaran',(.254*s,.336,1.187),(.05,.048,.041),9,.006)
        part('Batang bawah',(0,.224*s,.475),(.53,.052,.066),paint)
        part('Palang bawah',(s*.289,0,.224),(.034,.50,.038),paint)
    part('Dudukan kursi',(0,-.025,.61),(.681,.622,.075),1,.032)
    part('Lis kursi',(0,-.025,.575),(.665,.603,.035),3,.012)
    for i in range(2):
        part('Sandaran kursi',(0,.26+i*.029,.972+i*.151),(.706,.058,.145),i,.023,(-11,0,0))
        for s in (-1,1):
            peg(.252*s,.226+i*.029,.972+i*.151)
    base=save
def desk(y,floor,top,w,d,paint):
    h=top-floor
    for i in (-1,1):
        x=i*(w/2-.146)
        for j in (-1,1):
            yy=y+j*(d/2-.14)
            part('Kaki meja',(x,yy,floor+h*.46),(.089,.09,h*.92),paint)
            part('Sepatu karet',(x,yy,floor+.06),(.109,.109,.12),9)
            part('Klem kaki',(x,yy,top-.31),(.111,.111,.088),6)
            if j==-1:peg(x,yy-.058,top-.31,.024)
        part('Penopang bawah',(x,y,floor+.195),(.068,d-.26,.069),paint)
        part('Penopang meja',(x,y,top-.175),(.11,d-.145,.139),paint)
    part('Panel meja',(0,y+d*.39,top-.327),(w-.31,.069,.416),2)
    part('Rak buku',(0,y,top-.396),(w-.22,d-.268,.065),3)
    part('Rak depan',(0,y-d*.5+.123,top-.395),(w-.26,.072,.079),paint)
    part('Bingkai depan',(0,y-d/2+.098,top-.168),(w-.16,.092,.094),paint)
    part('Daun meja',(0,y,top-.065),(w,d,.13),1,.031)
    for i in (-1,1):
        part('Pelindung sudut',((w/2-.122)*i,y-d*.5+.03,top-.069),(.238,.081,.124),paint,.015)
        peg((w/2-.122)*i,y-d*.5-.016,top-.069)
    badge(.54,y-d*.5-.003,top-.064,.82)
    for i in range(5):
        part('Buku bekas',(-.55+random.uniform(-.035,.035),y-d/2+.47,top-.337+i*.038),(.42,.51,.035),[5,8,12,6,7][i],.005,(0,0,random.uniform(-7,7)))
    for i in range(3):
        part('Papan bekas',(.4,y-d/2+.535,top-.334+i*.056),(.77,.49,.054),i,.007,(0,0,random.uniform(-5,5)))
    part('Tanda',(0,y-d/2+.042,top-.256),(.61,.052,.323),6,.018)
    chevrons(y-d/2+.008,top-.304)
group('01 • Meja dan kursi')
# First landing, a double school desk on a short pallet.
for x in (-1.23,0,1.23):
    part('Balok palet',(x,-3.90,.068),(.18,1.74,.136),3)
boarddeck(-3.90,.205,2.81,1.81,6,th=.069)
desk(-3.90,.205,1.08,2.85,1.84,5)
carton(-.61,-4.155,.205,.84,.65,.456,-4)
carton(.42,-4.124,.205,.94,.64,.462,4)
group('02 • Peti dan meja')
for i in (-1,1):crate(.68*i,-1.995,0,1.35,1.80,1.095,2 if i<0 else 1)
boarddeck(-1.995,1.18,2.80,1.89,6,th=.085)
desk(-1.995,1.18,2.16,2.885,1.925,6)
carton(-.54,-2.32,1.18,.86,.68,.54,3)
carton(.57,-2.32,1.18,.99,.68,.54,-3)
group('03 • Tumpukan papan')
for i in (-1,1):crate(i*.694,0,0,1.38,1.95,1.14,1)
for i in (-1,1):crate(i*.688,0,1.14,1.36,1.94,1.08,2)
boarddeck(0,2.315,2.84,2.01,6,th=.095)
desk(0,2.315,3.24,2.88,2.02,5)
carton(.63,-.36,2.315,.83,.62,.50,4)
carton(-.6,-.41,2.315,.89,.57,.50,-4)
for x in (-.375,.375):
    part('Balok alas',(x,.15,3.291),(.105,.808,.102),3)
boarddeck(.15,3.445,1.032,.85,4,(0,1),.103)
group('04 • Kursi dan barang afkir')
chair(-1.033,-3.67,1.08,(0,0,11))
chair(-1.027,-3.74,2.375,(180,0,11),6)
chair(1.05,-2.18,2.16,(0,0,-14))
chair(-1.02,.13,3.24,(0,0,18))
chair(-1.02,.07,4.536,(180,0,18),6)
carton(.956,.465,3.24,.716,.78,.51,-6)
carton(.963,.48,3.75,.635,.69,.442,5)
chair(.992,-3.52,1.08,(0,0,-11),6)
# A stack of tied slats to the left of the middle landing.
for i in range(5):
    part('Bilah cadangan',(-1.085,-1.995,2.21+i*.102),(.592,1.73+random.uniform(-.12,.12),.1),i%3,.012,(0,0,random.uniform(-3,3)))
for y in (-2.572,-1.44):
    part('Pengikat kanvas',(-1.085,y,2.417),(.632,.079,.522),7,.013)
print('Mesh parts',len(parts),flush=True)
def look_at(ob,focus):
    ob.rotation_euler=(Vector(focus)-ob.location).to_track_quat('-Z','Y').to_euler()
def render(name):
    sc.render.filepath=str(work/(name+'.png'))
    bpy.ops.render.render(write_still=True)
group('Studio')
bpy.ops.object.camera_add(location=(6.65,-12.7,7.23))
cam=bpy.context.object
sc.camera=cam
cam.data.type='ORTHO'
cam.data.ortho_scale=8.25
look_at(cam,(0,-1.84,1.93))
for loc,power,width in [((-3,-6,9),930,5),((4,2,6),650,4)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    ob=bpy.context.object
    ob.data.energy=power
    ob.data.shape='DISK'
    ob.data.size=width
    look_at(ob,(0,-2,1.65))
bpy.ops.mesh.primitive_plane_add(size=80,location=(0,0,-.003))
floor=bpy.context.object
floor_mat=bpy.data.materials.new('Studio floor')
floor_mat.diffuse_color=(.14,.20,.28,1)
floor_mat.use_nodes=True
floor_mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.12,.18,.26,1)
floor.data.materials.append(floor_mat)
render('clay')
palette=['E5A55E','C78043','B16839','89502E','573326','398C91','254761','FFB62A','CF593F','273349','A4B4BA','B68454','DCA666','E9C485','F5E5BF','F3F7E4']
def lin(color):
    v=np.array(list(bytes.fromhex(color)))/255.
    return tuple(np.where(v<.04045,v/12.92,((v+.055)/1.055)**2.4))+(1.,)
mats=[]
for i,c in enumerate(palette):
    mat=bpy.data.materials.new('Swatch %02d'%i)
    mat.diffuse_color=lin(c)
    mat.use_nodes=True
    mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=lin(c)
    mats.append(mat)
for ob,idx,dim in parts: ob.data.materials.append(mats[idx])
render('color')
# Paint a repeatable atlas, then fit each board's grain to its long edge.
N=512
rng=np.random.default_rng(77)
atlas=np.ones((4*N,4*N,4),np.float32)
v,u=np.mgrid[0:N,0:N].astype(np.float32)/(N-1)
def noise(nx,ny):
    a=rng.uniform(-1,1,(ny+1,nx+1)).astype(np.float32)
    x=u*(nx-.001);y=v*(ny-.001)
    i=x.astype(int);j=y.astype(int)
    x-=i;y-=j
    return (a[j,i]*(1-x)+a[j,i+1]*x)*(1-y)+(a[j+1,i]*(1-x)+a[j+1,i+1]*x)*y
fine=noise(180,180)
for i,c in enumerate(palette):
    rgb=np.array(list(bytes.fromhex(c)),np.float32)
    edge=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v))
    glow=np.exp(-edge*49)
    grain=noise(15,16)
    if i<=4:
        x=u-.24-i*.09
        y=v-.32-i*.082
        d=np.hypot(x*1.7,y*3.8)
        bend=v+.011*np.sin(8*u+v*6+i)+noise(3,5)*.021+.16*y*np.exp(-d*d*5)
        waves=np.sin(bend*103+noise(6,10)*.55+i)+.46*np.sin(37*bend)
        value=waves*4.8-11*np.maximum(0,waves-.75)*2+9*noise(3,77)+5*noise(9,183)+grain*4
        value+=np.exp(-d*d*16)*(np.sin(77*d)*15-8)-35*np.exp(-d*d*235)
        value+=glow*38-6*np.exp(-((edge-.042)*45)**2)
        value+=np.where(noise(11,118)>.77,16,0)
    elif i<=10:
        value=grain*3+fine*4+glow*24+noise(3,3)*4
        worn=(noise(45,47)+.42*noise(105,105)+.63*glow)>1.25
        value+=worn*35
    else:
        value=grain*3.7+fine*6+glow*14+noise(3,4)*4
    tile=np.clip(rgb+value[:,:,None],0,255)/255
    if i==14:
        ink=np.array([.12,.20,.30])
        def rect(x,y,w,h,col=ink):
            tile[int(N*y):int(N*(y+h)),int(N*x):int(N*(x+w))]=col
        rect(.03,.08,.94,.84)
        rect(.05,.136,.9,.73,np.array([.94,.87,.68]))
        for k in range(18):
            rect(.1+.02*k,.27,.006+(.006 if k%3==0 else 0),.47)
        digits=['111101101101111','111001111100111','111001011001111']
        for fi,pattern in enumerate(digits):
            for j,b in enumerate(pattern):
                if b=='1':rect(.51+.143*fi+.038*(j%3),.245+.101*(4-j//3),.04,.106)
    atlas[(i//4)*N:(i//4+1)*N,(i%4)*N:(i%4+1)*N,:3]=tile
image=bpy.data.images.new('School Salvage • Albedo',width=N*4,height=N*4)
image.colorspace_settings.name='sRGB'
image.pixels.foreach_set(atlas.ravel())
image.filepath_raw=str(work/'SchoolSalvage.png')
image.file_format='PNG'
image.save()
image.pack()
paint=bpy.data.materials.new('Perabot sekolah')
paint.use_nodes=True
tex=paint.node_tree.nodes.new('ShaderNodeTexImage')
tex.image=image
tex.location=(-440,220)
shader=paint.node_tree.nodes.get('Principled BSDF')
shader.inputs['Roughness'].default_value=.58
paint.node_tree.links.new(tex.outputs[0],shader.inputs['Base Color'])
for ob,idx,dim in parts:
    data=ob.data
    ob.data.materials.clear()
    ob.data.materials.append(paint)
    uv=data.uv_layers.new(name='Grain')
    flip=random.choice([-1,1]) if idx!=14 else 1
    for poly in data.polygons:
        axis=max(range(3),key=lambda k:abs(poly.normal[k]))
        a,b=sorted([j for j in range(3) if j!=axis],key=lambda k:-dim[k])
        for li in poly.loop_indices:
            xyz=data.vertices[data.loops[li].vertex_index].co
            uv.data[li].uv=((idx%4+.5+flip*.975*xyz[a]/dim[a])/4,(idx//4+.5+.975*xyz[b]/dim[b])/4)
    data.update()
# Merge the evaluated geometry for a single static draw, preserving split normals.
bpy.context.view_layer.update()
deps=bpy.context.evaluated_depsgraph_get()
count=0
faces=0
def unity_obj(v):
    return (-v.x,v.z,v.y)
with (work/'SchoolSalvage.obj').open('w',encoding='ascii') as out:
    out.write('o SchoolSalvage\n')
    for ob,idx,dim in parts:
        e=ob.evaluated_get(deps)
        mesh=e.to_mesh()
        mesh.calc_loop_triangles()
        xf=e.matrix_world
        uv=mesh.uv_layers.active.data
        for li,loop in enumerate(mesh.loops):
            out.write('v %.6f %.6f %.6f\n'%unity_obj(xf @ mesh.vertices[loop.vertex_index].co))
            out.write('vt %.6f %.6f\n'%tuple(uv[li].uv))
            out.write('vn %.6f %.6f %.6f\n'%unity_obj(xf.to_3x3() @ mesh.corner_normals[li].vector))
        for tri in mesh.loop_triangles:
            out.write('f '+' '.join(f'{j}/{j}/{j}' for j in [count+li+1 for li in tri.loops])+'\n')
            faces+=1
        count+=len(mesh.loops)
        e.to_mesh_clear()
# Index repeated positions, UVs and normals independently for OBJ.
path=work/'SchoolSalvage.obj'
tables=[{}, {}, {}]
mapping=[[],[],[]]
tris=[]
for line in path.read_text().splitlines():
    token=line.split()[0]
    if token in ('v','vt','vn'):
        k=('v','vt','vn').index(token)
        mapping[k].append(tables[k].setdefault(line,len(tables[k])+1))
    elif token=='f':
        tris.append('f '+' '.join('/'.join(str(mapping[k][int(n)-1]) for k,n in enumerate(vertex.split('/'))) for vertex in line.split()[1:]))
path.write_text('o SchoolSalvage\n'+'\n'.join(line for table in tables for line in table)+'\n'+'\n'.join(tris)+'\n')
print('Export',count,faces,flush=True)
floor.hide_set(True)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_distance=10
        area.spaces.active.region_3d.view_location=(0,-1.9,1.8)
        area.spaces.active.shading.color_type='TEXTURE'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'SchoolSalvage.blend'),compress=True)
render('textured')

