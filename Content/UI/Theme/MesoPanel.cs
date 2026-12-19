using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.UI;

namespace WarpedAtlas.Content.UI.Theme
{
    public class MesoPanel : UIElement
    {
        public Color BackgroundColor = AtlasUITheme.ObsidianBg;
        public Color OuterBorderColor = AtlasUITheme.StoneBorderOuter;
        public Color InnerBevelColor = AtlasUITheme.StoneBorderInner;
        public Color TrimColor = AtlasUITheme.GoldTrimDim;
        public bool DrawGoldCorners = true;

        public MesoPanel()
        {
            SetPadding(12f);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle rect = GetDimensions().ToRectangle();

            // Base obsidian fill
            AtlasUITheme.DrawSolidRect(spriteBatch, rect, BackgroundColor);

            // Outer dark stone outline
            AtlasUITheme.DrawBorder(spriteBatch, rect, 2, OuterBorderColor);

            // Inner carved stone bevel
            Rectangle inner = new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4);
            AtlasUITheme.DrawBorder(spriteBatch, inner, 2, InnerBevelColor);

            // Recessed gold trim line
            Rectangle trim = new Rectangle(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8);
            AtlasUITheme.DrawBorder(spriteBatch, trim, 1, TrimColor);

            // Corner gold studs
            if (DrawGoldCorners)
                AtlasUITheme.DrawCornerAccents(spriteBatch, inner, 4, AtlasUITheme.GoldTrim);
        }
    }
}