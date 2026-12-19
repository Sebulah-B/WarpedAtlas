using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Buffs;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Projectiles;

namespace WarpedAtlas.Content.Items.Sets
{
    #region Class Set Runtime Engine (Player, GlobalItem, GlobalNPC)

    public class SingerImpaleGlobalNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public int SonicImpaleStacks;
        public int SonicImpaleDecayTicks;

        public override void PostAI(NPC npc)
        {
            if (SonicImpaleDecayTicks > 0)
            {
                SonicImpaleDecayTicks--;
                if (SonicImpaleDecayTicks == 0) SonicImpaleStacks = 0;
            }
        }
    }

    public class ClassSetBonusPlayer : ModPlayer
    {
        public bool HasThousandScreams2;
        public bool HasThousandScreams3;
        public bool HasGreatOnesCoat2;
        public bool HasGreatOnesCoat3;
        public bool HasMantleOfLegends2;
        public bool HasMantleOfLegends3;

        private int _vampireLeechCooldown;
        private int _whiteWolfHowlCooldown;

        public override void ResetEffects()
        {
            HasThousandScreams2 = HasThousandScreams3 = false;
            HasGreatOnesCoat2 = HasGreatOnesCoat3 = false;
            HasMantleOfLegends2 = HasMantleOfLegends3 = false;

            if (_vampireLeechCooldown > 0) _vampireLeechCooldown--;
            if (_whiteWolfHowlCooldown > 0) _whiteWolfHowlCooldown--;
        }

        public override void PostUpdateBuffs()
        {
            // THE ROAR OF A THOUSAND SCREAMS (3/3): Cut Warcry cooldown to 1/10th duration
            if (HasThousandScreams3)
            {
                int cdIdx = Player.FindBuffIndex(ModContent.BuffType<WarcryCooldownDebuff>());
                if (cdIdx != -1 && Player.buffTime[cdIdx] > 54)
                {
                    Player.buffTime[cdIdx] = Math.Max(24, Player.buffTime[cdIdx] / 10);
                }
            }

            // (2/3): Extend Seismic Might duration on fresh shout
            if (HasThousandScreams2)
            {
                int mightIdx = Player.FindBuffIndex(ModContent.BuffType<SeismicMightBuff>());
                if (mightIdx != -1 && Player.buffTime[mightIdx] == 599)
                {
                    Player.buffTime[mightIdx] = 900;
                }
            }
        }

        public override void PostUpdate()
        {
            // Subtle arctic-white fur aura when shifted in The Great One's Coat (3/3)
            if (HasGreatOnesCoat3 && Player.GetModPlayer<DruidShapeshiftPlayer>().ActiveForm != DruidForm.Human)
            {
                Lighting.AddLight(Player.Center, 0.55f, 0.62f, 0.72f);
                if (Main.rand.NextBool(4))
                {
                    Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.WhiteTorch, 0f, -0.9f, 90, Color.White, 1.15f);
                    d.noGravity = true;
                }
            }
        }

        public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
        {
            // THE GREAT ONE'S COAT (3/3): Turn shifted Werewolf/Werebear pure arctic white
            if (HasGreatOnesCoat3 && Player.GetModPlayer<DruidShapeshiftPlayer>().ActiveForm != DruidForm.Human)
            {
                int whiteShader = GameShaders.Armor.GetShaderIdFromItemId(ItemID.BrightSilverDye);
                drawInfo.cHead = whiteShader;
                drawInfo.cBody = whiteShader;
                drawInfo.cLegs = whiteShader;

                drawInfo.colorArmorHead = Color.Lerp(drawInfo.colorArmorHead, Color.White, 0.85f);
                drawInfo.colorArmorBody = Color.Lerp(drawInfo.colorArmorBody, Color.White, 0.85f);
                drawInfo.colorArmorLegs = Color.Lerp(drawInfo.colorArmorLegs, Color.White, 0.85f);
                drawInfo.colorHead = Color.Lerp(drawInfo.colorHead, Color.White, 0.85f);
                drawInfo.colorBodySkin = Color.Lerp(drawInfo.colorBodySkin, Color.White, 0.85f);
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (HasGreatOnesCoat3 && hit.Crit && item.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
            {
                TriggerWhiteWolfHowl(target, damageDone);
            }
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.friendly || Main.myPlayer != Player.whoAmI)
                return;

            // 1. THE ROAR OF A THOUSAND SCREAMS (3/3): Warcries inflict Bleeding & stack Sonic Impale
            if (HasThousandScreams3 && proj.type == ModContent.ProjectileType<SeismicShockwaveProjectile>())
            {
                target.AddBuff(BuffID.Bleeding, 300);
                if (target.TryGetGlobalNPC(out SingerImpaleGlobalNPC imp))
                {
                    imp.SonicImpaleStacks++;
                    imp.SonicImpaleDecayTicks = 240;

                    if (imp.SonicImpaleStacks >= 3)
                    {
                        imp.SonicImpaleStacks = 0;
                        SoundEngine.PlaySound(SoundID.Item14, target.Center);
                        CombatText.NewText(target.Hitbox, Color.Crimson, "SONIC IMPALE RUPTURE!", dramatic: true);
                        target.SimpleStrikeNPC((int)(damageDone * 2.1f), target.Center.X >= Player.Center.X ? 1 : -1, crit: hit.Crit);
                        for (int i = 0; i < 18; i++)
                        {
                            Dust d = Dust.NewDustPerfect(target.Center, DustID.Blood, Main.rand.NextVector2Circular(6f, 6f), 80, default, 1.7f);
                            d.noGravity = true;
                        }
                    }
                }
            }

            // 2. THE GREAT ONE'S COAT (3/3): White Wolf Lunar Howl burst on Primal crit
            if (HasGreatOnesCoat3 && hit.Crit && proj.DamageType == ModContent.GetInstance<DruidPrimalDamageClass>())
            {
                TriggerWhiteWolfHowl(target, damageDone);
            }

            // 3. THE MANTLE OF LEGENDS (3/3): Vampire Knives-style Life Leech orbs on Amazon Spear hits
            if (HasMantleOfLegends3 && proj.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>() && _vampireLeechCooldown <= 0 && !Player.moonLeech)
            {
                _vampireLeechCooldown = 8;
                float healAmt = Math.Clamp(damageDone * 0.045f, 2f, 16f);
                Projectile.NewProjectile(
                    Player.GetSource_OnHit(target),
                    target.Center,
                    Vector2.Zero,
                    ProjectileID.VampireHeal,
                    0,
                    0f,
                    Player.whoAmI,
                    Player.whoAmI,
                    healAmt
                );
            }
        }

        private void TriggerWhiteWolfHowl(NPC target, int damageDone)
        {
            if (_whiteWolfHowlCooldown > 0 || Main.myPlayer != Player.whoAmI)
                return;

            _whiteWolfHowlCooldown = 45;
            SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.45f, Volume = 0.55f }, target.Center);
            int novaDmg = (int)(damageDone * 0.75f);
            foreach (NPC other in Main.ActiveNPCs)
            {
                if (other.active && !other.friendly && other.lifeMax > 5 && !other.dontTakeDamage && Vector2.Distance(other.Center, target.Center) <= 170f)
                {
                    other.SimpleStrikeNPC(novaDmg, other.Center.X >= target.Center.X ? 1 : -1);
                }
            }
            for (int i = 0; i < 20; i++)
            {
                Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 20f) * 5.5f;
                Dust d = Dust.NewDustPerfect(target.Center, DustID.WhiteTorch, vel, 80, Color.White, 1.6f);
                d.noGravity = true;
            }
        }
    }

    public class ClassSetGlobalItem : GlobalItem
    {
        public override float UseSpeedMultiplier(Item item, Player player)
        {
            // THE MANTLE OF LEGENDS (3/3): Halve spear throw time (2x throw speed)
            if (item.DamageType == ModContent.GetInstance<AmazonSpearDamageClass>()
                && player.GetModPlayer<ClassSetBonusPlayer>().HasMantleOfLegends3)
            {
                return 2.0f;
            }
            return 1f;
        }

        public override bool Shoot(Item item, Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (item.DamageType != ModContent.GetInstance<AmazonSpearDamageClass>()
                || !player.GetModPlayer<ClassSetBonusPlayer>().HasMantleOfLegends3)
            {
                return base.Shoot(item, player, source, position, velocity, type, damage, knockback);
            }

            // Spear of the Five Suns uses packed target offsets: add 2 extra returning spears so total volley = 4
            if (item.ModItem is SpearOfTheFiveSuns)
            {
                Vector2 toCursor = Main.MouseWorld - player.MountedCenter;
                float loopPeak = MathHelper.Clamp(toCursor.Length(), 160f, 660f) + 55f;
                Vector2 dir = toCursor.SafeNormalize(new Vector2(player.direction, 0f));

                for (int i = 0; i < 2; i++)
                {
                    int spearId = SpearOfTheFiveSuns.SpearVisualRoster[Main.rand.Next(SpearOfTheFiveSuns.SpearVisualRoster.Length)];
                    float side = (i == 0 ? 1f : -1f) * Main.rand.NextFloat(55f, 95f);
                    Projectile.NewProjectile(source, player.MountedCenter, dir * loopPeak, type, damage, knockback, player.whoAmI, ai0: spearId, ai1: side);
                }
                return true; // Let SpearOfTheFiveSuns.Shoot spawn its normal 2 -> 4 total!
            }

            // All other Amazon Spears: fire a tight volley of 4 spears
            float[] spreadAngles = { -0.12f, -0.04f, 0.04f, 0.12f };
            int volleyDmg = (int)(damage * 0.85f); // Slight per-spear trim to balance 4x volley + 2x speed
            foreach (float angle in spreadAngles)
            {
                Projectile.NewProjectile(source, position, velocity.RotatedBy(angle), type, volleyDmg, knockback, player.whoAmI);
            }
            return false;
        }
    }

    #endregion

   #region Set 1 (Singer Barbarian): The Roar of a Thousand Screams

    public abstract class ThousandScreamsSetPiece : AtlasSetItem
    {
        public override string SetId => "ThousandScreams";
        public override string SetTitle => "The Roar of a Thousand Screams";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<ThousandScreamsVisage>(),
            ModContent.ItemType<ThousandScreamsHarness>(),
            ModContent.ItemType<ThousandScreamsGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+25% Warcry & Melee Damage, +15 Armor Penetration, Seismic Might lasts 50% longer"),
            (3, "Cuts Warcry cooldown to 1/10th duration; Warcries inflict Bleeding & stack Sonic Impale (ruptures at 3 stacks)")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<ClassSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasThousandScreams2 = true;
                player.GetDamage(DamageClass.Melee) += 0.25f;
                player.GetArmorPenetration(DamageClass.Generic) += 15f;
                player.GetModPlayer<AtlasProgressionPlayer>().ToolkitDamageMult += 0.25f;
            }
            if (equippedCount >= 3)
            {
                sp.HasThousandScreams3 = true;
            }
        }
    }

    [AutoloadEquip(EquipType.Head)]
    public class ThousandScreamsVisage : ThousandScreamsSetPiece
    {
        // Rename ThousandScreamVisage*.png -> ThousandScreamsVisage*.png to match
        public override string Texture => "WarpedAtlas/Content/Assets/ThousandScreamsVisage";

        public override void SetStaticDefaults()
        {
            // Uncomment if your player's vanilla forehead or chin pokes out behind the skull mask
            ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 30;
            Item.defense = 18;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Melee) += 0.12f;
            player.statLifeMax2 += 40;
        }
    }

    [AutoloadEquip(EquipType.Body)]
    public class ThousandScreamsHarness : ThousandScreamsSetPiece
    {
        public override string Texture => "WarpedAtlas/Content/Assets/ThousandScreamsHarness";

        public override void SetStaticDefaults()
        {
            ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;
            ArmorIDs.Body.Sets.HidesArms[Item.bodySlot] = true;
        }
        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 20;
            Item.defense = 24;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.endurance += 0.08f;
            player.GetCritChance(DamageClass.Melee) += 10f;
        }
    }
    [AutoloadEquip(EquipType.Legs)]
    public class ThousandScreamsGreaves : ThousandScreamsSetPiece
    {
        public override string Texture => "WarpedAtlas/Content/Assets/ThousandScreamsGreaves";

        public override void SetStaticDefaults()
        {
            // Uncomment if any bare leg/ankle skin pokes through during walk frames
            // ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 18;
            Item.defense = 18;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.buyPrice(gold: 16);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.16f;
            player.GetArmorPenetration(DamageClass.Generic) += 10f;
        }
    }

    #endregion

    #region Set 2 (Druid): The Great One's Coat (White Werewolf)

    public abstract class GreatOnesCoatSetPiece : AtlasSetItem
    {
        public override string SetId => "GreatOnesCoat";
        public override string SetTitle => "The Great One's Coat";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<GreatOnesCowl>(),
            ModContent.ItemType<GreatOnesPelt>(),
            ModContent.ItemType<GreatOnesTreads>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Primal Damage, +1 Max Minion, +60 Max Spirit Ward"),
            (3, "Turns your Werewolf pure arctic white; +25% Primal Attack Speed, +20% Claw Reach, and Crits unleash a Lunar Howl nova")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<ClassSetBonusPlayer>();
            var primal = ModContent.GetInstance<DruidPrimalDamageClass>();

            if (equippedCount >= 2)
            {
                sp.HasGreatOnesCoat2 = true;
                player.GetDamage(primal) += 0.20f;
                player.maxMinions += 1;
                player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 60;
            }
            if (equippedCount >= 3)
            {
                sp.HasGreatOnesCoat3 = true;
                player.GetAttackSpeed(primal) += 0.25f;
                player.GetModPlayer<DruidPassivePlayer>().BonusClawScale += 0.20f;
            }
        }
    }

    public class GreatOnesCowl : GreatOnesCoatSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FrostHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.FrostHelmet);
            Item.defense = 18;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 18);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance<DruidPrimalDamageClass>() += 10f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 45;
        }
    }

    public class GreatOnesPelt : GreatOnesCoatSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FlinxFurCoat;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.FlinxFurCoat);
            Item.defense = 24;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage<DruidPrimalDamageClass>() += 0.14f;
            player.maxMinions += 1;
            player.statLifeMax2 += 50;
        }
    }

    public class GreatOnesTreads : GreatOnesCoatSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FrostLeggings;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.FrostLeggings);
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

    #region Set 3 (Amazon): The Mantle of Legends (Halved Throw Time, 4-Spear Volley, Vampire Leech)

    public abstract class MantleOfLegendsSetPiece : AtlasSetItem
    {
        public override string SetId => "MantleOfLegends";
        public override string SetTitle => "The Mantle of Legends";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<MantleOfLegendsCirclet>(),
            ModContent.ItemType<MantleOfLegendsCuirass>(),
            ModContent.ItemType<MantleOfLegendsTreads>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Spear Damage, +12% Evasion Chance, +15% Movement Speed"),
            (3, "Halves Spear throw time, hurls a 4-spear volley per throw, and leeches Life on hit like Vampire Knives")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<ClassSetBonusPlayer>();
            if (equippedCount >= 2)
            {
                sp.HasMantleOfLegends2 = true;
                player.GetDamage<AmazonSpearDamageClass>() += 0.20f;
                player.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.12f;
                player.moveSpeed += 0.15f;
            }
            if (equippedCount >= 3)
            {
                sp.HasMantleOfLegends3 = true;
            }
        }
    }

    public class MantleOfLegendsCirclet : MantleOfLegendsSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedHelmet;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.HallowedHelmet);
            Item.defense = 18;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance<AmazonSpearDamageClass>() += 12f;
            player.GetArmorPenetration(DamageClass.Generic) += 12f;
        }
    }

    public class MantleOfLegendsCuirass : MantleOfLegendsSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedPlateMail;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.HallowedPlateMail);
            Item.defense = 26;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 26);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage<AmazonSpearDamageClass>() += 0.15f;
            player.statLifeMax2 += 60;
        }
    }

    public class MantleOfLegendsTreads : MantleOfLegendsSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedGreaves;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.HallowedGreaves);
            Item.defense = 20;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.18f;
            player.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.08f;
        }
    }

    #endregion

    public class ClassSetsTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "classsets";
        public override string Usage => "/classsets [barb | druid | amazon | all]";
        public override string Description => "Spawns The Roar of a Thousand Screams, The Great One's Coat, and The Mantle of Legends sets for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "all";
            var src = caller.Player.GetSource_Misc("ClassSetsTest");

            if (arg is "barb" or "singer" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ThousandScreamsVisage>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ThousandScreamsHarness>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<ThousandScreamsGreaves>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<Weapons.SeismicCry>());
            }
            if (arg is "druid" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<GreatOnesCowl>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<GreatOnesPelt>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<GreatOnesTreads>());
            }
            if (arg is "amazon" or "all")
            {
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MantleOfLegendsCirclet>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MantleOfLegendsCuirass>());
                caller.Player.QuickSpawnItem(src, ModContent.ItemType<MantleOfLegendsTreads>());
            }

            caller.Reply($"Granted Class Set gear ({arg})!", Color.LimeGreen);
        }
    }
}