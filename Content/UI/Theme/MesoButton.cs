using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;
using Terraria.UI.Chat;

namespace WarpedAtlas.Content.UI.Theme
{
    public class MesoButton : UIElement
    {
        public string Label;
        public bool IsActive;
        public bool IsLocked;
        public float TextScale = 0.85f;

        public MesoButton(string label)
        {
            Label = label;
            SetPadding(4f);
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
            if (!IsLocked)
                SoundEngine.PlaySound(SoundID.MenuTick);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            if (IsLocked)
                return;

            SoundEngine.PlaySound(SoundID.MenuOpen);
            base.LeftClick(evt);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle rect = GetDimensions().ToRectangle();

            Color bg = IsLocked
                ? AtlasUITheme.StoneLocked
                : (IsMouseHovering ? AtlasUITheme.StoneHover : AtlasUITheme.StoneSurface);

            Color border = IsLocked
                ? AtlasUITheme.StoneBorderInner
                : (IsActive ? AtlasUITheme.JadeActive : (IsMouseHovering ? AtlasUITheme.GoldTrim : AtlasUITheme.GoldTrimDim));

            AtlasUITheme.DrawSolidRect(spriteBatch, rect, bg);
            AtlasUITheme.DrawBorder(spriteBatch, rect, 2, border);

            // Active jade bottom bar
            if (IsActive && !IsLocked)
            {
                Rectangle bar = new Rectangle(rect.X + 2, rect.Bottom - 4, rect.Width - 4, 2);
                AtlasUITheme.DrawSolidRect(spriteBatch, bar, AtlasUITheme.JadeActive);
            }

            if (!string.IsNullOrEmpty(Label))
            {
                Color textColor = IsLocked
                    ? AtlasUITheme.TextMuted
                    : (IsActive ? AtlasUITheme.TextGold : AtlasUITheme.TextPrimary);

                Vector2 textSize = FontAssets.MouseText.Value.MeasureString(Label) * TextScale;
                Vector2 pos = new Vector2(
                    rect.X + (rect.Width - textSize.X) * 0.5f,
                    rect.Y + (rect.Height - textSize.Y) * 0.5f + 2f
                );

                ChatManager.DrawColorCodedStringWithShadow(
                    spriteBatch,
                    FontAssets.MouseText.Value,
                    Label,
                    pos,
                    textColor,
                    0f,
                    Vector2.Zero,
                    new Vector2(TextScale)
                );
            }
        }
    }
}