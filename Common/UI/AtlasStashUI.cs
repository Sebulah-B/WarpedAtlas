using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Common.UI.Theme;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems;

namespace WarpedAtlas.Common.UI
{
    public class AtlasStashUI : UIState
    {
        private const int Columns = 10;
        private const int Rows = 10;
        private const int SlotSize = 44;
        private const int SlotGap = 4;

        public override void Draw(SpriteBatch spriteBatch) {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            if (player.chest != -1) player.chest = -1;

            if (!Main.playerInventory) {
                ModContent.GetInstance<AtlasUISystem>().CloseNativeStashUI();
                return;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.StashItems == null || prog.StashItems.Length < 100) {
                prog.StashItems = new Item[100];
            }
            for (int i = 0; i < 100; i++) {
                if (prog.StashItems[i] == null) {
                    prog.StashItems[i] = new Item();
                    prog.StashItems[i].TurnToAir();
                }
            }

            int gridWidth = Columns * SlotSize + (Columns - 1) * SlotGap;
            int gridHeight = Rows * SlotSize + (Rows - 1) * SlotGap;
            int panelWidth = gridWidth + 40;
            int panelHeight = gridHeight + 92;

            int panelX = (Main.screenWidth - panelWidth) / 2;
            int minSafeY = 256;
            int maxSafeY = Math.Max(minSafeY, Main.screenHeight - panelHeight - 12);
            int panelY = Math.Clamp((Main.screenHeight - panelHeight) / 2 + 60, minSafeY, maxSafeY);

            Rectangle panelRect = new Rectangle(panelX, panelY, panelWidth, panelHeight);
            Point mousePoint = Main.MouseScreen.ToPoint();

            if (panelRect.Contains(mousePoint)) {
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

            // Header
            Utils.DrawBorderStringBig(spriteBatch, "THE SACRED VAULT", new Vector2(panelX + 20f, panelY + 26f), AtlasUITheme.TextGold, 0.50f, 0f, 0.5f);

            Rectangle sortBtn = new Rectangle(panelX + panelWidth - 204, panelY + 12, 150, 28);
            bool hoverSort = sortBtn.Contains(mousePoint);
            AtlasUITheme.DrawSolidRect(spriteBatch, sortBtn, hoverSort ? AtlasUITheme.StoneHover : AtlasUITheme.StoneSurface);
            AtlasUITheme.DrawBorder(spriteBatch, sortBtn, 2, hoverSort ? AtlasUITheme.GoldTrim : AtlasUITheme.GoldTrimDim);
            Utils.DrawBorderString(spriteBatch, "Deposit Currency", sortBtn.Center.ToVector2(), hoverSort ? AtlasUITheme.TextGold : AtlasUITheme.TextPrimary, 0.76f, 0.5f, 0.45f);
            if (hoverSort && Main.mouseLeft && Main.mouseLeftRelease) {
                DepositCraftingCurrencies(player, prog);
            }

            Rectangle closeBtn = new Rectangle(panelX + panelWidth - 46, panelY + 12, 28, 28);
            bool hoverClose = closeBtn.Contains(mousePoint);
            AtlasUITheme.DrawSolidRect(spriteBatch, closeBtn, hoverClose ? AtlasUITheme.CrimsonDanger : AtlasUITheme.StoneSurface);
            AtlasUITheme.DrawBorder(spriteBatch, closeBtn, 2, hoverClose ? AtlasUITheme.TextPrimary : AtlasUITheme.GoldTrimDim);
            Utils.DrawBorderString(spriteBatch, "X", closeBtn.Center.ToVector2(), AtlasUITheme.TextPrimary, 0.85f, 0.5f, 0.45f);
            if (hoverClose && Main.mouseLeft && Main.mouseLeftRelease) {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<AtlasUISystem>().CloseNativeStashUI();
                return;
            }

            int startX = panelX + 20;
            int startY = panelY + 50;
            int hoveredSlot = -1;

            for (int i = 0; i < 100; i++) {
                int col = i % Columns;
                int row = i / Columns;

                Rectangle slotRect = new Rectangle(
                    startX + col * (SlotSize + SlotGap),
                    startY + row * (SlotSize + SlotGap),
                    SlotSize,
                    SlotSize
                );

                bool isHovered = slotRect.Contains(mousePoint);
                if (isHovered) hoveredSlot = i;

                Item item = prog.StashItems[i];
                Color slotBg = isHovered ? AtlasUITheme.StoneHover : AtlasUITheme.StoneSurface;
                Color slotBorder = isHovered ? AtlasUITheme.GoldTrim : AtlasUITheme.StoneBorderInner;

                if (item != null && !item.IsAir) {
                    if (item.TryGetGlobalItem<global::WarpedAtlas.Common.Globals.AtlasGlobalItem>(out var globalItem)) {
                        if (globalItem.CurrentTier == global::WarpedAtlas.Common.Globals.ItemTier.Rare) slotBorder = isHovered ? AtlasUITheme.TextPrimary : AtlasUITheme.GoldTrim;
                        else if (globalItem.CurrentTier == global::WarpedAtlas.Common.Globals.ItemTier.Magic) slotBorder = isHovered ? AtlasUITheme.TextPrimary : AtlasUITheme.JadeActive;
                    }
                }

                AtlasUITheme.DrawSolidRect(spriteBatch, slotRect, slotBg);
                AtlasUITheme.DrawBorder(spriteBatch, slotRect, isHovered ? 2 : 1, slotBorder);

                if (item != null && !item.IsAir) {
                    Main.instance.LoadItem(item.type);
                    Texture2D itemTex = TextureAssets.Item[item.type].Value;
                    Rectangle frame = Main.itemAnimations[item.type] != null
                        ? Main.itemAnimations[item.type].GetFrame(itemTex)
                        : itemTex.Frame();

                    float scale = 1f;
                    int maxDim = Math.Max(frame.Width, frame.Height);
                    if (maxDim > 32) scale = 32f / maxDim;

                    Vector2 drawCenter = slotRect.Center.ToVector2();
                    spriteBatch.Draw(itemTex, drawCenter, frame, item.GetAlpha(Color.White), 0f, frame.Size() * 0.5f, scale, SpriteEffects.None, 0f);
                    if (item.color != Color.Transparent) {
                        spriteBatch.Draw(itemTex, drawCenter, frame, item.GetColor(Color.White), 0f, frame.Size() * 0.5f, scale, SpriteEffects.None, 0f);
                    }

                    if (item.stack > 1) {
                        Utils.DrawBorderString(spriteBatch, item.stack.ToString(), new Vector2(slotRect.X + 6, slotRect.Bottom - 20), AtlasUITheme.TextPrimary, 0.75f);
                    }
                }
            }

            if (hoveredSlot != -1) {
                Item slotItem = prog.StashItems[hoveredSlot];

                if (Main.mouseLeft && Main.mouseLeftRelease) {
                    HandleLeftClick(player, prog, hoveredSlot);
                } else if (Main.mouseRight && Main.mouseRightRelease) {
                    HandleRightClick(prog, hoveredSlot);
                }

                if (slotItem != null && !slotItem.IsAir) {
                    Main.HoverItem = slotItem.Clone();
                    Main.hoverItemName = slotItem.Name;
                }
            }

            Utils.DrawBorderString(spriteBatch, "L-Click: Place/Swap  |  Shift-Click: Quick Move  |  R-Click: Take 1", new Vector2(panelX + panelWidth / 2f, panelRect.Bottom - 16f), AtlasUITheme.TextMuted, 0.72f, 0.5f, 0.5f);
        }

        private void HandleLeftClick(Player player, AtlasProgressionPlayer prog, int index) {
            Item slotItem = prog.StashItems[index];
            Item mouseItem = Main.mouseItem;

            if (ItemSlot.ShiftInUse && slotItem != null && !slotItem.IsAir && mouseItem.IsAir) {
                Item leftover = player.GetItem(player.whoAmI, slotItem.Clone(), GetItemSettings.InventoryEntityToPlayerInventorySettings);
                if (leftover.IsAir || leftover.stack <= 0) {
                    prog.StashItems[index].TurnToAir();
                } else {
                    prog.StashItems[index] = leftover;
                }
                SoundEngine.PlaySound(SoundID.Grab);
                return;
            }

            if (!mouseItem.IsAir && !slotItem.IsAir && mouseItem.type == slotItem.type && slotItem.stack < slotItem.maxStack) {
                int space = slotItem.maxStack - slotItem.stack;
                int toMove = Math.Min(space, mouseItem.stack);
                slotItem.stack += toMove;
                mouseItem.stack -= toMove;
                if (mouseItem.stack <= 0) mouseItem.TurnToAir();
                SoundEngine.PlaySound(SoundID.Grab);
                return;
            }

            Item temp = slotItem != null && !slotItem.IsAir ? slotItem.Clone() : new Item();
            prog.StashItems[index] = mouseItem != null && !mouseItem.IsAir ? mouseItem.Clone() : new Item();
            Main.mouseItem = temp;
            SoundEngine.PlaySound(SoundID.Grab);
        }

        private void HandleRightClick(AtlasProgressionPlayer prog, int index) {
            Item slotItem = prog.StashItems[index];
            if (slotItem == null || slotItem.IsAir) return;

            if (Main.mouseItem.IsAir) {
                Main.mouseItem = slotItem.Clone();
                Main.mouseItem.stack = 1;
                slotItem.stack--;
                if (slotItem.stack <= 0) slotItem.TurnToAir();
                SoundEngine.PlaySound(SoundID.MenuTick);
            } else if (Main.mouseItem.type == slotItem.type && Main.mouseItem.stack < Main.mouseItem.maxStack) {
                Main.mouseItem.stack++;
                slotItem.stack--;
                if (slotItem.stack <= 0) slotItem.TurnToAir();
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }

        private void DepositCraftingCurrencies(Player player, AtlasProgressionPlayer prog) {
            bool movedAny = false;
            for (int inv = 0; inv < 50; inv++) {
                Item item = player.inventory[inv];
                if (item != null && !item.IsAir && item.ModItem != null && item.ModItem.Mod.Name == "WarpedAtlas" && item.maxStack > 1) {
                    for (int s = 0; s < 100 && item.stack > 0; s++) {
                        if (prog.StashItems[s].type == item.type && prog.StashItems[s].stack < prog.StashItems[s].maxStack) {
                            int transfer = Math.Min(item.stack, prog.StashItems[s].maxStack - prog.StashItems[s].stack);
                            prog.StashItems[s].stack += transfer;
                            item.stack -= transfer;
                            movedAny = true;
                        }
                    }
                    if (item.stack > 0) {
                        for (int s = 0; s < 100; s++) {
                            if (prog.StashItems[s].IsAir) {
                                prog.StashItems[s] = item.Clone();
                                item.TurnToAir();
                                movedAny = true;
                                break;
                            }
                        }
                    }
                    if (item.stack <= 0) item.TurnToAir();
                }
            }
            if (movedAny) SoundEngine.PlaySound(SoundID.Grab);
        }
    }
}
