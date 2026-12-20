using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.Globals
{
    /// <summary>
    /// Gives vanilla BuffID.Bleeding an actual scaling Damage-over-Time effect on enemies.
    /// Deals 30% of the strongest applying hit per second (minimum 14 DPS), scaling naturally
    /// from Act 1 through Endgame and synergizing with Druid Hemorrhage stacks.
    /// </summary>
    public class AtlasBleedGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        private float _peakBleedHitDamage;
        private int _lastHitDamage;

        public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            RecordPotentialBleedHit(npc, damageDone);
        }

        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (projectile.friendly)
            {
                RecordPotentialBleedHit(npc, damageDone);
            }
        }

        private void RecordPotentialBleedHit(NPC npc, int damageDone)
        {
            if (npc.friendly || damageDone <= 0)
                return;

            _lastHitDamage = damageDone;
            if (npc.HasBuff(BuffID.Bleeding) && damageDone > _peakBleedHitDamage)
            {
                _peakBleedHitDamage = damageDone;
            }
        }

        public override void UpdateLifeRegen(NPC npc, ref int damage)
        {
            if (npc.friendly || !npc.HasBuff(BuffID.Bleeding))
            {
                _peakBleedHitDamage = 0f;
                return;
            }

            // Catch bleeds applied during late hit hooks after RecordPotentialBleedHit
            if (_lastHitDamage > _peakBleedHitDamage)
            {
                _peakBleedHitDamage = _lastHitDamage;
            }

            float bleedDps = Math.Max(14f, _peakBleedHitDamage * 0.30f);

            // Druid Hemorrhage stacks intensify active Bleed DoT (+15% per stack) before rupturing at 5 stacks
            if (npc.TryGetGlobalNPC(out DruidHemorrhageGlobalNPC hem) && hem.HemorrhageStacks > 0)
            {
                bleedDps *= (1f + hem.HemorrhageStacks * 0.15f);
            }

            if (npc.lifeRegen > 0)
            {
                npc.lifeRegen = 0;
            }

            // Terraria lifeRegen counts in half-HP per second
            npc.lifeRegen -= (int)Math.Round(bleedDps * 2f);

            int tickDisplay = Math.Max(4, (int)Math.Round(bleedDps / 3f));
            if (damage < tickDisplay)
            {
                damage = tickDisplay;
            }
        }

        public override void DrawEffects(NPC npc, ref Color drawColor)
        {
            if (npc.friendly || !npc.HasBuff(BuffID.Bleeding))
                return;

            if (Main.rand.NextBool(6))
            {
                Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Blood, Main.rand.NextFloat(-0.8f, 0.8f), Main.rand.NextFloat(0.2f, 1.5f), 90, default, 1.15f);
                d.velocity *= 0.6f;
            }
        }
    }
}
