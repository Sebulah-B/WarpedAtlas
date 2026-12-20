using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using Terraria.WorldBuilding;
using Terraria.GameContent.Generation;
using SubworldLibrary;
using WarpedAtlas.Common.Systems.Endgame;

namespace WarpedAtlas.Content.Subworlds
{
    public class BossDomainSubworld : Subworld
    {
        public override int Width => 800;
        public override int Height => 800;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => false;

        public static Rectangle OpenArenaBounds = Rectangle.Empty;
        public static int ArenaCenterTileX = 400;
        public static int ArenaCenterTileY = 400;
        public static int ArenaHalfWidth = 60;
        public static int ArenaHalfHeight = 40;

        private const byte PaintRed = 13;
        private const byte PaintGreen = 16;

        public override List<GenPass> Tasks => new List<GenPass>()
        {
            new PassLegacy("Building Apex Arena", (progress, configuration) => {
                progress.Message = "Constructing Boss Domain...";
                VolcanicFoundryHazardSystem.ClearVents();

                if (BaseDungeonSubworld.ActiveProfile == null)
                    BaseDungeonSubworld.ActiveProfile = new DungeonProfile();

                MapProfile profile = BaseDungeonSubworld.ActiveProfile;
                ushort floorTile = profile.TileId;
                ushort wallTile = profile.WallId;
                UnifiedRandom rng = new UnifiedRandom(Environment.TickCount);

                int centerX = Width / 2;
                int arenaRadius = profile.LayoutStyle is ActLayoutStyle.CelestialArchipelago or ActLayoutStyle.GraniteCavernAntechambers ? 68 : 60;
                int arenaHeight = profile.LayoutStyle == ActLayoutStyle.VolcanicFoundry ? 32 : (profile.LayoutStyle is ActLayoutStyle.CelestialArchipelago or ActLayoutStyle.GraniteCavernAntechambers ? 44 : 40);
                int centerY = profile.LayoutStyle is ActLayoutStyle.AlpinePeakAscent or ActLayoutStyle.CelestialArchipelago ? 310 : Height / 2;

                ArenaCenterTileX = centerX;
                ArenaCenterTileY = centerY;
                ArenaHalfWidth = arenaRadius;
                ArenaHalfHeight = arenaHeight;
                OpenArenaBounds = Rectangle.Empty;

                // 1. Clear world space cleanly
                for (int x = 0; x < Width; x++) {
                    for (int y = 0; y < Height; y++) {
                        Tile tile = Main.tile[x, y];
                        tile.HasTile = false;
                        tile.IsActuated = false;
                        tile.WallType = 0;
                        tile.LiquidAmount = 0;
                        tile.TileColor = 0;
                    }
                }

                int floorY = centerY + arenaHeight;
                int ceilY = centerY - arenaHeight;
                int altarBaseY = floorY + 1;

                int frameMinX = centerX - arenaRadius - 8;
                int frameMaxX = centerX + arenaRadius + 8;
                int frameMinY = ceilY - 8;
                int frameMaxY = floorY + 28;

                // 2. Act-Specific Bespoke Boss Arena Construction
                if (profile.LayoutStyle == ActLayoutStyle.CelestialArchipelago)
                {
                    // =========================================================================
                    // ACT 4: FARUM AZULA EPICENTER SANCTUM (Open-Sky Shattered Floating Dais)
                    // =========================================================================
                    Main.worldSurface = 500.0;
                    Main.rockLayer = 550.0;
                    OpenArenaBounds = new Rectangle(centerX - arenaRadius - 8, ceilY - 16, (arenaRadius + 8) * 2, (arenaHeight * 2) + 30);

                    int leftEdge = centerX - arenaRadius;
                    int rightEdge = centerX + arenaRadius;

                    // 1. Wide Shattered Floating Island Deck + Deep Jagged Torn Underside
                    for (int x = leftEdge; x <= rightEdge; x++) {
                        float u = (x - leftEdge) / (float)Math.Max(1, rightEdge - leftEdge);
                        float edgeFactor = MathF.Sin(u * MathHelper.Pi);
                        int jag = (int)Math.Round(MathF.Sin(x * 0.38f) * 4.5f + MathF.Cos(x * 0.14f) * 4f);
                        int depth = Math.Max(5, (int)(edgeFactor * 26f) + jag);

                        for (int dy = 0; dy < depth; dy++) {
                            ushort mat;
                            if (dy == 0)
                                mat = ((x - centerX) % 6 == 0) ? TileID.GoldBrick : TileID.PearlstoneBrick;
                            else if (dy < 4)
                                mat = TileID.MarbleBlock;
                            else
                                mat = ((x + dy) % 7 == 0) ? TileID.Pearlstone : TileID.GrayBrick;

                            PlaceBlock(x, floorY + dy, mat, 0, 0);
                        }
                    }

                    // Drifting actuated rubble slabs beneath the floating dais
                    for (int c = 0; c < 14; c++) {
                        int cx = rng.Next(leftEdge + 6, rightEdge - 8);
                        int cy = floorY + rng.Next(20, 42);
                        int cw = rng.Next(3, 7);
                        int ch = rng.Next(2, 5);
                        for (int dx = 0; dx < cw; dx++) {
                            for (int dy = 0; dy < ch; dy++) {
                                if (rng.NextFloat() < 0.78f)
                                    PlaceActuatedBlock(cx + dx, cy + dy, dy == 0 ? TileID.PearlstoneBrick : TileID.GrayBrick);
                            }
                        }
                    }

                    // 2. Twin 54-Tile Disintegrating Cathedral Spires (Purely Actuated/Wall Backdrop — Zero Snags)
                    BuildArenaDisintegratingSpire(leftEdge + 4, floorY, 15, 54, slopeDir: 1, rng);
                    BuildArenaDisintegratingSpire(rightEdge - 18, floorY, 15, 54, slopeDir: -1, rng);

                    // 3. Shattered Aqueduct Colonnade Behind the Battlefield (Actuated Silhouettes)
                    for (int px = leftEdge + 28; px <= rightEdge - 28; px += 18) {
                        if (Math.Abs(px - centerX) < 10) continue;
                        int colH = rng.Next(22, 34);
                        for (int dy = 1; dy <= colH; dy++) {
                            int y = floorY - dy;
                            ushort mat = dy == colH ? TileID.GoldBrick : (dy % 5 == 0 ? TileID.MarbleBlock : TileID.PearlstoneBrick);
                            PlaceActuatedBlock(px, y, mat, WallID.HallowUnsafe1);
                            PlaceActuatedBlock(px + 1, y, TileID.PearlstoneBrick, WallID.HallowUnsafe1);
                        }
                        for (int ax = 1; ax <= 5; ax++) {
                            PlaceActuatedBlock(px + 1 + ax, floorY - colH + (ax / 2), TileID.MarbleBlock);
                            PlaceActuatedBlock(px - ax, floorY - colH + (ax / 2), TileID.MarbleBlock);
                        }
                    }

                    // Floating broken masonry flecks high overhead in the storm
                    for (int c = 0; c < 14; c++) {
                        int cx = rng.Next(leftEdge + 10, rightEdge - 10);
                        int cy = rng.Next(floorY - 68, floorY - 40);
                        int cw = rng.Next(2, 5);
                        int ch = rng.Next(1, 3);
                        for (int dx = 0; dx < cw; dx++) {
                            for (int dy = 0; dy < ch; dy++) {
                                if (rng.NextFloat() < 0.75f)
                                    PlaceActuatedBlock(cx + dx, cy + dy, dy == 0 ? TileID.MarbleBlock : TileID.PearlstoneBrick);
                            }
                        }
                    }

                    // 4. 3 Clean Platform Tiers Aligned to Triad Laser Grids & Torch Pass
                    PlaceArenaPlatforms(centerX - arenaRadius + 10, centerX + arenaRadius - 10, floorY - 13, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - arenaRadius + 18, centerX + arenaRadius - 18, floorY - 26, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - 32, centerX + 32, floorY - 39, profile.PlatformStyle);

                    altarBaseY = floorY;
                    frameMinX = leftEdge - 14;
                    frameMaxX = rightEdge + 14;
                    frameMinY = floorY - 82;
                    frameMaxY = floorY + 48;
                }
                else if (profile.LayoutStyle == ActLayoutStyle.AlpinePeakAscent)
                {
                    // =========================================================================
                    // ACT 5: FELWINTER PEAK SUMMIT SANCTUARY (Massive Grounded Mountain + Temple Facade)
                    // =========================================================================
                    Main.worldSurface = 500.0;
                    Main.rockLayer = 550.0;
                    OpenArenaBounds = new Rectangle(centerX - arenaRadius - 8, ceilY - 14, (arenaRadius + 8) * 2, (arenaHeight * 2) + 28);

                    int mountainLeftX = Math.Max(44, centerX - arenaRadius - 150);
                    int mountainRightX = Math.Min(Width - 45, centerX + arenaRadius + 150);
                    int baseBottomY = Math.Min(Height - 46, floorY + 135);

                    // 1. Massive Continuous Alpine Peak Massif Extending Far Off Both Screen Edges
                    for (int x = mountainLeftX; x <= mountainRightX; x++) {
                        int dist = Math.Abs(x - centerX);
                        int surfaceY;

                        if (dist <= arenaRadius - 4) {
                            surfaceY = floorY;
                        } else if (dist <= arenaRadius + 10) {
                            float u = (dist - (arenaRadius - 4)) / 14f;
                            surfaceY = floorY - (int)Math.Round(MathF.Sin(u * MathHelper.Pi) * 6f);
                        } else {
                            int slopeDist = dist - (arenaRadius + 10);
                            int crag = (int)Math.Round(MathF.Sin(x * 0.08f) * 3.5f + MathF.Cos(x * 0.03f) * 4f);
                            surfaceY = floorY + (int)(slopeDist * 0.52f) + crag;
                        }

                        int rootJag = (int)Math.Round(MathF.Sin(x * 0.09f) * 8f + MathF.Cos(x * 0.04f) * 6f);
                        int colBottom = Math.Min(Height - 44, baseBottomY + rootJag);

                        for (int y = surfaceY; y <= colBottom; y++) {
                            int depth = y - surfaceY;
                            ushort mat;
                            if (depth == 0 && dist <= arenaRadius - 4 && (x % 4 == 0 || dist <= 12))
                                mat = TileID.StoneSlab;
                            else if (depth < 5)
                                mat = TileID.SnowBlock;
                            else if (depth < 16)
                                mat = TileID.IceBlock;
                            else {
                                int strata = (y + (int)(MathF.Sin(x * 0.04f) * 4f)) % 18;
                                mat = strata < 3 ? TileID.StoneSlab : TileID.IceBrick;
                            }
                            PlaceBlock(x, y, mat, 0, 0);
                        }
                    }

                    // 2. Recessed Mountain Cliff Ridge Behind the Courtyard (Actuated/Wall Silhouette Only)
                    int facadeHalfW = 42;
                    for (int x = centerX - facadeHalfW - 18; x <= centerX + facadeHalfW + 18; x++) {
                        float u = (x - (centerX - facadeHalfW - 18)) / (float)((facadeHalfW + 18) * 2);
                        int peakH = 12 + (int)Math.Round(MathF.Sin(u * MathHelper.Pi) * 30f + MathF.Sin(x * 0.18f) * 2.5f);
                        int ridgeTopY = floorY - peakH;

                        for (int y = ridgeTopY; y < floorY; y++) {
                            int depthFromRidge = y - ridgeTopY;
                            if (depthFromRidge < 4)
                                PlaceActuatedBlock(x, y, TileID.SnowBlock, WallID.SnowWallUnsafe);
                            else if (depthFromRidge < 10)
                                PlaceActuatedBlock(x, y, TileID.IceBlock, WallID.IceUnsafe);
                            else if (x >= 42 && x < Width - 42 && y >= 42 && y < Height - 42) {
                                Tile bg = Main.tile[x, y];
                                bg.WallType = WallID.IceUnsafe;
                            }
                        }
                    }

                    // 3. Felwinter Iron-Temple Colonnade Carved Into the Summit Cliff (Purely Actuated & Wall)
                    int templeLeft = centerX - 36;
                    int templeRight = centerX + 36;
                    int lintelY = floorY - 22;

                    for (int x = templeLeft; x <= templeRight; x++) {
                        for (int y = lintelY; y < floorY; y++) {
                            if (x >= 42 && x < Width - 42 && y >= 42 && y < Height - 42) {
                                Tile bg = Main.tile[x, y];
                                bool isGate = Math.Abs(x - centerX) <= 5 && y >= floorY - 16;
                                bg.WallType = isGate ? WallID.ObsidianBrickUnsafe : WallID.StoneSlab;
                            }
                        }

                        for (int dy = 0; dy < 3; dy++) {
                            PlaceActuatedBlock(x, lintelY - dy, (dy == 2 && x % 4 == 0) ? TileID.GrayBrick : TileID.StoneSlab, WallID.StoneSlab);
                        }
                    }

                    int[] colOffsets = { -35, -26, -17, -8, 7, 16, 25, 34 };
                    foreach (int off in colOffsets) {
                        int cx = centerX + off;
                        for (int y = lintelY + 1; y < floorY; y++) {
                            PlaceActuatedBlock(cx, y, TileID.StoneSlab, WallID.StoneSlab);
                            PlaceActuatedBlock(cx + 1, y, TileID.StoneSlab, WallID.StoneSlab);
                        }
                    }

                    WorldGen.PlaceTile(centerX - 11, floorY - 1, TileID.Torches, mute: true, forced: true, style: profile.TorchStyle);
                    WorldGen.PlaceTile(centerX + 11, floorY - 1, TileID.Torches, mute: true, forced: true, style: profile.TorchStyle);

                    // 4. 3 Clean Aerial Platform Tiers Aligned to Torch Loop
                    PlaceArenaPlatforms(centerX - arenaRadius + 12, centerX + arenaRadius - 12, floorY - 13, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - arenaRadius + 20, centerX + arenaRadius - 20, floorY - 26, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - 26, centerX + 26, floorY - 39, profile.PlatformStyle);

                    altarBaseY = floorY;
                    frameMinX = mountainLeftX;
                    frameMaxX = mountainRightX;
                    frameMinY = floorY - 52;
                    frameMaxY = baseBottomY + 10;
                }
                else if (profile.LayoutStyle == ActLayoutStyle.VolcanicFoundry)
                {
                    // =========================================================================
                    // ACT 6: CLAUSTROPHOBIC OBSIDIAN FOUNDRY CRUCIBLE (Lava Troughs + Floor Vents)
                    // =========================================================================
                    FillMonolithEnclosure(centerX, ceilY, floorY, arenaRadius, TileID.ObsidianBrick, wallTile);

                    for (int x = centerX - arenaRadius; x <= centerX + arenaRadius; x++) {
                        PlaceBlock(x, floorY + 1, TileID.StoneSlab, wallTile, 0);
                    }

                    foreach (int side in new[] { -1, 1 }) {
                        int tx1 = side == -1 ? centerX - arenaRadius + 10 : centerX + 12;
                        int tx2 = side == -1 ? centerX - 12 : centerX + arenaRadius - 10;
                        for (int x = tx1; x <= tx2; x++) {
                            for (int dy = 1; dy <= 5; dy++) {
                                Tile lt = Main.tile[x, floorY + dy];
                                lt.HasTile = false;
                                lt.WallType = wallTile;
                                lt.LiquidType = LiquidID.Lava;
                                lt.LiquidAmount = dy >= 2 ? (byte)255 : (byte)0;
                            }
                        }
                        PlaceArenaPlatforms(tx1, tx2, floorY + 1, profile.PlatformStyle);

                        int ventX = side == -1 ? centerX - 10 : centerX + 10;
                        PlaceBlock(ventX, floorY + 1, TileID.GoldBrick, wallTile, 0);
                        VolcanicFoundryHazardSystem.ActiveFloorVents.Add(new Point(ventX, floorY + 1));
                    }

                    PlaceArenaPlatforms(centerX - arenaRadius + 6, centerX + arenaRadius - 6, floorY - 10, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - arenaRadius + 14, centerX + arenaRadius - 14, floorY - 21, profile.PlatformStyle);
                    altarBaseY = floorY + 1;
                }
                else if (profile.LayoutStyle == ActLayoutStyle.GraniteCavernAntechambers)
                {
                    // =========================================================================
                    // ACT 7: COLOSSAL TECTONIC FAULTLINE CAVERN (Organic Granite + Floating Pillars)
                    // =========================================================================
                    FillMonolithEnclosure(centerX, ceilY, floorY, arenaRadius, TileID.Granite, wallTile);

                    for (int x = centerX - arenaRadius + 4; x <= centerX + arenaRadius - 4; x++) {
                        int stalactite = (int)Math.Max(0, Math.Sin(x * 0.35f) * 4f + Math.Cos(x * 0.13f) * 3f);
                        for (int dy = 0; dy < stalactite; dy++) {
                            PlaceBlock(x, ceilY + dy, TileID.Granite, wallTile, 0);
                        }
                    }

                    foreach (int px in new[] { centerX - 34, centerX + 34 }) {
                        for (int dx = -8; dx <= 8; dx++) {
                            for (int dy = -3; dy <= 3; dy++) {
                                if ((dx * dx) / 64f + (dy * dy) / 9f <= 1f)
                                    PlaceBlock(px + dx, floorY - 18 + dy, dy == -3 ? TileID.GoldBrick : TileID.Granite, wallTile, 0);
                            }
                        }
                    }

                    PlaceArenaPlatforms(centerX - arenaRadius + 8, centerX + arenaRadius - 8, floorY - 12, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - arenaRadius + 16, centerX + arenaRadius - 16, floorY - 26, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - 30, centerX + 30, floorY - 37, profile.PlatformStyle);
                    altarBaseY = floorY + 1;
                }
                else if (profile.LayoutStyle == ActLayoutStyle.AbyssColonyDescent)
                {
                    // =========================================================================
                    // ACT 8: THE ABYSS PRECIPICE (Overhanging Fungal Cliff + Floating Spore Ledges)
                    // =========================================================================
                    OpenArenaBounds = new Rectangle(centerX - arenaRadius + 2, ceilY + 2, (arenaRadius * 2) - 4, (arenaHeight * 2) + 22);

                    const int pad = 75;
                    for (int x = centerX - arenaRadius - pad; x <= centerX + arenaRadius + pad; x++) {
                        for (int y = ceilY - pad; y <= floorY + pad; y++) {
                            bool insideChasm = x >= centerX - arenaRadius && x <= centerX + arenaRadius && y >= ceilY && y <= floorY + 34;
                            Tile t = Main.tile[x, y];
                            t.WallType = WallID.MushroomUnsafe;
                            if (!insideChasm) {
                                t.HasTile = true;
                                t.TileType = ((x + y) % 11 == 0) ? TileID.Ebonstone : TileID.MushroomBlock;
                                t.IsHalfBlock = false;
                                t.Slope = SlopeType.Solid;
                                t.TileFrameX = (short)(18 * (1 + ((x + y) % 3)));
                                t.TileFrameY = 18;
                            }
                        }
                    }

                    for (int dy = 0; dy < 16; dy++) {
                        int overhangEnd = centerX + 14 - dy * 3;
                        for (int x = centerX - arenaRadius; x <= overhangEnd; x++) {
                            PlaceBlock(x, floorY + dy, (dy == 0 && x % 7 == 0) ? TileID.Ebonstone : TileID.MushroomBlock, WallID.MushroomUnsafe, 0);
                        }
                    }

                    int[] isleXs = { centerX + 34, centerX + 50, centerX - 34 };
                    int[] isleYs = { floorY - 12, floorY - 25, floorY - 22 };
                    for (int k = 0; k < isleXs.Length; k++) {
                        for (int dx = -10; dx <= 10; dx++) {
                            int depth = 3 - Math.Abs(dx) / 4;
                            for (int dy = 0; dy < depth; dy++) {
                                PlaceBlock(isleXs[k] + dx, isleYs[k] + dy, TileID.MushroomBlock, WallID.MushroomUnsafe, 0);
                            }
                        }
                        WorldGen.PlaceTile(isleXs[k], isleYs[k] - 1, TileID.Torches, mute: true, forced: true, style: 1);
                    }

                    PlaceArenaPlatforms(centerX - arenaRadius + 8, centerX + arenaRadius - 8, floorY - 13, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - 24, centerX + arenaRadius - 12, floorY - 26, profile.PlatformStyle);
                    altarBaseY = floorY;
                }
                else
                {
                    // Acts 1, 2, 3 Enclosed Arenas with 75-tile solid underground monolith border
                    FillMonolithEnclosure(centerX, ceilY, floorY, arenaRadius, floorTile, wallTile);

                    if (profile.LayoutStyle == ActLayoutStyle.MesoamericanCrypt)
                    {
                        for (int x = centerX - 18; x <= centerX + 18; x++) {
                            if (Math.Abs(x - centerX) % 2 == 0) {
                                PlaceBlock(x, floorY + 1, TileID.Ebonstone, wallTile, 0);
                                PlaceBlock(x, floorY + 2, TileID.Ebonstone, wallTile, 0);
                            }
                        }
                        for (int step = 0; step < 3; step++) {
                            int y = floorY - step;
                            for (int dx = 0; dx < 12 - step * 3; dx++) {
                                PlaceBlock(centerX - arenaRadius + dx, y, TileID.ObsidianBrick, wallTile, 0);
                                PlaceBlock(centerX + arenaRadius - dx, y, TileID.ObsidianBrick, wallTile, 0);
                            }
                        }
                    }
                    else if (profile.LayoutStyle == ActLayoutStyle.FloodedCenote)
                    {
                        for (int side = -1; side <= 1; side += 2) {
                            int px1 = side == -1 ? centerX - arenaRadius + 14 : centerX + 12;
                            int px2 = side == -1 ? centerX - 12 : centerX + arenaRadius - 14;
                            for (int x = px1; x <= px2; x++) {
                                for (int y = floorY + 1; y <= floorY + 8; y++) {
                                    Tile pt = Main.tile[x, y];
                                    pt.HasTile = false;
                                    pt.WallType = wallTile;
                                    pt.LiquidType = LiquidID.Water;
                                    pt.LiquidAmount = 255;
                                }
                            }
                            PlaceArenaPlatforms(px1, px2, floorY + 1, profile.PlatformStyle);
                        }
                    }

                    for (int p = 1; p <= 3; p++) {
                        int platformY = floorY - (p * 13);
                        PlaceArenaPlatforms(centerX - arenaRadius + 6, centerX + arenaRadius - 6, platformY, profile.PlatformStyle);
                    }
                    altarBaseY = floorY + 1;
                }

                // 3. Place the Apex Altar cleanly on altarBaseY
                for (int x = centerX - 4; x <= centerX + 4; x++) {
                    Tile t = Main.tile[x, altarBaseY];
                    t.HasTile = true;
                    t.IsActuated = false;
                    t.TileType = profile.LayoutStyle == ActLayoutStyle.AlpinePeakAscent ? TileID.StoneSlab : floorTile;
                    t.IsHalfBlock = false;
                    t.Slope = SlopeType.Solid;
                }
                for (int cx = centerX - 2; cx <= centerX + 2; cx++) {
                    for (int cy = altarBaseY - 4; cy <= altarBaseY - 1; cy++) {
                        Tile clr = Main.tile[cx, cy];
                        clr.HasTile = false;
                        clr.IsActuated = false;
                    }
                }
                WorldGen.PlaceObject(centerX, altarBaseY - 1, ModContent.TileType<Tiles.ApexAltarTile>(), mute: true);

                // 4. Biome-matched Torches
                int torchStyle = profile.LayoutStyle == ActLayoutStyle.MesoamericanCrypt ? 7 : profile.TorchStyle;
                int torchStep = profile.LayoutStyle == ActLayoutStyle.AbyssColonyDescent ? 28 : 14;
                int torchRows = profile.LayoutStyle == ActLayoutStyle.VolcanicFoundry ? 2 : (profile.LayoutStyle == ActLayoutStyle.AbyssColonyDescent ? 1 : 3);
                for (int x = centerX - arenaRadius + 12; x <= centerX + arenaRadius - 12; x += torchStep) {
                    for (int p = 1; p <= torchRows; p++) {
                        int platformY = floorY - (p * 13);
                        if (!Main.tile[x, platformY - 1].HasTile)
                            WorldGen.PlaceObject(x, platformY - 1, TileID.Torches, mute: true, style: torchStyle);
                    }
                }

                // Frame all placed tiles across bespoke arena extents
                int fx1 = Math.Max(42, frameMinX);
                int fx2 = Math.Min(Width - 43, frameMaxX);
                int fy1 = Math.Max(42, frameMinY);
                int fy2 = Math.Min(Height - 43, frameMaxY);
                for (int x = fx1; x <= fx2; x++) {
                    for (int y = fy1; y <= fy2; y++) {
                        if (Main.tile[x, y].HasTile) WorldGen.SquareTileFrame(x, y, true);
                    }
                }

                Main.spawnTileX = centerX;
                Main.spawnTileY = altarBaseY - 3;
            })
        };

        private static void BuildArenaDisintegratingSpire(int leftX, int baseY, int towerW, int towerH, int slopeDir, UnifiedRandom rng)
        {
            int rightX = leftX + towerW - 1;
            int riftBaseH = (int)(towerH * 0.54f);
            int driftX = slopeDir * 3;
            int driftY = 5;

            for (int x = leftX; x <= rightX; x++) {
                float u = (x - leftX) / (float)Math.Max(1, towerW - 1);
                int shear = (int)Math.Round((slopeDir > 0 ? u : (1f - u)) * 7f);
                int lowerH = Math.Max(14, riftBaseH - shear + rng.Next(-1, 2));
                int topY = baseY - lowerH;

                for (int y = topY; y < baseY; y++) {
                    if (x < 42 || x >= 800 - 42 || y < 42 || y >= 800 - 42) continue;
                    Tile bg = Main.tile[x, y];
                    bg.WallType = WallID.HallowUnsafe1;

                    bool isEdge = x == leftX || x == rightX;
                    if (isEdge || y == topY) {
                        PlaceActuatedBlock(x, y, y == topY ? TileID.GoldBrick : TileID.PearlstoneBrick, WallID.HallowUnsafe1);
                    } else if ((baseY - y) % 9 == 0) {
                        PlaceActuatedBlock(x, y, TileID.MarbleBlock, WallID.HallowUnsafe1);
                    }
                }
            }

            int upperH = Math.Max(14, towerH - riftBaseH);
            for (int x = leftX; x <= rightX; x++) {
                float u = (x - leftX) / (float)Math.Max(1, towerW - 1);
                int shear = (int)Math.Round((slopeDir > 0 ? u : (1f - u)) * 7f);
                int uBottomY = baseY - (riftBaseH - shear) - driftY;
                int uColH = Math.Max(6, upperH - (int)(u * 5f) + rng.Next(-2, 2));
                int uTopY = uBottomY - uColH;
                int wx = x + driftX;

                for (int y = uTopY; y <= uBottomY; y++) {
                    if (wx < 42 || wx >= 800 - 42 || y < 42 || y >= 800 - 42) continue;
                    Tile bg = Main.tile[wx, y];
                    bg.WallType = WallID.HallowUnsafe1;

                    bool isEdge = x == leftX || x == rightX;
                    if (isEdge || y == uTopY || y == uBottomY) {
                        if (rng.NextFloat() < 0.85f)
                            PlaceActuatedBlock(wx, y, y == uTopY ? TileID.GoldBrick : TileID.PearlstoneBrick, WallID.HallowUnsafe1);
                    }
                }
            }

            for (int i = 0; i < 7; i++) {
                int cx = rng.Next(leftX + driftX - 4, rightX + driftX + 4);
                int cy = rng.Next(baseY - towerH - driftY - 16, baseY - towerH - driftY - 2);
                int cw = rng.Next(2, 5);
                int ch = rng.Next(1, 3);
                for (int dx = 0; dx < cw; dx++) {
                    for (int dy = 0; dy < ch; dy++) {
                        if (rng.NextFloat() < 0.78f)
                            PlaceActuatedBlock(cx + dx, cy + dy, dy == 0 ? TileID.GoldBrick : TileID.PearlstoneBrick);
                    }
                }
            }
        }

        private static void FillMonolithEnclosure(int centerX, int ceilY, int floorY, int arenaRadius, ushort floorTile, ushort wallTile)
        {
            const int monolithPad = 75;
            int mx1 = Math.Max(42, centerX - arenaRadius - monolithPad);
            int mx2 = Math.Min(800 - 43, centerX + arenaRadius + monolithPad);
            int my1 = Math.Max(42, ceilY - monolithPad);
            int my2 = Math.Min(800 - 43, floorY + monolithPad);

            for (int x = mx1; x <= mx2; x++) {
                for (int y = my1; y <= my2; y++) {
                    bool inside = x >= centerX - arenaRadius && x <= centerX + arenaRadius && y >= ceilY && y <= floorY;
                    Tile t = Main.tile[x, y];
                    t.WallType = wallTile;
                    if (!inside) {
                        t.HasTile = true;
                        t.TileType = floorTile;
                        t.IsHalfBlock = false;
                        t.Slope = SlopeType.Solid;
                        t.TileFrameX = (short)(18 * (1 + ((x + y) % 3)));
                        t.TileFrameY = 18;
                    }
                }
            }
        }

        private static void PlaceBlock(int x, int y, ushort tileType, ushort wallType, byte paintColor)
        {
            if (x < 42 || x >= 800 - 42 || y < 42 || y >= 800 - 42) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.IsActuated = false;
            t.TileType = tileType;
            t.TileColor = paintColor;
            t.IsHalfBlock = false;
            t.Slope = SlopeType.Solid;
            if (wallType > 0) t.WallType = wallType;
        }

        private static void PlaceActuatedBlock(int x, int y, ushort tileType, ushort wallType = 0)
        {
            if (x < 42 || x >= 800 - 42 || y < 42 || y >= 800 - 42) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.IsActuated = true;
            t.TileType = tileType;
            t.IsHalfBlock = false;
            t.Slope = SlopeType.Solid;
            if (wallType > 0) t.WallType = wallType;
        }

        private static void PlaceArenaPlatforms(int leftX, int rightX, int y, int style)
        {
            for (int x = leftX; x <= rightX; x++) {
                if (x >= 42 && x < 800 - 42 && y >= 42 && y < 800 - 42) {
                    Tile clear = Main.tile[x, y];
                    clear.HasTile = false;
                    clear.IsActuated = false;
                    WorldGen.PlaceTile(x, y, TileID.Platforms, mute: true, forced: true, style: style);
                }
            }
        }

        public override void Update() {
            bool darkAbyss = BaseDungeonSubworld.ActiveProfile?.LayoutStyle == ActLayoutStyle.AbyssColonyDescent;
            Main.dayTime = !darkAbyss;
            Main.time = darkAbyss ? 16200.0 : 27000.0;
            Main.bloodMoon = false;
            Main.eclipse = false;
            Main.invasionType = 0;
        }

        public override void OnEnter() {
            if (BaseDungeonSubworld.ActiveProfile == null && EndgameRunManager.ActiveRun?.Profile != null) {
                BaseDungeonSubworld.ActiveProfile = EndgameRunManager.ActiveRun.Profile;
            }
            string domainName = BaseDungeonSubworld.ActiveProfile?.DisplayName ?? "Boss Domain";
            Main.NewText($"[c/ff5555:Entered Boss Domain: {domainName}]", 255, 255, 255);
        }

        public override void OnExit() {
            OpenArenaBounds = Rectangle.Empty;
            VolcanicFoundryHazardSystem.ClearVents();
            BaseDungeonSubworld.ActiveProfile = null;
            EndgameRunManager.ClearRun();
        }
    }
}