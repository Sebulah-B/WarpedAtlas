using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using static WarpedAtlas.Common.PassiveTree.PassiveTreeRegistry;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.PassiveTree
{
    public static class SpellbladePassiveTree
    {
        public static void Build()
        {
            var sb = ModContent.GetInstance<SpellbladeDamageClass>();

            int rootId = 7000;
            AddNode(
                rootId,
                "Spellblade's Origin",
                "+6% Spellblade Damage, +20 Max Energy Shield",
                new Point(0, 0),
                ItemID.EnchantedSword,
                NodeType.Origin,
                p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 20,
                p => p.GetDamage(sb) += 0.06f
            );

            int id = 7001;

            int[] bladeIcons = { ItemID.EnchantedSword, ItemID.Frostbrand, ItemID.InfluxWaver, ItemID.TrueExcalibur };
            int[] manaIcons = { ItemID.ManaCrystal, ItemID.BandofStarpower, ItemID.ManaFlower };
            int[] esIcons = { ItemID.CobaltShield, ItemID.ObsidianShield, ItemID.AnkhShield };
            int[] defIcons = { ItemID.PaladinsShield, ItemID.WormScarf, ItemID.IronskinPotion };
            int[] speedIcons = { ItemID.FeralClaws, ItemID.PowerGlove, ItemID.LightningBoots };
            int[] critIcons = { ItemID.WizardHat, ItemID.SorcererEmblem, ItemID.DestroyerEmblem };
            int[] penIcons = { ItemID.SharkToothNecklace, ItemID.StingerNecklace };
            int[] sealIcons = { ItemID.CrossNecklace, ItemID.StarVeil, ItemID.CelestialCuffs };

            // --- DIR 0: SPELL-WEAVE (NORTH — MANA SPEND & REFUND LOOP) ---
            int t0 = BuildClassBranch(rootId, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+10 Max Mana", R1BaseIcons = manaIcons, R1BaseStats = p => p.statManaMax2 += 10,
                R1LeftName = "+2% Spellblade Damage", R1LeftIcons = bladeIcons, R1LeftStats = p => p.GetDamage(sb) += 0.02f,
                R1RightName = "+1% Attack Speed", R1RightIcons = speedIcons, R1RightStats = p => p.GetAttackSpeed(sb) += 0.01f,
                MinorKeyName = "Arcane Edge", MinorKeyDesc = "+40 Max Mana, +12% Spellblade Damage.", MinorKeyIcon = ItemID.ManaFlower, MinorKeyStats = p => { p.statManaMax2 += 40; p.GetDamage(sb) += 0.12f; },
                R2BaseName = "+10 Max Mana", R2BaseIcons = manaIcons, R2BaseStats = p => p.statManaMax2 += 10,
                R2LeftName = "+2% Spellblade Damage", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetDamage(sb) += 0.02f,
                R2RightName = "+1% Attack Speed", R2RightIcons = speedIcons, R2RightStats = p => p.GetAttackSpeed(sb) += 0.01f,
                MajorKeyName = "Mana-Forged Edge", MajorKeyDesc = "Melee Spellblade hits refund 8 Mana; spending Mana grants 4s of +20% Spellblade Damage.", MajorKeyIcon = ItemID.CelestialCuffs, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_ManaForgedEdge = true
            });

            BuildClassBranch(t0, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+10 Max Mana", R1BaseIcons = manaIcons, R1BaseStats = p => p.statManaMax2 += 10,
                R1LeftName = "+1% Attack Speed", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetAttackSpeed(sb) += 0.01f,
                R1RightName = "+2% Spellblade Damage", R1RightIcons = bladeIcons, R1RightStats = p => p.GetDamage(sb) += 0.02f,
                MinorKeyName = "Resonant Well", MinorKeyDesc = "+60 Max Mana, +10% Attack Speed.", MinorKeyIcon = ItemID.BandofStarpower, MinorKeyStats = p => { p.statManaMax2 += 60; p.GetAttackSpeed(sb) += 0.10f; },
                R2BaseName = "+10 Max Mana", R2BaseIcons = manaIcons, R2BaseStats = p => p.statManaMax2 += 10,
                R2LeftName = "+2% Spellblade Damage", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetDamage(sb) += 0.02f,
                R2RightName = "+1% Attack Speed", R2RightIcons = speedIcons, R2RightStats = p => p.GetAttackSpeed(sb) += 0.01f,
                MajorKeyName = "Arcane Overflow", MajorKeyDesc = "At 80%+ Mana, imbued swings fire an extra Runic Wave; below 20% Mana, gain +30% Attack Speed.", MajorKeyIcon = ItemID.SkyFracture, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_ArcaneOverflow = true
            });

            // --- DIR 1: SOLAR AEGIS (NORTHEAST — HOLY PALADIN) ---
            int t1 = BuildClassBranch(rootId, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+10 Max Energy Shield", R1BaseIcons = esIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1LeftName = "+2% Imbuement Power", R1LeftIcons = bladeIcons, R1LeftStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                R1RightName = "+2 Defense", R1RightIcons = defIcons, R1RightStats = p => p.statDefense += 2,
                MinorKeyName = "Sun-Forged Steel", MinorKeyDesc = "+50 Max ES, +12% Imbuement Power.", MinorKeyIcon = ItemID.TrueExcalibur, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 50; p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.12f; },
                R2BaseName = "+10 Max Energy Shield", R2BaseIcons = esIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R2LeftName = "+2% Imbuement Power", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                R2RightName = "+2 Defense", R2RightIcons = defIcons, R2RightStats = p => p.statDefense += 2,
                MajorKeyName = "Consecrated Strike", MajorKeyDesc = "Solar Aegis hits restore 6% of your Max Energy Shield.", MajorKeyIcon = ItemID.SunStone, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_ConsecratedStrike = true
            });

            BuildClassBranch(t1, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+2% Imbuement Power", R1BaseIcons = bladeIcons, R1BaseStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                R1LeftName = "+1% Damage Reduction", R1LeftIcons = defIcons, R1LeftStats = p => p.endurance += 0.01f,
                R1RightName = "+10 Max Energy Shield", R1RightIcons = esIcons, R1RightStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                MinorKeyName = "Sacred Vow", MinorKeyDesc = "+6% Endurance, +60 Max Energy Shield.", MinorKeyIcon = ItemID.CrossNecklace, MinorKeyStats = p => { p.endurance += 0.06f; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 60; },
                R2BaseName = "+2% Imbuement Power", R2BaseIcons = bladeIcons, R2BaseStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                R2LeftName = "+2 Defense", R2LeftIcons = defIcons, R2LeftStats = p => p.statDefense += 2,
                R2RightName = "+1% Damage Reduction", R2RightIcons = defIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Radiant Judgement", MajorKeyDesc = "Imbuing Solar Aegis grants 6s of +12% Endurance and inflicts Daybreak on nearby foes.", MajorKeyIcon = ItemID.FragmentSolar, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_RadiantJudgement = true
            });

            // --- DIR 2: STORM-EDGE (EAST — BATTLEMAGE TEMPO) ---
            int t2 = BuildClassBranch(rootId, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+1% Attack Speed", R1BaseIcons = speedIcons, R1BaseStats = p => p.GetAttackSpeed(sb) += 0.01f,
                R1LeftName = "+1% Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(sb) += 1f,
                R1RightName = "+2% Imbuement Power", R1RightIcons = bladeIcons, R1RightStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                MinorKeyName = "Static Blade", MinorKeyDesc = "+12% Attack Speed, +10% Crit Chance.", MinorKeyIcon = ItemID.InfluxWaver, MinorKeyStats = p => { p.GetAttackSpeed(sb) += 0.12f; p.GetCritChance(sb) += 10f; },
                R2BaseName = "+1% Attack Speed", R2BaseIcons = speedIcons, R2BaseStats = p => p.GetAttackSpeed(sb) += 0.01f,
                R2LeftName = "+1% Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(sb) += 1f,
                R2RightName = "+2% Imbuement Power", R2RightIcons = bladeIcons, R2RightStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                MajorKeyName = "Arcing Steel", MajorKeyDesc = "Storm-Edge hits discharge chain lightning to 2 nearby enemies for 50% damage.", MajorKeyIcon = ItemID.MagnetSphere, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_ArcingSteel = true
            });

            BuildClassBranch(t2, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+1% Crit Chance", R1BaseIcons = critIcons, R1BaseStats = p => p.GetCritChance(sb) += 1f,
                R1LeftName = "+1% Attack Speed", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetAttackSpeed(sb) += 0.01f,
                R1RightName = "+2% Movement Speed", R1RightIcons = speedIcons, R1RightStats = p => p.moveSpeed += 0.02f,
                MinorKeyName = "Gale Footwork", MinorKeyDesc = "+12% Move Speed, +12% Attack Speed.", MinorKeyIcon = ItemID.LightningBoots, MinorKeyStats = p => { p.moveSpeed += 0.12f; p.GetAttackSpeed(sb) += 0.12f; },
                R2BaseName = "+1% Crit Chance", R2BaseIcons = critIcons, R2BaseStats = p => p.GetCritChance(sb) += 1f,
                R2LeftName = "+2% Spellblade Damage", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetDamage(sb) += 0.02f,
                R2RightName = "+1% Attack Speed", R2RightIcons = speedIcons, R2RightStats = p => p.GetAttackSpeed(sb) += 0.01f,
                MajorKeyName = "Tempest Conduit", MajorKeyDesc = "Storm-Edge Critical Strikes grant 3s of +25% Movement Speed and +20% Attack Speed.", MajorKeyIcon = ItemID.NimbusRod, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_TempestConduit = true
            });

            // --- DIR 3: FROSTBRAND (SOUTHEAST — CRYO-KNIGHT) ---
            int t3 = BuildClassBranch(rootId, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+2 Defense", R1BaseIcons = defIcons, R1BaseStats = p => p.statDefense += 2,
                R1LeftName = "+2% Imbuement Power", R1LeftIcons = bladeIcons, R1LeftStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                R1RightName = "+1% Damage Reduction", R1RightIcons = defIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Rime Armor", MinorKeyDesc = "+12 Defense, +10% Imbuement Power.", MinorKeyIcon = ItemID.Frostbrand, MinorKeyStats = p => { p.statDefense += 12; p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.10f; },
                R2BaseName = "+2 Defense", R2BaseIcons = defIcons, R2BaseStats = p => p.statDefense += 2,
                R2LeftName = "+2% Imbuement Power", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                R2RightName = "+1% Damage Reduction", R2RightIcons = defIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Glacial Ward", MajorKeyDesc = "While Frostbrand is active, gain +15 additional Defense and +8% Endurance.", MajorKeyIcon = ItemID.FrozenTurtleShell, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_GlacialWard = true
            });

            BuildClassBranch(t3, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+1% Crit Chance", R1BaseIcons = critIcons, R1BaseStats = p => p.GetCritChance(sb) += 1f,
                R1LeftName = "+2% Spellblade Damage", R1LeftIcons = bladeIcons, R1LeftStats = p => p.GetDamage(sb) += 0.02f,
                R1RightName = "+2 Defense", R1RightIcons = defIcons, R1RightStats = p => p.statDefense += 2,
                MinorKeyName = "Brittle Ice", MinorKeyDesc = "+12% Crit Chance, +15% Spellblade Damage.", MinorKeyIcon = ItemID.IceSickle, MinorKeyStats = p => { p.GetCritChance(sb) += 12f; p.GetDamage(sb) += 0.15f; },
                R2BaseName = "+2% Spellblade Damage", R2BaseIcons = bladeIcons, R2BaseStats = p => p.GetDamage(sb) += 0.02f,
                R2LeftName = "+1% Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(sb) += 1f,
                R2RightName = "+2 Defense", R2RightIcons = defIcons, R2RightStats = p => p.statDefense += 2,
                MajorKeyName = "Rime Shatter", MajorKeyDesc = "Frostbrand Critical Strikes shatter nearby foes for 60% AoE damage.", MajorKeyIcon = ItemID.BlizzardStaff, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_RimeShatter = true
            });

            // --- DIR 4: ARCANE BULWARK (SOUTH — ARMORED ENERGY SHIELD) ---
            int t4 = BuildClassBranch(rootId, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+10 Max Energy Shield", R1BaseIcons = esIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1LeftName = "+2 Defense", R1LeftIcons = defIcons, R1LeftStats = p => p.statDefense += 2,
                R1RightName = "+1% Damage Reduction", R1RightIcons = defIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Aegis Plating", MinorKeyDesc = "+60 Max Energy Shield, +10 Defense.", MinorKeyIcon = ItemID.PaladinsShield, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 60; p.statDefense += 10; },
                R2BaseName = "+10 Max Energy Shield", R2BaseIcons = esIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R2LeftName = "+2 Defense", R2LeftIcons = defIcons, R2LeftStats = p => p.statDefense += 2,
                R2RightName = "+1% Damage Reduction", R2RightIcons = defIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Runic Plate", MajorKeyDesc = "100% of your total Defense is added to Maximum Energy Shield.", MajorKeyIcon = ItemID.AnkhShield, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_RunicPlate = true
            });

            BuildClassBranch(t4, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+10 Max Energy Shield", R1BaseIcons = esIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1LeftName = "+10 Max Energy Shield", R1LeftIcons = esIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1RightName = "+1% Damage Reduction", R1RightIcons = defIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Bastion of Light", MinorKeyDesc = "+80 Max Energy Shield, +5% Endurance.", MinorKeyIcon = ItemID.ObsidianShield, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 80; p.endurance += 0.05f; },
                R2BaseName = "+10 Max Energy Shield", R2BaseIcons = esIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R2LeftName = "+2 Defense", R2LeftIcons = defIcons, R2LeftStats = p => p.statDefense += 2,
                R2RightName = "+10 Max Energy Shield", R2RightIcons = esIcons, R2RightStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                MajorKeyName = "Unbroken Aegis", MajorKeyDesc = "Energy Shield continuously recharges at 35% rate even while taking hits in melee.", MajorKeyIcon = ItemID.CobaltShield, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_UnbrokenAegis = true
            });

            // --- DIR 5: SEAL MASTERY (SOUTHWEST — AURA KNIGHT) ---
            int t5 = BuildClassBranch(rootId, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+2% Spellblade Damage", R1BaseIcons = sealIcons, R1BaseStats = p => p.GetDamage(sb) += 0.02f,
                R1LeftName = "+10 Max Energy Shield", R1LeftIcons = esIcons, R1LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1RightName = "+10 Max Mana", R1RightIcons = manaIcons, R1RightStats = p => p.statManaMax2 += 10,
                MinorKeyName = "Inscribed Sigils", MinorKeyDesc = "+40 Max Mana, +50 Max Energy Shield.", MinorKeyIcon = ItemID.CrossNecklace, MinorKeyStats = p => { p.statManaMax2 += 40; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 50; },
                R2BaseName = "+2% Spellblade Damage", R2BaseIcons = sealIcons, R2BaseStats = p => p.GetDamage(sb) += 0.02f,
                R2LeftName = "+10 Max Energy Shield", R2LeftIcons = esIcons, R2LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R2RightName = "+10 Max Mana", R2RightIcons = manaIcons, R2RightStats = p => p.statManaMax2 += 10,
                MajorKeyName = "Empowered Seals", MajorKeyDesc = "Runic Seals last 50% longer and grant +15% Spellblade Damage while active.", MajorKeyIcon = ItemID.StarVeil, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_EmpoweredSeals = true
            });

            BuildClassBranch(t5, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+10 Max Energy Shield", R1BaseIcons = esIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1LeftName = "+2% Spellblade Damage", R1LeftIcons = sealIcons, R1LeftStats = p => p.GetDamage(sb) += 0.02f,
                R1RightName = "+2% Imbuement Power", R1RightIcons = bladeIcons, R1RightStats = p => p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.02f,
                MinorKeyName = "Sigil Resonance", MinorKeyDesc = "+15% Spellblade Damage, +60 Max ES.", MinorKeyIcon = ItemID.CelestialEmblem, MinorKeyStats = p => { p.GetDamage(sb) += 0.15f; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 60; },
                R2BaseName = "+2% Spellblade Damage", R2BaseIcons = sealIcons, R2BaseStats = p => p.GetDamage(sb) += 0.02f,
                R2LeftName = "+10 Max Energy Shield", R2LeftIcons = esIcons, R2LeftStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R2RightName = "+10 Max Mana", R2RightIcons = manaIcons, R2RightStats = p => p.statManaMax2 += 10,
                MajorKeyName = "Twin Seals", MajorKeyDesc = "Activating a Runic Seal unleashes a 200px Runic Nova scaling with Max Energy Shield.", MajorKeyIcon = ItemID.CelestialShell, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_TwinSeals = true
            });

            // --- DIR 6: RETRIBUTION (WEST — COUNTER-PALADIN) ---
            int t6 = BuildClassBranch(rootId, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+10 Max Energy Shield", R1BaseIcons = esIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1LeftName = "+2% Spellblade Damage", R1LeftIcons = bladeIcons, R1LeftStats = p => p.GetDamage(sb) += 0.02f,
                R1RightName = "+2 Defense", R1RightIcons = defIcons, R1RightStats = p => p.statDefense += 2,
                MinorKeyName = "Vengeful Ward", MinorKeyDesc = "+50 Max Energy Shield, +10 Defense.", MinorKeyIcon = ItemID.StarCloak, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 50; p.statDefense += 10; },
                R2BaseName = "+10 Max Energy Shield", R2BaseIcons = esIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R2LeftName = "+2% Spellblade Damage", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetDamage(sb) += 0.02f,
                R2RightName = "+2 Defense", R2RightIcons = defIcons, R2RightStats = p => p.statDefense += 2,
                MajorKeyName = "Aegis Retaliation", MajorKeyDesc = "Taking damage while Energy Shield is active fires 2 homing arcane bolts.", MajorKeyIcon = ItemID.StarVeil, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_AegisRetaliation = true
            });

            BuildClassBranch(t6, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+10 Max Energy Shield", R1BaseIcons = esIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R1LeftName = "+1% Damage Reduction", R1LeftIcons = defIcons, R1LeftStats = p => p.endurance += 0.01f,
                R1RightName = "+10 Max Energy Shield", R1RightIcons = esIcons, R1RightStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                MinorKeyName = "Volatile Barrier", MinorKeyDesc = "+80 Max Energy Shield, +12% Spellblade Damage.", MinorKeyIcon = ItemID.NebulaArcanum, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 80; p.GetDamage(sb) += 0.12f; },
                R2BaseName = "+10 Max Energy Shield", R2BaseIcons = esIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 10,
                R2LeftName = "+2% Spellblade Damage", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetDamage(sb) += 0.02f,
                R2RightName = "+1% Damage Reduction", R2RightIcons = defIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Shatter Nova", MajorKeyDesc = "When Energy Shield breaks, detonate for 200% Max ES damage and gain 2s of +25% Endurance.", MajorKeyIcon = ItemID.LastPrism, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_ShatterNova = true
            });

            // --- DIR 7: RUNIC EXECUTION (NORTHWEST — PENETRATION & SMITE) ---
            int t7 = BuildClassBranch(rootId, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+2 Armor Penetration", R1BaseIcons = penIcons, R1BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1LeftName = "+1% Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(sb) += 1f,
                R1RightName = "+10 Max Mana", R1RightIcons = manaIcons, R1RightStats = p => p.statManaMax2 += 10,
                MinorKeyName = "Runic Edge", MinorKeyDesc = "+12 Armor Penetration, +10% Crit Chance.", MinorKeyIcon = ItemID.SharkToothNecklace, MinorKeyStats = p => { p.GetArmorPenetration(DamageClass.Generic) += 12f; p.GetCritChance(sb) += 10f; },
                R2BaseName = "+2 Armor Penetration", R2BaseIcons = penIcons, R2BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2LeftName = "+1% Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(sb) += 1f,
                R2RightName = "+10 Max Mana", R2RightIcons = manaIcons, R2RightStats = p => p.statManaMax2 += 10,
                MajorKeyName = "Mana-Piercer", MajorKeyDesc = "Gain +1 Armor Penetration for every 15 Max Mana.", MajorKeyIcon = ItemID.StingerNecklace, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_ManaPiercer = true
            });

            BuildClassBranch(t7, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+1% Crit Chance", R1BaseIcons = critIcons, R1BaseStats = p => p.GetCritChance(sb) += 1f,
                R1LeftName = "+2% Spellblade Damage", R1LeftIcons = bladeIcons, R1LeftStats = p => p.GetDamage(sb) += 0.02f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Zealous Precision", MinorKeyDesc = "+15% Crit Chance, +15% Spellblade Damage.", MinorKeyIcon = ItemID.DestroyerEmblem, MinorKeyStats = p => { p.GetCritChance(sb) += 15f; p.GetDamage(sb) += 0.15f; },
                R2BaseName = "+1% Crit Chance", R2BaseIcons = critIcons, R2BaseStats = p => p.GetCritChance(sb) += 1f,
                R2LeftName = "+2% Spellblade Damage", R2LeftIcons = bladeIcons, R2LeftStats = p => p.GetDamage(sb) += 0.02f,
                R2RightName = "+2 Armor Penetration", R2RightIcons = penIcons, R2RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MajorKeyName = "Aetheric Smite", MajorKeyDesc = "Spellblade Critical Strikes against enemies above 75% Health deal +45% Crit Damage and inflict Ichor.", MajorKeyIcon = ItemID.StarWrath, MajorKeyStats = p => p.GetModPlayer<SpellbladePassivePlayer>().KS_AethericSmite = true
            });
        }
    }
}