using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using SubworldLibrary;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Systems;

namespace WarpedAtlas.Content.Items
{
    public class WaystoneBase : ModItem
    {
        public override string Texture => "Terraria/Images/Item_3828";

        public override void SetDefaults() {
            Item.width = 24;
            Item.height = 24;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.Blue;
            Item.value = Item.sellPrice(0, 0, 50, 0);
            Item.useAnimation = 30;
            Item.useTime = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.consumable = false;
        }

        public override bool CanRightClick() {
            return false;
        }

        public override bool? UseItem(Player player) {
            if (player.whoAmI == Main.myPlayer) {
                if (SubworldSystem.AnyActive()) {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    Main.NewText("Return to the Sky Hub (Map Altar or Settings -> Return) before using a Codex Slab.", 255, 160, 90);
                    return false;
                }

                if (BaseDungeonSubworld.ActiveProfile == null) {
                    var uiSystem = ModContent.GetInstance<AtlasUISystem>();
                    if (uiSystem != null && uiSystem.AtlasMapInterface.CurrentState == null) {
                        uiSystem.AtlasPassiveInterface.SetState(null);
                        uiSystem.AtlasMapInterface.SetState(uiSystem.MapUIState);
                        Main.playerInventory = false;

                        Main.NewText("Map coordinates unselected. Opening the Warped Atlas...", 0, 191, 255);
                    }
                    return false;
                }

                if (Main.netMode != NetmodeID.Server) {
                    var uiSystem = ModContent.GetInstance<global::WarpedAtlas.Common.Systems.AtlasUISystem>();
                    if (uiSystem != null) {
                        uiSystem.AtlasMapInterface.SetState(null);
                    }
                }

                Item.stack--;
                if (Item.stack <= 0) {
                    Item.TurnToAir();
                }

                Main.NewText($"Codex Slab consumed! Opening a rift to {BaseDungeonSubworld.ActiveProfile.DisplayName}...", 0, 191, 255);
                SubworldSystem.Enter<BaseDungeonSubworld>();
                return true;
            }
            return base.UseItem(player);
        }
    }
}
