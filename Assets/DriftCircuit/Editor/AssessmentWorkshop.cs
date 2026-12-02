using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Esta ferramenta roda no Editor e grava arquivos que podem ser inspecionados na aula. Nas pistas, são os prefabs e os clipes salvos que entram em ação.
public static class AssessmentWorkshop
{
    const string Root = "Assets/DriftCircuit";
    const string Anim = Root + "/Animations";
    const string Pref = Root + "/Prefabs/";
    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{name}.mat");

    [MenuItem("DriftCircuit/Gerar Animações")]
    // As poses fechada e aberta viram estados do Animator. Os clipes entre essas poses dão movimento à porta.
    public static void Animations()
    {
        if (!AssetDatabase.IsValidFolder(Anim)) AssetDatabase.CreateFolder(Root,"Animations");
        var open = Clip("GateOpen", 0, 4);
        var close = Clip("GateClose", 4, 0);
        var closed = Clip("GateClosed", 0, 0);
        var raised = Clip("GateRaised", 4, 4);
        string path = Anim + "/GateAnimator.controller";
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(path))
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Occupied", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Closed");
            var opening = machine.AddState("Opening");
            var top = machine.AddState("Open");
            var closing = machine.AddState("Closing");
            idle.motion = closed; opening.motion = open; top.motion = raised; closing.motion = close;
            machine.defaultState = idle;
            Link(idle,opening,true);
            Link(opening,top,null);
            Link(top,closing,false);
            Link(closing,opening,true);
            Link(closing,idle,null);
        }
        var clipPath = Anim + "/Aviso.anim";
        var notice = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (!notice) { notice = new AnimationClip(); AssetDatabase.CreateAsset(notice,clipPath); }
        AnimationUtility.SetEditorCurve(notice,EditorCurveBinding.FloatCurve("",typeof(CanvasGroup),"m_Alpha"),
            AnimationCurve.EaseInOut(0,.1f,.28f,1));
        string noticePath = Root+"/Resources/Aviso.controller";
        if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(noticePath))
        {
            var ui = AnimatorController.CreateAnimatorControllerAtPath(noticePath);
            ui.layers[0].stateMachine.AddState("Aparecer").motion = notice;
        }
        EditorUtility.SetDirty(notice);
        AssetDatabase.SaveAssets();
    }

    // A curva descreve a altura da porta ao longo do tempo. Inverter as alturas inicial e final produz o fechamento.
    static AnimationClip Clip(string name,float from,float to)
    {
        string path = $"{Anim}/{name}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip,path); }
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("Porta",typeof(Transform),"m_LocalPosition.y"),
            AnimationCurve.EaseInOut(0,from+.95f,.45f,to+.95f));
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static void Link(AnimatorState source,AnimatorState dest,bool? occupied)
    {
        var t = source.AddTransition(dest);
        t.hasExitTime = !occupied.HasValue;
        t.exitTime = 1; t.duration = .02f; t.hasFixedDuration = true;
        if (occupied.HasValue) t.AddCondition(occupied.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot,0,"Occupied");
    }

    static GameObject Part(Transform root,string name,Vector3 pos,Vector3 size,string material,PrimitiveType shape = PrimitiveType.Cube,bool solid = true)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = name;
        part.transform.SetParent(root,false);
        part.transform.localPosition = pos;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = Mat(material);
        if (!solid) Object.DestroyImmediate(part.GetComponent<Collider>());
        return part;
    }

    static void Save(GameObject root)
    {
        PrefabUtility.SaveAsPrefabAsset(root,Pref + root.name + ".prefab");
        Object.DestroyImmediate(root);
    }

    static void Prefabs()
    {
        var gate = new GameObject("Gate");
        foreach (int side in new[]{-1,1})
            Part(gate.transform,"Pilar",new Vector3(side*7.1f,2.8f,0),new Vector3(.65f,5.6f,.75f),"Estrutura");
        Part(gate.transform,"Viga",new Vector3(0,5.6f,0),new Vector3(15,.55f,.8f),"Liga leve");
        var door = new GameObject("Porta").transform;
        door.SetParent(gate.transform,false);
        door.localPosition = Vector3.up*.95f;
        Part(door,"Travessa móvel",Vector3.zero,new Vector3(13.6f,1.35f,.38f),"Zebra");
        for(int i=-6;i<=6;i+=2)
            Part(door,"Refletor",new Vector3(i,0,-.20f),new Vector3(.65f,.42f,.035f),"Faixa branca",solid:false);
        var zone = gate.AddComponent<BoxCollider>();
        zone.isTrigger = true; zone.center = Vector3.up*1.5f; zone.size = new Vector3(24,5,60);
        gate.AddComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(Anim+"/GateAnimator.controller");
        var speaker = gate.AddComponent<AudioSource>();
        speaker.playOnAwake = false; speaker.volume = .55f;
        gate.AddComponent<GateController>();
        Save(gate);

        var cone = new GameObject("Cone");
        Part(cone.transform,"Base",new Vector3(0,.07f,0),new Vector3(.72f,.14f,.72f),"Borracha");
        var mesh = new Mesh {name="Cone de trânsito"};
        var v = new System.Collections.Generic.List<Vector3>();
        var tri = new System.Collections.Generic.List<int>();
        const int sides = 16;
        for(int i=0;i<sides;i++)
        {
            float a=2*Mathf.PI*i/sides;
            v.Add(new Vector3(Mathf.Cos(a)*.31f,.14f,Mathf.Sin(a)*.31f));
            v.Add(new Vector3(Mathf.Cos(a)*.045f,1.05f,Mathf.Sin(a)*.045f));
            int j=i*2,k=(j+2)%(sides*2);
            tri.AddRange(new[]{j,j+1,k,k,j+1,k+1});
            if(i>0 && i<sides-1) tri.AddRange(new[]{0,j,k,1,k+1,j+1});
        }
        mesh.SetVertices(v); mesh.SetTriangles(tri,0); mesh.RecalculateNormals();
        string meshPath=Root+"/Meshes/Cone.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(existing) {Object.DestroyImmediate(mesh);mesh=existing;} else AssetDatabase.CreateAsset(mesh,meshPath);
        cone.AddComponent<MeshFilter>().sharedMesh=mesh;
        cone.AddComponent<MeshRenderer>().sharedMaterial=Mat("Zebra");
        var collider=cone.AddComponent<MeshCollider>(); collider.sharedMesh=mesh; collider.convex=true;
        Part(cone.transform,"Refletor",new Vector3(0,.66f,0),new Vector3(.33f,.05f,.33f),"Faixa branca",PrimitiveType.Cylinder,false);
        Dynamic(cone,3); Save(cone);

        var barrel=new GameObject("Barril");
        var drum=Part(barrel.transform,"Tambor",Vector3.up*.53f,new Vector3(.77f,.53f,.77f),"Liga leve",PrimitiveType.Cylinder,false);
        var drumCollider=drum.AddComponent<MeshCollider>(); drumCollider.sharedMesh=drum.GetComponent<MeshFilter>().sharedMesh; drumCollider.convex=true;
        Part(barrel.transform,"Cinta",Vector3.up*.64f,new Vector3(.79f,.065f,.79f),"Zebra",PrimitiveType.Cylinder,false);
        Dynamic(barrel,16); Save(barrel);

        var barrier=new GameObject("Barreira");
        Part(barrier.transform,"Bloco",Vector3.up*.52f,new Vector3(1.15f,1.04f,3.6f),"Barreira");
        Part(barrier.transform,"Faixa",Vector3.up*1.05f,new Vector3(1.16f,.09f,3.62f),"Faixa branca",solid:false);
        Save(barrier);
    }

    static void Dynamic(GameObject item,float mass)
    {
        var body=item.AddComponent<Rigidbody>(); body.mass=mass;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        body.interpolation=RigidbodyInterpolation.Interpolate;
    }

    // Instanciar pelo PrefabUtility mantém o vínculo com o original. Uma alteração no prefab pode chegar às cópias das três pistas.
    static void Place(string prefab,Transform parent,Transform mark,float offset)
    {
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Pref+prefab+".prefab"),parent);
        Vector3 point=mark.position+mark.right*offset; point.y=.015f;
        instance.transform.SetPositionAndRotation(point,mark.rotation);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
    }

    // As marcas centrais servem de referência para distribuir os desafios ao longo de cada traçado.
    public static void Install()
    {
        Animations(); Prefabs();
        for(int stage=1;stage<=3;stage++)
        {
            var scene=EditorSceneManager.OpenScene($"{Root}/Scenes/Track{stage}.unity");
            var legacy=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Select(t=>t.gameObject).Where(o=>PrefabUtility.IsAnyPrefabInstanceRoot(o)
                    && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(o).EndsWith("/PortaoLargada.prefab")).ToArray();
            foreach(var item in legacy) Object.DestroyImmediate(item);
            var previous=GameObject.Find("Desafios"); if(previous) Object.DestroyImmediate(previous);
            var group=new GameObject("Desafios").transform;
            var markers=GameObject.Find("Largada").transform.parent.Cast<Transform>().Where(t=>t.name=="Faixa central").ToArray();
            int n=markers.Length;
            if(n<20) throw new InvalidOperationException("Demarcações insuficientes em "+scene.name);
            // Índices acompanham a ordem das faixas ao longo do traçado.
            Place("Gate",group,markers[n/6],0); Place("Gate",group,markers[2*n/3],0);
            for(int i=0;i<5;i++) Place("Cone",group,markers[(n/3+i)%n],(i%2==0?1:-1)*(stage+1));
            for(int i=0;i<3;i++) Place("Barreira",group,markers[n/2+i],(stage==2?-1:1)*6);
            for(int i=0;i<3;i++) Place("Barril",group,markers[4*n/5+i],(i-1)*2.2f);
            if (!Object.FindAnyObjectByType<BackgroundMusic>())
                AddMusic("Música da pista",stage);
            EditorSceneManager.SaveScene(scene);
        }
        foreach(string name in new[]{"MainMenu","CarSelect"})
        {
            var scene=EditorSceneManager.OpenScene($"{Root}/Scenes/{name}.unity");
            if (!Object.FindAnyObjectByType<BackgroundMusic>())
            {
                AddMusic("Música do menu",1);
            }
            EditorSceneManager.SaveScene(scene);
        }
        EditorSceneManager.OpenScene(Root+"/Scenes/MainMenu.unity");
        AssetDatabase.SaveAssets();
    }
    static void AddMusic(string name,int track)
    {
        var music=new GameObject(name).AddComponent<BackgroundMusic>();
        music.music=AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Pista {track}.mp3");
        music.GetComponent<AudioSource>().playOnAwake=false;
        EditorUtility.SetDirty(music);
    }
}
