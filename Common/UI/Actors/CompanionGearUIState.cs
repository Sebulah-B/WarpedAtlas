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
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Common.UI.Theme;
using WarpedAtlas.Common.Loot;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.UI.Actors
{
    public class CompanionGearUIState : UIState
    {
        private MesoPanel _mainPanel;
        private UIText _headerText;
        private UIText _archetypeText;
        private UIText _roleSummaryText;
        private UIText _primaryStatsText;
        private UIText _secondaryStatsText;
        private MesoButton _summonButton;

        private readonly MesoButton[] _tabButtons = new MesoButton[4];
        private readonly CompanionEquipSlot[] _equipSlots = new CompanionEquipSlot[AtlasActorPrefab.TotalGearSlots];

        private string _selectedCompanionId = PrefabRegistry.PresetCompanionIds[0];
        private Player _statDummy;
        private int _openGraceTicks;

        private bool _dragging;
        private Vector2 _dragOffset;

        private static readonly string[] ShortTabNames = { "Itzcoatl", "Citlali", "Tezcacoatl", "Xochipilli" };
        private static readonly string[] SlotLabels = { "Head", "Chest", "Legs", "Relic", "Weapon" };

        public override void OnInitialize()
        {
            _mainPanel = new MesoPanel();
            _mainPanel.SetPadding(14f);
            _mainPanel.HAlign = 0.5f;
            _mainPanel.VAlign = 0.45f;
            _mainPanel.Width.Set(420f, 0f);
            _mainPanel.Height.Set(328f, 0f);
            _mainPanel.OnLeftMouseDown += StartDrag;
            _mainPanel.OnLeftMouseUp += StopDrag;
            Append(_mainPanel);

            // Row 1: Title & Close Button
            _headerText = new UIText("Companion Roster & Gear", 1.0f);
            _headerText.Left.Set(2f, 0f);
            _headerText.Top.Set(2f, 0f);
            _headerText.TextColor = AtlasUITheme.TextGold;
            _mainPanel.Append(_headerText);

            var closeBtn = new MesoButton("X") { TextScale = 0.80f };
            closeBtn.Width.Set(24f, 0f);
            closeBtn.Height.Set(24f, 0f);
            closeBtn.Left.Set(-24f, 1f);
            closeBtn.Top.Set(0f, 0f);
            closeBtn.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<CompanionGearUISystem>().CloseUI();
            };
            _mainPanel.Append(closeBtn);

            // Row 2: 4 Companion Roster Tabs
            float tabWidth = 92f;
            float tabGap = 8f;
            for (int i = 0; i < 4; i++)
            {
                string compId = PrefabRegistry.PresetCompanionIds[i];
                var tab = new MesoButton(ShortTabNames[i]) { TextScale = 0.78f };
                tab.Left.Set(i * (tabWidth + tabGap), 0f);
                tab.Top.Set(32f, 0f);
                tab.Width.Set(tabWidth, 0f);
                tab.Height.Set(30f, 0f);
                tab.OnLeftClick += (_, _) => SelectCompanion(compId);

                _tabButtons[i] = tab;
                _mainPanel.Append(tab);
            }

            // Row 3: Companion Name & Class
            _archetypeText = new UIText("", 0.9f);
            _archetypeText.Left.Set(2f, 0f);
            _archetypeText.Top.Set(72f, 0f);
            _archetypeText.TextColor = AtlasUITheme.TextPrimary;
            _mainPanel.Append(_archetypeText);

            // Row 4: Centered 5-Slot Gear Bar
            float slotSize = 46f;
            float slotGap = 24f;
            float totalRowWidth = (slotSize * 5f) + (slotGap * 4f);
            float innerWidth = 420f - 28f;
            float startX = (innerWidth - totalRowWidth) * 0.5f;

            for (int i = 0; i < AtlasActorPrefab.TotalGearSlots; i++)
            {
                var slot = new CompanionEquipSlot(this, i, SlotLabels[i]);
                slot.Left.Set(startX + i * (slotSize + slotGap), 0f);
                slot.Top.Set(102f, 0f);
                _equipSlots[i] = slot;
                _mainPanel.Append(slot);
            }

            // Row 5: Role & Signature Abilities
            _roleSummaryText = new UIText("", 0.82f);
            _roleSummaryText.HAlign = 0.5f;
            _roleSummaryText.Top.Set(176f, 0f);
            _roleSummaryText.TextColor = AtlasUITheme.TextGold;
            _mainPanel.Append(_roleSummaryText);

            // Row 6: Two-Line Stat Summary
            _primaryStatsText = new UIText("", 0.85f);
            _primaryStatsText.HAlign = 0.5f;
            _primaryStatsText.Top.Set(202f, 0f);
            _primaryStatsText.TextColor = AtlasUITheme.TextPrimary;
            _mainPanel.Append(_primaryStatsText);

            _secondaryStatsText = new UIText("", 0.85f);
            _secondaryStatsText.HAlign = 0.5f;
            _secondaryStatsText.Top.Set(224f, 0f);
            _secondaryStatsText.TextColor = AtlasUITheme.TextMuted;
            _mainPanel.Append(_secondaryStatsText);

            // Row 7: Summon / Dismiss Button
            _summonButton = new MesoButton("Summon Companion") { TextScale = 0.88f };
            _summonButton.Left.Set(0f, 0f);
            _summonButton.Top.Set(258f, 0f);
            _summonButton.Width.Set(0f, 1f);
            _summonButton.Height.Set(38f, 0f);
            _summonButton.OnLeftClick += OnSummonButtonClicked;
            _mainPanel.Append(_summonButton);
        }

        public void OnOpened()
        {
            _openGraceTicks = 10;
            _dragging = false;
        }

        private void StartDrag(UIMouseEvent evt, UIElement listeningElement)
        {
            if (evt.MousePosition.Y <= _mainPanel.GetDimensions().Y + 32f)
            {
                _dragging = true;
                _dragOffset = new Vector2(evt.MousePosition.X - _mainPanel.GetDimensions().X, evt.MousePosition.Y - _mainPanel.GetDimensions().Y);
            }
        }

        private void StopDrag(UIMouseEvent evt, UIElement listeningElement)
        {
            _dragging = false;
        }

        public void SelectCompanion(string prefabId)
        {
            if (!string.IsNullOrEmpty(prefabId) && PrefabRegistry.Prefabs.ContainsKey(prefabId))
            {
                _selectedCompanionId = prefabId;
            }
        }

        public string SelectedCompanionId => _selectedCompanionId;

        public Item[] GetSelectedGearSlots()
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return AtlasActorPrefab.CreateEmptyGearArray();

            return player.GetModPlayer<AtlasCompanionPlayer>().GetGearForCompanion(_selectedCompanionId);
        }

        private void OnSummonButtonClicked(UIMouseEvent evt, UIElement listeningElement)
        {
            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            var compPlayer = player.GetModPlayer<AtlasCompanionPlayer>();
            if (compPlayer.ActiveCompanionId == _selectedCompanionId)
            {
                compPlayer.DismissCompanion();
                SoundEngine.PlaySound(SoundID.MenuClose);
            }
            else
            {
                compPlayer.SummonCompanion(_selectedCompanionId);
                SoundEngine.PlaySound(SoundID.Item44);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            if (_openGraceTicks > 0)
            {
                _openGraceTicks--;
            }
            else if (!Main.playerInventory)
            {
                ModContent.GetInstance<CompanionGearUISystem>().CloseUI();
                return;
            }

            if (_dragging)
            {
                _mainPanel.HAlign = 0f;
                _mainPanel.VAlign = 0f;
                _mainPanel.Left.Set(MathHelper.Clamp(Main.mouseX - _dragOffset.X, 10f, Main.screenWidth - _mainPanel.Width.Pixels - 10f), 0f);
                _mainPanel.Top.Set(MathHelper.Clamp(Main.mouseY - _dragOffset.Y, 10f, Main.screenHeight - _mainPanel.Height.Pixels - 10f), 0f);
                _mainPanel.Recalculate();
            }

            if (_mainPanel.ContainsPoint(Main.MouseScreen))
            {
                player.mouseInterface = true;
            }

            var compPlayer = player.GetModPlayer<AtlasCompanionPlayer>();
            AtlasActorPrefab prefab = PrefabRegistry.Get(_selectedCompanionId);
            if (prefab == null)
                return;

            for (int i = 0; i < 4; i++)
            {
                string tabId = PrefabRegistry.PresetCompanionIds[i];
                bool isSelected = tabId == _selectedCompanionId;
                bool isSummoned = tabId == compPlayer.ActiveCompanionId;

                _tabButtons[i].IsActive = isSelected || isSummoned;
                _tabButtons[i].Label = isSummoned ? $"* {ShortTabNames[i]}" : ShortTabNames[i];
            }

            Item[] slots = compPlayer.GetGearForCompanion(_selectedCompanionId);
            _statDummy ??= new Player();
            ActorComputedStats computed = AtlasActorNPC.EvaluateGearStats(prefab, slots, _statDummy);

            _archetypeText.SetText($"{prefab.DisplayName}  [{prefab.Archetype}]");
            _roleSummaryText.SetText(GetArchetypeSummary(prefab.Archetype));
            _primaryStatsText.SetText($"Life: {computed.MaxLife}   |   Defense: {computed.Defense}   |   Power: {computed.Damage}");
            _secondaryStatsText.SetText($"Crit: {computed.CritChance}%   |   Atk Spd: {(int)Math.Round(computed.AttackSpeedMultiplier * 100f)}%   |   Move Spd: {(int)Math.Round(computed.MoveSpeedMultiplier * 100f)}%");

            int tabIndex = Math.Max(0, Array.IndexOf(PrefabRegistry.PresetCompanionIds, _selectedCompanionId));
            if (compPlayer.ActiveCompanionId == _selectedCompanionId)
            {
                _summonButton.IsActive = true;
                if (compPlayer.RecoveryTicksRemaining > 0)
                {
                    int secs = (int)Math.Ceiling(compPlayer.RecoveryTicksRemaining / 60.0);
                    _summonButton.Label = $"Recovering ({secs}s) - Click to Dismiss";
                }
                else
                {
                    _summonButton.Label = "Active Companion (Click to Dismiss)";
                }
            }
            else
            {
                _summonButton.IsActive = false;
                _summonButton.Label = $"Summon {ShortTabNames[tabIndex]}";
            }
        }

        private static string GetArchetypeSummary(ClassArchetype archetype)
        {
            return archetype switch
            {
                ClassArchetype.Warrior => "Role: Frontline   |   Skills: Leap Strike, Cleave Arc",
                ClassArchetype.Ranger => "Role: Skirmisher   |   Skills: Kite Step, Arrow Spread",
                ClassArchetype.Sorcerer => "Role: Arcanist   |   Skills: Phase Blink, Bolt Volley",
                ClassArchetype.Summoner => "Role: Binder   |   Skills: Whip Lash, Spirit Bolts",
                _ => ""
            };
        }

        private class CompanionEquipSlot : UIElement
        {
            private readonly CompanionGearUIState _parent;
            private readonly int _slotIndex;
            private readonly string _label;

            public CompanionEquipSlot(CompanionGearUIState parent, int slotIndex, string label)
            {
                _parent = parent;
                _slotIndex = slotIndex;
                _label = label;
                Width.Set(46f, 0f);
                Height.Set(46f, 0f);
            }

            private bool IsItemValidForSlot(Item item)
            {
                if (item == null || item.IsAir)
                    return true;

                return _slotIndex switch
                {
                    AtlasActorPrefab.SlotHead => item.headSlot > 0,
                    AtlasActorPrefab.SlotBody => item.bodySlot > 0,
                    AtlasActorPrefab.SlotLegs => item.legSlot > 0,
                    AtlasActorPrefab.SlotAccessory => item.accessory,
                    AtlasActorPrefab.SlotWeapon => (item.damage > 0 || item.shoot > ProjectileID.None || item.buffType > 0)
                        && item.ammo == AmmoID.None
                        && !item.accessory
                        && item.pick == 0
                        && item.axe == 0
                        && item.hammer == 0,
                    _ => false
                };
            }

            public override void LeftClick(UIMouseEvent evt)
            {
                base.LeftClick(evt);

                Item[] slots = _parent.GetSelectedGearSlots();
                Item current = slots[_slotIndex] ?? new Item();
                Item cursor = Main.mouseItem;

                if (cursor.IsAir && current.IsAir)
                    return;

                if (!cursor.IsAir && !IsItemValidForSlot(cursor))
                    return;

                if (!cursor.IsAir && cursor.stack > 1)
                {
                    if (!current.IsAir)
                        return;

                    Item single = cursor.Clone();
                    single.stack = 1;
                    slots[_slotIndex] = single;
                    cursor.stack--;
                }
                else
                {
                    slots[_slotIndex] = cursor.Clone();
                    Main.mouseItem = current.Clone();
                }

                SoundEngine.PlaySound(SoundID.Grab);
                Main.LocalPlayer.GetModPlayer<AtlasCompanionPlayer>().NotifyCompanionGearChanged(_parent.SelectedCompanionId);
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                CalculatedStyle dims = GetDimensions();
                Item[] slots = _parent.GetSelectedGearSlots();
                Item item = slots[_slotIndex] ?? new Item();

                float oldScale = Main.inventoryScale;
                Main.inventoryScale = 0.85f;

                int context = _slotIndex switch
                {
                    AtlasActorPrefab.SlotHead or AtlasActorPrefab.SlotBody or AtlasActorPrefab.SlotLegs => ItemSlot.Context.EquipArmor,
                    AtlasActorPrefab.SlotAccessory => ItemSlot.Context.EquipAccessory,
                    _ => ItemSlot.Context.InventoryItem
                };

                ItemSlot.Draw(spriteBatch, ref item, context, dims.Position());
                Main.inventoryScale = oldScale;

                Vector2 labelPos = new Vector2(dims.X + dims.Width * 0.5f, dims.Y + 46f);
                Utils.DrawBorderStringFourWay(
                    spriteBatch,
                    FontAssets.MouseText.Value,
                    _label,
                    labelPos.X,
                    labelPos.Y,
                    AtlasUITheme.TextMuted,
                    Color.Black,
                    FontAssets.MouseText.Value.MeasureString(_label) * 0.5f,
                    0.68f
                );

                if (IsMouseHovering)
                {
                    Main.LocalPlayer.mouseInterface = true;
                    if (!item.IsAir)
                    {
                        Main.HoverItem = item.Clone();
                        Main.hoverItemName = item.Name;
                    }
                    else
                    {
                        Main.hoverItemName = $"Companion {_label} Slot";
                    }
                }
            }
        }
    }
}