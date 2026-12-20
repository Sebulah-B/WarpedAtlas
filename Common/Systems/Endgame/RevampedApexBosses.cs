using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.Systems.Endgame
{
    public static class ApexBossHelper
    {
        public static void ApplyRushScaling(NPC npc, int rushTier, int waveIndex, bool overclocked, bool isTwinWave)
        {
            int effectiveTier = 11 + Math.Max(0, rushTier - 1) * 3 + (waveIndex / 2) + (overclocked ? 2 : 0);
            float twinAdjust = isTwinWave ? 0.68f : 1.0f;
            float hpMult = EndgameScalingMath.GetHealthMultiplier(effectiveTier) * twinAdjust;
            float dmgMult = EndgameScalingMath.GetDamageMultiplier(effectiveTier) * (overclocked ? 1.12f : 1.0f);

            npc.lifeMax = Math.Clamp((int)(npc.lifeMax * hpMult), 4500, 9500000);
            npc.life = npc.lifeMax;
            npc.damage = Math.Clamp((int)(npc.damage * dmgMult), 55, 980);
            npc.defense += EndgameScalingMath.GetDefenseBonus(effectiveTier);
            npc.netUpdate = true;
        }

        public static void DrawWorldBeam(SpriteBatch sb, Vector2 worldStart, Vector2 worldEnd, Vector2 screenPos, Color color, float thickness)
        {
            Vector2 start = worldStart - screenPos;
            Vector2 end = worldEnd - screenPos;
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length < 1f) return;

            float rot = (float)Math.Atan2(delta.Y, delta.X);
            sb.Draw(
                TextureAssets.MagicPixel.Value,
                start,
                new Rectangle(0, 0, 1, 1),
                color,
                rot,
                new Vector2(0f, 0.5f),
                new Vector2(length, thickness),
                SpriteEffects.None,
                0f
            );
        }

        public static void DrawWorldRing(SpriteBatch sb, Vector2 worldCenter, float radius, Vector2 screenPos, Color color, float thickness = 2.5f, int segments = 28)
        {
            Vector2 prev = worldCenter + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = MathHelper.TwoPi * i / segments;
                Vector2 next = worldCenter + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
                DrawWorldBeam(sb, prev, next, screenPos, color, thickness);
                prev = next;
            }
        }

        public static void DrainEnergyShield(Player target, float pct, float minFlat)
        {
            var prog = target.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.CurrentEnergyShield > 0f)
            {
                float loss = Math.Max(minFlat, prog.MaxEnergyShield * pct);
                prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - loss);
                CombatText.NewText(target.Hitbox, Color.Cyan, $"-{(int)loss} ES", dramatic: false);
            }
        }

        public static void DrainSpiritWard(Player target, float pct, float minFlat)
        {
            var prog = target.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.CurrentWard > 0f)
            {
                float loss = Math.Max(minFlat, prog.MaxWard * pct);
                prog.CurrentWard = Math.Max(0f, prog.CurrentWard - loss);
                CombatText.NewText(target.Hitbox, Color.MediumPurple, $"-{(int)loss} Ward", dramatic: false);
            }
        }
    }
}