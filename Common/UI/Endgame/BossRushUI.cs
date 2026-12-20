using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SubworldLibrary;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Common.UI.Theme;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Common.UI;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.UI.Endgame
{
    public class BossRushUIState : UIState
    {
        private MesoPanel _panel;
        private UIText _recordText;
        private UIText _tierDisplayText;
        private UIText _tierScaleText;

        private MesoButton _formatBtn;
        private MesoButton _noBreatherBtn;
        private MesoButton _overclockBtn;
        private MesoButton _launchBtn;

        private int _selectedTier = 1;
        private bool _twinMode = false;
        private bool _noBreather = false;
        private bool _overclocked = false;

        public override void OnInitialize()
        {
            _panel = new MesoPanel {
                BackgroundColor = AtlasUITheme.ObsidianBgDeep,
                TrimColor = AtlasUITheme.CrimsonDanger
            };
            _panel.SetPadding(16f);
            _panel.Width.Set(540f, 0f);
            _panel.Height.Set(386f, 0f);
            _panel.HAlign = 0.5f;
            _panel.VAlign = 0.46f;
            Append(_panel);

            var title = new UIText("War Golem's Boss Rush", 1.10f) { HAlign = 0.5f };
            title.Top.Set(2f, 0f);
            title.TextColor = AtlasUITheme.TextGold;
            _panel.Append(title);

            var close = new MesoButton("X") { TextScale = 0.80f };
            close.Width.Set(24f, 0f);
            close.Height.Set(24f, 0f);
            close.Left.Set(-24f, 1f);
            close.Top.Set(0f, 0f);
            close.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<BossRushUISystem>().CloseUI();
            };
            _panel.Append(close);

            _recordText = new UIText("", 0.80f) { HAlign = 0.5f };
            _recordText.Top.Set(34f, 0f);
            _recordText.TextColor = AtlasUITheme.TextMuted;
            _panel.Append(_recordText);

            var tierCard = new MesoPanel {
                BackgroundColor = AtlasUITheme.StoneSurface,
                TrimColor = AtlasUITheme.GoldTrimDim,
                DrawGoldCorners = false
            };
            tierCard.SetPadding(10f);
            tierCard.Left.Set(0f, 0f);
            tierCard.Top.Set(62f, 0f);
            tierCard.Width.Set(0f, 1f);
            tierCard.Height.Set(74f, 0f);
            _panel.Append(tierCard);

            var minusBtn = new MesoButton("< Tier -") { TextScale = 0.74f };
            minusBtn.Width.Set(76f, 0f);
            minusBtn.Height.Set(26f, 0f);
            minusBtn.Left.Set(0f, 0f);
            minusBtn.Top.Set(14f, 0f);
            minusBtn.OnLeftClick += (_, _) =>
            {
                if (_selectedTier > 1) _selectedTier--;
            };
            tierCard.Append(minusBtn);

            var plusBtn = new MesoButton("Tier + >") { TextScale = 0.74f };
            plusBtn.Width.Set(76f, 0f);
            plusBtn.Height.Set(26f, 0f);
            plusBtn.Left.Set(-76f, 1f);
            plusBtn.Top.Set(14f, 0f);
            plusBtn.OnLeftClick += (_, _) =>
            {
                int maxAllowed = Math.Max(1, Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>().BossRushBestTier + 1);
                if (_selectedTier < maxAllowed) _selectedTier++;
            };
            tierCard.Append(plusBtn);

            _tierDisplayText = new UIText("", 0.92f) { HAlign = 0.5f };
            _tierDisplayText.Top.Set(4f, 0f);
            _tierDisplayText.TextColor = AtlasUITheme.TextGold;
            tierCard.Append(_tierDisplayText);

            _tierScaleText = new UIText("", 0.74f) { HAlign = 0.5f };
            _tierScaleText.Top.Set(34f, 0f);
            _tierScaleText.TextColor = AtlasUITheme.JadeActive;
            tierCard.Append(_tierScaleText);

            _formatBtn = new MesoButton("") { TextScale = 0.72f };
            _formatBtn.Left.Set(0f, 0f);
            _formatBtn.Top.Set(148f, 0f);
            _formatBtn.Width.Set(0f, 1f);
            _formatBtn.Height.Set(38f, 0f);
            _formatBtn.OnLeftClick += (_, _) => _twinMode = !_twinMode;
            _panel.Append(_formatBtn);

            _noBreatherBtn = new MesoButton("") { TextScale = 0.72f };
            _noBreatherBtn.Left.Set(0f, 0f);
            _noBreatherBtn.Top.Set(194f, 0f);
            _noBreatherBtn.Width.Set(0f, 1f);
            _noBreatherBtn.Height.Set(34f, 0f);
            _noBreatherBtn.OnLeftClick += (_, _) => _noBreather = !_noBreather;
            _panel.Append(_noBreatherBtn);

            _overclockBtn = new MesoButton("") { TextScale = 0.72f };
            _overclockBtn.Left.Set(0f, 0f);
            _overclockBtn.Top.Set(236f, 0f);
            _overclockBtn.Width.Set(0f, 1f);
            _overclockBtn.Height.Set(34f, 0f);
            _overclockBtn.OnLeftClick += (_, _) => _overclocked = !_overclocked;
            _panel.Append(_overclockBtn);

            _launchBtn = new MesoButton("") { TextScale = 0.84f, IsActive = true };
            _launchBtn.Left.Set(0f, 0f);
            _launchBtn.Top.Set(286f, 0f);
            _launchBtn.Width.Set(0f, 1f);
            _launchBtn.Height.Set(48f, 0f);
            _launchBtn.OnLeftClick += (_, _) =>
            {
                if (SubworldSystem.AnyActive())
                {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    Main.NewText("Return to the Sky Hub (Map Altar or Settings -> Return) before entering the Crucible.", 255, 160, 90);
                    return;
                }

                SoundEngine.PlaySound(SoundID.Roar);
                ModContent.GetInstance<BossRushUISystem>().CloseUI();
                BossRushDirectorSystem.QueueAndEnterRush(_selectedTier, _twinMode, _noBreather, _overclocked);
            };
            _panel.Append(_launchBtn);
        }

        public void SyncToBestTier()
        {
            Player p = Main.LocalPlayer;
            if (p != null && p.active)
            {
                _selectedTier = Math.Max(1, p.GetModPlayer<AtlasProgressionPlayer>().BossRushBestTier + 1);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            if (_panel.ContainsPoint(Main.MouseScreen))
            {
                player.mouseInterface = true;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            int maxUnlocked = Math.Max(1, prog.BossRushBestTier + 1);
            _selectedTier = Math.Clamp(_selectedTier, 1, maxUnlocked);

            int effTier = 11 + (_selectedTier - 1) * 3 + (_overclocked ? 2 : 0);
            int mLvl = EndgameScalingMath.GetMonsterLevel(effTier, _selectedTier);

            _recordText.SetText($"Best Cleared Tier: {prog.BossRushBestTier}   |   Reward Pool: War-Forged Colossus Set & Core");
            _tierDisplayText.SetText($"Crucible Tier {_selectedTier}  (Max Unlocked: {maxUnlocked})");
            _tierScaleText.SetText($"Base Map Tier {effTier}  |  Monster Level {mLvl}  |  Finale: Unchained War Golem");

            _formatBtn.IsActive = _twinMode;
            _formatBtn.Label = _twinMode
                ? "Format: TWIN APEX (5 Waves, Paired Bosses, +2 Sets & Bonus Unique)"
                : "Format: STANDARD CRUCIBLE (8 Solo Act Apex Bosses -> War Golem)";

            _noBreatherBtn.IsActive = _noBreather;
            _noBreatherBtn.Label = _noBreather
                ? "Vow: NO BREATHER [ON] (3s Intermissions, +30% Loot Quantity)"
                : "Vow: No Breather [OFF] (Shorten wave cooldowns for +30% Qty)";

            _overclockBtn.IsActive = _overclocked;
            _overclockBtn.Label = _overclocked
                ? "Vow: OVERCLOCKED TITANS [ON] (+2 Tiers, +12% Dmg, +50% Rarity)"
                : "Vow: Overclocked Titans [OFF] (Empower bosses for +50% Rarity)";

            _launchBtn.Label = $"ENTER THE CRUCIBLE - LAUNCH BOSS RUSH TIER {_selectedTier}";
        }
    }

    public class BossRushUISystem : ModSystem
    {
        private UserInterface _interface;
        private BossRushUIState _state;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _interface = new UserInterface();
                _state = new BossRushUIState();
                _state.Activate();
                AtlasMapUI.OnOpenBossRushUI = OpenUI;
            }
        }

        public override void Unload()
        {
            AtlasMapUI.OnOpenBossRushUI = null;
        }

        public void OpenUI()
        {
            if (_interface == null) return;
            _state.SyncToBestTier();
            _interface.SetState(_state);
        }

        public void CloseUI()
        {
            _interface?.SetState(null);
        }

        public void ToggleUI()
        {
            if (_interface == null) return;
            if (_interface.CurrentState == null) OpenUI();
            else CloseUI();
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (_interface?.CurrentState != null)
            {
                _interface.Update(gameTime);
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int mouseTextIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: Boss Rush UI",
                    delegate
                    {
                        if (_interface?.CurrentState != null)
                        {
                            _interface.Draw(Main.spriteBatch, new GameTime());
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }
    }

    public class BossRushCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "bossrush";
        public override string Usage => "/bossrush [unlock | <tier> [twin] [wave <1-9>]]";
        public override string Description => "Opens War Golem's Boss Rush UI, unlocks it for testing, or launches a specific tier/wave.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0)
            {
                ModContent.GetInstance<BossRushUISystem>().ToggleUI();
                return;
            }

            if (args[0].Equals("unlock", StringComparison.OrdinalIgnoreCase))
            {
                caller.Player.GetModPlayer<AtlasProgressionPlayer>().WarGolemSurvived = true;
                caller.Reply("War Golem Invitation unlocked! Boss Rush is now active on Page 9 of the Map Altar.", Color.Gold);
                return;
            }

            int tier = 1;
            bool twin = false;
            int startWave = 1;

            if (int.TryParse(args[0], out int parsedTier))
            {
                tier = Math.Max(1, parsedTier);
            }

            for (int i = 1; i < args.Length; i++)
            {
                if (args[i].Equals("twin", StringComparison.OrdinalIgnoreCase))
                {
                    twin = true;
                }
                else if (args[i].Equals("wave", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && int.TryParse(args[i + 1], out int parsedWave))
                {
                    startWave = parsedWave;
                    i++;
                }
            }

            caller.Reply($"Launching Boss Rush Tier {tier} (Twin: {twin}, Starting Wave: {startWave})...", Color.Gold);
            BossRushDirectorSystem.QueueAndEnterRush(tier, twin, noBreather: false, overclocked: false, startWave: startWave);
        }
    }
}