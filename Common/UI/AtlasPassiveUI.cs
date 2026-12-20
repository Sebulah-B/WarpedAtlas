using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Common.UI.Theme;
using WarpedAtlas.Common.PassiveTree;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems;

namespace WarpedAtlas.Common.UI
{
    public class AtlasPassiveUI : UIState
    {
        private Vector2 panOffset;
        private Vector2 dragStart;
        private bool isDragging;
        private bool wasClick;
        private PassiveNode hoveredNode;
        public static float Zoom = 1f;

        public override void OnInitialize() {
            panOffset = new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
        }

        public override void OnActivate() {
            base.OnActivate();
            Main.playerInventory = false;
            Zoom = 1f;

            var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
            int rootId = prog.ChosenClass switch {
                "Warrior" => 1000,
                "Ranger" => 2000,
                "Sorcerer" => 3000,
                "Summoner" => 4000,
                "Druid" => 5000,
                "Amazon" => 6000,
                "Spellblade" => 7000,
                "Barbarian" => 8000,
                _ => 0
            };

            if (PassiveTreeRegistry.Nodes.TryGetValue(rootId, out var rootNode)) {
                Vector2 screenCenter = new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
                panOffset = screenCenter - (rootNode.Position * Zoom);
            } else {
                panOffset = new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
            }
        }

        public override void ScrollWheel(UIScrollWheelEvent evt) {
            base.ScrollWheel(evt);
            float oldZoom = Zoom;
            Zoom += evt.ScrollWheelValue > 0 ? 0.1f : -0.1f;
            Zoom = MathHelper.Clamp(Zoom, 0.15f, 2.0f);

            Vector2 mousePos = new Vector2(Main.mouseX, Main.mouseY);
            Vector2 mouseWorld = (mousePos - panOffset) / oldZoom;
            panOffset = mousePos - (mouseWorld * Zoom);
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            Main.LocalPlayer.mouseInterface = true;
            if (Main.LocalPlayer.controlInv) {
                ModContent.GetInstance<AtlasUISystem>().AtlasPassiveInterface.SetState(null);
                SoundEngine.PlaySound(SoundID.MenuClose);
                Main.LocalPlayer.controlInv = false;
            }
        }

        public override void Draw(SpriteBatch spriteBatch) {
            base.Draw(spriteBatch);
            Main.LocalPlayer.mouseInterface = true;

            Player player = Main.LocalPlayer;
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();

            if (Main.mouseLeft) {
                if (!isDragging) {
                    isDragging = true;
                    wasClick = true;
                    dragStart = Main.MouseScreen - panOffset;
                }
                panOffset = Main.MouseScreen - dragStart;
                if (Vector2.Distance(Main.MouseScreen, dragStart + panOffset) > 5f) wasClick = false;
            } else {
                if (isDragging && wasClick && hoveredNode != null) AttemptAllocateNode(prog, hoveredNode);
                isDragging = false;
            }

            if (Main.mouseRight && Main.mouseRightRelease) {
                ModContent.GetInstance<AtlasUISystem>().AtlasPassiveInterface.SetState(null);
                SoundEngine.PlaySound(SoundID.MenuClose);
                return;
            }

            hoveredNode = null;
            AtlasUITheme.DrawSolidRect(spriteBatch, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), AtlasUITheme.ObsidianBgDeep);

            int minId = 0, maxId = 9999;
            switch (prog.ChosenClass) {
                case "Warrior":    minId = 1000; maxId = 1999; break;
                case "Ranger":     minId = 2000; maxId = 2999; break;
                case "Sorcerer":   minId = 3000; maxId = 3999; break;
                case "Summoner":   minId = 4000; maxId = 4999; break;
                case "Druid":      minId = 5000; maxId = 5999; break;
                case "Amazon":     minId = 6000; maxId = 6999; break;
                case "Spellblade": minId = 7000; maxId = 7999; break;
                case "Barbarian":  minId = 8000; maxId = 8999; break;
            }

            // 1. DRAW CONNECTIONS
            foreach (var kvp in PassiveTreeRegistry.Nodes) {
                PassiveNode node = kvp.Value;
                if (node.Id < minId || node.Id > maxId) continue;

                Vector2 nodePos = (node.Position * Zoom) + panOffset;
                foreach (int connectedId in node.ConnectedNodes) {
                    if (connectedId < minId || connectedId > maxId) continue;
                    if (connectedId > node.Id) {
                        PassiveNode targetNode = PassiveTreeRegistry.Nodes[connectedId];
                        Vector2 targetPos = (targetNode.Position * Zoom) + panOffset;

                        bool bothAllocated = prog.AllocatedNodeIds.Contains(node.Id) && prog.AllocatedNodeIds.Contains(targetNode.Id);
                        Color lineColor = bothAllocated ? AtlasUITheme.GoldTrim : AtlasUITheme.StoneBorderInner * 0.65f;
                        AtlasUITheme.DrawUILine(spriteBatch, nodePos, targetPos, lineColor, (bothAllocated ? 6f : 4f) * Zoom);
                    }
                }
            }

            // 2. DRAW NODES
            foreach (var kvp in PassiveTreeRegistry.Nodes) {
                PassiveNode node = kvp.Value;
                if (node.Id < minId || node.Id > maxId) continue;

                Vector2 nodePos = (node.Position * Zoom) + panOffset;
                if (nodePos.X < -60 || nodePos.X > Main.screenWidth + 60 || nodePos.Y < -60 || nodePos.Y > Main.screenHeight + 60) continue;

                Texture2D iconTex = TextureAssets.Item[node.IconItemId].Value;
                int frameCount = Main.itemAnimations[node.IconItemId] != null ? Main.itemAnimations[node.IconItemId].FrameCount : 1;
                Rectangle sourceRect = iconTex.Frame(1, frameCount, 0, 0);

                bool isAllocated = prog.AllocatedNodeIds.Contains(node.Id);
                bool canAllocate = CanAllocate(prog, node.Id);
                bool isKeystone = node.Type == NodeType.Keystone;

                float baseNodeRadius = isKeystone ? 24f : 16f;
                float nodeSize = baseNodeRadius * Zoom;
                Rectangle nodeRect = new Rectangle(
                    (int)(nodePos.X - nodeSize),
                    (int)(nodePos.Y - nodeSize),
                    (int)(nodeSize * 2),
                    (int)(nodeSize * 2)
                );

                bool isHovered = nodeRect.Contains(Main.mouseX, Main.mouseY);
                if (isHovered) hoveredNode = node;

                Color iconColor;
                Color bgColor;
                Color borderColor;

                if (isAllocated) {
                    iconColor = Color.White;
                    bgColor = new Color(42, 34, 22, 245);
                    borderColor = isHovered ? AtlasUITheme.TextPrimary : AtlasUITheme.GoldTrim;
                } else if (canAllocate) {
                    iconColor = new Color(220, 220, 220, 255);
                    bgColor = isHovered ? AtlasUITheme.StoneHover : AtlasUITheme.StoneSurface;
                    borderColor = isHovered ? AtlasUITheme.TextPrimary : AtlasUITheme.JadeActive;
                } else {
                    iconColor = new Color(90, 90, 95, 130);
                    bgColor = AtlasUITheme.StoneLocked;
                    borderColor = isHovered ? AtlasUITheme.GoldTrimDim : AtlasUITheme.StoneBorderInner;
                }

                int pad = Math.Max(2, (int)(4 * Zoom));
                Rectangle frameRect = new Rectangle(
                    nodeRect.X - pad,
                    nodeRect.Y - pad,
                    nodeRect.Width + pad * 2,
                    nodeRect.Height + pad * 2
                );

                AtlasUITheme.DrawSolidRect(spriteBatch, frameRect, bgColor);
                AtlasUITheme.DrawBorder(spriteBatch, frameRect, Math.Max(1, (int)(2 * Zoom)), borderColor);

                if (isKeystone || isAllocated) {
                    int stud = Math.Max(2, (int)(3 * Zoom));
                    AtlasUITheme.DrawCornerAccents(spriteBatch, frameRect, stud, isAllocated ? AtlasUITheme.GoldTrim : AtlasUITheme.GoldTrimDim);
                }

                float maxIconDim = baseNodeRadius * 1.5f;
                float largestTexDim = Math.Max(sourceRect.Width, sourceRect.Height);
                float iconScale = Math.Min((maxIconDim / largestTexDim) * Zoom, 1.3f * Zoom);
                Vector2 origin = sourceRect.Size() / 2f;

                spriteBatch.Draw(iconTex, nodePos, sourceRect, iconColor, 0f, origin, iconScale, SpriteEffects.None, 0f);
            }

            // 3. DRAW FRAMED HUD HEADER
            DrawHudHeader(spriteBatch, prog);

            // 4. DRAW FRAMED TOOLTIP
            if (hoveredNode != null) {
                DrawNodeTooltip(spriteBatch, prog, hoveredNode);
            }
        }

        private void DrawHudHeader(SpriteBatch sb, AtlasProgressionPlayer prog) {
            long currentXp = prog.CurrentExp;
            long requiredXp = Math.Max(1L, prog.ExpToNextLevel);

            float xpPct = MathHelper.Clamp((float)((double)currentXp / requiredXp), 0f, 1f);
            string title = $"Class: {prog.ChosenClass} (Lv. {prog.Level})   |   Passive Points: {prog.TotalPassivePoints}";
            string xpLabel = $"XP: {currentXp:N0} / {requiredXp:N0} ({(int)(xpPct * 100f)}%)";
            string hint = "Drag to Pan  |  Scroll to Zoom  |  Right-Click to Exit";
            var font = FontAssets.MouseText.Value;

            Vector2 titleSize = font.MeasureString(title) * 0.96f;
            Vector2 hintSize = font.MeasureString(hint) * 0.76f;
            int boxW = (int)Math.Max(Math.Max(titleSize.X, hintSize.X), 340f) + 28;
            int boxH = 98;
            Rectangle hudRect = new Rectangle(16, 16, boxW, boxH);

            // Outer Mesoamerican frame
            AtlasUITheme.DrawSolidRect(sb, hudRect, AtlasUITheme.ObsidianBg);
            AtlasUITheme.DrawBorder(sb, hudRect, 2, AtlasUITheme.StoneBorderOuter);
            AtlasUITheme.DrawBorder(sb, new Rectangle(hudRect.X + 2, hudRect.Y + 2, hudRect.Width - 4, hudRect.Height - 4), 1, AtlasUITheme.GoldTrimDim);
            AtlasUITheme.DrawCornerAccents(sb, hudRect, 4, AtlasUITheme.GoldTrim);

            // Row 1: Class, Level & Passive Points
            Utils.DrawBorderString(sb, title, new Vector2(hudRect.X + 14, hudRect.Y + 10), prog.TotalPassivePoints > 0 ? AtlasUITheme.TextGold : AtlasUITheme.TextPrimary, 0.96f);

            // Row 2: XP Bar
            int barX = hudRect.X + 14;
            int barY = hudRect.Y + 40;
            int barW = boxW - 28;
            int barH = 18;
            Rectangle barRect = new Rectangle(barX, barY, barW, barH);

            AtlasUITheme.DrawSolidRect(sb, barRect, AtlasUITheme.ObsidianBgDeep);
            int fillW = (int)(barW * xpPct);
            if (fillW > 0) {
                AtlasUITheme.DrawSolidRect(sb, new Rectangle(barX, barY, fillW, barH), AtlasUITheme.JadeActive * 0.85f);
                AtlasUITheme.DrawSolidRect(sb, new Rectangle(barX, barY, fillW, 3), Color.White * 0.25f);
            }
            AtlasUITheme.DrawBorder(sb, barRect, 1, AtlasUITheme.GoldTrimDim);

            Vector2 xpSize = font.MeasureString(xpLabel) * 0.72f;
            Utils.DrawBorderString(
                sb,
                xpLabel,
                new Vector2(barX + (barW - xpSize.X) * 0.5f, barY + (barH - xpSize.Y) * 0.5f + 2f),
                AtlasUITheme.TextPrimary,
                0.72f
            );

            // Row 3: Controls Hint
            Utils.DrawBorderString(sb, hint, new Vector2(hudRect.X + 14, hudRect.Y + 68), AtlasUITheme.TextMuted, 0.76f);
        }

        private void DrawNodeTooltip(SpriteBatch sb, AtlasProgressionPlayer prog, PassiveNode node) {
            bool isAllocated = prog.AllocatedNodeIds.Contains(node.Id);
            bool canAllocate = CanAllocate(prog, node.Id);

            string statusText = isAllocated ? "[Allocated]" : canAllocate ? "[Click to Allocate]" : "[Locked]";
            Color statusColor = isAllocated ? AtlasUITheme.TextGold : canAllocate ? AtlasUITheme.JadeActive : AtlasUITheme.TextMuted;

            var font = FontAssets.MouseText.Value;
            Vector2 nameSize = font.MeasureString(node.Name) * 0.92f;
            Vector2 descSize = font.MeasureString(node.Description) * 0.80f;
            Vector2 statusSize = font.MeasureString(statusText) * 0.78f;

            int boxW = (int)Math.Max(nameSize.X, Math.Max(descSize.X, statusSize.X)) + 24;
            int boxH = (int)(nameSize.Y + descSize.Y + statusSize.Y) + 28;

            int x = Math.Clamp(Main.mouseX + 18, 12, Main.screenWidth - boxW - 12);
            int y = Math.Clamp(Main.mouseY + 18, 12, Main.screenHeight - boxH - 12);
            Rectangle tipRect = new Rectangle(x, y, boxW, boxH);

            AtlasUITheme.DrawSolidRect(sb, tipRect, AtlasUITheme.ObsidianBg);
            AtlasUITheme.DrawBorder(sb, tipRect, 2, AtlasUITheme.StoneBorderOuter);
            AtlasUITheme.DrawBorder(sb, new Rectangle(tipRect.X + 2, tipRect.Y + 2, tipRect.Width - 4, tipRect.Height - 4), 1, node.Type == NodeType.Keystone ? AtlasUITheme.GoldTrim : AtlasUITheme.GoldTrimDim);
            AtlasUITheme.DrawCornerAccents(sb, tipRect, 3, AtlasUITheme.GoldTrim);

            float cursorY = tipRect.Y + 10;
            Utils.DrawBorderString(sb, node.Name, new Vector2(tipRect.X + 12, cursorY), AtlasUITheme.TextGold, 0.92f);
            cursorY += nameSize.Y + 4;
            Utils.DrawBorderString(sb, node.Description, new Vector2(tipRect.X + 12, cursorY), AtlasUITheme.TextPrimary, 0.80f);
            cursorY += descSize.Y + 6;
            Utils.DrawBorderString(sb, statusText, new Vector2(tipRect.X + 12, cursorY), statusColor, 0.78f);
        }

        private bool CanAllocate(AtlasProgressionPlayer prog, int nodeId) {
            if (prog.AllocatedNodeIds.Contains(nodeId)) return false;
            foreach (int connectedId in PassiveTreeRegistry.Nodes[nodeId].ConnectedNodes) {
                if (prog.AllocatedNodeIds.Contains(connectedId)) return true;
            }
            return false;
        }

        private void AttemptAllocateNode(AtlasProgressionPlayer prog, PassiveNode node) {
            if (prog.TotalPassivePoints > 0 && CanAllocate(prog, node.Id)) {
                prog.AllocatedNodeIds.Add(node.Id);
                prog.TotalPassivePoints--;
                SoundEngine.PlaySound(SoundID.Unlock);
            } else if (prog.TotalPassivePoints <= 0 && CanAllocate(prog, node.Id)) {
                SoundEngine.PlaySound(SoundID.MenuTick);
                Main.NewText("Not enough Passive Points!", Color.Red);
            }
        }
    }
}