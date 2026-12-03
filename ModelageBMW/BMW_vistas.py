# Gera imagens de inspeção no Blender. Repetir as mesmas vistas facilita comparar a silhueta antes e depois de uma revisão.
import bpy,math
from mathutils import Vector
from pathlib import Path
d=Path('G:/projetos_unity/DriftCircuit/BMW_E36_entrega')
s=bpy.context.scene
# A câmera ortográfica mantém o tamanho aparente independente da distância. A etiqueta recebida identifica a revisão no nome dos PNGs.
def views(tag):
 bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=5.15
 s.render.engine='BLENDER_WORKBENCH';s.display.shading.light='MATCAP';s.display.shading.color_type='SINGLE';s.display.shading.single_color=(.65,.65,.65)
 s.render.resolution_x=1000;s.render.resolution_y=650;s.render.resolution_percentage=100
 for n,v in [('frente',(1,-1,.52)),('lado',(1,0,.08)),('tras',(1,1,.52)),('topo',(0,0,1)),('baixo',(.1,.1,-1))]:
  v=Vector(v);cam.location=Vector((0,0,.68))+v*8;cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(d/(tag+'_'+n+'.png'));bpy.ops.render.render(write_still=True)
 bpy.data.objects.remove(cam,do_unlink=True)
if __name__=='__main__':
 views('inspecao')
 o=s.objects['Neon inferior vermelho']
 (d/'neon_original.txt').write_text(str([tuple(round(z,3) for z in o.matrix_world@v.co) for v in o.data.vertices]))
