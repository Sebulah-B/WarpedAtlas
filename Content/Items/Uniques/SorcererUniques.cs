using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Players;

namespace WarpedAtlas.Content.Items.Uniques
{
    public enum SorcererSpec
    {
        SpellTome,
        ArcaneStaff,
        EldritchCultist,
        CelestialConduit
    }

    public interface ISorcererSpecItem
    {
        SorcererSpec Specialization { get; }
    }

    // --- TIER 1: ASTRAL BATTERY (Celestial Conduit) ---
    public class AstralBattery : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.CelestialConduit;
        public override int BossTier => 1;
        public override string Archetype => "Sorcerer (Celestial Conduit)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.MagicMissile;
        public override string EffectText =>
            "Fires homing Astral Missiles paired with a trailing Starbolt.\n" +
            "+1 Max Energy Shield per 10 Max Mana. Energy Shield recharge cannot be interrupted.";
        public override string FlavorText => "Limitless power, caged in mortal binding. The shield never falters.";

        public override void SafeSetDefaults() {
            Item.width = 32; Item.height = 32;
            Item.damage = 68;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 10;
            Item.useTime = 18; Item.useAnimation = 18;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.knockBack = 4f;
            Item.crit = 8;
            Item.shoot = ProjectileID.MagicMissile;
            Item.shootSpeed = 12f;
            Item.UseSound = SoundID.Item9;
            Item.value = Item.sellPrice(0, 5, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.MaxEnergyShield += player.statManaMax2 / 10;
            prog.EnergyShieldRechargeDelay = 0;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI);
            int star = Projectile.NewProjectile(source, position, velocity.RotatedByRandom(0.14f) * 1.15f, ProjectileID.HallowStar, (int)(damage * 0.55f), knockback * 0.5f, player.whoAmI);
            if (star >= 0 && star < Main.maxProjectiles) Main.projectile[star].DamageType = DamageClass.Magic;
            return false;
        }
    }

    // --- TIER 2: GEOMANCER'S OMEN (Arcane Staff) ---
    public class GeomancersOmen : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.ArcaneStaff;
        public override int BossTier => 2;
        public override string Archetype => "Sorcerer (Arcane Staff)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.StaffofEarth;
        public override string EffectText =>
            "Hurls heavy bouncing tectonic boulders that crush armor.\n" +
            "While Energy Shield is active, gain +25% Damage Reduction and +15 Armor Pen, but -25% Move Speed.";
        public override string FlavorText => "Root yourself in the arcane bedrock.";

        public override void SafeSetDefaults() {
            Item.width = 48; Item.height = 48;
            Item.damage = 82;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 14;
            Item.useTime = 24; Item.useAnimation = 24;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.staff[Item.type] = true;
            Item.noMelee = true;
            Item.knockBack = 8f;
            Item.crit = 10;
            Item.shoot = ProjectileID.BoulderStaffOfEarth;
            Item.shootSpeed = 13f;
            Item.UseSound = SoundID.Item69;
            Item.value = Item.sellPrice(0, 6, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.CurrentEnergyShield > 0) {
                player.endurance += 0.25f;
                player.GetArmorPenetration(DamageClass.Generic) += 15f;
                player.moveSpeed -= 0.25f;
            }
        }
    }

    // --- TIER 3: MIRAGE WEAVER (Eldritch / Cultist) ---
    public class MirageWeaver : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.EldritchCultist;
        public override int BossTier => 3;
        public override string Archetype => "Sorcerer (Eldritch Cultist)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpiritFlame;
        public override string EffectText =>
            "Conjures twin hovering desert spirit flames that lock onto nearby prey.\n" +
            "Grants +1% Flat Evasion Chance for every 15 Max Mana.";
        public override string FlavorText => "They cannot kill what isn't truly there.";

        public override void SafeSetDefaults() {
            Item.width = 36; Item.height = 36;
            Item.damage = 76;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 12;
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.knockBack = 4f;
            Item.crit = 10;
            Item.shoot = ProjectileID.SpiritFlame;
            Item.shootSpeed = 10f;
            Item.UseSound = SoundID.Item117;
            Item.value = Item.sellPrice(0, 8, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (player.statManaMax2 > 0) {
                prog.EvasionChance += (player.statManaMax2 / 15) * 0.01f;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            for (int i = -1; i <= 1; i += 2) {
                Vector2 offset = new Vector2(i * 34f, Main.rand.NextFloat(-36f, -12f));
                Projectile.NewProjectile(source, player.Center + offset, velocity * 0.35f, type, damage, knockback, player.whoAmI);
            }
            return false;
        }
    }

    // --- TIER 4: SERAPH'S GAZE (Celestial Conduit) ---
    public class SeraphsGaze : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.CelestialConduit;
        public override int BossTier => 4;
        public override string Archetype => "Sorcerer (Celestial Conduit)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.RainbowRod;
        public override string EffectText =>
            "Unleashes 3 curving Prismatic Bolts that hunt targets.\n" +
            "Grants up to +40% Magic Critical Strike Chance based on missing Energy Shield.";
        public override string FlavorText => "Judgment requires no incantation. Only sight.";

        public override void SafeSetDefaults() {
            Item.width = 40; Item.height = 40;
            Item.damage = 98;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 16;
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.staff[Item.type] = true;
            Item.noMelee = true;
            Item.crit = 12;
            Item.shoot = ProjectileID.FairyQueenMagicItemShot;
            Item.shootSpeed = 14f;
            Item.UseSound = SoundID.Item163;
            Item.value = Item.sellPrice(0, 10, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.MaxEnergyShield > 0) {
                float missingEsPercent = Math.Clamp(1f - (prog.CurrentEnergyShield / prog.MaxEnergyShield), 0f, 1f);
                player.GetCritChance(DamageClass.Magic) += (missingEsPercent * 40f);
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            for (int i = -1; i <= 1; i++) {
                Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.22f), type, (int)(damage * 0.78f), knockback, player.whoAmI, ai1: Main.rand.NextFloat());
            }
            return false;
        }
    }

    // --- TIER 5: ABSOLUTE ZERO (Arcane Staff) ---
    public class AbsoluteZero : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.ArcaneStaff;
        public override int BossTier => 5;
        public override string Archetype => "Sorcerer (Arcane Staff)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.BlizzardStaff;
        public override string EffectText =>
            "Rains 3 piercing glacial spears from above your cursor.\n" +
            "+50% Magic Damage while Energy Shield is active, but Energy Shield cannot recharge.";
        public override string FlavorText => "Power preserved perfectly in ice, at the cost of blood.";

        public override void SafeSetDefaults() {
            Item.width = 46; Item.height = 46;
            Item.damage = 108;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 12;
            Item.useTime = 14; Item.useAnimation = 14;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.staff[Item.type] = true;
            Item.noMelee = true;
            Item.crit = 14;
            Item.shoot = ProjectileID.Blizzard;
            Item.shootSpeed = 16f;
            Item.UseSound = SoundID.Item28;
            Item.value = Item.sellPrice(0, 12, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.CurrentEnergyShield > 0) {
                player.GetDamage(DamageClass.Magic) += 0.50f;
                prog.EnergyShieldRechargeDelay = 180;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Vector2 target = Main.MouseWorld;
            for (int i = 0; i < 3; i++) {
                Vector2 sky = new Vector2(target.X + Main.rand.NextFloat(-90f, 90f), player.Center.Y - 520f - i * 45f);
                Vector2 aim = (target + Main.rand.NextVector2Circular(35f, 20f) - sky).SafeNormalize(Vector2.UnitY) * 18f;
                Projectile.NewProjectile(source, sky, aim, type, (int)(damage * 0.72f), knockback, player.whoAmI);
            }
            return false;
        }
    }

    // --- TIER 6: PYROMANCER'S BRAND (Spell Tome) ---
    public class PyromancersBrand : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.SpellTome;
        public override int BossTier => 6;
        public override string Archetype => "Sorcerer (Spell Tome)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.DemonScythe;
        public override string EffectText =>
            "Launches an explosive Inferno Fireball flanked by twin accelerating Demon Scythes.\n" +
            "Converts all Defense directly into Magic Critical Strike Chance.";
        public override string FlavorText => "A scorched brand that offers no protection, only devastation.";

        public override void SafeSetDefaults() {
            Item.width = 28; Item.height = 32;
            Item.damage = 124;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 15;
            Item.useTime = 17; Item.useAnimation = 17;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.crit = 14;
            Item.shoot = ProjectileID.InfernoFriendlyBolt;
            Item.shootSpeed = 13f;
            Item.UseSound = SoundID.Item73;
            Item.value = Item.sellPrice(0, 15, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            int currentDef = (int)player.statDefense;
            if (currentDef > 0) {
                player.GetCritChance(DamageClass.Magic) += currentDef;
                player.statDefense *= 0f;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Projectile.NewProjectile(source, position, velocity, ProjectileID.InfernoFriendlyBolt, damage, knockback, player.whoAmI);
            for (int i = -1; i <= 1; i += 2) {
                Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.18f) * 0.45f, ProjectileID.DemonScythe, (int)(damage * 0.65f), knockback, player.whoAmI);
            }
            return false;
        }
    }

    // --- TIER 7: GEODE CHANNELER (Arcane Staff) ---
    public class GeodeChanneler : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.ArcaneStaff;
        public override int BossTier => 7;
        public override string Archetype => "Sorcerer (Arcane Staff)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.ShadowbeamStaff;
        public override string EffectText =>
            "Fires an instant ricocheting crystalline beam.\n" +
            "+20 Armor Penetration and +1% Magic Damage for every 10 Max Mana.";
        public override string FlavorText => "Channel the resonance of the planet's core.";

        public override void SafeSetDefaults() {
            Item.width = 46; Item.height = 46;
            Item.damage = 142;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 8;
            Item.useTime = 11; Item.useAnimation = 11;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.staff[Item.type] = true;
            Item.noMelee = true;
            Item.crit = 16;
            Item.shoot = ProjectileID.ShadowBeamFriendly;
            Item.shootSpeed = 16f;
            Item.UseSound = SoundID.Item72;
            Item.value = Item.sellPrice(0, 20, 0, 0);
            Item.rare = ItemRarityID.Red;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            player.GetArmorPenetration(DamageClass.Generic) += 20f;
            player.GetDamage(DamageClass.Magic) += (player.statManaMax2 / 10) * 0.01f;
        }
    }

    // --- TIER 8: VOID BLIGHT (Eldritch / Cultist) ---
    public class VoidBlight : AtlasUniqueItem, ISorcererSpecItem
    {
        public SorcererSpec Specialization => SorcererSpec.EldritchCultist;
        public override int BossTier => 8;
        public override string Archetype => "Sorcerer (Eldritch Cultist)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.ShadowFlameHexDoll;
        public override string EffectText =>
            "Lashes 4 curving Shadowflame tentacles; every 4th cast fires an explosive Void Nebula Flare.\n" +
            "Doubles Max Energy Shield and grants +50% Magic Damage, while continuously draining Energy Shield.";
        public override string FlavorText => "An anomaly that consumes everything, including its master's barriers.";

        private int _castCounter;

        public override void SafeSetDefaults() {
            Item.width = 34; Item.height = 34;
            Item.damage = 168;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 16;
            Item.useTime = 16; Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.crit = 18;
            Item.shoot = ProjectileID.ShadowFlame;
            Item.shootSpeed = 14f;
            Item.UseSound = SoundID.Item103;
            Item.value = Item.sellPrice(0, 30, 0, 0);
            Item.rare = ItemRarityID.Purple;
            Item.autoReuse = true;
        }

        public override void HoldItem(Player player) {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.MaxEnergyShield > 0) {
                prog.MaxEnergyShield *= 2;
                player.GetDamage(DamageClass.Magic) += 0.50f;
                prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - 1.2f);
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            for (int i = 0; i < 4; i++) {
                Vector2 vel = velocity.RotatedByRandom(0.28f);
                float ai0 = Main.rand.NextFloat(-0.08f, 0.08f);
                float ai1 = Main.rand.NextFloat(-0.08f, 0.08f);
                Projectile.NewProjectile(source, position, vel, ProjectileID.ShadowFlame, (int)(damage * 0.72f), knockback, player.whoAmI, ai0, ai1);
            }

            _castCounter++;
            if (_castCounter >= 4) {
                _castCounter = 0;
                Projectile.NewProjectile(source, position, velocity * 1.15f, ProjectileID.NebulaBlaze2, (int)(damage * 1.85f), knockback + 3f, player.whoAmI);
            }
            return false;
        }
    }
}