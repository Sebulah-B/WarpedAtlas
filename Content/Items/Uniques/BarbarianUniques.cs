using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Players;

namespace WarpedAtlas.Content.Items.Uniques
{
    #region Act 1: Bonecleaver Hatchets (Throw-Only Chained Axes)

    public class BonecleaverHatchets : AtlasUniqueItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Axe;
        public override int BossTier => 1;
        public override string Archetype => "Barbarian (Thrown Axe)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.BloodLustCluster;
        public override string EffectText =>
            "Right-Click or Left-Click hurls 3 spinning boomerang hatchets in a tight fan.\n" +
            "Each hatchet grants +1 Rage on hit.\n" +
            "Tradeoff: Cannot perform standard melee cleaves.";
        public override string FlavorText => "Why walk into the ossuary when three blades can clear the hall for you?";

        public override void SafeSetDefaults()
        {
            Item.width = 40; Item.height = 40;
            Item.damage = 34;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 4f;
            Item.crit = 10;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<BarbarianThrownAxeProj>();
            Item.shootSpeed = 17f;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            int perAxe = (int)(damage * 0.68f);
            for (int i = -1; i <= 1; i++)
            {
                Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.12f), type, perAxe, knockback, player.whoAmI, ai0: ItemID.BloodLustCluster);
            }
            return false;
        }
    }

    #endregion

    #region Act 2: Stonebreaker Maul (Fissure Engine)

    public class StonebreakerMaul : AtlasUniqueItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Mace;
        public override int BossTier => 2;
        public override string Archetype => "Barbarian (War Mace)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.TheBreaker;
        public override string EffectText =>
            "Every melee hit cracks a Seismic Fissure beneath the target (+40% Slam & Fissure Damage).\n" +
            "Tradeoff: -25% Movement Speed while held.";
        public override string FlavorText => "The temple floor remembers every step of the juggernaut.";

        public override void SafeSetDefaults()
        {
            Item.width = 50; Item.height = 50;
            Item.damage = 74;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 32; Item.useAnimation = 32;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 11f;
            Item.crit = 12;
            Item.scale = 1.45f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 8);
        }

        public override void HoldItem(Player player)
        {
            player.GetModPlayer<BarbarianPassivePlayer>().BonusSlamDamage += 0.40f;
            player.moveSpeed -= 0.25f;
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.myPlayer == player.whoAmI)
            {
                Projectile.NewProjectile(player.GetSource_OnHit(target), target.Bottom + new Vector2(0f, -10f), Vector2.Zero, ModContent.ProjectileType<BarbarianFissureProj>(), (int)(damageDone * 0.55f), 2f, player.whoAmI);
            }
        }
    }

    #endregion

    #region Act 3: Gale-Splitter Axe (High-Velocity Catch-and-Chain)

    public class GaleSplitterAxe : AtlasUniqueItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Axe;
        public override int BossTier => 3;
        public override string Archetype => "Barbarian (Battleaxe)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophyteGreataxe;
        public override string EffectText =>
            "Right-Click throws at 1.6x velocity; +25% Attack Speed and +15% Move Speed while held.\n" +
            "Tradeoff: Halves your Defense while held.";
        public override string FlavorText => "Drop your guard, catch the wind, and cleave before they blink.";

        public override bool AltFunctionUse(Player player) => true;

        public override void SafeSetDefaults()
        {
            Item.width = 46; Item.height = 46;
            Item.damage = 88;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 16; Item.useAnimation = 16;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5.5f;
            Item.crit = 14;
            Item.scale = 1.3f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 11);
        }

        public override void HoldItem(Player player)
        {
            player.GetAttackSpeed<BarbarianDamageClass>() += 0.25f;
            player.moveSpeed += 0.15f;
            player.statDefense *= 0.5f;
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                Item.noMelee = true;
                Item.noUseGraphic = true;
                Item.shoot = ModContent.ProjectileType<BarbarianThrownAxeProj>();
                Item.shootSpeed = 24f;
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
                Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: ItemID.ChlorophyteGreataxe);
            }
            return false;
        }
    }

    #endregion

    #region Act 4: Oathkeeper (Tier 4 Unique Mighty Weapon)

    public class Oathkeeper : AtlasUniqueItem, IMightyWeapon
    {
        public override int BossTier => 4;
        public override string Archetype => "Barbarian (Mighty Weapon)";
        // Swap to "WarpedAtlas/Content/Assets/Oathkeeper" once sprite is generated
        public override string Texture => "Terraria/Images/Item_" + ItemID.BreakerBlade;
        public override string EffectText =>
            "Attacks 35% faster, deals +30% Final Damage, and generates +1 bonus Rage on hit.\n" +
            "Works in either main-hand or Mighty Off-Hand.\n" +
            "Tradeoff: -15% Endurance while held or equipped in Off-Hand.";
        public override string FlavorText => "Forged in isolation until his traitorous kin finally upheld their broken oaths.";

        public override void SafeSetDefaults()
        {
            MightyWeaponHelper.ApplyDefaults(Item);
            Item.width = 44; Item.height = 44;
            Item.damage = 92;
            Item.useTime = 14; Item.useAnimation = 14;
            Item.knockBack = 5.5f;
            Item.crit = 14;
            Item.scale = 0.90f;
            Item.rare = ItemRarityID.LightPurple;
            Item.value = Item.sellPrice(gold: 15);
        }

        public override bool CanEquipAccessory(Player player, int slot, bool modded)
            => MightyWeaponHelper.CanEquipOffhand(slot, modded);

        public override void HoldItem(Player player)
        {
            player.GetAttackSpeed<BarbarianDamageClass>() += 0.35f;
            player.endurance -= 0.15f;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // Applies when slotted in Mighty Off-Hand while holding a Mighty Weapon
            if (player.HeldItem?.ModItem is IMightyWeapon)
            {
                player.GetAttackSpeed<BarbarianDamageClass>() += 0.35f;
                player.endurance -= 0.15f;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
            => MightyWeaponHelper.ShootDualWield(Item, player, source, type, damage, knockback);
    }

    #endregion

    #region Act 5: Glacial Tomahawk (Daze Detonator)

    public class GlacialTomahawk : AtlasUniqueItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Axe;
        public override int BossTier => 5;
        public override string Archetype => "Barbarian (Frost Axe)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpectreHamaxe;
        public override string EffectText =>
            "Inflicts Frostburn. Right-Click throws a glacial tomahawk that shatters Dazed foes in a Frost Blast.\n" +
            "+25% Crit Chance against Dazed or Frostburned enemies.\n" +
            "Tradeoff: -20% Attack Speed.";
        public override string FlavorText => "Stagger them with stone; shatter them with ice.";

        public override bool AltFunctionUse(Player player) => true;

        public override void SafeSetDefaults()
        {
            Item.width = 44; Item.height = 44;
            Item.damage = 126;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 20; Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6f;
            Item.crit = 14;
            Item.scale = 1.32f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item28;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.sellPrice(gold: 19);
        }

        public override void HoldItem(Player player)
        {
            player.GetAttackSpeed<BarbarianDamageClass>() -= 0.20f;
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                Item.noMelee = true;
                Item.noUseGraphic = true;
                Item.shoot = ModContent.ProjectileType<BarbarianThrownAxeProj>();
                Item.shootSpeed = 19f;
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
                Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, ai0: ItemID.SpectreHamaxe);
            }
            return false;
        }

        public override void ModifyHitNPC(Player player, NPC target, ref NPC.HitModifiers modifiers)
        {
            bool dazed = target.TryGetGlobalNPC(out BarbarianConcussionGlobalNPC c) && c.DazedTicks > 0;
            if (dazed || target.HasBuff(BuffID.Frostburn))
            {
                modifiers.CritDamage += 0.25f;
            }
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Frostburn, 240);
            if (Main.myPlayer == player.whoAmI && target.TryGetGlobalNPC(out BarbarianConcussionGlobalNPC c) && c.DazedTicks > 0)
            {
                int p = Projectile.NewProjectile(player.GetSource_OnHit(target), target.Center, Vector2.Zero, ProjectileID.FrostBlastFriendly, (int)(damageDone * 0.85f), 4f, player.whoAmI);
                if (p >= 0 && p < Main.maxProjectiles) Main.projectile[p].DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            }
        }
    }

    #endregion

    #region Act 6: Cataclysm Greatmaul (All-In Rage Spender)

    public class CataclysmGreatmaul : AtlasUniqueItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Mace;
        public override int BossTier => 6;
        public override string Archetype => "Barbarian (Rage Maul)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.MoltenHamaxe;
        public override string EffectText =>
            "Every hit consumes ALL current Rage: +15% Final Damage per Rage spent and erupts an Earthshatter wave.\n" +
            "Tradeoff: Cannot retain Rage after striking.";
        public override string FlavorText => "Hold nothing back. Spend your fury in a single volcanic blow.";

        public override void SafeSetDefaults()
        {
            Item.width = 52; Item.height = 52;
            Item.damage = 158;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 30; Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 12f;
            Item.crit = 14;
            Item.scale = 1.50f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item14;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.sellPrice(gold: 24);
        }

        public override void ModifyHitNPC(Player player, NPC target, ref NPC.HitModifiers modifiers)
        {
            int rage = player.GetModPlayer<BarbarianPassivePlayer>().RageStacks;
            if (rage > 0)
            {
                modifiers.FinalDamage *= (1f + rage * 0.15f);
            }
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            var bp = player.GetModPlayer<BarbarianPassivePlayer>();
            int spent = bp.RageStacks;
            if (spent > 0)
            {
                bp.TrySpendRage(spent);
                if (Main.myPlayer == player.whoAmI)
                {
                    Projectile.NewProjectile(player.GetSource_OnHit(target), target.Bottom, new Vector2(player.direction * 11f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), (int)(damageDone * 0.70f), 8f, player.whoAmI);
                }
            }
        }
    }

    #endregion

    #region Act 7: Ancestor's Waraxe (Guaranteed Spectral Echo)

    public class AncestorsWaraxe : AtlasUniqueItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Axe;
        public override int BossTier => 7;
        public override string Archetype => "Barbarian (Ancestral Axe)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.LunarHamaxeSolar;
        public override string EffectText =>
            "+20 Armor Penetration. Every melee hit manifests an Ancestral Echo (70% damage 0.5s later).\n" +
            "Tradeoff: Drains 4 Life per swing (cannot kill you).";
        public override string FlavorText => "The blood of the ancestors answers only to blood.";

        public override void SafeSetDefaults()
        {
            Item.width = 48; Item.height = 48;
            Item.damage = 172;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 17; Item.useAnimation = 17;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 7f;
            Item.crit = 16;
            Item.scale = 1.40f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item71;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 32);
        }

        public override void HoldItem(Player player)
        {
            player.GetArmorPenetration(DamageClass.Generic) += 20f;
        }

        public override bool? UseItem(Player player)
        {
            if (player.statLife > 5)
            {
                player.statLife -= 4;
            }
            return true;
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.myPlayer == player.whoAmI)
            {
                Projectile.NewProjectile(player.GetSource_OnHit(target), target.Center, Vector2.Zero, ModContent.ProjectileType<BarbarianAncestralEchoProj>(), (int)(damageDone * 0.70f), 4f, player.whoAmI);
            }
        }
    }

    #endregion

    #region Act 8: Xibalba Worldbreaker (Boss & Exile Destroyer)

    public class XibalbaWorldbreaker : AtlasUniqueItem, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Mace;
        public override int BossTier => 8;
        public override string Archetype => "Barbarian (Colossus Maul)";
        public override string Texture => "Terraria/Images/Item_" + ItemID.PaladinsHammer;
        public override string EffectText =>
            "+60% Final Damage against Bosses & Rogue Exiles; Critical Strikes unleash twin Earthshatter waves.\n" +
            "Tradeoff: -40% Final Damage against normal non-boss enemies.";
        public override string FlavorText => "Forged for titans. Beneath its notice, lesser foes barely register.";

        public override void SafeSetDefaults()
        {
            Item.width = 56; Item.height = 56;
            Item.damage = 225;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 26; Item.useAnimation = 26;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 14f;
            Item.crit = 18;
            Item.scale = 1.55f;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item14;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 45);
        }

        public override void ModifyHitNPC(Player player, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (target.boss || target.ModNPC is AtlasActorNPC)
                modifiers.FinalDamage *= 1.60f;
            else
                modifiers.FinalDamage *= 0.60f;
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (hit.Crit && Main.myPlayer == player.whoAmI)
            {
                int waveDmg = (int)(damageDone * 0.65f);
                Projectile.NewProjectile(player.GetSource_OnHit(target), target.Bottom, new Vector2(11f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), waveDmg, 6f, player.whoAmI);
                Projectile.NewProjectile(player.GetSource_OnHit(target), target.Bottom, new Vector2(-11f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), waveDmg, 6f, player.whoAmI);
            }
        }
    }

    #endregion

    public class BarbarianUniquesTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "barbuniques";
        public override string Usage => "/barbuniques";
        public override string Description => "Grants all 8 Act 1-8 Barbarian Boss Uniques for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var src = caller.Player.GetSource_Misc("BarbUniquesTest");
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<BonecleaverHatchets>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<StonebreakerMaul>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<GaleSplitterAxe>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<Oathkeeper>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<GlacialTomahawk>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<CataclysmGreatmaul>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<AncestorsWaraxe>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<XibalbaWorldbreaker>());
            caller.Reply("Granted all 8 Barbarian Boss Uniques!", Color.OrangeRed);
        }
    }
}