using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;
using NamHa_Mods.Core.UI;

namespace NamHa_Mods.Items.ClearMap
{
    public class ClearMapUI : UIState
    {
        public bool Visible = false;
        public static int TargetTileX = 0;
        public static int TargetTileY = 0;

        private float windowX = 640;
        private float windowY = 200;
        private const int windowW = 360;
        private const int windowH = 216;

        private bool dragging = false;
        private Vector2 dragOffset;

        private string widthInput = "50";
        private string heightInput = "30";
        private int activeField = 0;
        private bool destroyWall = false;
        private KeyboardState prevKey;

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (!Visible) return;

            Vector2 mouse = Main.MouseScreen;
            bool click = Main.mouseLeft && Main.mouseLeftRelease;
            bool rClick = Main.mouseRight && Main.mouseRightRelease;

            windowX = MathHelper.Clamp(windowX, 10, Math.Max(10, Main.screenWidth - windowW - 10));
            windowY = MathHelper.Clamp(windowY, 10, Math.Max(10, Main.screenHeight - windowH - 10));

            Rectangle winRect = new Rectangle((int)windowX, (int)windowY, windowW, windowH);
            WindowLayout lay = DrawHelper.GetWindowLayout(winRect);

            if (lay.DragArea.Contains((int)mouse.X, (int)mouse.Y) && click)
            {
                dragging = true;
                dragOffset = new Vector2(mouse.X - windowX, mouse.Y - windowY);
            }
            if (!Main.mouseLeft) dragging = false;
            if (dragging)
            {
                windowX = MathHelper.Clamp(mouse.X - dragOffset.X, 10, Math.Max(10, Main.screenWidth - windowW - 10));
                windowY = MathHelper.Clamp(mouse.Y - dragOffset.Y, 10, Math.Max(10, Main.screenHeight - windowH - 10));
                winRect = new Rectangle((int)windowX, (int)windowY, windowW, windowH);
                lay = DrawHelper.GetWindowLayout(winRect);
            }

            if (winRect.Contains((int)mouse.X, (int)mouse.Y)) Main.LocalPlayer.mouseInterface = true;

            DrawHelper.DrawWindow(spriteBatch, lay, "ClearMap Destroyer", mouse);

            if (lay.Close.Contains((int)mouse.X, (int)mouse.Y) && click)
            {
                Visible = false;
                activeField = 0;
                SoundEngine.PlaySound(SoundID.MenuClose);
                return;
            }

            Rectangle c = lay.Content;
            const int rowH = 32;
            const int gap = 8;

            // Width / Height
            Rectangle wRow = new Rectangle(c.X, c.Y, c.Width, rowH);
            Rectangle hRow = new Rectangle(c.X, wRow.Bottom + gap, c.Width, rowH);

            bool hitField = false;
            DrawInputRow(spriteBatch, wRow, "Width", widthInput, 1, mouse, click, rClick, ref hitField);
            DrawInputRow(spriteBatch, hRow, "Height", heightInput, 2, mouse, click, rClick, ref hitField);

            // Wall
            Rectangle wallRow = new Rectangle(c.X, hRow.Bottom + gap, c.Width, rowH);
            bool wallHover = wallRow.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawInset(spriteBatch, wallRow, wallHover);
            Rectangle box = new Rectangle(wallRow.X + 8, wallRow.Y + (wallRow.Height - 18) / 2, 18, 18);
            DrawHelper.DrawCheckbox(spriteBatch, box, destroyWall, wallHover);
            Rectangle wallLabel = new Rectangle(box.Right + 2, wallRow.Y, wallRow.Right - box.Right - 2, wallRow.Height);
            DrawHelper.DrawTextInBox(spriteBatch, "Also destroy walls", wallLabel, UIColors.Text, 0.9f, TextAlign.Left, 8, 3);
            if (wallHover && click)
            {
                destroyWall = !destroyWall;
                hitField = true;
                SoundEngine.PlaySound(SoundID.MenuTick);
            }

            // Confirm
            Rectangle confRect = new Rectangle(c.X, c.Bottom - 34, c.Width, 34);
            bool confHover = confRect.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawLabelButton(spriteBatch, confRect, "Confirm", confHover, true, true, 1.05f);

            if (click && !hitField && !confHover) activeField = 0;

            // Chỉ giữ bàn phím khi chuột còn trên cửa sổ, để mở được túi đồ / rương
            if (!winRect.Contains((int)mouse.X, (int)mouse.Y)
                || Keyboard.GetState().IsKeyDown(Keys.Escape)
                || Keyboard.GetState().IsKeyDown(Keys.Tab))
                activeField = 0;

            HandleInput();

            if (confHover && click)
            {
                if (!int.TryParse(widthInput, out int w)) w = 50;
                if (!int.TryParse(heightInput, out int h)) h = 30;
                int startX = w >= 0 ? TargetTileX : TargetTileX + w;
                int endX = w >= 0 ? TargetTileX + w : TargetTileX;
                int startY = h >= 0 ? TargetTileY - h : TargetTileY;
                int endY = h >= 0 ? TargetTileY : TargetTileY + Math.Abs(h);

                ClearMapSystem.SetRegion(TargetTileX, TargetTileY, new Rectangle(startX, startY, endX - startX, endY - startY), destroyWall);
                Visible = false;
                activeField = 0;
                SoundEngine.PlaySound(SoundID.Unlock);
            }
        }

        private void DrawInputRow(SpriteBatch sb, Rectangle row, string label, string value, int fieldId, Vector2 mouse, bool click, bool rClick, ref bool hitField)
        {
            bool hover = row.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawInset(sb, row, false);

            Rectangle labelBox = new Rectangle(row.X, row.Y, 90, row.Height);
            DrawHelper.DrawTextInBox(sb, label, labelBox, UIColors.Text, 0.95f, TextAlign.Left, 10, 3);

            Rectangle field = new Rectangle(labelBox.Right, row.Y + 4, row.Right - labelBox.Right - 6, row.Height - 8);
            bool active = activeField == fieldId;
            DrawHelper.DrawField(sb, field, active, hover);

            if (hover)
            {
                if (rClick) { SetField(fieldId, ""); activeField = fieldId; hitField = true; }
                if (click) { activeField = fieldId; hitField = true; }
            }

            string shown = value + (active && ((Main.GameUpdateCount / 30) % 2 == 0) ? "|" : "");
            DrawHelper.DrawTextInBox(sb, shown, field, UIColors.Gold, 0.95f, TextAlign.Left, 8, 2);
        }

        private void SetField(int id, string v)
        {
            if (id == 1) widthInput = v; else if (id == 2) heightInput = v;
        }

        private void HandleInput()
        {
            KeyboardState cur = Keyboard.GetState();
            if (activeField == 0) { prevKey = cur; return; }

            PlayerInput.WritingText = true;
            Main.instance.HandleIME();

            string current = activeField == 1 ? widthInput : heightInput;
            foreach (Keys k in cur.GetPressedKeys())
            {
                if (!prevKey.IsKeyDown(k))
                {
                    if (k >= Keys.D0 && k <= Keys.D9) current += (char)('0' + (k - Keys.D0));
                    else if (k >= Keys.NumPad0 && k <= Keys.NumPad9) current += (char)('0' + (k - Keys.NumPad0));
                    else if ((k == Keys.OemMinus || k == Keys.Subtract) && current.Length == 0) current += "-";
                    else if (k == Keys.Back && current.Length > 0) current = current.Substring(0, current.Length - 1);
                }
            }
            if (activeField == 1) widthInput = current; else heightInput = current;
            prevKey = cur;
        }
    }
}