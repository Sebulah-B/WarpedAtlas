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
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Systems.Loot;

namespace WarpedAtlas.Content.Actors.UI
{
    public class CompanionGearUIState : UIState
    {
        private UIPanel _mainPanel;
        private UIText _headerText;
        private UIText _archetypeText;
        private UIText _roleSummaryText;
        private UIText _primaryStatsText;
        private UIText _secondaryStatsText;
        private UIPanel _summonButton;
        private UIText _summonButtonText;

        private readonly UIPanel[] _tabPanels = new UIPanel[4];
        private readonly UIText[] _tabTexts = new UIText[4];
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
            _mainPanel = new UIPanel();
            _mainPanel.SetPadding(14f);
            _mainPanel.HAlign = 0.5f;
            _mainPanel.VAlign = 0.45f;
            _mainPanel.Width.Set(420f, 0f);
            _mainPanel.Height.Set(328f, 0f);
            _mainPanel.BackgroundColor = new Color(22, 20, 28, 242);
            _mainPanel.BorderColor = new Color(212, 168, 68);
            _mainPanel.OnLeftMouseDown += StartDrag;
            _mainPanel.OnLeftMouseUp += StopDrag;
            Append(_mainPanel);

            // Row 1 (Y = 0..26): Title & Close Button
            _headerText = new UIText("Companion Roster & Gear", 1.0f);
            _headerText.Left.Set(2f, 0f);
            _headerText.Top.Set(2f, 0f);
            _headerText.TextColor = new Color(255, 215, 110);
            _mainPanel.Append(_headerText);

            var closeBtn = new UIText("X", 1.0f);
            closeBtn.Left.Set(-16f, 1f);
            closeBtn.Top.Set(2f, 0f);
            closeBtn.TextColor = new Color(235, 100, 90);
            closeBtn.OnLeftClick += (_, _) =>
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<CompanionGearUISystem>().CloseUI();
            };
            _mainPanel.Append(closeBtn);

            // Row 2 (Y = 32..62): 4 Companion Roster Tabs
            float tabWidth = 92f;
            float tabGap = 8f;
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                string compId = PrefabRegistry.PresetCompanionIds[i];

                var tab = new UIPanel();
                tab.SetPadding(4f);
                tab.Left.Set(i * (tabWidth + tabGap), 0f);
                tab.Top.Set(32f, 0f);
                tab.Width.Set(tabWidth, 0f);
                tab.Height.Set(30f, 0f);
                tab.OnLeftClick += (_, _) =>
                {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    SelectCompanion(compId);
                };

                var tabText = new UIText(ShortTabNames[index], 0.82f);
                tabText.HAlign = 0.5f;
                tabText.VAlign = 0.5f;
                tab.Append(tabText);

                _tabPanels[i] = tab;
                _tabTexts[i] = tabText;
                _mainPanel.Append(tab);
            }

            // Row 3 (Y = 72..94): Companion Name & Class
            _archetypeText = new UIText("", 0.9f);
            _archetypeText.Left.Set(2f, 0f);
            _archetypeText.Top.Set(72f, 0f);
            _archetypeText.TextColor = new Color(235, 235, 242);
            _mainPanel.Append(_archetypeText);

            // Row 4 (Y = 102..166): Centered 5-Slot Gear Bar (Head, Chest, Legs, Relic, Weapon)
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

            // Row 5 (Y = 176..196): Class Role & Signature Abilities
            _roleSummaryText = new UIText("", 0.82f);
            _roleSummaryText.HAlign = 0.5f;
            _roleSummaryText.Top.Set(176f, 0f);
            _roleSummaryText.TextColor = new Color(210, 195, 160);
            _mainPanel.Append(_roleSummaryText);

            // Row 6 (Y = 202..244): Two-Line Stat Summary
            _primaryStatsText = new UIText("", 0.85f);
            _primaryStatsText.HAlign = 0.5f;
            _primaryStatsText.Top.Set(202f, 0f);
            _primaryStatsText.TextColor = new Color(190, 215, 255);
            _mainPanel.Append(_primaryStatsText);

            _secondaryStatsText = new UIText("", 0.85f);
            _secondaryStatsText.HAlign = 0.5f;
            _secondaryStatsText.Top.Set(224f, 0f);
            _secondaryStatsText.TextColor = new Color(190, 215, 255);
            _mainPanel.Append(_secondaryStatsText);

            // Row 7 (Y = 258..296): Summon / Dismiss Button
            _summonButton = new UIPanel();
            _summonButton.SetPadding(6f);
            _summonButton.Left.Set(0f, 0f);
            _summonButton.Top.Set(258f, 0f);
            _summonButton.Width.Set(0f, 1f);
            _summonButton.Height.Set(38f, 0f);
            _summonButton.OnLeftClick += OnSummonButtonClicked;

            _summonButtonText = new UIText("Summon Companion", 0.92f);
            _summonButtonText.HAlign = 0.5f;
            _summonButtonText.VAlign = 0.5f;
            _summonButton.Append(_summonButtonText);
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

                _tabPanels[i].BackgroundColor = isSelected
                    ? new Color(58, 48, 28, 245)
                    : new Color(28, 26, 36, 220);
                _tabPanels[i].BorderColor = isSummoned
                    ? new Color(110, 235, 135)
                    : (isSelected ? new Color(235, 185, 70) : new Color(80, 75, 95));
                _tabTexts[i].TextColor = isSelected ? new Color(255, 225, 130) : Color.LightGray;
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
                if (compPlayer.RecoveryTicksRemaining > 0)
                {
                    int secs = (int)Math.Ceiling(compPlayer.RecoveryTicksRemaining / 60.0);
                    _summonButtonText.SetText($"Recovering ({secs}s) - Click to Dismiss");
                    _summonButton.BackgroundColor = new Color(75, 50, 28, 235);
                    _summonButton.BorderColor = new Color(235, 155, 70);
                }
                else
                {
                    _summonButtonText.SetText("Active Companion (Click to Dismiss)");
                    _summonButton.BackgroundColor = new Color(34, 68, 44, 235);
                    _summonButton.BorderColor = new Color(110, 235, 135);
                }
            }
            else
            {
                _summonButtonText.SetText($"Summon {ShortTabNames[tabIndex]}");
                _summonButton.BackgroundColor = new Color(56, 46, 26, 235);
                _summonButton.BorderColor = new Color(212, 168, 68);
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
                    new Color(180, 175, 160),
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