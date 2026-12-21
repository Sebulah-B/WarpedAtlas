using Microsoft.Xna.Framework;
using SubworldLibrary;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using WarpedAtlas.Common.Systems;
using WarpedAtlas.Content.Subworlds;

namespace WarpedAtlas.Content.Tiles
{
    public class BloodBrazierTile : ModTile
    {
        public override string Texture => "Terraria/Images/Tiles_" + TileID.Hellforge;

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLighted[Type] = true;
            Main.tileObsidianKill[Type] = true;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
            TileObjectData.newTile.Origin = new Point16(1, 1);
            TileObjectData.newTile.CoordinateHeights = new int[] { 16, 16 };
            TileObjectData.addTile(Type);

            LocalizedText name = CreateMapEntryName();
            AddMapEntry(new Color(210, 40, 45), name);
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = 0.85f;
            g = 0.14f;
            b = 0.14f;
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            if (closer && !Main.dedServ && Main.rand.NextBool(12))
            {
                Dust d = Dust.NewDustDirect(
                    new Vector2(i * 16f, j * 16f),
                    16,
                    16,
                    DustID.CrimsonTorch,
                    0f,
                    -1.4f,
                    90,
                    default,
                    1.25f);
                d.noGravity = true;
            }
        }

        public override bool RightClick(int i, int j)
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return false;

            Tile tile = Main.tile[i, j];
            int left = i - (tile.TileFrameX / 18);
            int top = j - (tile.TileFrameY / 18);

            if (!SubworldSystem.AnyActive())
            {
                TonalliForgeSystem.OnHubForgeInteract(player);
                return true;
            }

            if (SubworldSystem.IsActive<BaseDungeonSubworld>())
            {
                TonalliForgeSystem.TryStartMapPurge(left + 1, top + 1, player);
                return true;
            }

            Main.NewText("The Blood-Brazier lies dormant in this realm.", 200, 120, 120);
            return true;
        }

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ItemID.Hellforge;
            player.noThrow = 2;
        }
    }
}