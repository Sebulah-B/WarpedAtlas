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

namespace WarpedAtlas.Content.Items.Sets
{
    #region Specialization Classifier & Runtime Engine

    public static class SorcererSpecializationHelper
    {
        public static SorcererSpec? GetSpec(Item item)
        {
            if (item == null || item.IsAir || !item.DamageType.CountsAsClass(DamageClass.Magic))
                return null;

            if (item.ModItem is ISorcererSpecItem customSpec)
                return customSpec.Specialization;

            if (AtlasProgressionPlayer.IsSpellTome(item))
                return SorcererSpec.SpellTome;

            if (item.type == ItemID.ShadowFlameHexDoll
                || item.type == ItemID.SpiritFlame
                || item.type == ItemID.BatScepter
                || item.type == ItemID.ToxicFlask
                || item.type == ItemID.VenomStaff
                || item.type == ItemID.CrimsonRod
                || item.type == ItemID.ClingerStaff)
            {
                return SorcererSpec.EldritchCultist;
            }

            if (item.type == ItemID.LastPrism
                || item.type == ItemID.NebulaArcanum
                || item.type == ItemID.NebulaBlaze
                || item.type == ItemID.FairyQueenMagicItem
                || item.type == ItemID.LaserMachinegun
                || item.type == ItemID.SpaceGun
                || item.type == ItemID.MagicMissile
                || item.type == ItemID.RainbowRod)
            {
                return SorcererSpec.CelestialConduit;
            }

            if (Item.staff[item.type])
                return SorcererSpec.ArcaneStaff;

            return SorcererSpec.CelestialConduit;
        }
    }

    public class EldritchHexGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public int HexedTicks;

        public override void PostAI(NPC npc)
        {
            if (HexedTicks > 0)
            {
                HexedTicks--;
                if (Main.rand.NextBool(6))
                {
                    Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Shadowflame, 0f, -1.2f, 110, default, 1.15f);
                    d.noGravity = true;
                }
            }
        }

        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
        {
            if (HexedTicks > 0)
            {
                modifiers.FinalDamage *= 1.15f;
            }
        }

        public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
        {
            if (HexedTicks > 0)
            {
                modifiers.FinalDamage *= 0.85f;
            }
        }

        public override void OnKill(NPC npc)
        {
            if (HexedTicks <= 0 || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int killerIdx = npc.lastInteraction;
            if (killerIdx < 0 || killerIdx >= Main.maxPlayers)
                return;

            Player killer = Main.player[killerIdx];
            if (killer == null || !killer.active)
                return;

            var setPlayer = killer.GetModPlayer<SorcererSetBonusPlayer>();
            if (!setPlayer.HasMictlanChoir3)
                return;

            // Restore 15% Max Energy Shield & detonate a purple Void Burst
            var prog = killer.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.MaxEnergyShield > 0)
            {
                float restore = prog.MaxEnergyShield * 0.15f;
                prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + restore);
                CombatText.NewText(killer.Hitbox, Color.Cyan, $"+{(int)restore} ES", dramatic: false);
            }

            SoundEngine.PlaySound(SoundID.Item14, npc.Center);
            int burstDmg = Math.Max(45, (int)killer.GetDamage(DamageClass.Magic).ApplyTo(prog.MaxEnergyShield * 0.65f + 50f));
            foreach (NPC other in Main.ActiveNPCs)
            {
                if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && other.whoAmI != npc.whoAmI && Vector2.Distance(other.Center, npc.Center) <= 160f)
                {
                    other.SimpleStrikeNPC(burstDmg, other.Center.X >= npc.Center.X ? 1 : -1);
                }
            }

            for (int i = 0; i < 22; i++)
            {
                Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 22f) * Main.rand.NextFloat(3.5f, 7f);
                Dust d = Dust.NewDustPerfect(npc.Center, DustID.Shadowflame, vel, 90, default, 1.7f);
                d.noGravity = true;
            }
        }
    }

    public class SorcererSetBonusPlayer : ModPlayer
    {
        public bool HasForbiddenLibrary2;
        public bool HasForbiddenLibrary3;

        public bool HasAstralSpire2;
        public bool HasAstralSpire3;

        public bool HasMictlanChoir2;
        public bool HasMictlanChoir3;

        public bool HasFifthSun2;
        public bool HasFifthSun3;

        public int StationaryTicks { get; private set; }
        public bool IsSpireAnchored => HasAstralSpire3 && StationaryTicks >= 60;

        public int TomeEchoCooldown;
        public int EldritchWispCooldown;
        public int CelestialFlareCooldown;
        public bool AlternateFlankSide;

        public override void ResetEffects()
        {
            HasForbiddenLibrary2 = HasForbiddenLibrary3 = false;
            HasAstralSpire2 = HasAstralSpire3 = false;
            HasMictlanChoir2 = HasMictlanChoir3 = false;
            HasFifthSun2 = HasFifthSun3 = false;

            if (TomeEchoCooldown > 0) TomeEchoCooldown--;
            if (EldritchWispCooldown > 0) EldritchWispCooldown--;
            if (CelestialFlareCooldown > 0) CelestialFlareCooldown--;
        }

        public override void PostUpdate()
        {
            // Track 1-second stationary anchor for Regalia of the Astral Spire (3/3)
            if (HasAstralSpire3 && Player.velocity.LengthSquared() < 0.25f)
            {
                StationaryTicks = Math.Min(120, StationaryTicks + 1);
                if (IsSpireAnchored && Main.rand.NextBool(2))
                {
                    float angle = Main.GameUpdateCount * 0.14f + Main.rand.NextFloat(0f, MathHelper.TwoPi);
                    Vector2 ringPos = Player.Bottom + new Vector2((float)Math.Cos(angle) * 34f, -4f);
                    Dust d = Dust.NewDustPerfect(ringPos, DustID.Electric, new Vector2(0f, -1.6f), 90, Color.Cyan, 1.15f);
                    d.noGravity = true;
                }
            }
            else
            {
                StationaryTicks = 0;
            }

            // Mantle of the Fifth Sun (3/3): Full-Mana overflow converts into in-combat ES recharge
            if (HasFifthSun3 && Player.statMana >= Player.statManaMax2 && Player.statManaMax2 > 0)
            {
                var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.MaxEnergyShield > 0 && prog.CurrentEnergyShield < prog.MaxEnergyShield)
                {
                    float regenPerTick = Math.Max(0.25f, (Player.manaRegen + 15f) * 0.015f);
                    prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + regenPerTick);

                    if (Main.rand.NextBool(5))
                    {
                        Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.GoldFlame, 0f, -1.2f, 90, default, 1.15f);
                        d.noGravity = true;
                    }
                }
            }
        }

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {
            SorcererSpec? spec = SorcererSpecializationHelper.GetSpec(item);
            if (!spec.HasValue)
                return;

            if (spec == SorcererSpec.ArcaneStaff)
            {
                if (HasAstralSpire2) damage += 0.20f;
                if (IsSpireAnchored) damage += 0.35f;
            }
            else if (spec == SorcererSpec.EldritchCultist && HasMictlanChoir2)
            {
                damage += 0.20f;
            }
            else if (spec == SorcererSpec.CelestialConduit && HasFifthSun2)
            {
                damage += 0.15f;
            }
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI || !proj.DamageType.CountsAsClass(DamageClass.Magic))
                return;

            SorcererSpec? heldSpec = SorcererSpecializationHelper.GetSpec(Player.HeldItem);

            // Vestments of Mictlan's Choir (2/3): Eldritch hits inflict Hexed (-15% enemy dmg, +15% dmg taken)
            if (HasMictlanChoir2 && heldSpec == SorcererSpec.EldritchCultist && target.TryGetGlobalNPC(out EldritchHexGlobalNPC hex))
            {
                hex.HexedTicks = 300;
            }

            // Mantle of the Fifth Sun (3/3): Celestial Conduit Crits call down a Lunar Flare scaling with Max Mana
            if (HasFifthSun3 && heldSpec == SorcererSpec.CelestialConduit && hit.Crit && CelestialFlareCooldown <= 0 && proj.type != ProjectileID.LunarFlare)
            {
                CelestialFlareCooldown = 45;
                SoundEngine.PlaySound(SoundID.Item88, target.Center);

                Vector2 skyPos = new Vector2(target.Center.X + Main.rand.NextFloat(-120f, 120f), target.Center.Y - 560f);
                Vector2 aim = (target.Center - skyPos).SafeNormalize(Vector2.UnitY) * 20f;
                int flareDmg = Math.Max(damageDone, (int)(damageDone * (0.85f + Player.statManaMax2 * 0.002f)));

                Projectile.NewProjectile(
                    Player.GetSource_OnHit(target),
                    skyPos,
                    aim,
                    ProjectileID.LunarFlare,
                    flareDmg,
                    4f,
                    Player.whoAmI,
                    ai0: 0f,
                    ai1: target.Center.Y
                );
            }
        }
    }

    public class SorcererSetGlobalItem : GlobalItem
    {
        private static bool _spawningBonusCast;

        public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (_spawningBonusCast || player.whoAmI != Main.myPlayer)
                return base.Shoot(item, player, source, position, velocity, type, damage, knockback);

            SorcererSpec? spec = SorcererSpecializationHelper.GetSpec(item);
            if (!spec.HasValue)
                return base.Shoot(item, player, source, position, velocity, type, damage, knockback);

            var sp = player.GetModPlayer<SorcererSetBonusPlayer>();
            _spawningBonusCast = true;
            try
            {
                // 1. CODEX OF THE FORBIDDEN LIBRARY (3/3): 35% chance to echo a spell from a hotbar Spell Tome
                if (spec == SorcererSpec.SpellTome && sp.HasForbiddenLibrary3 && sp.TomeEchoCooldown <= 0 && Main.rand.NextFloat() < 0.35f)
                {
                    sp.TomeEchoCooldown = 14;
                    TriggerForbiddenLibraryEcho(player, source, item, position, velocity, type, damage, knockback);
                }

                // 2. REGALIA OF THE ASTRAL SPIRE (3/3): Anchored Staves fire an extra parallel flanking projectile
                if (spec == SorcererSpec.ArcaneStaff && sp.IsSpireAnchored && type > ProjectileID.None)
                {
                    Vector2 dir = velocity.SafeNormalize(new Vector2(player.direction, 0f));
                    Vector2 perp = new Vector2(-dir.Y, dir.X);
                    float side = sp.AlternateFlankSide ? 24f : -24f;
                    sp.AlternateFlankSide = !sp.AlternateFlankSide;

                    Vector2 flankPos = position + perp * side;
                    int p = Projectile.NewProjectile(source, flankPos, velocity, type, (int)(damage * 0.80f), knockback, player.whoAmI);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].DamageType = DamageClass.Magic;
                    }
                }

                // 3. VESTMENTS OF MICTLAN'S CHOIR (3/3): Sacrifice 5% Max ES to spawn 2 homing Void Wisps
                if (spec == SorcererSpec.EldritchCultist && sp.HasMictlanChoir3 && sp.EldritchWispCooldown <= 0)
                {
                    var prog = player.GetModPlayer<AtlasProgressionPlayer>();
                    float cost = prog.MaxEnergyShield * 0.05f;
                    if (cost > 0f && prog.CurrentEnergyShield >= cost)
                    {
                        sp.EldritchWispCooldown = 18;
                        prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - cost);
                        int wispDmg = (int)(damage * 0.72f);

                        for (int i = -1; i <= 1; i += 2)
                        {
                            Vector2 wispVel = velocity.SafeNormalize(Vector2.UnitX).RotatedBy(i * 0.45f) * 9.5f;
                            int w = Projectile.NewProjectile(source, player.Center + new Vector2(i * 18f, -14f), wispVel, ProjectileID.SpectreWrath, wispDmg, 2f, player.whoAmI);
                            if (w >= 0 && w < Main.maxProjectiles)
                            {
                                Main.projectile[w].DamageType = DamageClass.Magic;
                            }
                        }
                    }
                }
            }
            finally
            {
                _spawningBonusCast = false;
            }

            return base.Shoot(item, player, source, position, velocity, type, damage, knockback);
        }

        private static void TriggerForbiddenLibraryEcho(
            Player player,
            EntitySource_ItemUse_WithAmmo source,
            Item activeItem,
            Vector2 position,
            Vector2 velocity,
            int activeProjType,
            int activeDamage,
            float knockback)
        {
            List<Item> otherTomes = new();
            for (int slot = 0; slot < 10; slot++)
            {
                Item candidate = player.inventory[slot];
                if (candidate != null && !candidate.IsAir && candidate.type != activeItem.type && candidate.shoot > ProjectileID.None
                    && SorcererSpecializationHelper.GetSpec(candidate) == SorcererSpec.SpellTome)
                {
                    otherTomes.Add(candidate);
                }
            }

            if (otherTomes.Count > 0)
            {
                Item echoed = otherTomes[Main.rand.Next(otherTomes.Count)];
                float speed = Math.Max(10f, echoed.shootSpeed);
                Vector2 aim = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f)) * speed;
                int echoedDmg = (int)(Math.Max(activeDamage, (int)player.GetDamage(DamageClass.Magic).ApplyTo(echoed.damage)) * 0.85f);

                Vector2 spawnPos = echoed.shootSpeed <= 0.1f ? Main.MouseWorld : position;
                int p = Projectile.NewProjectile(source, spawnPos, aim, echoed.shoot, echoedDmg, knockback, player.whoAmI);
                if (p >= 0 && p < Main.maxProjectiles)
                {
                    Main.projectile[p].DamageType = DamageClass.Magic;
                }
            }
            else if (activeProjType > ProjectileID.None)
            {
                Vector2 echoVel = velocity.RotatedBy(Main.rand.NextBool() ? 0.10f : -0.10f);
                Projectile.NewProjectile(source, position, echoVel, activeProjType, (int)(activeDamage * 0.80f), knockback, player.whoAmI);
            }

            SoundEngine.PlaySound(SoundID.Item8, player.Center);
            for (int d = 0; d < 8; d++)
            {
                Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.PurpleTorch, 0f, -1.5f, 90, default, 1.25f);
                dust.noGravity = true;
            }
        }
    }

    public class SorcererSetGlobalProjectile : GlobalProjectile
    {
        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (!projectile.friendly || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
                return;

            if (!projectile.DamageType.CountsAsClass(DamageClass.Magic))
                return;

            Player owner = Main.player[projectile.owner];
            if (owner == null || !owner.active)
                return;

            var sp = owner.GetModPlayer<SorcererSetBonusPlayer>();
            if (sp.HasForbiddenLibrary2 && SorcererSpecializationHelper.GetSpec(owner.HeldItem) == SorcererSpec.SpellTome && projectile.penetrate > 0)
            {
                projectile.penetrate += 2;
            }
        }
    }

    #endregion

    #region Set 1 (Spell Tome): Codex of the Forbidden Library

    public abstract class ForbiddenLibrarySetPiece : AtlasSetItem
    {
        public override string SetId => "ForbiddenLibrary";
        public override string SetTitle => "Codex of the Forbidden Library";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<ForbiddenLibraryHat>(),
            ModContent.ItemType<ForbiddenLibraryRobe>(),
            ModContent.ItemType<ForbiddenLibraryTrousers>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+25% Spell Tome Damage, -15% Mana Cost, and Spell Tome projectiles gain +2 Pierce"),
            (3, "Living Grimoire: 35% chance on Spell Tome cast to echo a free spell from another Spell Tome on your hotbar")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SorcererSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasForbiddenLibrary2 = true;
                player.GetModPlayer<AtlasProgressionPlayer>().BonusTomeDamage += 0.25f;
                player.manaCost -= 0.15f;
            }
            if (equippedCount >= 3)
            {
                sp.HasForbiddenLibrary3 = true;
            }
        }
    }

    public class ForbiddenLibraryHat : ForbiddenLibrarySetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.WizardHat;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.WizardHat);
            Item.defense = 14;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().BonusTomeDamage += 0.12f;
            player.statManaMax2 += 40;
        }
    }

    public class ForbiddenLibraryRobe : ForbiddenLibrarySetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ApprenticeRobe;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ApprenticeRobe);
            Item.defense = 20;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetAttackSpeed(DamageClass.Magic) += 0.12f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 70;
        }
    }

    public class ForbiddenLibraryTrousers : ForbiddenLibrarySetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ApprenticeTrousers;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ApprenticeTrousers);
            Item.defense = 16;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Magic) += 10f;
            player.moveSpeed += 0.14f;
        }
    }

    #endregion

    #region Set 2 (Arcane Staff): Regalia of the Astral Spire

    public abstract class AstralSpireSetPiece : AtlasSetItem
    {
        public override string SetId => "AstralSpire";
        public override string SetTitle => "Regalia of the Astral Spire";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<AstralSpireMask>(),
            ModContent.ItemType<AstralSpireRobe>(),
            ModContent.ItemType<AstralSpirePants>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Arcane Staff Damage, +15 Armor Penetration, and +80 Max Energy Shield"),
            (3, "Standing still for 1s anchors an Astral Spire (+35% Staff Damage, +25 Armor Pen, +20% Endurance & extra parallel shot)")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SorcererSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasAstralSpire2 = true;
                player.GetArmorPenetration(DamageClass.Generic) += 15f;
                player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 80;
            }
            if (equippedCount >= 3)
            {
                sp.HasAstralSpire3 = true;
                if (sp.IsSpireAnchored)
                {
                    player.GetArmorPenetration(DamageClass.Generic) += 25f;
                    player.endurance += 0.20f;
                }
            }
        }
    }

    public class AstralSpireMask : AstralSpireSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpectreMask;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpectreMask);
            Item.defense = 18;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Magic) += 0.12f;
            player.GetArmorPenetration(DamageClass.Generic) += 10f;
        }
    }

    public class AstralSpireRobe : AstralSpireSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpectreRobe;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpectreRobe);
            Item.defense = 24;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 95;
            player.endurance += 0.08f;
        }
    }

    public class AstralSpirePants : AstralSpireSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpectrePants;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpectrePants);
            Item.defense = 18;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.statManaMax2 += 60;
            player.GetCritChance(DamageClass.Magic) += 8f;
        }
    }

    #endregion

    #region Set 3 (Eldritch / Cultist): Vestments of Mictlan's Choir

    public abstract class MictlanChoirSetPiece : AtlasSetItem
    {
        public override string SetId => "MictlanChoir";
        public override string SetTitle => "Vestments of Mictlan's Choir";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<MictlanChoirHood>(),
            ModContent.ItemType<MictlanChoirVestment>(),
            ModContent.ItemType<MictlanChoirGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Eldritch Damage, +120 Max Energy Shield; Eldritch hits inflict Hexed (-15% enemy dmg, +15% dmg taken)"),
            (3, "Casting Eldritch spells sacrifices 5% Max ES to spawn 2 homing Void Wisps; slaying Hexed foes restores 15% ES & erupts in Void")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SorcererSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasMictlanChoir2 = true;
                player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 120;
            }
            if (equippedCount >= 3)
            {
                sp.HasMictlanChoir3 = true;
            }
        }
    }

    public class MictlanChoirHood : MictlanChoirSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ObsidianHelm;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ObsidianHelm);
            Item.defense = 16;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 85;
            player.GetCritChance(DamageClass.Magic) += 10f;
        }
    }

    public class MictlanChoirVestment : MictlanChoirSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ObsidianShirt;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ObsidianShirt);
            Item.defense = 22;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 26);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 110;
            player.GetDamage(DamageClass.Magic) += 0.14f;
        }
    }

    public class MictlanChoirGreaves : MictlanChoirSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.ObsidianPants;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.ObsidianPants);
            Item.defense = 16;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f;
            player.moveSpeed += 0.15f;
        }
    }

    #endregion

    #region Set 4 (Celestial Conduit): Mantle of the Fifth Sun

    public abstract class FifthSunSetPiece : AtlasSetItem
    {
        public override string SetId => "FifthSun";
        public override string SetTitle => "Mantle of the Fifth Sun";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<FifthSunCrown>(),
            ModContent.ItemType<FifthSunMantle>(),
            ModContent.ItemType<FifthSunLeggings>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+100 Max Mana, +15% Celestial Conduit Damage, +15% Magic Crit Chance, and +100 Max Energy Shield"),
            (3, "Solar Overflow: Full-Mana regen recharges Energy Shield in combat; Celestial Crits call down a Lunar Flare scaling with Max Mana")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SorcererSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasFifthSun2 = true;
                player.statManaMax2 += 100;
                player.GetCritChance(DamageClass.Magic) += 15f;
                player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 100;
            }
            if (equippedCount >= 3)
            {
                sp.HasFifthSun3 = true;
            }
        }
    }

    public class FifthSunCrown : FifthSunSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.NebulaHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.NebulaHelmet);
            Item.defense = 20;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.statManaMax2 += 60;
            player.manaRegen += 6;
        }
    }

    public class FifthSunMantle : FifthSunSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.NebulaBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.NebulaBreastplate);
            Item.defense = 26;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 30);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Magic) += 0.16f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 100;
        }
    }

    public class FifthSunLeggings : FifthSunSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.NebulaLeggings;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.NebulaLeggings);
            Item.defense = 20;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Magic) += 10f;
            player.moveSpeed += 0.16f;
        }
    }

    #endregion

    public class SorcererSetsTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "sorcsets";
        public override string Usage => "/sorcsets [tome | staff | eldritch | celestial | all]";
        public override string Description => "Spawns the 4 Sorcerer Specialization armor sets (plus matching test weapons) for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "all";
            var src = caller.Player.GetSource_Misc("SorcSetsTest");

            if (arg is "tome" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ForbiddenLibraryHat>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ForbiddenLibraryRobe>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ForbiddenLibraryTrousers>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<PyromancersBrand>());
                caller.Player.QuickSpawnItem(src, ItemID.RazorbladeTyphoon);
            }
            if (arg is "staff" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AstralSpireMask>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AstralSpireRobe>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<AstralSpirePants>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<GeodeChanneler>());
            }
            if (arg is "eldritch" or "cultist" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MictlanChoirHood>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MictlanChoirVestment>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MictlanChoirGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<VoidBlight>());
            }
            if (arg is "celestial" or "conduit" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FifthSunCrown>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FifthSunMantle>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<FifthSunLeggings>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SeraphsGaze>());
            }

            caller.Reply($"Granted Sorcerer Specialization Set(s): {arg}!", Color.Cyan);
        }
    }
}