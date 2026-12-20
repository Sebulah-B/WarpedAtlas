using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using static WarpedAtlas.Common.PassiveTree.PassiveTreeRegistry;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.PassiveTree
{
    public static class DruidPassiveTree
    {
        public static void Build()
        {
            var primal = ModContent.GetInstance<DruidPrimalDamageClass>();

            int rootId = 5000;
            AddNode(
                rootId,
                "Druid's Origin",
                "+6% Primal Damage, +1 Max Minion",
                new Point(0, 0),
                ItemID.FeralClaws,
                NodeType.Origin,
                p => p.maxMinions += 1,
                p => p.GetDamage(primal) += 0.06f
            );

            int id = 5001;

            int[] clawIcons = { ItemID.FeralClaws, ItemID.BladedGlove, ItemID.MoonCharm };
            int[] bleedIcons = { ItemID.VampireKnives, ItemID.SharkToothNecklace, ItemID.CrimsonHeart };
            int[] packIcons = { ItemID.BewitchingTable, ItemID.NecromanticScroll, ItemID.PygmyNecklace };
            int[] bearIcons = { ItemID.GolemFist, ItemID.PaladinsShield, ItemID.WormScarf };
            int[] evadeIcons = { ItemID.Tabi, ItemID.MasterNinjaGear, ItemID.NinjaHood };
            int[] wardIcons = { ItemID.SpectreRobe, ItemID.Ectoplasm, ItemID.SpectreHood };
            int[] penIcons = { ItemID.StingerNecklace, ItemID.SharpeningStation };
            int[] lifeIcons = { ItemID.LifeCrystal, ItemID.LifeFruit };
            int[] moveIcons = { ItemID.HermesBoots, ItemID.LightningBoots };

            // --- DIR 0: FERAL RAMPAGE (NORTH — FRENZY MOMENTUM) ---
            int t0 = BuildClassBranch(rootId, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+1% Primal Attack Speed", R1BaseIcons = clawIcons, R1BaseStats = p => p.GetAttackSpeed(primal) += 0.01f,
                R1LeftName = "+2% Primal Damage", R1LeftIcons = clawIcons, R1LeftStats = p => p.GetDamage(primal) += 0.02f,
                R1RightName = "+2% Movement Speed", R1RightIcons = moveIcons, R1RightStats = p => p.moveSpeed += 0.02f,
                MinorKeyName = "Feral Momentum", MinorKeyDesc = "Consecutive Primal hits build Frenzy (up to 10 stacks: +3% Speed & +2.5% Dmg per stack).", MinorKeyIcon = ItemID.FeralClaws, MinorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_FeralMomentum = true,
                R2BaseName = "+1% Primal Attack Speed", R2BaseIcons = clawIcons, R2BaseStats = p => p.GetAttackSpeed(primal) += 0.01f,
                R2LeftName = "+2% Primal Damage", R2LeftIcons = clawIcons, R2LeftStats = p => p.GetDamage(primal) += 0.02f,
                R2RightName = "+2% Movement Speed", R2RightIcons = moveIcons, R2RightStats = p => p.moveSpeed += 0.02f,
                MajorKeyName = "Wild Surge", MajorKeyDesc = "+15% Primal Attack Speed, +10% Movement Speed.", MajorKeyIcon = ItemID.PowerGlove, MajorKeyStats = p => { p.GetAttackSpeed(primal) += 0.15f; p.moveSpeed += 0.10f; }
            });

            BuildClassBranch(t0, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+2% Primal Damage", R1BaseIcons = clawIcons, R1BaseStats = p => p.GetDamage(primal) += 0.02f,
                R1LeftName = "+1% Primal Attack Speed", R1LeftIcons = clawIcons, R1LeftStats = p => p.GetAttackSpeed(primal) += 0.01f,
                R1RightName = "+2% Claw Reach", R1RightIcons = clawIcons, R1RightStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.02f,
                MinorKeyName = "Savage Swipe", MinorKeyDesc = "+12% Claw Reach, +15% Primal Damage.", MinorKeyIcon = ItemID.BladedGlove, MinorKeyStats = p => { p.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.12f; p.GetDamage(primal) += 0.15f; },
                R2BaseName = "+2% Primal Damage", R2BaseIcons = clawIcons, R2BaseStats = p => p.GetDamage(primal) += 0.02f,
                R2LeftName = "+1% Primal Attack Speed", R2LeftIcons = clawIcons, R2LeftStats = p => p.GetAttackSpeed(primal) += 0.01f,
                R2RightName = "+2% Claw Reach", R2RightIcons = clawIcons, R2RightStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.02f,
                MajorKeyName = "Blood Frenzy", MajorKeyDesc = "At 10 Frenzy stacks: +35% Primal Damage & +25% Claw Reach, but -15% Endurance.", MajorKeyIcon = ItemID.MoonCharm, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_BloodFrenzy = true
            });

            // --- DIR 1: HEMORRHAGE (NORTHEAST — 5-STACK BLEED BURST) ---
            int t1 = BuildClassBranch(rootId, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+3% Hemorrhage Burst Damage", R1BaseIcons = bleedIcons, R1BaseStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusBleedBurstMult += 0.03f,
                R1LeftName = "+1% Primal Crit Chance", R1LeftIcons = bleedIcons, R1LeftStats = p => p.GetCritChance(primal) += 1f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Rending Claws", MinorKeyDesc = "Primal hits stack Hemorrhage; 5 stacks rupture enemies in a crimson AoE burst.", MinorKeyIcon = ItemID.VampireKnives, MinorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_RendingClaws = true,
                R2BaseName = "+3% Hemorrhage Burst Damage", R2BaseIcons = bleedIcons, R2BaseStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusBleedBurstMult += 0.03f,
                R2LeftName = "+1% Primal Crit Chance", R2LeftIcons = bleedIcons, R2LeftStats = p => p.GetCritChance(primal) += 1f,
                R2RightName = "+2 Armor Penetration", R2RightIcons = penIcons, R2RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MajorKeyName = "Arterial Tear", MajorKeyDesc = "+25% Hemorrhage Burst Damage, +10% Primal Crit Chance.", MajorKeyIcon = ItemID.CrimsonHeart, MajorKeyStats = p => { p.GetModPlayer<DruidPassivePlayer>().BonusBleedBurstMult += 0.25f; p.GetCritChance(primal) += 10f; }
            });

            BuildClassBranch(t1, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+3% Hemorrhage Burst Damage", R1BaseIcons = bleedIcons, R1BaseStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusBleedBurstMult += 0.03f,
                R1LeftName = "+2% Primal Damage", R1LeftIcons = clawIcons, R1LeftStats = p => p.GetDamage(primal) += 0.02f,
                R1RightName = "+1% Primal Crit Chance", R1RightIcons = bleedIcons, R1RightStats = p => p.GetCritChance(primal) += 1f,
                MinorKeyName = "Bloodthirst", MinorKeyDesc = "+15% Primal Damage, +10% Primal Crit Chance.", MinorKeyIcon = ItemID.SharkToothNecklace, MinorKeyStats = p => { p.GetDamage(primal) += 0.15f; p.GetCritChance(primal) += 10f; },
                R2BaseName = "+3% Hemorrhage Burst Damage", R2BaseIcons = bleedIcons, R2BaseStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusBleedBurstMult += 0.03f,
                R2LeftName = "+2% Primal Damage", R2LeftIcons = clawIcons, R2LeftStats = p => p.GetDamage(primal) += 0.02f,
                R2RightName = "+2 Armor Penetration", R2RightIcons = penIcons, R2RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MajorKeyName = "Exsanguinate", MajorKeyDesc = "5-stack Hemorrhage eruptions deal massive 260% AoE damage and restore 4% Max Life.", MajorKeyIcon = ItemID.BloodWater, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_Exsanguinate = true
            });

            // --- DIR 2: PACK ALPHA (EAST — MINION SYNERGY) ---
            int t2 = BuildClassBranch(rootId, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+2% Primal & Summon Damage", R1BaseIcons = packIcons, R1BaseStats = p => p.GetDamage(DamageClass.Summon) += 0.02f,
                R1LeftName = "+10 Max Spirit Ward", R1LeftIcons = wardIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R1RightName = "+1% Primal Crit Chance", R1RightIcons = clawIcons, R1RightStats = p => p.GetCritChance(primal) += 1f,
                MinorKeyName = "Call of the Pack", MinorKeyDesc = "+2 Max Minions.", MinorKeyIcon = ItemID.PygmyNecklace, MinorKeyStats = p => p.maxMinions += 2,
                R2BaseName = "+2% Primal & Summon Damage", R2BaseIcons = packIcons, R2BaseStats = p => p.GetDamage(DamageClass.Summon) += 0.02f,
                R2LeftName = "+10 Max Spirit Ward", R2LeftIcons = wardIcons, R2LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R2RightName = "+1% Primal Crit Chance", R2RightIcons = clawIcons, R2RightStats = p => p.GetCritChance(primal) += 1f,
                MajorKeyName = "Alpha's Command", MajorKeyDesc = "Each active minion grants you +3% Endurance and +6% Primal Damage.", MajorKeyIcon = ItemID.NecromanticScroll, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_AlphasCommand = true
            });

            BuildClassBranch(t2, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+2% Primal & Summon Damage", R1BaseIcons = packIcons, R1BaseStats = p => p.GetDamage(DamageClass.Summon) += 0.02f,
                R1LeftName = "+10 Max Spirit Ward", R1LeftIcons = wardIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R1RightName = "+2% Primal & Summon Damage", R1RightIcons = packIcons, R1RightStats = p => p.GetDamage(DamageClass.Summon) += 0.02f,
                MinorKeyName = "Den Mother", MinorKeyDesc = "+2 Max Minions, +40 Max Spirit Ward.", MinorKeyIcon = ItemID.BewitchingTable, MinorKeyStats = p => { p.maxMinions += 2; p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 40; },
                R2BaseName = "+2% Primal & Summon Damage", R2BaseIcons = packIcons, R2BaseStats = p => p.GetDamage(DamageClass.Summon) += 0.02f,
                R2LeftName = "+10 Max Spirit Ward", R2LeftIcons = wardIcons, R2LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R2RightName = "+2% Primal & Summon Damage", R2RightIcons = packIcons, R2RightStats = p => p.GetDamage(DamageClass.Summon) += 0.02f,
                MajorKeyName = "Pack Instinct", MajorKeyDesc = "Minion strikes restore Spirit Ward and grant you +15% Primal Crit Chance for 2s.", MajorKeyIcon = ItemID.HerculesBeetle, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_PackInstinct = true
            });

            // --- DIR 3: LONE BEAST (SOUTHEAST — SACRIFICE PACK FOR SOLO POWER) ---
            int t3 = BuildClassBranch(rootId, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+2% Primal Damage", R1BaseIcons = clawIcons, R1BaseStats = p => p.GetDamage(primal) += 0.02f,
                R1LeftName = "+10 Max Life", R1LeftIcons = lifeIcons, R1LeftStats = p => p.statLifeMax2 += 10,
                R1RightName = "+2% Claw Reach", R1RightIcons = clawIcons, R1RightStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.02f,
                MinorKeyName = "Solitary Hunter", MinorKeyDesc = "Sets Max Minions to 0. Grants +35% Primal Damage and +15% Max Life.", MinorKeyIcon = ItemID.StardustDragonStaff, MinorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_SolitaryHunter = true,
                R2BaseName = "+2% Primal Damage", R2BaseIcons = clawIcons, R2BaseStats = p => p.GetDamage(primal) += 0.02f,
                R2LeftName = "+10 Max Life", R2LeftIcons = lifeIcons, R2LeftStats = p => p.statLifeMax2 += 10,
                R2RightName = "+2% Claw Reach", R2RightIcons = clawIcons, R2RightStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.02f,
                MajorKeyName = "Unfettered Beast", MajorKeyDesc = "+15% Movement Speed, +15% Primal Attack Speed.", MajorKeyIcon = ItemID.LightningBoots, MajorKeyStats = p => { p.moveSpeed += 0.15f; p.GetAttackSpeed(primal) += 0.15f; }
            });

            BuildClassBranch(t3, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+2% Primal Damage", R1BaseIcons = clawIcons, R1BaseStats = p => p.GetDamage(primal) += 0.02f,
                R1LeftName = "+10 Max Life", R1LeftIcons = lifeIcons, R1LeftStats = p => p.statLifeMax2 += 10,
                R1RightName = "+2% Claw Reach", R1RightIcons = clawIcons, R1RightStats = p => p.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.02f,
                MinorKeyName = "Dire Stature", MinorKeyDesc = "+60 Max Life, +15% Claw Reach.", MinorKeyIcon = ItemID.LifeFruit, MinorKeyStats = p => { p.statLifeMax2 += 60; p.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.15f; },
                R2BaseName = "+2% Primal Damage", R2BaseIcons = clawIcons, R2BaseStats = p => p.GetDamage(primal) += 0.02f,
                R2LeftName = "+10 Max Life", R2LeftIcons = lifeIcons, R2LeftStats = p => p.statLifeMax2 += 10,
                R2RightName = "+2% Primal Damage", R2RightIcons = clawIcons, R2RightStats = p => p.GetDamage(primal) += 0.02f,
                MajorKeyName = "Apex Lycan", MajorKeyDesc = "While Max Minions is 0: +50% Primal Damage, +25% Claw Reach, and Knockback Immunity.", MajorKeyIcon = ItemID.CelestialShell, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_ApexLycan = true
            });

            // --- DIR 4: URSINE JUGGERNAUT (SOUTH — WEREBEAR & TOUGHNESS) ---
            int t4 = BuildClassBranch(rootId, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+10 Max Life", R1BaseIcons = lifeIcons, R1BaseStats = p => p.statLifeMax2 += 10,
                R1LeftName = "+2 Defense", R1LeftIcons = bearIcons, R1LeftStats = p => p.statDefense += 2,
                R1RightName = "+1% Damage Reduction", R1RightIcons = bearIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Thick Hide", MinorKeyDesc = "+40 Max Life, +10 Defense.", MinorKeyIcon = ItemID.PaladinsShield, MinorKeyStats = p => { p.statLifeMax2 += 40; p.statDefense += 10; },
                R2BaseName = "+10 Max Life", R2BaseIcons = lifeIcons, R2BaseStats = p => p.statLifeMax2 += 10,
                R2LeftName = "+2 Defense", R2LeftIcons = bearIcons, R2LeftStats = p => p.statDefense += 2,
                R2RightName = "+1% Damage Reduction", R2RightIcons = bearIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Iron Pelt", MajorKeyDesc = "While Shapeshifted, gain +20 Defense and +8% Endurance.", MajorKeyIcon = ItemID.TurtleScaleMail, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_IronPelt = true
            });

            BuildClassBranch(t4, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+10 Max Life", R1BaseIcons = lifeIcons, R1BaseStats = p => p.statLifeMax2 += 10,
                R1LeftName = "+2 Defense", R1LeftIcons = bearIcons, R1LeftStats = p => p.statDefense += 2,
                R1RightName = "+1% Damage Reduction", R1RightIcons = bearIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Maul Impact", MinorKeyDesc = "+80 Max Life, +5% Endurance.", MinorKeyIcon = ItemID.FleshKnuckles, MinorKeyStats = p => { p.statLifeMax2 += 80; p.endurance += 0.05f; },
                R2BaseName = "+10 Max Life", R2BaseIcons = lifeIcons, R2BaseStats = p => p.statLifeMax2 += 10,
                R2LeftName = "+2 Defense", R2LeftIcons = bearIcons, R2LeftStats = p => p.statDefense += 2,
                R2RightName = "+1% Damage Reduction", R2RightIcons = bearIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Earthshaker Form", MajorKeyDesc = "Every 4th shifted attack unleashes a seismic slam scaling with Max Life & Defense.", MajorKeyIcon = ItemID.GolemFist, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_EarthshakerForm = true
            });

            // --- DIR 5: PREDATOR INSTINCT (SOUTHWEST — EVASION COUNTER) ---
            int t5 = BuildClassBranch(rootId, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+1% Flat Evasion", R1BaseIcons = evadeIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1LeftName = "+2% Movement Speed", R1LeftIcons = moveIcons, R1LeftStats = p => p.moveSpeed += 0.02f,
                R1RightName = "+1% Primal Crit Chance", R1RightIcons = clawIcons, R1RightStats = p => p.GetCritChance(primal) += 1f,
                MinorKeyName = "Stalker's Gait", MinorKeyDesc = "+8% Flat Evasion, +10% Movement Speed.", MinorKeyIcon = ItemID.Tabi, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f; p.moveSpeed += 0.10f; },
                R2BaseName = "+1% Flat Evasion", R2BaseIcons = evadeIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R2LeftName = "+2% Movement Speed", R2LeftIcons = moveIcons, R2LeftStats = p => p.moveSpeed += 0.02f,
                R2RightName = "+1% Primal Crit Chance", R2RightIcons = clawIcons, R2RightStats = p => p.GetCritChance(primal) += 1f,
                MajorKeyName = "Shadow Pounce", MajorKeyDesc = "Evading an attack restores 20% of your Max Spirit Ward.", MajorKeyIcon = ItemID.MasterNinjaGear, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_ShadowPounce = true
            });

            BuildClassBranch(t5, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+1% Flat Evasion", R1BaseIcons = evadeIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R1LeftName = "+1% Primal Crit Chance", R1LeftIcons = clawIcons, R1LeftStats = p => p.GetCritChance(primal) += 1f,
                R1RightName = "+2% Movement Speed", R1RightIcons = moveIcons, R1RightStats = p => p.moveSpeed += 0.02f,
                MinorKeyName = "Ambush Reflex", MinorKeyDesc = "+10% Evasion, +10% Primal Crit Chance.", MinorKeyIcon = ItemID.NinjaHood, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.10f; p.GetCritChance(primal) += 10f; },
                R2BaseName = "+1% Flat Evasion", R2BaseIcons = evadeIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.01f,
                R2LeftName = "+1% Primal Crit Chance", R2LeftIcons = clawIcons, R2LeftStats = p => p.GetCritChance(primal) += 1f,
                R2RightName = "+2% Primal Damage", R2RightIcons = clawIcons, R2RightStats = p => p.GetDamage(primal) += 0.02f,
                MajorKeyName = "Nightstalker's Riposte", MajorKeyDesc = "After evading an attack, your next 2 Primal hits are guaranteed Crits (+50% Crit Dmg).", MajorKeyIcon = ItemID.PsychoKnife, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_NightstalkerRiposte = true
            });

            // --- DIR 6: SPIRIT CONDUIT (WEST — WARD LEECH & REFLECT) ---
            int t6 = BuildClassBranch(rootId, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+10 Max Spirit Ward", R1BaseIcons = wardIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R1LeftName = "+2% Primal Damage", R1LeftIcons = clawIcons, R1LeftStats = p => p.GetDamage(primal) += 0.02f,
                R1RightName = "+1 Life Regeneration", R1RightIcons = new int[] { ItemID.BandofRegeneration }, R1RightStats = p => p.lifeRegen += 1,
                MinorKeyName = "Spirit Pelt", MinorKeyDesc = "+60 Max Spirit Ward.", MinorKeyIcon = ItemID.SpectreHood, MinorKeyStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 60,
                R2BaseName = "+10 Max Spirit Ward", R2BaseIcons = wardIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R2LeftName = "+2% Primal Damage", R2LeftIcons = clawIcons, R2LeftStats = p => p.GetDamage(primal) += 0.02f,
                R2RightName = "+1 Life Regeneration", R2RightIcons = new int[] { ItemID.BandofRegeneration }, R2RightStats = p => p.lifeRegen += 1,
                MajorKeyName = "Ward Claws", MajorKeyDesc = "Primal strikes leech 8% of damage dealt directly as Spirit Ward.", MajorKeyIcon = ItemID.Ectoplasm, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_WardClaws = true
            });

            BuildClassBranch(t6, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+10 Max Spirit Ward", R1BaseIcons = wardIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R1LeftName = "+10 Max Spirit Ward", R1LeftIcons = wardIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R1RightName = "+2% Primal Damage", R1RightIcons = clawIcons, R1RightStats = p => p.GetDamage(primal) += 0.02f,
                MinorKeyName = "Astral Vessel", MinorKeyDesc = "+80 Max Spirit Ward.", MinorKeyIcon = ItemID.SpectreMask, MinorKeyStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 80,
                R2BaseName = "+10 Max Spirit Ward", R2BaseIcons = wardIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                R2LeftName = "+2% Primal Damage", R2LeftIcons = clawIcons, R2LeftStats = p => p.GetDamage(primal) += 0.02f,
                R2RightName = "+10 Max Spirit Ward", R2RightIcons = wardIcons, R2RightStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 10,
                MajorKeyName = "Primal Overcharge", MajorKeyDesc = "Above 50% Ward: +35% Primal Dmg & +20% Speed. Taking hits reflects 150% Max Ward.", MajorKeyIcon = ItemID.SpectreRobe, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_PrimalOvercharge = true
            });

            // --- DIR 7: MOONLIT EXECUTIONER (NORTHWEST — ARMOR SHRED & FINISHERS) ---
            int t7 = BuildClassBranch(rootId, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+2 Armor Penetration", R1BaseIcons = penIcons, R1BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1LeftName = "+1% Primal Crit Chance", R1LeftIcons = clawIcons, R1LeftStats = p => p.GetCritChance(primal) += 1f,
                R1RightName = "+2% Primal Damage", R1RightIcons = clawIcons, R1RightStats = p => p.GetDamage(primal) += 0.02f,
                MinorKeyName = "Razor Claws", MinorKeyDesc = "+12 Armor Penetration, +10% Primal Crit Chance.", MinorKeyIcon = ItemID.SharpeningStation, MinorKeyStats = p => { p.GetArmorPenetration(DamageClass.Generic) += 12f; p.GetCritChance(primal) += 10f; },
                R2BaseName = "+2 Armor Penetration", R2BaseIcons = penIcons, R2BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2LeftName = "+1% Primal Crit Chance", R2LeftIcons = clawIcons, R2LeftStats = p => p.GetCritChance(primal) += 1f,
                R2RightName = "+2% Primal Damage", R2RightIcons = clawIcons, R2RightStats = p => p.GetDamage(primal) += 0.02f,
                MajorKeyName = "Silverfang", MajorKeyDesc = "Primal Critical Strikes inflict Ichor and grant +15 Armor Penetration.", MajorKeyIcon = ItemID.StingerNecklace, MajorKeyStats = p => { p.GetModPlayer<DruidPassivePlayer>().KS_Silverfang = true; p.GetArmorPenetration(DamageClass.Generic) += 15f; }
            });

            BuildClassBranch(t7, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+2% Primal Damage", R1BaseIcons = clawIcons, R1BaseStats = p => p.GetDamage(primal) += 0.02f,
                R1LeftName = "+2 Armor Penetration", R1LeftIcons = penIcons, R1LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1RightName = "+1% Primal Crit Chance", R1RightIcons = clawIcons, R1RightStats = p => p.GetCritChance(primal) += 1f,
                MinorKeyName = "Scent of Blood", MinorKeyDesc = "+20% Primal Damage, +10 Armor Penetration.", MinorKeyIcon = ItemID.DestroyerEmblem, MinorKeyStats = p => { p.GetDamage(primal) += 0.20f; p.GetArmorPenetration(DamageClass.Generic) += 10f; },
                R2BaseName = "+2% Primal Damage", R2BaseIcons = clawIcons, R2BaseStats = p => p.GetDamage(primal) += 0.02f,
                R2LeftName = "+2 Armor Penetration", R2LeftIcons = penIcons, R2LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2RightName = "+1% Primal Crit Chance", R2RightIcons = clawIcons, R2RightStats = p => p.GetCritChance(primal) += 1f,
                MajorKeyName = "Cull the Weak", MajorKeyDesc = "+45% Final Primal Damage against Bleeding enemies or enemies below 40% Health.", MajorKeyIcon = ItemID.AvengerEmblem, MajorKeyStats = p => p.GetModPlayer<DruidPassivePlayer>().KS_CullTheWeak = true
            });
        }
    }
}