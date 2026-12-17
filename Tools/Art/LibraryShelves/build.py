"""Blender 5.1 --background --factory-startup --python Tools/Art/LibraryShelves/build.py
One metre per unit. Each half stands on its back edge at the origin.
Unity receives one mesh per layout and a shared sRGB atlas. The regular
Python installation on PATH needs Pillow to rasterise the game's font.
"""
from pathlib import Path
from math import sin, cos, radians
from random import Random
import subprocess
import bpy
import numpy as np
from mathutils import Vector

source = Path(__file__).resolve().parent
out = source.parents[2] / "Assets/_Game/Art/Props/LibraryShelves"
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
atlas = np.ones((1024, 1024, 4), dtype=np.float32)
patches = {}
rng = np.random.default_rng(32)


def patch(key, left, bottom, width, height):
    # Six pixels of gutter protect neighbouring tiles in the mip chain.
    patches[key] = ((left + 6) / 1024, (bottom + 6) / 1024,
                    (width - 12) / 1024, (height - 12) / 1024)
    y, x = np.mgrid[:height, :width]
    return ((x - 5.5) / (width - 12), (y - 5.5) / (height - 12),
            atlas[bottom:bottom+height, left:left+width, :3])


def tone(rgb, gain):
    return np.clip((rgb + gain[..., None]) / 255, 0, 1)


def wood(key, rect, rgb):
    x, y, tile = patch(key, *rect)
    wave = y * 47 + np.sin(6*x + y*5) * .53 + .19*np.sin(x*16 + y*19)
    grain = 3*np.sin(wave) + 2*np.sin(2.4*wave) + 1.4*np.cos(6*wave)
    gain = grain + rng.normal(0, 1.4, x.shape) + 12*(y-.5)
    if key == 'door':
        # Recessed cabinet panel with rounded corners and a light-catching lip.
        dx, dy = abs(x - .5) - .33, abs(y - .5) - .34
        d = np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0) - .045
        gain += np.where(abs(d)<.017, 30-61*y, 0)
        gain -= 29*np.exp(-abs(d+.022)*85)
        gain += 14*np.exp(-abs(d-.022)*105)
    if key == 'back':
        gain -= 38*np.exp(-np.minimum(y,1-y).clip(0)*7)
    edge = np.minimum.reduce((x, y, 1-x, 1-y)).clip(0)
    tile[:] = tone(rgb, gain + 16*np.exp(-abs(edge-.024)*100) - 30*np.exp(-edge*75))
    if key == 'door':
        inset = tone((37,79,111),gain*.55+16*(y-.5))
        tile[d<-.025] = inset[d<-.025]
        tile[abs(d+.06)<.005] = (.87,.66,.34)
        tile[(abs(x-.5)+abs(y-.5)<.061)] = (.97,.76,.38)
        tile[(abs(x-.5)+abs(y-.5)<.035)] = (.13,.29,.42)


wood('oak', (0,768,512,144), (190,104,55))
wood('trim', (0,912,512,112), (229,154,81))
wood('shadow', (512,768,128,128), (131,65,34))
wood('back', (512,896,256,128), (150,87,56))
wood('ink', (640,768,128,128), (32,67,95))
wood('door', (768,512,256,256), (202,110,49))
x,y,tile = patch('brass',768,768,256,128)
tile[:] = tone((232,177,92), 36*np.sin(4*y) + 12*np.sin(8*y))
x,y,tile = patch('paper',768,896,256,128)
tile[:] = tone((243,222,181), 5*np.sin(130*x) + 7*np.sin(30*x) - 19*(abs(x-.5)>.44))

# Bookcloth, foil rules, paper library stickers and three series emblems.
colours = [(44,99,169),(185,59,56),(39,132,127),(227,156,43),
           (61,126,73),(118,83,153),(44,72,125),(201,90,53)]
for i in range(24):
    x,y,tile = patch(i, (i%12)*80, (i//12)*256, 80, 256)
    c = np.array(colours[i%8])
    edge = np.minimum(x,1-x).clip(0)
    gold = np.array((255,211,121))
    gain = 12*y - 50*np.exp(-edge*18) + 16*np.exp(-abs(x-.15)*14)
    gain -= 40*np.exp(-np.minimum(y,1-y).clip(0)*22)
    tile[:] = tone(c, gain + rng.normal(0,1.5,x.shape))
    style = i//8
    for h in ([.08,.87,.9],[.095,.84],[.07,.23,.88])[style]:
        tile[abs(y-h)<.009] = gold/255
    if style == 0:
        tile[abs(x-.5)+3.4*abs(y-.68)<.24] = gold/255
        tile[abs(x-.5)+3.4*abs(y-.68)<.115] = c/255
    elif style == 1:
        tile[(abs(x-.5)<.295)&(abs(y-.72)<.046)] = gold/255
        tile[(abs(x-.5)<.23)&(abs(y-.72)<.024)] = c/255
    else:
        tile[(x-.5)**2+((y-.72)*3.5)**2<.034] = gold/255
    tile[(abs(x-.5)<.315)&(abs(y-.16)<.048)] = (.99,.93,.76)
    tile[(abs(x-.5)<.19)&(abs(y-.165)<.008)] = (.53,.37,.25)
    # Matching solid cover for the sides.
    sx,sy,side = patch(('cover',i%8),960,(i%8)*64,64,64)
    side[:] = tone(c, 10*sy-19*sx)

# Draw shelf signage into the same atlas as the wood and bookcloth.
categories = ['Sains','Bahasa','Sejarah','Seni','Komik','Novel','Puisi','Fabel',
              'Alam','Fauna','Flora','Bumi','Atlas','Budaya','Musik','Cerita']
font = source.parents[2] / "Assets/_Game/fonts/Super Bouncer.ttf"
glyphs = subprocess.check_output(['python','-c', """
import sys
from PIL import ImageFont
for title in sys.argv[2:]:
    for size in range(32,12,-1):
        mask = ImageFont.truetype(sys.argv[1],size).getmask(title, mode='L')
        if mask.size[0] <= 107 and mask.size[1] <= 29:
            sys.stdout.buffer.write(bytes(mask.size)+bytes(mask))
            break
""",str(font),*categories])
for i, title in enumerate(categories):
    u,v,sign = patch(title,(i%4)*192,512+(i//4)*64,192,64)
    sign[:] = tone((25,54,86),v*12)
    x,y = (u-.15)*180,(v-.5)*52
    accent = [(40,151,174),(186,77,54),(71,143,95),(136,92,167)][i%4]
    sign[x*x+y*y<21**2] = np.array(accent)/255
    if i%4 == 0:  # ringed planet
        symbol = (x*x+y*y<9**2) | (abs((x*.92+y*.39)**2/260+(x*.39-y*.92)**2/25-1)<.4)
    elif i%4 == 1:  # open book
        symbol = (abs(x)<13)&(abs(x)>1)&(abs(y-.24*abs(x)+2)<8)
    elif i%4 == 2:  # mountain range
        symbol = (y>-8)&(y<np.maximum(9-abs(x+5)*1.6,5-abs(x-6)*1.4)) | ((x-7)**2+(y-8)**2<12)
    else:  # compass star
        symbol = (np.sqrt(abs(x))+np.sqrt(abs(y))<4.3)&(abs(x)+abs(y)<16)
    sign[symbol] = (1,.88,.55)
    w,h = glyphs[:2]
    alpha = np.frombuffer(glyphs[2:2+w*h],dtype=np.uint8).reshape(h,w,1)[::-1]/255
    glyphs = glyphs[2+w*h:]
    left,bottom = 118-w//2,32-h//2
    area = sign[bottom:bottom+h,left:left+w]
    area[:] = area*(1-alpha)+np.array([1,.956,.83])*alpha

image = bpy.data.images.new("RakBuku",width=1024,height=1024)
image.pixels.foreach_set(atlas.ravel())
image.filepath_raw = str(out / 'RakBuku.png')
image.file_format = 'PNG'
image.save()
image.pack()
material = bpy.data.materials.new('RakBuku')
material.use_nodes = True
node = material.node_tree.nodes.new("ShaderNodeTexImage")
node.image = image
shader = next(n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
material.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])
shader.inputs["Roughness"].default_value = .68

# Each part stays independently editable in Blender. The export joins by layout.
def block(name, pos, size, finish, angle=0, vertical=False):
    x,y,z = (v/2 for v in size)
    corners = [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),
               (-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]
    faces = [(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7),(3,2,1,0)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(corners, [], faces)
    mesh.update()
    mesh.materials.append(material)
    uv = mesh.uv_layers.new()
    for poly in mesh.polygons:
        skin = finish
        if isinstance(finish,int):
            skin = [finish,('cover',finish%8),('cover',finish%8),('cover',finish%8),'paper','paper'][poly.index]
        elif finish in categories and poly.index != 0:
            skin = 'ink'
        elif finish == 'door' and poly.index != 0:
            skin = 'oak'
        u,v,w,h = patches[skin]
        for j,loop in enumerate(poly.loop_indices):
            a,b = [(0,0),(1,0),(1,1),(0,1)][(j + int(vertical and poly.index<4)) % 4]
            uv.data[loop].uv = (u+a*w,v+b*h)
    obj = bpy.data.objects.new(name,mesh)
    collection.objects.link(obj)
    obj.location = Vector(pos)
    obj.rotation_euler.y = radians(angle)


def frame():
    # A continuous cap, stepped plinth, and framed end panels.
    block("Kaki",(0,-.414,.056),(6.18,.828,.112),'ink')
    block("List bawah",(0,-.43,.139),(6.24,.86,.054),'trim')
    block("Punggung",(0,-.034,1.665),(6.10,.068,3.0),'back')
    block("Mahkota",(0,-.414,3.22),(6.16,.828,.14),'ink')
    block("List mahkota",(0,-.428,3.305),(6.20,.856,.03),'brass')
    block("Ambang atas",(0,-.43,3.36),(6.24,.86,.08),'trim')
    for j in range(-2,3):
        x = j * 1.51
        block("Tiang",(x,-.403,1.658),(.102,.806,2.984),'oak',vertical=True)
        if abs(j)==2:
            block("Panel samping",(x*1.0175,-.403,1.66),(.011,.598,2.86),'ink',vertical=True)
            for h in [.34,2.98]:
                block("Garis emas",(x*1.020,-.403,h),(.006,.562,.022),'brass')
            for y in [-.06,-.745]:
                block("Bingkai samping",(x*1.019,y,1.66),(.025,.102,2.98),'trim',vertical=True)
            for h in [.215,3.10]:
                block("Bingkai samping",(x*1.019,-.403,h),(.025,.58,.098),'trim')
    for j in range(4):
        x = (j-1.5)*1.51
        block("Papan kategori",(x,-.841,3.155),(1.094,.030,.337),'brass')
        block("Kategori",(x,-.859,3.155),(1.045,.009,.292),categories[layout*4+j])
        for side in (-1,1):
            block("Pintu",(x+side*.352,-.753,.491),(.697,.085,.650),'door')
            for z in [.405,.565]:
                block("Dudukan",(x+side*.073,-.818,z),(.044,.05,.044),'shadow')
            block("Gagang",(x+side*.073,-.843,.485),(.036,.034,.194),'brass',vertical=True)
        for h in [.90,1.65,2.40]:
            block("Papan",(x,-.40,h-.042),(1.408,.786,.084),'oak')
            block("Lis rak",(x,-.801,h-.020),(1.406,.016,.036),'trim')


def books(x0,x1,base,count,tilt=0):
    # Tilt around the bottom corner, reserving space for the leaning book.
    widths = [rand.uniform(.115,.195) for _ in range(count)]
    heights = [rand.uniform(.445,.606) for _ in range(count)]
    theta = radians(abs(tilt))
    if tilt:
        end = -1 if tilt>0 else 0
        space = heights[end]*sin(theta)
    else:
        space = 0
    scale = (x1-x0-.009*count-space)/sum(widths)
    x = x0
    last = -1
    for i,(w,h) in enumerate(zip(widths, heights)):
        w *= scale
        lean = tilt if tilt and i in (end,end+count) else 0
        a = radians(abs(lean))
        dx = w*cos(a)+h*sin(a)
        dz = h*cos(a)+w*sin(a)
        depth = rand.uniform(.38,.48)
        colour = rand.randrange(24)
        if colour%8 == last:
            colour = (colour+3)%24
        last = colour%8
        block('Buku',(x+dx/2,-rand.uniform(.682,.745)+depth/2,base+dz/2),
              (w,depth,h),colour,lean)
        x += dx+.009


def fill(layout):
    for j in range(4):
        mid = (j-1.5)*1.51
        for k,h in enumerate([.90,1.65,2.40]):
            left,right = mid-.685,mid+.685
            if layout == 1 and (j,k)==(0,1):
                # Room for Radit's glasses on the north face of the aisle.
                books(left,-2.20,h,4)
                books(-1.765,right,h,1)
            elif (j+2*k+layout*3)%7 == 1:
                books(left,mid+.10,h,5)
                for n in range(3):
                    block('Tumpukan',(mid+.395+rand.uniform(-.018,.018),-.488,h+.064+.128*n),
                          (.124,.414,.49),rand.randrange(24),90)
            else:
                books(left,right,h,rand.randint(7,9),rand.choice([0,0,-18,16,-13,0]))


def export():
    # Convert Z-up geometry to Y-up OBJ. Unity mirrors the OBJ X axis on import.
    tables = [{},{},{}]
    faces = []
    def index(slot, values):
        key = ' '.join(f'{v:.6f}' for v in values)
        return str(tables[slot].setdefault(key,len(tables[slot])+1))
    def to_obj(v):
        return (-v.x,v.z,v.y)
    for obj in collection.objects:
        mesh = obj.data
        xf = obj.matrix_world
        mesh.calc_loop_triangles()
        keys = []
        for i,loop in enumerate(mesh.loops):
            pos = xf @ mesh.vertices[loop.vertex_index].co
            normal = xf.to_3x3() @ mesh.corner_normals[i].vector
            keys.append('/'.join((index(0,to_obj(pos)),index(1,mesh.uv_layers.active.data[i].uv),
                                  index(2,to_obj(normal)))))
        for tri in mesh.loop_triangles:
            faces.append("f "+" ".join(keys[i] for i in tri.loops))
    with (out/(collection.name+".obj")).open("w", encoding="ascii") as f:
        f.write("o "+collection.name+"\n")
        for tag,table in zip(("v","vt","vn"),tables):
            for key in table:
                f.write(tag+" "+key+"\n")
        f.write("\n".join(faces)+"\n")
    print(collection.name,len(faces),"triangles")


for layout,name in enumerate(["RakBukuA","RakBukuB","RakBukuC","RakBukuD"]):
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    rand = Random(378+layout)
    frame()
    fill(layout)
    bpy.context.view_layer.update()
    export()
    for obj in collection.objects:
        obj.location.x += (layout%2-.5)*6.65
        obj.location.y += (layout//2)*4
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            view = area.spaces.active
            view.shading.color_type='TEXTURE'
            view.region_3d.view_location=(0,-.4,1.7)
            view.region_3d.view_distance=14
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(source/"RakBuku.blend"),compress=True)
