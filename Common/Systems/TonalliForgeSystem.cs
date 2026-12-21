using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SubworldLibrary;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Content.Tiles;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.Systems
{
    public class TonalliForgeSystem : ModSystem
    {
        public static Action OnOpenForgeUI;
        public static Action<Player> OnLaunchUnderworldSmithy;
        public const int UnderworldSmithyCost = 100;

        public static int GetTemperTonalliCost(int targetTier) => 15 + (targetTier * 10);

        public static bool TryTemperHeldWeapon(Player player)
        {
            Item held = player.HeldItem;
            if (held == null || held.IsAir || held.damage <= 0)
            {
                Main.NewText("Hold a weapon to temper it at the Blood-Forge.", 255, 140, 120);
                return false;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            var gItem = held.GetGlobalItem<AtlasGlobalItem>();
            int maxTemper = prog.ObsidianSmithDefeated ? 10 : 5;

            if (gItem.TemperTier >= maxTemper)
            {
                Main.NewText(prog.ObsidianSmithDefeated
                    ? $"{held.Name} has already reached maximum Temper Tier 10."
                    : "Defeat The Obsidian Smith in the Underworld Smithy to unlock Temper Tiers 6-10.", 255, 165, 95);
                return false;
            }

            int nextTier = gItem.TemperTier + 1;
            int cost = GetTemperTonalliCost(nextTier);

            if (gItem.BloodLevel < nextTier)
            {
                Main.NewText($"{held.Name} needs Blood Lv.{nextTier} (currently Lv.{gItem.BloodLevel}). Clear Blood Purges to feed it XP.", 255, 120, 110);
                return false;
            }

            if (prog.TonalliEnergy < cost)
            {
                Main.NewText($"Requires {cost} Tonalli Energy (Have: {prog.TonalliEnergy}).", 255, 120, 110);
                return false;
            }

            prog.TonalliEnergy -= cost;
            gItem.TemperTier = nextTier;
            gItem.IsBloodTempered = true;

            SoundEngine.PlaySound(SoundID.Item37, player.Center);
            SoundEngine.PlaySound(SoundID.Item74, player.Center);
            Main.NewText($"[c/ff6655:TEMPERED!] {held.Name} reached Temper Tier {nextTier} (+{nextTier * 4}% Dmg, +{nextTier * 2}% Spd, +{nextTier}% Crit).", 255, 145, 120);
            return true;
        }

        public static bool IsPurgeActive { get; private set; }
        public static int CurrentWave { get; private set; }
        public static int TotalWaves { get; private set; }

        private static Point _activeBrazierTile;
        private static Vector2 _activeBrazierWorld;
        private static int _purgeTier;
        private static int _waveDelayTicks;
        private static readonly List<int> _trackedWaveNpcs = new();
        private static readonly HashSet<Point> _completedBraziers = new();

        private static readonly short[] EarlyPurgePool =
        {
            NPCID.Crimera,
            NPCID.FaceMonster,
            NPCID.BloodCrawler,
            NPCID.Skeleton
        };

        private static readonly short[] MidPurgePool =
        {
            NPCID.Herpling,
            NPCID.Crimslime,
            NPCID.FloatyGross,
            NPCID.ArmoredSkeleton
        };

        private static readonly short[] LatePurgePool =
        {
            NPCID.IchorSticker,
            NPCID.CrimsonAxe,
            NPCID.Lihzahrd,
            NPCID.PossessedArmor
        };

        public override void OnWorldUnload()
        {
            ResetPurgeState();
            _completedBraziers.Clear();
        }

        public static void ResetPurgeState()
        {
            IsPurgeActive = false;
            CurrentWave = 0;
            TotalWaves = 0;
            _waveDelayTicks = 0;
            _trackedWaveNpcs.Clear();
        }

        public static void OnHubForgeInteract(Player player)
        {
            if (OnOpenForgeUI != null)
            {
                OnOpenForgeUI.Invoke();
                return;
            }

            // Checkpoint 1 fallback until BloodForgeUI lands in Checkpoint 2
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            Item held = player.HeldItem;
            string weaponSummary = "No weapon held";
            if (held != null && !held.IsAir && held.damage > 0)
            {
                var gItem = held.GetGlobalItem<AtlasGlobalItem>();
                weaponSummary = $"{held.Name} [Blood Lv.{gItem.BloodLevel} | XP {gItem.BloodExp}/{AtlasGlobalItem.GetBloodExpForNextLevel(gItem.BloodLevel)} | Temper T{gItem.TemperTier}]";
            }

            SoundEngine.PlaySound(SoundID.Item37, player.Center);
            Main.NewText($"[Tonalli Blood-Forge] Tonalli Energy: {prog.TonalliEnergy} | {weaponSummary}", 255, 110, 95);
        }

        public static void TryStartMapPurge(int centerTileX, int centerTileY, Player player)
        {
            Point key = new Point(centerTileX, centerTileY);
            if (_completedBraziers.Contains(key))
            {
                Main.NewText("This Blood-Brazier has already been drained of Tonalli.", 190, 120, 120);
                return;
            }

            if (IsPurgeActive)
            {
                Main.NewText("A Blood Purge is already underway!", 255, 110, 90);
                return;
            }

            _activeBrazierTile = key;
            _activeBrazierWorld = new Vector2(centerTileX * 16f + 8f, centerTileY * 16f);
            _purgeTier = Math.Max(1, BaseDungeonSubworld.CurrentMapTier);
            TotalWaves = _purgeTier >= 5 ? 3 : 2;
            CurrentWave = 0;
            IsPurgeActive = true;
            _waveDelayTicks = 45;
            _trackedWaveNpcs.Clear();

            SoundEngine.PlaySound(SoundID.Roar, _activeBrazierWorld);
            Main.NewText($"[c/ff4444:BLOOD PURGE IGNITED!] Survive {TotalWaves} waves to harvest Tonalli & Weapon Blood XP!", 255, 100, 100);
        }

        public override void PostUpdateWorld()
        {
            if (!IsPurgeActive)
                return;

            if (!SubworldSystem.IsActive<BaseDungeonSubworld>())
            {
                ResetPurgeState();
                return;
            }

            Player player = Main.LocalPlayer;
            if (player != null && player.active && player.dead)
            {
                Main.NewText("[c/ff5555:Blood Purge failed — the brazier's flames subside.]", 255, 90, 90);
                ResetPurgeState();
                return;
            }

            if (_waveDelayTicks > 0)
            {
                _waveDelayTicks--;
                if (_waveDelayTicks == 0)
                {
                    CurrentWave++;
                    SpawnPurgeWave();
                }
                return;
            }

            int alive = 0;
            for (int i = _trackedWaveNpcs.Count - 1; i >= 0; i--)
            {
                int idx = _trackedWaveNpcs[i];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && !Main.npc[idx].friendly)
                    alive++;
                else
                    _trackedWaveNpcs.RemoveAt(i);
            }

            if (alive == 0)
            {
                if (CurrentWave < TotalWaves)
                {
                    _waveDelayTicks = 75;
                    Main.NewText($"[c/ff7766:Purge Wave {CurrentWave}/{TotalWaves} cleared! Next wave incoming...]", 255, 140, 120);
                }
                else
                {
                    CompleteMapPurge();
                }
            }
        }

        private static void SpawnPurgeWave()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            short[] pool = _purgeTier <= 2 ? EarlyPurgePool : (_purgeTier <= 5 ? MidPurgePool : LatePurgePool);
            int count = 4 + CurrentWave + Math.Min(3, _purgeTier / 2);
            var source = new EntitySource_Misc("WarpedAtlasBloodPurge");

            for (int i = 0; i < count; i++)
            {
                short npcType = pool[Main.rand.Next(pool.Length)];
                float offsetX = Main.rand.NextFloat(-220f, 220f);
                if (Math.Abs(offsetX) < 64f) offsetX = offsetX < 0 ? -72f : 72f;
                Vector2 spawnPos = _activeBrazierWorld + new Vector2(offsetX, -40f);

                int idx = NPC.NewNPC(source, (int)spawnPos.X, (int)spawnPos.Y, npcType);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    NPC npc = Main.npc[idx];
                    npc.lifeMax = CampaignScalingMath.GetScaledLife(npc.lifeMax, _purgeTier, BaseDungeonSubworld.CurrentPressureLevel, 1.15f);
                    npc.life = npc.lifeMax;
                    npc.damage = CampaignScalingMath.GetScaledDamage(npc.damage, _purgeTier, BaseDungeonSubworld.CurrentPressureLevel);
                    npc.defense = CampaignScalingMath.GetScaledDefense(npc.defense, _purgeTier, BaseDungeonSubworld.CurrentPressureLevel);
                    npc.netUpdate = true;
                    _trackedWaveNpcs.Add(idx);
                }
            }

            SoundEngine.PlaySound(SoundID.Item74, _activeBrazierWorld);
            for (int d = 0; d < 24; d++)
            {
                Dust dust = Dust.NewDustPerfect(_activeBrazierWorld, DustID.CrimsonTorch, Main.rand.NextVector2Circular(6f, 6f), 80, default, 1.6f);
                dust.noGravity = true;
            }
        }

        private static void CompleteMapPurge()
        {
            _completedBraziers.Add(_activeBrazierTile);
            ResetPurgeState();

            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            int tonalliGain = 15 + (_purgeTier * 5);
            int bloodXpGain = 120 + (_purgeTier * 40);

            prog.TonalliEnergy += tonalliGain;
            bool firstUnlock = prog.UnlockedHubModules.Add(HubLeagueSystem.BloodForgeModuleId);

            // Feed Weapon Blood XP to held weapon (and Mighty Off-Hand if dual-wielding)
            int fedWeapons = 0;
            if (TryFeedWeaponBloodExp(player.HeldItem, bloodXpGain))
                fedWeapons++;

            var barb = player.GetModPlayer<BarbarianPassivePlayer>();
            if (barb.OffhandMightyItem != null && !barb.OffhandMightyItem.IsAir && barb.OffhandMightyItem != player.HeldItem)
            {
                if (TryFeedWeaponBloodExp(barb.OffhandMightyItem, bloodXpGain))
                    fedWeapons++;
            }

            SoundEngine.PlaySound(SoundID.Item4, player.Center);
            Main.NewText($"[c/ff6655:BLOOD PURGE COMPLETE!] +{tonalliGain} Tonalli Energy (Total: {prog.TonalliEnergy}) | +{bloodXpGain} Weapon Blood XP ({fedWeapons} weapon(s)).", 255, 130, 110);

            if (firstUnlock)
            {
                Main.NewText("[c/ffd700:The Tonalli Blood-Forge has awakened in the Sky Hub! Return to the East Wing to temper your arsenal.]", 255, 220, 90);
            }
        }

        public static bool TryFeedWeaponBloodExp(Item item, int amount)
        {
            if (item == null || item.IsAir || item.damage <= 0 || amount <= 0)
                return false;

            var gItem = item.GetGlobalItem<AtlasGlobalItem>();
            gItem.AddBloodExp(item, amount);
            return true;
        }

        /// <summary>
        /// Places 1-2 BloodBrazierTile encounters in valid non-entrance, non-boss dungeon rooms (Act 1 Zone 2+ or Endgame).
        /// Call from BaseDungeonSubworld generation once rooms are carved.
        /// </summary>
        public static void TrySpawnMapBraziers(IList<RoomNode> rooms, int mapTier, int zoneIndex)
        {
            if (rooms == null || rooms.Count < 3)
                return;

            // Discovery gating: Act 1 Zone 1 stays focused on core onboarding; Braziers begin in Act 1 Zone 2+
            if (mapTier <= 1 && zoneIndex < 2)
                return;

            int targetCount = mapTier >= 4 ? 2 : 1;
            int placed = 0;

            for (int i = 1; i < rooms.Count - 1 && placed < targetCount; i++)
            {
                Rectangle b = rooms[i].TileBounds;
                if (b.Width < 12 || b.Height < 8)
                    continue;

                int bx = b.Center.X;
                int floorY = b.Bottom;
                if (!WorldGen.InWorld(bx, floorY, 44))
                    continue;

                // Ensure solid non-platform floor beneath 3x2 footprint
                bool solidFloor = true;
                for (int dx = -1; dx <= 1; dx++)
                {
                    Tile ft = Main.tile[bx + dx, floorY];
                    if (!ft.HasTile || !Main.tileSolid[ft.TileType] || Main.tileSolidTop[ft.TileType])
                    {
                        solidFloor = false;
                        break;
                    }
                }
                if (!solidFloor)
                    continue;

                for (int cx = bx - 1; cx <= bx + 1; cx++)
                {
                    for (int cy = floorY - 2; cy <= floorY - 1; cy++)
                    {
                        Tile clear = Main.tile[cx, cy];
                        clear.HasTile = false;
                    }
                }

                if (WorldGen.PlaceObject(bx, floorY - 1, ModContent.TileType<BloodBrazierTile>(), mute: true))
                {
                    placed++;
                }
            }
        }
    }

    public class BloodForgeDebugCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "bloodforge";
        public override string Usage => "/bloodforge [unlock | tonalli <amt> | xp <amt> | spawn]";
        public override string Description => "Tests Blood-Forge hub unlock, Tonalli currency, Weapon Blood XP, or spawns a brazier at your feet.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            Player p = caller.Player;
            var prog = p.GetModPlayer<AtlasProgressionPlayer>();
            string sub = args.Length > 0 ? args[0].ToLowerInvariant() : "unlock";

            switch (sub)
            {
                case "unlock":
                    prog.UnlockedHubModules.Add(HubLeagueSystem.BloodForgeModuleId);
                    HubLeagueSystem.TryMaterializeHubModules(p);
                    caller.Reply("Unlocked Blood-Forge hub wing (East Wing of Sky Hub).", Color.OrangeRed);
                    break;

                case "tonalli":
                    int amt = args.Length > 1 && int.TryParse(args[1], out int parsed) ? parsed : 100;
                    prog.TonalliEnergy += amt;
                    caller.Reply($"Granted +{amt} Tonalli Energy (Total: {prog.TonalliEnergy}).", Color.OrangeRed);
                    break;

                case "xp":
                    int xp = args.Length > 1 && int.TryParse(args[1], out int px) ? px : 500;
                    if (TonalliForgeSystem.TryFeedWeaponBloodExp(p.HeldItem, xp))
                        caller.Reply($"Fed +{xp} Blood XP into {p.HeldItem.Name}.", Color.OrangeRed);
                    else
                        caller.Reply("Hold a weapon to feed Blood XP.", Color.Yellow);
                    break;

                case "spawn":
                    int tx = (int)(p.Center.X / 16f);
                    int ty = (int)(p.Bottom.Y / 16f);
                    if (WorldGen.InWorld(tx, ty, 44))
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            Tile floor = Main.tile[tx + dx, ty];
                            floor.HasTile = true;
                            floor.TileType = TileID.ObsidianBrick;
                            floor.IsActuated = false;
                        }
                        WorldGen.PlaceObject(tx, ty - 1, ModContent.TileType<BloodBrazierTile>(), mute: false);
                        caller.Reply("Placed BloodBrazierTile at your feet.", Color.OrangeRed);
                    }
                    break;
            }
        }
    }
}