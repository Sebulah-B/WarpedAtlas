using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Items.Sets;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Items.Crafting
{
    public enum HeartStoneAspect
    {
        Fury = 0,       // Tepeyollotl: Damage & Armor Pen
        Aegis = 1,      // Itztli: Max Energy Shield & Defense
        Precision = 2,  // Mixcoatl: Crit Chance & Armor Pen
        Gales = 3,      // Ehecatl: Attack Speed, Move Speed & Evasion
        Pyre = 4,       // Xiuhtecuhtli: Max Mana, Mana Regen & Imbuement Power
        Swarm = 5,      // Xochiquetzal: Max Spirit Ward, Minion Capacity & Summon/Primal Dmg
        Blood = 6,      // Mictlantecuhtli: Max Life, Life Regen & Endurance
        Thunder = 7     // Tlaloc: Armor Pen, Crit & Seal Duration
    }

    public enum HeartStoneTier
    {
        Dormant = 1,    // Acts 1-3
        Awakened = 2,   // Acts 4-8
        Sovereign = 3   // Endgame T9+ & 3-4 Stack Reliquaries
    }

    public class HeartStoneSpec
    {
        public HeartStoneAspect Aspect { get; init; }
        public string AspectTitle { get; init; }
        public string DeityName { get; init; }
        public string MimicTraitSummary { get; init; }
        public Color AccentColor { get; init; }
        public int BaseIconItemId { get; init; }
    }

    public static class HeartStoneRegistry
    {
        public static readonly HeartStoneSpec[] Specs =
        {
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Fury,
                AspectTitle = "of Fury",
                DeityName = "Tepeyollotl",
                MimicTraitSummary = "Hasted leaps & molten fireballs on impact",
                AccentColor = new Color(255, 115, 65),
                BaseIconItemId = ItemID.Ruby
            },
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Aegis,
                AspectTitle = "of the Aegis",
                DeityName = "Itztli",
                MimicTraitSummary = "Recharging Energy Shield shell & frost bolts",
                AccentColor = new Color(95, 225, 255),
                BaseIconItemId = ItemID.Sapphire
            },
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Precision,
                AspectTitle = "of Precision",
                DeityName = "Mixcoatl",
                MimicTraitSummary = "Rapid lunges inflicting Bleeding & Ichor",
                AccentColor = new Color(255, 215, 85),
                BaseIconItemId = ItemID.Topaz
            },
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Gales,
                AspectTitle = "of Gales",
                DeityName = "Ehecatl",
                MimicTraitSummary = "High speed & periodic knockback wind-novas",
                AccentColor = new Color(115, 255, 195),
                BaseIconItemId = ItemID.Emerald
            },
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Pyre,
                AspectTitle = "of the Pyre",
                DeityName = "Xiuhtecuhtli",
                MimicTraitSummary = "Burning ember trails & radial solar fireballs",
                AccentColor = new Color(255, 155, 55),
                BaseIconItemId = ItemID.Amber
            },
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Swarm,
                AspectTitle = "of the Swarm",
                DeityName = "Xochiquetzal",
                MimicTraitSummary = "Drains Spirit Ward & summons sacrificial spirits",
                AccentColor = new Color(155, 245, 115),
                BaseIconItemId = ItemID.JungleSpores
            },
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Blood,
                AspectTitle = "of Blood",
                DeityName = "Mictlantecuhtli",
                MimicTraitSummary = "Regenerates life & erupts in a crimson nova at 50% HP",
                AccentColor = new Color(235, 75, 95),
                BaseIconItemId = ItemID.LifeCrystal
            },
            new HeartStoneSpec
            {
                Aspect = HeartStoneAspect.Thunder,
                AspectTitle = "of Thunder",
                DeityName = "Tlaloc",
                MimicTraitSummary = "Calls down telegraphed vertical lightning bolts",
                AccentColor = new Color(165, 145, 255),
                BaseIconItemId = ItemID.Amethyst
            }
        };

        public static readonly Dictionary<string, Affix> SignatureAffixTemplates = new();
        private static bool _templatesInitialized;

        public static HeartStoneSpec GetSpec(HeartStoneAspect aspect) => Specs[(int)aspect];

        public static string GetTierPrefix(HeartStoneTier tier) => tier switch
        {
            HeartStoneTier.Dormant => "Dormant",
            HeartStoneTier.Awakened => "Awakened",
            _ => "Sovereign"
        };

        public static string GetItemClassName(HeartStoneAspect aspect, HeartStoneTier tier)
        {
            string suffix = aspect switch
            {
                HeartStoneAspect.Fury => "OfFury",
                HeartStoneAspect.Aegis => "OfTheAegis",
                HeartStoneAspect.Precision => "OfPrecision",
                HeartStoneAspect.Gales => "OfGales",
                HeartStoneAspect.Pyre => "OfThePyre",
                HeartStoneAspect.Swarm => "OfTheSwarm",
                HeartStoneAspect.Blood => "OfBlood",
                HeartStoneAspect.Thunder => "OfThunder",
                _ => "OfFury"
            };
            return $"{GetTierPrefix(tier)}HeartStone{suffix}";
        }

        public static int ResolveItemType(HeartStoneAspect aspect, HeartStoneTier tier)
        {
            string className = GetItemClassName(aspect, tier);
            return ModContent.TryFind("WarpedAtlas", className, out ModItem item) ? item.Type : 0;
        }

        public static void EnsureTemplatesRegistered()
        {
            if (_templatesInitialized)
                return;

            _templatesInitialized = true;
            SignatureAffixTemplates.Clear();

            string[] slots = { "Weapon", "Armor", "Accessory", "Seal" };
            foreach (HeartStoneTier tier in Enum.GetValues<HeartStoneTier>())
            {
                foreach (HeartStoneAspect aspect in Enum.GetValues<HeartStoneAspect>())
                {
                    foreach (string slot in slots)
                    {
                        Affix template = BuildTemplate(aspect, tier, slot, "Generic");
                        SignatureAffixTemplates[template.Name] = template;
                    }
                }
            }
        }

        public static Affix FindSignatureAffix(string name)
        {
            EnsureTemplatesRegistered();
            if (SignatureAffixTemplates.TryGetValue(name, out Affix affix))
                return affix;

            // Seamlessly migrates existing items saved with legacy "[Slot]" tags
            string[] legacyTags = { " [Weapon]", " [Armor]", " [Accessory]", " [Seal]" };
            foreach (string tag in legacyTags)
            {
                if (name.EndsWith(tag))
                {
                    string slot = tag.Trim().Trim('[', ']');
                    foreach (HeartStoneTier tier in Enum.GetValues<HeartStoneTier>())
                    {
                        foreach (HeartStoneAspect aspect in Enum.GetValues<HeartStoneAspect>())
                        {
                            string legacyPrefix = $"{GetTierPrefix(tier)} {GetSpec(aspect).DeityName}'s {tag.Trim()}";
                            if (name == legacyPrefix)
                            {
                                return BuildTemplate(aspect, tier, slot, "Generic");
                            }
                        }
                    }
                }
            }

            return null;
        }

        public static string ResolveSlotCategory(Item item)
        {
            if (item == null || item.IsAir) return "Weapon";
            if (item.ModItem is ISpellbladeSeal) return "Seal";
            if (item.accessory) return "Accessory";
            if (item.defense > 0) return "Armor";
            return "Weapon";
        }

        public static string ResolveStatClassForItem(Item item, Player player)
        {
            if (item == null || item.IsAir)
                return "Generic";

            if (item.ModItem is ISpellbladeSeal || item.ModItem is ISpellbladeCampaignGear || item.ModItem is RunicCovenantSetPiece)
                return "Spellblade";

            if (!item.accessory && item.defense == 0 && item.damage > 0)
            {
                if (item.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>()) return "Primal";
                if (item.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>()) return "Spear";
                if (item.DamageType == ModContent.GetInstance<SpellbladeDamageClass>()) return "Spellblade";
                if (item.DamageType == ModContent.GetInstance<BarbarianDamageClass>()) return "Barbarian";
                if (item.DamageType.CountsAsClass(DamageClass.Melee)) return "Melee";
                if (item.DamageType.CountsAsClass(DamageClass.Ranged)) return "Ranged";
                if (item.DamageType.CountsAsClass(DamageClass.Magic)) return "Magic";
                if (item.DamageType.CountsAsClass(DamageClass.Summon)) return "Summon";
            }

            if (player != null && player.active)
            {
                return player.GetModPlayer<AtlasProgressionPlayer>().ChosenClass switch
                {
                    "Warrior" => "Melee",
                    "Ranger" => "Ranged",
                    "Sorcerer" => "Magic",
                    "Summoner" => "Summon",
                    "Druid" => "Primal",
                    "Amazon" => "Spear",
                    "Spellblade" => "Spellblade",
                    "Barbarian" => "Barbarian",
                    _ => "Generic"
                };
            }

            return "Generic";
        }

        public static Affix CreateRolledSignatureAffix(HeartStoneAspect aspect, HeartStoneTier tier, Item targetItem, Player player)
        {
            EnsureTemplatesRegistered();
            string slot = ResolveSlotCategory(targetItem);
            string statClass = ResolveStatClassForItem(targetItem, player);
            Affix affix = BuildTemplate(aspect, tier, slot, statClass);
            affix.RollValues();
            return affix;
        }

        public static string DescribeSlotOutcome(HeartStoneAspect aspect, HeartStoneTier tier, string slot)
        {
            Affix sample = BuildTemplate(aspect, tier, slot, "Generic");
            List<string> parts = new();

            if (sample.MaxDamage > 0) parts.Add($"+{(int)(sample.MinDamage * 100)}-{(int)(sample.MaxDamage * 100)}% Damage");
            if (sample.MaxSpeed > 0) parts.Add($"+{(int)(sample.MinSpeed * 100)}-{(int)(sample.MaxSpeed * 100)}% Attack Speed");
            if (sample.MaxCrit > 0) parts.Add($"+{sample.MinCrit}-{sample.MaxCrit}% Crit");
            if (sample.MaxDefense > 0) parts.Add($"+{sample.MinDefense}-{sample.MaxDefense} Defense");
            if (sample.MaxMoveSpeed > 0) parts.Add($"+{(int)(sample.MinMoveSpeed * 100)}-{(int)(sample.MaxMoveSpeed * 100)}% Move Speed");
            if (sample.MaxEvasion > 0) parts.Add($"+{(int)(sample.MinEvasion * 100)}-{(int)(sample.MaxEvasion * 100)}% Evasion");
            if (sample.MaxEnergyShield > 0) parts.Add($"+{sample.MinEnergyShield}-{sample.MaxEnergyShield} Max ES");
            if (sample.MaxWard > 0) parts.Add($"+{sample.MinWard}-{sample.MaxWard} Max Ward");
            if (sample.MaxMana > 0) parts.Add($"+{sample.MinMana}-{sample.MaxMana} Max Mana");
            if (sample.MaxManaRegen > 0) parts.Add($"+{sample.MinManaRegen}-{sample.MaxManaRegen} Mana Regen");
            if (sample.MaxLife > 0) parts.Add($"+{sample.MinLife}-{sample.MaxLife} Max Life");
            if (sample.MaxLifeRegen > 0) parts.Add($"+{sample.MinLifeRegen}-{sample.MaxLifeRegen} Life Regen");
            if (sample.MaxEndurance > 0) parts.Add($"+{(int)(sample.MinEndurance * 100)}-{(int)(sample.MaxEndurance * 100)}% Endurance");
            if (sample.MaxArmorPen > 0) parts.Add($"+{sample.MinArmorPen}-{sample.MaxArmorPen} Armor Pen");
            if (sample.MaxMinions > 0) parts.Add($"+{sample.MinMinions} Max Minions");
            if (sample.MaxImbuementPower > 0) parts.Add($"+{(int)(sample.MinImbuementPower * 100)}-{(int)(sample.MaxImbuementPower * 100)}% Imbuement Power");
            if (sample.MaxSealDuration > 0) parts.Add($"+{(int)(sample.MinSealDuration * 100)}-{(int)(sample.MaxSealDuration * 100)}% Seal Duration");

            return string.Join(", ", parts);
        }

        private static string GetSlotEpithet(HeartStoneAspect aspect, string slot)
        {
            return aspect switch
            {
                HeartStoneAspect.Fury => slot switch
                {
                    "Weapon" => "Tepeyollotl's",
                    "Armor" => "Jaguar-Sworn",
                    "Accessory" => "Heart-Render's",
                    _ => "War-Oath"
                },
                HeartStoneAspect.Aegis => slot switch
                {
                    "Weapon" => "Itztli's",
                    "Armor" => "Obsidian-Ward",
                    "Accessory" => "Frost-Bastion",
                    _ => "Aegis-Oath"
                },
                HeartStoneAspect.Precision => slot switch
                {
                    "Weapon" => "Mixcoatl's",
                    "Armor" => "Star-Hunter's",
                    "Accessory" => "Cloud-Serpent's",
                    _ => "Seeker-Oath"
                },
                HeartStoneAspect.Gales => slot switch
                {
                    "Weapon" => "Ehecatl's",
                    "Armor" => "Wind-Walker's",
                    "Accessory" => "Tempest-Borne",
                    _ => "Gale-Oath"
                },
                HeartStoneAspect.Pyre => slot switch
                {
                    "Weapon" => "Xiuhtecuhtli's",
                    "Armor" => "Hearth-Forged",
                    "Accessory" => "Cinder-Soul",
                    _ => "Pyre-Oath"
                },
                HeartStoneAspect.Swarm => slot switch
                {
                    "Weapon" => "Xochiquetzal's",
                    "Armor" => "Bloom-Woven",
                    "Accessory" => "Verdant-Pack",
                    _ => "Grove-Oath"
                },
                HeartStoneAspect.Blood => slot switch
                {
                    "Weapon" => "Mictlantecuhtli's",
                    "Armor" => "Bone-Bound",
                    "Accessory" => "Death-Sworn",
                    _ => "Blood-Oath"
                },
                _ => slot switch // HeartStoneAspect.Thunder
                {
                    "Weapon" => "Tlaloc's",
                    "Armor" => "Storm-Plated",
                    "Accessory" => "Sky-Conduit",
                    _ => "Thunder-Oath"
                }
            };
        }

        private static Affix BuildTemplate(HeartStoneAspect aspect, HeartStoneTier tier, string slot, string statClass)
        {
            int t = (int)tier; // 1 = Dormant, 2 = Awakened, 3 = Sovereign
            string prefixName = $"{GetTierPrefix(tier)} {GetSlotEpithet(aspect, slot)}";

            return aspect switch
            {
                HeartStoneAspect.Fury => slot switch
                {
                    "Weapon" => new Affix(prefixName, "Prefix",
                        minDmg: 0.14f + t * 0.06f, maxDmg: 0.20f + t * 0.08f,
                        minPen: 2 + t * 2, maxPen: 4 + t * 3,
                        statClass: statClass),
                    "Armor" => new Affix(prefixName, "Prefix",
                        minDmg: 0.06f + t * 0.03f, maxDmg: 0.10f + t * 0.04f,
                        minPen: 2 + t * 2, maxPen: 4 + t * 2,
                        statClass: statClass),
                    "Accessory" => new Affix(prefixName, "Prefix",
                        minDmg: 0.08f + t * 0.04f, maxDmg: 0.13f + t * 0.05f,
                        minPen: 2 + t * 2, maxPen: 4 + t * 2,
                        statClass: statClass),
                    _ => new Affix(prefixName, "Prefix",
                        minDmg: 0.10f + t * 0.04f, maxDmg: 0.15f + t * 0.05f,
                        minPen: 3 + t * 2, maxPen: 5 + t * 3,
                        statClass: "Spellblade")
                },

                HeartStoneAspect.Aegis => slot switch
                {
                    "Weapon" => new Affix(prefixName, "Prefix",
                        minDef: 2 + t * 2, maxDef: 4 + t * 2,
                        minEs: 15 + t * 15, maxEs: 25 + t * 20,
                        statClass: statClass),
                    "Armor" => new Affix(prefixName, "Prefix",
                        minDef: 4 + t * 3, maxDef: 7 + t * 4,
                        minEs: 25 + t * 20, maxEs: 40 + t * 25,
                        statClass: statClass),
                    "Accessory" => new Affix(prefixName, "Prefix",
                        minDef: 3 + t * 2, maxDef: 5 + t * 3,
                        minEs: 20 + t * 18, maxEs: 35 + t * 22,
                        statClass: statClass),
                    _ => new Affix(prefixName, "Prefix",
                        minDef: 3 + t * 2, maxDef: 6 + t * 3,
                        minEs: 25 + t * 20, maxEs: 40 + t * 25,
                        statClass: "Spellblade")
                },

                HeartStoneAspect.Precision => slot switch
                {
                    "Weapon" => new Affix(prefixName, "Prefix",
                        minCrit: 8 + t * 4, maxCrit: 12 + t * 5,
                        minPen: 3 + t * 3, maxPen: 6 + t * 4,
                        statClass: statClass),
                    "Armor" => new Affix(prefixName, "Prefix",
                        minCrit: 4 + t * 3, maxCrit: 7 + t * 3,
                        minPen: 3 + t * 2, maxPen: 5 + t * 3,
                        statClass: statClass),
                    "Accessory" => new Affix(prefixName, "Prefix",
                        minCrit: 5 + t * 3, maxCrit: 8 + t * 4,
                        minPen: 3 + t * 2, maxPen: 6 + t * 3,
                        statClass: statClass),
                    _ => new Affix(prefixName, "Prefix",
                        minCrit: 6 + t * 4, maxCrit: 10 + t * 5,
                        minPen: 4 + t * 3, maxPen: 7 + t * 4,
                        statClass: "Spellblade")
                },

                HeartStoneAspect.Gales => slot switch
                {
                    "Weapon" => new Affix(prefixName, "Prefix",
                        minSpd: 0.10f + t * 0.04f, maxSpd: 0.15f + t * 0.05f,
                        minMove: 0.04f + t * 0.02f, maxMove: 0.07f + t * 0.03f,
                        statClass: statClass),
                    "Armor" => new Affix(prefixName, "Prefix",
                        minMove: 0.06f + t * 0.03f, maxMove: 0.10f + t * 0.04f,
                        minEva: 0.02f + t * 0.02f, maxEva: 0.04f + t * 0.02f,
                        statClass: statClass),
                    "Accessory" => new Affix(prefixName, "Prefix",
                        minMove: 0.07f + t * 0.03f, maxMove: 0.12f + t * 0.04f,
                        minEva: 0.02f + t * 0.02f, maxEva: 0.04f + t * 0.02f,
                        statClass: statClass),
                    _ => new Affix(prefixName, "Prefix",
                        minSpd: 0.08f + t * 0.04f, maxSpd: 0.14f + t * 0.05f,
                        minMove: 0.05f + t * 0.03f, maxMove: 0.09f + t * 0.03f,
                        statClass: "Spellblade")
                },

                HeartStoneAspect.Pyre => slot switch
                {
                    "Weapon" => new Affix(prefixName, "Prefix",
                        minMana: 15 + t * 10, maxMana: 25 + t * 15,
                        statClass: statClass,
                        minImbue: 0.10f + t * 0.06f, maxImbue: 0.16f + t * 0.08f),
                    "Armor" => new Affix(prefixName, "Prefix",
                        minMana: 20 + t * 15, maxMana: 35 + t * 20,
                        minManaRegen: 1 + t, maxManaRegen: 2 + t * 2,
                        statClass: statClass),
                    "Accessory" => new Affix(prefixName, "Prefix",
                        minMana: 15 + t * 12, maxMana: 30 + t * 15,
                        minManaRegen: 1 + t, maxManaRegen: 3 + t,
                        statClass: statClass,
                        minImbue: 0.08f + t * 0.05f, maxImbue: 0.14f + t * 0.06f),
                    _ => new Affix(prefixName, "Prefix",
                        minMana: 20 + t * 15, maxMana: 35 + t * 20,
                        statClass: "Spellblade",
                        minImbue: 0.12f + t * 0.06f, maxImbue: 0.18f + t * 0.08f)
                },

                HeartStoneAspect.Swarm => slot switch
                {
                    "Accessory" => new Affix(prefixName, "Prefix",
                        minWard: 15 + t * 12, maxWard: 25 + t * 18,
                        minMinions: 1, maxMinions: 1,
                        statClass: statClass),
                    _ => new Affix(prefixName, "Prefix",
                        minDmg: 0.08f + t * 0.04f, maxDmg: 0.14f + t * 0.05f,
                        minWard: 20 + t * 15, maxWard: 35 + t * 20,
                        statClass: statClass)
                },

                HeartStoneAspect.Blood => slot switch
                {
                    "Armor" => new Affix(prefixName, "Prefix",
                        minLife: 20 + t * 15, maxLife: 35 + t * 20,
                        minLifeRegen: 1 + t, maxLifeRegen: 2 + t,
                        minEnd: 0.01f + t * 0.01f, maxEnd: 0.02f + t * 0.015f,
                        statClass: statClass),
                    _ => new Affix(prefixName, "Prefix",
                        minLife: 15 + t * 12, maxLife: 28 + t * 16,
                        minLifeRegen: 1 + t, maxLifeRegen: 2 + t,
                        minEnd: 0.01f + t * 0.01f, maxEnd: 0.02f + t * 0.01f,
                        statClass: statClass)
                },

                _ => slot switch // HeartStoneAspect.Thunder
                {
                    "Seal" => new Affix(prefixName, "Prefix",
                        minPen: 4 + t * 3, maxPen: 7 + t * 4,
                        statClass: "Spellblade",
                        minSealDur: 0.15f + t * 0.08f, maxSealDur: 0.25f + t * 0.10f),
                    _ => new Affix(prefixName, "Prefix",
                        minDmg: 0.07f + t * 0.03f, maxDmg: 0.12f + t * 0.04f,
                        minPen: 4 + t * 3, maxPen: 7 + t * 4,
                        statClass: statClass)
                }
            };
        }
    }

    public abstract class HeartStoneItem : ModItem
    {
        public abstract HeartStoneAspect Aspect { get; }
        public abstract HeartStoneTier Tier { get; }

        public override string Texture => "Terraria/Images/Item_" + HeartStoneRegistry.GetSpec(Aspect).BaseIconItemId;

        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 24;
            Item.maxStack = 9999;
            Item.consumable = true;

            HeartStoneSpec spec = HeartStoneRegistry.GetSpec(Aspect);
            Item.color = Tier switch
            {
                HeartStoneTier.Dormant => Color.Lerp(spec.AccentColor, Color.White, 0.35f),
                HeartStoneTier.Awakened => spec.AccentColor,
                _ => Color.Lerp(spec.AccentColor, Color.Gold, 0.35f)
            };

            Item.rare = Tier switch
            {
                HeartStoneTier.Dormant => ItemRarityID.Orange,
                HeartStoneTier.Awakened => ItemRarityID.Pink,
                _ => ItemRarityID.Red
            };

            Item.value = Tier switch
            {
                HeartStoneTier.Dormant => Item.sellPrice(gold: 1, silver: 50),
                HeartStoneTier.Awakened => Item.sellPrice(gold: 4),
                _ => Item.sellPrice(gold: 9)
            };
        }

        public override bool CanRightClick()
        {
            return AtlasGlobalItem.CanModifyAffixes(Main.mouseItem);
        }

        public override void RightClick(Player player)
        {
            Item target = Main.mouseItem;
            var globalItem = target.GetGlobalItem<AtlasGlobalItem>();

            globalItem.Prefixes.Clear();
            globalItem.Suffixes.Clear();
            globalItem.CurrentTier = ItemTier.Rare;

            Affix signature = HeartStoneRegistry.CreateRolledSignatureAffix(Aspect, Tier, target, player);
            if (signature.Type == "Prefix")
                globalItem.Prefixes.Add(signature);
            else
                globalItem.Suffixes.Add(signature);

            var prePool = AtlasGlobalItem.GetPool(target, "Prefix");
            var sufPool = AtlasGlobalItem.GetPool(target, "Suffix");

            int extraPrefixes = Main.rand.Next(1, 3);
            int extraSuffixes = Main.rand.Next(1, 3);

            for (int i = 0; i < extraPrefixes && globalItem.Prefixes.Count < 3; i++)
            {
                var available = prePool.Where(p => !globalItem.Prefixes.Any(e => e.Name == p.Name)).ToList();
                if (available.Count > 0)
                    globalItem.Prefixes.Add(available[Main.rand.Next(available.Count)].CloneAndRoll());
            }

            for (int i = 0; i < extraSuffixes && globalItem.Suffixes.Count < 3; i++)
            {
                var available = sufPool.Where(s => !globalItem.Suffixes.Any(e => e.Name == s.Name)).ToList();
                if (available.Count > 0)
                    globalItem.Suffixes.Add(available[Main.rand.Next(available.Count)].CloneAndRoll());
            }

            HeartStoneSpec spec = HeartStoneRegistry.GetSpec(Aspect);
            SoundEngine.PlaySound(SoundID.Item37, player.Center);
            for (int d = 0; d < 18; d++)
            {
                Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.GoldFlame, Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-4f, 4f), 90, spec.AccentColor, 1.4f);
                dust.noGravity = true;
            }

            Main.NewText($"  [{spec.DeityName}'s Heart-Stone] Reforged {target.Name} to Rare with {signature.Name}!", spec.AccentColor);
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            HeartStoneSpec spec = HeartStoneRegistry.GetSpec(Aspect);
            string tierLabel = HeartStoneRegistry.GetTierPrefix(Tier);

            tooltips.Add(new TooltipLine(Mod, "HeartStoneHeader", $"[{tierLabel} Heart-Stone · Aspect of {spec.DeityName}]")
            {
                OverrideColor = spec.AccentColor
            });
            tooltips.Add(new TooltipLine(Mod, "HeartStoneRule", "Reforges a Normal, Magic, or Rare item to Rare with 1 guaranteed signature property:")
            {
                OverrideColor = Color.LightGray
            });

            if (AtlasGlobalItem.CanModifyAffixes(Main.mouseItem))
            {
                string activeSlot = HeartStoneRegistry.ResolveSlotCategory(Main.mouseItem);
                string preview = HeartStoneRegistry.DescribeSlotOutcome(Aspect, Tier, activeSlot);
                tooltips.Add(new TooltipLine(Mod, "HeartStoneCursorPreview", $"  Held {activeSlot}: {preview}")
                {
                    OverrideColor = new Color(130, 245, 155)
                });
            }
            else
            {
                tooltips.Add(new TooltipLine(Mod, "HeartStoneWep", $"  Weapon: {HeartStoneRegistry.DescribeSlotOutcome(Aspect, Tier, "Weapon")}") { OverrideColor = new Color(190, 210, 245) });
                tooltips.Add(new TooltipLine(Mod, "HeartStoneArm", $"  Armor: {HeartStoneRegistry.DescribeSlotOutcome(Aspect, Tier, "Armor")}") { OverrideColor = new Color(190, 210, 245) });
                tooltips.Add(new TooltipLine(Mod, "HeartStoneAcc", $"  Accessory: {HeartStoneRegistry.DescribeSlotOutcome(Aspect, Tier, "Accessory")}") { OverrideColor = new Color(190, 210, 245) });
                tooltips.Add(new TooltipLine(Mod, "HeartStoneSeal", $"  Runic Seal: {HeartStoneRegistry.DescribeSlotOutcome(Aspect, Tier, "Seal")}") { OverrideColor = new Color(190, 210, 245) });
            }

            tooltips.Add(new TooltipLine(Mod, "HeartStoneUse", "Right-Click while holding an un-tempered equipment piece on your cursor.")
            {
                OverrideColor = Color.Gold
            });
        }
    }

    #region 24 Heart-Stone Concrete Classes (3 Tiers x 8 Aspects)

    // 1. Fury (Tepeyollotl)
    public class DormantHeartStoneOfFury : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Fury; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfFury : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Fury; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfFury : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Fury; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    // 2. Aegis (Itztli)
    public class DormantHeartStoneOfTheAegis : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Aegis; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfTheAegis : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Aegis; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfTheAegis : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Aegis; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    // 3. Precision (Mixcoatl)
    public class DormantHeartStoneOfPrecision : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Precision; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfPrecision : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Precision; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfPrecision : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Precision; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    // 4. Gales (Ehecatl)
    public class DormantHeartStoneOfGales : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Gales; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfGales : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Gales; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfGales : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Gales; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    // 5. Pyre (Xiuhtecuhtli)
    public class DormantHeartStoneOfThePyre : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Pyre; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfThePyre : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Pyre; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfThePyre : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Pyre; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    // 6. Swarm (Xochiquetzal)
    public class DormantHeartStoneOfTheSwarm : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Swarm; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfTheSwarm : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Swarm; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfTheSwarm : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Swarm; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    // 7. Blood (Mictlantecuhtli)
    public class DormantHeartStoneOfBlood : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Blood; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfBlood : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Blood; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfBlood : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Blood; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    // 8. Thunder (Tlaloc)
    public class DormantHeartStoneOfThunder : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Thunder; public override HeartStoneTier Tier => HeartStoneTier.Dormant; }
    public class AwakenedHeartStoneOfThunder : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Thunder; public override HeartStoneTier Tier => HeartStoneTier.Awakened; }
    public class SovereignHeartStoneOfThunder : HeartStoneItem { public override HeartStoneAspect Aspect => HeartStoneAspect.Thunder; public override HeartStoneTier Tier => HeartStoneTier.Sovereign; }

    #endregion
}