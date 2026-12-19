using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;

namespace WarpedAtlas.Content.Items.Sets
{
    #region Runtime Set Handler (Oath of the Twin Orders & Immortal King)

    public class BarbarianMightySetPlayer : ModPlayer
    {
        public bool HasTwinOrders2;
        public bool HasImmortalKing2;
        public bool HasImmortalKing3;
        public bool HasImmortalKing4;

        private int _twinOrdersRageTimer;
        private int _twinOrdersWhirlwindCounter;
        private int _bloodfangHealCooldown;
        private int _ikEchoCounter;

        public override void ResetEffects()
        {
            HasTwinOrders2 = false;
            HasImmortalKing2 = HasImmortalKing3 = HasImmortalKing4 = false;

            if (_bloodfangHealCooldown > 0) _bloodfangHealCooldown--;
        }

        public override void PostUpdate()
        {
            if (HasTwinOrders2)
            {
                if (++_twinOrdersRageTimer >= 90) // +1 Rage every 1.5s
                {
                    _twinOrdersRageTimer = 0;
                    Player.GetModPlayer<BarbarianPassivePlayer>().GainRage(1);
                }
            }
            else
            {
                _twinOrdersRageTimer = 0;
            }
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (item.DamageType == ModContent.GetInstance<BarbarianDamageClass>())
                ApplyImmortalKing4Modifiers(ref modifiers);
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.DamageType == ModContent.GetInstance<BarbarianDamageClass>())
                ApplyImmortalKing4Modifiers(ref modifiers);
        }

        private void ApplyImmortalKing4Modifiers(ref NPC.HitModifiers modifiers)
        {
            if (!HasImmortalKing4)
                return;

            var bp = Player.GetModPlayer<BarbarianPassivePlayer>();
            if (bp.ExertedCharges > 0 || bp.RageStacks >= bp.MaxRageStacks)
            {
                modifiers.FinalDamage *= 1.35f;
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (item.DamageType == ModContent.GetInstance<BarbarianDamageClass>())
                TriggerSetOnHit(target, hit, damageDone, item.type);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (proj.DamageType == ModContent.GetInstance<BarbarianDamageClass>()
                && proj.type != ModContent.ProjectileType<BarbarianAncestralEchoProj>()
                && proj.type != ModContent.ProjectileType<BarbarianEarthshatterProj>())
            {
                int weaponType = proj.type == ModContent.ProjectileType<MightyWeaponSwingProjectile>() ? (int)proj.ai[1] : Player.HeldItem.type;
                TriggerSetOnHit(target, hit, damageDone, weaponType);
            }
        }

        private void TriggerSetOnHit(NPC target, NPC.HitInfo hit, int damageDone, int activeWeaponType)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            var bp = Player.GetModPlayer<BarbarianPassivePlayer>();

            // Ocelotl's Bloodfang innate: Crits restore 2% Max Life (1s CD)
            if (activeWeaponType == ModContent.ItemType<OcelotlBloodfang>() && hit.Crit && _bloodfangHealCooldown <= 0)
            {
                _bloodfangHealCooldown = 60;
                int heal = Math.Max(6, (int)(Player.statLifeMax2 * 0.02f));
                Player.statLife = Math.Min(Player.statLifeMax2, Player.statLife + heal);
                Player.HealEffect(heal);
            }

            // Oath of the Twin Orders (2/2): Every 4th hit unleashes a 170px Whirlwind of Blades burst
            if (HasTwinOrders2 && ++_twinOrdersWhirlwindCounter >= 4)
            {
                _twinOrdersWhirlwindCounter = 0;
                SoundEngine.PlaySound(SoundID.Item71, Player.Center);
                int spinDmg = (int)(damageDone * 0.90f);

                foreach (NPC other in Main.ActiveNPCs)
                {
                    if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(Player.Center, other.Center) <= 170f)
                    {
                        other.SimpleStrikeNPC(spinDmg, other.Center.X >= Player.Center.X ? 1 : -1, crit: hit.Crit);
                    }
                }

                for (int i = 0; i < 18; i++)
                {
                    Vector2 vel = (MathHelper.TwoPi * i / 18f).ToRotationVector2() * 6f;
                    Dust d = Dust.NewDustPerfect(Player.Center, DustID.Blood, vel, 80, default, 1.5f);
                    d.noGravity = true;
                }
            }

            // Immortal King's Call (3/4): Every 3rd Barbarian hit spawns an Ancestral Echo (65% dmg) + 1 Rage
            if (HasImmortalKing3 && ++_ikEchoCounter >= 3)
            {
                _ikEchoCounter = 0;
                bp.GainRage(1);
                Projectile.NewProjectile(
                    Player.GetSource_OnHit(target),
                    target.Center,
                    Vector2.Zero,
                    ModContent.ProjectileType<BarbarianAncestralEchoProj>(),
                    Math.Max(15, (int)(damageDone * 0.65f)),
                    4f,
                    Player.whoAmI,
                    ai0: target.whoAmI
                );
            }
        }
    }

    #endregion

    #region Paired Mighty Weapon Set: Oath of the Twin Orders (2 Pieces)

    public abstract class TwinOrdersOathSetPiece : AtlasSetItem, IMightyWeapon
    {
        public override string SetId => "TwinOrdersOath";
        public override string SetTitle => "Oath of the Twin Orders";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<OcelotlBloodfang>(),
            ModContent.ItemType<CuauhtliSunVow>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "Generates +1 Rage every 1.5s; while swinging, gain +20% Attack Speed, +30% Move Speed, and unleash a Whirlwind of Blades every 4th hit")
        };

        public override void SetDefaults()
        {
            MightyWeaponHelper.ApplyDefaults(Item);
            Item.width = 48;
            Item.height = 48;
            Item.useTime = 16;
            Item.useAnimation = 16;
            Item.knockBack = 5f;
            Item.crit = 12;
            Item.scale = 1.0f; // Crisp 1:1 native pixel scale for custom 2x sprites
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override bool CanEquipAccessory(Player player, int slot, bool modded)
            => MightyWeaponHelper.CanEquipOffhand(slot, modded);

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
            => MightyWeaponHelper.ShootDualWield(Item, player, source, type, damage, knockback);

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            if (equippedCount >= 2)
            {
                player.GetModPlayer<BarbarianMightySetPlayer>().HasTwinOrders2 = true;
                if (player.itemAnimation > 0)
                {
                    player.GetAttackSpeed<BarbarianDamageClass>() += 0.20f;
                    player.moveSpeed += 0.30f;
                }
            }
        }
    }

    public class OcelotlBloodfang : TwinOrdersOathSetPiece
    {
        public override string Texture => "WarpedAtlas/Content/Assets/OcelotlBloodfang";

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.width = 64;
            Item.height = 64;
            Item.damage = 114;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "OcelotlBlood", "[Mighty Weapon] Critical Strikes with this blade restore 2% Max Life (1s CD).") { OverrideColor = new Color(255, 130, 120) });
            base.ModifyTooltips(tooltips);
        }
    }

    public class CuauhtliSunVow : TwinOrdersOathSetPiece
    {
        public override string Texture => "WarpedAtlas/Content/Assets/CuauhtliSunVow";

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.damage = 118;
        }

        public override void HoldItem(Player player) => player.GetArmorPenetration(DamageClass.Generic) += 12f;
        public override void UpdateAccessory(Player player, bool hideVisual) => player.GetArmorPenetration(DamageClass.Generic) += 12f;

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "CuauhtliVow", "[Mighty Weapon] +12 Armor Penetration while held or in Mighty Off-Hand.") { OverrideColor = new Color(255, 215, 130) });
            base.ModifyTooltips(tooltips);
        }
    }

    #endregion

    #region Barbarian Gear Set: Immortal King's Call (4 Pieces: Armor + Boulder Breaker Maul)

    public abstract class ImmortalKingSetPiece : AtlasSetItem
    {
        public override string SetId => "ImmortalKing";
        public override string SetTitle => "Immortal King's Call";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<ImmortalKingTriumph>(),
            ModContent.ItemType<ImmortalKingEternalReign>(),
            ModContent.ItemType<ImmortalKingStride>(),
            ModContent.ItemType<ImmortalKingBoulderBreaker>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Barbarian Damage, +2 Max Rage Stacks, and +10% Endurance"),
            (3, "Every 3rd Barbarian hit summons an Ancestral Echo (65% dmg) & grants +1 Rage; at Max Rage gain +25% Attack Speed & +15% Move Speed"),
            (4, "+35% Final Barbarian Damage while Exerted or at Max Rage; Boulder Breaker Earthshatter erupts twin Ancestral Shockwaves")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<BarbarianMightySetPlayer>();
            var bp = player.GetModPlayer<BarbarianPassivePlayer>();

            if (equippedCount >= 2)
            {
                sp.HasImmortalKing2 = true;
                player.GetDamage<BarbarianDamageClass>() += 0.20f;
                bp.BonusMaxRage += 2;
                player.endurance += 0.10f;
            }
            if (equippedCount >= 3)
            {
                sp.HasImmortalKing3 = true;
                if (bp.RageStacks >= bp.MaxRageStacks)
                {
                    player.GetAttackSpeed<BarbarianDamageClass>() += 0.25f;
                    player.moveSpeed += 0.15f;
                }
            }
            if (equippedCount >= 4)
            {
                sp.HasImmortalKing4 = true;
            }
        }
    }

    public class ImmortalKingTriumph : ImmortalKingSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.VikingHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.VikingHelmet);
            Item.defense = 20;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage<BarbarianDamageClass>() += 0.12f;
            player.GetCritChance<BarbarianDamageClass>() += 10f;
        }
    }

    public class ImmortalKingEternalReign : ImmortalKingSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MoltenBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.MoltenBreastplate);
            Item.defense = 28;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 26);
        }

        public override void UpdateEquip(Player player)
        {
            player.statLifeMax2 += 70;
            player.endurance += 0.08f;
            player.GetAttackSpeed<BarbarianDamageClass>() += 0.10f;
        }
    }

    public class ImmortalKingStride : ImmortalKingSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MoltenGreaves;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.MoltenGreaves);
            Item.defense = 20;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.18f;
            player.GetArmorPenetration(DamageClass.Generic) += 14f;
        }
    }

    public class ImmortalKingBoulderBreaker : ImmortalKingSetPiece, IBarbarianWeapon
    {
        public BarbarianWeaponKind WeaponKind => BarbarianWeaponKind.Mace;
        // Change to "WarpedAtlas/Content/Assets/ImmortalKingBoulderBreaker" once saved in Content/Assets/
        public override string Texture => "WarpedAtlas/Content/Assets/ImmortalKingBoulderBreaker";

        private bool _slamApexFired;
        private bool _hitstopFired;

        public override bool AltFunctionUse(Player player) => true;

        public override void SetDefaults()
        {
            Item.width = 64;
            Item.height = 64;
            Item.damage = 340;
            Item.DamageType = ModContent.GetInstance<BarbarianDamageClass>();
            Item.useTime = 42;
            Item.useAnimation = 42;
            Item.reuseDelay = 12;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 15f;
            Item.crit = 16;
            Item.scale = 1.25f;
            Item.autoReuse = true;
            Item.useTurn = false;
            Item.UseSound = SoundID.Item1;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 28);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                var bp = player.GetModPlayer<BarbarianPassivePlayer>();
                if (bp.EarthshatterCooldown > 0)
                    return false;

                bool spentRage = bp.TrySpendRage(3);
                bool has4Pc = player.GetModPlayer<BarbarianMightySetPlayer>().HasImmortalKing4;
                bp.EarthshatterCooldown = spentRage ? 50 : 100;

                int dir = Main.MouseWorld.X >= player.Center.X ? 1 : -1;
                player.direction = dir;
                player.velocity = new Vector2(dir * 8.5f, -5.5f);
                SoundEngine.PlaySound(SoundID.Item14, player.Center);

                if (Main.myPlayer == player.whoAmI)
                {
                    Main.instance.CameraModifiers.Add(new PunchCameraModifier(player.Center, new Vector2(0f, 1f), 7f, 6f, 12, 900f, "IKBoulderBreaker"));
                    int slamDmg = (int)(player.GetWeaponDamage(Item) * (spentRage ? 1.50f : 1.05f) * (1f + bp.BonusSlamDamage));

                    Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Bottom, new Vector2(dir * 11f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), slamDmg, 8f, player.whoAmI);
                    if (spentRage || has4Pc)
                    {
                        Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Bottom, new Vector2(-dir * 10f, 0f), ModContent.ProjectileType<BarbarianEarthshatterProj>(), (int)(slamDmg * 0.85f), 7f, player.whoAmI);
                    }

                    if (bp.KS_TectonicChain) bp.DetonateAllFissures(player.Center, 300f);
                    if (bp.KS_SeismicFissures)
                        Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.Bottom + new Vector2(dir * 42f, -10f), Vector2.Zero, ModContent.ProjectileType<BarbarianFissureProj>(), (int)(slamDmg * 0.45f), 2f, player.whoAmI);
                }
                return true;
            }
            return base.CanUseItem(player);
        }

        public override void UseStyle(Player player, Rectangle heldItemFrame)
        {
            if (player.itemAnimation == player.itemAnimationMax)
            {
                _slamApexFired = false;
                _hitstopFired = false;
            }

            float progress = player.itemAnimationMax > 0 ? 1f - (player.itemAnimation / (float)player.itemAnimationMax) : 0f;
            float baseAngle;
            if (progress < 0.42f)
            {
                float t = progress / 0.42f;
                baseAngle = MathHelper.Lerp(-1.90f, -2.35f, 1f - (1f - t) * (1f - t));
            }
            else if (progress < 0.72f)
            {
                float t = (progress - 0.42f) / 0.30f;
                baseAngle = MathHelper.Lerp(-2.35f, 1.45f, t * t * t);
            }
            else
            {
                if (!_slamApexFired)
                {
                    _slamApexFired = true;
                    SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.65f }, player.Bottom);
                }
                baseAngle = 1.45f;
            }

            player.itemRotation = baseAngle * player.direction * player.gravDir;
            player.itemLocation = player.MountedCenter + new Vector2(-5f * player.direction, -2f * player.gravDir);
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!_hitstopFired)
            {
                _hitstopFired = true;
                player.itemAnimation += 4;
                player.itemTime += 4;
                if (Main.myPlayer == player.whoAmI)
                {
                    Main.instance.CameraModifiers.Add(new PunchCameraModifier(target.Center, new Vector2(player.direction, 0.35f), hit.Crit ? 9f : 6f, 8f, 12, 950f, "IKBoulderBreakerHit"));
                }
            }
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "IKMaul", "[Immortal King 2H Maul] Right-Click: Earthshatter Slam (Twin waves always active with 4pc).") { OverrideColor = new Color(255, 200, 110) });
            base.ModifyTooltips(tooltips);
        }
    }

    #endregion

    public class MightySetsTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "mightysets";
        public override string Usage => "/mightysets";
        public override string Description => "Grants Oathkeeper, Oath of the Twin Orders, and Immortal King's Call for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var src = caller.Player.GetSource_Misc("MightySetsTest");
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<Uniques.Oathkeeper>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<OcelotlBloodfang>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<CuauhtliSunVow>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<ImmortalKingTriumph>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<ImmortalKingEternalReign>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<ImmortalKingStride>());
            caller.Player.QuickSpawnItem(src, ModContent.ItemType<ImmortalKingBoulderBreaker>());
            caller.Reply("Granted Oathkeeper, Oath of the Twin Orders, and Immortal King's Call!", Color.OrangeRed);
        }
    }
}