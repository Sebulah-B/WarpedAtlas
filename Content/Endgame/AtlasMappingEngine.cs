using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SubworldLibrary;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Content.Systems.Loot;

namespace WarpedAtlas.Content.Endgame
{
    #region Data Contracts & Modifiers

    public enum EndgameActivityType
    {
        Campaign,
        EndgameMap,
        LihzahrdTemple,
        Colosseum,
        BossRush
    }

    public enum MonsterRarity
    {
        Normal = 0,
        Magic = 1,
        Rare = 2
    }

    [Flags]
    public enum MonsterAffixFlags
    {
        None = 0,
        ShieldBreaker = 1 << 0, // Drains Energy Shield on hit
        WardenSlayer = 1 << 1,  // Drains Spirit Ward on hit
        Hasted = 1 << 2,        // Faster movement & aggressive AI
        Molten = 1 << 3,        // Bursts fiery projectiles on hurt/death
        MirrorStrike = 1 << 4,  // Periodically fires aimed arcane bolts
        Vampiric = 1 << 5,      // Heals when striking the player
        Armored = 1 << 6,       // Heavy defense boost
        Berserker = 1 << 7      // Enrages below 50% HP
    }

    public enum MapModifierId
    {
        AllMagicMinimum,
        BloodlineRarePacks,
        TwinExileAmbush,
        SearingTraps,
        ShieldDrain,
        WardSiphon,
        HastedMonsters,
        OverchargedBoss,
        LabyrinthDeadEnds,
        DoublePackSize,
        CursedReliquaries
    }

    public class MapModifier
    {
        public MapModifierId Id { get; init; }
        public string DisplayName { get; init; }
        public string Description { get; init; }
        public float PackSizeBonus { get; init; }
        public float LootQuantityBonus { get; init; }
        public float LootRarityBonus { get; init; }
        public float TrapDensityBonus { get; init; }
        public int ExtraExiles { get; init; }
        public int ExtraDeadEnds { get; init; }
        public int ExtraMiniBosses { get; init; }
        public MonsterRarity MinimumRarityOverride { get; init; } = MonsterRarity.Normal;
        public MonsterAffixFlags ForcedAffix { get; init; } = MonsterAffixFlags.None;

        public static MapModifier Create(MapModifierId id)
        {
            return id switch
            {
                MapModifierId.AllMagicMinimum => new MapModifier
                {
                    Id = id,
                    DisplayName = "Bloodline Awakened",
                    Description = "Every monster is at least Magic rarity. +45% Loot Quantity, +60% Loot Rarity.",
                    LootQuantityBonus = 0.45f,
                    LootRarityBonus = 0.60f,
                    MinimumRarityOverride = MonsterRarity.Magic
                },
                MapModifierId.BloodlineRarePacks => new MapModifier
                {
                    Id = id,
                    DisplayName = "Apex Predators",
                    Description = "Greatly increased Rare monster packs. +50% Loot Rarity, +25% Pack Size.",
                    PackSizeBonus = 0.25f,
                    LootRarityBonus = 0.50f
                },
                MapModifierId.TwinExileAmbush => new MapModifier
                {
                    Id = id,
                    DisplayName = "Rival Seekers",
                    Description = "+2 Equipped Rogue Exiles stalk the dungeon. +35% Loot Rarity.",
                    ExtraExiles = 2,
                    LootRarityBonus = 0.35f
                },
                MapModifierId.SearingTraps => new MapModifier
                {
                    Id = id,
                    DisplayName = "Searing Mechanisms",
                    Description = "Dense Lihzahrd traps and +1 Dead-End Trap Vault. +30% Loot Quantity.",
                    TrapDensityBonus = 0.75f,
                    ExtraDeadEnds = 1,
                    LootQuantityBonus = 0.30f
                },
                MapModifierId.ShieldDrain => new MapModifier
                {
                    Id = id,
                    DisplayName = "Aether Siphon",
                    Description = "Magic and Rare monsters drain Energy Shield on hit. +30% Loot Quantity.",
                    ForcedAffix = MonsterAffixFlags.ShieldBreaker,
                    LootQuantityBonus = 0.30f
                },
                MapModifierId.WardSiphon => new MapModifier
                {
                    Id = id,
                    DisplayName = "Spirit Shatter",
                    Description = "Magic and Rare monsters erode Spirit Ward on hit. +30% Loot Quantity.",
                    ForcedAffix = MonsterAffixFlags.WardenSlayer,
                    LootQuantityBonus = 0.30f
                },
                MapModifierId.HastedMonsters => new MapModifier
                {
                    Id = id,
                    DisplayName = "Frenzied Denizens",
                    Description = "Monsters move faster and gain Hasted. +25% Pack Size, +25% Loot Quantity.",
                    ForcedAffix = MonsterAffixFlags.Hasted,
                    PackSizeBonus = 0.25f,
                    LootQuantityBonus = 0.25f
                },
                MapModifierId.OverchargedBoss => new MapModifier
                {
                    Id = id,
                    DisplayName = "Overcharged Sanctum",
                    Description = "+1 Mini-Boss encounter and empowered area boss. +50% Loot Rarity.",
                    ExtraMiniBosses = 1,
                    LootRarityBonus = 0.50f
                },
                MapModifierId.LabyrinthDeadEnds => new MapModifier
                {
                    Id = id,
                    DisplayName = "Twisting Catacombs",
                    Description = "+2 Dead-End branches with Vaults or Ambushes. +25% Loot Quantity.",
                    ExtraDeadEnds = 2,
                    LootQuantityBonus = 0.25f
                },
                MapModifierId.DoublePackSize => new MapModifier
                {
                    Id = id,
                    DisplayName = "Swarming Halls",
                    Description = "+75% Monster Pack Size. +40% Loot Quantity.",
                    PackSizeBonus = 0.75f,
                    LootQuantityBonus = 0.40f
                },

                MapModifierId.CursedReliquaries => new MapModifier
                {
                    Id = id,
                    DisplayName = "Hoarder's Vaults",
                    Description = "+2 Cursed Reliquaries imbued with Heart-Stones. +25% Loot Rarity.",
                    LootRarityBonus = 0.25f
                },
                _ => new MapModifier { Id = id, DisplayName = id.ToString(), Description = "" }
            };
        }
    }

    public class MapRunContext
    {
        public EndgameActivityType Activity { get; set; } = EndgameActivityType.Campaign;
        public MapProfile Profile { get; set; }
        public int MapTier { get; set; } = 1;
        public int DepthOrLayer { get; set; } = 1;
        public int ZoneIndex { get; set; } = 1;

        public int RoomCountMin { get; set; } = 9;
        public int RoomCountMax { get; set; } = 13;
        public int DeadEndBranchCount { get; set; } = 1;
        public float TrapDensity { get; set; } = 0.2f;

        public int GuaranteedExileCount { get; set; } = 0;
        public int GuaranteedMiniBossCount { get; set; } = 0;
        public bool ForceBossRoom { get; set; } = true;

        public MonsterRarity MinimumEnemyRarity { get; set; } = MonsterRarity.Normal;
        public float MagicChanceBonus { get; set; } = 0f;
        public float RareChanceBonus { get; set; } = 0f;

        public float PackSizeMultiplier { get; set; } = 1f;
        public float LootQuantityMultiplier { get; set; } = 1f;
        public float LootRarityMultiplier { get; set; } = 1f;

        public List<MapModifier> Modifiers { get; } = new();
        public MonsterAffixFlags GlobalForcedAffixes { get; private set; } = MonsterAffixFlags.None;

        public int MonsterLevel => EndgameScalingMath.GetMonsterLevel(MapTier, DepthOrLayer);

        public void AddModifier(MapModifierId id)
        {
            if (Modifiers.Any(m => m.Id == id))
                return;

            MapModifier mod = MapModifier.Create(id);
            Modifiers.Add(mod);

            PackSizeMultiplier += mod.PackSizeBonus;
            LootQuantityMultiplier += mod.LootQuantityBonus;
            LootRarityMultiplier += mod.LootRarityBonus;
            TrapDensity += mod.TrapDensityBonus;
            GuaranteedExileCount += mod.ExtraExiles;
            DeadEndBranchCount += mod.ExtraDeadEnds;
            GuaranteedMiniBossCount += mod.ExtraMiniBosses;

            if (mod.MinimumRarityOverride > MinimumEnemyRarity)
                MinimumEnemyRarity = mod.MinimumRarityOverride;

            if (mod.Id == MapModifierId.BloodlineRarePacks)
                RareChanceBonus += 0.22f;

            GlobalForcedAffixes |= mod.ForcedAffix;
        }

        public static MapRunContext CreateCampaignDefault(MapProfile profile, int tier, int zoneIndex)
        {
            return new MapRunContext
            {
                Activity = EndgameActivityType.Campaign,
                Profile = profile ?? new DungeonProfile(),
                MapTier = Math.Max(1, tier),
                DepthOrLayer = 1,
                ZoneIndex = Math.Max(1, zoneIndex),
                RoomCountMin = 9,
                RoomCountMax = 13,
                DeadEndBranchCount = tier >= 3 ? 1 : 0,
                TrapDensity = tier >= 2 ? 0.25f : 0.10f,
                GuaranteedExileCount = tier >= 4 ? 1 : 0,
                MagicChanceBonus = 0.08f + tier * 0.015f,
                RareChanceBonus = 0.02f + tier * 0.008f
            };
        }

        public static MapRunContext CreateEndgameMap(MapProfile profile, int tier, params MapModifierId[] mods)
        {
            int clampedTier = Math.Max(1, tier);
            int extraRooms = Math.Min(6, clampedTier / 4);

            var ctx = new MapRunContext
            {
                Activity = EndgameActivityType.EndgameMap,
                Profile = profile ?? new LihzahrdProfile(),
                MapTier = clampedTier,
                DepthOrLayer = Math.Max(1, clampedTier - 7),
                ZoneIndex = 1,
                RoomCountMin = 10 + extraRooms,
                RoomCountMax = 14 + extraRooms,
                DeadEndBranchCount = Math.Clamp(2 + (clampedTier / 6), 2, 5),
                TrapDensity = Math.Clamp(0.35f + (clampedTier * 0.03f), 0.35f, 1.5f),
                GuaranteedExileCount = Math.Clamp(1 + (clampedTier / 8), 1, 4),
                MagicChanceBonus = 0.18f + Math.Min(0.45f, clampedTier * 0.02f),
                RareChanceBonus = 0.06f + Math.Min(0.28f, clampedTier * 0.012f),
                PackSizeMultiplier = 1.0f + Math.Min(1.25f, clampedTier * 0.04f),
                LootQuantityMultiplier = 1.0f + clampedTier * 0.08f,
                LootRarityMultiplier = 1.0f + clampedTier * 0.10f
            };

            foreach (MapModifierId mod in mods)
            {
                ctx.AddModifier(mod);
            }

            return ctx;
        }
    }

    public class EndgameRunManager : ModSystem
    {
        public static MapRunContext ActiveRun { get; private set; }
        private static bool _preserveAcrossUnload;

        public static bool IsEndgameActive => ActiveRun != null && ActiveRun.Activity != EndgameActivityType.Campaign;
        public static int CurrentEffectiveTier => ActiveRun?.MapTier ?? Math.Max(1, BaseDungeonSubworld.CurrentMapTier);
        public static int CurrentItemLevel => EndgameScalingMath.GetItemLevel(CurrentEffectiveTier, ActiveRun?.DepthOrLayer ?? 1);

        public static void BeginRun(MapRunContext context)
        {
            ActiveRun = context;
            _preserveAcrossUnload = context != null;
            if (context != null)
            {
                BaseDungeonSubworld.ActiveProfile = context.Profile ?? new DungeonProfile();
                BaseDungeonSubworld.CurrentMapTier = context.MapTier;
                BaseDungeonSubworld.CurrentZoneIndex = context.ZoneIndex;
            }
        }

        public static void ClearRun()
        {
            ActiveRun = null;
            _preserveAcrossUnload = false;
        }

        public override void OnWorldUnload()
        {
            if (_preserveAcrossUnload)
            {
                _preserveAcrossUnload = false;
                return;
            }

            if (!SubworldSystem.AnyActive())
            {
                ActiveRun = null;
            }
        }
    }

    #endregion

    #region Infinite Tier Math

    public static class EndgameScalingMath
    {
        public static int GetMonsterLevel(int mapTier, int depthOrLayer = 1)
        {
            int tier = Math.Max(1, mapTier);
            int depth = Math.Max(1, depthOrLayer);
            return 20 + (tier * 6) + ((depth - 1) * 3);
        }

        public static int GetItemLevel(int mapTier, int depthOrLayer = 1, MonsterRarity rarity = MonsterRarity.Normal)
        {
            int baseLevel = GetMonsterLevel(mapTier, depthOrLayer);
            return rarity switch
            {
                MonsterRarity.Magic => baseLevel + 2,
                MonsterRarity.Rare => baseLevel + 5,
                _ => baseLevel
            };
        }

        /// <summary>
        /// Smooth infinite HP multiplier past Tier 8 (linear core + gentle compound growth, clamped safely below overflow).
        /// </summary>
        public static float GetHealthMultiplier(int tier)
        {
            if (tier <= 8)
                return 1f + Math.Max(0, tier - 1) * 0.35f;

            int over = tier - 8;
            double tier8Base = 1.0 + 7 * 0.35; // 3.45x
            double scaled = tier8Base * Math.Pow(1.13, over) + (over * 0.45);
            return (float)Math.Min(scaled, 2500.0);
        }

        /// <summary>
        /// Infinite damage scaling that ramps steadily without instant-hit overflow.
        /// </summary>
        public static float GetDamageMultiplier(int tier)
        {
            if (tier <= 8)
                return 1f + Math.Max(0, tier - 1) * 0.18f;

            int over = tier - 8;
            double tier8Base = 1.0 + 7 * 0.18; // 2.26x
            double scaled = tier8Base * Math.Pow(1.065, over) + (over * 0.12);
            return (float)Math.Min(scaled, 45.0);
        }

        public static int GetDefenseBonus(int tier)
        {
            if (tier <= 8)
                return Math.Max(0, tier - 1) * 3;

            int over = tier - 8;
            return 21 + (over * 4);
        }

        /// <summary>
        /// Extra scaling multiplier applied strictly on top of existing Tier 1-8 scaling when tier > 8.
        /// </summary>
        public static float GetPostTier8HealthRatio(int tier)
        {
            if (tier <= 8)
                return 1f;

            return GetHealthMultiplier(tier) / GetHealthMultiplier(8);
        }

        public static float GetPostTier8DamageRatio(int tier)
        {
            if (tier <= 8)
                return 1f;

            return GetDamageMultiplier(tier) / GetDamageMultiplier(8);
        }

        public static int GetTrapDamage(int tier)
        {
            return Math.Clamp(45 + (tier * 11), 45, 420);
        }
    }

    #endregion

    #region Trap & Dead-End Injection

    public static class EndgameTrapAndEncounterInjector
    {
        /// <summary>
        /// Places wired pressure-plate traps (Super Dart, Flame, Spiky Ball, Spear) along room edges.
        /// </summary>
        public static void InjectTrapsInRoom(Rectangle bounds, float density, int mapTier, UnifiedRandom rng, bool isTrapVault = false)
        {
            if (density <= 0f && !isTrapVault)
                return;

            int trapBudget = isTrapVault
                ? Math.Clamp(4 + (int)(density * 3f), 4, 9)
                : Math.Clamp((int)Math.Round(density * 2.5f), 0, 5);

            for (int t = 0; t < trapBudget; t++)
            {
                bool ceilingTrap = rng.NextBool();
                if (ceilingTrap)
                {
                    TryPlaceCeilingTrap(bounds, mapTier, rng);
                }
                else
                {
                    TryPlaceWallTrap(bounds, mapTier, rng);
                }
            }
        }

        private static void TryPlaceCeilingTrap(Rectangle bounds, int mapTier, UnifiedRandom rng)
        {
            int trapX = rng.Next(bounds.Left + 4, bounds.Right - 4);
            int ceilY = bounds.Top - 1;
            int floorY = bounds.Bottom;

            if (!IsValidSolidTile(trapX, ceilY) || !IsValidSolidTile(trapX, floorY))
                return;

            if (Main.tile[trapX, ceilY + 1].HasTile || Main.tile[trapX, floorY - 1].HasTile)
                return;

            // Style 3 = Spiky Ball Trap (frameY 54), Style 4 = Spear Trap (frameY 72)
            short frameY = (mapTier >= 5 && rng.NextBool()) ? (short)72 : (short)54;

            Tile trapTile = Main.tile[trapX, ceilY];
            trapTile.HasTile = true;
            trapTile.TileType = TileID.Traps;
            trapTile.TileFrameX = 0;
            trapTile.TileFrameY = frameY;

            // Place player-only Lihzahrd Pressure Plate (style 6) on the room floor
            WorldGen.PlaceTile(trapX, floorY - 1, TileID.PressurePlates, mute: true, forced: true, style: 6);

            for (int y = ceilY; y <= floorY - 1; y++)
            {
                Tile wireTile = Main.tile[trapX, y];
                wireTile.RedWire = true;
            }
        }

        private static void TryPlaceWallTrap(Rectangle bounds, int mapTier, UnifiedRandom rng)
        {
            bool leftWall = rng.NextBool();
            int trapX = leftWall ? bounds.Left - 1 : bounds.Right;
            int trapY = bounds.Bottom - rng.Next(2, 4);
            int plateX = leftWall ? bounds.Left + rng.Next(4, 10) : bounds.Right - rng.Next(4, 10);
            int floorY = bounds.Bottom;

            if (plateX <= bounds.Left + 1 || plateX >= bounds.Right - 1)
                return;

            if (!IsValidSolidTile(trapX, trapY) || !IsValidSolidTile(plateX, floorY))
                return;

            int inwardX = leftWall ? trapX + 1 : trapX - 1;
            if (Main.tile[inwardX, trapY].HasTile || Main.tile[plateX, floorY - 1].HasTile)
                return;

            // Style 1 = Super Dart Trap (frameY 18), Style 2 = Flame Trap (frameY 36)
            short frameY = (mapTier >= 4 && rng.NextBool(3)) ? (short)36 : (short)18;
            short frameX = leftWall ? (short)18 : (short)0; // 18 faces Right, 0 faces Left

            Tile trapTile = Main.tile[trapX, trapY];
            trapTile.HasTile = true;
            trapTile.TileType = TileID.Traps;
            trapTile.TileFrameX = frameX;
            trapTile.TileFrameY = frameY;

            WorldGen.PlaceTile(plateX, floorY - 1, TileID.PressurePlates, mute: true, forced: true, style: 6);

            int minX = Math.Min(trapX, plateX);
            int maxX = Math.Max(trapX, plateX);
            for (int x = minX; x <= maxX; x++)
            {
                Tile wireTile = Main.tile[x, floorY - 1];
                wireTile.RedWire = true;
            }
            for (int y = Math.Min(trapY, floorY - 1); y <= Math.Max(trapY, floorY - 1); y++)
            {
                Tile wireTile = Main.tile[trapX, y];
                wireTile.RedWire = true;
            }
        }

        /// <summary>
        /// Drops a guarded cache of WarpedAtlas crafting orbs inside Dead-End Trap Vaults.
        /// </summary>
        public static void SpawnVaultCurrencyCache(Rectangle bounds, int mapTier, float lootQtyMult, UnifiedRandom rng)
        {
            Vector2 centerWorld = new Vector2(bounds.Center.X * 16f, (bounds.Bottom - 2) * 16f);
            var source = new EntitySource_WorldGen();

            int rolls = Math.Clamp((int)Math.Round((2 + mapTier / 4) * lootQtyMult), 2, 10);
            for (int i = 0; i < rolls; i++)
            {
                string orbName = RollEndgameOrb(mapTier, MonsterRarity.Rare, rng);
                if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                {
                    int idx = Item.NewItem(source, centerWorld + new Vector2(rng.Next(-32, 33), -8f), orb.Type);
                    if (idx >= 0 && idx < Main.maxItems)
                    {
                        Main.item[idx].velocity = Vector2.Zero;
                    }
                }
            }
        }

        public static string RollEndgameOrb(int tier, MonsterRarity rarity, UnifiedRandom rng)
        {
            float roll = rng.NextFloat();
            float rareBoost = rarity == MonsterRarity.Rare ? 0.14f : (rarity == MonsterRarity.Magic ? 0.05f : 0f);
            float tierBoost = Math.Min(0.20f, Math.Max(0, tier - 4) * 0.015f);

            if (roll < 0.06f + rareBoost * 0.5f + tierBoost * 0.5f)
                return "DivineOrb";
            if (roll < 0.18f + rareBoost + tierBoost)
                return "ExaltedOrb";
            if (roll < 0.52f + rareBoost)
                return "ChaosOrb";
            if (roll < 0.80f)
                return "RegalOrb";
            return "OrbOfAlchemy";
        }

        private static bool IsValidSolidTile(int x, int y)
        {
            if (x < 5 || x >= Main.maxTilesX - 5 || y < 5 || y >= Main.maxTilesY - 5)
                return false;

            Tile t = Main.tile[x, y];
            return t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
        }
    }

    #endregion

    #region Procedural Endgame Rogue Exile Spawner

    public static class EndgameExileFactory
    {
        private static readonly string[] ExileNames =
        {
            "Kaelen the Ash-Sworn",
            "Nahuatl the Blood-Seeker",
            "Veyra of the Obsidian Sun",
            "Tizoc the Unbroken",
            "Xilonen the Hex-Binder",
            "Ollin the Vault-Reaver",
            "Citlalmina the Rift-Hunter",
            "Mictlan's Pale Warden"
        };

        public static int SpawnExileInRoom(IEntitySource source, Rectangle bounds, int mapTier, UnifiedRandom rng)
        {
            int spawnX = bounds.Center.X * 16;
            int spawnY = (bounds.Bottom - 3) * 16;
            return SpawnExileAt(source, new Vector2(spawnX, spawnY), mapTier, rng);
        }

        public static int SpawnExileAt(IEntitySource source, Vector2 worldPos, int mapTier, UnifiedRandom rng)
        {
            int npcType = ModContent.NPCType<AtlasActorNPC>();
            int idx = NPC.NewNPC(source, (int)worldPos.X, (int)worldPos.Y, npcType);
            if (idx < 0 || idx >= Main.maxNPCs)
                return -1;

            NPC npc = Main.npc[idx];
            if (npc.ModNPC is not AtlasActorNPC actor)
                return idx;

            ClassArchetype archetype = (ClassArchetype)rng.Next(4);
            AtlasActorPrefab prefab = BuildScaledExilePrefab(mapTier, archetype, rng);

            actor.ApplyPrefab(prefab, ownerPlayerIndex: -1);
            npc.Bottom = worldPos;
            npc.netUpdate = true;
            return idx;
        }

        public static AtlasActorPrefab BuildScaledExilePrefab(int mapTier, ClassArchetype archetype, UnifiedRandom rng)
        {
            int tier = Math.Max(1, mapTier);
            string name = ExileNames[rng.Next(ExileNames.Length)];

            int baseLife = (int)Math.Clamp(950 * EndgameScalingMath.GetHealthMultiplier(tier), 950, 250000);
            int baseDef = 16 + EndgameScalingMath.GetDefenseBonus(tier);
            int baseDmg = (int)Math.Clamp(42 * EndgameScalingMath.GetDamageMultiplier(tier), 42, 650);

            var prefab = new AtlasActorPrefab
            {
                PrefabId = $"endgame_exile_{tier}_{rng.Next(10000, 99999)}",
                DisplayName = $"{name} (T{tier} Exile)",
                Role = ActorRole.HostileExile,
                Archetype = archetype,
                Tier = tier,
                BaseMaxLife = baseLife,
                BaseDefense = baseDef,
                BaseDamage = baseDmg,
                HairStyle = rng.Next(1, 50),
                HairColor = new Color(rng.Next(40, 240), rng.Next(40, 240), rng.Next(40, 240)),
                SkinColor = new Color(215, 175, 145),
                EyeColor = new Color(255, 180, 60)
            };

            EquipTieredGear(prefab.GearSlots, archetype, tier, rng);
            return prefab;
        }

        private static void EquipTieredGear(Item[] slots, ClassArchetype archetype, int tier, UnifiedRandom rng)
        {
            if (slots == null || slots.Length < AtlasActorPrefab.TotalGearSlots)
                return;

            // Armor progression by tier bracket
            int headId, bodyId, legsId;
            if (tier >= 10)
            {
                headId = ItemID.BeetleHelmet;
                bodyId = ItemID.BeetleScaleMail;
                legsId = ItemID.BeetleLeggings;
            }
            else if (tier >= 7)
            {
                headId = ItemID.ChlorophyteMask;
                bodyId = ItemID.ChlorophytePlateMail;
                legsId = ItemID.ChlorophyteGreaves;
            }
            else if (tier >= 4)
            {
                headId = ItemID.HallowedHelmet;
                bodyId = ItemID.HallowedPlateMail;
                legsId = ItemID.HallowedGreaves;
            }
            else
            {
                headId = ItemID.CobaltHelmet;
                bodyId = ItemID.CobaltBreastplate;
                legsId = ItemID.CobaltLeggings;
            }

            // Weapon progression by archetype & tier (using exact tModLoader internal ItemID names)
            int weaponId = archetype switch
            {
                ClassArchetype.Warrior => tier >= 9 ? ItemID.TerraBlade : (tier >= 6 ? ItemID.TrueExcalibur : (tier >= 3 ? ItemID.Excalibur : ItemID.NightsEdge)),
                ClassArchetype.Ranger => tier >= 9 ? ItemID.VortexBeater : (tier >= 6 ? ItemID.ChlorophyteShotbow : (tier >= 3 ? ItemID.Megashark : ItemID.PhoenixBlaster)),
                ClassArchetype.Sorcerer => tier >= 9 ? ItemID.NebulaArcanum : (tier >= 6 ? ItemID.SpectreStaff : (tier >= 3 ? ItemID.CrystalStorm : ItemID.WaterBolt)),
                ClassArchetype.Summoner => tier >= 9 ? ItemID.RainbowWhip : (tier >= 6 ? ItemID.MaceWhip : (tier >= 3 ? ItemID.SwordWhip : ItemID.ThornWhip)),
                _ => ItemID.Excalibur
            };

            int accId = tier >= 8
                ? (rng.NextBool() ? ItemID.CelestialShell : ItemID.DestroyerEmblem)
                : (tier >= 4 ? ItemID.AvengerEmblem : ItemID.ObsidianShield);

            slots[AtlasActorPrefab.SlotHead] = CreateItem(headId);
            slots[AtlasActorPrefab.SlotBody] = CreateItem(bodyId);
            slots[AtlasActorPrefab.SlotLegs] = CreateItem(legsId);
            slots[AtlasActorPrefab.SlotAccessory] = CreateItem(accId);
            slots[AtlasActorPrefab.SlotWeapon] = CreateItem(weaponId);
        }

        private static Item CreateItem(int itemId)
        {
            Item item = new Item();
            item.SetDefaults(itemId);
            return item;
        }
    }

    #endregion

    #region Monster Rarity, Affixes & Infinite Scaling

    public class AtlasMonsterRarityGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        public MonsterRarity Rarity { get; private set; } = MonsterRarity.Normal;
        public MonsterAffixFlags Affixes { get; private set; } = MonsterAffixFlags.None;
        public bool IsEndgameMiniBoss { get; set; } = false;

        private bool _initialized;
        private bool _berserkTriggered;
        private int _mirrorStrikeCooldown;
        private int _moltenCooldown;
        private string _cachedAffixLine = "";

        private static readonly MonsterAffixFlags[] RollableAffixes =
        {
            MonsterAffixFlags.ShieldBreaker,
            MonsterAffixFlags.WardenSlayer,
            MonsterAffixFlags.Hasted,
            MonsterAffixFlags.Molten,
            MonsterAffixFlags.MirrorStrike,
            MonsterAffixFlags.Vampiric,
            MonsterAffixFlags.Armored,
            MonsterAffixFlags.Berserker
        };

        public override void OnSpawn(NPC npc, IEntitySource source)
        {
            if (_initialized)
                return;

            if (SubworldSystem.IsActive<BossDomainSubworld>())
                return;

            if (BaseDungeonSubworld.ActiveProfile == null && !EndgameRunManager.IsEndgameActive)
                return;

            if (npc.friendly || npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type] || npc.CountsAsACritter || npc.dontTakeDamage || npc.lifeMax <= 5)
                return;

            if (npc.ModNPC is AtlasActorNPC)
            {
                _initialized = true;
                return;
            }

            _initialized = true;

            MapRunContext run = EndgameRunManager.ActiveRun;
            int tier = EndgameRunManager.CurrentEffectiveTier;

            // Apply extra scaling above Tier 8 cleanly on top of existing Tier 1-8 scaling
            if (tier > 8)
            {
                float hpRatio = EndgameScalingMath.GetPostTier8HealthRatio(tier);
                float dmgRatio = EndgameScalingMath.GetPostTier8DamageRatio(tier);
                int extraDef = (tier - 8) * 4;

                npc.lifeMax = Math.Max(npc.lifeMax, (int)Math.Min((long)(npc.lifeMax * hpRatio), 5000000));
                npc.life = npc.lifeMax;
                npc.damage = Math.Max(npc.damage, (int)Math.Min(npc.damage * dmgRatio, 900));
                npc.defense += extraDef;
            }

            MonsterRarity minRarity = run?.MinimumEnemyRarity ?? MonsterRarity.Normal;
            float rareChance = 0.04f + (run?.RareChanceBonus ?? 0f);
            float magicChance = 0.16f + (run?.MagicChanceBonus ?? 0f);

            float roll = Main.rand.NextFloat();
            if (roll < rareChance)
                Rarity = MonsterRarity.Rare;
            else if (roll < rareChance + magicChance)
                Rarity = MonsterRarity.Magic;
            else
                Rarity = MonsterRarity.Normal;

            if (Rarity < minRarity)
                Rarity = minRarity;

            if (Rarity == MonsterRarity.Normal)
                return;

            ApplyRarityAndAffixes(npc, run);
        }

        public void PromoteToMiniBoss(NPC npc, int tier)
        {
            IsEndgameMiniBoss = true;
            Rarity = MonsterRarity.Rare;
            _initialized = true;

            ApplyRarityAndAffixes(npc, EndgameRunManager.ActiveRun, bonusAffixes: 1);
            npc.lifeMax = (int)Math.Min(npc.lifeMax * 2.2f, 8000000);
            npc.life = npc.lifeMax;
            npc.scale = Math.Max(npc.scale, 1.32f);
            npc.knockBackResist *= 0.2f;
            _cachedAffixLine = "[Mini-Boss] " + _cachedAffixLine;
            npc.netUpdate = true;
        }

        private void ApplyRarityAndAffixes(NPC npc, MapRunContext run, int bonusAffixes = 0)
        {
            int affixTarget = (Rarity == MonsterRarity.Rare ? Main.rand.Next(3, 5) : Main.rand.Next(1, 3)) + bonusAffixes;
            Affixes = run?.GlobalForcedAffixes ?? MonsterAffixFlags.None;

            int attempts = 0;
            while (CountFlags(Affixes) < affixTarget && attempts < 20)
            {
                Affixes |= RollableAffixes[Main.rand.Next(RollableAffixes.Length)];
                attempts++;
            }

            float hpMult = Rarity == MonsterRarity.Rare ? 2.35f : 1.45f;
            float dmgMult = Rarity == MonsterRarity.Rare ? 1.35f : 1.15f;

            if (Affixes.HasFlag(MonsterAffixFlags.Armored))
                npc.defense += 14 + (EndgameRunManager.CurrentEffectiveTier * 2);

            npc.lifeMax = (int)Math.Min(npc.lifeMax * hpMult, 8000000);
            npc.life = npc.lifeMax;
            npc.damage = (int)Math.Min(npc.damage * dmgMult, 1200);
            npc.scale = Math.Max(npc.scale, Rarity == MonsterRarity.Rare ? 1.16f : 1.07f);
            npc.knockBackResist *= Rarity == MonsterRarity.Rare ? 0.45f : 0.75f;

            _mirrorStrikeCooldown = Main.rand.Next(120, 210);
            _moltenCooldown = 45;
            _cachedAffixLine = BuildAffixLabel(Rarity, Affixes);
            npc.netUpdate = true;
        }

        public override void AI(NPC npc)
        {
            if (Rarity == MonsterRarity.Normal || !npc.active)
                return;

            // Subtle rarity aura particles
            if (Main.rand.NextBool(Rarity == MonsterRarity.Rare ? 5 : 11))
            {
                int dustType = Rarity == MonsterRarity.Rare ? DustID.GoldFlame : DustID.BlueTorch;
                Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, dustType, 0f, -0.6f, 120, default, 1.0f);
                d.noGravity = true;
            }

            // Hasted movement nudge
            if (Affixes.HasFlag(MonsterAffixFlags.Hasted) && npc.velocity.LengthSquared() > 0.25f)
            {
                npc.position += npc.velocity * 0.16f;
            }

            // Berserker enrage under 50% life
            if (!_berserkTriggered && Affixes.HasFlag(MonsterAffixFlags.Berserker) && npc.life < npc.lifeMax * 0.5f)
            {
                _berserkTriggered = true;
                npc.damage = (int)(npc.damage * 1.25f);
                CombatText.NewText(npc.Hitbox, Color.OrangeRed, "Enraged!", dramatic: false);
            }

            if (_moltenCooldown > 0)
                _moltenCooldown--;

            // Mirror-Strike fires aimed arcane bolts
            if (Affixes.HasFlag(MonsterAffixFlags.MirrorStrike) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (_mirrorStrikeCooldown > 0)
                {
                    _mirrorStrikeCooldown--;
                }
                else
                {
                    int closest = Player.FindClosest(npc.position, npc.width, npc.height);
                    if (closest >= 0 && closest < Main.maxPlayers)
                    {
                        Player target = Main.player[closest];
                        float dist = Vector2.Distance(npc.Center, target.Center);
                        if (target.active && !target.dead && dist < 560f && Collision.CanHitLine(npc.position, npc.width, npc.height, target.position, target.width, target.height))
                        {
                            Vector2 vel = Vector2.Normalize(target.Center - npc.Center) * 9.5f;
                            int projDmg = Math.Max(14, npc.damage / (Main.masterMode ? 4 : (Main.expertMode ? 3 : 2)));
                            int p = Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, vel, ProjectileID.PurpleLaser, projDmg, 1f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles)
                            {
                                Main.projectile[p].hostile = true;
                                Main.projectile[p].friendly = false;
                                Main.projectile[p].netUpdate = true;
                            }
                            _mirrorStrikeCooldown = Rarity == MonsterRarity.Rare ? 150 : 210;
                        }
                    }
                }
            }
        }

        public override void OnHitPlayer(NPC npc, Player target, Player.HurtInfo hurtInfo)
        {
            if (Rarity == MonsterRarity.Normal || target == null || !target.active)
                return;

            var prog = target.GetModPlayer<AtlasProgressionPlayer>();

            if (Affixes.HasFlag(MonsterAffixFlags.ShieldBreaker) && prog.CurrentEnergyShield > 0f)
            {
                float drain = Math.Max(15f, prog.MaxEnergyShield * 0.15f);
                prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - drain);
                CombatText.NewText(target.Hitbox, Color.Cyan, $"-{(int)drain} ES", dramatic: false);
            }

            if (Affixes.HasFlag(MonsterAffixFlags.WardenSlayer) && prog.CurrentWard > 0f)
            {
                float drain = Math.Max(12f, prog.MaxWard * 0.20f);
                prog.CurrentWard = Math.Max(0f, prog.CurrentWard - drain);
                CombatText.NewText(target.Hitbox, Color.MediumPurple, $"-{(int)drain} Ward", dramatic: false);
            }

            if (Affixes.HasFlag(MonsterAffixFlags.Vampiric))
            {
                int heal = Math.Max(15, (int)(npc.lifeMax * 0.04f));
                npc.life = Math.Min(npc.lifeMax, npc.life + heal);
                npc.HealEffect(heal);
            }
        }

        public override void HitEffect(NPC npc, NPC.HitInfo hit)
        {
            if (Rarity == MonsterRarity.Normal || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (Affixes.HasFlag(MonsterAffixFlags.Molten) && _moltenCooldown <= 0)
            {
                _moltenCooldown = 75;
                int bolts = npc.life <= 0 ? 4 : 2;
                int projDmg = Math.Max(14, npc.damage / (Main.masterMode ? 4 : (Main.expertMode ? 3 : 2)));

                for (int i = 0; i < bolts; i++)
                {
                    Vector2 vel = new Vector2(Main.rand.NextFloat(-4.5f, 4.5f), Main.rand.NextFloat(-7.5f, -3.5f));
                    int p = Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, vel, ProjectileID.BallofFire, projDmg, 1f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                        Main.projectile[p].netUpdate = true;
                    }
                }
            }
        }

        public override void OnKill(NPC npc)
        {
            if (Rarity == MonsterRarity.Normal || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            MapRunContext run = EndgameRunManager.ActiveRun;
            int tier = EndgameRunManager.CurrentEffectiveTier;
            float qty = run?.LootQuantityMultiplier ?? 1f;

            int dropRolls = IsEndgameMiniBoss ? 3 : (Rarity == MonsterRarity.Rare ? 2 : 1);
            float chance = Rarity == MonsterRarity.Rare ? 0.85f : 0.35f;

            for (int i = 0; i < dropRolls; i++)
            {
                if (Main.rand.NextFloat() < Math.Min(1f, chance * qty))
                {
                    string orbName = EndgameTrapAndEncounterInjector.RollEndgameOrb(tier, Rarity, Main.rand);
                    if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                    {
                        Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, orb.Type);
                    }
                }
            }
        }

        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (Rarity == MonsterRarity.Normal || string.IsNullOrEmpty(_cachedAffixLine))
                return;

            Player local = Main.LocalPlayer;
            if (local == null || !local.active || Vector2.Distance(local.Center, npc.Center) > 480f)
                return;

            // Stagger labels vertically when Magic/Rare enemies overlap horizontally
            int stackIndex = 0;
            for (int i = 0; i < npc.whoAmI; i++)
            {
                NPC other = Main.npc[i];
                if (other.active && !other.friendly
                    && Math.Abs(other.Center.X - npc.Center.X) < 72f
                    && Math.Abs(other.Top.Y - npc.Top.Y) < 36f
                    && other.TryGetGlobalNPC(out AtlasMonsterRarityGlobalNPC otherRarity)
                    && otherRarity.Rarity != MonsterRarity.Normal)
                {
                    stackIndex++;
                }
            }

            var font = FontAssets.MouseText.Value;
            Vector2 labelSize = font.MeasureString(_cachedAffixLine) * 0.68f;
            Vector2 drawPos = npc.Top - screenPos - new Vector2(0f, 16f + (stackIndex * 16f));
            Color textColor = Rarity == MonsterRarity.Rare ? new Color(255, 215, 70) : new Color(115, 195, 255);

            Utils.DrawBorderStringFourWay(
                spriteBatch,
                font,
                _cachedAffixLine,
                drawPos.X,
                drawPos.Y,
                textColor,
                Color.Black,
                new Vector2(labelSize.X * 0.5f / 0.68f, labelSize.Y / 0.68f),
                0.68f
            );
        }

        private static int CountFlags(MonsterAffixFlags flags)
        {
            int v = (int)flags;
            int count = 0;
            while (v != 0)
            {
                count += v & 1;
                v >>= 1;
            }
            return count;
        }

        private static string BuildAffixLabel(MonsterRarity rarity, MonsterAffixFlags flags)
        {
            List<string> tags = new List<string>(4);
            if (flags.HasFlag(MonsterAffixFlags.ShieldBreaker)) tags.Add("ES-Drain");
            if (flags.HasFlag(MonsterAffixFlags.WardenSlayer)) tags.Add("Ward-Break");
            if (flags.HasFlag(MonsterAffixFlags.Hasted)) tags.Add("Hasted");
            if (flags.HasFlag(MonsterAffixFlags.Molten)) tags.Add("Molten");
            if (flags.HasFlag(MonsterAffixFlags.MirrorStrike)) tags.Add("Arcane");
            if (flags.HasFlag(MonsterAffixFlags.Vampiric)) tags.Add("Vampiric");
            if (flags.HasFlag(MonsterAffixFlags.Armored)) tags.Add("Armored");
            if (flags.HasFlag(MonsterAffixFlags.Berserker)) tags.Add("Berserk");

            string prefix = rarity == MonsterRarity.Rare ? "Rare" : "Magic";
            return tags.Count > 0 ? $"{prefix}: {string.Join(" · ", tags.Take(3))}" : prefix;
        }
    }

    public class EndgameTrapScalingGlobalProjectile : GlobalProjectile
    {
        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (BaseDungeonSubworld.ActiveProfile == null && !EndgameRunManager.IsEndgameActive)
                return;

            if (projectile.type == ProjectileID.PoisonDart
                || projectile.type == ProjectileID.PoisonDartTrap
                || projectile.type == ProjectileID.FlamethrowerTrap
                || projectile.type == ProjectileID.FlamesTrap
                || projectile.type == ProjectileID.SpikyBallTrap
                || projectile.type == ProjectileID.SpearTrap)
            {
                int tier = EndgameRunManager.CurrentEffectiveTier;
                projectile.damage = EndgameScalingMath.GetTrapDamage(tier);
                projectile.netUpdate = true;
            }
        }
    }

    #endregion

    #region Test Command (/endgamemap)

    public class EndgameMapCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "endgamemap";
        public override string Usage => "/endgamemap <tier> [dungeon|lihzahrd|sandstone|hallowed|frost|hell|granite|fungal] [magic|rare|exiles|traps|swarm|deadends]";
        public override string Description => "Launches a scalable endgame map with custom tier, traps, dead-ends, and modifiers.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            int tier = 9;
            if (args.Length >= 1 && int.TryParse(args[0], out int parsedTier))
            {
                tier = Math.Max(1, parsedTier);
            }

            MapProfile profile = new LihzahrdProfile();
            if (args.Length >= 2)
            {
                profile = args[1].ToLowerInvariant() switch
                {
                    "dungeon" => new DungeonProfile(),
                    "lihzahrd" or "temple" => new LihzahrdProfile(),
                    "sandstone" or "toltec" => new SandstoneProfile(),
                    "hallowed" => new HallowedProfile(),
                    "frost" or "ice" => new CryoFrostProfile(),
                    "hell" or "obsidian" => new HellforgeProfile(),
                    "granite" => new GraniteProfile(),
                    "fungal" or "mushroom" => new FungalProfile(),
                    _ => new LihzahrdProfile()
                };
            }

            List<MapModifierId> mods = new();
            for (int i = 2; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "magic": mods.Add(MapModifierId.AllMagicMinimum); break;
                    case "rare": mods.Add(MapModifierId.BloodlineRarePacks); break;
                    case "exiles": mods.Add(MapModifierId.TwinExileAmbush); break;
                    case "traps": mods.Add(MapModifierId.SearingTraps); break;
                    case "swarm": mods.Add(MapModifierId.DoublePackSize); break;
                    case "deadends": mods.Add(MapModifierId.LabyrinthDeadEnds); break;
                    case "haste": mods.Add(MapModifierId.HastedMonsters); break;
                    case "miniboss": mods.Add(MapModifierId.OverchargedBoss); break;
                    case "reliquary":
                    case "reliquaries": mods.Add(MapModifierId.CursedReliquaries); break;
                }
            }

            MapRunContext ctx = MapRunContext.CreateEndgameMap(profile, tier, mods.ToArray());
            EndgameRunManager.BeginRun(ctx);

            caller.Reply($"Launching Endgame Map: {profile.DisplayName} (Tier {ctx.MapTier}, M-Lvl {ctx.MonsterLevel}, Dead-Ends: {ctx.DeadEndBranchCount}, Mods: {ctx.Modifiers.Count})", Color.Gold);
            SubworldSystem.Enter<BaseDungeonSubworld>();
        }
    }

    #endregion
}