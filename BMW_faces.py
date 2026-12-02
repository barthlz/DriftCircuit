# Ferramenta de inspeção do Blender. Ela lista índice, área e vértices das faces numa região da lateral para ajudar a localizar o vidro na malha.
import bpy
from pathlib import Path
o=bpy.data.objects['Body'];m=o.data
def dump(p):return (p.index,round(p.area,3),[tuple(round(z,2) for z in m.vertices[i].co) for i in p.vertices])
Path('G:/projetos_unity/DriftCircuit/BMW_E36_entrega/faces_vidro.txt').write_text('\n'.join(str(dump(p)) for p in m.polygons if p.center.x>.45 and .46<p.center.y<1.46 and .95<p.center.z<1.33 and p.area>.006))
