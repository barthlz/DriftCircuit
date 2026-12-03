using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Iluminação dos carros: uma sonda de reflexo para a pintura refletir o cenário e um bloom leve.
// O DriftGame adiciona este componente em todas as cenas.
public sealed class CarLighting : MonoBehaviour
{
    VolumeProfile profile;
    // camera e grid vêm do DriftGame. O grid é a largada e serve de centro da sonda
    public void Configure(Camera camera, Transform grid)
    {
        // sonda de reflexo que captura o cenário ao redor
        var probe = gameObject.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution = 128;
        probe.size = Vector3.one * 500;
        probe.center = grid ? transform.InverseTransformPoint(grid.position + Vector3.up * 2) : Vector3.up * 2;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
        probe.backgroundColor = camera.backgroundColor;
        // renderiza uma vez só (o modo é via script), não a cada quadro
        probe.RenderProbe();
        // pós-processamento global, só com bloom
        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;
        var bloom = profile.Add<Bloom>();
        bloom.intensity.Override(.19f);
        bloom.threshold.Override(1.1f);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        // nas cenas com garagem (menu e resultado), prepara os carros de exposição
        var garage = GameObject.Find("Garagem");
        if (garage)
            foreach (Transform model in garage.transform)
                if (model.name.EndsWith("exposição"))
                    CoupeDetails.Prepare(model,model.name.StartsWith("BMW"),out _);
    }
    // o perfil foi criado por código, então libera na saída da cena
    void OnDestroy() { if (profile) Destroy(profile); }
}
