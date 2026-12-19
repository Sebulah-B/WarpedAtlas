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
using WarpedAtlas.Content.Players;

namespace WarpedAtlas.Content.Classes
{
    #region Expanded Spellblade Projectiles (Anchored Estoc Stab, Chained Flail, Halberd Wave)

    /// <summary>
    /// True Terraria 1.4.4 rapier-style held stab: thrusts sharply outward from the player's hand and retracts.
    /// </summary>
    public class RunicEstocThrustProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.Gladius;

        public override void SetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = 20;
            Projectile.tileCollide = false;
            Projectile.ownerHitCheck = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1; // Hits each enemy once per stab
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            if (player == null || !player.active || player.dead)
            {
                Projectile.Kill();
                return;
            }

            int totalDuration = Math.Max(8, player.itemAnimationMax);
            if (Projectile.ai[1] == 0f)
            {
                Projectile.timeLeft = totalDuration;
            }

            Projectile.ai[1]++;
            float progress = MathHelper.Clamp(Projectile.ai[1] / totalDuration, 0f, 1f);

            // Sharp out-and-back thrust curve (reaches +54px beyond hand at peak)
            float thrustReach = 18f + MathF.Sin(progress * MathHelper.Pi) * 54f;

            Vector2 aimDir = Projectile.velocity.SafeNormalize(new Vector2(player.direction, 0f));
            player.ChangeDir(aimDir.X >= 0f ? 1 : -1);
            player.heldProj = Projectile.whoAmI;
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, aimDir.ToRotation() - MathHelper.PiOver2);

            Vector2 handOrigin = player.RotatedRelativePoint(player.MountedCenter);
            Projectile.Center = handOrigin + aimDir * thrustReach;
            Projectile.rotation = aimDir.ToRotation() + MathHelper.PiOver4;

            Color tint = GetImbuementColor(Projectile.owner);
            if (Main.rand.NextBool(2))
            {
                Vector2 bladeTip = Projectile.Center + aimDir * 16f;
                Dust d = Dust.NewDustPerfect(bladeTip, DustID.WhiteTorch, aimDir * 2.5f, 80, tint, 1.2f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int visualId = (int)Projectile.ai[0];
            if (visualId <= 0) visualId = ItemID.Gladius;

            Main.instance.LoadItem(visualId);
            Texture2D tex = TextureAssets.Item[visualId].Value;
            Color tint = Color.Lerp(lightColor, GetImbuementColor(Projectile.owner), 0.35f);

            Main.EntitySpriteDraw(
                tex,
                Projectile.Center - Main.screenPosition,
                null,
                tint,
                Projectile.rotation,
                tex.Size() * 0.5f,
                1.18f,
                SpriteEffects.None,
                0
            );
            return false;
        }

        internal static Color GetImbuementColor(int ownerIdx)
        {
            if (ownerIdx < 0 || ownerIdx >= Main.maxPlayers || !Main.player[ownerIdx].active)
                return Color.Cyan;

            return Main.player[ownerIdx].GetModPlayer<SpellbladePassivePlayer>().ActiveImbuement switch
            {
                SpellbladeImbuement.SolarAegis => Color.Gold,
                SpellbladeImbuement.Frostbrand => Color.Cyan,
                SpellbladeImbuement.StormEdge => new Color(120, 185, 255),
                _ => new Color(180, 225, 255)
            };
        }
    }

    /// <summary>
    /// Chained Paladin Morningstar Flail:
    /// - Hold Left-Click: whirls the morningstar around you on a visible chain.
    /// - Release (or tap) Left-Click: flings the morningstar outward along the chain, then retracts back to your hand.
    /// </summary>
    public class AegisMorningstarFlailProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.BlueMoon;

        private const int StateSpin = 0;
        private const int StateFling = 1;
        private const int StateRetract = 2;

        private bool _initialized;
        private float _spinAngle;
        private int _stateTimer;
        private bool _frostNovaTriggered;

        public override void SetDefaults()
        {
            Projectile.width = 34;
            Projectile.height = 34;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Projectile.penetrate = -1;
            Projectile.timeLeft = 600;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            if (owner == null || !owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            Vector2 mountCenter = owner.RotatedRelativePoint(owner.MountedCenter);

            if (!_initialized)
            {
                _initialized = true;
                _spinAngle = Projectile.velocity.ToRotation();
                Projectile.ai[1] = StateSpin;
            }

            owner.heldProj = Projectile.whoAmI;
            int state = (int)Projectile.ai[1];

            if (state == StateSpin)
            {
                if (owner.channel && !owner.noItems && !owner.CCed)
                {
                    owner.itemAnimation = 2;
                    owner.itemTime = 2;

                    if (Main.myPlayer == Projectile.owner)
                    {
                        owner.ChangeDir(Main.MouseWorld.X >= owner.Center.X ? 1 : -1);
                    }

                    _spinAngle += 0.28f * owner.direction;
                    Vector2 orbitOffset = _spinAngle.ToRotationVector2() * 68f;
                    Projectile.Center = mountCenter + orbitOffset;
                    Projectile.velocity = Vector2.Zero;
                    Projectile.rotation = _spinAngle + MathHelper.PiOver4;
                    owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, _spinAngle - MathHelper.PiOver2);
                }
                else
                {
                    // Release (or quick tap) -> Fling outward along the chain toward cursor
                    Projectile.ai[1] = StateFling;
                    _stateTimer = 0;
                    Projectile.tileCollide = true;

                    Vector2 flingDir = Main.myPlayer == Projectile.owner
                        ? (Main.MouseWorld - mountCenter).SafeNormalize(new Vector2(owner.direction, 0f))
                        : _spinAngle.ToRotationVector2();

                    owner.ChangeDir(flingDir.X >= 0f ? 1 : -1);
                    Projectile.velocity = flingDir * 19f;
                    SoundEngine.PlaySound(SoundID.Item1, Projectile.Center);
                    Projectile.netUpdate = true;
                }
            }
            else if (state == StateFling)
            {
                _stateTimer++;
                owner.itemAnimation = 2;
                owner.itemTime = 2;

                Vector2 toHead = Projectile.Center - mountCenter;
                Projectile.rotation = toHead.ToRotation() + MathHelper.PiOver4;
                owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, toHead.ToRotation() - MathHelper.PiOver2);

                // Max chain reach (~13 ticks at 19f = ~247px) -> retract back along chain
                if (_stateTimer >= 13 || toHead.Length() >= 250f)
                {
                    Projectile.ai[1] = StateRetract;
                    Projectile.tileCollide = false;
                    _stateTimer = 0;
                }
            }
            else // StateRetract
            {
                _stateTimer++;
                Projectile.tileCollide = false;
                Vector2 toOwner = mountCenter - Projectile.Center;
                float dist = toOwner.Length();

                if (dist <= 32f || _stateTimer > 60)
                {
                    Projectile.Kill();
                    return;
                }

                Vector2 pullDir = toOwner / dist;
                Projectile.velocity = pullDir * 22f;
                Projectile.rotation = (-pullDir).ToRotation() + MathHelper.PiOver4;
                owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, (-pullDir).ToRotation() - MathHelper.PiOver2);
            }

            Color tint = RunicEstocThrustProj.GetImbuementColor(Projectile.owner);
            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.WhiteTorch, 0f, 0f, 80, tint, 1.3f);
                d.noGravity = true;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            SoundEngine.PlaySound(SoundID.Item10, Projectile.Center);
            Projectile.ai[1] = StateRetract;
            Projectile.tileCollide = false;
            _stateTimer = 0;
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Projectile.owner == Main.myPlayer)
            {
                Player owner = Main.player[Projectile.owner];
                var prog = owner.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.MaxEnergyShield > 0)
                {
                    float restore = Math.Max(4f, prog.MaxEnergyShield * 0.04f);
                    prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + restore);
                }

                // Tectonic Censer Unique: Frost Blast eruption on flail strike
                if ((int)Projectile.ai[0] == ItemID.BlueMoon && !_frostNovaTriggered && (int)Projectile.ai[1] != StateSpin)
                {
                    _frostNovaTriggered = true;
                    int p = Projectile.NewProjectile(Projectile.GetSource_OnHit(target), target.Center, Vector2.Zero, ProjectileID.FrostBlastFriendly, (int)(damageDone * 0.75f), 4f, Projectile.owner);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
                    }
                }
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Player owner = Main.player[Projectile.owner];
            if (owner != null && owner.active)
            {
                Vector2 chainStart = owner.RotatedRelativePoint(owner.MountedCenter);
                Vector2 chainEnd = Projectile.Center;
                Vector2 delta = chainEnd - chainStart;
                float length = delta.Length();

                if (length > 4f)
                {
                    Texture2D chainTex = TextureAssets.Chain.Value;
                    Vector2 unit = delta / length;
                    float rot = unit.ToRotation() - MathHelper.PiOver2;
                    Color chainColor = Color.Lerp(lightColor, RunicEstocThrustProj.GetImbuementColor(Projectile.owner), 0.45f);

                    for (float d = 0f; d < length; d += 12f)
                    {
                        Vector2 segPos = chainStart + unit * d - Main.screenPosition;
                        Main.EntitySpriteDraw(chainTex, segPos, null, chainColor, rot, chainTex.Size() * 0.5f, 1f, SpriteEffects.None, 0);
                    }
                }
            }

            int visualId = (int)Projectile.ai[0];
            if (visualId <= 0) visualId = ItemID.BlueMoon;

            Main.instance.LoadItem(visualId);
            Texture2D tex = TextureAssets.Item[visualId].Value;
            Color tint = Color.Lerp(lightColor, RunicEstocThrustProj.GetImbuementColor(Projectile.owner), 0.35f);
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, tint, Projectile.rotation, tex.Size() * 0.5f, 1.18f, SpriteEffects.None, 0);
            return false;
        }
    }

    /// <summary>
    /// Wide piercing crescent wave launched by Arcane Halberds.
    /// </summary>
    public class ArcaneHalberdWaveProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.TerraBlade2;

        public override void SetDefaults()
        {
            Projectile.width = 44;
            Projectile.height = 64;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Projectile.penetrate = 4;
            Projectile.timeLeft = 45;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Color tint = RunicEstocThrustProj.GetImbuementColor(Projectile.owner);
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.WhiteTorch, -Projectile.velocity.X * 0.2f, 0f, 80, tint, 1.4f);
            d.noGravity = true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Color outer = RunicEstocThrustProj.GetImbuementColor(Projectile.owner);
            float rot = Projectile.rotation;
            Vector2 fwd = rot.ToRotationVector2();
            Vector2 perp = new Vector2(-fwd.Y, fwd.X);

            for (int i = -4; i <= 4; i++)
            {
                Vector2 p = pos + perp * (i * 8f) - fwd * (Math.Abs(i) * 3.5f);
                Main.spriteBatch.Draw(pixel, p, new Rectangle(0, 0, 1, 1), outer * 0.85f, rot, new Vector2(0.5f, 0.5f), new Vector2(14f, 10f), SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(pixel, p + fwd * 3f, new Rectangle(0, 0, 1, 1), Color.White, rot, new Vector2(0.5f, 0.5f), new Vector2(5f, 6f), SpriteEffects.None, 0f);
            }
            return false;
        }
    }

    #endregion

    #region Family 2: Runic Estocs (Sharp Rapier Stab + Right-Click Phase Lunge)

    public abstract class RunicEstocBase : ModItem, ISpellbladeWeapon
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
            Item.width = 40; Item.height = 40;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.useStyle = ItemUseStyleID.Rapier;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 3.5f;
            Item.crit = 16;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<RunicEstocThrustProj>();
            Item.shootSpeed = 2.4f;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                if (!player.CheckMana(25, pay: true))
                    return false;

                var sp = player.GetModPlayer<SpellbladePassivePlayer>();
                if (sp.ActiveImbuement == SpellbladeImbuement.None)
                {
                    sp.ActivateImbuement(SignatureImbuement, manaCost: 0, durationTicks: 480);
                }

                Vector2 dir = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f));
                player.direction = dir.X >= 0f ? 1 : -1;
                player.velocity = dir * 15.5f;
                player.SetImmuneTimeForAllTypes(18);
                SoundEngine.PlaySound(SoundID.Item8, player.Center);

                if (Main.myPlayer == player.whoAmI)
                {
                    int lungeDmg = (int)(player.GetWeaponDamage(Item) * 1.45f);
                    Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Center, dir * 2.4f, ModContent.ProjectileType<RunicEstocThrustProj>(), lungeDmg, 4f, player.whoAmI, ai0: VisualItemId);
                }
                return false;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: VisualItemId);
            return false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "EstocTag", "[Spellblade Estoc] Left-Click: Sharp Rapier Stab | Right-Click (25 Mana): Phase Lunge") { OverrideColor = new Color(130, 220, 255) });
            tooltips.Add(new TooltipLine(Mod, "EstocNote", TraitNote) { OverrideColor = new Color(220, 215, 200) });
        }
    }

    public class CobaltRunicEstoc : RunicEstocBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.StormEdge;
        protected override int BaseDamage => 52;
        protected override int UseTicks => 13;
        protected override int VisualItemId => ItemID.Gladius;
        protected override int Rarity => ItemRarityID.Orange;
        protected override int GoldValue => 5;
        protected override string TraitNote => "Swift dueling rapier. Ideal for Mana-Forged Edge refund loops and Storm-Edge crits.";
    }

    public class AstralPiercerEstoc : RunicEstocBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.StormEdge;
        protected override int BaseDamage => 118;
        protected override int UseTicks => 11;
        protected override int VisualItemId => ItemID.PiercingStarlight;
        protected override int Rarity => ItemRarityID.Yellow;
        protected override int GoldValue => 18;
        protected override string TraitNote => "Endgame craftable starlight rapier with blistering Phase Lunge tempo.";
    }

    #endregion

    #region Family 3: Aegis Morningstars (Chained Flail Spin/Fling + Right-Click Consecration Slam)

    public abstract class AegisMorningstarBase : ModItem, ISpellbladeWeapon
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
            Item.width = 40; Item.height = 40;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 8f;
            Item.crit = 10;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<AegisMorningstarFlailProj>();
            Item.shootSpeed = 16f;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                if (!player.CheckMana(30, pay: true))
                    return false;

                var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                SoundEngine.PlaySound(SoundID.Item14, player.Center);
                CombatText.NewText(player.Hitbox, Color.Gold, "CONSECRATION SLAM!", dramatic: false);

                if (prog.MaxEnergyShield > 0)
                {
                    float gain = Math.Max(12f, prog.MaxEnergyShield * 0.12f);
                    prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + gain);
                }

                if (Main.myPlayer == player.whoAmI)
                {
                    int pulseDmg = (int)(player.GetWeaponDamage(Item) * 1.35f + (int)player.statDefense * 2f);
                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, player.Center) <= 210f)
                        {
                            other.SimpleStrikeNPC(pulseDmg, other.Center.X >= player.Center.X ? 1 : -1);
                        }
                    }
                    for (int i = 0; i < 24; i++)
                    {
                        Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * 6.5f;
                        Dust d = Dust.NewDustPerfect(player.Center, DustID.GoldFlame, vel, 80, default, 1.6f);
                        d.noGravity = true;
                    }
                }
                return false;
            }

            return player.ownedProjectileCounts[Item.shoot] < 1 && base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: VisualItemId);
            return false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "FlailTag", "[Spellblade Morningstar] Hold L-Click to Whirl on Chain, Release to Fling | R-Click (30 Mana): Consecration Slam") { OverrideColor = new Color(255, 215, 110) });
            tooltips.Add(new TooltipLine(Mod, "FlailNote", TraitNote) { OverrideColor = new Color(220, 215, 200) });
        }
    }

    public class GlacialAegisFlail : AegisMorningstarBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.Frostbrand;
        protected override int BaseDamage => 74;
        protected override int UseTicks => 22;
        protected override int VisualItemId => ItemID.BlueMoon;
        protected override int Rarity => ItemRarityID.LightRed;
        protected override int GoldValue => 8;
        protected override string TraitNote => "Paladin's chained morningstar. Restores 4% Max ES per impact.";
    }

    public class SolarAegisMorningstar : AegisMorningstarBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        protected override int BaseDamage => 154;
        protected override int UseTicks => 20;
        protected override int VisualItemId => ItemID.Sunfury;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 22;
        protected override string TraitNote => "Endgame consecrated flail. Consecration Slam scales with your Defense.";
    }

    #endregion

    #region Family 4: Arcane Halberds (Wide Cleave Waves + Right-Click Imbuement Detonation)

    public abstract class ArcaneHalberdBase : ModItem, ISpellbladeWeapon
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
            Item.width = 54; Item.height = 54;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 7.5f;
            Item.crit = 12;
            Item.scale = 1.45f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.shoot = ModContent.ProjectileType<ArcaneHalberdWaveProj>();
            Item.shootSpeed = 14f;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                var sp = player.GetModPlayer<SpellbladePassivePlayer>();
                if (sp.ActiveImbuement == SpellbladeImbuement.None)
                {
                    sp.ActivateImbuement(SignatureImbuement, manaCost: 20);
                    return false;
                }

                if (!player.CheckMana(25, pay: true))
                    return false;

                sp.ActiveImbuement = SpellbladeImbuement.None;
                sp.ImbuementTicks = 0;

                SoundEngine.PlaySound(SoundID.Item74, player.Center);
                CombatText.NewText(player.Hitbox, Color.Cyan, "IMBUEMENT DETONATION!", dramatic: true);

                if (Main.myPlayer == player.whoAmI)
                {
                    Vector2 aim = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f)) * 16f;
                    int detDmg = (int)(player.GetWeaponDamage(Item) * 1.60f + player.statManaMax2 * 0.45f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Center, aim.RotatedBy(i * 0.18f), ModContent.ProjectileType<ArcaneHalberdWaveProj>(), detDmg, 7f, player.whoAmI);
                    }
                }
                return false;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, position, velocity, type, (int)(damage * 0.85f), knockback, player.whoAmI);
            return false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "HalberdTag", "[Spellblade Halberd] Left-Click: Long-Reach Crescent Wave | Right-Click: Imbue or Detonate Imbuement") { OverrideColor = new Color(160, 210, 255) });
            tooltips.Add(new TooltipLine(Mod, "HalberdNote", TraitNote) { OverrideColor = new Color(220, 215, 200) });
        }
    }

    public class MythrilRunicHalberd : ArcaneHalberdBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.Frostbrand;
        protected override int BaseDamage => 96;
        protected override int UseTicks => 22;
        protected override int VisualItemId => ItemID.MythrilHalberd;
        protected override int Rarity => ItemRarityID.Pink;
        protected override int GoldValue => 12;
        protected override string TraitNote => "Sweeping runic polearm. Detonate an active Imbuement for a 3-wave Mana-scaled burst.";
    }

    public class SovereignArcaneGlaive : ArcaneHalberdBase
    {
        public override SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        protected override int BaseDamage => 168;
        protected override int UseTicks => 19;
        protected override int VisualItemId => ItemID.AdamantiteGlaive;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 26;
        protected override string TraitNote => "Endgame craftable battlemage glaive built for wide wave clear and Imbuement Detonations.";
    }

    #endregion

    public class SpellbladeArsenalTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "spellbladeweapons";
        public override string Usage => "/spellbladeweapons";
        public override string Description => "Grants all expanded Spellblade Estocs, Morningstars, and Arcane Halberds for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var src = caller.Player.GetSource_Misc("SpellbladeExpandedTest");
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<CobaltRunicEstoc>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<AstralPiercerEstoc>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<GlacialAegisFlail>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<SolarAegisMorningstar>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<MythrilRunicHalberd>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignArcaneGlaive>());
            caller.Reply("Granted expanded Spellblade weapon families (Estocs, Morningstars, Halberds)!", Color.Cyan);
        }
    }
}