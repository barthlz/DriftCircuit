using UnityEngine;

// Música de fundo em loop. Cada cena tem um objeto com este script e a própria faixa.
// Precisa ficar em um objeto separado do ResultSound, porque os dois usam o mesmo AudioSource.
[RequireComponent(typeof(AudioSource))]
public sealed class BackgroundMusic : MonoBehaviour
{
    // faixa que toca em loop
    public AudioClip music;
    [SerializeField, Range(0f, 1f)] private float volume = .35f;

    private void Start()
    {
        var source = GetComponent<AudioSource>();
        source.clip = music;
        source.loop = true;
        source.volume = volume;
        source.spatialBlend = 0f;
        source.playOnAwake = false;
        if (music) source.Play();
    }
}