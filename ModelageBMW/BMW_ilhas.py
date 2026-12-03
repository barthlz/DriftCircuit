# Uma ilha é um grupo de vértices ligados por arestas. Encontrar esses grupos ajuda a descobrir quais partes da carroceria já estão separadas.
import bpy,bmesh
from pathlib import Path
d=Path('G:/projetos_unity/DriftCircuit/BMW_E36_entrega')
o=bpy.data.objects['Body'];bm=bmesh.new();bm.from_mesh(o.data)
seen=set();rows=[]
for v in bm.verts:
 if v in seen:continue
 stack=[v];seen.add(v);vs=[]
 # Partimos de um vértice e visitamos seus vizinhos até esgotar a ilha. O conjunto seen evita contar o mesmo vértice de novo.
 while stack:
  a=stack.pop();vs.append(a)
  for e in a.link_edges:
   b=e.other_vert(a)
   if b not in seen:seen.add(b);stack.append(b)
 lo=[min(a.co[i] for a in vs) for i in range(3)];hi=[max(a.co[i] for a in vs) for i in range(3)]
 if hi[2]>.83 and (hi[1]-lo[1]>.25 or hi[0]-lo[0]>.55):rows.append((min(a.index for a in vs),len(vs),*[round(z,3) for z in lo+hi]))
(d/'ilhas.txt').write_text('\n'.join(map(str,rows)))
