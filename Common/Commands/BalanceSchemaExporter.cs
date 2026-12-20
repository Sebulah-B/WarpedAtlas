using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Common.PassiveTree;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Content.Items.Endgame;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.Commands
{
    public class BalanceSchemaSnapshot
    {
        public string ExportedAtUtc { get; set; }
        public List<WeaponEntry> Weapons { get; set; } = new();
        public List<ArmorEntry> Armor { get; set; } = new();
        public List<TierScalingEntry> ScalingCurves { get; set; } = new();
        public List<EncounterEntry> Encounters { get; set; } = new();
        public List<PassiveNodeEntry> PassiveNodes { get; set; } = new();
    }

    public class PassiveNodeEntry
    {
        public int Id { get; set; }
        public string Class { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string NodeType { get; set; }
        public int GridX { get; set; }
        public int GridY { get; set; }
        public List<int> ConnectedNodeIds { get; set; } = new();
    }

    public class WeaponEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Archetype { get; set; }
        public int Damage { get; set; }
        public int UseTime { get; set; }
        public int Crit { get; set; }
        public int Rarity { get; set; }
        public int SuggestedTier { get; set; }
        public bool IsModItem { get; set; }
        public bool IsMightyWeapon { get; set; }
    }

    public class ArmorEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Slot { get; set; }
        public int Defense { get; set; }
        public int Rarity { get; set; }
        public string SetId { get; set; }
        public bool IsModItem { get; set; }
    }

    public class TierScalingEntry
    {
        public int Tier { get; set; }
        public int MonsterLevel { get; set; }
        public float HealthMult { get; set; }
        public float DamageMult { get; set; }
        public int DefenseBonus { get; set; }
        public int TrapDamage { get; set; }
    }

    public class EncounterEntry
    {
        public string EncounterId { get; set; }
        public string Activity { get; set; }
        public string Name { get; set; }
        public int EffectiveTier { get; set; }
        public int MonsterLevel { get; set; }
        public int ScaledLife { get; set; }
        public int ScaledDamage { get; set; }
        public int ScaledDefense { get; set; }
        public float AttackIntervalSec { get; set; }
        public float TelegraphRatio { get; set; }
        public float EsDrainPct { get; set; }
        public float WardDrainPct { get; set; }
        public float InterruptBurstPct { get; set; }
        public int SurvivalWinSeconds { get; set; }
    }

    public class ExportBalanceCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "exportbalance";
        public override string Usage => "/exportbalance";
        public override string Description => "Exports live WarpedAtlas weapons, armor, scaling curves, and endgame encounters to JSON for BalanceLab.";

        private static readonly int[] CuratedVanillaWeapons =
        {
            // Warrior
            ItemID.NightsEdge, ItemID.Excalibur, ItemID.TrueExcalibur, ItemID.TerraBlade, ItemID.InfluxWaver, ItemID.DayBreak, ItemID.SolarEruption, ItemID.Meowmere,
            // Ranger
            ItemID.PhoenixBlaster, ItemID.Megashark, ItemID.ChlorophyteShotbow, ItemID.Tsunami, ItemID.VortexBeater, ItemID.Phantasm, ItemID.SDMG,
            // Sorcerer
            ItemID.WaterBolt, ItemID.CrystalStorm, ItemID.SpectreStaff, ItemID.RazorbladeTyphoon, ItemID.NebulaArcanum, ItemID.NebulaBlaze, ItemID.LastPrism,
            // Summoner
            ItemID.ThornWhip, ItemID.SwordWhip, ItemID.MaceWhip, ItemID.RainbowWhip, ItemID.OpticStaff, ItemID.XenoStaff, ItemID.StardustDragonStaff
        };

        private static readonly int[] CuratedVanillaArmor =
        {
            ItemID.CobaltHelmet, ItemID.CobaltBreastplate, ItemID.CobaltLeggings,
            ItemID.HallowedHelmet, ItemID.HallowedPlateMail, ItemID.HallowedGreaves,
            ItemID.ChlorophyteMask, ItemID.ChlorophytePlateMail, ItemID.ChlorophyteGreaves,
            ItemID.BeetleHelmet, ItemID.BeetleScaleMail, ItemID.BeetleLeggings,
            ItemID.ShroomiteHeadgear, ItemID.ShroomiteBreastplate, ItemID.ShroomiteLeggings,
            ItemID.SpectreHood, ItemID.SpectreRobe, ItemID.SpectrePants,
            ItemID.SpookyHelmet, ItemID.SpookyBreastplate, ItemID.SpookyLeggings
        };

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var snapshot = new BalanceSchemaSnapshot
            {
                ExportedAtUtc = DateTime.UtcNow.ToString("O")
            };

            // 1. Export Curated Vanilla + All WarpedAtlas Mod Weapons & Armor
            foreach (int itemId in CuratedVanillaWeapons)
            {
                if (ContentSamples.ItemsByType.TryGetValue(itemId, out Item item))
                    AddWeaponIfValid(snapshot, item, isMod: false);
            }

            foreach (int itemId in CuratedVanillaArmor)
            {
                if (ContentSamples.ItemsByType.TryGetValue(itemId, out Item item))
                    AddArmorIfValid(snapshot, item, isMod: false);
            }

            foreach (ModItem modItem in ModContent.GetContent<ModItem>())
            {
                if (modItem.Mod.Name != "WarpedAtlas")
                    continue;

                Item item = modItem.Item;
                if (item.damage > 0 && (!item.accessory || modItem is IMightyWeapon))
                    AddWeaponIfValid(snapshot, item, isMod: true);
                else if (item.defense > 0 && (item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0))
                    AddArmorIfValid(snapshot, item, isMod: true);
            }

            // 2. Export Endgame Scaling Curves (Tiers 1..25)
            for (int tier = 1; tier <= 25; tier++)
            {
                snapshot.ScalingCurves.Add(new TierScalingEntry
                {
                    Tier = tier,
                    MonsterLevel = EndgameScalingMath.GetMonsterLevel(tier, 1),
                    HealthMult = EndgameScalingMath.GetHealthMultiplier(tier),
                    DamageMult = EndgameScalingMath.GetDamageMultiplier(tier),
                    DefenseBonus = EndgameScalingMath.GetDefenseBonus(tier),
                    TrapDamage = EndgameScalingMath.GetTrapDamage(tier)
                });
            }

            // 3. Export Colosseum Milestone Encounters (Ranks 25, 15, 8, 4, 1 + War Golem)
            AddEncounter(snapshot, "Colosseum_R15_Werewolf", "Colosseum", "Rank 15: Arena Werewolf", 9, 3800, 54, 18, 1.5f, 0.35f, 0f, 0f, 0f, 0);
            AddEncounter(snapshot, "Colosseum_R8_SuperPaladin", "Colosseum", "Rank 8: Unbroken Paladin", 13, 6500, 68, 42, 1.7f, 0.55f, 0f, 0f, 0.06f, 0);
            AddEncounter(snapshot, "Colosseum_R4_LunarWraith", "Colosseum", "Rank 4: Lunar Wraith", 15, 7400, 72, 26, 1.5f, 0.60f, 0.18f, 0f, 0.06f, 0);
            AddEncounter(snapshot, "Colosseum_R1_King", "Colosseum", "Rank 1: Gladiator King", 16, 8600, 82, 34, 1.4f, 0.50f, 0f, 0f, 0f, 0);
            AddEncounter(snapshot, "Colosseum_R1_WarGolem", "Colosseum", "Rank 1 Intervention: War Golem", 16, 28000, 98, 54, 1.8f, 0.65f, 0f, 0f, 0f, 60);

            // 4. Export Lihzahrd Temple Encounters (Layers 1, 3, 5, 8)
            int[] templeLayers = { 1, 3, 5, 8 };
            foreach (int layer in templeLayers)
            {
                int tier = 8 + layer;
                AddEncounter(snapshot, $"Temple_L{layer}_SunPriest", "LihzahrdTemple", $"Layer {layer} F2: Obsidian Sun-Priest", tier + 1, 7200, 72, 28, 1.6f, 0.55f, 0f, 0.25f, 0f, 0);
                AddEncounter(snapshot, $"Temple_L{layer}_Jaguar", "LihzahrdTemple", $"Layer {layer} F4: Gilded Jaguar", tier + 2, 9200, 84, 38, 1.4f, 0.45f, 0f, 0f, 0f, 0);
                AddEncounter(snapshot, $"Temple_L{layer}_Tonatiuh", "LihzahrdTemple", $"Layer {layer} F5: Tonatiuh's Avatar", tier + 2, 18500, 96, 44, 1.5f, 0.60f, 0.22f, 0f, 0f, 0);
            }

            // 5. Export Boss Rush Key Encounters (Tiers 1, 2, 3)
            for (int rushTier = 1; rushTier <= 3; rushTier++)
            {
                int baseTier = 11 + (rushTier - 1) * 3;
                AddEncounter(snapshot, $"BossRush_T{rushTier}_W1_Mictlan", "BossRush", $"Rush T{rushTier} W1: Lord of Mictlan", baseTier, 11500, 78, 34, 1.5f, 0.50f, 0.25f, 0f, 0f, 0);
                AddEncounter(snapshot, $"BossRush_T{rushTier}_W8_Tzitzimitl", "BossRush", $"Rush T{rushTier} W8: Tzitzimitl", baseTier + 3, 19800, 100, 46, 1.4f, 0.60f, 0.18f, 0.18f, 0f, 0);
                AddEncounter(snapshot, $"BossRush_T{rushTier}_W9_WarGolem", "BossRush", $"Rush T{rushTier} W9: Unchained War Golem", baseTier + 4, 28000, 98, 54, 1.7f, 0.65f, 0f, 0f, 0f, 0);
            }

            // 6. Export Full Passive Tree Graph (Warrior, Ranger, Sorcerer, Summoner)
            foreach (var kvp in PassiveTreeRegistry.Nodes)
            {
                PassiveNode node = kvp.Value;
                string className = node.Id switch
                {
                    >= 1000 and < 2000 => "Warrior",
                    >= 2000 and < 3000 => "Ranger",
                    >= 3000 and < 4000 => "Sorcerer",
                    >= 4000 and < 5000 => "Summoner",
                    >= 5000 and < 6000 => "Druid",
                    >= 6000 and < 7000 => "Amazon",
                    _ => "Shared"
                };

                snapshot.PassiveNodes.Add(new PassiveNodeEntry
                {
                    Id = node.Id,
                    Class = className,
                    Name = node.Name,
                    Description = node.Description,
                    NodeType = node.Type.ToString(),
                    GridX = node.GridCoord.X,
                    GridY = node.GridCoord.Y,
                    ConnectedNodeIds = new List<int>(node.ConnectedNodes)
                });
            }

            string exportDir = @"C:\Users\Blogg\OneDrive\Documents\Warped Atlas Balancing Data Science\Balance Lab";
            Directory.CreateDirectory(exportDir);
            string outPath = Path.Combine(exportDir, "WarpedAtlas_BalanceSchema.json");

            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(outPath, JsonSerializer.Serialize(snapshot, options));

            caller.Reply($"Exported {snapshot.Weapons.Count} weapons, {snapshot.Armor.Count} armor, {snapshot.Encounters.Count} encounters, and {snapshot.PassiveNodes.Count} passive nodes to:", Color.LightGreen);
            caller.Reply(outPath, Color.Gold);
        }

        private static void AddWeaponIfValid(BalanceSchemaSnapshot snapshot, Item item, bool isMod)
        {
            string arch = item.DamageType == ModContent.GetInstance<BarbarianDamageClass>() ? "Barbarian"
                : item.DamageType == ModContent.GetInstance<SpellbladeDamageClass>() ? "Spellblade"
                : item.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>() ? "Druid"
                : item.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>() ? "Amazon"
                : item.DamageType.CountsAsClass(DamageClass.Melee) ? "Warrior"
                : item.DamageType.CountsAsClass(DamageClass.Ranged) ? "Ranger"
                : item.DamageType.CountsAsClass(DamageClass.Magic) ? "Sorcerer"
                : item.DamageType.CountsAsClass(DamageClass.Summon) ? "Summoner"
                : "Generic";

            int suggestedTier = Math.Clamp(item.rare + 1, 1, 14);
            snapshot.Weapons.Add(new WeaponEntry
            {
                Id = isMod ? item.ModItem.Name : $"Vanilla_{item.type}",
                Name = item.Name,
                Archetype = arch,
                Damage = item.damage,
                UseTime = Math.Max(4, item.useTime),
                Crit = item.crit,
                Rarity = item.rare,
                SuggestedTier = suggestedTier,
                IsModItem = isMod,
                IsMightyWeapon = item.ModItem is IMightyWeapon
            });
        }

        private static void AddArmorIfValid(BalanceSchemaSnapshot snapshot, Item item, bool isMod)
        {
            string slot = item.headSlot >= 0 ? "Head" : (item.bodySlot >= 0 ? "Body" : "Legs");
            string setId = item.ModItem is IEndgameSetPiece setPiece ? setPiece.SetId : "";

            snapshot.Armor.Add(new ArmorEntry
            {
                Id = isMod ? item.ModItem.Name : $"Vanilla_{item.type}",
                Name = item.Name,
                Slot = slot,
                Defense = item.defense,
                Rarity = item.rare,
                SetId = setId,
                IsModItem = isMod
            });
        }

        private static void AddEncounter(
            BalanceSchemaSnapshot snapshot,
            string id,
            string activity,
            string name,
            int tier,
            int baseLife,
            int baseDamage,
            int baseDefense,
            float intervalSec,
            float telegraphRatio,
            float esDrain,
            float wardDrain,
            float interruptPct,
            int survivalSecs)
        {
            snapshot.Encounters.Add(new EncounterEntry
            {
                EncounterId = id,
                Activity = activity,
                Name = name,
                EffectiveTier = tier,
                MonsterLevel = EndgameScalingMath.GetMonsterLevel(tier, 1),
                ScaledLife = Math.Clamp((int)(baseLife * EndgameScalingMath.GetHealthMultiplier(tier)), 450, 9500000),
                ScaledDamage = Math.Clamp((int)(baseDamage * EndgameScalingMath.GetDamageMultiplier(tier)), 28, 980),
                ScaledDefense = baseDefense + EndgameScalingMath.GetDefenseBonus(tier),
                AttackIntervalSec = intervalSec,
                TelegraphRatio = telegraphRatio,
                EsDrainPct = esDrain,
                WardDrainPct = wardDrain,
                InterruptBurstPct = interruptPct,
                SurvivalWinSeconds = survivalSecs
            });
        }
    }
}