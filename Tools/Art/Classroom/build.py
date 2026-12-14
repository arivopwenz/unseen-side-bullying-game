"""Rebuild in Blender 5.1 with --background --factory-startup --python build.py.
Editable parts stay in the blend. OBJ files in Library/Classroom are centred, Y up.
"""
from pathlib import Path
from math import cos, sin, pi, radians
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Euler

src = Path(__file__).resolve().parent
out = src.parents[2] / "Library" / "Classroom"
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
models = {}
offsets = {"StudentDesk": (0, 0, .5012), "StudentChair": (0, -1.046, .56616),
           "ClassBoard": (0, 2.804, 2.28)}
# Separate meshes are kept for the editable Blender file.
def begin(name):
    global collection, parts
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    parts = models[name] = []

def part(name, verts, faces, swatch, pos=(0,0,0), rot=(0,0,0)):
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    data.update()
    obj = bpy.data.objects.new(name, data)
    obj.location = Vector(pos) + Vector(offsets[collection.name][:2] + (0,))
    obj.rotation_euler = Euler(tuple(map(radians, rot)))
    collection.objects.link(obj)
    parts.append((obj, swatch))
    return obj

def loft(name, rings, swatch, pos, rot=(0,0,0)):
    n = len(rings[0])
    faces = [tuple(reversed(range(n))), tuple(range((len(rings)-1)*n,len(rings)*n))]
    for j in range(len(rings)-1):
        for i in range(n):
            a, b = j*n+i, j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    return part(name, sum(rings,[]), faces, swatch, pos, rot)

def rect(w, d, radius, steps=1):
    if not radius:
        return [(w/2,d/2),(-w/2,d/2),(-w/2,-d/2),(w/2,-d/2)]
    pts=[]
    for j,(sx,sy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
        for k in range(steps+1):
            angle = (j+k/steps)*pi/2
            pts.append((sx*(w/2-radius)+radius*cos(angle),sy*(d/2-radius)+radius*sin(angle)))
    return pts

def slab(name, pos, size, color, radius=0, bevel=0, rot=(0,0,0), steps=1):
    w,d,h=size
    levels=[(-h/2,0),(h/2,0)]
    if bevel:
        levels=[(-h/2,bevel),(-h/2+bevel,0),(h/2-bevel,0),(h/2,bevel)]
    rings=[[(x,y,z) for x,y in rect(w-2*b,d-2*b,max(0.0001,radius-b) if radius else 0,steps)]
           for z,b in levels]
    return loft(name,rings,color,pos,rot)

def tube(name, x, path, w=.052, d=.052, swatch="enamel"):
    # A single swept square-section tube for each bent steel side rail.
    rings=[]
    for j,(y,z) in enumerate(path):
        t = Vector(path[min(j+1,len(path)-1)])-Vector(path[max(0,j-1)])
        t.normalize()
        rings.append([(x+u,y-v*t.y,z+v*t.x) for u,v in rect(w,d,.006)])
    return loft(name,rings,swatch,(0,0,0))

def bolt(pos, back=False, radius=.016, color="nickel", sides=8):
    rings=[[(r*cos(2*i*pi/sides),r*sin(2*i*pi/sides),z) for i in range(sides)]
           for r,z in ((radius,-.004),(radius*.76,.004))]
    loft("Baut",rings,color,pos,(-90 if back else 90,0,0))

def foot(x,y):
    rings=[[(u,v,z) for u,v in rect(w,w,.009)]
           for z,w in ((0,.091),(.079,.086),(.089,.074))]
    loft("Sepatu karet",rings,"rubber",(x,y,0))

begin("StudentDesk")
slab("Daun meja", (0,0,.9642),(1.3068,.8728,.076),"oak",.064,.011,steps=4)
slab("Lis bawah", (0,0,.921),(1.247,.817,.019),"edge",.044,steps=2)
slab("Alas laci", (0,.018,.682),(1.118,.671,.032),"birch",.012)
slab("Panel depan", (0,.337,.795),(1.117,.033,.245),"birch")
slab("Bibir laci", (0,-.322,.681),(1.12,.016,.035),"honey")
slab("Penguat depan", (0,.343,.243),(1.143,.048,.063),"enamel",.006)
for s in (-1,1):
    x=.568*s
    slab("Sisi laci", (s*.539,.022,.802),(.032,.62,.217),"birch")
    tube("Tiang depan",x,[(.347,.042),(.347,.934)],.064,.064)
    tube("Tiang belakang",x,[(-.347,.043),(-.347,.64),(-.351,.664),(-.384,.689),(-.389,.714),(-.389,.938)],.064,.064)
    for y in (-.347,.347):
        foot(x,y)
    slab("Palang samping", (x,0,.243),(.048,.695,.06),"enamel",.006)
    slab("Pelat penyangga", (x,-.01,.896),(.081,.787,.042),"steel",.012)
    bolt((x,-.423,.85))
    bolt((x,.38,.85),True)

slab("Penguat laci", (0,.045,.65),(1.124,.049,.038),"steel",.005)

begin("StudentChair")
slab("Dudukan", (0,.057,.583),(.7458,.633,.064),"honey",.074,.009,steps=4)
slab("Lis dudukan", (0,.057,.547),(.695,.575,.016),"edge",.053,steps=2)
for s in (-1,1):
    x=s*.302
    tube("Rangka kursi",x,[(-.265,.04),(-.239,.435),(-.224,.494),(-.191,.517),
                           (.201,.524),(.249,.511),(.27,.477),(.282,.424),(.326,.04)],.055,.054)
    for y in (-.265,.326):
        foot(x,y)
    slab("Palang kaki", (x,.027,.236),(.04,.559,.046),"enamel")
    tube("Tiang sandaran",x,[(-.174,.519),(-.251,.521),(-.283,.537),(-.307,.582),(-.35,1.044)],.054,.055)
    bolt((x,-.368,.931))
slab("Palang depan", (0,.297,.232),(.61,.045,.051),"enamel",.006)
slab("Palang belakang", (0,-.251,.229),(.61,.04,.045),"enamel",.006)
slab("Palang sandaran", (0,-.349,1.046),(.654,.055,.051),"enamel",.012)
slab("Sandaran kayu", (0,-.289,.986),(.729,.287,.063),"honey",.046,.009,rot=(95,0,0),steps=3)
for x in (-.302,.302):
    bolt((x,-.256,.982),True)

begin("ClassBoard")
# Local centre is 2.28 m above the classroom floor in the Blender preview.
def board(name, pos, size, color, radius=0, bevel=0):
    x,y,z=pos
    slab(name,(x,y,2.28+z),size,color,radius,bevel)
board("Papan putih", (0,.06,-.005),(4.09,.066,1.906),"board")
for sign in (-1,1):
    board("Bingkai samping",(2.086*sign,.058,-.005),(.143,.142,2.073),"walnut")
    board("Bingkai panjang",(0,.058,-.005+.974*sign),(4.035,.142,.125),"walnut",.01)
    board("Gantungan",(1.79*sign,.088,1.074),(.108,.042,.102),"steel")
    bolt((1.79*sign,.065,3.362),radius=.02,sides=7)
board("Rak spidol",(0,-.04,-1.072),(4.354,.37,.106),"walnut",.022,.01)
board("Penghapus", (1.468,-.113,-.979),(.403,.151,.08),"rubber")
board("Gagang penghapus",(1.468,-.113,-.922),(.401,.148,.035),"enamel")
for x,color in [(-1.35,"blue"),(-.961,"red")]:
    board("Spidol",(x,-.125,-.997),(.307,.045,.044),"chalk")
    board("Tutup spidol",(x-.138,-.125,-.997),(.084,.047,.047),color)

# One diffuse texture atlas. Hand-shaped colour ramps, wavy growth rings and fine pores.
atlas = np.ones((1024,1024,4),dtype=np.float32)
rng = np.random.default_rng(243)
patches = {}
def tile(key, box, rgb, wood=False):
    l,b,w,h=box
    patches[key]=box
    y,x=np.mgrid[0:h,0:w].astype(np.float32)
    y=y/h
    x=x/w
    noise=rng.normal(0,1,(h,w))
    color=np.array(rgb,dtype=np.float32)
    if wood:
        v=y+.008*np.sin(x*7+y*11)+.003*np.cos(x*13+y*18)
        for u0,v0 in [(.22,.61),(.78,.23)]:
            u=x-u0
            dy=y-v0
            v+=dy*.9*np.exp(-65*u*u-316*dy*dy)
        phase=2*pi*(v*h/17+.35*np.sin(v*36+x*2.2)+.11*np.cos(v*110-x*3.4))
        line=(1+np.cos(phase))*.5
        grain=3.3*np.sin(phase*.43)+3.2*np.cos(phase*1.6)-8.2*line**8
        gain=grain*.68+noise*2.1+np.sin(phase*6)*1.5+2.3*np.sin(18*v)+3*x
    elif key=='board':
        gain=noise*.55+2.8*np.cos(y*3+x*2)-9*np.exp(-32*np.minimum(np.minimum(x,1-x),np.minimum(y,1-y)))
    else:
        gain=3*(y-.5)+noise*.9
    atlas[b:b+h,l:l+w,:3]=np.clip((color+gain[:,:,None])/255.,0,1)
tile("oak",(0,0,1024,448),(213,130,69),True)
tile("honey",(0,448,512,320),(222,142,64),True)
tile("walnut",(512,448,512,192),(149,82,39),True)
tile("birch",(512,640,512,128),(202,161,130),True)
tile("board",(0,768,512,256),(224,232,238))
for j,(name,color) in enumerate([
        ("edge",(158,87,46)), ("enamel",(210,210,214)), ("steel",(131,140,157)),
        ("nickel",(165,172,185)), ("rubber",(38,46,64)), ("blue",(38,105,164)),
        ("red",(200,66,48)), ("chalk",(237,237,222))]):
    tile(name,(512+j%4*128,768+j//4*128,128,128),color)

image=bpy.data.images.new("Classroom",width=1024,height=1024)
image.colorspace_settings.name='sRGB'
image.pixels.foreach_set(atlas.ravel())
image.filepath_raw=str(out/'Classroom.png')
image.file_format='PNG'
image.save()
image.pack()
mat=bpy.data.materials.new("Kelas")
mat.use_nodes=True
tex=mat.node_tree.nodes.new("ShaderNodeTexImage")
tex.image=image
p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
mat.node_tree.links.new(tex.outputs["Color"],p.inputs["Base Color"])
p.inputs["Roughness"].default_value=.63
for items in models.values():
    for ob,swatch in items:
        data=ob.data
        data.materials.append(mat)
        l,b,w,h=patches[swatch]
        xyz=np.array([v.co[:] for v in data.vertices])
        low,high=xyz.min(axis=0),xyz.max(axis=0)
        uv=data.uv_layers.new(name="Classroom")
        for poly in data.polygons:
            drop=max(range(3),key=lambda k: abs(poly.normal[k]))
            a,c=sorted([k for k in range(3) if k!=drop],key=lambda k:low[k]-high[k])
            for index in poly.loop_indices:
                point=xyz[data.loops[index].vertex_index]
                q=(point-low)/(high-low)
                uv.data[index].uv=((l+9+(w-18)*q[a])/1024,(b+9+(h-18)*q[c])/1024)

bpy.context.view_layer.update()
for name,items in models.items():
    tables=[{}, {}, {}]
    faces=[]
    def index(slot,values):
        key=' '.join(f'{v:.7f}' for v in values)
        t=tables[slot]
        return str(t.setdefault(key,len(t)+1))
    def to_obj(v):
        return (-v.x,v.z,v.y)
    for obj,swatch in items:
        data=obj.data
        data.calc_loop_triangles()
        xf=obj.matrix_world
        indices=[]
        for i,loop in enumerate(data.loops):
            pos=xf @ data.vertices[loop.vertex_index].co - Vector(offsets[name])
            normal=xf.to_3x3() @ data.corner_normals[i].vector
            indices.append('/'.join((index(0,to_obj(pos)),index(1,data.uv_layers.active.data[i].uv),index(2,to_obj(normal)))))
        for tri in data.loop_triangles:
            faces.append("f "+" ".join(indices[i] for i in tri.loops))
    with (out/(name+".obj")).open("w", encoding="ascii") as f:
        f.write("o "+name+"\n")
        for tag,table in zip(("v","vt","vn"),tables):
            for key in table:
                f.write(tag+" "+key+"\n")
        f.write("\n".join(faces)+"\n")
    print(name,len(faces),"triangles",flush=True)

# Portable, editable Blender scene with a product-view camera.
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.54,.63,.76)
scene.render.engine="CYCLES"
scene.cycles.samples=5
scene.cycles.use_denoising=True
scene.render.resolution_x=900
scene.render.resolution_y=768
scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def aim(obj,target):
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(4.2,-8.4,4.1))
cam=bpy.context.object
cam.data.type='ORTHO'
cam.data.ortho_scale=5.7
aim(cam,(0,1.25,1.5))
scene.camera=cam
for loc,power in [((-3,-3,7),550),((2.1,1.7,5.4),300)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    light=bpy.context.object
    light.data.energy=power
    light.data.shape="DISK"
    light.data.size=4
    aim(light,(0,0,.8))
bpy.ops.mesh.primitive_plane_add(size=40, location=(0,0,-.001))
floor=bpy.context.object
fm=bpy.data.materials.new("Studio")
fm.diffuse_color=(.18,.23,.32,1)
floor.data.materials.append(fm)
floor.hide_set(True)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            v=area.spaces.active
            v.shading.color_type='TEXTURE'
            v.region_3d.view_location=(0,.9,1.35)
            v.region_3d.view_distance=6
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/"Classroom.blend"),compress=True)
scene.render.filepath=str(out/"Studio.png")
bpy.ops.render.render(write_still=True)

