# Os raios funcionam como sondas de medição. O relatório registra onde eles encontram a carroceria em várias alturas, pela lateral e pela frente.
import bpy
from mathutils import Vector
from pathlib import Path
o=bpy.data.objects['Body'];lines=[]
for z in [.91,.96,1.01,1.08,1.16,1.22,1.27,1.30,1.33]:
 row=[]
 for i in range(-8,15):
  y=i*.1;ok,p,n,idx=o.ray_cast((2,y,z),(-1,0,0));row.append(round(p.x,2) if ok else None)
 lines.append(str((z,row)))
for z in [1.14,1.19,1.24,1.28,1.31,1.34]:
 lines.append(str((z,[tuple(round(a,3) for a in o.ray_cast((x,-3,z),(0,1,0))[1]) for x in [0,.25,.48,.55]])))
Path('G:/projetos_unity/DriftCircuit/BMW_E36_entrega/raios.txt').write_text('\n'.join(lines))
