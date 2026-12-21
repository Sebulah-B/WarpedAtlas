using System;
using System.Collections.Generic;
using SubworldLibrary;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Content.Tiles;

namespace WarpedAtlas.Common.Systems
{
    public enum HubSocketSlot
    {
        EastWing,
        WestWing
    }

    public interface IHubLeagueModule
    {
        string ModuleId { get; }
        string DisplayName { get; }
        bool IsUnlocked(AtlasProgressionPlayer prog);
        void BuildAtSocket(int anchorX, int anchorY, int bridgeStartX);
    }

    /// <summary>
    /// Compact crimson-channeled obsidian dais for the Sky Hub East Wing.
    /// (The colossal leaning Obsidian Titan is reserved for the Underworld Smithy subworld.)
    /// </summary>
    public sealed class BloodForgeHubModule : IHubLeagueModule
    {
        public string ModuleId => HubLeagueSystem.BloodForgeModuleId;
        public string DisplayName => "Tonalli Blood-Forge";

        public bool IsUnlocked(AtlasProgressionPlayer prog) => prog.UnlockedHubModules.Contains(ModuleId);

        public void BuildAtSocket(int anchorX, int anchorY, int bridgeStartX)
        {
            const int halfW = 8;
            int leftX = anchorX - halfW;
            int rightX = anchorX + halfW;

            // 1. Clear socket envelope above dais
            for (int x = Math.Min(bridgeStartX, leftX) - 1; x <= rightX + 1; x++)
            {
                for (int y = anchorY - 12; y < anchorY; y++)
                {
                    if (!WorldGen.InWorld(x, y, 42)) continue;
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.IsActuated = false;
                }
            }

            // 2. Obsidian bridge linking Ziggurat top plaza to the East Wing dais
            int bMin = Math.Min(bridgeStartX, leftX);
            int bMax = Math.Max(bridgeStartX, leftX);
            for (int x = bMin; x <= bMax; x++)
            {
                if (!WorldGen.InWorld(x, anchorY, 42)) continue;
                Tile top = Main.tile[x, anchorY];
                top.HasTile = true;
                top.TileType = TileID.ObsidianBrick;
                top.IsActuated = false;

                Tile under = Main.tile[x, anchorY + 1];
                under.HasTile = true;
                under.TileType = (x % 3 == 0) ? TileID.RubyGemspark : TileID.ObsidianBrick;
                under.IsActuated = false;
            }

            // 3. Compact tapered obsidian dais with glowing crimson RubyGemspark veins (non-burning)
            for (int depth = 0; depth < 5; depth++)
            {
                int rowY = anchorY + depth;
                int inset = depth;
                for (int x = leftX + inset; x <= rightX - inset; x++)
                {
                    if (!WorldGen.InWorld(x, rowY, 42)) continue;
                    Tile t = Main.tile[x, rowY];
                    t.HasTile = true;
                    t.IsActuated = false;

                    bool isCrimsonChannel = (depth == 1 && Math.Abs(x - anchorX) <= 5)
                        || (depth == 2 && (Math.Abs(x - anchorX) == 5 || x == anchorX));
                    t.TileType = isCrimsonChannel ? TileID.RubyGemspark : TileID.ObsidianBrick;
                }
            }

            // 4. Actuated backdrop obsidian monoliths & crimson conduit lines (non-blocking)
            for (int x = leftX + 2; x <= rightX - 2; x++)
            {
                for (int y = anchorY - 6; y <= anchorY - 1; y++)
                {
                    if (!WorldGen.InWorld(x, y, 42)) continue;
                    bool isPillar = (x == leftX + 2 || x == rightX - 2) && y >= anchorY - 6;
                    bool isVein = (x == anchorX && y >= anchorY - 5 && y <= anchorY - 3)
                        || (y == anchorY - 5 && Math.Abs(x - anchorX) <= 4);

                    if (isPillar || isVein)
                    {
                        Tile back = Main.tile[x, y];
                        back.HasTile = true;
                        back.TileType = isVein ? TileID.RubyGemspark : TileID.ObsidianBrick;
                        back.IsActuated = true;
                    }
                }
            }

            // 5. Place BloodBrazierTile centered on the dais
            for (int cx = anchorX - 1; cx <= anchorX + 1; cx++)
            {
                for (int cy = anchorY - 2; cy <= anchorY - 1; cy++)
                {
                    if (!WorldGen.InWorld(cx, cy, 42)) continue;
                    Tile clear = Main.tile[cx, cy];
                    clear.HasTile = false;
                }
            }

            WorldGen.PlaceObject(anchorX, anchorY - 1, ModContent.TileType<BloodBrazierTile>(), mute: true);

            // 6. Frame all placed tiles
            for (int x = Math.Min(bridgeStartX, leftX) - 2; x <= rightX + 2; x++)
            {
                for (int y = anchorY - 7; y <= anchorY + 6; y++)
                {
                    if (WorldGen.InWorld(x, y, 42))
                        WorldGen.SquareTileFrame(x, y, true);
                }
            }
        }
    }

    public class HubLeagueSystem : ModSystem
    {
        public const string BloodForgeModuleId = "BloodForge";

        // Swappable socket bindings: change which module lives in EastWing / WestWing between "leagues"
        public static readonly Dictionary<HubSocketSlot, IHubLeagueModule> ActiveBindings = new()
        {
            [HubSocketSlot.EastWing] = new BloodForgeHubModule()
        };

        private static readonly HashSet<HubSocketSlot> _builtThisSession = new();

        public override void OnWorldLoad() => _builtThisSession.Clear();
        public override void OnWorldUnload() => _builtThisSession.Clear();

        public override void PostUpdateWorld()
        {
            if (SubworldSystem.AnyActive() || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (Main.GameUpdateCount % 60 != 0)
                return;

            Player player = Main.LocalPlayer;
            if (player != null && player.active)
                TryMaterializeHubModules(player);
        }

        public static void TryMaterializeHubModules(Player player)
        {
            if (SubworldSystem.AnyActive())
                return;

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            int centerX = Main.maxTilesX / 2;
            int plazaY = (Main.maxTilesY / 2) + 10 - (5 * 4); // Matches HubSpawnerSystem Ziggurat top plaza

            foreach (var (slot, module) in ActiveBindings)
            {
                if (_builtThisSession.Contains(slot) || !module.IsUnlocked(prog))
                    continue;

                (int anchorX, int anchorY, int bridgeStartX) = slot switch
                {
                    HubSocketSlot.EastWing => (centerX + 38, plazaY, centerX + 21),
                    HubSocketSlot.WestWing => (centerX - 38, plazaY, centerX - 21),
                    _ => (centerX + 38, plazaY, centerX + 21)
                };

                module.BuildAtSocket(anchorX, anchorY, bridgeStartX);
                _builtThisSession.Add(slot);
            }
        }
    }
}