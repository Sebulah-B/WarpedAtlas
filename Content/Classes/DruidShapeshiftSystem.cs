using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Items.Uniques;
using WarpedAtlas.Content.Players;

namespace WarpedAtlas.Content.Classes
{
    #region Druid Primal Damage Class, Forms & Spirit Ward Policy

    public class DruidPrimalDamageClass : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
        {
            if (damageClass == DamageClass.Generic)
                return StatInheritanceData.Full;

            if (damageClass == DamageClass.Summon)
                return new StatInheritanceData(damageInheritance: 1f, critChanceInheritance: 1f, attackSpeedInheritance: 0f, armorPenInheritance: 1f, knockbackInheritance: 1f);

            if (damageClass == DamageClass.Melee)
                return new StatInheritanceData(damageInheritance: 0f, critChanceInheritance: 0f, attackSpeedInheritance: 1f, armorPenInheritance: 0f, knockbackInheritance: 1f);

            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(DamageClass damageClass)
        {
            return damageClass == DamageClass.Summon || damageClass == DamageClass.Melee;
        }

        public override bool UseStandardCritCalcs => true;
    }

    public enum DruidForm
    {
        Human = 0,
        Werewolf = 1,
        Werebear = 2
    }

    public enum DruidWardPolicy
    {
        BloodSworn,   // No innate Spirit Ward leech (relies on Ward Claws / Pack Instinct / Shadow Pounce)
        SpiritBound,  // Innately leeches Spirit Ward on both claw swings and relic projectiles
        EclipseBound  // Actively drains Spirit Ward for burst power; no innate Ward leech
    }

    public interface IDruidFormRelic
    {
        DruidForm AllowedForm { get; }
    }

    public interface IDruidWardRelic
    {
        DruidWardPolicy WardPolicy { get; }
        float InnateWardLeechPct => 0f;
    }

    public interface IDruidSummonWeapon { }

    public class WerewolfFormBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Werewolf;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.GetModPlayer<DruidShapeshiftPlayer>().ActiveForm != DruidForm.Werewolf)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }
            player.buffTime[buffIndex] = 10;
        }
    }

    public class WerebearFormBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Endurance;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.GetModPlayer<DruidShapeshiftPlayer>().ActiveForm != DruidForm.Werebear)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }
            player.buffTime[buffIndex] = 10;
        }
    }

    #endregion

    #region Druid Shapeshift Player & Weapon Clamping

    public class DruidShapeshiftPlayer : ModPlayer
    {
        public DruidForm ActiveForm { get; private set; } = DruidForm.Human;

        private int _clampNoticeCooldown;
        private int _lungeCooldown;
        private int _leechCooldown;
        private int _comboCounter;
        private int _phantomWolfCooldown;

        public void ToggleForm(DruidForm form)
        {
            ActiveForm = (ActiveForm == form) ? DruidForm.Human : form;

            Player.ClearBuff(ModContent.BuffType<WerewolfFormBuff>());
            Player.ClearBuff(ModContent.BuffType<WerebearFormBuff>());

            if (ActiveForm == DruidForm.Werewolf)
            {
                Player.AddBuff(ModContent.BuffType<WerewolfFormBuff>(), 10);
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.25f, Volume = 0.85f }, Player.Center);
                CombatText.NewText(Player.Hitbox, Color.Crimson, "WEREWOLF FORM", dramatic: true);
            }
            else if (ActiveForm == DruidForm.Werebear)
            {
                Player.AddBuff(ModContent.BuffType<WerebearFormBuff>(), 10);
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.35f, Volume = 0.95f }, Player.Center);
                CombatText.NewText(Player.Hitbox, new Color(215, 165, 95), "WEREBEAR FORM", dramatic: true);
            }
            else
            {
                SoundEngine.PlaySound(SoundID.Item4, Player.Center);
                CombatText.NewText(Player.Hitbox, Color.LightGray, "HUMAN FORM", dramatic: false);
            }

            int dustId = ActiveForm == DruidForm.Werebear ? DustID.Stone : DustID.Blood;
            for (int i = 0; i < 18; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(4.5f, 4.5f);
                Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, dustId, vel.X, vel.Y, 90, default, 1.4f);
                d.noGravity = true;
            }
        }

        public override void ResetEffects()
        {
            if (_clampNoticeCooldown > 0) _clampNoticeCooldown--;
            if (_lungeCooldown > 0) _lungeCooldown--;
            if (_leechCooldown > 0) _leechCooldown--;
            if (_phantomWolfCooldown > 0) _phantomWolfCooldown--;
        }

        public override void PostUpdateEquips()
        {
            if (ActiveForm == DruidForm.Human)
                return;

            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
            var primal = ModContent.GetInstance<DruidPrimalDamageClass>();
            ModItem held = Player.HeldItem?.ModItem;

            if (ActiveForm == DruidForm.Werewolf)
            {
                Player.wereWolf = true;
                Player.forceWerewolf = true;
                Player.moveSpeed += 0.22f;
                Player.jumpSpeedBoost += 1.6f;
                prog.EvasionChance += 0.10f;
                Player.GetCritChance(primal) += 8f;
            }
            else if (ActiveForm == DruidForm.Werebear)
            {
                Player.wereWolf = true;
                Player.forceWerewolf = true;
                Player.statDefense += 25;
                Player.endurance += 0.20f;
                Player.noKnockback = true;
                Player.moveSpeed -= 0.15f;
                if (Main.rand.NextBool(4))
                {
                    Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Stone, 0f, -0.6f, 100, default, 1.15f);
                    d.noGravity = true;
                }
            }

            // Relic-specific passive scalings evaluated cleanly inside PostUpdateEquips
            if (held is VenomfangPelt && prog.EvasionChance > 0f)
            {
                Player.GetDamage(primal) += prog.EvasionChance;
            }
            else if (held is JackalsMuzzle)
            {
                float moveBonus = Player.moveSpeed - 1f;
                if (moveBonus > 0f) Player.GetAttackSpeed(primal) += moveBonus;
            }
            else if (held is SilvermoonCrescent && prog.MaxWard > 0)
            {
                Player.GetCritChance(primal) += prog.MaxWard / 10f;
            }
            else if (held is FangOfTheBloodMoon)
            {
                int minionSlots = Math.Max(0, Player.maxMinions);
                Player.GetAttackSpeed(primal) += minionSlots * 0.12f;
                Player.GetCritChance(primal) += minionSlots * 6f;
                Player.statDefense *= 0.5f;
            }
            else if (held is TectonicHide && Player.endurance > 0f)
            {
                Player.GetDamage(primal) += Player.endurance * 1.25f;
            }
            else if (held is AlphasEclipse && prog.CurrentWard > 0f)
            {
                Player.GetDamage(primal) += 0.45f;
                Player.GetAttackSpeed(primal) += 0.30f;
                if (Player.itemAnimation > 0)
                {
                    prog.CurrentWard = Math.Max(0f, prog.CurrentWard - 0.55f);
                }
            }
        }

        public override bool CanUseItem(Item item)
        {
            if (ActiveForm == DruidForm.Human || item == null || item.IsAir)
                return base.CanUseItem(item);

            bool isWeapon = item.damage > 0 && !item.accessory && !item.consumable && item.healLife <= 0 && item.healMana <= 0;
            if (!isWeapon)
                return base.CanUseItem(item);

            if (item.ModItem is IDruidSummonWeapon)
                return true;

            if (item.ModItem is IDruidFormRelic relic && relic.AllowedForm == ActiveForm)
                return true;

            if (_clampNoticeCooldown <= 0 && Player.whoAmI == Main.myPlayer)
            {
                _clampNoticeCooldown = 90;
                CombatText.NewText(Player.Hitbox, Color.OrangeRed, $"Shapeshifted ({ActiveForm}): Matching Form Relic or Wolf Totem Required!", dramatic: false);
            }
            return false;
        }

        /// <summary>
        /// Performs a short feral lunge toward the cursor unless the player holds the opposite movement key to stay planted.
        /// </summary>
        public void TryFeralLunge(Vector2 aimWorld, float impulse = 6.5f)
        {
            if (ActiveForm != DruidForm.Werewolf || _lungeCooldown > 0)
                return;

            Vector2 dir = (aimWorld - Player.Center).SafeNormalize(new Vector2(Player.direction, 0f));

            bool holdingOpposite = (dir.X > 0.1f && Player.controlLeft) || (dir.X < -0.1f && Player.controlRight);
            if (holdingOpposite)
                return;

            _lungeCooldown = 26;
            Player.velocity.X = MathHelper.Clamp(Player.velocity.X + dir.X * impulse, -11.5f, 11.5f);
            if (Player.velocity.Y == 0f && dir.Y < -0.25f)
            {
                Player.velocity.Y = -6.5f;
            }
        }

        public int NextComboStep()
        {
            _comboCounter = (_comboCounter + 1) % 3;
            return _comboCounter;
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            ApplyFormOnHit(item.ModItem, target, hit, damageDone);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
            {
                ApplyFormOnHit(Player.HeldItem?.ModItem, target, hit, damageDone);
            }
        }

        private void ApplyFormOnHit(ModItem held, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (ActiveForm == DruidForm.Human || target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
            var dp = Player.GetModPlayer<DruidPassivePlayer>();

            // Explicit Spirit Ward Leech: Spirit-Bound relics and/or Eclipse Totem accessory
            if (prog.MaxWard > 0)
            {
                float wardLeech = 0f;
                if (held is IDruidWardRelic wardRelic && wardRelic.WardPolicy == DruidWardPolicy.SpiritBound)
                {
                    wardLeech += wardRelic.InnateWardLeechPct;
                }
                if (dp.HasEclipseTotem)
                {
                    wardLeech += 0.06f;
                }

                if (wardLeech > 0f)
                {
                    float cap = prog.MaxWard * Math.Max(1f, prog.WardOvercapMultiplier);
                    prog.CurrentWard = Math.Min(cap, prog.CurrentWard + damageDone * wardLeech);
                }
            }

            if (ActiveForm == DruidForm.Werewolf)
            {
                target.AddBuff(BuffID.Bleeding, 240);
            }

            // Act 2: Venomfang Pelt toxic spread
            if (held is VenomfangPelt)
            {
                target.AddBuff(BuffID.Poisoned, 300);
                target.AddBuff(BuffID.Venom, 180);
            }
            // Act 3: Jackal's Muzzle defense shred
            else if (held is JackalsMuzzle && hit.Crit)
            {
                target.AddBuff(BuffID.Ichor, 240);
            }
            // Act 5: Fenrir's Maw frost shatter on crit scaling with Max Life
            else if (held is FenrirsMaw)
            {
                target.AddBuff(BuffID.Frostburn, 240);
                target.AddBuff(BuffID.Chilled, 180);

                if (hit.Crit)
                {
                    SoundEngine.PlaySound(SoundID.Item27, target.Center);
                    int shatterDmg = (int)(Player.statLifeMax2 * 0.45f + damageDone * 0.4f);
                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && other.whoAmI != target.whoAmI && Vector2.Distance(other.Center, target.Center) <= 135f)
                        {
                            other.SimpleStrikeNPC(shatterDmg, other.Center.X >= target.Center.X ? 1 : -1);
                        }
                    }
                    for (int i = 0; i < 16; i++)
                    {
                        Dust d = Dust.NewDustDirect(target.position, target.width, target.height, DustID.IceTorch, Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-5f, 5f), 80, default, 1.6f);
                        d.noGravity = true;
                    }
                }
            }
            // Act 6: Fang of the Blood Moon bleed leech
            else if (held is FangOfTheBloodMoon && _leechCooldown <= 0 && target.HasBuff(BuffID.Bleeding))
            {
                _leechCooldown = 18;
                int heal = Math.Clamp((int)(damageDone * 0.03f), 2, 20);
                Player.statLife = Math.Min(Player.statLifeMax2, Player.statLife + heal);
                Player.HealEffect(heal);
            }
            // Act 8: Alpha's Eclipse spectral pack wolf lunge on crit
            else if (held is AlphasEclipse && hit.Crit && _phantomWolfCooldown <= 0)
            {
                _phantomWolfCooldown = 22;
                Vector2 spawnPos = Player.Center + new Vector2(-Player.direction * 48f, -12f);
                Vector2 vel = (target.Center - spawnPos).SafeNormalize(Vector2.UnitX) * 18f;
                Projectile.NewProjectile(Player.GetSource_OnHit(target), spawnPos, vel, ModContent.ProjectileType<DruidPhantomWolfProj>(), (int)(damageDone * 0.9f), 4f, Player.whoAmI);
            }
        }
    }

    #endregion

    #region Base Druid Form Relic & Projectiles

    public abstract class DruidFormRelicBase : AtlasUniqueItem, IDruidFormRelic, IDruidWardRelic
    {
        public virtual DruidForm AllowedForm => DruidForm.Werewolf;
        public virtual DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        public virtual float InnateWardLeechPct => WardPolicy == DruidWardPolicy.SpiritBound ? 0.08f : 0f;
        public virtual float DamagePerLevel => 2f;
        public virtual float DamagePerAct => 8f;

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                player.GetModPlayer<DruidShapeshiftPlayer>().ToggleForm(AllowedForm);
                return false;
            }
            return player.GetModPlayer<DruidShapeshiftPlayer>().ActiveForm == AllowedForm;
        }

        public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            damage.Base += (prog.Level * DamagePerLevel) + (prog.HighestUnlockedAct * DamagePerAct);
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            base.ModifyTooltips(tooltips);

            (string label, Color color) = WardPolicy switch
            {
                DruidWardPolicy.SpiritBound => ($"[Spirit-Bound] Innately leeches {(int)Math.Round(InnateWardLeechPct * 100f)}% damage as Spirit Ward", new Color(210, 120, 255)),
                DruidWardPolicy.EclipseBound => ("[Eclipse-Bound] Drains Spirit Ward to empower strikes (No innate Ward leech)", new Color(255, 110, 150)),
                _ => ("[Blood-Sworn] No innate Spirit Ward leech (Relies on passives or Wolf Pack summons)", new Color(215, 145, 115))
            };

            int insertIdx = Math.Min(2, tooltips.Count);
            tooltips.Insert(insertIdx, new TooltipLine(Mod, "DruidWardPolicy", label) { OverrideColor = color });
        }
    }

    public class DruidLunarSlashProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.IceSickle;

        public override void SetDefaults()
        {
            Projectile.width = 38;
            Projectile.height = 38;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Projectile.penetrate = 4;
            Projectile.timeLeft = 42;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.rotation += 0.35f * Projectile.direction;
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.WhiteTorch, 0f, 0f, 90, new Color(165, 225, 255), 1.3f);
                d.noGravity = true;
            }
        }
    }

    public class DruidPhantomWolfProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Wolf;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = Main.npcFrameCount[NPCID.Wolf];
        }

        public override void SetDefaults()
        {
            Projectile.width = 44;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Projectile.penetrate = 5;
            Projectile.timeLeft = 45;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        public override void AI()
        {
            Projectile.spriteDirection = Projectile.velocity.X >= 0 ? -1 : 1;
            if (++Projectile.frameCounter >= 4)
            {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];
            }

            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Blood, -Projectile.velocity.X * 0.2f, 0f, 100, Color.Crimson, 1.3f);
            d.noGravity = true;
        }

        public override Color? GetAlpha(Color lightColor) => new Color(255, 95, 110, 185);
    }

    #endregion

    #region Act 1-8 Druid Form Relics

    // ACT 1: Moonbound Claw (Blood-Sworn)
    public class MoonboundClaw : DruidFormRelicBase
    {
        public override int BossTier => 1;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        public override float DamagePerLevel => 2.0f;
        public override float DamagePerAct => 8f;
        public override string Archetype => "Druid (Werewolf - Blood-Sworn)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.FeralClaws;
        public override string EffectText =>
            "Right-Click to toggle Werewolf Form.\n" +
            "+2 Base Damage per Level, +8 per Unlocked Act. Hold opposite direction to suppress lunge.";
        public override string FlavorText => "Iron breaks against the moon. Bone and claw endure.";

        public override void SafeSetDefaults()
        {
            Item.width = 32; Item.height = 32;
            Item.damage = 28;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 15; Item.useAnimation = 15;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 4.5f;
            Item.crit = 10;
            Item.scale = 1.25f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 4);
        }

        public override bool? UseItem(Player player)
        {
            player.GetModPlayer<DruidShapeshiftPlayer>().TryFeralLunge(Main.MouseWorld);
            return true;
        }
    }

    // ACT 2: Venomfang Pelt (Blood-Sworn)
    public class VenomfangPelt : DruidFormRelicBase
    {
        public override int BossTier => 2;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        public override float DamagePerLevel => 2.2f;
        public override float DamagePerAct => 8f;
        public override string Archetype => "Druid (Werewolf - Blood-Sworn)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.Stinger;
        public override string EffectText =>
            "Right-Click to toggle Werewolf Form. +2.2 Base Dmg/Level.\n" +
            "Lunges release lingering toxic spore clouds. Gains +1% Primal Damage per 1% Evasion.";
        public override string FlavorText => "Stalk through the canopy mist; let the venom finish the chase.";

        public override void SafeSetDefaults()
        {
            Item.width = 32; Item.height = 32;
            Item.damage = 36;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 14; Item.useAnimation = 14;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 4f;
            Item.crit = 12;
            Item.scale = 1.3f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ProjectileID.SporeCloud;
            Item.shootSpeed = 4f;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 7);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            player.GetModPlayer<DruidShapeshiftPlayer>().TryFeralLunge(Main.MouseWorld, 7f);
            int p = Projectile.NewProjectile(source, player.Center, velocity * 0.5f, ProjectileID.SporeCloud, (int)(damage * 0.6f), 1f, player.whoAmI);
            if (p >= 0 && p < Main.maxProjectiles)
            {
                Main.projectile[p].friendly = true;
                Main.projectile[p].hostile = false;
                Main.projectile[p].DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
                Main.projectile[p].timeLeft = 110;
            }
            return false;
        }
    }

    // ACT 3: Jackal's Muzzle (Blood-Sworn)
    public class JackalsMuzzle : DruidFormRelicBase
    {
        public override int BossTier => 3;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        public override float DamagePerLevel => 2.4f;
        public override float DamagePerAct => 9f;
        public override string Archetype => "Druid (Werewolf - Blood-Sworn)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.SharkToothNecklace;
        public override string EffectText =>
            "Right-Click to toggle Werewolf Form. +2.4 Base Dmg/Level.\n" +
            "Bonus Movement Speed adds to Primal Attack Speed. Crits shred enemy Defense (Ichor).";
        public override string FlavorText => "Faster than sand over dunes; sharper than sun-bleached bone.";

        public override void SafeSetDefaults()
        {
            Item.width = 32; Item.height = 32;
            Item.damage = 44;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 11; Item.useAnimation = 11;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 3.5f;
            Item.crit = 14;
            Item.scale = 1.28f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 10);
        }

        public override bool? UseItem(Player player)
        {
            player.GetModPlayer<DruidShapeshiftPlayer>().TryFeralLunge(Main.MouseWorld, 7.5f);
            return true;
        }
    }

    // ACT 4: Silvermoon Crescent (Spirit-Bound)
    public class SilvermoonCrescent : DruidFormRelicBase
    {
        public override int BossTier => 4;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.SpiritBound;
        public override float InnateWardLeechPct => 0.08f;
        public override float DamagePerLevel => 2.6f;
        public override float DamagePerAct => 10f;
        public override string Archetype => "Druid (Werewolf - Spirit-Bound)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.MoonCharm;
        public override string EffectText =>
            "Right-Click to toggle Werewolf Form. +2.6 Base Dmg/Level.\n" +
            "Every 3rd claw strike launches a piercing Lunar Slash. +1% Crit per 10 Max Spirit Ward.";
        public override string FlavorText => "When the moon rises full, every claw stroke cuts the sky.";

        public override void SafeSetDefaults()
        {
            Item.width = 34; Item.height = 34;
            Item.damage = 54;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 13; Item.useAnimation = 13;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5f;
            Item.crit = 12;
            Item.scale = 1.38f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.shoot = ModContent.ProjectileType<DruidLunarSlashProj>();
            Item.shootSpeed = 14f;
            Item.rare = ItemRarityID.LightPurple;
            Item.value = Item.sellPrice(gold: 14);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            var druid = player.GetModPlayer<DruidShapeshiftPlayer>();
            druid.TryFeralLunge(Main.MouseWorld, 6.8f);
            if (druid.NextComboStep() == 0)
            {
                Projectile.NewProjectile(source, position, velocity, type, (int)(damage * 1.15f), knockback, player.whoAmI);
            }
            return false;
        }
    }

    // ACT 5: Fenrir's Maw (Blood-Sworn)
    public class FenrirsMaw : DruidFormRelicBase
    {
        public override int BossTier => 5;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        public override float DamagePerLevel => 2.8f;
        public override float DamagePerAct => 11f;
        public override string Archetype => "Druid (Werewolf - Blood-Sworn)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.IceSickle;
        public override string EffectText =>
            "Right-Click to toggle Werewolf Form. +2.8 Base Dmg/Level.\n" +
            "Frostbite claws chill foes; Critical Strikes shatter nearby enemies for 45% of your Max Life.";
        public override string FlavorText => "Winter does not bite -- it breaks.";

        public override void SafeSetDefaults()
        {
            Item.width = 36; Item.height = 36;
            Item.damage = 64;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 16; Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6.5f;
            Item.crit = 16;
            Item.scale = 1.48f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item28;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.sellPrice(gold: 18);
        }

        public override bool? UseItem(Player player)
        {
            player.GetModPlayer<DruidShapeshiftPlayer>().TryFeralLunge(Main.MouseWorld, 6.2f);
            return true;
        }
    }

    // ACT 6: Fang of the Blood Moon (Blood-Sworn)
    public class FangOfTheBloodMoon : DruidFormRelicBase
    {
        public override int BossTier => 6;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        public override float DamagePerLevel => 3.0f;
        public override float DamagePerAct => 12f;
        public override string Archetype => "Druid (Werewolf - Blood-Sworn)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.BladedGlove;
        public override string EffectText =>
            "Right-Click to toggle Werewolf Form. +3 Base Dmg/Level.\n" +
            "+12% Attack Speed & +6% Crit per Max Minion Slot. Unleashes crimson slash waves & leeches Life on Bleed.\n" +
            "Tradeoff: Halves Defense while shifted.";
        public override string FlavorText => "The pack does not follow the alpha -- it becomes his fangs.";

        public override void SafeSetDefaults()
        {
            Item.width = 34; Item.height = 34;
            Item.damage = 72;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 14; Item.useAnimation = 14;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5.5f;
            Item.crit = 14;
            Item.scale = 1.45f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.shoot = ProjectileID.BloodShot;
            Item.shootSpeed = 14f;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.sellPrice(gold: 24);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            player.GetModPlayer<DruidShapeshiftPlayer>().TryFeralLunge(Main.MouseWorld, 6.8f);

            for (int i = -1; i <= 1; i++)
            {
                int p = Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.14f), type, (int)(damage * 0.72f), knockback, player.whoAmI);
                if (p >= 0 && p < Main.maxProjectiles)
                {
                    Main.projectile[p].friendly = true;
                    Main.projectile[p].hostile = false;
                    Main.projectile[p].DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
                }
            }
            return false;
        }
    }

    // ACT 7: Tectonic Hide (Werebear - Spirit-Bound)
    public class TectonicHide : DruidFormRelicBase
    {
        public override DruidForm AllowedForm => DruidForm.Werebear;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.SpiritBound;
        public override float InnateWardLeechPct => 0.10f;
        public override int BossTier => 7;
        public override float DamagePerLevel => 3.2f;
        public override float DamagePerAct => 13f;
        public override string Archetype => "Druid (Werebear - Spirit-Bound)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.GolemFist;
        public override string EffectText =>
            "Right-Click to shift into Werebear Form (+25 Defense, +20% Endurance, Knockback Immunity, -15% Move Speed).\n" +
            "+3.2 Base Dmg/Level. Endurance scales Primal Damage. Heavy swipes trigger seismic impact blasts.";
        public override string FlavorText => "Roots crack stone; the mountain walks on four paws.";

        public override void SafeSetDefaults()
        {
            Item.width = 40; Item.height = 40;
            Item.damage = 96;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 24; Item.useAnimation = 24;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 11f;
            Item.crit = 12;
            Item.scale = 1.65f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item14;
            Item.shoot = ProjectileID.InfernoFriendlyBlast;
            Item.shootSpeed = 1f;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 30);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Vector2 slamCenter = player.Center + new Vector2(player.direction * 64f, 6f);
            int p = Projectile.NewProjectile(source, slamCenter, Vector2.Zero, ProjectileID.InfernoFriendlyBlast, (int)(damage * 0.85f), 8f, player.whoAmI);
            if (p >= 0 && p < Main.maxProjectiles)
            {
                Main.projectile[p].DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            }
            for (int i = 0; i < 14; i++)
            {
                Dust.NewDust(slamCenter - new Vector2(24, 12), 48, 24, DustID.Stone, Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-5f, -1f), 80, default, 1.5f);
            }
            return false;
        }
    }

    // ACT 8: Alpha's Eclipse (Eclipse-Bound)
    public class AlphasEclipse : DruidFormRelicBase
    {
        public override int BossTier => 8;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.EclipseBound;
        public override float DamagePerLevel => 3.6f;
        public override float DamagePerAct => 15f;
        public override string Archetype => "Druid (Werewolf - Eclipse-Bound)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.CelestialShell;
        public override string EffectText =>
            "Right-Click to toggle Werewolf Form. +3.6 Base Dmg/Level.\n" +
            "Critical Strikes summon spectral Pack Wolves that lunge through foes.\n" +
            "Drains Spirit Ward while attacking to sustain +45% Primal Damage & +30% Attack Speed.";
        public override string FlavorText => "When the eclipse swallows the sun, the pack hunts without end.";

        public override void SafeSetDefaults()
        {
            Item.width = 38; Item.height = 38;
            Item.damage = 112;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = 12; Item.useAnimation = 12;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6f;
            Item.crit = 18;
            Item.scale = 1.55f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 45);
        }

        public override bool? UseItem(Player player)
        {
            player.GetModPlayer<DruidShapeshiftPlayer>().TryFeralLunge(Main.MouseWorld, 7.6f);
            return true;
        }
    }

    #endregion

    public class DruidTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "druid";
        public override string Usage => "/druid [form | bear | gear | all]";
        public override string Description => "Grants Druid Form Relics, Wolf Totems, Campaign Armor & Accessories, or toggles forms.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "relics";

            if (arg == "form")
            {
                caller.Player.GetModPlayer<DruidShapeshiftPlayer>().ToggleForm(DruidForm.Werewolf);
                return;
            }
            if (arg == "bear")
            {
                caller.Player.GetModPlayer<DruidShapeshiftPlayer>().ToggleForm(DruidForm.Werebear);
                return;
            }

            var src = caller.Player.GetSource_Misc("DruidTestGear");

            if (arg is "relics" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MoonboundClaw>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<VenomfangPelt>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<JackalsMuzzle>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SilvermoonCrescent>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FenrirsMaw>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FangOfTheBloodMoon>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<TectonicHide>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AlphasEclipse>());
            }

            if (arg is "gear" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<IronWolfClaw>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<BrambleFangClaw>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ObsidianBearMaul>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SolarLupineClaw>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<TimberWolfTotem>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<BrambleStalkerTotem>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<LunarAlphaTotem>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<WildpeltCowl>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<WildpeltJerkin>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<WildpeltLeggings>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<BriarhideMask>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<BriarhideHarness>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<BriarhideGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MoonbarkCrown>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MoonbarkMantle>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MoonbarkTreads>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AlphaFangNecklace>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<PrimalEmblem>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MoonlitPeltCharm>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<UrsineHeartstone>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<HeartOfTheFeralPack>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<EclipseTotem>());
            }

            caller.Reply($"Granted Druid kit ({arg})! Right-click any Form Relic to shift; Wolf Totems can be cast while shifted.", Color.Crimson);
        }
    }
}
