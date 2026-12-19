using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Systems.Loot;

namespace WarpedAtlas.Content.Subworlds
{
    public enum MapCell : byte
    {
        Void = 0,
        Shell = 1,
        Hollow = 2,
        Rope = 3,
        Platform = 4
    }

    public static class MapTraversability
    {
        public const int CorridorWidth = 6;
        public const int CorridorHeight = 6;

        public static HashSet<int> DroppedLootTracker => AtlasSmartLootService.DroppedLootTracker;

        public static void MapCorridor(Point start, Point end, MapCell[,] blueprint, bool isShell)
        {
            int width = isShell ? CorridorWidth + 4 : CorridorWidth;
            int height = isShell ? CorridorHeight + 4 : CorridorHeight;
            MapCell cellType = isShell ? MapCell.Shell : MapCell.Hollow;

            int currentX = start.X;
            int currentY = start.Y;

            int stepX = start.X < end.X ? 1 : -1;
            while (currentX != end.X)
            {
                FillCentered(currentX, currentY, width, height, cellType, blueprint);
                currentX += stepX;
            }

            int stepY = start.Y < end.Y ? 1 : -1;
            int vertStepCount = 0;
            while (currentY != end.Y)
            {
                FillCentered(currentX, currentY, width, height, cellType, blueprint);
                if (!isShell)
                {
                    if (currentX >= 0 && currentX < blueprint.GetLength(0) && currentY >= 0 && currentY < blueprint.GetLength(1))
                    {
                        blueprint[currentX, currentY] = MapCell.Rope;
                    }

                    // Staggered landing platform shelves every 8 tiles along vertical shafts
                    if (vertStepCount > 0 && vertStepCount % 8 == 0)
                    {
                        int halfW = CorridorWidth / 2;
                        for (int px = currentX - halfW; px <= currentX + halfW; px++)
                        {
                            if (px == currentX) continue; // Keep center climb rope unobstructed
                            if (px >= 0 && px < blueprint.GetLength(0) && currentY >= 0 && currentY < blueprint.GetLength(1))
                            {
                                if (blueprint[px, currentY] == MapCell.Hollow)
                                    blueprint[px, currentY] = MapCell.Platform;
                            }
                        }
                    }
                    vertStepCount++;
                }
                currentY += stepY;
            }

            FillCentered(end.X, end.Y, width, height, cellType, blueprint);
        }

        public static void FillCentered(int x, int y, int width, int height, MapCell cellType, MapCell[,] blueprint)
        {
            int halfWidth = width / 2;
            int halfHeight = height / 2;
            for (int cx = x - halfWidth; cx <= x + halfWidth; cx++)
            {
                for (int cy = y - halfHeight; cy <= y + halfHeight; cy++)
                {
                    if (cx < 0 || cx >= blueprint.GetLength(0) || cy < 0 || cy >= blueprint.GetLength(1))
                        continue;
                    if (cellType == MapCell.Hollow && (blueprint[cx, cy] == MapCell.Rope || blueprint[cx, cy] == MapCell.Platform))
                        continue;

                    blueprint[cx, cy] = cellType;
                }
            }
        }

        public static void FillBounds(Rectangle bounds, MapCell cellType, MapCell[,] blueprint)
        {
            for (int x = bounds.X; x < bounds.Right; x++)
            {
                for (int y = bounds.Y; y < bounds.Bottom; y++)
                {
                    if (x < 0 || x >= blueprint.GetLength(0) || y < 0 || y >= blueprint.GetLength(1))
                        continue;

                    blueprint[x, y] = cellType;
                }
            }
        }

        public static void FinalizeTraversability(MapGridGraph graph, MapCell[,] blueprint)
        {
            int width = blueprint.GetLength(0);
            int height = blueprint.GetLength(1);

            // 1. Gravity Cascade for existing vertical corridor ropes (stop at solid floors, pass cleanly through air)
            for (int y = 0; y < height - 1; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (blueprint[x, y] == MapCell.Rope && blueprint[x, y + 1] == MapCell.Hollow)
                    {
                        blueprint[x, y + 1] = MapCell.Rope;
                    }
                }
            }

            // 2. Seal every vertical shaft opening through a room's FLOOR or CEILING with walkable Platforms!
            //    This stops the player from free-falling straight through rooms when descending vertical shafts.
            foreach (var node in graph.Nodes)
            {
                int floorY = node.TileBounds.Bottom;
                int ceilY = node.TileBounds.Top - 1;

                if (floorY >= 1 && floorY < height - 1)
                {
                    for (int x = node.TileBounds.Left; x < node.TileBounds.Right; x++)
                    {
                        if (x < 1 || x >= width - 1) continue;
                        // Any hollow gap in the room's floor (e.g., downward shaft mouth) gets a landing platform
                        if (blueprint[x, floorY] == MapCell.Hollow)
                        {
                            blueprint[x, floorY] = MapCell.Platform;
                        }
                    }
                }

                if (ceilY >= 1 && ceilY < height - 1)
                {
                    for (int x = node.TileBounds.Left; x < node.TileBounds.Right; x++)
                    {
                        if (x < 1 || x >= width - 1) continue;
                        if (blueprint[x, ceilY] == MapCell.Hollow)
                        {
                            blueprint[x, ceilY] = MapCell.Platform;
                        }
                    }
                }
            }

            // 3. Doorway Rope Drops for elevated horizontal corridor entrances
            foreach (var node in graph.Nodes)
            {
                int leftInterior = node.TileBounds.X;
                int rightInterior = node.TileBounds.Right - 1;

                for (int y = node.TileBounds.Y; y < node.TileBounds.Bottom - 1; y++)
                {
                    if (leftInterior > 0 &&
                        (blueprint[leftInterior - 1, y] == MapCell.Hollow || blueprint[leftInterior - 1, y] == MapCell.Rope) &&
                        (blueprint[leftInterior - 1, y + 1] == MapCell.Shell || blueprint[leftInterior - 1, y + 1] == MapCell.Platform) &&
                        blueprint[leftInterior, y + 1] == MapCell.Hollow)
                    {
                        DropRope(leftInterior, y, blueprint);
                    }

                    if (rightInterior < width - 1 &&
                        (blueprint[rightInterior + 1, y] == MapCell.Hollow || blueprint[rightInterior + 1, y] == MapCell.Rope) &&
                        (blueprint[rightInterior + 1, y + 1] == MapCell.Shell || blueprint[rightInterior + 1, y + 1] == MapCell.Platform) &&
                        blueprint[rightInterior, y + 1] == MapCell.Hollow)
                    {
                        DropRope(rightInterior, y, blueprint);
                    }
                }
            }

            // 4. Apply Atlas Levers post-processing
            ApplyAtlasLevers(graph, blueprint);
        }

        public static void ApplyAtlasLevers(MapGridGraph graph, MapCell[,] blueprint)
        {
            var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();

            int width = blueprint.GetLength(0);
            int height = blueprint.GetLength(1);

            bool shouldFlood = prog.Lever_TlalocsTorrent;
            bool isVoid = prog.Lever_CelestialVoid;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (shouldFlood && blueprint[x, y] == MapCell.Hollow)
                    {
                        if (y < height - 1 && (blueprint[x, y + 1] == MapCell.Shell || blueprint[x, y + 1] == MapCell.Platform))
                        {
                            Tile tile = Main.tile[x, y];
                            tile.LiquidAmount = 255;
                            tile.LiquidType = LiquidID.Water;
                        }
                    }

                    if (isVoid)
                    {
                        Tile tile = Main.tile[x, y];
                        tile.WallType = 0;

                        if (blueprint[x, y] == MapCell.Shell)
                        {
                            blueprint[x, y] = MapCell.Platform;
                        }
                    }
                }
            }
        }

        private static void DropRope(int x, int startY, MapCell[,] blueprint)
        {
            int height = blueprint.GetLength(1);
            for (int y = startY; y < height; y++)
            {
                if (blueprint[x, y] == MapCell.Shell || blueprint[x, y] == MapCell.Platform)
                {
                    break;
                }
                if (blueprint[x, y] == MapCell.Hollow)
                {
                    blueprint[x, y] = MapCell.Rope;
                }
            }
        }

        public static void BuildProceduralInterior(Rectangle bounds, RoomType type, ushort floorTile, ushort wallTile)
        {
            if (type == RoomType.Standard)
            {
                MapPrefab.StampPrefab(bounds, MapPrefab.BalconyChamber, floorTile, wallTile);
            }
            else if (type == RoomType.Puzzle)
            {
                MapPrefab.StampPrefab(bounds, MapPrefab.PillaredVault, floorTile, wallTile);
            }
            else if (type == RoomType.Vault)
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

                for (int px = targetX - 2; px <= targetX + 2; px++)
                {
                    WorldGen.SquareTileFrame(px, floorY - 1, true);
                }

                for (int cx = targetX; cx <= targetX + 1; cx++)
                {
                    for (int cy = floorY - 3; cy <= floorY - 2; cy++)
                    {
                        Tile airTile = Main.tile[cx, cy];
                        airTile.HasTile = false;
                    }
                }

                int chestIndex = WorldGen.PlaceChest(targetX, floorY - 3, style: 1);

                if (chestIndex == -1)
                {
                    chestIndex = Chest.CreateChest(targetX, floorY - 3);
                    if (chestIndex != -1)
                    {
                        for (int cx = 0; cx < 2; cx++)
                        {
                            for (int cy = 0; cy < 2; cy++)
                            {
                                Tile tile = Main.tile[targetX + cx, floorY - 3 + cy];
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
                    AtlasSmartLootService.PopulateVaultChest(
                        Main.chest[chestIndex],
                        BaseDungeonSubworld.ActiveProfile,
                        Main.LocalPlayer,
                        BaseDungeonSubworld.MapRNG
                    );
                }
            }
        }
    }
}
