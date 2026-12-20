using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Items;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.UI.Theme;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems;

namespace WarpedAtlas.Common.UI
{
    public class AtlasIntroUI : UIState
    {
        private MesoPanel panel;

        public override void OnInitialize() {
            panel = new MesoPanel();
            panel.SetPadding(16f);
            panel.Width.Set(620f, 0f);
            panel.Height.Set(585f, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.48f;
            Append(panel);

            UIText header = new UIText("Welcome to the Warped Atlas", 1.2f, large: false);
            header.HAlign = 0.5f;
            header.Top.Set(10f, 0f);
            header.TextColor = AtlasUITheme.TextGold;
            panel.Append(header);

            string instructions = "Sandbox digging tools have been removed. Progression relies purely on combat sweeps.\n\n" +
                                  "Press '[' inside the Sky Hub to open coordinate selections. Launch using your core Codex Slab.\n\n" +
                                  "Purge 70% of room monsters to clear the vault stone wall block, break the altar, and harvest weapon rewards.\n\n" +
                                  "Select your starting archetype path to manifest baseline weaponry:";

            UIText info = new UIText(instructions, 0.85f);
            info.Width.Set(-32f, 1f);
            info.Height.Set(225f, 0f);
            info.Left.Set(16f, 0f);
            info.Top.Set(48f, 0f);
            info.TextColor = AtlasUITheme.TextPrimary;
            info.IsWrapped = true;
            panel.Append(info);

            // Row 1: Core 4 Archetypes
            CreateClassNode(22f,  295f, ItemID.FieryGreatsword, "Warrior",  "Warrior");
            CreateClassNode(162f, 295f, ItemID.MoltenFury,      "Ranger",   "Ranger");
            CreateClassNode(302f, 295f, ItemID.DemonScythe,     "Sorcerer", "Sorcerer");
            CreateClassNode(442f, 295f, ItemID.ImpStaff,        "Summoner", "Summoner");

            // Row 2: Expanded 4 Archetypes
            CreateClassNode(22f,  425f, ModContent.ItemType<RunicShortsword>(), "Spellblade", "Spellblade");
            CreateClassNode(162f, 425f, ModContent.ItemType<MoonboundClaw>(),   "Druid",      "Druid");
            CreateClassNode(302f, 425f, ModContent.ItemType<BronzePilum>(),     "Amazon",     "Amazon");
            CreateClassNode(442f, 425f, ModContent.ItemType<IronWarAxe>(),      "Barbarian",  "Barbarian");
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

            var card = new ArchetypeCard(itemId, label);
            card.Left.Set(x, 0f);
            card.Top.Set(y, 0f);
            card.OnLeftClick += (_, _) => SelectArchetype(className, itemId, ModContent.ItemType<WaystoneBase>());
            panel.Append(card);
        }

        private class ArchetypeCard : MesoPanel
        {
            private readonly int _itemId;
            private readonly UIText _label;

            public ArchetypeCard(int itemId, string label) {
                _itemId = itemId;
                SetPadding(6f);
                Width.Set(114f, 0f);
                Height.Set(110f, 0f);
                BackgroundColor = AtlasUITheme.StoneSurface;
                TrimColor = AtlasUITheme.GoldTrimDim;

                _label = new UIText(label, 0.85f) {
                    HAlign = 0.5f,
                    TextColor = AtlasUITheme.TextPrimary,
                    IgnoresMouseInteraction = true
                };
                _label.Top.Set(74f, 0f);
                Append(_label);
            }

            public override void MouseOver(UIMouseEvent evt) {
                base.MouseOver(evt);
                SoundEngine.PlaySound(SoundID.MenuTick);
                BackgroundColor = AtlasUITheme.StoneHover;
                TrimColor = AtlasUITheme.JadeActive;
                _label.TextColor = AtlasUITheme.TextGold;
            }

            public override void MouseOut(UIMouseEvent evt) {
                base.MouseOut(evt);
                BackgroundColor = AtlasUITheme.StoneSurface;
                TrimColor = AtlasUITheme.GoldTrimDim;
                _label.TextColor = AtlasUITheme.TextPrimary;
            }

            protected override void DrawSelf(SpriteBatch spriteBatch) {
                base.DrawSelf(spriteBatch);
                if (_itemId > 0 && _itemId < TextureAssets.Item.Length) {
                    Texture2D tex = TextureAssets.Item[_itemId].Value;
                    Rectangle frame = Main.itemAnimations[_itemId] != null
                        ? Main.itemAnimations[_itemId].GetFrame(tex)
                        : tex.Frame();
                    int maxDim = Math.Max(frame.Width, frame.Height);
                    float scale = maxDim > 40 ? 40f / maxDim : 1f;
                    Vector2 iconCenter = new Vector2(GetDimensions().X + GetDimensions().Width * 0.5f, GetDimensions().Y + 42f);
                    spriteBatch.Draw(tex, iconCenter, frame, Color.White, 0f, frame.Size() * 0.5f, scale, SpriteEffects.None, 0f);
                }
            }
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
                player.QuickSpawnItem(player.GetSource_Misc("Onboarding"), ModContent.ItemType<global::WarpedAtlas.Content.Items.Weapons.SeismicCry>(), 1);
                Main.NewText("  Right-Click Axes to throw, Right-Click Maces to Earthshatter, and use Tectonic Bellow to Exert strikes!", 255, 165, 95);
            }

            Main.NewText($"  Path initialized: Welcomed to the ranks of the {className}!", 255, 215, 0);
            ModContent.GetInstance<Systems.AtlasUISystem>().HideIntroMenu();
        }
    }
}
