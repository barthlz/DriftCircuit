using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// O exportador gravou os filhos de Body em centímetros e com Z para cima.
public sealed class BmwModelImporter : AssetPostprocessor
{
    const string Folder = "Assets/DriftCircuit/BMW_E36/";
    // O Unity chama este método ao importar um modelo. A checagem do caminho restringe os ajustes ao FBX revisado do E36.
    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != Folder+"BMW_E36.fbx") return;
        var body = root.GetComponentsInChildren<MeshRenderer>().Single(x=>x.name=="Body");
        var banner = body.transform.Find("Windshield_Banner");
        // Uma faixa quase invisível é a pista de que os detalhes chegaram em outra unidade. Essa medida evita aplicar a correção duas vezes.
        if (banner && banner.GetComponent<MeshRenderer>().bounds.size.x < .05f)
        {
            var correction = Quaternion.AngleAxis(-90,Vector3.right);
            foreach (Transform child in body.transform)
            {
                child.position = root.transform.position + correction * ((child.position-root.transform.position)*100f);
                child.rotation = correction * child.rotation;
                child.localScale *= 100f;
            }
        }

        const string headPath = Folder+"Materials/Headlight.mat";
        const string tailPath = Folder+"Materials/Taillight_Red.mat";
        context.DependsOnArtifact(headPath);
        context.DependsOnArtifact(tailPath);
        var head = AssetDatabase.LoadAssetAtPath<Material>(headPath);
        var tail = AssetDatabase.LoadAssetAtPath<Material>(tailPath);
        if (!head || !tail) return;
        var mesh = body.GetComponent<MeshFilter>().sharedMesh;
        var materials = body.sharedMaterials;
        int paint = System.Array.FindIndex(materials, m=>m.name=="Body_Paint");
        if (paint < 0) return;
        var sections = new[]{new List<int>(),new List<int>(),new List<int>()};
        // Os faróis e as lanternas vieram na mesma malha da pintura. Mantemos os UVs do atlas
        // e separamos os índices para poder acender o freio sem iluminar a frente junto.
        var vertices = mesh.vertices;
        var triangles = mesh.GetTriangles(paint);
        for (int i=0;i<triangles.Length;i+=3)
        {
            Vector3 p = body.transform.TransformPoint((vertices[triangles[i]]+vertices[triangles[i+1]]+vertices[triangles[i+2]])/3f);
            int slot=0;
            if (Mathf.Abs(p.x)>.28f && p.y>.40f && p.y<.88f)
            {
                if(p.z>1.63f)slot=1;
                else if(p.z< -1.75f)slot=2;
            }
            for(int j=0;j<3;j++)sections[slot].Add(triangles[i+j]);
        }
        int count=mesh.subMeshCount;
        mesh.subMeshCount=count+2;
        mesh.SetTriangles(sections[0],paint);
        mesh.SetTriangles(sections[1],count);
        mesh.SetTriangles(sections[2],count+1);
        body.sharedMaterials=materials.Concat(new[]{head,tail}).ToArray();
    }
}
