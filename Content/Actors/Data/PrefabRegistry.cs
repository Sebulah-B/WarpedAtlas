using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Items.Accessories;
using WarpedAtlas.Content.Items.Sets;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Loot;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.Actors.Data
{
    public class PrefabRegistry : ModSystem
    {
        public static readonly Dictionary<string, AtlasActorPrefab> Prefabs = new();
        public static readonly string[] PresetCompanionIds =
        {
            "Companion_Itzcoatl",
            "Companion_Citlali",
            "Companion_Tezcacoatl",
            "Companion_Xochipilli"
        };

        private static readonly string[] ExileGivenNames =
        {
            "Xolotl", "Coatlicue", "Tezcatl", "Mixcoatl", "Chimalma",
            "Yaotl", "Tlazol", "Quauhcoatl", "Atototl", "Ixtli"
        };

        private static readonly string[] ExileEpithets =
        {
            "Oath-Broken Yaototocac",
            "Sun-Forsaken Yaototocac",
            "Ash-Exiled Yaototocac",
            "Obsidian Yaototocac",
            "Cinder-Scarred Yaototocac"
        };

        public override void PostSetupContent()
        {
            Prefabs.Clear();
            RegisterPresetCompanions();
            RegisterStoryActors();
        }

        public override void Unload()
        {
            Prefabs.Clear();
        }

        public static AtlasActorPrefab Get(string prefabId)
        {
            return Prefabs.TryGetValue(prefabId, out var prefab) ? prefab.Clone() : null;
        }

        public static int GetTierForProfile(MapProfile profile)
        {
            if (profile == null) return 1;
            return profile.GetType().Name switch
            {
                "DungeonProfile" => 1,
                "LihzahrdProfile" => 2,
                "SandstoneProfile" => 3,
                "HallowedProfile" => 4,
                "CryoFrostProfile" => 5,
                "HellforgeProfile" => 6,
                "GraniteProfile" => 7,
                "FungalProfile" => 8,
                _ => 1
            };
        }

        public static AtlasActorPrefab GenerateExile(int mapTier, MapProfile profile = null, ClassArchetype? forcedClass = null)
        {
            int tier = Math.Clamp(mapTier, 1, 8);
            ClassArchetype archetype = forcedClass ?? (ClassArchetype)Main.rand.Next(4);

            string name = $"{ExileGivenNames[Main.rand.Next(ExileGivenNames.Length)]}, {ExileEpithets[Main.rand.Next(ExileEpithets.Length)]}";

            var exile = new AtlasActorPrefab
            {
                PrefabId = $"Exile_{tier}_{archetype}",
                DisplayName = name,
                Role = ActorRole.HostileExile,
                Archetype = archetype,
                Tier = tier,
                HairStyle = Main.rand.Next(1, 35),
                HairColor = new Color(Main.rand.Next(20, 60), Main.rand.Next(15, 45), Main.rand.Next(15, 40)),
                SkinColor = new Color(185, 132, 96),
                BaseMaxLife = 500 + (tier * 280),
                BaseDefense = 10 + (tier * 4),
                BaseDamage = 26 + (tier * 7)
            };

            int headId = GetTierArmorPiece(tier, archetype, slot: 0);
            int bodyId = GetTierArmorPiece(tier, archetype, slot: 1);
            int legsId = GetTierArmorPiece(tier, archetype, slot: 2);
            int accId = profile != null
                ? AtlasSmartLootService.GetProfileAccessory(profile, Main.rand)
                : (tier >= 5 ? ModContent.ItemType<WarBannerOfTheChampion>() : ItemID.CobaltShield);
            int weaponId = profile != null
                ? AtlasSmartLootService.GetProfileWeapon(profile, archetype, Main.rand)
                : GetTierFallbackWeapon(tier, archetype);

            exile.SetDefaultGear(headId, bodyId, legsId, accId, weaponId);

            for (int i = 0; i < AtlasActorPrefab.TotalGearSlots; i++)
            {
                Item slotItem = exile.GearSlots[i];
                if (slotItem != null && !slotItem.IsAir)
                {
                    AtlasSmartLootService.RollAffixes(slotItem, Main.rand, forceRare: true);
                }
            }

            return exile;
        }

        private static int GetTierArmorPiece(int tier, ClassArchetype archetype, int slot)
        {
            if (tier <= 2)
            {
                return archetype switch
                {
                    ClassArchetype.Warrior => slot switch { 0 => ItemID.MoltenHelmet, 1 => ItemID.MoltenBreastplate, _ => ItemID.MoltenGreaves },
                    ClassArchetype.Ranger => slot switch { 0 => ItemID.NecroHelmet, 1 => ItemID.NecroBreastplate, _ => ItemID.NecroGreaves },
                    ClassArchetype.Sorcerer => slot switch { 0 => ItemID.MeteorHelmet, 1 => ItemID.MeteorSuit, _ => ItemID.MeteorLeggings },
                    _ => slot switch { 0 => ItemID.ObsidianHelm, 1 => ItemID.ObsidianShirt, _ => ItemID.ObsidianPants }
                };
            }

            if (tier <= 4)
            {
                return archetype switch
                {
                    ClassArchetype.Warrior => slot switch { 0 => ItemID.HallowedMask, 1 => ItemID.HallowedPlateMail, _ => ItemID.HallowedGreaves },
                    ClassArchetype.Ranger => slot switch { 0 => ItemID.HallowedHelmet, 1 => ItemID.HallowedPlateMail, _ => ItemID.HallowedGreaves },
                    ClassArchetype.Sorcerer => slot switch { 0 => ItemID.HallowedHeadgear, 1 => ItemID.HallowedPlateMail, _ => ItemID.HallowedGreaves },
                    _ => slot switch { 0 => ItemID.SpiderMask, 1 => ItemID.SpiderBreastplate, _ => ItemID.SpiderGreaves }
                };
            }

            return archetype switch
            {
                ClassArchetype.Warrior => slot switch
                {
                    0 => ModContent.ItemType<GoldenKnightHelm>(),
                    1 => ModContent.ItemType<GoldenKnightPlate>(),
                    _ => ModContent.ItemType<GoldenKnightGreaves>()
                },
                ClassArchetype.Ranger => slot switch { 0 => ItemID.ShroomiteHeadgear, 1 => ItemID.ShroomiteBreastplate, _ => ItemID.ShroomiteLeggings },
                ClassArchetype.Sorcerer => slot switch { 0 => ItemID.SpectreHood, 1 => ItemID.SpectreRobe, _ => ItemID.SpectrePants },
                _ => slot switch { 0 => ItemID.SpookyHelmet, 1 => ItemID.SpookyBreastplate, _ => ItemID.SpookyLeggings }
            };
        }

        private static int GetTierFallbackWeapon(int tier, ClassArchetype archetype)
        {
            if (tier <= 2)
            {
                return archetype switch
                {
                    ClassArchetype.Warrior => ItemID.FieryGreatsword,
                    ClassArchetype.Ranger => ItemID.MoltenFury,
                    ClassArchetype.Sorcerer => ItemID.DemonScythe,
                    _ => ItemID.ImpStaff
                };
            }

            if (tier <= 5)
            {
                return archetype switch
                {
                    ClassArchetype.Warrior => ItemID.TrueExcalibur,
                    ClassArchetype.Ranger => ItemID.DaedalusStormbow,
                    ClassArchetype.Sorcerer => ItemID.InfernoFork,
                    _ => ItemID.SwordWhip
                };
            }

            return archetype switch
            {
                ClassArchetype.Warrior => ItemID.TerraBlade,
                ClassArchetype.Ranger => ItemID.Tsunami,
                ClassArchetype.Sorcerer => ItemID.RazorbladeTyphoon,
                _ => ItemID.RainbowWhip
            };
        }

        private static void RegisterPresetCompanions()
        {
            var warrior = new AtlasActorPrefab
            {
                PrefabId = "Companion_Itzcoatl",
                DisplayName = "Itzcoatl, Obsidian Vanguard",
                Role = ActorRole.Companion,
                Archetype = ClassArchetype.Warrior,
                DialogueGraphId = "Dialogue_Itzcoatl",
                HairStyle = 12,
                HairColor = new Color(25, 22, 20),
                SkinColor = new Color(188, 134, 98),
                BaseMaxLife = 550,
                BaseDefense = 18,
                BaseDamage = 40
            };
            int warriorWeapon = ModContent.TryFind("WarpedAtlas", "OniGoroshi", out ModItem oni)
                ? oni.Type
                : ItemID.FieryGreatsword;
            warrior.SetDefaultGear(ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves, ItemID.CloudinaBalloon, warriorWeapon);
            Prefabs[warrior.PrefabId] = warrior;

            var ranger = new AtlasActorPrefab
            {
                PrefabId = "Companion_Citlali",
                DisplayName = "Citlali, Gale Stalker",
                Role = ActorRole.Companion,
                Archetype = ClassArchetype.Ranger,
                DialogueGraphId = "Dialogue_Citlali",
                HairStyle = 5,
                HairColor = new Color(40, 28, 22),
                SkinColor = new Color(202, 152, 116),
                BaseMaxLife = 420,
                BaseDefense = 12,
                BaseDamage = 38
            };
            int rangerWeapon = ModContent.TryFind("WarpedAtlas", "WindripperEcho", out ModItem windripper)
                ? windripper.Type
                : ItemID.MoltenFury;
            ranger.SetDefaultGear(ItemID.FossilHelm, ItemID.FossilShirt, ItemID.FossilPants, ItemID.LightningBoots, rangerWeapon);
            Prefabs[ranger.PrefabId] = ranger;

            var sorcerer = new AtlasActorPrefab
            {
                PrefabId = "Companion_Tezcacoatl",
                DisplayName = "Tezcacoatl, Sun-Seer",
                Role = ActorRole.Companion,
                Archetype = ClassArchetype.Sorcerer,
                DialogueGraphId = "Dialogue_Tezcacoatl",
                HairStyle = 18,
                HairColor = new Color(215, 205, 190),
                SkinColor = new Color(182, 130, 96),
                BaseMaxLife = 380,
                BaseDefense = 10,
                BaseDamage = 44
            };
            sorcerer.SetDefaultGear(ItemID.WizardHat, ItemID.AmethystRobe, ItemID.JunglePants, ItemID.CreativeWings, ItemID.DemonScythe);
            Prefabs[sorcerer.PrefabId] = sorcerer;

            var summoner = new AtlasActorPrefab
            {
                PrefabId = "Companion_Xochipilli",
                DisplayName = "Xochipilli, Spirit Binder",
                Role = ActorRole.Companion,
                Archetype = ClassArchetype.Summoner,
                DialogueGraphId = "Dialogue_Xochipilli",
                HairStyle = 9,
                HairColor = new Color(48, 30, 24),
                SkinColor = new Color(196, 144, 108),
                BaseMaxLife = 400,
                BaseDefense = 11,
                BaseDamage = 36
            };
            int summonerWeapon = ModContent.TryFind("WarpedAtlas", "SovereignChain", out ModItem chain)
                ? chain.Type
                : ItemID.ThornWhip;
            summoner.SetDefaultGear(ItemID.ObsidianHelm, ItemID.ObsidianShirt, ItemID.ObsidianPants, ItemID.BundleofBalloons, summonerWeapon);
            Prefabs[summoner.PrefabId] = summoner;
        }

        private static void RegisterStoryActors()
        {
            var herald = new AtlasActorPrefab
            {
                PrefabId = "Story_SovereignHerald",
                DisplayName = "Tlacaelel, Solar Herald",
                Role = ActorRole.StaticStory,
                Archetype = ClassArchetype.Warrior,
                DialogueGraphId = "Dialogue_SolarHerald",
                Tier = 6,
                BaseMaxLife = 1000,
                BaseDefense = 50,
                BaseDamage = 80
            };
            int heraldWeapon = ModContent.TryFind("WarpedAtlas", "CruciblesWrath", out ModItem wrath)
                ? wrath.Type
                : ItemID.TerraBlade;
            herald.SetDefaultGear(
                ModContent.ItemType<GoldenKnightHelm>(),
                ModContent.ItemType<GoldenKnightPlate>(),
                ModContent.ItemType<GoldenKnightGreaves>(),
                ModContent.ItemType<WarBannerOfTheChampion>(),
                heraldWeapon
            );
            Prefabs[herald.PrefabId] = herald;
        }
    }
}