using UnityEngine;

// Vitrine da tela de Vitória (usada com a BMW): mostra só o visual do carro ao lado do menu, com câmera própria.
// Chamado pelo DriftGame.ShowResult. O campo piso precisa apontar para o chão da garagem.
public sealed class VictoryShowroom : MonoBehaviour
{
    public enum Modelo { BMW_E36, Skyline_R34 }
    public Modelo carroDeTeste;
    // ajustes do ângulo do carro e da câmera
    [Range(-90, 90)] public float anguloY = 32f;
    [Min(1)] public float distancia = 5.6f;
    public float altura = 1.3f;
    [Range(20, 70)] public float campoDeVisao = 40f;
    public Renderer piso;

    Camera cameraVitrine;
    Transform modelo;
    RectTransform painel;
    Bounds volumeLocal;
    float baseLocal;

    // copia só o filho Visual do prefab (sem física nem scripts do carro) e enquadra a câmera
    public void Mostrar(GameObject prefab, bool bmw, Camera camera, RectTransform menu)
    {
        cameraVitrine = camera;
        painel = menu;
        modelo = Instantiate(prefab.transform.Find("Visual"), transform);
        modelo.name = prefab.name;
        modelo.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        // monta rodas e detalhes na cópia
        CoupeDetails.Prepare(modelo, bmw, out _);
        // procura a parte de baixo dos pneus e o volume do carro, para apoiar no piso e enquadrar
        baseLocal = float.PositiveInfinity;
        bool primeiro = true;
        foreach (var parte in modelo.GetComponentsInChildren<MeshRenderer>())
        {
            Bounds bounds = parte.bounds;
            if (primeiro) { volumeLocal = bounds; primeiro = false; }
            else volumeLocal.Encapsulate(bounds);
            if (parte.name == "Pneu" || parte.name.StartsWith("Wheel_")) baseLocal = Mathf.Min(baseLocal, bounds.min.y);
        }
        if (float.IsInfinity(baseLocal)) baseLocal = volumeLocal.min.y;
        // guarda as medidas relativas à posição do modelo, porque cada modelo tem um pivô diferente
        baseLocal -= modelo.position.y;
        volumeLocal.center -= modelo.position;
        // atualiza o layout para o painel já estar na posição final antes de enquadrar
        Canvas.ForceUpdateCanvases();
        LateUpdate();
    }

    // todo quadro: apoia o carro no piso, gira e afasta a câmera até o carro caber no espaço à direita do menu
    void LateUpdate()
    {
        if (!modelo) return;
        // altura do piso
        float topo = piso.bounds.max.y;
        modelo.SetPositionAndRotation(new Vector3(0, topo-baseLocal, 0), Quaternion.Euler(0, anguloY, 0));
        Vector3 centro = modelo.TransformPoint(volumeLocal.center);
        // onde termina o painel do menu, em fração da largura da tela
        float borda = RectTransformUtility.WorldToScreenPoint(null,
            painel.TransformPoint(painel.rect.xMax, 0, 0)).x / cameraVitrine.pixelWidth;
        float inicio = Mathf.Clamp(borda + .015f, .1f, .92f);
        // centro do espaço livre à direita do painel
        float alvoX = (inicio + .98f) * .5f;
        cameraVitrine.fieldOfView = campoDeVisao;
        // direção da câmera até o carro (de cima e de frente)
        Vector3 direcao = new Vector3(0, topo + altura - centro.y, distancia).normalized;
        cameraVitrine.transform.rotation = Quaternion.LookRotation(-direcao, Vector3.up);
        float tangente = Mathf.Tan(campoDeVisao * .5f * Mathf.Deg2Rad);
        float recuo = new Vector3(0, topo + altura - centro.y, distancia).magnitude;
        // testa os 8 cantos da caixa do carro e recua a câmera até todos caberem na área livre
        for (int i = 0; i < 8; i++)
        {
            Vector3 sinal = new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
            Vector3 canto = modelo.TransformVector(Vector3.Scale(volumeLocal.extents,sinal));
            Vector3 local = Quaternion.Inverse(cameraVitrine.transform.rotation) * canto;
            recuo = Mathf.Max(recuo, Mathf.Max(Mathf.Abs(local.x)/(tangente*cameraVitrine.aspect*(.98f-inicio)),
                Mathf.Abs(local.y)/(tangente*.90f)) - local.z);
        }
        cameraVitrine.transform.position = centro + direcao * recuo;
        // desloca a imagem na horizontal para o carro ficar centralizado no espaço livre
        cameraVitrine.ResetProjectionMatrix();
        var projecao = cameraVitrine.projectionMatrix;
        projecao.m02 -= 2f * alvoX - 1f;
        cameraVitrine.projectionMatrix = projecao;
    }
}
