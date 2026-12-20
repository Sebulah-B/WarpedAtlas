using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;

namespace WarpedAtlas.Common.Players
{
    public class MightyOffhandDrawLayer : PlayerDrawLayer
    {
        public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.Skin);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            Player player = drawInfo.drawPlayer;
            if (player.dead || player.invis || drawInfo.shadow != 0f || player.itemAnimation <= 0)
                return false;

            var bp = player.GetModPlayer<BarbarianPassivePlayer>();
            bool dualWielding = bp.KS_KingOfTheHill
                && bp.OffhandMightyItem != null
                && !bp.OffhandMightyItem.IsAir
                && bp.OffhandMightyItem.ModItem is AtlasMightyWeapon
                && player.HeldItem?.ModItem is AtlasMightyWeapon;

            return dualWielding && !IsHandSwinging(player, handIndex: 1);
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Player player = drawInfo.drawPlayer;
            Item offhand = player.GetModPlayer<BarbarianPassivePlayer>().OffhandMightyItem;

            bool facingLeft = player.direction == -1;
            Vector2 handPos = player.GetBackHandPosition(Player.CompositeArmStretchAmount.Full, 0f) - Main.screenPosition;
            float restingRot = facingLeft ? -0.45f : 0.45f;

            DrawMightyRestingWeapon(ref drawInfo, player, offhand, handPos, restingRot);
        }

        internal static bool IsHandSwinging(Player player, int handIndex)
        {
            int projType = ModContent.ProjectileType<MightyWeaponSwingProjectile>();
            if (player.ownedProjectileCounts[projType] <= 0)
                return false;

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.owner == player.whoAmI && p.type == projType && (int)p.ai[0] == handIndex)
                    return true;
            }
            return false;
        }

        internal static void DrawMightyRestingWeapon(ref PlayerDrawSet drawInfo, Player player, Item weapon, Vector2 screenHandPos, float rotation)
        {
            Main.instance.LoadItem(weapon.type);
            Texture2D tex = TextureAssets.Item[weapon.type].Value;

            bool facingLeft = player.direction == -1;
            SpriteEffects fx = facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origin = facingLeft ? new Vector2(tex.Width, tex.Height) : new Vector2(0f, tex.Height);
            Vector2 drawPos = new Vector2((int)screenHandPos.X, (int)screenHandPos.Y);

            Color lightColor = Lighting.GetColor(player.Center.ToTileCoordinates());
            drawInfo.DrawDataCache.Add(new DrawData(
                tex,
                drawPos,
                null,
                weapon.GetAlpha(lightColor),
                rotation,
                origin,
                player.GetAdjustedItemScale(weapon),
                fx,
                0
            ));
        }
    }

    public class MightyMainhandDrawLayer : PlayerDrawLayer
    {
        public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.HeldItem);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            Player player = drawInfo.drawPlayer;
            if (player.dead || player.invis || drawInfo.shadow != 0f || player.itemAnimation <= 0)
                return false;

            if (player.HeldItem?.ModItem is not AtlasMightyWeapon)
                return false;

            return !MightyOffhandDrawLayer.IsHandSwinging(player, handIndex: 0);
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            Player player = drawInfo.drawPlayer;
            Item mainhand = player.HeldItem;

            bool facingLeft = player.direction == -1;
            Vector2 handPos = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, 0f) - Main.screenPosition;
            float restingRot = facingLeft ? 0.65f : -0.65f;

            MightyOffhandDrawLayer.DrawMightyRestingWeapon(ref drawInfo, player, mainhand, handPos, restingRot);
        }
    }
}