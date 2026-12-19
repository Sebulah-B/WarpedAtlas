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
using WarpedAtlas.Content.Endgame;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Content.UI.Theme;

namespace WarpedAtlas.Content.UI
{
    public enum NodeState { Locked, Unlocked, Completed }

    public class MapLineCanvas : UIElement
    {
        public List<UIMapNode> Nodes = new List<UIMapNode>();

        protected override void DrawSelf(SpriteBatch spriteBatch) {
            base.DrawSelf(spriteBatch);
            for (int i = 0; i < Nodes.Count - 1; i++) {
                Vector2 start = Nodes[i].GetDimensions().Center();
                Vector2 end = Nodes[i + 1].GetDimensions().Center();

                Color lineColor = Nodes[i + 1].State == NodeState.Locked
                    ? AtlasUITheme.StoneBorderInner * 0.65f
                    : AtlasUITheme.GoldTrim;

                AtlasUITheme.DrawUILine(spriteBatch, start, end, lineColor, 4f);
            }
        }
    }

    public class UIMapNode : MesoPanel
    {
        public MapProfile Profile;
        public int Tier;
        public int ZoneIndex;
        public string LabelText;
        public bool IsBossNode;
        public NodeState State;
        private readonly int _itemId;
        private readonly UIText tooltipReference;

        public UIMapNode(int itemId, MapProfile profile, int tier, int zoneIndex, string label, bool isBossNode, NodeState state, UIText tooltip) {
            _itemId = itemId;
            Profile = profile;
            Tier = tier;
            ZoneIndex = zoneIndex;
            LabelText = label;
            IsBossNode = isBossNode;
            State = state;
            tooltipReference = tooltip;

            SetPadding(6f);
            Width.Set(56f, 0f);
            Height.Set(56f, 0f);
            Main.instance.LoadItem(itemId);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch) {
            base.DrawSelf(spriteBatch);

            Texture2D tex = TextureAssets.Item[_itemId].Value;
            Rectangle frame = Main.itemAnimations[_itemId] != null
                ? Main.itemAnimations[_itemId].GetFrame(tex)
                : tex.Frame();

            int maxDim = Math.Max(frame.Width, frame.Height);
            float scale = maxDim > 34 ? 34f / maxDim : 1f;
            Color iconColor = State == NodeState.Locked ? Color.DarkGray * 0.45f : Color.White;

            spriteBatch.Draw(
                tex,
                GetDimensions().Center(),
                frame,
                iconColor,
                0f,
                frame.Size() * 0.5f,
                scale,
                SpriteEffects.None,
                0f
            );
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);

            if (Main.LocalPlayer != null && Main.LocalPlayer.active) {
                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.HighestUnlockedAct > Tier || (prog.HighestUnlockedAct == Tier && prog.HighestUnlockedZone > ZoneIndex)) {
                    State = NodeState.Completed;
                } else if (prog.HighestUnlockedAct == Tier && prog.HighestUnlockedZone == ZoneIndex) {
                    State = NodeState.Unlocked;
                } else {
                    State = NodeState.Locked;
                }
            }

            if (State == NodeState.Completed) {
                BackgroundColor = IsMouseHovering ? AtlasUITheme.StoneHover : new Color(42, 34, 22, 240);
                TrimColor = IsBossNode ? AtlasUITheme.CrimsonDanger : AtlasUITheme.GoldTrim;
                InnerBevelColor = IsMouseHovering ? AtlasUITheme.GoldTrim : AtlasUITheme.StoneBorderInner;
                DrawGoldCorners = true;
            } else if (State == NodeState.Unlocked) {
                BackgroundColor = IsMouseHovering ? AtlasUITheme.StoneHover : AtlasUITheme.StoneSurface;
                TrimColor = IsMouseHovering ? AtlasUITheme.TextPrimary : AtlasUITheme.JadeActive;
                InnerBevelColor = AtlasUITheme.JadeGlow;
                DrawGoldCorners = true;
            } else {
                BackgroundColor = AtlasUITheme.StoneLocked;
                TrimColor = AtlasUITheme.StoneBorderInner;
                InnerBevelColor = AtlasUITheme.StoneBorderOuter;
                DrawGoldCorners = false;
            }
        }

        public override void MouseOver(UIMouseEvent evt) {
            base.MouseOver(evt);
            SoundEngine.PlaySound(SoundID.MenuTick);
            string status = State switch {
                NodeState.Completed => " [Completed - Click to Replay]",
                NodeState.Unlocked => " [Deploy Ready]",
                _ => " [Locked]"
            };
            tooltipReference.SetText(LabelText + status);
        }

        public override void MouseOut(UIMouseEvent evt) {
            base.MouseOut(evt);
            tooltipReference.SetText("Select a destination on the sacred web...");
        }
    }

    public class UIEndgameActivityCard : MesoPanel
    {
        private readonly string _hoverDescription;
        private readonly string _defaultFooter;
        private readonly UIText _tooltipRef;
        private readonly Color _baseBg;
        private readonly Color _baseTrim;
        private readonly bool _isUnlocked;

        public UIEndgameActivityCard(
            int iconItemId,
            string title,
            string subtitle,
            string statusTag,
            string hoverDescription,
            string defaultFooter,
            bool isUnlocked,
            Color accentColor,
            UIText tooltipRef,
            Action onClick)
        {
            _hoverDescription = hoverDescription;
            _defaultFooter = defaultFooter;
            _tooltipRef = tooltipRef;
            _isUnlocked = isUnlocked;

            _baseBg = isUnlocked ? AtlasUITheme.StoneSurface : AtlasUITheme.StoneLocked;
            _baseTrim = isUnlocked ? accentColor : AtlasUITheme.StoneBorderInner;

            SetPadding(8f);
            Width.Set(142f, 0f);
            Height.Set(152f, 0f);
            BackgroundColor = _baseBg;
            TrimColor = _baseTrim;
            DrawGoldCorners = isUnlocked;

            Main.instance.LoadItem(iconItemId);
            var icon = new UIImage(TextureAssets.Item[iconItemId])
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                Color = isUnlocked ? Color.White : Color.Gray * 0.5f
            };
            icon.Top.Set(10f, 0f);
            Append(icon);

            var titleText = new UIText(title, 0.78f)
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                TextColor = isUnlocked ? accentColor : AtlasUITheme.TextMuted
            };
            titleText.Top.Set(64f, 0f);
            Append(titleText);

            var subText = new UIText(subtitle, 0.70f)
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                TextColor = isUnlocked ? AtlasUITheme.TextPrimary : AtlasUITheme.TextMuted
            };
            subText.Top.Set(88f, 0f);
            Append(subText);

            var statusText = new UIText(statusTag, 0.68f)
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                TextColor = isUnlocked ? AtlasUITheme.JadeActive : AtlasUITheme.CrimsonDanger
            };
            statusText.Top.Set(112f, 0f);
            Append(statusText);

            OnLeftClick += (_, _) => onClick?.Invoke();
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
            SoundEngine.PlaySound(SoundID.MenuTick);
            TrimColor = _isUnlocked ? AtlasUITheme.TextPrimary : AtlasUITheme.CrimsonDanger;
            BackgroundColor = _isUnlocked ? AtlasUITheme.StoneHover : AtlasUITheme.ObsidianBgDeep;
            _tooltipRef.SetText(_hoverDescription);
        }

        public override void MouseOut(UIMouseEvent evt)
        {
            base.MouseOut(evt);
            TrimColor = _baseTrim;
            BackgroundColor = _baseBg;
            _tooltipRef.SetText(_defaultFooter);
        }
    }

    public class AtlasMapUI : UIState
    {
        public const int EndgameTab = 9;

        // Extensibility hooks for Step 4 (Lihzahrd Temple UI) and Step 5 (Boss Rush UI)
        public static Action OnOpenTempleUI;
        public static Action OnOpenBossRushUI;

        private MesoPanel panel;
        private MapLineCanvas lineCanvas;
        private UIText descriptionText;
        private UIText actTitleText;
        private UIText progressSubtitleText;
        private MesoButton prevButton;
        private MesoButton nextButton;

        public int CurrentActTab = 1;

        public override void OnInitialize() {
            panel = new MesoPanel();
            panel.SetPadding(14f);
            panel.Width.Set(660f, 0f);
            panel.Height.Set(356f, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.48f;
            Append(panel);

            // Row 1 (Y = 6): Main Act / Endgame Header & Close Button
            actTitleText = new UIText("Campaign: Act 1", 1.15f, large: false);
            actTitleText.Top.Set(6f, 0f);
            actTitleText.HAlign = 0.5f;
            actTitleText.TextColor = AtlasUITheme.TextGold;
            panel.Append(actTitleText);

            var closeButton = new MesoButton("X") { TextScale = 0.82f };
            closeButton.Width.Set(26f, 0f);
            closeButton.Height.Set(26f, 0f);
            closeButton.Top.Set(2f, 0f);
            closeButton.Left.Set(-28f, 1f);
            closeButton.OnLeftClick += (_, _) => {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<Systems.AtlasUISystem>().AtlasMapInterface.SetState(null);
            };
            panel.Append(closeButton);

            // Row 2 (Y = 38): Dedicated Navigation & Progress Row
            progressSubtitleText = new UIText("Unlocked: Act 1, Zone 1", 0.80f);
            progressSubtitleText.Top.Set(42f, 0f);
            progressSubtitleText.HAlign = 0.5f;
            progressSubtitleText.TextColor = AtlasUITheme.TextMuted;
            panel.Append(progressSubtitleText);

            prevButton = new MesoButton("< Prev Act") { TextScale = 0.78f };
            prevButton.Width.Set(104f, 0f);
            prevButton.Height.Set(26f, 0f);
            prevButton.Top.Set(38f, 0f);
            prevButton.Left.Set(4f, 0f);
            prevButton.OnLeftClick += (_, _) => {
                if (CurrentActTab > 1) {
                    CurrentActTab--;
                    BuildActNodes();
                }
            };

            nextButton = new MesoButton("Next Act >") { TextScale = 0.78f };
            nextButton.Width.Set(104f, 0f);
            nextButton.Height.Set(26f, 0f);
            nextButton.Top.Set(38f, 0f);
            nextButton.Left.Set(-108f, 1f);
            nextButton.OnLeftClick += (_, _) => {
                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                int maxTab = IsEndgameUnlocked(prog) ? EndgameTab : Math.Clamp(prog.HighestUnlockedAct, 1, 8);
                if (CurrentActTab < maxTab) {
                    CurrentActTab++;
                    BuildActNodes();
                }
            };

            // Row 3 (Y = 76..270): Node / Activity Card Canvas
            lineCanvas = new MapLineCanvas();
            lineCanvas.Width.Set(0f, 1f);
            lineCanvas.Height.Set(194f, 0f);
            lineCanvas.Top.Set(76f, 0f);
            panel.Append(lineCanvas);

            // Row 4 (Y = 292): Destination Tooltip Footer
            descriptionText = new UIText("Select a destination on the sacred web...", 0.85f);
            descriptionText.Top.Set(292f, 0f);
            descriptionText.HAlign = 0.5f;
            descriptionText.TextColor = AtlasUITheme.TextPrimary;
            panel.Append(descriptionText);
        }

        private static bool IsEndgameUnlocked(AtlasProgressionPlayer prog)
        {
            return prog.HighestUnlockedAct > 8 || (prog.HighestUnlockedAct == 8 && prog.HighestUnlockedZone > 4);
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);

            if (panel != null && panel.ContainsPoint(Main.MouseScreen) && Main.LocalPlayer != null && Main.LocalPlayer.active) {
                Main.LocalPlayer.mouseInterface = true;
            }
        }

        public override void OnActivate() {
            base.OnActivate();
            if (Main.LocalPlayer != null && Main.LocalPlayer.active) {
                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                CurrentActTab = IsEndgameUnlocked(prog) ? EndgameTab : Math.Clamp(prog.HighestUnlockedAct, 1, 8);
                BuildActNodes();
            }
        }

        public void BuildActNodes() {
            if (lineCanvas == null || Main.LocalPlayer == null || !Main.LocalPlayer.active) return;

            lineCanvas.RemoveAllChildren();
            lineCanvas.Nodes.Clear();

            var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
            bool endgameUnlocked = IsEndgameUnlocked(prog);

            prevButton.Remove();
            nextButton.Remove();

            if (CurrentActTab >= EndgameTab)
            {
                BuildEndgamePage(prog);
                return;
            }

            int activeTab = Math.Clamp(CurrentActTab, 1, 8);

            MapProfile actProfile = activeTab switch {
                1 => new DungeonProfile(),
                2 => new LihzahrdProfile(),
                3 => new SandstoneProfile(),
                4 => new HallowedProfile(),
                5 => new CryoFrostProfile(),
                6 => new HellforgeProfile(),
                7 => new GraniteProfile(),
                8 => new FungalProfile(),
                _ => new DungeonProfile()
            };

            string actName = actProfile.DisplayName;
            bool actCompleted = prog.HighestUnlockedAct > activeTab || (activeTab == 8 && endgameUnlocked);

            panel.BackgroundColor = AtlasUITheme.ObsidianBg;
            panel.TrimColor = actCompleted ? AtlasUITheme.GoldTrim : AtlasUITheme.GoldTrimDim;
            actTitleText.TextColor = actCompleted ? AtlasUITheme.TextGold : AtlasUITheme.TextPrimary;
            actTitleText.SetText($"Act {activeTab}: {actName}");
            progressSubtitleText.SetText($"Campaign Progress: Act {prog.HighestUnlockedAct}, Zone {prog.HighestUnlockedZone}");
            descriptionText.SetText("Select a destination on the sacred web...");

            if (activeTab > 1) {
                prevButton.Label = "< Prev Act";
                panel.Append(prevButton);
            }
            if (activeTab < 8 && actCompleted) {
                nextButton.Label = "Next Act >";
                panel.Append(nextButton);
            } else if (activeTab == 8 && endgameUnlocked) {
                nextButton.Label = "Endgame >";
                panel.Append(nextButton);
            }

            // Inner canvas width = 632px; 4 nodes (56px wide) spaced evenly from X = 56 to X = 520
            var node1 = CreateNode(56f, 102f, GetIcon(activeTab, 1), actProfile, activeTab, 1, $"{actName} - Outskirts", false);
            var node2 = CreateNode(210f, 30f, GetIcon(activeTab, 2), actProfile, activeTab, 2, $"{actName} - Depths", false);
            var node3 = CreateNode(366f, 102f, GetIcon(activeTab, 3), actProfile, activeTab, 3, $"{actName} - Sanctum", false);
            var bossNode = CreateNode(520f, 30f, GetIcon(activeTab, 4), actProfile, activeTab, 4, $"{actName} - Apex Domain", true);

            lineCanvas.Append(node1);
            lineCanvas.Append(node2);
            lineCanvas.Append(node3);
            lineCanvas.Append(bossNode);

            lineCanvas.Nodes.Add(node1);
            lineCanvas.Nodes.Add(node2);
            lineCanvas.Nodes.Add(node3);
            lineCanvas.Nodes.Add(bossNode);
        }

        private void BuildEndgamePage(AtlasProgressionPlayer prog)
        {
            const string defaultFooter = "Choose an Endgame activity to forge Tier 9+ gear, Set Armor & Uniques...";

            panel.BackgroundColor = AtlasUITheme.ObsidianBgDeep;
            panel.TrimColor = AtlasUITheme.GoldTrim;

            actTitleText.TextColor = AtlasUITheme.TextGold;
            actTitleText.SetText("Endgame Atlas: Eternal Realms");

            string rushStatus = prog.WarGolemSurvived ? "Unlocked" : "Sealed";
            progressSubtitleText.SetText($"Colosseum: Rank {prog.ColosseumCurrentRank} (P{prog.ColosseumPrestigeTier})  |  Temple: Layer {prog.TempleHighestLayer}  |  Rush: {rushStatus}");
            descriptionText.SetText(defaultFooter);

            prevButton.Label = "< Act 8";
            panel.Append(prevButton);

            // 4 cards (142px wide, 14px gap = 610px total) centered inside 632px canvas
            float cardW = 142f;
            float gap = 14f;
            float startX = 11f;
            float cardY = 20f;

            // 1. Scalable Atlas Maps (Tier 9+)
            int suggestedMapTier = 9 + Math.Max(0, prog.TempleHighestLayer - 1) + prog.ColosseumPrestigeTier;
            var atlasMapsCard = new UIEndgameActivityCard(
                ItemID.CelestialSigil,
                "Atlas Maps",
                $"Tier {suggestedMapTier}+",
                "[Click to Launch]",
                $"Launch a scalable Tier {suggestedMapTier} Endgame Map with Magic/Rare packs, Traps & Exiles.",
                defaultFooter,
                isUnlocked: true,
                accentColor: AtlasUITheme.JadeActive,
                tooltipRef: descriptionText,
                onClick: () =>
                {
                    SoundEngine.PlaySound(SoundID.Chat);
                    ModContent.GetInstance<Systems.AtlasUISystem>().AtlasMapInterface.SetState(null);

                    MapProfile[] pool =
                    {
                        new DungeonProfile(), new LihzahrdProfile(), new SandstoneProfile(), new HallowedProfile(),
                        new CryoFrostProfile(), new HellforgeProfile(), new GraniteProfile(), new FungalProfile()
                    };
                    MapProfile chosen = pool[Main.rand.Next(pool.Length)];
                    MapRunContext ctx = MapRunContext.CreateEndgameMap(
                        chosen,
                        suggestedMapTier,
                        MapModifierId.AllMagicMinimum,
                        MapModifierId.LabyrinthDeadEnds
                    );
                    EndgameRunManager.BeginRun(ctx);
                    SubworldSystem.Enter<BaseDungeonSubworld>();
                }
            );
            atlasMapsCard.Left.Set(startX, 0f);
            atlasMapsCard.Top.Set(cardY, 0f);
            lineCanvas.Append(atlasMapsCard);

            // 2. Blood & Glory Colosseum
            var colosseumCard = new UIEndgameActivityCard(
                ItemID.GladiatorHelmet,
                "Colosseum",
                $"Rank {prog.ColosseumCurrentRank} / 25",
                prog.ColosseumPrestigeTier > 0 ? $"Prestige {prog.ColosseumPrestigeTier}" : "[Arena Open]",
                "Enter the Blood & Glory Colosseum ladder, Shark Pit bouts & the War Golem's trial.",
                defaultFooter,
                isUnlocked: true,
                accentColor: AtlasUITheme.GoldTrim,
                tooltipRef: descriptionText,
                onClick: () =>
                {
                    SoundEngine.PlaySound(SoundID.MenuOpen);
                    ModContent.GetInstance<Systems.AtlasUISystem>().AtlasMapInterface.SetState(null);
                    ModContent.GetInstance<ColosseumUISystem>().OpenUI();
                }
            );
            colosseumCard.Left.Set(startX + (cardW + gap), 0f);
            colosseumCard.Top.Set(cardY, 0f);
            lineCanvas.Append(colosseumCard);

            // 3. Infinite Lihzahrd Temple (hooks automatically into Step 4)
            bool templeReady = OnOpenTempleUI != null;
            var templeCard = new UIEndgameActivityCard(
                ItemID.LihzahrdPowerCell,
                "Lihzahrd Temple",
                $"Layer {prog.TempleHighestLayer}",
                templeReady ? "[Climb Ready]" : "[Preview Map]",
                templeReady
                    ? "Ascend the forking 5x6 Lihzahrd Pyramid, slot Temple Tokens & confront the Solar Deity."
                    : "Temple Pyramid UI arrives next (Step 4) — Click to run a Tier 10 Lihzahrd Trap preview!",
                defaultFooter,
                isUnlocked: true,
                accentColor: new Color(130, 235, 145),
                tooltipRef: descriptionText,
                onClick: () =>
                {
                    ModContent.GetInstance<Systems.AtlasUISystem>().AtlasMapInterface.SetState(null);
                    if (OnOpenTempleUI != null)
                    {
                        SoundEngine.PlaySound(SoundID.MenuOpen);
                        OnOpenTempleUI.Invoke();
                    }
                    else
                    {
                        SoundEngine.PlaySound(SoundID.Chat);
                        MapRunContext preview = MapRunContext.CreateEndgameMap(
                            new LihzahrdProfile(),
                            10,
                            MapModifierId.SearingTraps,
                            MapModifierId.AllMagicMinimum
                        );
                        EndgameRunManager.BeginRun(preview);
                        SubworldSystem.Enter<BaseDungeonSubworld>();
                    }
                }
            );
            templeCard.Left.Set(startX + (cardW + gap) * 2f, 0f);
            templeCard.Top.Set(cardY, 0f);
            lineCanvas.Append(templeCard);

            // 4. War Golem's Boss Rush (unlocks after surviving War Golem at Colosseum Rank 1)
            bool rushUnlocked = prog.WarGolemSurvived;
            string rushTag = !rushUnlocked
                ? "[Sealed]"
                : (OnOpenBossRushUI != null ? $"Best Tier {prog.BossRushBestTier}" : "[Unlocked]");
            string rushHover = !rushUnlocked
                ? "Locked: Claim Rank 1 in the Colosseum and survive the War Golem's Intervention."
                : (OnOpenBossRushUI != null
                    ? "Enter the War Golem's Boss Rush gauntlet for Revamped Act Bosses & Colossus loot."
                    : "Invitation earned! The Boss Rush Arena is being forged in Step 5.");

            var bossRushCard = new UIEndgameActivityCard(
                ItemID.EyeoftheGolem,
                "Boss Rush",
                "War Golem",
                rushTag,
                rushHover,
                defaultFooter,
                isUnlocked: rushUnlocked,
                accentColor: AtlasUITheme.CrimsonDanger,
                tooltipRef: descriptionText,
                onClick: () =>
                {
                    if (!rushUnlocked)
                    {
                        SoundEngine.PlaySound(SoundID.MenuTick);
                        Main.NewText("Defeat the Gladiator King (Colosseum Rank 1) and survive the War Golem to unlock Boss Rush.", 255, 120, 100);
                        return;
                    }

                    ModContent.GetInstance<Systems.AtlasUISystem>().AtlasMapInterface.SetState(null);
                    if (OnOpenBossRushUI != null)
                    {
                        SoundEngine.PlaySound(SoundID.Roar);
                        OnOpenBossRushUI.Invoke();
                    }
                    else
                    {
                        SoundEngine.PlaySound(SoundID.MenuTick);
                        Main.NewText("War Golem Invitation verified! Boss Rush Gauntlet unlocks in Step 5.", 255, 215, 90);
                    }
                }
            );
            bossRushCard.Left.Set(startX + (cardW + gap) * 3f, 0f);
            bossRushCard.Top.Set(cardY, 0f);
            lineCanvas.Append(bossRushCard);
        }

        private int GetIcon(int act, int zone) {
            if (act == 1) return zone switch { 1 => ItemID.Tombstone, 2 => ItemID.Bone, 3 => ItemID.Skull, _ => ItemID.DemonHeart };
            if (act == 2) return zone switch { 1 => ItemID.JungleSpores, 2 => ItemID.Vine, 3 => ItemID.LihzahrdPowerCell, _ => ItemID.EyeoftheGolem };
            if (act == 3) return zone switch { 1 => ItemID.SandBlock, 2 => ItemID.AntlionMandible, 3 => ItemID.FossilOre, _ => ItemID.PharaohsMask };
            if (act == 4) return zone switch { 1 => ItemID.CrystalShard, 2 => ItemID.PixieDust, 3 => ItemID.UnicornHorn, _ => ItemID.HallowedBar };
            if (act == 5) return zone switch { 1 => ItemID.IceBlock, 2 => ItemID.Shiverthorn, 3 => ItemID.FrostCore, _ => ItemID.IceSickle };
            if (act == 6) return zone switch { 1 => ItemID.AshBlock, 2 => ItemID.Hellstone, 3 => ItemID.ObsidianRose, _ => ItemID.LivingFireBlock };
            if (act == 7) return zone switch { 1 => ItemID.Granite, 2 => ItemID.Geode, 3 => ItemID.NightVisionHelmet, _ => ItemID.ThunderSpear };
            if (act == 8) return zone switch { 1 => ItemID.GlowingMushroom, 2 => ItemID.TruffleWorm, 3 => ItemID.ShroomiteBar, _ => ItemID.Autohammer };
            return ItemID.DirtBlock;
        }

        private UIMapNode CreateNode(float x, float y, int itemId, MapProfile profile, int tier, int zoneIndex, string label, bool isBoss) {
            var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();

            NodeState initialState = NodeState.Locked;
            if (prog.HighestUnlockedAct > tier || (prog.HighestUnlockedAct == tier && prog.HighestUnlockedZone > zoneIndex)) {
                initialState = NodeState.Completed;
            } else if (prog.HighestUnlockedAct == tier && prog.HighestUnlockedZone == zoneIndex) {
                initialState = NodeState.Unlocked;
            }

            var node = new UIMapNode(itemId, profile, tier, zoneIndex, label, isBoss, initialState, descriptionText);
            node.Left.Set(x, 0f);
            node.Top.Set(y, 0f);

            node.OnLeftClick += (evt, element) => {
                var liveProg = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                bool isUnlocked = liveProg.HighestUnlockedAct > tier || (liveProg.HighestUnlockedAct == tier && liveProg.HighestUnlockedZone >= zoneIndex);

                if (!isUnlocked) {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    Main.NewText("This zone is sealed. Complete the preceding zones first.", 255, 100, 100);
                    return;
                }

                SoundEngine.PlaySound(SoundID.Chat);
                EndgameRunManager.BeginRun(MapRunContext.CreateCampaignDefault(profile, tier, zoneIndex));

                liveProg.ActiveRunAct = tier;
                liveProg.ActiveRunZone = zoneIndex;

                Main.NewText($"  Deploying to: {label} (Act {tier}, Zone {zoneIndex})", 0, 255, 100);
                ModContent.GetInstance<Systems.AtlasUISystem>().AtlasMapInterface.SetState(null);

                if (isBoss) SubworldSystem.Enter<BossDomainSubworld>();
                else SubworldSystem.Enter<BaseDungeonSubworld>();
            };
            return node;
        }
    }
}