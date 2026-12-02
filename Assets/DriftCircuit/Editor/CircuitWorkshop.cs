using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// É a oficina do projeto dentro do Editor: reúne materiais, prefabs, câmeras e pistas em cenas que depois podem ser abertas e jogadas.
public static class CircuitWorkshop
{
    private const string Root = "Assets/DriftCircuit";
    private static readonly string[] SceneNames = { "MainMenu", "CarSelect", "Track1", "Track2", "Track3", "Victory", "Defeat" };
    private static readonly string[] TrackNames = { "Doca Norte", "Serra Vermelha", "Aeródromo 09" };
    private static readonly string[] Accents = { "B8EC4C", "FF7155", "46DFEF" };
    private static readonly string[] Grounds = { "24333F", "684336", "35443E" };
    private static readonly string[] Skies = { "536D8A", "C58F79", "738B9E" };
    private static readonly Vector2[][] Layouts =
    {
        new Vector2[] { new(0, -55), new(58, -46), new(82, 0), new(59, 56), new(0, 67), new(-62, 52), new(-83, 0), new(-58, -49) },
        new Vector2[] { new(-62, -56), new(0, -68), new(65, -54), new(87, -15), new(49, 13), new(33, 56), new(-14, 78), new(-81, 56), new(-97, 14), new(-63, -16) },
        new Vector2[] { new(-8, -80), new(59, -72), new(94, -34), new(72, 5), new(95, 49), new(56, 82), new(2, 76), new(-27, 39), new(-80, 34), new(-102, -5), new(-80, -57) }
    };

    private static Material dark, road, rubber, glass, frontLamp, rearLamp, alloy, stripe, curbing, rail, skid;
    private static DriftCar[] cars;

    [MenuItem("DriftCircuit/Gerar cenas e prefabs")]
    private static void AssembleFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() &&
            (!File.Exists($"{Root}/Scenes/MainMenu.unity") || EditorUtility.DisplayDialog("DriftCircuit",
                "Regenerar substitui as cenas e os prefabs do DriftCircuit.", "Regenerar", "Cancelar")))
            Assemble();
    }

    [MenuItem("DriftCircuit/Gerar cenas e prefabs", true)]
    private static bool CanAssemble() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // Cada cena recebe as referências que vai precisar. Por exemplo, a pista guarda o ponto de largada e os carros disponíveis para o spawn.
    public static void Assemble()
    {
        foreach (string folder in new[] { "Materials", "Meshes", "Prefabs", "Scenes" })
            if (!AssetDatabase.IsValidFolder($"{Root}/{folder}"))
                AssetDatabase.CreateFolder(Root, folder);

        dark = Paint("Estrutura", "202733");
        road = Paint("Asfalto", "3E4857");
        rubber = Paint("Borracha", "161B22");
        glass = Paint("Vidro", "284A62", .85f);
        frontLamp = Paint("Faróis", "C4FAFF", .65f);
        rearLamp = Paint("Lanternas", "FC4059", .55f);
        alloy = Paint("Liga leve", "A8B7C9", .7f);
        stripe = Paint("Faixa branca", "DFE7E9");
        curbing = Paint("Zebra", "D05246");
        rail = Paint("Barreira", "5B6A79");
        skid = Paint("Marca de pneu", "252B33");
        cars = new[] { AssetDatabase.LoadAssetAtPath<DriftCar>(Root + "/Prefabs/BMW_E36.prefab"), CreateCar("Skyline R34", "185BCD", false) };

        var buildScenes = new EditorBuildSettingsScene[SceneNames.Length];
        for (int i = 0; i < SceneNames.Length; i++)
        {
            string name = SceneNames[i];
            int stage = i >= 2 && i <= 4 ? i - 1 : 0;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("DriftCircuit").AddComponent<DriftGame>();
            if (name == "Victory" || name == "Defeat")
            {
                game.gameObject.AddComponent<AudioSource>().playOnAwake = false;
                game.gameObject.AddComponent<ResultSound>();
            }
            Camera camera = MakeLighting(stage);
            Transform startingGrid = stage > 0 ? BuildTrack(stage - 1) : null;
            if (stage == 0)
                BuildShowroom(camera, name);

            var properties = new SerializedObject(game);
            properties.FindProperty("stage").intValue = stage;
            properties.FindProperty("sceneCamera").objectReferenceValue = camera;
            if (name == "Victory" || name == "Defeat")
            {
                if (name == "Victory")
                    game.gameObject.AddComponent<VictoryShowroom>().piso = GameObject.Find("Garagem/Piso").GetComponent<Renderer>();
                var models = properties.FindProperty("displayCars");
                models.arraySize = cars.Length;
                for (int j = 0; j < cars.Length; j++)
                    models.GetArrayElementAtIndex(j).objectReferenceValue = cars[j].gameObject;
            }
            if (stage > 0)
            {
                properties.FindProperty("trackName").stringValue = TrackNames[stage - 1];
                properties.FindProperty("startingGrid").objectReferenceValue = startingGrid;
                var choices = properties.FindProperty("cars");
                choices.arraySize = cars.Length;
                for (int j = 0; j < cars.Length; j++)
                    choices.GetArrayElementAtIndex(j).objectReferenceValue = cars[j];
            }
            properties.ApplyModifiedPropertiesWithoutUndo();
            string path = $"{Root}/Scenes/{name}.unity";
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException($"Não foi possível salvar {path}.");
            buildScenes[i] = new EditorBuildSettingsScene(path, true);
        }
        EditorBuildSettings.scenes = buildScenes;
        AssetDatabase.SaveAssets();
        AssessmentWorkshop.Install();
    }

    [MenuItem("DriftCircuit/Compilar para Windows")]
    // A build usa a lista de cenas registrada no Editor para montar o executável de Windows.
    public static void BuildWindows()
    {
        string path = Path.GetFullPath("Build/Windows/DriftCircuit.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(Array.ConvertAll(EditorBuildSettings.scenes, s => s.path), path,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Build Windows: {report.summary.result}");
    }

    private static DriftCar CreateCar(string name, string color, bool bmw)
    {
        var root = new GameObject(name);
        Rigidbody body = root.AddComponent<Rigidbody>();
        body.mass = bmw ? 1390 : 1540;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.centerOfMass = new Vector3(0, -.16f, 0);
        var chassis = root.AddComponent<BoxCollider>();
        chassis.size = new Vector3(1.79f, .69f, 4.32f);
        chassis.center = new Vector3(0, -.035f, 0);
        string contactPath = $"{Root}/Materials/Contato do chassi.asset";
        var contact = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(contactPath);
        if (contact == null)
        {
            contact = new PhysicsMaterial("Contato do chassi")
            {
                dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(contact, contactPath);
        }
        chassis.sharedMaterial = contact;

        Transform visual = Child("Visual", root.transform);
        Material paint = Paint(name, color, .91f);
        paint.SetFloat("_Metallic", .71f);
        Box("Chassi", visual, new(0, .10f, 0), new(1.82f, .54f, 4.36f), paint);
        Box("Saia", visual, new(0, -.21f, 0), new(1.86f, .15f, 4.39f), dark);
        Box("Capô", visual, new(0, .36f, 1.14f), new(1.72f, .23f, 1.82f), paint);
        Box("Porta-malas", visual, new(0, .36f, -1.52f), new(1.77f, .22f, 1.28f), paint);
        Box("Vidros", visual, new(0, .55f, -.22f), new(1.47f, .49f, 1.75f), glass);
        Box("Teto", visual, new(0, .81f, -.25f), new(1.4f, .09f, bmw ? 1.51f : 1.32f), paint);
        Box("Para-brisa", visual, new(0, .59f, .72f), new(1.41f, .58f, .07f), glass, false, Quaternion.Euler(-31, 0, 0));
        Box("Vidro traseiro", visual, new(0, .60f, -1.14f), new(1.40f, .56f, .07f), glass, false, Quaternion.Euler(30, 0, 0));
        Box("Grade", visual, new(0, .21f, 2.19f), new(.63f, .15f, .025f), rubber);
        Box("Difusor", visual, new(0, -.16f, -2.22f), new(1.48f, .13f, .05f), rubber);

        var marks = new TrailRenderer[2];
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Retrovisor", visual, new(side * .87f, .53f, .51f), new(.26f, .13f, .25f), paint);
            Box("Farol", visual, new(side * .63f, .28f, 2.177f), new(.46f, .15f, .045f), frontLamp);
            if (bmw)
                Box("Lanterna", visual, new(side * .65f, .26f, -2.18f), new(.43f, .16f, .045f), rearLamp);
            else
            {
                for (int lamp = 0; lamp < 2; lamp++)
                    Shape(PrimitiveType.Cylinder, "Lanterna circular", visual, new(side * (.56f + lamp * .19f), .27f, -2.185f),
                        new(.17f, .025f, .17f), Quaternion.Euler(90, 0, 0), rearLamp);
                Box("Suporte do aerofólio", visual, new(side * .55f, .56f, -1.8f), new(.1f, .38f, .18f), dark);
            }
            for (int axle = -1; axle <= 1; axle += 2)
            {
                Vector3 center = new(side * .85f, -.085f, axle * 1.36f);
                Quaternion rotation = Quaternion.Euler(0, 0, 90);
                Shape(PrimitiveType.Cylinder, "Pneu", visual, center, new(.65f, .14f, .65f), rotation, rubber);
                Shape(PrimitiveType.Cylinder, "Roda", visual, center + Vector3.right * side * .145f,
                    new(.41f, .015f, .41f), rotation, alloy);
            }
            Transform trail = Child("Marca de pneu", root.transform);
            trail.localPosition = new Vector3(side * .84f, -.369f, -1.36f);
            var mark = trail.gameObject.AddComponent<TrailRenderer>();
            mark.sharedMaterial = skid;
            mark.alignment = LineAlignment.TransformZ;
            trail.localRotation = Quaternion.Euler(90, 0, 0);
            mark.widthMultiplier = .16f;
            mark.time = 9f;
            mark.minVertexDistance = .22f;
            mark.emitting = false;
            marks[(side + 1) / 2] = mark;
        }
        if (!bmw)
            Box("Aerofólio", visual, new(0, .76f, -1.83f), new(1.78f, .09f, .36f), paint);

        var controller = root.AddComponent<DriftCar>();
        root.AddComponent<CarVisuals>();
        root.GetComponent<AudioSource>().playOnAwake = false;
        var properties = new SerializedObject(controller);
        properties.FindProperty("acceleration").floatValue = bmw ? 13.2f : 14.4f;
        properties.FindProperty("rotationRate").floatValue = bmw ? 1.82f : 1.64f;
        properties.FindProperty("driftGrip").floatValue = bmw ? .70f : .80f;
        var trails = properties.FindProperty("skidMarks");
        trails.arraySize = 2;
        for (int i = 0; i < 2; i++)
            trails.GetArrayElementAtIndex(i).objectReferenceValue = marks[i];
        properties.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/{name}.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab.GetComponent<DriftCar>();
    }

    private static Camera MakeLighting(int stage)
    {
        var camera = new GameObject("Câmera principal", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = ColorOf(stage == 0 ? "263A52" : Skies[stage - 1]);
        camera.fieldOfView = 58f;
        camera.farClipPlane = 410f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ColorOf("ABBBD7");
        RenderSettings.ambientEquatorColor = ColorOf("758398");
        RenderSettings.ambientGroundColor = ColorOf("414454");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90;
        RenderSettings.fogEndDistance = 320;
        RenderSettings.fogColor = camera.backgroundColor;
        var sun = new GameObject("Luz principal", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = ColorOf(stage == 2 ? "FFD9B0" : "FFF0D9");
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(43, -38, 0);
        return camera;
    }

    private static void BuildShowroom(Camera camera, string name)
    {
        Transform studio = Child("Garagem", null);
        Material accent = Paint("Garagem", "BDDC59");
        camera.transform.position = new Vector3(2.8f, 2.9f, 8.6f);
        camera.transform.LookAt(new Vector3(2.2f, .25f, 0));
        Box("Piso", studio, new(0, -.23f, 0), new(40, .4f, 32), road);
        Box("Parede", studio, new(0, 3, -6), new(40, 7, .25f), dark);
        Box("Linha de luz", studio, new(0, 2.2f, -5.85f), new(40, .07f, .03f), accent);
        for (int i = -8; i <= 8; i++)
        {
            Box("Viga", studio, new(i * 2.5f, 3.4f, -5.8f), new(.12f, 7, .24f), rail);
            Box("Demarcação", studio, new(i * 2.5f, -.018f, 5.5f), new(.06f, .01f, 3), accent);
        }
        if (name == "Victory" || name == "Defeat") return;
        int count = name == "CarSelect" || name == "MainMenu" ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            int model = i;
            Transform original = cars[model].transform.Find("Visual");
            Transform parked = UnityEngine.Object.Instantiate(original.gameObject, studio).transform;
            parked.name = cars[model].name + " — exposição";
            parked.localPosition = i == 0 ? new Vector3(-.55f, .43f, .8f) : new Vector3(-3.9f, .43f, -2.1f);
            parked.localRotation = Quaternion.Euler(0, i == 0 ? 32 : 38, 0);
        }
    }

    // O traçado começa por uma linha central. A direção de cada trecho permite encontrar a esquerda e a direita e posicionar o asfalto e suas bordas.
    private static Transform BuildTrack(int index)
    {
        Transform root = Child(TrackNames[index], null);
        Material accent = Paint(TrackNames[index] + " — sinalização", Accents[index]);
        Material ground = Paint(TrackNames[index] + " — terreno", Grounds[index]);
        Material backdrop = Paint(TrackNames[index] + " — estruturas", index == 1 ? "925E4D" : index == 2 ? "526758" : "43546B");
        Box("Terreno", root, new(0, -.5f, 0), new(650, .92f, 650), ground, true);
        Vector3[] center = Sample(Layouts[index]);
        var normals = new Vector3[center.Length];
        float halfWidth = index == 0 ? 10f : index == 1 ? 9.5f : 10.5f;
        for (int i = 0; i < center.Length; i++)
            normals[i] = Vector3.Cross(Vector3.up, center[(i + 1) % center.Length] - center[(i + center.Length - 1) % center.Length]).normalized;

        Strip("Asfalto", root, center, normals, -halfWidth, halfWidth, 0, road, index, true);
        Strip("Linha interna", root, center, normals, -halfWidth + 1f, -halfWidth + 1.15f, .012f, stripe, index);
        Strip("Linha externa", root, center, normals, halfWidth - 1.15f, halfWidth - 1f, .012f, stripe, index);
        for (int i = 0; i < center.Length; i++)
        {
            int next = (i + 1) % center.Length;
            Vector3 direction = center[next] - center[i];
            Quaternion facing = Quaternion.LookRotation(direction);
            if (i % 2 == 0)
                Box("Faixa central", root, (center[i] + center[next]) * .5f + Vector3.up * .014f, new(.14f, .018f, direction.magnitude * .47f), accent, false, facing);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = center[i] + normals[i] * halfWidth * side;
                Vector3 b = center[next] + normals[next] * halfWidth * side;
                Vector3 middle = (a + b) * .5f;
                Quaternion rotation = Quaternion.LookRotation(b - a);
                float length = Vector3.Distance(a, b);
                Box("Zebra", root, middle + Vector3.up * .025f, new(.85f, .05f, length + .1f), i % 2 == 0 ? curbing : stripe, false, rotation);
                Vector3 offset = rotation * Vector3.right * side * .83f;
                Box("Guard-rail", root, middle + offset + Vector3.up * .52f, new(.38f, 1.06f, length + .39f), rail, true, rotation);
                if (i % 4 == 0)
                    Box("Refletor", root, middle + offset + Vector3.up * 1.09f, new(.4f, .12f, .75f), accent, false, rotation);
            }
        }

        int spawnIndex = 3;
        Transform start = Child("Largada", root);
        start.position = center[spawnIndex] + Vector3.up * .381f;
        start.rotation = Quaternion.LookRotation(center[spawnIndex + 1] - center[spawnIndex - 1]);
        for (int row = 0; row < 2; row++)
            for (int column = 0; column < 16; column++)
                Box("Quadriculado", root, start.TransformPoint(new Vector3((column - 7.5f) * .8f, -.368f, -2.8f + row * .54f)),
                    new(.8f, .022f, .54f), (row + column) % 2 == 0 ? stripe : dark, false, start.rotation);

        BuildScenery(root, center, normals, halfWidth, index, backdrop, accent);
        return start;
    }

    private static void BuildScenery(Transform parent, Vector3[] center, Vector3[] normals, float halfWidth, int stage, Material backdrop, Material accent)
    {
        var random = new System.Random(1923 + stage);
        for (int i = 1; i < center.Length; i += stage == 1 ? 3 : 5)
        {
            Vector3 outward = normals[i];
            Vector3 position = center[i] + outward * (halfWidth + 7f + (float)random.NextDouble() * 13f);
            Quaternion facing = Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up));
            switch (stage)
            {
                case 0:
                    float height = i % 3 == 0 ? 5.6f : 2.8f;
                    Box("Contêiner", parent, position + Vector3.up * height / 2, new(4, height, 8), backdrop, false, facing);
                    for (int rib = -3; rib <= 3; rib++)
                        Box("Nervura", parent, position + facing * new Vector3(-2.03f, height / 2, rib), new(.09f, height, .08f), rail, false, facing);
                    Box("Demarcação do contêiner", parent, position + facing * new Vector3(-2.08f, 1.2f, 0), new(.07f, .22f, 7.7f), accent, false, facing);
                    break;
                case 1:
                    float rock = 3.5f + (float)random.NextDouble() * 9f;
                    Shape(PrimitiveType.Sphere, "Formação rochosa", parent, position + Vector3.up * rock * .17f,
                        new(rock * 1.35f, rock, rock * .78f), Quaternion.Euler(17, i * 19, 28), backdrop);
                    break;
                default:
                    Box("Hangar", parent, position + Vector3.up * 2.8f, new(9, 5.6f, 11), backdrop, false, facing);
                    Box("Cobertura", parent, position + Vector3.up * 5.65f, new(9.4f, .3f, 11.4f), rail, false, facing);
                    Box("Portão do hangar", parent, position + facing * new Vector3(-4.51f, 1.8f, 0), new(.06f, 3.6f, 6.5f), dark, false, facing);
                    break;
            }
        }
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            Vector3 position = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (128f + i % 3 * 14f);
            Shape(PrimitiveType.Sphere, "Horizonte", parent, position, new(54, 12 + i % 4 * 5, 35), Quaternion.Euler(0, i * 17, 12), backdrop);
        }
    }

    // Os pontos de controle descrevem a forma geral. A interpolação acrescenta pontos entre eles para que as curvas fiquem suaves.
    private static Vector3[] Sample(Vector2[] control)
    {
        const int steps = 12;
        var points = new Vector3[control.Length * steps];
        for (int i = 0; i < control.Length; i++)
        {
            Vector2 a = control[(i + control.Length - 1) % control.Length];
            Vector2 b = control[i];
            Vector2 c = control[(i + 1) % control.Length];
            Vector2 d = control[(i + 2) % control.Length];
            for (int j = 0; j < steps; j++)
            {
                float t = (float)j / steps;
                Vector2 p = .5f * (2f * b + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * t * t
                    + (-a + 3f * b - 3f * c + d) * t * t * t);
                points[i * steps + j] = new Vector3(p.x, 0, p.y);
            }
        }
        return points;
    }

    // Cada trecho da faixa tem uma borda de cada lado. Os triângulos unem essas bordas até fechar a volta.
    private static void Strip(string name, Transform root, Vector3[] center, Vector3[] normal, float left, float right,
        float height, Material material, int stage, bool collides = false)
    {
        int count = center.Length;
        var vertices = new Vector3[count * 2];
        var triangles = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            int a = i * 2;
            int next = (i + 1) % count * 2;
            vertices[a] = center[i] + normal[i] * left + Vector3.up * height;
            vertices[a + 1] = center[i] + normal[i] * right + Vector3.up * height;
            int offset = i * 6;
            triangles[offset] = a;
            triangles[offset + 1] = next;
            triangles[offset + 2] = a + 1;
            triangles[offset + 3] = a + 1;
            triangles[offset + 4] = next;
            triangles[offset + 5] = next + 1;
        }
        string path = $"{Root}/Meshes/{stage + 1} {name}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        GameObject strip = Child(name, root).gameObject;
        strip.AddComponent<MeshFilter>().sharedMesh = mesh;
        strip.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (collides)
            strip.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    private static Transform Child(string name, Transform parent)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material,
        bool collides = false, Quaternion? rotation = null) =>
        Shape(PrimitiveType.Cube, name, parent, position, size, rotation ?? Quaternion.identity, material, collides);

    private static GameObject Shape(PrimitiveType primitive, string name, Transform parent, Vector3 position, Vector3 size,
        Quaternion rotation, Material material, bool collides = false)
    {
        GameObject item = GameObject.CreatePrimitive(primitive);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.SetLocalPositionAndRotation(position, rotation);
        item.transform.localScale = size;
        item.GetComponent<Renderer>().sharedMaterial = material;
        if (!collides)
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
        return item;
    }

    private static Material Paint(string name, string hex, float smoothness = .17f)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        Color baseColor = ColorOf(hex);
        if (name == "Vidro") baseColor.a = .59f;
        material.SetColor("_BaseColor", baseColor);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Color ColorOf(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}
