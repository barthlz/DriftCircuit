using UnityEngine;

// Regras de uma fase: tempo, pontos, combo e resultado.
// O DriftGame cria um DriftRound novo a cada fase e chama o Tick todo quadro.
public sealed class DriftRound
{
    // tempo de cada pista em segundos (pista 1, 2 e 3)
    private static readonly float[] Durations = { 60f, 100f, 120f };
    public float Remaining { get; private set; }
    public DriftRound(int stage)
    {
        // stage começa em 1 e os arrays começam em 0
        Target = Targets[stage - 1];
        Remaining = Durations[stage - 1];
    }
    // meta de pontos de cada pista
    private static readonly int[] Targets = { 10000, 30000, 50000 };

    public enum Outcome { Running, Complete, Defeat }

    public int Target { get; }
    public float Score { get; private set; }
    // o combo começa em ×1 e sobe 0,45 por segundo de drift, até ×4 (1 + 3)
    public float Combo => 1f + Mathf.Min(3f, chainSeconds * .45f);
    public Outcome State { get; private set; }
    private float chainSeconds;
    // fica true quando bate a meta. O DriftGame usa isso para abrir a escolha de continuar
    public bool TargetReached { get; private set; }

    // chamado todo quadro. Recebe do carro se está em drift, a velocidade e o ângulo
    public void Tick(float seconds, bool drifting, float speed, float angle)
    {
        if (State != Outcome.Running)
            return;

        // no último quadro só vale o tempo que ainda restava no relógio
        float scoringTime = Mathf.Min(seconds, Remaining);
        Remaining = Mathf.Max(0f, Remaining - seconds);
        if (drifting)
        {
            chainSeconds += scoringTime;
            // pontos = velocidade × ângulo × 0,82 × combo × tempo do quadro
            // multiplicar pelo tempo do quadro faz render o mesmo com FPS diferentes
            Score += speed * angle * .82f * Combo * scoringTime;
        }
        // saiu do drift: o combo zera
        else
            BreakCombo();

        // bateu a meta (só marca, quem decide o que fazer é o DriftGame)
        if (Score >= Target)
            TargetReached = true;
            
        // acabou o tempo: Complete se já bateu a meta, senão Defeat
        if (Remaining <= 0f)
            State = TargetReached ? Outcome.Complete : Outcome.Defeat;
    }

    // chamado quando o carro bate ou o jogador aperta R
    public void BreakCombo() => chainSeconds = 0f;
}
