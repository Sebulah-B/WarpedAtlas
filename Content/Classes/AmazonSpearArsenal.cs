using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Buffs;
using WarpedAtlas.Content.Items.Uniques;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Projectiles;

namespace WarpedAtlas.Content.Classes
{
    #region Amazon Spear Damage Class & Passive Engine

    public class AmazonSpearDamageClass : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            if (damageClass == DamageClass.Generic || damageClass == DamageClass.Ranged)
                return StatInheritanceData.Full;

            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(DamageClass damageClass)
        {
            return damageClass == DamageClass.Ranged;
        }

        public override bool UseStandardCritCalcs => true;
    }

    public interface IAmazonSpearProj
    {
        bool SupportsRicochet { get; }
        bool SupportsExtraPierce { get; }
    }

    public class AmazonSunderGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public int SunderStacks;
        public int SunderDecayTicks;

        public override void PostAI(NPC npc)
        {
            if (SunderDecayTicks > 0)
            {
                SunderDecayTicks--;
                if (SunderDecayTicks == 0) SunderStacks = 0;
            }
        }

        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
        {
            if (SunderStacks > 0)
            {
                modifiers.ArmorPenetration += SunderStacks * 4f;
            }
        }
    }

    public class AmazonPassivePlayer : ModPlayer
    {
        // Additive Passive Trackers
        public float BonusSpearVelocity;
        public float BonusImpaleDamage;
        public float BonusLightningArcDamage;
        public int BonusSpearPierce;

        // Mechanical Notable & Keystone Flags
        public bool KS_SerratedRupture;
        public bool KS_PinnedQuarry;
        public bool KS_StormFork;
        public bool KS_Thunderhead;
        public bool KS_MomentumSkewer;
        public bool KS_RicochetMastery;
        public bool KS_FarShot;
        public bool KS_LongbowStance;
        public bool KS_HorizonLancer;
        public bool KS_CloseQuarters;
        public bool KS_PointBlank;
        public bool KS_SkirmishersSpear;
        public bool KS_SkyborneHuntress;
        public bool KS_ValkyriesAscent;
        public bool KS_PhantomReflex;
        public bool KS_LethalCounter;
        public bool KS_ShatterArmor;
        public bool KS_ExposedFlank;
        public bool KS_Overpenetration;

        // Amazon Accessory Flags
        public bool HasValkyriesGaleMantle;

        // Runtime Combat State
        public int PhantomReflexTicks;
        public int LethalCounterCharges;
        public int ThunderheadHitCounter;
        public int StormForkCooldown;
        public int GaleMantleHealCooldown;

        public override void ResetEffects()
        {
            BonusSpearVelocity = 0f;
            BonusImpaleDamage = 0f;
            BonusLightningArcDamage = 0f;
            BonusSpearPierce = 0;

            KS_SerratedRupture = KS_PinnedQuarry = KS_StormFork = KS_Thunderhead = false;
            KS_MomentumSkewer = KS_RicochetMastery = KS_FarShot = KS_LongbowStance = KS_HorizonLancer = false;
            KS_CloseQuarters = KS_PointBlank = KS_SkirmishersSpear = false;
            KS_SkyborneHuntress = KS_ValkyriesAscent = KS_PhantomReflex = KS_LethalCounter = false;
            KS_ShatterArmor = KS_ExposedFlank = KS_Overpenetration = false;
            HasValkyriesGaleMantle = false;

            if (PhantomReflexTicks > 0) PhantomReflexTicks--;
            if (StormForkCooldown > 0) StormForkCooldown--;
            if (GaleMantleHealCooldown > 0) GaleMantleHealCooldown--;
        }

        public void OnPlayerEvaded()
        {
            if (KS_PhantomReflex)
            {
                PhantomReflexTicks = 180; // 3s burst
                Player.AddBuff(ModContent.BuffType<AmazonPhantomReflexBuff>(), PhantomReflexTicks);
                CombatText.NewText(Player.Hitbox, Color.Cyan, "PHANTOM REFLEX!", dramatic: false);
            }

            if (KS_LethalCounter)
            {
                LethalCounterCharges = 3;
                Player.AddBuff(ModContent.BuffType<AmazonLethalCounterBuff>(), 2);
                CombatText.NewText(Player.Hitbox, Color.Gold, "LETHAL COUNTER (3x CRIT)", dramatic: false);
            }

            if (HasValkyriesGaleMantle)
            {
                if (Player.velocity.Y > -5f)
                {
                    Player.velocity.Y = -6.2f;
                }
                if (GaleMantleHealCooldown <= 0)
                {
                    GaleMantleHealCooldown = 90; // 1.5s CD
                    int heal = Math.Max(10, (int)(Player.statLifeMax2 * 0.06f));
                    Player.statLife = Math.Min(Player.statLifeMax2, Player.statLife + heal);
                    Player.HealEffect(heal);
                }
            }
        }

        /// <summary>
        /// Called deterministically inside AtlasProgressionPlayer Pass 2 after all passive nodes are summed.
        /// </summary>
        public void ApplyAmazonPass2(AtlasProgressionPlayer prog)
        {
            var spear = ModContent.GetInstance<AmazonSpearDamageClass>();

            if (KS_RicochetMastery)
            {
                Player.GetAttackSpeed(spear) -= 0.25f;
            }

            if (KS_SkirmishersSpear && Math.Abs(Player.velocity.X) > 1.5f)
            {
                prog.EvasionChance += 0.15f;
            }

            if (PhantomReflexTicks > 0)
            {
                Player.GetAttackSpeed(spear) += 0.35f;
                Player.moveSpeed += 0.20f;
            }

            bool airborne = Player.velocity.Y != 0f;
            if (airborne && KS_ValkyriesAscent)
            {
                Player.GetDamage(spear) += 0.25f;
                Player.endurance += 0.15f;
                Player.GetCritChance(spear) += 10f;
            }

            if (airborne && KS_SkyborneHuntress)
            {
                prog.EvasionChance += 0.12f;
                if (Player.itemAnimation > 0 && Player.velocity.Y > 1.5f)
                {
                    Player.velocity.Y *= 0.82f; // Hover-glide while hurling spears midair
                }
            }

            if (HasValkyriesGaleMantle)
            {
                if (airborne)
                {
                    prog.EvasionChance += 0.18f;
                    Player.GetDamage(spear) += 0.20f;
                }
                else
                {
                    Player.statDefense *= 0.5f;
                }
            }
        }
    }

    public class AmazonSpearGlobalProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        private Vector2 _spawnPos;
        private int _enemiesPierced;
        private int _ricochetsRemaining;
        private int _ricochetCount;
        private bool _isAmazonSpear;
        private bool _supportsRicochet;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (!projectile.friendly || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
                return;

            if (projectile.DamageType != ModContent.GetInstance<AmazonSpearDamageClass>())
                return;

            Player owner = Main.player[projectile.owner];
            if (owner == null || !owner.active)
                return;

            var amz = owner.GetModPlayer<AmazonPassivePlayer>();
            _isAmazonSpear = true;
            _spawnPos = owner.Center;

            bool supportsPierce = projectile.ModProjectile is not IAmazonSpearProj sp || sp.SupportsExtraPierce;
            _supportsRicochet = projectile.ModProjectile is not IAmazonSpearProj sr || sr.SupportsRicochet;

            if (amz.BonusSpearVelocity > 0f && _supportsRicochet)
            {
                projectile.velocity *= (1f + amz.BonusSpearVelocity);
            }

            if (amz.KS_PinnedQuarry && supportsPierce)
            {
                projectile.penetrate = 1;
            }
            else
            {
                if (supportsPierce && amz.BonusSpearPierce > 0 && projectile.penetrate > 0)
                {
                    projectile.penetrate += amz.BonusSpearPierce;
                }

                if (_supportsRicochet && amz.KS_RicochetMastery)
                {
                    _ricochetsRemaining = 3;
                    if (projectile.penetrate > 0 && projectile.penetrate < 4)
                    {
                        projectile.penetrate = 4;
                    }
                }
            }
        }

        public override bool OnTileCollide(Projectile projectile, Vector2 oldVelocity)
        {
            if (_isAmazonSpear && _supportsRicochet && _ricochetsRemaining > 0)
            {
                _ricochetsRemaining--;
                _ricochetCount++;

                if (Math.Abs(projectile.velocity.X - oldVelocity.X) > float.Epsilon)
                    projectile.velocity.X = -oldVelocity.X;
                if (Math.Abs(projectile.velocity.Y - oldVelocity.Y) > float.Epsilon)
                    projectile.velocity.Y = -oldVelocity.Y;

                SoundEngine.PlaySound(SoundID.Item10, projectile.Center);
                return false;
            }

            return base.OnTileCollide(projectile, oldVelocity);
        }

        public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (!_isAmazonSpear || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
                return;

            Player owner = Main.player[projectile.owner];
            if (owner == null || !owner.active)
                return;

            var amz = owner.GetModPlayer<AmazonPassivePlayer>();
            float distFromOrigin = Vector2.Distance(_spawnPos, target.Center);

            // Pinned Quarry (No Pierce -> +50% hit damage)
            if (amz.KS_PinnedQuarry)
            {
                modifiers.FinalDamage *= 1.50f;
            }

            // Momentum Skewer (+12% per enemy pierced)
            if (amz.KS_MomentumSkewer && _enemiesPierced > 0)
            {
                modifiers.FinalDamage *= (1f + Math.Min(0.84f, _enemiesPierced * 0.12f));
            }

            // Ricochet Mastery (+15% per bounce)
            if (amz.KS_RicochetMastery && _ricochetCount > 0)
            {
                modifiers.FinalDamage *= (1f + _ricochetCount * 0.15f);
            }

            // Positional Range Discipline: Close Quarters / Skirmisher vs Far Shot / Horizon Lancer
            if (amz.KS_SkirmishersSpear)
            {
                if (distFromOrigin <= 220f) modifiers.FinalDamage *= 1.45f;
            }
            else if (amz.KS_HorizonLancer)
            {
                if (distFromOrigin < 180f)
                {
                    modifiers.FinalDamage *= 0.75f;
                }
                else
                {
                    float t = MathHelper.Clamp((distFromOrigin - 180f) / 480f, 0f, 1f);
                    modifiers.FinalDamage *= (1f + t * 0.60f);
                    modifiers.ArmorPenetration += t * 25f;
                }
            }

            if (amz.KS_PointBlank)
            {
                if (distFromOrigin <= 220f) modifiers.FinalDamage *= 1.35f;
                else if (distFromOrigin >= 450f) modifiers.FinalDamage *= 0.85f;
            }
            if (amz.KS_CloseQuarters && distFromOrigin <= 240f)
            {
                modifiers.FinalDamage *= 1.15f;
            }
            if (amz.KS_FarShot && distFromOrigin > 160f)
            {
                float t = MathHelper.Clamp((distFromOrigin - 160f) / 480f, 0f, 1f);
                modifiers.FinalDamage *= (1f + t * 0.35f);
            }
            if (amz.KS_LongbowStance && distFromOrigin >= 300f)
            {
                modifiers.FinalDamage *= 1.20f;
            }

            // Armor-Sunder & Overpenetration branch (Dir 7 Outer Fork)
            if (amz.KS_Overpenetration)
            {
                int sunderPen = target.TryGetGlobalNPC(out AmazonSunderGlobalNPC sn) ? sn.SunderStacks * 4 : 0;
                float totalPen = owner.GetArmorPenetration(DamageClass.Generic)
                    + owner.GetArmorPenetration(ModContent.GetInstance<AmazonSpearDamageClass>())
                    + sunderPen;

                float excessPen = Math.Max(0f, totalPen - target.defense);
                if (excessPen > 0f)
                {
                    modifiers.FinalDamage *= (1f + Math.Min(0.60f, excessPen * 0.015f));
                    modifiers.CritDamage += Math.Min(0.40f, excessPen * 0.005f);
                }
            }

            // Lethal Counter (Evasion-triggered guaranteed crits)
            if (amz.KS_LethalCounter && amz.LethalCounterCharges > 0)
            {
                amz.LethalCounterCharges--;
                modifiers.SetCrit();
                modifiers.CritDamage += 0.40f;
            }
        }

        public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!_isAmazonSpear || projectile.owner != Main.myPlayer)
                return;

            Player owner = Main.player[projectile.owner];
            if (owner == null || !owner.active)
                return;

            var amz = owner.GetModPlayer<AmazonPassivePlayer>();

            _enemiesPierced++;

            // Shatter Armor: Crits inflict Ichor
            if (amz.KS_ShatterArmor && hit.Crit)
            {
                target.AddBuff(BuffID.Ichor, 240);
            }

            // Exposed Flank: Stack Sundered (-4 enemy Defense per stack, up to 5 stacks for 4s)
            if (amz.KS_ExposedFlank && target.TryGetGlobalNPC(out AmazonSunderGlobalNPC sunder))
            {
                sunder.SunderStacks = Math.Min(5, sunder.SunderStacks + 1);
                sunder.SunderDecayTicks = 240;
            }

            // Pinned Quarry: Focused single-target shockburst
            if (amz.KS_PinnedQuarry && projectile.type != ModContent.ProjectileType<AmazonLightningArcProj>())
            {
                int burstDmg = (int)(damageDone * 0.35f);
                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 110f)
                    {
                        other.SimpleStrikeNPC(burstDmg, other.Center.X >= target.Center.X ? 1 : -1);
                    }
                }
            }

            // Storm Fork: Crits fork 2 crackling storm arcs
            if (amz.KS_StormFork && hit.Crit && amz.StormForkCooldown <= 0 && projectile.type != ModContent.ProjectileType<AmazonLightningArcProj>())
            {
                amz.StormForkCooldown = 14;
                AmazonLightningArcProj.SpawnForkVolley(owner, target, (int)(damageDone * (0.45f + amz.BonusLightningArcDamage)), count: 2);
            }

            // Thunderhead: Every 4th hit calls down a Sky-Thunderbolt
            if (amz.KS_Thunderhead && projectile.type != ModContent.ProjectileType<AmazonLightningArcProj>())
            {
                amz.ThunderheadHitCounter++;
                if (amz.ThunderheadHitCounter >= 4)
                {
                    amz.ThunderheadHitCounter = 0;
                    float pen = owner.GetArmorPenetration(DamageClass.Generic);
                    int boltDmg = (int)(damageDone * (0.85f + pen * 0.015f));
                    Vector2 sky = target.Center + new Vector2(Main.rand.NextFloat(-32f, 32f), -260f);
                    Projectile.NewProjectile(owner.GetSource_OnHit(target), sky, Vector2.Zero, ModContent.ProjectileType<TlalocArcVisualProj>(), 0, 0f, owner.whoAmI, target.Center.X, target.Center.Y);
                    SoundEngine.PlaySound(SoundID.Item94, target.Center);
                    owner.ApplyDamageToNPC(target, boltDmg, 2f, 0, crit: hit.Crit);
                }
            }

            // Ricochet Mastery: Bounce toward next nearby enemy
            if (_supportsRicochet && amz.KS_RicochetMastery && _ricochetsRemaining > 0 && projectile.penetrate > 1)
            {
                NPC next = FindNextBounceTarget(target.Center, target.whoAmI, 360f);
                if (next != null)
                {
                    _ricochetsRemaining--;
                    _ricochetCount++;
                    float speed = Math.Max(12f, projectile.velocity.Length());
                    projectile.velocity = (next.Center - projectile.Center).SafeNormalize(Vector2.UnitX) * speed;
                }
            }
        }

        private static NPC FindNextBounceTarget(Vector2 from, int excludeWhoAmI, float maxRange)
        {
            NPC best = null;
            float bestDist = maxRange;
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.friendly && n.CanBeChasedBy() && n.whoAmI != excludeWhoAmI)
                {
                    float d = Vector2.Distance(from, n.Center);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = n;
                    }
                }
            }
            return best;
        }
    }

    #endregion

    #region Shared Amazon Sub-Projectiles (Lightning Arc & Impale Base)

    public class AmazonLightningArcProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => false;
        public bool SupportsExtraPierce => false;
        public override string Texture => "Terraria/Images/Item_" + ItemID.ThunderSpear;

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 2;
            Projectile.timeLeft = 45;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Electric, 0f, 0f, 90, Color.Cyan, 1.15f);
                d.noGravity = true;
            }

            if (Projectile.ai[0] == 1f) // Homing storm fork (Tlaloc's Fury)
            {
                NPC best = null;
                float bestDist = 420f;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (!n.friendly && n.CanBeChasedBy())
                    {
                        float d = Vector2.Distance(Projectile.Center, n.Center);
                        if (d < bestDist) { bestDist = d; best = n; }
                    }
                }
                if (best != null)
                {
                    Vector2 want = (best.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 15f;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, 0.14f);
                }
            }
        }

        public static void SpawnForkVolley(Player owner, NPC hitTarget, int damage, int count, bool homing = false)
        {
            if (owner.whoAmI != Main.myPlayer) return;
            SoundEngine.PlaySound(SoundID.Item93, hitTarget.Center);
            for (int i = 0; i < count; i++)
            {
                float angle = MathHelper.TwoPi * i / count + Main.rand.NextFloat(-0.25f, 0.25f);
                Vector2 vel = angle.ToRotationVector2() * 14f;
                Projectile.NewProjectile(owner.GetSource_OnHit(hitTarget), hitTarget.Center, vel, ModContent.ProjectileType<AmazonLightningArcProj>(), Math.Max(10, damage), 2f, owner.whoAmI, ai0: homing ? 1f : 0f);
            }
        }
    }

    #endregion

    #region Act 1: Bronze Pilum (Starter Impale)

    public class BronzePilum : AtlasUniqueItem
    {
        public override int BossTier => 1;
        public override string Archetype => "Amazon (Impale Javelin)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.Javelin;
        public override string EffectText => "Starter Amazon javelin. Fast thrown arc that embeds briefly and inflicts Bleeding.";
        public override string FlavorText => "Balanced in bronze, thrown to break the front line.";

        public override void SafeSetDefaults()
        {
            Item.width = 36; Item.height = 36;
            Item.damage = 32;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 17; Item.useAnimation = 17;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 4f;
            Item.crit = 8;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<BronzePilumProj>();
            Item.shootSpeed = 16f;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(gold: 2);
        }
    }

    public class BronzePilumProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => true;
        public bool SupportsExtraPierce => true;
        public override string Texture => "Terraria/Images/Item_" + ItemID.Javelin;

        public override void SetDefaults()
        {
            Projectile.width = 18; Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 2;
            Projectile.timeLeft = 180;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.ai[0]++;
            if (Projectile.ai[0] > 18f) Projectile.velocity.Y = Math.Min(16f, Projectile.velocity.Y + 0.28f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Bleeding, 240);
        }
    }

    #endregion

    #region Act 2: Storm-Tipped Javelin (Lightning Fury Split)

    public class StormTippedJavelin : AtlasUniqueItem
    {
        public override int BossTier => 2;
        public override string Archetype => "Amazon (Lightning Fury)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.ThunderSpear;
        public override string EffectText => "Splits into 3 crackling storm javelins on impact to clear dense monster packs.";
        public override string FlavorText => "One lance thrown; three bolts answered.";

        public override void SafeSetDefaults()
        {
            Item.width = 40; Item.height = 40;
            Item.damage = 46;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 18; Item.useAnimation = 18;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 4.5f;
            Item.crit = 10;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<StormTippedJavelinProj>();
            Item.shootSpeed = 17.5f;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 6);
        }
    }

    public class StormTippedJavelinProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => true;
        public bool SupportsExtraPierce => true;
        public override string Texture => "Terraria/Images/Item_" + ItemID.ThunderSpear;

        public override void SetDefaults()
        {
            Projectile.width = 20; Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 2;
            Projectile.timeLeft = 180;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.ai[0]++;
            if (Projectile.ai[0] > 22f) Projectile.velocity.Y = Math.Min(16f, Projectile.velocity.Y + 0.25f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Electric, 0f, 0f, 90, Color.Cyan, 1.0f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Player owner = Main.player[Projectile.owner];
            var amz = owner.GetModPlayer<AmazonPassivePlayer>();
            int forkDmg = (int)(damageDone * (0.48f + amz.BonusLightningArcDamage));
            AmazonLightningArcProj.SpawnForkVolley(owner, target, forkDmg, count: 3, homing: false);
        }
    }

    #endregion

    #region Act 3: Obsidian Atlatl (Daybreak / Impale Rupture)

    public class ObsidianAtlatl : AtlasUniqueItem
    {
        public override int BossTier => 3;
        public override string Archetype => "Amazon (Impale Javelin)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.BoneJavelin;
        public override string EffectText =>
            "Hurls heavy obsidian javelins that embed into enemies for 4 seconds.\n" +
            "Embedding 3 javelins into the same target detonates all lodged spears in an Impale Rupture.";
        public override string FlavorText => "Pin the quarry to the earth; let the third spear finish the hunt.";

        public override void SafeSetDefaults()
        {
            Item.width = 40; Item.height = 40;
            Item.damage = 68;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 16; Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 5.5f;
            Item.crit = 12;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<ObsidianAtlatlProj>();
            Item.shootSpeed = 18.5f;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 10);
        }
    }

    public class ObsidianAtlatlProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => false;
        public bool SupportsExtraPierce => false;
        public override string Texture => "Terraria/Images/Item_" + ItemID.BoneJavelin;

        private bool IsStuck { get => Projectile.ai[0] == 1f; set => Projectile.ai[0] = value ? 1f : 0f; }
        private int TargetIndex { get => (int)Projectile.ai[1]; set => Projectile.ai[1] = value; }
        private Vector2 _stickOffset;

        public override void SetDefaults()
        {
            Projectile.width = 20; Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 3;
            Projectile.timeLeft = 240;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        public override void AI()
        {
            if (IsStuck)
            {
                Projectile.tileCollide = false;
                if (TargetIndex < 0 || TargetIndex >= Main.maxNPCs || !Main.npc[TargetIndex].active)
                {
                    Projectile.Kill();
                    return;
                }

                NPC target = Main.npc[TargetIndex];
                Projectile.Center = target.Center - _stickOffset;
                Projectile.velocity = Vector2.Zero;

                if (Projectile.timeLeft % 20 == 0 && Main.myPlayer == Projectile.owner)
                {
                    var amz = Main.player[Projectile.owner].GetModPlayer<AmazonPassivePlayer>();
                    target.AddBuff(BuffID.OnFire3, 60);
                    int dotDmg = Math.Max(8, (int)((Projectile.damage / 4f) * (1f + amz.BonusImpaleDamage)));
                    target.SimpleStrikeNPC(dotDmg, 0, crit: false);
                }
                return;
            }

            Projectile.ai[2]++;
            if (Projectile.ai[2] > 18f) Projectile.velocity.Y = Math.Min(18f, Projectile.velocity.Y + 0.30f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
        }

        public override bool? CanHitNPC(NPC target) => IsStuck ? false : base.CanHitNPC(target);

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            IsStuck = true;
            TargetIndex = target.whoAmI;
            _stickOffset = target.Center - Projectile.Center;
            Projectile.timeLeft = 240;
            Projectile.netUpdate = true;

            List<Projectile> stuckList = new();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Projectile.owner && p.type == Type && p.ai[0] == 1f && (int)p.ai[1] == target.whoAmI)
                    stuckList.Add(p);
            }

            if (stuckList.Count >= 3 && Main.myPlayer == Projectile.owner)
            {
                Player owner = Main.player[Projectile.owner];
                var amz = owner.GetModPlayer<AmazonPassivePlayer>();
                float mult = 2.4f * (1f + amz.BonusImpaleDamage) * (amz.KS_SerratedRupture ? 1.45f : 1f);
                int burstDmg = (int)(Projectile.damage * mult);

                SoundEngine.PlaySound(SoundID.Item14, target.Center);
                CombatText.NewText(target.Hitbox, Color.OrangeRed, "IMPALE RUPTURE!", dramatic: true);

                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 165f)
                    {
                        if (amz.KS_SerratedRupture) other.AddBuff(BuffID.Ichor, 300);
                        other.SimpleStrikeNPC(burstDmg, other.Center.X >= target.Center.X ? 1 : -1, crit: hit.Crit);
                    }
                }

                for (int d = 0; d < 28; d++)
                {
                    Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * d / 28f) * Main.rand.NextFloat(4f, 8f);
                    Dust dust = Dust.NewDustPerfect(target.Center, DustID.SolarFlare, vel, 80, default, 1.8f);
                    dust.noGravity = true;
                }

                foreach (Projectile lodged in stuckList) lodged.Kill();
            }
        }
    }

    #endregion

    #region Act 4: Hallowed Skewer (Zero-G Rail-Lance)

    public class HallowedSkewer : AtlasUniqueItem
    {
        public override int BossTier => 4;
        public override string Archetype => "Amazon (Rail-Lance)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.Gungnir;
        public override string EffectText =>
            "Fires a zero-gravity radiant lance with infinite pierce.\n" +
            "Gains +15% damage for each enemy pierced in a line.";
        public override string FlavorText => "Light does not arc; it impales.";

        public override void SafeSetDefaults()
        {
            Item.width = 48; Item.height = 48;
            Item.damage = 96;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 6f;
            Item.crit = 14;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.shoot = ModContent.ProjectileType<HallowedSkewerProj>();
            Item.shootSpeed = 24f;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 14);
        }
    }

    public class HallowedSkewerProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => true;
        public bool SupportsExtraPierce => true;
        public override string Texture => "Terraria/Images/Item_" + ItemID.Gungnir;

        private int _pierceBonusCount;

        public override void SetDefaults()
        {
            Projectile.width = 24; Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = 75;
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.GoldFlame, 0f, 0f, 90, default, 1.25f);
            d.noGravity = true;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (_pierceBonusCount > 0)
            {
                modifiers.FinalDamage *= (1f + Math.Min(1.20f, _pierceBonusCount * 0.15f));
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            _pierceBonusCount++;
        }
    }

    #endregion

    #region Act 5: Glacial Trident (3-Spear Volley Fan)

    public class GlacialTrident : AtlasUniqueItem
    {
        public override int BossTier => 5;
        public override string Archetype => "Amazon (Volley Fan)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.NorthPole;
        public override string EffectText =>
            "Hurls a 3-spear glacial spread that inflicts Frostburn.\n" +
            "Critical Strikes shatter into frost blasts—deadly at close range.";
        public override string FlavorText => "Three prongs of winter; none can sidestep the storm.";

        public override void SafeSetDefaults()
        {
            Item.width = 46; Item.height = 46;
            Item.damage = 78;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 19; Item.useAnimation = 19;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 5f;
            Item.crit = 16;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item28;
            Item.shoot = ModContent.ProjectileType<GlacialTridentProj>();
            Item.shootSpeed = 19f;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.sellPrice(gold: 18);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            for (int i = -1; i <= 1; i++)
            {
                Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.11f), type, damage, knockback, player.whoAmI);
            }
            return false;
        }
    }

    public class GlacialTridentProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => true;
        public bool SupportsExtraPierce => true;
        public override string Texture => "Terraria/Images/Item_" + ItemID.NorthPole;

        public override void SetDefaults()
        {
            Projectile.width = 20; Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 2;
            Projectile.timeLeft = 110;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        public override void AI()
        {
            Projectile.ai[0]++;
            if (Projectile.ai[0] > 20f) Projectile.velocity.Y = Math.Min(16f, Projectile.velocity.Y + 0.22f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch, 0f, 0f, 90, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Frostburn, 240);
            if (hit.Crit && Main.myPlayer == Projectile.owner)
            {
                int p = Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero, ProjectileID.FrostBlastFriendly, (int)(damageDone * 0.55f), 2f, Projectile.owner);
                if (p >= 0 && p < Main.maxProjectiles)
                {
                    Main.projectile[p].DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
                }
            }
        }
    }

    #endregion

    #region Act 6: Sun-Piercer Javelin (Daybreak Upgrade + Solar Pillar Rupture)

    public class SunPiercerJavelin : AtlasUniqueItem
    {
        public override int BossTier => 6;
        public override string Archetype => "Amazon (Solar Daybreak)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.DayBreak;
        public override string EffectText =>
            "Lodges incandescent solar spears inflicting Daybreak.\n" +
            "Rupturing 3 lodged spears calls down a Solar Pillar scaling with Armor Penetration.";
        public override string FlavorText => "Forged in the core of Xiuhtecuhtli to pierce the heavens.";

        public override void SafeSetDefaults()
        {
            Item.width = 46; Item.height = 46;
            Item.damage = 118;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 14; Item.useAnimation = 14;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 6f;
            Item.crit = 15;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<SunPiercerJavelinProj>();
            Item.shootSpeed = 21f;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.sellPrice(gold: 24);
        }
    }

    public class SunPiercerJavelinProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => false;
        public bool SupportsExtraPierce => false;
        public override string Texture => "Terraria/Images/Item_" + ItemID.DayBreak;

        private bool IsStuck { get => Projectile.ai[0] == 1f; set => Projectile.ai[0] = value ? 1f : 0f; }
        private int TargetIndex { get => (int)Projectile.ai[1]; set => Projectile.ai[1] = value; }
        private Vector2 _stickOffset;

        public override void SetDefaults()
        {
            Projectile.width = 22; Projectile.height = 22;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 3;
            Projectile.timeLeft = 240;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        public override void AI()
        {
            if (IsStuck)
            {
                Projectile.tileCollide = false;
                if (TargetIndex < 0 || TargetIndex >= Main.maxNPCs || !Main.npc[TargetIndex].active)
                {
                    Projectile.Kill();
                    return;
                }

                NPC target = Main.npc[TargetIndex];
                Projectile.Center = target.Center - _stickOffset;
                Projectile.velocity = Vector2.Zero;

                if (Projectile.timeLeft % 18 == 0 && Main.myPlayer == Projectile.owner)
                {
                    var amz = Main.player[Projectile.owner].GetModPlayer<AmazonPassivePlayer>();
                    target.AddBuff(BuffID.Daybreak, 90);
                    int dotDmg = Math.Max(14, (int)((Projectile.damage * 0.30f) * (1f + amz.BonusImpaleDamage)));
                    target.SimpleStrikeNPC(dotDmg, 0, crit: false);
                }
                return;
            }

            Projectile.ai[2]++;
            if (Projectile.ai[2] > 22f) Projectile.velocity.Y = Math.Min(18f, Projectile.velocity.Y + 0.24f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.SolarFlare, 0f, 0f, 80, default, 1.3f);
            d.noGravity = true;
        }

        public override bool? CanHitNPC(NPC target) => IsStuck ? false : base.CanHitNPC(target);

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            IsStuck = true;
            TargetIndex = target.whoAmI;
            _stickOffset = target.Center - Projectile.Center;
            Projectile.timeLeft = 240;
            Projectile.netUpdate = true;

            List<Projectile> stuckList = new();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Projectile.owner && p.type == Type && p.ai[0] == 1f && (int)p.ai[1] == target.whoAmI)
                    stuckList.Add(p);
            }

            if (stuckList.Count >= 3 && Main.myPlayer == Projectile.owner)
            {
                Player owner = Main.player[Projectile.owner];
                var amz = owner.GetModPlayer<AmazonPassivePlayer>();
                float pen = owner.GetArmorPenetration(DamageClass.Generic);
                float mult = (2.6f + pen * 0.025f) * (1f + amz.BonusImpaleDamage) * (amz.KS_SerratedRupture ? 1.45f : 1f);
                int pillarDmg = (int)(Projectile.damage * mult);

                SoundEngine.PlaySound(SoundID.Item74, target.Center);
                CombatText.NewText(target.Hitbox, Color.Gold, "SOLAR RUPTURE!", dramatic: true);

                int p = Projectile.NewProjectile(owner.GetSource_OnHit(target), target.Center, Vector2.Zero, ProjectileID.InfernoFriendlyBlast, pillarDmg, 6f, owner.whoAmI);
                if (p >= 0 && p < Main.maxProjectiles)
                    Main.projectile[p].DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();

                if (amz.KS_SerratedRupture) target.AddBuff(BuffID.Ichor, 300);

                for (int y = -180; y <= 24; y += 12)
                {
                    Dust dust = Dust.NewDustPerfect(target.Center + new Vector2(Main.rand.NextFloat(-14f, 14f), y), DustID.GoldFlame, new Vector2(0f, 3f), 80, default, 1.7f);
                    dust.noGravity = true;
                }

                foreach (Projectile lodged in stuckList) lodged.Kill();
            }
        }
    }

    #endregion

    #region Act 7: Tlaloc's Fury (Lightning Fury Upgrade)

    public class TlalocsFury : AtlasUniqueItem
    {
        public override int BossTier => 7;
        public override string Archetype => "Amazon (Lightning Fury)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophytePartisan;
        public override string EffectText =>
            "Calls down a vertical Sky-Thunderbolt on hit and splits into 4 homing storm javelins.\n" +
            "Built to annihilate dense Endgame Map packs.";
        public override string FlavorText => "The rain god's spear strikes once—and the storm strikes everywhere.";

        public override void SafeSetDefaults()
        {
            Item.width = 48; Item.height = 48;
            Item.damage = 132;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 16; Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 5.5f;
            Item.crit = 16;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item93;
            Item.shoot = ModContent.ProjectileType<TlalocsFuryProj>();
            Item.shootSpeed = 22f;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 32);
        }
    }

    public class TlalocsFuryProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => true;
        public bool SupportsExtraPierce => true;
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophytePartisan;

        public override void SetDefaults()
        {
            Projectile.width = 22; Projectile.height = 22;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 2;
            Projectile.timeLeft = 140;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Electric, 0f, 0f, 80, Color.Cyan, 1.3f);
            d.noGravity = true;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Player owner = Main.player[Projectile.owner];
            if (owner.whoAmI != Main.myPlayer) return;

            var amz = owner.GetModPlayer<AmazonPassivePlayer>();
            Vector2 skyPos = target.Center + new Vector2(Main.rand.NextFloat(-28f, 28f), -260f);
            Projectile.NewProjectile(owner.GetSource_OnHit(target), skyPos, Vector2.Zero, ModContent.ProjectileType<TlalocArcVisualProj>(), 0, 0f, owner.whoAmI, target.Center.X, target.Center.Y);
            owner.ApplyDamageToNPC(target, (int)(damageDone * 0.55f), 1f, 0, crit: hit.Crit);

            int forkDmg = (int)(damageDone * (0.52f + amz.BonusLightningArcDamage));
            AmazonLightningArcProj.SpawnForkVolley(owner, target, forkDmg, count: 4, homing: true);
        }
    }

    #endregion

    #region Act 8: Spear of the Five Suns (Zenith-Style Spear Array — Cursor-Centered Damage Zone)

    public class SpearOfTheFiveSuns : AtlasUniqueItem
    {
        public override int BossTier => 8;
        public override string Archetype => "Amazon (Zenith Spear Array)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.DayBreak;
        public override string EffectText =>
            "Unleashes a returning Zenith-style storm of 9 legendary spears.\n" +
            "Aim directly on top of your target—outbound and return arcs intersect across your cursor, applying elemental debuffs.";
        public override string FlavorText => "Every lance forged beneath the Five Suns answers the call at once.";

        public static readonly int[] SpearVisualRoster =
        {
            ItemID.DayBreak,
            ItemID.NorthPole,
            ItemID.Gungnir,
            ItemID.MushroomSpear,
            ItemID.DarkLance,
            ItemID.CobaltNaginata,
            ItemID.ThunderSpear,
            ItemID.Trident,
            ItemID.Spear
        };

        private int _rosterCursor;

        public override void SafeSetDefaults()
        {
            Item.width = 48; Item.height = 48;
            Item.damage = 165;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = 12; Item.useAnimation = 12;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 6f;
            Item.crit = 16;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<FiveSunsSpearProj>();
            Item.shootSpeed = 16f;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 45);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            // Extend loop apex +55px beyond Main.MouseWorld so outbound & return arcs cross right over the cursor
            Vector2 toCursor = Main.MouseWorld - player.MountedCenter;
            float cursorDist = MathHelper.Clamp(toCursor.Length(), 160f, 660f);
            float loopPeakDist = cursorDist + 55f;
            Vector2 dir = toCursor.SafeNormalize(new Vector2(player.direction, 0f));

            for (int i = 0; i < 2; i++)
            {
                int spearItemId = SpearVisualRoster[_rosterCursor % SpearVisualRoster.Length];
                _rosterCursor++;

                float side = (i % 2 == 0 ? 1f : -1f) * Main.rand.NextFloat(42f, 86f);
                Vector2 packedTarget = dir * (loopPeakDist + Main.rand.NextFloat(-24f, 24f));

                Projectile.NewProjectile(
                    source,
                    player.MountedCenter,
                    packedTarget,
                    type,
                    damage,
                    knockback,
                    player.whoAmI,
                    ai0: spearItemId,
                    ai1: side
                );
            }

            return false;
        }
    }

    public class FiveSunsSpearProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => false;
        public bool SupportsExtraPierce => false;
        public override string Texture => "Terraria/Images/Item_" + ItemID.DayBreak;

        private const int TotalFlightTicks = 30;
        private Vector2 _targetOffset;
        private bool _initialized;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 14;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 48;
            Projectile.height = 48;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = TotalFlightTicks;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 9;
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            if (owner == null || !owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            if (!_initialized)
            {
                _initialized = true;
                _targetOffset = Projectile.velocity;
                if (_targetOffset.LengthSquared() < 16f)
                    _targetOffset = new Vector2(owner.direction * 320f, 0f);
                Projectile.velocity = Vector2.Zero;
            }

            float elapsed = TotalFlightTicks - Projectile.timeLeft;
            float t = MathHelper.Clamp(elapsed / TotalFlightTicks, 0f, 1f);
            float theta = t * MathHelper.TwoPi;

            // Tightened teardrop ellipse so both outbound and return passes slice through the cursor target
            float forward = (1f - (float)Math.Cos(theta)) * 0.5f;
            float lateral = (float)Math.Sin(theta) * Projectile.ai[1] * (1f - 0.30f * forward);

            Vector2 dir = Vector2.Normalize(_targetOffset);
            Vector2 perp = new Vector2(-dir.Y, dir.X);

            Vector2 prevCenter = Projectile.Center;
            Vector2 nextCenter = owner.MountedCenter + (_targetOffset * forward) + (perp * lateral);

            Projectile.Center = nextCenter;
            Vector2 delta = nextCenter - prevCenter;
            if (delta.LengthSquared() > 0.25f)
            {
                Projectile.rotation = delta.ToRotation() + MathHelper.PiOver4;
            }

            if (Main.rand.NextBool(2))
            {
                Color tint = GetSpearColor((int)Projectile.ai[0]);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.WhiteTorch, Vector2.Zero, 100, tint, 1.15f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            switch ((int)Projectile.ai[0])
            {
                case ItemID.DayBreak: target.AddBuff(BuffID.Daybreak, 180); break;
                case ItemID.NorthPole: target.AddBuff(BuffID.Frostburn, 240); break;
                case ItemID.DarkLance: target.AddBuff(BuffID.ShadowFlame, 240); break;
                case ItemID.Gungnir: target.AddBuff(BuffID.Ichor, 180); break;
                case ItemID.ThunderSpear: target.AddBuff(BuffID.OnFire3, 180); break;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int spearId = (int)Projectile.ai[0];
            if (spearId <= 0) spearId = ItemID.DayBreak;

            Main.instance.LoadItem(spearId);
            Texture2D spearTex = TextureAssets.Item[spearId].Value;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Color trailColor = GetSpearColor(spearId);

            for (int i = 1; i < Projectile.oldPos.Length; i++)
            {
                if (Projectile.oldPos[i] == Vector2.Zero || Projectile.oldPos[i - 1] == Vector2.Zero)
                    continue;

                Vector2 a = Projectile.oldPos[i - 1] + Projectile.Size * 0.5f - Main.screenPosition;
                Vector2 b = Projectile.oldPos[i] + Projectile.Size * 0.5f - Main.screenPosition;
                Vector2 diff = b - a;
                float len = diff.Length();
                if (len < 1f || len > 180f)
                    continue;

                float fade = 1f - (i / (float)Projectile.oldPos.Length);
                float thickness = MathHelper.Lerp(2f, 16f, fade);
                float rot = (float)Math.Atan2(diff.Y, diff.X);

                Main.spriteBatch.Draw(pixel, a, new Rectangle(0, 0, 1, 1), trailColor * (fade * 0.55f), rot, new Vector2(0f, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0f);
            }

            Vector2 drawPos = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(spearTex, drawPos, null, Color.White, Projectile.rotation, spearTex.Size() * 0.5f, 1.18f, SpriteEffects.None, 0);
            return false;
        }

        private static Color GetSpearColor(int spearItemId)
        {
            return spearItemId switch
            {
                ItemID.DayBreak => new Color(255, 145, 40),
                ItemID.NorthPole => new Color(110, 230, 255),
                ItemID.Gungnir => new Color(255, 225, 95),
                ItemID.MushroomSpear => new Color(75, 130, 255),
                ItemID.DarkLance => new Color(185, 70, 255),
                ItemID.CobaltNaginata => new Color(65, 165, 255),
                ItemID.ThunderSpear => new Color(255, 240, 120),
                ItemID.Trident => new Color(90, 240, 210),
                _ => new Color(230, 230, 240)
            };
        }
    }

    #endregion

    public class AmazonTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "amazon";
        public override string Usage => "/amazon [spears | gear | all]";
        public override string Description => "Grants Amazon Unique Spears, Base Spears, Campaign Armor & Accessories for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "spears";
            var src = caller.Player.GetSource_Misc("AmazonTestGear");

            if (arg is "spears" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<BronzePilum>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<StormTippedJavelin>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ObsidianAtlatl>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<HallowedSkewer>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<GlacialTrident>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SunPiercerJavelin>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<TlalocsFury>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SpearOfTheFiveSuns>());
            }

            if (arg is "gear" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<IronJavelinSpear>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<QuetzalHarpoonSpear>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ObsidianLanceSpear>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SolarPartisanSpear>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<HuntressHeadband>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<HuntressBrigandine>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<HuntressGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SkirmisherHelm>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SkirmisherCuirass>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SkirmisherTreads>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ValkyrieCirclet>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ValkyriePlate>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ValkyrieGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AtlatlWristguard>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<LancerEmblem>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ValkyriePlume>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<StormcallerBracer>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<QuiverOfTheAtlatl>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ValkyriesGaleMantle>());
            }

            caller.Reply($"Granted Amazon kit ({arg})!", Color.Gold);
        }
    }
}