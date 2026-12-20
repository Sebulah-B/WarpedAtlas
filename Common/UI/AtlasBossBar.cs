using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using SubworldLibrary;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Content.NPCs;
using WarpedAtlas.Common.UI.Theme;
using WarpedAtlas.Common.Systems.Endgame;

namespace WarpedAtlas.Common.UI
{
    public class AtlasBossBar : ModBossBar
    {
        public override Asset<Texture2D> GetIconTexture(ref Rectangle? iconFrame) {
            Main.instance.LoadItem(ItemID.TempleKey);
            return TextureAssets.Item[ItemID.TempleKey];
        }

        public override bool? ModifyInfo(ref BigProgressBarInfo info, ref float life, ref float lifeMax, ref float shield, ref float shieldMax) {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>())
                return false;

            NPC npc = Main.npc[info.npcIndexToAimAt];
            if (!npc.active || npc.lifeMax <= 5) return false;

            life = npc.life;
            lifeMax = npc.lifeMax;
            return true;
        }
    }

    /// <summary>
    /// Draws stacked Mesoamerican-framed Twin Boss Health Bars with damage-drain trails
    /// whenever both Act 8 Lords of Xibalba are active simultaneously.
    /// </summary>
    public class TwinXibalbaBossHudSystem : ModSystem
    {
        private static readonly Dictionary<int, float> _drainPct = new();

        public override void OnWorldUnload() {
            _drainPct.Clear();
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
            int barIdx = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (barIdx != -1) {
                layers.Insert(barIdx, new LegacyGameInterfaceLayer("WarpedAtlas: Twin Xibalba Bars", DrawTwinBars, InterfaceScaleType.UI));
            }
        }

        private static bool DrawTwinBars() {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>())
                return true;

            NPC swift = null;
            NPC heavy = null;
            int swiftType = ModContent.NPCType<ApexFungalLordNPC>();
            int heavyType = ModContent.NPCType<XibalbaCrusherLordNPC>();

            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (!n.active) continue;
                if (n.type == swiftType) swift = n;
                else if (n.type == heavyType) heavy = n;
            }

            if (swift == null || heavy == null) {
                _drainPct.Clear();
                return true;
            }

            DrawBarRow(swift, "Hun-Came, Swift Lord of Xibalba", new Color(215, 45, 85), Main.screenHeight - 114);
            DrawBarRow(heavy, "Vucub-Came, Heavy Lord of Xibalba", new Color(145, 65, 225), Main.screenHeight - 70);
            return true;
        }

        private static void DrawBarRow(NPC npc, string label, Color fillColor, int y) {
            int barW = 440;
            int barH = 20;
            int x = (Main.screenWidth - barW) / 2;
            float pct = MathHelper.Clamp(npc.life / (float)Math.Max(1, npc.lifeMax), 0f, 1f);

            if (!_drainPct.TryGetValue(npc.whoAmI, out float drain) || pct > drain)
                drain = pct;
            else
                drain = MathHelper.Lerp(drain, pct, 0.08f);
            _drainPct[npc.whoAmI] = drain;

            Rectangle outerRect = new Rectangle(x - 4, y - 4, barW + 8, barH + 8);
            Rectangle innerRect = new Rectangle(x, y, barW, barH);

            // Obsidian/stone frame + gold trim & corner studs
            AtlasUITheme.DrawSolidRect(Main.spriteBatch, outerRect, AtlasUITheme.ObsidianBgDeep);
            AtlasUITheme.DrawBorder(Main.spriteBatch, outerRect, 2, AtlasUITheme.StoneBorderOuter);
            AtlasUITheme.DrawBorder(Main.spriteBatch, new Rectangle(outerRect.X + 2, outerRect.Y + 2, outerRect.Width - 4, outerRect.Height - 4), 1, AtlasUITheme.GoldTrimDim);
            AtlasUITheme.DrawCornerAccents(Main.spriteBatch, outerRect, 3, AtlasUITheme.GoldTrim);

            // Track, damage-drain trail, and live HP fill
            AtlasUITheme.DrawSolidRect(Main.spriteBatch, innerRect, AtlasUITheme.StoneSurface);
            int drainW = (int)(barW * drain);
            if (drainW > 0)
                AtlasUITheme.DrawSolidRect(Main.spriteBatch, new Rectangle(x, y, drainW, barH), AtlasUITheme.CrimsonDrain);

            int fillW = (int)(barW * pct);
            if (fillW > 0)
                AtlasUITheme.DrawSolidRect(Main.spriteBatch, new Rectangle(x, y, fillW, barH), fillColor);

            string text = $"{label}  ({npc.life:N0} / {npc.lifeMax:N0})";
            var font = FontAssets.MouseText.Value;
            Vector2 sz = font.MeasureString(text) * 0.78f;
            Utils.DrawBorderStringFourWay(
                Main.spriteBatch,
                font,
                text,
                x + barW * 0.5f - sz.X * 0.5f,
                y - 20f,
                AtlasUITheme.TextGold,
                Color.Black,
                Vector2.Zero,
                0.78f
            );
        }
    }
}