using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SubworldLibrary;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems;

namespace WarpedAtlas.Common.UI
{
    public class BloodForgeUIState : UIState
    {
        private UIPanel _rootPanel;
        private UIText _tonalliText;
        private UIText _weaponNameText;
        private UIText _bloodStatsText;
        private UIText _temperBonusText;
        private UIText _temperCostText;
        private UIText _smithyStatusText;
        private UIPanel _temperBtn;
        private UIPanel _smithyBtn;

        private static readonly Color ObsidianBg = new(18, 14, 18, 240);
        private static readonly Color CrimsonBorder = new(185, 38, 42);
        private static readonly Color CrimsonGlow = new(235, 55, 55);
        private static readonly Color GoldAccent = new(245, 200, 95);

        public override void OnInitialize()
        {
            _rootPanel = new UIPanel
            {
                Width = StyleDimension.FromPixels(440f),
                Height = StyleDimension.FromPixels(460f),
                HAlign = 0.5f,
                VAlign = 0.5f,
                BackgroundColor = ObsidianBg,
                BorderColor = CrimsonBorder
            };
            Append(_rootPanel);

            var title = new UIText("TONALLI BLOOD-FORGE", 1.15f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(12f),
                TextColor = GoldAccent
            };
            _rootPanel.Append(title);

            var closeBtn = new UIPanel
            {
                Width = StyleDimension.FromPixels(30f),
                Height = StyleDimension.FromPixels(28f),
                Left = StyleDimension.FromPixels(-34f),
                HAlign = 1f,
                Top = StyleDimension.FromPixels(8f),
                BackgroundColor = new Color(60, 18, 22, 230),
                BorderColor = CrimsonBorder
            };
            closeBtn.OnLeftClick += (_, _) => ModContent.GetInstance<BloodForgeUISystem>().HideUI();
            closeBtn.Append(new UIText("X", 0.9f) { HAlign = 0.5f, VAlign = 0.5f, TextColor = Color.White });
            _rootPanel.Append(closeBtn);

            _tonalliText = new UIText("Tonalli Energy: 0", 0.95f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(46f),
                TextColor = new Color(255, 115, 100)
            };
            _rootPanel.Append(_tonalliText);

            // Held Weapon Pedestal Card
            var weaponCard = new UIPanel
            {
                Width = StyleDimension.FromPixels(392f),
                Height = StyleDimension.FromPixels(156f),
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(78f),
                BackgroundColor = new Color(26, 18, 24, 240),
                BorderColor = new Color(130, 32, 38)
            };
            _rootPanel.Append(weaponCard);

            _weaponNameText = new UIText("Hold a Weapon to Temper", 1.0f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(12f),
                TextColor = Color.White
            };
            weaponCard.Append(_weaponNameText);

            _bloodStatsText = new UIText("", 0.85f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(46f),
                TextColor = new Color(255, 130, 120)
            };
            weaponCard.Append(_bloodStatsText);

            _temperBonusText = new UIText("", 0.82f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(78f),
                TextColor = new Color(215, 210, 200)
            };
            weaponCard.Append(_temperBonusText);

            _temperCostText = new UIText("", 0.82f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(112f),
                TextColor = GoldAccent
            };
            weaponCard.Append(_temperCostText);

            // Temper Button
            _temperBtn = new UIPanel
            {
                Width = StyleDimension.FromPixels(320f),
                Height = StyleDimension.FromPixels(44f),
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(254f),
                BackgroundColor = new Color(115, 24, 28, 240),
                BorderColor = GoldAccent
            };
            _temperBtn.OnLeftClick += OnTemperClicked;
            _temperBtn.Append(new UIText("TEMPER HELD WEAPON", 0.95f)
            {
                HAlign = 0.5f,
                VAlign = 0.5f,
                TextColor = Color.White
            });
            _rootPanel.Append(_temperBtn);

            // Underworld Smithy Section
            _smithyStatusText = new UIText("Underworld Smithy: 100 Tonalli to Challenge The Obsidian Smith", 0.78f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(322f),
                TextColor = new Color(220, 175, 165)
            };
            _rootPanel.Append(_smithyStatusText);

            _smithyBtn = new UIPanel
            {
                Width = StyleDimension.FromPixels(320f),
                Height = StyleDimension.FromPixels(46f),
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(352f),
                BackgroundColor = new Color(70, 18, 28, 240),
                BorderColor = CrimsonGlow
            };
            _smithyBtn.OnLeftClick += OnSmithyClicked;
            _smithyBtn.Append(new UIText("ENTER UNDERWORLD SMITHY (100 TONALLI)", 0.82f)
            {
                HAlign = 0.5f,
                VAlign = 0.5f,
                TextColor = GoldAccent
            });
            _rootPanel.Append(_smithyBtn);

            var footer = new UIText("ESC to close | Tempering locks affixes at Tier 1+", 0.72f)
            {
                HAlign = 0.5f,
                Top = StyleDimension.FromPixels(418f),
                TextColor = new Color(165, 150, 155)
            };
            _rootPanel.Append(footer);
        }

        private void OnTemperClicked(UIMouseEvent evt, UIElement listeningElement)
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            TonalliForgeSystem.TryTemperHeldWeapon(player);
        }

        private void OnSmithyClicked(UIMouseEvent evt, UIElement listeningElement)
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            if (SubworldSystem.AnyActive())
            {
                Main.NewText("Return to the Sky Hub before entering the Underworld Smithy.", 255, 110, 90);
                return;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (prog.TonalliEnergy < TonalliForgeSystem.UnderworldSmithyCost)
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                Main.NewText($"Requires {TonalliForgeSystem.UnderworldSmithyCost} Tonalli Energy (Have: {prog.TonalliEnergy}).", 255, 100, 95);
                return;
            }

            if (TonalliForgeSystem.OnLaunchUnderworldSmithy != null)
            {
                prog.TonalliEnergy -= TonalliForgeSystem.UnderworldSmithyCost;
                ModContent.GetInstance<BloodForgeUISystem>().HideUI();
                TonalliForgeSystem.OnLaunchUnderworldSmithy.Invoke(player);
            }
            else
            {
                Main.NewText("The Underworld Smithy rift is still being forged (Checkpoint 3).", 255, 180, 95);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            if (_rootPanel.ContainsPoint(Main.MouseScreen))
                player.mouseInterface = true;

            if (Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape))
            {
                ModContent.GetInstance<BloodForgeUISystem>().HideUI();
                return;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            _tonalliText.SetText($"Tonalli Energy: {prog.TonalliEnergy}");

            int maxTemper = prog.ObsidianSmithDefeated ? 10 : 5;
            _smithyStatusText.SetText(prog.ObsidianSmithDefeated
                ? "Obsidian Smith Defeated — Max Temper Tier 10 Unlocked"
                : "Defeat The Obsidian Smith to unlock Temper Tiers 6-10");

            Item held = player.HeldItem;
            if (held == null || held.IsAir || held.damage <= 0)
            {
                _weaponNameText.SetText("Hold a Weapon to Temper");
                _bloodStatsText.SetText("Clear Blood Purges in maps to feed Weapon Blood XP");
                _temperBonusText.SetText("Each Temper Tier grants +4% Dmg, +2% Speed, +1% Crit");
                _temperCostText.SetText("");
                return;
            }

            var gItem = held.GetGlobalItem<AtlasGlobalItem>();
            string xpLabel = gItem.BloodLevel >= 10
                ? "MAX"
                : $"{gItem.BloodExp}/{AtlasGlobalItem.GetBloodExpForNextLevel(gItem.BloodLevel)} XP";

            _weaponNameText.SetText(held.Name);
            _bloodStatsText.SetText($"Blood Lv.{gItem.BloodLevel} ({xpLabel}) | Temper Tier {gItem.TemperTier}/{maxTemper}");
            _temperBonusText.SetText($"Current Bonus: +{gItem.TemperTier * 4}% Dmg | +{gItem.TemperTier * 2}% Speed | +{gItem.TemperTier}% Crit");

            if (gItem.TemperTier >= maxTemper)
            {
                _temperCostText.SetText(prog.ObsidianSmithDefeated
                    ? "Maximum Temper Tier Reached"
                    : "Defeat The Obsidian Smith to Temper beyond Tier 5");
            }
            else
            {
                int nextTier = gItem.TemperTier + 1;
                int cost = TonalliForgeSystem.GetTemperTonalliCost(nextTier);
                _temperCostText.SetText($"Next Tier ({nextTier}): Requires Blood Lv.{nextTier} & {cost} Tonalli");
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            // Subtle glowing crimson vertical conduit line linking the weapon card to the Temper button
            Texture2D px = TextureAssets.MagicPixel.Value;
            CalculatedStyle dims = _rootPanel.GetDimensions();
            int cx = (int)(dims.X + dims.Width * 0.5f);
            spriteBatch.Draw(px, new Rectangle(cx - 2, (int)(dims.Y + 234f), 4, 20), CrimsonGlow);
            spriteBatch.Draw(px, new Rectangle(cx - 2, (int)(dims.Y + 298f), 4, 20), new Color(165, 35, 40));
        }
    }

    public class BloodForgeUISystem : ModSystem
    {
        private UserInterface _ui;
        private BloodForgeUIState _state;
        public bool IsVisible { get; private set; }

        public override void Load()
        {
            if (Main.dedServ)
                return;

            _ui = new UserInterface();
            _state = new BloodForgeUIState();
            _state.Activate();
            TonalliForgeSystem.OnOpenForgeUI = ToggleUI;
        }

        public override void Unload()
        {
            TonalliForgeSystem.OnOpenForgeUI = null;
            _ui = null;
            _state = null;
        }

        public void ToggleUI()
        {
            if (IsVisible) HideUI();
            else ShowUI();
        }

        public void ShowUI()
        {
            IsVisible = true;
            _ui?.SetState(_state);
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public void HideUI()
        {
            IsVisible = false;
            _ui?.SetState(null);
            SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (IsVisible && _ui?.CurrentState != null)
                _ui.Update(gameTime);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int idx = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (idx != -1 && IsVisible)
            {
                layers.Insert(idx, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: BloodForgeUI",
                    () =>
                    {
                        _ui?.Draw(Main.spriteBatch, new GameTime());
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }
    }
}