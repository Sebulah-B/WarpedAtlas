using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using SubworldLibrary;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Content.Items.Currencies;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.Globals
{
    public class AtlasNPCScaleSystem : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        public override void ApplyDifficultyAndPlayerScaling(NPC npc, int numPlayers, float balance, float bossLifeScale)
        {
            if (!SubworldSystem.IsActive<BaseDungeonSubworld>())
                return;

            NPC vanillaDefaults = ContentSamples.NpcsByNetId[npc.type];

            if (vanillaDefaults.lifeMax <= 5 || !npc.chaseable || npc.dontTakeDamage || npc.immortal)
                return;

            if (!npc.friendly && npc.damage > 0)
            {
                int tier = BaseDungeonSubworld.CurrentMapTier;
                int pressure = BaseDungeonSubworld.CurrentPressureLevel;

                float pressureMult = 1f + (pressure * 0.15f);
                int baseFloorHp = 100 + ((tier - 1) * 50);

                float roleMult = 1.0f;
                if (npc.type == NPCID.GreenSlime || npc.type == NPCID.BlueSlime || npc.type == NPCID.Hellbat || npc.type == NPCID.Pixie)
                {
                    roleMult = 0.6f;
                }
                else if (npc.type == NPCID.ArmoredSkeleton || npc.type == NPCID.SandElemental)
                {
                    roleMult = 1.2f;
                }
                else if (npc.type == NPCID.DarkCaster || npc.type == NPCID.FlyingSnake || npc.type == NPCID.IlluminantBat)
                {
                    roleMult = 0.8f;
                }

                npc.lifeMax = (int)(((vanillaDefaults.lifeMax * 0.2f + baseFloorHp * 0.8f) * roleMult) * pressureMult);
                npc.life = npc.lifeMax;

                int baseDmg = vanillaDefaults.damage > 0 ? vanillaDefaults.damage : 20;
                npc.damage = (int)((baseDmg * (1f + (tier - 1) * 0.15f)) * pressureMult);
                npc.defense = vanillaDefaults.defense + (tier * 2) + (pressure * 2);
            }
        }

        public override void OnKill(NPC npc)
        {
            if (!SubworldSystem.IsActive<BaseDungeonSubworld>())
                return;

            if (npc.friendly || npc.lifeMax <= 5)
                return;

            int tier = BaseDungeonSubworld.CurrentMapTier;

            Player player = Main.LocalPlayer;
            if (player.active)
            {
                long baseExp = npc.boss ? 500 * tier : 50 * tier;
                player.GetModPlayer<AtlasProgressionPlayer>().AddExp(baseExp);
            }

            if (Main.netMode == NetmodeID.MultiplayerClient || npc.damage <= 0)
                return;

            var lootSource = npc.GetSource_Loot();

            // Tier-scaled Silver Coins
            Item.NewItem(lootSource, npc.Hitbox, ItemID.SilverCoin, Main.rand.Next(5 * tier, 15 * tier + 1));

            // Tier-scaled Health & Mana Potions (1 in 15 chance)
            if (Main.rand.NextBool(15))
            {
                int healthPotionId = tier switch
                {
                    1 => ItemID.LesserHealingPotion,
                    2 => ItemID.HealingPotion,
                    3 => ItemID.GreaterHealingPotion,
                    _ => ItemID.SuperHealingPotion
                };
                Item.NewItem(lootSource, npc.Hitbox, healthPotionId, Main.rand.Next(1, 3));
            }

            if (Main.rand.NextBool(15))
            {
                int manaPotionId = tier switch
                {
                    1 => ItemID.LesserManaPotion,
                    2 => ItemID.ManaPotion,
                    3 => ItemID.GreaterManaPotion,
                    _ => ItemID.SuperManaPotion
                };
                Item.NewItem(lootSource, npc.Hitbox, manaPotionId, Main.rand.Next(1, 3));
            }

            // Custom ARPG Crafting Orbs
            if (Main.rand.NextBool(40))  Item.NewItem(lootSource, npc.Hitbox, ModContent.ItemType<OrbOfAlteration>());
            if (Main.rand.NextBool(80))  Item.NewItem(lootSource, npc.Hitbox, ModContent.ItemType<OrbOfScouring>());
            if (Main.rand.NextBool(150)) Item.NewItem(lootSource, npc.Hitbox, ModContent.ItemType<OrbOfAnnulment>());
            if (Main.rand.NextBool(300)) Item.NewItem(lootSource, npc.Hitbox, ModContent.ItemType<DivineOrb>());
            if (Main.rand.NextBool(500)) Item.NewItem(lootSource, npc.Hitbox, ModContent.ItemType<ExaltedOrb>());
        }
    }
}