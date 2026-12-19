using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.UI.Theme;

namespace WarpedAtlas.Content.UI
{
    public class AtlasResourceOverlay : ModSystem
    {
        private float _lerpedES = 0f;
        private float _lerpedWard = 0f;

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int resourceBarIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Resource Bars"));
            if (resourceBarIndex != -1)
            {
                layers.Insert(resourceBarIndex, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: ARPG Resource Bar",
                    delegate
                    {
                        DrawResourceBarsAligned();
                        return true;
                    },
                    InterfaceScaleType.UI)
                );
            }
        }

        private void DrawResourceBarsAligned()
        {
            Player player = Main.LocalPlayer;
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();

            if (prog.MaxEnergyShield <= 0 && prog.MaxWard <= 0) return;

            _lerpedES = MathHelper.Lerp(_lerpedES, prog.CurrentEnergyShield, 0.1f);
            _lerpedWard = MathHelper.Lerp(_lerpedWard, prog.CurrentWard, 0.1f);

            if (Math.Abs(_lerpedES - prog.CurrentEnergyShield) < 0.5f) _lerpedES = prog.CurrentEnergyShield;
            if (Math.Abs(_lerpedWard - prog.CurrentWard) < 0.5f) _lerpedWard = prog.CurrentWard;

            SpriteBatch spriteBatch = Main.spriteBatch;

            int barWidth = 260;
            int barHeight = 20;

            float yPos = player.statLifeMax2 > 200 ? 100f : 70f;
            Vector2 position = new Vector2(Main.screenWidth - 300f, yPos);

            if (prog.MaxEnergyShield > 0)
            {
                float esPercent = MathHelper.Clamp(_lerpedES / prog.MaxEnergyShield, 0f, 1f);
                Color esColor = prog.CurrentEnergyShield > 0 ? AtlasUITheme.JadeActive : AtlasUITheme.StoneLocked;
                string esText = prog.CurrentEnergyShield > 0 ? $"ES: {(int)prog.CurrentEnergyShield} / {prog.MaxEnergyShield}" : "BROKEN";

                DrawThematicBar(spriteBatch, position, barWidth, barHeight, esPercent, esColor, esText);
            }

            if (prog.MaxWard > 0)
            {
                int yOffset = prog.MaxEnergyShield > 0 ? 30 : 0;
                Vector2 wardPos = new Vector2(position.X, position.Y + yOffset);

                float wardPercent = MathHelper.Clamp(_lerpedWard / prog.MaxWard, 0f, 1f);
                Color wardColor = prog.CurrentWard > 0 ? new Color(185, 75, 220) : AtlasUITheme.StoneLocked;
                string wardText = prog.CurrentWard > 0 ? $"Ward: {(int)prog.CurrentWard} / {prog.MaxWard}" : "DEPLETED";

                DrawThematicBar(spriteBatch, wardPos, barWidth, barHeight, wardPercent, wardColor, wardText);
            }
        }

        private void DrawThematicBar(SpriteBatch spriteBatch, Vector2 position, int width, int height, float percent, Color fillColor, string text)
        {
            Rectangle outerRect = new Rectangle((int)position.X - 3, (int)position.Y - 3, width + 6, height + 6);
            Rectangle innerRect = new Rectangle((int)position.X, (int)position.Y, width, height);

            // Obsidian/stone frame + gold trim & corner studs
            AtlasUITheme.DrawSolidRect(spriteBatch, outerRect, AtlasUITheme.ObsidianBgDeep);
            AtlasUITheme.DrawBorder(spriteBatch, outerRect, 2, AtlasUITheme.StoneBorderOuter);
            AtlasUITheme.DrawBorder(spriteBatch, new Rectangle(outerRect.X + 2, outerRect.Y + 2, outerRect.Width - 4, outerRect.Height - 4), 1, AtlasUITheme.GoldTrimDim);
            AtlasUITheme.DrawCornerAccents(spriteBatch, outerRect, 3, AtlasUITheme.GoldTrim);

            // Track
            AtlasUITheme.DrawSolidRect(spriteBatch, innerRect, AtlasUITheme.StoneSurface);

            // Fill with top highlight & bottom shadow
            int fillWidth = (int)(width * percent);
            if (fillWidth > 0)
            {
                AtlasUITheme.DrawSolidRect(spriteBatch, new Rectangle(innerRect.X, innerRect.Y, fillWidth, height), fillColor * 0.88f);
                AtlasUITheme.DrawSolidRect(spriteBatch, new Rectangle(innerRect.X, innerRect.Y, fillWidth, 3), Color.White * 0.25f);
                AtlasUITheme.DrawSolidRect(spriteBatch, new Rectangle(innerRect.X, innerRect.Bottom - 3, fillWidth, 3), Color.Black * 0.35f);
            }

            Vector2 textSize = FontAssets.MouseText.Value.MeasureString(text) * 0.8f;
            Vector2 textPos = new Vector2(position.X + (width * 0.5f) - (textSize.X * 0.5f), position.Y + (height * 0.5f) - (textSize.Y * 0.5f) + 2f);
            Utils.DrawBorderString(spriteBatch, text, textPos, AtlasUITheme.TextPrimary, 0.8f);
        }
    }
}