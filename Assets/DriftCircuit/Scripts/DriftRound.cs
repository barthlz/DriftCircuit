using UnityEngine;

public sealed class DriftRound
{
    public const float Duration = 120f;
    private static readonly int[] Targets = { 4000, 8000, 12000 };

    public enum Outcome { Running, Complete, Defeat }

    public int Target { get; }
    public float Score { get; private set; }
    public float Remaining { get; private set; } = Duration;
    public float Combo => 1f + Mathf.Min(3f, chainSeconds * .45f);
    public Outcome State { get; private set; }
    private float chainSeconds;
    public bool TargetReached { get; private set; }

    public DriftRound(int stage) => Target = Targets[stage - 1];

    public void Tick(float seconds, bool drifting, float speed, float angle)
    {
        if (State != Outcome.Running)
            return;

        float scoringTime = Mathf.Min(seconds, Remaining);
        Remaining = Mathf.Max(0f, Remaining - seconds);
        if (drifting)
        {
            chainSeconds += scoringTime;
            Score += speed * angle * .82f * Combo * scoringTime;
        }
        else
            BreakCombo();

        if (Score >= Target)
            TargetReached = true;
            
        if (Remaining <= 0f)
            State = TargetReached ? Outcome.Complete : Outcome.Defeat;
    }

    public void BreakCombo() => chainSeconds = 0f;
}
