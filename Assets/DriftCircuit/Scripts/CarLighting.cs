using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class CarLighting : MonoBehaviour
{
    VolumeProfile profile;
    public void Configure(Camera camera, Transform grid)
    {
        var probe = gameObject.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution = 128;
        probe.size = Vector3.one * 500;
        probe.center = grid ? transform.InverseTransformPoint(grid.position + Vector3.up * 2) : Vector3.up * 2;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
        probe.backgroundColor = camera.backgroundColor;
        probe.RenderProbe();
        var volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;
        var bloom = profile.Add<Bloom>();
        bloom.intensity.Override(.19f);
        bloom.threshold.Override(1.1f);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var garage = GameObject.Find("Garagem");
        if (garage)
            foreach (Transform model in garage.transform)
                if (model.name.EndsWith("exposição"))
                    CoupeDetails.Prepare(model,model.name.StartsWith("BMW"),out _);
    }
    void OnDestroy() { if (profile) Destroy(profile); }
}
