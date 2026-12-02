using UnityEngine;

[RequireComponent(typeof(AudioSource))]
// A cena de resultado toca o sinal ao abrir. Assim a troca de pista já terminou quando o primeiro som de vitória ou derrota começa.
public sealed class ResultSound : MonoBehaviour
{
    public AudioClip resultClip;
    private AudioClip generated;

    private void Start()
    {
        var source = GetComponent<AudioSource>();
        source.loop = false;
        if (resultClip == null)
            generated = CreateCue(gameObject.scene.name == "Victory");
        source.PlayOneShot(resultClip != null ? resultClip : generated);
    }

    // As notas sobem na vitória e descem na derrota. Cada amostra guarda a altura da onda sonora em um instante dessa pequena melodia.
    private static AudioClip CreateCue(bool victory)
    {
        const int rate = 24000;
        const int noteLength = 4800;
        float[] notes = victory ? new[] { 392f, 494f, 587f, 784f } : new[] { 392f, 330f, 294f, 196f };
        var samples = new float[notes.Length * noteLength];
        for (int i = 0; i < samples.Length; i++)
        {
            int frame = i % noteLength;
            float envelope = Mathf.Min(1f, frame / 160f) * (1f - frame / (float)(noteLength - 1));
            samples[i] = .24f * envelope * Mathf.Sin(2f * Mathf.PI * notes[i / noteLength] * frame / rate);
        }
        var clip = AudioClip.Create(victory ? "Vitória" : "Derrota", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (generated != null)
            Destroy(generated);
    }
}
