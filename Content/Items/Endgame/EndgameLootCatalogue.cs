using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.Items.Endgame
{
    #region Set Identifiers & Item Level Global

    public static class EndgameSetIds
    {
        public const string None = "";
        public const string SunForged = "SunForged";               // Lihzahrd Temple Set
        public const string ColosseumChampion = "ColosseumChampion"; // Blood & Glory Set
        public const string WarForged = "WarForged";               // Boss Rush Set
    }

    public interface IEndgameSetPiece
    {
        string SetId { get; }
    }

    public class EndgameItemGlobal : GlobalItem
    {
        public override bool InstancePerEntity => true;

        public int ItemLevel { get; set; } = 0;

        public float GetItemLevelDamageBonus()
        {
            if (ItemLevel <= 26)
                return 0f;

            // Smooth endgame scaling: +1% damage per 2 iLvl above 26 (up to +120%)
            return Math.Min(1.20f, (ItemLevel - 26) * 0.005f);
        }

        public int GetItemLevelDefenseBonus()
        {
            if (ItemLevel <= 26)
                return 0;

            return Math.Clamp((ItemLevel - 26) / 6, 0, 28);
        }

        public override void OnSpawn(Item item, IEntitySource source)
        {
            if (ItemLevel > 0)
                return;

            bool inEndgame = BaseDungeonSubworld.ActiveProfile != null || EndgameRunManager.IsEndgameActive;
            if (!inEndgame)
                return;

            // Stamp weapons, armor, accessories, and WarpedAtlas endgame items with current zone iLvl
            bool isGear = item.damage > 0 || item.defense > 0 || item.accessory || item.ModItem is IEndgameSetPiece;
            if (isGear)
            {
                ItemLevel = EndgameRunManager.CurrentItemLevel;
            }
        }

        public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
        {
            float bonus = GetItemLevelDamageBonus();
            if (bonus > 0f)
            {
                damage += bonus;
            }
        }

        public override void UpdateEquip(Item item, Player player)
        {
            if (item.defense > 0)
            {
                player.statDefense += GetItemLevelDefenseBonus();
            }
        }

        public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
        {
            if (ItemLevel > 0)
            {
                int tierBadge = Math.Max(1, (ItemLevel - 20) / 6);
                string extra = item.damage > 0
                    ? $" (+{(int)Math.Round(GetItemLevelDamageBonus() * 100f)}% Base Power)"
                    : (item.defense > 0 ? $" (+{GetItemLevelDefenseBonus()} Def)" : "");

                tooltips.Add(new TooltipLine(Mod, "EndgameItemLevel", $"Item Level {ItemLevel} [Tier {tierBadge}]{extra}")
                {
                    OverrideColor = ItemLevel >= 90 ? new Color(255, 175, 65) : new Color(115, 215, 255)
                });
            }

            if (item.ModItem is IEndgameSetPiece setPiece && !string.IsNullOrEmpty(setPiece.SetId))
            {
                Player local = Main.LocalPlayer;
                int equipped = local != null && local.active
                    ? local.GetModPlayer<AtlasSetBonusPlayer>().GetEquippedCount(setPiece.SetId)
                    : 0;

                AppendSetTooltips(tooltips, setPiece.SetId, equipped);
            }
        }

        private void AppendSetTooltips(List<TooltipLine> tooltips, string setId, int equipped)
        {
            Color activeColor = new Color(115, 245, 145);
            Color inactiveColor = new Color(130, 130, 145);
            Color headerColor = new Color(255, 215, 90);

            switch (setId)
            {
                case EndgameSetIds.SunForged:
                    tooltips.Add(new TooltipLine(Mod, "SetHeader", $"Sun-Forged Regalia ({equipped}/3) [Lihzahrd Temple]") { OverrideColor = headerColor });
                    tooltips.Add(new TooltipLine(Mod, "Set2", "(2) +25% Max Energy Shield & Spirit Ward; kills on Magic/Rare foes restore 15% ES & Ward")
                    { OverrideColor = equipped >= 2 ? activeColor : inactiveColor });
                    tooltips.Add(new TooltipLine(Mod, "Set3", "(3) Critical hits call down a Solar Pillar scaling with Armor Penetration (1.5s CD)")
                    { OverrideColor = equipped >= 3 ? activeColor : inactiveColor });
                    break;

                case EndgameSetIds.ColosseumChampion:
                    tooltips.Add(new TooltipLine(Mod, "SetHeader", $"Champion's Sand-Worn Plate ({equipped}/3) [Colosseum]") { OverrideColor = headerColor });
                    tooltips.Add(new TooltipLine(Mod, "Set2", "(2) +15% Evasion & +12% Endurance while an enemy is within 280px")
                    { OverrideColor = equipped >= 2 ? activeColor : inactiveColor });
                    tooltips.Add(new TooltipLine(Mod, "Set3", "(3) Kills trigger Bloodlust (+25% Attack Speed, +20% Move Speed for 5s)")
                    { OverrideColor = equipped >= 3 ? activeColor : inactiveColor });
                    break;

                case EndgameSetIds.WarForged:
                    tooltips.Add(new TooltipLine(Mod, "SetHeader", $"War-Forged Colossus ({equipped}/3) [Boss Rush]") { OverrideColor = headerColor });
                    tooltips.Add(new TooltipLine(Mod, "Set2", "(2) +30% Damage against Bosses & Rogue Exiles; Knockback Immunity")
                    { OverrideColor = equipped >= 2 ? activeColor : inactiveColor });
                    tooltips.Add(new TooltipLine(Mod, "Set3", "(3) Hits exceeding 25% Max Life trigger Colossus Aegis (2s Barrier, 20s CD)")
                    { OverrideColor = equipped >= 3 ? activeColor : inactiveColor });
                    break;
            }
        }

        public override void SaveData(Item item, TagCompound tag)
        {
            if (ItemLevel > 0)
            {
                tag["EndgameILvl"] = ItemLevel;
            }
        }

        public override void LoadData(Item item, TagCompound tag)
        {
            if (tag.ContainsKey("EndgameILvl"))
            {
                ItemLevel = tag.GetInt("EndgameILvl");
            }
        }

        public override void NetSend(Item item, BinaryWriter writer)
        {
            writer.Write(ItemLevel);
        }

        public override void NetReceive(Item item, BinaryReader reader)
        {
            ItemLevel = reader.ReadInt32();
        }
    }

    #endregion

    #region Set Bonus & Unique Effect Player

    public class AtlasSetBonusPlayer : ModPlayer
    {
        public int SunForgedPieces { get; private set; }
        public int ColosseumPieces { get; private set; }
        public int WarForgedPieces { get; private set; }

        // Active Unique Flags
        public bool HasObsidianHeart { get; set; }
        public bool HasUndefeatedSpurs { get; set; }
        public bool HasWraithShroud { get; set; }
        public bool HasWarGolemCore { get; set; }

        // Dynamic Timers & Counters
        public int BloodlustTicks { get; private set; }
        public int ColossusAegisTicks { get; private set; }
        public int ColossusAegisCooldown { get; private set; }
        private int _solarPillarCooldown;
        private int _joustCooldown;
        private int _wraithNovaCooldown;
        private int _warGolemHitCounter;

        public override void UpdateBadLifeRegen()
        {
            if (HasObsidianHeart)
            {
                if (Player.lifeRegen > 0) Player.lifeRegen = 0;
                Player.lifeRegenTime = 0;
            }
        }

        public int GetEquippedCount(string setId)
        {
            return setId switch
            {
                EndgameSetIds.SunForged => SunForgedPieces,
                EndgameSetIds.ColosseumChampion => ColosseumPieces,
                EndgameSetIds.WarForged => WarForgedPieces,
                _ => 0
            };
        }

        public override void ResetEffects()
        {
            SunForgedPieces = 0;
            ColosseumPieces = 0;
            WarForgedPieces = 0;

            HasObsidianHeart = false;
            HasUndefeatedSpurs = false;
            HasWraithShroud = false;
            HasWarGolemCore = false;

            if (BloodlustTicks > 0) BloodlustTicks--;
            if (ColossusAegisTicks > 0) ColossusAegisTicks--;
            if (ColossusAegisCooldown > 0) ColossusAegisCooldown--;
            if (_solarPillarCooldown > 0) _solarPillarCooldown--;
            if (_joustCooldown > 0) _joustCooldown--;
            if (_wraithNovaCooldown > 0) _wraithNovaCooldown--;
        }

        public override void PostUpdateEquips()
        {
            // Count equipped armor pieces (slots 0, 1, 2)
            for (int i = 0; i < 3; i++)
            {
                Item armor = Player.armor[i];
                if (armor != null && !armor.IsAir && armor.ModItem is IEndgameSetPiece piece)
                {
                    if (piece.SetId == EndgameSetIds.SunForged) SunForgedPieces++;
                    else if (piece.SetId == EndgameSetIds.ColosseumChampion) ColosseumPieces++;
                    else if (piece.SetId == EndgameSetIds.WarForged) WarForgedPieces++;
                }
            }

            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            // 1. Sun-Forged Regalia (2/3): +25% Max Energy Shield & Spirit Ward
            if (SunForgedPieces >= 2)
            {
                prog.MaxEnergyShield = (int)(prog.MaxEnergyShield * 1.25f);
                prog.MaxWard = (int)(prog.MaxWard * 1.25f);
            }

            // 2. Champion's Sand-Worn Plate (2/3): Close-quarters Evasion & Endurance
            if (ColosseumPieces >= 2 && IsHostileWithinRange(280f))
            {
                prog.EvasionChance += 0.15f;
                Player.endurance += 0.12f;
            }

            // Champion's Sand-Worn Plate (3/3): Bloodlust active buff
            if (ColosseumPieces >= 3 && BloodlustTicks > 0)
            {
                Player.GetAttackSpeed(DamageClass.Generic) += 0.25f;
                Player.moveSpeed += 0.20f;
                if (Main.rand.NextBool(4))
                {
                    Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Blood, 0f, -1f, 100, default, 1.15f);
                    d.noGravity = true;
                }
            }

            // 3. War-Forged Colossus (2/3): Knockback immunity
            if (WarForgedPieces >= 2)
            {
                Player.noKnockback = true;
            }

            // Colossus Aegis visual aura
            if (ColossusAegisTicks > 0 && Main.rand.NextBool(2))
            {
                Vector2 offset = Main.rand.NextVector2CircularEdge(26f, 34f);
                Dust d = Dust.NewDustPerfect(Player.Center + offset, DustID.GoldFlame, Vector2.Zero, 100, default, 1.3f);
                d.noGravity = true;
            }

            // --- UNIQUE TRADEOFF CONVERSIONS ---

            // Obsidian Heart of Tonatiuh: Convert 100% Max ES & Max Mana -> Armor Pen + Crit, disable Life Regen
            if (HasObsidianHeart)
            {
                float convertedPool = Math.Max(0, prog.MaxEnergyShield) + Math.Max(0, Player.statManaMax2);
                int penGain = Math.Clamp((int)(convertedPool / 15f), 10, 120);
                Player.GetArmorPenetration(DamageClass.Generic) += penGain;
                Player.GetCritChance(DamageClass.Generic) += 18f;

                prog.MaxEnergyShield = 0;
                prog.CurrentEnergyShield = 0f;
                Player.statManaMax2 = 20;
                Player.lifeRegen = Math.Min(0, Player.lifeRegen);
            }

            // Spurs of the Undefeated King: Speed + moving damage + joust collision, 0 Defense when still
            if (HasUndefeatedSpurs)
            {
                Player.moveSpeed += 0.45f;
                Player.maxRunSpeed += 2.2f;

                float absVx = Math.Abs(Player.velocity.X);
                if (absVx > 4.0f)
                {
                    Player.GetDamage(DamageClass.Generic) += 0.25f;
                    RunJoustCollision(absVx);
                }
                else if (absVx < 1.0f)
                {
                    Player.statDefense *= 0f;
                }
            }

            // Wraith-Touched Shroud: +35% Evasion, halves Max Life
            if (HasWraithShroud)
            {
                prog.EvasionChance += 0.35f;
                Player.statLifeMax2 = Math.Max(100, Player.statLifeMax2 / 2);
                if (Player.statLife > Player.statLifeMax2)
                    Player.statLife = Player.statLifeMax2;
            }

            // Core of the War Golem: -35% Attack Speed (counterpart is 4th-hit seismic detonation)
            if (HasWarGolemCore)
            {
                Player.GetAttackSpeed(DamageClass.Generic) -= 0.35f;
            }
        }

        private void RunJoustCollision(float speed)
        {
            if (_joustCooldown > 0 || Main.myPlayer != Player.whoAmI)
                return;

            Rectangle joustBox = Player.Hitbox;
            joustBox.Inflate(10, 4);

            foreach (NPC enemy in Main.ActiveNPCs)
            {
                if (!enemy.CanBeChasedBy() || enemy.friendly)
                    continue;

                if (enemy.Hitbox.Intersects(joustBox))
                {
                    int joustDamage = (int)(85 + speed * 24f + Player.GetArmorPenetration(DamageClass.Generic) * 2f);
                    NPC.HitModifiers mods = enemy.GetIncomingStrikeModifiers(DamageClass.Melee, Player.direction);
                    NPC.HitInfo hit = mods.ToHitInfo(joustDamage, Main.rand.NextBool(4), 6.5f);
                    enemy.StrikeNPC(hit);

                    SoundEngine.PlaySound(SoundID.Item14, enemy.Center);
                    for (int d = 0; d < 10; d++)
                    {
                        Dust dust = Dust.NewDustDirect(enemy.position, enemy.width, enemy.height, DustID.GoldFlame, Player.direction * 3f, -1f, 100, default, 1.3f);
                        dust.noGravity = true;
                    }

                    _joustCooldown = 22;
                    break;
                }
            }
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            // War-Forged Colossus (2/3): +30% damage vs Bosses & Hostile Rogue Exiles
            if (WarForgedPieces >= 2 && IsBossOrExile(target))
            {
                modifiers.FinalDamage *= 1.30f;
            }

            // Obsidian Heart of Tonatiuh: +35% Crit Damage Multiplier
            if (HasObsidianHeart)
            {
                modifiers.CritDamage += 0.35f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.myPlayer != Player.whoAmI)
                return;

            // Sun-Forged Regalia (3/3): Crits call down a Solar Pillar scaling with Armor Pen
            if (SunForgedPieces >= 3 && hit.Crit && _solarPillarCooldown <= 0)
            {
                _solarPillarCooldown = 90;
                float armorPen = Player.GetArmorPenetration(DamageClass.Generic);
                int pillarDmg = Math.Max(damageDone, (int)(damageDone * (0.95f + armorPen * 0.015f)));

                int p = Projectile.NewProjectile(
                    Player.GetSource_OnHit(target),
                    target.Center,
                    Vector2.Zero,
                    ProjectileID.InfernoFriendlyBlast,
                    pillarDmg,
                    3f,
                    Player.whoAmI
                );
                if (p >= 0 && p < Main.maxProjectiles)
                {
                    Main.projectile[p].netUpdate = true;
                }

                // Vertical sunbeam visual column
                for (int y = -160; y <= 24; y += 12)
                {
                    Dust d = Dust.NewDustPerfect(target.Center + new Vector2(Main.rand.NextFloat(-12f, 12f), y), DustID.GoldFlame, new Vector2(0f, 3f), 80, default, 1.6f);
                    d.noGravity = true;
                }
                SoundEngine.PlaySound(SoundID.Item74, target.Center);
            }

            // Core of the War Golem: Every 4th strike triggers a seismic blast
            if (HasWarGolemCore)
            {
                _warGolemHitCounter++;
                if (_warGolemHitCounter >= 4)
                {
                    _warGolemHitCounter = 0;
                    TriggerSeismicDetonation(target.Center, (int)(damageDone * 2.2f));
                }
            }
        }

        private void TriggerSeismicDetonation(Vector2 center, int blastDamage)
        {
            SoundEngine.PlaySound(SoundID.Item14, center);
            CombatText.NewText(new Rectangle((int)center.X - 20, (int)center.Y - 40, 40, 20), new Color(255, 195, 70), "SEISMIC BLAST!", dramatic: true);

            for (int i = 0; i < 24; i++)
            {
                Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * Main.rand.NextFloat(4f, 8f);
                Dust d = Dust.NewDustPerfect(center, DustID.Torch, vel, 100, default, 1.8f);
                d.noGravity = true;
            }

            float radius = 190f;
            foreach (NPC enemy in Main.ActiveNPCs)
            {
                if (!enemy.CanBeChasedBy() || enemy.friendly)
                    continue;

                if (Vector2.Distance(center, enemy.Center) <= radius)
                {
                    NPC.HitModifiers mods = enemy.GetIncomingStrikeModifiers(DamageClass.Generic, enemy.Center.X >= center.X ? 1 : -1);
                    enemy.StrikeNPC(mods.ToHitInfo(blastDamage, false, 7f));
                }
            }
        }

        public override bool FreeDodge(Player.HurtInfo info)
        {
            if (ColossusAegisTicks > 0)
            {
                Player.SetImmuneTimeForAllTypes(15);
                return true;
            }
            return false;
        }

        public override void OnHurt(Player.HurtInfo info)
        {
            // War-Forged Colossus (3/3): Big hits (>25% Max Life) activate 2s Aegis Barrier
            if (WarForgedPieces >= 3 && ColossusAegisCooldown <= 0 && info.Damage >= Player.statLifeMax2 * 0.25f)
            {
                ColossusAegisTicks = 120;
                ColossusAegisCooldown = 1200; // 20s cooldown
                SoundEngine.PlaySound(SoundID.Item29, Player.Center);
                CombatText.NewText(Player.Hitbox, new Color(255, 225, 110), "COLOSSUS AEGIS!", dramatic: true);
            }

            // Wraith-Touched Shroud: Retaliatory spectral bolts on hit
            if (HasWraithShroud && _wraithNovaCooldown <= 0)
            {
                FireWraithBolts();
            }
        }

        public void FireWraithBolts()
        {
            if (Main.myPlayer != Player.whoAmI)
                return;

            _wraithNovaCooldown = 45;
            int dmg = Math.Max(45, (int)(Player.GetDamage(DamageClass.Generic).ApplyTo(70f)));

            for (int i = 0; i < 3; i++)
            {
                Vector2 vel = new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-7f, -2f));
                int p = Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, vel, ProjectileID.SpectreWrath, dmg, 2f, Player.whoAmI);
                if (p >= 0 && p < Main.maxProjectiles)
                {
                    Main.projectile[p].friendly = true;
                    Main.projectile[p].hostile = false;
                    Main.projectile[p].netUpdate = true;
                }
            }
        }

        public void OnEnemySlainByPlayer(NPC slainNpc)
        {
            var prog = Player.GetModPlayer<AtlasProgressionPlayer>();

            // Sun-Forged Regalia (2/3): Restore 15% ES & Ward on Magic/Rare kills
            if (SunForgedPieces >= 2 && slainNpc.TryGetGlobalNPC(out AtlasMonsterRarityGlobalNPC rarityNpc) && rarityNpc.Rarity >= MonsterRarity.Magic)
            {
                if (prog.MaxEnergyShield > 0)
                {
                    float gain = prog.MaxEnergyShield * 0.15f;
                    prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + gain);
                }
                if (prog.MaxWard > 0)
                {
                    float gain = prog.MaxWard * 0.15f;
                    prog.CurrentWard = Math.Min(prog.MaxWard, prog.CurrentWard + gain);
                }
            }

            // Champion's Sand-Worn Plate (3/3): Bloodlust 5s
            if (ColosseumPieces >= 3)
            {
                BloodlustTicks = 300;
            }
        }

        private bool IsHostileWithinRange(float range)
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.CanBeChasedBy() && !npc.friendly && Vector2.Distance(Player.Center, npc.Center) <= range)
                    return true;
            }
            return false;
        }

        private static bool IsBossOrExile(NPC npc)
        {
            if (npc.boss || npc.ModNPC is AtlasActorNPC)
                return true;

            return npc.TryGetGlobalNPC(out AtlasMonsterRarityGlobalNPC rarityNpc) && rarityNpc.IsEndgameMiniBoss;
        }
    }

    #endregion

    #region Activity Set 1: Sun-Forged Regalia (Lihzahrd Temple)

    public class SunForgedMask : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.SunForged;
        public override string Texture => "Terraria/Images/Item_" + ItemID.GolemMask;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.GolemMask);
            Item.vanity = false;
            Item.defense = 19;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.MaxEnergyShield += 85;
            player.GetCritChance(DamageClass.Generic) += 8f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+85 Maximum Energy Shield"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+8% Critical Strike Chance"));
        }
    }

    public class SunForgedCuirass : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.SunForged;
        public override string Texture => "Terraria/Images/Item_" + ItemID.GoldChainmail;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.GoldChainmail);
            Item.defense = 25;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 22);
        }

        public override void UpdateEquip(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.MaxEnergyShield += 120;
            prog.MaxWard += 75;
            player.GetArmorPenetration(DamageClass.Generic) += 12f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+120 Maximum Energy Shield & +75 Maximum Spirit Ward"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+12 Armor Penetration"));
        }
    }

    public class SunForgedGreaves : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.SunForged;
        public override string Texture => "Terraria/Images/Item_" + ItemID.GoldGreaves;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.GoldGreaves);
            Item.defense = 20;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.MaxWard += 65;
            player.moveSpeed += 0.14f;
            player.GetDamage(DamageClass.Generic) += 0.10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+65 Maximum Spirit Ward"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+10% Damage & +14% Movement Speed"));
        }
    }

    #endregion

    #region Activity Set 2: Champion's Sand-Worn Plate (Colosseum)

    public class ColosseumChampionHelm : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.ColosseumChampion;
        public override string Texture => "Terraria/Images/Item_" + ItemID.GladiatorHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.GladiatorHelmet);
            Item.defense = 21;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Generic) += 0.12f;
            player.GetCritChance(DamageClass.Generic) += 10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+12% Damage & +10% Critical Strike Chance"));
        }
    }

    public class ColosseumChampionPlate : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.ColosseumChampion;
        public override string Texture => "Terraria/Images/Item_" + ItemID.GladiatorBreastplate;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.GladiatorBreastplate);
            Item.defense = 28;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.statLifeMax2 += 60;
            player.endurance += 0.08f;
            player.GetAttackSpeed(DamageClass.Generic) += 0.10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+60 Max Life & +8% Endurance"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+10% Attack Speed"));
        }
    }

    public class ColosseumChampionGreaves : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.ColosseumChampion;
        public override string Texture => "Terraria/Images/Item_" + ItemID.GladiatorLeggings;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.GladiatorLeggings);
            Item.defense = 20;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.EvasionChance += 0.08f;
            player.moveSpeed += 0.18f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+8% Evasion Chance & +18% Movement Speed"));
        }
    }

    #endregion

    #region Activity Set 3: War-Forged Colossus (Boss Rush)

    public class WarForgedVisor : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.WarForged;
        public override string Texture => "Terraria/Images/Item_" + ItemID.TitaniumMask;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.TitaniumMask);
            Item.defense = 26;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 28);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Generic) += 0.16f;
            player.GetArmorPenetration(DamageClass.Generic) += 18f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+16% Damage & +18 Armor Penetration"));
        }
    }

    public class WarForgedCarapace : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.WarForged;
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedPlateMail;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.HallowedPlateMail);
            Item.defense = 34;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 35);
        }

        public override void UpdateEquip(Player player)
        {
            player.statLifeMax2 += 100;
            player.endurance += 0.10f;
            player.lifeRegen += 4;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+100 Max Life, +10% Endurance & +4 Life Regen"));
        }
    }

    public class WarForgedTreads : ModItem, IEndgameSetPiece
    {
        public string SetId => EndgameSetIds.WarForged;
        public override string Texture => "Terraria/Images/Item_" + ItemID.BeetleLeggings;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.BeetleLeggings);
            Item.defense = 26;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 28);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetAttackSpeed(DamageClass.Generic) += 0.15f;
            player.moveSpeed += 0.16f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+15% Attack Speed & +16% Movement Speed"));
        }
    }

    #endregion

    #region Activity-Exclusive Tradeoff Uniques

    /// <summary>
    /// Lihzahrd Temple Unique: Converts 100% of Energy Shield & Mana into Armor Penetration + Crit, disabling natural Life Regen.
    /// </summary>
    public class ObsidianHeartOfTonatiuh : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SunStone;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 40);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<AtlasSetBonusPlayer>().HasObsidianHeart = true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Tag", "[Temple Unique Relic]") { OverrideColor = new Color(255, 165, 60) });
            tooltips.Add(new TooltipLine(Mod, "Upside", "Converts 100% of Max Energy Shield & Max Mana into Armor Penetration (+1 per 15)") { OverrideColor = new Color(130, 235, 150) });
            tooltips.Add(new TooltipLine(Mod, "Upside2", "+18% Critical Strike Chance & +35% Critical Strike Damage") { OverrideColor = new Color(130, 235, 150) });
            tooltips.Add(new TooltipLine(Mod, "Downside", "Tradeoff: Maximum Energy Shield becomes 0, Max Mana locked to 20, natural Life Regen disabled") { OverrideColor = new Color(255, 105, 95) });
        }
    }

    /// <summary>
    /// Colosseum King Unique: High speed, sprint damage, and jousting collisions; sets Defense to 0 while standing still.
    /// </summary>
    public class SpursOfTheUndefeatedKing : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TerrasparkBoots;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 45);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<AtlasSetBonusPlayer>().HasUndefeatedSpurs = true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Tag", "[Colosseum Unique Relic]") { OverrideColor = new Color(255, 165, 60) });
            tooltips.Add(new TooltipLine(Mod, "Upside", "+45% Movement Speed; +25% All Damage & Jousting Impact Damage while sprinting") { OverrideColor = new Color(130, 235, 150) });
            tooltips.Add(new TooltipLine(Mod, "Downside", "Tradeoff: Defense drops to 0 whenever you stand still") { OverrideColor = new Color(255, 105, 95) });
        }
    }

    /// <summary>
    /// Colosseum Lunar Wraith Unique: +35% Evasion and retaliatory spectral bolts, at the cost of half Max Life.
    /// </summary>
    public class WraithTouchedShroud : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MysteriousCape;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 42);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<AtlasSetBonusPlayer>().HasWraithShroud = true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Tag", "[Colosseum Unique Relic]") { OverrideColor = new Color(255, 165, 60) });
            tooltips.Add(new TooltipLine(Mod, "Upside", "+35% Evasion Chance; fires 3 homing spectral bolts when struck") { OverrideColor = new Color(130, 235, 150) });
            tooltips.Add(new TooltipLine(Mod, "Downside", "Tradeoff: Halves your Maximum Life") { OverrideColor = new Color(255, 105, 95) });
        }
    }

    /// <summary>
    /// Boss Rush War Golem Unique: Every 4th strike triggers a 220% seismic explosion, trading away 35% Attack Speed.
    /// </summary>
    public class CoreOfTheWarGolem : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.EyeoftheGolem;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.buyPrice(gold: 55);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<AtlasSetBonusPlayer>().HasWarGolemCore = true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Tag", "[Boss Rush Unique Relic]") { OverrideColor = new Color(255, 165, 60) });
            tooltips.Add(new TooltipLine(Mod, "Upside", "Every 4th attack unleashes a 220% Seismic Explosion in a wide radius") { OverrideColor = new Color(130, 235, 150) });
            tooltips.Add(new TooltipLine(Mod, "Downside", "Tradeoff: -35% Attack Speed") { OverrideColor = new Color(255, 105, 95) });
        }
    }

    #endregion

    #region Boss Loot Tables & Endgame Drop Hooks

    public static class BossLootTableRegistry
    {
        public static int[] GetSetPool(EndgameActivityType activity)
        {
            return activity switch
            {
                EndgameActivityType.LihzahrdTemple => new[]
                {
                    ModContent.ItemType<SunForgedMask>(),
                    ModContent.ItemType<SunForgedCuirass>(),
                    ModContent.ItemType<SunForgedGreaves>()
                },
                EndgameActivityType.Colosseum => new[]
                {
                    ModContent.ItemType<ColosseumChampionHelm>(),
                    ModContent.ItemType<ColosseumChampionPlate>(),
                    ModContent.ItemType<ColosseumChampionGreaves>()
                },
                EndgameActivityType.BossRush => new[]
                {
                    ModContent.ItemType<WarForgedVisor>(),
                    ModContent.ItemType<WarForgedCarapace>(),
                    ModContent.ItemType<WarForgedTreads>()
                },
                _ => new[]
                {
                    ModContent.ItemType<SunForgedMask>(),
                    ModContent.ItemType<SunForgedCuirass>(),
                    ModContent.ItemType<SunForgedGreaves>(),
                    ModContent.ItemType<ColosseumChampionHelm>(),
                    ModContent.ItemType<ColosseumChampionPlate>(),
                    ModContent.ItemType<ColosseumChampionGreaves>()
                }
            };
        }

        public static int[] GetUniquePool(EndgameActivityType activity)
        {
            return activity switch
            {
                EndgameActivityType.LihzahrdTemple => new[] { ModContent.ItemType<ObsidianHeartOfTonatiuh>() },
                EndgameActivityType.Colosseum => new[]
                {
                    ModContent.ItemType<SpursOfTheUndefeatedKing>(),
                    ModContent.ItemType<WraithTouchedShroud>()
                },
                EndgameActivityType.BossRush => new[] { ModContent.ItemType<CoreOfTheWarGolem>() },
                _ => new[]
                {
                    ModContent.ItemType<ObsidianHeartOfTonatiuh>(),
                    ModContent.ItemType<SpursOfTheUndefeatedKing>(),
                    ModContent.ItemType<WraithTouchedShroud>(),
                    ModContent.ItemType<CoreOfTheWarGolem>()
                }
            };
        }

        public static void DropStampedItem(IEntitySource source, Vector2 pos, int itemType, int itemLevel)
        {
            int idx = Item.NewItem(source, pos, itemType);
            if (idx >= 0 && idx < Main.maxItems)
            {
                Item spawned = Main.item[idx];
                if (spawned.TryGetGlobalItem(out EndgameItemGlobal endgameGlobal))
                {
                    endgameGlobal.ItemLevel = Math.Max(1, itemLevel);
                }
                if (Main.netMode == NetmodeID.Server)
                {
                    NetMessage.SendData(MessageID.SyncItem, -1, -1, null, idx, 1f);
                }
            }
        }
    }

    public class EndgameLootDropGlobalNPC : GlobalNPC
    {
        public override void OnKill(NPC npc)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // Notify player set bonus hooks on kill
            int killerIdx = npc.lastInteraction;
            if (killerIdx >= 0 && killerIdx < Main.maxPlayers && Main.player[killerIdx].active)
            {
                Main.player[killerIdx].GetModPlayer<AtlasSetBonusPlayer>().OnEnemySlainByPlayer(npc);
            }

            MapRunContext run = EndgameRunManager.ActiveRun;
            if (run == null || run.Activity == EndgameActivityType.Campaign)
                return;

            float rarityMult = run.LootRarityMultiplier;
            int dropILvl = EndgameRunManager.CurrentItemLevel;
            bool isMiniBoss = npc.TryGetGlobalNPC(out AtlasMonsterRarityGlobalNPC rNpc) && rNpc.IsEndgameMiniBoss;
            bool isRare = rNpc != null && rNpc.Rarity == MonsterRarity.Rare;
            bool isHostileExile = npc.ModNPC is AtlasActorNPC actor && !npc.friendly;

            if (npc.boss || isMiniBoss)
            {
                int[] setPool = BossLootTableRegistry.GetSetPool(run.Activity);
                BossLootTableRegistry.DropStampedItem(npc.GetSource_Loot(), npc.Center, setPool[Main.rand.Next(setPool.Length)], dropILvl + 5);

                if (npc.boss || Main.rand.NextFloat() < Math.Min(0.85f, 0.35f * rarityMult))
                {
                    int[] uniquePool = BossLootTableRegistry.GetUniquePool(run.Activity);
                    BossLootTableRegistry.DropStampedItem(npc.GetSource_Loot(), npc.Center, uniquePool[Main.rand.Next(uniquePool.Length)], dropILvl + 6);
                }
            }
            else if (isHostileExile || isRare)
            {
                float setChance = isHostileExile ? 0.30f : 0.10f;
                if (Main.rand.NextFloat() < Math.Min(0.80f, setChance * rarityMult))
                {
                    int[] setPool = BossLootTableRegistry.GetSetPool(run.Activity);
                    BossLootTableRegistry.DropStampedItem(npc.GetSource_Loot(), npc.Center, setPool[Main.rand.Next(setPool.Length)], dropILvl + 3);
                }
            }
        }
    }

    #endregion

    #region Test Command (/testloot)

    public class TestEndgameLootCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "testloot";
        public override string Usage => "/testloot [temple|colosseum|bossrush|all] [ilvl]";
        public override string Description => "Spawns Endgame Set Armor and Tradeoff Uniques stamped with an Item Level for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string category = args.Length >= 1 ? args[0].ToLowerInvariant() : "all";
            int ilvl = 90;
            if (args.Length >= 2 && int.TryParse(args[1], out int parsed))
            {
                ilvl = Math.Clamp(parsed, 1, 250);
            }

            Player player = caller.Player;
            var source = player.GetSource_Misc("TestEndgameLoot");

            if (category is "temple" or "all")
            {
                GiveStamped(player, source, ModContent.ItemType<SunForgedMask>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<SunForgedCuirass>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<SunForgedGreaves>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<ObsidianHeartOfTonatiuh>(), ilvl);
            }

            if (category is "colosseum" or "all")
            {
                GiveStamped(player, source, ModContent.ItemType<ColosseumChampionHelm>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<ColosseumChampionPlate>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<ColosseumChampionGreaves>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<SpursOfTheUndefeatedKing>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<WraithTouchedShroud>(), ilvl);
            }

            if (category is "bossrush" or "all")
            {
                GiveStamped(player, source, ModContent.ItemType<WarForgedVisor>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<WarForgedCarapace>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<WarForgedTreads>(), ilvl);
                GiveStamped(player, source, ModContent.ItemType<CoreOfTheWarGolem>(), ilvl);
            }

            caller.Reply($"Spawned Endgame '{category}' loot at iLvl {ilvl}.", Color.Gold);
        }

        private static void GiveStamped(Player player, IEntitySource source, int itemType, int ilvl)
        {
            Item item = new Item();
            item.SetDefaults(itemType);
            if (item.TryGetGlobalItem(out EndgameItemGlobal g))
            {
                g.ItemLevel = ilvl;
            }
            player.QuickSpawnItem(source, item, 1);
        }
    }

    #endregion
}