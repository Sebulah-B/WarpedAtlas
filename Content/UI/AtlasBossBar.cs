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
using WarpedAtlas.Content.Endgame;
using WarpedAtlas.Content.NPCs;

namespace WarpedAtlas.Content.UI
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
    /// Draws stacked Twin Boss Health Bars whenever both Act 8 Lords of Xibalba are active simultaneously.
    /// </summary>
    public class TwinXibalbaBossHudSystem : ModSystem
    {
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

            if (swift == null || heavy == null)
                return true;

            DrawBarRow(swift, "Hun-Came, Swift Lord of Xibalba", new Color(220, 45, 95), Main.screenHeight - 108);
            DrawBarRow(heavy, "Vucub-Came, Heavy Lord of Xibalba", new Color(150, 65, 235), Main.screenHeight - 70);
            return true;
        }

        private static void DrawBarRow(NPC npc, string label, Color fillColor, int y) {
            int barW = 420;
            int barH = 20;
            int x = (Main.screenWidth - barW) / 2;
            float pct = MathHelper.Clamp(npc.life / (float)System.Math.Max(1, npc.lifeMax), 0f, 1f);
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            Main.spriteBatch.Draw(pixel, new Rectangle(x - 2, y - 2, barW + 4, barH + 4), Color.Black * 0.85f);
            Main.spriteBatch.Draw(pixel, new Rectangle(x, y, barW, barH), new Color(28, 22, 34));
            Main.spriteBatch.Draw(pixel, new Rectangle(x, y, (int)(barW * pct), barH), fillColor);

            string text = $"{label}  ({npc.life:N0} / {npc.lifeMax:N0})";
            var font = FontAssets.MouseText.Value;
            Vector2 sz = font.MeasureString(text) * 0.78f;
            Utils.DrawBorderStringFourWay(Main.spriteBatch, font, text, x + barW * 0.5f - sz.X * 0.5f, y - 16f, Color.White, Color.Black, Vector2.Zero, 0.78f);
        }
    }
}