using System;

public static class DamageCalculator
{
    public static int Calculate(int baseDamage, BattleCharacter attacker, BattleCharacter defender)
    {
        int attackPower = attacker != null && defender != null && attacker != defender
            ? attacker.StatusEffects.AttackPowerModifier : 0;
        return CalculateWithModifiers(baseDamage,
            attacker != null && attacker.StatusEffects.HasStatus(StatusEffectType.Rust),
            defender != null && defender.StatusEffects.HasStatus(StatusEffectType.WeaknessExposure), attackPower);
    }

    internal static int CalculateWithModifiers(int baseDamage, bool rust, bool weaknessExposure, int attackPower)
    {
        if (baseDamage <= 0) return 0;
        int outgoing = rust ? 3 : 4;
        int incoming = weaknessExposure ? 3 : 2;
        long adjusted = Math.Max(0L, (long)baseDamage + attackPower);
        // Apply both multipliers before truncating, then absorb damage with block.
        long damage = adjusted * outgoing * incoming / 8;
        return (int)Math.Min(int.MaxValue, damage);
    }
}
