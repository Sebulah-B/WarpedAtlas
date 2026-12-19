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
using Terraria.Utilities;
using Terraria.WorldBuilding;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Content.Systems.Loot;
using WarpedAtlas.Content.Tiles;

namespace WarpedAtlas.Content.Endgame
{
    #region 25-Rank Career Ladder Registry

    public enum ArenaPitMode
    {
        Closed,
        OpenWithSharks,
        OpensAtBossPhase2
    }

    public class ColosseumBoutDefinition
    {
        public int Rank { get; init; }
        public string Title { get; init; }
        public string Subtitle { get; init; }
        public ArenaPitMode PitMode { get; init; }
        public bool NightAtmosphere { get; init; }
        public short[] VanillaEnemyIds { get; init; } = Array.Empty<short>();
        public int RogueExileCount { get; init; }
        public string SpecialBossKey { get; init; } = "";
    }

    public static class ColosseumLadderRegistry
    {
        public static ColosseumBoutDefinition GetBout(int rank, int prestige)
        {
            int clamped = Math.Clamp(rank, 1, 25);

            return clamped switch
            {
                25 => new ColosseumBoutDefinition
                {
                    Rank = 25,
                    Title = "Pit Initiates",
                    Subtitle = "Hoplites & Arena Wolves",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.GreekSkeleton, NPCID.GreekSkeleton, NPCID.Wolf, NPCID.Wolf }
                },
                24 => new ColosseumBoutDefinition
                {
                    Rank = 24,
                    Title = "Sand-Reavers",
                    Subtitle = "Armored Skeletons & First Rogue Exile",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.ArmoredSkeleton, NPCID.ArmoredSkeleton, NPCID.GreekSkeleton },
                    RogueExileCount = 1
                },
                23 => new ColosseumBoutDefinition
                {
                    Rank = 23,
                    Title = "The Blood-Jaws Trial",
                    Subtitle = "Open Shark Pit & Hoplite Lancers",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    VanillaEnemyIds = new[] { NPCID.GreekSkeleton, NPCID.GreekSkeleton, NPCID.GreekSkeleton, NPCID.ArmoredSkeleton }
                },
                22 => new ColosseumBoutDefinition
                {
                    Rank = 22,
                    Title = "Twin Mercenaries",
                    Subtitle = "2 Equipped Rogue Exiles",
                    PitMode = ArenaPitMode.Closed,
                    RogueExileCount = 2
                },
                21 => new ColosseumBoutDefinition
                {
                    Rank = 21,
                    Title = "Ironbound Cohort",
                    Subtitle = "Possessed Armor & Armored Vikings",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.PossessedArmor, NPCID.PossessedArmor, NPCID.ArmoredViking, NPCID.ArmoredViking }
                },
                20 => new ColosseumBoutDefinition
                {
                    Rank = 20,
                    Title = "Copper Circuit Champion",
                    Subtitle = "Pirate Captain & Rogue Exile Escort",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    VanillaEnemyIds = new[] { NPCID.PirateCaptain, NPCID.ArmoredViking, NPCID.ArmoredViking },
                    RogueExileCount = 1
                },
                19 => new ColosseumBoutDefinition
                {
                    Rank = 19,
                    Title = "Frost-Hide Hunters",
                    Subtitle = "Ice Golem & Wolf Pack",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.IceGolem, NPCID.Wolf, NPCID.Wolf, NPCID.Wolf }
                },
                18 => new ColosseumBoutDefinition
                {
                    Rank = 18,
                    Title = "Temple Captives",
                    Subtitle = "Lihzahrd Vanguard & Exile Stalker",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.Lihzahrd, NPCID.Lihzahrd, NPCID.Lihzahrd },
                    RogueExileCount = 1
                },
                17 => new ColosseumBoutDefinition
                {
                    Rank = 17,
                    Title = "Marksman's Gallery",
                    Subtitle = "Skeleton Snipers Over the Shark Pit",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    VanillaEnemyIds = new[] { NPCID.SkeletonSniper, NPCID.SkeletonSniper, NPCID.TacticalSkeleton }
                },
                16 => new ColosseumBoutDefinition
                {
                    Rank = 16,
                    Title = "Crimson Brotherhood",
                    Subtitle = "2 Rogue Exiles & Bone Lee",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.BoneLee },
                    RogueExileCount = 2
                },
                15 => new ColosseumBoutDefinition
                {
                    Rank = 15,
                    Title = "The Moon-Cursed Werewolf",
                    Subtitle = "Feral Arena Boss & Wolf Pack",
                    PitMode = ArenaPitMode.Closed,
                    NightAtmosphere = true,
                    SpecialBossKey = "Werewolf"
                },
                14 => new ColosseumBoutDefinition
                {
                    Rank = 14,
                    Title = "Pyre Conjurers",
                    Subtitle = "Red Diabolists & Possessed Armor",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.DiabolistRed, NPCID.DiabolistRed, NPCID.PossessedArmor, NPCID.PossessedArmor }
                },
                13 => new ColosseumBoutDefinition
                {
                    Rank = 13,
                    Title = "Gladiator Triumvirate",
                    Subtitle = "3 Rogue Exiles in Formation",
                    PitMode = ArenaPitMode.Closed,
                    RogueExileCount = 3
                },
                12 => new ColosseumBoutDefinition
                {
                    Rank = 12,
                    Title = "Iron Circuit Finale",
                    Subtitle = "Dual Ice Golems & Sniper Support",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    VanillaEnemyIds = new[] { NPCID.IceGolem, NPCID.IceGolem, NPCID.SkeletonSniper }
                },
                11 => new ColosseumBoutDefinition
                {
                    Rank = 11,
                    Title = "Tactical Death Squad",
                    Subtitle = "Tactical Skeletons, Bone Lee & Exile",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.TacticalSkeleton, NPCID.TacticalSkeleton, NPCID.BoneLee },
                    RogueExileCount = 1
                },
                10 => new ColosseumBoutDefinition
                {
                    Rank = 10,
                    Title = "The Flooded Gauntlet",
                    Subtitle = "Open Shark Pit + 2 Harpoon Exiles & Snipers",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    VanillaEnemyIds = new[] { NPCID.SkeletonSniper, NPCID.PirateCaptain },
                    RogueExileCount = 2
                },
                9 => new ColosseumBoutDefinition
                {
                    Rank = 9,
                    Title = "Shadow & Fang",
                    Subtitle = "Arena Werewolf Rematch + 2 Exiles",
                    PitMode = ArenaPitMode.Closed,
                    NightAtmosphere = true,
                    SpecialBossKey = "Werewolf",
                    RogueExileCount = 2
                },
                8 => new ColosseumBoutDefinition
                {
                    Rank = 8,
                    Title = "The Unbroken Paladin",
                    Subtitle = "Super-Mob Titan with Oath Heals & Shield Bash",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    SpecialBossKey = "SuperPaladin"
                },
                7 => new ColosseumBoutDefinition
                {
                    Rank = 7,
                    Title = "Obsidian Executioners",
                    Subtitle = "3 High-Tier Rogue Exiles & Diabolist",
                    PitMode = ArenaPitMode.Closed,
                    VanillaEnemyIds = new[] { NPCID.DiabolistRed, NPCID.BoneLee },
                    RogueExileCount = 3
                },
                6 => new ColosseumBoutDefinition
                {
                    Rank = 6,
                    Title = "Gold Circuit Gatekeepers",
                    Subtitle = "Unbroken Paladin + Rogue Exile Bodyguard",
                    PitMode = ArenaPitMode.Closed,
                    SpecialBossKey = "SuperPaladin",
                    RogueExileCount = 1
                },
                5 => new ColosseumBoutDefinition
                {
                    Rank = 5,
                    Title = "The Sunken Crucible",
                    Subtitle = "Open Shark Pit + 3 Rogue Exiles & Tactical Support",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    VanillaEnemyIds = new[] { NPCID.TacticalSkeleton, NPCID.DiabolistRed },
                    RogueExileCount = 3
                },
                4 => new ColosseumBoutDefinition
                {
                    Rank = 4,
                    Title = "The Lunar Wraith",
                    Subtitle = "Moon Lord Projectiles & Sweeping Phantasmal Deathray",
                    PitMode = ArenaPitMode.Closed,
                    NightAtmosphere = true,
                    SpecialBossKey = "LunarWraith"
                },
                3 => new ColosseumBoutDefinition
                {
                    Rank = 3,
                    Title = "Eclipse of Steel",
                    Subtitle = "Arena Werewolf & Unbroken Paladin Tag-Team",
                    PitMode = ArenaPitMode.OpenWithSharks,
                    NightAtmosphere = true,
                    SpecialBossKey = "PaladinAndWerewolf"
                },
                2 => new ColosseumBoutDefinition
                {
                    Rank = 2,
                    Title = "The Four-Class Champion Squad",
                    Subtitle = "4 Maxed Rogue Exiles (Warrior, Ranger, Sorcerer, Summoner)",
                    PitMode = ArenaPitMode.Closed,
                    RogueExileCount = 4
                },
                _ => new ColosseumBoutDefinition
                {
                    Rank = 1,
                    Title = prestige > 0 ? $"Sovereign's Title Defense (Prestige {prestige})" : "The Gladiator King",
                    Subtitle = "Mounted Rogue Exile Boss — Beware the War Golem's Gaze",
                    PitMode = ArenaPitMode.OpensAtBossPhase2,
                    SpecialBossKey = "GladiatorKing"
                }
            };
        }
    }

    #endregion

    #region Arena Subworld with Retractable Flooded Shark Pit

    public class ColosseumArenaSubworld : Subworld
    {
        public override int Width => 320;
        public override int Height => 160;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => false;

        // Shared arena geometry constants (in tile coordinates)
        public const int ArenaLeftX = 82;
        public const int ArenaRightX = 238;
        public const int ArenaCenterX = 160;
        public const int FloorY = 96;
        public const int PitLeftX = 142;
        public const int PitRightX = 178;
        public const int PitBottomY = 113;

        public const int AltarX = ArenaLeftX + 10;
        public const int AltarY = FloorY;

        public static bool SharkPitCurrentlyOpen { get; private set; }
        public static bool AltarUnsealed { get; private set; }

        public override List<GenPass> Tasks => new List<GenPass>
        {
            new PassLegacy("Constructing Blood & Glory Colosseum", (progress, configuration) =>
            {
                progress.Message = "Raising the Blood & Glory Colosseum...";

                ushort stone = TileID.SandstoneBrick;
                ushort trim = TileID.MarbleBlock;
                ushort wall = WallID.SandstoneBrick;

                // 1. Solid foundation beneath the entire amphitheater
                for (int x = ArenaLeftX - 24; x <= ArenaRightX + 24; x++)
                {
                    for (int y = FloorY; y <= PitBottomY + 10; y++)
                    {
                        Tile t = Main.tile[x, y];
                        t.HasTile = true;
                        t.TileType = (y == FloorY) ? trim : stone;
                        t.WallType = wall;
                        t.IsActuated = false;
                    }
                }

                // 2. Carve the deep Shark Pit beneath the central grate
                for (int x = PitLeftX; x <= PitRightX; x++)
                {
                    for (int y = FloorY + 1; y <= PitBottomY; y++)
                    {
                        Tile t = Main.tile[x, y];
                        t.HasTile = false;
                        t.WallType = wall;
                        t.LiquidType = LiquidID.Water;
                        t.LiquidAmount = (y >= FloorY + 3) ? (byte)255 : (byte)0;
                    }
                }

                // 3. Build the retractable central grate bridge at FloorY
                for (int x = PitLeftX; x <= PitRightX; x++)
                {
                    Tile grate = Main.tile[x, FloorY];
                    grate.HasTile = true;
                    grate.TileType = TileID.IronBrick;
                    grate.IsActuated = false;
                }

                // 4. Climb-out ropes on both inner walls of the Shark Pit
                for (int y = FloorY - 1; y <= PitBottomY - 1; y++)
                {
                    Tile leftRope = Main.tile[PitLeftX, y];
                    leftRope.HasTile = true;
                    leftRope.TileType = TileID.Rope;

                    Tile rightRope = Main.tile[PitRightX, y];
                    rightRope.HasTile = true;
                    rightRope.TileType = TileID.Rope;
                }

                // 5. Stepped Spectator Stands & High Amphitheater Walls (Left & Right)
                for (int step = 0; step < 18; step++)
                {
                    int stepY = FloorY - 1 - step;

                    // Left stepped seating
                    for (int x = ArenaLeftX - 24; x <= ArenaLeftX - step / 2; x++)
                    {
                        Tile t = Main.tile[x, stepY];
                        t.HasTile = true;
                        t.TileType = (step % 3 == 0) ? trim : stone;
                        t.WallType = wall;
                    }

                    // Right stepped seating
                    for (int x = ArenaRightX + step / 2; x <= ArenaRightX + 24; x++)
                    {
                        Tile t = Main.tile[x, stepY];
                        t.HasTile = true;
                        t.TileType = (step % 3 == 0) ? trim : stone;
                        t.WallType = wall;
                    }
                }

                // Tall enclosing outer boundary pillars so no boss or player clips out
                for (int y = 30; y <= FloorY; y++)
                {
                    for (int dx = 0; dx < 5; dx++)
                    {
                        Tile lWall = Main.tile[ArenaLeftX - 24 + dx, y];
                        lWall.HasTile = true;
                        lWall.TileType = stone;

                        Tile rWall = Main.tile[ArenaRightX + 24 - dx, y];
                        rWall.HasTile = true;
                        rWall.TileType = stone;
                    }
                }

                // Decorative low amphitheater backdrop wall & torch sconces
                for (int x = ArenaLeftX; x <= ArenaRightX; x++)
                {
                    for (int y = FloorY - 10; y < FloorY; y++)
                    {
                        Tile back = Main.tile[x, y];
                        back.WallType = wall;
                    }

                    if (x % 12 == 0)
                    {
                        WorldGen.PlaceTile(x, FloorY - 6, TileID.Torches, mute: true, forced: true, style: 0);
                    }
                }

                // 6. Two elevated combat platform scaffolds (left & right of the pit)
                PlacePlatformTier(ArenaLeftX + 18, PitLeftX - 8, FloorY - 9);
                PlacePlatformTier(PitRightX + 8, ArenaRightX - 12, FloorY - 9);
                PlacePlatformTier(ArenaCenterX - 18, ArenaCenterX + 18, FloorY - 18);

                // 7. Place the Arena Map Altar on the west terrace & seal it until bout completion
                for (int px = AltarX - 3; px <= AltarX + 3; px++)
                {
                    Tile floorTile = Main.tile[px, AltarY];
                    floorTile.HasTile = true;
                    floorTile.TileType = trim;
                    floorTile.IsHalfBlock = false;
                    floorTile.Slope = SlopeType.Solid;
                }

                for (int cx = AltarX - 2; cx <= AltarX + 2; cx++)
                {
                    for (int cy = AltarY - 4; cy <= AltarY - 1; cy++)
                    {
                        Tile clearTile = Main.tile[cx, cy];
                        clearTile.HasTile = false;
                    }
                }

                bool altarPlaced = WorldGen.PlaceObject(AltarX, AltarY - 1, ModContent.TileType<MapAltarTile>(), mute: true);
                if (!altarPlaced)
                {
                    ushort altarType = (ushort)ModContent.TileType<MapAltarTile>();
                    for (int x = 0; x < 3; x++)
                    {
                        for (int y = 0; y < 4; y++)
                        {
                            Tile tile = Main.tile[AltarX - 1 + x, AltarY - 4 + y];
                            tile.HasTile = true;
                            tile.TileType = altarType;
                            tile.TileFrameX = (short)(x * 18);
                            tile.TileFrameY = (short)(y * 18);
                        }
                    }
                }

                for (int gx = AltarX - 3; gx <= AltarX + 3; gx++)
                {
                    for (int gy = AltarY - 5; gy <= AltarY - 1; gy++)
                    {
                        if (gx == AltarX - 3 || gx == AltarX + 3 || gy == AltarY - 5)
                        {
                            Tile sealTile = Main.tile[gx, gy];
                            sealTile.HasTile = true;
                            sealTile.TileType = TileID.ActiveStoneBlock;
                            sealTile.IsActuated = false;
                        }
                    }
                }

                // Frame all placed tiles
                for (int x = ArenaLeftX - 25; x <= ArenaRightX + 25; x++)
                {
                    for (int y = 28; y <= PitBottomY + 10; y++)
                    {
                        WorldGen.SquareTileFrame(x, y, true);
                    }
                }

                Main.spawnTileX = ArenaLeftX + 24;
                Main.spawnTileY = FloorY - 3;
                SharkPitCurrentlyOpen = false;
                AltarUnsealed = false;
            })
        };

        private static void PlacePlatformTier(int leftX, int rightX, int y)
        {
            for (int x = leftX; x <= rightX; x++)
            {
                WorldGen.PlaceTile(x, y, TileID.Platforms, mute: true, forced: true, style: 11);
            }
        }

        public static void SetSharkPitGrate(bool open)
        {
            if (!SubworldSystem.IsActive<ColosseumArenaSubworld>())
                return;

            SharkPitCurrentlyOpen = open;
            for (int x = PitLeftX + 1; x <= PitRightX - 1; x++)
            {
                Tile grate = Main.tile[x, FloorY];
                if (grate.HasTile && grate.TileType == TileID.IronBrick)
                {
                    grate.IsActuated = open;
                }
            }

            SoundEngine.PlaySound(SoundID.Item14, new Vector2(ArenaCenterX * 16f, FloorY * 16f));
        }

        public static void SetAltarSealed(bool sealedState)
        {
            if (!SubworldSystem.IsActive<ColosseumArenaSubworld>())
                return;

            AltarUnsealed = !sealedState;
            BaseDungeonSubworld.GateHasOpened = !sealedState;

            for (int gx = AltarX - 3; gx <= AltarX + 3; gx++)
            {
                for (int gy = AltarY - 5; gy <= AltarY - 1; gy++)
                {
                    if (gx == AltarX - 3 || gx == AltarX + 3 || gy == AltarY - 5)
                    {
                        Tile sealTile = Main.tile[gx, gy];
                        if (sealedState)
                        {
                            sealTile.HasTile = true;
                            sealTile.TileType = TileID.ActiveStoneBlock;
                            sealTile.IsActuated = false;
                        }
                        else if (sealTile.HasTile && sealTile.TileType == TileID.ActiveStoneBlock)
                        {
                            sealTile.HasTile = false;
                            if (!Main.dedServ)
                            {
                                Vector2 dustPos = new Vector2(gx * 16f + 8f, gy * 16f + 8f);
                                Dust d = Dust.NewDustPerfect(dustPos, DustID.GoldFlame, Main.rand.NextVector2Circular(3.5f, 3.5f), 80, default, 1.5f);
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

        public static bool IsInsideSharkPit(Vector2 worldPos)
        {
            int tx = (int)(worldPos.X / 16f);
            int ty = (int)(worldPos.Y / 16f);
            return tx >= PitLeftX && tx <= PitRightX && ty >= FloorY;
        }

        public static bool IsNearSharkPitEdge(Vector2 worldPos)
        {
            if (!SharkPitCurrentlyOpen)
                return false;

            int tx = (int)(worldPos.X / 16f);
            return Math.Abs(tx - PitLeftX) <= 3 || Math.Abs(tx - PitRightX) <= 3;
        }

        public override void OnEnter()
        {
            // Keep BaseDungeonSubworld.ActiveProfile null so ceiling-snap containment doesn't interfere with open-sky arena fights
            BaseDungeonSubworld.ActiveProfile = null;
            WorldGen.spawnHardBoss = 0;
            ColosseumDirectorSystem.StartCurrentBout();
        }

        public override void OnExit()
        {
            ColosseumDirectorSystem.ResetBoutState();
            EndgameRunManager.ClearRun();
        }

        public override void Update()
        {
            bool nightBout = ColosseumDirectorSystem.ActiveBout?.NightAtmosphere ?? false;
            Main.dayTime = !nightBout;
            Main.time = nightBout ? 16200.0 : 27000.0;
            Main.bloodMoon = false;
            Main.eclipse = false;
            Main.invasionType = 0;
            WorldGen.spawnHardBoss = 0;
        }
    }

    #endregion

    #region Colosseum Director System & Live Arena HUD

    public enum ColosseumPhase
    {
        Idle,
        IntroCountdown,
        Fighting,
        WarGolemIntervention,
        Victory,
        Defeat
    }

    public class ColosseumDirectorSystem : ModSystem
    {
        public static ColosseumPhase Phase { get; private set; } = ColosseumPhase.Idle;
        public static ColosseumBoutDefinition ActiveBout { get; private set; }
        public static int ActiveRank { get; private set; } = 25;
        public static int ActivePrestige { get; private set; } = 0;
        public static bool BloodWagerActive { get; set; } = false;

        private static int _phaseTimer;
        private static readonly List<int> _trackedChallengerIndices = new();
        private static readonly Dictionary<int, float> _smoothedHpRatios = new();
        private static int _warGolemNpcIndex = -1;
        private static string _bannerTitle = "";
        private static string _bannerSubtitle = "";

        public static void QueueAndEnterBout(int rank, int prestige, bool bloodWager)
        {
            ActiveRank = Math.Clamp(rank, 1, 25);
            ActivePrestige = Math.Max(0, prestige);
            BloodWagerActive = bloodWager;
            ActiveBout = ColosseumLadderRegistry.GetBout(ActiveRank, ActivePrestige);

            int effectiveTier = Math.Max(4, (26 - ActiveRank) / 2 + 4 + (ActivePrestige * 6) + (bloodWager ? 2 : 0));
            var ctx = new MapRunContext
            {
                Activity = EndgameActivityType.Colosseum,
                Profile = new SandstoneProfile(),
                MapTier = effectiveTier,
                DepthOrLayer = ActivePrestige + 1,
                LootQuantityMultiplier = 1f + (26 - ActiveRank) * 0.05f + ActivePrestige * 0.35f + (bloodWager ? 0.65f : 0f),
                LootRarityMultiplier = 1f + (26 - ActiveRank) * 0.06f + ActivePrestige * 0.40f + (bloodWager ? 0.75f : 0f)
            };

            if (bloodWager)
            {
                ctx.AddModifier(MapModifierId.AllMagicMinimum);
            }

            EndgameRunManager.BeginRun(ctx);
            SubworldSystem.Enter<ColosseumArenaSubworld>();
        }

        public static void StartCurrentBout()
        {
            _trackedChallengerIndices.Clear();
            _smoothedHpRatios.Clear();
            _warGolemNpcIndex = -1;
            ActiveBout ??= ColosseumLadderRegistry.GetBout(ActiveRank, ActivePrestige);

            Phase = ColosseumPhase.IntroCountdown;
            _phaseTimer = 150; // 2.5 second dramatic horn intro
            _bannerTitle = $"RANK {ActiveBout.Rank}: {ActiveBout.Title.ToUpperInvariant()}";
            _bannerSubtitle = ActiveBout.Subtitle;

            // Prepare shark pit & populate Bloodsharks beneath the grate
            bool startOpen = ActiveBout.PitMode == ArenaPitMode.OpenWithSharks || ActivePrestige >= 2;
            ColosseumArenaSubworld.SetSharkPitGrate(startOpen);
            ColosseumArenaSubworld.SetAltarSealed(true);
            SpawnPitSharks();

            Main.NewText($"[c/ffd700:BLOOD & GLORY — Rank {ActiveBout.Rank}: {ActiveBout.Title}] ({ActiveBout.Subtitle})", 255, 255, 255);
            if (BloodWagerActive)
            {
                Main.NewText("  • [c/ff6666:Blood Wager Active:] +2 Tiers, All Challengers Empowered, +75% Loot Rarity!", 255, 160, 160);
            }
            SoundEngine.PlaySound(SoundID.Roar);
        }

        public static void ResetBoutState()
        {
            Phase = ColosseumPhase.Idle;
            _trackedChallengerIndices.Clear();
            _smoothedHpRatios.Clear();
            _warGolemNpcIndex = -1;
            _phaseTimer = 0;
        }

        private static void SpawnPitSharks()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            var source = new EntitySource_Misc("WarpedAtlasColosseumSharks");
            int sharkCount = 3 + Math.Min(3, ActivePrestige);
            for (int i = 0; i < sharkCount; i++)
            {
                float sx = MathHelper.Lerp(ColosseumArenaSubworld.PitLeftX + 4, ColosseumArenaSubworld.PitRightX - 4, (i + 0.5f) / sharkCount) * 16f;
                float sy = (ColosseumArenaSubworld.PitBottomY - 5) * 16f;
                int idx = NPC.NewNPC(source, (int)sx, (int)sy, NPCID.Shark);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    ColosseumEncounterHelper.ApplyBoutScaling(Main.npc[idx], ActiveRank, ActivePrestige, 0.75f, 0.95f, 4);
                }
            }
        }

        private static void SpawnBoutChallengers()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            var source = new EntitySource_Misc("WarpedAtlasColosseumBout");
            UnifiedRandom rng = new UnifiedRandom(Environment.TickCount);
            float wagerMult = BloodWagerActive ? 1.25f : 1f;

            Vector2 rightSpawn = new Vector2((ColosseumArenaSubworld.ArenaRightX - 20) * 16f, (ColosseumArenaSubworld.FloorY - 4) * 16f);
            Vector2 midAirSpawn = new Vector2((ColosseumArenaSubworld.ArenaCenterX + 26) * 16f, (ColosseumArenaSubworld.FloorY - 16) * 16f);

            // 1. Special Showcase Bosses
            switch (ActiveBout.SpecialBossKey)
            {
                case "Werewolf":
                    SpawnSpecialChallenger(source, rightSpawn, ModContent.NPCType<ArenaWerewolfNPC>(), 1.0f * wagerMult, 1.0f);
                    break;
                case "SuperPaladin":
                    SpawnSpecialChallenger(source, rightSpawn, ModContent.NPCType<SuperPaladinNPC>(), 1.0f * wagerMult, 1.0f);
                    break;
                case "LunarWraith":
                    SpawnSpecialChallenger(source, midAirSpawn, ModContent.NPCType<LunarWraithNPC>(), 1.0f * wagerMult, 1.0f);
                    break;
                case "PaladinAndWerewolf":
                    SpawnSpecialChallenger(source, rightSpawn, ModContent.NPCType<SuperPaladinNPC>(), 0.85f * wagerMult, 1.0f);
                    SpawnSpecialChallenger(source, rightSpawn - new Vector2(90f, 0f), ModContent.NPCType<ArenaWerewolfNPC>(), 0.85f * wagerMult, 1.0f);
                    break;
                case "GladiatorKing":
                    SpawnSpecialChallenger(source, rightSpawn, ModContent.NPCType<GladiatorKingExileNPC>(), 1.0f * wagerMult, 1.0f);
                    break;
            }

            // 2. Vanilla Arena Beasts & Gladiators
            for (int i = 0; i < ActiveBout.VanillaEnemyIds.Length; i++)
            {
                int type = ActiveBout.VanillaEnemyIds[i];
                Vector2 pos = rightSpawn - new Vector2(i * 42f, 0f);
                int idx = NPC.NewNPC(source, (int)pos.X, (int)pos.Y, type);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    ColosseumEncounterHelper.ApplyBoutScaling(Main.npc[idx], ActiveRank, ActivePrestige, 0.85f * wagerMult, 0.95f, 6);
                    _trackedChallengerIndices.Add(idx);
                }
            }

            // 3. Rogue Exiles (with distinct archetypes for Rank 2 Four-Class Squad)
            int exileTier = Math.Max(3, (26 - ActiveRank) / 2 + 2 + (ActivePrestige * 6) + (BloodWagerActive ? 2 : 0));
            for (int e = 0; e < ActiveBout.RogueExileCount; e++)
            {
                Vector2 pos = rightSpawn - new Vector2((e + 1) * 58f, 0f);
                int idx = NPC.NewNPC(source, (int)pos.X, (int)pos.Y, ModContent.NPCType<AtlasActorNPC>());
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].ModNPC is AtlasActorNPC actor)
                {
                    ClassArchetype arch = ActiveBout.RogueExileCount == 4 ? (ClassArchetype)(e % 4) : (ClassArchetype)rng.Next(4);
                    AtlasActorPrefab prefab = EndgameExileFactory.BuildScaledExilePrefab(exileTier, arch, rng);
                    prefab.BaseMaxLife = (int)(prefab.BaseMaxLife * wagerMult);
                    actor.ApplyPrefab(prefab, ownerPlayerIndex: -1);
                    Main.npc[idx].Bottom = pos;
                    Main.npc[idx].netUpdate = true;
                    _trackedChallengerIndices.Add(idx);
                }
            }
        }

        private static void SpawnSpecialChallenger(IEntitySource source, Vector2 pos, int npcType, float hpMult, float dmgMult)
        {
            int idx = NPC.NewNPC(source, (int)pos.X, (int)pos.Y, npcType);
            if (idx >= 0 && idx < Main.maxNPCs)
            {
                ColosseumEncounterHelper.ApplyBoutScaling(Main.npc[idx], ActiveRank, ActivePrestige, hpMult, dmgMult, 0);
                _trackedChallengerIndices.Add(idx);
            }
        }

        private static void TriggerWarGolemIntervention()
        {
            Phase = ColosseumPhase.WarGolemIntervention;
            _bannerTitle = "INTERVENTION: THE WAR GOLEM";
            _bannerSubtitle = "Survive 60 Seconds OR Break His Armor (25% HP) to Unlock Boss Rush!";

            SoundEngine.PlaySound(SoundID.Roar);
            Main.NewText("[c/ff5533:The arena gates shatter! THE WAR GOLEM descends to test the new Sovereign!]", 255, 110, 80);
            Main.NewText("[c/ffd700:Survive for 60 seconds or reduce the War Golem to 25% HP to earn his Boss Rush invitation!]", 255, 225, 110);

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                var source = new EntitySource_Misc("WarpedAtlasWarGolemIntervention");
                Vector2 dropPos = new Vector2(ColosseumArenaSubworld.ArenaCenterX * 16f, (ColosseumArenaSubworld.FloorY - 26) * 16f);
                int idx = NPC.NewNPC(source, (int)dropPos.X, (int)dropPos.Y, ModContent.NPCType<WarGolemBossNPC>());
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    ColosseumEncounterHelper.ApplyBoutScaling(Main.npc[idx], 1, ActivePrestige, 1.0f, 1.0f, 0);
                    if (Main.npc[idx].ModNPC is WarGolemBossNPC golem)
                    {
                        golem.IsInterventionMode = true;
                    }
                    _warGolemNpcIndex = idx;
                }
            }
        }

        public static void OnWarGolemTrialPassed(NPC golemNpc, bool killedOutright)
        {
            Player player = Main.LocalPlayer;
            if (player != null && player.active)
            {
                var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                prog.WarGolemSurvived = true;

                int dropILvl = EndgameRunManager.CurrentItemLevel + 8;
                var source = golemNpc.GetSource_Loot();

                if (killedOutright)
                {
                    BossLootTableRegistry.DropStampedItem(source, golemNpc.Center, ModContent.ItemType<CoreOfTheWarGolem>(), dropILvl + 4);
                    Main.NewText("[c/ffd700:INCREDIBLE! You defeated the War Golem outright! Bonus Unique dropped & Boss Rush unlocked!]", 255, 225, 90);
                }
                else
                {
                    Main.NewText("[c/ffd700:WAR GOLEM: 'ENOUGH! Your blade endures. Come find me in the Boss Rush, Champion!']", 255, 225, 90);
                }

                // Award Boss Rush starter set piece
                int[] rushSet = BossLootTableRegistry.GetSetPool(EndgameActivityType.BossRush);
                BossLootTableRegistry.DropStampedItem(source, golemNpc.Center, rushSet[Main.rand.Next(rushSet.Length)], dropILvl);
            }

            CompleteBoutVictory(fromWarGolem: true);
        }

        private static void CompleteBoutVictory(bool fromWarGolem = false)
        {
            Phase = ColosseumPhase.Victory;
            _phaseTimer = 360;
            ColosseumArenaSubworld.SetAltarSealed(false);

            Player player = Main.LocalPlayer;
            if (player != null && player.active)
            {
                var prog = player.GetModPlayer<AtlasProgressionPlayer>();

                if (ActiveRank == prog.ColosseumCurrentRank && prog.ColosseumCurrentRank > 1)
                {
                    prog.ColosseumCurrentRank--;
                    _bannerTitle = $"VICTORY! PROMOTED TO RANK {prog.ColosseumCurrentRank}";
                }
                else if (ActiveRank == 1)
                {
                    _bannerTitle = fromWarGolem ? "SOVEREIGN OF THE ARENA — BOSS RUSH UNLOCKED!" : "TITLE DEFENDED!";
                }
                else
                {
                    _bannerTitle = $"RANK {ActiveRank} CLEARED!";
                }

                _bannerSubtitle = "Collect your spoils and interact with the unsealed Map Altar to the west.";

                // Drop Colosseum reward chest loot at center arena
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 rewardPos = new Vector2(ColosseumArenaSubworld.ArenaCenterX * 16f, (ColosseumArenaSubworld.FloorY - 6) * 16f);
                    var src = new EntitySource_Misc("ColosseumVictoryReward");
                    int dropILvl = EndgameRunManager.CurrentItemLevel + 4;

                    int orbRolls = 2 + (BloodWagerActive ? 3 : 0) + (ActiveRank <= 5 ? 2 : 0);
                    for (int i = 0; i < orbRolls; i++)
                    {
                        string orbName = EndgameTrapAndEncounterInjector.RollEndgameOrb(EndgameRunManager.CurrentEffectiveTier, MonsterRarity.Rare, Main.rand);
                        if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                        {
                            Item.NewItem(src, rewardPos + new Vector2(Main.rand.Next(-40, 41), 0f), orb.Type);
                        }
                    }

                    // Guaranteed Colosseum Set piece on milestone ranks (20, 15, 10, 8, 4, 1) or Blood Wager
                    if (ActiveRank is 20 or 15 or 10 or 8 or 4 or 1 || BloodWagerActive)
                    {
                        int[] colSet = BossLootTableRegistry.GetSetPool(EndgameActivityType.Colosseum);
                        BossLootTableRegistry.DropStampedItem(src, rewardPos, colSet[Main.rand.Next(colSet.Length)], dropILvl);
                    }

                    // Guaranteed Unique on Rank 4 (Lunar Wraith) and Rank 1 (Gladiator King)
                    if (ActiveRank == 4)
                    {
                        BossLootTableRegistry.DropStampedItem(src, rewardPos, ModContent.ItemType<WraithTouchedShroud>(), dropILvl + 2);
                    }
                    else if (ActiveRank == 1 && !fromWarGolem)
                    {
                        BossLootTableRegistry.DropStampedItem(src, rewardPos, ModContent.ItemType<SpursOfTheUndefeatedKing>(), dropILvl + 4);
                    }
                }
            }

            SoundEngine.PlaySound(SoundID.Item4);
        }

        public override void PostUpdateWorld()
        {
            if (!SubworldSystem.IsActive<ColosseumArenaSubworld>())
                return;

            Player player = Main.LocalPlayer;
            if (player != null && player.active && player.dead && Phase is ColosseumPhase.Fighting or ColosseumPhase.WarGolemIntervention)
            {
                Phase = ColosseumPhase.Defeat;
                ColosseumArenaSubworld.SetAltarSealed(false);
                _bannerTitle = "DEFEATED IN THE SANDS";
                _bannerSubtitle = "Respawn and use the unsealed Map Altar to the west to exit.";
                return;
            }

            if (ColosseumArenaSubworld.AltarUnsealed && !Main.dedServ && Main.rand.NextBool(4))
            {
                Vector2 altarTop = new Vector2(ColosseumArenaSubworld.AltarX * 16f + Main.rand.NextFloat(-18f, 18f), (ColosseumArenaSubworld.AltarY - 4) * 16f);
                Dust d = Dust.NewDustPerfect(altarTop, DustID.GoldFlame, new Vector2(0f, -2.4f), 90, default, 1.25f);
                d.noGravity = true;
            }

            switch (Phase)
            {
                case ColosseumPhase.IntroCountdown:
                    _phaseTimer--;
                    if (_phaseTimer <= 0)
                    {
                        Phase = ColosseumPhase.Fighting;
                        SpawnBoutChallengers();
                    }
                    break;

                case ColosseumPhase.Fighting:
                    int alive = CountLivingChallengers();
                    if (alive <= 0)
                    {
                        bool shouldIntervene = ActiveRank == 1 && player != null && player.active && !player.GetModPlayer<AtlasProgressionPlayer>().WarGolemSurvived;
                        if (shouldIntervene)
                        {
                            TriggerWarGolemIntervention();
                        }
                        else
                        {
                            CompleteBoutVictory(fromWarGolem: false);
                        }
                    }
                    break;

                case ColosseumPhase.WarGolemIntervention:
                    if (_warGolemNpcIndex < 0 || _warGolemNpcIndex >= Main.maxNPCs || !Main.npc[_warGolemNpcIndex].active)
                    {
                        if (Phase == ColosseumPhase.WarGolemIntervention)
                        {
                            CompleteBoutVictory(fromWarGolem: true);
                        }
                    }
                    break;
            }
        }

        private static int CountLivingChallengers()
        {
            int count = 0;
            for (int i = _trackedChallengerIndices.Count - 1; i >= 0; i--)
            {
                int idx = _trackedChallengerIndices[i];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && !Main.npc[idx].friendly)
                {
                    count++;
                }
            }
            return count;
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (!SubworldSystem.IsActive<ColosseumArenaSubworld>() || Phase == ColosseumPhase.Idle)
                return;

            int mouseTextIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: Colosseum Arena Banner",
                    delegate
                    {
                        DrawArenaHud(Main.spriteBatch);
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        private static void DrawArenaHud(SpriteBatch sb)
        {
            float cx = Main.screenWidth * 0.5f;
            Rectangle barRect = new Rectangle((int)(cx - 250f), 16, 500, 62);
            Utils.DrawInvBG(sb, barRect, new Color(22, 18, 26, 225));

            Color titleColor = Phase switch
            {
                ColosseumPhase.WarGolemIntervention => new Color(255, 95, 70),
                ColosseumPhase.Victory => new Color(115, 245, 135),
                ColosseumPhase.Defeat => new Color(235, 85, 85),
                _ => new Color(255, 215, 90)
            };

            Utils.DrawBorderStringFourWay(sb, FontAssets.MouseText.Value, _bannerTitle, cx, 26f, titleColor, Color.Black, FontAssets.MouseText.Value.MeasureString(_bannerTitle) * 0.5f, 0.95f);

            string sub = _bannerSubtitle;
            if (Phase == ColosseumPhase.Fighting)
            {
                string pitTag = ColosseumArenaSubworld.SharkPitCurrentlyOpen ? "SHARK PIT OPEN" : "Grate Sealed";
                sub = $"Challengers Remaining: {CountLivingChallengers()}   |   {pitTag}   |   Prestige {ActivePrestige}";
            }
            else if (Phase == ColosseumPhase.WarGolemIntervention && _warGolemNpcIndex >= 0 && _warGolemNpcIndex < Main.maxNPCs && Main.npc[_warGolemNpcIndex].ModNPC is WarGolemBossNPC golem)
            {
                int secsLeft = Math.Max(0, (int)Math.Ceiling((WarGolemBossNPC.SurvivalTargetTicks - golem.SurvivalTicksElapsed) / 60.0));
                int hpPct = (int)Math.Round(golem.NPC.life * 100.0 / Math.Max(1, golem.NPC.lifeMax));
                sub = $"Survive: {secsLeft}s remaining   OR   Armor Break: {hpPct}% / 25% HP";
            }

            Utils.DrawBorderStringFourWay(sb, FontAssets.MouseText.Value, sub, cx, 54f, Color.White, Color.Black, FontAssets.MouseText.Value.MeasureString(sub) * 0.5f, 0.78f);

            if (Phase is ColosseumPhase.Fighting or ColosseumPhase.WarGolemIntervention)
            {
                DrawColosseumBossHealthBars(sb);
            }
        }

        private static void DrawColosseumBossHealthBars(SpriteBatch sb)
        {
            List<NPC> activeBosses = new();

            if (Phase == ColosseumPhase.WarGolemIntervention)
            {
                if (_warGolemNpcIndex >= 0 && _warGolemNpcIndex < Main.maxNPCs && Main.npc[_warGolemNpcIndex].active && !Main.npc[_warGolemNpcIndex].friendly)
                {
                    activeBosses.Add(Main.npc[_warGolemNpcIndex]);
                }
            }
            else
            {
                for (int i = 0; i < _trackedChallengerIndices.Count; i++)
                {
                    int idx = _trackedChallengerIndices[i];
                    if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && !Main.npc[idx].friendly && Main.npc[idx].boss)
                    {
                        activeBosses.Add(Main.npc[idx]);
                    }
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

                bool isWarGolem = boss.type == ModContent.NPCType<WarGolemBossNPC>();
                bool isKing = boss.type == ModContent.NPCType<GladiatorKingExileNPC>();
                bool kingDismounted = boss.ModNPC is GladiatorKingExileNPC kingNpc && !kingNpc.IsMounted;
                bool phase2 = isKing ? kingDismounted : (ratio <= 0.50f);

                Color borderColor = isWarGolem
                    ? new Color(255, 195, 70)
                    : (isKing ? new Color(255, 205, 80) : (phase2 ? new Color(255, 105, 75) : new Color(215, 155, 85)));
                Color fillColor = isWarGolem
                    ? new Color(230, 125, 35)
                    : (phase2 ? new Color(215, 45, 45) : new Color(175, 35, 50));

                string bossName = GetColosseumBossName(boss);
                Utils.DrawBorderStringFourWay(sb, font, bossName, baseLeft + 2f, y - 22f, isWarGolem || isKing ? Color.Gold : new Color(255, 225, 175), Color.Black, Vector2.Zero, 0.84f);

                string statusTag = isWarGolem
                    ? "ARMOR BREAK AT 25%"
                    : (kingDismounted ? "DISMOUNTED — SHARK PIT OPEN" : (phase2 ? "ENRAGED" : ""));

                if (!string.IsNullOrEmpty(statusTag))
                {
                    Vector2 tagSize = font.MeasureString(statusTag) * 0.74f;
                    Color tagColor = isWarGolem ? Color.Gold : new Color(255, 110, 80);
                    Utils.DrawBorderStringFourWay(sb, font, statusTag, baseLeft + barWidth - tagSize.X - 2f, y - 20f, tagColor, Color.Black, Vector2.Zero, 0.74f);
                }

                // Outer border & dark backing
                sb.Draw(pixel, new Rectangle(baseLeft - 2, y - 2, barWidth + 4, barHeight + 4), borderColor);
                sb.Draw(pixel, new Rectangle(baseLeft, y, barWidth, barHeight), new Color(18, 12, 16, 235));

                // Smooth amber damage-drain trail
                int trailWidth = (int)Math.Round(barWidth * trailRatio);
                if (trailWidth > 0)
                {
                    sb.Draw(pixel, new Rectangle(baseLeft, y, trailWidth, barHeight), new Color(255, 210, 115, 200));
                }

                // Live HP fill + subtle top highlight
                int fillWidth = (int)Math.Round(barWidth * ratio);
                if (fillWidth > 0)
                {
                    sb.Draw(pixel, new Rectangle(baseLeft, y, fillWidth, barHeight), fillColor);
                    sb.Draw(pixel, new Rectangle(baseLeft, y, fillWidth, 5), Color.White * 0.22f);
                }

                // Phase / Win-Condition threshold tick markers
                if (isWarGolem)
                {
                    int breakX = baseLeft + (int)Math.Round(barWidth * 0.25f);
                    sb.Draw(pixel, new Rectangle(breakX - 1, y - 2, 3, barHeight + 4), Color.Gold);
                }
                else if (isKing && !kingDismounted)
                {
                    int dismountX = baseLeft + (int)Math.Round(barWidth * 0.40f);
                    sb.Draw(pixel, new Rectangle(dismountX - 1, y, 2, barHeight), Color.White * 0.65f);
                }

                // Centered HP readout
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

        private static string GetColosseumBossName(NPC boss)
        {
            if (boss.type == ModContent.NPCType<GladiatorKingExileNPC>()) return "THE GLADIATOR KING";
            if (boss.type == ModContent.NPCType<WarGolemBossNPC>()) return "THE WAR GOLEM (INTERVENTION)";
            if (boss.type == ModContent.NPCType<LunarWraithNPC>()) return "The Lunar Wraith";
            if (boss.type == ModContent.NPCType<SuperPaladinNPC>()) return "The Unbroken Paladin";
            if (boss.type == ModContent.NPCType<ArenaWerewolfNPC>()) return "The Moon-Cursed Werewolf";
            return boss.TypeName;
        }
    }

    #endregion

    #region Colosseum Career Ladder UI & Command

    public class ColosseumLadderUIState : UIState
    {
        private UIPanel _panel;
        private UIText _rankHeaderText;
        private UIText _prestigeSummaryText;
        private UIText _boutTitleText;
        private UIText _boutDescText;
        private UIText _boutMetaText;

        private UIPanel _wagerButton;
        private UIText _wagerButtonText;
        private UIPanel _fightButton;
        private UIText _fightButtonText;
        private UIPanel _prestigeButton;
        private UIText _prestigeButtonText;
        private UIPanel _exitButton;

        private int _selectedRank = 25;
        private bool _bloodWager = false;

        public override void OnInitialize()
        {
            _panel = new UIPanel();
            _panel.SetPadding(16f);
            _panel.Width.Set(490f, 0f);
            _panel.Height.Set(368f, 0f);
            _panel.HAlign = 0.5f;
            _panel.VAlign = 0.46f;
            _panel.BackgroundColor = new Color(24, 18, 22, 245);
            _panel.BorderColor = new Color(220, 165, 65);
            Append(_panel);

            // Row 1 (Y = 2): Title & Close
            var title = new UIText("Blood & Glory Colosseum", 1.1f);
            title.HAlign = 0.5f;
            title.Top.Set(2f, 0f);
            title.TextColor = new Color(255, 210, 95);
            _panel.Append(title);

            var close = new UIText("X", 1.0f);
            close.Left.Set(-16f, 1f);
            close.Top.Set(2f, 0f);
            close.TextColor = new Color(235, 100, 90);
            close.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<ColosseumUISystem>().CloseUI();
            };
            _panel.Append(close);

            // Row 2 (Y = 34): Standing & Prestige Summary
            _rankHeaderText = new UIText("", 0.88f) { HAlign = 0.5f };
            _rankHeaderText.Top.Set(34f, 0f);
            _rankHeaderText.TextColor = new Color(220, 220, 235);
            _panel.Append(_rankHeaderText);

            _prestigeSummaryText = new UIText("", 0.82f) { HAlign = 0.5f };
            _prestigeSummaryText.Top.Set(56f, 0f);
            _prestigeSummaryText.TextColor = new Color(180, 225, 195);
            _panel.Append(_prestigeSummaryText);

            // Row 3 (Y = 86..196): Selected Bout Card + Prev/Next Rank Nav
            var boutCard = new UIPanel();
            boutCard.SetPadding(12f);
            boutCard.Left.Set(0f, 0f);
            boutCard.Top.Set(86f, 0f);
            boutCard.Width.Set(0f, 1f);
            boutCard.Height.Set(110f, 0f);
            boutCard.BackgroundColor = new Color(16, 14, 20, 235);
            boutCard.BorderColor = new Color(130, 95, 55);
            _panel.Append(boutCard);

            var prevRankBtn = new UIText("< Easier", 0.85f);
            prevRankBtn.Left.Set(4f, 0f);
            prevRankBtn.Top.Set(2f, 0f);
            prevRankBtn.OnMouseOver += (_, _) => prevRankBtn.TextColor = Color.Gold;
            prevRankBtn.OnMouseOut += (_, _) => prevRankBtn.TextColor = Color.White;
            prevRankBtn.OnLeftClick += (_, _) =>
            {
                if (_selectedRank < 25)
                {
                    _selectedRank++;
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            };
            boutCard.Append(prevRankBtn);

            var nextRankBtn = new UIText("Harder >", 0.85f);
            nextRankBtn.Left.Set(-66f, 1f);
            nextRankBtn.Top.Set(2f, 0f);
            nextRankBtn.OnMouseOver += (_, _) => nextRankBtn.TextColor = Color.Gold;
            nextRankBtn.OnMouseOut += (_, _) => nextRankBtn.TextColor = Color.White;
            nextRankBtn.OnLeftClick += (_, _) =>
            {
                int minUnlocked = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>().ColosseumCurrentRank;
                if (_selectedRank > minUnlocked)
                {
                    _selectedRank--;
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            };
            boutCard.Append(nextRankBtn);

            _boutTitleText = new UIText("", 0.96f) { HAlign = 0.5f };
            _boutTitleText.Top.Set(24f, 0f);
            _boutTitleText.TextColor = new Color(255, 220, 110);
            boutCard.Append(_boutTitleText);

            _boutDescText = new UIText("", 0.82f) { HAlign = 0.5f };
            _boutDescText.Top.Set(52f, 0f);
            _boutDescText.TextColor = Color.LightGray;
            boutCard.Append(_boutDescText);

            _boutMetaText = new UIText("", 0.78f) { HAlign = 0.5f };
            _boutMetaText.Top.Set(74f, 0f);
            _boutMetaText.TextColor = new Color(130, 210, 255);
            boutCard.Append(_boutMetaText);

            // Row 4 (Y = 208): Blood Wager Toggle
            _wagerButton = CreateActionButton(0f, 208f, 458f, 34f, out _wagerButtonText);
            _wagerButton.OnLeftClick += (_, _) =>
            {
                _bloodWager = !_bloodWager;
                SoundEngine.PlaySound(SoundID.MenuTick);
            };
            _panel.Append(_wagerButton);

            // Row 5 (Y = 250): Enter Arena Button
            _fightButton = CreateActionButton(0f, 250f, 458f, 38f, out _fightButtonText);
            _fightButton.OnLeftClick += (_, _) =>
            {
                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                SoundEngine.PlaySound(SoundID.Roar);
                ModContent.GetInstance<ColosseumUISystem>().CloseUI();
                ColosseumDirectorSystem.QueueAndEnterBout(_selectedRank, prog.ColosseumPrestigeTier, _bloodWager);
            };
            _panel.Append(_fightButton);

            // Row 6 (Y = 296): Prestige / Exit Arena Split Row
            _prestigeButton = CreateActionButton(0f, 296f, 224f, 34f, out _prestigeButtonText);
            _prestigeButton.OnLeftClick += (_, _) =>
            {
                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.ColosseumCurrentRank <= 1)
                {
                    prog.ColosseumPrestigeTier++;
                    prog.ColosseumCurrentRank = 25;
                    _selectedRank = 25;
                    SoundEngine.PlaySound(SoundID.Item4);
                    Main.NewText($"[c/ffd700:Colosseum Prestiged to Season {prog.ColosseumPrestigeTier}! Ladder reset to Rank 25 with +10 Monster Levels & boosted loot!]", 255, 225, 100);
                }
            };
            _panel.Append(_prestigeButton);

            _exitButton = CreateActionButton(234f, 296f, 224f, 34f, out UIText exitText);
            exitText.SetText("Return to Overworld");
            _exitButton.BackgroundColor = new Color(50, 28, 34, 235);
            _exitButton.BorderColor = new Color(185, 95, 95);
            _exitButton.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<ColosseumUISystem>().CloseUI();
                if (SubworldSystem.IsActive<ColosseumArenaSubworld>())
                {
                    SubworldSystem.Exit();
                }
            };
            _panel.Append(_exitButton);
        }

        private static UIPanel CreateActionButton(float left, float top, float width, float height, out UIText label)
        {
            var btn = new UIPanel();
            btn.SetPadding(4f);
            btn.Left.Set(left, 0f);
            btn.Top.Set(top, 0f);
            btn.Width.Set(width, 0f);
            btn.Height.Set(height, 0f);

            label = new UIText("", 0.88f) { HAlign = 0.5f, VAlign = 0.5f };
            btn.Append(label);
            return btn;
        }

        public void SyncToPlayerRank()
        {
            Player p = Main.LocalPlayer;
            if (p != null && p.active)
            {
                _selectedRank = Math.Clamp(p.GetModPlayer<AtlasProgressionPlayer>().ColosseumCurrentRank, 1, 25);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            if (_panel.ContainsPoint(Main.MouseScreen))
            {
                player.mouseInterface = true;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            _selectedRank = Math.Clamp(_selectedRank, prog.ColosseumCurrentRank, 25);

            ColosseumBoutDefinition bout = ColosseumLadderRegistry.GetBout(_selectedRank, prog.ColosseumPrestigeTier);

            _rankHeaderText.SetText($"Current Standing: Rank {prog.ColosseumCurrentRank} / 25   |   Prestige Season {prog.ColosseumPrestigeTier}");
            _prestigeSummaryText.SetText(prog.WarGolemSurvived
                ? "War Golem Trial: PASSED (Boss Rush Unlocked)"
                : "Topple Rank 1 to face the War Golem's Intervention");

            _boutTitleText.SetText($"Rank {bout.Rank} — {bout.Title}");
            _boutDescText.SetText(bout.Subtitle);

            string pitLabel = bout.PitMode switch
            {
                ArenaPitMode.OpenWithSharks => "Hazard: Flooded Shark Pit OPEN",
                ArenaPitMode.OpensAtBossPhase2 => "Hazard: Shark Pit Opens in Phase 2",
                _ => prog.ColosseumPrestigeTier >= 2 ? "Hazard: Prestige Shark Pit OPEN" : "Arena Floor: Sealed Grate"
            };
            _boutMetaText.SetText(pitLabel);

            _wagerButtonText.SetText(_bloodWager
                ? "Blood Wager: ON (+2 Tiers, All Magic+, +75% Rarity & Set Drop)"
                : "Blood Wager: OFF (Click to Stake Harder Bout for Bonus Loot)");
            _wagerButton.BackgroundColor = _bloodWager ? new Color(85, 28, 32, 240) : new Color(32, 28, 38, 225);
            _wagerButton.BorderColor = _bloodWager ? new Color(255, 95, 85) : new Color(110, 100, 120);

            _fightButtonText.SetText($"ENTER THE SANDS — CHALLENGE RANK {bout.Rank}");
            _fightButton.BackgroundColor = new Color(38, 72, 46, 240);
            _fightButton.BorderColor = new Color(115, 235, 135);

            bool canPrestige = prog.ColosseumCurrentRank <= 1;
            _prestigeButtonText.SetText(canPrestige ? $"Prestige to Season {prog.ColosseumPrestigeTier + 1}" : "Prestige (Claim Rank 1)");
            _prestigeButton.BackgroundColor = canPrestige ? new Color(68, 52, 24, 240) : new Color(28, 26, 32, 200);
            _prestigeButton.BorderColor = canPrestige ? Color.Gold : new Color(75, 70, 85);
            _prestigeButtonText.TextColor = canPrestige ? Color.Gold : Color.Gray;
        }
    }

    public class ColosseumUISystem : ModSystem
    {
        private UserInterface _interface;
        private ColosseumLadderUIState _state;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _interface = new UserInterface();
                _state = new ColosseumLadderUIState();
                _state.Activate();
            }
        }

        public void OpenUI()
        {
            if (_interface == null) return;
            _state.SyncToPlayerRank();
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
                    "WarpedAtlas: Colosseum Career UI",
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

    public class ColosseumCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "colosseum";
        public override string Usage => "/colosseum [rank 1-25] [wager]";
        public override string Description => "Opens the Blood & Glory Colosseum Career UI, or directly launches a specific Rank bout for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0)
            {
                ModContent.GetInstance<ColosseumUISystem>().ToggleUI();
                return;
            }

            if (args[0].Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                if (SubworldSystem.IsActive<ColosseumArenaSubworld>())
                    SubworldSystem.Exit();
                return;
            }

            if (int.TryParse(args[0], out int rank))
            {
                bool wager = args.Length >= 2 && args[1].Equals("wager", StringComparison.OrdinalIgnoreCase);
                int prestige = caller.Player.GetModPlayer<AtlasProgressionPlayer>().ColosseumPrestigeTier;
                caller.Reply($"Entering Colosseum Rank {Math.Clamp(rank, 1, 25)} (Prestige {prestige}, Wager: {wager})...", Color.Gold);
                ColosseumDirectorSystem.QueueAndEnterBout(rank, prestige, wager);
            }
        }
    }

    #endregion
}