using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using WarpedAtlas.Common.Systems.Endgame;

namespace WarpedAtlas.Content.Subworlds
{
    public enum RoomType { Entrance, Standard, Puzzle, Vault, BossArena, Transition }

    public class RoomNode
    {
        public Point GridCoords;
        public Rectangle TileBounds;
        public RoomType Type;
        public List<RoomNode> ConnectedNodes = new List<RoomNode>();
        public Point CenterTile => TileBounds.Center;
        public string Encounter = "None";
        public bool IsDeadEnd = false;
        public string StyleTag = "Default";
        public int WaterSurfaceY = 0;
    }

    public class MapGridGraph
    {
        public List<RoomNode> Nodes = new List<RoomNode>();
        public RoomNode EntranceNode;
        public RoomNode BossNode;

        private static readonly Point[] CardinalDirs =
        {
            new Point(0, -1),
            new Point(0, 1),
            new Point(-1, 0),
            new Point(1, 0)
        };

        public static bool WouldOverlapAny(Rectangle candidate, List<RoomNode> nodes, RoomNode ignore = null, int minMargin = 14)
        {
            Rectangle padded = candidate;
            padded.Inflate(minMargin, minMargin);
            foreach (RoomNode other in nodes)
            {
                if (other == null || other == ignore) continue;
                if (padded.Intersects(other.TileBounds))
                    return true;
            }
            return false;
        }

        public static MapGridGraph BuildGraph(int originX, int originY, GenerationAxis? axisOverride = null)
        {
            MapGridGraph graph = new MapGridGraph();
            var profile = BaseDungeonSubworld.ActiveProfile;
            MapRunContext activeRun = EndgameRunManager.ActiveRun;
            GenerationAxis genAxis = axisOverride ?? (profile != null ? profile.Axis : GenerationAxis.Free);

            int sectorSpacingX = 116;
            int sectorSpacingY = 84;

            int baseOriginX = originX;
            int baseOriginY = genAxis == GenerationAxis.Vertical ? 150 : originY;

            int roomMin = activeRun?.RoomCountMin ?? 9;
            int roomMax = activeRun?.RoomCountMax ?? 13;
            int totalRooms = BaseDungeonSubworld.MapRNG.Next(roomMin, roomMax);

            int currentGridX = 0;
            int currentGridY = 0;
            Point lastStepDir = Point.Zero;
            int consecutiveSameDir = 0;

            Dictionary<string, RoomNode> occupiedGrid = new Dictionary<string, RoomNode>();
            RoomNode parentNode = null;

            int guaranteedVaultIndex = BaseDungeonSubworld.MapRNG.Next(1, totalRooms - 1);

            int minWorldTilesX = 140;
            int maxWorldTilesX = 3920;
            int minWorldTilesY = 120;
            int maxWorldTilesY = 1020;

            for (int i = 0; i < totalRooms; i++)
            {
                int minW = profile != null ? profile.RoomSizeMinMax.X : 32;
                int maxW = profile != null ? profile.RoomSizeMinMax.Y : 46;
                int rWidth = BaseDungeonSubworld.MapRNG.Next(minW, maxW);
                int rHeight = BaseDungeonSubworld.MapRNG.Next(20, 30);

                // Slight organic jitter within each grid cell so hallways don't line up like rigid tubes
                int jitterX = i == 0 ? 0 : BaseDungeonSubworld.MapRNG.Next(-6, 7);
                int jitterY = i == 0 ? 0 : BaseDungeonSubworld.MapRNG.Next(-5, 6);

                int worldX = System.Math.Clamp(baseOriginX + (currentGridX * sectorSpacingX) + jitterX, minWorldTilesX, maxWorldTilesX - rWidth);
                int worldY = System.Math.Clamp(baseOriginY + (currentGridY * sectorSpacingY) + jitterY, minWorldTilesY, maxWorldTilesY - rHeight);

                RoomNode node = new RoomNode
                {
                    GridCoords = new Point(currentGridX, currentGridY),
                    TileBounds = new Rectangle(worldX, worldY, rWidth, rHeight),
                    Type = RoomType.Standard,
                    Encounter = "None",
                    IsDeadEnd = false
                };

                if (i == 0)
                {
                    node.Type = RoomType.Entrance;
                    graph.EntranceNode = node;
                }
                else if (i == totalRooms - 1)
                {
                    node.Type = RoomType.BossArena;
                    graph.BossNode = node;
                }
                else if (i == guaranteedVaultIndex)
                {
                    node.Type = RoomType.Vault;
                }
                else
                {
                    int roll = BaseDungeonSubworld.MapRNG.Next(10);
                    if (roll < 3)
                    {
                        node.Type = RoomType.Puzzle;
                    }
                    else
                    {
                        node.Type = RoomType.Standard;
                        if (BaseDungeonSubworld.MapRNG.NextBool(3))
                            node.Encounter = "Escalation";
                    }
                }

                if (parentNode != null)
                {
                    parentNode.ConnectedNodes.Add(node);
                    node.ConnectedNodes.Add(parentNode);
                }

                occupiedGrid[$"{currentGridX}_{currentGridY}"] = node;
                graph.Nodes.Add(node);

                if (i == totalRooms - 1)
                    break;

                if (!TryFindNextGridCell(
                    currentGridX,
                    currentGridY,
                    genAxis,
                    lastStepDir,
                    consecutiveSameDir,
                    baseOriginX,
                    baseOriginY,
                    sectorSpacingX,
                    sectorSpacingY,
                    minWorldTilesX,
                    maxWorldTilesX,
                    minWorldTilesY,
                    maxWorldTilesY,
                    occupiedGrid,
                    out int nextX,
                    out int nextY,
                    out Point chosenDir))
                {
                    bool foundBranch = false;
                    for (int back = graph.Nodes.Count - 2; back >= 0; back--)
                    {
                        RoomNode candidateParent = graph.Nodes[back];
                        if (TryFindNextGridCell(
                            candidateParent.GridCoords.X,
                            candidateParent.GridCoords.Y,
                            GenerationAxis.Free,
                            Point.Zero,
                            0,
                            baseOriginX,
                            baseOriginY,
                            sectorSpacingX,
                            sectorSpacingY,
                            minWorldTilesX,
                            maxWorldTilesX,
                            minWorldTilesY,
                            maxWorldTilesY,
                            occupiedGrid,
                            out nextX,
                            out nextY,
                            out chosenDir))
                        {
                            node = candidateParent;
                            foundBranch = true;
                            break;
                        }
                    }

                    if (!foundBranch)
                        break;
                }

                if (chosenDir == lastStepDir)
                    consecutiveSameDir++;
                else
                {
                    lastStepDir = chosenDir;
                    consecutiveSameDir = 1;
                }

                parentNode = node;
                currentGridX = nextX;
                currentGridY = nextY;
            }

            if (graph.BossNode == null && graph.Nodes.Count > 1)
            {
                RoomNode lastNode = graph.Nodes[graph.Nodes.Count - 1];
                lastNode.Type = RoomType.BossArena;
                graph.BossNode = lastNode;
            }

            // 2. Sprout intentional Dead-End side branches (Trap Vaults, Burial Alcoves & Exile Ambushes)
            int deadEndTarget = activeRun?.DeadEndBranchCount ?? (BaseDungeonSubworld.CurrentMapTier >= 3 ? 2 : 1);
            int deadEndsPlaced = 0;

            List<RoomNode> branchCandidates = new List<RoomNode>();
            foreach (RoomNode n in graph.Nodes)
            {
                if (n.Type != RoomType.Entrance && n.Type != RoomType.BossArena)
                    branchCandidates.Add(n);
            }

            for (int i = branchCandidates.Count - 1; i > 0; i--)
            {
                int swap = BaseDungeonSubworld.MapRNG.Next(i + 1);
                (branchCandidates[i], branchCandidates[swap]) = (branchCandidates[swap], branchCandidates[i]);
            }

            foreach (RoomNode anchor in branchCandidates)
            {
                if (deadEndsPlaced >= deadEndTarget)
                    break;

                if (TryFindNextGridCell(
                    anchor.GridCoords.X,
                    anchor.GridCoords.Y,
                    GenerationAxis.Free,
                    Point.Zero,
                    0,
                    baseOriginX,
                    baseOriginY,
                    sectorSpacingX,
                    sectorSpacingY,
                    minWorldTilesX,
                    maxWorldTilesX,
                    minWorldTilesY,
                    maxWorldTilesY,
                    occupiedGrid,
                    out int branchX,
                    out int branchY,
                    out _))
                {
                    int minW = profile != null ? profile.RoomSizeMinMax.X : 32;
                    int maxW = profile != null ? profile.RoomSizeMinMax.Y : 46;
                    int rWidth = BaseDungeonSubworld.MapRNG.Next(minW, maxW);
                    int rHeight = BaseDungeonSubworld.MapRNG.Next(20, 26);

                    bool exileAmbush = (deadEndsPlaced % 2 == 1) || (activeRun != null && activeRun.GuaranteedExileCount > 0 && BaseDungeonSubworld.MapRNG.NextBool());

                    Rectangle deadRect = new Rectangle(
                        System.Math.Clamp(baseOriginX + branchX * sectorSpacingX, minWorldTilesX, maxWorldTilesX - rWidth),
                        System.Math.Clamp(baseOriginY + branchY * sectorSpacingY, minWorldTilesY, maxWorldTilesY - rHeight),
                        rWidth,
                        rHeight);

                    if (WouldOverlapAny(deadRect, graph.Nodes, minMargin: 14))
                        continue;

                    RoomNode deadEnd = new RoomNode
                    {
                        GridCoords = new Point(branchX, branchY),
                        TileBounds = deadRect,
                        Type = exileAmbush ? RoomType.Standard : RoomType.Vault,
                        Encounter = exileAmbush ? "DeadEndExileAmbush" : "DeadEndTrapVault",
                        IsDeadEnd = true
                    };

                    anchor.ConnectedNodes.Add(deadEnd);
                    deadEnd.ConnectedNodes.Add(anchor);

                    occupiedGrid[$"{branchX}_{branchY}"] = deadEnd;
                    graph.Nodes.Add(deadEnd);
                    deadEndsPlaced++;
                }
            }

            // 3. Assign guaranteed Mini-Boss rooms if requested by run modifiers
            int miniBossesNeeded = activeRun?.GuaranteedMiniBossCount ?? 0;
            if (miniBossesNeeded > 0)
            {
                foreach (RoomNode candidate in branchCandidates)
                {
                    if (miniBossesNeeded <= 0)
                        break;

                    if (candidate.Encounter == "None")
                    {
                        candidate.Encounter = "MiniBoss";
                        miniBossesNeeded--;
                    }
                }
            }

            return graph;
        }

        private static bool TryFindNextGridCell(
            int fromX,
            int fromY,
            GenerationAxis axis,
            Point lastStepDir,
            int consecutiveSameDir,
            int originX,
            int originY,
            int spacingX,
            int spacingY,
            int minX,
            int maxX,
            int minY,
            int maxY,
            Dictionary<string, RoomNode> occupiedGrid,
            out int nextX,
            out int nextY,
            out Point chosenDir)
        {
            List<Point> candidates = new List<Point>(4);
            Point sideA = BaseDungeonSubworld.MapRNG.NextBool() ? new Point(1, 0) : new Point(-1, 0);
            Point sideB = new Point(-sideA.X, 0);
            Point vertA = BaseDungeonSubworld.MapRNG.NextBool() ? new Point(0, 1) : new Point(0, -1);
            Point vertB = new Point(0, -vertA.Y);

            if (axis == GenerationAxis.Vertical)
            {
                // Staggered Descending Switchback: NEVER go straight down twice in a row!
                // Forces Down -> Lateral -> Down -> Lateral so players descend through varied stepped chambers.
                if (lastStepDir == new Point(0, 1))
                {
                    candidates.Add(sideA);
                    candidates.Add(sideB);
                    candidates.Add(new Point(0, 1));
                }
                else
                {
                    // After stepping sideways, strongly favor stepping down (70%) or stepping sideways once more
                    if (consecutiveSameDir >= 2 || BaseDungeonSubworld.MapRNG.NextFloat() < 0.72f)
                    {
                        candidates.Add(new Point(0, 1));
                        candidates.Add(sideA);
                        candidates.Add(sideB);
                    }
                    else
                    {
                        candidates.Add(sideA);
                        candidates.Add(new Point(0, 1));
                        candidates.Add(sideB);
                    }
                }
            }
            else if (axis == GenerationAxis.Horizontal)
            {
                // Anti-straight-line horizontal march: after 2 horizontal steps, force a vertical jog!
                if (lastStepDir == new Point(1, 0) && consecutiveSameDir >= 2)
                {
                    candidates.Add(vertA);
                    candidates.Add(vertB);
                    candidates.Add(new Point(1, 0));
                }
                else if (lastStepDir.Y != 0)
                {
                    candidates.Add(new Point(1, 0));
                    candidates.Add(vertA);
                    candidates.Add(vertB);
                }
                else
                {
                    if (BaseDungeonSubworld.MapRNG.NextFloat() < 0.55f)
                    {
                        candidates.Add(new Point(1, 0));
                        candidates.Add(vertA);
                        candidates.Add(vertB);
                    }
                    else
                    {
                        candidates.Add(vertA);
                        candidates.Add(new Point(1, 0));
                        candidates.Add(vertB);
                    }
                }
            }
            else
            {
                candidates.AddRange(CardinalDirs);
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int swapIdx = BaseDungeonSubworld.MapRNG.Next(i + 1);
                    (candidates[i], candidates[swapIdx]) = (candidates[swapIdx], candidates[i]);
                }

                // Demote repeating the same direction twice in a row so Free layouts stay winding and organic
                if (consecutiveSameDir >= 2 && candidates.Remove(lastStepDir))
                {
                    candidates.Add(lastStepDir);
                }
            }

            foreach (Point dir in candidates)
            {
                int testX = fromX + dir.X;
                int testY = fromY + dir.Y;
                int projX = originX + (testX * spacingX);
                int projY = originY + (testY * spacingY);

                if (projX >= minX + 20 && projX <= maxX - 80 &&
                    projY >= minY + 20 && projY <= maxY - 60 &&
                    !occupiedGrid.ContainsKey($"{testX}_{testY}"))
                {
                    nextX = testX;
                    nextY = testY;
                    chosenDir = dir;
                    return true;
                }
            }

            nextX = fromX;
            nextY = fromY;
            chosenDir = Point.Zero;
            return false;
        }
    }
}
