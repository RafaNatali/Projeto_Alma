import bpy,math
bpy.ops.wm.read_factory_settings(use_empty=True)
def m(n,c,e=0,r=.6):
    a=bpy.data.materials.new(n); a.use_nodes=True; b=a.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Emission Color'].default_value=(*c,1); b.inputs['Emission Strength'].default_value=e; return a
A=m('a',(.55,.6,.6)); G=m('g',(.15,.75,.75),1.2); D=m('d',(.12,.16,.18)); Y=m('y',(.8,.5,.12)); W=m('w',(.5,.62,.7),0,.15)
def cyl(r,h,z,mat,v=48,cap='NGON'): bpy.ops.mesh.primitive_cylinder_add(radius=r,depth=h,location=(0,0,z),vertices=v,end_fill_type=cap); o=bpy.context.object; o.data.materials.append(mat); return o
cyl(1,6,0,A)
for k in range(3):
    a=k*2*math.pi/3+1.35
    for i in range(-3,4):
        b=a+i*.13; bpy.ops.mesh.primitive_cube_add(size=1,location=(math.cos(b)*.995,math.sin(b)*.995,0),rotation=(0,0,b)); o=bpy.context.object; o.scale=(.04,.11,5.4); o.data.materials.append(G)
    # espelho aberto
    bpy.ops.mesh.primitive_cube_add(size=1,location=(math.cos(a)*2.0,math.sin(a)*2.0,-.55),rotation=(0,math.radians(20),a)); o=bpy.context.object; o.scale=(.05,1.1,5.4); o.data.materials.append(W)
for z in(-3,-1.5,0,1.5,3): cyl(1.04,.12,z,D)
bpy.ops.mesh.primitive_uv_sphere_add(radius=1,location=(0,0,3)); o=bpy.context.object; o.scale=(1,1,.45); o.data.materials.append(A)
cyl(.32,1.0,3.7,D); cyl(.5,.12,4.1,Y); bpy.ops.mesh.primitive_torus_add(major_radius=1.55,minor_radius=.09,location=(0,0,3.35)); bpy.context.object.data.materials.append(A)
for k in range(4):
    a=k*math.pi/2; bpy.ops.mesh.primitive_cube_add(size=1,location=(math.cos(a)*.95,math.sin(a)*.95,3.35),rotation=(0,0,a)); o=bpy.context.object; o.scale=(1.2,.06,.06); o.data.materials.append(D)
s=bpy.context.scene; w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.05,.08,.1,1)
bpy.ops.object.light_add(type='SUN',rotation=(math.radians(50),math.radians(-35),0)); bpy.context.object.data.energy=4
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=9.6
from mathutils import Vector,Quaternion
d=Vector((-.75,1,-.5)).normalized(); cam.location=-d*20+Vector((0,0,.4)); q=d.to_track_quat('-Z','Y'); cam.rotation_euler=(q@Quaternion((0,0,1),math.radians(52))).to_euler()
s.render.engine='BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'; s.render.film_transparent=True; s.render.resolution_x=s.render.resolution_y=512; s.view_settings.view_transform='Standard'
s.render.filepath="C:/Users/rafan/AppData/Local/Temp/claude/s/974945628514/scratchpad/mapas/Astro_Colonia.png"; bpy.ops.render.render(write_still=True)
