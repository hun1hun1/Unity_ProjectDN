public enum StatusEffectType
{
    WeaknessExposure,
    Rust,
    DefenseBreak,
    Burn,
    Thorns,
    Ward,
    AttackPowerUp,
    AttackPowerDown,
    GateClosed
}

public enum StatusEffectCategory { Debuff, Buff }

public enum BuffDuration { FixedTurns, UntilBattleEnd, NextTurn, NextAttack, NextIncomingAttack }
