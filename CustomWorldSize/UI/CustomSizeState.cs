using System;
using CustomWorldSize.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.ID;
using Terraria.UI;

namespace CustomWorldSize.UI
{
    // Màn hình cài đặt, mở từ nút Custom. Font của game thiếu nhiều dấu tiếng Việt
    // nên chữ hiển thị trong game dùng tiếng Anh.
    public class CustomSizeState : UIState
    {
        private readonly UIState _previous;
        private UIText _width, _height, _surface, _rock, _terrain, _info;

        public CustomSizeState(UIState previous) => _previous = previous;

        public override void OnInitialize()
        {
            var panel = new UIPanel { HAlign = 0.5f, BackgroundColor = new Color(33, 43, 79) * 0.95f };
            panel.Width.Set(560f, 0f);
            panel.Height.Set(400f, 0f);
            panel.Top.Set(170f, 0f);
            Append(panel);

            panel.Append(new UIText("Custom World", 0.6f, true) { HAlign = 0.5f });

            _width = AddRow(panel, 50f, WorldSizeSettings.WidthStep, 1000,
                delta => WorldSizeSettings.SetWidth(WorldSizeSettings.Width + delta),
                () => Type("Width (4200-16800)", WorldSizeSettings.Width, WorldSizeSettings.SetWidth));
            _height = AddRow(panel, 90f, WorldSizeSettings.HeightStep, 600,
                delta => WorldSizeSettings.SetHeight(WorldSizeSettings.Height + delta),
                () => Type("Height (1200-4800)", WorldSizeSettings.Height, WorldSizeSettings.SetHeight));

            _terrain = Button(panel, "", 0f, 136f, 536f, () =>
                WorldSizeSettings.CustomTerrain = !WorldSizeSettings.CustomTerrain);
            _surface = AddRow(panel, 176f, 1, 5,
                delta => Terrain(() => WorldSizeSettings.SetSurface(WorldSizeSettings.SurfacePercent + delta)), null);
            _rock = AddRow(panel, 216f, 1, 5,
                delta => Terrain(() => WorldSizeSettings.SetRock(WorldSizeSettings.RockPercent + delta)), null);

            var preview = new LayerPreview();
            preview.Top.Set(262f, 0f);
            preview.Width.Set(0f, 1f);
            preview.Height.Set(26f, 0f);
            panel.Append(preview);

            _info = new UIText("", 0.75f) { HAlign = 0.5f };
            _info.Top.Set(298f, 0f);
            panel.Append(_info);

            Button(panel, "Reset", 0f, 334f, 260f, WorldSizeSettings.ResetDefaults);
            Button(panel, "Done", 276f, 334f, 260f, () => Main.MenuUI.SetState(_previous));

            Refresh();
        }

        private static void Terrain(Action change)
        {
            WorldSizeSettings.CustomTerrain = true;
            change();
        }

        // Một hàng: [-lớn] [-nhỏ]  giá trị  [+nhỏ] [+lớn]
        private UIText AddRow(UIElement panel, float top, int small, int big,
            Action<int> change, Action edit)
        {
            Button(panel, "-" + big, 0f, top, 70f, () => change(-big));
            Button(panel, "-" + small, 76f, top, 70f, () => change(-small));
            UIText value = Button(panel, "", 152f, top, 232f, edit);
            Button(panel, "+" + small, 390f, top, 70f, () => change(small));
            Button(panel, "+" + big, 466f, top, 70f, () => change(big));
            return value;
        }

        private UIText Button(UIElement panel, string text, float left, float top, float width, Action click)
        {
            var button = new UIPanel();
            button.SetPadding(0f);
            button.Left.Set(left, 0f);
            button.Top.Set(top, 0f);
            button.Width.Set(width, 0f);
            button.Height.Set(32f, 0f);
            var label = new UIText(text, 0.85f) { HAlign = 0.5f, VAlign = 0.5f };
            button.Append(label);
            if (click != null)
            {
                button.OnLeftClick += (_, _) =>
                {
                    SoundEngine.PlaySound(SoundID.MenuTick);
                    click();
                    Refresh();
                };
                button.OnMouseOver += (_, _) => button.BorderColor = Color.Gold;
                button.OnMouseOut += (_, _) => button.BorderColor = Color.Black;
            }
            panel.Append(button);
            return label;
        }

        private void Type(string title, int current, Action<int> apply)
        {
            Main.clrInput();
            var keyboard = new UIVirtualKeyboard(title, current.ToString(), text =>
            {
                if (int.TryParse(text, out int value))
                    apply(value);
                Refresh();
                Main.MenuUI.SetState(this);
            }, () => Main.MenuUI.SetState(this));
            keyboard.SetMaxInputLength(5);
            Main.MenuUI.SetState(keyboard);
        }

        private void Refresh()
        {
            if (_info == null)
                return;

            _width.SetText($"Width: {WorldSizeSettings.Width}");
            _height.SetText($"Height: {WorldSizeSettings.Height}");
            bool custom = WorldSizeSettings.CustomTerrain;
            _terrain.SetText(custom ? "Terrain layers: CUSTOM" : "Terrain layers: VANILLA (click to edit)");
            _surface.SetText($"Surface at: {(custom ? WorldSizeSettings.SurfacePercent + "%" : "auto")}");
            _rock.SetText($"Rock layer at: {(custom ? WorldSizeSettings.RockPercent + "%" : "auto")}");

            // Ước lượng khoảng 20 byte mỗi ô (tile + minimap).
            double gigabytes = WorldSizeSettings.Width * (double)WorldSizeSettings.Height * 20 / 1e9;
            if (WorldSizeSettings.ExceedsVanilla)
            {
                _info.SetText($"Bigger than Large: experimental, about {gigabytes:0.0} GB for tiles");
                _info.TextColor = Color.Orange;
            }
            else
            {
                _info.SetText("Hell is always the bottom 200 tiles. Click Width/Height to type.");
                _info.TextColor = Color.LightGray;
            }
        }
    }
}
