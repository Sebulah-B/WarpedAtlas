using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;

namespace WarpedAtlas.Content.Items.Uniques
{
    // --- TIER 1: THE LEVIATHAN ---
    public class TheLeviathan : AtlasUniqueItem
    {
        public override int BossTier => 1;
        public override string Archetype => "Warrior";
        public override string Texture => "WarpedAtlas/Content/Assets/TheLeviathan";
        public override string EffectText => "+50 Max Life and +10% Damage Reduction while held.\nHits unleash a blood nova dealing your Max Life to nearby enemies.";
        public override string FlavorText => "Let the earth drink your vitality, and return it as wrath.";

        public override void SafeSetDefaults() {
            Item.width = 60; Item.height = 60;
            Item.damage = 85;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 45; Item.useAnimation = 45;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 10f;
            Item.value = Item.sellPrice(0, 5, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.scale = 1.5f;
            Item.crit = 20;
        }

        public override void HoldItem(Player player) {
            player.statLifeMax2 += 50;
            player.endurance += 0.10f;
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(2)) {
                Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.Blood, 0f, 0f, 100, default, 1.5f);
            }
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone) {
            SoundEngine.PlaySound(SoundID.Item14, target.Center);
            for (int i = 0; i < 40; i++) {
                Vector2 velocity = Main.rand.NextVector2Circular(8f, 8f);
                Dust.NewDust(target.position, target.width, target.height, DustID.Blood, velocity.X, velocity.Y, 0, default, 2.5f);
            }

            int radius = 150;
            int novaDamage = player.statLifeMax2;
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (n.active && !n.friendly && n.lifeMax > 5 && n.Distance(target.Center) < radius && n.whoAmI != target.whoAmI) {
                    n.SimpleStrikeNPC(novaDamage, n.Center.X < target.Center.X ? -1 : 1);
                }
            }
        }
    }

    // --- TIER 2: FAULTLINE ---
    public class Faultline : AtlasUniqueItem
    {
        public override int BossTier => 2;
        public override string Archetype => "Warrior";
        public override string Texture => "Terraria/Images/Item_" + ItemID.PaladinsHammer;
        public override string EffectText => "Critical strikes trigger seismic shockwaves dealing 400% of your Defense.";
        public override string FlavorText => "The mountain does not yield. It shatters.";

        public override void SafeSetDefaults() {
            Item.width = 40; Item.height = 40;
            Item.damage = 60;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 35; Item.useAnimation = 35;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 0f;
            Item.value = Item.sellPrice(0, 5, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.crit = 15;
            Item.scale = 1.5f;
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(2)) {
                Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.Stone, 0f, 0f, 100, default, 1.5f);
            }
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone) {
            if (hit.Crit) {
                SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, target.Center);
                for (int i = 0; i < 20; i++) {
                    Dust.NewDust(target.position, target.width, target.height, DustID.Stone, Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-6f, 6f), 0, default, 2f);
                }

                int shockwaveRadius = 120;
                int waveDamage = player.statDefense * 4;
                for (int i = 0; i < Main.maxNPCs; i++) {
                    NPC n = Main.npc[i];
                    if (n.active && !n.friendly && n.lifeMax > 5 && n.Distance(target.Center) < shockwaveRadius && n.whoAmI != target.whoAmI) {
                        n.SimpleStrikeNPC(waveDamage, n.Center.X < target.Center.X ? -1 : 1);
                    }
                }
            }
        }
    }

    // --- TIER 3: SUNSCORCHED KHOPESH ---
    public class SunscorchedKhopesh : AtlasUniqueItem
    {
        public override int BossTier => 3;
        public override string Archetype => "Warrior";
        public override string Texture => "WarpedAtlas/Content/Assets/OniGoroshi";
        public override string EffectText => "Halves your Defense, granting +1% Melee Damage per point of Defense lost.";
        public override string FlavorText => "Leave your armor in the dunes. Strike with the heat of the sun.";

        public override void SafeSetDefaults() {
            Item.width = 64;
            Item.height = 64;
            Item.damage = 75;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 18; Item.useAnimation = 18;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 4f;
            Item.value = Item.sellPrice(0, 8, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
            Item.useTurn = false;
        }

        public override void HoldItem(Player player) {
            if (player.statDefense > 0) {
                int lostDefense = player.statDefense / 2;
                player.statDefense -= lostDefense;
                player.GetDamage(DamageClass.Melee) += (lostDefense * 0.01f);
            }
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(2)) {
                Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.Sand, 0f, 0f, 50, default, 1.4f);
            }
        }
    }

    // --- TIER 4: PRISMATIC EDGE ---
    public class PrismaticEdge : AtlasUniqueItem
    {
        public override int BossTier => 4;
        public override string Archetype => "Warrior";
        public override string Texture => "WarpedAtlas/Content/Assets/PrismaticEclipse";
        public override string EffectText => "Converts bonus Melee Attack Speed into Life Regeneration.";
        public override string FlavorText => "Refracts the wielder's vitality into blinding light.";

        public override void SafeSetDefaults() {
            Item.width = 50; Item.height = 50;
            Item.damage = 110;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5f;
            Item.value = Item.sellPrice(0, 10, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
            Item.shoot = ProjectileID.FairyQueenMagicItemShot;
            Item.shootSpeed = 12f;
        }

        public override void HoldItem(Player player) {
            float speedBonus = player.GetAttackSpeed(DamageClass.Melee) - 1f;
            if (speedBonus > 0) {
                player.lifeRegen += (int)(speedBonus * 20);
            }
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(3)) {
                int dust = Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.RainbowMk2, 0f, 0f, 0, Main.DiscoColor, 1.5f);
                Main.dust[dust].noGravity = true;
            }
        }
    }

    // --- TIER 5: AVALANCHE ---
    public class Avalanche : AtlasUniqueItem
    {
        public override int BossTier => 5;
        public override string Archetype => "Warrior";
        public override string Texture => "Terraria/Images/Item_" + ItemID.IceBlade;
        public override string EffectText => "Grants +1% Melee Damage for every point of Defense.";
        public override string FlavorText => "An unstoppable force born of immovable stone.";

        public override void SafeSetDefaults() {
            Item.width = 54; Item.height = 54;
            Item.damage = 130;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 40; Item.useAnimation = 40;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 12f;
            Item.value = Item.sellPrice(0, 12, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.scale = 1.8f;
        }

        public override void HoldItem(Player player) {
            if (player.statDefense > 0) {
                player.GetDamage(DamageClass.Melee) += (player.statDefense * 0.01f);
            }
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(2)) {
                Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.Ice, 0f, 0f, 100, Color.LightCyan, 1.5f);
            }
        }
    }

    // --- TIER 6: CRUCIBLE'S WRATH ---
    public class CruciblesWrath : AtlasUniqueItem
    {
        public override int BossTier => 6;
        public override string Archetype => "Warrior";
        public override string Texture => "WarpedAtlas/Content/Assets/NgamahusFlame";
        public override string EffectText => "Ignites the wielder to grant +20% Damage Reduction and +40% Melee Damage.\nSlams with crushing weight, erupting on impact.";
        public override string FlavorText => "To hold it is to burn. To swing it is to incinerate.";

        private bool whooshTriggered;
        private bool slamTriggered;
        private bool hitstopTriggered;

        public override void SafeSetDefaults() {
            Item.width = 78;
            Item.height = 78;
            Item.damage = 230; // Scaled up from 110 to match the slower ~1.1s swing + recovery cycle
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 54;      // 0.9s active hoist + downward slam
            Item.useAnimation = 54;
            Item.reuseDelay = 14;   // ~0.23s heavy recovery pause before the next hoist
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 14f;
            Item.value = Item.sellPrice(0, 15, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
            Item.useTurn = false;   // Commits facing direction for the duration of each slam
            Item.scale = 1.15f;
        }

        public override void HoldItem(Player player) {
            player.AddBuff(BuffID.OnFire, 2);
            player.endurance += 0.20f;
            player.GetDamage(DamageClass.Melee) += 0.40f;
        }

        public override void UseStyle(Player player, Rectangle heldItemFrame) {
            if (player.itemAnimation == player.itemAnimationMax) {
                whooshTriggered = false;
                slamTriggered = false;
                hitstopTriggered = false;
            }

            float progress = player.itemAnimationMax > 0
                ? 1f - (player.itemAnimation / (float)player.itemAnimationMax)
                : 0f;

            const float windupEnd = 0.45f;
            const float slamEnd = 0.72f;

            const float startAngle = -1.90f;   // Held behind shoulder
            const float cockedAngle = -2.35f;  // Hoisted further back at peak wind-up
            const float groundAngle = 1.45f;   // Slammed down in front of the player

            float baseAngle;

            if (progress < windupEnd) {
                // Phase 1: Slow, heavy heave backward (ease-out)
                float t = progress / windupEnd;
                float eased = 1f - MathF.Pow(1f - t, 2f);
                baseAngle = MathHelper.Lerp(startAngle, cockedAngle, eased);
            }
            else if (progress < slamEnd) {
                // Fire the swing whoosh right as the downward cleave begins
                if (!whooshTriggered) {
                    whooshTriggered = true;
                    SoundEngine.PlaySound(SoundID.Item1, player.Center);
                }

                // Phase 2: Accelerating overhead smash (cubic ease-in)
                float t = (progress - windupEnd) / (slamEnd - windupEnd);
                float eased = t * t * t;
                baseAngle = MathHelper.Lerp(cockedAngle, groundAngle, eased);
            }
            else {
                // Fire ground-slam thud, lava burst, and camera punch once at the bottom of the arc
                if (!slamTriggered) {
                    slamTriggered = true;
                    OnSlamApex(player);
                }

                // Phase 3: Ground rest with a slight damped recoil bounce
                float t = (progress - slamEnd) / (1f - slamEnd);
                float bounce = MathF.Sin(t * MathHelper.Pi) * 0.14f * (1f - t);
                baseAngle = groundAngle - bounce;
            }

            player.itemRotation = baseAngle * player.direction * player.gravDir;
            player.itemLocation = player.MountedCenter + new Vector2(-6f * player.direction, -2f * player.gravDir);

            float armRotation = (baseAngle - 3f * MathHelper.PiOver4) * player.direction;
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRotation);
        }

        public override void UseItemHitbox(Player player, ref Rectangle hitbox, ref bool noHitbox) {
            float progress = player.itemAnimationMax > 0
                ? 1f - (player.itemAnimation / (float)player.itemAnimationMax)
                : 0f;

            // Keep the hitbox inactive while hoisting the club behind the player's back
            if (progress < 0.42f) {
                noHitbox = true;
            }
        }

        private void OnSlamApex(Player player) {
            Vector2 impactPos = player.MountedCenter + new Vector2(58f * player.direction, 24f * player.gravDir);

            SoundEngine.PlaySound(SoundID.Item14, impactPos);

            if (Main.myPlayer == player.whoAmI) {
                Main.instance.CameraModifiers.Add(
                    new PunchCameraModifier(impactPos, new Vector2(0f, 1f), 5f, 6f, 12, 800f, "CruciblesWrathSlam")
                );
            }

            for (int i = 0; i < 18; i++) {
                int dustType = i % 2 == 0 ? DustID.Lava : DustID.Stone;
                Vector2 vel = new Vector2(Main.rand.NextFloat(-4f, 4f) + player.direction * 2f, Main.rand.NextFloat(-6f, -1f));
                Dust.NewDust(impactPos - new Vector2(16f), 32, 16, dustType, vel.X, vel.Y, 0, default, 1.6f);
            }
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            float progress = player.itemAnimationMax > 0
                ? 1f - (player.itemAnimation / (float)player.itemAnimationMax)
                : 0f;

            // Trail dense lava embers during the downward slam phase
            if (progress >= 0.45f && progress <= 0.72f) {
                int d = Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.Lava, 0f, 0f, 100, default, 2f);
                Main.dust[d].noGravity = true;
            }
            else if (Main.rand.NextBool(4)) {
                Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.Lava, 0f, 0f, 100, default, 1.4f);
            }
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone) {
            // Hitstop: freeze the swing for 4 ticks on the first enemy struck per swing
            if (!hitstopTriggered) {
                hitstopTriggered = true;
                player.itemAnimation += 4;
                player.itemTime += 4;

                if (Main.myPlayer == player.whoAmI) {
                    Main.instance.CameraModifiers.Add(
                        new PunchCameraModifier(target.Center, new Vector2(player.direction, 0.4f), hit.Crit ? 9f : 6f, 8f, 14, 1000f, "CruciblesWrathHit")
                    );
                }
            }

            // Molten AoE eruption on hit
            SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode, target.Center);
            for (int i = 0; i < 24; i++) {
                Vector2 vel = Main.rand.NextVector2Circular(7f, 7f);
                Dust.NewDust(target.position, target.width, target.height, DustID.Lava, vel.X, vel.Y, 0, default, 2f);
            }

            int blastRadius = 130;
            int blastDamage = (int)(damageDone * 0.5f);
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (n.active && !n.friendly && n.lifeMax > 5 && n.whoAmI != target.whoAmI && n.Distance(target.Center) < blastRadius) {
                    n.SimpleStrikeNPC(blastDamage, n.Center.X < target.Center.X ? -1 : 1);
                }
            }
        }
    }

    // --- TIER 7: KINETIC CRUSHER ---
    public class KineticCrusher : AtlasUniqueItem
    {
        public override int BossTier => 7;
        public override string Archetype => "Warrior";
        public override string Texture => "WarpedAtlas/Content/Assets/KineticCrusher";
        public override string EffectText => "Converts horizontal momentum directly into bonus Defense.";
        public override string FlavorText => "Velocity is the ultimate armor.";

        public override void SafeSetDefaults() {
            Item.width = 40;
            Item.height = 40;
            Item.damage = 150;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 16;
            Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 9f;
            Item.shoot = ModContent.ProjectileType<KineticCrusherArc>();
            Item.shootSpeed = 1f;
            Item.shootsEveryUse = true;
            Item.noMelee = true;
            Item.value = Item.sellPrice(0, 20, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            int velocityDef = (int)(Math.Abs(player.velocity.X) * 4f);
            player.statDefense += velocityDef;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            float adjustedItemScale = player.GetAdjustedItemScale(Item);
            Projectile.NewProjectile(
                source,
                player.MountedCenter,
                new Vector2(player.direction, 0f),
                type,
                damage,
                knockback,
                player.whoAmI,
                player.direction * player.gravDir,
                player.itemAnimationMax,
                adjustedItemScale
            );
            NetMessage.SendData(MessageID.PlayerControls, number: player.whoAmI);
            return false;
        }
    }

    public class KineticCrusherArc : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Excalibur;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.AllowsContactDamageFromJellyfish[Type] = true;
            Main.projFrames[Type] = 4;
        }

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.ownerHitCheck = true;
            Projectile.ownerHitCheckDistance = 300f;
            Projectile.usesOwnerMeleeHitCD = true;
            Projectile.stopsDealingDamageAfterPenetrateHits = true;
            Projectile.aiStyle = -1;
            Projectile.noEnchantmentVisuals = true;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            Player player = Main.player[Projectile.owner];
            float maxTime = Math.Max(1f, Projectile.ai[1]);
            float percentageOfLife = Projectile.localAI[0] / maxTime;
            float direction = Projectile.ai[0];
            float velocityRotation = Projectile.velocity.ToRotation();
            float adjustedRotation = MathHelper.Pi * direction * percentageOfLife + velocityRotation + direction * MathHelper.Pi + player.fullRotation;

            Projectile.rotation = adjustedRotation;
            Projectile.Center = player.RotatedRelativePoint(player.MountedCenter) - Projectile.velocity;
            Projectile.scale = (1f + percentageOfLife * 0.6f) * Projectile.ai[2];

            Vector2 arcDir = Projectile.rotation.ToRotationVector2();
            Lighting.AddLight(Projectile.Center + arcDir * (65f * Projectile.scale), 0.55f, 0.12f, 0.85f);

            if (Main.rand.NextBool(2)) {
                float dustAngle = Projectile.rotation + Main.rand.NextFloat(-0.35f, 0.35f);
                Vector2 dustPos = Projectile.Center + dustAngle.ToRotationVector2() * Main.rand.NextFloat(55f, 95f) * Projectile.scale;
                int dustType = Main.rand.NextBool(3) ? DustID.PurpleTorch : DustID.Shadowflame;
                int d = Dust.NewDust(dustPos, 0, 0, dustType, arcDir.X * 1.5f, arcDir.Y * 1.5f, 100, default, Main.rand.NextFloat(1.1f, 1.6f));
                Main.dust[d].noGravity = true;
            }

            if (Projectile.localAI[0] >= maxTime) {
                Projectile.Kill();
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float coneLength = 94f * Projectile.scale;
            float collisionRotation = MathHelper.Pi * 2f / 25f * Projectile.ai[0];
            float maximumAngle = MathHelper.Pi / 4f;
            float coneRotation = Projectile.rotation + collisionRotation;

            if (targetHitbox.IntersectsConeSlowMoreAccurate(Projectile.Center, coneLength, coneRotation, maximumAngle)) {
                return true;
            }

            float backOfTheSwing = Utils.Remap(Projectile.localAI[0], Projectile.ai[1] * 0.3f, Projectile.ai[1] * 0.5f, 1f, 0f);
            if (backOfTheSwing > 0f) {
                float coneRotation2 = coneRotation - MathHelper.Pi / 4f * Projectile.ai[0] * backOfTheSwing;
                if (targetHitbox.IntersectsConeSlowMoreAccurate(Projectile.Center, coneLength, coneRotation2, maximumAngle)) {
                    return true;
                }
            }

            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            for (int i = 0; i < 10; i++) {
                Vector2 vel = Main.rand.NextVector2Circular(4f, 4f);
                int d = Dust.NewDust(target.position, target.width, target.height, DustID.Shadowflame, vel.X, vel.Y, 0, default, 1.4f);
                Main.dust[d].noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Vector2 position = Projectile.Center - Main.screenPosition;
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Rectangle sourceRectangle = texture.Frame(1, 4);
            Vector2 origin = sourceRectangle.Size() / 2f;
            float scale = Projectile.scale * 1.1f;
            SpriteEffects spriteEffects = Projectile.ai[0] >= 0f ? SpriteEffects.None : SpriteEffects.FlipVertically;

            float maxTime = Math.Max(1f, Projectile.ai[1]);
            float percentageOfLife = Projectile.localAI[0] / maxTime;
            float lerpTime = Utils.Remap(percentageOfLife, 0f, 0.6f, 0f, 1f) * Utils.Remap(percentageOfLife, 0.6f, 1f, 1f, 0f);
            float lightingColor = Lighting.GetColor(Projectile.Center.ToTileCoordinates()).ToVector3().Length() / MathF.Sqrt(3f);
            lightingColor = Utils.Remap(lightingColor, 0.2f, 1f, 0.4f, 1f);

            Color backDarkColor = new Color(55, 16, 110);
            Color middleMediumColor = new Color(155, 45, 225);
            Color frontLightColor = new Color(235, 130, 255);

            Color whiteTimesLerpTime = Color.White * lerpTime * 0.5f;
            whiteTimesLerpTime.A = (byte)(whiteTimesLerpTime.A * (1f - lightingColor));
            Color faintLightingColor = whiteTimesLerpTime * lightingColor * 0.5f;
            faintLightingColor.G = (byte)(faintLightingColor.G * lightingColor);
            faintLightingColor.B = (byte)(faintLightingColor.R * (0.25f + lightingColor * 0.75f));

            Main.EntitySpriteDraw(texture, position, sourceRectangle, backDarkColor * lightingColor * lerpTime, Projectile.rotation + Projectile.ai[0] * MathHelper.PiOver4 * -1f * (1f - percentageOfLife), origin, scale, spriteEffects, 0);
            Main.EntitySpriteDraw(texture, position, sourceRectangle, faintLightingColor * 0.15f, Projectile.rotation + Projectile.ai[0] * 0.01f, origin, scale, spriteEffects, 0);
            Main.EntitySpriteDraw(texture, position, sourceRectangle, middleMediumColor * lightingColor * lerpTime * 0.35f, Projectile.rotation, origin, scale, spriteEffects, 0);
            Main.EntitySpriteDraw(texture, position, sourceRectangle, frontLightColor * lightingColor * lerpTime * 0.55f, Projectile.rotation, origin, scale * 0.975f, spriteEffects, 0);

            Rectangle thinLineFrame = texture.Frame(1, 4, 0, 3);
            Main.EntitySpriteDraw(texture, position, thinLineFrame, frontLightColor * 0.7f * lerpTime, Projectile.rotation + Projectile.ai[0] * 0.01f, origin, scale, spriteEffects, 0);
            Main.EntitySpriteDraw(texture, position, thinLineFrame, Color.White * 0.5f * lerpTime, Projectile.rotation + Projectile.ai[0] * -0.05f, origin, scale * 0.8f, spriteEffects, 0);
            Main.EntitySpriteDraw(texture, position, thinLineFrame, Color.White * 0.4f * lerpTime, Projectile.rotation + Projectile.ai[0] * -0.1f, origin, scale * 0.6f, spriteEffects, 0);

            return false;
        }
    }

    // --- TIER 8: VESPERBLOOM ---
    public class Vesperbloom : AtlasUniqueItem
    {
        public const float LifeRegenMultiplier = 2.0f;

        public override int BossTier => 8;
        public override string Archetype => "Warrior";
        public override string Texture => "WarpedAtlas/Content/Assets/Vesperbloom";
        public override string EffectText => "Halves your Max Life, but doubles your Life Regeneration.\nSwings shed drifting spores that gain 50% of the Max Life lost as added damage.";
        public override string FlavorText => "It feeds on you, but keeps you alive to spread its spores.";

        private static readonly Color[] BladePalette =
        {
            new Color(55, 210, 160),
            new Color(235, 190, 75),
            new Color(145, 70, 210),
            new Color(210, 95, 200),
            new Color(230, 55, 115),
            new Color(140, 240, 255)
        };

        private static readonly float[] SporeArcCheckpoints = { 0.18f, 0.42f, 0.66f, 0.88f };
        private int nextSporeIndex;

        public static Color SampleBladeHue(float t) {
            t = Math.Clamp(t, 0f, 1f);
            float scaled = t * (BladePalette.Length - 1);
            int index = (int)MathF.Floor(scaled);
            int next = Math.Min(index + 1, BladePalette.Length - 1);
            return Color.Lerp(BladePalette[index], BladePalette[next], scaled - index);
        }

        public override void SafeSetDefaults() {
            Item.width = 50;
            Item.height = 50;
            Item.damage = 180;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 22;
            Item.useAnimation = 22;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 8f;
            Item.value = Item.sellPrice(0, 30, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }


        public override void UseStyle(Player player, Rectangle heldItemFrame) {
            if (player.itemAnimation == player.itemAnimationMax) {
                nextSporeIndex = 0;
            }

            float progress = player.itemAnimationMax > 0
                ? 1f - (player.itemAnimation / (float)player.itemAnimationMax)
                : 0f;

            while (nextSporeIndex < SporeArcCheckpoints.Length && progress >= SporeArcCheckpoints[nextSporeIndex]) {
                float checkpoint = SporeArcCheckpoints[nextSporeIndex];
                nextSporeIndex++;

                if (Main.myPlayer == player.whoAmI) {
                    SpawnArcSpore(player, checkpoint);
                }
            }
        }

        private void SpawnArcSpore(Player player, float checkpoint) {
            float localAngle = MathHelper.Lerp(-2.05f, 0.85f, checkpoint);
            Vector2 arcDir = new Vector2(MathF.Cos(localAngle) * player.direction, MathF.Sin(localAngle) * player.gravDir);
            Vector2 tangent = new Vector2(-MathF.Sin(localAngle) * player.direction, MathF.Cos(localAngle) * player.gravDir);

            float reach = Main.rand.NextFloat(38f, 66f) * Item.scale;
            Vector2 spawnPos = player.MountedCenter + arcDir * reach;
            Vector2 vel = arcDir * Main.rand.NextFloat(1.4f, 2.6f) + tangent * Main.rand.NextFloat(0.8f, 1.8f);

            float hueT = Math.Clamp(checkpoint + Main.rand.NextFloat(-0.12f, 0.12f), 0f, 1f);
            int baseSporeDamage = (int)(player.GetWeaponDamage(Item) * 0.35f);
            int bonusLifeDamage = player.GetModPlayer<VesperbloomPlayer>().SporeBonusDamage;
            int sporeDamage = Math.Max(1, baseSporeDamage + bonusLifeDamage);

            Projectile.NewProjectile(
                player.GetSource_ItemUse(Item),
                spawnPos,
                vel,
                ModContent.ProjectileType<VesperbloomSpore>(),
                sporeDamage,
                1.5f,
                player.whoAmI,
                ai0: hueT
            );
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            float progress = player.itemAnimationMax > 0
                ? 1f - (player.itemAnimation / (float)player.itemAnimationMax)
                : 0f;

            for (int i = 0; i < 2; i++) {
                float hueT = Math.Clamp(progress + Main.rand.NextFloat(-0.18f, 0.18f), 0f, 1f);
                Color hue = SampleBladeHue(hueT);

                Vector2 drift = Main.rand.NextVector2Circular(1.4f, 1.4f) + new Vector2(player.direction * 0.8f, -0.4f);
                int dust = Dust.NewDust(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.RainbowMk2, drift.X, drift.Y, 0, hue, Main.rand.NextFloat(0.95f, 1.45f));
                Main.dust[dust].noGravity = true;
            }
        }
    }

    public class VesperbloomPlayer : ModPlayer
    {
        public int SacrificedLife;

        public bool HoldingVesperbloom =>
            Player.HeldItem != null &&
            !Player.HeldItem.IsAir &&
            Player.HeldItem.type == ModContent.ItemType<Vesperbloom>();

        public int SporeBonusDamage => SacrificedLife / 2;

        public override void ResetEffects() {
            SacrificedLife = 0;
        }

        public override void UpdateLifeRegen() {
            if (HoldingVesperbloom && Player.lifeRegen > 0) {
                Player.lifeRegen = (int)MathF.Round(Player.lifeRegen * Vesperbloom.LifeRegenMultiplier);
            }
        }

        public override void NaturalLifeRegen(ref float regen) {
            if (HoldingVesperbloom && regen > 0f) {
                regen *= Vesperbloom.LifeRegenMultiplier;
            }
        }

        public override void PostUpdateMiscEffects() {
            if (!HoldingVesperbloom) {
                return;
            }

            int preHalveLife = Player.statLifeMax2;
            int newMaxLife = Math.Max(1, preHalveLife / 2);
            SacrificedLife = preHalveLife - newMaxLife;
            Player.statLifeMax2 = newMaxLife;

            if (Player.statLife > Player.statLifeMax2) {
                Player.statLife = Player.statLifeMax2;
            }
        }
    }

    public class VesperbloomSpore : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.FairyQueenMagicItemShot;

        public override void SetDefaults() {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 85;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI() {
            Projectile.ai[1]++;
            Color hue = Vesperbloom.SampleBladeHue(Projectile.ai[0]);

            Projectile.velocity *= 0.94f;
            float wave = MathF.Sin(Projectile.ai[1] * 0.14f + Projectile.whoAmI) * 0.08f;
            Projectile.velocity.Y += wave - 0.015f;

            NPC target = FindCloseTarget(110f);
            if (target != null) {
                Vector2 toTarget = (target.Center - Projectile.Center).SafeNormalize(Vector2.Zero);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, toTarget * 4.5f, 0.08f);
            }

            float fade = Projectile.timeLeft < 20 ? Projectile.timeLeft / 20f : 1f;
            Lighting.AddLight(Projectile.Center, hue.ToVector3() * 0.35f * fade);

            if (Main.rand.NextBool(6)) {
                int d = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.RainbowMk2, 0f, -0.3f, 0, hue, 0.75f);
                Main.dust[d].noGravity = true;
                Main.dust[d].velocity *= 0.3f;
            }
        }

        private NPC FindCloseTarget(float maxRange) {
            NPC closest = null;
            float bestDistSq = maxRange * maxRange;

            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC npc = Main.npc[i];
                if (npc.CanBeChasedBy(this)) {
                    float distSq = Vector2.DistanceSquared(Projectile.Center, npc.Center);
                    if (distSq < bestDistSq) {
                        bestDistSq = distSq;
                        closest = npc;
                    }
                }
            }

            return closest;
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Color hue = Vesperbloom.SampleBladeHue(Projectile.ai[0]);
            float fade = Projectile.timeLeft < 20 ? Projectile.timeLeft / 20f : 1f;
            float pulse = 0.85f + 0.15f * MathF.Sin((Main.GameUpdateCount + Projectile.whoAmI * 7) * 0.2f);

            Vector2 pos = Projectile.Center - Main.screenPosition;
            Rectangle unit = new Rectangle(0, 0, 1, 1);
            Vector2 origin = new Vector2(0.5f, 0.5f);

            Main.EntitySpriteDraw(pixel, pos, unit, hue * 0.30f * fade, 0f, origin, 8f * pulse, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(pixel, pos, unit, hue * 0.90f * fade, 0f, origin, 4f * pulse, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(pixel, pos, unit, Color.Lerp(hue, Color.White, 0.65f) * fade, 0f, origin, 2f, SpriteEffects.None, 0);

            return false;
        }

        public override void OnKill(int timeLeft) {
            Color hue = Vesperbloom.SampleBladeHue(Projectile.ai[0]);
            for (int i = 0; i < 6; i++) {
                Vector2 vel = Main.rand.NextVector2Circular(2.5f, 2.5f);
                int d = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.RainbowMk2, vel.X, vel.Y, 0, hue, 1.1f);
                Main.dust[d].noGravity = true;
            }
        }
    }
}