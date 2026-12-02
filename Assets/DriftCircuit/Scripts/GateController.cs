using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(AudioSource), typeof(BoxCollider))]
// A zona invisível detecta a aproximação do carro. O script informa ao Animator se a passagem está ocupada, e os clipes movem a porta.
public sealed class GateController : MonoBehaviour
{
    public AudioClip openingSound;
    readonly HashSet<Collider> occupants = new();
    Animator animator;
    AudioSource speaker;
    AudioClip generated;
    static readonly int Occupied = Animator.StringToHash("Occupied");

    // Se a equipe ainda não escolheu um áudio no Inspector, geramos um sinal curto para que a abertura já tenha som.
    void Awake()
    {
        animator = GetComponent<Animator>();
        speaker = GetComponent<AudioSource>();
        if (!openingSound)
        {
            const int rate = 22050;
            var samples = new float[rate / 3];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                samples[i] = .35f * Mathf.Sin(2 * Mathf.PI * (310*t + 420*t*t))
                    * Mathf.Sin(Mathf.PI * i / samples.Length);
            }
            generated = AudioClip.Create("Sinal da cancela", samples.Length, 1, rate, false);
            generated.SetData(samples, 0);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.attachedRigidbody || !other.attachedRigidbody.TryGetComponent<DriftCar>(out _)) return;
        // A cabine pode sair da zona antes das rodas traseiras. Contamos os colisores
        // para o portão só fechar depois que o carro inteiro passar.
        if (!occupants.Add(other) || occupants.Count != 1) return;
        animator.SetBool(Occupied, true);
        speaker.PlayOneShot(openingSound ? openingSound : generated);
    }

    // A saída de um colisor só libera o fechamento quando a lista de partes do carro dentro da zona fica vazia.
    void OnTriggerExit(Collider other)
    {
        if (occupants.Remove(other) && occupants.Count == 0)
            animator.SetBool(Occupied, false);
    }

    void OnDestroy() { if (generated) Destroy(generated); }
}
