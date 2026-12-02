using UnityEngine;

// Aqui ficam as regras de uma tentativa. Uma nova instância começa com o tempo e a meta da fase escolhida.
public sealed class DriftRound
{
    private static readonly float[] Durations = { 60f, 100f, 120f };
    public float Remaining { get; private set; }
    public DriftRound(int stage)
    {
        Target = Targets[stage - 1];
        Remaining = Durations[stage - 1];
    }
    private static readonly int[] Targets = { 10000, 30000, 50000 };

    public enum Outcome { Running, Complete, Defeat }

    public int Target { get; }
    public float Score { get; private set; }
    // O multiplicador começa em ×1 e cresce enquanto o drift continua. O bônus chega a 3, então o total máximo é ×4.
    public float Combo => 1f + Mathf.Min(3f, chainSeconds * .45f);
    public Outcome State { get; private set; }
    private float chainSeconds;
    public bool TargetReached { get; private set; }

    public void Tick(float seconds, bool drifting, float speed, float angle)
    {
        if (State != Outcome.Running)
            return;

        // No último quadro, só vale a parte da derrapagem que coube no relógio.
        float scoringTime = Mathf.Min(seconds, Remaining);
        Remaining = Mathf.Max(0f, Remaining - seconds);
        if (drifting)
        {
            chainSeconds += scoringTime;
            // Velocidade e ângulo aumentam o ganho por segundo. Multiplicar pelo tempo do quadro faz a mesma manobra valer aproximadamente os mesmos pontos em taxas de quadros diferentes.
            Score += speed * angle * .82f * Combo * scoringTime;
        }
        else
            BreakCombo();

        if (Score >= Target)
            TargetReached = true;
            
        if (Remaining <= 0f)
            State = TargetReached ? Outcome.Complete : Outcome.Defeat;
    }

    // A colisão ou o fim do drift zera o tempo da sequência; o próximo drift começa de novo em ×1.
    public void BreakCombo() => chainSeconds = 0f;
}
