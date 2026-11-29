using System;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyHealthPhase", menuName = "Enemy/Health Phase")]
public sealed class EnemyHealthPhase : ScriptableObject
{
    [SerializeField, Range(1, 99)] private int belowHealthPercent = 70;
    [SerializeField] private StatusEffectData closedStatus;
    [SerializeField] private UISpriteAnimation openingAnimation;
    [SerializeField] private UISpriteAnimation openIdle;
    [SerializeField] private UISpriteAnimation openDefeat;
    [SerializeField, Min(0)] private int openingBlock;
    [SerializeField] private EnemyBehavior openBehavior;

    internal StatusEffectData ClosedStatus => closedStatus;
    internal UISpriteAnimation OpeningAnimation => openingAnimation;
    internal UISpriteAnimation OpenIdle => openIdle;
    internal UISpriteAnimation OpenDefeat => openDefeat;
    internal int OpeningBlock => openingBlock;
    internal EnemyBehavior OpenBehavior => openBehavior;

    internal bool ShouldOpen(int hp, int maximum) =>
        hp > 0 && (long)hp * 100 < (long)maximum * belowHealthPercent;

    internal void Validate()
    {
        if (belowHealthPercent < 1 || belowHealthPercent > 99 || openingBlock < 0 ||
            closedStatus == null || closedStatus.Type != StatusEffectType.GateClosed ||
            !closedStatus.CanApply(0, 1) || openingAnimation == null || openIdle == null ||
            openDefeat == null || openBehavior == null || openBehavior.HealthPhase != null)
            throw new InvalidOperationException($"Phase '{name}' requires its status, animations, and a following behavior.");
        openingAnimation.Validate();
        openIdle.Validate();
        openDefeat.Validate();
        openBehavior.Validate();
    }
}
