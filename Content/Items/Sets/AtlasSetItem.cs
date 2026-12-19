using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;

namespace WarpedAtlas.Content.Items.Sets
{
    public abstract class AtlasSetItem : ModItem
    {
        public static readonly Color SetGreen = new Color(45, 225, 65);
        public static readonly Color SetDim = new Color(130, 130, 130);
        public static readonly Color PartialBlue = new Color(110, 175, 255);

        public abstract string SetId { get; }
        public abstract string SetTitle { get; }
        public abstract int[] SetPieceTypes { get; }
        public virtual string PartialPieceBonusText => "";
        public abstract (int RequiredPieces, string Description)[] SetThresholdDescriptions { get; }

        public virtual void ApplySetThresholdBonuses(Player player, int equippedCount) { }

        public int GetEquippedSetCount(Player player)
        {
            int count = 0;
            for (int slot = 0; slot <= 9; slot++)
            {
                if (player.armor[slot]?.ModItem is AtlasSetItem setItem && setItem.SetId == SetId)
                {
                    count++;
                }
            }

            if (player.HeldItem?.ModItem is AtlasSetItem heldSet && heldSet.SetId == SetId)
            {
                count++;
            }

            Item offhand = player.GetModPlayer<BarbarianPassivePlayer>().OffhandMightyItem;
            if (offhand != null && !offhand.IsAir && offhand.ModItem is AtlasSetItem offhandSet && offhandSet.SetId == SetId && offhand.type != player.HeldItem?.type)
            {
                count++;
            }

            return count;
        }

        public bool IsPieceEquipped(Player player, int pieceType)
        {
            for (int slot = 0; slot <= 9; slot++)
            {
                if (player.armor[slot]?.type == pieceType)
                {
                    return true;
                }
            }

            Item offhand = player.GetModPlayer<BarbarianPassivePlayer>().OffhandMightyItem;
            return player.HeldItem?.type == pieceType || offhand?.type == pieceType;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            Player player = Main.LocalPlayer;
            int equippedCount = GetEquippedSetCount(player);

            tooltips.RemoveAll(line => line.Name == "SetBonus" || line.Name == "Setbonus");

            foreach (TooltipLine line in tooltips)
            {
                if (line.Mod == "Terraria" && line.Name == "ItemName")
                {
                    line.OverrideColor = SetGreen;
                }
                else if (line.Name is "Damage" or "CritChance" or "Speed" or "Knockback" or "Tooltip0" or "Tooltip1" or "Tooltip2")
                {
                    line.OverrideColor = PartialBlue;
                }
            }

            if (!string.IsNullOrEmpty(PartialPieceBonusText))
            {
                bool partialActive = equippedCount >= 2;
                tooltips.Add(new TooltipLine(Mod, "SetPartialBonus", $"(2) Piece Bonus: {PartialPieceBonusText}")
                {
                    OverrideColor = partialActive ? PartialBlue : SetDim
                });
            }

            foreach (var (req, desc) in SetThresholdDescriptions)
            {
                bool unlocked = equippedCount >= req;
                tooltips.Add(new TooltipLine(Mod, $"SetBonus_{req}", $"({req}) Set: {desc}")
                {
                    OverrideColor = unlocked ? SetGreen : SetDim
                });
            }

            tooltips.Add(new TooltipLine(Mod, "SetHeader", $"{SetTitle} ({equippedCount}/{SetPieceTypes.Length})")
            {
                OverrideColor = new Color(235, 195, 75)
            });

            foreach (int pieceType in SetPieceTypes)
            {
                bool isWorn = IsPieceEquipped(player, pieceType);
                string pieceName = Lang.GetItemNameValue(pieceType);

                tooltips.Add(new TooltipLine(Mod, $"SetPiece_{pieceType}", "  " + pieceName)
                {
                    OverrideColor = isWorn ? SetGreen : SetDim
                });
            }
        }
    }
}