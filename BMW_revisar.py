# Revisão do modelo já preparado. Aqui são ajustados o neon e as normais da lataria antes de salvar outra versão.
import sys,math,bmesh,json
sys.path.insert(0,'G:/projetos_unity/DriftCircuit')
from BMW_vistas import *
from mathutils import Matrix
from mathutils.bvhtree import BVHTree
root=s.objects['BMW_E36_325i'];body=s.objects['Body'];o=s.objects['Neon inferior vermelho']
def material(name,color,metal,rough,emission=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF')
 for key,val in [('Base Color',(*color,1)),('Metallic',metal),('Roughness',rough),('Emission Color',(*color,1)),('Emission Strength',emission)]:p.inputs[key].default_value=val
 m.diffuse_color=(*color,1);return m
red=material('Neon_Red',(1,.002,.003),0,1,7);red.node_tree.nodes.get('Principled BSDF').inputs['Specular IOR Level'].default_value=0
vs=[];fs=[]
for z in [.094,.106]:
 for w,l in [(.51,1.88),(.494,1.864)]:
  vs.extend([(-w,-l,z),(w,-l,z),(w,l,z),(-w,l,z)])
for i in range(4):
 j=(i+1)%4
 fs.extend([(i,j,j+8,i+8),(i+4,i+12,j+12,j+4),(i+8,j+8,j+12,i+12),(i,i+4,j+4,j)])
me=bpy.data.meshes.new('Neon');me.from_pydata(vs,[],fs);me.update();o.data=me;o.name='Neon';me.materials.append(red)
for light,pos in zip(sorted([a for a in s.objects if a.type=='LIGHT'],key=lambda a:a.name),[(.49,0),(-.49,0),(0,-1.86),(0,1.86)]):
 light.location=(*pos,.095)
bm=bmesh.new();bm.from_mesh(body.data)
# Align outward-facing panel islands against the nearest exterior direction.
for f in bm.faces:
 c=f.calc_center_median();n=f.normal
 if abs(c.x)>.55 and .32<c.z<1.06 and abs(n.x)>.68 and n.x*c.x<0:f.normal_flip()
 elif c.z>.72 and abs(c.x)<.58 and abs(n.z)>.78 and n.z<0:f.normal_flip()
# O ângulo entre faces vizinhas ajuda a manter os vincos da chapa sem deixar os painéis planos com aparência facetada.
for e in bm.edges:
 if e.is_manifold:e.smooth=e.calc_face_angle()<math.radians(36)
bm.to_mesh(body.data);bm.free()
if body.data.has_custom_normals:
 bpy.context.view_layer.objects.active=body;bpy.ops.mesh.customdata_custom_splitnormals_clear()
m=body.modifiers.new('Normais dos paineis','WEIGHTED_NORMAL');m.keep_sharp=True;m.weight=65
bpy.context.view_layer.objects.active=body;bpy.ops.object.modifier_apply(modifier=m.name)
views('revisao')
bpy.ops.object.select_all(action='SELECT')
s.render.filepath=''
bpy.ops.export_scene.fbx(filepath=str(d/'BMW_E36_revisado.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,path_mode='COPY',embed_textures=True)
bpy.ops.wm.save_as_mainfile(filepath=str(d/'BMW_E36_revisado.blend'))
