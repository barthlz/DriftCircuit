using UnityEngine;

[RequireComponent(typeof(AudioSource))]
// Cada cena inicia a própria faixa em loop. O som é 2D para o volume da música continuar estável quando o carro se afasta.
public sealed class BackgroundMusic : MonoBehaviour
{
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