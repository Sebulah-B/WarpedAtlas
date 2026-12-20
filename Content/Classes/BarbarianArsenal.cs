using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Buffs;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.Classes
{
    #region Barbarian Damage Class, Weapon Interfaces, GlobalNPC & Stack Buffs

    public class BarbarianDamageClass : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            if (damageClass == DamageClass.Generic || damageClass == DamageClass.Melee)
                return StatInheritanceData.Full;

            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(DamageClass damageClass)
        {
            return damageClass == DamageClass.Melee;
        }

        public override bool UseStandardCritCalcs => true;
    }

    public enum BarbarianWeaponKind
    {
        Axe,
        Mace
    }

    public interface IBarbarianWeapon
    {
        BarbarianWeaponKind WeaponKind { get; }
    }

    public class BarbarianConcussionGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public int ConcussionStacks;
        public int ConcussionDecayTicks;
        public int DazedTicks;

        public override void PostAI(NPC npc)
        {
            if (ConcussionDecayTicks > 0)
            {
                ConcussionDecayTicks--;
                if (ConcussionDecayTicks == 0) ConcussionStacks = 0;
            }

            if (DazedTicks > 0)
            {
                DazedTicks--;
                if (Main.rand.NextBool(6))
                {
                    Dust d = Dust.NewDustPerfect(npc.Top + new Vector2(Main.rand.NextFloat(-16f, 16f), -6f), DustID.GoldFlame, new Vector2(0f, -1f), 80, Color.Yellow, 1.15f);
                    d.noGravity = true;
                }
            }
        }

        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
        {
            if (DazedTicks > 0)
            {
                modifiers.CritDamage += 0.30f;
            }
        }

        public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
        {
            if (DazedTicks > 0)
            {
                modifiers.FinalDamage *= 0.75f;
            }
        }
    }

    public class BarbarianRageBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Rage;

        public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;

        public override void Update(Player player, ref int buffIndex)
        {
            var bp = player.GetModPlayer<BarbarianPassivePlayer>();
            if (bp.RageStacks <= 0 || bp.RageDecayTicks <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }
            player.buffTime[buffIndex] = bp.RageDecayTicks;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            var bp = Main.LocalPlayer.GetModPlayer<BarbarianPassivePlayer>();
            int stacks = bp.RageStacks;
            int max = bp.MaxRageStacks;
            buffName = stacks >= max ? $"UNBRIDLED RAGE (MAX {stacks}/{max})" : $"Barbarian Rage ({stacks}/{max})";
            tip = $"+{stacks * 3}% Barbarian Damage\n+{stacks * 2}% Attack Speed & +{stacks * 1.5f:0.#}% Move Speed";
            rare = stacks >= max ? ItemRarityID.Red : ItemRarityID.Orange;
        }
    }

    public class BarbarianExertedBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Wrath;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.GetModPlayer<BarbarianPassivePlayer>().ExertedCharges <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }
            player.buffTime[buffIndex] = 2;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            int charges = Main.LocalPlayer.GetModPlayer<BarbarianPassivePlayer>().ExertedCharges;
            buffName = $"Exerted Strikes ({charges}x)";
            tip = $"Your next {charges} Axe or Mace strike(s) deal +40% Final Damage and unleash a seismic shockwave.";
            rare = ItemRarityID.Yellow;
        }
    }

    public class BarbarianTrophyBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Titan;

        public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;

        public override void Update(Player player, ref int buffIndex)
        {
            var bp = player.GetModPlayer<BarbarianPassivePlayer>();
            if (bp.TrophyStacks <= 0 || bp.TrophyTicks <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }
            player.buffTime[buffIndex] = bp.TrophyTicks;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            int stacks = Main.LocalPlayer.GetModPlayer<BarbarianPassivePlayer>().TrophyStacks;
            buffName = $"Trophy Taker ({stacks}/3)";
            tip = $"+{stacks * 10}% Weapon Size, +{stacks * 10} Armor Penetration & +{stacks * 10}% Move Speed.";
            rare = ItemRarityID.Cyan;
        }
    }

    #endregion

    #region Barbarian Passive & Combat Engine

    public class BarbarianPassivePlayer : ModPlayer
    {
        // Additive Passive Trackers
        public float BonusAxeDamage;
        public float BonusMaceDamage;
        public float BonusMightyDamage;
        public float BonusSlamDamage;
        public float BonusWeaponSize;
        public int BonusMaxRage;

        // 8 Path Notable & Keystone Flags
        public bool KS_ArsenalTempo;      // Dir 0 Inner: Mace primes Fractured (+35% next Axe), Axe primes Momentum (+30% next Mace Spd)
        public bool KS_GrandArsenal;      // Dir 0 Outer: Swapping within 2s of hit -> +2 Rage + free shockwave on next strike
        public bool KS_WarcallerExert;    // Dir 1 Inner: Warcries Exert next 5 attacks
        public bool KS_EchoingBellow;     // Dir 1 Outer: Warcries detonate all Fissures & heal 8% Max Life per nearby enemy
        public bool KS_RelentlessFlurry;  // Dir 2 Inner: Mighty Weapon hits stack Flurry (max 5x: +6% Atk Spd, +4% Move Spd)
        public bool KS_CrossSlashFrenzy;  // Dir 2 Outer: Every 4th Mighty hit erupts Cross-Slash + 2 Rage; +15% Crit while dual-wielding
        public bool KS_SeismicFissures;   // Dir 3 Inner: Earthshatter leaves Cracked Fissures on floor for 5s
        public bool KS_TectonicChain;     // Dir 3 Outer: Slamming near a Fissure detonates all Fissures within 300px
        public bool KS_AncestralEcho;     // Dir 4 Inner: Axe, Mace & Mighty hits spawn an Ancestral Spirit repeating strike 0.5s later (45%)
        public bool KS_CallOfAncients;    // Dir 4 Outer: -20% Atk Spd; Echoes deal 80% dmg and inherit Exerted bonuses
        public bool KS_ConcussionDaze;    // Dir 5 Inner: Mace hits build Concussion; at 3 stacks -> Dazed 3s (-25% enemy dmg, +30% Crit Dmg taken)
        public bool KS_SkullSplitter;     // Dir 5 Outer: Thrown Axe hitting Dazed enemy consumes Daze for guaranteed-Crit burst + 3 Rage
        public bool KS_IronRetaliation;   // Dir 6 Inner: Taking a hit grants +2 Rage & triggers retaliatory shockwave
        public bool KS_KingOfTheHill;     // Dir 6 Outer: Unlocks Mighty Off-Hand slot for dual-wielding
        public bool KingOfTheHillUnlocked;
        public bool KS_GiantSlayer;       // Dir 7 Inner: +15% Damage & +12% Endurance when <= 2 enemies are within 480px
        public bool KS_TrophyTaker;       // Dir 7 Outer: Slaying Magic/Rare/Exile/Boss grants 12s Trophy stack (up to 3x)

        // Dual-Wielding Runtime State
        public Item OffhandMightyItem;
        public bool NextSwingIsOffhand;

        // Runtime Combat State
        public int RageStacks;
        public int RageDecayTicks;
        public int ExertedCharges;
        public int EarthshatterCooldown;

        public int FlurryStacks;
        public int FlurryDecayTicks;
        private int _crossSlashCounter;

        public int FracturedAxeTicks;     // Primed by Mace -> empowers next Axe
        public int MomentumMaceTicks;     // Primed by Axe -> empowers next Mace
        public bool GrandArsenalReady;
        private BarbarianWeaponKind? _lastHitWeaponKind;
        private int _swapWindowTicks;

        public int TrophyStacks;
        public int TrophyTicks;

        private int _echoCooldown;
        private int _retaliationCooldown;
        private bool _hadWarcryCdLastTick;

        public int MaxRageStacks => 10 + BonusMaxRage;

        public override void Initialize()
        {
            KingOfTheHillUnlocked = false;
        }

        public override void ResetEffects()
        {
            BonusAxeDamage = 0f;
            BonusMaceDamage = 0f;
            BonusMightyDamage = 0f;
            BonusSlamDamage = 0f;
            BonusWeaponSize = 0f;
            BonusMaxRage = 0;

            KS_ArsenalTempo = KS_GrandArsenal = false;
            KS_WarcallerExert = KS_EchoingBellow = false;
            KS_RelentlessFlurry = KS_CrossSlashFrenzy = false;
            KS_SeismicFissures = KS_TectonicChain = false;
            KS_AncestralEcho = KS_CallOfAncients = false;
            KS_ConcussionDaze = KS_SkullSplitter = false;
            KS_IronRetaliation = KS_KingOfTheHill = false;
            OffhandMightyItem = null;
            KS_GiantSlayer = KS_TrophyTaker = false;

            if (RageDecayTicks > 0)
            {
                RageDecayTicks--;
                if (RageDecayTicks == 0) RageStacks = 0;
            }
            if (EarthshatterCooldown > 0) EarthshatterCooldown--;
            if (FracturedAxeTicks > 0) FracturedAxeTicks--;
            if (MomentumMaceTicks > 0) MomentumMaceTicks--;
            if (_swapWindowTicks > 0) _swapWindowTicks--;
            if (FlurryDecayTicks > 0)
            {
                FlurryDecayTicks--;
                if (FlurryDecayTicks == 0) FlurryStacks = 0;
            }
            if (_echoCooldown > 0) _echoCooldown--;
            if (_retaliationCooldown > 0) _retaliationCooldown--;

            if (TrophyTicks > 0)
            {
                TrophyTicks--;
                if (TrophyTicks == 0) TrophyStacks = 0;
            }
        }

        public void GainRage(int amount)
        {
            if (amount <= 0) return;
            RageStacks = Math.Min(MaxRageStacks, RageStacks + amount);
            RageDecayTicks = 240;
            Player.AddBuff(ModContent.BuffType<BarbarianRageBuff>(), RageDecayTicks);
        }

        public bool TrySpendRage(int cost)
        {
            if (RageStacks < cost) return false;
            RageStacks -= cost;
            if (RageStacks <= 0)
            {
                RageStacks = 0;
                Player.ClearBuff(ModContent.BuffType<BarbarianRageBuff>());
            }
            return true;
        }

        public void GrantExertedCharges(int count)
        {
            ExertedCharges = Math.Max(ExertedCharges, count);
            Player.AddBuff(ModContent.BuffType<BarbarianExertedBuff>(), 2);
            CombatText.NewText(Player.Hitbox, Color.Gold, $"EXERTED ({ExertedCharges}x)!", dramatic: false);
        }

        public override void PostUpdateBuffs()
        {
            bool hasWarcryCd = Player.HasBuff(ModContent.BuffType<WarcryCooldownDebuff>());
            if (hasWarcryCd && !_hadWarcryCdLastTick)
            {
                var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.ChosenClass == "Barbarian" || KS_WarcallerExert || KS_EchoingBellow)
                {
                    GainRage(4);
                    GrantExertedCharges(KS_WarcallerExert ? 5 : 3);
                }

                if (KS_EchoingBellow && Main.myPlayer == Player.whoAmI)
                {
                    DetonateAllFissures(origin: Player.Center, maxRange: 1200f);

                    int nearby = CountNearbyHostiles(420f);
                    if (nearby > 0)
                    {
                        int heal = Math.Min((int)(Player.statLifeMax2 * 0.40f), (int)(Player.statLifeMax2 * 0.08f * nearby));
                        Player.statLife = Math.Min(Player.statLifeMax2, Player.statLife + heal);
                        Player.HealEffect(heal);
                    }
                }
            }
            _hadWarcryCdLastTick = hasWarcryCd;
        }

        /// <summary>
        /// Called deterministically inside AtlasProgressionPlayer Pass 2.
        /// </summary>
        public void ApplyBarbarianPass2(AtlasProgressionPlayer prog)
        {
            var barb = ModContent.GetInstance<BarbarianDamageClass>();

            if (RageStacks > 0)
            {
                Player.GetDamage(barb) += RageStacks * 0.03f;
                Player.GetAttackSpeed(barb) += RageStacks * 0.02f;
                Player.moveSpeed += RageStacks * 0.015f;
            }

            // Dir 0: Arsenal Tempo Momentum buff on Mace
            if (KS_ArsenalTempo && MomentumMaceTicks > 0 && Player.HeldItem?.ModItem is IBarbarianWeapon bw && bw.WeaponKind == BarbarianWeaponKind.Mace)
            {
                Player.GetAttackSpeed(barb) += 0.30f;
            }

            // Dir 2 Inner: Relentless Flurry stacks
            if (KS_RelentlessFlurry && FlurryStacks > 0)
            {
                Player.GetAttackSpeed(barb) += FlurryStacks * 0.06f;
                Player.moveSpeed += FlurryStacks * 0.04f;
            }

            // Dir 4: Call of the Ancients tradeoff
            if (KS_CallOfAncients)
            {
                Player.GetAttackSpeed(barb) -= 0.20f;
            }

            // Dir 6 Outer: King of the Hill dual-wielding
            KingOfTheHillUnlocked = KS_KingOfTheHill;

            if (KS_KingOfTheHill)
            {
                Item slotItem = ModContent.GetInstance<MightyOffhandSlot>().FunctionalItem;
                if (slotItem != null && !slotItem.IsAir && slotItem.ModItem is IMightyWeapon)
                {
                    OffhandMightyItem = slotItem;
                    if (Player.HeldItem?.ModItem is IMightyWeapon)
                    {
                        Player.GetAttackSpeed(barb) += 0.15f;
                        Player.endurance -= 0.10f;
                        if (KS_CrossSlashFrenzy)
                        {
                            Player.GetCritChance(barb) += 15f;
                        }
                    }
                }
            }

            // Dir 7: Giant Slayer (1-2 nearby enemies)
            if (KS_GiantSlayer)
            {
                int nearby = CountNearbyHostiles(480f);
                if (nearby is >= 1 and <= 2)
                {
                    Player.GetDamage(barb) += 0.15f;
                    Player.endurance += 0.12f;
                }
            }

            // Dir 7 Outer: Trophy Taker stacks
            if (KS_TrophyTaker && TrophyStacks > 0)
            {
                BonusWeaponSize += TrophyStacks * 0.10f;
                Player.GetArmorPenetration(DamageClass.Generic) += TrophyStacks * 10f;
                Player.moveSpeed += TrophyStacks * 0.10f;
            }
        }

        public override void ModifyItemScale(Item item, ref float scale)
        {
            if (BonusWeaponSize > 0f && item.DamageType == ModContent.GetInstance<BarbarianDamageClass>())
            {
                scale *= (1f + BonusWeaponSize);
            }
        }

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {
            if (item.ModItem is IBarbarianWeapon bw)
            {
                if (bw.WeaponKind == BarbarianWeaponKind.Axe && BonusAxeDamage > 0f)
                    damage += BonusAxeDamage;
                else if (bw.WeaponKind == BarbarianWeaponKind.Mace && BonusMaceDamage > 0f)
                    damage += BonusMaceDamage;
            }
            else if (item.ModItem is IMightyWeapon && BonusMightyDamage > 0f)
            {
                damage += BonusMightyDamage;
            }
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (item.DamageType == ModContent.GetInstance<BarbarianDamageClass>())
                ApplyBarbarianHitModifiers(item.ModItem as IBarbarianWeapon, isThrownAxe: false, target, ref modifiers);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.DamageType == ModContent.GetInstance<BarbarianDamageClass>() && proj.type != ModContent.ProjectileType<BarbarianAncestralEchoProj>())
            {
                bool isThrownAxe = proj.type == ModContent.ProjectileType<BarbarianThrownAxeProj>();
                ApplyBarbarianHitModifiers(Player.HeldItem?.ModItem as IBarbarianWeapon, isThrownAxe, target, ref modifiers);

                if (proj.type == ModContent.ProjectileType<MightyWeaponSwingProjectile>()
                    && (int)proj.ai[1] == ModContent.ItemType<Items.Uniques.Oathkeeper>())
                {
                    modifiers.FinalDamage *= 1.30f;
                }
            }
        }

        private void ApplyBarbarianHitModifiers(IBarbarianWeapon weapon, bool isThrownAxe, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (ExertedCharges > 0)
            {
                modifiers.FinalDamage *= 1.40f;
            }

            if (KS_ArsenalTempo && FracturedAxeTicks > 0 && (isThrownAxe || weapon?.WeaponKind == BarbarianWeaponKind.Axe))
            {
                modifiers.FinalDamage *= 1.35f;
            }

            if (KS_SkullSplitter && isThrownAxe && target.TryGetGlobalNPC(out BarbarianConcussionGlobalNPC conc) && conc.DazedTicks > 0)
            {
                modifiers.SetCrit();
                modifiers.FinalDamage *= 1.50f;
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (item.DamageType == ModContent.GetInstance<BarbarianDamageClass>())
                ApplyBarbarianOnHit(item.ModItem as IBarbarianWeapon, isThrownAxe: false, target, hit, damageDone);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.DamageType == ModContent.GetInstance<BarbarianDamageClass>()
                && proj.type != ModContent.ProjectileType<BarbarianEarthshatterProj>()
                && proj.type != ModContent.ProjectileType<BarbarianFissureProj>()
                && proj.type != ModContent.ProjectileType<BarbarianAncestralEchoProj>())
            {
                bool isThrownAxe = proj.type == ModContent.ProjectileType<BarbarianThrownAxeProj>();
                ApplyBarbarianOnHit(Player.HeldItem?.ModItem as IBarbarianWeapon, isThrownAxe, target, hit, damageDone);

                if (!target.friendly && Main.myPlayer == Player.whoAmI
                    && proj.type == ModContent.ProjectileType<MightyWeaponSwingProjectile>())
                {
                    if ((int)proj.ai[1] == ModContent.ItemType<Items.Uniques.Oathkeeper>())
                    {
                        GainRage(1);
                    }

                    if (KS_RelentlessFlurry)
                    {
                        FlurryStacks = Math.Min(5, FlurryStacks + 1);
                        FlurryDecayTicks = 180; // 3s
                    }

                    if (KS_CrossSlashFrenzy && ++_crossSlashCounter >= 4)
                    {
                        _crossSlashCounter = 0;
                        GainRage(2);
                        SoundEngine.PlaySound(SoundID.Item71, target.Center);

                        int slashDmg = (int)(damageDone * 1.10f);
                        foreach (NPC other in Main.ActiveNPCs)
                        {
                            if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 160f)
                            {
                                other.SimpleStrikeNPC(slashDmg, other.Center.X >= Player.Center.X ? 1 : -1, crit: hit.Crit);
                            }
                        }

                        for (int i = -6; i <= 6; i++)
                        {
                            Vector2 d1 = new Vector2(i * 10f, i * 10f);
                            Vector2 d2 = new Vector2(i * 10f, -i * 10f);
                            Dust.NewDustPerfect(target.Center + d1, DustID.GoldFlame, Vector2.Zero, 80, default, 1.5f).noGravity = true;
                            Dust.NewDustPerfect(target.Center + d2, DustID.GoldFlame, Vector2.Zero, 80, default, 1.5f).noGravity = true;
                        }
                    }
                }
            }
        }

        private void ApplyBarbarianOnHit(IBarbarianWeapon weapon, bool isThrownAxe, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            GainRage(1);

            BarbarianWeaponKind? hitKind = isThrownAxe ? BarbarianWeaponKind.Axe : weapon?.WeaponKind;

            // Dir 0: Arsenal Tempo & Grand Arsenal (Weapon Swap Loop)
            if (hitKind.HasValue)
            {
                if (KS_GrandArsenal && _swapWindowTicks > 0 && _lastHitWeaponKind.HasValue && _lastHitWeaponKind.Value != hitKind.Value)
                {
                    GainRage(2);
                    GrandArsenalReady = true;
                    CombatText.NewText(Player.Hitbox, Color.Cyan, "GRAND ARSENAL! +2 RAGE", dramatic: false);
                }

                if (KS_ArsenalTempo)
                {
                    if (hitKind.Value == BarbarianWeaponKind.Mace)
                        FracturedAxeTicks = 180;
                    else
                        MomentumMaceTicks = 180;
                }

                _lastHitWeaponKind = hitKind.Value;
                _swapWindowTicks = 120; // 2s swap window
            }

            if (GrandArsenalReady)
            {
                GrandArsenalReady = false;
                Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Bottom, new Vector2(Player.direction * 9.5f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), (int)(damageDone * 0.80f), 6f, Player.whoAmI);
            }

            // Dir 5: Concussion & Daze + Skull-Splitter
            if (target.TryGetGlobalNPC(out BarbarianConcussionGlobalNPC conc))
            {
                if (KS_SkullSplitter && isThrownAxe && conc.DazedTicks > 0)
                {
                    conc.DazedTicks = 0;
                    GainRage(3);
                    SoundEngine.PlaySound(SoundID.Item14, target.Center);
                    CombatText.NewText(target.Hitbox, Color.Gold, "SKULL SPLITTER! +3 RAGE", dramatic: true);
                }
                else if (KS_ConcussionDaze && hitKind == BarbarianWeaponKind.Mace && conc.DazedTicks <= 0)
                {
                    conc.ConcussionStacks++;
                    conc.ConcussionDecayTicks = 240;
                    if (conc.ConcussionStacks >= 3)
                    {
                        conc.ConcussionStacks = 0;
                        conc.DazedTicks = 180; // 3s Daze
                        SoundEngine.PlaySound(SoundID.Item37, target.Center);
                        CombatText.NewText(target.Hitbox, Color.Yellow, "DAZED!", dramatic: true);
                    }
                }
            }

            // Dir 1: Consume Exerted Strike
            bool wasExerted = false;
            if (ExertedCharges > 0)
            {
                wasExerted = true;
                ExertedCharges--;
                SoundEngine.PlaySound(SoundID.Item14, target.Center);
                int burstDmg = (int)(damageDone * 0.55f);
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && other.whoAmI != target.whoAmI && Vector2.Distance(other.Center, target.Center) <= 150f)
                    {
                        other.SimpleStrikeNPC(burstDmg, other.Center.X >= target.Center.X ? 1 : -1);
                    }
                }
            }

            // Dir 4: Ancestral Echo & Call of the Ancients
            if ((KS_AncestralEcho || KS_CallOfAncients) && !isThrownAxe && _echoCooldown <= 0)
            {
                _echoCooldown = 36;
                float echoMult = KS_CallOfAncients ? (wasExerted ? 1.12f : 0.80f) : 0.45f;
                int echoDmg = Math.Max(12, (int)(damageDone * echoMult));
                Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center, Vector2.Zero, ModContent.ProjectileType<BarbarianAncestralEchoProj>(), echoDmg, 4f, Player.whoAmI, ai0: target.whoAmI);
            }

            // Dir 7 Outer: Trophy Taker on Kill
            if (KS_TrophyTaker && target.life <= 0)
            {
                bool isElite = target.boss
                    || target.ModNPC is AtlasActorNPC
                    || (target.TryGetGlobalNPC(out AtlasMonsterRarityGlobalNPC rNpc) && rNpc.Rarity >= MonsterRarity.Magic);
                if (isElite)
                {
                    TrophyStacks = Math.Min(3, TrophyStacks + 1);
                    TrophyTicks = 720; // 12s
                    Player.AddBuff(ModContent.BuffType<BarbarianTrophyBuff>(), TrophyTicks);
                }
            }
        }

        public override void OnHurt(Player.HurtInfo info)
        {
            if (KS_IronRetaliation && Main.myPlayer == Player.whoAmI)
            {
                GainRage(2);
                if (_retaliationCooldown <= 0)
                {
                    _retaliationCooldown = 45;
                    SoundEngine.PlaySound(SoundID.Item14, Player.Center);
                    int retDmg = Math.Max(35, (int)(Player.statLifeMax2 * 0.18f + (int)Player.statDefense * 2f));
                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Player.Center) <= 200f)
                        {
                            other.SimpleStrikeNPC(retDmg, other.Center.X >= Player.Center.X ? 1 : -1);
                        }
                    }
                }
            }
        }

        public void DetonateAllFissures(Vector2 origin, float maxRange)
        {
            int fissureType = ModContent.ProjectileType<BarbarianFissureProj>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.type == fissureType && Vector2.Distance(origin, p.Center) <= maxRange)
                {
                    if (p.ModProjectile is BarbarianFissureProj fissure)
                    {
                        fissure.Detonate();
                    }
                }
            }
        }

        private int CountNearbyHostiles(float range)
        {
            int count = 0;
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.friendly && n.CanBeChasedBy() && Vector2.Distance(Player.Center, n.Center) <= range)
                    count++;
            }
            return count;
        }
    }

    #endregion

    #region Barbarian Projectiles (Thrown Axe, Earthshatter, Cracked Fissure & Ancestral Echo)

    public class BarbarianThrownAxeProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.IronAxe;

        private bool _returning;

        public override void SetDefaults()
        {
            Projectile.width = 34;
            Projectile.height = 34;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Projectile.penetrate = 4;
            Projectile.timeLeft = 140;
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            Projectile.rotation += 0.42f * (Projectile.velocity.X >= 0 ? 1 : -1);
            Projectile.localAI[0]++;

            if (Projectile.localAI[0] >= 26f)
            {
                _returning = true;
                Projectile.tileCollide = false;
            }

            if (_returning && owner != null && owner.active)
            {
                Vector2 toOwner = owner.Center - Projectile.Center;
                if (toOwner.Length() < 36f)
                {
                    Projectile.Kill();
                    return;
                }
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, toOwner.SafeNormalize(Vector2.UnitX) * 18.5f, 0.16f);
            }

            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Torch, 0f, 0f, 90, default, 1.15f);
                d.noGravity = true;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);
            _returning = true;
            Projectile.tileCollide = false;
            Projectile.velocity = -oldVelocity * 0.6f;
            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int itemVisualId = (int)Projectile.ai[0];
            if (itemVisualId <= 0) itemVisualId = ItemID.IronAxe;

            Main.instance.LoadItem(itemVisualId);
            Texture2D tex = TextureAssets.Item[itemVisualId].Value;
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation, tex.Size() * 0.5f, 1.15f, SpriteEffects.None, 0);
            return false;
        }
    }

    public class BarbarianEarthshatterProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Boulder;

        public override void SetDefaults()
        {
            Projectile.width = 44;
            Projectile.height = 56;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = 42;
            Projectile.tileCollide = false;
            Projectile.alpha = 255;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 16;
        }

        public override void AI()
        {
            if (Projectile.timeLeft % 5 == 0)
            {
                SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.45f, Pitch = -0.25f }, Projectile.Center);
            }

            for (int i = 0; i < 4; i++)
            {
                int dustType = i == 0 ? DustID.SolarFlare : DustID.Stone;
                Dust d = Dust.NewDustDirect(Projectile.Bottom - new Vector2(22, 16), 44, 16, dustType, Projectile.velocity.X * 0.2f, Main.rand.NextFloat(-6.5f, -2.5f), 80, default, 1.85f);
                d.noGravity = true;
            }
        }
    }

    public class BarbarianFissureProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Boulder;

        public override void SetDefaults()
        {
            Projectile.width = 96;
            Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = 300; // 5s ground fissure
            Projectile.tileCollide = false;
            Projectile.alpha = 255;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 30;
        }

        public override void AI()
        {
            Projectile.velocity = Vector2.Zero;
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.SolarFlare, 0f, -2.2f, 90, default, 1.35f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Slow, 60);
        }

        public void Detonate()
        {
            if (Projectile.owner == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
                int blastDmg = (int)(Projectile.damage * 2.2f);
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Projectile.Center) <= 175f)
                    {
                        other.SimpleStrikeNPC(blastDmg, other.Center.X >= Projectile.Center.X ? 1 : -1);
                    }
                }
                for (int i = 0; i < 20; i++)
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.SolarFlare, Main.rand.NextVector2Circular(7f, 7f), 80, default, 1.8f);
                    d.noGravity = true;
                }
            }
            Projectile.Kill();
        }
    }

    public class BarbarianAncestralEchoProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Boulder;

        public override void SetDefaults()
        {
            Projectile.width = 64;
            Projectile.height = 64;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = 30; // 0.5s delay then strikes
            Projectile.tileCollide = false;
            Projectile.alpha = 255;
        }

        public override void AI()
        {
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.GoldFlame, 0f, -1.5f, 100, Color.Gold, 1.35f);
                d.noGravity = true;
            }

            if (Projectile.timeLeft == 1 && Projectile.owner == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.25f }, Projectile.Center);
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Projectile.Center) <= 110f)
                    {
                        other.SimpleStrikeNPC(Projectile.damage, other.Center.X >= Projectile.Center.X ? 1 : -1);
                    }
                }
                for (int i = 0; i < 16; i++)
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(6f, 6f), 80, Color.Gold, 1.6f);
                    d.noGravity = true;
                }
            }
        }
    }

    #endregion

    #region Base Barbarian Axe & Mace Classes (Affix-Rollable)

    public abstract class BarbarianAxeBase : ModItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Axe;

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
            Item.width = 42; Item.height = 42;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5.5f;
            Item.crit = 10;
            Item.scale = 1.25f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                Item.noMelee = true;
                Item.noUseGraphic = true;
                Item.shoot = ModContent.ProjectileType<BarbarianThrownAxeProj>();
                Item.shootSpeed = 16.5f;
            }
            else
            {
                Item.noMelee = false;
                Item.noUseGraphic = false;
                Item.shoot = ProjectileID.None;
                Item.shootSpeed = 0f;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)
            {
                var bp = player.GetModPlayer<BarbarianPassivePlayer>();
                Projectile.NewProjectile(source, position, velocity, type, (int)(damage * 0.90f), knockback, player.whoAmI, ai0: VisualItemId);
                return false;
            }
            return false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "BarbAxe", "[Barbarian Axe] Left-Click: Heavy Cleave | Right-Click: Boomerang Axe Throw") { OverrideColor = new Color(255, 165, 95) });
            tooltips.Add(new TooltipLine(Mod, "AxeNote", TraitNote) { OverrideColor = new Color(220, 210, 195) });
        }
    }

    public abstract class BarbarianMaceBase : ModItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Mace;

        protected abstract int BaseDamage { get; }
        protected abstract int UseTicks { get; }
        protected abstract int VisualItemId { get; }
        protected abstract int Rarity { get; }
        protected abstract int GoldValue { get; }
        protected abstract string TraitNote { get; }

        private bool _slamApexFired;
        private bool _hitstopFired;

        public override string Texture => "Terraria/Images/Item_" + VisualItemId;
        public override bool AltFunctionUse(Player player) => true;

        public override void SetDefaults()
        {
            Item.width = 48; Item.height = 48;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.reuseDelay = 8;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 10f;
            Item.crit = 12;
            Item.scale = 1.38f;
            Item.autoReuse = true;
            Item.useTurn = false;
            Item.UseSound = SoundID.Item1;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                var bp = player.GetModPlayer<BarbarianPassivePlayer>();
                if (bp.EarthshatterCooldown > 0)
                    return false;

                bool spentRage = bp.TrySpendRage(3);
                bp.EarthshatterCooldown = spentRage ? 55 : 110;

                int dir = Main.MouseWorld.X >= player.Center.X ? 1 : -1;
                player.direction = dir;
                player.velocity = new Vector2(dir * 8.5f, -5.5f);

                SoundEngine.PlaySound(SoundID.Item14, player.Center);
                if (Main.myPlayer == player.whoAmI)
                {
                    Main.instance.CameraModifiers.Add(new PunchCameraModifier(player.Center, new Vector2(0f, 1f), 7f, 6f, 12, 900f, "BarbEarthshatter"));

                    int slamDmg = (int)(player.GetWeaponDamage(Item) * (spentRage ? 1.45f : 1.0f) * (1f + bp.BonusSlamDamage));
                    Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Bottom, new Vector2(dir * 10.5f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), slamDmg, 8f, player.whoAmI);
                    if (spentRage)
                    {
                        Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Bottom, new Vector2(-dir * 8.5f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), (int)(slamDmg * 0.75f), 6f, player.whoAmI);
                    }

                    if (bp.KS_TectonicChain)
                    {
                        bp.DetonateAllFissures(player.Center, 300f);
                    }

                    if (bp.KS_SeismicFissures)
                    {
                        Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Bottom + new Vector2(dir * 42f, -10f), Vector2.Zero, ModContent.ProjectileType<BarbarianFissureProj>(), (int)(slamDmg * 0.45f), 2f, player.whoAmI);
                    }
                }
                return true;
            }
            return base.CanUseItem(player);
        }

        public override void UseStyle(Player player, Rectangle heldItemFrame)
        {
            if (player.itemAnimation == player.itemAnimationMax)
            {
                _slamApexFired = false;
                _hitstopFired = false;
            }

            float progress = player.itemAnimationMax > 0 ? 1f - (player.itemAnimation / (float)player.itemAnimationMax) : 0f;
            float baseAngle;
            if (progress < 0.40f)
            {
                float t = progress / 0.40f;
                baseAngle = MathHelper.Lerp(-1.85f, -2.30f, 1f - (1f - t) * (1f - t));
            }
            else if (progress < 0.72f)
            {
                float t = (progress - 0.40f) / 0.32f;
                baseAngle = MathHelper.Lerp(-2.30f, 1.40f, t * t * t);
            }
            else
            {
                if (!_slamApexFired)
                {
                    _slamApexFired = true;
                    SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.55f }, player.Bottom);
                }
                baseAngle = 1.40f;
            }

            player.itemRotation = baseAngle * player.direction * player.gravDir;
            player.itemLocation = player.MountedCenter + new Vector2(-4f * player.direction, -2f * player.gravDir);
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!_hitstopFired)
            {
                _hitstopFired = true;
                player.itemAnimation += 3;
                player.itemTime += 3;
                if (Main.myPlayer == player.whoAmI)
                {
                    Main.instance.CameraModifiers.Add(new PunchCameraModifier(target.Center, new Vector2(player.direction, 0.3f), hit.Crit ? 7f : 4.5f, 7f, 10, 850f, "BarbMaceHit"));
                }
            }
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "BarbMace", "[Barbarian Mace] Left-Click: Crushing Overhead Slam | Right-Click: Earthshatter (Spends 3 Rage for Twin Waves)") { OverrideColor = new Color(255, 195, 110) });
            tooltips.Add(new TooltipLine(Mod, "MaceNote", TraitNote) { OverrideColor = new Color(220, 210, 195) });
        }
    }

    #endregion

    #region Campaign Base Axes & Maces (Acts 1-8, Affix-Rollable)

    public class IronWarAxe : BarbarianAxeBase
    {
        protected override int BaseDamage => 36;
        protected override int UseTicks => 18;
        protected override int VisualItemId => ItemID.IronAxe;
        protected override int Rarity => ItemRarityID.Blue;
        protected override int GoldValue => 2;
        protected override string TraitNote => "Starter Barbarian war axe. Supports full Warped Atlas orb crafting.";
    }

    public class CrimsonCleaverAxe : BarbarianAxeBase
    {
        protected override int BaseDamage => 66;
        protected override int UseTicks => 16;
        protected override int VisualItemId => ItemID.BloodLustCluster;
        protected override int Rarity => ItemRarityID.LightRed;
        protected override int GoldValue => 7;
        protected override string TraitNote => "Jagged mid-campaign cleaver built for rapid Rage & Catch-and-Chain tempo.";
    }

    public class ObsidianGreatAxe : BarbarianAxeBase
    {
        protected override int BaseDamage => 106;
        protected override int UseTicks => 15;
        protected override int VisualItemId => ItemID.WarAxeoftheNight;
        protected override int Rarity => ItemRarityID.Lime;
        protected override int GoldValue => 14;
        protected override string TraitNote => "Heavy obsidian battleaxe that carves through high-tier packs.";
    }

    public class SolarReaverAxe : BarbarianAxeBase
    {
        protected override int BaseDamage => 148;
        protected override int UseTicks => 14;
        protected override int VisualItemId => ItemID.PossessedHatchet;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 24;
        protected override string TraitNote => "Endgame craftable reaver axe with blistering throw and cleave tempo.";
    }

    public class IronGreatmaul : BarbarianMaceBase
    {
        protected override int BaseDamage => 52;
        protected override int UseTicks => 34;
        protected override int VisualItemId => ItemID.IronHammer;
        protected override int Rarity => ItemRarityID.Blue;
        protected override int GoldValue => 2;
        protected override string TraitNote => "Starter Barbarian greatmaul. Heavy overhead hoist-and-slam.";
    }

    public class BoneCrusherMace : BarbarianMaceBase
    {
        protected override int BaseDamage => 92;
        protected override int UseTicks => 32;
        protected override int VisualItemId => ItemID.TheBreaker;
        protected override int Rarity => ItemRarityID.LightRed;
        protected override int GoldValue => 7;
        protected override string TraitNote => "Crushing mid-campaign war mace built for Earthshatter slams.";
    }

    public class HallowedWarhammer : BarbarianMaceBase
    {
        protected override int BaseDamage => 142;
        protected override int UseTicks => 30;
        protected override int VisualItemId => ItemID.Pwnhammer;
        protected override int Rarity => ItemRarityID.Lime;
        protected override int GoldValue => 14;
        protected override string TraitNote => "Radiant warhammer that shatters armor with seismic shockwaves.";
    }

    public class TitanBreakerMaul : BarbarianMaceBase
    {
        protected override int BaseDamage => 196;
        protected override int UseTicks => 28;
        protected override int VisualItemId => ItemID.PaladinsHammer;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 24;
        protected override string TraitNote => "Endgame craftable colossus maul forged for maximum hitstop and slam burst.";
    }

    #endregion

    public class BarbarianTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "barbarian";
        public override string Usage => "/barbarian";
        public override string Description => "Grants all Barbarian Axes, Maces, and Seismic Cry for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var src = caller.Player.GetSource_Misc("BarbarianTestGear");
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<IronWarAxe>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<CrimsonCleaverAxe>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<ObsidianGreatAxe>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<SolarReaverAxe>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<IronGreatmaul>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<BoneCrusherMace>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<HallowedWarhammer>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<TitanBreakerMaul>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<Items.Weapons.SeismicCry>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<HillKingCleaver>(), 1);
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<HillKingCleaver>(), 1);
            caller.Reply("Granted Barbarian Weapon Master kit!", Color.OrangeRed);
        }
    }
}