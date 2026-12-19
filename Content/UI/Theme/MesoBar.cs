using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.UI;

namespace WarpedAtlas.Content.UI.Theme
{
    public class MesoBar : UIElement
    {
        public Color FillColor = AtlasUITheme.CrimsonDanger;
        public Color DrainColor = AtlasUITheme.CrimsonDrain;
        public float Progress = 1f;
        private float _displayedDrain = 1f;

        public void SetProgress(float value, bool snap = false)
        {
            Progress = MathHelper.Clamp(value, 0f, 1f);
            if (snap || Progress > _displayedDrain)
                _displayedDrain = Progress;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (_displayedDrain > Progress)
                _displayedDrain = MathHelper.Lerp(_displayedDrain, Progress, 0.08f);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle rect = GetDimensions().ToRectangle();

            AtlasUITheme.DrawSolidRect(spriteBatch, rect, AtlasUITheme.ObsidianBgDeep);

            int innerWidth = rect.Width - 4;
            int innerHeight = rect.Height - 4;

            if (innerWidth > 0 && innerHeight > 0)
            {
                int drainWidth = (int)(innerWidth * _displayedDrain);
                if (drainWidth > 0)
                    AtlasUITheme.DrawSolidRect(spriteBatch, new Rectangle(rect.X + 2, rect.Y + 2, drainWidth, innerHeight), DrainColor);

                int fillWidth = (int)(innerWidth * Progress);
                if (fillWidth > 0)
                    AtlasUITheme.DrawSolidRect(spriteBatch, new Rectangle(rect.X + 2, rect.Y + 2, fillWidth, innerHeight), FillColor);
            }

            AtlasUITheme.DrawBorder(spriteBatch, rect, 2, AtlasUITheme.GoldTrimDim);
        }
    }
}