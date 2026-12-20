using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using WarpedAtlas.Content.Endgame;
using WarpedAtlas.Content.Systems.Loot;

namespace WarpedAtlas.Content.Subworlds
{
    public static class ActLayoutGenerators
    {
        // Standard Terraria Paint IDs (pure byte constants for safe frieze tinting)
        private const byte PaintRed = 13;    // Deep Red terracotta frieze
        private const byte PaintGreen = 16;  // Deep Green jade frieze

        public static bool HandlesDirectly(ActLayoutStyle style) => true;

        public static MapGridGraph Generate(
            ActLayoutStyle style,
            MapProfile profile,
            MapRunContext run,
            int worldWidth,
            int worldHeight,
            UnifiedRandom rng)
        {
            VolcanicFoundryHazardSystem.ClearVents();
            return style switch
            {
                ActLayoutStyle.MesoamericanCrypt => BuildMesoamericanCrypt(profile, run, worldWidth, worldHeight, rng),
                ActLayoutStyle.JungleTemple => BuildJungleTemple(profile, run, worldWidth, worldHeight, rng),
                ActLayoutStyle.FloodedCenote => BuildFloodedCenote(profile, run, worldWidth, worldHeight, rng),
                ActLayoutStyle.CelestialArchipelago => BuildCelestialArchipelago(profile, run, worldWidth, worldHeight, rng),
                ActLayoutStyle.AlpinePeakAscent => BuildAlpinePeakAscent(profile, run, worldWidth, worldHeight, rng),
                ActLayoutStyle.VolcanicFoundry => BuildVolcanicFoundry(profile, run, worldWidth, worldHeight, rng),
                ActLayoutStyle.GraniteCavernAntechambers => BuildGraniteCavernAntechambers(profile, run, worldWidth, worldHeight, rng),
                ActLayoutStyle.AbyssColonyDescent => BuildAbyssColonyDescent(profile, run, worldWidth, worldHeight, rng),
                _ => null
            };
        }

        #region Act 1: Mesoamerican Crypts (Stepped Switchback Descent + Underground Monolith + Corruption)

        private static MapGridGraph BuildMesoamericanCrypt(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            int zone = Math.Clamp(run.ZoneIndex, 1, 3);
            int originX = zone == 1 ? 260 : 1200;
            int originY = zone == 1 ? 360 : 150;

            // Zone 1 = winding catacombs (Horizontal-biased zigzag); Zones 2-3 = descending switchback tomb
            GenerationAxis axisOverride = zone == 1 ? GenerationAxis.Horizontal : GenerationAxis.Vertical;
            MapGridGraph graph = MapGridGraph.BuildGraph(originX, originY, axisOverride);

            // Vary individual crypt room dimensions so no two consecutive rooms look like copy-pasted boxes
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                RoomNode node = graph.Nodes[i];
                if (node.Type == RoomType.Entrance || node.Type == RoomType.BossArena)
                    continue;

                Point c = node.CenterTile;
                int shapeRoll = rng.Next(3);
                int rw, rh;
                if (shapeRoll == 0) { rw = rng.Next(48, 58); rh = rng.Next(20, 24); node.StyleTag = "WideHall"; }
                else if (shapeRoll == 1) { rw = rng.Next(28, 36); rh = rng.Next(28, 34); node.StyleTag = "TallOssuary"; }
                else { rw = rng.Next(38, 46); rh = rng.Next(24, 28); node.StyleTag = "SteppedCrypt"; }

                Rectangle resized = new Rectangle(
                    Math.Clamp(c.X - rw / 2, 140, width - 160 - rw),
                    Math.Clamp(c.Y - rh / 2, 120, height - 160 - rh),
                    rw,
                    rh
                );
                if (!MapGridGraph.WouldOverlapAny(resized, graph.Nodes, ignore: node, minMargin: 14))
                {
                    node.TileBounds = resized;
                }
            }

            // Always fill solid underground monolith exterior so zero vanilla dirt background shows through!
            CarveBlueprintRoomsAndCorridors(graph, profile, run, width, height, forceSolidUnderground: true);

            int torchStyle = zone >= 3 ? 7 : profile.TorchStyle;
            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle b = node.TileBounds;

                // Corbelled Mesoamerican ceiling corners (stepped arch silhouette breaking up boxy rectangles)
                CarveCorbelledCeilingCorners(b, profile.TileId, width, height);

                // Gold lintel inlays & Obsidian pilaster trim
                for (int x = b.Left - 1; x <= b.Right; x++)
                {
                    if ((x - b.Left) % 4 == 0)
                        SetSolidTileIfPresent(x, b.Top - 1, TileID.GoldBrick, width, height);
                }

                for (int y = b.Top; y < b.Bottom; y++)
                {
                    if (y % 4 == 0)
                    {
                        SetSolidTileIfPresent(b.Left - 1, y, TileID.ObsidianBrick, width, height);
                        SetSolidTileIfPresent(b.Right, y, TileID.ObsidianBrick, width, height);
                    }
                }

                // Architectural interior platforms tailored to the room's shape
                if (node.Type != RoomType.BossArena)
                {
                    if (node.StyleTag == "TallOssuary")
                    {
                        PlacePlatformSpan(b.Left + 3, b.Right - 4, b.Bottom - 8, profile.PlatformStyle, width, height);
                        PlacePlatformSpan(b.Left + 6, b.Right - 7, b.Bottom - 16, profile.PlatformStyle, width, height);
                        if (b.Height >= 28)
                            PlacePlatformSpan(b.Left + 4, b.Right - 5, b.Bottom - 23, profile.PlatformStyle, width, height);
                    }
                    else if (node.StyleTag == "WideHall")
                    {
                        PlacePlatformSpan(b.Left + 4, b.Center.X - 4, b.Bottom - 7, profile.PlatformStyle, width, height);
                        PlacePlatformSpan(b.Center.X + 4, b.Right - 5, b.Bottom - 7, profile.PlatformStyle, width, height);
                        PlacePlatformSpan(b.Center.X - 8, b.Center.X + 8, b.Bottom - 13, profile.PlatformStyle, width, height);
                    }
                    else
                    {
                        PlacePlatformSpan(b.Left + 3, b.Left + 11, b.Bottom - 6, profile.PlatformStyle, width, height);
                        PlacePlatformSpan(b.Right - 12, b.Right - 4, b.Bottom - 6, profile.PlatformStyle, width, height);
                        if (b.Height >= 22)
                            PlacePlatformSpan(b.Center.X - 9, b.Center.X + 9, b.Bottom - 12, profile.PlatformStyle, width, height);
                    }
                }

                // Sconce lighting
                for (int x = b.Left + 5; x < b.Right - 4; x += 10)
                {
                    PlaceTorchSafe(x, b.Bottom - 4, torchStyle, width, height);
                }

                // Zone 3 (Oldest Crypts): First signs of Corruption seeping through the ancient stonework
                if (zone >= 3)
                {
                    int patches = rng.Next(5, 9);
                    for (int p = 0; p < patches; p++)
                    {
                        int px = rng.Next(b.Left - 2, b.Right + 2);
                        int py = rng.NextBool() ? rng.Next(b.Bottom, b.Bottom + 4) : rng.Next(b.Top - 4, b.Top);
                        int radius = rng.Next(2, 5);
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            for (int dy = -radius; dy <= radius; dy++)
                            {
                                if (dx * dx + dy * dy <= radius * radius && rng.NextFloat() < 0.72f)
                                {
                                    SetSolidTileIfPresent(px + dx, py + dy, TileID.Ebonstone, width, height);
                                }
                            }
                        }
                    }
                }

                if (node.Type == RoomType.Vault)
                {
                    PlaceVaultChestOnPlinth(b, profile.TileId, profile, rng);
                }
                else if (node.Type != RoomType.Entrance && node.Type != RoomType.BossArena)
                {
                    bool isTrapVault = node.Encounter == "DeadEndTrapVault";
                    EndgameTrapAndEncounterInjector.InjectTrapsInRoom(b, run.TrapDensity, run.MapTier, rng, isTrapVault);
                }
            }

            ReframeGraphBounds(graph, width, height);
            return graph;
        }

        #endregion

        #region Act 2: Monumental Jungle Temple (Varied Room Shapes + Grand Courtyards + Underground Monolith)

        private static MapGridGraph BuildJungleTemple(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            int originX = 320;
            int originY = height / 2;
            MapGridGraph graph = MapGridGraph.BuildGraph(originX, originY, GenerationAxis.Free);

            List<RoomNode> grandCandidates = graph.Nodes.FindAll(n => !n.IsDeadEnd && n.Type == RoomType.Standard);
            int grandCount = Math.Min(2, grandCandidates.Count);

            foreach (RoomNode n in graph.Nodes)
            {
                if (n.Encounter == "Escalation") n.Encounter = "None";
            }

            // Promote 1-2 spine rooms into Grand Courtyard Arenas
            for (int i = 0; i < grandCount; i++)
            {
                RoomNode courtyard = grandCandidates[(i * grandCandidates.Count) / Math.Max(1, grandCount)];
                int newW = rng.Next(62, 70);
                int newH = rng.Next(30, 35);
                Point c = courtyard.CenterTile;
                Rectangle gcRect = new Rectangle(
                    Math.Clamp(c.X - newW / 2, 150, width - 160 - newW),
                    Math.Clamp(c.Y - newH / 2, 130, height - 160 - newH),
                    newW,
                    newH
                );
                if (!MapGridGraph.WouldOverlapAny(gcRect, graph.Nodes, ignore: courtyard, minMargin: 14))
                {
                    courtyard.TileBounds = gcRect;
                    courtyard.StyleTag = "GrandCourtyard";
                }
                if (i == 0) courtyard.Encounter = "Escalation";
            }

            // Break up shapes of remaining standard chambers (Tall Shrine Shafts vs Stepped Terraces)
            foreach (RoomNode node in graph.Nodes)
            {
                if (node.StyleTag != "Default" || node.Type == RoomType.Entrance || node.Type == RoomType.BossArena)
                    continue;

                Point c = node.CenterTile;
                if (rng.NextBool())
                {
                    int rw = rng.Next(30, 38);
                    int rh = rng.Next(28, 34);
                    Rectangle cand = new Rectangle(Math.Clamp(c.X - rw / 2, 150, width - 160 - rw), Math.Clamp(c.Y - rh / 2, 130, height - 160 - rh), rw, rh);
                    if (!MapGridGraph.WouldOverlapAny(cand, graph.Nodes, ignore: node, minMargin: 14))
                    {
                        node.TileBounds = cand;
                        node.StyleTag = "ShrineTower";
                    }
                }
                else
                {
                    int rw = rng.Next(46, 56);
                    int rh = rng.Next(20, 25);
                    Rectangle cand = new Rectangle(Math.Clamp(c.X - rw / 2, 150, width - 160 - rw), Math.Clamp(c.Y - rh / 2, 130, height - 160 - rh), rw, rh);
                    if (!MapGridGraph.WouldOverlapAny(cand, graph.Nodes, ignore: node, minMargin: 14))
                    {
                        node.TileBounds = cand;
                        node.StyleTag = "TerracedGallery";
                    }
                }
            }

            // ALWAYS fill solid Lihzahrd monolith exterior so Act 2 feels truly underground!
            CarveBlueprintRoomsAndCorridors(graph, profile, run, width, height, forceSolidUnderground: true);

            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle b = node.TileBounds;
                CarveCorbelledCeilingCorners(b, profile.TileId, width, height);

                if (node.StyleTag == "GrandCourtyard")
                {
                    PlacePlatformSpan(b.Left + 6, b.Right - 7, b.Bottom - 8, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Left + 14, b.Right - 15, b.Bottom - 16, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Center.X - 12, b.Center.X + 12, b.Bottom - 23, profile.PlatformStyle, width, height);

                    for (int x = b.Left; x < b.Right; x += 6)
                    {
                        SetSolidTileIfPresent(x, b.Top - 1, TileID.GoldBrick, width, height);
                        PlaceTorchSafe(x + 2, b.Bottom - 5, profile.TorchStyle, width, height);
                        PlaceTorchSafe(x + 2, b.Top + 4, profile.TorchStyle, width, height);
                    }
                }
                else if (node.StyleTag == "ShrineTower")
                {
                    PlacePlatformSpan(b.Left + 3, b.Right - 4, b.Bottom - 8, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Left + 6, b.Right - 7, b.Bottom - 16, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Left + 4, b.Right - 5, b.Bottom - 23, profile.PlatformStyle, width, height);
                    for (int x = b.Left + 5; x < b.Right - 4; x += 10)
                        PlaceTorchSafe(x, b.Bottom - 4, profile.TorchStyle, width, height);
                }
                else
                {
                    // Stepped stone side terraces (only if no vertical shaft cuts through the floor edge)
                    if (node.StyleTag == "TerracedGallery" && b.Width >= 44)
                    {
                        PlacePlatformSpan(b.Left + 4, b.Right - 5, b.Bottom - 7, profile.PlatformStyle, width, height);
                        PlacePlatformSpan(b.Center.X - 10, b.Center.X + 10, b.Bottom - 13, profile.PlatformStyle, width, height);
                    }
                    else
                    {
                        MapTraversability.BuildProceduralInterior(b, node.Type, profile.TileId, profile.WallId);
                    }

                    for (int x = b.Left + 6; x < b.Right - 5; x += 12)
                        PlaceTorchSafe(x, b.Bottom - 4, profile.TorchStyle, width, height);
                }

                if (node.Type == RoomType.Vault)
                {
                    PlaceVaultChestOnPlinth(b, profile.TileId, profile, rng);
                }
                else if (node.Type != RoomType.Entrance && node.Type != RoomType.BossArena)
                {
                    bool isTrapVault = node.Encounter == "DeadEndTrapVault";
                    float trapDensity = node.StyleTag == "GrandCourtyard" ? run.TrapDensity * 0.6f : run.TrapDensity * 1.25f;
                    EndgameTrapAndEncounterInjector.InjectTrapsInRoom(b, trapDensity, run.MapTier, rng, isTrapVault);
                }
            }

            ReframeGraphBounds(graph, width, height);
            return graph;
        }

        #endregion

        #region Act 3: Flooded Subterranean Cenotes (Deep Water Basins + Solid Sandstone Monolith)

        private static MapGridGraph BuildFloodedCenote(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            MapGridGraph graph = new MapGridGraph();
            int roomCount = Math.Clamp(rng.Next(6, 9), 6, 8);
            int cursorX = 220;
            int cursorY = height / 2;

            int vaultIdx = rng.Next(1, roomCount - 1);
            int escalationIdx = (vaultIdx == 2) ? 3 : 2;
            RoomNode prev = null;

            for (int i = 0; i < roomCount; i++)
            {
                bool isFirst = i == 0;
                bool isLast = i == roomCount - 1;

                int rw = isFirst ? 40 : (isLast ? 56 : rng.Next(58, 74));
                int rh = isFirst ? 24 : (isLast ? 34 : rng.Next(36, 43));

                if (!isFirst)
                {
                    cursorY = Math.Clamp(cursorY + rng.Next(-16, 20), 180, height - 230 - rh);
                }

                var node = new RoomNode
                {
                    GridCoords = new Point(i, 0),
                    TileBounds = new Rectangle(cursorX, cursorY, rw, rh),
                    Type = isFirst ? RoomType.Entrance : (isLast ? RoomType.BossArena : (i == vaultIdx ? RoomType.Vault : RoomType.Standard)),
                    StyleTag = isFirst || isLast ? "CenoteDry" : "CenoteBasin",
                    Encounter = (!isFirst && !isLast && i == escalationIdx && i != vaultIdx) ? "Escalation" : "None"
                };

                if (isFirst) graph.EntranceNode = node;
                if (isLast) graph.BossNode = node;

                if (prev != null)
                {
                    prev.ConnectedNodes.Add(node);
                    node.ConnectedNodes.Add(prev);
                }

                graph.Nodes.Add(node);
                prev = node;
                cursorX += rw + rng.Next(16, 24);
            }

            MapCell[,] blueprint = new MapCell[width, height];
            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle shell = node.TileBounds;
                shell.Inflate(5, 5);
                MapTraversability.FillBounds(shell, MapCell.Shell, blueprint);
            }

            for (int i = 0; i < graph.Nodes.Count - 1; i++)
            {
                RoomNode a = graph.Nodes[i];
                RoomNode b = graph.Nodes[i + 1];
                Point start = new Point(a.TileBounds.Right - 1, a.TileBounds.Top + 10);
                Point end = new Point(b.TileBounds.Left, b.TileBounds.Top + 10);
                MapTraversability.MapCorridor(start, end, blueprint, isShell: true);
            }

            foreach (RoomNode node in graph.Nodes)
            {
                MapTraversability.FillBounds(node.TileBounds, MapCell.Hollow, blueprint);
            }

            for (int i = 0; i < graph.Nodes.Count - 1; i++)
            {
                RoomNode a = graph.Nodes[i];
                RoomNode b = graph.Nodes[i + 1];
                Point start = new Point(a.TileBounds.Right - 1, a.TileBounds.Top + 10);
                Point end = new Point(b.TileBounds.Left, b.TileBounds.Top + 10);
                MapTraversability.MapCorridor(start, end, blueprint, isShell: false);
            }

            // Fill solid subterranean Sandstone monolith around the Cenote chain (no exposed dirt background!)
            Rectangle fillBounds = ComputePaddedFillBounds(graph, width, height, pad: 110);
            WriteBlueprintToWorld(blueprint, profile.TileId, profile.WallId, width, height, solidExterior: true, fillBounds: fillBounds);

            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle b = node.TileBounds;
                CarveCorbelledCeilingCorners(b, profile.TileId, width, height);

                if (node.StyleTag == "CenoteBasin")
                {
                    int waterDepth = Math.Clamp(b.Height / 2 - 4, 12, 16);
                    int waterTopY = b.Bottom - waterDepth;
                    node.WaterSurfaceY = waterTopY;

                    for (int x = b.Left; x < b.Right; x++)
                    {
                        for (int y = waterTopY; y < b.Bottom; y++)
                        {
                            Tile wt = Main.tile[x, y];
                            wt.HasTile = false;
                            wt.LiquidType = LiquidID.Water;
                            wt.LiquidAmount = 255;
                        }
                    }

                    int deckY = waterTopY - 2;
                    for (int lx = b.Left; lx < b.Left + 8; lx++)
                        PlaceSolidBlock(lx, deckY, TileID.MarbleBlock, width, height);
                    for (int rx = b.Right - 8; rx < b.Right; rx++)
                        PlaceSolidBlock(rx, deckY, TileID.MarbleBlock, width, height);

                    PlacePlatformSpan(b.Left + 8, b.Right - 9, deckY, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Left + 14, b.Right - 15, deckY - 8, profile.PlatformStyle, width, height);

                    PlaceRopeColumn(b.Left + 9, deckY, b.Bottom - 1, width, height);
                    PlaceRopeColumn(b.Right - 10, deckY, b.Bottom - 1, width, height);

                    for (int x = b.Left + 5; x < b.Right - 4; x += 10)
                    {
                        SetSolidTileIfPresent(x, b.Top - 1, TileID.MarbleBlock, width, height);
                        PlaceTorchSafe(x, deckY - 3, profile.TorchStyle, width, height);
                        PlaceTorchSafe(x, b.Top + 4, profile.TorchStyle, width, height);
                    }

                    if (node.Type == RoomType.Vault)
                    {
                        int daisX = b.Center.X;
                        int daisFloorY = b.Bottom - 2;
                        for (int px = daisX - 3; px <= daisX + 3; px++)
                        {
                            PlaceSolidBlock(px, daisFloorY, TileID.GoldBrick, width, height);
                            PlaceSolidBlock(px, daisFloorY + 1, TileID.SandstoneBrick, width, height);
                        }
                        PlaceVaultChestAt(daisX, daisFloorY - 2, profile, rng);
                        PlaceRopeColumn(daisX - 4, deckY, daisFloorY, width, height);
                    }
                }
                else
                {
                    PlacePlatformSpan(b.Left + 6, b.Right - 7, b.Bottom - 8, profile.PlatformStyle, width, height);
                    for (int x = b.Left + 5; x < b.Right - 4; x += 10)
                        PlaceTorchSafe(x, b.Bottom - 4, profile.TorchStyle, width, height);
                }
            }

            ReframeGraphBounds(graph, width, height);
            return graph;
        }

        #endregion

        #region Act 4: Quetzal's Domain (Farum Azula — Accessible Disintegrating Spires & Grounded Bounds)

        private static MapGridGraph BuildCelestialArchipelago(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            MapGridGraph graph = new MapGridGraph();
            int zone = Math.Clamp(run.ZoneIndex, 1, 3);
            int structureCount = 6;

            int cursorX = 220;
            int baseLineY = 490;
            int vaultIdx = rng.Next(2, structureCount - 1);
            int escalationIdx = vaultIdx == 2 ? 3 : 2;
            RoomNode prev = null;

            for (int i = 0; i < structureCount; i++)
            {
                bool isFirst = i == 0;
                bool isLast = i == structureCount - 1;

                string styleTag;
                int rw;
                if (isFirst)
                {
                    styleTag = "EntryPlaza";
                    rw = 44;
                }
                else if (isLast)
                {
                    styleTag = "EpicenterSanctum";
                    rw = 64;
                }
                else
                {
                    int roll = (i + zone) % 3;
                    if (roll == 0 || i == vaultIdx)
                    {
                        styleTag = "BrokenCitadel";
                        rw = rng.Next(56, 66);
                    }
                    else if (roll == 1)
                    {
                        styleTag = "ShatteredSpire";
                        rw = rng.Next(46, 54);
                    }
                    else
                    {
                        styleTag = "RuinedColonnade";
                        rw = rng.Next(52, 60);
                    }
                }

                if (!isFirst)
                {
                    baseLineY = Math.Clamp(baseLineY + rng.Next(-16, 15), 390, 560);
                }

                // Keep TileBounds strictly scoped to the playable ground envelope (rh = 20)
                // so Escalation Anchors & mob spawns always land on the main island floor!
                int playableH = isLast ? 24 : 20;
                Rectangle bounds = new Rectangle(cursorX, baseLineY - playableH, rw, playableH);
                var node = new RoomNode
                {
                    GridCoords = new Point(i, 0),
                    TileBounds = bounds,
                    Type = isFirst ? RoomType.Entrance : (isLast ? RoomType.BossArena : (i == vaultIdx ? RoomType.Vault : RoomType.Standard)),
                    StyleTag = styleTag,
                    Encounter = (!isFirst && !isLast && i == escalationIdx && i != vaultIdx) ? "Escalation" : "None"
                };

                if (isFirst) graph.EntranceNode = node;
                if (isLast) graph.BossNode = node;

                if (prev != null)
                {
                    prev.ConnectedNodes.Add(node);
                    node.ConnectedNodes.Add(prev);
                }

                graph.Nodes.Add(node);
                prev = node;
                cursorX += rw + rng.Next(22, 30);
            }

            int frameMinX = width, frameMaxX = 0, frameMinY = height, frameMaxY = 0;

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                RoomNode node = graph.Nodes[i];
                Rectangle b = node.TileBounds;
                int floorY = b.Bottom;

                frameMinX = Math.Min(frameMinX, b.Left - 14);
                frameMaxX = Math.Max(frameMaxX, b.Right + 32);
                frameMinY = Math.Min(frameMinY, floorY - 95);
                frameMaxY = Math.Max(frameMaxY, floorY + 46);

                float progressT = i / (float)Math.Max(1, graph.Nodes.Count - 1);
                float epicenterT = Math.Clamp(((zone - 1) * 0.34f) + (progressT * 0.48f), 0f, 1f);

                ushort primaryBrick = epicenterT < 0.35f ? TileID.StoneSlab : (epicenterT < 0.70f ? TileID.MarbleBlock : TileID.PearlstoneBrick);
                ushort secondaryBrick = epicenterT < 0.45f ? TileID.GrayBrick : TileID.PearlstoneBrick;
                ushort accentBrick = epicenterT > 0.55f ? TileID.GoldBrick : TileID.MarbleBlock;
                ushort ruinWall = epicenterT < 0.40f ? WallID.StoneSlab : (epicenterT < 0.75f ? WallID.MarbleUnsafe : WallID.HallowUnsafe1);
                int torchStyle = epicenterT > 0.60f ? profile.TorchStyle : 0;

                // 1. Deep Crumbling Island Underside + Falling Masonry Chunks
                for (int x = b.Left; x < b.Right; x++)
                {
                    float u = (x - b.Left) / (float)Math.Max(1, b.Width - 1);
                    float edgeFactor = MathF.Sin(u * MathHelper.Pi);
                    int jag = (int)Math.Round(MathF.Sin(x * 0.42f) * 4f + MathF.Cos(x * 0.17f) * 3.5f);
                    int depth = Math.Max(5, (int)(edgeFactor * 22f) + jag);

                    for (int dy = 0; dy < depth; dy++)
                    {
                        ushort mat = dy == 0 ? primaryBrick : (dy < 4 ? secondaryBrick : TileID.GrayBrick);
                        PlaceSolidBlock(x, floorY + dy, mat, width, height);
                    }
                }

                // Actuated drifting rubble beneath the island (purely atmospheric, never catches spawns)
                int underChunks = rng.Next(5, 9);
                for (int c = 0; c < underChunks; c++)
                {
                    int cx = rng.Next(b.Left + 3, b.Right - 6);
                    int cy = floorY + rng.Next(18, 38);
                    int cw = rng.Next(2, 6);
                    int ch = rng.Next(2, 5);
                    for (int dx = 0; dx < cw; dx++)
                    {
                        for (int dy = 0; dy < ch; dy++)
                        {
                            if (rng.NextFloat() < 0.8f)
                                PlaceActuatedBlock(cx + dx, cy + dy, dy == 0 ? primaryBrick : secondaryBrick, width, height);
                        }
                    }
                }

                // 2. Sculpt Towering, Climbable Disintegrating Ruins
                if (node.StyleTag == "EntryPlaza")
                {
                    BuildDisintegratingTower(b.Left + 3, floorY, 12, 34, primaryBrick, secondaryBrick, accentBrick, ruinWall, profile.PlatformStyle, width, height, rng, allowGroundPass: true);
                    BuildBrokenPillar(b.Right - 8, floorY, 20, primaryBrick, accentBrick, ruinWall, width, height);
                    PlacePlatformSpan(b.Left + 8, b.Right - 9, floorY - 8, profile.PlatformStyle, width, height);
                    for (int x = b.Left + 6; x < b.Right - 6; x += 10)
                        PlaceTorchSafe(x, floorY - 3, torchStyle, width, height);
                }
                else if (node.StyleTag == "ShatteredSpire")
                {
                    // Massive 50-58 tile watchtower with climbable internal breach up into the sheared crown
                    int towerW = Math.Min(28, b.Width - 14);
                    int towerLeft = b.Center.X - towerW / 2;
                    int towerH = rng.Next(50, 58);
                    BuildDisintegratingTower(towerLeft, floorY, towerW, towerH, primaryBrick, secondaryBrick, accentBrick, ruinWall, profile.PlatformStyle, width, height, rng, allowGroundPass: true);

                    BuildBrokenPillar(b.Left + 3, floorY, rng.Next(16, 24), primaryBrick, accentBrick, ruinWall, width, height);
                    BuildBrokenPillar(b.Right - 5, floorY, rng.Next(16, 24), primaryBrick, accentBrick, ruinWall, width, height);

                    PlaceTorchSafe(b.Center.X - 5, floorY - 4, torchStyle, width, height);
                    PlaceTorchSafe(b.Center.X + 5, floorY - 4, torchStyle, width, height);
                    PlaceTorchSafe(b.Center.X, floorY - 12, torchStyle, width, height);
                }
                else if (node.StyleTag == "BrokenCitadel")
                {
                    // Vaulted nave + soaring climbable bell-tower rising 32-40 tiles above one wing
                    int hallH = 18;
                    int roofY = floorY - hallH;
                    int breachStart = b.Center.X - rng.Next(5, 8);
                    int breachEnd = b.Center.X + rng.Next(5, 8);

                    for (int x = b.Left + 4; x < b.Right - 4; x++)
                    {
                        bool inBreach = x >= breachStart && x <= breachEnd;
                        int wallTop = inBreach ? roofY + rng.Next(3, 8) : roofY;
                        for (int y = wallTop; y < floorY; y++)
                        {
                            if (InSafeBounds(x, y, width, height))
                            {
                                Tile bg = Main.tile[x, y];
                                bg.WallType = ruinWall;
                            }
                        }
                        if (!inBreach)
                        {
                            PlaceSolidBlock(x, roofY, primaryBrick, width, height);
                            if (x % 4 == 0) PlaceSolidBlock(x, roofY - 1, accentBrick, width, height);
                        }
                    }

                    for (int y = roofY; y < floorY; y++)
                    {
                        if (y >= floorY - 7)
                        {
                            PlaceActuatedBlock(b.Left + 4, y, primaryBrick, width, height);
                            PlaceActuatedBlock(b.Right - 5, y, primaryBrick, width, height);
                        }
                        else
                        {
                            PlaceSolidBlock(b.Left + 4, y, primaryBrick, width, height);
                            PlaceSolidBlock(b.Right - 5, y, primaryBrick, width, height);
                        }
                    }

                    int towerLeft = (i % 2 == 0) ? (b.Left + 6) : (b.Right - 22);
                    // Carve a climbable shaft up from the nave into the bell-tower base
                    for (int tx = towerLeft + 4; tx <= towerLeft + 10; tx++)
                    {
                        if (InSafeBounds(tx, roofY, width, height))
                        {
                            Tile r1 = Main.tile[tx, roofY]; r1.HasTile = false;
                            Tile r2 = Main.tile[tx, roofY - 1]; r2.HasTile = false;
                        }
                    }
                    PlacePlatformSpan(towerLeft + 4, towerLeft + 10, roofY, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(towerLeft + 4, towerLeft + 10, roofY + 6, profile.PlatformStyle, width, height);

                    BuildDisintegratingTower(towerLeft, roofY, 16, rng.Next(32, 40), primaryBrick, secondaryBrick, accentBrick, ruinWall, profile.PlatformStyle, width, height, rng, allowGroundPass: true);

                    PlacePlatformSpan(b.Left + 8, b.Right - 9, floorY - 7, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(breachStart - 2, breachEnd + 2, roofY, profile.PlatformStyle, width, height);

                    for (int x = b.Left + 8; x < b.Right - 7; x += 10)
                        PlaceTorchSafe(x, floorY - 4, torchStyle, width, height);

                    if (node.Type == RoomType.Vault)
                        PlaceVaultChestAt(b.Center.X - 1, floorY - 2, profile, rng);
                }
                else if (node.StyleTag == "RuinedColonnade")
                {
                    // Tall actuated broken aqueduct arches + climbable upper platform tiers
                    for (int x = b.Left + 6; x < b.Right - 8; x += 12)
                    {
                        int h = rng.Next(18, 28);
                        BuildBrokenPillar(x, floorY, h, primaryBrick, accentBrick, ruinWall, width, height);
                        for (int ax = 1; ax <= 5; ax++)
                            PlaceActuatedBlock(x + 1 + ax, floorY - h + (ax / 2), secondaryBrick, width, height);

                        PlaceTorchSafe(x + 2, floorY - 3, torchStyle, width, height);
                    }

                    ScatterFloatingDebrisAbove(b.Left + 4, b.Right - 4, floorY - 26, floorY - 44, primaryBrick, secondaryBrick, width, height, rng, count: 8);
                    PlacePlatformSpan(b.Left + 6, b.Right - 7, floorY - 8, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Left + 12, b.Right - 13, floorY - 16, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Left + 18, b.Right - 19, floorY - 23, profile.PlatformStyle, width, height);
                }
                else
                {
                    // EpicenterSanctum: Twin 44-tile disintegrating cathedral spires flanking the Altar
                    BuildDisintegratingTower(b.Left + 4, floorY, 13, 44, primaryBrick, secondaryBrick, TileID.GoldBrick, WallID.HallowUnsafe1, profile.PlatformStyle, width, height, rng, allowGroundPass: true);
                    BuildDisintegratingTower(b.Right - 17, floorY, 13, 44, primaryBrick, secondaryBrick, TileID.GoldBrick, WallID.HallowUnsafe1, profile.PlatformStyle, width, height, rng, allowGroundPass: true);
                    PlacePlatformSpan(b.Left + 8, b.Right - 9, floorY - 9, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Center.X - 12, b.Center.X + 12, floorY - 17, profile.PlatformStyle, width, height);
                    for (int x = b.Left + 6; x < b.Right - 6; x += 10)
                        PlaceTorchSafe(x, floorY - 3, profile.TorchStyle, width, height);
                }

                // 3. Floating Broken-Brick Debris Bridge (safe for double-jump)
                if (i < graph.Nodes.Count - 1)
                {
                    RoomNode next = graph.Nodes[i + 1];
                    int gapStartX = b.Right;
                    int gapEndX = next.TileBounds.Left - 1;
                    int startY = b.Bottom;
                    int endY = next.TileBounds.Bottom;
                    int totalGap = Math.Max(1, gapEndX - gapStartX);

                    int stepCursor = gapStartX + 3;
                    while (stepCursor < gapEndX - 2)
                    {
                        int slabW = rng.Next(3, 6);
                        if (stepCursor + slabW > gapEndX - 1)
                            slabW = Math.Max(2, gapEndX - stepCursor);

                        float t = (stepCursor - gapStartX) / (float)totalGap;
                        int slabY = (int)Math.Round(MathHelper.Lerp(startY, endY, t)) + rng.Next(-1, 2);
                        int slabH = rng.Next(2, 4);

                        for (int sx = stepCursor; sx < stepCursor + slabW; sx++)
                        {
                            for (int sy = 0; sy < slabH; sy++)
                            {
                                PlaceSolidBlock(sx, slabY + sy, sy == 0 ? primaryBrick : secondaryBrick, width, height);
                            }
                        }

                        if (rng.NextBool())
                        {
                            PlaceActuatedBlock(stepCursor + slabW / 2, slabY + slabH + rng.Next(3, 7), secondaryBrick, width, height);
                        }

                        stepCursor += slabW + rng.Next(3, 5);
                    }
                }
            }

            // Explicitly frame full height including soaring spires above TileBounds
            int fx1 = Math.Max(42, frameMinX);
            int fx2 = Math.Min(width - 43, frameMaxX);
            int fy1 = Math.Max(42, frameMinY);
            int fy2 = Math.Min(height - 43, frameMaxY);
            for (int x = fx1; x <= fx2; x++)
            {
                for (int y = fy1; y <= fy2; y++)
                {
                    if (Main.tile[x, y].HasTile)
                        WorldGen.SquareTileFrame(x, y, true);
                }
            }

            return graph;
        }

        /// <summary>
        /// Builds a towering spire whose upper section is actively shearing off mid-air,
        /// with a climbable central breach and platforms bridging the rift into the upper chamber.
        /// </summary>
        private static void BuildDisintegratingTower(
            int leftX, int baseY, int towerW, int towerH,
            ushort primaryBrick, ushort secondaryBrick, ushort accentBrick, ushort wallType,
            int platformStyle, int width, int height, UnifiedRandom rng, bool allowGroundPass)
        {
            int rightX = leftX + towerW - 1;
            int centerX = (leftX + rightX) / 2;
            int slopeDir = rng.NextBool() ? 1 : -1;
            int riftBaseH = Math.Max(22, (int)(towerH * 0.56f)); // Keeps rift above the 20-tile playable spawn box
            int driftX = slopeDir * rng.Next(2, 4);
            int driftY = rng.Next(4, 6);

            // Lower grounded body (with a 6-tile central climb breach through its torn top!)
            for (int x = leftX; x <= rightX; x++)
            {
                float u = (x - leftX) / (float)Math.Max(1, towerW - 1);
                int shearOffset = (int)Math.Round((slopeDir > 0 ? u : (1f - u)) * 6f);
                int lowerH = Math.Max(12, riftBaseH - shearOffset + rng.Next(-1, 2));
                int topY = baseY - lowerH;
                bool inClimbBreach = Math.Abs(x - centerX) <= 2;

                for (int y = topY; y < baseY; y++)
                {
                    if (!InSafeBounds(x, y, width, height)) continue;
                    Tile bg = Main.tile[x, y];
                    bg.WallType = wallType;

                    bool isEdge = x == leftX || x == rightX;
                    bool isDoorway = allowGroundPass && y >= baseY - 7;

                    if (isEdge)
                    {
                        if (isDoorway || (baseY - y) % 14 is >= 8 and <= 12)
                            PlaceActuatedBlock(x, y, primaryBrick, width, height);
                        else
                            PlaceSolidBlock(x, y, (y == topY) ? accentBrick : primaryBrick, width, height);
                    }
                    else if (y == topY && !inClimbBreach && rng.NextFloat() < 0.65f)
                    {
                        PlaceSolidBlock(x, y, accentBrick, width, height);
                    }
                }
            }

            // Upper sheared-off crown (climbable through the rift breach & open actuated side exits!)
            int upperH = Math.Max(12, towerH - riftBaseH);
            int upperCenterX = centerX + driftX;
            int upperFloorRef = baseY - riftBaseH - driftY;

            for (int x = leftX; x <= rightX; x++)
            {
                float u = (x - leftX) / (float)Math.Max(1, towerW - 1);
                int shearOffset = (int)Math.Round((slopeDir > 0 ? u : (1f - u)) * 6f);
                int uBottomY = baseY - (riftBaseH - shearOffset) - driftY;
                int uColH = Math.Max(6, upperH - (int)(u * 5f) + rng.Next(-2, 2));
                int uTopY = uBottomY - uColH;
                int wx = x + driftX;
                bool inEntryBreach = Math.Abs(wx - upperCenterX) <= 2;

                for (int y = uTopY; y <= uBottomY; y++)
                {
                    if (!InSafeBounds(wx, y, width, height)) continue;
                    Tile bg = Main.tile[wx, y];
                    bg.WallType = wallType;

                    bool isEdge = x == leftX || x == rightX;
                    bool isUpperExit = isEdge && y >= uBottomY - 7 && y < uBottomY;

                    if (isUpperExit)
                    {
                        PlaceActuatedBlock(wx, y, primaryBrick, width, height);
                    }
                    else if (isEdge || (y == uTopY && !inEntryBreach) || (y == uBottomY && !inEntryBreach))
                    {
                        if (rng.NextFloat() < 0.85f)
                            PlaceSolidBlock(wx, y, y == uTopY ? accentBrick : primaryBrick, width, height);
                    }
                }
            }

            // Continuous climbable platform rungs from ground floor -> across the mid-air rift -> into the upper crown
            for (int fy = baseY - 7; fy > baseY - riftBaseH + 2; fy -= 7)
            {
                PlacePlatformSpan(leftX + 1, rightX - 1, fy, platformStyle, width, height);
            }

            // Rift-bridging platform step so players can jump straight up into the floating upper tower
            PlacePlatformSpan(centerX - 3, upperCenterX + 3, baseY - riftBaseH - 1, platformStyle, width, height);
            PlacePlatformSpan(leftX + driftX + 1, rightX + driftX - 1, upperFloorRef - 5, platformStyle, width, height);
            if (upperH >= 16)
                PlacePlatformSpan(leftX + driftX + 1, rightX + driftX - 1, upperFloorRef - 12, platformStyle, width, height);

            // Trailing actuated masonry chunks drifting off the shattered crown
            ScatterFloatingDebrisAbove(leftX + driftX - 4, rightX + driftX + 4, baseY - towerH - driftY - 2, baseY - towerH - driftY - 18, primaryBrick, secondaryBrick, width, height, rng, count: 8);
        }

        private static void ScatterFloatingDebrisAbove(int x1, int x2, int yLow, int yHigh, ushort primary, ushort secondary, int width, int height, UnifiedRandom rng, int count)
        {
            int minY = Math.Min(yLow, yHigh);
            int maxY = Math.Max(yLow, yHigh);
            for (int i = 0; i < count; i++)
            {
                int cx = rng.Next(x1, Math.Max(x1 + 1, x2));
                int cy = rng.Next(minY, Math.Max(minY + 1, maxY));
                int cw = rng.Next(2, 5);
                int ch = rng.Next(1, 4);
                for (int dx = 0; dx < cw; dx++)
                {
                    for (int dy = 0; dy < ch; dy++)
                    {
                        if (rng.NextFloat() < 0.78f)
                            PlaceActuatedBlock(cx + dx, cy + dy, dy == 0 ? primary : secondary, width, height);
                    }
                }
            }
        }

        private static void BuildBrokenPillar(int x, int floorY, int pillarH, ushort mainBrick, ushort trimBrick, ushort wallType, int width, int height)
        {
            for (int dy = 1; dy <= pillarH; dy++)
            {
                int y = floorY - dy;
                if (!InSafeBounds(x, y, width, height)) continue;

                // Keep entire pillar actuated (including broken cap) so Escalation Anchors & mobs never strand on top
                ushort mat = dy == pillarH ? trimBrick : mainBrick;
                PlaceActuatedBlock(x, y, mat, width, height);
                Tile t1 = Main.tile[x, y];
                t1.WallType = wallType;

                if (InSafeBounds(x + 1, y, width, height))
                {
                    PlaceActuatedBlock(x + 1, y, mainBrick, width, height);
                    Tile t2 = Main.tile[x + 1, y];
                    t2.WallType = wallType;
                }
            }
        }

        #endregion


        #region Act 5: Itztli Frost Peaks (Felwinter Peak — Extended Mountain Aprons, Clean Corridors & Stray-Block Cleanup)

        private static MapGridGraph BuildAlpinePeakAscent(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            MapGridGraph graph = new MapGridGraph();
            int zone = Math.Clamp(run.ZoneIndex, 1, 3);
            int segmentCount = 6;

            int startX = 260;
            int cursorX = startX;
            int baseY = zone == 1 ? 560 : (zone == 2 ? 550 : 570);
            int vaultIdx = 3;
            int escalationIdx = 4;
            RoomNode prev = null;

            for (int i = 0; i < segmentCount; i++)
            {
                bool isFirst = i == 0;
                bool isLast = i == segmentCount - 1;

                bool isInterior = !isFirst && !isLast && zone switch
                {
                    1 => i == 3,
                    2 => i >= 1 && i <= 4,
                    _ => i == 2
                };

                int segW = isFirst ? 44 : (isLast ? 60 : (zone == 2 && isInterior ? 52 : rng.Next(54, 64)));
                int climbStep = isFirst ? 0 : zone switch
                {
                    1 => (i % 2 == 1 ? rng.Next(12, 20) : rng.Next(-10, 8)),
                    2 => rng.Next(14, 20),
                    _ => rng.Next(22, 32)
                };

                baseY = Math.Clamp(baseY - climbStep, 250, 610);
                int segH = isInterior ? 26 : 32;
                Rectangle bounds = new Rectangle(cursorX, baseY - segH, segW, segH);

                var node = new RoomNode
                {
                    GridCoords = new Point(i, 0),
                    TileBounds = bounds,
                    Type = isFirst ? RoomType.Entrance : (isLast ? RoomType.BossArena : (i == vaultIdx ? RoomType.Vault : RoomType.Standard)),
                    StyleTag = isFirst ? "MountainApproach" : (isLast ? "SummitTerrace" : (isInterior ? (zone == 2 ? "AscendingHall" : "MountainHallInterior") : "AlpinePeakExterior")),
                    Encounter = (i == escalationIdx) ? "Escalation" : "None"
                };

                if (isFirst) graph.EntranceNode = node;
                if (isLast) graph.BossNode = node;

                if (prev != null)
                {
                    prev.ConnectedNodes.Add(node);
                    node.ConnectedNodes.Add(prev);
                }

                graph.Nodes.Add(node);
                prev = node;
                cursorX += segW + (zone == 2 && isInterior && i < 4 ? 10 : rng.Next(12, 16));
            }

            // Extend mountain aprons 120 tiles past both ends so players never see an artificial cliff drop-off
            int mountainLeftX = Math.Max(44, graph.Nodes[0].TileBounds.Left - 120);
            int mountainRightX = Math.Min(width - 45, graph.Nodes[^1].TileBounds.Right + 120);
            int mountainSpan = mountainRightX - mountainLeftX + 1;

            // 2. Smooth Continuous Surface Heightmap
            int[] surfaceY = new int[mountainSpan];
            int lowestFloorY = 0;

            for (int lx = 0; lx < mountainSpan; lx++)
            {
                int wx = mountainLeftX + lx;
                int targetY = SampleMountainFloorY(wx, graph.Nodes);

                int interiorLift = ComputeSmoothMountainOverhang(wx, graph.Nodes);
                if (interiorLift > 0)
                {
                    targetY -= interiorLift;
                }
                else if (FindNodeContainingX(wx, graph.Nodes, null) == null)
                {
                    targetY += (int)Math.Round(MathF.Sin(wx * 0.06f) * 3f);
                }

                surfaceY[lx] = Math.Clamp(targetY, 110, height - 150);
                if (surfaceY[lx] > lowestFloorY) lowestFloorY = surfaceY[lx];
            }

            // 3. Fill Deep Continuous Mountain Massif
            int baseBottomY = Math.Min(height - 46, lowestFloorY + 115);
            for (int lx = 0; lx < mountainSpan; lx++)
            {
                int wx = mountainLeftX + lx;
                int topY = surfaceY[lx];

                int rootJag = (int)Math.Round(MathF.Sin(wx * 0.10f) * 7f + MathF.Cos(wx * 0.04f) * 5f);
                int colBottom = Math.Min(height - 44, baseBottomY + rootJag);

                for (int y = topY; y <= colBottom; y++)
                {
                    int depth = y - topY;
                    ushort mat;
                    if (depth < 5) mat = TileID.SnowBlock;
                    else if (depth < 16) mat = TileID.IceBlock;
                    else
                    {
                        int strata = (y + (int)(MathF.Sin(wx * 0.04f) * 4f)) % 18;
                        mat = strata < 3 ? TileID.StoneSlab : TileID.IceBrick;
                    }
                    PlaceSolidBlock(wx, y, mat, width, height);
                }
            }

            // 4. Carve Smooth Interiors, Actuated Thresholds & Exterior Terraces
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                RoomNode node = graph.Nodes[i];
                Rectangle b = node.TileBounds;
                int floorY = b.Bottom;
                bool isInterior = node.StyleTag is "MountainHallInterior" or "AscendingHall";

                if (isInterior)
                {
                    int hallH = node.StyleTag == "AscendingHall" ? 21 : 18;
                    int hallTop = floorY - hallH;

                    for (int x = b.Left; x < b.Right; x++)
                    {
                        float u = (x - b.Left) / (float)Math.Max(1, b.Width - 1);
                        int vaultLift = (int)Math.Round(MathF.Sin(u * MathHelper.Pi) * 3f);
                        int localTop = hallTop - vaultLift;

                        for (int y = localTop; y < floorY; y++)
                        {
                            if (!InSafeBounds(x, y, width, height)) continue;
                            Tile t = Main.tile[x, y];
                            t.HasTile = false;
                            t.WallType = ((x - b.Left) % 10 < 2) ? WallID.StoneSlab : WallID.IceUnsafe;
                        }

                        PlaceSolidBlock(x, floorY, TileID.StoneSlab, width, height);
                        PlaceSolidBlock(x, localTop - 1, TileID.StoneSlab, width, height);

                        if ((x - b.Left) % 10 == 0 && x > b.Left + 3 && x < b.Right - 4)
                        {
                            for (int py = localTop; py < floorY; py++)
                                PlaceActuatedBlock(x, py, TileID.StoneSlab, width, height);
                        }
                    }

                    BuildActuatedThreshold(b.Left, floorY, 9, width, height);
                    BuildActuatedThreshold(b.Right - 1, floorY, 9, width, height);

                    PlacePlatformSpan(b.Left + 6, b.Right - 7, floorY - 8, profile.PlatformStyle, width, height);
                    if (node.StyleTag == "AscendingHall")
                        PlacePlatformSpan(b.Left + 14, b.Right - 15, floorY - 15, profile.PlatformStyle, width, height);

                    for (int x = b.Left + 6; x < b.Right - 5; x += 10)
                        PlaceTorchSafe(x, floorY - 4, profile.TorchStyle, width, height);
                }
                else
                {
                    for (int x = b.Left + 2; x < b.Right - 2; x++)
                    {
                        if ((x - b.Left) % 4 == 0)
                            PlaceSolidBlock(x, floorY, TileID.StoneSlab, width, height);
                    }

                    PlacePlatformSpan(b.Left + 6, b.Right - 7, floorY - 9, profile.PlatformStyle, width, height);
                    if (b.Width >= 52)
                        PlacePlatformSpan(b.Center.X - 12, b.Center.X + 12, floorY - 17, profile.PlatformStyle, width, height);

                    for (int x = b.Left + 6; x < b.Right - 6; x += 12)
                        PlaceTorchSafe(x, floorY - 3, profile.TorchStyle, width, height);
                }

                if (node.Type == RoomType.Vault)
                {
                    PlaceVaultChestAt(b.Center.X - 1, floorY - 2, profile, rng);
                }

                // 5. Connect Segments with Anchored Stone Stairs & Clean Corridors (Zero Floating Blocks / Hanging Ice)
                if (i < graph.Nodes.Count - 1)
                {
                    RoomNode next = graph.Nodes[i + 1];
                    int x1 = b.Right;
                    int x2 = next.TileBounds.Left - 1;
                    int y1 = b.Bottom;
                    int y2 = next.TileBounds.Bottom;
                    int span = Math.Max(1, x2 - x1);
                    bool nextIsInterior = next.StyleTag is "MountainHallInterior" or "AscendingHall";
                    bool bothInterior = isInterior && nextIsInterior;

                    for (int x = x1 - 1; x <= x2 + 1; x++)
                    {
                        float t = Math.Clamp((x - x1) / (float)span, 0f, 1f);
                        int stepY = (int)Math.Round(MathHelper.Lerp(y1, y2, t));
                        int lx = x - mountainLeftX;
                        int mTop = (lx >= 0 && lx < surfaceY.Length) ? surfaceY[lx] : stepY;

                        // Clear full 10-tile corridor headroom (and if exterior, clear all the way up to open sky so zero stray snow hangs above!)
                        int clearTop = bothInterior ? (stepY - 10) : Math.Min(stepY - 10, mTop - 2);
                        for (int clearY = clearTop; clearY < stepY; clearY++)
                        {
                            if (!InSafeBounds(x, clearY, width, height)) continue;
                            Tile clear = Main.tile[x, clearY];
                            clear.HasTile = false;
                            if (bothInterior || clearY > mTop + 3)
                                clear.WallType = WallID.StoneSlab;
                            else
                                clear.WallType = WallID.None;
                        }

                        // Solid ceiling cap for tight interior ascending corridors
                        if (bothInterior)
                        {
                            PlaceSolidBlock(x, stepY - 11, TileID.StoneSlab, width, height);
                            PlaceSolidBlock(x, stepY - 12, TileID.StoneSlab, width, height);
                        }

                        // Anchor the stair step solidly down into the mountain (no floating 1x1 dots!)
                        for (int fillY = stepY; fillY <= stepY + 12; fillY++)
                        {
                            if (!InSafeBounds(x, fillY, width, height)) break;
                            if (fillY > stepY + 1 && Main.tile[x, fillY].HasTile) break;
                            PlaceSolidBlock(x, fillY, fillY == stepY ? TileID.StoneSlab : TileID.IceBrick, width, height);
                        }

                        if (Math.Abs(y1 - y2) > 14 && (x - x1) % 4 == 0 && x >= x1 && x <= x2)
                        {
                            PlacePlatformSpan(x - 2, x + 2, stepY - 5, profile.PlatformStyle, width, height);
                        }
                    }
                }
            }

            // 6. Post-Carve Stray Block Cleanup Pass (eliminates isolated 1-2 tile floating snow/ice flecks)
            CleanupStrayFloatingTiles(mountainLeftX, mountainRightX, 100, lowestFloorY + 20, width, height);

            ReframeGraphBounds(graph, width, height, pad: 42);
            return graph;
        }

        private static void CleanupStrayFloatingTiles(int x1, int x2, int y1, int y2, int width, int height)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int x = Math.Max(45, x1); x <= Math.Min(width - 46, x2); x++)
                {
                    for (int y = Math.Max(45, y1); y <= Math.Min(height - 46, y2); y++)
                    {
                        Tile t = Main.tile[x, y];
                        if (!t.HasTile || t.IsActuated || Main.tileSolidTop[t.TileType] || t.TileType == TileID.Torches || t.TileType == TileID.Containers)
                            continue;

                        int solidNeighbors = 0;
                        if (Main.tile[x - 1, y].HasTile && !Main.tile[x - 1, y].IsActuated && !Main.tileSolidTop[Main.tile[x - 1, y].TileType]) solidNeighbors++;
                        if (Main.tile[x + 1, y].HasTile && !Main.tile[x + 1, y].IsActuated && !Main.tileSolidTop[Main.tile[x + 1, y].TileType]) solidNeighbors++;
                        if (Main.tile[x, y - 1].HasTile && !Main.tile[x, y - 1].IsActuated && !Main.tileSolidTop[Main.tile[x, y - 1].TileType]) solidNeighbors++;
                        if (Main.tile[x, y + 1].HasTile && !Main.tile[x, y + 1].IsActuated && !Main.tileSolidTop[Main.tile[x, y + 1].TileType]) solidNeighbors++;

                        if (solidNeighbors <= 1)
                        {
                            t.HasTile = false;
                        }
                    }
                }
            }
        }

        private static int ComputeSmoothMountainOverhang(int wx, List<RoomNode> nodes)
        {
            int maxLift = 0;
            foreach (RoomNode n in nodes)
            {
                if (n.StyleTag is not ("MountainHallInterior" or "AscendingHall"))
                    continue;

                int left = n.TileBounds.Left - 16;
                int right = n.TileBounds.Right + 16;
                if (wx >= left && wx <= right)
                {
                    float u = (wx - left) / (float)Math.Max(1, right - left);
                    int lift = (int)Math.Round(MathF.Sin(u * MathHelper.Pi) * 54f);
                    if (lift > maxLift) maxLift = lift;
                }
            }
            return maxLift;
        }

        private static void BuildActuatedThreshold(int x, int floorY, int doorH, int width, int height)
        {
            for (int dy = 1; dy <= doorH; dy++)
            {
                PlaceActuatedBlock(x, floorY - dy, TileID.StoneSlab, width, height);
            }
            PlaceSolidBlock(x, floorY - doorH - 1, TileID.StoneSlab, width, height);
        }

        private static int SampleMountainFloorY(int wx, List<RoomNode> nodes)
        {
            // Gentle descending foothills extending 120 tiles past both ends
            if (wx <= nodes[0].TileBounds.Left)
                return nodes[0].TileBounds.Bottom + (nodes[0].TileBounds.Left - wx) / 2;

            if (wx >= nodes[^1].TileBounds.Right)
                return nodes[^1].TileBounds.Bottom + (wx - nodes[^1].TileBounds.Right) / 2;

            for (int i = 0; i < nodes.Count; i++)
            {
                Rectangle b = nodes[i].TileBounds;
                if (wx >= b.Left && wx <= b.Right)
                    return b.Bottom;

                if (i < nodes.Count - 1)
                {
                    Rectangle next = nodes[i + 1].TileBounds;
                    if (wx > b.Right && wx < next.Left)
                    {
                        float t = (wx - b.Right) / (float)Math.Max(1, next.Left - b.Right);
                        return (int)Math.Round(MathHelper.Lerp(b.Bottom, next.Bottom, t));
                    }
                }
            }

            return nodes[0].TileBounds.Bottom;
        }

        private static RoomNode FindNodeContainingX(int wx, List<RoomNode> nodes, string requiredStyleTag)
        {
            foreach (RoomNode n in nodes)
            {
                if (wx >= n.TileBounds.Left && wx <= n.TileBounds.Right)
                {
                    if (requiredStyleTag == null || n.StyleTag == requiredStyleTag)
                        return n;
                }
            }
            return null;
        }

        private static void PlaceActuatedBlock(int x, int y, ushort tileType, int width, int height)
        {
            if (!InSafeBounds(x, y, width, height)) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = tileType;
            t.IsActuated = true;
            t.IsHalfBlock = false;
            t.Slope = SlopeType.Solid;
        }

        #endregion

        #region Act 6: Xiuhtecuhtli's Core (Hot, Claustrophobic Volcanic Foundry + Lava Troughs + Active Vents)

        private static MapGridGraph BuildVolcanicFoundry(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            int originX = 220;
            int originY = height / 2;
            MapGridGraph graph = MapGridGraph.BuildGraph(originX, originY, GenerationAxis.Horizontal);

            // Force tight, oppressive low-ceiling foundry dimensions (14-18 tiles tall!)
            foreach (RoomNode node in graph.Nodes)
            {
                if (node.Type == RoomType.BossArena)
                {
                    Point c = node.CenterTile;
                    node.TileBounds = new Rectangle(c.X - 24, c.Y - 11, 48, 22);
                    continue;
                }

                Point center = node.CenterTile;
                int rw = node.Type == RoomType.Entrance ? 34 : rng.Next(36, 48);
                int rh = node.Type == RoomType.Entrance ? 16 : rng.Next(14, 18);
                node.TileBounds = new Rectangle(
                    Math.Clamp(center.X - rw / 2, 140, width - 160 - rw),
                    Math.Clamp(center.Y - rh / 2, 130, height - 160 - rh),
                    rw,
                    rh
                );
            }

            // Full 110-tile Obsidian underground monolith surround (zero open sky, total furnace claustrophobia)
            CarveBlueprintRoomsAndCorridors(graph, profile, run, width, height, forceSolidUnderground: true);

            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle b = node.TileBounds;

                // Safe walkable StoneSlab floor trim (NEVER burning HellstoneBrick!)
                for (int x = b.Left; x < b.Right; x++)
                {
                    SetSolidTileIfPresent(x, b.Bottom, TileID.StoneSlab, width, height);
                    if ((x - b.Left) % 6 == 0)
                        SetSolidTileIfPresent(x, b.Top - 1, TileID.GoldBrick, width, height);
                }

                // Recessed Lava Troughs beneath forge platform bridges in Standard & Puzzle chambers
                if (node.Type is RoomType.Standard or RoomType.Puzzle && b.Width >= 36)
                {
                    int troughW = Math.Min(16, b.Width / 2 - 4);
                    int tx1 = b.Center.X - troughW / 2;
                    int tx2 = b.Center.X + troughW / 2;

                    // Verify no vertical shaft opens at the bottom center before carving a lava trough
                    bool hasRopeCenter = false;
                    for (int cx = tx1; cx <= tx2; cx++)
                    {
                        if (Main.tile[cx, b.Bottom].HasTile && Main.tile[cx, b.Bottom].TileType == TileID.Rope)
                            hasRopeCenter = true;
                    }

                    if (!hasRopeCenter)
                    {
                        for (int x = tx1; x <= tx2; x++)
                        {
                            for (int dy = 0; dy < 4; dy++)
                            {
                                Tile lt = Main.tile[x, b.Bottom + dy];
                                lt.HasTile = false;
                                lt.WallType = profile.WallId;
                                lt.LiquidType = LiquidID.Lava;
                                lt.LiquidAmount = dy >= 1 ? (byte)255 : (byte)0;
                            }
                            PlaceSolidBlock(x, b.Bottom + 4, TileID.ObsidianBrick, width, height);
                        }

                        // Safe catwalk bridge spanning over the lava trough
                        PlacePlatformSpan(tx1, tx2, b.Bottom, profile.PlatformStyle, width, height);
                    }

                    // Register 2 Active Volcanic Floor Vents (Gold-rimmed grates that hiss and erupt GeyserTraps!)
                    int leftVentX = b.Left + 6;
                    int rightVentX = b.Right - 7;
                    PlaceSolidBlock(leftVentX, b.Bottom, TileID.GoldBrick, width, height);
                    PlaceSolidBlock(rightVentX, b.Bottom, TileID.GoldBrick, width, height);
                    VolcanicFoundryHazardSystem.ActiveFloorVents.Add(new Point(leftVentX, b.Bottom));
                    VolcanicFoundryHazardSystem.ActiveFloorVents.Add(new Point(rightVentX, b.Bottom));
                }

                // Low-clearance single forge catwalk & warm flame torches
                if (node.Type != RoomType.BossArena)
                {
                    PlacePlatformSpan(b.Left + 5, b.Right - 6, b.Bottom - 7, profile.PlatformStyle, width, height);
                }

                for (int x = b.Left + 5; x < b.Right - 4; x += 10)
                    PlaceTorchSafe(x, b.Bottom - 4, profile.TorchStyle, width, height);

                if (node.Type == RoomType.Vault)
                {
                    PlaceVaultChestOnPlinth(b, TileID.StoneSlab, profile, rng);
                }
                else if (node.Type != RoomType.Entrance && node.Type != RoomType.BossArena)
                {
                    // High trap density (Flame Traps, Spear Traps, Super Darts) for claustrophobic danger
                    bool isTrapVault = node.Encounter == "DeadEndTrapVault";
                    EndgameTrapAndEncounterInjector.InjectTrapsInRoom(b, Math.Max(0.95f, run.TrapDensity * 2.0f), Math.Max(6, run.MapTier), rng, isTrapVault);
                }
            }

            ReframeGraphBounds(graph, width, height);
            return graph;
        }

        #endregion

        #region Act 7: Ollin Tectonic Fault (Giant Organic Granite Caverns + Small Carved Antechambers)

        private static MapGridGraph BuildGraniteCavernAntechambers(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            MapGridGraph graph = new MapGridGraph();

            // Alternating Macro/Micro sequence:
            // 0: Entrance Antechamber (24x14)
            // 1: Giant Granite Cavern I (96x46)
            // 2: Carved Antechamber I — Vault (22x14)
            // 3: Giant Granite Cavern II — Escalation (106x50)
            // 4: Carved Antechamber II — Exile/Trap Checkpoint (22x14)
            // 5: Giant Granite Cavern III (98x46)
            // 6: Final Tectonic Boss Sanctum (66x36)
            int cursorX = 200;
            int cursorY = height / 2;
            RoomNode prev = null;

            for (int i = 0; i < 7; i++)
            {
                bool isAntechamber = i is 0 or 2 or 4;
                bool isGiantCavern = i is 1 or 3 or 5;
                bool isBoss = i == 6;

                int rw = isAntechamber ? (i == 0 ? 26 : 22) : (isBoss ? 66 : rng.Next(92, 110));
                int rh = isAntechamber ? 14 : (isBoss ? 36 : rng.Next(44, 52));

                if (i > 0)
                {
                    int deltaY = isGiantCavern ? rng.Next(-14, 15) : rng.Next(-6, 7);
                    cursorY = Math.Clamp(cursorY + deltaY, 180, height - 220);
                }

                Rectangle bounds = new Rectangle(cursorX, cursorY - rh / 2, rw, rh);
                var node = new RoomNode
                {
                    GridCoords = new Point(i, 0),
                    TileBounds = bounds,
                    Type = i == 0 ? RoomType.Entrance : (isBoss ? RoomType.BossArena : (i == 2 ? RoomType.Vault : RoomType.Standard)),
                    StyleTag = isAntechamber ? "GraniteAntechamber" : (isBoss ? "TectonicSanctum" : "GiantGraniteCavern"),
                    Encounter = i == 3 ? "Escalation" : (i == 4 ? "DeadEndExileAmbush" : "None")
                };

                if (i == 0) graph.EntranceNode = node;
                if (isBoss) graph.BossNode = node;

                if (prev != null)
                {
                    prev.ConnectedNodes.Add(node);
                    node.ConnectedNodes.Add(prev);
                }

                graph.Nodes.Add(node);
                prev = node;
                cursorX += rw + (isAntechamber ? 10 : 12);
            }

            // 1. Fill massive solid Granite underground monolith across entire faultline footprint
            Rectangle monolith = ComputePaddedFillBounds(graph, width, height, pad: 115);
            for (int x = monolith.Left; x < monolith.Right; x++)
            {
                for (int y = monolith.Top; y < monolith.Bottom; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.HasTile = true;
                    t.TileType = TileID.Granite;
                    t.WallType = WallID.GraniteUnsafe;
                    t.IsHalfBlock = false;
                    t.Slope = SlopeType.Solid;
                    t.TileFrameX = (short)(18 * (1 + ((x + y) % 3)));
                    t.TileFrameY = 18;
                }
            }

            // 2. Carve each Antechamber (crisp masonry box) and Giant Cavern (organic multi-blob cave)
            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle b = node.TileBounds;
                if (node.StyleTag == "GraniteAntechamber")
                {
                    CarveSolidBox(b, WallID.GraniteUnsafe, width, height);
                    // Crisp StoneSlab & GoldBrick architectural framing for Antechambers
                    for (int x = b.Left - 1; x <= b.Right; x++)
                    {
                        PlaceSolidBlock(x, b.Bottom, TileID.StoneSlab, width, height);
                        PlaceSolidBlock(x, b.Top - 1, (x - b.Left) % 4 == 0 ? TileID.GoldBrick : TileID.StoneSlab, width, height);
                    }
                    for (int x = b.Left + 4; x < b.Right - 3; x += 7)
                        PlaceTorchSafe(x, b.Bottom - 4, profile.TorchStyle, width, height);
                }
                else
                {
                    // Carve massive organic multi-ellipse Granite Cavern!
                    CarveOrganicCavern(b, WallID.GraniteUnsafe, width, height, rng);

                    // Sculpt 3-4 Floating Tectonic Granite Monolith Pillars inside Giant Caverns
                    int pillarCount = node.StyleTag == "GiantGraniteCavern" ? rng.Next(3, 5) : 2;
                    for (int p = 0; p < pillarCount; p++)
                    {
                        int px = b.Left + 16 + (int)((b.Width - 32) * ((p + 0.5f) / pillarCount));
                        int py = b.Center.Y + rng.Next(-8, 9);
                        int halfPW = rng.Next(5, 9);
                        int halfPH = rng.Next(3, 5);

                        for (int dx = -halfPW; dx <= halfPW; dx++)
                        {
                            for (int dy = -halfPH; dy <= halfPH; dy++)
                            {
                                float norm = (dx * dx) / (float)(halfPW * halfPW) + (dy * dy) / (float)(halfPH * halfPH);
                                if (norm <= 1.0f)
                                {
                                    ushort mat = (dy == -halfPH && Math.Abs(dx) <= 2) ? TileID.GoldBrick : TileID.Granite;
                                    PlaceSolidBlock(px + dx, py + dy, mat, width, height);
                                }
                            }
                        }

                        // Glowing blue crystal beacon atop each floating rock island
                        PlaceTorchSafe(px, py - halfPH - 1, profile.TorchStyle, width, height);
                    }

                    // Multi-elevation combat platforms spanning the massive cavern
                    PlacePlatformSpan(b.Left + 10, b.Right - 11, b.Bottom - 12, profile.PlatformStyle, width, height);
                    PlacePlatformSpan(b.Left + 16, b.Right - 17, b.Bottom - 24, profile.PlatformStyle, width, height);
                    if (b.Height >= 42)
                        PlacePlatformSpan(b.Left + 24, b.Right - 25, b.Bottom - 35, profile.PlatformStyle, width, height);

                    // Glowing blue torches dotting cavern shelves
                    for (int x = b.Left + 10; x < b.Right - 10; x += 14)
                    {
                        PlaceTorchSafe(x, b.Bottom - 14, profile.TorchStyle, width, height);
                        PlaceTorchSafe(x, b.Bottom - 26, profile.TorchStyle, width, height);
                    }
                }
            }

            // 3. Carve crisp connecting stone tunnels between Antechambers and Giant Caverns
            for (int i = 0; i < graph.Nodes.Count - 1; i++)
            {
                RoomNode a = graph.Nodes[i];
                RoomNode b = graph.Nodes[i + 1];
                int tunnelY = (a.CenterTile.Y + b.CenterTile.Y) / 2;
                int x1 = a.TileBounds.Right - 4;
                int x2 = b.TileBounds.Left + 4;
                CarveBrushTunnel(new Point(x1, a.CenterTile.Y), new Point(x2, b.CenterTile.Y), radius: 3, WallID.GraniteUnsafe, profile.PlatformStyle, width, height);

                // Ensure solid floor lip inside the tunnel doorway
                for (int x = x1 + 2; x <= x2 - 2; x++)
                    PlacePlatformSingle(x, tunnelY + 3, profile.PlatformStyle, width, height);
            }

            // 4. Populate Vault Chest & Antechamber Traps
            foreach (RoomNode node in graph.Nodes)
            {
                if (node.Type == RoomType.Vault)
                {
                    PlaceVaultChestAt(node.CenterTile.X - 1, node.TileBounds.Bottom - 2, profile, rng);
                }
                else if (node.StyleTag == "GraniteAntechamber" && node.Type != RoomType.Entrance)
                {
                    EndgameTrapAndEncounterInjector.InjectTrapsInRoom(node.TileBounds, Math.Max(0.6f, run.TrapDensity), run.MapTier, rng, isTrapVault: false);
                }
            }

            ReframeGraphBounds(graph, width, height, pad: 14);
            return graph;
        }

        #endregion

        #region Act 8: Tzitzimitl Abyss (Dark Ant-Colony Tunnel Descent -> Brood Chambers)

        private static MapGridGraph BuildAbyssColonyDescent(MapProfile profile, MapRunContext run, int width, int height, UnifiedRandom rng)
        {
            MapGridGraph graph = new MapGridGraph();
            int spineCount = 8;

            // Steep downward ant-colony descent from high surface burrow (Y ~ 150) down to abyssal floor (Y ~ 930)
            int cursorX = 1100;
            int cursorY = 160;
            int vaultIdx = 3;
            int escalationIdx = 5;
            RoomNode prev = null;

            for (int i = 0; i < spineCount; i++)
            {
                bool isFirst = i == 0;
                bool isLast = i == spineCount - 1;

                int rw = isFirst ? 34 : (isLast ? 56 : rng.Next(36, 48));
                int rh = isFirst ? 20 : (isLast ? 30 : rng.Next(20, 26));

                if (!isFirst)
                {
                    // Snake left and right while relentlessly descending deeper into the abyss
                    int lateralDir = (i % 2 == 1 ? 1 : -1) * rng.Next(46, 78);
                    cursorX = Math.Clamp(cursorX + lateralDir, 220, width - 260);
                    cursorY = Math.Clamp(cursorY + rng.Next(92, 118), 160, height - 180);
                }

                Rectangle bounds = new Rectangle(cursorX - rw / 2, cursorY - rh / 2, rw, rh);
                var node = new RoomNode
                {
                    GridCoords = new Point(i, i),
                    TileBounds = bounds,
                    Type = isFirst ? RoomType.Entrance : (isLast ? RoomType.BossArena : (i == vaultIdx ? RoomType.Vault : RoomType.Standard)),
                    StyleTag = isLast ? "AbyssCoreNest" : "BroodChamber",
                    Encounter = (i == escalationIdx) ? "Escalation" : "None"
                };

                if (isFirst) graph.EntranceNode = node;
                if (isLast) graph.BossNode = node;

                if (prev != null)
                {
                    prev.ConnectedNodes.Add(node);
                    node.ConnectedNodes.Add(prev);
                }

                graph.Nodes.Add(node);
                prev = node;
            }

            // Sprout 2 side Ant-Colony Brood Alcoves (Dead-End Trap Vault + Dead-End Exile Nest)
            for (int bIdx = 0; bIdx < 2; bIdx++)
            {
                RoomNode anchor = graph.Nodes[bIdx == 0 ? 2 : 4];
                int side = bIdx == 0 ? -1 : 1;
                int aw = 30;
                int ah = 18;
                int ax = Math.Clamp(anchor.CenterTile.X + side * 66, 180, width - 220);
                int ay = Math.Clamp(anchor.CenterTile.Y + rng.Next(18, 36), 200, height - 180);

                var alcove = new RoomNode
                {
                    GridCoords = new Point(10 + bIdx, 10 + bIdx),
                    TileBounds = new Rectangle(ax - aw / 2, ay - ah / 2, aw, ah),
                    Type = bIdx == 0 ? RoomType.Vault : RoomType.Standard,
                    StyleTag = "BroodAlcove",
                    Encounter = bIdx == 0 ? "DeadEndTrapVault" : "DeadEndExileAmbush",
                    IsDeadEnd = true
                };
                anchor.ConnectedNodes.Add(alcove);
                alcove.ConnectedNodes.Add(anchor);
                graph.Nodes.Add(alcove);
            }

            // 1. Fill deep solid MushroomBlock + Ebonstone-veined monolith across the entire colony
            Rectangle monolith = ComputePaddedFillBounds(graph, width, height, pad: 115);
            for (int x = monolith.Left; x < monolith.Right; x++)
            {
                for (int y = monolith.Top; y < monolith.Bottom; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.HasTile = true;
                    // Organic Ebonstone abyssal veins running through the fungal soil
                    bool vein = ((x * 7 + y * 13) % 29 == 0) || ((x * 11 - y * 5) % 37 == 0);
                    t.TileType = vein ? TileID.Ebonstone : TileID.MushroomBlock;
                    t.WallType = WallID.MushroomUnsafe;
                    t.IsHalfBlock = false;
                    t.Slope = SlopeType.Solid;
                    t.TileFrameX = (short)(18 * (1 + ((x + y) % 3)));
                    t.TileFrameY = 18;
                }
            }

            // 2. Carve Ovoid Organic Brood Chambers (zero boxy rectangles!)
            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle b = node.TileBounds;
                CarveOrganicCavern(b, WallID.MushroomUnsafe, width, height, rng);

                // Bioluminescent mushroom-platform ledges inside each brood chamber
                PlacePlatformSpan(b.Left + 6, b.Right - 7, b.Bottom - 7, profile.PlatformStyle, width, height);
                if (b.Height >= 22)
                    PlacePlatformSpan(b.Left + 10, b.Right - 11, b.Bottom - 14, profile.PlatformStyle, width, height);

                // Sparse glowing blue/violet spore torches so the Act stays oppressively dark with readable pockets
                PlaceTorchSafe(b.Center.X, b.Bottom - 5, 1, width, height);
                PlaceTorchSafe(b.Left + 8, b.Center.Y, 7, width, height);
                PlaceTorchSafe(b.Right - 9, b.Center.Y, 7, width, height);
            }

            // 3. Carve Winding Diagonal Ant-Colony Burrow Tunnels between connected chambers
            HashSet<string> carvedTunnels = new();
            foreach (RoomNode node in graph.Nodes)
            {
                foreach (RoomNode target in node.ConnectedNodes)
                {
                    int a = graph.Nodes.IndexOf(node);
                    int b = graph.Nodes.IndexOf(target);
                    string key = a < b ? $"{a}_{b}" : $"{b}_{a}";
                    if (carvedTunnels.Add(key))
                    {
                        CarveBrushTunnel(node.CenterTile, target.CenterTile, radius: 4, WallID.MushroomUnsafe, profile.PlatformStyle, width, height, placeClimbingRopes: true);
                    }
                }
            }

            // 4. Vault chests & minimal traps
            foreach (RoomNode node in graph.Nodes)
            {
                if (node.Type == RoomType.Vault)
                {
                    int cx = node.CenterTile.X;
                    int floorY = node.TileBounds.Bottom - 2;
                    for (int px = cx - 3; px <= cx + 3; px++)
                        PlaceSolidBlock(px, floorY + 1, TileID.MushroomBlock, width, height);
                    PlaceVaultChestAt(cx - 1, floorY - 1, profile, rng);
                }
            }

            ReframeGraphBounds(graph, width, height, pad: 14);
            return graph;
        }

        #endregion

        #region Organic Cavern & Burrow Carving Primitives

        private static void CarveSolidBox(Rectangle b, ushort wallType, int width, int height)
        {
            for (int x = b.Left; x < b.Right; x++)
            {
                for (int y = b.Top; y < b.Bottom; y++)
                {
                    if (!InSafeBounds(x, y, width, height)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.WallType = wallType;
                }
            }
        }

        private static void CarveOrganicCavern(Rectangle b, ushort wallType, int width, int height, UnifiedRandom rng)
        {
            // Stamp 5 overlapping irregular ellipses inside b for a natural subterranean cavern silhouette
            int blobs = b.Width >= 75 ? 7 : 5;
            for (int i = 0; i < blobs; i++)
            {
                float u = blobs == 1 ? 0.5f : i / (float)(blobs - 1);
                int cx = (int)MathHelper.Lerp(b.Left + b.Width * 0.18f, b.Right - b.Width * 0.18f, u);
                int cy = b.Center.Y + rng.Next(-b.Height / 6, b.Height / 6 + 1);
                float rx = Math.Max(8f, b.Width * rng.NextFloat(0.24f, 0.34f));
                float ry = Math.Max(7f, b.Height * rng.NextFloat(0.36f, 0.48f));

                int x1 = Math.Max(b.Left, (int)(cx - rx));
                int x2 = Math.Min(b.Right - 1, (int)(cx + rx));
                int y1 = Math.Max(b.Top, (int)(cy - ry));
                int y2 = Math.Min(b.Bottom - 1, (int)(cy + ry));

                for (int x = x1; x <= x2; x++)
                {
                    for (int y = y1; y <= y2; y++)
                    {
                        if (!InSafeBounds(x, y, width, height)) continue;
                        float dx = (x - cx) / rx;
                        float dy = (y - cy) / ry;
                        if (dx * dx + dy * dy <= 1.0f)
                        {
                            Tile t = Main.tile[x, y];
                            t.HasTile = false;
                            t.WallType = wallType;
                        }
                    }
                }
            }

            // Guarantee a walkable flattened floor strip along the bottom third so mob spawns & navigation stay reliable
            int flatY1 = b.Bottom - Math.Max(6, b.Height / 4);
            int flatY2 = b.Bottom - 2;
            for (int x = b.Left + 6; x < b.Right - 6; x++)
            {
                for (int y = flatY1; y <= flatY2; y++)
                {
                    if (!InSafeBounds(x, y, width, height)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.WallType = wallType;
                }
            }
        }

        /// <summary>
        /// Carves a curving organic diagonal/vertical burrow tunnel with a circular brush,
        /// placing periodic landing platforms & climb ropes so players can smoothly descend and backtrack.
        /// </summary>
        private static void CarveBrushTunnel(
            Point start,
            Point end,
            int radius,
            ushort wallType,
            int platformStyle,
            int width,
            int height,
            bool placeClimbingRopes = false)
        {
            Vector2 a = new Vector2(start.X, start.Y);
            Vector2 b = new Vector2(end.X, end.Y);
            Vector2 mid = (a + b) * 0.5f;
            Vector2 perp = new Vector2(-(b.Y - a.Y), b.X - a.X);
            if (perp.LengthSquared() > 1f)
            {
                perp = Vector2.Normalize(perp) * Math.Min(16f, Vector2.Distance(a, b) * 0.16f);
            }
            Vector2 ctrl = mid + perp;

            float dist = Vector2.Distance(a, b);
            int steps = Math.Max(12, (int)(dist * 1.4f));
            int lastPlatformY = start.Y;

            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float inv = 1f - t;
                Vector2 pt = (inv * inv * a) + (2f * inv * t * ctrl) + (t * t * b);
                int cx = (int)Math.Round(pt.X);
                int cy = (int)Math.Round(pt.Y);

                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        if (dx * dx + dy * dy <= radius * radius)
                        {
                            int tx = cx + dx;
                            int ty = cy + dy;
                            if (!InSafeBounds(tx, ty, width, height)) continue;
                            Tile tile = Main.tile[tx, ty];
                            tile.HasTile = false;
                            tile.WallType = wallType;
                        }
                    }
                }

                // Landing shelf every 8 vertical tiles along steep burrows (prevents free-fall and eases backtracking)
                if (Math.Abs(cy - lastPlatformY) >= 8)
                {
                    lastPlatformY = cy;
                    PlacePlatformSpan(cx - radius + 1, cx + radius - 1, cy + 1, platformStyle, width, height);
                    if (placeClimbingRopes)
                    {
                        PlaceRopeColumn(cx, cy - 8, cy + 2, width, height);
                    }
                }
            }
        }

        #endregion

        #region Shared Tile, Corridor, Underground Monolith & Vault Helpers

        private static Point GetSafeCorridorAnchor(RoomNode node, RoomNode neighbor)
        {
            // Keep corridors clear of the BossArena's central ActiveStoneBlock Altar Seal!
            if (node.Type == RoomType.BossArena)
            {
                int sideX = neighbor.CenterTile.X <= node.CenterTile.X
                    ? node.TileBounds.Left + 7
                    : node.TileBounds.Right - 8;
                return new Point(sideX, node.CenterTile.Y);
            }
            return node.CenterTile;
        }

        private static bool HasOpenCorridorNearCorner(int cornerX, int cornerY, int dirX, int width, int height)
        {
            // Check ceiling above corner and side wall beside corner for any corridor opening
            for (int dx = 0; dx <= 6; dx++)
            {
                int cx = cornerX + dirX * dx;
                if (InSafeBounds(cx, cornerY - 1, width, height) && !Main.tile[cx, cornerY - 1].HasTile)
                    return true;
            }
            int wallX = cornerX - dirX;
            for (int dy = 0; dy <= 6; dy++)
            {
                int cy = cornerY + dy;
                if (InSafeBounds(wallX, cy, width, height) && !Main.tile[wallX, cy].HasTile)
                    return true;
            }
            return false;
        }

        private static void CarveCorbelledCeilingCorners(Rectangle b, ushort tileType, int width, int height)
        {
            if (b.Width < 26 || b.Height < 18)
                return;

            bool leftSafe = !HasOpenCorridorNearCorner(b.Left, b.Top, +1, width, height);
            bool rightSafe = !HasOpenCorridorNearCorner(b.Right - 1, b.Top, -1, width, height);

            for (int step = 0; step < 3; step++)
            {
                int y = b.Top + step;
                int span = 3 - step;
                for (int dx = 0; dx < span; dx++)
                {
                    if (leftSafe)
                    {
                        int lx = b.Left + dx;
                        if (InSafeBounds(lx, y, width, height) && !Main.tile[lx, y].HasTile)
                            PlaceSolidBlock(lx, y, tileType, width, height);
                    }
                    if (rightSafe)
                    {
                        int rx = b.Right - 1 - dx;
                        if (InSafeBounds(rx, y, width, height) && !Main.tile[rx, y].HasTile)
                            PlaceSolidBlock(rx, y, tileType, width, height);
                    }
                }
            }
        }

        private static Rectangle ComputePaddedFillBounds(MapGridGraph graph, int width, int height, int pad)
        {
            int minX = width, minY = height, maxX = 0, maxY = 0;
            foreach (RoomNode n in graph.Nodes)
            {
                if (n.TileBounds.Left < minX) minX = n.TileBounds.Left;
                if (n.TileBounds.Top < minY) minY = n.TileBounds.Top;
                if (n.TileBounds.Right > maxX) maxX = n.TileBounds.Right;
                if (n.TileBounds.Bottom > maxY) maxY = n.TileBounds.Bottom;
            }
            int fx1 = Math.Max(42, minX - pad);
            int fy1 = Math.Max(42, minY - pad);
            int fx2 = Math.Min(width - 43, maxX + pad);
            int fy2 = Math.Min(height - 43, maxY + pad);
            return new Rectangle(fx1, fy1, Math.Max(1, fx2 - fx1 + 1), Math.Max(1, fy2 - fy1 + 1));
        }

        private static void CarveBlueprintRoomsAndCorridors(
            MapGridGraph graph,
            MapProfile profile,
            MapRunContext run,
            int width,
            int height,
            bool forceSolidUnderground = false)
        {
            MapCell[,] blueprint = new MapCell[width, height];

            foreach (RoomNode node in graph.Nodes)
            {
                Rectangle shell = node.TileBounds;
                shell.Inflate(4, 4);
                MapTraversability.FillBounds(shell, MapCell.Shell, blueprint);
            }

            foreach (RoomNode node in graph.Nodes)
            {
                foreach (RoomNode target in node.ConnectedNodes)
                {
                    MapTraversability.MapCorridor(GetSafeCorridorAnchor(node, target), GetSafeCorridorAnchor(target, node), blueprint, true);
                }
            }

            foreach (RoomNode node in graph.Nodes)
            {
                MapTraversability.FillBounds(node.TileBounds, MapCell.Hollow, blueprint);
            }

            HashSet<string> carved = new();
            foreach (RoomNode node in graph.Nodes)
            {
                foreach (RoomNode target in node.ConnectedNodes)
                {
                    int a = node.GetHashCode();
                    int b = target.GetHashCode();
                    string key = a < b ? $"{a}_{b}" : $"{b}_{a}";
                    if (carved.Add(key))
                    {
                        MapTraversability.MapCorridor(GetSafeCorridorAnchor(node, target), GetSafeCorridorAnchor(target, node), blueprint, false);
                    }
                }
            }

            MapTraversability.FinalizeTraversability(graph, blueprint);

            bool solidExterior = forceSolidUnderground
                || profile.SolidExteriorFill
                || run.Activity == EndgameActivityType.LihzahrdTemple;

            Rectangle fillBounds = solidExterior ? ComputePaddedFillBounds(graph, width, height, pad: 110) : Rectangle.Empty;
            WriteBlueprintToWorld(blueprint, profile.TileId, profile.WallId, width, height, solidExterior, fillBounds, profile.PlatformStyle);
        }

        private static void WriteBlueprintToWorld(
            MapCell[,] blueprint,
            ushort floorTile,
            ushort wallTile,
            int width,
            int height,
            bool solidExterior = false,
            Rectangle fillBounds = default,
            int platformStyle = 0)
        {
            for (int x = 42; x < width - 42; x++)
            {
                for (int y = 42; y < height - 42; y++)
                {
                    MapCell cell = blueprint[x, y];
                    Tile tile = Main.tile[x, y];

                    if (cell == MapCell.Void)
                    {
                        if (solidExterior && fillBounds.Contains(x, y))
                        {
                            tile.HasTile = true;
                            tile.TileType = floorTile;
                            tile.WallType = wallTile;
                            tile.IsHalfBlock = false;
                            tile.Slope = SlopeType.Solid;
                            tile.TileFrameX = (short)(18 * (1 + ((x + y) % 3)));
                            tile.TileFrameY = 18;
                        }
                        continue;
                    }

                    tile.WallType = wallTile;
                    switch (cell)
                    {
                        case MapCell.Shell:
                            tile.HasTile = true;
                            tile.TileType = floorTile;
                            tile.IsHalfBlock = false;
                            tile.Slope = SlopeType.Solid;
                            break;
                        case MapCell.Hollow:
                            tile.HasTile = false;
                            break;
                        case MapCell.Rope:
                            tile.HasTile = true;
                            tile.TileType = TileID.Rope;
                            break;
                        case MapCell.Platform:
                            tile.HasTile = true;
                            tile.TileType = TileID.Platforms;
                            tile.TileFrameY = (short)(platformStyle * 18);
                            break;
                    }
                }
            }
        }

        private static void ReframeGraphBounds(MapGridGraph graph, int width, int height, int pad = 10)
        {
            Rectangle bounds = ComputePaddedFillBounds(graph, width, height, pad);
            for (int x = bounds.Left; x < bounds.Right; x++)
            {
                for (int y = bounds.Top; y < bounds.Bottom; y++)
                {
                    if (Main.tile[x, y].HasTile)
                    {
                        WorldGen.SquareTileFrame(x, y, true);
                    }
                }
            }
        }

        private static bool InSafeBounds(int x, int y, int width, int height)
            => x >= 42 && x < width - 42 && y >= 42 && y < height - 42;

        private static void PlaceSolidBlock(int x, int y, ushort tileType, int width, int height)
        {
            if (!InSafeBounds(x, y, width, height)) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = tileType;
            t.IsHalfBlock = false;
            t.Slope = SlopeType.Solid;
        }

        private static void PlaceSolidPaintedBlock(int x, int y, ushort tileType, byte paintColor, int width, int height)
        {
            if (!InSafeBounds(x, y, width, height)) return;
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = tileType;
            t.TileColor = paintColor;
            t.IsHalfBlock = false;
            t.Slope = SlopeType.Solid;
        }

        private static void SetSolidTileIfPresent(int x, int y, ushort tileType, int width, int height)
        {
            if (!InSafeBounds(x, y, width, height)) return;
            Tile t = Main.tile[x, y];
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
            {
                t.TileType = tileType;
            }
        }

        private static void PlacePlatformSpan(int leftX, int rightX, int y, int style, int width, int height)
        {
            for (int x = leftX; x <= rightX; x++)
            {
                PlacePlatformSingle(x, y, style, width, height);
            }
        }

        private static void PlacePlatformSingle(int x, int y, int style, int width, int height)
        {
            if (!InSafeBounds(x, y, width, height)) return;
            Tile t = Main.tile[x, y];
            if (t.HasTile && (t.TileType == TileID.Rope || (Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])))
                return;
            WorldGen.PlaceTile(x, y, TileID.Platforms, mute: true, forced: true, style: style);
        }

        private static void PlaceRopeColumn(int x, int topY, int bottomY, int width, int height)
        {
            for (int y = topY; y <= bottomY; y++)
            {
                if (!InSafeBounds(x, y, width, height)) continue;
                Tile t = Main.tile[x, y];
                if (!t.HasTile || t.TileType == TileID.Platforms)
                {
                    t.HasTile = true;
                    t.TileType = TileID.Rope;
                }
            }
        }

        private static void PlaceTorchSafe(int x, int y, int style, int width, int height)
        {
            if (!InSafeBounds(x, y, width, height)) return;
            if (!Main.tile[x, y].HasTile)
            {
                WorldGen.PlaceTile(x, y, TileID.Torches, mute: true, forced: true, style: style);
            }
        }

        private static void PlaceVaultChestOnPlinth(Rectangle bounds, ushort floorTile, MapProfile profile, UnifiedRandom rng)
        {
            int targetX = bounds.X + (bounds.Width / 4);
            int floorY = bounds.Bottom - 1;

            for (int px = targetX - 2; px <= targetX + 2; px++)
            {
                for (int py = floorY - 1; py <= floorY; py++)
                {
                    Tile pTile = Main.tile[px, py];
                    pTile.HasTile = true;
                    pTile.TileType = floorTile;
                    pTile.IsHalfBlock = false;
                    pTile.Slope = SlopeType.Solid;
                }
            }
            PlaceVaultChestAt(targetX, floorY - 3, profile, rng);
        }

        private static void PlaceVaultChestAt(int targetX, int topY, MapProfile profile, UnifiedRandom rng)
        {
            for (int cx = targetX; cx <= targetX + 1; cx++)
            {
                for (int cy = topY; cy <= topY + 1; cy++)
                {
                    Tile air = Main.tile[cx, cy];
                    air.HasTile = false;
                }
            }

            int chestIndex = WorldGen.PlaceChest(targetX, topY + 1, style: 1);
            if (chestIndex == -1)
            {
                chestIndex = Chest.CreateChest(targetX, topY);
                if (chestIndex != -1)
                {
                    for (int cx = 0; cx < 2; cx++)
                    {
                        for (int cy = 0; cy < 2; cy++)
                        {
                            Tile tile = Main.tile[targetX + cx, topY + cy];
                            tile.HasTile = true;
                            tile.TileType = TileID.Containers;
                            tile.TileFrameX = (short)(1 * 36 + cx * 18);
                            tile.TileFrameY = (short)(cy * 18);
                        }
                    }
                }
            }

            if (chestIndex != -1)
            {
                AtlasSmartLootService.PopulateVaultChest(Main.chest[chestIndex], profile, Main.LocalPlayer, rng);
            }
        }

        #endregion
    }
}
