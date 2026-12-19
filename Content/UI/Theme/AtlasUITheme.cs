using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace WarpedAtlas.Content.UI.Theme
{
    public static class AtlasUITheme
    {
        // Core Surfaces
        public static readonly Color ObsidianBg = new Color(20, 18, 22, 235);
        public static readonly Color ObsidianBgDeep = new Color(13, 11, 15, 245);
        public static readonly Color StoneSurface = new Color(34, 31, 38, 240);
        public static readonly Color StoneHover = new Color(48, 43, 54, 245);
        public static readonly Color StoneLocked = new Color(26, 24, 28, 190);

        // Bevels & Borders
        public static readonly Color StoneBorderOuter = new Color(10, 9, 12, 255);
        public static readonly Color StoneBorderInner = new Color(62, 56, 68, 255);
        public static readonly Color GoldTrim = new Color(201, 162, 75, 255);
        public static readonly Color GoldTrimDim = new Color(140, 106, 40, 220);

        // Functional Accents
        public static readonly Color JadeActive = new Color(46, 196, 182, 255);
        public static readonly Color JadeGlow = new Color(46, 196, 182, 90);
        public static readonly Color CrimsonDanger = new Color(193, 18, 31, 255);
        public static readonly Color CrimsonDrain = new Color(230, 145, 56, 220);

        // Text
        public static readonly Color TextPrimary = new Color(242, 236, 224);
        public static readonly Color TextGold = new Color(235, 200, 115);
        public static readonly Color TextMuted = new Color(155, 148, 160);

        public static void DrawSolidRect(SpriteBatch sb, Rectangle rect, Color color)
        {
            sb.Draw(TextureAssets.MagicPixel.Value, rect, color);
        }

        public static void DrawBorder(SpriteBatch sb, Rectangle rect, int thickness, Color color)
        {
            Texture2D px = TextureAssets.MagicPixel.Value;
            // Top
            sb.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
            // Bottom
            sb.Draw(px, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
            // Left
            sb.Draw(px, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
            // Right
            sb.Draw(px, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
        }

        public static void DrawCornerAccents(SpriteBatch sb, Rectangle rect, int size, Color color)
        {
            Texture2D px = TextureAssets.MagicPixel.Value;
            sb.Draw(px, new Rectangle(rect.X, rect.Y, size, size), color);
            sb.Draw(px, new Rectangle(rect.Right - size, rect.Y, size, size), color);
            sb.Draw(px, new Rectangle(rect.X, rect.Bottom - size, size, size), color);
            sb.Draw(px, new Rectangle(rect.Right - size, rect.Bottom - size, size, size), color);
        }

        /// <summary>
        /// UI-space line renderer using MagicPixel + Atan2 (safe from Main.screenPosition offset).
        /// </summary>
        public static void DrawUILine(SpriteBatch sb, Vector2 start, Vector2 end, Color color, float thickness = 2f)
        {
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length < 0.5f)
                return;

            float rotation = (float)Math.Atan2(delta.Y, delta.X);
            sb.Draw(
                TextureAssets.MagicPixel.Value,
                start,
                new Rectangle(0, 0, 1, 1),
                color,
                rotation,
                new Vector2(0f, 0.5f),
                new Vector2(length, thickness),
                SpriteEffects.None,
                0f
            );
        }
    }
}