using System.Collections.Generic;
using UnityEngine;

// Monta os detalhes dos carros (rodas com raios, aerofólio, LED etc.) e devolve a lista de rodas para o CarVisuals.
// As peças são achadas pelo nome (Pneu, Roda, Chassi, Lanterna), então os nomes no prefab precisam bater.
public static class CoupeDetails
{
    static Mesh coupeShell;
    // material do farol vermelho da BMW, criado uma vez e reaproveitado
    static Material bmwHeadlight;

    // gera a carroceria do cupê por código: vários cortes ao longo do carro, ligados por triângulos.
    // Os valores de largura dão ombros arredondados e pontas mais estreitas.
    static Mesh Shell()
    {
        // só gera uma vez
        if (coupeShell) return coupeShell;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        // posição (z) de cada corte e a largura dele
        float[] stations = { -.5f, -.44f, -.27f, .24f, .42f, .5f };
        float[] widths = { .42f,.49f,.50f,.5f,.48f,.42f };
        for (int i = 0; i < stations.Length; i++)
        {
            float w = widths[i], z = stations[i];
            // o último corte (traseira) é mais baixo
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
        // fecha a frente e a traseira
        int end = vertices.Count-8;
        for (int j=1;j<7;j++) triangles.AddRange(new[]{0,j,j+1,end,end+j+1,end+j});
        coupeShell = new Mesh { name = "Carroceria coupé" };
        coupeShell.SetVertices(vertices);
        coupeShell.SetTriangles(triangles,0);
        coupeShell.RecalculateNormals();
        coupeShell.RecalculateBounds();
        return coupeShell;
    }
    // procura pneus, aros e lanternas pelo nome e monta os conjuntos de roda.
    // Devolve a lista indicando quais são dianteiras (podem esterçar).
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
        // sem 4 pneus e 4 aros com esses nomes não há o que montar
        if (tires.Count != 4 || rims.Count != 4) return wheels.ToArray();
        // troca a malha do chassi pela carroceria gerada acima
        var shell = model.Find("Chassi");
        if (shell) shell.GetComponent<MeshFilter>().sharedMesh = Shell();
        Material alloy = rims[0].GetComponent<Renderer>().sharedMaterial;
        Material rubber = tires[0].GetComponent<Renderer>().sharedMaterial;
        // cada roda vira um pivô na posição do pneu, com pneu, aro e raios como filhos
        foreach (var tire in tires)
        {
            Vector3 center = tire.localPosition;
            float side = Mathf.Sign(center.x);
            // acha o aro do mesmo lado e da mesma ponta do carro
            Transform rim = rims.Find(r => Mathf.Sign(r.localPosition.x) == side && Mathf.Sign(r.localPosition.z) == Mathf.Sign(center.z));
            rims.Remove(rim);
            var pivot = new GameObject(center.z > 0 ? "Roda dianteira" : "Roda traseira").transform;
            pivot.SetParent(model,false);
            pivot.localPosition = center;
            tire.SetParent(pivot,true);
            rim.SetParent(pivot,true);
            rim.GetComponent<Renderer>().sharedMaterial = rubber;
            // raios: 8 na BMW e 5 nos outros carros, cada um girado em volta do eixo
            for (int i = 0; i < (bmw ? 8 : 5); i++)
            {
                var spoke = Part(pivot, "Raio", new Vector3(side*.166f,0,0), new Vector3(.025f,.44f,.028f), alloy);
                spoke.localRotation = Quaternion.Euler(i * (bmw ? 22.5f : 36f),0,0);
                if (!bmw) Tint(spoke, new Color(.045f,.05f,.06f));
            }
            wheels.Add(new CarVisuals.Wheel { mesh = pivot, front = center.z > 0 });
        }
        // detalhes só da BMW
        if (bmw)
        {
            // LED vermelho sob o chassi: 4 luzes de ponto, uma em cada canto
            var underglow = new GameObject("LED vermelho sob o chassi").transform;
            underglow.SetParent(model, false);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    var led = new GameObject("LED").AddComponent<Light>();
                    led.transform.SetParent(underglow, false);
                    led.transform.localPosition = new Vector3(side * .69f, -.14f, end * 1.24f);
                    led.type = LightType.Point;
                    led.color = new Color(1f, .008f, .003f);
                    led.range = 1.65f;
                    led.intensity = 3f;
                    led.shadows = LightShadows.None;
                }
            }
            // adesivo Friends Fuel colado um pouco à frente do para-brisa
            var glass = model.Find("Para-brisa");
            if (glass)
            {
                var decal = new GameObject("Adesivo FriendsFuel", typeof(SpriteRenderer));
                decal.transform.SetParent(model, false);
                decal.transform.localPosition = glass.localPosition + glass.localRotation *
                    new Vector3(0, 0, glass.localScale.z * .5f + .003f);
                decal.transform.localRotation = glass.localRotation * Quaternion.Euler(0, 180, 0);
                var renderer = decal.GetComponent<SpriteRenderer>();
                renderer.sprite = Resources.Load<Sprite>("FriendsFuel");
                renderer.sortingOrder = 1;
            }
            // faróis vermelhos com brilho (emissão). O material é criado só uma vez
            foreach (Transform part in model)
            {
                if (part.name != "Farol") continue;
                var lens = part.GetComponent<Renderer>();
                if (!bmwHeadlight)
                {
                    bmwHeadlight = new Material(lens.sharedMaterial) { name = "Farol vermelho E36" };
                    bmwHeadlight.SetColor("_BaseColor", Color.red);
                    bmwHeadlight.EnableKeyword("_EMISSION");
                    bmwHeadlight.SetColor("_EmissionColor", Color.red * 2f);
                }
                lens.sharedMaterial = bmwHeadlight;
            }
        }
        // detalhes do Skyline: aerofólio maior, placas laterais, entradas de ar e splitter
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

    // cria um cubo decorativo, sem colisor, como filho de parent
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

    // muda a cor só dessa peça sem mexer no material compartilhado (MaterialPropertyBlock)
    static void Tint(Transform part, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor",color);
        part.GetComponent<Renderer>().SetPropertyBlock(block);
    }
}
