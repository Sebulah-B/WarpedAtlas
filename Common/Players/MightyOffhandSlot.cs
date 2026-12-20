using Terraria;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;

namespace WarpedAtlas.Common.Players
{
    public class MightyOffhandSlot : ModAccessorySlot
    {
        public override bool DrawVanitySlot => false;
        public override bool DrawDyeSlot => false;

        public override bool IsEnabled()
        {
            return Player.GetModPlayer<BarbarianPassivePlayer>().KingOfTheHillUnlocked;
        }

        public override bool CanAcceptItem(Item checkItem, AccessorySlotType context)
        {
            return checkItem.ModItem is IMightyWeapon;
        }

        public override bool ModifyDefaultSwapSlot(Item item, int accSlotToSwapTo)
        {
            return item.ModItem is IMightyWeapon;
        }

        public override void ApplyEquipEffects()
        {
            if (FunctionalItem != null && !FunctionalItem.IsAir && FunctionalItem.ModItem is IMightyWeapon)
            {
                Player.GetModPlayer<BarbarianPassivePlayer>().OffhandMightyItem = FunctionalItem;
            }
        }

        public override void OnMouseHover(AccessorySlotType context)
        {
            if (context == AccessorySlotType.FunctionalSlot)
            {
                Main.hoverItemName = "Mighty Off-Hand";
            }
        }
    }
}