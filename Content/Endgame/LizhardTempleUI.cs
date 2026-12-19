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
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.UI;

namespace WarpedAtlas.Content.Endgame
{
    public class TemplePyramidCanvas : UIElement
    {
        public readonly UITempleRoomButton[,] Buttons = new UITempleRoomButton[TempleLayerGraph.Floors, TempleLayerGraph.Cols];
        public TempleLayerGraph GraphRef;

        private static void DrawUILine(SpriteBatch sb, Vector2 start, Vector2 end, Color color, float thickness)
        {
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length < 1f) return;
            float rotation = (float)Math.Atan2(delta.Y, delta.X);
            sb.Draw(
                TextureAssets.MagicPixel.Value,
                start,
                new Rectangle(0, 0, 1, 1),
                color,
                rotation,
                new Vector2(0f, 0.5f),
                new Vector2(length, thickness),
                SpriteEffects.None,
                0f
            );
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (GraphRef == null)
                return;

            for (int f = 0; f < TempleLayerGraph.Floors; f++)
            {
                for (int c = 0; c < TempleLayerGraph.Cols; c++)
                {
                    TempleRoomNode node = GraphRef.Grid[f, c];
                    UITempleRoomButton fromBtn = Buttons[f, c];
                    if (node == null || fromBtn == null) continue;

                    Vector2 start = fromBtn.GetDimensions().Center();
                    foreach (Point targetCoord in node.NextLinks)
                    {
                        if (targetCoord.Y < 0 || targetCoord.Y >= TempleLayerGraph.Floors ||
                            targetCoord.X < 0 || targetCoord.X >= TempleLayerGraph.Cols)
                            continue;

                        UITempleRoomButton toBtn = Buttons[targetCoord.Y, targetCoord.X];
                        if (toBtn == null) continue;

                        Vector2 end = toBtn.GetDimensions().Center();
                        bool lit = node.State == TempleNodeState.Cleared;
                        Color lineColor = lit ? new Color(255, 200, 75, 235) : new Color(95, 78, 55, 130);
                        DrawUILine(spriteBatch, start, end, lineColor, lit ? 3.5f : 2.0f);
                    }
                }
            }
        }
    }

    public class UITempleRoomButton : UIPanel
    {
        private readonly TempleRoomNode _node;
        private readonly UIText _hoverFooter;
        private readonly string _defaultFooter;
        private readonly UIImage _icon;

        public UITempleRoomButton(TempleRoomNode node, UIText hoverFooter, string defaultFooter)
        {
            _node = node;
            _hoverFooter = hoverFooter;
            _defaultFooter = defaultFooter;

            SetPadding(4f);
            Width.Set(46f, 0f);
            Height.Set(40f, 0f);

            int iconItemId = GetIconForArchetype(node.Archetype);
            Main.instance.LoadItem(iconItemId);

            _icon = new UIImage(TextureAssets.Item[iconItemId])
            {
                HAlign = 0.5f,
                VAlign = 0.5f,
                ImageScale = 0.82f,
                IgnoresMouseInteraction = true
            };
            Append(_icon);

            OnLeftClick += (_, _) => OnNodeClicked();
        }

        private void OnNodeClicked()
        {
            if (_node.State == TempleNodeState.Locked)
            {
                SoundEngine.PlaySound(SoundID.MenuTick);
                Main.NewText("This chamber is sealed. Clear a connected room below to unlock this fork.", 255, 120, 95);
                return;
            }

            SoundEngine.PlaySound(SoundID.Chat);
            ModContent.GetInstance<TempleUISystem>().CloseUI();
            TempleDirectorSystem.EnterTempleRoom(_node);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            bool isDeity = _node.Archetype == TempleRoomArchetype.DeitySanctum;
            bool isMiniBoss = _node.Archetype == TempleRoomArchetype.MiniBossSanctum;

            if (_node.State == TempleNodeState.Cleared)
            {
                BackgroundColor = new Color(36, 56, 32, 235);
                BorderColor = isDeity ? Color.Gold : new Color(110, 230, 125);
                _icon.Color = Color.White * 0.85f;
            }
            else if (_node.State == TempleNodeState.Available)
            {
                BackgroundColor = isDeity ? new Color(85, 38, 22, 245) : (isMiniBoss ? new Color(75, 48, 20, 242) : new Color(46, 38, 22, 240));
                BorderColor = IsMouseHovering ? Color.White : (isDeity ? new Color(255, 95, 65) : new Color(255, 205, 75));
                _icon.Color = Color.White;
            }
            else
            {
                BackgroundColor = new Color(22, 18, 16, 225);
                BorderColor = isDeity ? new Color(145, 75, 45) : new Color(68, 56, 44);
                _icon.Color = Color.Gray * 0.45f;
            }
        }

        public override void MouseOver(UIMouseEvent evt)
        {
            base.MouseOver(evt);
            SoundEngine.PlaySound(SoundID.MenuTick);

            string status = _node.State switch
            {
                TempleNodeState.Cleared => "[Cleared — Click to Replay]",
                TempleNodeState.Available => "[Accessible — Click to Enter]",
                _ => "[Locked]"
            };
            _hoverFooter.SetText($"Floor {_node.Floor + 1}: {_node.RoomTitle} {status}");
        }

        public override void MouseOut(UIMouseEvent evt)
        {
            base.MouseOut(evt);
            _hoverFooter.SetText(_defaultFooter);
        }

        private static int GetIconForArchetype(TempleRoomArchetype arch)
        {
            return arch switch
            {
                TempleRoomArchetype.ExteriorGate => ItemID.LihzahrdBrick,
                TempleRoomArchetype.CombatChamber => ItemID.JungleSpores,
                TempleRoomArchetype.FloodedAqueduct => ItemID.WaterBucket,
                TempleRoomArchetype.TrapVault => ItemID.Picksaw,
                TempleRoomArchetype.ExileAmbush => ItemID.Skull,
                TempleRoomArchetype.RelicShrine => ItemID.GoldCrown,
                TempleRoomArchetype.MiniBossSanctum => ItemID.EyeoftheGolem,
                TempleRoomArchetype.DeitySanctum => ItemID.SunStone,
                _ => ItemID.LihzahrdPowerCell
            };
        }
    }

    public class TempleMapUIState : UIState
    {
        private UIPanel _panel;
        private UIText _headerText;
        private UIText _subtitleText;
        private UIText _footerText;
        private TemplePyramidCanvas _pyramidCanvas;

        private UIPanel _tokenTray;
        private UIText _tokenHeaderText;
        private readonly UIPanel[] _tokenButtons = new UIPanel[6];
        private readonly UIText[] _tokenLabels = new UIText[6];
        private UIPanel _forgeLayerBtn;
        private UIText _forgeLayerText;

        private const string DefaultFooter = "Climb from the exterior gates (Floor 1) up to Tonatiuh's Sanctum (Floor 5 Center)...";

        public override void OnInitialize()
        {
            _panel = new UIPanel();
            _panel.SetPadding(14f);
            _panel.Width.Set(680f, 0f);
            _panel.Height.Set(520f, 0f);
            _panel.HAlign = 0.5f;
            _panel.VAlign = 0.48f;
            _panel.BackgroundColor = new Color(26, 20, 14, 248);
            _panel.BorderColor = new Color(225, 170, 65);
            Append(_panel);

            // Row 1: Header & Close Button
            _headerText = new UIText("Infinite Lihzahrd Temple", 1.12f) { HAlign = 0.5f };
            _headerText.Top.Set(2f, 0f);
            _headerText.TextColor = new Color(255, 210, 90);
            _panel.Append(_headerText);

            var closeBtn = new UIText("X", 1.0f);
            closeBtn.Left.Set(-16f, 1f);
            closeBtn.Top.Set(2f, 0f);
            closeBtn.TextColor = new Color(235, 100, 90);
            closeBtn.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<TempleUISystem>().CloseUI();
            };
            _panel.Append(closeBtn);

            // Row 2: Layer & Scaling Subtitle
            _subtitleText = new UIText("", 0.80f) { HAlign = 0.5f };
            _subtitleText.Top.Set(30f, 0f);
            _subtitleText.TextColor = new Color(210, 205, 180);
            _panel.Append(_subtitleText);

            // Row 3: 5x6 Stepped Pyramid Graph Canvas (Y = 54..312)
            _pyramidCanvas = new TemplePyramidCanvas();
            _pyramidCanvas.Left.Set(0f, 0f);
            _pyramidCanvas.Top.Set(54f, 0f);
            _pyramidCanvas.Width.Set(0f, 1f);
            _pyramidCanvas.Height.Set(258f, 0f);
            _panel.Append(_pyramidCanvas);

            // Row 4: Hover Tooltip Footer (Y = 316)
            _footerText = new UIText(DefaultFooter, 0.80f) { HAlign = 0.5f };
            _footerText.Top.Set(316f, 0f);
            _footerText.TextColor = Color.LightGray;
            _panel.Append(_footerText);

            // Row 5: Temple Token Architect Tray (Y = 342..488)
            _tokenTray = new UIPanel();
            _tokenTray.SetPadding(10f);
            _tokenTray.Left.Set(0f, 0f);
            _tokenTray.Top.Set(342f, 0f);
            _tokenTray.Width.Set(0f, 1f);
            _tokenTray.Height.Set(146f, 0f);
            _tokenTray.BackgroundColor = new Color(18, 14, 12, 238);
            _tokenTray.BorderColor = new Color(135, 98, 48);
            _panel.Append(_tokenTray);

            _tokenHeaderText = new UIText("Temple Architect Tray", 0.80f) { HAlign = 0.5f };
            _tokenHeaderText.Top.Set(0f, 0f);
            _tokenHeaderText.TextColor = new Color(255, 215, 110);
            _tokenTray.Append(_tokenHeaderText);

            float btnW = 98f;
            float btnGap = 8f;
            float rowStartX = 2f;
            for (int i = 0; i < 6; i++)
            {
                TempleTokenType tokenType = (TempleTokenType)i;
                TempleTokenMetadata meta = TempleTokenMetadata.Get(tokenType);

                var btn = new UIPanel();
                btn.SetPadding(4f);
                btn.Left.Set(rowStartX + i * (btnW + btnGap), 0f);
                btn.Top.Set(26f, 0f);
                btn.Width.Set(btnW, 0f);
                btn.Height.Set(48f, 0f);
                btn.OnMouseOver += (_, _) => _footerText.SetText($"{meta.Name}: {meta.Description}");
                btn.OnMouseOut += (_, _) => _footerText.SetText(DefaultFooter);
                btn.OnLeftClick += (_, _) => ToggleTokenSlot(tokenType);

                var lbl = new UIText(meta.ShortTag, 0.72f) { HAlign = 0.5f, VAlign = 0.5f };
                btn.Append(lbl);

                _tokenButtons[i] = btn;
                _tokenLabels[i] = lbl;
                _tokenTray.Append(btn);
            }

            _forgeLayerBtn = new UIPanel();
            _forgeLayerBtn.SetPadding(4f);
            _forgeLayerBtn.Left.Set(0f, 0f);
            _forgeLayerBtn.Top.Set(84f, 0f);
            _forgeLayerBtn.Width.Set(0f, 1f);
            _forgeLayerBtn.Height.Set(36f, 0f);
            _forgeLayerBtn.OnLeftClick += (_, _) => OnForgeNextLayerClicked();

            _forgeLayerText = new UIText("Forge Next Temple Layer", 0.78f) { HAlign = 0.5f, VAlign = 0.5f };
            _forgeLayerBtn.Append(_forgeLayerText);
            _tokenTray.Append(_forgeLayerBtn);
        }

        public void RebuildPyramid()
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            TempleLayerGraph graph = TempleDirectorSystem.EnsureLayerForPlayer(player);
            _pyramidCanvas.RemoveAllChildren();
            _pyramidCanvas.GraphRef = graph;

            float canvasInnerW = 680f - 28f; // 652px

            for (int f = 0; f < TempleLayerGraph.Floors; f++)
            {
                // Draw Floor 1 (f=0) at bottom, Floor 5 (f=4) at top, stepping inward like a pyramid
                int displayRowFromTop = (TempleLayerGraph.Floors - 1) - f;
                float y = 6f + displayRowFromTop * 50f;
                float leftGutter = 32f;
                float rowInset = leftGutter + f * 24f;
                float usableW = canvasInnerW - rowInset - (10f + f * 24f) - 46f;

                var floorTag = new UIText($"F{f + 1}", 0.72f)
                {
                    TextColor = new Color(185, 160, 115)
                };
                floorTag.Left.Set(4f, 0f);
                floorTag.Top.Set(y + 12f, 0f);
                _pyramidCanvas.Append(floorTag);

                for (int c = 0; c < TempleLayerGraph.Cols; c++)
                {
                    float x = rowInset + (usableW * c / (TempleLayerGraph.Cols - 1));
                    var btn = new UITempleRoomButton(graph.Grid[f, c], _footerText, DefaultFooter);
                    btn.Left.Set(x, 0f);
                    btn.Top.Set(y, 0f);
                    _pyramidCanvas.Buttons[f, c] = btn;
                    _pyramidCanvas.Append(btn);
                }
            }
        }

        private void ToggleTokenSlot(TempleTokenType type)
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            var tPlayer = player.GetModPlayer<TempleProgressPlayer>();

            if (!prog.TempleStoryCleared)
            {
                SoundEngine.PlaySound(SoundID.MenuTick);
                Main.NewText("Defeat Tonatiuh on Floor 5 of the Story Temple to unlock Infinite Token Crafting.", 255, 180, 90);
                return;
            }

            if (tPlayer.SlottedTokens.Contains(type))
            {
                tPlayer.SlottedTokens.Remove(type);
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
            else
            {
                if (tPlayer.TokenCounts[(int)type] <= 0)
                {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    Main.NewText($"You have no {TempleTokenMetadata.Get(type).Name} remaining. Clear Mini-Bosses & Vaults to earn more.", 255, 120, 100);
                    return;
                }
                if (tPlayer.SlottedTokens.Count >= tPlayer.MaxTokenSlots)
                {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    Main.NewText($"All {tPlayer.MaxTokenSlots} Temple Token slots are full. Click a slotted token to unequip it.", 255, 185, 90);
                    return;
                }

                tPlayer.SlottedTokens.Add(type);
                SoundEngine.PlaySound(SoundID.Grab);
            }
        }

        private void OnForgeNextLayerClicked()
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            if (!prog.TempleStoryCleared)
            {
                SoundEngine.PlaySound(SoundID.MenuTick);
                Main.NewText("Complete Floor 5 (Tonatiuh's Sanctum) first to unlock Infinite Temple Layers!", 255, 165, 90);
                return;
            }

            TempleDirectorSystem.GenerateNextInfiniteLayer(player);
            RebuildPyramid();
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
            var tPlayer = player.GetModPlayer<TempleProgressPlayer>();
            TempleLayerGraph graph = TempleDirectorSystem.EnsureLayerForPlayer(player);

            _headerText.SetText(graph.IsStoryLayer
                ? "Lihzahrd Temple — Story Ascent (Layer 1)"
                : $"Infinite Lihzahrd Temple — Layer {graph.LayerNumber}");

            string activeTokensText = graph.ActiveTokens.Count > 0
                ? string.Join(", ", graph.ActiveTokens.ConvertAll(t => TempleTokenMetadata.Get(t).ShortTag))
                : "None";

            _subtitleText.SetText($"Tier {graph.EffectiveTier}  |  Keystones: {prog.TempleSanctumKeystones}  |  Active Layer Mods: {activeTokensText}");

            if (!prog.TempleStoryCleared)
            {
                _tokenHeaderText.SetText("Temple Architect Tray (Locked — Vanquish Tonatiuh on Floor 5 to Unlock)");
            }
            else
            {
                _tokenHeaderText.SetText($"Temple Architect Tray — Slotted: {tPlayer.SlottedTokens.Count} / {tPlayer.MaxTokenSlots} (Click Tokens to Slot)");
            }

            for (int i = 0; i < 6; i++)
            {
                TempleTokenType type = (TempleTokenType)i;
                TempleTokenMetadata meta = TempleTokenMetadata.Get(type);
                int count = tPlayer.TokenCounts[i];
                bool slotted = tPlayer.SlottedTokens.Contains(type);

                _tokenLabels[i].SetText($"{meta.ShortTag} ({count})");
                _tokenLabels[i].TextColor = slotted ? Color.White : (count > 0 ? meta.Accent : Color.Gray);

                _tokenButtons[i].BackgroundColor = slotted
                    ? new Color(68, 52, 24, 245)
                    : (count > 0 ? new Color(32, 26, 22, 230) : new Color(20, 18, 18, 200));
                _tokenButtons[i].BorderColor = slotted ? Color.Gold : (count > 0 ? meta.Accent * 0.75f : new Color(65, 58, 52));
            }

            bool canForge = prog.TempleStoryCleared;
            _forgeLayerText.SetText(canForge
                ? $"FORGE LAYER {Math.Max(2, prog.TempleHighestLayer)} ({tPlayer.SlottedTokens.Count} SLOTTED TOKENS)"
                : "DEFEAT FLOOR 5 SOLAR DEITY TO UNLOCK INFINITE LAYERS");
            _forgeLayerBtn.BackgroundColor = canForge ? new Color(40, 72, 42, 240) : new Color(30, 26, 24, 210);
            _forgeLayerBtn.BorderColor = canForge ? new Color(115, 235, 135) : new Color(90, 78, 62);
            _forgeLayerText.TextColor = canForge ? Color.White : Color.Gray;
        }
    }

    public class TempleUISystem : ModSystem
    {
        private UserInterface _interface;
        private TempleMapUIState _state;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _interface = new UserInterface();
                _state = new TempleMapUIState();
                _state.Activate();
                AtlasMapUI.OnOpenTempleUI = OpenUI;
            }
        }

        public override void Unload()
        {
            AtlasMapUI.OnOpenTempleUI = null;
        }

        public void OpenUI()
        {
            if (_interface == null) return;
            _state.RebuildPyramid();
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
                    "WarpedAtlas: Lihzahrd Temple Map UI",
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

    public class TempleCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "temple";
        public override string Usage => "/temple [tokens|deity]";
        public override string Description => "Opens the Infinite Lihzahrd Temple pyramid UI, grants test tokens, or jumps to Floor 5 Deity.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0)
            {
                ModContent.GetInstance<TempleUISystem>().ToggleUI();
                return;
            }

            if (args[0].Equals("tokens", StringComparison.OrdinalIgnoreCase))
            {
                var prog = caller.Player.GetModPlayer<AtlasProgressionPlayer>();
                var tPlayer = caller.Player.GetModPlayer<TempleProgressPlayer>();
                prog.TempleStoryCleared = true;
                for (int i = 0; i < 6; i++) tPlayer.GrantToken((TempleTokenType)i, 3);
                caller.Reply("Unlocked Infinite Temple Token Crafting and granted 3 of every Temple Token.", Color.Gold);
                return;
            }

            if (args[0].Equals("deity", StringComparison.OrdinalIgnoreCase))
            {
                TempleLayerGraph graph = TempleDirectorSystem.EnsureLayerForPlayer(caller.Player);
                TempleRoomNode deityNode = graph.Grid[TempleLayerGraph.Floors - 1, TempleLayerGraph.DeityCol];
                deityNode.State = TempleNodeState.Available;
                caller.Reply("Entering Floor 5: Heart of the Sun (Tonatiuh's Sanctum)...", Color.Gold);
                TempleDirectorSystem.EnterTempleRoom(deityNode);
            }
        }
    }
}