using Microsoft.Xna.Framework;
using Terraria;
using Terraria.UI;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Items;
using WarpedAtlas.Content.Subworlds;

namespace WarpedAtlas.Content.UI
{
    public class AtlasIntroUI : UIState
    {
        private UIPanel panel;

        public override void OnInitialize() {
            panel = new UIPanel();
            panel.Width.Set(620f, 0f);
            panel.Height.Set(585f, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.48f;
            Append(panel);

            UIText header = new UIText("Welcome to the Warped Atlas Engine", 1.2f, large: false);
            header.HAlign = 0.5f;
            header.Top.Set(12f, 0f);
            panel.Append(header);

            string instructions = "Sandbox digging tools have been removed. Progression relies purely on combat sweeps.\n\n" +
                                  "Press '[' inside the Sky Hub to open coordinate selections. Launch using your core Waystone item.\n\n" +
                                  "Purge 70% of room monsters to clear the vault stone wall block, break the altar, and harvest weapon rewards.\n\n" +
                                  "Select your starting archetype path to manifest baseline weaponry:";

            UIText info = new UIText(instructions, 0.85f);
            info.Width.Set(-40f, 1f);
            info.Height.Set(225f, 0f);
            info.Left.Set(20f, 0f);
            info.Top.Set(48f, 0f);
            info.IsWrapped = true;
            panel.Append(info);

            // Row 1: Core 4 Archetypes
            CreateClassNode(25f,  295f, ItemID.FieryGreatsword, "Warrior",  "Warrior");
            CreateClassNode(165f, 295f, ItemID.MoltenFury,      "Ranger",   "Ranger");
            CreateClassNode(305f, 295f, ItemID.DemonScythe,     "Sorcerer", "Sorcerer");
            CreateClassNode(445f, 295f, ItemID.ImpStaff,        "Summoner", "Summoner");

            // Row 2: Expanded 4 Archetypes
            CreateClassNode(25f,  425f, ModContent.ItemType<RunicShortsword>(), "Spellblade", "Spellblade");
            CreateClassNode(165f, 425f, ModContent.ItemType<MoonboundClaw>(),   "Druid",      "Druid");
            CreateClassNode(305f, 425f, ModContent.ItemType<BronzePilum>(),     "Amazon",     "Amazon");
            CreateClassNode(445f, 425f, ModContent.ItemType<IronWarAxe>(),      "Barbarian",  "Barbarian");
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            if (panel != null && panel.ContainsPoint(Main.MouseScreen) && Main.LocalPlayer != null && Main.LocalPlayer.active) {
                Main.LocalPlayer.mouseInterface = true;
            }
        }

        private void CreateClassNode(float x, float y, int itemId, string label, string className) {
            if (itemId > 0 && itemId < TextureAssets.Item.Length) {
                Main.instance.LoadItem(itemId);
            }

            UIPanel slotBackground = new UIPanel();
            slotBackground.Left.Set(x, 0f);
            slotBackground.Top.Set(y, 0f);
            slotBackground.Width.Set(110f, 0f);
            slotBackground.Height.Set(110f, 0f);
            slotBackground.OnLeftClick += (evt, element) => SelectArchetype(className, itemId, ModContent.ItemType<WaystoneBase>());
            panel.Append(slotBackground);

            if (itemId > 0 && itemId < TextureAssets.Item.Length) {
                UIImage itemImage = new UIImage(TextureAssets.Item[itemId]);
                itemImage.HAlign = 0.5f;
                itemImage.VAlign = 0.3f;
                itemImage.IgnoresMouseInteraction = true;
                slotBackground.Append(itemImage);
            }

            UIText labelText = new UIText(label, 0.9f);
            labelText.HAlign = 0.5f;
            labelText.Top.Set(72f, 0f);
            labelText.IgnoresMouseInteraction = true;
            slotBackground.Append(labelText);
        }

        private void SelectArchetype(string className, int starterWeaponId, int waystoneItemId) {
            Player player = Main.LocalPlayer;
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.ChosenClass = className;
            prog.HasOnboarded = true;
            BaseDungeonSubworld.ActiveProfile = null;

            player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), starterWeaponId, 1);
            player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), waystoneItemId, 1);

            if (className == "Ranger") {
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ItemID.EndlessQuiver, 1);
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ItemID.EndlessMusketPouch, 1);
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ModContent.ItemType<EndlessRocketPouch>(), 1);
            }
            else if (className == "Summoner") {
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ItemID.FireWhip, 1);
            }
            else if (className == "Druid") {
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ModContent.ItemType<TimberWolfTotem>(), 1);
                Main.NewText("  Right-Click Moonbound Claw to shift into Werewolf Form! Timber Wolf Totem can be cast while shifted.", 255, 130, 130);
            }
            else if (className == "Amazon") {
                Main.NewText("  Spears require no ammo - press ']' to explore your mechanical Spear Passive Tree!", 255, 225, 110);
            }
            else if (className == "Spellblade") {
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ModContent.ItemType<SealOfSanctuary>(), 1);
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ModContent.ItemType<RunicFocusRing>(), 1);
                Main.NewText("  Right-Click your Spellblade to Imbue it with Magic, and use Runic Seals to fortify your Energy Shield!", 130, 220, 255);
            }
            else if (className == "Barbarian") {
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ModContent.ItemType<IronGreatmaul>(), 1);
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ModContent.ItemType<Items.Weapons.SeismicCry>(), 1);
                Main.NewText("  Right-Click Axes to throw, Right-Click Maces to Earthshatter, and use Seismic Cry to Exert strikes!", 255, 165, 95);
            }

            Main.NewText($"  Path initialized: Welcomed to the ranks of the {className}!", 255, 215, 0);
            ModContent.GetInstance<Systems.AtlasUISystem>().HideIntroMenu();
        }
    }
}