using UnityEngine;

// Efeito sonoro curto que toca uma vez ao abrir a Vitória ou a Derrota.
// A música em loop dessas cenas fica no BackgroundMusic.
[RequireComponent(typeof(AudioSource))]
public sealed class ResultSound : MonoBehaviour
{
    // se ficar vazio, usa o som gerado por código
    public AudioClip resultClip;
    private AudioClip generated;

    private void Start()
    {
        var source = GetComponent<AudioSource>();
        // toca uma vez só
        source.loop = false;
        if (resultClip == null)
            generated = CreateCue(gameObject.scene.name == "Victory");
        source.PlayOneShot(resultClip != null ? resultClip : generated);
    }

    // gera 4 notas por código: sobem na vitória e descem na derrota
    private static AudioClip CreateCue(bool victory)
    {
        // 24000 amostras por segundo. Cada nota dura 4800 amostras (0,2 s)
        const int rate = 24000;
        const int noteLength = 4800;
        float[] notes = victory ? new[] { 392f, 494f, 587f, 784f } : new[] { 392f, 330f, 294f, 196f };
        var samples = new float[notes.Length * noteLength];
        for (int i = 0; i < samples.Length; i++)
        {
            int frame = i % noteLength;
            // começa rápido e cai até zero, para a nota não estalar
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
