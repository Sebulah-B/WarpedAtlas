using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using static WarpedAtlas.Common.PassiveTree.PassiveTreeRegistry;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.PassiveTree
{
    public static class BarbarianPassiveTree
    {
        public static void Build()
        {
            var barb = ModContent.GetInstance<BarbarianDamageClass>();

            int rootId = 8000;
            AddNode(
                rootId,
                "Barbarian's Origin",
                "+6% Barbarian Damage, +20 Max Life",
                new Point(0, 0),
                ItemID.BloodLustCluster,
                NodeType.Origin,
                p => p.statLifeMax2 += 20,
                p => p.GetDamage(barb) += 0.06f
            );

            int id = 8001;

            int[] axeIcons = { ItemID.IronAxe, ItemID.BloodLustCluster, ItemID.WarAxeoftheNight, ItemID.PossessedHatchet };
            int[] maceIcons = { ItemID.IronHammer, ItemID.TheBreaker, ItemID.Pwnhammer, ItemID.PaladinsHammer };
            int[] cryIcons = { ItemID.AncientHorn, ItemID.PanicNecklace, ItemID.SweetheartNecklace };
            int[] lifeIcons = { ItemID.LifeCrystal, ItemID.LifeFruit };
            int[] defIcons = { ItemID.CobaltShield, ItemID.WormScarf, ItemID.PaladinsShield };
            int[] penIcons = { ItemID.SharkToothNecklace, ItemID.StingerNecklace };
            int[] critIcons = { ItemID.EyeoftheGolem, ItemID.DestroyerEmblem, ItemID.AvengerEmblem };
            int[] speedIcons = { ItemID.FeralClaws, ItemID.PowerGlove, ItemID.MechanicalGlove };
            int[] moveIcons = { ItemID.HermesBoots, ItemID.LightningBoots };

            // --- DIR 0: ARSENAL TEMPO (NORTH — WEAPON MASTER SWAP) ---
            int t0 = BuildClassBranch(rootId, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+2% Barbarian Damage", R1BaseIcons = axeIcons, R1BaseStats = p => p.GetDamage(barb) += 0.02f,
                R1LeftName = "+1% Attack Speed", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Fluid Stance", MinorKeyDesc = "+12% Barbarian Damage, +10% Attack Speed.", MinorKeyIcon = ItemID.WarriorEmblem, MinorKeyStats = p => { p.GetDamage(barb) += 0.12f; p.GetAttackSpeed(barb) += 0.10f; },
                R2BaseName = "+2% Barbarian Damage", R2BaseIcons = maceIcons, R2BaseStats = p => p.GetDamage(barb) += 0.02f,
                R2LeftName = "+1% Attack Speed", R2LeftIcons = speedIcons, R2LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R2RightName = "+2 Armor Penetration", R2RightIcons = penIcons, R2RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MajorKeyName = "Arsenal Tempo", MajorKeyDesc = "Mace hits prime Fractured (+35% next Axe hit); Axe hits prime Momentum (+30% next Mace Speed).", MajorKeyIcon = ItemID.AvengerEmblem, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_ArsenalTempo = true
            });

            BuildClassBranch(t0, ref id, 0, new BranchBlueprint
            {
                R1BaseName = "+2% Barbarian Damage", R1BaseIcons = axeIcons, R1BaseStats = p => p.GetDamage(barb) += 0.02f,
                R1LeftName = "+1% Crit Chance", R1LeftIcons = critIcons, R1LeftStats = p => p.GetCritChance(barb) += 1f,
                R1RightName = "+1% Attack Speed", R1RightIcons = speedIcons, R1RightStats = p => p.GetAttackSpeed(barb) += 0.01f,
                MinorKeyName = "Master of Arms", MinorKeyDesc = "+2 Max Rage Stacks, +15% Barbarian Damage.", MinorKeyIcon = ItemID.DestroyerEmblem, MinorKeyStats = p => { p.GetModPlayer<BarbarianPassivePlayer>().BonusMaxRage += 2; p.GetDamage(barb) += 0.15f; },
                R2BaseName = "+2% Barbarian Damage", R2BaseIcons = maceIcons, R2BaseStats = p => p.GetDamage(barb) += 0.02f,
                R2LeftName = "+1% Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(barb) += 1f,
                R2RightName = "+2% Barbarian Damage", R2RightIcons = axeIcons, R2RightStats = p => p.GetDamage(barb) += 0.02f,
                MajorKeyName = "Grand Arsenal", MajorKeyDesc = "Swapping between Axe & Mace within 2s of a hit grants +2 Rage and fires an Earthshatter wave on your next strike.", MajorKeyIcon = ItemID.FireGauntlet, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_GrandArsenal = true
            });

            // --- DIR 1: WARCALLER (NORTHEAST — EXERTED STRIKES & SHOUTS) ---
            int t1 = BuildClassBranch(rootId, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+3% Warcry Damage", R1BaseIcons = cryIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.03f,
                R1LeftName = "+2% Barbarian Damage", R1LeftIcons = axeIcons, R1LeftStats = p => p.GetDamage(barb) += 0.02f,
                R1RightName = "+2 Defense", R1RightIcons = defIcons, R1RightStats = p => p.statDefense += 2,
                MinorKeyName = "Battle Roar", MinorKeyDesc = "+25% Warcry Damage, +10 Defense.", MinorKeyIcon = ItemID.AncientHorn, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.25f; p.statDefense += 10; },
                R2BaseName = "+3% Warcry Damage", R2BaseIcons = cryIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.03f,
                R2LeftName = "+2% Barbarian Damage", R2LeftIcons = maceIcons, R2LeftStats = p => p.GetDamage(barb) += 0.02f,
                R2RightName = "+2 Defense", R2RightIcons = defIcons, R2RightStats = p => p.statDefense += 2,
                MajorKeyName = "Warcaller's Exertion", MajorKeyDesc = "Warcries Exert your next 5 attacks (+40% Final Dmg & AoE burst).", MajorKeyIcon = ItemID.PanicNecklace, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_WarcallerExert = true
            });

            BuildClassBranch(t1, ref id, 1, new BranchBlueprint
            {
                R1BaseName = "+3% Warcry Damage", R1BaseIcons = cryIcons, R1BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.03f,
                R1LeftName = "+10 Max Life", R1LeftIcons = lifeIcons, R1LeftStats = p => p.statLifeMax2 += 10,
                R1RightName = "+1% Damage Reduction", R1RightIcons = defIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Resonant Lungs", MinorKeyDesc = "+30% Warcry Damage, +6% Endurance.", MinorKeyIcon = ItemID.SweetheartNecklace, MinorKeyStats = p => { p.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.30f; p.endurance += 0.06f; },
                R2BaseName = "+3% Warcry Damage", R2BaseIcons = cryIcons, R2BaseStats = p => p.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.03f,
                R2LeftName = "+10 Max Life", R2LeftIcons = lifeIcons, R2LeftStats = p => p.statLifeMax2 += 10,
                R2RightName = "+2% Barbarian Damage", R2RightIcons = axeIcons, R2RightStats = p => p.GetDamage(barb) += 0.02f,
                MajorKeyName = "Echoing Bellow", MajorKeyDesc = "Casting a Warcry detonates all active Fissures and restores 8% Max Life per nearby enemy.", MajorKeyIcon = ItemID.AncientHorn, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_EchoingBellow = true
            });

            // --- DIR 2: MIGHTY WEAPON MASTERY (EAST — DUAL-WIELD & ON-HIT TEMPO) ---
            int[] mightyIcons = { ItemID.BreakerBlade, ItemID.Cutlass };

            int t2 = BuildClassBranch(rootId, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+3% Mighty Weapon Damage", R1BaseIcons = mightyIcons, R1BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMightyDamage += 0.03f,
                R1LeftName = "+1% Attack Speed", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R1RightName = "+2% Movement Speed", R1RightIcons = moveIcons, R1RightStats = p => p.moveSpeed += 0.02f,
                MinorKeyName = "Balanced Grip", MinorKeyDesc = "+15% Mighty Weapon Damage, +10% Attack Speed.", MinorKeyIcon = ItemID.PowerGlove, MinorKeyStats = p => { p.GetModPlayer<BarbarianPassivePlayer>().BonusMightyDamage += 0.15f; p.GetAttackSpeed(barb) += 0.10f; },
                R2BaseName = "+3% Mighty Weapon Damage", R2BaseIcons = mightyIcons, R2BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMightyDamage += 0.03f,
                R2LeftName = "+1% Attack Speed", R2LeftIcons = speedIcons, R2LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R2RightName = "+2% Movement Speed", R2RightIcons = moveIcons, R2RightStats = p => p.moveSpeed += 0.02f,
                MajorKeyName = "Relentless Flurry", MajorKeyDesc = "Mighty Weapon hits build Flurry (max 5 stacks, 3s): +6% Attack Speed & +4% Move Speed per stack.", MajorKeyIcon = ItemID.FeralClaws, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_RelentlessFlurry = true
            });

            BuildClassBranch(t2, ref id, 2, new BranchBlueprint
            {
                R1BaseName = "+3% Mighty Weapon Damage", R1BaseIcons = mightyIcons, R1BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMightyDamage += 0.03f,
                R1LeftName = "+1% Attack Speed", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Mighty Mastery", MinorKeyDesc = "+18% Mighty Weapon Damage, +12% Attack Speed.", MinorKeyIcon = ItemID.MechanicalGlove, MinorKeyStats = p => { p.GetModPlayer<BarbarianPassivePlayer>().BonusMightyDamage += 0.18f; p.GetAttackSpeed(barb) += 0.12f; },
                R2BaseName = "+3% Mighty Weapon Damage", R2BaseIcons = mightyIcons, R2BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMightyDamage += 0.03f,
                R2LeftName = "+1% Attack Speed", R2LeftIcons = speedIcons, R2LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R2RightName = "+1% Crit Chance", R2RightIcons = critIcons, R2RightStats = p => p.GetCritChance(barb) += 1f,
                MajorKeyName = "Cross-Slash Frenzy", MajorKeyDesc = "Every 4th Mighty Weapon hit unleashes a 160px Cross-Slash burst (110% dmg) & +2 Rage. While dual-wielding, gain +15% Crit Chance.", MajorKeyIcon = ItemID.Cutlass, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_CrossSlashFrenzy = true
            });

            // --- DIR 3: SEISMIC FISSURES (SOUTHEAST — GROUND-SLAM CONTROL) ---
            int t3 = BuildClassBranch(rootId, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+3% Slam Damage", R1BaseIcons = maceIcons, R1BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusSlamDamage += 0.03f,
                R1LeftName = "+3% Mace Damage", R1LeftIcons = maceIcons, R1LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMaceDamage += 0.03f,
                R1RightName = "+10 Max Life", R1RightIcons = lifeIcons, R1RightStats = p => p.statLifeMax2 += 10,
                MinorKeyName = "Faultline Crush", MinorKeyDesc = "+20% Earthshatter Slam Damage, +15% Mace Damage.", MinorKeyIcon = ItemID.TheBreaker, MinorKeyStats = p => { var b = p.GetModPlayer<BarbarianPassivePlayer>(); b.BonusSlamDamage += 0.20f; b.BonusMaceDamage += 0.15f; },
                R2BaseName = "+3% Slam Damage", R2BaseIcons = maceIcons, R2BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusSlamDamage += 0.03f,
                R2LeftName = "+3% Mace Damage", R2LeftIcons = maceIcons, R2LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMaceDamage += 0.03f,
                R2RightName = "+10 Max Life", R2RightIcons = lifeIcons, R2RightStats = p => p.statLifeMax2 += 10,
                MajorKeyName = "Seismic Fissures", MajorKeyDesc = "Mace Earthshatter Slams leave Cracked Fissures on the floor for 5s that slow and tremor-damage foes.", MajorKeyIcon = ItemID.Pwnhammer, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_SeismicFissures = true
            });

            BuildClassBranch(t3, ref id, 3, new BranchBlueprint
            {
                R1BaseName = "+3% Slam Damage", R1BaseIcons = maceIcons, R1BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusSlamDamage += 0.03f,
                R1LeftName = "+2 Armor Penetration", R1LeftIcons = penIcons, R1LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1RightName = "+3% Mace Damage", R1RightIcons = maceIcons, R1RightStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMaceDamage += 0.03f,
                MinorKeyName = "Upheaval", MinorKeyDesc = "+25% Slam Damage, +12 Armor Penetration.", MinorKeyIcon = ItemID.GolemFist, MinorKeyStats = p => { p.GetModPlayer<BarbarianPassivePlayer>().BonusSlamDamage += 0.25f; p.GetArmorPenetration(DamageClass.Generic) += 12f; },
                R2BaseName = "+3% Slam Damage", R2BaseIcons = maceIcons, R2BaseStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusSlamDamage += 0.03f,
                R2LeftName = "+10 Max Life", R2LeftIcons = lifeIcons, R2LeftStats = p => p.statLifeMax2 += 10,
                R2RightName = "+3% Mace Damage", R2RightIcons = maceIcons, R2RightStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMaceDamage += 0.03f,
                MajorKeyName = "Tectonic Chain", MajorKeyDesc = "Slamming near an existing Fissure detonates all Fissures within 300px simultaneously.", MajorKeyIcon = ItemID.PaladinsHammer, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_TectonicChain = true
            });

            // --- DIR 4: ANCESTRAL ECHO (SOUTH — SPECTRAL AFTERIMAGE) ---
            int t4 = BuildClassBranch(rootId, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+2% Barbarian Damage", R1BaseIcons = maceIcons, R1BaseStats = p => p.GetDamage(barb) += 0.02f,
                R1LeftName = "+2% Weapon Size", R1LeftIcons = axeIcons, R1LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusWeaponSize += 0.02f,
                R1RightName = "+10 Max Life", R1RightIcons = lifeIcons, R1RightStats = p => p.statLifeMax2 += 10,
                MinorKeyName = "Spirit Reach", MinorKeyDesc = "+15% Weapon Size, +12% Barbarian Damage.", MinorKeyIcon = ItemID.TitanGlove, MinorKeyStats = p => { p.GetModPlayer<BarbarianPassivePlayer>().BonusWeaponSize += 0.15f; p.GetDamage(barb) += 0.12f; },
                R2BaseName = "+2% Barbarian Damage", R2BaseIcons = axeIcons, R2BaseStats = p => p.GetDamage(barb) += 0.02f,
                R2LeftName = "+2% Weapon Size", R2LeftIcons = maceIcons, R2LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusWeaponSize += 0.02f,
                R2RightName = "+10 Max Life", R2RightIcons = lifeIcons, R2RightStats = p => p.statLifeMax2 += 10,
                MajorKeyName = "Ancestral Echo", MajorKeyDesc = "Axe, Mace & Mighty Weapon hits summon an Ancestral Spirit that repeats the strike 0.5s later for 45% damage.", MajorKeyIcon = ItemID.SpectreHood, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_AncestralEcho = true
            });

            BuildClassBranch(t4, ref id, 4, new BranchBlueprint
            {
                R1BaseName = "+2% Barbarian Damage", R1BaseIcons = maceIcons, R1BaseStats = p => p.GetDamage(barb) += 0.02f,
                R1LeftName = "+2% Weapon Size", R1LeftIcons = axeIcons, R1LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusWeaponSize += 0.02f,
                R1RightName = "+1% Crit Chance", R1RightIcons = critIcons, R1RightStats = p => p.GetCritChance(barb) += 1f,
                MinorKeyName = "Ancient Might", MinorKeyDesc = "+20% Barbarian Damage, +10% Weapon Size.", MinorKeyIcon = ItemID.EyeoftheGolem, MinorKeyStats = p => { p.GetDamage(barb) += 0.20f; p.GetModPlayer<BarbarianPassivePlayer>().BonusWeaponSize += 0.10f; },
                R2BaseName = "+2% Barbarian Damage", R2BaseIcons = axeIcons, R2BaseStats = p => p.GetDamage(barb) += 0.02f,
                R2LeftName = "+1% Crit Chance", R2LeftIcons = critIcons, R2LeftStats = p => p.GetCritChance(barb) += 1f,
                R2RightName = "+2% Barbarian Damage", R2RightIcons = maceIcons, R2RightStats = p => p.GetDamage(barb) += 0.02f,
                MajorKeyName = "Call of the Ancients", MajorKeyDesc = "-20% Attack Speed; Ancestral Echoes deal 80% damage and inherit Exerted Attack bonuses.", MajorKeyIcon = ItemID.CelestialShell, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_CallOfAncients = true
            });

            // --- DIR 5: CONCUSSION & DAZE (SOUTHWEST — STAGGER BREAKER) ---
            int t5 = BuildClassBranch(rootId, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+2 Armor Penetration", R1BaseIcons = penIcons, R1BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1LeftName = "+3% Mace Damage", R1LeftIcons = maceIcons, R1LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMaceDamage += 0.03f,
                R1RightName = "+1% Crit Chance", R1RightIcons = critIcons, R1RightStats = p => p.GetCritChance(barb) += 1f,
                MinorKeyName = "Bell Ringer", MinorKeyDesc = "+14 Armor Penetration, +10% Crit Chance.", MinorKeyIcon = ItemID.SharkToothNecklace, MinorKeyStats = p => { p.GetArmorPenetration(DamageClass.Generic) += 14f; p.GetCritChance(barb) += 10f; },
                R2BaseName = "+2 Armor Penetration", R2BaseIcons = penIcons, R2BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2LeftName = "+3% Mace Damage", R2LeftIcons = maceIcons, R2LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusMaceDamage += 0.03f,
                R2RightName = "+1% Crit Chance", R2RightIcons = critIcons, R2RightStats = p => p.GetCritChance(barb) += 1f,
                MajorKeyName = "Concussion & Daze", MajorKeyDesc = "Mace hits stack Concussion; at 3 stacks enemies are Dazed for 3s (-25% enemy dmg, +30% Crit Dmg taken).", MajorKeyIcon = ItemID.TheBreaker, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_ConcussionDaze = true
            });

            BuildClassBranch(t5, ref id, 5, new BranchBlueprint
            {
                R1BaseName = "+1% Crit Chance", R1BaseIcons = critIcons, R1BaseStats = p => p.GetCritChance(barb) += 1f,
                R1LeftName = "+3% Axe Damage", R1LeftIcons = axeIcons, R1LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusAxeDamage += 0.03f,
                R1RightName = "+2 Armor Penetration", R1RightIcons = penIcons, R1RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MinorKeyName = "Coup de Grace", MinorKeyDesc = "+15% Crit Chance, +12 Armor Penetration.", MinorKeyIcon = ItemID.StingerNecklace, MinorKeyStats = p => { p.GetCritChance(barb) += 15f; p.GetArmorPenetration(DamageClass.Generic) += 12f; },
                R2BaseName = "+2 Armor Penetration", R2BaseIcons = penIcons, R2BaseStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2LeftName = "+3% Axe Damage", R2LeftIcons = axeIcons, R2LeftStats = p => p.GetModPlayer<BarbarianPassivePlayer>().BonusAxeDamage += 0.03f,
                R2RightName = "+1% Crit Chance", R2RightIcons = critIcons, R2RightStats = p => p.GetCritChance(barb) += 1f,
                MajorKeyName = "Skull-Splitter", MajorKeyDesc = "Hitting a Dazed enemy with a Thrown Axe consumes Daze for a guaranteed-Crit 150% burst and +3 Rage.", MajorKeyIcon = ItemID.PsychoKnife, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_SkullSplitter = true
            });

            // --- DIR 6: IRON RETALIATION (WEST — FACETANK BRAWLER) ---
            int t6 = BuildClassBranch(rootId, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+10 Max Life", R1BaseIcons = lifeIcons, R1BaseStats = p => p.statLifeMax2 += 10,
                R1LeftName = "+2 Defense", R1LeftIcons = defIcons, R1LeftStats = p => p.statDefense += 2,
                R1RightName = "+1% Damage Reduction", R1RightIcons = defIcons, R1RightStats = p => p.endurance += 0.01f,
                MinorKeyName = "Iron Skin", MinorKeyDesc = "+50 Max Life, +12 Defense.", MinorKeyIcon = ItemID.PaladinsShield, MinorKeyStats = p => { p.statLifeMax2 += 50; p.statDefense += 12; },
                R2BaseName = "+10 Max Life", R2BaseIcons = lifeIcons, R2BaseStats = p => p.statLifeMax2 += 10,
                R2LeftName = "+2 Defense", R2LeftIcons = defIcons, R2LeftStats = p => p.statDefense += 2,
                R2RightName = "+1% Damage Reduction", R2RightIcons = defIcons, R2RightStats = p => p.endurance += 0.01f,
                MajorKeyName = "Iron Retaliation", MajorKeyDesc = "Taking a hit grants +2 Rage and unleashes a retaliatory shockwave scaling with Max Life & Defense.", MajorKeyIcon = ItemID.FleshKnuckles, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_IronRetaliation = true
            });

            BuildClassBranch(t6, ref id, 6, new BranchBlueprint
            {
                R1BaseName = "+2% Barbarian Damage", R1BaseIcons = axeIcons, R1BaseStats = p => p.GetDamage(barb) += 0.02f,
                R1LeftName = "+1% Attack Speed", R1LeftIcons = speedIcons, R1LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R1RightName = "+10 Max Life", R1RightIcons = lifeIcons, R1RightStats = p => p.statLifeMax2 += 10,
                MinorKeyName = "Titan's Grip", MinorKeyDesc = "+15% Barbarian Damage, +10% Attack Speed, +40 Max Life.", MinorKeyIcon = ItemID.TitanGlove, MinorKeyStats = p => { p.GetDamage(barb) += 0.15f; p.GetAttackSpeed(barb) += 0.10f; p.statLifeMax2 += 40; },
                R2BaseName = "+2% Barbarian Damage", R2BaseIcons = maceIcons, R2BaseStats = p => p.GetDamage(barb) += 0.02f,
                R2LeftName = "+1% Attack Speed", R2LeftIcons = speedIcons, R2LeftStats = p => p.GetAttackSpeed(barb) += 0.01f,
                R2RightName = "+2 Armor Penetration", R2RightIcons = penIcons, R2RightStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                MajorKeyName = "King of the Hill", MajorKeyDesc = "Unlocks the Mighty Off-Hand slot to dual-wield Mighty Weapons (+15% Attack Speed while dual-wielding; -10% Endurance).", MajorKeyIcon = ItemID.BreakerBlade, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_KingOfTheHill = true
            });

            // --- DIR 7: GIANT SLAYER (NORTHWEST — BOSS & EXILE HUNTER) ---
            int t7 = BuildClassBranch(rootId, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+2% Barbarian Damage", R1BaseIcons = axeIcons, R1BaseStats = p => p.GetDamage(barb) += 0.02f,
                R1LeftName = "+2 Armor Penetration", R1LeftIcons = penIcons, R1LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1RightName = "+2% Movement Speed", R1RightIcons = moveIcons, R1RightStats = p => p.moveSpeed += 0.02f,
                MinorKeyName = "Duelist's Grit", MinorKeyDesc = "+15% Barbarian Damage, +10% Move Speed.", MinorKeyIcon = ItemID.LightningBoots, MinorKeyStats = p => { p.GetDamage(barb) += 0.15f; p.moveSpeed += 0.10f; },
                R2BaseName = "+2% Barbarian Damage", R2BaseIcons = maceIcons, R2BaseStats = p => p.GetDamage(barb) += 0.02f,
                R2LeftName = "+2 Armor Penetration", R2LeftIcons = penIcons, R2LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2RightName = "+2% Movement Speed", R2RightIcons = moveIcons, R2RightStats = p => p.moveSpeed += 0.02f,
                MajorKeyName = "Giant Slayer", MajorKeyDesc = "When only 1-2 enemies are nearby, gain +15% Barbarian Damage and +12% Endurance.", MajorKeyIcon = ItemID.DestroyerEmblem, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_GiantSlayer = true
            });

            BuildClassBranch(t7, ref id, 7, new BranchBlueprint
            {
                R1BaseName = "+2% Movement Speed", R1BaseIcons = moveIcons, R1BaseStats = p => p.moveSpeed += 0.02f,
                R1LeftName = "+2 Armor Penetration", R1LeftIcons = penIcons, R1LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R1RightName = "+2% Barbarian Damage", R1RightIcons = axeIcons, R1RightStats = p => p.GetDamage(barb) += 0.02f,
                MinorKeyName = "Apex Hunter", MinorKeyDesc = "+15 Armor Penetration, +12% Move Speed.", MinorKeyIcon = ItemID.AvengerEmblem, MinorKeyStats = p => { p.GetArmorPenetration(DamageClass.Generic) += 15f; p.moveSpeed += 0.12f; },
                R2BaseName = "+2% Barbarian Damage", R2BaseIcons = axeIcons, R2BaseStats = p => p.GetDamage(barb) += 0.02f,
                R2LeftName = "+2 Armor Penetration", R2LeftIcons = penIcons, R2LeftStats = p => p.GetArmorPenetration(DamageClass.Generic) += 2f,
                R2RightName = "+2% Movement Speed", R2RightIcons = moveIcons, R2RightStats = p => p.moveSpeed += 0.02f,
                MajorKeyName = "Trophy Taker", MajorKeyDesc = "Slaying a Magic, Rare, Exile, or Boss grants a 12s Trophy stack (+10% Size, +10 Armor Pen, +10% Move Speed, max 3x).", MajorKeyIcon = ItemID.SunStone, MajorKeyStats = p => p.GetModPlayer<BarbarianPassivePlayer>().KS_TrophyTaker = true
            });
        }
    }
}