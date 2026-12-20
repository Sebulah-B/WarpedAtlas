using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Items;
using WarpedAtlas.Content.Projectiles;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Classes
{
    #region Spellblade Damage Class, Imbuement Types, Seal Interfaces & Buffs

    public class SpellbladeDamageClass : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            if (damageClass == DamageClass.Generic)
                return StatInheritanceData.Full;

            if (damageClass == DamageClass.Magic)
                return new StatInheritanceData(damageInheritance: 1f, critChanceInheritance: 1f, attackSpeedInheritance: 0f, armorPenInheritance: 1f, knockbackInheritance: 0f);

            if (damageClass == DamageClass.Melee)
                return new StatInheritanceData(damageInheritance: 0f, critChanceInheritance: 0f, attackSpeedInheritance: 1f, armorPenInheritance: 0f, knockbackInheritance: 1f);

            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(DamageClass damageClass)
        {
            return damageClass == DamageClass.Magic || damageClass == DamageClass.Melee;
        }

        public override bool UseStandardCritCalcs => true;
    }

    public enum SpellbladeImbuement
    {
        None = 0,
        SolarAegis = 1,
        Frostbrand = 2,
        StormEdge = 3
    }

    public interface ISpellbladeWeapon
    {
        SpellbladeImbuement SignatureImbuement { get; }
    }

    public interface ISpellbladeSeal
    {
        int SealId { get; }
    }

    public interface ISpellbladeCampaignGear { }

    public class SpellbladeImbuementBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.WeaponImbueGold;

        public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;

        public override void Update(Player player, ref int buffIndex)
        {
            var sp = player.GetModPlayer<SpellbladePassivePlayer>();
            if (sp.ActiveImbuement == SpellbladeImbuement.None || sp.ImbuementTicks <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }
            player.buffTime[buffIndex] = sp.ImbuementTicks;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            var sp = Main.LocalPlayer.GetModPlayer<SpellbladePassivePlayer>();
            if (sp.HasTriRunicConvergence && sp.ActiveImbuement != SpellbladeImbuement.None)
            {
                buffName = "Imbued: Tri-Runic Convergence";
                tip = "All three Imbuements active simultaneously: Solar ES Restore, Frostbrand Defense & Rime Shatter, and Storm-Edge Speed & Chain Lightning.";
                rare = ItemRarityID.Purple;
                return;
            }

            (buffName, tip, rare) = sp.ActiveImbuement switch
            {
                SpellbladeImbuement.SolarAegis => ("Imbued: Solar Aegis", "Swings launch radiant arcs and restore Energy Shield.", ItemRarityID.Yellow),
                SpellbladeImbuement.Frostbrand => ("Imbued: Frostbrand", "Swings inflict Frostburn and grant +10 Defense.", ItemRarityID.Cyan),
                SpellbladeImbuement.StormEdge => ("Imbued: Storm-Edge", "Swings arc lightning and grant +15% Attack Speed.", ItemRarityID.Blue),
                _ => ("Arcane Imbuement", "Blade infused with runic magic.", ItemRarityID.White)
            };
        }
    }

    public class RunicSealBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.MagicPower;

        public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;

        public override void Update(Player player, ref int buffIndex)
        {
            var sp = player.GetModPlayer<SpellbladePassivePlayer>();
            if (sp.ActiveSealId == 0 || sp.SealTicks <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }
            player.buffTime[buffIndex] = sp.SealTicks;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            var sp = Main.LocalPlayer.GetModPlayer<SpellbladePassivePlayer>();
            (buffName, tip, rare) = sp.ActiveSealId switch
            {
                1 => ("Seal of Sanctuary", "+15 Defense, +8% Endurance, and +60 Max Energy Shield.", ItemRarityID.Cyan),
                2 => ("Seal of Retribution", "+15% Spellblade Damage; taking damage fires homing arcane bolts.", ItemRarityID.Yellow),
                3 => ("Seal of the Tempest", "+18% Spellblade Attack Speed, +15% Move Speed, +8 Mana Regen & +4 Mana on hit.", ItemRarityID.LightPurple),
                4 => ("Seal of the Sovereign", "+18% Spellblade Damage, +18 Defense, +18 Armor Pen & +80 Max Energy Shield.", ItemRarityID.Lime),
                5 => ("Seal of the Sun-Devourer", "+20% Spellblade Damage, +18 Defense, +10% Endurance, +80 Max ES, +25% Imbuement Power, +15% Crit & retaliatory bolts.", ItemRarityID.Red),
                6 => ("Seal of the Runic Covenant", "+16% Spellblade Damage, +14 Defense, +65 Max ES & +6 Mana Regen.", ItemRarityID.Cyan),
                _ => ("Runic Seal", "Empowered by a Runic Seal.", ItemRarityID.White)
            };

            string snapshotLine = sp.BuildSnapshottedSealSummary();
            if (!string.IsNullOrEmpty(snapshotLine))
            {
                tip += $"\nSnapshotted Seal Mods: {snapshotLine}";
            }
        }
    }

    /// <summary>
    /// 4-Piece Set Buff granted alongside the Seal buff when holding or casting Seal of the Runic Covenant.
    /// </summary>
    public class CovenantConvergenceBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Clairvoyance;

        public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;

        public override void Update(Player player, ref int buffIndex)
        {
            var sp = player.GetModPlayer<SpellbladePassivePlayer>();
            if (sp.CovenantConvergenceTicks <= 0 && !sp.Holding4PcCovenantSeal)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }

            if (sp.CovenantConvergenceTicks > 0)
            {
                player.buffTime[buffIndex] = sp.CovenantConvergenceTicks;
            }
            else
            {
                player.buffTime[buffIndex] = 2;
            }
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            buffName = "Tri-Runic Convergence (4-Piece Covenant)";
            tip = "+15% Spellblade Damage.\nYour active Imbuement simultaneously triggers Solar Aegis, Frostbrand, and Storm-Edge effects.\nEvery 3rd Spellblade swing fires a synchronized 3-element Triad Volley.";
            rare = ItemRarityID.Purple;
        }
    }

    #endregion

    #region Spellblade Passive, Seal Snapshotting & Combat Engine

    public class SpellbladePassivePlayer : ModPlayer
    {
        // Additive Passive Trackers
        public float BonusImbuementPower;
        public float BonusSealDuration;
        public float BonusEsFromDefensePct;

        // 8 Path Notable & Keystone Flags
        public bool KS_ManaForgedEdge;    // Dir 0 Inner: Blade hits refund 8 Mana; spending Mana grants 4s +20% Spellblade Dmg
        public bool KS_ArcaneOverflow;    // Dir 0 Outer: >=80% Mana launches extra Runic Wave; <20% Mana grants +30% Atk Speed
        public bool KS_ConsecratedStrike; // Dir 1 Inner: Solar Aegis hits restore 6% Max ES
        public bool KS_RadiantJudgement;  // Dir 1 Outer: Casting Solar Imbuement grants 6s +12% Endurance & burns nearby foes
        public bool KS_ArcingSteel;       // Dir 2 Inner: Storm-Edge arcs lightning to 2 nearby enemies
        public bool KS_TempestConduit;    // Dir 2 Outer: Storm Crits grant 3s +25% Move Speed & +20% Attack Speed
        public bool KS_GlacialWard;       // Dir 3 Inner: Frostbrand grants +15 Defense & +8% Endurance
        public bool KS_RimeShatter;       // Dir 3 Outer: Crits on Frostburned foes shatter for 60% AoE damage
        public bool KS_RunicPlate;        // Dir 4 Inner: 100% of Defense added to Max Energy Shield
        public bool KS_UnbrokenAegis;     // Dir 4 Outer: ES recharges at 35% rate even during recharge delay
        public bool KS_EmpoweredSeals;    // Dir 5 Inner: Seals last 50% longer & grant +15% Spellblade Damage
        public bool KS_TwinSeals;         // Dir 5 Outer: Activating a Seal erupts a 200px Runic Nova scaling with Max ES
        public bool KS_AegisRetaliation;  // Dir 6 Inner: Taking damage while ES > 0 fires 2 homing arcane bolts
        public bool KS_ShatterNova;       // Dir 6 Outer: When ES breaks, detonate for 200% Max ES & gain 2s +25% Endurance
        public bool KS_ManaPiercer;       // Dir 7 Inner: +1 Armor Pen per 15 Max Mana
        public bool KS_AethericSmite;     // Dir 7 Outer: Crits vs enemies >75% HP deal +45% Final Dmg & inflict Ichor

        // Set & Unique Flags
        public bool HasCovenant2Pc;
        public bool HasCovenant3Pc;
        public bool Holding4PcCovenantSeal;
        public bool HasUnbrokenOathAmulet;
        public bool HasEmptyWellCatalyst;

        // Runtime Combat State
        public SpellbladeImbuement ActiveImbuement = SpellbladeImbuement.None;
        public int ImbuementTicks;
        public int ActiveSealId; // 0=None, 1=Sanctuary, 2=Retribution, 3=Tempest, 4=Sovereign, 5=Sun-Devourer, 6=Covenant
        public int SealTicks;
        public int CovenantConvergenceTicks;
        public int CovenantTriadCounter;

        public int SpellWeaveBuffTicks;
        public int RadiantJudgementTicks;
        public int TempestConduitTicks;
        public int ShatterEnduranceTicks;

        // Snapshotted Seal Affix Stats
        public float SnapSealDamage;
        public float SnapSealSpeed;
        public int SnapSealCrit;
        public int SnapSealDefense;
        public float SnapSealMoveSpeed;
        public int SnapSealMana;
        public int SnapSealManaRegen;
        public int SnapSealLife;
        public int SnapSealLifeRegen;
        public int SnapSealES;
        public int SnapSealWard;
        public float SnapSealEvasion;
        public float SnapSealEndurance;
        public int SnapSealArmorPen;
        public float SnapSealImbuementPower;
        public float SnapSealManaCostRed;

        private int _manaRefundCooldown;
        private int _arcCooldown;
        private int _retaliationCooldown;
        private int _esRestoreCooldown;
        private float _lastTickEs;

        public bool HasTriRunicConvergence => CovenantConvergenceTicks > 0 || Holding4PcCovenantSeal;

        public override void ResetEffects()
        {
            BonusImbuementPower = 0f;
            BonusSealDuration = 0f;
            BonusEsFromDefensePct = 0f;

            KS_ManaForgedEdge = KS_ArcaneOverflow = false;
            KS_ConsecratedStrike = KS_RadiantJudgement = false;
            KS_ArcingSteel = KS_TempestConduit = false;
            KS_GlacialWard = KS_RimeShatter = false;
            KS_RunicPlate = KS_UnbrokenAegis = false;
            KS_EmpoweredSeals = KS_TwinSeals = false;
            KS_AegisRetaliation = KS_ShatterNova = false;
            KS_ManaPiercer = KS_AethericSmite = false;

            HasCovenant2Pc = false;
            HasCovenant3Pc = false;
            Holding4PcCovenantSeal = false;
            HasUnbrokenOathAmulet = false;
            HasEmptyWellCatalyst = false;

            if (ImbuementTicks > 0)
            {
                ImbuementTicks--;
                if (ImbuementTicks == 0) ActiveImbuement = SpellbladeImbuement.None;
            }
            if (SealTicks > 0)
            {
                SealTicks--;
                if (SealTicks == 0)
                {
                    ActiveSealId = 0;
                    ClearSealSnapshot();
                }
            }
            if (CovenantConvergenceTicks > 0)
            {
                CovenantConvergenceTicks--;
            }

            if (SpellWeaveBuffTicks > 0) SpellWeaveBuffTicks--;
            if (RadiantJudgementTicks > 0) RadiantJudgementTicks--;
            if (TempestConduitTicks > 0) TempestConduitTicks--;
            if (ShatterEnduranceTicks > 0) ShatterEnduranceTicks--;

            if (_manaRefundCooldown > 0) _manaRefundCooldown--;
            if (_arcCooldown > 0) _arcCooldown--;
            if (_retaliationCooldown > 0) _retaliationCooldown--;
            if (_esRestoreCooldown > 0) _esRestoreCooldown--;
        }

        public override void UpdateBadLifeRegen()
        {
            if (HasEmptyWellCatalyst)
            {
                if (Player.manaRegen > 0) Player.manaRegen = 0;
                Player.manaRegenCount = 0;
            }
        }

        public void ClearSealSnapshot()
        {
            SnapSealDamage = 0f;
            SnapSealSpeed = 0f;
            SnapSealCrit = 0;
            SnapSealDefense = 0;
            SnapSealMoveSpeed = 0f;
            SnapSealMana = 0;
            SnapSealManaRegen = 0;
            SnapSealLife = 0;
            SnapSealLifeRegen = 0;
            SnapSealES = 0;
            SnapSealWard = 0;
            SnapSealEvasion = 0f;
            SnapSealEndurance = 0f;
            SnapSealArmorPen = 0;
            SnapSealImbuementPower = 0f;
            SnapSealManaCostRed = 0f;
        }

        private float SnapshotSealAffixes(Item sealItem)
        {
            ClearSealSnapshot();
            if (sealItem == null || sealItem.IsAir || !sealItem.TryGetGlobalItem(out AtlasGlobalItem gItem))
                return 0f;

            float sealDurBonus = 0f;
            foreach (Affix aff in gItem.Prefixes.Concat(gItem.Suffixes))
            {
                SnapSealDamage += aff.CurrentDamage;
                SnapSealSpeed += aff.CurrentSpeed;
                SnapSealCrit += aff.CurrentCrit;
                SnapSealDefense += aff.CurrentDefense;
                SnapSealMoveSpeed += aff.CurrentMoveSpeed;
                SnapSealMana += aff.CurrentMana;
                SnapSealManaRegen += aff.CurrentManaRegen;
                SnapSealLife += aff.CurrentLife;
                SnapSealLifeRegen += aff.CurrentLifeRegen;
                SnapSealES += aff.CurrentEnergyShield;
                SnapSealWard += aff.CurrentWard;
                SnapSealEvasion += aff.CurrentEvasion;
                SnapSealEndurance += aff.CurrentEndurance;
                SnapSealArmorPen += aff.CurrentArmorPen;
                SnapSealImbuementPower += aff.CurrentImbuementPower;
                SnapSealManaCostRed += aff.CurrentManaCostReduction;
                sealDurBonus += aff.CurrentSealDuration;
            }
            return sealDurBonus;
        }

        public string BuildSnapshottedSealSummary()
        {
            List<string> parts = new();
            if (SnapSealDamage != 0) parts.Add($"{(SnapSealDamage * 100):+0;-0}% Dmg");
            if (SnapSealSpeed != 0) parts.Add($"{(SnapSealSpeed * 100):+0;-0}% Spd");
            if (SnapSealCrit != 0) parts.Add($"{SnapSealCrit:+0;-0}% Crit");
            if (SnapSealDefense != 0) parts.Add($"{SnapSealDefense:+0;-0} Def");
            if (SnapSealES != 0) parts.Add($"{SnapSealES:+0;-0} ES");
            if (SnapSealMana != 0) parts.Add($"{SnapSealMana:+0;-0} Mana");
            if (SnapSealManaRegen != 0) parts.Add($"{SnapSealManaRegen:+0;-0} Mana Regen");
            if (SnapSealImbuementPower != 0) parts.Add($"{(SnapSealImbuementPower * 100):+0;-0}% Imbue Power");
            if (SnapSealArmorPen != 0) parts.Add($"{SnapSealArmorPen:+0;-0} Pen");
            if (SnapSealEndurance != 0) parts.Add($"{(SnapSealEndurance * 100):+0;-0}% DR");
            return string.Join(", ", parts);
        }

        public bool ActivateImbuement(SpellbladeImbuement imbue, int manaCost, int durationTicks = 720)
        {
            // Covenant 3-Piece makes blade imbuements free
            int effectiveCost = HasCovenant3Pc ? 0 : manaCost;
            if (effectiveCost > 0 && !Player.CheckMana(effectiveCost, pay: true))
                return false;

            ActiveImbuement = imbue;
            ImbuementTicks = durationTicks;
            Player.AddBuff(ModContent.BuffType<SpellbladeImbuementBuff>(), durationTicks);

            if (KS_ManaForgedEdge && effectiveCost > 0)
            {
                SpellWeaveBuffTicks = 240; // 4s Spell-Weave surge
            }

            if (imbue == SpellbladeImbuement.SolarAegis && KS_RadiantJudgement)
            {
                RadiantJudgementTicks = 360;
            }

            Color col = imbue switch
            {
                SpellbladeImbuement.SolarAegis => Color.Gold,
                SpellbladeImbuement.Frostbrand => Color.Cyan,
                _ => new Color(110, 190, 255)
            };

            // Covenant 3-Piece elemental discharge wave on imbuing
            if (HasCovenant3Pc && Main.myPlayer == Player.whoAmI)
            {
                var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
                int pulseDmg = Math.Max(35, (int)Player.GetDamage<SpellbladeDamageClass>().ApplyTo(50f + prog.MaxEnergyShield * 0.45f));
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Player.Center) <= 150f)
                    {
                        other.SimpleStrikeNPC(pulseDmg, other.Center.X >= Player.Center.X ? 1 : -1);
                        if (imbue == SpellbladeImbuement.SolarAegis) other.AddBuff(BuffID.OnFire3, 180);
                        else if (imbue == SpellbladeImbuement.Frostbrand) other.AddBuff(BuffID.Frostburn, 240);
                        else other.AddBuff(BuffID.Electrified, 180);
                    }
                }
            }

            SoundEngine.PlaySound(SoundID.Item29, Player.Center);
            CombatText.NewText(Player.Hitbox, col, $"IMBUED: {imbue}!", dramatic: false);
            for (int i = 0; i < 16; i++)
            {
                Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.WhiteTorch, Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-4f, 4f), 90, col, 1.4f);
                d.noGravity = true;
            }
            return true;
        }

        public bool ActivateSeal(int sealId, int manaCost, Item sourceSeal = null, bool triggerCovenant4Pc = false, bool consumeHalfEs = false)
        {
            if (!Player.CheckMana(manaCost, pay: true))
                return false;

            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            if (consumeHalfEs && prog.CurrentEnergyShield > 0f)
            {
                float consumed = prog.CurrentEnergyShield * 0.50f;
                prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - consumed);
                CombatText.NewText(Player.Hitbox, Color.OrangeRed, $"-{(int)consumed} ES Devoured", dramatic: false);
            }

            float sealAffixDuration = SnapshotSealAffixes(sourceSeal ?? Player.HeldItem);

            ActiveSealId = sealId;
            float durationMult = 1f + BonusSealDuration + sealAffixDuration + (KS_EmpoweredSeals ? 0.50f : 0f);
            int dur = Math.Max(300, (int)Math.Round(900 * durationMult));
            SealTicks = dur;
            Player.AddBuff(ModContent.BuffType<RunicSealBuff>(), dur);

            if (triggerCovenant4Pc)
            {
                CovenantConvergenceTicks = dur;
                Player.AddBuff(ModContent.BuffType<CovenantConvergenceBuff>(), dur);
            }

            if (KS_ManaForgedEdge)
            {
                SpellWeaveBuffTicks = 240;
            }

            SoundEngine.PlaySound(SoundID.Item4, Player.Center);
            string label = sealId switch
            {
                1 => "SEAL OF SANCTUARY!",
                2 => "SEAL OF RETRIBUTION!",
                3 => "SEAL OF THE TEMPEST!",
                4 => "SEAL OF THE SOVEREIGN!",
                5 => "SUN-DEVOURER'S SEAL!",
                6 => "COVENANT CONVERGENCE!",
                _ => "RUNIC SEAL ACTIVATED!"
            };
            Color labelCol = sealId switch
            {
                1 or 6 => Color.Cyan,
                5 => Color.OrangeRed,
                3 => new Color(130, 210, 255),
                _ => Color.Gold
            };
            CombatText.NewText(Player.Hitbox, labelCol, label, dramatic: true);

            if (KS_TwinSeals && Main.myPlayer == Player.whoAmI)
            {
                int novaDmg = Math.Max(45, (int)Player.GetDamage<SpellbladeDamageClass>().ApplyTo(prog.MaxEnergyShield * 0.9f + 40f));
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Player.Center) <= 200f)
                    {
                        other.SimpleStrikeNPC(novaDmg, other.Center.X >= Player.Center.X ? 1 : -1);
                    }
                }
                for (int i = 0; i < 24; i++)
                {
                    Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * 6f;
                    Dust d = Dust.NewDustPerfect(Player.Center, DustID.Electric, vel, 80, Color.Cyan, 1.5f);
                    d.noGravity = true;
                }
            }
            return true;
        }

        /// <summary>
        /// Called deterministically inside AtlasProgressionPlayer Pass 2.
        /// </summary>
        public void ApplySpellbladePass2(AtlasProgressionPlayer prog)
        {
            var sb = ModContent.GetInstance<SpellbladeDamageClass>();

            bool solarActive = ActiveImbuement == SpellbladeImbuement.SolarAegis || (HasTriRunicConvergence && ActiveImbuement != SpellbladeImbuement.None);
            bool frostActive = ActiveImbuement == SpellbladeImbuement.Frostbrand || (HasTriRunicConvergence && ActiveImbuement != SpellbladeImbuement.None);
            bool stormActive = ActiveImbuement == SpellbladeImbuement.StormEdge || (HasTriRunicConvergence && ActiveImbuement != SpellbladeImbuement.None);

            // Active Imbuement stat bonuses
            if (frostActive)
            {
                Player.statDefense += KS_GlacialWard ? 25 : 10;
                if (KS_GlacialWard) Player.endurance += 0.08f;
            }
            if (stormActive)
            {
                Player.GetAttackSpeed(sb) += 0.15f;
            }

            // Covenant 3-Piece Endurance while Imbued & 4-Piece Convergence Damage
            if (HasCovenant3Pc && ActiveImbuement != SpellbladeImbuement.None)
            {
                Player.endurance += 0.10f;
            }
            if (HasTriRunicConvergence)
            {
                Player.GetDamage(sb) += 0.15f;
            }

            // Active Seal base stat bonuses + Snapshotted Seal Affix bonuses
            if (ActiveSealId > 0 && SealTicks > 0)
            {
                switch (ActiveSealId)
                {
                    case 1: // Seal of Sanctuary
                        Player.statDefense += 15;
                        Player.endurance += 0.08f;
                        prog.MaxEnergyShield += 60;
                        break;
                    case 2: // Seal of Retribution
                        Player.GetDamage(sb) += 0.15f;
                        Player.GetCritChance(sb) += 10f;
                        break;
                    case 3: // Seal of the Tempest
                        Player.GetAttackSpeed(sb) += 0.18f;
                        Player.moveSpeed += 0.15f;
                        Player.manaRegen += 8;
                        break;
                    case 4: // Seal of the Sovereign
                        Player.GetDamage(sb) += 0.18f;
                        Player.statDefense += 18;
                        Player.GetArmorPenetration(DamageClass.Generic) += 18f;
                        prog.MaxEnergyShield += 80;
                        break;
                    case 5: // Sun-Devourer's Seal (Sanctuary + Retribution + Imbue/Crit surge)
                        Player.statDefense += 18;
                        Player.endurance += 0.10f;
                        prog.MaxEnergyShield += 80;
                        Player.GetDamage(sb) += 0.20f;
                        Player.GetCritChance(sb) += 15f;
                        BonusImbuementPower += 0.25f;
                        break;
                    case 6: // Seal of the Runic Covenant
                        Player.GetDamage(sb) += 0.16f;
                        Player.statDefense += 14;
                        prog.MaxEnergyShield += 65;
                        Player.manaRegen += 6;
                        break;
                }

                // Apply Snapshotted Seal Affixes
                Player.GetDamage(sb) += SnapSealDamage;
                Player.GetAttackSpeed(sb) += SnapSealSpeed;
                Player.GetCritChance(sb) += SnapSealCrit;
                Player.statDefense += SnapSealDefense;
                Player.moveSpeed += SnapSealMoveSpeed;
                Player.statManaMax2 += SnapSealMana;
                Player.manaRegen += SnapSealManaRegen;
                Player.statLifeMax2 += SnapSealLife;
                Player.lifeRegen += SnapSealLifeRegen;
                prog.MaxEnergyShield += SnapSealES;
                prog.MaxWard += SnapSealWard;
                prog.EvasionChance += SnapSealEvasion;
                Player.endurance += SnapSealEndurance;
                Player.GetArmorPenetration(DamageClass.Generic) += SnapSealArmorPen;
                BonusImbuementPower += SnapSealImbuementPower;
                Player.manaCost -= SnapSealManaCostRed;

                if (KS_EmpoweredSeals)
                {
                    Player.GetDamage(sb) += 0.15f;
                }
            }

            // Unique Accessory: Amulet of the Unbroken Oath
            if (HasUnbrokenOathAmulet)
            {
                BonusImbuementPower += 0.30f;
                prog.MaxEnergyShield += 60;
                Player.statLifeMax2 = Math.Max(100, (int)(Player.statLifeMax2 * 0.75f));
                if (prog.EnergyShieldRechargeDelay > 90)
                {
                    prog.EnergyShieldRechargeDelay = 90;
                }
            }

            // Unique Accessory: Catalyst of the Empty Well
            if (HasEmptyWellCatalyst)
            {
                int missingMana = Math.Max(0, Player.statManaMax2 - Player.statMana);
                int steps = missingMana / 10;
                Player.GetDamage(sb) += steps * 0.01f;
                Player.GetCritChance(sb) += steps * 0.5f;
                Player.manaRegen = 0;
            }

            // Dir 0: Spell-Weave & Arcane Overflow
            if (SpellWeaveBuffTicks > 0)
            {
                Player.GetDamage(sb) += 0.20f;
            }
            if (KS_ArcaneOverflow && Player.statManaMax2 > 0 && Player.statMana < Player.statManaMax2 * 0.20f)
            {
                Player.GetAttackSpeed(sb) += 0.30f;
            }

            // Dir 1: Radiant Judgement
            if (RadiantJudgementTicks > 0)
            {
                Player.endurance += 0.12f;
            }

            // Dir 2: Tempest Conduit
            if (TempestConduitTicks > 0)
            {
                Player.moveSpeed += 0.25f;
                Player.GetAttackSpeed(sb) += 0.20f;
            }

            // Dir 4: Runic Plate (Defense -> Max ES)
            int curDef = (int)Player.statDefense;
            float totalDefToEs = BonusEsFromDefensePct + (KS_RunicPlate ? 1.0f : 0f);
            if (curDef > 0 && totalDefToEs > 0f)
            {
                prog.MaxEnergyShield += (int)(curDef * totalDefToEs);
            }

            // Dir 6: Shatter Nova post-break endurance
            if (ShatterEnduranceTicks > 0)
            {
                Player.endurance += 0.25f;
            }

            // Dir 7: Mana-Piercer
            if (KS_ManaPiercer && Player.statManaMax2 > 0)
            {
                Player.GetArmorPenetration(DamageClass.Generic) += Player.statManaMax2 / 15f;
            }
        }

        public override void PostUpdate()
        {
            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            // Dir 4 Outer: Unbroken Aegis (35% ES recharge rate even while in combat delay)
            if (KS_UnbrokenAegis && prog.EnergyShieldRechargeDelay > 0 && prog.MaxEnergyShield > 0 && prog.CurrentEnergyShield < prog.MaxEnergyShield)
            {
                prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + prog.MaxEnergyShield * 0.0042f);
            }

            // Dir 6 Outer: Detect Energy Shield break -> Shatter Nova!
            if (KS_ShatterNova && _lastTickEs > 0f && prog.CurrentEnergyShield <= 0f && prog.MaxEnergyShield > 0 && Main.myPlayer == Player.whoAmI)
            {
                ShatterEnduranceTicks = 120;
                SoundEngine.PlaySound(SoundID.Item14, Player.Center);
                CombatText.NewText(Player.Hitbox, Color.Cyan, "AEGIS SHATTER NOVA!", dramatic: true);
                int blastDmg = (int)Player.GetDamage<SpellbladeDamageClass>().ApplyTo(prog.MaxEnergyShield * 2.0f);
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Player.Center) <= 220f)
                    {
                        other.SimpleStrikeNPC(blastDmg, other.Center.X >= Player.Center.X ? 1 : -1);
                    }
                }
            }
            _lastTickEs = prog.CurrentEnergyShield;

            // Dir 1 Outer: Radiant Judgement consecration burn around player
            if (RadiantJudgementTicks > 0 && Main.GameUpdateCount % 30 == 0 && Main.myPlayer == Player.whoAmI)
            {
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Player.Center) <= 170f)
                    {
                        other.AddBuff(BuffID.Daybreak, 90);
                    }
                }
            }
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (item.DamageType == ModContent.GetInstance<SpellbladeDamageClass>())
                ApplySpellbladeModifiers(target, ref modifiers);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.DamageType == ModContent.GetInstance<SpellbladeDamageClass>())
                ApplySpellbladeModifiers(target, ref modifiers);
        }

        private void ApplySpellbladeModifiers(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (ActiveImbuement != SpellbladeImbuement.None && BonusImbuementPower > 0f)
            {
                modifiers.FinalDamage *= (1f + BonusImbuementPower);
            }

            if (KS_AethericSmite && target.life >= target.lifeMax * 0.75f)
            {
                modifiers.CritDamage += 0.45f;
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (item.DamageType == ModContent.GetInstance<SpellbladeDamageClass>())
                ApplySpellbladeOnHit(target, hit, damageDone, isMeleeHit: true);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.DamageType == ModContent.GetInstance<SpellbladeDamageClass>())
                ApplySpellbladeOnHit(target, hit, damageDone, isMeleeHit: false);
        }

        private void ApplySpellbladeOnHit(NPC target, NPC.HitInfo hit, int damageDone, bool isMeleeHit)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            // Mana refund from Mana-Forged Edge or Seal of the Tempest
            int manaGain = 0;
            if (KS_ManaForgedEdge && isMeleeHit) manaGain += 8;
            if (ActiveSealId == 3 && SealTicks > 0) manaGain += 4;

            if (manaGain > 0 && _manaRefundCooldown <= 0)
            {
                _manaRefundCooldown = 14;
                Player.statMana = Math.Min(Player.statManaMax2, Player.statMana + manaGain);
                Player.ManaEffect(manaGain);
            }

            // Dir 7 Outer: Aetheric Smite Ichor on high-HP crits
            if (KS_AethericSmite && hit.Crit && target.life >= target.lifeMax * 0.75f)
            {
                target.AddBuff(BuffID.Ichor, 240);
            }

            bool solarActive = ActiveImbuement == SpellbladeImbuement.SolarAegis || (HasTriRunicConvergence && ActiveImbuement != SpellbladeImbuement.None);
            bool frostActive = ActiveImbuement == SpellbladeImbuement.Frostbrand || (HasTriRunicConvergence && ActiveImbuement != SpellbladeImbuement.None);
            bool stormActive = ActiveImbuement == SpellbladeImbuement.StormEdge || (HasTriRunicConvergence && ActiveImbuement != SpellbladeImbuement.None);

            // Active Imbuement On-Hit Effects (all 3 fire simultaneously under Tri-Runic Convergence!)
            if (solarActive)
            {
                target.AddBuff(BuffID.OnFire3, 180);
                if ((KS_ConsecratedStrike || HasTriRunicConvergence) && _esRestoreCooldown <= 0 && prog.MaxEnergyShield > 0)
                {
                    _esRestoreCooldown = 25;
                    float pct = KS_ConsecratedStrike ? 0.06f : 0.04f;
                    float gain = Math.Max(6f, prog.MaxEnergyShield * pct);
                    prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + gain);
                }
            }

            if (frostActive)
            {
                target.AddBuff(BuffID.Frostburn, 240);
                if ((KS_RimeShatter || HasTriRunicConvergence) && hit.Crit)
                {
                    int shatterDmg = (int)(damageDone * 0.60f);
                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && other.whoAmI != target.whoAmI && Vector2.Distance(other.Center, target.Center) <= 135f)
                        {
                            other.SimpleStrikeNPC(shatterDmg, other.Center.X >= target.Center.X ? 1 : -1);
                        }
                    }
                }
            }

            if (stormActive)
            {
                if (KS_TempestConduit && hit.Crit)
                {
                    TempestConduitTicks = 180;
                }

                if ((KS_ArcingSteel || HasTriRunicConvergence) && _arcCooldown <= 0)
                {
                    _arcCooldown = 20;
                    int arcs = 0;
                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (arcs >= 2) break;
                        if (other.active && !other.friendly && other.whoAmI != target.whoAmI && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 260f)
                        {
                            arcs++;
                            Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center, Vector2.Zero, ModContent.ProjectileType<TlalocArcVisualProj>(), 0, 0f, Player.whoAmI, other.Center.X, other.Center.Y);
                            other.SimpleStrikeNPC((int)(damageDone * 0.50f), other.Center.X >= target.Center.X ? 1 : -1);
                        }
                    }
                }
            }
        }

        public override void OnHurt(Player.HurtInfo info)
        {
            if (Main.myPlayer != Player.whoAmI || _retaliationCooldown > 0)
                return;

            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
            bool sealRetaliates = (ActiveSealId == 2 || ActiveSealId == 5) && SealTicks > 0;
            bool trigger = sealRetaliates || (KS_AegisRetaliation && prog.CurrentEnergyShield > 0f);
            if (!trigger) return;

            _retaliationCooldown = 40;
            int boltDmg = Math.Max(35, (int)Player.GetDamage<SpellbladeDamageClass>().ApplyTo(55f + prog.MaxEnergyShield * 0.25f));
            for (int i = 0; i < 2; i++)
            {
                Vector2 vel = new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-7f, -2f));
                int p = Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, vel, ProjectileID.SpectreWrath, boltDmg, 2f, Player.whoAmI);
                if (p >= 0 && p < Main.maxProjectiles)
                {
                    Main.projectile[p].DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
                }
            }
        }
    }

    /// <summary>
    /// Fires the 4-Piece Covenant Tri-Runic Triad Volley every 3rd Spellblade swing.
    /// </summary>
    public class SpellbladeCovenantGlobalItem : GlobalItem
    {
        public override bool? UseItem(Item item, Player player)
        {
            if (player.whoAmI == Main.myPlayer
                && player.altFunctionUse != 2
                && item.DamageType == ModContent.GetInstance<SpellbladeDamageClass>())
            {
                var sp = player.GetModPlayer<SpellbladePassivePlayer>();
                if (sp.HasTriRunicConvergence)
                {
                    sp.CovenantTriadCounter++;
                    if (sp.CovenantTriadCounter >= 3)
                    {
                        sp.CovenantTriadCounter = 0;
                        Vector2 aim = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f)) * 14f;
                        int triadDmg = (int)(player.GetWeaponDamage(item) * 0.65f);
                        var src = player.GetSource_ItemUse(item);

                        int[] triadProjs = { ProjectileID.HallowStar, ProjectileID.FrostBoltSword, ProjectileID.EnchantedBeam };
                        for (int i = 0; i < 3; i++)
                        {
                            float spread = (i - 1) * 0.12f;
                            int p = Projectile.NewProjectile(src, player.Center, aim.RotatedBy(spread), triadProjs[i], triadDmg, 3f, player.whoAmI);
                            if (p >= 0 && p < Main.maxProjectiles)
                            {
                                Main.projectile[p].DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
                            }
                        }
                    }
                }
            }
            return base.UseItem(item, player);
        }
    }

    #endregion

    #region Base Spellblade Weapons & Overhauled Runic Seals (Affix-Rollable)

    public abstract class CampaignSpellbladeBase : ModItem, ISpellbladeWeapon, ISpellbladeCampaignGear
    {
        public abstract SpellbladeImbuement SignatureImbuement { get; }

        protected abstract int BaseDamage { get; }
        protected abstract int UseTicks { get; }
        protected abstract int VisualItemId { get; }
        protected abstract int Rarity { get; }
        protected abstract int GoldValue { get; }
        protected abstract string TraitNote { get; }

        public override string Texture => "Terraria/Images/Item_" + VisualItemId;
        public override bool AltFunctionUse(Player player) => true;

        public override void SetDefaults()
        {
            Item.width = 44; Item.height = 44;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5.5f;
            Item.crit = 10;
            Item.scale = 1.25f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ProjectileID.EnchantedBeam;
            Item.shootSpeed = 12f;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                player.GetModPlayer<SpellbladePassivePlayer>().ActivateImbuement(SignatureImbuement, manaCost: 20);
                return false;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            var sp = player.GetModPlayer<SpellbladePassivePlayer>();
            if (sp.ActiveImbuement == SpellbladeImbuement.None)
                return false;

            int projType = sp.ActiveImbuement switch
            {
                SpellbladeImbuement.SolarAegis => ProjectileID.HallowStar,
                SpellbladeImbuement.Frostbrand => ProjectileID.FrostBoltSword,
                _ => ProjectileID.EnchantedBeam
            };

            int waveDmg = (int)(damage * 0.72f);
            int p = Projectile.NewProjectile(source, position, velocity, projType, waveDmg, knockback, player.whoAmI);
            if (p >= 0 && p < Main.maxProjectiles)
            {
                Main.projectile[p].DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            }

            if (sp.KS_ArcaneOverflow && player.statManaMax2 > 0 && player.statMana >= player.statManaMax2 * 0.80f)
            {
                int extra = Projectile.NewProjectile(source, position, velocity.RotatedBy(0.10f), projType, (int)(waveDmg * 0.75f), knockback, player.whoAmI);
                if (extra >= 0 && extra < Main.maxProjectiles)
                {
                    Main.projectile[extra].DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
                }
            }

            return false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "SpellbladeTag", $"[Spellblade] Right-Click (20 Mana): Imbue with {SignatureImbuement} (12s) to fire arcane waves.") { OverrideColor = new Color(130, 220, 255) });
            tooltips.Add(new TooltipLine(Mod, "SpellbladeNote", TraitNote) { OverrideColor = new Color(220, 215, 200) });
        }
    }

    public class RunicShortsword : CampaignSpellbladeBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        protected override int BaseDamage => 34;
        protected override int UseTicks => 18;
        protected override int VisualItemId => ItemID.EnchantedSword;
        protected override int Rarity => ItemRarityID.Blue;
        protected override int GoldValue => 2;
        protected override string TraitNote => "Starter Runic Paladin blade. Right-Click to imbue with Solar Aegis.";
    }

    public class FrostguardClaymore : CampaignSpellbladeBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.Frostbrand;
        protected override int BaseDamage => 64;
        protected override int UseTicks => 17;
        protected override int VisualItemId => ItemID.Frostbrand;
        protected override int Rarity => ItemRarityID.LightRed;
        protected override int GoldValue => 7;
        protected override string TraitNote => "Glacial knight's claymore. Right-Click to imbue with Frostbrand.";
    }

    public class TempestRuneblade : CampaignSpellbladeBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.StormEdge;
        protected override int BaseDamage => 104;
        protected override int UseTicks => 15;
        protected override int VisualItemId => ItemID.InfluxWaver;
        protected override int Rarity => ItemRarityID.Lime;
        protected override int GoldValue => 14;
        protected override string TraitNote => "Storm-etched battlemage saber. Right-Click to imbue with Storm-Edge.";
    }

    public class SolarPaladinGreatsword : CampaignSpellbladeBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        protected override int BaseDamage => 148;
        protected override int UseTicks => 14;
        protected override int VisualItemId => ItemID.TrueExcalibur;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 24;
        protected override string TraitNote => "Endgame craftable Paladin greatsword infused with Solar Aegis.";
    }

    // --- OVERHAULED BASE RUNIC SEALS (Affix-Rollable & Snapshotted on Cast) ---

    public abstract class RunicSealBase : ModItem, ISpellbladeSeal
    {
        public abstract int SealId { get; }
        protected abstract int ManaCost { get; }
        protected abstract int VisualItemId { get; }
        protected abstract int Rarity { get; }
        protected abstract int GoldValue { get; }
        protected abstract string SealDescription { get; }
        protected abstract Color SealColor { get; }

        public override string Texture => "Terraria/Images/Item_" + VisualItemId;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.noMelee = true;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool? UseItem(Player player)
        {
            return player.GetModPlayer<SpellbladePassivePlayer>().ActivateSeal(SealId, ManaCost, Item);
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "SealDesc", $"[Runic Seal] Spend {ManaCost} Mana: {SealDescription}") { OverrideColor = SealColor });
            tooltips.Add(new TooltipLine(Mod, "SealSnapshotNote", "Rolled affixes on this Seal snapshot onto your Runic Seal buff when cast.") { OverrideColor = new Color(185, 200, 225) });
        }
    }

    public class SealOfSanctuary : RunicSealBase
    {
        public override int SealId => 1;
        protected override int ManaCost => 25;
        protected override int VisualItemId => ItemID.CrossNecklace;
        protected override int Rarity => ItemRarityID.Orange;
        protected override int GoldValue => 4;
        protected override string SealDescription => "Grants +15 Defense, +8% Endurance & +60 Max ES for 15s.";
        protected override Color SealColor => Color.Cyan;
    }

    public class SealOfRetribution : RunicSealBase
    {
        public override int SealId => 2;
        protected override int ManaCost => 25;
        protected override int VisualItemId => ItemID.StarVeil;
        protected override int Rarity => ItemRarityID.LightRed;
        protected override int GoldValue => 8;
        protected override string SealDescription => "+15% Spellblade Damage, +10% Crit & fires homing bolts when struck for 15s.";
        protected override Color SealColor => Color.Gold;
    }

    public class SealOfTheTempest : RunicSealBase
    {
        public override int SealId => 3;
        protected override int ManaCost => 25;
        protected override int VisualItemId => ItemID.PanicNecklace;
        protected override int Rarity => ItemRarityID.Pink;
        protected override int GoldValue => 12;
        protected override string SealDescription => "+18% Spellblade Attack Speed, +15% Move Speed, +8 Mana Regen & +4 Mana on hit for 15s.";
        protected override Color SealColor => new Color(130, 210, 255);
    }

    public class SealOfTheSovereign : RunicSealBase
    {
        public override int SealId => 4;
        protected override int ManaCost => 30;
        protected override int VisualItemId => ItemID.AnkhCharm;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 20;
        protected override string SealDescription => "+18% Spellblade Damage, +18 Defense, +18 Armor Pen & +80 Max ES for 15s.";
        protected override Color SealColor => new Color(255, 220, 110);
    }

    #endregion

    public class SpellbladeTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "spellblade";
        public override string Usage => "/spellblade [weapons | gear | set | all]";
        public override string Description => "Grants Spellblade weapons, Seals, Campaign Armor, Accessories, and Vestments of the Runic Covenant.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "all";
            var src = caller.Player.GetSource_Misc("SpellbladeTestGear");

            if (arg is "weapons" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<RunicShortsword>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FrostguardClaymore>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<TempestRuneblade>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SolarPaladinGreatsword>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SealOfSanctuary>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SealOfRetribution>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SealOfTheTempest>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SealOfTheSovereign>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<Items.Uniques.SunDevourersSeal>());
            }

            if (arg is "gear" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<InitiateRunemailHood>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<InitiateRunemailCuirass>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<InitiateRunemailGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<TemplarAegisHelm>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<TemplarAegisPlate>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<TemplarAegisGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignSpellplateVisor>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignSpellplateArmor>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignSpellplateGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<RunicFocusRing>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SpellbladeEmblem>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AegisBrooch>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<WeavingBracer>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AmuletOfTheUnbrokenOath>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<CatalystOfTheEmptyWell>());
            }

            if (arg is "set" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<Items.Sets.RunicCovenantHood>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<Items.Sets.RunicCovenantCuirass>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<Items.Sets.RunicCovenantGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<Items.Sets.SealOfTheRunicCovenant>());
            }

            caller.Reply($"Granted Spellblade kit ({arg})!", Color.Cyan);
        }
    }
}