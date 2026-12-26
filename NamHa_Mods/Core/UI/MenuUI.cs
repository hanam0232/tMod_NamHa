using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.UI;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Core.UI
{
    public class MenuUI : UIState
    {
        public bool Visible = false;

        // Dùng static để vị trí không bị reset mỗi khi vào lại map
        private static float windowX = 254f;
        private static float windowY = 327f;
        private const int WindowW = 580;
        private const int WindowH = 520;

        private const int SecHead = 36;   // tiêu đề nhóm + lề trên
        private const int SecSide = 10;   // lề trái/phải/dưới trong nhóm
        private const int RowGap = 6;
        private const int SecGap = 10;
        private const int ScrollW = 8;

        private static readonly RasterizerState ScissorRaster = new RasterizerState { ScissorTestEnable = true };

        private bool dragging = false;
        private Vector2 dragOffset;

        private int editingSliderId = -1;
        private int draggingSliderId = -1;
        private bool draggingScrollbar = false;
        private string editInputBuffer = "";
        private KeyboardState oldKeyboard;

        private float scrollY = 0f;
        private float totalContentHeight = 0f;

        private bool _measure = false;
        private Rectangle _view;
        private WindowLayout _lay;

        public static void SaveConfigs()
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null)
            {
                var method = typeof(ConfigManager).GetMethod("Save", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(Terraria.ModLoader.Config.ModConfig) }, null);
                method?.Invoke(null, new object[] { cfg });
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (!Visible) return;

            PlayerInput.LockVanillaMouseScroll("NamHa_Mods: MenuUI");
            Vector2 mouse = Main.MouseScreen;
            bool mouseLeft = Main.mouseLeft;
            bool click = Main.mouseLeft && Main.mouseLeftRelease;
            bool rClick = Main.mouseRight && Main.mouseRightRelease;

            windowX = MathHelper.Clamp(windowX, 10, Math.Max(10, Main.screenWidth - WindowW - 10));
            windowY = MathHelper.Clamp(windowY, 10, Math.Max(10, Main.screenHeight - WindowH - 10));

            Rectangle windowRect = new Rectangle((int)windowX, (int)windowY, WindowW, WindowH);
            _lay = DrawHelper.GetWindowLayout(windowRect);
            _view = _lay.Content;

            if (_lay.DragArea.Contains((int)mouse.X, (int)mouse.Y) && click)
            {
                dragging = true;
                dragOffset = new Vector2(mouse.X - windowX, mouse.Y - windowY);
            }
            if (!mouseLeft) dragging = false;
            if (dragging)
            {
                windowX = MathHelper.Clamp(mouse.X - dragOffset.X, 10, Math.Max(10, Main.screenWidth - WindowW - 10));
                windowY = MathHelper.Clamp(mouse.Y - dragOffset.Y, 10, Math.Max(10, Main.screenHeight - WindowH - 10));
                windowRect = new Rectangle((int)windowX, (int)windowY, WindowW, WindowH);
                _lay = DrawHelper.GetWindowLayout(windowRect);
                _view = _lay.Content;
            }

            if (windowRect.Contains((int)mouse.X, (int)mouse.Y))
            {
                Main.LocalPlayer.mouseInterface = true;
                int delta = PlayerInput.ScrollWheelDelta / 120;
                if (delta != 0) scrollY -= delta * 32f;
            }

            var cfg = ModContent.GetInstance<ModConfigs>();

            // Lượt đo: tính tổng chiều cao nội dung (số hàng thay đổi theo công tắc)
            if (cfg != null)
            {
                _measure = true;
                totalContentHeight = BuildContent(spriteBatch, cfg, 0f, mouse, mouseLeft, false, false);
                _measure = false;
            }

            float viewH = _lay.Content.Height;
            float maxScroll = Math.Max(0f, totalContentHeight - viewH);

            // Thanh cuộn
            Rectangle track = new Rectangle(_lay.Content.Right - ScrollW, _lay.Content.Y, ScrollW, _lay.Content.Height);
            float thumbH = maxScroll > 0f ? Math.Max(28f, track.Height * (viewH / totalContentHeight)) : track.Height;
            if (maxScroll > 0f)
            {
                if (click && track.Contains((int)mouse.X, (int)mouse.Y)) draggingScrollbar = true;
                if (!mouseLeft) draggingScrollbar = false;
                if (draggingScrollbar)
                {
                    float pct = (mouse.Y - track.Y - thumbH * 0.5f) / Math.Max(1f, track.Height - thumbH);
                    scrollY = MathHelper.Clamp(pct, 0f, 1f) * maxScroll;
                }
            }
            else
            {
                draggingScrollbar = false;
            }
            scrollY = MathHelper.Clamp(scrollY, 0f, maxScroll);

            HandleSliderKeyboardInput();

            DrawHelper.DrawWindow(spriteBatch, _lay, "NamHa Mod Settings", mouse);

            if (_lay.Close.Contains((int)mouse.X, (int)mouse.Y) && click)
            {
                Visible = false;
                editingSliderId = -1;
                draggingSliderId = -1;
                SaveConfigs();
                SoundEngine.PlaySound(SoundID.MenuClose);
                return;
            }

            if (maxScroll > 0f)
            {
                DrawHelper.DrawInset(spriteBatch, track);
                float thumbY = track.Y + (scrollY / maxScroll) * (track.Height - thumbH);
                Rectangle thumbRect = new Rectangle(track.X, (int)thumbY, ScrollW, (int)thumbH);
                DrawHelper.DrawButton(spriteBatch, thumbRect, draggingScrollbar || thumbRect.Contains((int)mouse.X, (int)mouse.Y), draggingScrollbar);
            }

            // Vùng nội dung có cắt (scissor)
            spriteBatch.End();

            Rectangle origScissor = spriteBatch.GraphicsDevice.ScissorRectangle;
            float s = Main.UIScale;
            Rectangle scaledView = new Rectangle((int)(_lay.Content.X * s), (int)(_lay.Content.Y * s), (int)(_lay.Content.Width * s), (int)(_lay.Content.Height * s));
            spriteBatch.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(origScissor, scaledView);
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, ScissorRaster, null, Main.UIScaleMatrix);

            if (cfg != null)
            {
                BuildContent(spriteBatch, cfg, _lay.Content.Y - scrollY, mouse, mouseLeft, click, rClick);
            }

            spriteBatch.End();
            spriteBatch.GraphicsDevice.ScissorRectangle = origScissor;
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
        }

        // ------------------------------------------------------------------
        // Nội dung (dùng chung cho lượt đo và lượt vẽ)
        // ------------------------------------------------------------------
        private static float SectionHeight(int rows)
        {
            return SecHead + rows * DrawHelper.RowH + (rows - 1) * RowGap + SecSide;
        }

        private float BuildContent(SpriteBatch sb, ModConfigs cfg, float originY, Vector2 mouse, bool mouseLeft, bool click, bool rClick)
        {
            float x = _lay.Content.X;
            float w = _lay.Content.Width - ScrollW - 6;
            float y = originY;
            float rx = x + SecSide;
            float rw = w - SecSide * 2;
            float rowStep = DrawHelper.RowH + RowGap;
            float ry;

            // ---- Player Controls ----
            bool on = cfg.Mod_PlayerControls;
            int rows = on ? 10 : 1;
            float h = SectionHeight(rows);
            DrawSection(sb, x, y, w, h, "Player Controls");
            ry = y + SecHead;
            DrawToggleRow(sb, rx, ry, rw, "Enable Player Controls", ref cfg.Mod_PlayerControls, mouse, click); ry += rowStep;
            if (on)
            {
                DrawToggleRow(sb, rx, ry, rw, "Town NPCs Immortality", ref cfg.EnableNPCProtection, mouse, click); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Auto Mana Potion", ref cfg.AutoManaFlower, mouse, click); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Enable Super Hook", ref cfg.EnableHook, mouse, click); ry += rowStep;
                DrawSliderRow(sb, 0, rx, ry, rw, "Hook Shoot Speed", ref cfg.HookShootMult, 0.5f, 10f, 0.1f, mouse, mouseLeft, click, rClick); ry += rowStep;
                DrawSliderRow(sb, 1, rx, ry, rw, "Hook Retract Speed", ref cfg.HookRetractMult, 0.5f, 10f, 0.1f, mouse, mouseLeft, click, rClick); ry += rowStep;
                DrawSliderRow(sb, 2, rx, ry, rw, "Hook Pull Speed", ref cfg.HookPullMult, 0.5f, 10f, 0.1f, mouse, mouseLeft, click, rClick); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Hook Cling", ref cfg.HookCling, mouse, click); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Enable Quick Drop Platform", ref cfg.EnableQuickDrop, mouse, click); ry += rowStep;
                DrawSliderRow(sb, 3, rx, ry, rw, "Fall Speed Multiplier", ref cfg.FallSpeedMult, 0.1f, 5f, 0.1f, mouse, mouseLeft, click, rClick); ry += rowStep;
            }
            y += h + SecGap;

            // ---- Auto Fisher ----
            on = cfg.Mod_AutoFisher;
            rows = on ? 4 : 1;
            h = SectionHeight(rows);
            DrawSection(sb, x, y, w, h, "Auto Fisher");
            ry = y + SecHead;
            DrawToggleRow(sb, rx, ry, rw, "Enable Auto Fisher", ref cfg.Mod_AutoFisher, mouse, click); ry += rowStep;
            if (on)
            {
                DrawToggleRow(sb, rx, ry, rw, "Auto Reel-in Bobber", ref cfg.AutoReel, mouse, click); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Auto Open Crates", ref cfg.FisherOpenCrates, mouse, click, false); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Auto Open Oysters", ref cfg.FisherOpenOysters, mouse, click, false); ry += rowStep;
            }
            y += h + SecGap;

            // ---- Minions ----
            on = cfg.Mod_Minions;
            rows = on ? 2 : 1;
            h = SectionHeight(rows);
            DrawSection(sb, x, y, w, h, "Minions");
            ry = y + SecHead;
            DrawToggleRow(sb, rx, ry, rw, "Enable Minions", ref cfg.Mod_Minions, mouse, click); ry += rowStep;
            if (on)
            {
                DrawToggleRow(sb, rx, ry, rw, "Right-click: Summon / Dismiss", ref cfg.EnableMinionRightClick, mouse, click); ry += rowStep;
            }
            y += h + SecGap;

            // ---- Time & Weather ----
            on = cfg.Mod_TimeWeather;
            rows = on ? 4 : 1;
            h = SectionHeight(rows);
            DrawSection(sb, x, y, w, h, "Time & Weather");
            ry = y + SecHead;
            DrawToggleRow(sb, rx, ry, rw, "Enable Time & Weather", ref cfg.Mod_TimeWeather, mouse, click); ry += rowStep;
            if (on)
            {
                DrawToggleRow(sb, rx, ry, rw, "Biome Music", ref cfg.BiomeMusic, mouse, click); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Weather & Events Music", ref cfg.WeatherMusic, mouse, click); ry += rowStep;
                DrawToggleRow(sb, rx, ry, rw, "Boss Battle Music", ref cfg.BossMusic, mouse, click); ry += rowStep;
            }
            y += h + SecGap;

            return (y - SecGap) - originY;
        }

        private void DrawSection(SpriteBatch sb, float x, float y, float w, float h, string title)
        {
            if (_measure) return;
            DrawHelper.DrawSectionBox(sb, new Rectangle((int)x, (int)y, (int)w, (int)h), title);
        }

        private bool InView(Vector2 mouse)
        {
            return _view.Contains((int)mouse.X, (int)mouse.Y);
        }

        private void DrawToggleRow(SpriteBatch sb, float x, float y, float w, string label, ref bool val, Vector2 mouse, bool click, bool persist = true)
        {
            if (_measure) return;

            Rectangle row = new Rectangle((int)x, (int)y, (int)w, DrawHelper.RowH);
            bool hover = InView(mouse) && row.Contains((int)mouse.X, (int)mouse.Y);

            DrawHelper.DrawInset(sb, row, hover);

            Rectangle sw = new Rectangle(row.Right - 8 - 54, row.Y + 4, 54, row.Height - 8);
            Rectangle labelBox = new Rectangle(row.X, row.Y, sw.X - row.X - 4, row.Height);
            DrawHelper.DrawTextInBox(sb, label, labelBox, UIColors.Text, 0.9f, TextAlign.Left, 10, 3);

            if (hover && click && editingSliderId == -1)
            {
                val = !val;
                SoundEngine.PlaySound(SoundID.MenuTick);
                if (persist) SaveConfigs();
            }

            DrawHelper.DrawSwitch(sb, sw, val, hover);
        }

        private void DrawSliderRow(SpriteBatch sb, int id, float x, float y, float w, string label, ref float val, float min, float max, float step, Vector2 mouse, bool hold, bool click, bool rClick)
        {
            if (_measure) return;

            Rectangle row = new Rectangle((int)x, (int)y, (int)w, DrawHelper.RowH);
            bool inView = InView(mouse);
            bool hoverRow = inView && row.Contains((int)mouse.X, (int)mouse.Y);

            DrawHelper.DrawInset(sb, row, hoverRow);

            const int trackW = 120;
            Rectangle track = new Rectangle(row.Right - 12 - trackW, row.Y + (row.Height - 10) / 2, trackW, 10);
            Rectangle valBox = new Rectangle(track.X - 10 - 62, row.Y + 4, 62, row.Height - 8);
            Rectangle labelBox = new Rectangle(row.X, row.Y, valBox.X - row.X - 4, row.Height);
            DrawHelper.DrawTextInBox(sb, label, labelBox, UIColors.Text, 0.9f, TextAlign.Left, 10, 3);

            // Ô giá trị (nhấp để gõ số, chuột phải để xóa rồi gõ)
            bool isEditing = editingSliderId == id;
            bool hoverVal = inView && valBox.Contains((int)mouse.X, (int)mouse.Y);
            if (hoverVal)
            {
                if (rClick) { editingSliderId = id; editInputBuffer = ""; isEditing = true; }
                else if (click) { editingSliderId = id; editInputBuffer = val.ToString("0.00", CultureInfo.InvariantCulture); isEditing = true; }
            }

            DrawHelper.DrawField(sb, valBox, isEditing, hoverVal);
            string disp = isEditing
                ? editInputBuffer + (((Main.GameUpdateCount / 30) % 2 == 0) ? "|" : "")
                : val.ToString("0.00", CultureInfo.InvariantCulture);
            DrawHelper.DrawTextInBox(sb, disp, valBox, isEditing ? UIColors.Gold : UIColors.Text, 0.85f, TextAlign.Center, 4, 2);

            // Thanh trượt (kéo được cả khi chuột lệch ra ngoài rãnh)
            Rectangle hit = new Rectangle(track.X - 6, row.Y, track.Width + 12, row.Height);
            bool hoverTrack = inView && hit.Contains((int)mouse.X, (int)mouse.Y);
            if (click && hoverTrack)
            {
                draggingSliderId = id;
                editingSliderId = -1;
            }

            if (draggingSliderId == id)
            {
                if (hold)
                {
                    float percent = MathHelper.Clamp((mouse.X - track.X) / (float)track.Width, 0f, 1f);
                    val = MathHelper.Clamp((float)Math.Round((min + (max - min) * percent) / step) * step, min, max);
                }
                else
                {
                    draggingSliderId = -1;
                    SaveConfigs();
                }
            }

            float norm = MathHelper.Clamp((val - min) / (max - min), 0f, 1f);
            DrawHelper.DrawSlider(sb, track, norm, hoverTrack || draggingSliderId == id);
        }

        private void HandleSliderKeyboardInput()
        {
            if (editingSliderId == -1) return;
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();

            KeyboardState currentKeyboard = Keyboard.GetState();
            foreach (Keys key in currentKeyboard.GetPressedKeys())
            {
                if (oldKeyboard.IsKeyUp(key))
                {
                    if (key == Keys.Enter || key == Keys.Escape)
                    {
                        CommitSliderValue();
                        editingSliderId = -1;
                        SaveConfigs();
                        break;
                    }
                    if (key == Keys.Back && editInputBuffer.Length > 0)
                    {
                        editInputBuffer = editInputBuffer.Substring(0, editInputBuffer.Length - 1);
                        continue;
                    }
                    if ((key >= Keys.D0 && key <= Keys.D9) || (key >= Keys.NumPad0 && key <= Keys.NumPad9))
                    {
                        editInputBuffer += (char)('0' + (key >= Keys.NumPad0 ? key - Keys.NumPad0 : key - Keys.D0));
                    }
                    else if (key == Keys.OemPeriod || key == Keys.Decimal)
                    {
                        editInputBuffer += ".";
                    }
                }
            }
            oldKeyboard = currentKeyboard;
        }

        private void CommitSliderValue()
        {
            if (float.TryParse(editInputBuffer, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                var cfg = ModContent.GetInstance<ModConfigs>();
                if (cfg == null) return;

                switch (editingSliderId)
                {
                    case 0: cfg.HookShootMult = MathHelper.Clamp(parsed, 0.5f, 10f); break;
                    case 1: cfg.HookRetractMult = MathHelper.Clamp(parsed, 0.5f, 10f); break;
                    case 2: cfg.HookPullMult = MathHelper.Clamp(parsed, 0.5f, 10f); break;
                    case 3: cfg.FallSpeedMult = MathHelper.Clamp(parsed, 0.1f, 5f); break;
                }
                SaveConfigs();
            }
        }
    }
}