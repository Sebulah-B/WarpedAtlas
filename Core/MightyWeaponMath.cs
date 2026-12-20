using System;

namespace WarpedAtlas.Core
{
    public readonly struct MightyDualWieldSnapshot
    {
        public bool IsDualWielding { get; init; }
        public float SwingsPerSecond { get; init; }
        public float AverageBaseDamage { get; init; }
        public float AverageCritChance { get; init; }
        public float ExpectedDamagePerSwing { get; init; }
        public float SustainedDps { get; init; }
    }

    /// <summary>
    /// Pure C# King of the Hill alternating-swing math shared between WarpedAtlas and BalanceLab.
    /// Mirrors MightyWeaponHelper.ShootDualWield (alternates main/offhand per swing at main-hand useTime cadence).
    /// </summary>
    public static class MightyWeaponMath
    {
        public const float TicksPerSecond = 60f;
        public const float MinEffectiveUseTime = 4f;

        public static float GetSwingsPerSecond(int mainUseTime, float attackSpeedMult = 1f)
        {
            float safeSpeed = Math.Max(0.1f, attackSpeedMult);
            float effectiveUseTime = Math.Max(MinEffectiveUseTime, mainUseTime / safeSpeed);
            return TicksPerSecond / effectiveUseTime;
        }

        public static float GetExpectedHitDamage(float baseDamage, float critChancePct, float critMultiplier = 2f)
        {
            float critRate = Math.Clamp(critChancePct / 100f, 0f, 1f);
            return baseDamage * (1f + critRate * Math.Max(0f, critMultiplier - 1f));
        }

        public static MightyDualWieldSnapshot EvaluateDualWield(
            float mainDamage,
            int mainUseTime,
            float mainCritPct,
            float? offhandDamage,
            float? offhandCritPct,
            bool hasKingOfTheHill,
            float attackSpeedMult = 1f,
            float critMultiplier = 2f)
        {
            float offDmg = offhandDamage ?? 0f;
            bool dual = hasKingOfTheHill && offDmg > 0f;
            float sps = GetSwingsPerSecond(mainUseTime, attackSpeedMult);

            float avgBase = dual ? (mainDamage + offDmg) * 0.5f : mainDamage;
            float avgCrit = dual ? (mainCritPct + (offhandCritPct ?? mainCritPct)) * 0.5f : mainCritPct;

            float mainHit = GetExpectedHitDamage(mainDamage, mainCritPct, critMultiplier);
            float expectedPerSwing = dual
                ? (mainHit + GetExpectedHitDamage(offDmg, offhandCritPct ?? mainCritPct, critMultiplier)) * 0.5f
                : mainHit;

            return new MightyDualWieldSnapshot
            {
                IsDualWielding = dual,
                SwingsPerSecond = sps,
                AverageBaseDamage = avgBase,
                AverageCritChance = avgCrit,
                ExpectedDamagePerSwing = expectedPerSwing,
                SustainedDps = expectedPerSwing * sps
            };
        }
    }
}