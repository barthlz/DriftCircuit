using UnityEngine;

// Na vitória, mostramos a parte visual do carro escolhido. A vitrine tem sua própria câmera para que o jogador consiga ver o modelo ao lado dos botões.
public sealed class VictoryShowroom : MonoBehaviour
{
    public enum Modelo { BMW_E36, Skyline_R34 }
    public Modelo carroDeTeste;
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

    // Os limites das peças revelam a base dos pneus e o centro do conjunto. Assim o enquadramento funciona mesmo com pivôs diferentes entre os modelos.
    public void Mostrar(GameObject prefab, bool bmw, Camera camera, RectTransform menu)
    {
        cameraVitrine = camera;
        painel = menu;
        modelo = Instantiate(prefab.transform.Find("Visual"), transform);
        modelo.name = prefab.name;
        modelo.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        CoupeDetails.Prepare(modelo, bmw, out _);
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
        // Cada modelo tem um pivô diferente. Encostamos os pneus no piso antes de enquadrar a vitrine.
        baseLocal -= modelo.position.y;
        volumeLocal.center -= modelo.position;
        Canvas.ForceUpdateCanvases();
        LateUpdate();
    }

    // A borda do painel indica quanto da tela sobrou para o carro. O recuo da câmera leva em conta esse espaço e o campo de visão.
    void LateUpdate()
    {
        if (!modelo) return;
        float topo = piso.bounds.max.y;
        modelo.SetPositionAndRotation(new Vector3(0, topo-baseLocal, 0), Quaternion.Euler(0, anguloY, 0));
        Vector3 centro = modelo.TransformPoint(volumeLocal.center);
        float borda = RectTransformUtility.WorldToScreenPoint(null,
            painel.TransformPoint(painel.rect.xMax, 0, 0)).x / cameraVitrine.pixelWidth;
        float inicio = Mathf.Clamp(borda + .015f, .1f, .92f);
        float alvoX = (inicio + .98f) * .5f;
        cameraVitrine.fieldOfView = campoDeVisao;
        Vector3 direcao = new Vector3(0, topo + altura - centro.y, distancia).normalized;
        cameraVitrine.transform.rotation = Quaternion.LookRotation(-direcao, Vector3.up);
        float tangente = Mathf.Tan(campoDeVisao * .5f * Mathf.Deg2Rad);
        float recuo = new Vector3(0, topo + altura - centro.y, distancia).magnitude;
        // Os oito cantos delimitam o espaço necessário à direita do painel.
        for (int i = 0; i < 8; i++)
        {
            Vector3 sinal = new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
            Vector3 canto = modelo.TransformVector(Vector3.Scale(volumeLocal.extents,sinal));
            Vector3 local = Quaternion.Inverse(cameraVitrine.transform.rotation) * canto;
            recuo = Mathf.Max(recuo, Mathf.Max(Mathf.Abs(local.x)/(tangente*cameraVitrine.aspect*(.98f-inicio)),
                Mathf.Abs(local.y)/(tangente*.90f)) - local.z);
        }
        cameraVitrine.transform.position = centro + direcao * recuo;
        cameraVitrine.ResetProjectionMatrix();
        var projecao = cameraVitrine.projectionMatrix;
        projecao.m02 -= 2f * alvoX - 1f;
        cameraVitrine.projectionMatrix = projecao;
    }
}
