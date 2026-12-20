using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Items;
using WarpedAtlas.Content.Items.Accessories;
using WarpedAtlas.Content.Items.Sets;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.Loot
{
    public static class AtlasSmartLootService
    {
        public static HashSet<int> DroppedLootTracker { get; } = new HashSet<int>();

        public static ClassArchetype ParseClass(string className)
        {
            return className switch
            {
                "Ranger" => ClassArchetype.Ranger,
                "Sorcerer" => ClassArchetype.Sorcerer,
                "Summoner" => ClassArchetype.Summoner,
                "Druid" => ClassArchetype.Druid,
                "Amazon" => ClassArchetype.Amazon,
                "Spellblade" => ClassArchetype.Spellblade,
                "Barbarian" => ClassArchetype.Barbarian,
                _ => ClassArchetype.Warrior
            };
        }

        public static ClassArchetype ResolvePlayerClass(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (!string.IsNullOrWhiteSpace(prog.ChosenClass))
            {
                return ParseClass(prog.ChosenClass);
            }

            DamageClass heldType = player.HeldItem?.DamageType;
            if (heldType == ModContent.GetInstance<DruidPrimalDamageClass>()) return ClassArchetype.Druid;
            if (heldType == ModContent.GetInstance<AmazonSpearDamageClass>()) return ClassArchetype.Amazon;
            if (heldType == ModContent.GetInstance<SpellbladeDamageClass>()) return ClassArchetype.Spellblade;
            if (heldType == ModContent.GetInstance<BarbarianDamageClass>()) return ClassArchetype.Barbarian;
            if (heldType == DamageClass.Ranged) return ClassArchetype.Ranger;
            if (heldType == DamageClass.Magic) return ClassArchetype.Sorcerer;
            if (heldType == DamageClass.Summon) return ClassArchetype.Summoner;
            return ClassArchetype.Warrior;
        }

        public static ClassArchetype? GetActiveCompanionClass(Player player)
        {
            return player.GetModPlayer<AtlasCompanionPlayer>().ActiveClass;
        }

        public static ClassArchetype RollTargetClass(Player player, UnifiedRandom rng = null)
        {
            rng ??= Main.rand;
            ClassArchetype playerClass = ResolvePlayerClass(player);
            ClassArchetype? companionClass = GetActiveCompanionClass(player);

            float roll = rng.NextFloat();
            if (companionClass.HasValue)
            {
                if (roll < 0.50f) return playerClass;
                if (roll < 0.80f) return companionClass.Value;
                return (ClassArchetype)rng.Next(8);
            }

            if (roll < 0.75f) return playerClass;
            return (ClassArchetype)rng.Next(8);
        }

        /// <summary>
        /// Spawns Smart-Loot equipment and crafting currency when enemies are killed inside a dungeon map.
        /// </summary>
        public static void SpawnMobLootDrop(IEntitySource source, Vector2 position, Player killer, MapProfile activeProfile, bool isBossOrElite = false)
        {
            if (activeProfile == null)
                return;

            ClassArchetype targetClass = RollTargetClass(killer, Main.rand);
            int slotRoll = Main.rand.Next(3); // 0 = Weapon, 1 = Armor, 2 = Accessory

            int itemId = slotRoll switch
            {
                0 => GetProfileWeapon(activeProfile, targetClass, Main.rand),
                1 => GetProfileArmor(activeProfile, targetClass, Main.rand),
                _ => GetProfileAccessory(activeProfile, Main.rand, targetClass)
            };

            if (itemId != 0)
            {
                int idx = Item.NewItem(source, position, itemId);
                Item dropped = Main.item[idx];
                RollAffixes(dropped, Main.rand, forceRare: isBossOrElite);

                if (Main.netMode == NetmodeID.Server)
                {
                    NetMessage.SendData(MessageID.SyncItem, -1, -1, null, idx, 1f);
                }
            }

            // Secondary crafting orb drop on elites/bosses or lucky regular kills
            if (isBossOrElite || Main.rand.NextFloat() < 0.18f)
            {
                string orbName = RollCurrencyOrbName(activeProfile.GetType().Name, isBossOrElite, Main.rand);
                if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orbItem))
                {
                    int orbIdx = Item.NewItem(source, position, orbItem.Type);
                    if (Main.netMode == NetmodeID.Server)
                    {
                        NetMessage.SendData(MessageID.SyncItem, -1, -1, null, orbIdx, 1f);
                    }
                }
            }
        }

        /// <summary>
        /// Stocks Vault chests as a map-sustain & currency cache plus 1 guaranteed Rare Smart-Loot item.
        /// </summary>
        public static void PopulateVaultChest(Chest chest, MapProfile activeProfile, Player player, UnifiedRandom rng)
        {
            if (chest == null || activeProfile == null)
                return;

            int slotIndex = 0;

            if (ModContent.TryFind("WarpedAtlas", "WaystoneBase", out ModItem waystone))
            {
                Item ws = new Item();
                ws.SetDefaults(waystone.Type);
                chest.item[slotIndex++] = ws;
            }

            int orbBundles = rng.Next(2, 4);
            for (int i = 0; i < orbBundles && slotIndex < chest.item.Length - 1; i++)
            {
                string orbName = RollCurrencyOrbName(activeProfile.GetType().Name, highTierBias: true, rng);
                if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orbItem))
                {
                    Item orb = new Item();
                    orb.SetDefaults(orbItem.Type);
                    orb.stack = rng.Next(1, 3);
                    chest.item[slotIndex++] = orb;
                }
            }

            ClassArchetype targetClass = RollTargetClass(player, rng);
            int itemId = rng.Next(3) switch
            {
                0 => GetProfileWeapon(activeProfile, targetClass, rng),
                1 => GetProfileArmor(activeProfile, targetClass, rng),
                _ => GetProfileAccessory(activeProfile, rng, targetClass)
            };

            if (itemId != 0 && slotIndex < chest.item.Length)
            {
                Item smartGear = new Item();
                smartGear.SetDefaults(itemId);
                RollAffixes(smartGear, rng, forceRare: true);
                chest.item[slotIndex++] = smartGear;
            }
        }

        public static void RollAffixes(Item item, UnifiedRandom rng = null, bool forceRare = false)
        {
            rng ??= Main.rand;
            if (!AtlasGlobalItem.IsValidForAffixes(item))
                return;

            var globalItem = item.GetGlobalItem<AtlasGlobalItem>();

            if (forceRare || rng.NextBool())
            {
                globalItem.CurrentTier = ItemTier.Rare;
                var prePool = AtlasGlobalItem.GetPool(item, "Prefix");
                var sufPool = AtlasGlobalItem.GetPool(item, "Suffix");

                int preCount = rng.Next(1, 4);
                int sufCount = rng.Next(1, 4);

                for (int i = 0; i < preCount; i++)
                {
                    var available = prePool.Where(p => !globalItem.Prefixes.Any(existing => existing.Name == p.Name)).ToList();
                    if (available.Count > 0)
                    {
                        globalItem.Prefixes.Add(available[rng.Next(available.Count)].CloneAndRoll());
                    }
                }

                for (int i = 0; i < sufCount; i++)
                {
                    var available = sufPool.Where(s => !globalItem.Suffixes.Any(existing => existing.Name == s.Name)).ToList();
                    if (available.Count > 0)
                    {
                        globalItem.Suffixes.Add(available[rng.Next(available.Count)].CloneAndRoll());
                    }
                }
            }
            else
            {
                globalItem.CurrentTier = ItemTier.Magic;
                if (rng.NextBool())
                {
                    var pool = AtlasGlobalItem.GetPool(item, "Prefix");
                    if (pool.Count > 0)
                        globalItem.Prefixes.Add(pool[rng.Next(pool.Count)].CloneAndRoll());
                }
                else
                {
                    var pool = AtlasGlobalItem.GetPool(item, "Suffix");
                    if (pool.Count > 0)
                        globalItem.Suffixes.Add(pool[rng.Next(pool.Count)].CloneAndRoll());
                }
            }
        }

        private static string RollCurrencyOrbName(string profileName, bool highTierBias, UnifiedRandom rng)
        {
            bool isHighTierMap = profileName is "CryoFrostProfile" or "HellforgeProfile" or "GraniteProfile" or "FungalProfile";
            float roll = rng.NextFloat();

            if (isHighTierMap && highTierBias)
            {
                if (roll < 0.15f) return "DivineOrb";
                if (roll < 0.35f) return "ExaltedOrb";
                if (roll < 0.70f) return "ChaosOrb";
                return "RegalOrb";
            }

            if (roll < 0.25f) return "ChaosOrb";
            if (roll < 0.50f) return "RegalOrb";
            if (roll < 0.75f) return "OrbOfAlchemy";
            return "OrbOfAlteration";
        }

        public static int GetProfileWeapon(MapProfile activeProfile, ClassArchetype targetClass, UnifiedRandom rng = null)
        {
            if (activeProfile == null) return 0;
            rng ??= Main.rand;
            string profileName = activeProfile.GetType().Name;

            int[] pool = profileName switch
            {
                "DungeonProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.FieryGreatsword, ItemID.Flamarang, ItemID.DarkLance, ItemID.Cascade },
                    ClassArchetype.Ranger => new int[] { ItemID.Boomstick, ItemID.Minishark, ItemID.HellwingBow, ItemID.MoltenFury },
                    ClassArchetype.Sorcerer => new int[] { ItemID.WaterBolt, ItemID.DemonScythe, ItemID.Flamelash, ItemID.FlowerofFire },
                    ClassArchetype.Summoner => new int[] { ItemID.SlimeStaff, ItemID.ImpStaff, ItemID.BlandWhip, ItemID.BabyBirdStaff },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<IronWolfClaw>(), ModContent.ItemType<TimberWolfTotem>(), ItemID.ImpStaff },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<IronJavelinSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<RunicShortsword>(), ModContent.ItemType<SealOfSanctuary>() },
                    ClassArchetype.Barbarian => new int[] { ModContent.ItemType<IronWarAxe>(), ModContent.ItemType<IronGreatmaul>() },
                    _ => new int[] { ItemID.GoldBroadsword }
                },
                "LihzahrdProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.BouncingShield, ItemID.Yelets, ItemID.DeathSickle },
                    ClassArchetype.Ranger => new int[] { ItemID.OnyxBlaster, ItemID.Uzi, ItemID.ChlorophyteShotbow },
                    ClassArchetype.Sorcerer => new int[] { ItemID.PoisonStaff, ItemID.CrystalSerpent, ItemID.MeteorStaff },
                    ClassArchetype.Summoner => new int[] { ItemID.CoolWhip, ItemID.OpticStaff, ItemID.QueenSpiderStaff },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<IronWolfClaw>(), ModContent.ItemType<TimberWolfTotem>(), ItemID.SpiderStaff },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<IronJavelinSpear>(), ModContent.ItemType<QuetzalHarpoonSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<RunicShortsword>(), ModContent.ItemType<CobaltRunicEstoc>(), ModContent.ItemType<SealOfSanctuary>() },
                    ClassArchetype.Barbarian => new int[] { ModContent.ItemType<IronWarAxe>(), ModContent.ItemType<IronGreatmaul>(), ModContent.ItemType<global::WarpedAtlas.Content.Items.Weapons.SeismicCry>() },
                    _ => new int[] { ItemID.BouncingShield }
                },
                "SandstoneProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.Excalibur, ItemID.BouncingShield, ItemID.ChlorophyteClaymore },
                    ClassArchetype.Ranger => new int[] { ItemID.Megashark, ItemID.ClockworkAssaultRifle, ItemID.DaedalusStormbow },
                    ClassArchetype.Sorcerer => new int[] { ItemID.CrystalSerpent, ItemID.RainbowRod, ItemID.MagicalHarp },
                    ClassArchetype.Summoner => new int[] { ItemID.SpiderStaff, ItemID.SwordWhip },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<BrambleFangClaw>(), ModContent.ItemType<TimberWolfTotem>(), ModContent.ItemType<BrambleStalkerTotem>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<QuetzalHarpoonSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<FrostguardClaymore>(), ModContent.ItemType<CobaltRunicEstoc>(), ModContent.ItemType<GlacialAegisFlail>(), ModContent.ItemType<SealOfRetribution>() },
                    ClassArchetype.Barbarian => new int[] { ModContent.ItemType<CrimsonCleaverAxe>(), ModContent.ItemType<BoneCrusherMace>() },
                    _ => new int[] { ItemID.Excalibur }
                },
                "HallowedProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.TrueExcalibur, ItemID.VampireKnives, ItemID.PaladinsHammer },
                    ClassArchetype.Ranger => new int[] { ItemID.SnowmanCannon, ItemID.SniperRifle, ItemID.VenusMagnum },
                    ClassArchetype.Sorcerer => new int[] { ItemID.VenomStaff, ItemID.ShadowbeamStaff, ItemID.InfernoFork },
                    ClassArchetype.Summoner => new int[] { ItemID.MaceWhip, ItemID.SanguineStaff, ItemID.DeadlySphereStaff },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<BrambleFangClaw>(), ModContent.ItemType<BrambleStalkerTotem>(), ItemID.SanguineStaff },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<QuetzalHarpoonSpear>(), ModContent.ItemType<ObsidianLanceSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<FrostguardClaymore>(), ModContent.ItemType<GlacialAegisFlail>(), ModContent.ItemType<MythrilRunicHalberd>(), ModContent.ItemType<SealOfRetribution>() },
                    ClassArchetype.Barbarian => new int[] { ModContent.ItemType<CrimsonCleaverAxe>(), ModContent.ItemType<BoneCrusherMace>() },
                    _ => new int[] { ItemID.TrueExcalibur }
                },
                "CryoFrostProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.Frostbrand, ItemID.NorthPole, ItemID.Seedler },
                    ClassArchetype.Ranger => new int[] { ItemID.ChainGun, ItemID.IceBow, ItemID.Toxikarp },
                    ClassArchetype.Sorcerer => new int[] { ItemID.BlizzardStaff, ItemID.FrostStaff, ItemID.ToxicFlask },
                    ClassArchetype.Summoner => new int[] { ItemID.StaffoftheFrostHydra, ItemID.PygmyStaff, ItemID.RavenStaff },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<ObsidianBearMaul>(), ModContent.ItemType<BrambleStalkerTotem>(), ItemID.RavenStaff },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<ObsidianLanceSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<TempestRuneblade>(), ModContent.ItemType<AstralPiercerEstoc>(), ModContent.ItemType<MythrilRunicHalberd>(), ModContent.ItemType<SealOfTheTempest>() },
                    ClassArchetype.Barbarian => new int[] { ModContent.ItemType<ObsidianGreatAxe>(), ModContent.ItemType<HallowedWarhammer>() },
                    _ => new int[] { ItemID.Frostbrand }
                },
                "HellforgeProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.TerraBlade, ItemID.GolemFist, ItemID.PossessedHatchet },
                    ClassArchetype.Ranger => new int[] { ItemID.Tsunami, ItemID.Xenopopper, ItemID.ElectrosphereLauncher },
                    ClassArchetype.Sorcerer => new int[] { ItemID.RazorbladeTyphoon, ItemID.MagnetSphere, ItemID.SpiritFlame },
                    ClassArchetype.Summoner => new int[] { ItemID.XenoStaff, ItemID.DeadlySphereStaff, ItemID.EmpressBlade },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<ObsidianBearMaul>(), ModContent.ItemType<LunarAlphaTotem>(), ItemID.XenoStaff },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<ObsidianLanceSpear>(), ModContent.ItemType<SolarPartisanSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<TempestRuneblade>(), ModContent.ItemType<SolarAegisMorningstar>(), ModContent.ItemType<MythrilRunicHalberd>(), ModContent.ItemType<SealOfTheTempest>() },
                    ClassArchetype.Barbarian => new int[]
                    {
                        ModContent.ItemType<ObsidianGreatAxe>(),
                        ModContent.ItemType<HallowedWarhammer>(),
                        ModContent.ItemType<OcelotlBloodfang>(),
                        ModContent.ItemType<CuauhtliSunVow>(),
                        ModContent.ItemType<ImmortalKingBoulderBreaker>()
                    },
                    _ => new int[] { ItemID.TerraBlade }
                },
                "GraniteProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.InfluxWaver, ItemID.DD2SquireBetsySword, ItemID.PiercingStarlight },
                    ClassArchetype.Ranger => new int[] { ItemID.ElectrosphereLauncher, ItemID.FairyQueenRangedItem, ItemID.RocketLauncher },
                    ClassArchetype.Sorcerer => new int[] { ItemID.LaserMachinegun, ItemID.FairyQueenMagicItem, ItemID.BatScepter },
                    ClassArchetype.Summoner => new int[] { ItemID.ScytheWhip, ItemID.StardustDragonStaff, ItemID.TempestStaff },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<SolarLupineClaw>(), ModContent.ItemType<LunarAlphaTotem>(), ItemID.TempestStaff },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<SolarPartisanSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<SolarPaladinGreatsword>(), ModContent.ItemType<AstralPiercerEstoc>(), ModContent.ItemType<SovereignArcaneGlaive>(), ModContent.ItemType<SealOfTheSovereign>(), ModContent.ItemType<SealOfTheRunicCovenant>() },
                    ClassArchetype.Barbarian => new int[]
                    {
                        ModContent.ItemType<SolarReaverAxe>(),
                        ModContent.ItemType<TitanBreakerMaul>(),
                        ModContent.ItemType<OcelotlBloodfang>(),
                        ModContent.ItemType<CuauhtliSunVow>(),
                        ModContent.ItemType<ImmortalKingBoulderBreaker>()
                    },
                    _ => new int[] { ItemID.InfluxWaver }
                },
                "FungalProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.SolarEruption, ItemID.DayBreak, ItemID.StarWrath, ItemID.Terrarian },
                    ClassArchetype.Ranger => new int[] { ItemID.Phantasm, ItemID.SDMG, ItemID.VortexBeater, ItemID.Celeb2 },
                    ClassArchetype.Sorcerer => new int[] { ItemID.LastPrism, ItemID.LunarFlareBook, ItemID.NebulaArcanum, ItemID.NebulaBlaze },
                    ClassArchetype.Summoner => new int[] { ItemID.RainbowWhip, ItemID.EmpressBlade, ItemID.StardustCellStaff },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<SolarLupineClaw>(), ModContent.ItemType<ObsidianBearMaul>(), ModContent.ItemType<LunarAlphaTotem>(), ItemID.EmpressBlade },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<SolarPartisanSpear>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<SolarPaladinGreatsword>(), ModContent.ItemType<AstralPiercerEstoc>(), ModContent.ItemType<SolarAegisMorningstar>(), ModContent.ItemType<SovereignArcaneGlaive>(), ModContent.ItemType<SealOfTheSovereign>(), ModContent.ItemType<SealOfTheRunicCovenant>() },
                    ClassArchetype.Barbarian => new int[]
                    {
                        ModContent.ItemType<SolarReaverAxe>(),
                        ModContent.ItemType<TitanBreakerMaul>(),
                        ModContent.ItemType<OcelotlBloodfang>(),
                        ModContent.ItemType<CuauhtliSunVow>(),
                        ModContent.ItemType<ImmortalKingBoulderBreaker>()
                    },
                    _ => new int[] { ItemID.SolarEruption }
                },
                _ => new int[] { ItemID.CopperBroadsword }
            };

            return RerollDuplicates(pool, rng);
        }

        public static int GetProfileAccessory(MapProfile activeProfile, UnifiedRandom rng = null, ClassArchetype? targetClass = null)
        {
            if (activeProfile == null) return 0;
            rng ??= Main.rand;
            string profileName = activeProfile.GetType().Name;

            if (targetClass == ClassArchetype.Druid && rng.NextFloat() < 0.60f)
            {
                int[] druidAcc = profileName switch
                {
                    "DungeonProfile" or "LihzahrdProfile" => new int[] { ModContent.ItemType<AlphaFangNecklace>(), ModContent.ItemType<PrimalEmblem>(), ItemID.FeralClaws },
                    "SandstoneProfile" or "HallowedProfile" => new int[] { ModContent.ItemType<PrimalEmblem>(), ModContent.ItemType<MoonlitPeltCharm>(), ItemID.PygmyNecklace },
                    "CryoFrostProfile" or "HellforgeProfile" => new int[] { ModContent.ItemType<MoonlitPeltCharm>(), ModContent.ItemType<UrsineHeartstone>(), ItemID.NecromanticScroll },
                    _ => new int[] { ModContent.ItemType<MoonlitPeltCharm>(), ModContent.ItemType<UrsineHeartstone>(), ItemID.PapyrusScarab, ItemID.CelestialShell }
                };
                return RerollDuplicates(druidAcc, rng);
            }

            if (targetClass == ClassArchetype.Amazon && rng.NextFloat() < 0.60f)
            {
                int[] amazonAcc = profileName switch
                {
                    "DungeonProfile" or "LihzahrdProfile" => new int[] { ModContent.ItemType<AtlatlWristguard>(), ModContent.ItemType<LancerEmblem>(), ItemID.SharkToothNecklace },
                    "SandstoneProfile" or "HallowedProfile" => new int[] { ModContent.ItemType<LancerEmblem>(), ModContent.ItemType<ValkyriePlume>(), ItemID.StingerNecklace },
                    "CryoFrostProfile" or "HellforgeProfile" => new int[] { ModContent.ItemType<ValkyriePlume>(), ModContent.ItemType<StormcallerBracer>(), ItemID.AvengerEmblem },
                    _ => new int[] { ModContent.ItemType<ValkyriePlume>(), ModContent.ItemType<StormcallerBracer>(), ItemID.DestroyerEmblem, ItemID.MasterNinjaGear }
                };
                return RerollDuplicates(amazonAcc, rng);
            }

            if (targetClass == ClassArchetype.Spellblade && rng.NextFloat() < 0.60f)
            {
                int[] spellbladeAcc = profileName switch
                {
                    "DungeonProfile" or "LihzahrdProfile" => new int[] { ModContent.ItemType<RunicFocusRing>(), ModContent.ItemType<SpellbladeEmblem>(), ItemID.CobaltShield },
                    "SandstoneProfile" or "HallowedProfile" => new int[] { ModContent.ItemType<SpellbladeEmblem>(), ModContent.ItemType<AegisBrooch>(), ItemID.ObsidianShield },
                    "CryoFrostProfile" or "HellforgeProfile" => new int[] { ModContent.ItemType<AegisBrooch>(), ModContent.ItemType<WeavingBracer>(), ItemID.FrozenTurtleShell },
                    _ => new int[] { ModContent.ItemType<WeavingBracer>(), ModContent.ItemType<AegisBrooch>(), ItemID.CelestialShell, ItemID.AnkhShield }
                };
                return RerollDuplicates(spellbladeAcc, rng);
            }

            if (targetClass == ClassArchetype.Barbarian && rng.NextFloat() < 0.60f)
            {
                int[] barbarianAcc = profileName switch
                {
                    "DungeonProfile" or "LihzahrdProfile" => new int[] { ItemID.FeralClaws, ItemID.WarriorEmblem, ItemID.SharkToothNecklace },
                    "SandstoneProfile" or "HallowedProfile" => new int[] { ItemID.PowerGlove, ItemID.AvengerEmblem, ModContent.ItemType<WarBannerOfTheChampion>() },
                    "CryoFrostProfile" or "HellforgeProfile" => new int[] { ItemID.MechanicalGlove, ItemID.FleshKnuckles, ItemID.FireGauntlet },
                    _ => new int[] { ItemID.FireGauntlet, ItemID.DestroyerEmblem, ItemID.CelestialShell }
                };
                return RerollDuplicates(barbarianAcc, rng);
            }

            int[] pool = profileName switch
            {
                "DungeonProfile" => new int[] { ItemID.HermesBoots, ItemID.CloudinaBottle, ItemID.FeralClaws, ItemID.Aglet, ItemID.CobaltShield },
                "LihzahrdProfile" => new int[] { ItemID.LightningBoots, ItemID.WarriorEmblem, ItemID.RangerEmblem, ItemID.SorcererEmblem, ItemID.SummonerEmblem, ModContent.ItemType<PrimalEmblem>(), ModContent.ItemType<LancerEmblem>(), ModContent.ItemType<SpellbladeEmblem>() },
                "SandstoneProfile" => new int[] { ItemID.TitanGlove, ItemID.ObsidianShield, ItemID.MoonCharm, ItemID.MagicQuiver, ModContent.ItemType<AlphaFangNecklace>(), ModContent.ItemType<AtlatlWristguard>(), ModContent.ItemType<RunicFocusRing>() },
                "HallowedProfile" => new int[] { ItemID.AvengerEmblem, ItemID.MechanicalGlove, ItemID.PutridScent, ItemID.FleshKnuckles, ModContent.ItemType<WarBannerOfTheChampion>(), ModContent.ItemType<MoonlitPeltCharm>(), ModContent.ItemType<ValkyriePlume>(), ModContent.ItemType<AegisBrooch>() },
                "CryoFrostProfile" => new int[] { ItemID.FrostsparkBoots, ItemID.IceSkates, ItemID.FrozenTurtleShell, ItemID.BlizzardinaBottle, ModContent.ItemType<UrsineHeartstone>(), ModContent.ItemType<StormcallerBracer>(), ModContent.ItemType<WeavingBracer>() },
                "HellforgeProfile" => new int[] { ItemID.LavaWaders, ItemID.LavaCharm, ItemID.MagmaStone, ItemID.FireGauntlet, ModContent.ItemType<WarBannerOfTheChampion>() },
                "GraniteProfile" => new int[] { ItemID.MasterNinjaGear, ItemID.ReconScope, ItemID.NecromanticScroll, ItemID.PapyrusScarab },
                "FungalProfile" => new int[] { ItemID.TerrasparkBoots, ItemID.CelestialShell, ItemID.DestroyerEmblem, ItemID.CelestialStone },
                _ => new int[] { ItemID.HermesBoots }
            };

            return RerollDuplicates(pool, rng);
        }

        public static int GetProfileArmor(MapProfile activeProfile, ClassArchetype targetClass, UnifiedRandom rng = null)
        {
            if (activeProfile == null) return 0;
            rng ??= Main.rand;
            string profileName = activeProfile.GetType().Name;

            int[] pool = profileName switch
            {
                "DungeonProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.MoltenHelmet, ItemID.MoltenBreastplate, ItemID.MoltenGreaves },
                    ClassArchetype.Ranger => new int[] { ItemID.NecroHelmet, ItemID.NecroBreastplate, ItemID.NecroGreaves },
                    ClassArchetype.Sorcerer => new int[] { ItemID.MeteorHelmet, ItemID.MeteorSuit, ItemID.MeteorLeggings },
                    ClassArchetype.Summoner => new int[] { ItemID.BeeHeadgear, ItemID.BeeBreastplate, ItemID.BeeGreaves },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<WildpeltCowl>(), ModContent.ItemType<WildpeltJerkin>(), ModContent.ItemType<WildpeltLeggings>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<HuntressHeadband>(), ModContent.ItemType<HuntressBrigandine>(), ModContent.ItemType<HuntressGreaves>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<InitiateRunemailHood>(), ModContent.ItemType<InitiateRunemailCuirass>(), ModContent.ItemType<InitiateRunemailGreaves>() },
                    ClassArchetype.Barbarian => new int[] { ItemID.MoltenHelmet, ItemID.MoltenBreastplate, ItemID.MoltenGreaves },
                    _ => new int[] { ItemID.MoltenHelmet }
                },
                "LihzahrdProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.AdamantiteHelmet, ItemID.AdamantiteBreastplate, ItemID.AdamantiteLeggings },
                    ClassArchetype.Ranger => new int[] { ItemID.AdamantiteMask, ItemID.AdamantiteBreastplate, ItemID.AdamantiteLeggings },
                    ClassArchetype.Sorcerer => new int[] { ItemID.AdamantiteHeadgear, ItemID.AdamantiteBreastplate, ItemID.AdamantiteLeggings },
                    ClassArchetype.Summoner => new int[] { ItemID.SpiderMask, ItemID.SpiderBreastplate, ItemID.SpiderGreaves },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<WildpeltCowl>(), ModContent.ItemType<WildpeltJerkin>(), ModContent.ItemType<WildpeltLeggings>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<HuntressHeadband>(), ModContent.ItemType<HuntressBrigandine>(), ModContent.ItemType<HuntressGreaves>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<InitiateRunemailHood>(), ModContent.ItemType<InitiateRunemailCuirass>(), ModContent.ItemType<InitiateRunemailGreaves>() },
                    ClassArchetype.Barbarian => new int[] { ItemID.AdamantiteHelmet, ItemID.AdamantiteBreastplate, ItemID.AdamantiteLeggings },
                    _ => new int[] { ItemID.AdamantiteHelmet }
                },
                "SandstoneProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.HallowedMask, ItemID.HallowedPlateMail, ItemID.HallowedGreaves },
                    ClassArchetype.Ranger => new int[] { ItemID.HallowedHelmet, ItemID.HallowedPlateMail, ItemID.HallowedGreaves },
                    ClassArchetype.Sorcerer => new int[] { ItemID.HallowedHeadgear, ItemID.HallowedPlateMail, ItemID.HallowedGreaves },
                    ClassArchetype.Summoner => new int[] { ItemID.HallowedHood, ItemID.HallowedPlateMail, ItemID.HallowedGreaves },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<BriarhideMask>(), ModContent.ItemType<BriarhideHarness>(), ModContent.ItemType<BriarhideGreaves>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<SkirmisherHelm>(), ModContent.ItemType<SkirmisherCuirass>(), ModContent.ItemType<SkirmisherTreads>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<TemplarAegisHelm>(), ModContent.ItemType<TemplarAegisPlate>(), ModContent.ItemType<TemplarAegisGreaves>() },
                    ClassArchetype.Barbarian => new int[] { ItemID.HallowedMask, ItemID.HallowedPlateMail, ItemID.HallowedGreaves },
                    _ => new int[] { ItemID.HallowedMask }
                },
                "HallowedProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.TurtleHelmet, ItemID.TurtleScaleMail, ItemID.TurtleLeggings },
                    ClassArchetype.Ranger => new int[] { ItemID.ShroomiteHeadgear, ItemID.ShroomiteBreastplate, ItemID.ShroomiteLeggings },
                    ClassArchetype.Sorcerer => new int[] { ItemID.SpectreHood, ItemID.SpectreRobe, ItemID.SpectrePants },
                    ClassArchetype.Summoner => new int[] { ItemID.SpookyHelmet, ItemID.SpookyBreastplate, ItemID.SpookyLeggings },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<BriarhideMask>(), ModContent.ItemType<BriarhideHarness>(), ModContent.ItemType<BriarhideGreaves>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<SkirmisherHelm>(), ModContent.ItemType<SkirmisherCuirass>(), ModContent.ItemType<SkirmisherTreads>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<TemplarAegisHelm>(), ModContent.ItemType<TemplarAegisPlate>(), ModContent.ItemType<TemplarAegisGreaves>() },
                    ClassArchetype.Barbarian => new int[] { ItemID.TurtleHelmet, ItemID.TurtleScaleMail, ItemID.TurtleLeggings },
                    _ => new int[] { ItemID.TurtleHelmet }
                },
                "CryoFrostProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.FrostHelmet, ItemID.FrostBreastplate, ItemID.FrostLeggings },
                    ClassArchetype.Ranger => new int[] { ItemID.FrostHelmet, ItemID.FrostBreastplate, ItemID.FrostLeggings },
                    ClassArchetype.Sorcerer => new int[] { ItemID.SpectreMask, ItemID.SpectreRobe, ItemID.SpectrePants },
                    ClassArchetype.Summoner => new int[] { ItemID.TikiMask, ItemID.TikiShirt, ItemID.TikiPants },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<BriarhideMask>(), ModContent.ItemType<BriarhideHarness>(), ModContent.ItemType<BriarhideGreaves>(), ModContent.ItemType<GreatOnesCowl>(), ModContent.ItemType<GreatOnesPelt>(), ModContent.ItemType<GreatOnesTreads>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<SkirmisherHelm>(), ModContent.ItemType<SkirmisherCuirass>(), ModContent.ItemType<SkirmisherTreads>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<TemplarAegisHelm>(), ModContent.ItemType<TemplarAegisPlate>(), ModContent.ItemType<TemplarAegisGreaves>(), ModContent.ItemType<SovereignSpellplateVisor>(), ModContent.ItemType<SovereignSpellplateArmor>(), ModContent.ItemType<SovereignSpellplateGreaves>() },
                    ClassArchetype.Barbarian => new int[] { ModContent.ItemType<ThousandScreamsVisage>(), ModContent.ItemType<ThousandScreamsHarness>(), ModContent.ItemType<ThousandScreamsGreaves>() },
                    _ => new int[] { ItemID.FrostHelmet }
                },
                "HellforgeProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[]
                    {
                        ModContent.ItemType<GoldenKnightHelm>(),
                        ModContent.ItemType<GoldenKnightPlate>(),
                        ModContent.ItemType<GoldenKnightGreaves>(),
                        ItemID.BeetleHelmet,
                        ItemID.BeetleScaleMail,
                        ItemID.BeetleLeggings
                    },
                    ClassArchetype.Ranger => new int[] { ItemID.ChlorophyteHelmet, ItemID.ChlorophytePlateMail, ItemID.ChlorophyteGreaves },
                    ClassArchetype.Sorcerer => new int[] { ItemID.SpectreHood, ItemID.SpectreRobe, ItemID.SpectrePants },
                    ClassArchetype.Summoner => new int[] { ItemID.SpookyHelmet, ItemID.SpookyBreastplate, ItemID.SpookyLeggings },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<MoonbarkCrown>(), ModContent.ItemType<MoonbarkMantle>(), ModContent.ItemType<MoonbarkTreads>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<ValkyrieCirclet>(), ModContent.ItemType<ValkyriePlate>(), ModContent.ItemType<ValkyrieGreaves>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<SovereignSpellplateVisor>(), ModContent.ItemType<SovereignSpellplateArmor>(), ModContent.ItemType<SovereignSpellplateGreaves>(), ModContent.ItemType<RunicCovenantHood>(), ModContent.ItemType<RunicCovenantCuirass>(), ModContent.ItemType<RunicCovenantGreaves>() },
                    ClassArchetype.Barbarian => new int[]
                    {
                        ModContent.ItemType<ThousandScreamsVisage>(),
                        ModContent.ItemType<ThousandScreamsHarness>(),
                        ModContent.ItemType<ThousandScreamsGreaves>(),
                        ModContent.ItemType<ImmortalKingTriumph>(),
                        ModContent.ItemType<ImmortalKingEternalReign>(),
                        ModContent.ItemType<ImmortalKingStride>(),
                        ItemID.BeetleHelmet,
                        ItemID.BeetleScaleMail,
                        ItemID.BeetleLeggings
                    },
                    _ => new int[] { ModContent.ItemType<GoldenKnightHelm>() }
                },
                "GraniteProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[]
                    {
                        ModContent.ItemType<GoldenKnightHelm>(),
                        ModContent.ItemType<GoldenKnightPlate>(),
                        ModContent.ItemType<GoldenKnightGreaves>(),
                        ItemID.BeetleShell
                    },
                    ClassArchetype.Ranger => new int[] { ItemID.ShroomiteHeadgear, ItemID.ShroomiteBreastplate, ItemID.ShroomiteLeggings },
                    ClassArchetype.Sorcerer => new int[] { ItemID.SpectreMask, ItemID.SpectreRobe, ItemID.SpectrePants },
                    ClassArchetype.Summoner => new int[] { ItemID.SpookyHelmet, ItemID.SpookyBreastplate, ItemID.SpookyLeggings },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<MoonbarkCrown>(), ModContent.ItemType<MoonbarkMantle>(), ModContent.ItemType<MoonbarkTreads>(), ModContent.ItemType<GreatOnesCowl>(), ModContent.ItemType<GreatOnesPelt>(), ModContent.ItemType<GreatOnesTreads>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<ValkyrieCirclet>(), ModContent.ItemType<ValkyriePlate>(), ModContent.ItemType<ValkyrieGreaves>(), ModContent.ItemType<MantleOfLegendsCirclet>(), ModContent.ItemType<MantleOfLegendsCuirass>(), ModContent.ItemType<MantleOfLegendsTreads>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<SovereignSpellplateVisor>(), ModContent.ItemType<SovereignSpellplateArmor>(), ModContent.ItemType<SovereignSpellplateGreaves>(), ModContent.ItemType<RunicCovenantHood>(), ModContent.ItemType<RunicCovenantCuirass>(), ModContent.ItemType<RunicCovenantGreaves>() },
                    ClassArchetype.Barbarian => new int[]
                    {
                        ItemID.BeetleHelmet,
                        ItemID.BeetleScaleMail,
                        ItemID.BeetleLeggings,
                        ModContent.ItemType<ThousandScreamsVisage>(),
                        ModContent.ItemType<ThousandScreamsHarness>(),
                        ModContent.ItemType<ThousandScreamsGreaves>(),
                        ModContent.ItemType<ImmortalKingTriumph>(),
                        ModContent.ItemType<ImmortalKingEternalReign>(),
                        ModContent.ItemType<ImmortalKingStride>()
                    },
                    _ => new int[] { ItemID.BeetleShell }
                },
                "FungalProfile" => targetClass switch
                {
                    ClassArchetype.Warrior => new int[] { ItemID.SolarFlareHelmet, ItemID.SolarFlareBreastplate, ItemID.SolarFlareLeggings },
                    ClassArchetype.Ranger => new int[] { ItemID.VortexHelmet, ItemID.VortexBreastplate, ItemID.VortexLeggings },
                    ClassArchetype.Sorcerer => new int[] { ItemID.NebulaHelmet, ItemID.NebulaBreastplate, ItemID.NebulaLeggings },
                    ClassArchetype.Summoner => new int[] { ItemID.StardustHelmet, ItemID.StardustBreastplate, ItemID.StardustLeggings },
                    ClassArchetype.Druid => new int[] { ModContent.ItemType<MoonbarkCrown>(), ModContent.ItemType<MoonbarkMantle>(), ModContent.ItemType<MoonbarkTreads>(), ModContent.ItemType<GreatOnesCowl>(), ModContent.ItemType<GreatOnesPelt>(), ModContent.ItemType<GreatOnesTreads>() },
                    ClassArchetype.Amazon => new int[] { ModContent.ItemType<ValkyrieCirclet>(), ModContent.ItemType<ValkyriePlate>(), ModContent.ItemType<ValkyrieGreaves>(), ModContent.ItemType<MantleOfLegendsCirclet>(), ModContent.ItemType<MantleOfLegendsCuirass>(), ModContent.ItemType<MantleOfLegendsTreads>() },
                    ClassArchetype.Spellblade => new int[] { ModContent.ItemType<SovereignSpellplateVisor>(), ModContent.ItemType<SovereignSpellplateArmor>(), ModContent.ItemType<SovereignSpellplateGreaves>(), ModContent.ItemType<RunicCovenantHood>(), ModContent.ItemType<RunicCovenantCuirass>(), ModContent.ItemType<RunicCovenantGreaves>() },
                    ClassArchetype.Barbarian => new int[]
                    {
                        ItemID.SolarFlareHelmet,
                        ItemID.SolarFlareBreastplate,
                        ItemID.SolarFlareLeggings,
                        ModContent.ItemType<ThousandScreamsVisage>(),
                        ModContent.ItemType<ThousandScreamsHarness>(),
                        ModContent.ItemType<ThousandScreamsGreaves>(),
                        ModContent.ItemType<ImmortalKingTriumph>(),
                        ModContent.ItemType<ImmortalKingEternalReign>(),
                        ModContent.ItemType<ImmortalKingStride>()
                    },
                    _ => new int[] { ItemID.SolarFlareHelmet }
                },
                _ => new int[] { ItemID.GoldHelmet }
            };

            return RerollDuplicates(pool, rng);
        }

        private static int RerollDuplicates(int[] pool, UnifiedRandom rng)
        {
            List<int> validItems = pool.Where(id => !DroppedLootTracker.Contains(id)).ToList();
            if (validItems.Count == 0)
            {
                return pool[rng.Next(pool.Length)];
            }

            int chosen = validItems[rng.Next(validItems.Count)];
            DroppedLootTracker.Add(chosen);
            return chosen;
        }
    }
}
