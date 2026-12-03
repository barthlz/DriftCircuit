# Esta revisão abre os vãos laterais do BMW e dá acabamento ao interior que passa a ficar visível.
import bpy,bmesh,math,traceback
from pathlib import Path
from mathutils import Vector
d=Path('G:/projetos_unity/DriftCircuit/BMW_E36_entrega')
s=bpy.context.scene;body=s.objects['Body']
exec((d.parent/'BMW_vidros.py').read_text(encoding='utf-8-sig').split('def mat(')[0])
def run():
 for side in 'LR':bpy.data.objects.remove(s.objects['Rear_Window_'+side],do_unlink=True)
 # Crop only the side skin that crosses the inner seal profile.
 yz=[(.596,.934),(.878,.942),(1.15,.959),(1.318,1.045),(1.323,1.075),(1.230,1.17),(1.110,1.247),(.954,1.29),(.624,1.286)]
 bm=bmesh.new();bm.from_mesh(body.data)
 for sign in [-1,1]:
  faces=[f for f in bm.faces if all(.39<sign*v.co.x<.73 for v in f.verts) and any(.48<v.co.y<1.5 and .87<v.co.z<1.37 for v in f.verts)]
  for (y,z),(y2,z2) in zip(yz,yz[1:]+yz[:1]):
   normal=Vector((0,z-z2,y2-y)).normalized();point=Vector((0,y,z))
   geom=set(faces)
   for f in faces:geom.update(f.edges);geom.update(f.verts)
   bmesh.ops.bisect_plane(bm,geom=list(geom),dist=.000005,plane_co=point,plane_no=normal)
   faces=[f for f in bm.faces if all(.39<sign*v.co.x<.73 for v in f.verts) and all((Vector((0,a-b,dy))-Vector((0,a-b,dy))).length==0 for a,b,dy in []) and all((Vector((0,za-zb,yb-ya)).dot(f.calc_center_median()-Vector((0,ya,za)))>=-.00001) for (ya,za),(yb,zb) in list(zip(yz,yz[1:]+yz[:1]))[:yz.index((y,z))+1]) and .88<f.calc_center_median().z<1.36 and .5<f.calc_center_median().y<1.43]
  bmesh.ops.delete(bm,geom=faces,context='FACES')
 bm.to_mesh(body.data);bm.free();body.data.update()
 for side in 'LR':
  seal=s.objects['Rear_Window_Seal_'+side];mod=seal.modifiers.new('Perfil','SOLIDIFY');mod.thickness=.012;mod.offset=-1
  bpy.context.view_layer.objects.active=seal;bpy.ops.object.modifier_apply(modifier=mod.name)
 glass=bpy.data.materials['Glass'];body.data.materials.append(glass);slot=body.data.materials.find('Glass')
 hits=set()
 for direction in [1,-1]:
  for j in range(1,57):
   z=.96+j*.006
   for i in range(-38,39):
    x=i*.014
    if abs(x)>.615-(z-.96)*.35:continue
    ok,pos,n,index=body.ray_cast((x,-3*direction,z),(0,direction,0))
    if ok and ((direction==1 and -.87<pos.y<.14) or (direction==-1 and 1.17<pos.y<1.91)) and abs(n.z)>.47 and abs(n.x)<.5:hits.add(index)
 for idx in hits:
  p=body.data.polygons[idx];p.material_index=slot;p.use_smooth=True
 banner=s.objects['Windshield_Banner'];uv=banner.data.uv_layers.active
 for l in banner.data.loops:
  u,v=uv.data[l.index].uv;x=(u-.5)*.90;zt=1.303-.012*(2*u-1)**2
  # O raio encontra a superfície do para-brisa nessa altura. A faixa acompanha o vidro curvo em vez de ficar como uma placa reta à frente dele.
  def sample(z):
   ok,p,n,_=body.ray_cast((x,-3,z),(0,1,0));assert ok;return p
  top=sample(zt);low=zt-.13;high=zt
  for _ in range(18):
   mid=(low+high)/2
   if (top-sample(mid)).length>.20*(1-v):low=mid
   else:high=mid
  banner.data.vertices[l.vertex_index].co=sample(high)+Vector((0,-.0017,.0037))
 # Depois de ajustar a malha da faixa, carregamos a arte FriendsFuel maior e a incluímos no arquivo do Blender.
 banner.data.update();img=bpy.data.images.load(str(d/'FriendsFuel_Large.png'));img.pack()
 banner.active_material.node_tree.nodes.active.image=img
 dark=bpy.data.materials['Interior_Dark']
 def pad(name,center,size,rad,tilt=0):
  bpy.ops.mesh.primitive_cube_add(size=1,location=center);p=bpy.context.object;p.name=name;p.parent=body
  for v in p.data.vertices:
   for k in range(3):v.co[k]*=size[k]
  p.rotation_euler.x=tilt;p.data.materials.append(dark);b=p.modifiers.new('Curva','BEVEL');b.width=rad;b.segments=4;bpy.ops.object.modifier_apply(modifier=b.name)
 pad('Rear_Seat_Base',(0,.93,.54),(1.11,.42,.15),.065)
 pad('Rear_Seat_Back',(0,1.18,.73),(1.12,.13,.44),.055,-.19)
 pad('Rear_Parcel_Shelf',(0,1.40,.945),(1.06,.36,.035),.016)
 for side,sign in [('L',1),('R',-1)]:
  pad('Rear_Door_Liner_'+side,(sign*.617,.88,.70),(.048,.68,.43),.022)
  pad('B_Pillar_Trim_'+side,(sign*.584,.536,1.078),(.033,.059,.355),.016)
 views('abertas_depois')
 bpy.ops.object.select_all(action='SELECT')
 bpy.ops.export_scene.fbx(filepath=str(d/'BMW_E36_revisado.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,path_mode='COPY',embed_textures=True)
 bpy.ops.wm.save_as_mainfile(filepath=str(d/'BMW_E36_revisado.blend'))
try:run()
except:(d/'erro_abertas.txt').write_text(traceback.format_exc())
