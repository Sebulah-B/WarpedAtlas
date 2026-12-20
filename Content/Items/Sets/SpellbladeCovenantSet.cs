using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Items.Sets
{
    public abstract class RunicCovenantSetPiece : AtlasSetItem
    {
        public override string SetId => "RunicCovenant";
        public override string SetTitle => "Vestments of the Runic Covenant";

        public override int[] SetPieceTypes => new[]
        {
            ModContent.ItemType<RunicCovenantHood>(),
            ModContent.ItemType<RunicCovenantCuirass>(),
            ModContent.ItemType<RunicCovenantGreaves>(),
            ModContent.ItemType<SealOfTheRunicCovenant>()
        };

        public override (int RequiredPieces, string Description)[] SetThresholdDescriptions => new[]
        {
            (2, "+20% Spellblade Damage, +80 Max Energy Shield, and +20% Imbuement Power"),
            (3, "Imbuing a Spellblade costs 0 Mana and unleashes a 150px elemental pulse; +10% Endurance while Imbued"),
            (4, "Holding or casting Seal of the Runic Covenant grants Tri-Runic Convergence alongside the Seal buff (all 3 Imbuements active at once + Triad Volley every 3rd swing)")
        };

        public override void ApplySetThresholdBonuses(Player player, int equippedCount)
        {
            var sp = player.GetModPlayer<SpellbladePassivePlayer>();
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();

            if (equippedCount >= 2)
            {
                sp.HasCovenant2Pc = true;
                player.GetDamage<SpellbladeDamageClass>() += 0.20f;
                prog.MaxEnergyShield += 80;
                sp.BonusImbuementPower += 0.20f;
            }

            if (equippedCount >= 3)
            {
                sp.HasCovenant3Pc = true;
            }

            if (equippedCount >= 4)
            {
                sp.Holding4PcCovenantSeal = true;
                player.AddBuff(ModContent.BuffType<CovenantConvergenceBuff>(), 2);
            }
        }
    }

    public class RunicCovenantHood : RunicCovenantSetPiece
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
            player.GetDamage<SpellbladeDamageClass>() += 0.12f;
            player.GetCritChance<SpellbladeDamageClass>() += 10f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 65;
        }
    }

    public class RunicCovenantCuirass : RunicCovenantSetPiece
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedPlateMail;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.HallowedPlateMail);
            Item.defense = 25;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 24);
        }

        public override void UpdateEquip(Player player)
        {
            player.GetAttackSpeed<SpellbladeDamageClass>() += 0.12f;
            player.endurance += 0.08f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 95;
        }
    }

    public class RunicCovenantGreaves : RunicCovenantSetPiece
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
            player.moveSpeed += 0.16f;
            player.statManaMax2 += 50;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 65;
        }
    }

    /// <summary>
    /// 4th Set Piece & Affix-Rollable Runic Seal for Vestments of the Runic Covenant.
    /// </summary>
    public class SealOfTheRunicCovenant : RunicCovenantSetPiece, ISpellbladeSeal
    {
        public int SealId => 6;
        public override string Texture => "Terraria/Images/Item_" + ItemID.CelestialEmblem;

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.noMelee = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 20);
        }

        public override bool? UseItem(Player player)
        {
            bool hasFullSet = GetEquippedSetCount(player) >= 4;
            return player.GetModPlayer<SpellbladePassivePlayer>().ActivateSeal(
                SealId,
                manaCost: 25,
                sourceSeal: Item,
                triggerCovenant4Pc: hasFullSet
            );
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "SealDesc", "[Runic Seal] Spend 25 Mana: Grants +16% Spellblade Damage, +14 Defense, +65 Max ES & +6 Mana Regen for 15s.") { OverrideColor = Color.Cyan });
            tooltips.Add(new TooltipLine(Mod, "SealSetTrigger", "With (4) Covenant pieces, casting refreshes Tri-Runic Convergence alongside the Seal buff.") { OverrideColor = new Color(165, 235, 255) });
            base.ModifyTooltips(tooltips);
        }
    }
}