using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace NamHa_Mods.Core.UI
{
    public enum TextAlign
    {
        Left,
        Center,
        Right
    }

    /// <summary>Bảng màu dùng chung cho toàn bộ GUI (phong cách panel xanh của Terraria).</summary>
    public static class UIColors
    {
        // Khung / nền
        public static readonly Color Border = new Color(12, 14, 32);
        public static readonly Color PanelFill = new Color(49, 63, 128);
        public static readonly Color PanelLight = new Color(92, 112, 196);
        public static readonly Color PanelDark = new Color(32, 42, 90);
        public static readonly Color TitleFill = new Color(30, 39, 90);

        // Khối phụ (section)
        public static readonly Color SectionFill = new Color(38, 49, 104);
        public static readonly Color SectionLight = new Color(64, 80, 152);
        public static readonly Color SectionDark = new Color(24, 32, 72);

        // Ô lõm (hàng, ô nhập, rãnh trượt)
        public static readonly Color InsetFill = new Color(24, 31, 74);
        public static readonly Color InsetHover = new Color(34, 44, 98);
        public static readonly Color InsetLight = new Color(58, 74, 144);
        public static readonly Color InsetDark = new Color(14, 18, 44);

        // Nút xanh
        public static readonly Color ButtonFill = new Color(70, 92, 176);
        public static readonly Color ButtonHover = new Color(98, 122, 210);
        public static readonly Color ButtonLight = new Color(140, 160, 236);
        public static readonly Color ButtonDark = new Color(40, 54, 120);

        // Nút vàng (đang bật / xác nhận)
        public static readonly Color GoldFill = new Color(226, 164, 36);
        public static readonly Color GoldHover = new Color(252, 198, 64);
        public static readonly Color GoldLight = new Color(255, 230, 132);
        public static readonly Color GoldDark = new Color(150, 98, 18);

        // Nút vô hiệu
        public static readonly Color DisabledFill = new Color(58, 62, 88);
        public static readonly Color DisabledLight = new Color(84, 88, 116);
        public static readonly Color DisabledDark = new Color(38, 40, 60);
        public static readonly Color DisabledText = new Color(124, 130, 156);

        // Chữ
        public static readonly Color Text = new Color(245, 245, 250);
        public static readonly Color TextMuted = new Color(170, 180, 218);
        public static readonly Color TextDark = new Color(40, 26, 6);
        public static readonly Color Gold = new Color(255, 218, 72);

        // Trạng thái
        public static readonly Color OnFill = new Color(34, 100, 60);
        public static readonly Color OnLight = new Color(72, 164, 102);
        public static readonly Color OnDark = new Color(18, 56, 34);
        public static readonly Color OnText = new Color(176, 255, 188);
        public static readonly Color OffFill = new Color(96, 40, 48);
        public static readonly Color OffLight = new Color(152, 72, 82);
        public static readonly Color OffDark = new Color(58, 22, 30);
        public static readonly Color OffText = new Color(255, 174, 174);

        public static readonly Color CloseFill = new Color(168, 44, 44);
        public static readonly Color CloseHover = new Color(214, 70, 70);
    }

    public struct WindowLayout
    {
        public Rectangle Window;
        public Rectangle TitleBar;
        public Rectangle DragArea;
        public Rectangle Close;
        public Rectangle Content;
    }

    public static class DrawHelper
    {
        public const int Pad = 12;       // lề trong của cửa sổ (đều 4 phía)
        public const int TitleH = 34;    // chiều cao thanh tiêu đề
        public const int RowH = 30;      // chiều cao một hàng chuẩn
        public const int CloseSize = 24; // nút đóng

        /// <summary>Tinh chỉnh độ lệch dọc của chữ (px, nhân theo scale) nếu thấy chữ cao/thấp hơn tâm ô.</summary>
        public const float TextYNudge = 1.5f;

        private static Texture2D Px => TextureAssets.MagicPixel.Value;

        // ------------------------------------------------------------------
        // Chữ
        // ------------------------------------------------------------------
        public static Vector2 Measure(string text, float scale = 1f)
        {
            return FontAssets.MouseText.Value.MeasureString(text) * scale;
        }

        public static void DrawText(SpriteBatch sb, string text, Vector2 pos, Color color, float scale = 1f)
        {
            Utils.DrawBorderString(sb, text, pos, color, scale);
        }

        /// <summary>
        /// Vẽ chữ nằm gọn trong ô: tự thu nhỏ nếu dài, căn giữa theo chiều dọc, chừa lề padX/padY đều hai bên.
        /// </summary>
        public static void DrawTextInBox(SpriteBatch sb, string text, Rectangle box, Color color, float maxScale = 1f, TextAlign align = TextAlign.Center, int padX = 8, int padY = 3)
        {
            if (string.IsNullOrEmpty(text)) return;

            Vector2 size = FontAssets.MouseText.Value.MeasureString(text);
            if (size.X <= 0f || size.Y <= 0f) return;

            float availW = Math.Max(1f, box.Width - padX * 2);
            float availH = Math.Max(1f, box.Height - padY * 2);
            float scale = Math.Min(maxScale, Math.Min(availW / size.X, availH / size.Y));

            float w = size.X * scale;
            float h = size.Y * scale;

            float x;
            switch (align)
            {
                case TextAlign.Left: x = box.X + padX; break;
                case TextAlign.Right: x = box.Right - padX - w; break;
                default: x = box.X + (box.Width - w) * 0.5f; break;
            }
            float y = box.Y + (box.Height - h) * 0.5f + TextYNudge * scale;

            Utils.DrawBorderString(sb, text, new Vector2((float)Math.Round(x), (float)Math.Round(y)), color, scale);
        }

        // ------------------------------------------------------------------
        // Texture vật phẩm (tải đồng bộ để tránh lỗi "chưa load kịp" như Item_19)
        // ------------------------------------------------------------------
        /// <summary>Lấy texture của vật phẩm, ép tải ngay nếu chưa kịp load. Trả về false nếu không lấy được.</summary>
        public static bool TryGetItemTexture(int itemType, out Texture2D texture)
        {
            texture = null;
            if (itemType <= 0 || itemType >= TextureAssets.Item.Length) return false;

            try
            {
                Asset<Texture2D> asset = TextureAssets.Item[itemType];
                if (asset != null && asset.IsLoaded && asset.Value != null && !asset.Value.IsDisposed)
                {
                    texture = asset.Value;
                    return true;
                }

                if (itemType < ItemID.Count)
                    asset = Main.Assets.Request<Texture2D>("Images/Item_" + itemType, AssetRequestMode.ImmediateLoad);
                else
                {
                    ModItem modItem = ItemLoader.GetItem(itemType);
                    if (modItem == null) return false;
                    asset = ModContent.Request<Texture2D>(modItem.Texture, AssetRequestMode.ImmediateLoad);
                }

                if (asset == null || !asset.IsLoaded) return false;
                texture = asset.Value;
                return texture != null && !texture.IsDisposed;
            }
            catch
            {
                texture = null;
                return false;
            }
        }

        /// <summary>Vẽ icon vật phẩm vào giữa ô (tự thu nhỏ nếu lớn hơn maxSize). Trả về false nếu chưa lấy được texture.</summary>
        public static bool DrawItemIcon(SpriteBatch sb, int itemType, Rectangle box, float maxSize = 38f)
        {
            if (!TryGetItemTexture(itemType, out Texture2D tex)) return false;

            Rectangle frame = (itemType < Main.itemAnimations.Length && Main.itemAnimations[itemType] != null)
                ? Main.itemAnimations[itemType].GetFrame(tex)
                : tex.Frame();

            float scale = 1f;
            if (frame.Width > maxSize || frame.Height > maxSize)
                scale = maxSize / Math.Max(frame.Width, frame.Height);

            Vector2 pos = new Vector2(box.Center.X - frame.Width * scale * 0.5f, box.Center.Y - frame.Height * scale * 0.5f);
            sb.Draw(tex, pos, frame, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            return true;
        }

        // ------------------------------------------------------------------
        // Khối cơ bản (góc vuông cắt bậc kiểu pixel)
        // ------------------------------------------------------------------
        private static void FillNotched(SpriteBatch sb, Rectangle r, Color c, int n)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            n = Math.Max(0, Math.Min(n, Math.Min(r.Width, r.Height) / 2));
            if (n == 0)
            {
                sb.Draw(Px, r, c);
                return;
            }
            sb.Draw(Px, new Rectangle(r.X + n, r.Y, r.Width - 2 * n, r.Height), c);
            sb.Draw(Px, new Rectangle(r.X, r.Y + n, n, r.Height - 2 * n), c);
            sb.Draw(Px, new Rectangle(r.Right - n, r.Y + n, n, r.Height - 2 * n), c);
        }

        public static void DrawBox(SpriteBatch sb, Rectangle r, Color fill, Color border, Color light, Color dark, int notch = 2)
        {
            if (r.Width < 6 || r.Height < 6) return;

            FillNotched(sb, r, border, notch);

            Rectangle i = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
            int nn = Math.Max(0, notch - 1);
            FillNotched(sb, i, fill, nn);

            // Viền nổi: sáng trên/trái, tối dưới/phải
            sb.Draw(Px, new Rectangle(i.X + nn, i.Y, i.Width - 2 * nn, 1), light);
            sb.Draw(Px, new Rectangle(i.X, i.Y + nn, 1, i.Height - 2 * nn), light);
            sb.Draw(Px, new Rectangle(i.X + nn, i.Bottom - 1, i.Width - 2 * nn, 1), dark);
            sb.Draw(Px, new Rectangle(i.Right - 1, i.Y + nn, 1, i.Height - 2 * nn), dark);
        }

        public static void DrawPanel(SpriteBatch sb, Rectangle r)
        {
            DrawBox(sb, r, UIColors.PanelFill, UIColors.Border, UIColors.PanelLight, UIColors.PanelDark, 3);
        }

        /// <summary>Ô lõm: dùng cho hàng, ô nhập liệu, rãnh trượt, ô vật phẩm.</summary>
        public static void DrawInset(SpriteBatch sb, Rectangle r, bool hover = false)
        {
            DrawBox(sb, r, hover ? UIColors.InsetHover : UIColors.InsetFill, UIColors.Border, UIColors.InsetDark, UIColors.InsetLight, 2);
        }

        /// <summary>Ô nhập liệu; active = đang gõ (viền vàng).</summary>
        public static void DrawField(SpriteBatch sb, Rectangle r, bool active, bool hover = false)
        {
            if (active)
                DrawBox(sb, r, UIColors.InsetHover, UIColors.GoldDark, UIColors.GoldFill, UIColors.GoldDark, 2);
            else
                DrawInset(sb, r, hover);
        }

        /// <summary>Ô vật phẩm giống ô túi đồ.</summary>
        public static void DrawSlot(SpriteBatch sb, Rectangle r, bool hover = false)
        {
            Color fill = hover ? new Color(84, 106, 190) : new Color(62, 80, 154);
            DrawBox(sb, r, fill, UIColors.Border, UIColors.InsetDark, UIColors.ButtonLight, 2);
        }

        public static void DrawButton(SpriteBatch sb, Rectangle r, bool hover, bool selected = false, bool enabled = true)
        {
            if (!enabled)
            {
                DrawBox(sb, r, UIColors.DisabledFill, UIColors.Border, UIColors.DisabledLight, UIColors.DisabledDark, 2);
                return;
            }
            if (selected)
            {
                DrawBox(sb, r, hover ? UIColors.ButtonHover : UIColors.ButtonFill, UIColors.GoldDark, UIColors.GoldLight, UIColors.GoldFill, 2);
                return;
            }
            DrawBox(sb, r, hover ? UIColors.ButtonHover : UIColors.ButtonFill, UIColors.Border, UIColors.ButtonLight, UIColors.ButtonDark, 2);
        }

        /// <summary>Nút chữ: active = kiểu vàng (đang bật / xác nhận), enabled=false = xám.</summary>
        public static void DrawLabelButton(SpriteBatch sb, Rectangle r, string label, bool hover, bool active = false, bool enabled = true, float maxScale = 0.95f)
        {
            Color textColor;
            if (!enabled)
            {
                DrawButton(sb, r, false, false, false);
                textColor = UIColors.DisabledText;
            }
            else if (active)
            {
                DrawBox(sb, r, hover ? UIColors.GoldHover : UIColors.GoldFill, UIColors.Border, UIColors.GoldLight, UIColors.GoldDark, 2);
                textColor = UIColors.TextDark;
            }
            else
            {
                DrawButton(sb, r, hover);
                textColor = UIColors.Text;
            }
            DrawTextInBox(sb, label, r, textColor, maxScale, TextAlign.Center, 8, 3);
        }

        // ------------------------------------------------------------------
        // Điều khiển
        // ------------------------------------------------------------------
        public static void DrawSwitch(SpriteBatch sb, Rectangle r, bool on, bool hover)
        {
            Color fill = on ? UIColors.OnFill : UIColors.OffFill;
            if (hover) fill = Color.Lerp(fill, Color.White, 0.12f);
            DrawBox(sb, r, fill, UIColors.Border, on ? UIColors.OnLight : UIColors.OffLight, on ? UIColors.OnDark : UIColors.OffDark, 2);
            DrawTextInBox(sb, on ? "ON" : "OFF", r, on ? UIColors.OnText : UIColors.OffText, 0.85f, TextAlign.Center, 4, 2);
        }

        public static void DrawCheckbox(SpriteBatch sb, Rectangle r, bool on, bool hover)
        {
            DrawInset(sb, r, hover);
            if (on)
            {
                float cx = r.X + r.Width * 0.5f;
                float cy = r.Y + r.Height * 0.5f;
                DrawPixelLine(sb, new Vector2(cx - 4, cy), new Vector2(cx - 1, cy + 3), UIColors.Gold, 2);
                DrawPixelLine(sb, new Vector2(cx - 1, cy + 3), new Vector2(cx + 5, cy - 4), UIColors.Gold, 2);
            }
        }

        public static void DrawSlider(SpriteBatch sb, Rectangle track, float norm, bool hover)
        {
            norm = MathHelper.Clamp(norm, 0f, 1f);
            DrawInset(sb, track);

            int fillW = (int)((track.Width - 4) * norm);
            if (fillW > 0)
                sb.Draw(Px, new Rectangle(track.X + 2, track.Y + 2, fillW, track.Height - 4), UIColors.GoldFill);

            const int thumbW = 10;
            int thumbX = track.X + (int)(norm * (track.Width - thumbW));
            Rectangle thumb = new Rectangle(thumbX, track.Y - 4, thumbW, track.Height + 8);
            DrawBox(sb, thumb, hover ? UIColors.GoldHover : UIColors.GoldFill, UIColors.Border, UIColors.GoldLight, UIColors.GoldDark, 1);
        }

        public static void DrawCloseButton(SpriteBatch sb, Rectangle r, bool hover)
        {
            DrawBox(sb, r, hover ? UIColors.CloseHover : UIColors.CloseFill, UIColors.Border, new Color(240, 140, 140), new Color(96, 20, 20), 2);
            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + r.Height * 0.5f;
            DrawPixelLine(sb, new Vector2(cx - 4, cy - 4), new Vector2(cx + 4, cy + 4), Color.White, 2);
            DrawPixelLine(sb, new Vector2(cx - 4, cy + 4), new Vector2(cx + 4, cy - 4), Color.White, 2);
        }

        // ------------------------------------------------------------------
        // Cửa sổ & khối nhóm
        // ------------------------------------------------------------------
        public static WindowLayout GetWindowLayout(Rectangle win)
        {
            WindowLayout l = new WindowLayout();
            l.Window = win;
            l.TitleBar = new Rectangle(win.X + 4, win.Y + 4, win.Width - 8, TitleH);
            l.Close = new Rectangle(l.TitleBar.Right - 6 - CloseSize, l.TitleBar.Y + (TitleH - CloseSize) / 2, CloseSize, CloseSize);
            l.DragArea = new Rectangle(l.TitleBar.X, l.TitleBar.Y, l.Close.X - l.TitleBar.X - 4, TitleH);

            int top = l.TitleBar.Bottom + Pad;
            l.Content = new Rectangle(win.X + Pad, top, win.Width - Pad * 2, win.Bottom - Pad - top);
            return l;
        }

        public static void DrawWindow(SpriteBatch sb, WindowLayout l, string title, Vector2 mouse)
        {
            DrawPanel(sb, l.Window);

            FillNotched(sb, l.TitleBar, UIColors.TitleFill, 1);
            sb.Draw(Px, new Rectangle(l.TitleBar.X, l.TitleBar.Bottom - 1, l.TitleBar.Width, 1), UIColors.Border);

            DrawTextInBox(sb, title, l.DragArea, UIColors.Gold, 1f, TextAlign.Left, 10, 4);
            DrawCloseButton(sb, l.Close, l.Close.Contains((int)mouse.X, (int)mouse.Y));
        }

        /// <summary>Khối nhóm có tiêu đề; trả về vùng nội dung bên trong (lề đều 10px).</summary>
        public static Rectangle DrawSectionBox(SpriteBatch sb, Rectangle r, string title)
        {
            DrawBox(sb, r, UIColors.SectionFill, UIColors.Border, UIColors.SectionLight, UIColors.SectionDark, 2);

            Rectangle strip = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, 24);
            FillNotched(sb, strip, UIColors.TitleFill, 1);
            sb.Draw(Px, new Rectangle(strip.X, strip.Bottom - 1, strip.Width, 1), UIColors.Border);
            DrawTextInBox(sb, title, strip, UIColors.Gold, 0.95f, TextAlign.Center, 8, 2);

            int head = 4 + 24 + 8;
            return new Rectangle(r.X + 10, r.Y + head, r.Width - 20, r.Height - head - 10);
        }

        /// <summary>Tab nhỏ treo ở mép trên màn hình: 2 góc dưới bo, 2 góc trên vuông và tràn lên khỏi màn.</summary>
        public static void DrawHangingTab(SpriteBatch sb, Rectangle r, bool hover)
        {
            const int n = 4;
            int nn = n - 1;
            Color fill = hover ? UIColors.ButtonHover : UIColors.PanelFill;

            // Viền ngoài (chỉ bo 2 góc dưới)
            sb.Draw(Px, new Rectangle(r.X, r.Y, r.Width, r.Height - n), UIColors.Border);
            sb.Draw(Px, new Rectangle(r.X + n, r.Bottom - n, r.Width - 2 * n, n), UIColors.Border);

            // Nền trong
            Rectangle i = new Rectangle(r.X + 2, r.Y, r.Width - 4, r.Height - 2);
            sb.Draw(Px, new Rectangle(i.X, i.Y, i.Width, i.Height - nn), fill);
            sb.Draw(Px, new Rectangle(i.X + nn, i.Bottom - nn, i.Width - 2 * nn, nn), fill);

            // Viền nổi
            sb.Draw(Px, new Rectangle(i.X, i.Y, 1, i.Height - nn), UIColors.PanelLight);
            sb.Draw(Px, new Rectangle(i.X + nn, i.Bottom - 1, i.Width - 2 * nn, 1), UIColors.PanelDark);
            sb.Draw(Px, new Rectangle(i.Right - 1, i.Y, 1, i.Height - nn), UIColors.PanelDark);
        }

        public static void DrawChevron(SpriteBatch sb, int cx, int cy, bool pointDown, Color color)
        {
            if (pointDown)
            {
                DrawPixelLine(sb, new Vector2(cx - 6, cy - 3), new Vector2(cx, cy + 3), color, 2);
                DrawPixelLine(sb, new Vector2(cx, cy + 3), new Vector2(cx + 6, cy - 3), color, 2);
            }
            else
            {
                DrawPixelLine(sb, new Vector2(cx - 6, cy + 3), new Vector2(cx, cy - 3), color, 2);
                DrawPixelLine(sb, new Vector2(cx, cy - 3), new Vector2(cx + 6, cy + 3), color, 2);
            }
        }

        // ------------------------------------------------------------------
        // Hình học pixel
        // ------------------------------------------------------------------
        public static void DrawDisc(SpriteBatch sb, int cx, int cy, int radius, Color color)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                int half = (int)Math.Floor(Math.Sqrt(radius * radius - dy * dy) + 0.5);
                sb.Draw(Px, new Rectangle(cx - half, cy + dy, half * 2 + 1, 1), color);
            }
        }

        public static void DrawPixelLine(SpriteBatch sb, Vector2 start, Vector2 end, Color color, int thickness)
        {
            float dx = end.X - start.X;
            float dy = end.Y - start.Y;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy))));
            int half = thickness / 2;

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                int x = (int)Math.Round(start.X + dx * t) - half;
                int y = (int)Math.Round(start.Y + dy * t) - half;
                sb.Draw(Px, new Rectangle(x, y, thickness, thickness), color);
            }
        }
    }
}