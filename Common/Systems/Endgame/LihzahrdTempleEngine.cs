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
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;
using Terraria.Utilities;
using Terraria.WorldBuilding;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Content.Tiles;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Content.Items.Endgame;
using WarpedAtlas.Content.NPCs.Endgame;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.Systems.Endgame
{
    #region Temple Data Models, Tokens & Persistent Player State

    public enum TempleRoomArchetype
    {
        ExteriorGate,
        CombatChamber,
        FloodedAqueduct,
        TrapVault,
        ExileAmbush,
        RelicShrine,
        MiniBossSanctum,
        DeitySanctum
    }

    public enum TempleNodeState
    {
        Locked,
        Available,
        Cleared
    }

    public enum TempleTokenType
    {
        Bloodline,       // Every enemy at least Magic (+25% Rare), +60% Loot Rarity
        RivalSeekers,    // Injects 3 extra Rogue Exile Ambush rooms
        TwinAltars,      // Adds 2 extra Mini-Boss rooms on Floors 2-4
        SearingTraps,    // Triples Lihzahrd traps & adds 2 Trap Vaults
        AwakenedSun,     // Empowers Floor 5 Solar Deity (+2 Tiers, enraged phase, Deity Unique drop)
        GoldenLabyrinth  // Doubles pack size & unlocks horizontal cross-links on every floor
    }

    public class TempleTokenMetadata
    {
        public TempleTokenType Type { get; init; }
        public string Name { get; init; }
        public string ShortTag { get; init; }
        public string Description { get; init; }
        public Color Accent { get; init; }

        public static readonly TempleTokenMetadata[] All =
        {
            new TempleTokenMetadata
            {
                Type = TempleTokenType.Bloodline,
                Name = "Token of the Bloodline",
                ShortTag = "Bloodline",
                Description = "All Temple monsters spawn at least Magic (+25% Rare). +60% Loot Rarity.",
                Accent = new Color(115, 195, 255)
            },
            new TempleTokenMetadata
            {
                Type = TempleTokenType.RivalSeekers,
                Name = "Token of Rival Seekers",
                ShortTag = "Exiles",
                Description = "Converts 3 chambers into high-tier Rogue Exile Ambushes. +35% Rarity.",
                Accent = new Color(255, 130, 115)
            },
            new TempleTokenMetadata
            {
                Type = TempleTokenType.TwinAltars,
                Name = "Token of the Twin Altars",
                ShortTag = "Mini-Boss",
                Description = "Adds 2 extra Mini-Boss Sanctums (Floors 2-4) dropping bonus Tokens & Uniques.",
                Accent = new Color(255, 195, 75)
            },
            new TempleTokenMetadata
            {
                Type = TempleTokenType.SearingTraps,
                Name = "Token of Searing Traps",
                ShortTag = "Trap Vault",
                Description = "Triples wired Lihzahrd traps & adds 2 Trap Vaults guaranteeing Set pieces.",
                Accent = new Color(255, 145, 55)
            },
            new TempleTokenMetadata
            {
                Type = TempleTokenType.AwakenedSun,
                Name = "Token of the Awakened Sun",
                ShortTag = "Sun Deity",
                Description = "Empowers Tonatiuh (+2 Tiers, enraged beams) & guarantees a Deity Unique drop.",
                Accent = new Color(255, 225, 90)
            },
            new TempleTokenMetadata
            {
                Type = TempleTokenType.GoldenLabyrinth,
                Name = "Token of the Golden Labyrinth",
                ShortTag = "Labyrinth",
                Description = "Doubles monster pack sizes and opens lateral cross-links on every floor.",
                Accent = new Color(145, 240, 155)
            }
        };

        public static TempleTokenMetadata Get(TempleTokenType type) => All[(int)type];
    }

    public class TempleRoomNode
    {
        public int Floor; // 0 = Floor 1 (Exterior Base) ... 4 = Floor 5 (Summit)
        public int Col;   // 0..5 (Deity sits at Floor 4, Col 2)
        public string RoomTitle;
        public TempleRoomArchetype Archetype;
        public TempleNodeState State = TempleNodeState.Locked;
        public string MiniBossKey = ""; // "SunPriest" or "JaguarSentinel"
        public List<Point> NextLinks = new();

        public Point Coord => new Point(Col, Floor);
    }

    public class TempleLayerGraph
    {
        public const int Floors = 5;
        public const int Cols = 6;
        public const int DeityCol = 2;

        public int LayerNumber { get; private set; } = 1;
        public bool IsStoryLayer { get; private set; } = true;
        public List<TempleTokenType> ActiveTokens { get; } = new();
        public TempleRoomNode[,] Grid { get; } = new TempleRoomNode[Floors, Cols];

        public int EffectiveTier => 8 + LayerNumber + (ActiveTokens.Contains(TempleTokenType.AwakenedSun) ? 2 : 0);

        public static TempleLayerGraph BuildStoryLayer()
        {
            var graph = new TempleLayerGraph
            {
                LayerNumber = 1,
                IsStoryLayer = true
            };

            // Curated 5x6 Story Pyramid layout (exterior gates -> inner sanctum)
            TempleRoomArchetype[,] layout =
            {
                // Floor 1 (Exterior Perimeter — West & East Gates unlocked)
                { TempleRoomArchetype.ExteriorGate, TempleRoomArchetype.CombatChamber, TempleRoomArchetype.TrapVault, TempleRoomArchetype.CombatChamber, TempleRoomArchetype.RelicShrine, TempleRoomArchetype.ExteriorGate },
                // Floor 2 (Outer Galleries — Mini-Boss 1: Obsidian Sun-Priest)
                { TempleRoomArchetype.CombatChamber, TempleRoomArchetype.MiniBossSanctum, TempleRoomArchetype.FloodedAqueduct, TempleRoomArchetype.TrapVault, TempleRoomArchetype.MiniBossSanctum, TempleRoomArchetype.CombatChamber },
                // Floor 3 (Sacrificial Aqueducts — Exiles & Flooded Halls)
                { TempleRoomArchetype.TrapVault, TempleRoomArchetype.FloodedAqueduct, TempleRoomArchetype.ExileAmbush, TempleRoomArchetype.RelicShrine, TempleRoomArchetype.FloodedAqueduct, TempleRoomArchetype.ExileAmbush },
                // Floor 4 (Inner Reliquary — Mini-Boss 2: Gilded Jaguar Sentinel)
                { TempleRoomArchetype.CombatChamber, TempleRoomArchetype.TrapVault, TempleRoomArchetype.MiniBossSanctum, TempleRoomArchetype.MiniBossSanctum, TempleRoomArchetype.ExileAmbush, TempleRoomArchetype.CombatChamber },
                // Floor 5 (Heart of the Sun — Summit wings lead inward to central Solar Deity at Col 2)
                { TempleRoomArchetype.RelicShrine, TempleRoomArchetype.TrapVault, TempleRoomArchetype.DeitySanctum, TempleRoomArchetype.ExileAmbush, TempleRoomArchetype.TrapVault, TempleRoomArchetype.RelicShrine }
            };

            for (int f = 0; f < Floors; f++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    TempleRoomArchetype arch = layout[f, c];
                    var node = new TempleRoomNode
                    {
                        Floor = f,
                        Col = c,
                        Archetype = arch,
                        RoomTitle = GetRoomTitle(arch, f, c),
                        State = (f == 0 && (c == 0 || c == Cols - 1)) ? TempleNodeState.Available : TempleNodeState.Locked
                    };

                    if (arch == TempleRoomArchetype.MiniBossSanctum)
                    {
                        node.MiniBossKey = (f <= 1) ? "SunPriest" : "JaguarSentinel";
                        node.RoomTitle = node.MiniBossKey == "SunPriest" ? "Altar of the Sun-Priest" : "Gilded Jaguar Reliquary";
                    }

                    graph.Grid[f, c] = node;
                }
            }

            WirePyramidConnections(graph, lateralLinks: false);
            return graph;
        }

        public static TempleLayerGraph BuildInfiniteLayer(int layerNumber, List<TempleTokenType> slottedTokens)
        {
            var graph = new TempleLayerGraph
            {
                LayerNumber = Math.Max(2, layerNumber),
                IsStoryLayer = false
            };

            if (slottedTokens != null)
            {
                graph.ActiveTokens.AddRange(slottedTokens);
            }

            UnifiedRandom rng = new UnifiedRandom(Environment.TickCount ^ (layerNumber * 7919));

            for (int f = 0; f < Floors; f++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    TempleRoomArchetype arch;
                    if (f == 0 && (c == 0 || c == Cols - 1))
                    {
                        arch = TempleRoomArchetype.ExteriorGate;
                    }
                    else if (f == Floors - 1 && c == DeityCol)
                    {
                        arch = TempleRoomArchetype.DeitySanctum;
                    }
                    else
                    {
                        int roll = rng.Next(100);
                        if (roll < 38) arch = TempleRoomArchetype.CombatChamber;
                        else if (roll < 56) arch = TempleRoomArchetype.FloodedAqueduct;
                        else if (roll < 72) arch = TempleRoomArchetype.TrapVault;
                        else if (roll < 86) arch = TempleRoomArchetype.ExileAmbush;
                        else arch = TempleRoomArchetype.RelicShrine;
                    }

                    graph.Grid[f, c] = new TempleRoomNode
                    {
                        Floor = f,
                        Col = c,
                        Archetype = arch,
                        RoomTitle = GetRoomTitle(arch, f, c),
                        State = (f == 0 && (c == 0 || c == Cols - 1)) ? TempleNodeState.Available : TempleNodeState.Locked
                    };
                }
            }

            // Always guarantee at least 2 Mini-Boss rooms (1 on Floor 2, 1 on Floor 4)
            PromoteRoomToMiniBoss(graph.Grid[1, rng.Next(1, 5)], "SunPriest");
            PromoteRoomToMiniBoss(graph.Grid[3, rng.Next(1, 5)], "JaguarSentinel");

            // Apply Temple Token room injections
            if (graph.ActiveTokens.Contains(TempleTokenType.TwinAltars))
            {
                InjectSpecialRooms(graph, 2, TempleRoomArchetype.MiniBossSanctum, rng, isMiniBoss: true);
            }

            if (graph.ActiveTokens.Contains(TempleTokenType.RivalSeekers))
            {
                InjectSpecialRooms(graph, 3, TempleRoomArchetype.ExileAmbush, rng);
            }

            if (graph.ActiveTokens.Contains(TempleTokenType.SearingTraps))
            {
                InjectSpecialRooms(graph, 2, TempleRoomArchetype.TrapVault, rng);
            }

            bool goldenLab = graph.ActiveTokens.Contains(TempleTokenType.GoldenLabyrinth);
            WirePyramidConnections(graph, lateralLinks: goldenLab);
            return graph;
        }

        private static void PromoteRoomToMiniBoss(TempleRoomNode node, string key)
        {
            node.Archetype = TempleRoomArchetype.MiniBossSanctum;
            node.MiniBossKey = key;
            node.RoomTitle = key == "SunPriest" ? "Altar of the Sun-Priest" : "Gilded Jaguar Reliquary";
        }

        private static void InjectSpecialRooms(TempleLayerGraph graph, int count, TempleRoomArchetype targetType, UnifiedRandom rng, bool isMiniBoss = false)
        {
            List<TempleRoomNode> candidates = new();
            for (int f = 1; f < Floors - 1; f++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    TempleRoomNode n = graph.Grid[f, c];
                    if (n.Archetype != targetType && n.Archetype != TempleRoomArchetype.MiniBossSanctum && n.Archetype != TempleRoomArchetype.DeitySanctum)
                    {
                        candidates.Add(n);
                    }
                }
            }

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int swap = rng.Next(i + 1);
                (candidates[i], candidates[swap]) = (candidates[swap], candidates[i]);
            }

            for (int i = 0; i < Math.Min(count, candidates.Count); i++)
            {
                if (isMiniBoss)
                {
                    PromoteRoomToMiniBoss(candidates[i], i % 2 == 0 ? "SunPriest" : "JaguarSentinel");
                }
                else
                {
                    candidates[i].Archetype = targetType;
                    candidates[i].RoomTitle = GetRoomTitle(targetType, candidates[i].Floor, candidates[i].Col);
                }
            }
        }

        private static void WirePyramidConnections(TempleLayerGraph graph, bool lateralLinks)
        {
            for (int f = 0; f < Floors; f++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    TempleRoomNode node = graph.Grid[f, c];
                    node.NextLinks.Clear();

                    if (f < Floors - 1)
                    {
                        // Fork straight upward + diagonally inward toward the center summit
                        node.NextLinks.Add(new Point(c, f + 1));

                        if (c < DeityCol && c + 1 < Cols)
                            node.NextLinks.Add(new Point(c + 1, f + 1));
                        else if (c > DeityCol && c - 1 >= 0)
                            node.NextLinks.Add(new Point(c - 1, f + 1));
                        else
                        {
                            if (c - 1 >= 0) node.NextLinks.Add(new Point(c - 1, f + 1));
                            if (c + 1 < Cols) node.NextLinks.Add(new Point(c + 1, f + 1));
                        }

                        // Golden Labyrinth opens lateral side-stepping on every floor
                        if (lateralLinks)
                        {
                            if (c > 0) node.NextLinks.Add(new Point(c - 1, f));
                            if (c < Cols - 1) node.NextLinks.Add(new Point(c + 1, f));
                        }
                    }
                    else
                    {
                        // Floor 5 wings converge inward onto the central Solar Deity Sanctum (Col 2)
                        if (c < DeityCol) node.NextLinks.Add(new Point(c + 1, f));
                        else if (c > DeityCol) node.NextLinks.Add(new Point(c - 1, f));
                    }
                }
            }
        }

        public void MarkClearedAndUnlockNext(int floor, int col)
        {
            if (floor < 0 || floor >= Floors || col < 0 || col >= Cols)
                return;

            TempleRoomNode cleared = Grid[floor, col];
            cleared.State = TempleNodeState.Cleared;

            foreach (Point next in cleared.NextLinks)
            {
                if (next.Y >= 0 && next.Y < Floors && next.X >= 0 && next.X < Cols)
                {
                    TempleRoomNode target = Grid[next.Y, next.X];
                    if (target.State == TempleNodeState.Locked)
                    {
                        target.State = TempleNodeState.Available;
                    }
                }
            }
        }

        public bool IsDeityCleared => Grid[Floors - 1, DeityCol].State == TempleNodeState.Cleared;

        private static string GetRoomTitle(TempleRoomArchetype arch, int floor, int col)
        {
            return arch switch
            {
                TempleRoomArchetype.ExteriorGate => col == 0 ? "West Jungle Gate" : "East Jungle Gate",
                TempleRoomArchetype.CombatChamber => $"Lihzahrd Garrison F{floor + 1}",
                TempleRoomArchetype.FloodedAqueduct => "Sacrificial Aqueduct",
                TempleRoomArchetype.TrapVault => "Searing Trap Vault",
                TempleRoomArchetype.ExileAmbush => "Rogue Seeker Den",
                TempleRoomArchetype.RelicShrine => "Sun-Gold Reliquary",
                TempleRoomArchetype.MiniBossSanctum => "Temple Guardian Sanctum",
                TempleRoomArchetype.DeitySanctum => "Heart of the Sun (Tonatiuh)",
                _ => "Temple Chamber"
            };
        }
    }

    public class TempleProgressPlayer : ModPlayer
    {
        public readonly int[] TokenCounts = new int[6];
        public readonly List<TempleTokenType> SlottedTokens = new();

        public int MaxTokenSlots
        {
            get
            {
                var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
                return Math.Clamp(3 + prog.TempleSanctumKeystones, 3, 5);
            }
        }

        public void GrantToken(TempleTokenType type, int amount = 1)
        {
            TokenCounts[(int)type] = Math.Clamp(TokenCounts[(int)type] + amount, 0, 99);
        }

        public void GrantStarterTokensIfEmpty()
        {
            if (TokenCounts.Sum() == 0)
            {
                GrantToken(TempleTokenType.Bloodline, 2);
                GrantToken(TempleTokenType.TwinAltars, 1);
                GrantToken(TempleTokenType.SearingTraps, 1);
            }
        }

        public override void SaveData(TagCompound tag)
        {
            tag["TempleTokenCounts"] = TokenCounts.ToList();
        }

        public override void LoadData(TagCompound tag)
        {
            if (tag.ContainsKey("TempleTokenCounts"))
            {
                var list = tag.GetList<int>("TempleTokenCounts");
                for (int i = 0; i < Math.Min(TokenCounts.Length, list.Count); i++)
                {
                    TokenCounts[i] = Math.Clamp(list[i], 0, 99);
                }
            }
        }
    }

    #endregion

    #region Bespoke Temple Mini-Bosses & Floor 5 Story Deity (Independent AI & PreDraw)

    /// <summary>
    /// Floor 2 Mini-Boss: Obsidian Sun-Priest — teleports between temple perches, fires solar fireball rings, drains Spirit Ward.
    /// </summary>
    public class ObsidianSunPriestNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.CultistBoss;

        private int _teleportCooldown = 140;
        private int _volleyCooldown = 80;
        private int _flareCooldown = 220;
        private int _flareTelegraphTimer;
        private Vector2 _flareTargetCenter;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.CultistBoss];
        }

        public override void SetDefaults()
        {
            NPC.width = 34;
            NPC.height = 50;
            NPC.damage = 72;
            NPC.defense = 28;
            NPC.lifeMax = 7200;
            NPC.HitSound = SoundID.NPCHit55;
            NPC.DeathSound = SoundID.NPCDeath59;
            NPC.knockBackResist = 0.05f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.boss = true;
            NPC.scale = 1.2f;
            NPC.aiStyle = -1;
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter += 0.14;
            int frames = Math.Max(1, Main.npcFrameCount[Type]);
            int idx = (int)NPC.frameCounter % frames;
            NPC.frame.Y = idx * frameHeight;
        }

        public override void AI()
        {
            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity *= 0.85f;
                return;
            }

            NPC.direction = target.Center.X >= NPC.Center.X ? 1 : -1;
            NPC.spriteDirection = NPC.direction;

            // Gentle levitation bob
            NPC.velocity = new Vector2(NPC.velocity.X * 0.92f, (float)Math.Sin(Main.GameUpdateCount * 0.06f) * 1.1f);

            if (Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, -1f, 90, default, 1.2f);
                d.noGravity = true;
            }

            if (_teleportCooldown > 0) _teleportCooldown--;
            if (_volleyCooldown > 0) _volleyCooldown--;
            if (_flareCooldown > 0) _flareCooldown--;

            // 1. Telegraphed Solar Flare Detonation (Ward-Draining Blast)
            if (_flareTelegraphTimer > 0)
            {
                _flareTelegraphTimer--;
                if (_flareTelegraphTimer == 0)
                {
                    SoundEngine.PlaySound(SoundID.Item74, _flareTargetCenter);
                    for (int i = 0; i < 24; i++)
                    {
                        Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * 5.5f;
                        Dust d = Dust.NewDustPerfect(_flareTargetCenter, DustID.GoldFlame, vel, 80, default, 1.7f);
                        d.noGravity = true;
                    }

                    if (Vector2.Distance(target.Center, _flareTargetCenter) <= 105f && target.immuneTime <= 0)
                    {
                        var prog = target.GetModPlayer<AtlasProgressionPlayer>();
                        if (prog.CurrentWard > 0f)
                        {
                            float wardLoss = Math.Max(20f, prog.MaxWard * 0.25f);
                            prog.CurrentWard = Math.Max(0f, prog.CurrentWard - wardLoss);
                            CombatText.NewText(target.Hitbox, Color.MediumPurple, $"-{(int)wardLoss} Ward", dramatic: false);
                        }
                        target.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), (int)(NPC.damage * 1.1f), NPC.direction);
                    }
                }
                return;
            }

            // 2. Blink to a new perch inside the chamber
            if (_teleportCooldown <= 0)
            {
                _teleportCooldown = 195;
                Rectangle chamber = TempleRoomSubworld.ChamberBounds;
                if (!chamber.IsEmpty)
                {
                    Vector2 dest = new Vector2(
                        Main.rand.Next(chamber.Left + 8, Math.Max(chamber.Left + 9, chamber.Right - 8)) * 16f,
                        Main.rand.Next(chamber.Top + 6, Math.Max(chamber.Top + 7, chamber.Bottom - 8)) * 16f
                    );
                    NPC.Center = dest;
                    NPC.netUpdate = true;
                    SoundEngine.PlaySound(SoundID.Item8, dest);
                }
            }

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // 3. Rotating Sun-Fireball Spread
            if (_volleyCooldown <= 0)
            {
                _volleyCooldown = 92;
                SoundEngine.PlaySound(SoundID.Item20, NPC.Center);
                Vector2 aim = Vector2.Normalize(target.Center - NPC.Center);
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 0.95f);

                for (int i = -2; i <= 2; i++)
                {
                    Vector2 vel = aim.RotatedBy(i * 0.20f) * 9.5f;
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, vel, ProjectileID.CultistBossFireBall, projDmg, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                    }
                }
            }

            // 4. Cast Solar Flare Ring at player position
            if (_flareCooldown <= 0)
            {
                _flareCooldown = 250;
                _flareTelegraphTimer = 55;
                _flareTargetCenter = target.Center;
                CombatText.NewText(NPC.Hitbox, Color.Gold, "SOLAR FLARE!", dramatic: true);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, 46f, screenPos, new Color(255, 190, 60, 150), 2.5f, 22);

            if (_flareTelegraphTimer > 0)
            {
                float progress = 1f - (_flareTelegraphTimer / 55f);
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, _flareTargetCenter, 105f, screenPos, Color.OrangeRed * 0.85f, 3.5f, 28);
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, _flareTargetCenter, 105f * progress, screenPos, Color.Gold * 0.7f, 2f, 22);
            }

            return true;
        }
    }

    /// <summary>
    /// Floor 4 Mini-Boss: Gilded Jaguar Sentinel — relentless leaping temple guardian dropping earth boulders and pounce dashes.
    /// </summary>
    public class GildedJaguarSentinelNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.LihzahrdCrawler;

        private int _pounceCooldown = 95;
        private int _pounceTelegraph;
        private Vector2 _pounceDir;
        private int _pounceDashTimer;
        private int _boulderCooldown = 165;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.LihzahrdCrawler];
            NPCID.Sets.TrailCacheLength[Type] = 6;
            NPCID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            NPC.width = 50;
            NPC.height = 38;
            NPC.damage = 84;
            NPC.defense = 38;
            NPC.lifeMax = 9200;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0.08f;
            NPC.boss = true;
            NPC.scale = 1.45f;
            NPC.aiStyle = -1;
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter += Math.Abs(NPC.velocity.X) > 0.5f ? 0.25 : 0.08;
            int frames = Math.Max(1, Main.npcFrameCount[Type]);
            NPC.frame.Y = ((int)NPC.frameCounter % frames) * frameHeight;
        }

        public override void AI()
        {
            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity.X *= 0.85f;
                return;
            }

            Vector2 toTarget = target.Center - NPC.Center;
            int dir = toTarget.X >= 0 ? 1 : -1;
            NPC.direction = dir;
            NPC.spriteDirection = dir;

            if (_pounceCooldown > 0) _pounceCooldown--;
            if (_boulderCooldown > 0) _boulderCooldown--;

            if (_pounceTelegraph > 0)
            {
                _pounceTelegraph--;
                NPC.velocity.X *= 0.7f;
                if (_pounceTelegraph == 0)
                {
                    _pounceDashTimer = 26;
                    NPC.velocity = _pounceDir * 15.5f + new Vector2(0f, -3.5f);
                    SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                }
                return;
            }

            if (_pounceDashTimer > 0)
            {
                _pounceDashTimer--;
                if (Main.rand.NextBool(2))
                {
                    Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 80, default, 1.4f);
                    d.noGravity = true;
                }
                return;
            }

            // Aggressive sprint & platform leaps
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 6.8f, 0.16f);
            if ((NPC.collideX || target.Center.Y < NPC.Center.Y - 64f) && NPC.velocity.Y == 0f)
            {
                NPC.velocity.Y = -9.6f;
            }

            // Initiate telegraphed Jaguar Pounce
            if (_pounceCooldown <= 0 && toTarget.Length() < 520f && NPC.velocity.Y == 0f)
            {
                _pounceCooldown = 135;
                _pounceTelegraph = 32;
                _pounceDir = Vector2.Normalize(toTarget.LengthSquared() > 1f ? toTarget : new Vector2(dir, 0f));
                CombatText.NewText(NPC.Hitbox, Color.Gold, "JAGUAR POUNCE!", dramatic: false);
                return;
            }

            // Seismic Earth Boulder Cascade
            if (_boulderCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _boulderCooldown = 185;
                SoundEngine.PlaySound(SoundID.Item69, NPC.Center);
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.0f);

                for (int i = -1; i <= 1; i++)
                {
                    Vector2 vel = new Vector2(dir * (6f + i * 2.2f), -7.5f);
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Top, vel, ProjectileID.BoulderStaffOfEarth, projDmg, 4f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                    }
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D tex = TextureAssets.Npc[Type].Value;
            SpriteEffects flip = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origin = NPC.frame.Size() * 0.5f;

            // Golden afterimages during pounce
            if (_pounceDashTimer > 0)
            {
                for (int i = 0; i < NPC.oldPos.Length; i++)
                {
                    Vector2 pos = NPC.oldPos[i] + NPC.Size * 0.5f - screenPos;
                    float alpha = (NPC.oldPos.Length - i) / (float)NPC.oldPos.Length * 0.5f;
                    spriteBatch.Draw(tex, pos, NPC.frame, Color.Gold * alpha, 0f, origin, NPC.scale, flip, 0f);
                }
            }

            if (_pounceTelegraph > 0)
            {
                Vector2 end = NPC.Center + _pounceDir * 280f;
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, Color.Gold * 0.85f, 5f);
            }

            // Render gilded jaguar body
            Color gildedTint = Color.Lerp(drawColor, new Color(255, 210, 80), 0.5f);
            spriteBatch.Draw(tex, NPC.Center - screenPos, NPC.frame, gildedTint, 0f, origin, NPC.scale, flip, 0f);
            return false;
        }
    }

    /// <summary>
    /// Floor 5 Story & Infinite Deity Boss: Tonatiuh's Avatar — orbiting Solar Totems, sweeping Solar Deathray, fireball constellations.
    /// </summary>
    public class SolarDeityBossNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.GolemHeadFree;

        public bool IsAwakened { get; set; }

        private int _beamCooldown = 210;
        private int _beamState; // 0 = idle, 1 = telegraphing, 2 = sweeping beam
        private int _beamTimer;
        private float _beamAngle;
        private float _beamSweepDir = 1f;

        private int _novaCooldown = 115;
        private int _totemShotCooldown = 85;
        private bool _enragedPhase2;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.GolemHeadFree];
        }

        public override void SetDefaults()
        {
            NPC.width = 78;
            NPC.height = 78;
            NPC.damage = 96;
            NPC.defense = 44;
            NPC.lifeMax = 18500;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.knockBackResist = 0.0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.boss = true;
            NPC.scale = 1.35f;
            NPC.aiStyle = -1;
        }

        public override void FindFrame(int frameHeight)
        {
            int frames = Math.Max(1, Main.npcFrameCount[Type]);
            NPC.frame.Y = (_enragedPhase2 && frames > 1) ? frameHeight : 0;
        }

        public override void AI()
        {
            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity *= 0.9f;
                return;
            }

            if (!_enragedPhase2 && NPC.life <= NPC.lifeMax * 0.50f)
            {
                _enragedPhase2 = true;
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                CombatText.NewText(NPC.Hitbox, Color.Gold, IsAwakened ? "TONATIUH AWAKENED — SOLAR ECLIPSE!" : "SOLAR ASCENSION!", dramatic: true);
            }

            // Orbit smoothly above the sanctum center
            Rectangle room = TempleRoomSubworld.ChamberBounds;
            Vector2 sanctumCenter = room.IsEmpty
                ? target.Center + new Vector2(0f, -150f)
                : new Vector2(room.Center.X * 16f, (room.Top + 10) * 16f);

            float t = Main.GameUpdateCount * (_enragedPhase2 ? 0.032f : 0.020f);
            Vector2 hoverDest = sanctumCenter + new Vector2((float)Math.Cos(t) * 190f, (float)Math.Sin(t * 1.4f) * 55f);

            if (_beamState == 0)
            {
                Vector2 toDest = hoverDest - NPC.Center;
                NPC.velocity = Vector2.Lerp(NPC.velocity, toDest * 0.045f, 0.1f);
            }
            else
            {
                NPC.velocity *= 0.84f;
            }

            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, -1.2f, 80, default, 1.5f);
                d.noGravity = true;
            }

            // Sweeping Solar Deathray State Machine
            if (_beamState == 1)
            {
                _beamTimer--;
                if (_beamTimer > 22)
                {
                    _beamAngle = _beamAngle.AngleLerp((target.Center - NPC.Center).ToRotation(), 0.08f);
                }

                if (_beamTimer <= 0)
                {
                    _beamState = 2;
                    _beamTimer = IsAwakened ? 105 : 80;
                    SoundEngine.PlaySound(SoundID.Zombie104, NPC.Center);
                }
                return;
            }
            else if (_beamState == 2)
            {
                _beamTimer--;
                _beamAngle += _beamSweepDir * (_enragedPhase2 ? 0.020f : 0.015f);

                Vector2 end = NPC.Center + _beamAngle.ToRotationVector2() * 980f;
                float hitPoint = 0f;
                if (Collision.CheckAABBvLineCollision(target.Hitbox.TopLeft(), target.Hitbox.Size(), NPC.Center, end, 26f, ref hitPoint))
                {
                    if (target.immuneTime <= 0)
                    {
                        var prog = target.GetModPlayer<AtlasProgressionPlayer>();
                        if (prog.CurrentEnergyShield > 0f)
                        {
                            float esLoss = Math.Max(30f, prog.MaxEnergyShield * 0.22f);
                            prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - esLoss);
                            CombatText.NewText(target.Hitbox, Color.Cyan, $"-{(int)esLoss} ES", dramatic: false);
                        }
                        target.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), (int)(NPC.damage * 1.15f), target.Center.X >= NPC.Center.X ? 1 : -1);
                    }
                }

                if (_beamTimer <= 0)
                {
                    _beamState = 0;
                    _beamCooldown = _enragedPhase2 ? 210 : 280;
                }
                return;
            }

            if (_beamCooldown > 0) _beamCooldown--;
            if (_novaCooldown > 0) _novaCooldown--;
            if (_totemShotCooldown > 0) _totemShotCooldown--;

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // 1. Orbiting Solar Totem Laser Shots
            if (_totemShotCooldown <= 0)
            {
                _totemShotCooldown = _enragedPhase2 ? 68 : 95;
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 0.9f);
                int totemCount = _enragedPhase2 ? 4 : 3;

                for (int i = 0; i < totemCount; i++)
                {
                    float orbAngle = (Main.GameUpdateCount * 0.04f) + (MathHelper.TwoPi * i / totemCount);
                    Vector2 totemPos = NPC.Center + orbAngle.ToRotationVector2() * 104f;
                    Vector2 aim = Vector2.Normalize(target.Center - totemPos) * 11.5f;

                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), totemPos, aim, ProjectileID.EyeBeam, projDmg, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                    }
                }
                SoundEngine.PlaySound(SoundID.Item33, NPC.Center);
            }

            // 2. Solar Fireball Constellation Burst
            if (_novaCooldown <= 0)
            {
                _novaCooldown = _enragedPhase2 ? 120 : 155;
                int bolts = IsAwakened ? 12 : (_enragedPhase2 ? 10 : 8);
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.0f);
                float baseRot = Main.rand.NextFloat(MathHelper.TwoPi);

                for (int i = 0; i < bolts; i++)
                {
                    float angle = baseRot + MathHelper.TwoPi * i / bolts;
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, angle.ToRotationVector2() * 8.5f, ProjectileID.CultistBossFireBall, projDmg, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                    }
                }
                SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
            }

            // 3. Initiate Sweeping Solar Beam
            if (_beamCooldown <= 0)
            {
                _beamState = 1;
                _beamTimer = 56;
                _beamSweepDir = Main.rand.NextBool() ? 1f : -1f;
                _beamAngle = (target.Center - NPC.Center).ToRotation() - _beamSweepDir * 0.55f;
                CombatText.NewText(NPC.Hitbox, Color.Gold, "SOLAR JUDGEMENT!", dramatic: true);
                SoundEngine.PlaySound(SoundID.Item15, NPC.Center);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // Draw orbiting Solar Totems
            int totemCount = _enragedPhase2 ? 4 : 3;
            for (int i = 0; i < totemCount; i++)
            {
                float orbAngle = (Main.GameUpdateCount * 0.04f) + (MathHelper.TwoPi * i / totemCount);
                Vector2 totemPos = NPC.Center + orbAngle.ToRotationVector2() * 104f;
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, totemPos, 16f, screenPos, Color.Gold, 3f, 12);
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, totemPos, 8f, screenPos, Color.OrangeRed, 3f, 10);
            }

            // Draw Solar Judgement Beam telegraph & active beam
            if (_beamState == 1)
            {
                Vector2 end = NPC.Center + _beamAngle.ToRotationVector2() * 980f;
                float flash = 0.45f + 0.45f * (float)Math.Sin(Main.GameUpdateCount * 0.55f);
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, Color.Gold * flash, 5f);
            }
            else if (_beamState == 2)
            {
                Vector2 end = NPC.Center + _beamAngle.ToRotationVector2() * 980f;
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, new Color(255, 130, 30, 225), 30f);
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, Color.LightGoldenrodYellow, 12f);
            }

            ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, _enragedPhase2 ? 78f : 62f, screenPos, new Color(255, 200, 60, 145), 3f, 26);
            return true;
        }
    }

    #endregion

    #region Solid-Monolith Multi-Room Temple Wing Subworld (Altar Exit Loop)

    public class TempleWingRoom
    {
        public Point GridCoord;
        public Rectangle Bounds;
        public string Role = "Hall"; // Entrance, Hall, Aqueduct, TrapVault, ExileAlcove, Sanctum
        public bool IsDeadEnd;
        public readonly List<TempleWingRoom> Links = new();
    }

    public class TempleRoomSubworld : Subworld
    {
        public override int Width => 960;
        public override int Height => 620;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => false;

        // ChamberBounds points to the Final Sanctum / Boss Arena (keeps boss AI hooks seamless)
        public static Rectangle ChamberBounds { get; private set; }
        public static Rectangle WingBounds { get; private set; }
        public static readonly List<TempleWingRoom> WingRooms = new();
        public static readonly List<Rectangle> CarvedRects = new();

        public static int AltarX { get; private set; }
        public static int AltarY { get; private set; }
        public static bool AltarUnsealed { get; private set; }

        public override List<GenPass> Tasks => new List<GenPass>
        {
            new PassLegacy("Carving Lihzahrd Temple Wing", (progress, configuration) =>
            {
                try
                {
                    TempleRoomNode node = TempleDirectorSystem.PendingNode;
                    TempleLayerGraph layer = TempleDirectorSystem.ActiveLayer;
                    UnifiedRandom rng = new UnifiedRandom(Environment.TickCount);

                    string title = node?.RoomTitle ?? "Lihzahrd Wing";
                    progress.Message = $"Carving {title}...";

                    ushort brick = TileID.LihzahrdBrick;
                    ushort wall = WallID.LihzahrdBrickUnsafe;

                    WingRooms.Clear();
                    CarvedRects.Clear();

                    bool isDeity = node?.Archetype == TempleRoomArchetype.DeitySanctum;
                    bool isMiniBoss = node?.Archetype == TempleRoomArchetype.MiniBossSanctum;
                    bool goldenLab = layer != null && layer.ActiveTokens.Contains(TempleTokenType.GoldenLabyrinth);
                    bool searingToken = layer != null && layer.ActiveTokens.Contains(TempleTokenType.SearingTraps);

                    // 1. Plan Multi-Room Branching Wing inside safe interior (leaving >=165 tiles margin on all sides)
                    int spineLength = isDeity ? 3 : (isMiniBoss ? 4 : (goldenLab ? 6 : 5));
                    int deadEndCount = isDeity
                        ? (goldenLab || searingToken ? 1 : 0)
                        : (isMiniBoss ? 1 : (goldenLab ? 2 : rng.Next(1, 3)));

                    BuildWingGraph(node, spineLength, deadEndCount, rng);

                    // Compute tight bounding box across all rooms
                    int minX = Width, minY = Height, maxX = 0, maxY = 0;
                    foreach (TempleWingRoom r in WingRooms)
                    {
                        if (r.Bounds.Left < minX) minX = r.Bounds.Left;
                        if (r.Bounds.Top < minY) minY = r.Bounds.Top;
                        if (r.Bounds.Right > maxX) maxX = r.Bounds.Right;
                        if (r.Bounds.Bottom > maxY) maxY = r.Bounds.Bottom;
                    }
                    WingBounds = new Rectangle(minX - 2, minY - 2, (maxX - minX) + 4, (maxY - minY) + 4);

                    // 2. Fill 120-tile solid Lihzahrd monolith around the entire wing (strictly inside safe border)
                    const int sightPad = 120;
                    int fx1 = Math.Max(42, minX - sightPad);
                    int fy1 = Math.Max(42, minY - sightPad);
                    int fx2 = Math.Min(Width - 43, maxX + sightPad);
                    int fy2 = Math.Min(Height - 43, maxY + sightPad);

                    for (int x = fx1; x <= fx2; x++)
                    {
                        for (int y = fy1; y <= fy2; y++)
                        {
                            Tile t = Main.tile[x, y];
                            t.HasTile = true;
                            t.TileType = brick;
                            t.WallType = wall;
                            t.IsHalfBlock = false;
                            t.Slope = SlopeType.Solid;
                            t.IsActuated = false;
                            t.TileFrameX = (short)(18 * (1 + ((x + y) % 3)));
                            t.TileFrameY = 18;
                        }
                    }

                    // 3. Carve all rooms and connecting corridors
                    foreach (TempleWingRoom r in WingRooms)
                    {
                        CarveRectangle(r.Bounds, wall);
                        CarvedRects.Add(r.Bounds);
                    }

                    HashSet<string> carvedLinks = new();
                    foreach (TempleWingRoom r in WingRooms)
                    {
                        foreach (TempleWingRoom target in r.Links)
                        {
                            int a = WingRooms.IndexOf(r);
                            int b = WingRooms.IndexOf(target);
                            string key = a < b ? $"{a}_{b}" : $"{b}_{a}";
                            if (carvedLinks.Add(key))
                            {
                                CarveTraversableCorridor(r.Bounds.Center, target.Bounds.Center, wall);
                            }
                        }
                    }

                    // 4. Dress interiors per room (platforms, ledges, aqueduct basins, torches, wired traps)
                    float baseTrapDensity = (node?.Archetype == TempleRoomArchetype.TrapVault ? 1.2f : 0.45f) * (searingToken ? 2.0f : 1.0f);
                    int mapTier = layer?.EffectiveTier ?? 9;

                    foreach (TempleWingRoom r in WingRooms)
                    {
                        DressWingRoom(r, brick, baseTrapDensity, mapTier, rng);
                    }

                    // 5. Place Entrance Spawn (Room 0) and Final Sanctum MapAltarTile (Sanctum room)
                    TempleWingRoom entrance = WingRooms[0];
                    TempleWingRoom sanctum = WingRooms.Find(r => r.Role == "Sanctum") ?? WingRooms[WingRooms.Count - 1];
                    ChamberBounds = sanctum.Bounds;

                    Main.spawnTileX = entrance.Bounds.Center.X;
                    Main.spawnTileY = entrance.Bounds.Bottom - 3;

                    PlaceSanctumAltar(sanctum.Bounds, brick);

                    // 6. Frame perimeter rings around every carved room & corridor
                    foreach (Rectangle rect in CarvedRects)
                    {
                        int x1 = Math.Max(42, rect.Left - 3);
                        int y1 = Math.Max(42, rect.Top - 3);
                        int x2 = Math.Min(Width - 43, rect.Right + 3);
                        int y2 = Math.Min(Height - 43, rect.Bottom + 3);

                        for (int x = x1; x <= x2; x++)
                        {
                            for (int y = y1; y <= y2; y++)
                            {
                                if (!rect.Contains(x, y))
                                {
                                    WorldGen.SquareTileFrame(x, y, true);
                                }
                            }
                        }
                    }

                    for (int x = AltarX - 4; x <= AltarX + 4; x++)
                    {
                        for (int y = AltarY - 6; y <= AltarY + 1; y++)
                        {
                            WorldGen.SquareTileFrame(x, y, true);
                        }
                    }

                    AltarUnsealed = false;
                }
                catch (Exception ex)
                {
                    ModLoader.GetMod("WarpedAtlas")?.Logger.Error("TempleRoomSubworld generation failed", ex);
                }
            })
        };

        private void BuildWingGraph(TempleRoomNode node, int spineLength, int deadEndCount, UnifiedRandom rng)
        {
            const int cellW = 76;
            const int cellH = 48;
            const int startWorldX = 210;
            const int startWorldY = 290;

            bool isDeity = node?.Archetype == TempleRoomArchetype.DeitySanctum;
            bool isMiniBoss = node?.Archetype == TempleRoomArchetype.MiniBossSanctum;

            Dictionary<Point, TempleWingRoom> occupied = new();
            Point cur = new Point(0, 0);
            TempleWingRoom prev = null;

            for (int i = 0; i < spineLength; i++)
            {
                bool isFirst = i == 0;
                bool isLast = i == spineLength - 1;

                int rw = isLast && isDeity ? 84 : (isLast && isMiniBoss ? 74 : (isFirst ? 44 : rng.Next(48, 58)));
                int rh = isLast && isDeity ? 40 : (isLast && isMiniBoss ? 34 : (isFirst ? 24 : rng.Next(24, 30)));

                int wx = startWorldX + cur.X * cellW;
                int wy = startWorldY + cur.Y * cellH - (rh / 2);

                // Clamp strictly inside safe interior bounds
                wx = Math.Clamp(wx, 170, Width - 170 - rw);
                wy = Math.Clamp(wy, 170, Height - 170 - rh);

                string role = isFirst ? "Entrance" : (isLast ? "Sanctum" : ChooseMiddleRoomRole(node, i, rng));

                var room = new TempleWingRoom
                {
                    GridCoord = cur,
                    Bounds = new Rectangle(wx, wy, rw, rh),
                    Role = role,
                    IsDeadEnd = false
                };

                if (prev != null)
                {
                    prev.Links.Add(room);
                    room.Links.Add(prev);
                }

                occupied[cur] = room;
                WingRooms.Add(room);
                prev = room;

                if (isLast)
                    break;

                // Advance generally East with vertical zig-zags so the wing feels vertical & exploratory
                Point[] dirs = rng.NextBool(3)
                    ? new[] { new Point(0, -1), new Point(0, 1), new Point(1, 0) }
                    : new[] { new Point(1, 0), new Point(0, -1), new Point(0, 1) };

                bool moved = false;
                foreach (Point d in dirs)
                {
                    Point cand = new Point(cur.X + d.X, cur.Y + d.Y);
                    if (cand.X >= 0 && cand.X <= 6 && cand.Y >= -2 && cand.Y <= 2 && !occupied.ContainsKey(cand))
                    {
                        cur = cand;
                        moved = true;
                        break;
                    }
                }

                if (!moved)
                {
                    cur = new Point(Math.Min(6, cur.X + 1), cur.Y);
                }
            }

            // Sprout optional branching Dead-End side alcoves (Vaults or Exile Ambushes)
            List<TempleWingRoom> anchors = WingRooms.FindAll(r => r.Role != "Entrance" && r.Role != "Sanctum");
            if (anchors.Count == 0 && WingRooms.Count > 0)
                anchors.Add(WingRooms[0]);

            int placed = 0;
            Point[] branchDirs = { new Point(0, -1), new Point(0, 1), new Point(-1, 0), new Point(1, 0) };

            foreach (TempleWingRoom anchor in anchors)
            {
                if (placed >= deadEndCount)
                    break;

                for (int i = branchDirs.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (branchDirs[i], branchDirs[j]) = (branchDirs[j], branchDirs[i]);
                }

                foreach (Point d in branchDirs)
                {
                    Point cand = new Point(anchor.GridCoord.X + d.X, anchor.GridCoord.Y + d.Y);
                    if (cand.X < 0 || cand.X > 6 || cand.Y < -2 || cand.Y > 2 || occupied.ContainsKey(cand))
                        continue;

                    int rw = rng.Next(36, 44);
                    int rh = rng.Next(20, 25);
                    int wx = Math.Clamp(startWorldX + cand.X * cellW, 170, Width - 170 - rw);
                    int wy = Math.Clamp(startWorldY + cand.Y * cellH - (rh / 2), 170, Height - 170 - rh);

                    bool exileSide = (node?.Archetype == TempleRoomArchetype.ExileAmbush) || (placed % 2 == 1 && rng.NextBool());
                    var alcove = new TempleWingRoom
                    {
                        GridCoord = cand,
                        Bounds = new Rectangle(wx, wy, rw, rh),
                        Role = exileSide ? "ExileAlcove" : "TrapVault",
                        IsDeadEnd = true
                    };

                    anchor.Links.Add(alcove);
                    alcove.Links.Add(anchor);
                    occupied[cand] = alcove;
                    WingRooms.Add(alcove);
                    placed++;
                    break;
                }
            }
        }

        private static string ChooseMiddleRoomRole(TempleRoomNode node, int index, UnifiedRandom rng)
        {
            if (node == null) return "Hall";

            return node.Archetype switch
            {
                TempleRoomArchetype.FloodedAqueduct => index % 2 == 1 ? "Aqueduct" : "Hall",
                TempleRoomArchetype.TrapVault => index % 2 == 1 ? "TrapVault" : "Hall",
                TempleRoomArchetype.ExileAmbush => index == 2 ? "ExileAlcove" : "Hall",
                _ => rng.NextBool(4) ? "Aqueduct" : "Hall"
            };
        }

        private static void CarveRectangle(Rectangle rect, ushort wall)
        {
            for (int x = rect.Left; x < rect.Right; x++)
            {
                for (int y = rect.Top; y < rect.Bottom; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.HasTile = false;
                    t.WallType = wall;
                    t.LiquidAmount = 0;
                }
            }
        }

        private static void CarveTraversableCorridor(Point a, Point b, ushort wall)
        {
            int midX = b.X;

            // Horizontal segment (6 tiles tall)
            int hx1 = Math.Min(a.X, midX) - 2;
            int hx2 = Math.Max(a.X, midX) + 3;
            int hy1 = a.Y - 3;
            Rectangle hRect = new Rectangle(hx1, hy1, Math.Max(1, hx2 - hx1), 6);
            CarveRectangle(hRect, wall);
            CarvedRects.Add(hRect);

            // Vertical shaft (6 tiles wide) if rooms sit on different elevations
            if (Math.Abs(a.Y - b.Y) > 2)
            {
                int vy1 = Math.Min(a.Y, b.Y) - 2;
                int vy2 = Math.Max(a.Y, b.Y) + 3;
                Rectangle vRect = new Rectangle(midX - 3, vy1, 6, Math.Max(1, vy2 - vy1));
                CarveRectangle(vRect, wall);
                CarvedRects.Add(vRect);

                // Drop a continuous climb rope down the center of the shaft + platform steps every 7 tiles
                for (int y = vy1 + 1; y < vy2 - 1; y++)
                {
                    Tile rope = Main.tile[midX, y];
                    if (!rope.HasTile)
                    {
                        rope.HasTile = true;
                        rope.TileType = TileID.Rope;
                    }

                    if ((y - vy1) % 7 == 0)
                    {
                        for (int px = midX - 2; px <= midX + 2; px++)
                        {
                            if (px == midX) continue;
                            WorldGen.PlaceTile(px, y, TileID.Platforms, mute: true, forced: true, style: 12);
                        }
                    }
                }
            }
        }

        private static void DressWingRoom(TempleWingRoom room, ushort brick, float trapDensity, int mapTier, UnifiedRandom rng)
        {
            Rectangle b = room.Bounds;
            int floorY = b.Bottom;

            // Warm torch lighting spaced cleanly across room
            for (int x = b.Left + 5; x < b.Right - 4; x += 10)
            {
                WorldGen.PlaceTile(x, floorY - 4, TileID.Torches, mute: true, forced: true, style: 0);
                WorldGen.PlaceTile(x, b.Top + 4, TileID.Torches, mute: true, forced: true, style: 0);
            }

            // Tiered combat platforms
            if (b.Width >= 36)
            {
                PlaceTemplePlatforms(b.Left + 6, b.Right - 6, floorY - 7);
            }
            if (b.Height >= 26)
            {
                PlaceTemplePlatforms(b.Left + 12, b.Right - 12, floorY - 14);
            }
            if (b.Height >= 34)
            {
                PlaceTemplePlatforms(b.Center.X - 14, b.Center.X + 14, floorY - 22);
            }

            // Sunken Aqueduct water basin with platform bridge
            if (room.Role == "Aqueduct")
            {
                for (int x = b.Left + 6; x < b.Right - 6; x++)
                {
                    for (int y = floorY - 4; y < floorY; y++)
                    {
                        Tile water = Main.tile[x, y];
                        water.LiquidType = LiquidID.Water;
                        water.LiquidAmount = 255;
                    }
                }
            }

            // Decorative stepped temple ruins in standard halls (skip if a vertical shaft intersects center floor)
            if (room.Role == "Hall" && b.Width >= 46)
            {
                int pillarX = b.Center.X;
                bool shaftAtCenter = false;

                for (int px = pillarX - 4; px <= pillarX + 4; px++)
                {
                    Tile floorTile = Main.tile[px, floorY];
                    Tile aboveTile = Main.tile[px, floorY - 1];
                    if (!floorTile.HasTile || !Main.tileSolid[floorTile.TileType] || Main.tileSolidTop[floorTile.TileType]
                        || (aboveTile.HasTile && aboveTile.TileType == TileID.Rope))
                    {
                        shaftAtCenter = true;
                        break;
                    }
                }

                if (!shaftAtCenter)
                {
                    for (int px = pillarX - 2; px <= pillarX + 2; px++)
                    {
                        Tile ledge = Main.tile[px, floorY - 1];
                        ledge.HasTile = true;
                        ledge.TileType = brick;
                        ledge.IsHalfBlock = false;
                        ledge.Slope = SlopeType.Solid;
                    }
                }
            }

            // Wired Lihzahrd traps in non-entrance, non-sanctum rooms
            if (room.Role != "Entrance" && room.Role != "Sanctum")
            {
                bool isVault = room.Role == "TrapVault";
                Rectangle trapArea = new Rectangle(b.Left + 4, b.Top, Math.Max(12, b.Width - 8), b.Height);
                EndgameTrapAndEncounterInjector.InjectTrapsInRoom(trapArea, trapDensity, mapTier, rng, isVault);
            }
        }

        private static void PlaceSanctumAltar(Rectangle sanctum, ushort brick)
        {
            AltarX = sanctum.Right - 8;
            AltarY = sanctum.Bottom;

            for (int px = AltarX - 3; px <= AltarX + 3; px++)
            {
                Tile baseTile = Main.tile[px, AltarY];
                baseTile.HasTile = true;
                baseTile.TileType = brick;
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
        }

        private static void PlaceTemplePlatforms(int leftX, int rightX, int y)
        {
            for (int x = leftX; x <= rightX; x++)
            {
                WorldGen.PlaceTile(x, y, TileID.Platforms, mute: true, forced: true, style: 12);
            }
        }

        public static bool IsInsideWingPlayspace(Vector2 worldPos)
        {
            int tx = (int)(worldPos.X / 16f);
            int ty = (int)(worldPos.Y / 16f);

            if (!WingBounds.Contains(tx, ty))
                return false;

            Tile t = Main.tile[tx, ty];
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
                return false;

            foreach (Rectangle r in CarvedRects)
            {
                if (r.Contains(tx, ty))
                    return true;
            }

            return false;
        }

        public static Vector2 FindNearestSafeWingFloor(Vector2 worldPos)
        {
            if (WingRooms.Count == 0)
                return new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f);

            Rectangle best = WingRooms[0].Bounds;
            float bestDistSq = float.MaxValue;

            foreach (TempleWingRoom r in WingRooms)
            {
                Vector2 c = new Vector2(r.Bounds.Center.X * 16f, r.Bounds.Center.Y * 16f);
                float dSq = Vector2.DistanceSquared(worldPos, c);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = r.Bounds;
                }
            }

            return new Vector2(best.Center.X * 16f, (best.Bottom - 2) * 16f);
        }

        public static void SetAltarSealed(bool sealedState)
        {
            if (!SubworldSystem.IsActive<TempleRoomSubworld>())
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
            try
            {
                BaseDungeonSubworld.ActiveProfile = null;
                WorldGen.spawnHardBoss = 0;
                TempleDirectorSystem.StartActiveChamber();
            }
            catch (Exception ex)
            {
                ModLoader.GetMod("WarpedAtlas")?.Logger.Error("TempleRoomSubworld OnEnter failed", ex);
            }
        }

        public override void OnExit()
        {
            TempleDirectorSystem.ResetChamberCombat();
            WingRooms.Clear();
            CarvedRects.Clear();
            EndgameRunManager.ClearRun();
        }

        public override void Update()
        {
            Main.dayTime = true;
            Main.time = 27000.0;
            Main.bloodMoon = false;
            Main.eclipse = false;
            Main.invasionType = 0;
            WorldGen.spawnHardBoss = 0;
        }
    }

    #endregion

    #region Temple Director System (Wing Spawning, Boss Awakening, Rewards & HUD)

    public enum TempleChamberPhase
    {
        Idle,
        Intro,
        Fighting,
        Cleared,
        Defeat
    }

    public class TempleDirectorSystem : ModSystem
    {
        public static TempleLayerGraph ActiveLayer { get; private set; }
        public static TempleRoomNode PendingNode { get; private set; }
        public static TempleChamberPhase Phase { get; private set; } = TempleChamberPhase.Idle;

        private static readonly List<int> _trackedGuardians = new();
        private static readonly List<int> _trackedKeyTargets = new(); // Bosses & Exiles that must fall
        private static int _totalGuardiansSpawned;
        private static int _requiredGuardianKills;
        private static bool _sanctumBossPending;
        private static bool _sanctumBossSpawned;

        private static int _introTimer;
        private static string _bannerTitle = "";
        private static string _bannerSubtitle = "";

        public static TempleLayerGraph EnsureLayerForPlayer(Player player)
        {
            if (ActiveLayer != null)
                return ActiveLayer;

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (!prog.TempleStoryCleared)
            {
                ActiveLayer = TempleLayerGraph.BuildStoryLayer();
            }
            else
            {
                var tPlayer = player.GetModPlayer<TempleProgressPlayer>();
                tPlayer.GrantStarterTokensIfEmpty();
                ActiveLayer = TempleLayerGraph.BuildInfiniteLayer(Math.Max(2, prog.TempleHighestLayer), tPlayer.SlottedTokens);
            }

            return ActiveLayer;
        }

        public static void GenerateNextInfiniteLayer(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            var tPlayer = player.GetModPlayer<TempleProgressPlayer>();

            List<TempleTokenType> consumed = new();
            foreach (TempleTokenType token in tPlayer.SlottedTokens)
            {
                if (tPlayer.TokenCounts[(int)token] > 0)
                {
                    tPlayer.TokenCounts[(int)token]--;
                    consumed.Add(token);
                }
            }
            tPlayer.SlottedTokens.Clear();

            int nextLayer = Math.Max(2, prog.TempleHighestLayer);
            ActiveLayer = TempleLayerGraph.BuildInfiniteLayer(nextLayer, consumed);
            SoundEngine.PlaySound(SoundID.Item4);
            Main.NewText($"[c/ffd700:Forged Infinite Temple Layer {ActiveLayer.LayerNumber} (Tier {ActiveLayer.EffectiveTier}) with {consumed.Count} Temple Tokens!]", 255, 225, 90);
        }

        public static void EnterTempleRoom(TempleRoomNode node)
        {
            if (node == null || ActiveLayer == null)
                return;

            PendingNode = node;
            int tier = ActiveLayer.EffectiveTier + (node.Floor / 2);

            var ctx = new MapRunContext
            {
                Activity = EndgameActivityType.LihzahrdTemple,
                Profile = new LihzahrdProfile(),
                MapTier = tier,
                DepthOrLayer = ActiveLayer.LayerNumber,
                PackSizeMultiplier = ActiveLayer.ActiveTokens.Contains(TempleTokenType.GoldenLabyrinth) ? 1.65f : 1.0f,
                LootQuantityMultiplier = 1.0f + (ActiveLayer.LayerNumber * 0.15f) + (node.Floor * 0.08f),
                LootRarityMultiplier = 1.0f + (ActiveLayer.LayerNumber * 0.18f) + (node.Floor * 0.10f)
            };

            if (ActiveLayer.ActiveTokens.Contains(TempleTokenType.Bloodline))
            {
                ctx.AddModifier(MapModifierId.AllMagicMinimum);
                ctx.AddModifier(MapModifierId.BloodlineRarePacks);
            }
            if (ActiveLayer.ActiveTokens.Contains(TempleTokenType.SearingTraps))
            {
                ctx.AddModifier(MapModifierId.SearingTraps);
            }

            EndgameRunManager.BeginRun(ctx);
            SubworldSystem.Enter<TempleRoomSubworld>();
        }

        public static void StartActiveChamber()
        {
            _trackedGuardians.Clear();
            _trackedKeyTargets.Clear();
            _totalGuardiansSpawned = 0;
            _requiredGuardianKills = 0;
            _sanctumBossPending = PendingNode != null && (PendingNode.Archetype == TempleRoomArchetype.DeitySanctum || PendingNode.Archetype == TempleRoomArchetype.MiniBossSanctum);
            _sanctumBossSpawned = false;

            Phase = TempleChamberPhase.Intro;
            _introTimer = 90;

            TempleRoomSubworld.SetAltarSealed(true);

            string floorTag = PendingNode != null ? $"FLOOR {PendingNode.Floor + 1}" : "TEMPLE";
            string roomName = PendingNode?.RoomTitle ?? "Lihzahrd Wing";
            int roomCount = TempleRoomSubworld.WingRooms.Count;
            _bannerTitle = $"LAYER {ActiveLayer?.LayerNumber ?? 1} · {floorTag}: {roomName.ToUpperInvariant()}";
            _bannerSubtitle = _sanctumBossPending
                ? $"Explore the {roomCount}-room wing and enter the Grand Sanctum to awaken the Guardian!"
                : $"Explore the {roomCount}-room wing — purge guardians & loot side vaults to unseal the Altar!";

            SoundEngine.PlaySound(SoundID.Roar);
        }

        public static void ResetChamberCombat()
        {
            Phase = TempleChamberPhase.Idle;
            _trackedGuardians.Clear();
            _trackedKeyTargets.Clear();
            _sanctumBossPending = false;
            _sanctumBossSpawned = false;
            _introTimer = 0;
        }

        private static void SpawnWingEncounters()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || PendingNode == null)
                return;

            var source = new EntitySource_Misc("WarpedAtlasLihzahrdWing");
            UnifiedRandom rng = new UnifiedRandom(Environment.TickCount);
            int tier = EndgameRunManager.CurrentEffectiveTier;
            float packMult = EndgameRunManager.ActiveRun?.PackSizeMultiplier ?? 1f;
            float lootQty = EndgameRunManager.ActiveRun?.LootQuantityMultiplier ?? 1f;

            foreach (TempleWingRoom room in TempleRoomSubworld.WingRooms)
            {
                if (room.Role == "Entrance")
                    continue;

                // Bosses spawn when the player steps into the Sanctum so they never despawn or attack through walls
                if (room.Role == "Sanctum" && _sanctumBossPending)
                {
                    SpawnLihzahrdPack(source, room.Bounds, 3, rng);
                    continue;
                }

                if (room.Role == "TrapVault")
                {
                    EndgameTrapAndEncounterInjector.SpawnVaultCurrencyCache(room.Bounds, tier, lootQty, rng);
                    SpawnLihzahrdPack(source, room.Bounds, Math.Clamp((int)Math.Round(5 * packMult), 4, 10), rng);
                }
                else if (room.Role == "ExileAlcove")
                {
                    Vector2 pos = new Vector2(room.Bounds.Center.X * 16f, (room.Bounds.Bottom - 3) * 16f);
                    int exileIdx = EndgameExileFactory.SpawnExileAt(source, pos, tier + 1, rng);
                    if (exileIdx >= 0)
                    {
                        _trackedGuardians.Add(exileIdx);
                        _trackedKeyTargets.Add(exileIdx);
                    }
                    SpawnLihzahrdPack(source, room.Bounds, Math.Clamp((int)Math.Round(4 * packMult), 3, 8), rng);
                }
                else if (room.Role == "Sanctum")
                {
                    if (PendingNode.Archetype == TempleRoomArchetype.ExileAmbush)
                    {
                        int exiles = ActiveLayer != null && ActiveLayer.LayerNumber >= 3 ? 2 : 1;
                        for (int e = 0; e < exiles; e++)
                        {
                            Vector2 pos = new Vector2((room.Bounds.Center.X + e * 6) * 16f, (room.Bounds.Bottom - 3) * 16f);
                            int exileIdx = EndgameExileFactory.SpawnExileAt(source, pos, tier + 1, rng);
                            if (exileIdx >= 0)
                            {
                                _trackedGuardians.Add(exileIdx);
                                _trackedKeyTargets.Add(exileIdx);
                            }
                        }
                    }

                    SpawnLihzahrdPack(source, room.Bounds, Math.Clamp((int)Math.Round(7 * packMult), 5, 13), rng);
                }
                else
                {
                    int count = Math.Clamp((int)Math.Round((5 + PendingNode.Floor / 2) * packMult), 4, 12);
                    SpawnLihzahrdPack(source, room.Bounds, count, rng);
                }
            }

            _totalGuardiansSpawned = _trackedGuardians.Count;
            _requiredGuardianKills = Math.Max(1, (int)Math.Ceiling(_totalGuardiansSpawned * 0.80f));
        }

        private static void AwakenSanctumBoss()
        {
            if (_sanctumBossSpawned || Main.netMode == NetmodeID.MultiplayerClient || PendingNode == null)
                return;

            _sanctumBossSpawned = true;
            Rectangle sanctum = TempleRoomSubworld.ChamberBounds;
            var source = new EntitySource_Misc("WarpedAtlasTempleSanctumBoss");
            int tier = EndgameRunManager.CurrentEffectiveTier;

            Vector2 bossFloorPos = new Vector2(sanctum.Center.X * 16f, (sanctum.Bottom - 4) * 16f);
            Vector2 bossAirPos = new Vector2(sanctum.Center.X * 16f, (sanctum.Top + 10) * 16f);

            if (PendingNode.Archetype == TempleRoomArchetype.DeitySanctum)
            {
                int idx = NPC.NewNPC(source, (int)bossAirPos.X, (int)bossAirPos.Y, ModContent.NPCType<SolarDeityBossNPC>());
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    ScaleTempleNPC(Main.npc[idx], tier, hpMult: 1.15f);
                    if (Main.npc[idx].ModNPC is SolarDeityBossNPC deity)
                    {
                        deity.IsAwakened = ActiveLayer != null && ActiveLayer.ActiveTokens.Contains(TempleTokenType.AwakenedSun);
                    }
                    _trackedKeyTargets.Add(idx);
                }
                SoundEngine.PlaySound(SoundID.Roar, bossAirPos);
                Main.NewText("[c/ffd700:TONATIUH'S AVATAR AWAKENS IN THE HEART OF THE SUN!]", 255, 215, 80);
            }
            else if (PendingNode.Archetype == TempleRoomArchetype.MiniBossSanctum)
            {
                int bossType = PendingNode.MiniBossKey == "SunPriest"
                    ? ModContent.NPCType<ObsidianSunPriestNPC>()
                    : ModContent.NPCType<GildedJaguarSentinelNPC>();

                Vector2 pos = PendingNode.MiniBossKey == "SunPriest" ? bossAirPos : bossFloorPos;
                int idx = NPC.NewNPC(source, (int)pos.X, (int)pos.Y, bossType);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    ScaleTempleNPC(Main.npc[idx], tier, hpMult: 1.0f);
                    _trackedKeyTargets.Add(idx);
                }
                SoundEngine.PlaySound(SoundID.Roar, pos);
                Main.NewText($"[c/ffaa44:{PendingNode.RoomTitle} Guardian awakens!]", 255, 190, 90);
            }
        }

        private static void SpawnLihzahrdPack(IEntitySource source, Rectangle room, int count, UnifiedRandom rng)
        {
            short[] pool = { NPCID.Lihzahrd, NPCID.LihzahrdCrawler, NPCID.FlyingSnake };
            for (int i = 0; i < count; i++)
            {
                short type = pool[rng.Next(pool.Length)];
                int x = rng.Next(room.Left + 4, Math.Max(room.Left + 5, room.Right - 4));
                int y = type == NPCID.FlyingSnake
                    ? rng.Next(room.Top + 4, Math.Max(room.Top + 5, room.Bottom - 5))
                    : room.Bottom - 3;

                int idx = NPC.NewNPC(source, x * 16, y * 16, type);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    NPC npc = Main.npc[idx];
                    ScaleTempleNPC(npc, EndgameRunManager.CurrentEffectiveTier, hpMult: 0.72f);
                    npc.timeLeft = NPC.activeTime * 10;
                    npc.netUpdate = true;
                    _trackedGuardians.Add(idx);
                }
            }
        }

        private static void ScaleTempleNPC(NPC npc, int tier, float hpMult)
        {
            float hpScale = EndgameScalingMath.GetHealthMultiplier(tier) * hpMult;
            float dmgScale = EndgameScalingMath.GetDamageMultiplier(tier);

            npc.lifeMax = Math.Clamp((int)(npc.lifeMax * hpScale), 450, 7500000);
            npc.life = npc.lifeMax;
            npc.damage = Math.Clamp((int)(npc.damage * dmgScale), 35, 920);
            npc.defense += EndgameScalingMath.GetDefenseBonus(tier);
            npc.netUpdate = true;
        }

        private static void CompleteChamberClear()
        {
            Phase = TempleChamberPhase.Cleared;
            TempleRoomSubworld.SetAltarSealed(false);

            Player player = Main.LocalPlayer;
            if (player != null && player.active && ActiveLayer != null && PendingNode != null)
            {
                var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                var tPlayer = player.GetModPlayer<TempleProgressPlayer>();

                ActiveLayer.MarkClearedAndUnlockNext(PendingNode.Floor, PendingNode.Col);

                Vector2 rewardPos = new Vector2(TempleRoomSubworld.AltarX * 16f - 64f, (TempleRoomSubworld.AltarY - 5) * 16f);
                var src = new EntitySource_Misc("TempleRoomClearReward");
                int dropILvl = EndgameRunManager.CurrentItemLevel + 4;

                int orbCount = PendingNode.Archetype == TempleRoomArchetype.DeitySanctum ? 6 : (PendingNode.Archetype == TempleRoomArchetype.MiniBossSanctum ? 4 : 2);
                for (int i = 0; i < orbCount; i++)
                {
                    string orbName = EndgameTrapAndEncounterInjector.RollEndgameOrb(EndgameRunManager.CurrentEffectiveTier, MonsterRarity.Rare, Main.rand);
                    if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                    {
                        Item.NewItem(src, rewardPos + new Vector2(Main.rand.Next(-42, 43), 0f), orb.Type);
                    }
                }

                if (PendingNode.Archetype == TempleRoomArchetype.DeitySanctum)
                {
                    bool firstStoryKill = !prog.TempleStoryCleared;
                    prog.TempleStoryCleared = true;
                    prog.TempleHighestLayer = Math.Max(prog.TempleHighestLayer + 1, ActiveLayer.LayerNumber + 1);
                    prog.TempleSanctumKeystones++;

                    for (int k = 0; k < 3; k++)
                    {
                        TempleTokenType rolled = (TempleTokenType)Main.rand.Next(6);
                        tPlayer.GrantToken(rolled, 1);
                    }

                    int[] templeSet = BossLootTableRegistry.GetSetPool(EndgameActivityType.LihzahrdTemple);
                    BossLootTableRegistry.DropStampedItem(src, rewardPos, templeSet[Main.rand.Next(templeSet.Length)], dropILvl + 4);

                    if (firstStoryKill || ActiveLayer.ActiveTokens.Contains(TempleTokenType.AwakenedSun) || Main.rand.NextBool(2))
                    {
                        BossLootTableRegistry.DropStampedItem(src, rewardPos, ModContent.ItemType<ObsidianHeartOfTonatiuh>(), dropILvl + 6);
                    }

                    _bannerTitle = firstStoryKill
                        ? "TONATIUH VANQUISHED — INFINITE TEMPLE & TOKENS UNLOCKED!"
                        : $"LAYER {ActiveLayer.LayerNumber} CONQUERED! (+1 SANCTUM KEYSTONE)";
                    _bannerSubtitle = "Collect your spoils and use the unsealed Sanctum Map Altar to architect Layer " + prog.TempleHighestLayer + "!";
                    Main.NewText($"[c/ffd700:Earned +3 Temple Tokens & +1 Sanctum Keystone (Max Token Slots: {tPlayer.MaxTokenSlots})!]", 255, 225, 95);
                }
                else if (PendingNode.Archetype == TempleRoomArchetype.MiniBossSanctum)
                {
                    TempleTokenType rolled = (TempleTokenType)Main.rand.Next(6);
                    tPlayer.GrantToken(rolled, 1);
                    int[] templeSet = BossLootTableRegistry.GetSetPool(EndgameActivityType.LihzahrdTemple);
                    BossLootTableRegistry.DropStampedItem(src, rewardPos, templeSet[Main.rand.Next(templeSet.Length)], dropILvl + 2);

                    _bannerTitle = $"{PendingNode.RoomTitle.ToUpperInvariant()} CLEARED!";
                    _bannerSubtitle = $"Earned [{TempleTokenMetadata.Get(rolled).Name}]! Use the unsealed Sanctum Map Altar to climb higher.";
                }
                else
                {
                    if (PendingNode.Archetype is TempleRoomArchetype.TrapVault or TempleRoomArchetype.RelicShrine)
                    {
                        int[] templeSet = BossLootTableRegistry.GetSetPool(EndgameActivityType.LihzahrdTemple);
                        BossLootTableRegistry.DropStampedItem(src, rewardPos, templeSet[Main.rand.Next(templeSet.Length)], dropILvl);

                        if (Main.rand.NextBool(2))
                        {
                            TempleTokenType rolled = (TempleTokenType)Main.rand.Next(6);
                            tPlayer.GrantToken(rolled, 1);
                            Main.NewText($"[c/88ffaa:Vault Cache contained a {TempleTokenMetadata.Get(rolled).Name}!]", 160, 255, 180);
                        }
                    }

                    _bannerTitle = "TEMPLE WING PURGED — UPWARD FORKS UNLOCKED!";
                    _bannerSubtitle = "Collect your spoils and interact with the unsealed Sanctum Map Altar.";
                }
            }

            SoundEngine.PlaySound(SoundID.Item4);
        }

        public override void PostUpdateWorld()
        {
            if (!SubworldSystem.IsActive<TempleRoomSubworld>())
                return;

            Player player = Main.LocalPlayer;
            if (player != null && player.active && player.dead && Phase == TempleChamberPhase.Fighting)
            {
                Phase = TempleChamberPhase.Defeat;
                TempleRoomSubworld.SetAltarSealed(false);
                _bannerTitle = "FALLEN IN THE TEMPLE";
                _bannerSubtitle = "Respawn and use the unsealed Sanctum Map Altar to regroup.";
                return;
            }

            if (TempleRoomSubworld.AltarUnsealed && !Main.dedServ && Main.rand.NextBool(4))
            {
                Vector2 altarTop = new Vector2(TempleRoomSubworld.AltarX * 16f + Main.rand.NextFloat(-18f, 18f), (TempleRoomSubworld.AltarY - 4) * 16f);
                Dust d = Dust.NewDustPerfect(altarTop, DustID.GoldFlame, new Vector2(0f, -2.4f), 90, default, 1.25f);
                d.noGravity = true;
            }

            if (Phase == TempleChamberPhase.Intro)
            {
                _introTimer--;
                if (_introTimer <= 0)
                {
                    Phase = TempleChamberPhase.Fighting;
                    SpawnWingEncounters();
                }
            }
            else if (Phase == TempleChamberPhase.Fighting)
            {
                // Keep distant room guardians from offscreen despawning while exploring side branches
                if (Main.GameUpdateCount % 60 == 0)
                {
                    foreach (int idx in _trackedGuardians)
                    {
                        if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active)
                            Main.npc[idx].timeLeft = Math.Max(Main.npc[idx].timeLeft, NPC.activeTime * 4);
                    }
                }

                // Trigger Sanctum Boss when the player enters the Final Sanctum room
                if (_sanctumBossPending && !_sanctumBossSpawned && player != null && player.active)
                {
                    int ptx = (int)(player.Center.X / 16f);
                    int pty = (int)(player.Center.Y / 16f);
                    Rectangle triggerRect = TempleRoomSubworld.ChamberBounds;
                    triggerRect.Inflate(3, 3);
                    if (triggerRect.Contains(ptx, pty))
                    {
                        AwakenSanctumBoss();
                    }
                }

                int keyAlive = CountAlive(_trackedKeyTargets);
                int guardiansAlive = CountAlive(_trackedGuardians);
                int guardiansSlain = Math.Max(0, _totalGuardiansSpawned - guardiansAlive);

                if (_sanctumBossPending)
                {
                    if (_sanctumBossSpawned && keyAlive <= 0)
                    {
                        CompleteChamberClear();
                    }
                }
                else
                {
                    if (keyAlive <= 0 && guardiansSlain >= _requiredGuardianKills)
                    {
                        CompleteChamberClear();
                    }
                }
            }
        }

        private static int CountAlive(List<int> indices)
        {
            int alive = 0;
            for (int i = indices.Count - 1; i >= 0; i--)
            {
                int idx = indices[i];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && !Main.npc[idx].friendly)
                {
                    alive++;
                }
            }
            return alive;
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (!SubworldSystem.IsActive<TempleRoomSubworld>() || Phase == TempleChamberPhase.Idle)
                return;

            int mouseTextIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: Lihzahrd Temple Chamber HUD",
                    delegate
                    {
                        DrawChamberHud(Main.spriteBatch);
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        private static void DrawChamberHud(SpriteBatch sb)
        {
            float cx = Main.screenWidth * 0.5f;
            Rectangle barRect = new Rectangle((int)(cx - 285f), 16, 570, 62);
            Utils.DrawInvBG(sb, barRect, new Color(26, 20, 14, 232));

            Color titleColor = Phase switch
            {
                TempleChamberPhase.Cleared => new Color(115, 245, 135),
                TempleChamberPhase.Defeat => new Color(235, 85, 85),
                _ => new Color(255, 205, 80)
            };

            Utils.DrawBorderStringFourWay(sb, FontAssets.MouseText.Value, _bannerTitle, cx, 26f, titleColor, Color.Black, FontAssets.MouseText.Value.MeasureString(_bannerTitle) * 0.5f, 0.90f);

            string sub = _bannerSubtitle;
            if (Phase == TempleChamberPhase.Fighting)
            {
                if (_sanctumBossPending)
                {
                    sub = _sanctumBossSpawned
                        ? $"Vanquish the Sanctum Guardian!   |   Tier {EndgameRunManager.CurrentEffectiveTier}"
                        : $"Advance East into the Grand Sanctum to awaken the Boss   |   Rooms: {TempleRoomSubworld.WingRooms.Count}";
                }
                else
                {
                    int guardiansSlain = Math.Max(0, _totalGuardiansSpawned - CountAlive(_trackedGuardians));
                    int exilesLeft = CountAlive(_trackedKeyTargets);
                    string exileTag = exilesLeft > 0 ? $"  |  Exiles Left: {exilesLeft}" : "";
                    sub = $"Wing Purge: {guardiansSlain} / {_requiredGuardianKills}{exileTag}   |   Tier {EndgameRunManager.CurrentEffectiveTier} ({TempleRoomSubworld.WingRooms.Count} Rooms)";
                }
            }

            Utils.DrawBorderStringFourWay(sb, FontAssets.MouseText.Value, sub, cx, 54f, Color.White, Color.Black, FontAssets.MouseText.Value.MeasureString(sub) * 0.5f, 0.76f);
        }
    }

    #endregion
}