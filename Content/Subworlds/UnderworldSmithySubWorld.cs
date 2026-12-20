using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SubworldLibrary;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using WarpedAtlas.Common.Systems;
using WarpedAtlas.Content.NPCs.Endgame;
using WarpedAtlas.Content.Tiles;

namespace WarpedAtlas.Content.Subworlds
{
    public class UnderworldSmithySubworld : Subworld
    {
        public override int Width => 240;
        public override int Height => 160;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => false;

        public override List<GenPass> Tasks => new()
        {
            new PassLegacy("Forging Underworld Smithy", BuildSmithyArena)
        };

        public override void OnEnter()
        {
            SubworldSystem.noReturn = true;
            Main.dayTime = false;
            Main.time = 16200;
        }

        private void BuildSmithyArena(GenerationProgress progress, GameConfiguration config)
        {
            progress.Message = "Awakening the Underworld Smithy...";

            // Clear world safely
            for (int x = 0; x < Main.maxTilesX; x++)
            {
                for (int y = 0; y < Main.maxTilesY; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.IsActuated = false;
                    t.WallType = 0;
                    t.LiquidAmount = 0;
                }
            }

            // Strictly inside 42-tile border margin (X: 52..188, Y: 48..112)
            int left = 54;
            int right = 186;
            int top = 48;
            int floorY = 104;
            int centerX = (left + right) / 2;

            // 1. Sealed obsidian chamber walls & ceiling + dark background walls
            for (int x = left - 4; x <= right + 4; x++)
            {
                for (int y = top - 4; y <= floorY + 12; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.WallType = WallID.ObsidianBrickUnsafe;

                    bool isBorder = x < left || x > right || y < top || y >= floorY;
                    if (isBorder)
                    {
                        t.HasTile = true;
                        t.TileType = (y == floorY && x % 4 == 0) ? TileID.RubyGemspark : TileID.ObsidianBrick;
                        t.IsActuated = false;
                    }
                }
            }

            // 2. Non-burning StoneSlab combat floor inlays
            for (int x = left + 4; x <= right - 4; x++)
            {
                Tile t = Main.tile[x, floorY];
                t.HasTile = true;
                t.TileType = (Math.Abs(x - centerX) <= 10 || Math.Abs(x - centerX) % 12 == 0)
                    ? TileID.RubyGemspark
                    : TileID.ObsidianBrick;
            }

            // 3. Colossal Leaning Crimson-Obsidian Titan (Actuated Backdrop, inspired by PoE Crucible)
            BuildLeaningObsidianTitan(centerX, floorY);

            // 4. Three Combat Platform Tiers
            PlacePlatformRow(left + 12, right - 12, floorY - 12);
            PlacePlatformRow(left + 26, right - 26, floorY - 24);
            PlacePlatformRow(centerX - 18, centerX + 18, floorY - 36);

            // 5. Central Blood-Brazier focal point & Left-Side Exit MapAltarTile
            WorldGen.PlaceObject(centerX, floorY - 1, ModContent.TileType<BloodBrazierTile>(), mute: true);
            WorldGen.PlaceObject(left + 10, floorY - 1, ModContent.TileType<MapAltarTile>(), mute: true);

            // 6. Frame tiles
            for (int x = left - 5; x <= right + 5; x++)
            {
                for (int y = top - 5; y <= floorY + 12; y++)
                {
                    if (WorldGen.InWorld(x, y, 2))
                        WorldGen.SquareTileFrame(x, y, true);
                }
            }

            Main.spawnTileX = left + 18;
            Main.spawnTileY = floorY - 3;
        }

        private static void BuildLeaningObsidianTitan(int centerX, int floorY)
        {
            // Colossal hunched silhouette rising from right-center (centerX + 26) and leaning over centerX
            for (int dy = 1; dy <= 44; dy++)
            {
                int y = floorY - dy;
                // Torso leans left as it rises
                int torsoCenter = centerX + 24 - (dy / 3);
                int halfWidth = dy < 16 ? 12 : (dy < 32 ? 15 - ((dy - 16) / 3) : 8);

                for (int x = torsoCenter - halfWidth; x <= torsoCenter + halfWidth; x++)
                {
                    if (!WorldGen.InWorld(x, y, 42)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = true;
                    t.IsActuated = true;

                    // Glowing crimson chest-core and pouring conduit stream down into the central forge
                    bool isCore = dy is >= 22 and <= 30 && Math.Abs(x - (torsoCenter - 3)) <= 2;
                    t.TileType = isCore ? TileID.RubyGemspark : TileID.ObsidianBrick;
                }
            }

            // Horned Mesoamerican headdress silhouette at top of leaning figure
            int headX = centerX + 10;
            int headY = floorY - 44;
            for (int dx = -9; dx <= 9; dx++)
            {
                for (int dy = -6; dy <= 2; dy++)
                {
                    if (Math.Abs(dx) + Math.Abs(dy) > 10) continue;
                    int x = headX + dx;
                    int y = headY + dy;
                    if (!WorldGen.InWorld(x, y, 42)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = true;
                    t.IsActuated = true;
                    t.TileType = (dy == -2 && (dx == -3 || dx == 3)) ? TileID.RubyGemspark : TileID.GraniteBlock;
                }
            }

            // Giant leaning arm gripping the forge dais on the right + molten crimson pour into centerX
            for (int step = 0; step <= 26; step++)
            {
                int pourX = centerX + 10 - (step * 10 / 26);
                int pourY = floorY - 26 + step;
                for (int w = -1; w <= 1; w++)
                {
                    if (WorldGen.InWorld(pourX + w, pourY, 42))
                    {
                        Tile t = Main.tile[pourX + w, pourY];
                        t.HasTile = true;
                        t.IsActuated = true;
                        t.TileType = TileID.RubyGemspark;
                    }
                }
            }
        }

        private static void PlacePlatformRow(int startX, int endX, int y)
        {
            for (int x = startX; x <= endX; x++)
            {
                if (!WorldGen.InWorld(x, y, 42)) continue;
                WorldGen.PlaceTile(x, y, TileID.Platforms, mute: true, forced: true, style: 13);
            }
        }
    }

    public class UnderworldSmithySystem : ModSystem
    {
        private static bool _bossSpawned;

        public override void Load()
        {
            TonalliForgeSystem.OnLaunchUnderworldSmithy = LaunchSmithy;
        }

        public override void Unload()
        {
            TonalliForgeSystem.OnLaunchUnderworldSmithy = null;
        }

        public override void OnWorldLoad() => _bossSpawned = false;
        public override void OnWorldUnload() => _bossSpawned = false;

        private static void LaunchSmithy(Player player)
        {
            if (SubworldSystem.AnyActive())
                return;

            Main.NewText("[c/ff5544:Descending into the Underworld Smithy...]", 255, 110, 95);
            SubworldSystem.Enter<UnderworldSmithySubworld>();
        }

        public override void PostUpdateWorld()
        {
            if (!SubworldSystem.IsActive<UnderworldSmithySubworld>() || _bossSpawned || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (Main.GameUpdateCount % 30 != 0)
                return;

            _bossSpawned = true;
            int centerX = (54 + 186) / 2;
            int spawnY = 100;
            int idx = NPC.NewNPC(new EntitySource_Misc("UnderworldSmithyBoss"), (centerX + 20) * 16, spawnY * 16, ModContent.NPCType<ObsidianSmithBossNPC>());
            if (idx >= 0 && idx < Main.maxNPCs)
                Main.npc[idx].netUpdate = true;

            Main.NewText("[c/ff4444:THE OBSIDIAN SMITH AWAKENS!] Break his Forge-Temper Channel to stagger him!", 255, 95, 85);
        }
    }
}