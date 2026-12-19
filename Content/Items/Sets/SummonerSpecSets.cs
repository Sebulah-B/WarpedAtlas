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
    #region Summoner Specialization Runtime Engine

    public class LashBrandGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public int BrandStacks;
        public int BrandDecayTicks;

        public override void PostAI(NPC npc)
        {
            if (BrandDecayTicks > 0)
            {
                BrandDecayTicks--;
                if (BrandDecayTicks == 0) BrandStacks = 0;
            }
        }
    }

    public class SummonerSetBonusPlayer : ModPlayer
    {
        public bool HasEndlessHive2;
        public bool HasEndlessHive3;

        public bool HasMenagerie2;
        public bool HasMenagerie3;

        public bool HasLoneHarbinger2;
        public bool HasLoneHarbinger3;

        public bool HasSovereignLash2;
        public bool HasSovereignLash3;

        // Live Minion Census
        public int ActiveMinionCount { get; private set; }
        public float ActiveMinionSlotsUsed { get; private set; }
        public int UniqueMinionTypes { get; private set; }
        public bool IsPureSingleSpeciesSwarm => ActiveMinionCount >= 4 && UniqueMinionTypes == 1;

        // Runtime Combat Timers
        public int HiveHitCounter;
        public int MenagerieDebuffCursor;
        public int MenagerieBurstCooldown;
        private int _harbingerNovaTimer;
        private int _lastHarbingerIdentity = -1;
        public int LashCrackCooldown;

        public override void ResetEffects()
        {
            HasEndlessHive2 = HasEndlessHive3 = false;
            HasMenagerie2 = HasMenagerie3 = false;
            HasLoneHarbinger2 = HasLoneHarbinger3 = false;
            HasSovereignLash2 = HasSovereignLash3 = false;

            if (MenagerieBurstCooldown > 0) MenagerieBurstCooldown--;
            if (LashCrackCooldown > 0) LashCrackCooldown--;
        }

        public void RefreshMinionCensus()
        {
            int count = 0;
            float slots = 0f;
            HashSet<int> types = new();

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.minion && p.minionSlots > 0f)
                {
                    count++;
                    slots += p.minionSlots;
                    types.Add(p.type);
                }
            }

            ActiveMinionCount = count;
            ActiveMinionSlotsUsed = slots;
            UniqueMinionTypes = types.Count;
        }

        public override void PostUpdateEquips()
        {
            RefreshMinionCensus();
            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            // 1. Carapace of the Endless Hive (3/3): +5% Minion Attack Speed per active minion (up to +50%)
            if (HasEndlessHive3 && ActiveMinionCount > 0)
            {
                Player.GetAttackSpeed(DamageClass.Summon) += Math.Min(0.50f, ActiveMinionCount * 0.05f);
            }

            // 2. Vestments of the Menagerie (2/3): Stacking aura per unique active minion species
            if (HasMenagerie2 && UniqueMinionTypes > 0)
            {
                Player.GetDamage(DamageClass.Summon) += UniqueMinionTypes * 0.14f;
                Player.GetCritChance(DamageClass.Summon) += UniqueMinionTypes * 5f;
                Player.endurance += Math.Min(0.24f, UniqueMinionTypes * 0.03f);
                prog.MaxWard += UniqueMinionTypes * 20;
            }

            // 3. Regalia of the Solitary Harbinger (3/3): Excess minion slots add Crit & Attack Speed
            if (HasLoneHarbinger3)
            {
                int excess = Math.Max(0, Player.maxMinions - 1);
                Player.GetCritChance(DamageClass.Summon) += excess * 6f;
                Player.GetAttackSpeed(DamageClass.Summon) += excess * 0.12f;
            }

            // 4. Mail of the Sovereign Lash (3/3): Unused minion slots supercharge Whip-only / Melee Summoner
            if (HasSovereignLash3)
            {
                int unusedSlots = Math.Max(0, Player.maxMinions - (int)Math.Ceiling(ActiveMinionSlotsUsed));
                if (unusedSlots > 0)
                {
                    prog.BonusWhipDamage += unusedSlots * 0.18f;
                    Player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += unusedSlots * 0.06f;
                    Player.GetCritChance(DamageClass.Summon) += unusedSlots * 4f;
                }
            }
        }

        public override void PostUpdate()
        {
            if (!HasLoneHarbinger3 || Player.whoAmI != Main.myPlayer)
                return;

            // Enforce strictly 1 active minion while keeping Player.maxMinions intact for excess-slot scaling
            List<Projectile> activeMinions = new();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == Player.whoAmI && p.minion && p.minionSlots > 0f)
                {
                    activeMinions.Add(p);
                }
            }

            if (activeMinions.Count == 0)
            {
                _lastHarbingerIdentity = -1;
                return;
            }

            Projectile keeper = activeMinions[0];
            if (activeMinions.Count > 1)
            {
                // Prefer the newly summoned minion so swapping summon types feels effortless
                foreach (Projectile m in activeMinions)
                {
                    if (m.identity != _lastHarbingerIdentity)
                    {
                        keeper = m;
                        break;
                    }
                }
                foreach (Projectile m in activeMinions)
                {
                    if (m.whoAmI != keeper.whoAmI) m.Kill();
                }
            }

            _lastHarbingerIdentity = keeper.identity;

            // Subtle golden Harbinger halo around your lone champion
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(keeper.position, keeper.width, keeper.height, DustID.GoldFlame, 0f, -0.8f, 90, default, 1.3f);
                d.noGravity = true;
            }

            // Periodic 2-second Harbinger Shockwave Nova radiating from the lone minion
            _harbingerNovaTimer++;
            if (_harbingerNovaTimer >= 120)
            {
                bool enemyNearby = false;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.active && !n.friendly && n.lifeMax > 5 && !n.dontTakeDamage && Vector2.Distance(keeper.Center, n.Center) <= 230f)
                    {
                        enemyNearby = true;
                        break;
                    }
                }

                if (enemyNearby)
                {
                    _harbingerNovaTimer = 0;
                    SoundEngine.PlaySound(SoundID.Item14, keeper.Center);
                    int excess = Math.Max(0, Player.maxMinions - 1);
                    int novaDmg = (int)Player.GetDamage(DamageClass.Summon).ApplyTo(65 + excess * 42);

                    foreach (NPC n in Main.ActiveNPCs)
                    {
                        if (n.active && !n.friendly && n.lifeMax > 5 && !n.dontTakeDamage && Vector2.Distance(keeper.Center, n.Center) <= 230f)
                        {
                            n.SimpleStrikeNPC(novaDmg, n.Center.X >= keeper.Center.X ? 1 : -1, crit: Main.rand.NextFloat(100f) < Player.GetTotalCritChance(DamageClass.Summon));
                        }
                    }

                    for (int i = 0; i < 24; i++)
                    {
                        Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * 6.5f;
                        Dust d = Dust.NewDustPerfect(keeper.Center, DustID.GoldFlame, vel, 80, default, 1.7f);
                        d.noGravity = true;
                    }
                }
            }
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            bool isWhip = ProjectileID.Sets.IsAWhip[proj.type];
            bool isMinion = proj.minion || ProjectileID.Sets.MinionShot[proj.type];

            // MAIL OF THE SOVEREIGN LASH (2/3 & 3/3): Whip Ward Leech, Lash Crack Blast & 3-Stack Sovereign's Brand
            if (isWhip)
            {
                if (HasSovereignLash2)
                {
                    var prog = Player.GetModPlayer<AtlasProgressionPlayer>();
                    if (prog.MaxWard > 0)
                    {
                        float cap = prog.MaxWard * Math.Max(1f, prog.WardOvercapMultiplier);
                        prog.CurrentWard = Math.Min(cap, prog.CurrentWard + damageDone * 0.15f);
                    }
                }

                if (HasSovereignLash3)
                {
                    if (LashCrackCooldown <= 0)
                    {
                        LashCrackCooldown = 12;
                        int blastDmg = (int)(damageDone * 0.55f);
                        Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center, Vector2.Zero, ProjectileID.SolarWhipSwordExplosion, blastDmg, 4f, Player.whoAmI, 0f, 0.95f);
                    }

                    if (target.TryGetGlobalNPC(out LashBrandGlobalNPC brand))
                    {
                        brand.BrandStacks++;
                        brand.BrandDecayTicks = 240;

                        if (brand.BrandStacks >= 3)
                        {
                            brand.BrandStacks = 0;
                            SoundEngine.PlaySound(SoundID.Item74, target.Center);
                            CombatText.NewText(target.Hitbox, Color.Gold, "SOVEREIGN RUPTURE!", dramatic: true);
                            target.SimpleStrikeNPC((int)(damageDone * 1.60f), target.Center.X >= Player.Center.X ? 1 : -1, crit: true);
                        }
                    }
                }
                return;
            }

            if (!isMinion)
                return;

            // CARAPACE OF THE ENDLESS HIVE (3/3): Every 5th swarm hit in Swarm Resonance spawns 2 homing Bees
            if (HasEndlessHive3 && IsPureSingleSpeciesSwarm && proj.type != ProjectileID.Bee)
            {
                HiveHitCounter++;
                if (HiveHitCounter >= 5)
                {
                    HiveHitCounter = 0;
                    int beeDmg = Math.Max(15, (int)(damageDone * 0.55f));
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 vel = Main.rand.NextVector2CircularEdge(6f, 6f);
                        int b = Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center, vel, ProjectileID.Bee, beeDmg, 1f, Player.whoAmI);
                        if (b >= 0 && b < Main.maxProjectiles)
                        {
                            Main.projectile[b].DamageType = DamageClass.Summon;
                        }
                    }
                }
            }

            // VESTMENTS OF THE MENAGERIE (3/3): Full Menagerie rotating elemental debuffs + Primal Stampede burst
            if (HasMenagerie3 && UniqueMinionTypes >= 3)
            {
                int debuff = (MenagerieDebuffCursor++ % 4) switch
                {
                    0 => BuffID.OnFire3,
                    1 => BuffID.Frostburn,
                    2 => BuffID.Ichor,
                    _ => BuffID.ShadowFlame
                };
                target.AddBuff(debuff, 240);

                if (MenagerieBurstCooldown <= 0 && hit.Crit)
                {
                    MenagerieBurstCooldown = 40;
                    SoundEngine.PlaySound(SoundID.Item14, target.Center);
                    int burstDmg = (int)(damageDone * (0.40f + UniqueMinionTypes * 0.15f));
                    foreach (NPC other in Main.ActiveNPCs)
                    {
                        if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 165f)
                        {
                            other.SimpleStrikeNPC(burstDmg, other.Center.X >= target.Center.X ? 1 : -1);
                        }
                    }
                    for (int d = 0; d < 18; d++)
                    {
                        Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * d / 18f) * 5.5f;
                        Dust dust = Dust.NewDustPerfect(target.Center, DustID.JungleSpore, vel, 80, Color.LimeGreen, 1.5f);
                        dust.noGravity = true;
                    }
                }
            }
        }
    }

    public class SummonerSetGlobalProjectile : GlobalProjectile
    {
        public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (!projectile.friendly || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
                return;

            bool isMinion = projectile.minion || ProjectileID.Sets.MinionShot[projectile.type];
            if (!isMinion)
                return;

            Player owner = Main.player[projectile.owner];
            if (owner == null || !owner.active)
                return;

            var sp = owner.GetModPlayer<SummonerSetBonusPlayer>();

            // Endless Hive (3/3): Swarm Resonance (+25% Final Damage when fielding 4+ of the same minion type)
            if (sp.HasEndlessHive3 && sp.IsPureSingleSpeciesSwarm)
            {
                modifiers.FinalDamage *= 1.25f;
            }

            // Solitary Harbinger (3/3): +45% Final Minion Damage per excess Max Minion slot beyond 1
            if (sp.HasLoneHarbinger3)
            {
                int excess = Math.Max(0, owner.maxMinions - 1);
                if (excess > 0)
                {
                    modifiers.FinalDamage *= (1f + excess * 0.45f);
                }
            }
        }
    }

    #endregion

    #region Set 1 (Swarm): Carapace of the Endless Hive

    public abstract class EndlessHiveSetPiece : AtlasSetItem
    {
        public override string SetId => "EndlessHive";
        public override string SetTitle => "Carapace of the Endless Hive";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<EndlessHiveMask>(),
            ModContent.ItemType<EndlessHiveCarapace>(),
            ModContent.ItemType<EndlessHiveGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+2 Max Minions and +15% Minion Attack Speed"),
            (3, "Hive Mind Frenzy: +5% Minion Speed per active minion; fielding 4+ of the same minion grants +25% Final Dmg & homing Bee bursts")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SummonerSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasEndlessHive2 = true;
                player.maxMinions += 2;
                player.GetAttackSpeed(DamageClass.Summon) += 0.15f;
            }
            if (equippedCount >= 3)
            {
                sp.HasEndlessHive3 = true;
            }
        }
    }

    public class EndlessHiveMask : EndlessHiveSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpiderMask;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpiderMask);
            Item.defense = 14;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Summon) += 0.12f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 45;
        }
    }

    public class EndlessHiveCarapace : EndlessHiveSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpiderBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpiderBreastplate);
            Item.defense = 20;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.maxMinions += 1;
            player.GetAttackSpeed(DamageClass.Summon) += 0.10f;
        }
    }

    public class EndlessHiveGreaves : EndlessHiveSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpiderGreaves;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpiderGreaves);
            Item.defense = 15;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.15f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 45;
        }
    }

    #endregion

    #region Set 2 (Zoo / Diverse Summons): Vestments of the Menagerie

    public abstract class MenagerieSetPiece : AtlasSetItem
    {
        public override string SetId => "Menagerie";
        public override string SetTitle => "Vestments of the Menagerie";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<MenagerieMask>(),
            ModContent.ItemType<MenagerieGarb>(),
            ModContent.ItemType<MenageriePants>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+1 Max Minion; each unique active minion type grants +14% Summon Dmg, +5% Crit, +3% Endurance & +20 Max Ward"),
            (3, "Full Menagerie: With 3+ distinct minion types, hits rotate elemental debuffs (Hellfire/Frost/Ichor/Shadowflame) & trigger AoE Stampedes on Crit")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SummonerSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasMenagerie2 = true;
                player.maxMinions += 1;
            }
            if (equippedCount >= 3)
            {
                sp.HasMenagerie3 = true;
            }
        }
    }

    public class MenagerieMask : MenagerieSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TikiMask;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.TikiMask);
            Item.defense = 16;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.maxMinions += 1;
            player.GetCritChance(DamageClass.Summon) += 8f;
        }
    }

    public class MenagerieGarb : MenagerieSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TikiShirt;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.TikiShirt);
            Item.defense = 22;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.maxMinions += 1;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 60;
        }
    }

    public class MenageriePants : MenagerieSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TikiPants;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.TikiPants);
            Item.defense = 16;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.16f;
            player.statLifeMax2 += 40;
        }
    }

    #endregion

    #region Set 3 (Lone Harbinger): Regalia of the Solitary Harbinger

    public abstract class LoneHarbingerSetPiece : AtlasSetItem
    {
        public override string SetId => "LoneHarbinger";
        public override string SetTitle => "Regalia of the Solitary Harbinger";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<LoneHarbingerCrown>(),
            ModContent.ItemType<LoneHarbingerPlate>(),
            ModContent.ItemType<LoneHarbingerGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+2 Max Minions, +80 Max Spirit Ward, and +15% Endurance"),
            (3, "Solitary Champion: Caps active minions to 1; each excess Minion slot grants +45% Final Dmg, +6% Crit, +12% Speed & a 2s golden shockwave nova")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SummonerSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasLoneHarbinger2 = true;
                player.maxMinions += 2;
                player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 80;
                player.endurance += 0.15f;
            }
            if (equippedCount >= 3)
            {
                sp.HasLoneHarbinger3 = true;
            }
        }
    }

    public class LoneHarbingerCrown : LoneHarbingerSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.StardustHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.StardustHelmet);
            Item.defense = 18;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.maxMinions += 1;
            player.GetDamage(DamageClass.Summon) += 0.14f;
        }
    }

    public class LoneHarbingerPlate : LoneHarbingerSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.StardustBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.StardustBreastplate);
            Item.defense = 26;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 30);
        }

        public override void UpdateEquip(Player player)
        {
            player.maxMinions += 1;
            player.statLifeMax2 += 60;
        }
    }

    public class LoneHarbingerGreaves : LoneHarbingerSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.StardustLeggings;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.StardustLeggings);
            Item.defense = 18;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Summon) += 12f;
            player.moveSpeed += 0.16f;
        }
    }

    #endregion

    #region Set 4 (Whip / Melee Summoner): Mail of the Sovereign Lash

    public abstract class SovereignLashSetPiece : AtlasSetItem
    {
        public override string SetId => "SovereignLash";
        public override string SetTitle => "Mail of the Sovereign Lash";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<SovereignLashHelm>(),
            ModContent.ItemType<SovereignLashMail>(),
            ModContent.ItemType<SovereignLashGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+30% Whip Damage, +30% Whip Range, +15% Endurance; Whip hits restore 15% of damage dealt as Spirit Ward"),
            (3, "Sovereign's Lash: Each unused Minion Slot grants +18% Whip Dmg, +6% Whip Speed & +4% Crit; Whips erupt in AoE blasts & stack 3-hit Sovereign Ruptures")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SummonerSetBonusPlayer>();
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();

            if (equippedCount >= 2)
            {
                sp.HasSovereignLash2 = true;
                prog.BonusWhipDamage += 0.30f;
                player.whipRangeMultiplier += 0.30f;
                player.endurance += 0.15f;
            }
            if (equippedCount >= 3)
            {
                sp.HasSovereignLash3 = true;
            }
        }
    }

    public class SovereignLashHelm : SovereignLashSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpookyHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpookyHelmet);
            Item.defense = 20;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 22);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().BonusWhipDamage += 0.15f;
            player.maxMinions += 1;
        }
    }

    public class SovereignLashMail : SovereignLashSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpookyBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpookyBreastplate);
            Item.defense = 28;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 28);
        }

        public override void UpdateEquip(Player player)
        {
            player.statLifeMax2 += 70;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 90;
            player.maxMinions += 1;
        }
    }

    public class SovereignLashGreaves : SovereignLashSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpookyLeggings;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.SpookyLeggings);
            Item.defense = 22;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 22);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += 0.14f;
            player.moveSpeed += 0.18f;
        }
    }

    #endregion

    public class SummonerSetsTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "summonersets";
        public override string Usage => "/summonersets [swarm | zoo | harbinger | whip | all]";
        public override string Description => "Spawns the 4 Summoner Specialization armor sets (plus matching test weapons) for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "all";
            var src = caller.Player.GetSource_Misc("SummonerSetsTest");

            if (arg is "swarm" or "hive" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<EndlessHiveMask>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<EndlessHiveCarapace>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<EndlessHiveGreaves>());
                caller.Player.QuickSpawnItem(src, ItemID.OpticStaff);
            }
            if (arg is "zoo" or "menagerie" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MenagerieMask>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MenagerieGarb>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MenageriePants>());
                caller.Player.QuickSpawnItem(src, ItemID.ImpStaff);
                caller.Player.QuickSpawnItem(src, ItemID.SpiderStaff);
                caller.Player.QuickSpawnItem(src, ItemID.RavenStaff);
                caller.Player.QuickSpawnItem(src, ItemID.XenoStaff);
            }
            if (arg is "harbinger" or "lone" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<LoneHarbingerCrown>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<LoneHarbingerPlate>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<LoneHarbingerGreaves>());
                caller.Player.QuickSpawnItem(src, ItemID.EmpressBlade);
            }
            if (arg is "whip" or "lash" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignLashHelm>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignLashMail>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignLashGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<SovereignChain>());
                caller.Player.QuickSpawnItem(src, ItemID.RainbowWhip);
            }

            caller.Reply($"Granted Summoner Specialization Set(s): {arg}!", Color.MediumPurple);
        }
    }
}