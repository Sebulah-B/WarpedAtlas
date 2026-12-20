using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;
using WarpedAtlas.Content.Items;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.UI.Theme;

namespace WarpedAtlas.Content.UI
{
    public class AtlasAscendancyUI : UIState
    {
        private readonly string[] SlotLabels = { "Ultimate (North)", "Offense (East)", "Utility (South)", "Defense (West)" };

        public override void Draw(SpriteBatch spriteBatch) {
            Player player = Main.LocalPlayer;
            var modPlayer = player.GetModPlayer<AtlasProgressionPlayer>();

            Rectangle panelRect = new Rectangle(Main.screenWidth / 2 - 280, Main.screenHeight / 2 - 230, 560, 460);

            if (panelRect.Contains(Main.MouseScreen.ToPoint())) {
                player.mouseInterface = true;
            }

            // Mesoamerican layered frame
            AtlasUITheme.DrawSolidRect(spriteBatch, panelRect, AtlasUITheme.ObsidianBg);
            AtlasUITheme.DrawBorder(spriteBatch, panelRect, 2, AtlasUITheme.StoneBorderOuter);
            Rectangle inner = new Rectangle(panelRect.X + 2, panelRect.Y + 2, panelRect.Width - 4, panelRect.Height - 4);
            AtlasUITheme.DrawBorder(spriteBatch, inner, 2, AtlasUITheme.StoneBorderInner);
            Rectangle trim = new Rectangle(panelRect.X + 4, panelRect.Y + 4, panelRect.Width - 8, panelRect.Height - 8);
            AtlasUITheme.DrawBorder(spriteBatch, trim, 1, AtlasUITheme.GoldTrimDim);
            AtlasUITheme.DrawCornerAccents(spriteBatch, inner, 4, AtlasUITheme.GoldTrim);

            Vector2 center = panelRect.Center.ToVector2();
            Utils.DrawBorderStringBig(spriteBatch, "ASCENDANCY TABLET", new Vector2(center.X, panelRect.Y + 38), AtlasUITheme.TextGold, 0.6f, 0.5f, 0.5f);
            Utils.DrawBorderString(spriteBatch, "Slot Ascendancy Jewels | Press 'V' to Unleash North Ultimate", new Vector2(center.X, panelRect.Bottom - 28), AtlasUITheme.TextMuted, 0.85f, 0.5f, 0.5f);

            Vector2[] slotCenters = {
                center + new Vector2(0, -110),
                center + new Vector2(130, 10),
                center + new Vector2(0, 130),
                center + new Vector2(-130, 10)
            };

            Vector2 crestCenter = center + new Vector2(0, 10);
            foreach (Vector2 pos in slotCenters) {
                AtlasUITheme.DrawUILine(spriteBatch, crestCenter, pos, AtlasUITheme.GoldTrimDim, 3f);
            }

            // Center Class Crest
            Rectangle crestRect = new Rectangle((int)center.X - 28, (int)center.Y - 18, 56, 56);
            AtlasUITheme.DrawSolidRect(spriteBatch, crestRect, AtlasUITheme.StoneSurface);
            AtlasUITheme.DrawBorder(spriteBatch, crestRect, 2, AtlasUITheme.GoldTrim);
            AtlasUITheme.DrawCornerAccents(spriteBatch, crestRect, 3, AtlasUITheme.JadeActive);

            int hoveredSlot = -1;
            for (int i = 0; i < 4; i++) {
                Rectangle slotRect = new Rectangle((int)slotCenters[i].X - 30, (int)slotCenters[i].Y - 30, 60, 60);
                bool isHovered = slotRect.Contains(Main.MouseScreen.ToPoint());
                if (isHovered) hoveredSlot = i;

                Color borderColor = isHovered
                    ? AtlasUITheme.TextPrimary
                    : (i == 0 ? AtlasUITheme.JadeActive : AtlasUITheme.GoldTrimDim);

                AtlasUITheme.DrawSolidRect(spriteBatch, slotRect, isHovered ? AtlasUITheme.StoneHover : AtlasUITheme.StoneSurface);
                AtlasUITheme.DrawBorder(spriteBatch, slotRect, 2, borderColor);
                AtlasUITheme.DrawCornerAccents(spriteBatch, slotRect, 3, AtlasUITheme.GoldTrim);
                Utils.DrawBorderString(spriteBatch, SlotLabels[i], new Vector2(slotCenters[i].X, slotRect.Y - 14), borderColor, 0.75f, 0.5f, 0.5f);

                Item slottedItem = modPlayer.AscendancyLoadout[i];
                if (slottedItem != null && !slottedItem.IsAir) {
                    Main.instance.LoadItem(slottedItem.type);
                    Texture2D itemTex = TextureAssets.Item[slottedItem.type].Value;
                    float scale = Math.Min(1.35f, 40f / Math.Max(itemTex.Width, itemTex.Height));
                    spriteBatch.Draw(itemTex, slotCenters[i], null, Color.White, 0f, itemTex.Size() / 2f, scale, SpriteEffects.None, 0f);
                }

                if (isHovered && Main.mouseLeft && Main.mouseLeftRelease) {
                    HandleSlotClick(modPlayer, i);
                }
            }

            if (hoveredSlot != -1) {
                Item item = modPlayer.AscendancyLoadout[hoveredSlot];
                if (item != null && !item.IsAir) {
                    Main.HoverItem = item.Clone();
                    Main.hoverItemName = item.Name;
                } else {
                    Main.instance.MouseText($"Empty {SlotLabels[hoveredSlot]} Socket\nClick with an Ascendancy Jewel while inventory is open");
                }
            }
        }

        private void HandleSlotClick(AtlasProgressionPlayer modPlayer, int slotIndex) {
            Item mouseItem = Main.mouseItem;
            Item currentSlotted = modPlayer.AscendancyLoadout[slotIndex];

            if (mouseItem.IsAir && currentSlotted != null && !currentSlotted.IsAir) {
                Main.playerInventory = true;
                Main.mouseItem = currentSlotted.Clone();
                modPlayer.AscendancyLoadout[slotIndex].TurnToAir();
                SoundEngine.PlaySound(SoundID.Grab);
            }
            else if (!mouseItem.IsAir && mouseItem.ModItem is AscendancyJewelItem jewel && jewel.CanSocketInSlot(slotIndex)) {
                Item temp = currentSlotted != null && !currentSlotted.IsAir ? currentSlotted.Clone() : new Item();
                modPlayer.AscendancyLoadout[slotIndex] = mouseItem.Clone();
                Main.mouseItem = temp;
                SoundEngine.PlaySound(SoundID.Item37);
            }
        }
    }
}