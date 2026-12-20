using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using SubworldLibrary;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.UI;
using WarpedAtlas.Content.NPCs;

namespace WarpedAtlas.Common.Globals
{
    public class AtlasBossControl : GlobalNPC
    {
        public override void SetDefaults(NPC npc) {
            if (npc.ModNPC is ApexBossBase) {
                npc.BossBar = ModContent.GetInstance<AtlasBossBar>();
                npc.lavaImmune = true;
                npc.trapImmune = true;
                npc.knockBackResist = 0f;
            }
        }

        public override bool PreAI(NPC npc) {
            if (npc.ModNPC is ApexBossBase && SubworldSystem.IsActive<BossDomainSubworld>()) {
                int centerX = BossDomainSubworld.ArenaCenterTileX * 16;
                int centerY = BossDomainSubworld.ArenaCenterTileY * 16;
                float maxOffsetX = (BossDomainSubworld.ArenaHalfWidth - 4) * 16f;
                float maxOffsetY = (BossDomainSubworld.ArenaHalfHeight - 4) * 16f;

                if (npc.Center.X < centerX - maxOffsetX) {
                    npc.position.X = centerX - maxOffsetX - npc.width * 0.5f;
                    if (npc.velocity.X < 0) npc.velocity.X *= -0.5f;
                }
                if (npc.Center.X > centerX + maxOffsetX) {
                    npc.position.X = centerX + maxOffsetX - npc.width * 0.5f;
                    if (npc.velocity.X > 0) npc.velocity.X *= -0.5f;
                }
                if (npc.Center.Y < centerY - maxOffsetY) {
                    npc.position.Y = centerY - maxOffsetY - npc.height * 0.5f;
                    if (npc.velocity.Y < 0) npc.velocity.Y *= -0.5f;
                }
                if (npc.Center.Y > centerY + maxOffsetY) {
                    npc.position.Y = centerY + maxOffsetY - npc.height * 0.5f;
                    if (npc.velocity.Y > 0) npc.velocity.Y = 0f;
                }
            }
            return base.PreAI(npc);
        }

        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers) {
            if (npc.ModNPC is ApexBossBase) {
                // Enrage mitigation below 50% HP: +15% Damage Reduction
                if (npc.life < npc.lifeMax * 0.5f) {
                    modifiers.FinalDamage *= 0.85f;
                }
            }
        }
    }
}
