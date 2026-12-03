# Primeira preparação do BMW no Blender. O script reorganiza as peças e exporta o FBX usado nas etapas seguintes.
import bpy,bmesh,math,json,traceback
from mathutils import Vector,Matrix
from pathlib import Path
out=Path('G:/projetos_unity/DriftCircuit/BMW_E36_entrega')
out.mkdir(exist_ok=True)
def run():
 s=bpy.context.scene
 body=s.objects['BMW_E36']
 cam=s.camera
 def views(label,center,turn):
  s.render.engine='CYCLES' if False else 'BLENDER_WORKBENCH'
  s.display.shading.color_type='TEXTURE'
  s.display.shading.light='STUDIO'
  s.render.resolution_x=700;s.render.resolution_y=460;s.render.resolution_percentage=100
  cam.data.type='ORTHO';cam.data.ortho_scale=5.5
  for name,d in [('frente',(1,-1,.55)),('lado',(0,-1,.05)),('tras',(-1,-1,.55)),('topo',(0,0,1))]:
   direction=turn@Vector(d)
   cam.location=center+direction*8
   cam.rotation_euler=(-direction).to_track_quat('-Z','Y').to_euler()
   s.render.filepath=str(out/(label+'_'+name+'.png'));bpy.ops.render.render(write_still=True)
 rot=Matrix.Rotation(-math.pi/2,3,'Z')
 views('antes',Vector((0,0,1.15)),Matrix.Identity(3))
 root=bpy.data.objects.new('BMW_E36_325i',None);s.collection.objects.link(root)
 def mat(name,color,metal,rough):
  m=bpy.data.materials.new(name);m.use_nodes=True
  p=m.node_tree.nodes.get('Principled BSDF')
  p.inputs['Base Color'].default_value=(*color,1);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough;m.diffuse_color=(*color,1)
  return m
 rubber=mat('Tire_Rubber',(.017,.017,.017),0,.82);silver=mat('Rim_Silver',(.59,.6,.62),.85,.22)
 paint=body.active_material;paint.name='Body_Paint';paint.node_tree.nodes.get('Principled BSDF').inputs['Coat Weight'].default_value=.8
 objs=[body,*body.children];world={o:o.matrix_world.copy() for o in objs}
 for o in objs:
  o.parent=root
  mx=rot.to_4x4()@Matrix.Diagonal(Vector((1.112,1,1,1)))@Matrix.Translation((-.107,0,-.492))@world[o]
  if o.type!='MESH':
   o.matrix_world=mx;continue
  o.data.transform(mx);o.matrix_world=Matrix.Identity(4)
  wheel=o.name.startswith('Wheel')
  if wheel:
   o.name='Wheel_'+('F' if 'Front' in o.name else 'R')+('L' if 'Left' in o.name else 'R')
   vs=[v.co.copy() for v in o.data.vertices];c=Vector([(min(v[i] for v in vs)+max(v[i] for v in vs))/2 for i in range(3)])
   o.data.transform(Matrix.Translation(-c));o.location=c;o.location.z=-min(v.co.z for v in o.data.vertices)
   o.data.materials.clear();o.data.materials.append(rubber);o.data.materials.append(silver)
   for p in o.data.polygons:p.material_index=int(math.hypot(p.center.y/1.112,p.center.z)<.226)
  if o==body:o.name='Body'
  if o==body or wheel:
   bm=bmesh.new();bm.from_mesh(o.data)
   bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000025)
   bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=.000005)
   bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
   bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
   for p in o.data.polygons:p.use_smooth=True
 # Match axle spacing while preserving the overall nose and tail positions.
 for o in objs:
  if o.name.startswith('Wheel_'):
   c=o.location.copy();c.x*=.84;c.y+=math.copysign(.04424,c.y)
   old=o.data
   vert=[];face=[];ids=[]
   # O perfil é uma seção do pneu ou do aro. Repetir esse perfil ao redor do eixo cria os anéis que formam a roda.
   def ring(profile,slot):
    base=len(vert);n=80
    for x,r in profile:
     for j in range(n):
      a=2*math.pi*j/n;vert.append((x,r*math.cos(a),r*math.sin(a)))
    for i in range(len(profile)):
     for j in range(n):
      k=(i+1)%len(profile);q=(j+1)%n
      face.append((base+i*n+j,base+i*n+q,base+k*n+q,base+k*n+j));ids.append(slot)
   sign=1 if c.x>0 else -1
   ring([(-.102,.215),(-.115,.238),(-.111,.29),(-.085,.322),(-.058,.328),(.058,.328),(.085,.322),(.111,.29),(.115,.238),(.102,.215)],0)
   ring([(-.099,.20),(-.099,.224),(.099,.224),(.108,.216),(.102,.20)],1)
   ring([(sign*.044,.035),(sign*.044,.171),(sign*.055,.171),(sign*.055,.035)],2)
   ring([(sign*.076,.0001),(sign*.076,.061),(sign*.107,.061),(sign*.107,.0001)],1)
   for j in range(12):
    a=2*math.pi*j/12;b=len(vert)
    for x in (.073,.098):
     for r,da in [(.05,-.17),(.212,-.045),(.212,.045),(.05,.17)]:
      vert.append((sign*x,r*math.cos(a+da),r*math.sin(a+da)))
    for f in [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]:
     face.append(tuple(b+i for i in f));ids.append(1)
   mesh=bpy.data.meshes.new(o.name);mesh.from_pydata(vert,[],face);mesh.update();o.data=mesh;o.location=c;o.location.z=.328
   disc=bpy.data.materials.get('Brake_Disc') or mat('Brake_Disc',(.24,.25,.26),.85,.43)
   for m in [rubber,silver,disc]:mesh.materials.append(m)
   for p,slot in zip(mesh.polygons,ids):p.material_index=slot;p.use_smooth=p.index<80*22
   bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
  elif o.type=='MESH':
   for v in o.data.vertices:
    v.co.x*=.84;y=v.co.y
    v.co.y+=math.copysign(.04424*max(0,min(abs(y)/1.306,(2.22-abs(y))/.914)),y)
  else:o.location.x*=.84
 bpy.context.view_layer.update()
 views('depois',Vector((0,0,.7)),rot)
 for o in [cam,s.objects.get('Light')]:
  if o:bpy.data.objects.remove(o,do_unlink=True)
 bpy.ops.object.select_all(action='DESELECT')
 for o in [root,*objs]:o.select_set(True)
 bpy.context.view_layer.objects.active=root
 # A seleção define quais peças seguem para o Unity. Os eixos da exportação fazem parte dessa passagem entre os dois programas.
 bpy.ops.export_scene.fbx(filepath=str(out/'BMW_E36_325i.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,path_mode='COPY',embed_textures=True)
 meshes=[o for o in objs if o.type=='MESH']
 coords=[o.matrix_world@v.co for o in meshes for v in o.data.vertices]
 for o in meshes:o.data.calc_loop_triangles()
 (out/'medidas.json').write_text(json.dumps(dict(largura=max(v.x for v in coords)-min(v.x for v in coords),comprimento=max(v.y for v in coords)-min(v.y for v in coords),altura=max(v.z for v in coords)-min(v.z for v in coords),entre_eixos=abs(s.objects['Wheel_FL'].location.y-s.objects['Wheel_RL'].location.y),triangulos=sum(len(o.data.loop_triangles) for o in meshes)),indent=2))
 bpy.ops.wm.save_as_mainfile(filepath=str(out/'BMW_E36_325i.blend'))
try:run()
except: (out/'erro.txt').write_text(traceback.format_exc())

