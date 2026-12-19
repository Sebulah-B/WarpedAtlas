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
                    ? new Color(60, 60, 60, 150)
                    : new Color(200, 160, 60, 255);
                Vector2 edge = end - start;
                if (edge.LengthSquared() >= 1f) {
                    spriteBatch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), lineColor, (float)Math.Atan2(edge.Y, edge.X), new Vector2(0f, 0.5f), new Vector2(edge.Length(), 4f), SpriteEffects.None, 0f);
                }
            }
        }
    }

    public class UIMapNode : UIPanel
    {
        public MapProfile Profile;
        public int Tier;
        public int ZoneIndex;
        public string LabelText;
        public bool IsBossNode;
        public NodeState State;
        private UIText tooltipReference;
        private UIImage iconImage;

        public UIMapNode(int itemId, MapProfile profile, int tier, int zoneIndex, string label, bool isBossNode, NodeState state, UIText tooltip) {
            Profile = profile;
            Tier = tier;
            ZoneIndex = zoneIndex;
            LabelText = label;
            IsBossNode = isBossNode;
            State = state;
            tooltipReference = tooltip;
            Width.Set(56f, 0f);
            Height.Set(56f, 0f);

            Main.instance.LoadItem(itemId);
            iconImage = new UIImage(TextureAssets.Item[itemId]);
            iconImage.HAlign = 0.5f;
            iconImage.VAlign = 0.5f;
            iconImage.IgnoresMouseInteraction = true;
            Append(iconImage);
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

            if (iconImage != null) {
                iconImage.Color = State == NodeState.Locked ? Color.DarkGray * 0.5f : Color.White;
            }

            if (State == NodeState.Completed) {
                BorderColor = IsBossNode ? new Color(255, 50, 50, 255) : new Color(255, 215, 0, 255);
                BackgroundColor = new Color(60, 50, 20, 230);
            } else if (State == NodeState.Unlocked) {
                BorderColor = IsMouseHovering ? Color.White : new Color(0, 255, 255, 255);
                BackgroundColor = new Color(20, 50, 90, 230);
            } else {
                BorderColor = new Color(60, 60, 60, 255);
                BackgroundColor = new Color(20, 20, 20, 230);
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

    public class UIEndgameActivityCard : UIPanel
    {
        private readonly string _hoverDescription;
        private readonly string _defaultFooter;
        private readonly UIText _tooltipRef;
        private readonly Color _baseBg;
        private readonly Color _baseBorder;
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

            _baseBg = isUnlocked ? new Color(30, 24, 38, 238) : new Color(20, 20, 24, 225);
            _baseBorder = isUnlocked ? accentColor : new Color(75, 75, 85, 220);

            SetPadding(8f);
            Width.Set(142f, 0f);
            Height.Set(152f, 0f);
            BackgroundColor = _baseBg;
            BorderColor = _baseBorder;

            Main.instance.LoadItem(iconItemId);
            var icon = new UIImage(TextureAssets.Item[iconItemId])
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                Color = isUnlocked ? Color.White : Color.Gray * 0.55f
            };
            icon.Top.Set(10f, 0f);
            Append(icon);

            var titleText = new UIText(title, 0.78f)
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                TextColor = isUnlocked ? accentColor : Color.Gray
            };
            titleText.Top.Set(64f, 0f);
            Append(titleText);

            var subText = new UIText(subtitle, 0.70f)
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                TextColor = isUnlocked ? Color.LightGray : Color.DimGray
            };
            subText.Top.Set(88f, 0f);
            Append(subText);

            var statusText = new UIText(statusTag, 0.68f)
            {
                HAlign = 0.5f,
                IgnoresMouseInteraction = true,
                TextColor = isUnlocked ? new Color(130, 240, 155) : new Color(215, 110, 100)
            };
            statusText.Top.Set(112f, 0f);
            Append(statusText);

            OnLeftClick += (_, _) => onClick?.Invoke();
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
            SoundEngine.PlaySound(SoundID.MenuTick);
            BorderColor = _isUnlocked ? Color.White : new Color(130, 110, 110);
            BackgroundColor = _isUnlocked ? new Color(46, 36, 56, 248) : new Color(28, 24, 28, 235);
            _tooltipRef.SetText(_hoverDescription);
        }

        public override void MouseOut(UIMouseEvent evt)
        {
            base.MouseOut(evt);
            BorderColor = _baseBorder;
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

        private UIPanel panel;
        private MapLineCanvas lineCanvas;
        private UIText descriptionText;
        private UIText actTitleText;
        private UIText progressSubtitleText;
        private UIText prevButton;
        private UIText nextButton;

        public int CurrentActTab = 1;

        public override void OnInitialize() {
            panel = new UIPanel();
            panel.SetPadding(14f);
            panel.Width.Set(660f, 0f);
            panel.Height.Set(356f, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.48f;
            Append(panel);

            // Row 1 (Y = 8): Main Act / Endgame Header & Close Button
            actTitleText = new UIText("Campaign: Act 1", 1.15f, large: false);
            actTitleText.Top.Set(8f, 0f);
            actTitleText.HAlign = 0.5f;
            panel.Append(actTitleText);

            var closeButton = new UIText("X", 1.0f);
            closeButton.Top.Set(8f, 0f);
            closeButton.Left.Set(-18f, 1f);
            closeButton.TextColor = new Color(235, 100, 90);
            closeButton.OnMouseOver += (_, _) => closeButton.TextColor = Color.White;
            closeButton.OnMouseOut += (_, _) => closeButton.TextColor = new Color(235, 100, 90);
            closeButton.OnLeftClick += (_, _) => {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<Systems.AtlasUISystem>().AtlasMapInterface.SetState(null);
            };
            panel.Append(closeButton);

            // Row 2 (Y = 42): Dedicated Navigation & Progress Row
            progressSubtitleText = new UIText("Unlocked: Act 1, Zone 1", 0.82f);
            progressSubtitleText.Top.Set(42f, 0f);
            progressSubtitleText.HAlign = 0.5f;
            progressSubtitleText.TextColor = new Color(185, 205, 235);
            panel.Append(progressSubtitleText);

            prevButton = new UIText("< Previous Act", 0.90f);
            prevButton.Top.Set(42f, 0f);
            prevButton.Left.Set(10f, 0f);
            prevButton.OnMouseOver += (_, _) => prevButton.TextColor = Color.Gold;
            prevButton.OnMouseOut += (_, _) => prevButton.TextColor = Color.White;
            prevButton.OnLeftClick += (_, _) => {
                if (CurrentActTab > 1) {
                    CurrentActTab--;
                    BuildActNodes();
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            };

            nextButton = new UIText("Next Act >", 0.90f);
            nextButton.Top.Set(42f, 0f);
            nextButton.Left.Set(-96f, 1f);
            nextButton.OnMouseOver += (_, _) => nextButton.TextColor = Color.Gold;
            nextButton.OnMouseOut += (_, _) => nextButton.TextColor = Color.White;
            nextButton.OnLeftClick += (_, _) => {
                var prog = Main.LocalPlayer.GetModPlayer<AtlasProgressionPlayer>();
                int maxTab = IsEndgameUnlocked(prog) ? EndgameTab : Math.Clamp(prog.HighestUnlockedAct, 1, 8);
                if (CurrentActTab < maxTab) {
                    CurrentActTab++;
                    BuildActNodes();
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            };

            // Row 3 (Y = 76..270): Node / Activity Card Canvas
            lineCanvas = new MapLineCanvas();
            lineCanvas.Width.Set(0f, 1f);
            lineCanvas.Height.Set(194f, 0f);
            lineCanvas.Top.Set(76f, 0f);
            panel.Append(lineCanvas);

            // Row 4 (Y = 290): Destination Tooltip Footer
            descriptionText = new UIText("Select a destination on the sacred web...", 0.88f);
            descriptionText.Top.Set(290f, 0f);
            descriptionText.HAlign = 0.5f;
            descriptionText.TextColor = Color.LightGray;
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

            panel.BackgroundColor = actCompleted ? new Color(30, 25, 15, 245) : new Color(15, 20, 35, 245);
            panel.BorderColor = actCompleted ? new Color(255, 180, 50, 255) : new Color(100, 140, 200, 255);
            actTitleText.TextColor = actCompleted ? new Color(255, 215, 0) : Color.White;
            actTitleText.SetText($"Act {activeTab}: {actName}");
            progressSubtitleText.SetText($"Campaign Progress: Act {prog.HighestUnlockedAct}, Zone {prog.HighestUnlockedZone}");
            descriptionText.SetText("Select a destination on the sacred web...");

            if (activeTab > 1) {
                prevButton.SetText("< Previous Act");
                panel.Append(prevButton);
            }
            if (activeTab < 8 && actCompleted) {
                nextButton.SetText("Next Act >");
                nextButton.Left.Set(-96f, 1f);
                panel.Append(nextButton);
            } else if (activeTab == 8 && endgameUnlocked) {
                nextButton.SetText("Endgame >");
                nextButton.Left.Set(-98f, 1f);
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

            panel.BackgroundColor = new Color(24, 16, 28, 248);
            panel.BorderColor = new Color(235, 175, 65, 255);

            actTitleText.TextColor = new Color(255, 210, 95);
            actTitleText.SetText("Endgame Atlas: Eternal Realms");

            string rushStatus = prog.WarGolemSurvived ? "Unlocked" : "Sealed";
            progressSubtitleText.SetText($"Colosseum: Rank {prog.ColosseumCurrentRank} (P{prog.ColosseumPrestigeTier})  |  Temple: Layer {prog.TempleHighestLayer}  |  Rush: {rushStatus}");
            descriptionText.SetText(defaultFooter);

            prevButton.SetText("< Act 8");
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
                accentColor: new Color(110, 210, 255),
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
                accentColor: new Color(255, 195, 75),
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
                accentColor: new Color(255, 105, 85),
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