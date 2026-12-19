using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SubworldLibrary;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Generation;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.WorldBuilding;
using WarpedAtlas.Content.NPCs;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Content.Tiles;
using WarpedAtlas.Content.UI;

namespace WarpedAtlas.Content.Endgame
{
    #region Boss Rush Wave Catalogue

    public class BossRushWaveSpec
    {
        public int WaveNumber { get; init; }
        public string Title { get; init; }
        public string Subtitle { get; init; }
        public int[] BossNpcTypes { get; init; }
        public bool IsFinale { get; init; }
        public bool NightSky { get; init; }
    }

    public static class BossRushWaveCatalogue
    {
        public static List<BossRushWaveSpec> BuildGauntlet(bool twinMode)
        {
            if (twinMode)
            {
                return new List<BossRushWaveSpec>
                {
                    new BossRushWaveSpec
                    {
                        WaveNumber = 1,
                        Title = "Twin Apex I: Crypt & Stone",
                        Subtitle = "Ossuary of Mictlan + Tepeyollotl, Heart of Stone",
                        BossNpcTypes = new[] { ModContent.NPCType<ApexSovereignNPC>(), ModContent.NPCType<ApexColossusNPC>() },
                        NightSky = true
                    },
                    new BossRushWaveSpec
                    {
                        WaveNumber = 2,
                        Title = "Twin Apex II: Gale & Triad",
                        Subtitle = "Ehecatl, Sovereign of Gales + Quetzal's High Priest",
                        BossNpcTypes = new[] { ModContent.NPCType<ApexPharaohNPC>(), ModContent.NPCType<ApexSeraphNPC>() }
                    },
                    new BossRushWaveSpec
                    {
                        WaveNumber = 3,
                        Title = "Twin Apex III: Peak & Foundry",
                        Subtitle = "Tri-Crest Quetzal + Xiuhtecuhtli, Molten Rancor",
                        BossNpcTypes = new[] { ModContent.NPCType<ApexCryoTitanNPC>(), ModContent.NPCType<ApexInfernalNPC>() },
                        NightSky = true
                    },
                    new BossRushWaveSpec
                    {
                        WaveNumber = 4,
                        Title = "Twin Apex IV: Fault & Xibalba",
                        Subtitle = "Ollin, the Buried Blade + Twin Lords of Xibalba",
                        BossNpcTypes = new[] { ModContent.NPCType<ApexGraniteCoreNPC>(), ModContent.NPCType<ApexFungalLordNPC>() },
                        NightSky = true
                    },
                    new BossRushWaveSpec
                    {
                        WaveNumber = 5,
                        Title = "FINALE: THE UNCHAINED WAR GOLEM",
                        Subtitle = "No Timer. No Mercy. Shatter the Crucible Sovereign.",
                        BossNpcTypes = new[] { ModContent.NPCType<WarGolemBossNPC>() },
                        IsFinale = true
                    }
                };
            }

            return new List<BossRushWaveSpec>
            {
                new BossRushWaveSpec { WaveNumber = 1, Title = "Act I Apex: Ossuary of Mictlan", Subtitle = "Bone Mass Stampede & Crypt Imp Boulder Drops", BossNpcTypes = new[] { ModContent.NPCType<ApexSovereignNPC>() }, NightSky = true },
                new BossRushWaveSpec { WaveNumber = 2, Title = "Act II Apex: Tepeyollotl, Heart of Stone", Subtitle = "Escalating Crush Leaps & Twin-Fist Crossfire", BossNpcTypes = new[] { ModContent.NPCType<ApexColossusNPC>() } },
                new BossRushWaveSpec { WaveNumber = 3, Title = "Act III Apex: Ehecatl, Sovereign of Gales", Subtitle = "Enclosing Sandnadoes & Reflectable Gale Waves", BossNpcTypes = new[] { ModContent.NPCType<ApexPharaohNPC>() } },
                new BossRushWaveSpec { WaveNumber = 4, Title = "Act IV Apex: Quetzal's High Priest & The Triad", Subtitle = "Triad Masks & Phase 2 Magenta Laser Grid", BossNpcTypes = new[] { ModContent.NPCType<ApexSeraphNPC>() } },
                new BossRushWaveSpec { WaveNumber = 5, Title = "Act V Apex: Tri-Crest Quetzal", Subtitle = "Storm, Pyre & Glacier Elemental Crests", BossNpcTypes = new[] { ModContent.NPCType<ApexCryoTitanNPC>() }, NightSky = true },
                new BossRushWaveSpec { WaveNumber = 6, Title = "Act VI Apex: Xiuhtecuhtli, Molten Rancor", Subtitle = "Seismic Slams, Aftershocks & Lavaplumes", BossNpcTypes = new[] { ModContent.NPCType<ApexInfernalNPC>() }, NightSky = true },
                new BossRushWaveSpec { WaveNumber = 7, Title = "Act VII Apex: Ollin, the Buried Blade", Subtitle = "4-Weapon Stance Master & Somersault Cleaves", BossNpcTypes = new[] { ModContent.NPCType<ApexGraniteCoreNPC>() } },
                new BossRushWaveSpec { WaveNumber = 8, Title = "Act VIII Apex: Twin Lords of Xibalba", Subtitle = "Hun-Came & Vucub-Came - Dual-Tempo Soul Absorption", BossNpcTypes = new[] { ModContent.NPCType<ApexFungalLordNPC>() }, NightSky = true },
                new BossRushWaveSpec { WaveNumber = 9, Title = "FINALE: THE UNCHAINED WAR GOLEM", Subtitle = "No Timer. No Mercy. Shatter the Crucible Sovereign.", BossNpcTypes = new[] { ModContent.NPCType<WarGolemBossNPC>() }, IsFinale = true }
            };
        }
    }

    #endregion

    #region Boss Rush Crucible Subworld (Safe Borders + Sealed Altar Exit Loop)

    public class BossRushArenaSubworld : Subworld
    {
        public override int Width => 480;
        public override int Height => 220;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => false;

        // Disjoint from Colosseum shark-pit X range (142..178) so WarGolemBossNPC never mistakes Crucible floor for pit
        public const int ArenaLeftX = 200;
        public const int ArenaRightX = 380;
        public const int ArenaCenterX = 290;
        public const int CeilingY = 52;
        public const int FloorY = 136;

        public const int AltarX = ArenaLeftX + 10;
        public const int AltarY = FloorY;

        public static Rectangle ArenaPlayBounds => new Rectangle(ArenaLeftX + 2, CeilingY + 2, (ArenaRightX - ArenaLeftX) - 4, (FloorY - CeilingY) - 2);
        public static bool AltarUnsealed { get; private set; }

        public override List<GenPass> Tasks => new List<GenPass>
        {
            new PassLegacy("Forging War Golem's Crucible", (progress, configuration) =>
            {
                try
                {
                    progress.Message = "Forging the War Golem's Crucible...";

                    ushort brick = TileID.ObsidianBrick;
                    ushort trim = TileID.StoneSlab;
                    ushort gold = TileID.GoldBrick;
                    ushort wall = WallID.ObsidianBrickUnsafe;

                    // 1. Solid Obsidian & StoneSlab Crucible Foundation (well within 42-tile safe border)
                    for (int x = ArenaLeftX - 18; x <= ArenaRightX + 18; x++)
                    {
                        for (int y = FloorY; y <= FloorY + 22; y++)
                        {
                            Tile t = Main.tile[x, y];
                            t.HasTile = true;
                            t.TileType = (y == FloorY) ? trim : ((y == FloorY + 1 && x % 6 == 0) ? gold : brick);
                            t.WallType = wall;
                            t.IsHalfBlock = false;
                            t.Slope = SlopeType.Solid;
                            t.IsActuated = false;
                        }
                    }

                    // 2. Towering Outer Crucible Pillars (Left & Right)
                    for (int y = CeilingY; y <= FloorY; y++)
                    {
                        for (int dx = 0; dx < 8; dx++)
                        {
                            Tile leftWall = Main.tile[ArenaLeftX - 8 + dx, y];
                            leftWall.HasTile = true;
                            leftWall.TileType = (dx == 7 && y % 4 == 0) ? gold : brick;

                            Tile rightWall = Main.tile[ArenaRightX + 1 + dx, y];
                            rightWall.HasTile = true;
                            rightWall.TileType = (dx == 0 && y % 4 == 0) ? gold : brick;
                        }
                    }

                    // 3. Low Obsidian Backdrop Wall & Sconce Torches
                    for (int x = ArenaLeftX; x <= ArenaRightX; x++)
                    {
                        for (int y = FloorY - 12; y < FloorY; y++)
                        {
                            Tile bg = Main.tile[x, y];
                            bg.WallType = wall;
                        }

                        if (x % 14 == 0)
                        {
                            WorldGen.PlaceTile(x, FloorY - 7, TileID.Torches, mute: true, forced: true, style: 0);
                        }
                    }

                    // 4. Three Wide Aerial Combat Platform Tiers for Flying Apex Bosses
                    PlacePlatformSpan(ArenaLeftX + 18, ArenaRightX - 10, FloorY - 12);
                    PlacePlatformSpan(ArenaLeftX + 24, ArenaRightX - 24, FloorY - 25);
                    PlacePlatformSpan(ArenaCenterX - 38, ArenaCenterX + 38, FloorY - 38);

                    // 5. West Terrace MapAltarTile sealed in ActiveStoneBlock
                    for (int px = AltarX - 3; px <= AltarX + 3; px++)
                    {
                        Tile baseTile = Main.tile[px, AltarY];
                        baseTile.HasTile = true;
                        baseTile.TileType = gold;
                        baseTile.IsHalfBlock = false;
                        baseTile.Slope = SlopeType.Solid;
                    }

                    for (int cx = AltarX - 2; cx <= AltarX + 2; cx++)
                    {
                        for (int cy = AltarY - 4; cy <= AltarY - 1; cy++)
                        {
                            Tile clear = Main.tile[cx, cy];
                            clear.HasTile = false;
                        }
                    }

                    bool placed = WorldGen.PlaceObject(AltarX, AltarY - 1, ModContent.TileType<MapAltarTile>(), mute: true);
                    if (!placed)
                    {
                        ushort altarType = (ushort)ModContent.TileType<MapAltarTile>();
                        for (int ax = 0; ax < 3; ax++)
                        {
                            for (int ay = 0; ay < 4; ay++)
                            {
                                Tile t = Main.tile[AltarX - 1 + ax, AltarY - 4 + ay];
                                t.HasTile = true;
                                t.TileType = altarType;
                                t.TileFrameX = (short)(ax * 18);
                                t.TileFrameY = (short)(ay * 18);
                            }
                        }
                    }

                    for (int gx = AltarX - 3; gx <= AltarX + 3; gx++)
                    {
                        for (int gy = AltarY - 5; gy <= AltarY - 1; gy++)
                        {
                            if (gx == AltarX - 3 || gx == AltarX + 3 || gy == AltarY - 5)
                            {
                                Tile seal = Main.tile[gx, gy];
                                seal.HasTile = true;
                                seal.TileType = TileID.ActiveStoneBlock;
                                seal.IsActuated = false;
                            }
                        }
                    }

                    // Frame all placed tiles
                    for (int x = ArenaLeftX - 18; x <= ArenaRightX + 18; x++)
                    {
                        for (int y = CeilingY; y <= FloorY + 22; y++)
                        {
                            WorldGen.SquareTileFrame(x, y, true);
                        }
                    }

                    Main.spawnTileX = ArenaLeftX + 26;
                    Main.spawnTileY = FloorY - 3;
                    AltarUnsealed = false;
                }
                catch (Exception ex)
                {
                    ModLoader.GetMod("WarpedAtlas")?.Logger.Error("BossRushArenaSubworld generation failed", ex);
                }
            })
        };

        private static void PlacePlatformSpan(int leftX, int rightX, int y)
        {
            for (int x = leftX; x <= rightX; x++)
            {
                WorldGen.PlaceTile(x, y, TileID.Platforms, mute: true, forced: true, style: 13);
            }
        }

        public static void SetAltarSealed(bool sealedState)
        {
            if (!SubworldSystem.IsActive<BossRushArenaSubworld>())
                return;

            AltarUnsealed = !sealedState;
            BaseDungeonSubworld.GateHasOpened = !sealedState;

            for (int gx = AltarX - 3; gx <= AltarX + 3; gx++)
            {
                for (int gy = AltarY - 5; gy <= AltarY - 1; gy++)
                {
                    if (gx == AltarX - 3 || gx == AltarX + 3 || gy == AltarY - 5)
                    {
                        Tile seal = Main.tile[gx, gy];
                        if (sealedState)
                        {
                            seal.HasTile = true;
                            seal.TileType = TileID.ActiveStoneBlock;
                            seal.IsActuated = false;
                        }
                        else if (seal.HasTile && seal.TileType == TileID.ActiveStoneBlock)
                        {
                            seal.HasTile = false;
                            if (!Main.dedServ)
                            {
                                Vector2 pos = new Vector2(gx * 16f + 8f, gy * 16f + 8f);
                                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, Main.rand.NextVector2Circular(3.5f, 3.5f), 80, default, 1.5f);
                                d.noGravity = true;
                            }
                        }
                    }
                }
            }

            if (!sealedState)
            {
                SoundEngine.PlaySound(SoundID.Unlock, new Vector2(AltarX * 16f, (AltarY - 2) * 16f));
            }
        }

        public override void OnEnter()
        {
            BaseDungeonSubworld.ActiveProfile = null;
            WorldGen.spawnHardBoss = 0;
            BossRushDirectorSystem.StartGauntlet();
        }

        public override void OnExit()
        {
            BossRushDirectorSystem.ResetState();
            EndgameRunManager.ClearRun();
        }

        public override void Update()
        {
            bool nightWave = BossRushDirectorSystem.CurrentWave?.NightSky ?? false;
            Main.dayTime = !nightWave;
            Main.time = nightWave ? 16200.0 : 27000.0;
            Main.bloodMoon = false;
            Main.eclipse = false;
            Main.invasionType = 0;
            WorldGen.spawnHardBoss = 0;
        }
    }

    #endregion

    #region Boss Rush Director, Containment & Crucible HUD

    public enum BossRushPhase
    {
        Idle,
        WaveCountdown,
        WaveActive,
        Victory,
        Defeat
    }

    public class BossRushDirectorSystem : ModSystem
    {
        public static BossRushPhase Phase { get; private set; } = BossRushPhase.Idle;
        public static int ActiveRushTier { get; private set; } = 1;
        public static bool TwinModeActive { get; private set; }
        public static bool NoBreatherVow { get; private set; }
        public static bool OverclockedVow { get; private set; }
        public static int StartingWaveIndex { get; private set; } = 0;

        public static List<BossRushWaveSpec> Gauntlet { get; private set; } = new();
        public static int CurrentWaveIndex { get; private set; } = 0;
        public static BossRushWaveSpec CurrentWave => (CurrentWaveIndex >= 0 && CurrentWaveIndex < Gauntlet.Count) ? Gauntlet[CurrentWaveIndex] : null;

        private static readonly List<int> _activeBossIndices = new();
        private static readonly Dictionary<int, float> _smoothedHpRatios = new();
        private static int _countdownTicks;
        private static string _bannerTitle = "";
        private static string _bannerSubtitle = "";

        public static void RegisterDynamicBoss(int npcIndex)
        {
            if (!SubworldSystem.IsActive<BossRushArenaSubworld>())
                return;

            if (npcIndex < 0 || npcIndex >= Main.maxNPCs || !Main.npc[npcIndex].active)
                return;

            if (!_activeBossIndices.Contains(npcIndex))
            {
                bool isTwin = CurrentWave != null && CurrentWave.BossNpcTypes.Length > 1;
                ApexBossHelper.ApplyRushScaling(Main.npc[npcIndex], ActiveRushTier, CurrentWaveIndex, OverclockedVow, isTwin);
                _activeBossIndices.Add(npcIndex);
            }
        }

        public static void QueueAndEnterRush(int rushTier, bool twinMode, bool noBreather, bool overclocked, int startWave = 1)
        {
            ActiveRushTier = Math.Max(1, rushTier);
            TwinModeActive = twinMode;
            NoBreatherVow = noBreather;
            OverclockedVow = overclocked;

            Gauntlet = BossRushWaveCatalogue.BuildGauntlet(twinMode);
            StartingWaveIndex = Math.Clamp(startWave - 1, 0, Math.Max(0, Gauntlet.Count - 1));

            int mapTier = 11 + (ActiveRushTier - 1) * 3 + (overclocked ? 2 : 0);
            float qtyMult = 1.25f + (ActiveRushTier * 0.20f) + (noBreather ? 0.30f : 0f) + (twinMode ? 0.35f : 0f);
            float rarityMult = 1.35f + (ActiveRushTier * 0.22f) + (overclocked ? 0.50f : 0f) + (twinMode ? 0.60f : 0f);

            var ctx = new MapRunContext
            {
                Activity = EndgameActivityType.BossRush,
                Profile = new HellforgeProfile(),
                MapTier = mapTier,
                DepthOrLayer = ActiveRushTier,
                LootQuantityMultiplier = qtyMult,
                LootRarityMultiplier = rarityMult
            };

            EndgameRunManager.BeginRun(ctx);
            SubworldSystem.Enter<BossRushArenaSubworld>();
        }

        public static void StartGauntlet()
        {
            _activeBossIndices.Clear();
            _smoothedHpRatios.Clear();
            if (Gauntlet == null || Gauntlet.Count == 0)
            {
                Gauntlet = BossRushWaveCatalogue.BuildGauntlet(TwinModeActive);
            }

            CurrentWaveIndex = Math.Clamp(StartingWaveIndex, 0, Gauntlet.Count - 1);
            BossRushArenaSubworld.SetAltarSealed(true);
            BeginWaveCountdown(initial: true);
        }

        public static void ResetState()
        {
            Phase = BossRushPhase.Idle;
            _activeBossIndices.Clear();
            _smoothedHpRatios.Clear();
            _countdownTicks = 0;
        }

        private static void BeginWaveCountdown(bool initial)
        {
            BossRushWaveSpec wave = CurrentWave;
            if (wave == null)
            {
                CompleteGauntletVictory();
                return;
            }

            Phase = BossRushPhase.WaveCountdown;
            _countdownTicks = initial ? 150 : (NoBreatherVow ? 180 : 330);

            _bannerTitle = $"WAVE {wave.WaveNumber} / {Gauntlet.Count}: {wave.Title.ToUpperInvariant()}";
            _bannerSubtitle = wave.Subtitle;

            if (!initial)
            {
                RefillPlayerBetweenWaves();
                DropIntermissionOrbs();
            }

            Main.NewText($"[c/ffaa44:BOSS RUSH TIER {ActiveRushTier} - Wave {wave.WaveNumber}/{Gauntlet.Count}: {wave.Title}]", 255, 210, 110);
            SoundEngine.PlaySound(SoundID.Roar);
        }

        private static void RefillPlayerBetweenWaves()
        {
            Player p = Main.LocalPlayer;
            if (p == null || !p.active || p.dead)
                return;

            int heal = (int)(p.statLifeMax2 * 0.35f);
            p.statLife = Math.Min(p.statLifeMax2, p.statLife + heal);
            p.HealEffect(heal);

            var prog = p.GetModPlayer<AtlasProgressionPlayer>();
            prog.CurrentEnergyShield = prog.MaxEnergyShield;
            prog.CurrentWard = prog.MaxWard;
            CombatText.NewText(p.Hitbox, new Color(115, 245, 160), "CRUCIBLE SURGE: +35% HP & FULL ES/WARD!", dramatic: false);
        }

        private static void DropIntermissionOrbs()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            Vector2 dropPos = new Vector2(BossRushArenaSubworld.ArenaCenterX * 16f, (BossRushArenaSubworld.FloorY - 8) * 16f);
            var src = new EntitySource_Misc("BossRushWaveOrbCache");
            int rolls = 1 + (TwinModeActive ? 1 : 0);
            for (int i = 0; i < rolls; i++)
            {
                string orbName = EndgameTrapAndEncounterInjector.RollEndgameOrb(EndgameRunManager.CurrentEffectiveTier, MonsterRarity.Rare, Main.rand);
                if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                {
                    Item.NewItem(src, dropPos + new Vector2(Main.rand.Next(-36, 37), 0f), orb.Type);
                }
            }
        }

        private static void SpawnCurrentWaveBosses()
        {
            BossRushWaveSpec wave = CurrentWave;
            if (wave == null || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            _activeBossIndices.Clear();
            _smoothedHpRatios.Clear();
            var source = new EntitySource_Misc("WarpedAtlasBossRushWave");
            bool isTwin = wave.BossNpcTypes.Length > 1;

            for (int i = 0; i < wave.BossNpcTypes.Length; i++)
            {
                int npcType = wave.BossNpcTypes[i];
                bool groundBoss = npcType == ModContent.NPCType<ApexSovereignNPC>()
                    || npcType == ModContent.NPCType<ApexColossusNPC>()
                    || npcType == ModContent.NPCType<ApexInfernalNPC>()
                    || npcType == ModContent.NPCType<ApexGraniteCoreNPC>()
                    || npcType == ModContent.NPCType<WarGolemBossNPC>();

                float xOffset = isTwin ? (i == 0 ? -240f : 240f) : 180f;
                float spawnX = BossRushArenaSubworld.ArenaCenterX * 16f + xOffset;
                float spawnY = groundBoss
                    ? (BossRushArenaSubworld.FloorY - 8) * 16f
                    : (BossRushArenaSubworld.FloorY - 26) * 16f;

                int idx = NPC.NewNPC(source, (int)spawnX, (int)spawnY, npcType);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    NPC npc = Main.npc[idx];
                    ApexBossHelper.ApplyRushScaling(npc, ActiveRushTier, CurrentWaveIndex, OverclockedVow, isTwin);

                    if (npc.ModNPC is ApexBossBase)
                    {
                        npc.ai[2] = BossRushArenaSubworld.ArenaCenterX;
                        npc.ai[3] = BossRushArenaSubworld.FloorY;
                    }
                    else if (npc.ModNPC is WarGolemBossNPC warGolem)
                    {
                        // Full lethal Boss Rush Finale - no 60s bailout!
                        warGolem.IsInterventionMode = false;
                    }

                    npc.netUpdate = true;
                    _activeBossIndices.Add(idx);
                }
            }

            SoundEngine.PlaySound(SoundID.Roar);
        }

        private static void CompleteGauntletVictory()
        {
            Phase = BossRushPhase.Victory;
            BossRushArenaSubworld.SetAltarSealed(false);

            Player player = Main.LocalPlayer;
            if (player != null && player.active)
            {
                var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                if (ActiveRushTier > prog.BossRushBestTier)
                {
                    prog.BossRushBestTier = ActiveRushTier;
                }

                _bannerTitle = $"BOSS RUSH TIER {ActiveRushTier} CONQUERED!";
                _bannerSubtitle = $"Best Tier: {prog.BossRushBestTier}  |  Collect your Colossus Spoils & use the west Map Altar to exit.";

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 rewardPos = new Vector2(BossRushArenaSubworld.ArenaCenterX * 16f, (BossRushArenaSubworld.FloorY - 6) * 16f);
                    var src = new EntitySource_Misc("BossRushGrandVictory");
                    int dropILvl = EndgameRunManager.CurrentItemLevel + 8;

                    int orbCount = 6 + (TwinModeActive ? 4 : 0) + (NoBreatherVow ? 2 : 0) + (OverclockedVow ? 2 : 0);
                    for (int i = 0; i < orbCount; i++)
                    {
                        string orbName = EndgameTrapAndEncounterInjector.RollEndgameOrb(EndgameRunManager.CurrentEffectiveTier + 2, MonsterRarity.Rare, Main.rand);
                        if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                        {
                            Item.NewItem(src, rewardPos + new Vector2(Main.rand.Next(-64, 65), 0f), orb.Type);
                        }
                    }

                    int[] rushSet = BossLootTableRegistry.GetSetPool(EndgameActivityType.BossRush);
                    int setDrops = TwinModeActive ? 2 : 1;
                    for (int s = 0; s < setDrops; s++)
                    {
                        BossLootTableRegistry.DropStampedItem(src, rewardPos + new Vector2(s * 24f - 12f, 0f), rushSet[Main.rand.Next(rushSet.Length)], dropILvl);
                    }

                    BossLootTableRegistry.DropStampedItem(src, rewardPos, ModContent.ItemType<CoreOfTheWarGolem>(), dropILvl + 4);
                    if (TwinModeActive || OverclockedVow)
                    {
                        int[] allUniques = BossLootTableRegistry.GetUniquePool(EndgameActivityType.EndgameMap);
                        BossLootTableRegistry.DropStampedItem(src, rewardPos + new Vector2(28f, 0f), allUniques[Main.rand.Next(allUniques.Length)], dropILvl + 4);
                    }
                }
            }

            Main.NewText($"[c/ffd700:CRUCIBLE CHAMPION! War Golem vanquished at Boss Rush Tier {ActiveRushTier}! West Map Altar unsealed!]", 255, 225, 95);
            SoundEngine.PlaySound(SoundID.Item4);
        }

        public override void PostUpdateWorld()
        {
            if (!SubworldSystem.IsActive<BossRushArenaSubworld>())
                return;

            Player player = Main.LocalPlayer;
            if (player != null && player.active && player.dead && Phase is BossRushPhase.WaveActive or BossRushPhase.WaveCountdown)
            {
                Phase = BossRushPhase.Defeat;
                BossRushArenaSubworld.SetAltarSealed(false);
                _bannerTitle = $"FALLEN ON WAVE {CurrentWaveIndex + 1} / {Gauntlet.Count}";
                _bannerSubtitle = "Respawn and use the unsealed west Map Altar to regroup.";
                return;
            }

            if (BossRushArenaSubworld.AltarUnsealed && !Main.dedServ && Main.rand.NextBool(4))
            {
                Vector2 altarTop = new Vector2(BossRushArenaSubworld.AltarX * 16f + Main.rand.NextFloat(-18f, 18f), (BossRushArenaSubworld.AltarY - 4) * 16f);
                Dust d = Dust.NewDustPerfect(altarTop, DustID.GoldFlame, new Vector2(0f, -2.4f), 90, default, 1.25f);
                d.noGravity = true;
            }

            if (Phase == BossRushPhase.WaveCountdown)
            {
                _countdownTicks--;
                if (_countdownTicks <= 0)
                {
                    Phase = BossRushPhase.WaveActive;
                    SpawnCurrentWaveBosses();
                }
            }
            else if (Phase == BossRushPhase.WaveActive)
            {
                if (CountAliveBosses() <= 0)
                {
                    CurrentWaveIndex++;
                    if (CurrentWaveIndex >= Gauntlet.Count)
                    {
                        CompleteGauntletVictory();
                    }
                    else
                    {
                        BeginWaveCountdown(initial: false);
                    }
                }
            }
        }

        private static int CountAliveBosses()
        {
            int alive = 0;
            for (int i = _activeBossIndices.Count - 1; i >= 0; i--)
            {
                int idx = _activeBossIndices[i];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && !Main.npc[idx].friendly)
                {
                    alive++;
                }
            }
            return alive;
        }

        private static int GetCombinedBossHpPercent()
        {
            long cur = 0, max = 0;
            foreach (int idx in _activeBossIndices)
            {
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active)
                {
                    cur += Math.Max(0, Main.npc[idx].life);
                    max += Math.Max(1, Main.npc[idx].lifeMax);
                }
            }
            return max > 0 ? (int)Math.Round(cur * 100.0 / max) : 0;
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (!SubworldSystem.IsActive<BossRushArenaSubworld>() || Phase == BossRushPhase.Idle)
                return;

            int mouseTextIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: Boss Rush Crucible HUD",
                    delegate
                    {
                        DrawCrucibleHud(Main.spriteBatch);
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        private static void DrawCrucibleHud(SpriteBatch sb)
        {
            float cx = Main.screenWidth * 0.5f;
            Rectangle barRect = new Rectangle((int)(cx - 295f), 16, 590, 62);
            Utils.DrawInvBG(sb, barRect, new Color(28, 14, 16, 235));

            Color titleColor = Phase switch
            {
                BossRushPhase.Victory => new Color(115, 245, 135),
                BossRushPhase.Defeat => new Color(235, 85, 85),
                _ => (CurrentWave?.IsFinale == true ? new Color(255, 95, 70) : new Color(255, 200, 80))
            };

            Utils.DrawBorderStringFourWay(sb, FontAssets.MouseText.Value, _bannerTitle, cx, 26f, titleColor, Color.Black, FontAssets.MouseText.Value.MeasureString(_bannerTitle) * 0.5f, 0.90f);

            string sub = _bannerSubtitle;
            if (Phase == BossRushPhase.WaveCountdown)
            {
                int secs = Math.Max(1, (int)Math.Ceiling(_countdownTicks / 60.0));
                sub = $"Manifesting in {secs}s...   |   Rush Tier {ActiveRushTier} (Map Tier {EndgameRunManager.CurrentEffectiveTier})";
            }
            else if (Phase == BossRushPhase.WaveActive)
            {
                string modeTag = TwinModeActive ? "Twin Apex" : "Standard";
                sub = $"Boss Vitality: {GetCombinedBossHpPercent()}%   |   Rush Tier {ActiveRushTier} ({modeTag})   |   M-Lvl {EndgameRunManager.ActiveRun?.MonsterLevel ?? 100}";
            }

            Utils.DrawBorderStringFourWay(sb, FontAssets.MouseText.Value, sub, cx, 54f, Color.White, Color.Black, FontAssets.MouseText.Value.MeasureString(sub) * 0.5f, 0.76f);

            if (Phase == BossRushPhase.WaveActive)
            {
                DrawBossHealthBars(sb);
            }
        }

        private static void DrawBossHealthBars(SpriteBatch sb)
        {
            List<NPC> activeBosses = new();
            for (int i = 0; i < _activeBossIndices.Count; i++)
            {
                int idx = _activeBossIndices[i];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && !Main.npc[idx].friendly)
                {
                    activeBosses.Add(Main.npc[idx]);
                }
            }

            if (activeBosses.Count == 0)
                return;

            Texture2D pixel = TextureAssets.MagicPixel.Value;
            var font = FontAssets.MouseText.Value;

            int barWidth = 540;
            int barHeight = 24;
            int stackSpacing = 54;
            int baseLeft = (Main.screenWidth - barWidth) / 2;
            int bottomBarY = Main.screenHeight - 56;

            for (int i = 0; i < activeBosses.Count; i++)
            {
                NPC boss = activeBosses[i];
                int y = bottomBarY - (i * stackSpacing);

                float ratio = Math.Clamp(boss.life / (float)Math.Max(1, boss.lifeMax), 0f, 1f);
                if (!_smoothedHpRatios.TryGetValue(boss.whoAmI, out float trailRatio))
                {
                    trailRatio = ratio;
                }
                trailRatio = ratio > trailRatio ? ratio : MathHelper.Lerp(trailRatio, ratio, 0.08f);
                _smoothedHpRatios[boss.whoAmI] = trailRatio;

                bool isFinale = boss.type == ModContent.NPCType<WarGolemBossNPC>();
                bool phase2 = ratio <= 0.50f;

                Color borderColor = isFinale
                    ? new Color(255, 195, 70)
                    : (phase2 ? new Color(255, 105, 75) : new Color(215, 155, 85));
                Color fillColor = isFinale
                    ? new Color(230, 125, 35)
                    : (phase2 ? new Color(215, 45, 45) : new Color(175, 35, 50));

                string bossName = GetBossDisplayName(boss);
                Utils.DrawBorderStringFourWay(sb, font, bossName, baseLeft + 2f, y - 22f, isFinale ? Color.Gold : new Color(255, 225, 175), Color.Black, Vector2.Zero, 0.84f);

                if (phase2)
                {
                    string phaseTag = isFinale ? "OVERDRIVEN" : "ENRAGED";
                    Vector2 tagSize = font.MeasureString(phaseTag) * 0.74f;
                    Utils.DrawBorderStringFourWay(sb, font, phaseTag, baseLeft + barWidth - tagSize.X - 2f, y - 20f, new Color(255, 110, 80), Color.Black, Vector2.Zero, 0.74f);
                }

                sb.Draw(pixel, new Rectangle(baseLeft - 2, y - 2, barWidth + 4, barHeight + 4), borderColor);
                sb.Draw(pixel, new Rectangle(baseLeft, y, barWidth, barHeight), new Color(18, 12, 16, 235));

                int trailWidth = (int)Math.Round(barWidth * trailRatio);
                if (trailWidth > 0)
                {
                    sb.Draw(pixel, new Rectangle(baseLeft, y, trailWidth, barHeight), new Color(255, 210, 115, 200));
                }

                int fillWidth = (int)Math.Round(barWidth * ratio);
                if (fillWidth > 0)
                {
                    sb.Draw(pixel, new Rectangle(baseLeft, y, fillWidth, barHeight), fillColor);
                    sb.Draw(pixel, new Rectangle(baseLeft, y, fillWidth, 5), Color.White * 0.22f);
                }

                int pct = (int)Math.Round(ratio * 100f);
                string hpLabel = $"{Math.Max(0, boss.life):N0} / {boss.lifeMax:N0} ({pct}%)";
                Vector2 labelSize = font.MeasureString(hpLabel);
                Utils.DrawBorderStringFourWay(
                    sb,
                    font,
                    hpLabel,
                    baseLeft + barWidth * 0.5f,
                    y + barHeight * 0.5f + 2f,
                    Color.White,
                    Color.Black,
                    labelSize * 0.5f,
                    0.78f
                );
            }
        }

        private static string GetBossDisplayName(NPC boss)
        {
            if (boss.type == ModContent.NPCType<ApexSovereignNPC>()) return "Ossuary of Mictlan";
            if (boss.type == ModContent.NPCType<ApexColossusNPC>()) return "Tepeyollotl, Heart of Stone";
            if (boss.type == ModContent.NPCType<ApexPharaohNPC>()) return "Ehecatl, Sovereign of Gales";
            if (boss.type == ModContent.NPCType<ApexSeraphNPC>()) return "Quetzal's High Priest";
            if (boss.type == ModContent.NPCType<ApexCryoTitanNPC>()) return "Tri-Crest Quetzal";
            if (boss.type == ModContent.NPCType<ApexInfernalNPC>()) return "Xiuhtecuhtli, Molten Rancor";
            if (boss.type == ModContent.NPCType<ApexGraniteCoreNPC>()) return "Ollin, the Buried Blade";
            if (boss.type == ModContent.NPCType<ApexFungalLordNPC>()) return "Hun-Came, Swift Lord of Xibalba";
            if (boss.type == ModContent.NPCType<XibalbaCrusherLordNPC>()) return "Vucub-Came, Heavy Lord of Xibalba";
            if (boss.type == ModContent.NPCType<WarGolemBossNPC>()) return "THE UNCHAINED WAR GOLEM";
            return boss.TypeName;
        }
    }

    public class BossRushContainmentGlobalNPC : GlobalNPC
    {
        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>())
            {
                spawnRate = 0;
                maxSpawns = 0;
            }
        }

        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>())
            {
                pool.Clear();
            }
        }

        public override void PostAI(NPC npc)
        {
            if (!SubworldSystem.IsActive<BossRushArenaSubworld>() || !npc.active || npc.friendly || npc.CountsAsACritter)
                return;

            Rectangle play = BossRushArenaSubworld.ArenaPlayBounds;
            float minX = play.Left * 16f + npc.width * 0.5f;
            float maxX = play.Right * 16f - npc.width * 0.5f;
            float minY = play.Top * 16f + npc.height * 0.5f;
            float maxY = play.Bottom * 16f - npc.height * 0.5f;

            Vector2 center = npc.Center;
            bool clamped = false;

            if (center.X < minX) { center.X = minX; npc.velocity.X = Math.Abs(npc.velocity.X) * 0.6f; clamped = true; }
            else if (center.X > maxX) { center.X = maxX; npc.velocity.X = -Math.Abs(npc.velocity.X) * 0.6f; clamped = true; }

            if (center.Y < minY) { center.Y = minY; npc.velocity.Y = Math.Abs(npc.velocity.Y) * 0.6f; clamped = true; }
            else if (center.Y > maxY) { center.Y = maxY; npc.velocity.Y = -Math.Abs(npc.velocity.Y) * 0.6f; clamped = true; }

            if (clamped)
            {
                npc.Center = center;
                npc.netUpdate = true;
            }
        }
    }

    #endregion

    #region Boss Rush UI (Hooked to Page 9 AtlasMapUI) & Command

    public class BossRushUIState : UIState
    {
        private UIPanel _panel;
        private UIText _recordText;
        private UIText _tierDisplayText;
        private UIText _tierScaleText;

        private UIPanel _formatBtn;
        private UIText _formatText;
        private UIPanel _noBreatherBtn;
        private UIText _noBreatherText;
        private UIPanel _overclockBtn;
        private UIText _overclockText;
        private UIPanel _launchBtn;
        private UIText _launchText;

        private int _selectedTier = 1;
        private bool _twinMode = false;
        private bool _noBreather = false;
        private bool _overclocked = false;

        public override void OnInitialize()
        {
            _panel = new UIPanel();
            _panel.SetPadding(16f);
            _panel.Width.Set(520f, 0f);
            _panel.Height.Set(386f, 0f);
            _panel.HAlign = 0.5f;
            _panel.VAlign = 0.46f;
            _panel.BackgroundColor = new Color(28, 16, 18, 248);
            _panel.BorderColor = new Color(240, 110, 80);
            Append(_panel);

            var title = new UIText("War Golem's Boss Rush", 1.12f) { HAlign = 0.5f };
            title.Top.Set(2f, 0f);
            title.TextColor = new Color(255, 165, 95);
            _panel.Append(title);

            var close = new UIText("X", 1.0f);
            close.Left.Set(-16f, 1f);
            close.Top.Set(2f, 0f);
            close.TextColor = new Color(235, 100, 90);
            close.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<BossRushUISystem>().CloseUI();
            };
            _panel.Append(close);

            _recordText = new UIText("", 0.84f) { HAlign = 0.5f };
            _recordText.Top.Set(34f, 0f);
            _recordText.TextColor = new Color(220, 210, 200);
            _panel.Append(_recordText);

            var tierCard = new UIPanel();
            tierCard.SetPadding(10f);
            tierCard.Left.Set(0f, 0f);
            tierCard.Top.Set(64f, 0f);
            tierCard.Width.Set(0f, 1f);
            tierCard.Height.Set(74f, 0f);
            tierCard.BackgroundColor = new Color(18, 12, 14, 235);
            tierCard.BorderColor = new Color(150, 75, 60);
            _panel.Append(tierCard);

            var minusBtn = new UIText("< Tier -", 0.88f);
            minusBtn.Left.Set(6f, 0f);
            minusBtn.Top.Set(16f, 0f);
            minusBtn.OnMouseOver += (_, _) => minusBtn.TextColor = Color.Gold;
            minusBtn.OnMouseOut += (_, _) => minusBtn.TextColor = Color.White;
            minusBtn.OnLeftClick += (_, _) =>
            {
                if (_selectedTier > 1) { _selectedTier--; SoundEngine.PlaySound(SoundID.MenuTick); }
            };
            tierCard.Append(minusBtn);

            var plusBtn = new UIText("Tier + >", 0.88f);
            plusBtn.Left.Set(-66f, 1f);
            plusBtn.Top.Set(16f, 0f);
            plusBtn.OnMouseOver += (_, _) => plusBtn.TextColor = Color.Gold;
            plusBtn.OnMouseOut += (_, _) => plusBtn.TextColor = Color.White;
            plusBtn.OnLeftClick += (_, _) =>
            {
                int maxAllowed = Math.Max(1, Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>().BossRushBestTier + 1);
                if (_selectedTier < maxAllowed) { _selectedTier++; SoundEngine.PlaySound(SoundID.MenuTick); }
            };
            tierCard.Append(plusBtn);

            _tierDisplayText = new UIText("", 0.96f) { HAlign = 0.5f };
            _tierDisplayText.Top.Set(6f, 0f);
            _tierDisplayText.TextColor = Color.Gold;
            tierCard.Append(_tierDisplayText);

            _tierScaleText = new UIText("", 0.76f) { HAlign = 0.5f };
            _tierScaleText.Top.Set(34f, 0f);
            _tierScaleText.TextColor = new Color(145, 215, 255);
            tierCard.Append(_tierScaleText);

            _formatBtn = MakeButton(0f, 148f, 488f, 38f, out _formatText);
            _formatBtn.OnLeftClick += (_, _) => { _twinMode = !_twinMode; SoundEngine.PlaySound(SoundID.MenuTick); };
            _panel.Append(_formatBtn);

            _noBreatherBtn = MakeButton(0f, 194f, 488f, 34f, out _noBreatherText);
            _noBreatherBtn.OnLeftClick += (_, _) => { _noBreather = !_noBreather; SoundEngine.PlaySound(SoundID.MenuTick); };
            _panel.Append(_noBreatherBtn);

            _overclockBtn = MakeButton(0f, 236f, 488f, 34f, out _overclockText);
            _overclockBtn.OnLeftClick += (_, _) => { _overclocked = !_overclocked; SoundEngine.PlaySound(SoundID.MenuTick); };
            _panel.Append(_overclockBtn);

            _launchBtn = MakeButton(0f, 286f, 488f, 48f, out _launchText);
            _launchBtn.BackgroundColor = new Color(75, 28, 26, 245);
            _launchBtn.BorderColor = new Color(255, 130, 80);
            _launchBtn.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.Roar);
                ModContent.GetInstance<BossRushUISystem>().CloseUI();
                BossRushDirectorSystem.QueueAndEnterRush(_selectedTier, _twinMode, _noBreather, _overclocked);
            };
            _panel.Append(_launchBtn);
        }

        private static UIPanel MakeButton(float left, float top, float width, float height, out UIText label)
        {
            var btn = new UIPanel();
            btn.SetPadding(4f);
            btn.Left.Set(left, 0f);
            btn.Top.Set(top, 0f);
            btn.Width.Set(width, 0f);
            btn.Height.Set(height, 0f);
            label = new UIText("", 0.80f) { HAlign = 0.5f, VAlign = 0.5f };
            btn.Append(label);
            return btn;
        }

        public void SyncToBestTier()
        {
            Player p = Main.LocalPlayer;
            if (p != null && p.active)
            {
                _selectedTier = Math.Max(1, p.GetModPlayer<AtlasProgressionPlayer>().BossRushBestTier + 1);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            if (_panel.ContainsPoint(Main.MouseScreen))
            {
                player.mouseInterface = true;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            int maxUnlocked = Math.Max(1, prog.BossRushBestTier + 1);
            _selectedTier = Math.Clamp(_selectedTier, 1, maxUnlocked);

            int effTier = 11 + (_selectedTier - 1) * 3 + (_overclocked ? 2 : 0);
            int mLvl = EndgameScalingMath.GetMonsterLevel(effTier, _selectedTier);

            _recordText.SetText($"Best Cleared Tier: {prog.BossRushBestTier}   |   Reward Pool: War-Forged Colossus Set & Core");
            _tierDisplayText.SetText($"Crucible Tier {_selectedTier}  (Max Unlocked: {maxUnlocked})");
            _tierScaleText.SetText($"Base Map Tier {effTier}  |  Monster Level {mLvl}  |  Finale: Unchained War Golem");

            _formatText.SetText(_twinMode
                ? "Format: TWIN APEX (5 Waves, Paired Bosses, +2 Set Drops & Bonus Unique)"
                : "Format: STANDARD CRUCIBLE (8 Solo Act Apex Bosses -> War Golem)");
            _formatBtn.BackgroundColor = _twinMode ? new Color(72, 34, 48, 240) : new Color(32, 26, 30, 230);
            _formatBtn.BorderColor = _twinMode ? new Color(255, 130, 180) : new Color(130, 105, 110);

            _noBreatherText.SetText(_noBreather
                ? "Vow: NO BREATHER [ON] (3s Intermissions, +30% Loot Quantity)"
                : "Vow: No Breather [OFF] (Click to shorten wave cooldowns for +30% Qty)");
            _noBreatherBtn.BackgroundColor = _noBreather ? new Color(75, 44, 22, 240) : new Color(28, 24, 26, 225);
            _noBreatherBtn.BorderColor = _noBreather ? Color.Gold : new Color(100, 90, 95);

            _overclockText.SetText(_overclocked
                ? "Vow: OVERCLOCKED TITANS [ON] (+2 Tiers, +12% Dmg, +50% Rarity & Bonus Unique)"
                : "Vow: Overclocked Titans [OFF] (Click to empower bosses for +50% Rarity)");
            _overclockBtn.BackgroundColor = _overclocked ? new Color(85, 26, 28, 240) : new Color(28, 24, 26, 225);
            _overclockBtn.BorderColor = _overclocked ? new Color(255, 95, 85) : new Color(100, 90, 95);

            _launchText.SetText($"ENTER THE CRUCIBLE - LAUNCH BOSS RUSH TIER {_selectedTier}");
        }
    }

    public class BossRushUISystem : ModSystem
    {
        private UserInterface _interface;
        private BossRushUIState _state;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _interface = new UserInterface();
                _state = new BossRushUIState();
                _state.Activate();
                AtlasMapUI.OnOpenBossRushUI = OpenUI;
            }
        }

        public override void Unload()
        {
            AtlasMapUI.OnOpenBossRushUI = null;
        }

        public void OpenUI()
        {
            if (_interface == null) return;
            _state.SyncToBestTier();
            _interface.SetState(_state);
        }

        public void CloseUI()
        {
            _interface?.SetState(null);
        }

        public void ToggleUI()
        {
            if (_interface == null) return;
            if (_interface.CurrentState == null) OpenUI();
            else CloseUI();
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (_interface?.CurrentState != null)
            {
                _interface.Update(gameTime);
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int mouseTextIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: Boss Rush UI",
                    delegate
                    {
                        if (_interface?.CurrentState != null)
                        {
                            _interface.Draw(Main.spriteBatch, new GameTime());
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }
    }

    public class BossRushCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "bossrush";
        public override string Usage => "/bossrush [unlock | <tier> [twin] [wave <1-9>]]";
        public override string Description => "Opens War Golem's Boss Rush UI, unlocks it for testing, or launches a specific tier/wave.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0)
            {
                ModContent.GetInstance<BossRushUISystem>().ToggleUI();
                return;
            }

            if (args[0].Equals("unlock", StringComparison.OrdinalIgnoreCase))
            {
                caller.Player.GetModPlayer<AtlasProgressionPlayer>().WarGolemSurvived = true;
                caller.Reply("War Golem Invitation unlocked! Boss Rush is now active on Page 9 of the Map Altar.", Color.Gold);
                return;
            }

            int tier = 1;
            bool twin = false;
            int startWave = 1;

            if (int.TryParse(args[0], out int parsedTier))
            {
                tier = Math.Max(1, parsedTier);
            }

            for (int i = 1; i < args.Length; i++)
            {
                if (args[i].Equals("twin", StringComparison.OrdinalIgnoreCase))
                {
                    twin = true;
                }
                else if (args[i].Equals("wave", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && int.TryParse(args[i + 1], out int parsedWave))
                {
                    startWave = parsedWave;
                    i++;
                }
            }

            caller.Reply($"Launching Boss Rush Tier {tier} (Twin: {twin}, Starting Wave: {startWave})...", Color.Gold);
            BossRushDirectorSystem.QueueAndEnterRush(tier, twin, noBreather: false, overclocked: false, startWave: startWave);
        }
    }

    #endregion
}