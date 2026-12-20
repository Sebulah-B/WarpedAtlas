using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Items.Uniques;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Classes
{
    #region Campaign Base Spears (Non-Unique, Affix-Rollable)

    public class CampaignSpearProj : ModProjectile, IAmazonSpearProj
    {
        public bool SupportsRicochet => true;
        public bool SupportsExtraPierce => true;
        public override string Texture => "Terraria/Images/Item_" + ItemID.Javelin;

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Projectile.penetrate = 2;
            Projectile.timeLeft = 180;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            Projectile.localAI[0]++;
            float dropDelay = Projectile.ai[0] >= 2f ? 26f : 18f;
            if (Projectile.localAI[0] > dropDelay)
            {
                Projectile.velocity.Y = Math.Min(16f, Projectile.velocity.Y + 0.25f);
            }

            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;

            if (Projectile.ai[0] >= 2f && Main.rand.NextBool(3))
            {
                int dustId = Projectile.ai[0] >= 3f ? DustID.GoldFlame : DustID.Torch;
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, dustId, 0f, 0f, 100, default, 1.0f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Projectile.ai[0] == 1f) target.AddBuff(BuffID.Bleeding, 240);
            if (Projectile.ai[0] >= 2f) target.AddBuff(BuffID.OnFire3, 180);
            if (Projectile.ai[0] >= 3f) target.AddBuff(BuffID.Ichor, 180);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int itemVisualId = (int)Projectile.ai[1];
            if (itemVisualId <= 0) itemVisualId = ItemID.Javelin;

            Main.instance.LoadItem(itemVisualId);
            Texture2D tex = TextureAssets.Item[itemVisualId].Value;
            Main.EntitySpriteDraw(
                tex,
                Projectile.Center - Main.screenPosition,
                null,
                lightColor,
                Projectile.rotation,
                tex.Size() * 0.5f,
                1f,
                SpriteEffects.None,
                0
            );
            return false;
        }
    }

    public abstract class CampaignSpearBase : ModItem
    {
        protected abstract int BaseDamage { get; }
        protected abstract int UseTicks { get; }
        protected abstract float Speed { get; }
        protected abstract int SpearTier { get; }
        protected abstract int VisualItemId { get; }
        protected abstract int Rarity { get; }
        protected abstract int GoldValue { get; }
        protected abstract string TraitNote { get; }

        public override string Texture => "Terraria/Images/Item_" + VisualItemId;

        public override void SetDefaults()
        {
            Item.width = 40; Item.height = 40;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<AmazonSpearDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 4.5f;
            Item.crit = 8 + SpearTier * 2;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<CampaignSpearProj>();
            Item.shootSpeed = Speed;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Vector2 boostedVel = velocity * (1f + SpearTier * 0.04f);
            Projectile.NewProjectile(source, position, boostedVel, type, damage, knockback, player.whoAmI, ai0: SpearTier, ai1: VisualItemId);
            return false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "SpearNote", TraitNote) { OverrideColor = new Color(255, 220, 145) });
        }
    }

    // Acts 1-2 Base Spear
    public class IronJavelinSpear : CampaignSpearBase
    {
        protected override int BaseDamage => 34;
        protected override int UseTicks => 18;
        protected override float Speed => 16f;
        protected override int SpearTier => 0;
        protected override int VisualItemId => ItemID.Javelin;
        protected override int Rarity => ItemRarityID.Blue;
        protected override int GoldValue => 2;
        protected override string TraitNote => "Balanced campaign thrown spear. Supports full Warped Atlas orb crafting.";
    }

    // Acts 3-4 Base Spear
    public class QuetzalHarpoonSpear : CampaignSpearBase
    {
        protected override int BaseDamage => 62;
        protected override int UseTicks => 16;
        protected override float Speed => 18f;
        protected override int SpearTier => 1;
        protected override int VisualItemId => ItemID.Trident;
        protected override int Rarity => ItemRarityID.LightRed;
        protected override int GoldValue => 7;
        protected override string TraitNote => "Barbed thrown harpoon that inflicts Bleeding on hit.";
    }

    // Acts 5-6 Base Spear
    public class ObsidianLanceSpear : CampaignSpearBase
    {
        protected override int BaseDamage => 98;
        protected override int UseTicks => 15;
        protected override float Speed => 20f;
        protected override int SpearTier => 2;
        protected override int VisualItemId => ItemID.DarkLance;
        protected override int Rarity => ItemRarityID.Lime;
        protected override int GoldValue => 14;
        protected override string TraitNote => "Flatter high-velocity trajectory. Ignites targets with Hellfire.";
    }

    // Acts 7-8 Base Spear
    public class SolarPartisanSpear : CampaignSpearBase
    {
        protected override int BaseDamage => 138;
        protected override int UseTicks => 14;
        protected override float Speed => 22f;
        protected override int SpearTier => 3;
        protected override int VisualItemId => ItemID.CobaltNaginata;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 24;
        protected override string TraitNote => "Endgame craftable partisan. Inflicts Hellfire and Ichor armor shred.";
    }

    #endregion

    #region Amazon Campaign Armor (Acts 1-8, Affix-Rollable)

    // Tier 1-2: Huntress Leather
    public class HuntressHeadband : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FossilHelm;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.FossilHelm); Item.defense = 6; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 2); }
        public override void UpdateEquip(Player p) { p.GetDamage<AmazonSpearDamageClass>() += 0.07f; p.GetCritChance<AmazonSpearDamageClass>() += 5f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+7% Spear Damage & +5% Spear Crit Chance")); }
    }

    public class HuntressBrigandine : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FossilShirt;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.FossilShirt); Item.defense = 9; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 3); }
        public override void UpdateEquip(Player p) { p.GetAttackSpeed<AmazonSpearDamageClass>() += 0.08f; p.GetArmorPenetration(DamageClass.Generic) += 5f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+8% Spear Attack Speed & +5 Armor Penetration")); }
    }

    public class HuntressGreaves : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FossilPants;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.FossilPants); Item.defense = 7; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 2); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.10f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.05f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+10% Movement Speed & +5% Flat Evasion")); }
    }

    // Tier 3-5: Skirmisher Bronze
    public class SkirmisherHelm : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.GladiatorHelmet;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.GladiatorHelmet); Item.defense = 11; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 6); }
        public override void UpdateEquip(Player p) { p.GetCritChance<AmazonSpearDamageClass>() += 9f; p.GetArmorPenetration(DamageClass.Generic) += 8f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+9% Spear Crit Chance & +8 Armor Penetration")); }
    }

    public class SkirmisherCuirass : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.GladiatorBreastplate;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.GladiatorBreastplate); Item.defense = 16; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 8); }
        public override void UpdateEquip(Player p) { p.GetDamage<AmazonSpearDamageClass>() += 0.11f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.06f; p.statLifeMax2 += 30; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+11% Spear Damage, +6% Flat Evasion & +30 Max Life")); }
    }

    public class SkirmisherTreads : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.GladiatorLeggings;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.GladiatorLeggings); Item.defense = 12; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 6); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.14f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.07f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+14% Movement Speed & +7% Flat Evasion")); }
    }

    // Tier 6-8: Valkyrie Mail
    public class ValkyrieCirclet : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophyteHelmet;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.ChlorophyteHelmet); Item.defense = 16; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 14); }
        public override void UpdateEquip(Player p) { p.GetDamage<AmazonSpearDamageClass>() += 0.13f; p.GetArmorPenetration(DamageClass.Generic) += 14f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+13% Spear Damage & +14 Armor Penetration")); }
    }

    public class ValkyriePlate : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophytePlateMail;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.ChlorophytePlateMail); Item.defense = 22; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 18); }
        public override void UpdateEquip(Player p) { p.GetAttackSpeed<AmazonSpearDamageClass>() += 0.12f; p.endurance += 0.06f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f; p.statLifeMax2 += 50; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+12% Spear Speed, +8% Flat Evasion, +6% Endurance & +50 Max Life")); }
    }

    public class ValkyrieGreaves : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophyteGreaves;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.ChlorophyteGreaves); Item.defense = 17; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 14); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.16f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.09f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+16% Movement Speed & +9% Flat Evasion")); }
    }

    #endregion

    #region Amazon Campaign Accessories (Affix-Rollable)

    public class AtlatlWristguard : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TitanGlove;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 3);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var amz = player.GetModPlayer<AmazonPassivePlayer>();
            amz.BonusSpearVelocity += 0.15f;
            amz.BonusSpearPierce += 1;
            player.GetAttackSpeed<AmazonSpearDamageClass>() += 0.10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+15% Spear Velocity & +10% Spear Attack Speed"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+1 Spear Pierce"));
        }
    }

    public class LancerEmblem : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.RangerEmblem;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.color = new Color(255, 215, 110);
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 6);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetDamage<AmazonSpearDamageClass>() += 0.12f;
            player.GetArmorPenetration(DamageClass.Generic) += 10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+12% Spear Damage & +10 Armor Penetration"));
        }
    }

    public class ValkyriePlume : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.CreativeWings;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 10);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.EvasionChance += 0.10f;
            player.endurance += 0.05f;
            player.moveSpeed += 0.12f;
            player.jumpSpeedBoost += 1.4f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+10% Flat Evasion & +5% Endurance"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+12% Movement Speed & increased Jump Height"));
        }
    }

    public class StormcallerBracer : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.PowerGlove;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.sellPrice(gold: 14);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var amz = player.GetModPlayer<AmazonPassivePlayer>();
            amz.BonusLightningArcDamage += 0.25f;
            amz.BonusImpaleDamage += 0.25f;
            player.GetCritChance<AmazonSpearDamageClass>() += 10f;
            player.GetArmorPenetration(DamageClass.Generic) += 10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+10% Spear Crit Chance & +10 Armor Penetration"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+25% Storm Arc & Impale Rupture Damage"));
        }
    }

    #endregion

    #region Amazon Build-Defining Unique Accessories

    public class QuiverOfTheAtlatl : AtlasUniqueItem
    {
        public override int BossTier => 5;
        public override string Archetype => "Amazon Accessory";
        public override string Texture => "Terraria/Images/Item_" + ItemID.MagicQuiver;
        public override string EffectText =>
            "+2 Spear Pierce, +30% Spear Velocity & +20% Spear Attack Speed.\n" +
            "Tradeoff: -25% Spear Damage (built for Sunder, Storm Fork, Momentum Skewer & Impale Rupture).";
        public override string FlavorText => "Why throw one heavy lance when the sky can darken with three?";

        public override void SafeSetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 20);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var amz = player.GetModPlayer<AmazonPassivePlayer>();
            var spear = ModContent.GetInstance<AmazonSpearDamageClass>();
            amz.BonusSpearPierce += 2;
            amz.BonusSpearVelocity += 0.30f;
            player.GetAttackSpeed(spear) += 0.20f;
            player.GetDamage(spear) -= 0.25f;
        }
    }

    public class ValkyriesGaleMantle : AtlasUniqueItem
    {
        public override int BossTier => 7;
        public override string Archetype => "Amazon Accessory";
        public override string Texture => "Terraria/Images/Item_" + ItemID.MasterNinjaGear;
        public override string EffectText =>
            "While Airborne: +18% Flat Evasion & +20% Spear Damage.\n" +
            "Evading an attack triggers an upward gale hop and restores 6% Max Life (1.5s CD).\n" +
            "Tradeoff: Halves your Defense while grounded.";
        public override string FlavorText => "Touch the earth and you are mortal. Ride the wind and you are untouchable.";

        public override void SafeSetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 30);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<AmazonPassivePlayer>().HasValkyriesGaleMantle = true;
        }
    }

    #endregion
}
