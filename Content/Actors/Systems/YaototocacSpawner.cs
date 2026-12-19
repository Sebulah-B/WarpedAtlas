using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Subworlds;

namespace WarpedAtlas.Content.Actors.Systems
{
    public class YaototocacSpawner : ModSystem
    {
        private bool _rolledForCurrentRun;
        private int _ticksInDungeon;

        public static bool IsBossActive()
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type])
                    return true;
            }
            return false;
        }

        private static bool IsNearBossOrSanctuary(Vector2 worldPos)
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.ModNPC is AtlasActorNPC actor && actor.ActivePrefab?.Role == ActorRole.Companion)
                    continue;

                bool isBossOrAnchor = npc.boss
                    || NPCID.Sets.ShouldBeCountedAsBoss[npc.type]
                    || npc.dontTakeDamage;

                if (isBossOrAnchor && Vector2.Distance(worldPos, npc.Center) < 640f)
                    return true;
            }
            return false;
        }

        public override void PostUpdateWorld()
        {
            MapProfile profile = BaseDungeonSubworld.ActiveProfile;
            if (profile == null)
            {
                _rolledForCurrentRun = false;
                _ticksInDungeon = 0;
                return;
            }

            if (_rolledForCurrentRun || IsBossActive())
                return;

            _ticksInDungeon++;
            if (_ticksInDungeon < 360)
                return;

            Player targetPlayer = Main.LocalPlayer;
            if (targetPlayer == null || !targetPlayer.active || targetPlayer.dead)
                return;

            if (IsNearBossOrSanctuary(targetPlayer.Center))
                return;

            _rolledForCurrentRun = true;

            if (Main.rand.NextFloat() > 0.75f)
                return;

            int tier = PrefabRegistry.GetTierForProfile(profile);
            AtlasActorPrefab exilePrefab = PrefabRegistry.GenerateExile(tier, profile);

            for (int attempt = 0; attempt < 60; attempt++)
            {
                int dir = Main.rand.NextBool() ? 1 : -1;
                int tileX = (int)(targetPlayer.Center.X / 16f) + dir * Main.rand.Next(22, 46);
                int baseTileY = (int)(targetPlayer.Center.Y / 16f) + Main.rand.Next(-16, 16);

                if (tileX < 20 || tileX >= Main.maxTilesX - 20 || baseTileY < 20 || baseTileY >= Main.maxTilesY - 20)
                    continue;

                for (int y = baseTileY; y < baseTileY + 24 && y < Main.maxTilesY - 10; y++)
                {
                    Tile floor = Main.tile[tileX, y];
                    Tile space1 = Main.tile[tileX, y - 1];
                    Tile space2 = Main.tile[tileX, y - 2];

                    if (floor.HasTile && Main.tileSolid[floor.TileType] && !space1.HasTile && !space2.HasTile)
                    {
                        Vector2 spawnPos = new Vector2(tileX * 16 + 8, y * 16);
                        if (IsNearBossOrSanctuary(spawnPos))
                            break;

                        int idx = NPC.NewNPC(
                            new EntitySource_Misc("WarpedAtlasExileAmbush"),
                            (int)spawnPos.X,
                            (int)spawnPos.Y,
                            ModContent.NPCType<AtlasActorNPC>()
                        );

                        if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].ModNPC is AtlasActorNPC actor)
                        {
                            actor.ApplyPrefab(exilePrefab);
                            Main.NewText($"A Yaototocac hunts you: {exilePrefab.DisplayName}!", 235, 110, 65);
                        }
                        return;
                    }
                }
            }
        }
    }
}