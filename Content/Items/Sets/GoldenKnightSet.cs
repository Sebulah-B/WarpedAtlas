using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Buffs;

namespace WarpedAtlas.Content.Items.Sets
{
    public abstract class GoldenKnightSetPiece : AtlasSetItem
    {
        public override string SetId => "GoldenKnight";
        public override string SetTitle => "Regalia of the Gilded Sovereign";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<GoldenKnightHelm>(),
            ModContent.ItemType<GoldenKnightPlate>(),
            ModContent.ItemType<GoldenKnightGreaves>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+15% Melee Damage, +25 Armor Penetration, and Knockback Immunity"),
            (3, "+20% Damage Reduction, +25% Melee Damage, +6 Life Regen, On Fire! Immunity, and Solar Sovereign Aura")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            if (equippedCount >= 2)
            {
                player.GetDamage(DamageClass.Melee) += 0.15f;
                player.GetArmorPenetration(DamageClass.Generic) += 25f;
                player.noKnockback = true;
            }

            if (equippedCount >= 3)
            {
                player.AddBuff(ModContent.BuffType<SolarSovereignBuff>(), 2);
                player.endurance += 0.20f;
                player.GetDamage(DamageClass.Melee) += 0.25f;
                player.lifeRegen += 6;
                player.thorns += 1.0f;

                Lighting.AddLight(player.Center, 0.85f, 0.65f, 0.18f);
                if (Main.rand.NextBool(4))
                {
                    int dust = Dust.NewDust(
                        player.position,
                        player.width,
                        player.height,
                        DustID.GoldFlame,
                        0f,
                        -0.8f,
                        120,
                        default,
                        1.1f
                    );
                    Main.dust[dust].noGravity = true;
                    Main.dust[dust].velocity *= 0.4f;
                }
            }
        }
    }

    public class GoldenKnightHelm : GoldenKnightSetPiece
    {
        public override string Texture => "WarpedAtlas/Content/Assets/GoldenKnightHelm";
        public override string PartialPieceBonusText => "+15 Armor Penetration and +7% Melee Critical Strike Chance";

        public override void Load()
        {
            EquipLoader.AddEquipTexture(
                Mod,
                "WarpedAtlas/Content/Assets/GoldenKnightHelm_Head",
                EquipType.Head,
                this
            );
        }

        public override void SetStaticDefaults()
        {
            int headSlot = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Head);
            if (headSlot >= 0)
            {
                ArmorIDs.Head.Sets.DrawHead[headSlot] = false;
            }
        }

        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 24;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.Red;
            Item.defense = 14;
            Item.headSlot = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Head);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetCritChance(DamageClass.Melee) += 8f;
            player.aggro += 250;

            if (GetEquippedSetCount(player) >= 2)
            {
                player.GetArmorPenetration(DamageClass.Melee) += 15f;
                player.GetCritChance(DamageClass.Melee) += 7f;
            }
        }
    }

    public class GoldenKnightPlate : GoldenKnightSetPiece
    {
        public override string Texture => "WarpedAtlas/Content/Assets/GoldenKnightPlate";
        public override string PartialPieceBonusText => "+10% Damage Reduction and +10 Defense";

        public override void Load()
        {
            EquipLoader.AddEquipTexture(
                Mod,
                "WarpedAtlas/Content/Assets/GoldenKnightPlate_Body",
                EquipType.Body,
                this
            );
        }

        public override void SetDefaults()
        {
            Item.width = 30;
            Item.height = 20;
            Item.value = Item.sellPrice(gold: 8);
            Item.rare = ItemRarityID.Red;
            Item.defense = 22;
            Item.bodySlot = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Body);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetDamage(DamageClass.Melee) += 0.12f;
            player.statLifeMax2 += 50;

            if (GetEquippedSetCount(player) >= 2)
            {
                player.endurance += 0.10f;
                player.statDefense += 10;
            }
        }
    }

    public class GoldenKnightGreaves : GoldenKnightSetPiece
    {
        public override string Texture => "WarpedAtlas/Content/Assets/GoldenKnightGreaves";
        public override string PartialPieceBonusText => "+50 Maximum Life and +10% Movement Speed";

        public override void Load()
        {
            EquipLoader.AddEquipTexture(
                Mod,
                "WarpedAtlas/Content/Assets/GoldenKnightGreaves_Legs",
                EquipType.Legs,
                this
            );
        }

        public override void SetDefaults()
        {
            Item.width = 22;
            Item.height = 18;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.Red;
            Item.defense = 16;
            Item.legSlot = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Legs);
        }

        public override void UpdateEquip(Player player)
        {
            player.moveSpeed += 0.12f;
            player.GetAttackSpeed(DamageClass.Melee) += 0.10f;

            if (GetEquippedSetCount(player) >= 2)
            {
                player.statLifeMax2 += 50;
                player.moveSpeed += 0.10f;
            }
        }
    }
}