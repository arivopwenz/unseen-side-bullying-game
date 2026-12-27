import bpy,json,os
import numpy as np
from mathutils import Vector,Matrix
R="D:/My Folder/Kuliah/Semester 5/Tugas Akhir/unseen-side-bullying-game/Assets/_Game/Art/Characters/"
M=json.load(open('models.json')); T=json.load(open('tex.json'))
def load(n):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=R+M[n],use_anim=False,global_scale=100 if n=='Laura' else 1)
    arm=next((o for o in bpy.data.objects if o.type=='ARMATURE'),None)
    if arm: arm.data.pose_position='REST'
    bpy.context.view_layer.update()
    o=max((o for o in bpy.data.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
    m=bpy.data.materials.new('face'); m.use_nodes=True; nt=m.node_tree; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(R+'Model/'+T[n])
    nt.links.new(t.outputs[0],nt.nodes['Principled BSDF'].inputs['Base Color']); nt.nodes.active=t
    o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: pass
    o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons))
    P=np.empty(len(o.data.vertices)*3); o.data.vertices.foreach_get('co',P); P=P.reshape(-1,3); W=np.array(o.matrix_world); P=P@W[:3,:3].T+W[:3,3]
    lo,hi=P.min(0),P.max(0); H=hi[2]-lo[2]
    hb=next((b for b in arm.data.bones if b.name.lower().endswith('head')),None) if arm else None
    hp=arm.matrix_world@hb.head_local if hb else Vector(((lo[0]+hi[0])/2,0,lo[2]+H*.745))
    return o,arm,P,H,hp,hi[2]
def camera(center,width,res=640,dirv=(0,-1,0),rot=(1.5707963,0,0),dist=30):
    sc=bpy.context.scene; cam=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co; cam.type='ORTHO'; cam.clip_end=1000; cam.ortho_scale=width
    co.location=Vector(center)+Vector(dirv)*dist; co.rotation_euler=rot; sc.render.resolution_x=sc.render.resolution_y=res; sc.view_settings.view_transform='Standard'; sc.render.engine='BLENDER_WORKBENCH'; return co
def shot(path,light='STUDIO',col='TEXTURE'):
    sc=bpy.context.scene; sh=sc.display.shading; sh.light=light; sh.color_type=col; sc.render.filepath=os.path.abspath(path); bpy.ops.render.render(write_still=True)
