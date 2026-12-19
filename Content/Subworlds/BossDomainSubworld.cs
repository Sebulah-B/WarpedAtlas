using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using Terraria.GameContent.Generation;
using SubworldLibrary;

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

                int centerX = Width / 2;
                int arenaRadius = profile.LayoutStyle is ActLayoutStyle.CelestialArchipelago or ActLayoutStyle.GraniteCavernAntechambers ? 68 : 60;
                int arenaHeight = profile.LayoutStyle == ActLayoutStyle.VolcanicFoundry ? 32 : (profile.LayoutStyle is ActLayoutStyle.CelestialArchipelago or ActLayoutStyle.GraniteCavernAntechambers ? 44 : 40);
                int centerY = profile.LayoutStyle == ActLayoutStyle.AlpinePeakAscent ? 310 : Height / 2;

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
                        tile.WallType = 0;
                        tile.LiquidAmount = 0;
                        tile.TileColor = 0;
                    }
                }

                int floorY = centerY + arenaHeight;
                int ceilY = centerY - arenaHeight;
                int altarBaseY = floorY + 1;

                // 2. Act-Specific Bespoke Boss Arena Construction
                if (profile.LayoutStyle == ActLayoutStyle.CelestialArchipelago)
                {
                    // =========================================================================
                    // ACT 4: GREAT ZIGGURAT CHAMBER (Monumental Stepped Mesoamerican Pyramid Hall)
                    // =========================================================================
                    FillMonolithEnclosure(centerX, ceilY, floorY, arenaRadius, TileID.PearlstoneBrick, wallTile);

                    // Stepped inward-corbelled pyramid walls rising up both sides of the great chamber
                    int stepCount = 5;
                    int stepHeight = 8;
                    for (int s = 0; s < stepCount; s++) {
                        int yBot = floorY - s * stepHeight;
                        int yTop = Math.Max(ceilY, yBot - stepHeight + 1);
                        int indent = s * 4;
                        byte friezePaint = s % 2 == 0 ? PaintRed : PaintGreen;

                        for (int y = yTop; y <= yBot; y++) {
                            for (int dx = 0; dx < indent; dx++) {
                                int lx = centerX - arenaRadius + dx;
                                int rx = centerX + arenaRadius - dx;
                                ushort mat = (y == yTop) ? TileID.GoldBrick : TileID.MarbleBlock;
                                byte paint = (y == yTop + 1) ? friezePaint : (byte)0;
                                PlaceBlock(lx, y, mat, wallTile, paint);
                                PlaceBlock(rx, y, mat, wallTile, paint);
                            }
                        }
                    }

                    // Painted Red/Jade/Gold ceremonial floor trim & raised central sacrificial dais
                    for (int x = centerX - arenaRadius; x <= centerX + arenaRadius; x++) {
                        PlaceBlock(x, floorY + 1, (x % 6 == 0) ? TileID.GoldBrick : TileID.MarbleBlock, wallTile, 0);
                        PlaceBlock(x, floorY + 2, TileID.PearlstoneBrick, wallTile, PaintRed);
                        PlaceBlock(x, floorY + 3, TileID.PearlstoneBrick, wallTile, PaintGreen);
                    }

                    // 3 Broad Sanctuary Platform Tiers for dodging the Triad's Laser Grids
                    PlaceArenaPlatforms(centerX - arenaRadius + 10, centerX + arenaRadius - 10, floorY - 13, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - arenaRadius + 18, centerX + arenaRadius - 18, floorY - 26, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - 32, centerX + 32, floorY - 38, profile.PlatformStyle);
                    altarBaseY = floorY + 1;
                }
                else if (profile.LayoutStyle == ActLayoutStyle.AlpinePeakAscent)
                {
                    // =========================================================================
                    // ACT 5: OPEN-SKY MOUNTAIN PEAK CRATER (High Summit Basin Under Open Sky)
                    // =========================================================================
                    Main.worldSurface = 500.0;
                    Main.rockLayer = 550.0;
                    OpenArenaBounds = new Rectangle(centerX - arenaRadius - 8, ceilY - 14, (arenaRadius + 8) * 2, (arenaHeight * 2) + 28);

                    for (int x = centerX - arenaRadius - 8; x <= centerX + arenaRadius + 8; x++) {
                        float distNorm = Math.Abs(x - centerX) / (float)arenaRadius;
                        // Sunken crater basin in center curving steeply up into jagged peak rims at left/right edges
                        int rimLift = distNorm > 0.45f ? (int)Math.Round(Math.Pow((distNorm - 0.45f) / 0.55f, 1.6) * 24.0) : 0;
                        int ridgeNoise = (int)Math.Round(Math.Sin(x * 0.25f) * 1.5f);
                        int surfaceY = floorY - rimLift + ridgeNoise;

                        for (int dy = 0; dy < 24; dy++) {
                            int y = surfaceY + dy;
                            ushort mat = dy < 4 ? TileID.SnowBlock : (dy < 12 ? TileID.IceBlock : TileID.IceBrick);
                            PlaceBlock(x, y, mat, 0, 0);
                        }
                    }

                    // Flatten exact altar center pad
                    for (int x = centerX - 6; x <= centerX + 6; x++) {
                        for (int y = floorY - 5; y < floorY; y++) { Tile clr = Main.tile[x, y]; clr.HasTile = false; }
                        PlaceBlock(x, floorY, TileID.IceBrick, 0, 0);
                    }

                    PlaceArenaPlatforms(centerX - arenaRadius + 12, centerX + arenaRadius - 12, floorY - 14, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - arenaRadius + 20, centerX + arenaRadius - 20, floorY - 27, profile.PlatformStyle);
                    PlaceArenaPlatforms(centerX - 24, centerX + 24, floorY - 39, profile.PlatformStyle);
                    altarBaseY = floorY;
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

                    // 2 Recessed Lava Troughs flanking the central Obsidian forge island + 4 active Geyser Vents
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

                    // Low-clearance Foundry Catwalks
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

                    // Jagged granite stalactites along ceiling & 2 floating granite rock monolith shelves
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
                    // Thick fungal cavern wall & ceiling enclosing the dark chasm, with a bottomless drop on the right!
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

                    // Overhanging Fungal Cliff Promontory extending from the left wall to past the center altar
                    for (int dy = 0; dy < 16; dy++) {
                        int overhangEnd = centerX + 14 - dy * 3;
                        for (int x = centerX - arenaRadius; x <= overhangEnd; x++) {
                            PlaceBlock(x, floorY + dy, (dy == 0 && x % 7 == 0) ? TileID.Ebonstone : TileID.MushroomBlock, WallID.MushroomUnsafe, 0);
                        }
                    }

                    // 3 Floating Bioluminescent Spore Islands suspended out over the pitch-black abyssal drop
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

                    // Narrow fungal spore-bridges extending across the precipice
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
                    t.TileType = floorTile;
                    t.IsHalfBlock = false;
                    t.Slope = SlopeType.Solid;
                }
                WorldGen.PlaceObject(centerX, altarBaseY - 1, ModContent.TileType<Tiles.ApexAltarTile>(), mute: true);

                // 4. Biome-matched Torches (kept sparse in Act 8 Abyss Precipice to preserve pitch-dark atmosphere!)
                int torchStyle = profile.LayoutStyle == ActLayoutStyle.MesoamericanCrypt ? 7 : profile.TorchStyle;
                int torchStep = profile.LayoutStyle == ActLayoutStyle.AbyssColonyDescent ? 28 : 14;
                int torchRows = profile.LayoutStyle == ActLayoutStyle.VolcanicFoundry ? 2 : (profile.LayoutStyle == ActLayoutStyle.AbyssColonyDescent ? 1 : 3);
                for (int x = centerX - arenaRadius + 12; x <= centerX + arenaRadius - 12; x += torchStep) {
                    for (int p = 1; p <= torchRows; p++) {
                        int platformY = floorY - (p * 13);
                        WorldGen.PlaceObject(x, platformY - 1, TileID.Torches, mute: true, style: torchStyle);
                    }
                }

                // Frame perimeter & interior placed tiles
                for (int x = centerX - arenaRadius - 6; x <= centerX + arenaRadius + 6; x++) {
                    for (int y = ceilY - 6; y <= floorY + 26; y++) {
                        if (Main.tile[x, y].HasTile) WorldGen.SquareTileFrame(x, y, true);
                    }
                }

                Main.spawnTileX = centerX;
                Main.spawnTileY = altarBaseY - 3;
            })
        };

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
            t.TileType = tileType;
            t.TileColor = paintColor;
            t.IsHalfBlock = false;
            t.Slope = SlopeType.Solid;
            if (wallType > 0) t.WallType = wallType;
        }

        private static void PlaceArenaPlatforms(int leftX, int rightX, int y, int style)
        {
            for (int x = leftX; x <= rightX; x++) {
                if (x >= 42 && x < 800 - 42 && y >= 42 && y < 800 - 42) {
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
            Main.NewText($"[c/ff5555:Entered Boss Domain: {BaseDungeonSubworld.ActiveProfile.DisplayName}]", 255, 255, 255);
        }

        public override void OnExit() {
            OpenArenaBounds = Rectangle.Empty;
            VolcanicFoundryHazardSystem.ClearVents();
        }
    }
}
