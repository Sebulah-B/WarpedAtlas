using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace WarpedAtlas.Content.Items.Accessories
{
    public class WarBannerOfTheChampion : ModItem
    {
        public override string Texture => "WarpedAtlas/Content/Assets/WarBannerOfTheChampion";

        private const float AuraRadius = 640f; // 40 tiles
        private const float MaxProximityDamage = 0.20f;
        private const float MaxProximityAttackSpeed = 0.12f;

        public override void Load()
        {
            EquipLoader.AddEquipTexture(
                Mod,
                "WarpedAtlas/Content/Assets/WarBannerOfTheChampionBalloon",
                EquipType.Balloon,
                this
            );
        }

        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 56;
            Item.accessory = true;
            Item.value = Item.sellPrice(gold: 5);
            Item.rare = ItemRarityID.Red;
            Item.balloonSlot = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Balloon);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // Baseline Champion aura bonuses
            player.GetDamage(DamageClass.Generic) += 0.10f;
            player.GetArmorPenetration(DamageClass.Generic) += 20f;

            // Proximity aura: scales higher the closer you engage enemies
            float closestDist = AuraRadius;
            bool enemyInAura = false;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy())
                    continue;

                Vector2 closestPoint = Vector2.Clamp(player.Center, npc.TopLeft, npc.BottomRight);
                float dist = Vector2.Distance(player.Center, closestPoint);

                if (dist <= AuraRadius)
                {
                    enemyInAura = true;
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                    }
                }
            }

            if (enemyInAura)
            {
                float proximityFactor = Utils.Remap(closestDist, AuraRadius, 80f, 0f, 1f, clamped: true);
                player.GetDamage(DamageClass.Generic) += MaxProximityDamage * proximityFactor;
                player.GetAttackSpeed(DamageClass.Generic) += MaxProximityAttackSpeed * proximityFactor;
            }

            if (!hideVisual)
            {
                Lighting.AddLight(player.Center + new Vector2(-10f * player.direction, -14f), 0.85f, 0.35f, 0.14f);
            }
        }
    }
}