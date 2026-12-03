using System.Collections.Generic;
using UnityEngine;

// Cancela das pistas. Um trigger detecta o carro, avisa o Animator (parâmetro Occupied) e toca um som.
// A animação levanta e abaixa a barra.
[RequireComponent(typeof(Animator), typeof(AudioSource), typeof(BoxCollider))]
public sealed class GateController : MonoBehaviour
{
    public AudioClip openingSound;
    // colisores do carro que estão dentro da zona (o carro tem mais de um)
    readonly HashSet<Collider> occupants = new();
    Animator animator;
    AudioSource speaker;
    AudioClip generated;
    // o Animator usa o hash do nome do parâmetro, mais rápido que usar texto
    static readonly int Occupied = Animator.StringToHash("Occupied");

    // sem som atribuído no Inspector, gera um bipe curto por código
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

    // só reage a objetos com DriftCar (cone e barril não abrem a cancela)
    void OnTriggerEnter(Collider other)
    {
        if (!other.attachedRigidbody || !other.attachedRigidbody.TryGetComponent<DriftCar>(out _)) return;
        // só o primeiro colisor abre a cancela. Os outros entram só na contagem
        if (!occupants.Add(other) || occupants.Count != 1) return;
        animator.SetBool(Occupied, true);
        speaker.PlayOneShot(openingSound ? openingSound : generated);
    }

    // a cancela só fecha quando o último colisor do carro sair da zona
    void OnTriggerExit(Collider other)
    {
        if (occupants.Remove(other) && occupants.Count == 0)
            animator.SetBool(Occupied, false);
    }

    // libera o som gerado por código
    void OnDestroy() { if (generated) Destroy(generated); }
}
