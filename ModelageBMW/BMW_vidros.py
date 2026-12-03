# Etapa intermediária da modelagem. As medições da carroceria orientam o recorte das janelas, os acabamentos e a colocação do adesivo.
import bpy,bmesh,math,traceback
from mathutils import Vector
from pathlib import Path
d=Path('G:/projetos_unity/DriftCircuit/BMW_E36_entrega');s=bpy.context.scene;body=s.objects['Body']
def views(tag):
 bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam;cam.data.type='ORTHO'
 s.render.engine='BLENDER_WORKBENCH';s.display.shading.light='STUDIO';s.display.shading.color_type='TEXTURE'
 s.render.resolution_x=1280;s.render.resolution_y=800;s.render.resolution_percentage=100
 for n,v in [('frontal',(0,-1,.28)),('frente',(1,-1,.55)),('lado_E',(1,0,.1)),('lado_D',(-1,0,.1)),('tras_E',(1,1,.45)),('tras_D',(-1,1,.45)),('topo',(0,-.01,1))]:
  v=Vector(v);cam.data.ortho_scale=7.5 if n=='topo' else (3.5 if n=='frontal' else 5.2);cam.location=Vector((0,0,.75))+v*8;cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(d/(tag+'_'+n+'.png'));bpy.ops.render.render(write_still=True)
 bpy.data.objects.remove(cam,do_unlink=True)
def mat(name,col,alpha,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF')
 for k,v in [('Base Color',(*col,1)),('Alpha',alpha),('Roughness',rough)]:p.inputs[k].default_value=v
 m.diffuse_color=(*col,alpha);return m
def mesh(name,vs,fs,material):
 m=bpy.data.meshes.new(name);m.from_pydata(vs,[],fs);m.update();o=bpy.data.objects.new(name,m);s.collection.objects.link(o);o.parent=body;m.materials.append(material);return o
def run():
 views('vidros_antes')
 glass=mat('Glass',(.045,.06,.069),.63,.13);seal=mat('Window_Rubber',(.013,.015,.016),1,.79)
 yz=[(.591,.929),(.878,.937),(1.153,.954),(1.324,1.042),(1.329,1.077),(1.235,1.173),(1.113,1.252),(.954,1.295),(.619,1.291)]
 # Use the window outline to select just the old skin, preserving surrounding metal.
 # O contorno da janela é um polígono visto de lado. Este teste decide se o centro de uma face caiu dentro do recorte.
 def inside(y,z):
  hit=False
  for (a,b),(c,e) in zip(yz,yz[1:]+yz[:1]):
   if (b>z)!=(e>z) and y<(c-a)*(z-b)/(e-b)+a:hit=not hit
  return hit
 bm=bmesh.new();bm.from_mesh(body.data)
 doomed=[f for f in bm.faces if (p:=f.calc_center_median()) and inside(p.y,p.z) and abs(abs(p.x)-(.659-.408*(p.z-.93)))<.045]
 bmesh.ops.delete(bm,geom=doomed,context='FACES');bm.to_mesh(body.data);bm.free()
 for sign,side in [(1,'L'),(-1,'R')]:
  def pt(y,z):return (sign*(.651-.412*(z-.93)),y,z)
  outer=[pt(y,z) for y,z in yz];inner=[pt(.958+(y-.958)*.977,1.107+(z-1.107)*.953) for y,z in yz];n=len(yz)
  def orient(f):return f if sign==1 else f[::-1]
  mesh('Rear_Window_'+side,inner,[orient(list(range(n)))],glass)
  mesh('Rear_Window_Seal_'+side,outer+inner,[orient([i,(i+1)%n,n+(i+1)%n,n+i]) for i in range(n)],seal)
 m=mat('Windshield_Banner',(.01,.01,.01),1,.85);im=bpy.data.images.load(str(d/'FriendsFuel.png'));im.pack();t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=im;p=m.node_tree.nodes.get('Principled BSDF')
 for a,b in [('Color','Base Color'),('Alpha','Alpha')]:m.node_tree.links.new(t.outputs[a],p.inputs[b])
 m.node_tree.nodes.active=t
 vs=[];uv=[];faces=[]
 for j in range(5):
  for i in range(33):
   u=i/32;v=j/4;x=(u-.5)*.86;z=1.246+v*.057-.012*(2*u-1)**2
   ok,loc,n,_=body.ray_cast((x,-3,z),(0,1,0));assert ok and loc.y<.18
   vs.append(loc+Vector((0,-.0017,.0037)));uv.append((u,v))
   if j and i:
    k=j*33+i;faces.append((k-34,k-33,k,k-1))
 o=mesh('Windshield_Banner',vs,faces,m);layer=o.data.uv_layers.new()
 for l in o.data.loops:layer.data[l.index].uv=uv[l.vertex_index]
 interior=mat('Interior_Dark',(.029,.031,.034),1,.83)
 # Partimos de um bloco e arredondamos as bordas para construir as peças internas da cabine.
 def pad(name,center,size,radius):
  bpy.ops.mesh.primitive_cube_add(size=1,location=center);part=bpy.context.object;part.name=name;part.parent=body
  for v in part.data.vertices:
   for k in range(3):v.co[k]*=size[k]
  part.data.materials.append(interior);bevel=part.modifiers.new('Acabamento','BEVEL');bevel.width=radius;bevel.segments=4;bpy.ops.object.modifier_apply(modifier=bevel.name)
  return part
 pad('Cabin_Floor',(0,.075,.346),(1.18,1.60,.034),.012)
 for side,sign in [('L',1),('R',-1)]:
  pad('Door_Liner_'+side,(sign*.623,.065,.652),(.056,.83,.437),.026)
  pad('Front_Headrest_'+side,(sign*.318,.566,.996),(.213,.114,.176),.051)
 for p in body.data.polygons:
  c=p.center
  if .28<c.y<.72 and .36<c.z<.94 and abs(c.x)<.59 and all(abs(body.data.vertices[i].co.x)<.615 for i in p.vertices):
   if interior.name not in body.data.materials:body.data.materials.append(interior)
   p.material_index=body.data.materials.find(interior.name)
 views('vidros_depois')
 bpy.ops.object.select_all(action='SELECT');bpy.ops.export_scene.fbx(filepath=str(d/'BMW_E36_revisado.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,path_mode='COPY',embed_textures=True)
 bpy.ops.wm.save_as_mainfile(filepath=str(d/'BMW_E36_revisado.blend'))
try:run()
except:(d/'erro_vidros.txt').write_text(traceback.format_exc())

