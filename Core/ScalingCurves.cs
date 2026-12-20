using System;

namespace WarpedAtlas.Core
{
    public enum MonsterRarity
    {
        Normal = 0,
        Magic = 1,
        Rare = 2
    }

    public static class EndgameScalingMath
    {
        public static int GetMonsterLevel(int mapTier, int depthOrLayer = 1)
        {
            int tier = Math.Max(1, mapTier);
            int depth = Math.Max(1, depthOrLayer);
            return 20 + (tier * 6) + ((depth - 1) * 3);
        }

        public static int GetItemLevel(int mapTier, int depthOrLayer = 1, MonsterRarity rarity = MonsterRarity.Normal)
        {
            int baseLevel = GetMonsterLevel(mapTier, depthOrLayer);
            return rarity switch
            {
                MonsterRarity.Magic => baseLevel + 2,
                MonsterRarity.Rare => baseLevel + 5,
                _ => baseLevel
            };
        }

        /// <summary>
        /// Smooth infinite HP multiplier past Tier 8 (linear core + gentle compound growth, clamped safely below overflow).
        /// </summary>
        public static float GetHealthMultiplier(int tier)
        {
            if (tier <= 8)
                return 1f + Math.Max(0, tier - 1) * 0.35f;

            int over = tier - 8;
            double tier8Base = 1.0 + 7 * 0.35; // 3.45x
            double scaled = tier8Base * Math.Pow(1.13, over) + (over * 0.45);
            return (float)Math.Min(scaled, 2500.0);
        }

        /// <summary>
        /// Infinite damage scaling that ramps steadily without instant-hit overflow.
        /// </summary>
        public static float GetDamageMultiplier(int tier)
        {
            if (tier <= 8)
                return 1f + Math.Max(0, tier - 1) * 0.18f;

            int over = tier - 8;
            double tier8Base = 1.0 + 7 * 0.18; // 2.26x
            double scaled = tier8Base * Math.Pow(1.065, over) + (over * 0.12);
            return (float)Math.Min(scaled, 45.0);
        }

        public static int GetDefenseBonus(int tier)
        {
            if (tier <= 8)
                return Math.Max(0, tier - 1) * 3;

            int over = tier - 8;
            return 21 + (over * 4);
        }

        /// <summary>
        /// Extra scaling multiplier applied strictly on top of existing Tier 1-8 scaling when tier > 8.
        /// </summary>
        public static float GetPostTier8HealthRatio(int tier)
        {
            if (tier <= 8)
                return 1f;

            return GetHealthMultiplier(tier) / GetHealthMultiplier(8);
        }

        public static float GetPostTier8DamageRatio(int tier)
        {
            if (tier <= 8)
                return 1f;

            return GetDamageMultiplier(tier) / GetDamageMultiplier(8);
        }

        public static int GetTrapDamage(int tier)
        {
            return Math.Clamp(45 + (tier * 11), 45, 420);
        }
    }

    public static class CampaignScalingMath
    {
        public static float GetPressureMultiplier(int pressure) => 1f + (pressure * 0.15f);

        public static int GetBaseFloorHp(int tier) => 100 + ((tier - 1) * 50);

        public static int GetScaledLife(int vanillaLifeMax, int tier, int pressure, float roleMult = 1.0f)
        {
            float pressureMult = GetPressureMultiplier(pressure);
            int baseFloorHp = GetBaseFloorHp(tier);
            return (int)(((vanillaLifeMax * 0.2f + baseFloorHp * 0.8f) * roleMult) * pressureMult);
        }

        public static int GetScaledDamage(int vanillaDamage, int tier, int pressure)
        {
            int baseDmg = vanillaDamage > 0 ? vanillaDamage : 20;
            return (int)((baseDmg * (1f + (tier - 1) * 0.15f)) * GetPressureMultiplier(pressure));
        }

        public static int GetScaledDefense(int vanillaDefense, int tier, int pressure)
        {
            return vanillaDefense + (tier * 2) + (pressure * 2);
        }

        public static long GetKillExp(int tier, bool isBoss)
        {
            return isBoss ? 500L * tier : 50L * tier;
        }
    }
}