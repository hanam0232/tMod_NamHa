using System;
using System.Reflection;
using CustomWorldSize.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace CustomWorldSize.UI
{
    // Thêm nút Custom cạnh Small / Medium / Large và áp kích thước khi tạo world.
    public class CreateWorldMenuSystem : ModSystem
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private static GroupOptionButton<int> _customButton;

        public override void Load()
        {
            if (Main.dedServ)
                return;

            On_UIWorldCreation.BuildPage += BuildPageHook;
            On_UIWorldCreation.AddWorldSizeOptions += AddSizeOptionsHook;
            On_UIWorldCreation.ClickSizeOption += ClickSizeHook;
            On_UIWorldCreation.FinishCreatingWorld += FinishHook;
        }

        public override void Unload()
        {
            _customButton = null;
        }

        private static void BuildPageHook(On_UIWorldCreation.orig_BuildPage orig, UIWorldCreation self)
        {
            WorldSizeSettings.CustomSelected = false;
            orig(self);
        }

        private static UIElement[] VanillaButtons(UIWorldCreation self) =>
            (UIElement[])typeof(UIWorldCreation).GetField("_sizeButtons", Private).GetValue(self);

        private void AddSizeOptionsHook(On_UIWorldCreation.orig_AddWorldSizeOptions orig,
            UIWorldCreation self, UIElement container, float top,
            UIElement.MouseEvent clickEvent, string tagGroup, float usableWidth)
        {
            orig(self, container, top, clickEvent, tagGroup, usableWidth);

            UIElement[] vanilla = VanillaButtons(self);
            int count = vanilla.Length + 1;
            var width = StyleDimension.FromPixelsAndPercent(-4 * (count - 1), usableWidth / count);
            for (int i = 0; i < vanilla.Length; i++)
            {
                vanilla[i].Width = width;
                vanilla[i].HAlign = (float)i / (count - 1);
            }

            var button = new CustomButton(self)
            {
                Width = width,
                HAlign = 1f,
                Left = StyleDimension.FromPercent(1f - usableWidth)
            };
            button.Top.Set(top, 0f);
            button.SetCurrentOption(-1);
            button.SetSnapPoint(tagGroup, vanilla.Length);
            button.OnLeftMouseDown += (_, _) =>
            {
                WorldSizeSettings.CustomSelected = true;
                RefreshSelection(self);
                Main.MenuUI.SetState(new CustomSizeState(self));
            };
            button.OnMouseOver += (_, _) => Describe(self, button.Description);
            button.OnMouseOut += self.ClearOptionDescription;
            container.Append(button);
            _customButton = button;
        }

        private static void Describe(UIWorldCreation self, LocalizedText text)
        {
            var label = (UIText)typeof(UIWorldCreation).GetField("_descriptionText", Private).GetValue(self);
            label?.SetText(text);
        }

        // Kiểu enum của nút vanilla là private nên phải gọi qua reflection.
        private static void RefreshSelection(UIWorldCreation self)
        {
            _customButton?.SetCurrentOption(WorldSizeSettings.CustomSelected ? 1 : -1);
            if (!WorldSizeSettings.CustomSelected)
                return;

            foreach (UIElement button in VanillaButtons(self))
            {
                MethodInfo method = button.GetType().GetMethod("SetCurrentOption");
                Type optionType = method.GetParameters()[0].ParameterType;
                method.Invoke(button, new[] { Enum.ToObject(optionType, -1) });
            }
        }

        private static void ClickSizeHook(On_UIWorldCreation.orig_ClickSizeOption orig,
            UIWorldCreation self, UIMouseEvent evt, UIElement element)
        {
            WorldSizeSettings.CustomSelected = false;
            _customButton?.SetCurrentOption(-1);
            orig(self, evt, element);
        }

        // Chỉ ghi nhận yêu cầu; CapacitySystem áp dụng trong clearWorld().
        private static void FinishHook(On_UIWorldCreation.orig_FinishCreatingWorld orig, UIWorldCreation self)
        {
            bool custom = WorldSizeSettings.CustomSelected;
            WorldSizeSettings.PendingSize = custom;
            WorldSizeSettings.TerrainActive = custom && WorldSizeSettings.CustomTerrain;
            orig(self);
        }

        // Vanilla có thể tô sáng lại nút cũ (vd. khi bấm random seed), nên đồng bộ mỗi frame.
        private class CustomButton : GroupOptionButton<int>
        {
            private readonly UIWorldCreation _menu;

            public CustomButton(UIWorldCreation menu) : base(1,
                Language.GetOrRegister("Mods.CustomWorldSize.Button", () => "Custom"),
                Language.GetOrRegister("Mods.CustomWorldSize.ButtonDescription",
                    () => "Choose your own world size and layers."),
                Color.Gold, "Images/UI/WorldCreation/IconSizeLarge", 1f, 1f, 16f) => _menu = menu;

            public override void Update(GameTime gameTime)
            {
                base.Update(gameTime);
                RefreshSelection(_menu);
            }
        }
    }
}
