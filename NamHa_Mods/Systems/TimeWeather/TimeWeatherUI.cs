using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;
using NamHa_Mods.Core.UI;

namespace NamHa_Mods.Systems.TimeWeather
{
    public class TimeWeatherUI : UIState
    {
        private struct WeatherButtonEntry
        {
            public string Label;
            public WeatherPresetType Preset;
            public string[] Icon;
        }

        // Icon pixel 11 cột, mỗi ô vẽ 2x2 px. Ký tự: y=vàng o=cam g=xám d=xám đậm b=xanh dương w=trắng c=xanh băng s=cát t=cát đậm
        private static readonly string[] IconSun =
        {
            ".....o.....",
            ".o...o...o.",
            "..o.....o..",
            "...yyyyy...",
            "...yyyyy...",
            "oo.yyyyy.oo",
            "...yyyyy...",
            "...yyyyy...",
            "..o.....o..",
            ".o...o...o.",
            ".....o....."
        };

        private static readonly string[] IconRain =
        {
            "...........",
            "...gggg....",
            "..gggggg...",
            ".gggggggg..",
            ".gggggggg..",
            "...........",
            "..b..b..b..",
            "...........",
            ".b..b..b...",
            "...........",
            "..b..b....."
        };

        private static readonly string[] IconThunder =
        {
            "...........",
            "...dddd....",
            "..dddddd...",
            ".dddddddd..",
            ".dddddddd..",
            ".....yy....",
            "....yy.....",
            "...yyyy....",
            ".....yy....",
            "....y......",
            "...y......."
        };

        private static readonly string[] IconWind =
        {
            "...........",
            "...........",
            ".wwwwwwww..",
            ".........w.",
            ".........w.",
            "..wwwwwww..",
            "...........",
            "wwwwwww....",
            ".......w...",
            ".......w...",
            "..........."
        };

        private static readonly string[] IconSand =
        {
            "...........",
            ".ss...s..s.",
            "...........",
            "s...ss...ss",
            "...........",
            ".ss..s..ss.",
            "...........",
            "..sssssss..",
            ".ttttttttt.",
            "ttttttttttt",
            "ttttttttttt"
        };

        private static readonly string[] IconSnow =
        {
            ".....c.....",
            "..c..c..c..",
            "...c.c.c...",
            "....ccc....",
            "ccccccccccc",
            "....ccc....",
            "...c.c.c...",
            "..c..c..c..",
            ".....c....."
        };

        private static readonly WeatherButtonEntry[] WeatherButtons =
        {
            new WeatherButtonEntry { Label = "Sunny", Preset = WeatherPresetType.Sunny, Icon = IconSun },
            new WeatherButtonEntry { Label = "Rain", Preset = WeatherPresetType.Rain, Icon = IconRain },
            new WeatherButtonEntry { Label = "Thunder", Preset = WeatherPresetType.Thunder, Icon = IconThunder },
            new WeatherButtonEntry { Label = "Windy", Preset = WeatherPresetType.Windy, Icon = IconWind },
            new WeatherButtonEntry { Label = "Sandstorm", Preset = WeatherPresetType.Sandstorm, Icon = IconSand },
            new WeatherButtonEntry { Label = "Blizzard", Preset = WeatherPresetType.Blizzard, Icon = IconSnow }
        };

        private bool isExpanded = false;
        private bool draggingClockHand = false;

        // Tab nhỏ treo ở mép trên: phần tràn lên khỏi màn hình + phần nhìn thấy
        private const int TabW = 46;
        private const int TabVisibleH = 22;
        private const int TabOverflow = 4;

        private const int PanelW = 560;
        private const int PanelH = 270;
        private const int ColGap = 10;

        private const int DialOuterR = 68;
        private const int DialFaceR = 64;

        public void ResetOnEnterWorld()
        {
            isExpanded = false;
            draggingClockHand = false;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            Vector2 mouse = Main.MouseScreen;
            bool leftDown = Main.mouseLeft;
            bool leftClick = Main.mouseLeft && Main.mouseLeftRelease;

            Rectangle tabRect = new Rectangle((Main.screenWidth - TabW) / 2, -TabOverflow, TabW, TabVisibleH + TabOverflow);
            bool hoverTab = tabRect.Contains((int)mouse.X, (int)mouse.Y);
            if (hoverTab)
            {
                Main.LocalPlayer.mouseInterface = true;
            }

            DrawHelper.DrawHangingTab(spriteBatch, tabRect, hoverTab);
            DrawHelper.DrawChevron(spriteBatch, tabRect.Center.X, TabVisibleH / 2, !isExpanded, isExpanded ? UIColors.Gold : UIColors.Text);

            if (leftClick && hoverTab)
            {
                isExpanded = !isExpanded;
                draggingClockHand = false;
                if (!isExpanded) MenuUI.SaveConfigs();
                SoundEngine.PlaySound(isExpanded ? SoundID.MenuOpen : SoundID.MenuClose);
            }

            if (!isExpanded) return;

            int panelX = (Main.screenWidth - PanelW) / 2;
            int panelY = TabVisibleH + 4;
            panelX = (int)MathHelper.Clamp(panelX, 10, Math.Max(10, Main.screenWidth - PanelW - 10));
            panelY = (int)MathHelper.Clamp(panelY, 10, Math.Max(10, Main.screenHeight - PanelH - 10));

            Rectangle panelRect = new Rectangle(panelX, panelY, PanelW, PanelH);
            bool hoverPanel = panelRect.Contains((int)mouse.X, (int)mouse.Y);

            if (hoverPanel || draggingClockHand)
            {
                Main.LocalPlayer.mouseInterface = true;
            }

            if (leftClick && !hoverPanel && !hoverTab && !draggingClockHand)
            {
                isExpanded = false;
                MenuUI.SaveConfigs();
                SoundEngine.PlaySound(SoundID.MenuClose);
                return;
            }

            DrawHelper.DrawPanel(spriteBatch, panelRect);

            int secW = (PanelW - DrawHelper.Pad * 2 - ColGap) / 2;
            int secH = PanelH - DrawHelper.Pad * 2;
            Rectangle leftSec = new Rectangle(panelX + DrawHelper.Pad, panelY + DrawHelper.Pad, secW, secH);
            Rectangle rightSec = new Rectangle(leftSec.Right + ColGap, leftSec.Y, secW, secH);

            DrawTimeSection(spriteBatch, leftSec, mouse, leftDown, leftClick);
            DrawWeatherSection(spriteBatch, rightSec, mouse, leftClick);
        }

        // ------------------------------------------------------------------
        // Thời gian
        // ------------------------------------------------------------------
        private void DrawTimeSection(SpriteBatch sb, Rectangle sec, Vector2 mouse, bool leftDown, bool leftClick)
        {
            Rectangle c = DrawHelper.DrawSectionBox(sb, sec, "Time");

            int cx = c.X + c.Width / 2;
            int cy = c.Y + DialOuterR;
            Vector2 center = new Vector2(cx, cy);

            float curHour = TimeWeatherSystem.GetCurrentHour();

            // Kéo kim: kim chỉ quay thuận chiều kim đồng hồ, thả ở vạch nào thì giờ đúng bằng vạch đó
            Vector2 toMouse = mouse - center;
            bool overDial = toMouse.Length() <= DialOuterR + 12f;

            if (!leftDown)
            {
                draggingClockHand = false;
            }
            else if (!draggingClockHand && leftClick && overDial)
            {
                draggingClockHand = true;
            }

            if (draggingClockHand && leftDown && toMouse.Length() > 8f)
            {
                float pointerMark = GetNearestDialMark(toMouse);   // 0..11.5 (12 giờ = 0)
                float curDial = curHour % 12f;
                float forward = ((pointerMark - curDial) % 12f + 12f) % 12f;

                // Chỉ nhận khi vạch nằm phía trước kim (thuận chiều); ngược chiều thì bỏ qua
                if (forward > 0.01f && forward < 6f)
                {
                    float target = (curHour + forward) % 24f;
                    TimeWeatherSystem.SetTimeByHour((float)(Math.Round(target * 2.0) / 2.0));
                    curHour = TimeWeatherSystem.GetCurrentHour();
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            }

            DrawClockDial(sb, cx, cy);

            // Kim
            float angle = HourToAngle(curHour % 12f);
            Vector2 dir = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
            DrawHelper.DrawPixelLine(sb, center, center + dir * (DialFaceR * 0.74f), UIColors.Border, 5);
            DrawHelper.DrawPixelLine(sb, center, center + dir * (DialFaceR * 0.74f), UIColors.Gold, 3);
            DrawHelper.DrawDisc(sb, cx, cy, 6, UIColors.Border);
            DrawHelper.DrawDisc(sb, cx, cy, 4, UIColors.GoldFill);

            // Hiển thị giờ số
            Rectangle readout = new Rectangle(cx - 60, c.Y + 144, 120, 22);
            DrawHelper.DrawInset(sb, readout);
            DrawHelper.DrawTextInBox(sb, FormatHour(curHour), readout, UIColors.Gold, 0.9f, TextAlign.Center, 6, 2);

            // Freeze
            Rectangle freezeBtn = new Rectangle(c.X, c.Bottom - 28, c.Width, 28);
            bool hoverFreeze = freezeBtn.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawLabelButton(sb, freezeBtn, "Freeze Time", hoverFreeze, TimeWeatherSystem.FreezeTime);

            if (leftClick && hoverFreeze)
            {
                TimeWeatherSystem.FreezeTime = !TimeWeatherSystem.FreezeTime;
                TimeWeatherSystem.SyncTime();
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }

        private static string FormatHour(float hour24)
        {
            int total = (int)Math.Floor(hour24 * 60f + 0.001f);
            int h = (total / 60) % 24;
            int m = total % 60;
            string suffix = h < 12 ? "AM" : "PM";
            int h12 = h % 12;
            if (h12 == 0) h12 = 12;
            return h12 + ":" + m.ToString("00") + " " + suffix;
        }

        private void DrawClockDial(SpriteBatch sb, int cx, int cy)
        {
            DrawHelper.DrawDisc(sb, cx, cy, DialOuterR, UIColors.Border);
            DrawHelper.DrawDisc(sb, cx, cy, DialOuterR - 2, UIColors.GoldDark);
            DrawHelper.DrawDisc(sb, cx, cy, DialOuterR - 3, UIColors.GoldFill);
            DrawHelper.DrawDisc(sb, cx, cy, DialFaceR, UIColors.InsetFill);

            Vector2 center = new Vector2(cx, cy);

            // 24 vạch: x giờ (dài) và x,5 giờ (ngắn); mỗi 3 giờ là vạch vàng lớn
            for (int i = 0; i < 24; i++)
            {
                float a = HourToAngle(i * 0.5f);
                bool isMajor = (i % 6 == 0);
                bool isHour = (i % 2 == 0);

                float innerR = DialFaceR - 2 - (isMajor ? 10f : (isHour ? 7f : 4f));
                Vector2 dir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                Vector2 outerPt = center + dir * (DialFaceR - 2);
                Vector2 innerPt = center + dir * innerR;

                Color col = isMajor ? UIColors.Gold : (isHour ? UIColors.Text : UIColors.TextMuted);
                DrawHelper.DrawPixelLine(sb, innerPt, outerPt, col, isMajor ? 2 : 1);
            }

            DrawDialLabel(sb, center, 0f, "12");
            DrawDialLabel(sb, center, 3f, "3");
            DrawDialLabel(sb, center, 6f, "6");
            DrawDialLabel(sb, center, 9f, "9");
        }

        private void DrawDialLabel(SpriteBatch sb, Vector2 center, float dialHour, string label)
        {
            float a = HourToAngle(dialHour);
            Vector2 pos = center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (DialFaceR - 24f);
            const float scale = 0.8f;
            Vector2 size = DrawHelper.Measure(label, scale);
            DrawHelper.DrawText(sb, label, new Vector2((float)Math.Round(pos.X - size.X * 0.5f), (float)Math.Round(pos.Y - size.Y * 0.5f + DrawHelper.TextYNudge * scale)), UIColors.TextMuted, scale);
        }

        /// <summary>Giờ trên mặt đồng hồ 12 giờ (0..12) -> góc (12 giờ ở trên cùng, quay thuận chiều kim).</summary>
        private static float HourToAngle(float dialHour)
        {
            float normalized = ((dialHour % 12f) + 12f) % 12f;
            return (float)(-Math.PI * 0.5 + (normalized / 12.0) * Math.PI * 2.0);
        }

        /// <summary>Vạch gần nhất (mỗi 0,5 giờ) theo hướng chuột; trả về 0..11.5.</summary>
        private static float GetNearestDialMark(Vector2 vecFromCenter)
        {
            double angle = Math.Atan2(vecFromCenter.Y, vecFromCenter.X);
            double fromTop = angle + Math.PI * 0.5;
            while (fromTop < 0) fromTop += Math.PI * 2.0;
            while (fromTop >= Math.PI * 2.0) fromTop -= Math.PI * 2.0;

            int index = (int)Math.Round((fromTop / (Math.PI * 2.0)) * 24.0) % 24;
            return index * 0.5f;
        }

        // ------------------------------------------------------------------
        // Thời tiết
        // ------------------------------------------------------------------
        private void DrawWeatherSection(SpriteBatch sb, Rectangle sec, Vector2 mouse, bool leftClick)
        {
            Rectangle c = DrawHelper.DrawSectionBox(sb, sec, "Weather");

            const int cols = 2;
            const int rows = 3;
            const int gapX = 9;
            const int btnH = 46;

            Rectangle freezeBtn = new Rectangle(c.X, c.Bottom - 28, c.Width, 28);

            int btnW = (c.Width - gapX) / cols;
            int areaH = freezeBtn.Y - 8 - c.Y;
            int gapY = Math.Max(4, (areaH - btnH * rows) / (rows - 1));

            for (int i = 0; i < WeatherButtons.Length; i++)
            {
                int col = i % cols;
                int row = i / cols;

                Rectangle btn = new Rectangle(c.X + col * (btnW + gapX), c.Y + row * (btnH + gapY), btnW, btnH);
                bool hover = btn.Contains((int)mouse.X, (int)mouse.Y);
                bool selected = TimeWeatherSystem.SelectedPreset.HasValue && TimeWeatherSystem.SelectedPreset.Value == WeatherButtons[i].Preset;

                DrawHelper.DrawButton(sb, btn, hover, selected);

                // Icon (căn giữa theo chiều dọc, lề trái 10px) + chữ chiếm phần còn lại
                string[] icon = WeatherButtons[i].Icon;
                const int px = 2;
                int iconW = icon[0].Length * px;
                int iconH = icon.Length * px;
                int iconX = btn.X + 10;
                int iconY = btn.Y + (btn.Height - iconH) / 2;
                DrawIcon(sb, icon, iconX, iconY, px);

                Rectangle textBox = new Rectangle(iconX + iconW + 4, btn.Y, btn.Right - (iconX + iconW + 4), btn.Height);
                DrawHelper.DrawTextInBox(sb, WeatherButtons[i].Label, textBox, selected ? UIColors.Gold : UIColors.Text, 0.95f, TextAlign.Left, 4, 4);

                if (leftClick && hover)
                {
                    TimeWeatherSystem.ApplyWeatherPreset(WeatherButtons[i].Preset);
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            }

            bool hoverFreeze = freezeBtn.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawLabelButton(sb, freezeBtn, "Freeze Weather", hoverFreeze, TimeWeatherSystem.FreezeWeather);

            if (leftClick && hoverFreeze)
            {
                TimeWeatherSystem.FreezeWeather = !TimeWeatherSystem.FreezeWeather;
                TimeWeatherSystem.CaptureWeatherSnapshot();
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }

        private static Color IconColor(char ch)
        {
            switch (ch)
            {
                case 'y': return new Color(255, 224, 64);
                case 'o': return new Color(255, 150, 40);
                case 'g': return new Color(200, 206, 224);
                case 'd': return new Color(120, 126, 156);
                case 'b': return new Color(96, 176, 255);
                case 'w': return new Color(236, 240, 255);
                case 'c': return new Color(170, 232, 255);
                case 's': return new Color(236, 204, 124);
                case 't': return new Color(192, 152, 74);
                default: return Color.Transparent;
            }
        }

        private static void DrawIcon(SpriteBatch sb, string[] pattern, int x, int y, int px)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            for (int r = 0; r < pattern.Length; r++)
            {
                string line = pattern[r];
                for (int cIdx = 0; cIdx < line.Length; cIdx++)
                {
                    char ch = line[cIdx];
                    if (ch == '.') continue;
                    sb.Draw(pixel, new Rectangle(x + cIdx * px, y + r * px, px, px), IconColor(ch));
                }
            }
        }
    }
}