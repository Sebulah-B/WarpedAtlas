using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Classes
{
    public interface IMightyWeapon { }

    public static class MightyWeaponHelper
    {
        public static void ApplyDefaults(Item item)
        {
            item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            item.useStyle = ItemUseStyleID.Swing;
            item.noMelee = true;
            item.noUseGraphic = true;
            item.autoReuse = true;
            item.UseSound = SoundID.Item1;
            item.shoot = ModContent.ProjectileType<MightyWeaponSwingProjectile>();
            item.shootSpeed = 1f;
            item.accessory = true; // Required for ModAccessorySlot to accept the item
        }

        public static bool CanEquipOffhand(int slot, bool modded)
        {
            return modded && slot == ModContent.GetInstance<MightyOffhandSlot>().Type;
        }

        public static bool ShootDualWield(Item mainItem, Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
        {
            var bp = player.GetModPlayer<BarbarianPassivePlayer>();
            bool dualWielding = bp.KS_KingOfTheHill
                && bp.OffhandMightyItem != null
                && !bp.OffhandMightyItem.IsAir
                && bp.OffhandMightyItem.ModItem is IMightyWeapon;

            int handIndex = 0;
            Item activeWeapon = mainItem;
            int activeDamage = damage;
            float activeKnockback = knockback;

            if (dualWielding)
            {
                if (bp.NextSwingIsOffhand)
                {
                    handIndex = 1;
                    activeWeapon = bp.OffhandMightyItem;
                    activeDamage = player.GetWeaponDamage(activeWeapon);
                    activeKnockback = player.GetWeaponKnockback(activeWeapon, activeWeapon.knockBack);
                }

                bp.NextSwingIsOffhand = !bp.NextSwingIsOffhand;
            }
            else
            {
                bp.NextSwingIsOffhand = false;
            }

            float scale = player.GetAdjustedItemScale(activeWeapon);
            Vector2 aimDir = (Main.MouseWorld - player.MountedCenter).SafeNormalize(new Vector2(player.direction, 0f));

            Projectile.NewProjectile(
                source,
                player.MountedCenter,
                aimDir,
                type,
                activeDamage,
                activeKnockback,
                player.whoAmI,
                ai0: handIndex,
                ai1: activeWeapon.type,
                ai2: scale
            );

            return false;
        }
    }

    public abstract class AtlasMightyWeapon : ModItem, IMightyWeapon
    {
        public override void SetDefaults()
        {
            MightyWeaponHelper.ApplyDefaults(Item);
        }

        public override bool CanEquipAccessory(Player player, int slot, bool modded)
        {
            return MightyWeaponHelper.CanEquipOffhand(slot, modded);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            return MightyWeaponHelper.ShootDualWield(Item, player, source, type, damage, knockback);
        }
    }

    public class MightyWeaponSwingProjectile : ModProjectile
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.BreakerBlade;

        private bool _initialized;
        private int _totalDuration = 36;
        private int _elapsed;
        private float _currentAngle;

        private bool IsOffhand => (int)Projectile.ai[0] == 1;
        private int WeaponItemType => Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : ItemID.BreakerBlade;
        private float WeaponScale => Projectile.ai[2] > 0f ? Projectile.ai[2] : 1f;

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.ownerHitCheck = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.extraUpdates = 1; // 120Hz updates for smoother fast swings
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            if (player == null || !player.active || player.dead)
            {
                Projectile.Kill();
                return;
            }

            if (!_initialized)
            {
                _initialized = true;
                _totalDuration = Math.Max(10, player.itemAnimationMax * (Projectile.extraUpdates + 1));
                Projectile.timeLeft = _totalDuration;
                _elapsed = 0;
                player.ChangeDir(Projectile.velocity.X >= 0f ? 1 : -1);
            }

            if (!IsOffhand)
                player.heldProj = Projectile.whoAmI;

            float progress = MathHelper.Clamp(_elapsed / (float)Math.Max(1, _totalDuration - 1), 0f, 1f);
            float eased = MathHelper.SmoothStep(0f, 1f, progress);
            _elapsed++;

            // Main-hand: downward cleave (-2.35 -> +1.55 rad); Off-hand: upward slash (+1.55 -> -2.35 rad)
            float localArc = IsOffhand
                ? MathHelper.Lerp(1.55f, -2.35f, eased)
                : MathHelper.Lerp(-2.35f, 1.55f, eased);

            float dir = player.direction;
            float grav = player.gravDir;
            _currentAngle = dir == 1 ? localArc * grav : MathHelper.Pi - (localArc * grav);

            float armRotation = _currentAngle - MathHelper.PiOver2;
            Vector2 handPos;
            if (IsOffhand)
            {
                player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, armRotation);
                handPos = player.GetBackHandPosition(Player.CompositeArmStretchAmount.Full, armRotation);
            }
            else
            {
                player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
                handPos = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armRotation);
            }

            Projectile.Center = handPos;
            Projectile.rotation = _currentAngle;
        }

        private float GetBladeLength()
        {
            int itemType = WeaponItemType;
            Main.instance.LoadItem(itemType);
            Texture2D tex = TextureAssets.Item[itemType].Value;
            return new Vector2(tex.Width, tex.Height).Length() * WeaponScale;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 start = Projectile.Center;
            Vector2 end = start + _currentAngle.ToRotationVector2() * GetBladeLength();
            float collisionPoint = 0f;

            return Collision.CheckAABBvLineCollision(
                targetHitbox.TopLeft(),
                targetHitbox.Size(),
                start,
                end,
                28f * WeaponScale,
                ref collisionPoint
            );
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Player player = Main.player[Projectile.owner];
            int itemType = WeaponItemType;
            Main.instance.LoadItem(itemType);
            Texture2D tex = TextureAssets.Item[itemType].Value;

            bool facingLeft = player.direction == -1;
            SpriteEffects fx = facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            Vector2 origin = facingLeft ? new Vector2(tex.Width, tex.Height) : new Vector2(0f, tex.Height);
            float drawRot = facingLeft
                ? _currentAngle - (3f * MathHelper.PiOver4)
                : _currentAngle + MathHelper.PiOver4;

            Main.EntitySpriteDraw(
                tex,
                Projectile.Center - Main.screenPosition,
                null,
                lightColor,
                drawRot,
                origin,
                WeaponScale,
                fx,
                0
            );

            return false;
        }
    }

    /// <summary>
    /// First prototype 1H Mighty Weapon for testing dual-wield feel.
    /// </summary>
    public class HillKingCleaver : AtlasMightyWeapon
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.BreakerBlade;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 44;
            Item.height = 44;
            Item.damage = 42;
            Item.useTime = 18;
            Item.useAnimation = 18;
            Item.knockBack = 5f;
            Item.crit = 10;
            Item.scale = 0.85f;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 4);
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "MightyTag", "[Mighty Weapon] One-handed Barbarian weapon. Can be dual-wielded with King of the Hill.")
            {
                OverrideColor = new Color(255, 190, 110)
            });
        }
    }
}