using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.DataStructures;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Items.Crafting;
using WarpedAtlas.Content.Items.Sets;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.Globals
{
    public enum ItemTier { Normal, Magic, Rare, Unique }

    public class Affix
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public string StatClass { get; set; }

        public float MinDamage { get; set; } public float MaxDamage { get; set; } public float CurrentDamage { get; set; }
        public float MinSpeed { get; set; } public float MaxSpeed { get; set; } public float CurrentSpeed { get; set; }
        public int MinCrit { get; set; } public int MaxCrit { get; set; } public int CurrentCrit { get; set; }
        public int MinDefense { get; set; } public int MaxDefense { get; set; } public int CurrentDefense { get; set; }
        public float MinMoveSpeed { get; set; } public float MaxMoveSpeed { get; set; } public float CurrentMoveSpeed { get; set; }

        public int MinMana { get; set; } public int MaxMana { get; set; } public int CurrentMana { get; set; }
        public int MinManaRegen { get; set; } public int MaxManaRegen { get; set; } public int CurrentManaRegen { get; set; }
        public float MinJump { get; set; } public float MaxJump { get; set; } public float CurrentJump { get; set; }
        public int MinLife { get; set; } public int MaxLife { get; set; } public int CurrentLife { get; set; }
        public int MinLifeRegen { get; set; } public int MaxLifeRegen { get; set; } public int CurrentLifeRegen { get; set; }

        // --- ARPG VECTORS ---
        public int MinEnergyShield { get; set; } public int MaxEnergyShield { get; set; } public int CurrentEnergyShield { get; set; }
        public int MinWard { get; set; } public int MaxWard { get; set; } public int CurrentWard { get; set; }
        public float MinEvasion { get; set; } public float MaxEvasion { get; set; } public float CurrentEvasion { get; set; }
        public float MinEndurance { get; set; } public float MaxEndurance { get; set; } public float CurrentEndurance { get; set; }
        public int MinArmorPen { get; set; } public int MaxArmorPen { get; set; } public int CurrentArmorPen { get; set; }
        public int MinMinions { get; set; } public int MaxMinions { get; set; } public int CurrentMinions { get; set; }

        // --- SPELLBLADE & SEAL VECTORS ---
        public float MinImbuementPower { get; set; } public float MaxImbuementPower { get; set; } public float CurrentImbuementPower { get; set; }
        public float MinSealDuration { get; set; } public float MaxSealDuration { get; set; } public float CurrentSealDuration { get; set; }
        public float MinManaCostReduction { get; set; } public float MaxManaCostReduction { get; set; } public float CurrentManaCostReduction { get; set; }

        public Affix(
            string name,
            string type,
            float minDmg = 0, float maxDmg = 0,
            float minSpd = 0, float maxSpd = 0,
            int minCrit = 0, int maxCrit = 0,
            int minDef = 0, int maxDef = 0,
            float minMove = 0, float maxMove = 0,
            string statClass = "Generic",
            int minMana = 0, int maxMana = 0,
            int minManaRegen = 0, int maxManaRegen = 0,
            float minJump = 0, float maxJump = 0,
            int minLife = 0, int maxLife = 0,
            int minLifeRegen = 0, int maxLifeRegen = 0,
            int minEs = 0, int maxEs = 0,
            int minWard = 0, int maxWard = 0,
            float minEva = 0, float maxEva = 0,
            float minEnd = 0, float maxEnd = 0,
            int minPen = 0, int maxPen = 0,
            int minMinions = 0, int maxMinions = 0,
            float minImbue = 0, float maxImbue = 0,
            float minSealDur = 0, float maxSealDur = 0,
            float minManaCostRed = 0, float maxManaCostRed = 0)
        {
            Name = name; Type = type; StatClass = statClass;
            MinDamage = minDmg; MaxDamage = maxDmg;
            MinSpeed = minSpd; MaxSpeed = maxSpd;
            MinCrit = minCrit; MaxCrit = maxCrit;
            MinDefense = minDef; MaxDefense = maxDef;
            MinMoveSpeed = minMove; MaxMoveSpeed = maxMove;
            MinMana = minMana; MaxMana = maxMana;
            MinManaRegen = minManaRegen; MaxManaRegen = maxManaRegen;
            MinJump = minJump; MaxJump = maxJump;
            MinLife = minLife; MaxLife = maxLife;
            MinLifeRegen = minLifeRegen; MaxLifeRegen = maxLifeRegen;
            MinEnergyShield = minEs; MaxEnergyShield = maxEs;
            MinWard = minWard; MaxWard = maxWard;
            MinEvasion = minEva; MaxEvasion = maxEva;
            MinEndurance = minEnd; MaxEndurance = maxEnd;
            MinArmorPen = minPen; MaxArmorPen = maxPen;
            MinMinions = minMinions; MaxMinions = maxMinions;
            MinImbuementPower = minImbue; MaxImbuementPower = maxImbue;
            MinSealDuration = minSealDur; MaxSealDuration = maxSealDur;
            MinManaCostReduction = minManaCostRed; MaxManaCostReduction = maxManaCostRed;
        }

        public Affix Clone() => (Affix)this.MemberwiseClone();

        public Affix CloneAndRoll()
        {
            var clone = this.Clone();
            clone.RollValues();
            return clone;
        }

        public void RollValues()
        {
            CurrentDamage = Main.rand.NextFloat(MinDamage, MaxDamage);
            CurrentSpeed = Main.rand.NextFloat(MinSpeed, MaxSpeed);
            CurrentCrit = Main.rand.Next(MinCrit, MaxCrit + 1);
            CurrentDefense = Main.rand.Next(MinDefense, MaxDefense + 1);
            CurrentMoveSpeed = Main.rand.NextFloat(MinMoveSpeed, MaxMoveSpeed);
            CurrentMana = Main.rand.Next(MinMana, MaxMana + 1);
            CurrentManaRegen = Main.rand.Next(MinManaRegen, MaxManaRegen + 1);
            CurrentJump = Main.rand.NextFloat(MinJump, MaxJump);
            CurrentLife = Main.rand.Next(MinLife, MaxLife + 1);
            CurrentLifeRegen = Main.rand.Next(MinLifeRegen, MaxLifeRegen + 1);
            CurrentEnergyShield = Main.rand.Next(MinEnergyShield, MaxEnergyShield + 1);
            CurrentWard = Main.rand.Next(MinWard, MaxWard + 1);
            CurrentEvasion = Main.rand.NextFloat(MinEvasion, MaxEvasion);
            CurrentEndurance = Main.rand.NextFloat(MinEndurance, MaxEndurance);
            CurrentArmorPen = Main.rand.Next(MinArmorPen, MaxArmorPen + 1);
            CurrentMinions = Main.rand.Next(MinMinions, MaxMinions + 1);
            CurrentImbuementPower = Main.rand.NextFloat(MinImbuementPower, MaxImbuementPower);
            CurrentSealDuration = Main.rand.NextFloat(MinSealDuration, MaxSealDuration);
            CurrentManaCostReduction = Main.rand.NextFloat(MinManaCostReduction, MaxManaCostReduction);
        }
    }

    public class AtlasGlobalItem : GlobalItem
    {
        public override bool InstancePerEntity => true;

        public ItemTier CurrentTier = ItemTier.Normal;
        public List<Affix> Prefixes = new List<Affix>();
        public List<Affix> Suffixes = new List<Affix>();

        /// <summary>
        /// Set when a weapon is forged with a Tonalli Passive Tree, locking its affixes from further Orb/Heart-Stone modification.
        /// </summary>
        public bool IsBloodTempered = false;
        public int BloodExp = 0;
        public int BloodLevel = 0;
        public int TemperTier = 0;
        public List<int> AllocatedMicroNodes = new List<int>();

        public static int GetBloodExpForNextLevel(int level) => 250 + (level * 200);

        public void AddBloodExp(Item item, int amount)
        {
            if (amount <= 0) return;
            BloodExp += amount;
            while (BloodLevel < 10 && BloodExp >= GetBloodExpForNextLevel(BloodLevel))
            {
                BloodExp -= GetBloodExpForNextLevel(BloodLevel);
                BloodLevel++;
            }
        }

        // =========================================================================
        // WEAPON AFFIXES
        // =========================================================================
        public static List<Affix> WeaponPrefixes = new List<Affix>() {
            new Affix("Heavy", "Prefix", minDmg: 0.10f, maxDmg: 0.20f, minSpd: -0.15f, maxSpd: -0.05f),
            new Affix("Savage", "Prefix", minDmg: 0.15f, maxDmg: 0.25f),
            new Affix("Lethal", "Prefix", minCrit: 10, maxCrit: 15),
            // Warrior
            new Affix("Cleaving", "Prefix", minDmg: 0.10f, maxDmg: 0.20f, minPen: 2, maxPen: 5, statClass: "Melee"),
            new Affix("Vampiric", "Prefix", minDmg: 0.05f, maxDmg: 0.15f, minLifeRegen: 2, maxLifeRegen: 6, statClass: "Melee"),
            // Ranger
            new Affix("Piercing", "Prefix", minDmg: 0.10f, maxDmg: 0.20f, minPen: 4, maxPen: 8, statClass: "Ranged"),
            new Affix("Ballistic", "Prefix", minSpd: 0.10f, maxSpd: 0.20f, minCrit: 4, maxCrit: 8, statClass: "Ranged"),
            // Sorcerer
            new Affix("Eldritch", "Prefix", minDmg: 0.15f, maxDmg: 0.25f, minMana: 20, maxMana: 40, statClass: "Magic"),
            new Affix("Channeling", "Prefix", minSpd: 0.10f, maxSpd: 0.20f, minManaRegen: 2, maxManaRegen: 5, statClass: "Magic"),
            // Summoner
            new Affix("Commanding", "Prefix", minDmg: 0.15f, maxDmg: 0.30f, statClass: "Summon"),
            new Affix("Whipmaster's", "Prefix", minDmg: 0.10f, maxDmg: 0.20f, minSpd: 0.10f, maxSpd: 0.15f, statClass: "Summon"),
            // Druid (Primal)
            new Affix("Feral", "Prefix", minDmg: 0.12f, maxDmg: 0.22f, minSpd: 0.08f, maxSpd: 0.15f, statClass: "Primal"),
            new Affix("Rending", "Prefix", minDmg: 0.10f, maxDmg: 0.20f, minPen: 4, maxPen: 8, statClass: "Primal"),
            // Amazon (Spear)
            new Affix("Balanced", "Prefix", minSpd: 0.10f, maxSpd: 0.20f, minCrit: 5, maxCrit: 10, statClass: "Spear"),
            new Affix("Skewering", "Prefix", minDmg: 0.12f, maxDmg: 0.22f, minPen: 5, maxPen: 10, statClass: "Spear"),
            // Spellblade
            new Affix("Runic", "Prefix", minDmg: 0.12f, maxDmg: 0.22f, minMana: 15, maxMana: 35, statClass: "Spellblade"),
            new Affix("Sanctified", "Prefix", minDmg: 0.10f, maxDmg: 0.20f, minEs: 15, maxEs: 30, statClass: "Spellblade"),
            new Affix("Spell-Infused", "Prefix", minMana: 10, maxMana: 25, statClass: "Spellblade", minImbue: 0.12f, maxImbue: 0.24f),
            new Affix("Aether-Etched", "Prefix", minDmg: 0.10f, maxDmg: 0.18f, minPen: 4, maxPen: 8, statClass: "Spellblade"),
            // Barbarian
            new Affix("Brutal", "Prefix", minDmg: 0.14f, maxDmg: 0.24f, minPen: 4, maxPen: 8, statClass: "Barbarian"),
            new Affix("Frenzied", "Prefix", minSpd: 0.10f, maxSpd: 0.18f, minLife: 10, maxLife: 25, statClass: "Barbarian")
        };

        public static List<Affix> WeaponSuffixes = new List<Affix>() {
            new Affix("of Precision", "Suffix", minCrit: 8, maxCrit: 15),
            new Affix("of Destruction", "Suffix", minDmg: 0.15f, maxDmg: 0.25f),
            // Warrior
            new Affix("of the Juggernaut", "Suffix", minDmg: 0.10f, maxDmg: 0.20f, minLife: 10, maxLife: 20, statClass: "Melee"),
            new Affix("of Slaughter", "Suffix", minCrit: 5, maxCrit: 12, minPen: 3, maxPen: 6, statClass: "Melee"),
            // Ranger
            new Affix("of the Sniper", "Suffix", minCrit: 10, maxCrit: 20, minPen: 2, maxPen: 5, statClass: "Ranged"),
            new Affix("of the Wind", "Suffix", minSpd: 0.10f, maxSpd: 0.20f, minMove: 0.05f, maxMove: 0.10f, statClass: "Ranged"),
            // Sorcerer
            new Affix("of the Archmage", "Suffix", minDmg: 0.10f, maxDmg: 0.20f, minMana: 15, maxMana: 35, statClass: "Magic"),
            new Affix("of the Oracle", "Suffix", minCrit: 5, maxCrit: 10, minManaRegen: 3, maxManaRegen: 6, statClass: "Magic"),
            // Summoner
            new Affix("of the Swarm", "Suffix", minDmg: 0.10f, maxDmg: 0.20f, minWard: 10, maxWard: 20, statClass: "Summon"),
            new Affix("of the Sovereign", "Suffix", minDmg: 0.20f, maxDmg: 0.35f, statClass: "Summon"),
            // Druid (Primal)
            new Affix("of the Alpha", "Suffix", minDmg: 0.12f, maxDmg: 0.24f, minWard: 15, maxWard: 30, statClass: "Primal"),
            new Affix("of the Blood Moon", "Suffix", minCrit: 8, maxCrit: 16, minLifeRegen: 2, maxLifeRegen: 5, statClass: "Primal"),
            // Amazon (Spear)
            new Affix("of the Lancer", "Suffix", minCrit: 8, maxCrit: 16, minPen: 4, maxPen: 8, statClass: "Spear"),
            new Affix("of the Tempest", "Suffix", minSpd: 0.10f, maxSpd: 0.18f, minMove: 0.06f, maxMove: 0.12f, statClass: "Spear"),
            // Spellblade
            new Affix("of the Paladin", "Suffix", minDef: 3, maxDef: 6, minEs: 15, maxEs: 35, statClass: "Spellblade"),
            new Affix("of Spellweaving", "Suffix", minCrit: 8, maxCrit: 15, minManaRegen: 2, maxManaRegen: 5, statClass: "Spellblade"),
            new Affix("of Imbuement", "Suffix", statClass: "Spellblade", minImbue: 0.12f, maxImbue: 0.22f, minManaCostRed: 0.05f, maxManaCostRed: 0.10f),
            new Affix("of Consecration", "Suffix", minSpd: 0.08f, maxSpd: 0.16f, minEs: 15, maxEs: 30, statClass: "Spellblade"),
            // Barbarian
            new Affix("of the Warlord", "Suffix", minDmg: 0.12f, maxDmg: 0.22f, minLife: 15, maxLife: 30, statClass: "Barbarian"),
            new Affix("of Cleaving", "Suffix", minCrit: 8, maxCrit: 16, minPen: 4, maxPen: 8, statClass: "Barbarian")
        };

        // =========================================================================
        // ARMOR AFFIXES
        // =========================================================================
        public static List<Affix> ArmorPrefixes = new List<Affix>() {
            new Affix("Plated", "Prefix", minDef: 2, maxDef: 5),
            new Affix("Fortified", "Prefix", minDef: 5, maxDef: 10),
            // Warrior
            new Affix("Colossal", "Prefix", minLife: 15, maxLife: 30, minEnd: 0.02f, maxEnd: 0.05f, statClass: "Melee"),
            new Affix("Impenetrable", "Prefix", minDef: 6, maxDef: 12, minEnd: 0.01f, maxEnd: 0.03f, statClass: "Melee"),
            // Ranger
            new Affix("Acrobat's", "Prefix", minEva: 0.02f, maxEva: 0.05f, minMove: 0.05f, maxMove: 0.10f, statClass: "Ranged"),
            new Affix("Elusive", "Prefix", minEva: 0.04f, maxEva: 0.08f, statClass: "Ranged"),
            // Sorcerer
            new Affix("Arcane", "Prefix", minEs: 15, maxEs: 30, minMana: 10, maxMana: 25, statClass: "Magic"),
            new Affix("Resonant", "Prefix", minEs: 25, maxEs: 50, statClass: "Magic"),
            // Summoner
            new Affix("Spiritual", "Prefix", minWard: 15, maxWard: 30, minDef: 2, maxDef: 5, statClass: "Summon"),
            new Affix("Animist's", "Prefix", minWard: 25, maxWard: 50, statClass: "Summon"),
            // Druid (Primal)
            new Affix("Shifter's", "Prefix", minWard: 15, maxWard: 35, minEva: 0.02f, maxEva: 0.05f, statClass: "Primal"),
            new Affix("Packleader's", "Prefix", minLife: 15, maxLife: 35, minWard: 20, maxWard: 40, statClass: "Primal"),
            // Amazon (Spear)
            new Affix("Skirmisher's", "Prefix", minEva: 0.03f, maxEva: 0.07f, minMove: 0.05f, maxMove: 0.10f, statClass: "Spear"),
            new Affix("Gale-Maiden's", "Prefix", minEva: 0.03f, maxEva: 0.06f, minEnd: 0.02f, maxEnd: 0.05f, statClass: "Spear"),
            // Spellblade
            new Affix("Aegis-Bound", "Prefix", minEs: 15, maxEs: 35, minDef: 2, maxDef: 5, statClass: "Spellblade"),
            new Affix("Templar's", "Prefix", minEs: 20, maxEs: 45, minEnd: 0.01f, maxEnd: 0.04f, statClass: "Spellblade"),
            new Affix("Runeforged", "Prefix", minEs: 15, maxEs: 30, statClass: "Spellblade", minImbue: 0.08f, maxImbue: 0.18f),
            // Barbarian
            new Affix("Berserker's", "Prefix", minLife: 15, maxLife: 35, minDmg: 0.04f, maxDmg: 0.08f, statClass: "Barbarian"),
            new Affix("Ironclad", "Prefix", minDef: 5, maxDef: 10, minEnd: 0.02f, maxEnd: 0.04f, statClass: "Barbarian")
        };

        public static List<Affix> ArmorSuffixes = new List<Affix>() {
            new Affix("of Resilience", "Suffix", minDef: 2, maxDef: 6),
            // Warrior
            new Affix("of the Titan", "Suffix", minLife: 20, maxLife: 40, statClass: "Melee"),
            new Affix("of the Mountain", "Suffix", minDef: 4, maxDef: 8, minLifeRegen: 1, maxLifeRegen: 3, statClass: "Melee"),
            // Ranger
            new Affix("of the Phantom", "Suffix", minEva: 0.03f, maxEva: 0.06f, minMove: 0.04f, maxMove: 0.08f, statClass: "Ranged"),
            new Affix("of the Cheetah", "Suffix", minMove: 0.10f, maxMove: 0.18f, statClass: "Ranged"),
            // Sorcerer
            new Affix("of the Covenant", "Suffix", minEs: 20, maxEs: 40, minManaRegen: 2, maxManaRegen: 4, statClass: "Magic"),
            new Affix("of the Barrier", "Suffix", minEs: 30, maxEs: 60, statClass: "Magic"),
            // Summoner
            new Affix("of the Soul", "Suffix", minWard: 20, maxWard: 40, minLifeRegen: 1, maxLifeRegen: 3, statClass: "Summon"),
            new Affix("of the Hive", "Suffix", minWard: 30, maxWard: 60, statClass: "Summon"),
            // Druid (Primal)
            new Affix("of the Pelt", "Suffix", minDef: 4, maxDef: 9, minEnd: 0.02f, maxEnd: 0.04f, statClass: "Primal"),
            new Affix("of the Den", "Suffix", minWard: 20, maxWard: 45, minLife: 15, maxLife: 30, statClass: "Primal"),
            // Amazon (Spear)
            new Affix("of the Huntress", "Suffix", minEva: 0.03f, maxEva: 0.06f, minPen: 3, maxPen: 7, statClass: "Spear"),
            new Affix("of Stride", "Suffix", minMove: 0.08f, maxMove: 0.15f, minEva: 0.02f, maxEva: 0.05f, statClass: "Spear"),
            // Spellblade
            new Affix("of the Bastion", "Suffix", minEs: 20, maxEs: 45, minDef: 2, maxDef: 5, statClass: "Spellblade"),
            new Affix("of Consecration", "Suffix", minMana: 15, maxMana: 30, minManaRegen: 2, maxManaRegen: 4, statClass: "Spellblade"),
            new Affix("of the Sigil", "Suffix", statClass: "Spellblade", minSealDur: 0.10f, maxSealDur: 0.22f, minManaCostRed: 0.04f, maxManaCostRed: 0.09f),
            // Barbarian
            new Affix("of Fury", "Suffix", minLife: 20, maxLife: 40, minPen: 3, maxPen: 6, statClass: "Barbarian"),
            new Affix("of the Ancestors", "Suffix", minLifeRegen: 2, maxLifeRegen: 4, minEnd: 0.02f, maxEnd: 0.04f, statClass: "Barbarian")
        };

        // =========================================================================
        // ACCESSORY AFFIXES
        // =========================================================================
        public static List<Affix> AccessoryPrefixes = new List<Affix>() {
            new Affix("Brisk", "Prefix", minMove: 0.05f, maxMove: 0.10f),
            new Affix("Soaring", "Prefix", minJump: 0.15f, maxJump: 0.30f),
            new Affix("Vital", "Prefix", minLife: 10, maxLife: 25),
            // Warrior
            new Affix("Brawler's", "Prefix", minDmg: 0.05f, maxDmg: 0.10f, minEnd: 0.01f, maxEnd: 0.03f, statClass: "Melee"),
            // Ranger
            new Affix("Marksman's", "Prefix", minDmg: 0.05f, maxDmg: 0.10f, minPen: 3, maxPen: 6, statClass: "Ranged"),
            // Sorcerer
            new Affix("Sorcerer's", "Prefix", minDmg: 0.05f, maxDmg: 0.10f, minMana: 15, maxMana: 30, statClass: "Magic"),
            // Summoner
            new Affix("Summoner's", "Prefix", minDmg: 0.08f, maxDmg: 0.15f, minWard: 10, maxWard: 20, statClass: "Summon"),
            // Druid (Primal)
            new Affix("Primal", "Prefix", minDmg: 0.06f, maxDmg: 0.14f, minWard: 10, maxWard: 25, statClass: "Primal"),
            // Amazon (Spear)
            new Affix("Lancer's", "Prefix", minDmg: 0.06f, maxDmg: 0.14f, minPen: 4, maxPen: 8, statClass: "Spear"),
            // Spellblade
            new Affix("Runic", "Prefix", minDmg: 0.06f, maxDmg: 0.14f, minEs: 15, maxEs: 30, statClass: "Spellblade"),
            new Affix("Aetheric", "Prefix", minMana: 15, maxMana: 30, statClass: "Spellblade", minImbue: 0.10f, maxImbue: 0.20f),
            // Barbarian
            new Affix("Savage", "Prefix", minDmg: 0.06f, maxDmg: 0.14f, minLife: 15, maxLife: 30, statClass: "Barbarian")
        };

        public static List<Affix> AccessorySuffixes = new List<Affix>() {
            new Affix("of Agility", "Suffix", minMove: 0.05f, maxMove: 0.10f, minJump: 0.10f, maxJump: 0.20f),
            new Affix("of Clarity", "Suffix", minMana: 10, maxMana: 20, minManaRegen: 2, maxManaRegen: 4),
            // Warrior
            new Affix("of the Gladiator", "Suffix", minEnd: 0.02f, maxEnd: 0.04f, minLife: 15, maxLife: 30, statClass: "Melee"),
            // Ranger
            new Affix("of the Scout", "Suffix", minEva: 0.03f, maxEva: 0.06f, minPen: 2, maxPen: 5, statClass: "Ranged"),
            // Sorcerer
            new Affix("of the Invoker", "Suffix", minEs: 15, maxEs: 35, minManaRegen: 2, maxManaRegen: 5, statClass: "Magic"),
            // Summoner
            new Affix("of the Ritual", "Suffix", minWard: 15, maxWard: 35, minMinions: 1, maxMinions: 1, statClass: "Summon"),
            // Druid (Primal)
            new Affix("of the Pack", "Suffix", minWard: 15, maxWard: 30, minMinions: 1, maxMinions: 1, statClass: "Primal"),
            // Amazon (Spear)
            new Affix("of the Gale-Maiden", "Suffix", minEva: 0.03f, maxEva: 0.06f, minPen: 3, maxPen: 6, statClass: "Spear"),
            // Spellblade
            new Affix("of the Spellblade", "Suffix", minEs: 15, maxEs: 35, minManaRegen: 2, maxManaRegen: 4, statClass: "Spellblade"),
            new Affix("of Oaths", "Suffix", minDef: 2, maxDef: 5, statClass: "Spellblade", minSealDur: 0.12f, maxSealDur: 0.25f),
            // Barbarian
            new Affix("of the Chieftain", "Suffix", minPen: 4, maxPen: 8, minEnd: 0.02f, maxEnd: 0.04f, statClass: "Barbarian")
        };

        // =========================================================================
        // RUNIC SEAL AFFIXES (Snapshotted onto RunicSealBuff when cast)
        // =========================================================================
        public static List<Affix> SealPrefixes = new List<Affix>() {
            new Affix("Enduring", "Prefix", minEs: 15, maxEs: 30, statClass: "Spellblade", minSealDur: 0.15f, maxSealDur: 0.35f),
            new Affix("Sanctified", "Prefix", minDef: 3, maxDef: 7, minEs: 20, maxEs: 40, statClass: "Spellblade"),
            new Affix("Overcharged", "Prefix", minMana: 15, maxMana: 35, statClass: "Spellblade", minImbue: 0.14f, maxImbue: 0.28f),
            new Affix("Zealous", "Prefix", minDmg: 0.08f, maxDmg: 0.16f, minPen: 4, maxPen: 9, statClass: "Spellblade"),
            new Affix("Bulwark's", "Prefix", minLife: 15, maxLife: 35, minEnd: 0.02f, maxEnd: 0.05f, statClass: "Spellblade"),
            new Affix("Hasted", "Prefix", minSpd: 0.08f, maxSpd: 0.15f, minMove: 0.05f, maxMove: 0.10f, statClass: "Spellblade")
        };

        public static List<Affix> SealSuffixes = new List<Affix>() {
            new Affix("of Permanence", "Suffix", minManaRegen: 2, maxManaRegen: 5, statClass: "Spellblade", minSealDur: 0.15f, maxSealDur: 0.35f),
            new Affix("of the Aegis", "Suffix", minDef: 3, maxDef: 6, minEs: 25, maxEs: 50, statClass: "Spellblade"),
            new Affix("of Spellweaving", "Suffix", minCrit: 8, maxCrit: 16, statClass: "Spellblade", minManaCostRed: 0.06f, maxManaCostRed: 0.12f),
            new Affix("of Retribution", "Suffix", minDmg: 0.08f, maxDmg: 0.16f, minPen: 5, maxPen: 10, statClass: "Spellblade"),
            new Affix("of Imbuement", "Suffix", minEs: 15, maxEs: 30, statClass: "Spellblade", minImbue: 0.12f, maxImbue: 0.25f),
            new Affix("of Swift Oaths", "Suffix", minSpd: 0.08f, maxSpd: 0.15f, minMove: 0.06f, maxMove: 0.12f, statClass: "Spellblade")
        };

        private static bool IsTrueAccessory(Item item) => item.accessory && item.ModItem is not AtlasMightyWeapon && item.ModItem is not IMightyWeapon;

        public static bool IsValidForAffixes(Item item)
        {
            return item != null
                && !item.IsAir
                && item.maxStack == 1
                && (item.damage > 0 || item.accessory || item.defense > 0 || item.ModItem is ISpellbladeSeal)
                && !(item.ModItem is global::WarpedAtlas.Content.Items.Uniques.AtlasUniqueItem);
        }

        public static bool CanModifyAffixes(Item item)
        {
            return IsValidForAffixes(item) && !item.GetGlobalItem<AtlasGlobalItem>().IsBloodTempered;
        }

        public static List<Affix> GetPool(Item item, string type)
        {
            if (item.ModItem is ISpellbladeSeal)
            {
                return type == "Prefix" ? SealPrefixes : SealSuffixes;
            }

            List<Affix> rawPool;
            if (IsTrueAccessory(item)) rawPool = type == "Prefix" ? AccessoryPrefixes : AccessorySuffixes;
            else if (item.defense > 0) rawPool = type == "Prefix" ? ArmorPrefixes : ArmorSuffixes;
            else rawPool = type == "Prefix" ? WeaponPrefixes : WeaponSuffixes;

            string allowedStatClass = null;

            if (item.ModItem is ISpellbladeCampaignGear || item.ModItem is RunicCovenantSetPiece)
            {
                allowedStatClass = "Spellblade";
            }
            else if (!IsTrueAccessory(item) && item.defense == 0 && item.damage > 0)
            {
                if (item.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>()) allowedStatClass = "Primal";
                else if (item.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>()) allowedStatClass = "Spear";
                else if (item.DamageType == ModContent.GetInstance<SpellbladeDamageClass>()) allowedStatClass = "Spellblade";
                else if (item.DamageType == ModContent.GetInstance<BarbarianDamageClass>()) allowedStatClass = "Barbarian";
                else if (item.DamageType.CountsAsClass(DamageClass.Melee)) allowedStatClass = "Melee";
                else if (item.DamageType.CountsAsClass(DamageClass.Ranged)) allowedStatClass = "Ranged";
                else if (item.DamageType.CountsAsClass(DamageClass.Magic)) allowedStatClass = "Magic";
                else if (item.DamageType.CountsAsClass(DamageClass.Summon)) allowedStatClass = "Summon";
            }

            if (string.IsNullOrEmpty(allowedStatClass))
            {
                string playerClass = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>().ChosenClass;
                allowedStatClass = playerClass switch {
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

            return rawPool.Where(aff => aff.StatClass == "Generic" || aff.StatClass == allowedStatClass).ToList();
        }

        public override bool AllowPrefix(Item item, int pre)
        {
            if (IsValidForAffixes(item)) return false;
            return true;
        }

        public override int ChoosePrefix(Item item, Terraria.Utilities.UnifiedRandom rand)
        {
            if (IsValidForAffixes(item)) return 0;
            return base.ChoosePrefix(item, rand);
        }

        public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
        {
            if (item.damage > 0 && !IsTrueAccessory(item))
            {
                foreach (var aff in Prefixes.Concat(Suffixes)) damage += aff.CurrentDamage;
                if (TemperTier > 0) damage += TemperTier * 0.04f;
            }
        }

        public override float UseSpeedMultiplier(Item item, Player player)
        {
            if (item.damage > 0 && !IsTrueAccessory(item))
            {
                float mult = 1f;
                foreach (var aff in Prefixes.Concat(Suffixes)) mult += aff.CurrentSpeed;
                if (TemperTier > 0) mult += TemperTier * 0.02f;
                return mult;
            }
            return 1f;
        }

        public override void ModifyWeaponCrit(Item item, Player player, ref float crit)
        {
            if (item.damage > 0 && !IsTrueAccessory(item))
            {
                foreach (var aff in Prefixes.Concat(Suffixes)) crit += aff.CurrentCrit;
                if (TemperTier > 0) crit += TemperTier * 1f;
            }
        }

        public override void HoldItem(Item item, Player player)
        {
            if (item.ModItem is ISpellbladeSeal)
                return;

            if (item.damage > 0 && !IsTrueAccessory(item))
            {
                var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                var sbPlayer = player.GetModPlayer<SpellbladePassivePlayer>();

                foreach (var aff in Prefixes.Concat(Suffixes))
                {
                    player.statManaMax2 += aff.CurrentMana;
                    player.manaRegen += aff.CurrentManaRegen;
                    player.jumpSpeedBoost += aff.CurrentJump;
                    player.statLifeMax2 += aff.CurrentLife;
                    player.lifeRegen += aff.CurrentLifeRegen;
                    player.GetArmorPenetration(DamageClass.Generic) += aff.CurrentArmorPen;

                    prog.MaxEnergyShield += aff.CurrentEnergyShield;
                    prog.MaxWard += aff.CurrentWard;
                    prog.EvasionChance += aff.CurrentEvasion;
                    player.endurance += aff.CurrentEndurance;
                    player.maxMinions += aff.CurrentMinions;

                    sbPlayer.BonusImbuementPower += aff.CurrentImbuementPower;
                    sbPlayer.BonusSealDuration += aff.CurrentSealDuration;
                    player.manaCost -= aff.CurrentManaCostReduction;
                }
            }
        }

        public override void UpdateEquip(Item item, Player player)
        {
            if (IsTrueAccessory(item) || item.defense > 0)
            {
                var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                var sbPlayer = player.GetModPlayer<SpellbladePassivePlayer>();

                foreach (var aff in Prefixes.Concat(Suffixes))
                {
                    player.statDefense += aff.CurrentDefense;
                    player.moveSpeed += aff.CurrentMoveSpeed;

                    player.statManaMax2 += aff.CurrentMana;
                    player.manaRegen += aff.CurrentManaRegen;
                    player.jumpSpeedBoost += aff.CurrentJump;
                    player.statLifeMax2 += aff.CurrentLife;
                    player.lifeRegen += aff.CurrentLifeRegen;
                    player.GetArmorPenetration(DamageClass.Generic) += aff.CurrentArmorPen;

                    prog.MaxEnergyShield += aff.CurrentEnergyShield;
                    prog.MaxWard += aff.CurrentWard;
                    prog.EvasionChance += aff.CurrentEvasion;
                    player.endurance += aff.CurrentEndurance;
                    player.maxMinions += aff.CurrentMinions;

                    sbPlayer.BonusImbuementPower += aff.CurrentImbuementPower;
                    sbPlayer.BonusSealDuration += aff.CurrentSealDuration;
                    player.manaCost -= aff.CurrentManaCostReduction;

                    if (IsTrueAccessory(item))
                    {
                        DamageClass dmgClass = aff.StatClass switch {
                            "Melee" => DamageClass.Melee,
                            "Ranged" => DamageClass.Ranged,
                            "Magic" => DamageClass.Magic,
                            "Summon" => DamageClass.Summon,
                            "Primal" => ModContent.GetInstance<DruidPrimalDamageClass>(),
                            "Spear" => ModContent.GetInstance<AmazonSpearDamageClass>(),
                            "Spellblade" => ModContent.GetInstance<SpellbladeDamageClass>(),
                            "Barbarian" => ModContent.GetInstance<BarbarianDamageClass>(),
                            _ => DamageClass.Generic
                        };

                        player.GetDamage(dmgClass) += aff.CurrentDamage;
                        player.GetCritChance(dmgClass) += aff.CurrentCrit;
                        player.GetAttackSpeed(dmgClass) += aff.CurrentSpeed;
                    }
                }
            }
        }

        public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
        {
            if (CurrentTier == ItemTier.Unique) return;

            if (Prefixes.Count > 0 || Suffixes.Count > 0)
            {
                string originalName = item.Name;
                string newName = originalName;
                if (Prefixes.Count > 0) newName = $"{Prefixes[0].Name} {newName}";
                if (Suffixes.Count > 0) newName = $"{newName} {Suffixes[0].Name}";

                bool isSetPiece = item.ModItem is AtlasSetItem;
                Color tierColor = isSetPiece
                    ? AtlasSetItem.SetGreen
                    : (CurrentTier == ItemTier.Rare ? new Color(255, 255, 102) : new Color(136, 136, 255));

                var nameLine = tooltips.FirstOrDefault(l => l.Name == "ItemName" && l.Mod == "Terraria");
                if (nameLine != null) { nameLine.Text = newName; nameLine.OverrideColor = tierColor; }

                var defenseLine = tooltips.FirstOrDefault(l => l.Name == "Defense" && l.Mod == "Terraria");
                if (defenseLine != null && item.defense > 0)
                {
                    int bonusDef = 0;
                    foreach (var aff in Prefixes.Concat(Suffixes)) bonusDef += aff.CurrentDefense;
                    if (bonusDef != 0)
                    {
                        int totalDef = item.defense + bonusDef;
                        defenseLine.Text = $"{totalDef} defense";
                    }
                }

                foreach (var aff in Prefixes.Concat(Suffixes))
                {
                    string text = $"[{aff.Type}] {aff.Name}: ";
                    if (aff.CurrentDamage != 0) text += $"{(aff.CurrentDamage * 100):+0;-0}% {aff.StatClass} Damage. ";
                    if (aff.CurrentSpeed != 0) text += $"{(aff.CurrentSpeed * 100):+0;-0}% Speed. ";
                    if (aff.CurrentCrit != 0) text += $"{aff.CurrentCrit:+0;-0}% {aff.StatClass} Crit. ";
                    if (aff.CurrentDefense != 0) text += $"{aff.CurrentDefense:+0;-0} Defense. ";
                    if (aff.CurrentMoveSpeed != 0) text += $"{(aff.CurrentMoveSpeed * 100):+0;-0}% Move Speed. ";

                    if (aff.CurrentMana != 0) text += $"{aff.CurrentMana:+0;-0} Max Mana. ";
                    if (aff.CurrentManaRegen != 0) text += $"{aff.CurrentManaRegen:+0;-0} Mana Regen. ";
                    if (aff.CurrentJump != 0) text += $"{(aff.CurrentJump * 100):+0;-0}% Jump Height. ";
                    if (aff.CurrentLife != 0) text += $"{aff.CurrentLife:+0;-0} Max Life. ";
                    if (aff.CurrentLifeRegen != 0) text += $"{aff.CurrentLifeRegen:+0;-0} Life Regen. ";

                    if (aff.CurrentEnergyShield != 0) text += $"{aff.CurrentEnergyShield:+0;-0} Max Energy Shield. ";
                    if (aff.CurrentWard != 0) text += $"{aff.CurrentWard:+0;-0} Max Spirit Ward. ";
                    if (aff.CurrentEvasion != 0) text += $"{(aff.CurrentEvasion * 100):+0;-0}% Evasion Chance. ";
                    if (aff.CurrentEndurance != 0) text += $"{(aff.CurrentEndurance * 100):+0;-0}% Damage Reduction. ";
                    if (aff.CurrentArmorPen != 0) text += $"{aff.CurrentArmorPen:+0;-0} Armor Penetration. ";
                    if (aff.CurrentMinions != 0) text += $"{aff.CurrentMinions:+0;-0} Max Minions. ";

                    if (aff.CurrentImbuementPower != 0) text += $"{(aff.CurrentImbuementPower * 100):+0;-0}% Imbuement Power. ";
                    if (aff.CurrentSealDuration != 0) text += $"{(aff.CurrentSealDuration * 100):+0;-0}% Seal Duration. ";
                    if (aff.CurrentManaCostReduction != 0) text += $"{(-aff.CurrentManaCostReduction * 100):+0;-0}% Mana Cost. ";

                    tooltips.Add(new TooltipLine(Mod, $"Atlas{aff.Name}", text) { OverrideColor = new Color(170, 170, 255) });
                }
            }

            if (BloodLevel > 0 || BloodExp > 0 || TemperTier > 0)
            {
                string nextReq = BloodLevel >= 10 ? "MAX" : $"{BloodExp}/{GetBloodExpForNextLevel(BloodLevel)}";
                tooltips.Add(new TooltipLine(Mod, "TonalliBloodProgress", $"[Blood-Forge] Lv.{BloodLevel} ({nextReq} XP) | Temper Tier {TemperTier}")
                {
                    OverrideColor = new Color(255, 105, 95)
                });
                if (TemperTier > 0)
                {
                    tooltips.Add(new TooltipLine(Mod, "TonalliTemperStats", $"[Temper Bonus] +{TemperTier * 4}% Damage | +{TemperTier * 2}% Attack Speed | +{TemperTier}% Crit")
                    {
                        OverrideColor = new Color(255, 185, 120)
                    });
                }
            }

            if (IsBloodTempered)
            {
                tooltips.Add(new TooltipLine(Mod, "TonalliTemperedLock", "[Tonalli-Tempered: Affixes Locked]")
                {
                    OverrideColor = new Color(255, 130, 80)
                });
            }

            if (IsValidForAffixes(item) && item.damage > 0 && !IsTrueAccessory(item))
            {
                Player player = Main.LocalPlayer;
                float classSpeed = player.GetAttackSpeed(item.DamageType);
                float customSpeed = UseSpeedMultiplier(item, player);
                float totalSpeed = classSpeed * customSpeed;

                int finalUseTime = (int)System.Math.Max(1, item.useTime / totalSpeed);
                float aps = 60f / finalUseTime;
                var speedLine = tooltips.Find(l => l.Name == "Speed" && l.Mod == "Terraria");
                if (speedLine != null)
                {
                    speedLine.Text += $"  [{aps:0.00} Attacks/Sec | {finalUseTime} Frames]";
                    speedLine.OverrideColor = new Color(210, 210, 210);
                }
            }
        }

        // --- SAVING & LOADING ---
        public override void SaveData(Item item, TagCompound tag)
        {
            tag["CurrentTier"] = (int)CurrentTier;
            tag["IsBloodTempered"] = IsBloodTempered;
            tag["BloodExp"] = BloodExp;
            tag["BloodLevel"] = BloodLevel;
            tag["TemperTier"] = TemperTier;
            tag["AllocatedMicroNodes"] = AllocatedMicroNodes;
            tag["Prefixes"] = Prefixes.Where(p => p != null).Select(p => SerializeAffix(p)).ToList();
            tag["Suffixes"] = Suffixes.Where(s => s != null).Select(s => SerializeAffix(s)).ToList();
        }

        public override void LoadData(Item item, TagCompound tag)
        {
            if (tag.ContainsKey("CurrentTier")) CurrentTier = (ItemTier)tag.GetInt("CurrentTier");
            if (tag.ContainsKey("IsBloodTempered")) IsBloodTempered = tag.GetBool("IsBloodTempered");
            if (tag.ContainsKey("BloodExp")) BloodExp = tag.GetInt("BloodExp");
            if (tag.ContainsKey("BloodLevel")) BloodLevel = tag.GetInt("BloodLevel");
            if (tag.ContainsKey("TemperTier")) TemperTier = tag.GetInt("TemperTier");
            if (tag.ContainsKey("AllocatedMicroNodes")) AllocatedMicroNodes = new List<int>(tag.GetList<int>("AllocatedMicroNodes"));
            if (tag.ContainsKey("Prefixes")) Prefixes = tag.GetList<TagCompound>("Prefixes").Select(DeserializeAffix).Where(a => a != null).ToList();
            if (tag.ContainsKey("Suffixes")) Suffixes = tag.GetList<TagCompound>("Suffixes").Select(DeserializeAffix).Where(a => a != null).ToList();
        }

        public override void NetSend(Item item, BinaryWriter writer)
        {
            writer.Write((byte)CurrentTier);
            writer.Write(IsBloodTempered);
            writer.Write(BloodExp);
            writer.Write(BloodLevel);
            writer.Write(TemperTier);
        }

        public override void NetReceive(Item item, BinaryReader reader)
        {
            CurrentTier = (ItemTier)reader.ReadByte();
            IsBloodTempered = reader.ReadBoolean();
            BloodExp = reader.ReadInt32();
            BloodLevel = reader.ReadInt32();
            TemperTier = reader.ReadInt32();
        }

        private TagCompound SerializeAffix(Affix aff) => new TagCompound {
            ["Name"] = aff.Name, ["Damage"] = aff.CurrentDamage, ["Speed"] = aff.CurrentSpeed,
            ["Crit"] = aff.CurrentCrit, ["Defense"] = aff.CurrentDefense, ["MoveSpeed"] = aff.CurrentMoveSpeed,
            ["StatClass"] = aff.StatClass,
            ["Mana"] = aff.CurrentMana, ["ManaRegen"] = aff.CurrentManaRegen,
            ["Jump"] = aff.CurrentJump, ["Life"] = aff.CurrentLife, ["LifeRegen"] = aff.CurrentLifeRegen,
            ["EnergyShield"] = aff.CurrentEnergyShield, ["Ward"] = aff.CurrentWard, ["Evasion"] = aff.CurrentEvasion,
            ["Endurance"] = aff.CurrentEndurance, ["ArmorPen"] = aff.CurrentArmorPen, ["Minions"] = aff.CurrentMinions,
            ["ImbuementPower"] = aff.CurrentImbuementPower, ["SealDuration"] = aff.CurrentSealDuration,
            ["ManaCostReduction"] = aff.CurrentManaCostReduction
        };

        private Affix DeserializeAffix(TagCompound tag)
        {
            string name = tag.GetString("Name");
            var template = WeaponPrefixes
                .Concat(WeaponSuffixes)
                .Concat(ArmorPrefixes)
                .Concat(ArmorSuffixes)
                .Concat(AccessoryPrefixes)
                .Concat(AccessorySuffixes)
                .Concat(SealPrefixes)
                .Concat(SealSuffixes)
                .FirstOrDefault(a => a.Name == name)
                ?? HeartStoneRegistry.FindSignatureAffix(name);
            if (template == null) return null;

            var aff = (Affix)template.Clone();
            aff.CurrentDamage = tag.GetFloat("Damage");
            aff.CurrentSpeed = tag.GetFloat("Speed");
            aff.CurrentCrit = tag.GetInt("Crit");
            aff.CurrentDefense = tag.GetInt("Defense");
            aff.CurrentMoveSpeed = tag.GetFloat("MoveSpeed");
            aff.StatClass = tag.ContainsKey("StatClass") ? tag.GetString("StatClass") : "Generic";

            aff.CurrentMana = tag.GetInt("Mana");
            aff.CurrentManaRegen = tag.GetInt("ManaRegen");
            aff.CurrentJump = tag.GetFloat("Jump");
            aff.CurrentLife = tag.GetInt("Life");
            aff.CurrentLifeRegen = tag.GetInt("LifeRegen");

            aff.CurrentEnergyShield = tag.GetInt("EnergyShield");
            aff.CurrentWard = tag.GetInt("Ward");
            aff.CurrentEvasion = tag.GetFloat("Evasion");
            aff.CurrentEndurance = tag.GetFloat("Endurance");
            aff.CurrentArmorPen = tag.GetInt("ArmorPen");
            aff.CurrentMinions = tag.GetInt("Minions");

            if (tag.ContainsKey("ImbuementPower")) aff.CurrentImbuementPower = tag.GetFloat("ImbuementPower");
            if (tag.ContainsKey("SealDuration")) aff.CurrentSealDuration = tag.GetFloat("SealDuration");
            if (tag.ContainsKey("ManaCostReduction")) aff.CurrentManaCostReduction = tag.GetFloat("ManaCostReduction");

            return aff;
        }

        public override void OnSpawn(Item item, IEntitySource source)
        {
            if (IsValidForAffixes(item) && CurrentTier != ItemTier.Unique)
            {
                if (source is EntitySource_Loot || source is EntitySource_Parent || source is EntitySource_ItemOpen)
                {
                    int roll = Main.rand.Next(100);

                    if (roll < 10)
                    {
                        CurrentTier = ItemTier.Rare;
                        var prePool = GetPool(item, "Prefix");
                        var sufPool = GetPool(item, "Suffix");

                        int preCount = Main.rand.Next(1, 4);
                        int sufCount = Main.rand.Next(1, 4);

                        for (int i = 0; i < preCount; i++)
                        {
                            var available = prePool.Where(p => !Prefixes.Any(existing => existing.Name == p.Name)).ToList();
                            if (available.Count > 0) Prefixes.Add(available[Main.rand.Next(available.Count)].CloneAndRoll());
                        }
                        for (int i = 0; i < sufCount; i++)
                        {
                            var available = sufPool.Where(s => !Suffixes.Any(existing => existing.Name == s.Name)).ToList();
                            if (available.Count > 0) Suffixes.Add(available[Main.rand.Next(available.Count)].CloneAndRoll());
                        }
                    }
                    else if (roll < 50)
                    {
                        CurrentTier = ItemTier.Magic;
                        if (Main.rand.NextBool())
                        {
                            var pool = GetPool(item, "Prefix");
                            Prefixes.Add(pool[Main.rand.Next(pool.Count)].CloneAndRoll());
                        }
                        else
                        {
                            var pool = GetPool(item, "Suffix");
                            Suffixes.Add(pool[Main.rand.Next(pool.Count)].CloneAndRoll());
                        }
                    }
                }
            }
        }
    }
}
