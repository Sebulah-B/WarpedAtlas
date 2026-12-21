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
        public const int ArenaLeft = 140;
        public const int ArenaRight = 280;
        public const int ArenaTop = 90;
        public const int ArenaFloorY = 152;
        public const int ArenaCenterX = (ArenaLeft + ArenaRight) / 2; // 210

        public override int Width => 420;
        public override int Height => 240;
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

            // 1. Sealed obsidian chamber walls, ceiling, floor, and background walls
            for (int x = ArenaLeft - 6; x <= ArenaRight + 6; x++)
            {
                for (int y = ArenaTop - 6; y <= ArenaFloorY + 14; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.WallType = WallID.ObsidianBrickUnsafe;

                    bool isBorder = x < ArenaLeft || x > ArenaRight || y < ArenaTop || y >= ArenaFloorY;
                    if (isBorder)
                    {
                        t.HasTile = true;
                        t.TileType = (y == ArenaFloorY && x % 4 == 0) ? TileID.RubyGemspark : TileID.ObsidianBrick;
                        t.IsActuated = false;
                    }
                }
            }

            // 2. Non-burning combat floor inlays
            for (int x = ArenaLeft + 4; x <= ArenaRight - 4; x++)
            {
                Tile t = Main.tile[x, ArenaFloorY];
                t.HasTile = true;
                t.IsActuated = false;
                t.TileType = (Math.Abs(x - ArenaCenterX) <= 10 || Math.Abs(x - ArenaCenterX) % 12 == 0)
                    ? TileID.RubyGemspark
                    : TileID.StoneSlab;
            }

            // 3. Straight-on 2D Symmetrical Procedural Obsidian Smith Titan (Actuated Backdrop)
            BuildSymmetricalSmithTitan(ArenaCenterX, ArenaFloorY);

            // 4. Three Solid Combat Platform Tiers (placed AFTER statue, explicitly non-actuated)
            PlacePlatformRow(ArenaLeft + 12, ArenaRight - 12, ArenaFloorY - 12);
            PlacePlatformRow(ArenaLeft + 26, ArenaRight - 26, ArenaFloorY - 24);
            PlacePlatformRow(ArenaCenterX - 20, ArenaCenterX + 20, ArenaFloorY - 36);

            // 5. Central Blood-Brazier focal point & Left-Side Exit MapAltarTile
            WorldGen.PlaceObject(ArenaCenterX, ArenaFloorY - 1, ModContent.TileType<BloodBrazierTile>(), mute: true);
            WorldGen.PlaceObject(ArenaLeft + 10, ArenaFloorY - 1, ModContent.TileType<MapAltarTile>(), mute: true);

            // 6. Frame tiles
            for (int x = ArenaLeft - 7; x <= ArenaRight + 7; x++)
            {
                for (int y = ArenaTop - 7; y <= ArenaFloorY + 14; y++)
                {
                    if (WorldGen.InWorld(x, y, 2))
                        WorldGen.SquareTileFrame(x, y, true);
                }
            }

            Main.spawnTileX = ArenaLeft + 18;
            Main.spawnTileY = ArenaFloorY - 3;
        }

        private static void BuildSymmetricalSmithTitan(int cx, int floorY)
        {
            // Stepped Pedestal Base (dy: 1..6)
            FillBackdropRect(cx - 18, floorY - 3, cx + 18, floorY - 1, TileID.ObsidianBrick);
            FillBackdropRect(cx - 14, floorY - 6, cx + 14, floorY - 4, TileID.StoneSlab);
            FillBackdropRect(cx - 12, floorY - 4, cx + 12, floorY - 4, TileID.RubyGemspark);

            // Legs / Greaves (dy: 7..17)
            FillBackdropRect(cx - 9, floorY - 17, cx - 3, floorY - 7, TileID.GrayBrick);
            FillBackdropRect(cx + 3, floorY - 17, cx + 9, floorY - 7, TileID.GrayBrick);
            FillBackdropRect(cx - 8, floorY - 15, cx - 4, floorY - 9, TileID.ObsidianBrick);
            FillBackdropRect(cx + 4, floorY - 15, cx + 8, floorY - 9, TileID.ObsidianBrick);

            // Armored Belt & Waist (dy: 18..21)
            FillBackdropRect(cx - 10, floorY - 21, cx + 10, floorY - 18, TileID.StoneSlab);
            FillBackdropRect(cx - 2, floorY - 20, cx + 2, floorY - 19, TileID.RubyGemspark);

            // Broad Torso & Chestplate (dy: 22..35)
            FillBackdropRect(cx - 12, floorY - 35, cx + 12, floorY - 22, TileID.ObsidianBrick);
            FillBackdropRect(cx - 10, floorY - 34, cx + 10, floorY - 24, TileID.StoneSlab);
            // Glowing Crimson Forge-Heart Core
            FillBackdropRect(cx - 3, floorY - 31, cx + 3, floorY - 27, TileID.RubyGemspark);
            FillBackdropRect(cx - 1, floorY - 26, cx + 1, floorY - 22, TileID.RubyGemspark);

            // Pauldrons / Shoulders (dy: 31..37)
            FillBackdropRect(cx - 17, floorY - 36, cx - 11, floorY - 31, TileID.GrayBrick);
            FillBackdropRect(cx + 11, floorY - 36, cx + 17, floorY - 31, TileID.GrayBrick);
            FillBackdropRect(cx - 15, floorY - 35, cx - 13, floorY - 34, TileID.RubyGemspark);
            FillBackdropRect(cx + 13, floorY - 35, cx + 15, floorY - 34, TileID.RubyGemspark);

            // Arms (dy: 20..31)
            FillBackdropRect(cx - 17, floorY - 30, cx - 13, floorY - 21, TileID.ObsidianBrick);
            FillBackdropRect(cx + 13, floorY - 30, cx + 17, floorY - 21, TileID.ObsidianBrick);
            // Gauntlets
            FillBackdropRect(cx - 18, floorY - 23, cx - 13, floorY - 20, TileID.StoneSlab);
            FillBackdropRect(cx + 13, floorY - 23, cx + 18, floorY - 20, TileID.StoneSlab);

            // Left Side (Viewer's Left): Upright Giant Forge Hammer
            FillBackdropRect(cx - 20, floorY - 38, cx - 19, floorY - 12, TileID.ObsidianBrick);
            FillBackdropRect(cx - 25, floorY - 44, cx - 14, floorY - 38, TileID.StoneSlab);
            FillBackdropRect(cx - 24, floorY - 42, cx - 15, floorY - 40, TileID.RubyGemspark);

            // Right Side (Viewer's Right): Giant Forge Tongs
            FillBackdropRect(cx + 19, floorY - 34, cx + 20, floorY - 14, TileID.GrayBrick);
            FillBackdropRect(cx + 18, floorY - 14, cx + 19, floorY - 8, TileID.StoneSlab);
            FillBackdropRect(cx + 21, floorY - 14, cx + 22, floorY - 8, TileID.StoneSlab);

            // Neck & Sculpted Head (dy: 36..44)
            FillBackdropRect(cx - 4, floorY - 37, cx + 4, floorY - 36, TileID.ObsidianBrick);
            FillBackdropRect(cx - 6, floorY - 44, cx + 6, floorY - 38, TileID.StoneSlab);
            // Glowing Crimson Eyes
            SetBackdropTile(cx - 3, floorY - 41, TileID.RubyGemspark);
            SetBackdropTile(cx + 3, floorY - 41, TileID.RubyGemspark);

            // Horned Mesoamerican Crown (dy: 45..49)
            FillBackdropRect(cx - 8, floorY - 46, cx + 8, floorY - 45, TileID.ObsidianBrick);
            FillBackdropRect(cx - 10, floorY - 49, cx - 7, floorY - 46, TileID.GrayBrick);
            FillBackdropRect(cx + 7, floorY - 49, cx + 10, floorY - 46, TileID.GrayBrick);
            FillBackdropRect(cx - 2, floorY - 49, cx + 2, floorY - 46, TileID.RubyGemspark);
        }

        private static void FillBackdropRect(int x1, int y1, int x2, int y2, ushort tileType)
        {
            for (int x = x1; x <= x2; x++)
            {
                for (int y = y1; y <= y2; y++)
                {
                    SetBackdropTile(x, y, tileType);
                }
            }
        }

        private static void SetBackdropTile(int x, int y, ushort tileType)
        {
            if (!WorldGen.InWorld(x, y, 42))
                return;

            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = tileType;
            t.IsActuated = true;
        }

        private static void PlacePlatformRow(int startX, int endX, int y)
        {
            for (int x = startX; x <= endX; x++)
            {
                if (!WorldGen.InWorld(x, y, 42)) continue;
                Tile t = Main.tile[x, y];
                t.HasTile = false;
                t.IsActuated = false;
                WorldGen.PlaceTile(x, y, TileID.Platforms, mute: true, forced: true, style: 13);
                t.IsActuated = false;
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
            int idx = NPC.NewNPC(
                new EntitySource_Misc("UnderworldSmithyBoss"),
                (UnderworldSmithySubworld.ArenaCenterX + 20) * 16,
                (UnderworldSmithySubworld.ArenaFloorY - 4) * 16,
                ModContent.NPCType<ObsidianSmithBossNPC>());

            if (idx >= 0 && idx < Main.maxNPCs)
                Main.npc[idx].netUpdate = true;

            Main.NewText("[c/ff4444:THE OBSIDIAN SMITH AWAKENS!] Break his Forge-Temper Channel to stagger him!", 255, 95, 85);
        }
    }
}