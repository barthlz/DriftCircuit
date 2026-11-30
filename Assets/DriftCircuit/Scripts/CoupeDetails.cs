using System.Collections.Generic;
using UnityEngine;

public static class CoupeDetails
{
    static Mesh coupeShell;

    // Cross sections give the shell rounded shoulders and tapered bumper corners.
    static Mesh Shell()
    {
        if (coupeShell) return coupeShell;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        float[] stations = { -.5f, -.44f, -.27f, .24f, .42f, .5f };
        float[] widths = { .42f,.49f,.50f,.5f,.48f,.42f };
        for (int i = 0; i < stations.Length; i++)
        {
            float w = widths[i], z = stations[i];
            float top = i == stations.Length - 1 ? .26f : .5f;
            vertices.AddRange(new[] { new Vector3(-w*.9f,-.5f,z), new Vector3(-w,-.22f,z),
                new Vector3(-w,.17f,z), new Vector3(-w*.9f,top,z), new Vector3(w*.9f,top,z),
                new Vector3(w,.17f,z), new Vector3(w,-.22f,z), new Vector3(w*.9f,-.5f,z) });
            for (int j = 0; i > 0 && j < 8; j++)
            {
                int a = (i-1)*8+j, b = (i-1)*8+(j+1)%8;
                triangles.AddRange(new[] { a,a+8,b, b,a+8,b+8 });
            }
        }
        int end = vertices.Count-8;
        for (int j=1;j<7;j++) triangles.AddRange(new[]{0,j,j+1,end,end+j+1,end+j});
        coupeShell = new Mesh { name = "Carroceria coupé" };
        coupeShell.SetVertices(vertices);
        coupeShell.SetTriangles(triangles,0);
        coupeShell.RecalculateNormals();
        coupeShell.RecalculateBounds();
        return coupeShell;
    }
    public static CarVisuals.Wheel[] Prepare(Transform model, bool bmw, out Renderer[] lamps)
    {
        var wheels = new List<CarVisuals.Wheel>();
        var lights = new List<Renderer>();
        lamps = lights.ToArray();
        if (!model) return wheels.ToArray();
        var tires = new List<Transform>();
        var rims = new List<Transform>();
        foreach (Transform part in model)
        {
            if (part.name == "Pneu") tires.Add(part);
            if (part.name == "Roda") rims.Add(part);
            if (part.name.StartsWith("Lanterna")) lights.Add(part.GetComponent<Renderer>());
        }
        lamps = lights.ToArray();
        if (tires.Count != 4 || rims.Count != 4) return wheels.ToArray();
        var shell = model.Find("Chassi");
        if (shell) shell.GetComponent<MeshFilter>().sharedMesh = Shell();
        Material alloy = rims[0].GetComponent<Renderer>().sharedMaterial;
        Material rubber = tires[0].GetComponent<Renderer>().sharedMaterial;
        foreach (var tire in tires)
        {
            Vector3 center = tire.localPosition;
            float side = Mathf.Sign(center.x);
            Transform rim = rims.Find(r => Mathf.Sign(r.localPosition.x) == side && Mathf.Sign(r.localPosition.z) == Mathf.Sign(center.z));
            rims.Remove(rim);
            var pivot = new GameObject(center.z > 0 ? "Roda dianteira" : "Roda traseira").transform;
            pivot.SetParent(model,false);
            pivot.localPosition = center;
            tire.SetParent(pivot,true);
            rim.SetParent(pivot,true);
            rim.GetComponent<Renderer>().sharedMaterial = rubber;
            for (int i = 0; i < (bmw ? 8 : 5); i++)
            {
                var spoke = Part(pivot, "Raio", new Vector3(side*.166f,0,0), new Vector3(.025f,.44f,.028f), alloy);
                spoke.localRotation = Quaternion.Euler(i * (bmw ? 22.5f : 36f),0,0);
                if (!bmw) Tint(spoke, new Color(.045f,.05f,.06f));
            }
            wheels.Add(new CarVisuals.Wheel { mesh = pivot, front = center.z > 0 });
        }
        if (bmw)
        {
            foreach (float x in new[]{-.18f,.18f})
            {
                Tint(Part(model,"Faixa do capô",new Vector3(x,.479f,1.18f),new Vector3(.20f,.009f,1.69f),alloy),Color.white);
                Tint(Part(model,"Faixa do teto",new Vector3(x,.859f,-.25f),new Vector3(.20f,.009f,1.48f),alloy),Color.white);
            }
        }
        else
        {
            var wing = model.Find("Aerofólio");
            if (wing) wing.localScale = new Vector3(2.05f,.09f,.46f);
            foreach (float side in new[]{-1f,1f})
            {
                Part(model,"Endplate",new Vector3(side,.76f,-1.83f),new Vector3(.06f,.24f,.52f),rubber);
                Part(model,"Entrada de ar",new Vector3(side*.63f,-.02f,2.185f),new Vector3(.38f,.16f,.06f),rubber);
            }
            Part(model,"Splitter",new Vector3(0,-.26f,2.04f),new Vector3(1.91f,.06f,.45f),rubber);
        }
        return wheels.ToArray();
    }

    static Transform Part(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        part.name = name;
        part.transform.SetParent(parent,false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part.transform;
    }

    static void Tint(Transform part, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor",color);
        part.GetComponent<Renderer>().SetPropertyBlock(block);
    }
}
