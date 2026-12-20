using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Common.UI.Actors
{
    public class CompanionGearUISystem : ModSystem
    {
        public static ModKeybind ToggleCompanionUIKey { get; private set; }

        private UserInterface _userInterface;
        private CompanionGearUIState _uiState;
        private GameTime _lastUpdateUiGameTime;

        public bool IsOpen => _userInterface?.CurrentState != null;

        public override void Load()
        {
            ToggleCompanionUIKey = KeybindLoader.RegisterKeybind(Mod, "ToggleCompanionRoster", "K");

            if (!Main.dedServ)
            {
                _uiState = new CompanionGearUIState();
                _uiState.Activate();
                _userInterface = new UserInterface();
            }
        }

        public override void Unload()
        {
            ToggleCompanionUIKey = null;
            _userInterface = null;
            _uiState = null;
        }

        public void OpenUI(string companionPrefabId = null)
        {
            if (Main.dedServ || _userInterface == null || _uiState == null)
                return;

            if (!string.IsNullOrEmpty(companionPrefabId))
            {
                _uiState.SelectCompanion(companionPrefabId);
            }

            _uiState.OnOpened();
            Main.playerInventory = true;
            _userInterface.SetState(_uiState);
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public void CloseUI()
        {
            if (Main.dedServ || _userInterface == null)
                return;

            _userInterface.SetState(null);
        }

        public void ToggleUI()
        {
            if (IsOpen)
            {
                CloseUI();
                SoundEngine.PlaySound(SoundID.MenuClose);
            }
            else
            {
                string activeId = Main.LocalPlayer?.GetModPlayer<Players.AtlasCompanionPlayer>()?.ActiveCompanionId;
                OpenUI(activeId);
            }
        }

        public override void UpdateUI(GameTime gameTime)
        {
            _lastUpdateUiGameTime = gameTime;
            if (IsOpen)
            {
                _userInterface.Update(gameTime);
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "WarpedAtlas: Companion Gear UI",
                    delegate
                    {
                        if (_lastUpdateUiGameTime != null && IsOpen)
                        {
                            _userInterface.Draw(Main.spriteBatch, _lastUpdateUiGameTime);
                        }
                        return true;
                    },
                    InterfaceScaleType.UI
                ));
            }
        }
    }

    public class CompanionUIKeybindPlayer : ModPlayer
    {
        public override void ProcessTriggers(Terraria.GameInput.TriggersSet triggersSet)
        {
            if (Main.drawingPlayerChat)
                return;

            bool boundPressed = CompanionGearUISystem.ToggleCompanionUIKey != null
                && CompanionGearUISystem.ToggleCompanionUIKey.JustPressed;

            // Fallback to K if tModLoader left the new keybind unbound on an existing profile
            bool fallbackPressed = CompanionGearUISystem.ToggleCompanionUIKey != null
                && CompanionGearUISystem.ToggleCompanionUIKey.GetAssignedKeys().Count == 0
                && Main.keyState.IsKeyDown(Keys.K)
                && !Main.oldKeyState.IsKeyDown(Keys.K);

            if (boundPressed || fallbackPressed)
            {
                ModContent.GetInstance<CompanionGearUISystem>().ToggleUI();
            }
        }
    }
}