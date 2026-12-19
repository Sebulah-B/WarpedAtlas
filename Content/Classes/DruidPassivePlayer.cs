using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Buffs;
using WarpedAtlas.Content.Players;

namespace WarpedAtlas.Content.Classes
{
    public class DruidHemorrhageGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public int HemorrhageStacks;
        public int HemorrhageDecayTicks;

        public override void PostAI(NPC npc)
        {
            if (HemorrhageDecayTicks > 0)
            {
                HemorrhageDecayTicks--;
                if (HemorrhageDecayTicks == 0) HemorrhageStacks = 0;
            }
        }
    }

    public class DruidPassivePlayer : ModPlayer
    {
        // Additive Passive Trackers
        public float BonusClawScale;
        public float BonusBleedBurstMult;

        // Mechanical Notable & Keystone Flags
        public bool KS_FeralMomentum;
        public bool KS_BloodFrenzy;
        public bool KS_RendingClaws;
        public bool KS_Exsanguinate;
        public bool KS_AlphasCommand;
        public bool KS_PackInstinct;
        public bool KS_SolitaryHunter;
        public bool KS_ApexLycan;
        public bool KS_IronPelt;
        public bool KS_EarthshakerForm;
        public bool KS_ShadowPounce;
        public bool KS_NightstalkerRiposte;
        public bool KS_WardClaws;
        public bool KS_PrimalOvercharge;
        public bool KS_Silverfang;
        public bool KS_CullTheWeak;

        // Druid Accessory Flags
        public bool HasMoonlitPeltCharm;
        public bool HasUrsineHeartstone;
        public bool HasHeartOfTheFeralPack;
        public bool HasEclipseTotem;

        // Runtime Combat State
        public int FrenzyStacks;
        public int FrenzyDecayTicks;
        public int PackInstinctTicks;
        public int RiposteCharges;
        private int _earthshakerHitCounter;
        private int _reflectCooldown;

        public override void ResetEffects()
        {
            BonusClawScale = 0f;
            BonusBleedBurstMult = 0f;

            KS_FeralMomentum = KS_BloodFrenzy = KS_RendingClaws = KS_Exsanguinate = false;
            KS_AlphasCommand = KS_PackInstinct = KS_SolitaryHunter = KS_ApexLycan = false;
            KS_IronPelt = KS_EarthshakerForm = KS_ShadowPounce = KS_NightstalkerRiposte = false;
            KS_WardClaws = KS_PrimalOvercharge = KS_Silverfang = KS_CullTheWeak = false;

            HasMoonlitPeltCharm = HasUrsineHeartstone = HasHeartOfTheFeralPack = HasEclipseTotem = false;

            if (FrenzyDecayTicks > 0)
            {
                FrenzyDecayTicks--;
                if (FrenzyDecayTicks == 0) FrenzyStacks = 0;
            }
            if (PackInstinctTicks > 0) PackInstinctTicks--;
            if (_reflectCooldown > 0) _reflectCooldown--;
        }

        public override void UpdateBadLifeRegen()
        {
            if (HasEclipseTotem)
            {
                if (Player.lifeRegen > 0) Player.lifeRegen = 0;
                Player.lifeRegenTime = 0;
            }
        }

        public void OnPlayerEvaded()
        {
            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            if (KS_ShadowPounce && prog.MaxWard > 0)
            {
                float gain = prog.MaxWard * 0.20f;
                prog.CurrentWard = Math.Min(prog.MaxWard, prog.CurrentWard + gain);
                CombatText.NewText(Player.Hitbox, Color.MediumPurple, $"+{(int)gain} Ward", dramatic: false);
            }

            if (KS_NightstalkerRiposte)
            {
                RiposteCharges = 2;
                Player.AddBuff(ModContent.BuffType<DruidRiposteBuff>(), 2);
                CombatText.NewText(Player.Hitbox, Color.Crimson, "NIGHTSTALKER RIPOSTE (2x CRIT)", dramatic: false);
            }
        }

        /// <summary>
        /// Called deterministically inside AtlasProgressionPlayer Pass 2.
        /// </summary>
        public void ApplyDruidPass2(AtlasProgressionPlayer prog)
        {
            var druid = Player.GetModPlayer<DruidShapeshiftPlayer>();
            var primal = ModContent.GetInstance<DruidPrimalDamageClass>();
            bool shifted = druid.ActiveForm != DruidForm.Human;
            int activeMinions = CountActiveMinions();

            // Dir 0: Feral Rampage (Frenzy Stacks)
            if (FrenzyStacks > 0 && (KS_FeralMomentum || KS_BloodFrenzy))
            {
                Player.GetAttackSpeed(primal) += FrenzyStacks * 0.03f;
                Player.GetDamage(primal) += FrenzyStacks * 0.025f;
            }
            if (KS_BloodFrenzy && FrenzyStacks >= 10)
            {
                Player.GetDamage(primal) += 0.35f;
                BonusClawScale += 0.25f;
                Player.endurance -= 0.15f;
            }

            // Dir 2: Pack Alpha (scales with active minions)
            if (KS_AlphasCommand && !KS_SolitaryHunter && activeMinions > 0)
            {
                Player.endurance += Math.Min(0.24f, activeMinions * 0.03f);
                Player.GetDamage(primal) += activeMinions * 0.06f;
            }
            if (PackInstinctTicks > 0)
            {
                Player.GetCritChance(primal) += 15f;
            }

            // Dir 3: Lone Beast (opposite of Pack Alpha)
            if (KS_SolitaryHunter)
            {
                Player.maxMinions = 0;
                Player.GetDamage(primal) += 0.35f;
                Player.statLifeMax2 = (int)(Player.statLifeMax2 * 1.15f);
            }
            if (KS_ApexLycan && Player.maxMinions == 0)
            {
                BonusClawScale += 0.25f;
                Player.noKnockback = true;
                Player.GetDamage(primal) += 0.50f;
            }

            // Dir 4: Iron Pelt (while shifted)
            if (KS_IronPelt && shifted)
            {
                Player.statDefense += 20;
                Player.endurance += 0.08f;
            }

            // Druid Campaign & Unique Accessories
            if (HasMoonlitPeltCharm && shifted)
            {
                Player.GetAttackSpeed(primal) += 0.12f;
                Player.moveSpeed += 0.10f;
            }

            if (HasUrsineHeartstone && shifted)
            {
                BonusClawScale += 0.15f;
            }

            if (HasHeartOfTheFeralPack)
            {
                if (activeMinions > 0)
                {
                    Player.GetAttackSpeed(primal) += Math.Min(0.30f, activeMinions * 0.03f);
                }
                Player.statLifeMax2 = Math.Max(100, (int)(Player.statLifeMax2 * 0.85f));
                Player.statDefense -= 10;
            }

            if (HasEclipseTotem)
            {
                if (prog.MaxEnergyShield > 0)
                {
                    prog.MaxWard += prog.MaxEnergyShield;
                    prog.MaxEnergyShield = 0;
                    prog.CurrentEnergyShield = 0f;
                }
                Player.lifeRegen = Math.Min(0, Player.lifeRegen);
            }

            // Dir 6: Primal Overcharge (evaluated after Eclipse Totem so converted Ward counts!)
            if (KS_PrimalOvercharge && prog.MaxWard > 0 && prog.CurrentWard >= prog.MaxWard * 0.50f)
            {
                Player.GetDamage(primal) += 0.35f;
                Player.GetAttackSpeed(primal) += 0.20f;
            }
        }

        public override void ModifyItemScale(Item item, ref float scale)
        {
            if (BonusClawScale > 0f && item.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
            {
                scale *= (1f + BonusClawScale);
            }
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (item.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
                ApplyPrimalModifiers(target, ref modifiers);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
                ApplyPrimalModifiers(target, ref modifiers);
        }

        private void ApplyPrimalModifiers(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (KS_NightstalkerRiposte && RiposteCharges > 0)
            {
                RiposteCharges--;
                modifiers.SetCrit();
                modifiers.CritDamage += 0.50f;
            }

            if (KS_CullTheWeak)
            {
                bool bleeding = target.HasBuff(BuffID.Bleeding);
                bool lowHp = target.life <= target.lifeMax * 0.40f;
                if (bleeding || lowHp)
                {
                    modifiers.FinalDamage *= 1.45f;
                }
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (item.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
                ApplyPrimalOnHit(target, hit, damageDone);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
            {
                ApplyPrimalOnHit(target, hit, damageDone);
            }
            else if (KS_PackInstinct && (proj.minion || ProjectileID.Sets.MinionShot[proj.type]))
            {
                PackInstinctTicks = 120;
                Player.AddBuff(ModContent.BuffType<DruidPackInstinctBuff>(), PackInstinctTicks);
                var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.MaxWard > 0)
                    prog.CurrentWard = Math.Min(prog.MaxWard, prog.CurrentWard + Math.Max(4f, damageDone * 0.08f));
            }
        }

        private void ApplyPrimalOnHit(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            // Frenzy Rampage (with live stack-tracking buff)
            if (KS_FeralMomentum || KS_BloodFrenzy)
            {
                FrenzyStacks = Math.Min(10, FrenzyStacks + 1);
                FrenzyDecayTicks = 180;
                Player.AddBuff(ModContent.BuffType<DruidFrenzyBuff>(), FrenzyDecayTicks);
            }

            // Silverfang Armor Shred
            if (KS_Silverfang && hit.Crit)
            {
                target.AddBuff(BuffID.Ichor, 240);
            }

            // Ward Claws Leech
            if (KS_WardClaws && prog.MaxWard > 0)
            {
                prog.CurrentWard = Math.Min(prog.MaxWard, prog.CurrentWard + damageDone * 0.08f);
            }

            // Hemorrhage 5-Stack Bleed Burst
            if ((KS_RendingClaws || KS_Exsanguinate) && target.TryGetGlobalNPC(out DruidHemorrhageGlobalNPC hem))
            {
                hem.HemorrhageStacks++;
                hem.HemorrhageDecayTicks = 300;
                target.AddBuff(BuffID.Bleeding, 300);

                if (hem.HemorrhageStacks >= 5)
                {
                    hem.HemorrhageStacks = 0;
                    SoundEngine.PlaySound(SoundID.NPCDeath1, target.Center);
                    SoundEngine.PlaySound(SoundID.Item14, target.Center);

                    float burstMult = (KS_Exsanguinate ? 2.6f : 1.5f) * (1f + BonusBleedBurstMult);
                    int burstDmg = (int)(damageDone * burstMult);
                    CombatText.NewText(target.Hitbox, Color.Crimson, KS_Exsanguinate ? "EXSANGUINATE!" : "HEMORRHAGE!", dramatic: true);

                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 150f)
                        {
                            other.SimpleStrikeNPC(burstDmg, other.Center.X >= target.Center.X ? 1 : -1, crit: hit.Crit);
                        }
                    }

                    for (int i = 0; i < 24; i++)
                    {
                        Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * Main.rand.NextFloat(3.5f, 7.5f);
                        Dust d = Dust.NewDustPerfect(target.Center, DustID.Blood, vel, 80, default, 1.8f);
                        d.noGravity = true;
                    }

                    if (KS_Exsanguinate)
                    {
                        int heal = Math.Max(12, (int)(Player.statLifeMax2 * 0.04f));
                        Player.statLife = Math.Min(Player.statLifeMax2, Player.statLife + heal);
                        Player.HealEffect(heal);
                    }
                }
            }

            // Earthshaker Form: Every 4th shifted attack triggers a seismic slam scaling with Max Life & Defense
            if (KS_EarthshakerForm && Player.GetModPlayer<DruidShapeshiftPlayer>().ActiveForm != DruidForm.Human)
            {
                _earthshakerHitCounter++;
                if (_earthshakerHitCounter >= 4)
                {
                    _earthshakerHitCounter = 0;
                    SoundEngine.PlaySound(SoundID.Item14, target.Center);
                    int slamDmg = (int)(Player.statLifeMax2 * 0.35f + (int)Player.statDefense * 3f + damageDone * 0.6f);
                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 180f)
                        {
                            other.SimpleStrikeNPC(slamDmg, other.Center.X >= target.Center.X ? 1 : -1);
                        }
                    }
                    for (int i = 0; i < 20; i++)
                    {
                        Dust.NewDust(target.Bottom - new Vector2(40, 10), 80, 20, DustID.Stone, Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-6f, -1f), 90, default, 1.7f);
                    }
                }
            }
        }

        public override void OnHurt(Player.HurtInfo info)
        {
            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
            if (KS_PrimalOvercharge && _reflectCooldown <= 0 && prog.CurrentWard > 0f && Main.myPlayer == Player.whoAmI)
            {
                _reflectCooldown = 45;
                int reflectDmg = (int)(prog.MaxWard * 1.5f);
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, Player.Center) <= 220f)
                    {
                        other.SimpleStrikeNPC(reflectDmg, other.Center.X >= Player.Center.X ? 1 : -1);
                    }
                }
            }
        }

        private int CountActiveMinions()
        {
            int count = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.minion) count++;
            }
            return count;
        }
    }
}
