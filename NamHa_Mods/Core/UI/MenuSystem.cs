using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace NamHa_Mods.Core.UI
{
    public class MenuSystem : ModSystem
    {
        public static ModKeybind ToggleMenuKeybind { get; private set; }

        private static UserInterface _menuInterface;
        private static MenuUI _menuUI;

        public override void Load()
        {
            ToggleMenuKeybind = KeybindLoader.RegisterKeybind(Mod, "Open Settings Menu", "K");

            if (!Main.dedServ)
            {
                _menuInterface = new UserInterface();
                _menuUI = new MenuUI();
                _menuUI.Activate();
            }
        }

        public override void Unload()
        {
            ToggleMenuKeybind = null;
            _menuInterface = null;
            _menuUI = null;
        }

        public override void OnWorldLoad()
        {
            if (_menuUI != null)
            {
                _menuUI.Visible = false;
                _menuInterface?.SetState(null);
            }
        }

        public static void ToggleMenu()
        {
            if (_menuUI == null) return;
            _menuUI.Visible = !_menuUI.Visible;
            _menuInterface?.SetState(_menuUI.Visible ? _menuUI : null);
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (_menuUI != null && _menuUI.Visible)
            {
                _menuInterface?.Update(gameTime);
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "NamHa_Mods: Config Menu K",
                    delegate
                    {
                        if (_menuUI != null && _menuUI.Visible)
                        {
                            _menuInterface.Draw(Main.spriteBatch, new GameTime());
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }
    }
}