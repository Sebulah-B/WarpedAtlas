using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Players;

namespace WarpedAtlas.Content.Items.Uniques
{
    #region Act 1: Dawnbreaker Sigil (11s Visible Solar Aegis Refresh Runeblade)

    public class DawnbreakerSigil : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        public override int BossTier => 1;
        public override string Archetype => "Spellblade (Runeblade)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.EnchantedSword;
        public override string EffectText =>
            "Applies Solar Aegis for 12s and refreshes it every 11s while held; swings launch radiant Hallow Stars and grant +30 Max Energy Shield.\n" +
            "Tradeoff: -40 Max Mana and locks you out of Frostbrand & Storm-Edge Imbuements while held.";
        public override string FlavorText => "The first oath needs no incantation—only the will to stand in the dawn.";

        public override void SafeSetDefaults()
        {
            Item.width = 44; Item.height = 44;
            Item.damage = 38;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = 17; Item.useAnimation = 17;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5.5f;
            Item.crit = 12;
            Item.scale = 1.28f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ProjectileID.HallowStar;
            Item.shootSpeed = 13f;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override void HoldItem(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            var sp = player.GetModPlayer<SpellbladePassivePlayer>();
            prog.MaxEnergyShield += 30;
            player.statManaMax2 = Math.Max(20, player.statManaMax2 - 40);

            int buffType = ModContent.BuffType<SpellbladeImbuementBuff>();
            // 720 ticks = 12s; refreshing at <= 60 ticks (1s remaining) refreshes cleanly every 11s with zero downtime
            if (sp.ActiveImbuement != SpellbladeImbuement.SolarAegis || sp.ImbuementTicks <= 60 || !player.HasBuff(buffType))
            {
                sp.ActiveImbuement = SpellbladeImbuement.SolarAegis;
                sp.ImbuementTicks = 720;
                player.AddBuff(buffType, 720);
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int p = Projectile.NewProjectile(source, position, velocity, ProjectileID.HallowStar, (int)(damage * 0.75f), knockback, player.whoAmI);
            if (p >= 0 && p < Main.maxProjectiles) Main.projectile[p].DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            return false;
        }
    }

    #endregion

    #region Unique Runic Seal: Sun-Devourer's Seal

    public class SunDevourersSeal : AtlasUniqueItem, ISpellbladeSeal
    {
        public int SealId => 5;
        public override int BossTier => 6;
        public override string Archetype => "Spellblade (Runic Seal)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.SunStone;
        public override string EffectText =>
            "Spend 35 Mana: Grants Solar Devourer for 15s (combines Seal of Sanctuary & Seal of Retribution, +25% Imbuement Power, and +15% Spellblade Crit).\n" +
            "Tradeoff: Consumes 50% of your current Energy Shield on cast.";
        public override string FlavorText => "Feed your shield to the fifth sun, and its light will burn twice as bright.";

        public override void SafeSetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.noMelee = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override bool? UseItem(Player player)
        {
            return player.GetModPlayer<SpellbladePassivePlayer>().ActivateSeal(
                SealId,
                manaCost: 35,
                sourceSeal: Item,
                triggerCovenant4Pc: false,
                consumeHalfEs: true
            );
        }
    }

    #endregion

    #region Act 2: Tectonic Censer (Fortress Chained Morningstar)

    public class TectonicCenser : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.Frostbrand;
        public override int BossTier => 2;
        public override string Archetype => "Spellblade (Morningstar)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.BlueMoon;
        public override string EffectText =>
            "+20 Defense and +10% Endurance while held. Chained flail fling erupts a Frost Blast on impact.\n" +
            "Tradeoff: -25% Movement Speed and -15% Attack Speed.";
        public override string FlavorText => "Anchor your boots to the temple stone and let the tide break against you.";

        public override void SafeSetDefaults()
        {
            Item.width = 42; Item.height = 42;
            Item.damage = 68;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = 24; Item.useAnimation = 24;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 9f;
            Item.crit = 10;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<AegisMorningstarFlailProj>();
            Item.shootSpeed = 15f;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 8);
        }

        public override void HoldItem(Player player)
        {
            player.statDefense += 20;
            player.endurance += 0.10f;
            player.moveSpeed -= 0.25f;
            player.GetAttackSpeed<SpellbladeDamageClass>() -= 0.15f;
        }

        public override bool CanUseItem(Player player)
        {
            return player.ownedProjectileCounts[Item.shoot] < 1 && base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: ItemID.BlueMoon);
            return false;
        }
    }

    #endregion

    #region Act 3: Mirage Rapier (Zero-ES Evasion Rapier)

    public class MirageRapier : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.StormEdge;
        public override int BossTier => 3;
        public override string Archetype => "Spellblade (Runic Estoc)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.Gladius;
        public override string EffectText =>
            "Right-Click Phase Lunge costs 0 Mana and grants +25% Flat Evasion & +20% Move Speed.\n" +
            "Tradeoff: Maximum Energy Shield becomes 0 while held.";
        public override string FlavorText => "Why carry a barrier when the wind never stands still to be struck?";

        public override bool AltFunctionUse(Player player) => true;

        public override void SafeSetDefaults()
        {
            Item.width = 40; Item.height = 40;
            Item.damage = 78;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = 12; Item.useAnimation = 12;
            Item.useStyle = ItemUseStyleID.Rapier;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 3.5f;
            Item.crit = 18;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<RunicEstocThrustProj>();
            Item.shootSpeed = 2.4f;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 11);
        }

        public override void HoldItem(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.EvasionChance += 0.25f;
            player.moveSpeed += 0.20f;
            prog.MaxEnergyShield = 0;
            prog.CurrentEnergyShield = 0f;
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                Vector2 dir = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f));
                player.direction = dir.X >= 0f ? 1 : -1;
                player.velocity = dir * 16.5f;
                player.SetImmuneTimeForAllTypes(20);
                SoundEngine.PlaySound(SoundID.Item8, player.Center);

                if (Main.myPlayer == player.whoAmI)
                {
                    int lungeDmg = (int)(player.GetWeaponDamage(Item) * 1.50f);
                    Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Center, dir * 2.4f, ModContent.ProjectileType<RunicEstocThrustProj>(), lungeDmg, 4f, player.whoAmI, ai0: ItemID.Gladius);
                }
                return false;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: ItemID.Gladius);
            return false;
        }
    }

    #endregion

    #region Act 4: Seraphic Partisan (Mana-Hungry Triple-Wave Halberd)

    public class SeraphicPartisan : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        public override int BossTier => 4;
        public override string Archetype => "Spellblade (Arcane Halberd)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.Gungnir;
        public override string EffectText =>
            "Unleashes a 3-wave radiant crescent fan on every swing.\n" +
            "Right-Click restores 35% Max Energy Shield (35 Mana).\n" +
            "Tradeoff: Every swing costs 12 Mana.";
        public override string FlavorText => "Power flows without limit—so long as your well does not run dry.";

        public override bool AltFunctionUse(Player player) => true;

        public override void SafeSetDefaults()
        {
            Item.width = 54; Item.height = 54;
            Item.damage = 102;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.mana = 12;
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 7f;
            Item.crit = 14;
            Item.scale = 1.45f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.shoot = ModContent.ProjectileType<ArcaneHalberdWaveProj>();
            Item.shootSpeed = 15f;
            Item.rare = ItemRarityID.LightPurple;
            Item.value = Item.sellPrice(gold: 15);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                if (!player.CheckMana(35, pay: true))
                    return false;

                var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.MaxEnergyShield > 0)
                {
                    float restore = prog.MaxEnergyShield * 0.35f;
                    prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + restore);
                    CombatText.NewText(player.Hitbox, Color.Cyan, $"+{(int)restore} ES", dramatic: true);
                }
                SoundEngine.PlaySound(SoundID.Item29, player.Center);
                return false;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int perWave = (int)(damage * 0.72f);
            for (int i = -1; i <= 1; i++)
            {
                Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.16f), type, perWave, knockback, player.whoAmI);
            }
            return false;
        }
    }

    #endregion

    #region Act 5: Permafrost Oath (Mana-to-ES Conversion Runeblade)

    public class PermafrostOath : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.Frostbrand;
        public override int BossTier => 5;
        public override string Archetype => "Spellblade (Runeblade)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.Frostbrand;
        public override string EffectText =>
            "Adds 100% of Max Mana to Max Energy Shield; Right-Click imbues Frostbrand and fires 2 Frost Bolts per swing.\n" +
            "Tradeoff: -25% Max Life and disables natural Life Regeneration while held.";
        public override string FlavorText => "Swear your warmth to the glacier, and your shield will never thaw.";

        public override bool AltFunctionUse(Player player) => true;

        public override void SafeSetDefaults()
        {
            Item.width = 48; Item.height = 48;
            Item.damage = 122;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = 16; Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6f;
            Item.crit = 16;
            Item.scale = 1.35f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item28;
            Item.shoot = ProjectileID.FrostBoltSword;
            Item.shootSpeed = 14f;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.sellPrice(gold: 19);
        }

        public override void HoldItem(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.MaxEnergyShield += player.statManaMax2;
            player.statLifeMax2 = Math.Max(100, (int)(player.statLifeMax2 * 0.75f));
            player.lifeRegen = Math.Min(0, player.lifeRegen);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                player.GetModPlayer<SpellbladePassivePlayer>().ActivateImbuement(SpellbladeImbuement.Frostbrand, manaCost: 20);
                return false;
            }
            return base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                int p = Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.08f), ProjectileID.FrostBoltSword, (int)(damage * 0.70f), knockback, player.whoAmI);
                if (p >= 0 && p < Main.maxProjectiles) Main.projectile[p].DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            }
            return false;
        }
    }

    #endregion

    #region Act 6: Crucible Flail (Defense-to-Armor-Pen Chained Morningstar)

    public class CrucibleFlail : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        public override int BossTier => 6;
        public override string Archetype => "Spellblade (Morningstar)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.Sunfury;
        public override string EffectText =>
            "Converts 100% of Defense into flat Armor Penetration and +0.5% Spellblade Damage per point lost.\n" +
            "Tradeoff: Defense becomes 0 while held.";
        public override string FlavorText => "Melt your plate into the chain; strike with the weight of the forge.";

        public override void SafeSetDefaults()
        {
            Item.width = 44; Item.height = 44;
            Item.damage = 148;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 9.5f;
            Item.crit = 14;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<AegisMorningstarFlailProj>();
            Item.shootSpeed = 16.5f;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.sellPrice(gold: 24);
        }

        public override void HoldItem(Player player)
        {
            int def = (int)player.statDefense;
            if (def > 0)
            {
                player.GetArmorPenetration(DamageClass.Generic) += def;
                player.GetDamage<SpellbladeDamageClass>() += def * 0.005f;
                player.statDefense *= 0f;
            }
        }

        public override bool CanUseItem(Player player)
        {
            return player.ownedProjectileCounts[Item.shoot] < 1 && base.CanUseItem(player);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: ItemID.Sunfury);
            return false;
        }
    }

    #endregion

    #region Act 7: Aetheric Needle (Storm-Crit Rapier)

    public class AethericNeedle : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.StormEdge;
        public override int BossTier => 7;
        public override string Archetype => "Spellblade (Runic Estoc)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.PiercingStarlight;
        public override string EffectText =>
            "+30% Crit Chance while Energy Shield is full; Critical Strikes refund 12 Mana and arc lightning to 3 foes.\n" +
            "Tradeoff: Halves Maximum Energy Shield while held.";
        public override string FlavorText => "A razor-thin barrier is all a duelist needs—if the fight ends in one breath.";

        public override void SafeSetDefaults()
        {
            Item.width = 44; Item.height = 44;
            Item.damage = 156;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = 10; Item.useAnimation = 10;
            Item.useStyle = ItemUseStyleID.Rapier;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 4f;
            Item.crit = 20;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<RunicEstocThrustProj>();
            Item.shootSpeed = 2.4f;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 32);
        }

        public override void HoldItem(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.MaxEnergyShield /= 2;
            if (prog.MaxEnergyShield > 0 && prog.CurrentEnergyShield >= prog.MaxEnergyShield - 1f)
            {
                player.GetCritChance<SpellbladeDamageClass>() += 30f;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: ItemID.PiercingStarlight);
            return false;
        }
    }

    #endregion

    #region Act 8: Eclipse Sovereign Halberd (Tri-Imbuement Drain Halberd)

    public class EclipseSovereignHalberd : AtlasUniqueItem, ISpellbladeWeapon
    {
        public SpellbladeImbuement SignatureImbuement => SpellbladeImbuement.SolarAegis;
        public override int BossTier => 8;
        public override string Archetype => "Spellblade (Arcane Halberd)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.DayBreak;
        public override string EffectText =>
            "Unleashes twin crescent waves and inflicts Daybreak, Frostburn & Ichor simultaneously (+40% Spellblade Damage).\n" +
            "Tradeoff: Continuously drains Energy Shield while held.";
        public override string FlavorText => "Sun, frost, and storm bound to one haft—consuming the knight who dares lift it.";

        public override void SafeSetDefaults()
        {
            Item.width = 58; Item.height = 58;
            Item.damage = 192;
            Item.DamageType = ModContent.GetInstance<SpellbladeDamageClass>();
            Item.useTime = 17; Item.useAnimation = 17;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 8f;
            Item.crit = 18;
            Item.scale = 1.50f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.shoot = ModContent.ProjectileType<ArcaneHalberdWaveProj>();
            Item.shootSpeed = 16.5f;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 45);
        }

        public override void HoldItem(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            player.GetDamage<SpellbladeDamageClass>() += 0.40f;
            if (prog.CurrentEnergyShield > 0f)
            {
                prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - 1.5f);
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.10f), type, (int)(damage * 0.80f), knockback, player.whoAmI);
            }
            return false;
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Daybreak, 240);
            target.AddBuff(BuffID.Frostburn, 240);
            target.AddBuff(BuffID.Ichor, 240);
        }
    }

    #endregion

    public class SpellbladeUniquesTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "spellbladeuniques";
        public override string Usage => "/spellbladeuniques";
        public override string Description => "Grants all 8 Act 1-8 Spellblade Boss Uniques plus Sun-Devourer's Seal for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var src = caller.Player.GetSource_Misc("SpellbladeUniquesTest");
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<DawnbreakerSigil>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<TectonicCenser>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<MirageRapier>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<SeraphicPartisan>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<PermafrostOath>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<CrucibleFlail>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<AethericNeedle>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<EclipseSovereignHalberd>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<SunDevourersSeal>());
            caller.Reply("Granted all 8 Spellblade Boss Uniques & Sun-Devourer's Seal!", Color.Cyan);
        }
    }
}