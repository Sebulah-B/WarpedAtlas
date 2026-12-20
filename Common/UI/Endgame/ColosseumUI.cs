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

namespace WarpedAtlas.Common.UI.Endgame
{
    public class ColosseumLadderUIState : UIState
    {
        private MesoPanel _panel;
        private UIText _rankHeaderText;
        private UIText _prestigeSummaryText;
        private UIText _boutTitleText;
        private UIText _boutDescText;
        private UIText _boutMetaText;

        private MesoButton _wagerButton;
        private MesoButton _fightButton;
        private MesoButton _prestigeButton;
        private MesoButton _exitButton;

        private int _selectedRank = 25;
        private bool _bloodWager = false;

        public override void OnInitialize()
        {
            _panel = new MesoPanel {
                BackgroundColor = AtlasUITheme.ObsidianBg,
                TrimColor = AtlasUITheme.GoldTrim
            };
            _panel.SetPadding(16f);
            _panel.Width.Set(520f, 0f);
            _panel.Height.Set(372f, 0f);
            _panel.HAlign = 0.5f;
            _panel.VAlign = 0.46f;
            Append(_panel);

            var title = new UIText("Blood & Glory Colosseum", 1.10f) { HAlign = 0.5f };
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
                ModContent.GetInstance<ColosseumUISystem>().CloseUI();
            };
            _panel.Append(close);

            _rankHeaderText = new UIText("", 0.86f) { HAlign = 0.5f };
            _rankHeaderText.Top.Set(34f, 0f);
            _rankHeaderText.TextColor = AtlasUITheme.TextPrimary;
            _panel.Append(_rankHeaderText);

            _prestigeSummaryText = new UIText("", 0.80f) { HAlign = 0.5f };
            _prestigeSummaryText.Top.Set(56f, 0f);
            _prestigeSummaryText.TextColor = AtlasUITheme.JadeActive;
            _panel.Append(_prestigeSummaryText);

            var boutCard = new MesoPanel {
                BackgroundColor = AtlasUITheme.ObsidianBgDeep,
                TrimColor = AtlasUITheme.GoldTrimDim,
                DrawGoldCorners = false
            };
            boutCard.SetPadding(12f);
            boutCard.Left.Set(0f, 0f);
            boutCard.Top.Set(84f, 0f);
            boutCard.Width.Set(0f, 1f);
            boutCard.Height.Set(112f, 0f);
            _panel.Append(boutCard);

            var prevRankBtn = new MesoButton("< Easier") { TextScale = 0.74f };
            prevRankBtn.Width.Set(82f, 0f);
            prevRankBtn.Height.Set(24f, 0f);
            prevRankBtn.Left.Set(0f, 0f);
            prevRankBtn.Top.Set(0f, 0f);
            prevRankBtn.OnLeftClick += (_, _) =>
            {
                if (_selectedRank < 25) _selectedRank++;
            };
            boutCard.Append(prevRankBtn);

            var nextRankBtn = new MesoButton("Harder >") { TextScale = 0.74f };
            nextRankBtn.Width.Set(82f, 0f);
            nextRankBtn.Height.Set(24f, 0f);
            nextRankBtn.Left.Set(-82f, 1f);
            nextRankBtn.Top.Set(0f, 0f);
            nextRankBtn.OnLeftClick += (_, _) =>
            {
                int minUnlocked = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>().ColosseumCurrentRank;
                if (_selectedRank > minUnlocked) _selectedRank--;
            };
            boutCard.Append(nextRankBtn);

            _boutTitleText = new UIText("", 0.94f) { HAlign = 0.5f };
            _boutTitleText.Top.Set(26f, 0f);
            _boutTitleText.TextColor = AtlasUITheme.TextGold;
            boutCard.Append(_boutTitleText);

            _boutDescText = new UIText("", 0.80f) { HAlign = 0.5f };
            _boutDescText.Top.Set(54f, 0f);
            _boutDescText.TextColor = AtlasUITheme.TextPrimary;
            boutCard.Append(_boutDescText);

            _boutMetaText = new UIText("", 0.76f) { HAlign = 0.5f };
            _boutMetaText.Top.Set(76f, 0f);
            _boutMetaText.TextColor = AtlasUITheme.JadeActive;
            boutCard.Append(_boutMetaText);

            _wagerButton = new MesoButton("") { TextScale = 0.74f };
            _wagerButton.Left.Set(0f, 0f);
            _wagerButton.Top.Set(208f, 0f);
            _wagerButton.Width.Set(0f, 1f);
            _wagerButton.Height.Set(34f, 0f);
            _wagerButton.OnLeftClick += (_, _) => _bloodWager = !_bloodWager;
            _panel.Append(_wagerButton);

            _fightButton = new MesoButton("") { TextScale = 0.86f, IsActive = true };
            _fightButton.Left.Set(0f, 0f);
            _fightButton.Top.Set(250f, 0f);
            _fightButton.Width.Set(0f, 1f);
            _fightButton.Height.Set(38f, 0f);
            _fightButton.OnLeftClick += (_, _) =>
            {
                if (SubworldSystem.AnyActive())
                {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    Main.NewText("Return to the Sky Hub (Map Altar or Settings -> Return) before entering a new bout.", 255, 160, 90);
                    return;
                }

                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                SoundEngine.PlaySound(SoundID.Roar);
                ModContent.GetInstance<ColosseumUISystem>().CloseUI();
                ColosseumDirectorSystem.QueueAndEnterBout(_selectedRank, prog.ColosseumPrestigeTier, _bloodWager);
            };
            _panel.Append(_fightButton);

            float innerW = 520f - 32f;
            float splitW = (innerW - 10f) * 0.5f;

            _prestigeButton = new MesoButton("") { TextScale = 0.80f };
            _prestigeButton.Left.Set(0f, 0f);
            _prestigeButton.Top.Set(298f, 0f);
            _prestigeButton.Width.Set(splitW, 0f);
            _prestigeButton.Height.Set(34f, 0f);
            _prestigeButton.OnLeftClick += (_, _) =>
            {
                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.ColosseumCurrentRank <= 1)
                {
                    prog.ColosseumPrestigeTier++;
                    prog.ColosseumCurrentRank = 25;
                    _selectedRank = 25;
                    SoundEngine.PlaySound(SoundID.Item4);
                    Main.NewText($"[c/ffd700:Colosseum Prestiged to Season {prog.ColosseumPrestigeTier}! Ladder reset to Rank 25 with +10 Monster Levels & boosted loot!]", 255, 225, 100);
                }
            };
            _panel.Append(_prestigeButton);

            _exitButton = new MesoButton("Return to Overworld") { TextScale = 0.80f };
            _exitButton.Left.Set(splitW + 10f, 0f);
            _exitButton.Top.Set(298f, 0f);
            _exitButton.Width.Set(splitW, 0f);
            _exitButton.Height.Set(34f, 0f);
            _exitButton.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<ColosseumUISystem>().CloseUI();
                if (SubworldSystem.IsActive<ColosseumArenaSubworld>())
                {
                    SubworldSystem.Exit();
                }
            };
            _panel.Append(_exitButton);
        }

        public void SyncToPlayerRank()
        {
            Player p = Main.LocalPlayer;
            if (p != null && p.active)
            {
                _selectedRank = Math.Clamp(p.GetModPlayer<AtlasProgressionPlayer>().ColosseumCurrentRank, 1, 25);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            if (_panel.ContainsPoint(Main.MouseScreen))
            {
                player.mouseInterface = true;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            _selectedRank = Math.Clamp(_selectedRank, prog.ColosseumCurrentRank, 25);

            ColosseumBoutDefinition bout = ColosseumLadderRegistry.GetBout(_selectedRank, prog.ColosseumPrestigeTier);

            _rankHeaderText.SetText($"Current Standing: Rank {prog.ColosseumCurrentRank} / 25   |   Prestige Season {prog.ColosseumPrestigeTier}");
            _prestigeSummaryText.SetText(prog.WarGolemSurvived
                ? "War Golem Trial: PASSED (Boss Rush Unlocked)"
                : "Topple Rank 1 to face the War Golem's Intervention");

            _boutTitleText.SetText($"Rank {bout.Rank} — {bout.Title}");
            _boutDescText.SetText(bout.Subtitle);

            string pitLabel = bout.PitMode switch
            {
                ArenaPitMode.OpenWithSharks => "Hazard: Flooded Shark Pit OPEN",
                ArenaPitMode.OpensAtBossPhase2 => "Hazard: Shark Pit Opens in Phase 2",
                _ => prog.ColosseumPrestigeTier >= 2 ? "Hazard: Prestige Shark Pit OPEN" : "Arena Floor: Sealed Grate"
            };
            _boutMetaText.SetText(pitLabel);

            _wagerButton.IsActive = _bloodWager;
            _wagerButton.Label = _bloodWager
                ? "Blood Wager: ON (+2 Tiers, All Magic+, +75% Rarity & Set Drop)"
                : "Blood Wager: OFF (Click to Stake Harder Bout for Bonus Loot)";

            _fightButton.Label = $"ENTER THE SANDS — CHALLENGE RANK {bout.Rank}";

            bool canPrestige = prog.ColosseumCurrentRank <= 1;
            _prestigeButton.IsLocked = !canPrestige;
            _prestigeButton.IsActive = canPrestige;
            _prestigeButton.Label = canPrestige
                ? $"Prestige to Season {prog.ColosseumPrestigeTier + 1}"
                : "Prestige (Claim Rank 1)";
        }
    }

    public class ColosseumUISystem : ModSystem
    {
        private UserInterface _interface;
        private ColosseumLadderUIState _state;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _interface = new UserInterface();
                _state = new ColosseumLadderUIState();
                _state.Activate();
            }
        }

        public void OpenUI()
        {
            if (_interface == null) return;
            _state.SyncToPlayerRank();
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
                    "WarpedAtlas: Colosseum Career UI",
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

    public class ColosseumCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "colosseum";
        public override string Usage => "/colosseum [rank 1-25] [wager]";
        public override string Description => "Opens the Blood & Glory Colosseum Career UI, or directly launches a specific Rank bout for testing.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0)
            {
                ModContent.GetInstance<ColosseumUISystem>().ToggleUI();
                return;
            }

            if (args[0].Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                if (SubworldSystem.IsActive<ColosseumArenaSubworld>())
                    SubworldSystem.Exit();
                return;
            }

            if (int.TryParse(args[0], out int rank))
            {
                bool wager = args.Length >= 2 && args[1].Equals("wager", StringComparison.OrdinalIgnoreCase);
                int prestige = caller.Player.GetModPlayer<AtlasProgressionPlayer>().ColosseumPrestigeTier;
                caller.Reply($"Entering Colosseum Rank {Math.Clamp(rank, 1, 25)} (Prestige {prestige}, Wager: {wager})...", Color.Gold);
                ColosseumDirectorSystem.QueueAndEnterBout(rank, prestige, wager);
            }
        }
    }
}