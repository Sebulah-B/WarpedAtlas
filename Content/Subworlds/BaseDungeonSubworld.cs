using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using Terraria.GameContent.Generation;
using SubworldLibrary;
using WarpedAtlas.Content.NPCs;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Content.NPCs.Endgame;

namespace WarpedAtlas.Content.Subworlds
{
    public class BaseDungeonSubworld : Subworld
    {
        public override int Width => 4200;
        public override int Height => 1200;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => false;

        public static int CurrentMapTier = 1;
        public static MapProfile ActiveProfile;
        public static int CurrentZoneIndex = 1;
        
        public static int TotalMonstersSpawned = 0;
        public static int RequiredKillCount = 0;

        public static int GateWallX = 0;
        public static int GateFloorY = 0;
        public static bool GateHasOpened = false;
        public static bool BossSummoned = false;
        public static int GracePeriodTimer = 0;
        public static Terraria.Utilities.UnifiedRandom MapRNG;

        // Store carved playspace bounds for strict runtime mob containment
        public static readonly List<Rectangle> CarvedRoomBounds = new List<Rectangle>();
        public static Rectangle DungeonBoundingBox = Rectangle.Empty;
        public static Rectangle OpenSkyPlayBounds = Rectangle.Empty;

        // Store the penultimate room coordinates for boss respawns
        public static int PenultimateRoomX = 0;
        public static int PenultimateRoomY = 0;

        public override List<GenPass> Tasks => new List<GenPass>()
        {
            new PassLegacy("Generating Map", (progress, configuration) => {

                MapRNG = new Terraria.Utilities.UnifiedRandom(System.Environment.TickCount);

                if (ActiveProfile == null) ActiveProfile = new DungeonProfile();

                if (EndgameRunManager.ActiveRun == null)
                {
                    EndgameRunManager.BeginRun(MapRunContext.CreateCampaignDefault(ActiveProfile, CurrentMapTier, CurrentZoneIndex));
                }
                MapRunContext run = EndgameRunManager.ActiveRun;

                MapTraversability.DroppedLootTracker.Clear();
                CarvedRoomBounds.Clear();
                DungeonBoundingBox = Rectangle.Empty;
                OpenSkyPlayBounds = Rectangle.Empty;

                progress.Message = $"Carving {ActiveProfile.DisplayName} (Tier {run.MapTier})...";

                ushort floorPalette = ActiveProfile.TileId;
                ushort wallPalette = ActiveProfile.WallId;

                int originX = 200;
                int originY = Height / 2;

                GateHasOpened = false;
                BossSummoned = false;

                MapGridGraph graph;
                bool handledByActGen = ActLayoutGenerators.HandlesDirectly(ActiveProfile.LayoutStyle);

                if (handledByActGen)
                {
                    graph = ActLayoutGenerators.Generate(ActiveProfile.LayoutStyle, ActiveProfile, run, Width, Height, MapRNG);
                }
                else
                {
                    graph = MapGridGraph.BuildGraph(originX, originY);
                }

                int minX = Width;
                int minY = Height;
                int maxX = 0;
                int maxY = 0;

                foreach (var node in graph.Nodes)
                {
                    CarvedRoomBounds.Add(node.TileBounds);
                    if (node.TileBounds.Left < minX) minX = node.TileBounds.Left;
                    if (node.TileBounds.Top < minY) minY = node.TileBounds.Top;
                    if (node.TileBounds.Right > maxX) maxX = node.TileBounds.Right;
                    if (node.TileBounds.Bottom > maxY) maxY = node.TileBounds.Bottom;
                }

                DungeonBoundingBox = new Rectangle(
                    Math.Max(42, minX - 2),
                    Math.Max(42, minY - 2),
                    Math.Min(Width - 84, maxX - minX + 4),
                    Math.Min(Height - 84, maxY - minY + 4)
                );

                if (ActiveProfile.OpenSky)
                {
                    // Safely push surface/rock layers below the archipelago (and safely above Underworld at Y=1000)
                    // so Open-Sky Acts render crisp daylight sky & clouds instead of underground dirt!
                    Main.worldSurface = 880.0;
                    Main.rockLayer = 940.0;

                    int ox1 = Math.Max(50, minX - 22);
                    int oy1 = Math.Max(50, minY - 36);
                    int ox2 = Math.Min(Width - 51, maxX + 22);
                    int oy2 = Math.Min(Height - 51, maxY + 22);
                    OpenSkyPlayBounds = new Rectangle(ox1, oy1, Math.Max(10, ox2 - ox1), Math.Max(10, oy2 - oy1));
                }

                if (!handledByActGen)
                {
                    MapCell[,] blueprint = new MapCell[Width, Height];

                    foreach (var node in graph.Nodes) {
                        Rectangle shell = node.TileBounds;
                        shell.Inflate(4, 4);
                        MapTraversability.FillBounds(shell, MapCell.Shell, blueprint);
                    }

                    foreach (var node in graph.Nodes) {
                        foreach (var target in node.ConnectedNodes) {
                            MapTraversability.MapCorridor(node.CenterTile, target.CenterTile, blueprint, true);
                        }
                    }

                    foreach (var node in graph.Nodes) {
                        MapTraversability.FillBounds(node.TileBounds, MapCell.Hollow, blueprint);
                    }

                    HashSet<string> carved = new HashSet<string>();
                    foreach (var node in graph.Nodes) {
                        foreach (var target in node.ConnectedNodes) {
                            string key = node.GetHashCode() < target.GetHashCode() ? $"{node.GetHashCode()}_{target.GetHashCode()}" : $"{target.GetHashCode()}_{node.GetHashCode()}";
                            if (!carved.Contains(key)) {
                                carved.Add(key);
                                MapTraversability.MapCorridor(node.CenterTile, target.CenterTile, blueprint, false);
                            }
                        }
                    }

                    MapTraversability.FinalizeTraversability(graph, blueprint);

                    bool isPostAct8Temple = run.Activity == EndgameActivityType.LihzahrdTemple
                        || (run.Activity != EndgameActivityType.Campaign && run.MapTier > 8);
                    bool solidExterior = ActiveProfile.SolidExteriorFill && isPostAct8Temple;
                    Rectangle fillBounds = Rectangle.Empty;

                    if (solidExterior)
                    {
                        const int sightPadding = 120;
                        int fx1 = Math.Max(42, minX - sightPadding);
                        int fy1 = Math.Max(42, minY - sightPadding);
                        int fx2 = Math.Min(Width - 43, maxX + sightPadding);
                        int fy2 = Math.Min(Height - 43, maxY + sightPadding);
                        fillBounds = new Rectangle(fx1, fy1, fx2 - fx1 + 1, fy2 - fy1 + 1);
                    }

                    for (int x = 42; x < Width - 42; x++) {
                        for (int y = 42; y < Height - 42; y++) {
                            MapCell cell = blueprint[x, y];
                            Tile tile = Main.tile[x, y];

                            if (cell == MapCell.Void)
                            {
                                if (solidExterior && fillBounds.Contains(x, y))
                                {
                                    tile.HasTile = true;
                                    tile.TileType = floorPalette;
                                    tile.WallType = wallPalette;
                                    tile.IsHalfBlock = false;
                                    tile.Slope = SlopeType.Solid;
                                    tile.TileFrameX = (short)(18 * (1 + ((x + y) % 3)));
                                    tile.TileFrameY = 18;
                                }
                                continue;
                            }

                            tile.WallType = wallPalette;

                            switch (cell) {
                                case MapCell.Shell:
                                    tile.HasTile = true;
                                    tile.TileType = floorPalette;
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
                                    break;
                            }
                        }
                    }

                    for (int x = 42; x < Width - 42; x++) {
                        for (int y = 42; y < Height - 42; y++) {
                            if (blueprint[x, y] != MapCell.Void) {
                                WorldGen.SquareTileFrame(x, y, true);
                            }
                        }
                    }

                    foreach (var node in graph.Nodes) {
                        MapTraversability.BuildProceduralInterior(node.TileBounds, node.Type, floorPalette, wallPalette);

                        if (node.Type != RoomType.Entrance && node.Type != RoomType.BossArena) {
                            bool isTrapVault = node.Encounter == "DeadEndTrapVault";
                            EndgameTrapAndEncounterInjector.InjectTrapsInRoom(node.TileBounds, run.TrapDensity, run.MapTier, MapRNG, isTrapVault);
                        }
                    }
                }

                RoomNode entrance = graph.EntranceNode;
                Main.spawnTileX = entrance.CenterTile.X;
                Main.spawnTileY = entrance.TileBounds.Bottom - 3;

                RoomNode bossNode = graph.BossNode;

                if (bossNode.ConnectedNodes.Count > 0) {
                    RoomNode penultimate = bossNode.ConnectedNodes[0];
                    PenultimateRoomX = penultimate.CenterTile.X;
                    PenultimateRoomY = penultimate.TileBounds.Bottom - 3;
                } else {
                    PenultimateRoomX = entrance.CenterTile.X;
                    PenultimateRoomY = entrance.TileBounds.Bottom - 3;
                }

                int altarX = bossNode.CenterTile.X;
                int altarY = Math.Max(bossNode.TileBounds.Top + 9, bossNode.TileBounds.Bottom - 6);

                // Clear any stray ropes passing above the Boss Altar seal box
                for (int rx = altarX - 4; rx <= altarX + 4; rx++) {
                    for (int ry = bossNode.TileBounds.Top; ry < altarY - 5; ry++) {
                        Tile t = Main.tile[rx, ry];
                        if (t.HasTile && t.TileType == TileID.Rope) {
                            t.HasTile = false;
                        }
                    }
                }

                // 1. Build the Pedestal
                for (int px = altarX - 3; px <= altarX + 3; px++) {
                    for (int py = altarY; py <= altarY + 1; py++) {
                        Tile floorTile = Main.tile[px, py];
                        floorTile.HasTile = true;
                        floorTile.TileType = floorPalette;
                        floorTile.IsHalfBlock = false;
                        floorTile.Slope = SlopeType.Solid;
                    }
                }
                for (int px = altarX - 3; px <= altarX + 3; px++) {
                    for (int py = altarY; py <= altarY + 1; py++) {
                        WorldGen.SquareTileFrame(px, py, true);
                    }
                }

                // 2. Drop the Rope
                for (int py = altarY + 2; py < bossNode.TileBounds.Bottom; py++) {
                    Tile rope = Main.tile[altarX, py];
                    if (!rope.HasTile) {
                        rope.HasTile = true;
                        rope.TileType = TileID.Rope;
                    }
                }

                // 3. Build the ActiveStoneBlock Box Seal
                GateWallX = altarX;
                GateFloorY = altarY;
                for (int gx = altarX - 4; gx <= altarX + 4; gx++) {
                    for (int gy = altarY - 5; gy <= altarY + 1; gy++) {
                        if (gx == altarX - 4 || gx == altarX + 4 || gy == altarY - 5 || gy == altarY + 1) {
                            if (gy == altarY + 1 && gx >= altarX - 3 && gx <= altarX + 3) continue;

                            Tile tile = Main.tile[gx, gy];
                            tile.HasTile = true;
                            tile.TileType = TileID.ActiveStoneBlock;
                        }
                    }
                }

                for (int gx = altarX - 4; gx <= altarX + 4; gx++) {
                    for (int gy = altarY - 5; gy <= altarY + 1; gy++) {
                        if (gx == altarX - 4 || gx == altarX + 4 || gy == altarY - 5 || gy == altarY + 1) {
                            WorldGen.SquareTileFrame(gx, gy, true);
                        }
                    }
                }

                // 4. Clear the 3x4 cavity needed for the Altar
                for (int cx = altarX - 3; cx <= altarX + 3; cx++) {
                    for (int cy = altarY - 4; cy <= altarY - 1; cy++) {
                        Tile clearTile = Main.tile[cx, cy];
                        clearTile.HasTile = false;
                    }
                }

                // 5. Altar Injection
                bool altarPlaced = WorldGen.PlaceObject(altarX, altarY - 1, ModContent.TileType<Tiles.MapAltarTile>(), mute: true);

                if (!altarPlaced) {
                    ushort altarType = (ushort)ModContent.TileType<Tiles.MapAltarTile>();
                    for (int x = 0; x < 3; x++) {
                        for (int y = 0; y < 4; y++) {
                            Tile tile = Main.tile[altarX - 1 + x, altarY - 4 + y];
                            tile.HasTile = true;
                            tile.TileType = altarType;
                            tile.TileFrameX = (short)(x * 18);
                            tile.TileFrameY = (short)(y * 18);
                        }
                    }
                }

                global::WarpedAtlas.Common.Systems.TonalliForgeSystem.TrySpawnMapBraziers(graph.Nodes, CurrentMapTier, CurrentZoneIndex);

                // 6. DUNGEON MOB SPAWNING, DEAD-ENDS, EXILES & MINI-BOSSES
                int monstersSpawned = 0;
                int exilesRemaining = run.GuaranteedExileCount;
                var spawnSource = new EntitySource_WorldGen();

                foreach (var node in graph.Nodes) {
                    if (node.Type == RoomType.Entrance) continue;

                    if (node.Encounter == "Escalation") {
                        Rectangle anchorBounds = node.WaterSurfaceY > 0
                            ? new Rectangle(node.TileBounds.X, node.TileBounds.Y, node.TileBounds.Width, Math.Max(8, node.WaterSurfaceY - node.TileBounds.Y - 1))
                            : node.TileBounds;
                        Vector2 anchorPos = FindOpenFloorInRoom(anchorBounds, MapRNG);
                        NPC.NewNPC(spawnSource, (int)anchorPos.X, (int)anchorPos.Y, ModContent.NPCType<EscalationAnchorNPC>());
                    }

                    if (node.Encounter == "DeadEndTrapVault") {
                        EndgameTrapAndEncounterInjector.SpawnVaultCurrencyCache(node.TileBounds, run.MapTier, run.LootQuantityMultiplier, MapRNG);
                    }

                    if (node.Encounter == "DeadEndExileAmbush") {
                        int exileIdx = EndgameExileFactory.SpawnExileInRoom(spawnSource, node.TileBounds, run.MapTier + 1, MapRNG);
                        if (exileIdx >= 0) {
                            monstersSpawned++;
                            exilesRemaining = Math.Max(0, exilesRemaining - 1);
                        }
                    }

                    // Spawn aquatic monsters directly inside deep Flooded Cenote water basins (Act 3)
                    if (node.WaterSurfaceY > 0 && ActiveProfile.AquaticEnemyPool != null && ActiveProfile.AquaticEnemyPool.Count > 0) {
                        int waterMobCount = Math.Clamp((int)Math.Round(MapRNG.Next(4, 7) * run.PackSizeMultiplier), 3, 10);
                        for (int w = 0; w < waterMobCount; w++) {
                            int aqType = ActiveProfile.AquaticEnemyPool[MapRNG.Next(ActiveProfile.AquaticEnemyPool.Count)];
                            int wx = MapRNG.Next(node.TileBounds.Left + 6, Math.Max(node.TileBounds.Left + 7, node.TileBounds.Right - 6));
                            int wy = MapRNG.Next(node.WaterSurfaceY + 3, Math.Max(node.WaterSurfaceY + 4, node.TileBounds.Bottom - 2));
                            int aqIdx = NPC.NewNPC(spawnSource, wx * 16, wy * 16, aqType);
                            if (aqIdx >= 0 && aqIdx < Main.maxNPCs) {
                                Main.npc[aqIdx].netUpdate = true;
                                monstersSpawned++;
                            }
                        }
                    }

                    Rectangle dryMobBounds = node.WaterSurfaceY > 0
                        ? new Rectangle(node.TileBounds.X, node.TileBounds.Y, node.TileBounds.Width, Math.Max(8, node.WaterSurfaceY - node.TileBounds.Y - 1))
                        : node.TileBounds;

                    int baseMobs = node.StyleTag == "GrandCourtyard" ? MapRNG.Next(9, 13) : MapRNG.Next(6, 11);
                    int mobsInThisRoom = Math.Clamp((int)Math.Round(baseMobs * run.PackSizeMultiplier), 4, 22);
                    bool promotedMiniBoss = false;

                    for (int m = 0; m < mobsInThisRoom; m++) {
                        int npcType = ActiveProfile.EnemyPool[MapRNG.Next(ActiveProfile.EnemyPool.Count)];
                        bool hasSample = ContentSamples.NpcsByNetId.TryGetValue(npcType, out NPC sample);

                        if (npcType == NPCID.SkeletronPrime || (hasSample && sample.boss))
                            continue;

                        if (hasSample && sample.aiStyle == 13)
                        {
                            if (TrySpawnEdgeTetheredNPC(spawnSource, node.TileBounds, npcType))
                            {
                                monstersSpawned++;
                            }
                            continue;
                        }

                        Vector2 spawnPos = (hasSample && sample.noGravity)
                            ? FindOpenAirInRoom(dryMobBounds, MapRNG)
                            : FindOpenFloorInRoom(dryMobBounds, MapRNG);

                        int npcIndex = NPC.NewNPC(spawnSource, (int)spawnPos.X, (int)spawnPos.Y, npcType);
                        if (npcIndex >= 0 && npcIndex < Main.maxNPCs) {
                            NPC spawned = Main.npc[npcIndex];
                            if (hasSample && sample.noGravity)
                                spawned.Center = spawnPos;
                            else
                                spawned.Bottom = spawnPos;

                            if (node.Encounter == "MiniBoss" && !promotedMiniBoss && spawned.TryGetGlobalNPC(out AtlasMonsterRarityGlobalNPC rarityNpc))
                            {
                                rarityNpc.PromoteToMiniBoss(spawned, run.MapTier);
                                promotedMiniBoss = true;
                            }

                            spawned.netUpdate = true;
                            monstersSpawned++;
                        }
                    }

                    if (exilesRemaining > 0 && node.Type == RoomType.Standard && !node.IsDeadEnd && MapRNG.NextBool(3)) {
                        int exileIdx = EndgameExileFactory.SpawnExileInRoom(spawnSource, node.TileBounds, run.MapTier, MapRNG);
                        if (exileIdx >= 0) {
                            monstersSpawned++;
                            exilesRemaining--;
                        }
                    }
                }

                CursedReliquarySpawnerHelper.PopulateDungeonReliquaries(graph.Nodes, run, MapRNG);
                TotalMonstersSpawned = monstersSpawned;
                RequiredKillCount = (int)(TotalMonstersSpawned * 0.70f);
            })
        };

        public static Vector2 FindOpenFloorInRoom(Rectangle bounds, Terraria.Utilities.UnifiedRandom rng)
        {
            for (int attempt = 0; attempt < 24; attempt++)
            {
                int x = rng.Next(bounds.Left + 3, Math.Max(bounds.Left + 4, bounds.Right - 3));
                for (int y = bounds.Bottom - 2; y >= bounds.Top + 5; y--)
                {
                    if (IsOpenPlayTile(x, y) && IsOpenPlayTile(x, y - 1) && IsOpenPlayTile(x, y - 2) && IsSupportTile(x, y + 1))
                    {
                        return new Vector2(x * 16f + 8f, (y + 1) * 16f);
                    }
                }
            }
            return new Vector2(bounds.Center.X * 16f, (bounds.Bottom - 2) * 16f);
        }

        public static Vector2 FindOpenAirInRoom(Rectangle bounds, Terraria.Utilities.UnifiedRandom rng)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int x = rng.Next(bounds.Left + 4, Math.Max(bounds.Left + 5, bounds.Right - 4));
                int y = rng.Next(bounds.Top + 4, Math.Max(bounds.Top + 5, bounds.Bottom - 4));
                if (IsOpenPlayTile(x, y) && IsOpenPlayTile(x + 1, y) && IsOpenPlayTile(x - 1, y) && IsOpenPlayTile(x, y - 1))
                {
                    return new Vector2(x * 16f + 8f, y * 16f + 8f);
                }
            }
            return new Vector2(bounds.Center.X * 16f, bounds.Center.Y * 16f);
        }

        public static bool IsInsideCarvedPlayspace(Vector2 worldPos)
        {
            int tx = (int)(worldPos.X / 16f);
            int ty = (int)(worldPos.Y / 16f);

            if (tx < 5 || tx >= Main.maxTilesX - 5 || ty < 5 || ty >= Main.maxTilesY - 5)
                return false;

            bool openSky = ActiveProfile != null && ActiveProfile.OpenSky;

            if (openSky)
            {
                if (!OpenSkyPlayBounds.IsEmpty && !OpenSkyPlayBounds.Contains(tx, ty))
                    return false;

                Tile ot = Main.tile[tx, ty];
                if (ot.HasTile && Main.tileSolid[ot.TileType] && !Main.tileSolidTop[ot.TileType])
                    return false;

                return true;
            }

            if (!DungeonBoundingBox.IsEmpty && !DungeonBoundingBox.Contains(tx, ty))
                return false;

            Tile t = Main.tile[tx, ty];
            if (t.WallType == 0)
                return false;

            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
                return false;

            return true;
        }

        public static Vector2 FindNearestSafeRoomFloor(Vector2 worldPos)
        {
            if (CarvedRoomBounds.Count == 0)
                return new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f);

            Rectangle bestRoom = CarvedRoomBounds[0];
            float bestDistSq = float.MaxValue;

            foreach (Rectangle room in CarvedRoomBounds)
            {
                Vector2 center = new Vector2(room.Center.X * 16f, room.Center.Y * 16f);
                float dSq = Vector2.DistanceSquared(worldPos, center);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestRoom = room;
                }
            }

            return FindOpenFloorInRoom(bestRoom, Main.rand);
        }

        private static bool IsOpenPlayTile(int x, int y)
        {
            if (x < 5 || x >= Main.maxTilesX - 5 || y < 5 || y >= Main.maxTilesY - 5)
                return false;

            Tile t = Main.tile[x, y];
            return !t.HasTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType];
        }

        private static bool IsSupportTile(int x, int y)
        {
            if (x < 5 || x >= Main.maxTilesX - 5 || y < 5 || y >= Main.maxTilesY - 5)
                return false;

            Tile t = Main.tile[x, y];
            return t.HasTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]);
        }

        private static bool TrySpawnEdgeTetheredNPC(IEntitySource source, Rectangle bounds, int npcType)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int edgeRoll = MapRNG.Next(5);
                int anchorX = 0;
                int anchorY = 0;
                Vector2 inwardOffset = Vector2.Zero;
                bool foundAnchor = false;

                if (edgeRoll <= 1)
                {
                    int testX = MapRNG.Next(bounds.Left + 2, bounds.Right - 2);
                    for (int dy = 1; dy >= -3; dy--)
                    {
                        int checkY = bounds.Top + dy;
                        if (IsSolidDungeonEdge(testX, checkY) && IsOpenInterior(testX, checkY + 1) && IsOpenInterior(testX, checkY + 2))
                        {
                            anchorX = testX;
                            anchorY = checkY;
                            inwardOffset = new Vector2(0f, 36f);
                            foundAnchor = true;
                            break;
                        }
                    }
                }
                else if (edgeRoll == 2)
                {
                    int testY = MapRNG.Next(bounds.Top + 2, bounds.Bottom - 2);
                    for (int dx = 1; dx >= -3; dx--)
                    {
                        int checkX = bounds.Left + dx;
                        if (IsSolidDungeonEdge(checkX, testY) && IsOpenInterior(checkX + 1, testY) && IsOpenInterior(checkX + 2, testY))
                        {
                            anchorX = checkX;
                            anchorY = testY;
                            inwardOffset = new Vector2(36f, 0f);
                            foundAnchor = true;
                            break;
                        }
                    }
                }
                else if (edgeRoll == 3)
                {
                    int testY = MapRNG.Next(bounds.Top + 2, bounds.Bottom - 2);
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int checkX = bounds.Right + dx;
                        if (IsSolidDungeonEdge(checkX, testY) && IsOpenInterior(checkX - 1, testY) && IsOpenInterior(checkX - 2, testY))
                        {
                            anchorX = checkX;
                            anchorY = testY;
                            inwardOffset = new Vector2(-36f, 0f);
                            foundAnchor = true;
                            break;
                        }
                    }
                }
                else
                {
                    int testX = MapRNG.Next(bounds.Left + 2, bounds.Right - 2);
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        int checkY = bounds.Bottom + dy;
                        if (IsSolidDungeonEdge(testX, checkY) && IsOpenInterior(testX, checkY - 1) && IsOpenInterior(testX, checkY - 2))
                        {
                            anchorX = testX;
                            anchorY = checkY;
                            inwardOffset = new Vector2(0f, -36f);
                            foundAnchor = true;
                            break;
                        }
                    }
                }

                if (!foundAnchor)
                    continue;

                Vector2 spawnPos = new Vector2(anchorX * 16 + 8, anchorY * 16 + 8) + inwardOffset;
                int idx = NPC.NewNPC(source, (int)spawnPos.X, (int)spawnPos.Y, npcType, ai0: anchorX, ai1: anchorY);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    NPC npc = Main.npc[idx];
                    npc.Center = spawnPos;
                    npc.ai[0] = anchorX;
                    npc.ai[1] = anchorY;
                    npc.netUpdate = true;
                    return true;
                }
            }

            return false;
        }

        private static bool IsSolidDungeonEdge(int tileX, int tileY)
        {
            if (tileX < 5 || tileX >= Main.maxTilesX - 5 || tileY < 5 || tileY >= Main.maxTilesY - 5)
                return false;

            Tile t = Main.tile[tileX, tileY];
            return t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
        }

        private static bool IsOpenInterior(int tileX, int tileY)
        {
            if (tileX < 5 || tileX >= Main.maxTilesX - 5 || tileY < 5 || tileY >= Main.maxTilesY - 5)
                return false;

            Tile t = Main.tile[tileX, tileY];
            return t.WallType > 0 && (!t.HasTile || !Main.tileSolid[t.TileType]);
        }

        public static int CurrentPressureLevel = 0;

        public override void OnEnter() {
            GracePeriodTimer = 600;
            DungeonAggroControl.ResetGraceState();
            GateHasOpened = false;
            BossSummoned = false;
            CurrentPressureLevel = 0;
            WorldGen.spawnHardBoss = 0;

            string name = ActiveProfile != null ? ActiveProfile.DisplayName : "Map Area";
            MapRunContext run = EndgameRunManager.ActiveRun;
            if (run != null && run.Activity == EndgameActivityType.EndgameMap)
            {
                Main.NewText($"[c/ffd700:Entered Endgame {name} — Tier {run.MapTier} (M-Lvl {run.MonsterLevel} | Qty {(int)(run.LootQuantityMultiplier * 100)}%)]", 255, 255, 255);
                foreach (MapModifier mod in run.Modifiers)
                {
                    Main.NewText($"  • [c/88ccff:{mod.DisplayName}]: {mod.Description}", 220, 220, 220);
                }
            }
            else
            {
                Main.NewText($"[c/ff5555:Entered {name} (Tier {CurrentMapTier})]", 255, 255, 255);
            }
        }

        public override void OnExit() {
            GracePeriodTimer = 0;
            DungeonAggroControl.ResetGraceState();
            EndgameRunManager.ClearRun();
            CarvedRoomBounds.Clear();
            DungeonBoundingBox = Rectangle.Empty;
            ActiveProfile = null;
            CurrentMapTier = 1;
            CurrentZoneIndex = 1;
            TotalMonstersSpawned = 0;
            RequiredKillCount = 0;
            PenultimateRoomX = 0;
            PenultimateRoomY = 0;
            CurrentPressureLevel = 0;
        }

        public override void Update() {
            Main.dayTime = true;
            Main.time = 27000.0;
            Main.bloodMoon = false;
            Main.eclipse = false;
            Main.invasionType = 0;
            WorldGen.spawnHardBoss = 0;
        }
    }

    public class DungeonSpawnContainmentNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        private Vector2 _lastValidCenter;
        private bool _hasValidCenter;
        private int _checkTick;

        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            if (BaseDungeonSubworld.ActiveProfile != null || EndgameRunManager.IsEndgameActive || SubworldSystem.IsActive<TempleRoomSubworld>() || SubworldSystem.IsActive<UnderworldSmithySubworld>())
            {
                spawnRate = 0;
                maxSpawns = 0;
            }
        }

        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            if (BaseDungeonSubworld.ActiveProfile != null || EndgameRunManager.IsEndgameActive || SubworldSystem.IsActive<TempleRoomSubworld>() || SubworldSystem.IsActive<UnderworldSmithySubworld>())
            {
                pool.Clear();
            }
        }

        public override void OnSpawn(NPC npc, IEntitySource source)
        {
            if (npc.friendly || npc.CountsAsACritter || npc.dontTakeDamage)
                return;

            // 1. Strict Temple Chamber Containment
            if (SubworldSystem.IsActive<TempleRoomSubworld>())
            {
                ClampNPCToTempleChamber(npc);
                _lastValidCenter = npc.Center;
                _hasValidCenter = true;
                return;
            }

            if (!SubworldSystem.IsActive<BaseDungeonSubworld>() || BaseDungeonSubworld.ActiveProfile == null || npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type])
                return;

            int tileX = (int)(npc.Center.X / 16f);
            int tileY = (int)(npc.Center.Y / 16f);

            if (!BaseDungeonSubworld.IsInsideCarvedPlayspace(npc.Center))
            {
                Vector2 safeFloor = BaseDungeonSubworld.FindNearestSafeRoomFloor(npc.Center);
                npc.Bottom = safeFloor;
                npc.velocity = Vector2.Zero;
                tileX = (int)(npc.Center.X / 16f);
                tileY = (int)(npc.Center.Y / 16f);
            }

            if (npc.aiStyle == 13 && (npc.ai[0] == 0f || npc.ai[1] == 0f))
            {
                AnchorTetheredNPCToNearestEdge(npc, tileX, tileY);
            }

            if (npc.ModNPC is CursedReliquaryNPC)
            {
                _lastValidCenter = npc.Center;
                _hasValidCenter = true;
                return;
            }

            _lastValidCenter = npc.Center;
            _hasValidCenter = true;
            npc.netUpdate = true;
        }

        public override void PostAI(NPC npc)
        {
            if (!npc.active || npc.friendly || npc.CountsAsACritter || npc.dontTakeDamage)
                return;

            // 1. Continuous containment inside Step 4 Temple Chambers (applies to mobs, Exiles, Mini-Bosses & Solar Deity)
            if (SubworldSystem.IsActive<TempleRoomSubworld>())
            {
                ClampNPCToTempleChamber(npc);
                return;
            }

            // 2. Continuous containment inside BaseDungeonSubworld (prevents solid-exterior escapes)
            if (!SubworldSystem.IsActive<BaseDungeonSubworld>() || BaseDungeonSubworld.ActiveProfile == null || npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type])
                return;

            _checkTick++;
            if (!npc.noTileCollide && _checkTick % 4 != 0)
                return;

            if (BaseDungeonSubworld.IsInsideCarvedPlayspace(npc.Center))
            {
                _lastValidCenter = npc.Center;
                _hasValidCenter = true;
                return;
            }

            if (npc.ModNPC is CursedReliquaryNPC rel && rel.State == 0)
                return;

            // Mob clipped into solid exterior brick or exited carved space — snap it back inside cleanly
            if (_hasValidCenter && BaseDungeonSubworld.IsInsideCarvedPlayspace(_lastValidCenter))
            {
                npc.Center = _lastValidCenter;
            }
            else
            {
                npc.Bottom = BaseDungeonSubworld.FindNearestSafeRoomFloor(npc.Center);
                _lastValidCenter = npc.Center;
                _hasValidCenter = true;
            }

            npc.velocity *= -0.35f;
            npc.netUpdate = true;
        }

        private void ClampNPCToTempleChamber(NPC npc)
        {
            // Keep Temple Bosses (Mini-Bosses & Solar Deity) locked inside the Grand Sanctum arena
            if (npc.boss)
            {
                Rectangle room = TempleRoomSubworld.ChamberBounds;
                if (room.IsEmpty)
                    return;

                float minX = (room.Left + 1) * 16f + npc.width * 0.5f;
                float maxX = (room.Right - 1) * 16f - npc.width * 0.5f;
                float minY = (room.Top + 1) * 16f + npc.height * 0.5f;
                float maxY = (room.Bottom - 1) * 16f - npc.height * 0.5f;

                if (minX > maxX) minX = maxX = room.Center.X * 16f;
                if (minY > maxY) minY = maxY = room.Center.Y * 16f;

                Vector2 center = npc.Center;
                bool clamped = false;

                if (center.X < minX) { center.X = minX; npc.velocity.X = Math.Abs(npc.velocity.X) * 0.5f; clamped = true; }
                else if (center.X > maxX) { center.X = maxX; npc.velocity.X = -Math.Abs(npc.velocity.X) * 0.5f; clamped = true; }

                if (center.Y < minY) { center.Y = minY; npc.velocity.Y = Math.Abs(npc.velocity.Y) * 0.5f; clamped = true; }
                else if (center.Y > maxY) { center.Y = maxY; npc.velocity.Y = -Math.Abs(npc.velocity.Y) * 0.5f; clamped = true; }

                if (clamped)
                {
                    npc.Center = center;
                    npc.netUpdate = true;
                }
                return;
            }

            // Regular Wing Guardians & Exiles: free to roam all carved rooms & corridors, never into solid brick
            if (TempleRoomSubworld.IsInsideWingPlayspace(npc.Center))
            {
                _lastValidCenter = npc.Center;
                _hasValidCenter = true;
                return;
            }

            if (_hasValidCenter && TempleRoomSubworld.IsInsideWingPlayspace(_lastValidCenter))
            {
                npc.Center = _lastValidCenter;
            }
            else
            {
                npc.Bottom = TempleRoomSubworld.FindNearestSafeWingFloor(npc.Center);
                _lastValidCenter = npc.Center;
                _hasValidCenter = true;
            }

            npc.velocity *= -0.35f;
            npc.netUpdate = true;
        }

        private static void AnchorTetheredNPCToNearestEdge(NPC npc, int startX, int startY)
        {
            Point[] dirs =
            {
                new Point(0, -1),
                new Point(-1, 0),
                new Point(1, 0),
                new Point(0, 1)
            };

            int bestDist = int.MaxValue;
            Point bestAnchor = Point.Zero;
            Point bestDir = Point.Zero;

            foreach (Point dir in dirs)
            {
                for (int step = 1; step <= 32; step++)
                {
                    int cx = startX + dir.X * step;
                    int cy = startY + dir.Y * step;

                    if (cx < 5 || cx >= Main.maxTilesX - 5 || cy < 5 || cy >= Main.maxTilesY - 5)
                        break;

                    Tile t = Main.tile[cx, cy];
                    if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
                    {
                        if (step < bestDist)
                        {
                            bestDist = step;
                            bestAnchor = new Point(cx, cy);
                            bestDir = dir;
                        }
                        break;
                    }
                }
            }

            if (bestDist < int.MaxValue)
            {
                npc.ai[0] = bestAnchor.X;
                npc.ai[1] = bestAnchor.Y;
                npc.Center = new Vector2(bestAnchor.X * 16 + 8, bestAnchor.Y * 16 + 8) - new Vector2(bestDir.X * 36f, bestDir.Y * 36f);
                npc.velocity = Vector2.Zero;
            }
        }
    }
}