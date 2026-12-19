using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Items.Extraction;
using WarpedAtlas.Content.Items.Uniques;
using WarpedAtlas.Content.Items.Weapons;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Projectiles;

namespace WarpedAtlas.Content.Items.Sets
{
    #region Ranger Specialization Classifier & Runtime Engine

    public enum RangerSpec
    {
        Bow,
        Crossbow,
        Trapper,
        Marksman
    }

    public static class RangerSpecializationHelper
    {
        public static bool IsCrossbow(Item item)
        {
            if (item == null || item.IsAir)
                return false;

            return item.type == ItemID.CobaltRepeater
                || item.type == ItemID.PalladiumRepeater
                || item.type == ItemID.MythrilRepeater
                || item.type == ItemID.OrichalcumRepeater
                || item.type == ItemID.AdamantiteRepeater
                || item.type == ItemID.TitaniumRepeater
                || item.type == ItemID.HallowedRepeater
                || item.type == ItemID.ChlorophyteShotbow
                || item.type == ItemID.StakeLauncher
                || item.type == ModContent.ItemType<HeavensMandate>();
        }

        public static bool IsTrapOrMunition(Item item)
        {
            if (item == null || item.IsAir)
                return false;

            return item.type == ModContent.ItemType<ShrapnelTrap>()
                || item.type == ModContent.ItemType<SolarClusterTrap>()
                || item.type == ModContent.ItemType<ChronoSingularityTrap>()
                || item.useAmmo == AmmoID.Rocket;
        }

        public static bool IsMarksmanWeapon(Item item)
        {
            if (item == null || item.IsAir || !item.DamageType.CountsAsClass(DamageClass.Ranged))
                return false;

            if (item.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>())
                return false;

            // Supports Sniper Rifle, Railgun Core, classic Muskets/Pistols, AND any slow heavy-draw Bow/Crossbow
            return item.type == ItemID.SniperRifle
                || item.type == ModContent.ItemType<RailgunCore>()
                || item.type == ItemID.Musket
                || item.type == ItemID.TheUndertaker
                || item.type == ItemID.PhoenixBlaster
                || item.type == ItemID.VenusMagnum
                || (!IsTrapOrMunition(item) && item.useTime >= 22);
        }

        public static bool IsStandardBow(Item item)
        {
            if (item == null || item.IsAir || !item.DamageType.CountsAsClass(DamageClass.Ranged))
                return false;

            if (item.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>())
                return false;

            return item.useAmmo == AmmoID.Arrow && !IsCrossbow(item);
        }
    }

    public class RangerSetBonusPlayer : ModPlayer
    {
        public bool HasFeatheredGale2;
        public bool HasFeatheredGale3;

        public bool HasObsidianArbalest2;
        public bool HasObsidianArbalest3;

        public bool HasSearingCrucible2;
        public bool HasSearingCrucible3;

        public bool HasPaleHorizon2;
        public bool HasPaleHorizon3;

        // Runtime Combat Trackers
        public int GaleTailwindTicks;
        public int CrossbowShotCounter;
        public int DeadeyeFocusStacks;
        private int _deadeyeChargeTimer;
        public int PendingDeadeyeShotStacks;

        public override void ResetEffects()
        {
            HasFeatheredGale2 = HasFeatheredGale3 = false;
            HasObsidianArbalest2 = HasObsidianArbalest3 = false;
            HasSearingCrucible2 = HasSearingCrucible3 = false;
            HasPaleHorizon2 = HasPaleHorizon3 = false;

            if (GaleTailwindTicks > 0) GaleTailwindTicks--;
        }

        public override void PostUpdateEquips()
        {
            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            // Shroud of the Feathered Gale (3/3): Tailwind surge on Bow Crits
            if (HasFeatheredGale3 && GaleTailwindTicks > 0)
            {
                Player.moveSpeed += 0.20f;
                prog.EvasionChance += 0.15f;
                Player.GetAttackSpeed(DamageClass.Ranged) += 0.15f;
            }

            // Rig of the Searing Crucible (3/3): +20% Evasion while near an armed trap
            if (HasSearingCrucible3 && IsNearArmedTrap(280f))
            {
                prog.EvasionChance += 0.20f;
            }
        }

        public override void PostUpdate()
        {
            // Mantle of the Pale Horizon (3/3): Build Deadeye Focus stacks between shots (1 per 0.4s, max 5)
            if (HasPaleHorizon3 && Player.itemAnimation <= 0)
            {
                _deadeyeChargeTimer++;
                if (_deadeyeChargeTimer >= 24)
                {
                    _deadeyeChargeTimer = 0;
                    if (DeadeyeFocusStacks < 5)
                    {
                        DeadeyeFocusStacks++;
                        if (DeadeyeFocusStacks == 5 && Main.myPlayer == Player.whoAmI)
                        {
                            SoundEngine.PlaySound(SoundID.MaxMana with { Pitch = 0.35f, Volume = 0.55f }, Player.Center);
                            CombatText.NewText(Player.Hitbox, Color.Gold, "DEADEYE LOCKED!", dramatic: false);
                        }
                    }
                }

                if (DeadeyeFocusStacks == 5 && Main.rand.NextBool(4))
                {
                    Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.GoldFlame, 0f, -1f, 90, default, 1.15f);
                    d.noGravity = true;
                }
            }
            else if (!HasPaleHorizon3)
            {
                DeadeyeFocusStacks = 0;
                _deadeyeChargeTimer = 0;
            }
        }

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {
            if (HasObsidianArbalest2 && RangerSpecializationHelper.IsCrossbow(item))
            {
                damage += 0.25f;
            }
            if (HasSearingCrucible2 && RangerSpecializationHelper.IsTrapOrMunition(item))
            {
                damage += 0.35f;
            }
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (!proj.DamageType.CountsAsClass(DamageClass.Ranged) || proj.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>())
                return;

            if (HasPaleHorizon2)
            {
                modifiers.CritDamage += 0.35f;
            }
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            if (!proj.DamageType.CountsAsClass(DamageClass.Ranged) || proj.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>())
                return;

            // Shroud of the Feathered Gale (3/3): Bow Crits trigger Tailwind
            if (HasFeatheredGale3 && hit.Crit && RangerSpecializationHelper.IsStandardBow(Player.HeldItem))
            {
                GaleTailwindTicks = 150;
            }
        }

        private bool IsNearArmedTrap(float radius)
        {
            int trapType = ModContent.ProjectileType<ShrapnelTrapProjectile>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.type == trapType && p.ai[0] == 1f)
                {
                    if (Vector2.Distance(Player.Center, p.Center) <= radius)
                        return true;
                }
            }
            return false;
        }
    }

    public class RangerSetGlobalItem : GlobalItem
    {
        private static bool _spawningBonusShot;

        public override float UseSpeedMultiplier(Item item, Player player)
        {
            // Rig of the Searing Crucible (3/3): 1.75x throw speed on Traps
            if (RangerSpecializationHelper.IsTrapOrMunition(item) && player.GetModPlayer<RangerSetBonusPlayer>().HasSearingCrucible3)
            {
                return 1.75f;
            }
            return 1f;
        }

        public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (_spawningBonusShot || player.whoAmI != Main.myPlayer)
                return base.Shoot(item, player, source, position, velocity, type, damage, knockback);

            if (!item.DamageType.CountsAsClass(DamageClass.Ranged) || item.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>())
                return base.Shoot(item, player, source, position, velocity, type, damage, knockback);

            var rp = player.GetModPlayer<RangerSetBonusPlayer>();
            _spawningBonusShot = true;
            try
            {
                // 1. SHROUD OF THE FEATHERED GALE (3/3): Moving Bow shots fire 2 extra high-velocity wind arrows
                if (rp.HasFeatheredGale3 && RangerSpecializationHelper.IsStandardBow(item) && player.velocity.LengthSquared() > 1.5f)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 windVel = velocity.RotatedBy(i * 0.09f) * 1.25f;
                        int p = Projectile.NewProjectile(source, position, windVel, type, (int)(damage * 0.65f), knockback, player.whoAmI);
                        if (p >= 0 && p < Main.maxProjectiles)
                        {
                            Main.projectile[p].extraUpdates = Math.Max(Main.projectile[p].extraUpdates, 1);
                        }
                    }
                }

                // 2. HARNESS OF THE OBSIDIAN ARBALEST (3/3): Every 3rd Crossbow shot fires a 3-bolt Siege Salvo
                if (rp.HasObsidianArbalest3 && RangerSpecializationHelper.IsCrossbow(item))
                {
                    rp.CrossbowShotCounter++;
                    if (rp.CrossbowShotCounter >= 3)
                    {
                        rp.CrossbowShotCounter = 0;
                        SoundEngine.PlaySound(SoundID.Item5 with { Pitch = -0.25f }, player.Center);

                        for (int i = -1; i <= 1; i++)
                        {
                            int p = Projectile.NewProjectile(source, position, velocity.RotatedBy(i * 0.07f) * 1.15f, type, (int)(damage * 0.90f), knockback + 2f, player.whoAmI);
                            if (p >= 0 && p < Main.maxProjectiles)
                            {
                                Main.projectile[p].GetGlobalProjectile<RangerSetGlobalProjectile>().IsArbalestSiegeBolt = true;
                            }
                        }
                        return false;
                    }
                }

                // 3. MANTLE OF THE PALE HORIZON (3/3): Consume Deadeye Focus stacks on Marksman shot
                if (rp.HasPaleHorizon3 && RangerSpecializationHelper.IsMarksmanWeapon(item) && rp.DeadeyeFocusStacks > 0)
                {
                    rp.PendingDeadeyeShotStacks = rp.DeadeyeFocusStacks;
                    rp.DeadeyeFocusStacks = 0;
                }
                else
                {
                    rp.PendingDeadeyeShotStacks = 0;
                }
            }
            finally
            {
                _spawningBonusShot = false;
            }

            return base.Shoot(item, player, source, position, velocity, type, damage, knockback);
        }
    }

    public class RangerSetGlobalProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public bool IsArbalestSiegeBolt;
        public int DeadeyeStacksOnShot;

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (!projectile.friendly || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
                return;

            if (!projectile.DamageType.CountsAsClass(DamageClass.Ranged) || projectile.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>())
                return;

            Player owner = Main.player[projectile.owner];
            if (owner == null || !owner.active)
                return;

            var rp = owner.GetModPlayer<RangerSetBonusPlayer>();

            // Obsidian Arbalest (2/3): Crossbow bolts gain +2 Pierce
            if (rp.HasObsidianArbalest2 && RangerSpecializationHelper.IsCrossbow(owner.HeldItem) && projectile.penetrate > 0)
            {
                projectile.penetrate += 2;
            }

            // Mantle of the Pale Horizon (3/3): Imbue shot with consumed Deadeye Focus stacks
            if (rp.HasPaleHorizon3 && rp.PendingDeadeyeShotStacks > 0)
            {
                DeadeyeStacksOnShot = rp.PendingDeadeyeShotStacks;
                rp.PendingDeadeyeShotStacks = 0;

                if (DeadeyeStacksOnShot >= 5)
                {
                    projectile.extraUpdates = Math.Max(projectile.extraUpdates, 2);
                    if (projectile.penetrate > 0 && projectile.penetrate < 4) projectile.penetrate = 4;
                    SoundEngine.PlaySound(SoundID.Item40 with { Pitch = -0.2f }, owner.Center);
                }
            }
        }

        public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (IsArbalestSiegeBolt && (target.boss || target.lifeMax >= 1500))
            {
                modifiers.FinalDamage *= 1.35f;
            }

            if (DeadeyeStacksOnShot > 0)
            {
                modifiers.FinalDamage *= (1f + DeadeyeStacksOnShot * 0.20f);
                if (DeadeyeStacksOnShot >= 5)
                {
                    modifiers.SetCrit();
                    modifiers.DefenseEffectiveness *= 0.50f; // Execution Round ignores 50% of remaining Defense
                }
            }
        }

        public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (IsArbalestSiegeBolt)
            {
                target.AddBuff(BuffID.Ichor, 240);
                target.AddBuff(BuffID.Bleeding, 300);
            }

            if (DeadeyeStacksOnShot >= 5 && projectile.owner == Main.myPlayer)
            {
                Player owner = Main.player[projectile.owner];
                Vector2 delta = target.Center - owner.Center;
                float dist = delta.Length();
                if (dist > 24f)
                {
                    int steps = Math.Min(36, (int)(dist / 24f));
                    for (int s = 1; s <= steps; s++)
                    {
                        Vector2 pos = Vector2.Lerp(owner.Center, target.Center, s / (float)steps);
                        Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, Vector2.Zero, 80, default, 1.35f);
                        d.noGravity = true;
                    }
                }
                CombatText.NewText(target.Hitbox, Color.Gold, "EXECUTION ROUND!", dramatic: true);
            }
        }
    }

    #endregion

    #region Set 1 (Bow): Shroud of the Feathered Gale

    public abstract class FeatheredGaleSetPiece : AtlasSetItem
    {
        public override string SetId => "FeatheredGale";
        public override string SetTitle => "Shroud of the Feathered Gale";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<FeatheredGaleHood>(),
            ModContent.ItemType<FeatheredGaleTunic>(),
            ModContent.ItemType<FeatheredGaleGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Bow Damage, +15% Movement Speed, and +10% Evasion Chance"),
            (3, "Gale Volley: Firing a Bow while moving launches 2 extra high-velocity wind arrows; Bow Crits trigger Tailwind (+20% Move, +15% Evasion & Speed)")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var rp = player.GetModPlayer<RangerSetBonusPlayer>();
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();

            if (equippedCount >= 2)
            {
                rp.HasFeatheredGale2 = true;
                prog.BonusBowDamage += 0.20f;
                player.moveSpeed += 0.15f;
                prog.EvasionChance += 0.10f;
            }
            if (equippedCount >= 3)
            {
                rp.HasFeatheredGale3 = true;
            }
        }
    }

    public class FeatheredGaleHood : FeatheredGaleSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophyteHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ChlorophyteHelmet);
            Item.defense = 16;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().BonusBowDamage += 0.12f;
            player.GetCritChance(DamageClass.Ranged) += 8f;
        }
    }

    public class FeatheredGaleTunic : FeatheredGaleSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophytePlateMail;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ChlorophytePlateMail);
            Item.defense = 22;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetAttackSpeed(DamageClass.Ranged) += 0.12f;
            player.statLifeMax2 += 45;
        }
    }

    public class FeatheredGaleGreaves : FeatheredGaleSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ChlorophyteGreaves;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ChlorophyteGreaves);
            Item.defense = 16;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.18f;
            player.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f;
        }
    }

    #endregion

    #region Set 2 (Crossbow / Repeater): Harness of the Obsidian Arbalest

    public abstract class ObsidianArbalestSetPiece : AtlasSetItem
    {
        public override string SetId => "ObsidianArbalest";
        public override string SetTitle => "Harness of the Obsidian Arbalest";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<ObsidianArbalestHelm>(),
            ModContent.ItemType<ObsidianArbalestBrigandine>(),
            ModContent.ItemType<ObsidianArbalestGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+25% Crossbow & Repeater Damage, +18 Armor Penetration, and Bolts gain +2 Pierce"),
            (3, "Siege Crank: Every 3rd Crossbow shot fires a 3-bolt piercing salvo inflicting Ichor & Bleeding (+35% Final Dmg vs Bosses)")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var rp = player.GetModPlayer<RangerSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                rp.HasObsidianArbalest2 = true;
                player.GetArmorPenetration(DamageClass.Generic) += 18f;
            }
            if (equippedCount >= 3)
            {
                rp.HasObsidianArbalest3 = true;
            }
        }
    }

    public class ObsidianArbalestHelm : ObsidianArbalestSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FossilHelm;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.FossilHelm);
            Item.defense = 17;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetArmorPenetration(DamageClass.Generic) += 10f;
            player.GetCritChance(DamageClass.Ranged) += 10f;
        }
    }

    public class ObsidianArbalestBrigandine : ObsidianArbalestSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FossilShirt;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.FossilShirt);
            Item.defense = 24;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 22);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Ranged) += 0.14f;
            player.endurance += 0.08f;
        }
    }

    public class ObsidianArbalestGreaves : ObsidianArbalestSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FossilPants;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.FossilPants);
            Item.defense = 17;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetAttackSpeed(DamageClass.Ranged) += 0.12f;
            player.moveSpeed += 0.14f;
        }
    }

    #endregion

    #region Set 3 (Trapper): Rig of the Searing Crucible

    public abstract class SearingCrucibleSetPiece : AtlasSetItem
    {
        public override string SetId => "SearingCrucible";
        public override string SetTitle => "Rig of the Searing Crucible";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<SearingCrucibleMask>(),
            ModContent.ItemType<SearingCrucibleRig>(),
            ModContent.ItemType<SearingCrucibleBoots>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+35% Trap & Explosive Damage, +2 Extra Traps deployed per throw, and +15% Endurance"),
            (3, "Chain Detonation: 1.75x Trap throw speed, Traps detonate with Solar Cluster Firebombs, and +20% Evasion near armed traps")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var rp = player.GetModPlayer<RangerSetBonusPlayer>();
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();

            if (equippedCount >= 2)
            {
                rp.HasSearingCrucible2 = true;
                prog.ToolkitDamageMult += 0.35f;
                prog.Toolkit_ExtraTraps = true;
                player.endurance += 0.15f;
            }
            if (equippedCount >= 3)
            {
                rp.HasSearingCrucible3 = true;
                prog.Toolkit_TrapCluster = true;
            }
        }
    }

    public class SearingCrucibleMask : SearingCrucibleSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.NecroHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.NecroHelmet);
            Item.defense = 18;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Ranged) += 0.14f;
            player.statLifeMax2 += 40;
        }
    }

    public class SearingCrucibleRig : SearingCrucibleSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.NecroBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.NecroBreastplate);
            Item.defense = 24;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.15f;
            player.endurance += 0.08f;
        }
    }

    public class SearingCrucibleBoots : SearingCrucibleSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.NecroGreaves;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.NecroGreaves);
            Item.defense = 18;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.18f;
            player.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f;
        }
    }

    #endregion

    #region Set 4 (Marksman / Deadeye — Sniper Rifle & Heavy Precision): Mantle of the Pale Horizon

    public abstract class PaleHorizonSetPiece : AtlasSetItem
    {
        public override string SetId => "PaleHorizon";
        public override string SetTitle => "Mantle of the Pale Horizon";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<PaleHorizonScope>(),
            ModContent.ItemType<PaleHorizonCoat>(),
            ModContent.ItemType<PaleHorizonGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Ranged Crit Chance, +35% Ranged Crit Damage, and +25 Armor Penetration"),
            (3, "Deadeye's Patience: Builds up to 5 Focus stacks between shots (+20% Final Dmg/stack); at 5 stacks fires a guaranteed Crit Execution Round ignoring 50% Defense")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var rp = player.GetModPlayer<RangerSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                rp.HasPaleHorizon2 = true;
                player.GetCritChance(DamageClass.Ranged) += 20f;
                player.GetArmorPenetration(DamageClass.Generic) += 25f;
            }
            if (equippedCount >= 3)
            {
                rp.HasPaleHorizon3 = true;
            }
        }
    }

    public class PaleHorizonScope : PaleHorizonSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ShroomiteHeadgear;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ShroomiteHeadgear);
            Item.defense = 18;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 22);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Ranged) += 14f;
            player.scope = true;
        }
    }

    public class PaleHorizonCoat : PaleHorizonSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ShroomiteBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ShroomiteBreastplate);
            Item.defense = 25;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 28);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Ranged) += 0.16f;
            player.GetArmorPenetration(DamageClass.Generic) += 12f;
        }
    }

    public class PaleHorizonGreaves : PaleHorizonSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ShroomiteLeggings;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ShroomiteLeggings);
            Item.defense = 19;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 22);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.16f;
            player.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.10f;
        }
    }

    #endregion

    public class RangerSetsTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "rangersets";
        public override string Usage => "/rangersets [bow | crossbow | trap | marksman | all]";
        public override string Description => "Spawns the 4 Ranger Specialization armor sets (plus matching test weapons) for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "all";
            var src = caller.Player.GetSource_Misc("RangerSetsTest");

            if (arg is "bow" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FeatheredGaleHood>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FeatheredGaleTunic>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FeatheredGaleGreaves>());
                caller.Player.QuickSpawnItem(src, ItemID.Tsunami);
            }
            if (arg is "crossbow" or "repeater" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ObsidianArbalestHelm>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ObsidianArbalestBrigandine>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ObsidianArbalestGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<HeavensMandate>());
                caller.Player.QuickSpawnItem(src, ItemID.ChlorophyteShotbow);
            }
            if (arg is "trap" or "trapper" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SearingCrucibleMask>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SearingCrucibleRig>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SearingCrucibleBoots>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SolarClusterTrap>());
            }
            if (arg is "marksman" or "sniper" or "deadeye" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<PaleHorizonScope>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<PaleHorizonCoat>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<PaleHorizonGreaves>());
                caller.Player.QuickSpawnItem(src, ItemID.SniperRifle);
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<RailgunCore>());
            }

            caller.Reply($"Granted Ranger Specialization Set(s): {arg}!", Color.LightGreen);
        }
    }
}