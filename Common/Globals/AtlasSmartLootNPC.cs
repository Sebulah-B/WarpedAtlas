using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Loot;

namespace WarpedAtlas.Common.Globals
{
    public class AtlasSmartLootNPC : GlobalNPC
    {
        public override void OnKill(NPC npc)
        {
            if (npc.friendly || npc.CountsAsACritter || npc.lifeMax <= 5 || npc.SpawnedFromStatue)
                return;

            MapProfile activeProfile = BaseDungeonSubworld.ActiveProfile;
            if (activeProfile == null)
                return;

            Player killer = npc.lastInteraction != 255 ? Main.player[npc.lastInteraction] : Main.LocalPlayer;

            float gearChance = npc.boss ? 1.0f : 0.06f; // Expand to 0.25f if an Elite/Champion modifier is active
            if (Main.rand.NextFloat() < gearChance)
            {
                // Use EntitySource_Misc instead of npc.GetSource_Loot() so AtlasLootFilter
                // does not vaporize vanilla base equipment spawned by Smart Loot
                IEntitySource smartLootSource = new EntitySource_Misc("WarpedAtlasSmartLoot");

                int dropCount = npc.boss ? 2 : 1;
                for (int i = 0; i < dropCount; i++)
                {
                    AtlasSmartLootService.SpawnMobLootDrop(
                        smartLootSource,
                        npc.Center,
                        killer,
                        activeProfile,
                        isBossOrElite: npc.boss
                    );
                }
            }
        }
    }
}