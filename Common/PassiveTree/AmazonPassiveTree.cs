using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using static WarpedAtlas.Common.PassiveTree.PassiveTreeRegistry;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.PassiveTree
{
    public static class AmazonPassiveTree
    {
        public static void Build()
        {
            var spear = ModContent.GetInstance<AmazonSpearDamageClass>();

            int rootId = 6000;
            AddNode(
                rootId,
                "Amazon's Origin",
                "+6% Spear Damage, +4% Evasion",
                new Point(0, 0),
                ItemID.Javelin,
                NodeType.Origin,
                p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.04f,
                p => p.GetDamage(spear) += 0.06f
            );

            int id = 6001;

            int[] spearDmgIcons = { ItemID.Javelin, ItemID.BoneJavelin, ItemID.Spear, ItemID.RangerEmblem };
            int[] speedIcons = { ItemID.FeralClaws, ItemID.ThunderSpear, ItemID.Trident };
            int[] critIcons = { ItemID.RifleScope, ItemID.SniperScope, ItemID.ReconScope };
            int[] penIcons = { ItemID.SharkToothNecklace, ItemID.StingerNecklace, ItemID.Gungnir };
            int[] moveIcons = { ItemID.HermesBoots, ItemID.LightningBoots, ItemID.FrostsparkBoots };
            int[] evadeIcons = { ItemID.Tabi, ItemID.MasterNinjaGear, ItemID.NinjaHood };
            int[] defIcons = { ItemID.CobaltShield, ItemID.WormScarf, ItemID.IronskinPotion };
            int[] lifeIcons = { ItemID.LifeCrystal, ItemID.LifeFruit };

            // --- DIR 0: IMPALE & RUPTURE (NORTH) ---
            int t0 = BuildClassBranch(rootId, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+3% Impale & Rupture Damage", R1BaseIcons = spearDmgIcons, R1BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusImpaleDamage += 0.03f,
                R1LeftName = "+2% Spear Damage", R1LeftIcons = spearDmgIcons, R1LeftStats = p => p.GetDamage(spear) += 0.02f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Barbed Shafts", MinorKeyDesc = "+20% Impale DoT & Rupture Damage.", MinorKeyIcon = ItemID.BoneJavelin, MinorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusImpaleDamage += 0.20f,
                R2BaseName = "+3% Impale & Rupture Damage", R2BaseIcons = spearDmgIcons, R2BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusImpaleDamage += 0.03f,
                R2LeftName = "+2% Spear Damage", R2LeftIcons = spearDmgIcons, R2LeftStats = p => p.GetDamage(spear) += 0.02f,
                R2RightName = "+2 Armor Penetration", R2RightIcons = penIcons, R2RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MajorKeyName = "Serrated Rupture", MajorKeyDesc = "Impale Ruptures deal +45% damage and inflict Ichor armor shred.", MajorKeyIcon = ItemID.DayBreak, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_SerratedRupture = true
            });

            // Outer Fork 0: Boss Melter (Pinned Quarry)
            BuildClassBranch(t0, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+2% Spear Damage", R1BaseIcons = spearDmgIcons, R1BaseStats = p => p.GetDamage(spear) += 0.02f,
                R1LeftName = "+2 Armor Penetration", R1LeftIcons = penIcons, R1LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1RightName = "+2% Spear Damage", R1RightIcons = spearDmgIcons, R1RightStats = p => p.GetDamage(spear) += 0.02f,
                MinorKeyName = "Deep Skewering", MinorKeyDesc = "+15% Spear Damage, +10 Armor Penetration.", MinorKeyIcon = ItemID.Gungnir, MinorKeyStats = p => { p.GetDamage(spear) += 0.15f; p.GetArmorPenetration(DamageClass.Generic) += 10f; },
                R2BaseName = "+3% Impale & Rupture Damage", R2BaseIcons = spearDmgIcons, R2BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusImpaleDamage += 0.03f,
                R2LeftName = "+2 Armor Penetration", R2LeftIcons = penIcons, R2LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2RightName = "+2% Spear Damage", R2RightIcons = spearDmgIcons, R2RightStats = p => p.GetDamage(spear) += 0.02f,
                MajorKeyName = "Pinned Quarry", MajorKeyDesc = "Spears no longer pierce, but deal +50% hit damage and detonate a focused shockburst on impact.", MajorKeyIcon = ItemID.ObsidianSwordfish, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_PinnedQuarry = true
            });

            // --- DIR 1: STORM & SPLIT (NORTHEAST — JAVAZON CLEAR) ---
            int t1 = BuildClassBranch(rootId, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+3% Storm Arc Damage", R1BaseIcons = speedIcons, R1BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusLightningArcDamage += 0.03f,
                R1LeftName = "+1% Spear Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(spear) += 1f,
                R1RightName = "+1% Spear Attack Speed", R1RightIcons = speedIcons, R1RightStats = p => p.GetAttackSpeed(spear) += 0.01f,
                MinorKeyName = "Static Tips", MinorKeyDesc = "+12% Spear Crit Chance, +20% Storm Arc Damage.", MinorKeyIcon = ItemID.ThunderSpear, MinorKeyStats = p => { p.GetCritChance(spear) += 12f; p.GetModPlayer<AmazonPassivePlayer>().BonusLightningArcDamage += 0.20f; },
                R2BaseName = "+3% Storm Arc Damage", R2BaseIcons = speedIcons, R2BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusLightningArcDamage += 0.03f,
                R2LeftName = "+1% Spear Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(spear) += 1f,
                R2RightName = "+1% Spear Attack Speed", R2RightIcons = speedIcons, R2RightStats = p => p.GetAttackSpeed(spear) += 0.01f,
                MajorKeyName = "Storm Fork", MajorKeyDesc = "Critical Spear strikes fork 2 crackling lightning arcs toward nearby foes.", MajorKeyIcon = ItemID.MagnetSphere, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_StormFork = true
            });

            // Outer Fork 1: Sky-Storm (Thunderhead)
            BuildClassBranch(t1, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+1% Spear Attack Speed", R1BaseIcons = speedIcons, R1BaseStats = p => p.GetAttackSpeed(spear) += 0.01f,
                R1LeftName = "+3% Storm Arc Damage", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusLightningArcDamage += 0.03f,
                R1RightName = "+1% Spear Attack Speed", R1RightIcons = speedIcons, R1RightStats = p => p.GetAttackSpeed(spear) += 0.01f,
                MinorKeyName = "Overcharged Javelins", MinorKeyDesc = "+15% Spear Attack Speed.", MinorKeyIcon = ItemID.FeralClaws, MinorKeyStats = p => p.GetAttackSpeed(spear) += 0.15f,
                R2BaseName = "+2% Spear Damage", R2BaseIcons = spearDmgIcons, R2BaseStats = p => p.GetDamage(spear) += 0.02f,
                R2LeftName = "+1% Spear Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(spear) += 1f,
                R2RightName = "+1% Spear Attack Speed", R2RightIcons = speedIcons, R2RightStats = p => p.GetAttackSpeed(spear) += 0.01f,
                MajorKeyName = "Thunderhead", MajorKeyDesc = "Every 4th Spear hit calls down a Sky-Thunderbolt scaling with Armor Penetration.", MajorKeyIcon = ItemID.NimbusRod, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_Thunderhead = true
            });

            // --- DIR 2: PIERCE & RICOCHET (EAST) ---
            int t2 = BuildClassBranch(rootId, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+2% Spear Velocity", R1BaseIcons = moveIcons, R1BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusSpearVelocity += 0.02f,
                R1LeftName = "+2% Spear Damage", R1LeftIcons = spearDmgIcons, R1LeftStats = p => p.GetDamage(spear) += 0.02f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Through-Line", MinorKeyDesc = "+1 Spear Pierce, +12% Spear Velocity.", MinorKeyIcon = ItemID.CobaltNaginata, MinorKeyStats = p => { var a = p.GetModPlayer<AmazonPassivePlayer>(); a.BonusSpearPierce += 1; a.BonusSpearVelocity += 0.12f; },
                R2BaseName = "+2% Spear Velocity", R2BaseIcons = moveIcons, R2BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusSpearVelocity += 0.02f,
                R2LeftName = "+2% Spear Damage", R2LeftIcons = spearDmgIcons, R2LeftStats = p => p.GetDamage(spear) += 0.02f,
                R2RightName = "+2 Armor Penetration", R2RightIcons = penIcons, R2RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MajorKeyName = "Momentum Skewer", MajorKeyDesc = "Spears gain +12% Final Damage for each enemy pierced.", MajorKeyIcon = ItemID.ChlorophytePartisan, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_MomentumSkewer = true
            });

            // Outer Fork 2: Dungeon Corridor Ricochet
            BuildClassBranch(t2, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+2 Armor Penetration", R1BaseIcons = penIcons, R1BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1LeftName = "+2% Spear Velocity", R1LeftIcons = moveIcons, R1LeftStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusSpearVelocity += 0.02f,
                R1RightName = "+2% Spear Damage", R1RightIcons = spearDmgIcons, R1RightStats = p => p.GetDamage(spear) += 0.02f,
                MinorKeyName = "Hardened Tips", MinorKeyDesc = "+1 Spear Pierce, +12 Armor Penetration.", MinorKeyIcon = ItemID.AdamantiteGlaive, MinorKeyStats = p => { p.GetModPlayer<AmazonPassivePlayer>().BonusSpearPierce += 1; p.GetArmorPenetration(DamageClass.Generic) += 12f; },
                R2BaseName = "+2% Spear Damage", R2BaseIcons = spearDmgIcons, R2BaseStats = p => p.GetDamage(spear) += 0.02f,
                R2LeftName = "+2 Armor Penetration", R2LeftIcons = penIcons, R2LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2RightName = "+2% Spear Damage", R2RightIcons = spearDmgIcons, R2RightStats = p => p.GetDamage(spear) += 0.02f,
                MajorKeyName = "Ricochet Mastery", MajorKeyDesc = "Spears bounce off walls and enemies up to 3 times (+15% dmg/bounce), -25% Attack Speed.", MajorKeyIcon = ItemID.DarkLance, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_RicochetMastery = true
            });

            // --- DIR 3: HORIZON LANCER (SOUTHEAST — LONG-RANGE SNIPER) ---
            int t3 = BuildClassBranch(rootId, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+2% Spear Velocity", R1BaseIcons = moveIcons, R1BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusSpearVelocity += 0.02f,
                R1LeftName = "+1% Spear Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(spear) += 1f,
                R1RightName = "+2% Spear Damage", R1RightIcons = spearDmgIcons, R1RightStats = p => p.GetDamage(spear) += 0.02f,
                MinorKeyName = "Eagle Eye", MinorKeyDesc = "+20% Spear Velocity, +10% Spear Crit Chance.", MinorKeyIcon = ItemID.SniperScope, MinorKeyStats = p => { p.GetModPlayer<AmazonPassivePlayer>().BonusSpearVelocity += 0.20f; p.GetCritChance(spear) += 10f; },
                R2BaseName = "+2% Spear Velocity", R2BaseIcons = moveIcons, R2BaseStats = p => p.GetModPlayer<AmazonPassivePlayer>().BonusSpearVelocity += 0.02f,
                R2LeftName = "+1% Spear Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(spear) += 1f,
                R2RightName = "+2% Spear Damage", R2RightIcons = spearDmgIcons, R2RightStats = p => p.GetDamage(spear) += 0.02f,
                MajorKeyName = "Far Shot", MajorKeyDesc = "Spears gain up to +35% Final Damage based on flight distance.", MajorKeyIcon = ItemID.ReconScope, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_FarShot = true
            });

            // Outer Fork 3: Horizon Lancer
            BuildClassBranch(t3, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+2% Spear Damage", R1BaseIcons = spearDmgIcons, R1BaseStats = p => p.GetDamage(spear) += 0.02f,
                R1LeftName = "+1% Spear Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(spear) += 1f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Longbow Stance", MinorKeyDesc = "+20% Spear Damage against enemies beyond 300px.", MinorKeyIcon = ItemID.RifleScope, MinorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_LongbowStance = true,
                R2BaseName = "+2% Spear Damage", R2BaseIcons = spearDmgIcons, R2BaseStats = p => p.GetDamage(spear) += 0.02f,
                R2LeftName = "+2 Armor Penetration", R2LeftIcons = penIcons, R2LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2RightName = "+1% Spear Crit Chance", R2RightIcons = critIcons, R2RightStats = p => p.GetCritChance(spear) += 1f,
                MajorKeyName = "Horizon Lancer", MajorKeyDesc = "Up to +60% Final Damage & +25 Armor Pen at long range; -25% Damage within 180px.", MajorKeyIcon = ItemID.NorthPole, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_HorizonLancer = true
            });

            // --- DIR 4: SKIRMISHER (SOUTH — CLOSE-QUARTERS BRAWLER) ---
            int t4 = BuildClassBranch(rootId, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+1% Flat Evasion", R1BaseIcons = evadeIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1LeftName = "+2% Movement Speed", R1LeftIcons = moveIcons, R1LeftStats = p => p.moveSpeed += 0.02f,
                R1RightName = "+10 Max Life", R1RightIcons = lifeIcons, R1RightStats = p => p.statLifeMax2 += 10,
                MinorKeyName = "Close Quarters", MinorKeyDesc = "+15% Spear Damage within 240px, +6% Evasion.", MinorKeyIcon = ItemID.Trident, MinorKeyStats = p => { p.GetModPlayer<AmazonPassivePlayer>().KS_CloseQuarters = true; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.06f; },
                R2BaseName = "+1% Flat Evasion", R2BaseIcons = evadeIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R2LeftName = "+2% Movement Speed", R2LeftIcons = moveIcons, R2LeftStats = p => p.moveSpeed += 0.02f,
                R2RightName = "+10 Max Life", R2RightIcons = lifeIcons, R2RightStats = p => p.statLifeMax2 += 10,
                MajorKeyName = "Point Blank", MajorKeyDesc = "+35% Spear Damage within 220px; -15% Damage beyond 450px.", MajorKeyIcon = ItemID.PalladiumPike, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_PointBlank = true
            });

            // Outer Fork 4: Skirmisher's Spear
            BuildClassBranch(t4, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+2% Movement Speed", R1BaseIcons = moveIcons, R1BaseStats = p => p.moveSpeed += 0.02f,
                R1LeftName = "+1% Flat Evasion", R1LeftIcons = evadeIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1RightName = "+10 Max Life", R1RightIcons = lifeIcons, R1RightStats = p => p.statLifeMax2 += 10,
                MinorKeyName = "Fleet Footwork", MinorKeyDesc = "+12% Movement Speed, +8% Evasion.", MinorKeyIcon = ItemID.LightningBoots, MinorKeyStats = p => { p.moveSpeed += 0.12f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f; },
                R2BaseName = "+2% Spear Damage", R2BaseIcons = spearDmgIcons, R2BaseStats = p => p.GetDamage(spear) += 0.02f,
                R2LeftName = "+1% Flat Evasion", R2LeftIcons = evadeIcons, R2LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R2RightName = "+2% Movement Speed", R2RightIcons = moveIcons, R2RightStats = p => p.moveSpeed += 0.02f,
                MajorKeyName = "Skirmisher's Spear", MajorKeyDesc = "+45% Final Damage within 220px and +15% Evasion while moving (overrides Horizon Lancer).", MajorKeyIcon = ItemID.MushroomSpear, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_SkirmishersSpear = true
            });

            // --- DIR 5: VALKYRIE'S AEGIS (SOUTHWEST — AERIAL EVASION & MOBILITY) ---
            int t5 = BuildClassBranch(rootId, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+1% Flat Evasion", R1BaseIcons = evadeIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1LeftName = "+2 Defense", R1LeftIcons = defIcons, R1LeftStats = p => p.statDefense += 2,
                R1RightName = "+1% Damage Reduction", R1RightIcons = defIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Winged Stride", MinorKeyDesc = "+8% Flat Evasion, +20% Jump Height.", MinorKeyIcon = ItemID.CreativeWings, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f; p.jumpSpeedBoost += 1.4f; },
                R2BaseName = "+1% Flat Evasion", R2BaseIcons = evadeIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R2LeftName = "+2 Defense", R2LeftIcons = defIcons, R2LeftStats = p => p.statDefense += 2,
                R2RightName = "+1% Damage Reduction", R2RightIcons = defIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Skyborne Huntress", MajorKeyDesc = "Throwing spears midair slows descent and grants +12% Flat Evasion while airborne.", MajorKeyIcon = ItemID.MasterNinjaGear, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_SkyborneHuntress = true
            });

            // Outer Fork 5: Valkyrie's Ascent
            BuildClassBranch(t5, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+2 Defense", R1BaseIcons = defIcons, R1BaseStats = p => p.statDefense += 2,
                R1LeftName = "+1% Flat Evasion", R1LeftIcons = evadeIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1RightName = "+1% Damage Reduction", R1RightIcons = defIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Aegis Plating", MinorKeyDesc = "+12 Defense, +8% Endurance.", MinorKeyIcon = ItemID.CobaltShield, MinorKeyStats = p => { p.statDefense += 12; p.endurance += 0.08f; },
                R2BaseName = "+2% Movement Speed", R2BaseIcons = moveIcons, R2BaseStats = p => p.moveSpeed += 0.02f,
                R2LeftName = "+10 Max Life", R2LeftIcons = lifeIcons, R2LeftStats = p => p.statLifeMax2 += 10,
                R2RightName = "+1% Damage Reduction", R2RightIcons = defIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Gale-Maiden's Ascent", MajorKeyDesc = "While airborne, gain +25% Spear Damage, +15% Endurance, and +10% Crit Chance.", MajorKeyIcon = ItemID.SunStone, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_ValkyriesAscent = true
            });

            // --- DIR 6: EVASIVE COUNTER (WEST — DODGE PUNISH) ---
            int t6 = BuildClassBranch(rootId, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+1% Flat Evasion", R1BaseIcons = evadeIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1LeftName = "+1% Spear Attack Speed", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetAttackSpeed(spear) += 0.01f,
                R1RightName = "+2% Movement Speed", R1RightIcons = moveIcons, R1RightStats = p => p.moveSpeed += 0.02f,
                MinorKeyName = "Sidestep", MinorKeyDesc = "+8% Flat Evasion, +10% Movement Speed.", MinorKeyIcon = ItemID.Tabi, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f; p.moveSpeed += 0.10f; },
                R2BaseName = "+1% Flat Evasion", R2BaseIcons = evadeIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R2LeftName = "+1% Spear Attack Speed", R2LeftIcons = speedIcons, R2LeftStats = p => p.GetAttackSpeed(spear) += 0.01f,
                R2RightName = "+2% Movement Speed", R2RightIcons = moveIcons, R2RightStats = p => p.moveSpeed += 0.02f,
                MajorKeyName = "Phantom Reflex", MajorKeyDesc = "Evading an attack grants 3s of +35% Spear Attack Speed and +20% Movement Speed.", MajorKeyIcon = ItemID.MasterNinjaGear, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_PhantomReflex = true
            });

            // Outer Fork 6: Lethal Counter
            BuildClassBranch(t6, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+1% Spear Crit Chance", R1BaseIcons = critIcons, R1BaseStats = p => p.GetCritChance(spear) += 1f,
                R1LeftName = "+1% Flat Evasion", R1LeftIcons = evadeIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1RightName = "+1% Spear Attack Speed", R1RightIcons = speedIcons, R1RightStats = p => p.GetAttackSpeed(spear) += 0.01f,
                MinorKeyName = "Keen Riposte", MinorKeyDesc = "+12% Spear Crit Chance, +8% Evasion.", MinorKeyIcon = ItemID.NinjaHood, MinorKeyStats = p => { p.GetCritChance(spear) += 12f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f; },
                R2BaseName = "+1% Flat Evasion", R2BaseIcons = evadeIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R2LeftName = "+1% Spear Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(spear) += 1f,
                R2RightName = "+2% Spear Damage", R2RightIcons = spearDmgIcons, R2RightStats = p => p.GetDamage(spear) += 0.02f,
                MajorKeyName = "Lethal Counter", MajorKeyDesc = "After evading an attack, your next 3 Spear hits are guaranteed Crits with +40% Crit Damage.", MajorKeyIcon = ItemID.PsychoKnife, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_LethalCounter = true
            });

            // --- DIR 7: EXECUTIONER & ARMOR SHRED (NORTHWEST) ---
            int t7 = BuildClassBranch(rootId, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+2 Armor Penetration", R1BaseIcons = penIcons, R1BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1LeftName = "+1% Spear Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(spear) += 1f,
                R1RightName = "+2% Spear Damage", R1RightIcons = spearDmgIcons, R1RightStats = p => p.GetDamage(spear) += 0.02f,
                MinorKeyName = "Bodkin Points", MinorKeyDesc = "+12 Armor Penetration, +10% Spear Crit Chance.", MinorKeyIcon = ItemID.SharpeningStation, MinorKeyStats = p => { p.GetArmorPenetration(DamageClass.Generic) += 12f; p.GetCritChance(spear) += 10f; },
                R2BaseName = "+2 Armor Penetration", R2BaseIcons = penIcons, R2BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2LeftName = "+1% Spear Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(spear) += 1f,
                R2RightName = "+2% Spear Damage", R2RightIcons = spearDmgIcons, R2RightStats = p => p.GetDamage(spear) += 0.02f,
                MajorKeyName = "Shatter Armor", MajorKeyDesc = "Spear Critical Strikes inflict Ichor and grant +15 Armor Penetration.", MajorKeyIcon = ItemID.StingerNecklace, MajorKeyStats = p => { p.GetModPlayer<AmazonPassivePlayer>().KS_ShatterArmor = true; p.GetArmorPenetration(DamageClass.Generic) += 15f; }
            });

            // Outer Fork 7: Exposed Flank -> Overpenetration (Armor-Sunder Boss Buster)
            BuildClassBranch(t7, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+2 Armor Penetration", R1BaseIcons = penIcons, R1BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1LeftName = "+1% Spear Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(spear) += 1f,
                R1RightName = "+2% Spear Damage", R1RightIcons = spearDmgIcons, R1RightStats = p => p.GetDamage(spear) += 0.02f,
                MinorKeyName = "Exposed Flank", MinorKeyDesc = "Spear hits apply Sundered for 4s (stacks up to 5x, stripping 4 enemy Defense per stack).", MinorKeyIcon = ItemID.AvengerEmblem, MinorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_ExposedFlank = true,
                R2BaseName = "+2 Armor Penetration", R2BaseIcons = penIcons, R2BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2LeftName = "+2% Spear Damage", R2LeftIcons = spearDmgIcons, R2LeftStats = p => p.GetDamage(spear) += 0.02f,
                R2RightName = "+1% Spear Crit Chance", R2RightIcons = critIcons, R2RightStats = p => p.GetCritChance(spear) += 1f,
                MajorKeyName = "Overpenetration", MajorKeyDesc = "Armor Penetration exceeding target Defense converts into +1.5% Final Spear Damage (max +60%) & +0.5% Crit Damage per point.", MajorKeyIcon = ItemID.DestroyerEmblem, MajorKeyStats = p => p.GetModPlayer<AmazonPassivePlayer>().KS_Overpenetration = true
            });
        }
    }
}