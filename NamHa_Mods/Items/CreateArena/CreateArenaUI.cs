using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;
using NamHa_Mods.Core.UI;
using NamHa_Mods.Systems.AutoFishing;

namespace NamHa_Mods.Items.CreateArena
{
    public class CreateArenaUI : UIState
    {
        public bool Visible = false;
        public static int TargetTileX = 0;
        public static int TargetTileY = 0;

        private float windowX = 640;
        private float windowY = 180;
        private const int windowW = 460;
        private const int windowH = 234;

        private bool dragging = false;
        private Vector2 dragOffset;

        private string lengthInput = "100";
        private string countInput = "3";
        private string distanceInput = "20";
        private int activeField = 0;
        private bool destroyWall = false;

        public Item StoredPlatformItem = new Item();
        private KeyboardState prevKey;

        public void Open(int tileX, int tileY)
        {
            TargetTileX = tileX;
            TargetTileY = tileY;

            var existing = CreateArenaSystem.GetArenaConfig(tileX, tileY);
            if (existing != null)
            {
                lengthInput = existing.Length.ToString();
                countInput = existing.Count.ToString();
                distanceInput = existing.Distance.ToString();
                destroyWall = existing.DestroyWall;

                StoredPlatformItem = new Item();
                StoredPlatformItem.SetDefaults(existing.PlatformItemType);
                StoredPlatformItem.stack = Math.Abs(existing.Length) * existing.Count;
            }

            Visible = true;
            CreateArenaSystem.ArenaInterface.SetState(this);
        }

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

            if (winRect.Contains((int)mouse.X, (int)mouse.Y))
            {
                Main.LocalPlayer.mouseInterface = true;
            }

            DrawHelper.DrawWindow(spriteBatch, lay, "Create Arena", mouse);

            if (lay.Close.Contains((int)mouse.X, (int)mouse.Y) && click)
            {
                ReturnPlatformToPlayer();
                Visible = false;
                activeField = 0;
                SoundEngine.PlaySound(SoundID.MenuClose);
                return;
            }

            Rectangle c = lay.Content;
            const int rowH = 38;
            const int gap = 8;
            const int leftW = 250;
            const int colGap = 10;
            const int topH = rowH * 3 + gap * 2;

            // ---- Cột trái: 3 ô nhập ----
            bool hitField = false;
            Rectangle r1 = new Rectangle(c.X, c.Y, leftW, rowH);
            Rectangle r2 = new Rectangle(c.X, r1.Bottom + gap, leftW, rowH);
            Rectangle r3 = new Rectangle(c.X, r2.Bottom + gap, leftW, rowH);
            DrawInputRow(spriteBatch, r1, "Length", lengthInput, 1, mouse, click, rClick, ref hitField);
            DrawInputRow(spriteBatch, r2, "Count", countInput, 2, mouse, click, rClick, ref hitField);
            DrawInputRow(spriteBatch, r3, "Distance", distanceInput, 3, mouse, click, rClick, ref hitField);

            // Chỉ giữ bàn phím khi chuột còn trên cửa sổ, để mở được túi đồ / rương
            if (!winRect.Contains((int)mouse.X, (int)mouse.Y)
                || Keyboard.GetState().IsKeyDown(Keys.Escape)
                || Keyboard.GetState().IsKeyDown(Keys.Tab))
                activeField = 0;

            HandleInput();

            int parsedLen = int.TryParse(lengthInput, out int lenVal) ? lenVal : 0;
            int parsedCount = int.TryParse(countInput, out int cntVal) ? cntVal : 0;
            int parsedDist = int.TryParse(distanceInput, out int distVal) ? distVal : 0;
            int requiredPlatforms = Math.Abs(parsedLen) * Math.Max(0, parsedCount);

            // ---- Cột phải: ô vật phẩm + số lượng cần + Wall ----
            Rectangle right = new Rectangle(c.X + leftW + colGap, c.Y, c.Width - leftW - colGap, topH);
            DrawHelper.DrawInset(spriteBatch, right);

            const int slotSize = 54;
            Rectangle slotRect = new Rectangle(right.X + (right.Width - slotSize) / 2, right.Y + 8, slotSize, slotSize);
            bool slotHover = slotRect.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawSlot(spriteBatch, slotRect, slotHover);

            HandleSlotInteraction(slotRect, click, rClick);

            if (StoredPlatformItem != null && !StoredPlatformItem.IsAir)
            {
                DrawHelper.DrawItemIcon(spriteBatch, StoredPlatformItem.type, slotRect, 38f);

                string stackStr = StoredPlatformItem.stack.ToString();
                Rectangle stackBox = new Rectangle(slotRect.X + 4, slotRect.Bottom - 20, slotRect.Width - 8, 16);
                DrawHelper.DrawTextInBox(spriteBatch, stackStr, stackBox, UIColors.Text, 0.75f, TextAlign.Right, 2, 0);
            }

            bool enoughStack = StoredPlatformItem != null && StoredPlatformItem.stack >= requiredPlatforms && requiredPlatforms > 0;
            Rectangle reqBox = new Rectangle(right.X, slotRect.Bottom + 4, right.Width, 22);
            DrawHelper.DrawTextInBox(spriteBatch, "x" + requiredPlatforms, reqBox, enoughStack ? Color.LimeGreen : UIColors.Gold, 1f, TextAlign.Center, 8, 2);

            Rectangle wallRow = new Rectangle(right.X + 8, right.Bottom - 8 - 24, right.Width - 16, 24);
            bool wallHover = wallRow.Contains((int)mouse.X, (int)mouse.Y);
            Rectangle box = new Rectangle(wallRow.X, wallRow.Y + (wallRow.Height - 18) / 2, 18, 18);
            DrawHelper.DrawCheckbox(spriteBatch, box, destroyWall, wallHover);
            Rectangle wallLabel = new Rectangle(box.Right + 2, wallRow.Y, wallRow.Right - box.Right - 2, wallRow.Height);
            DrawHelper.DrawTextInBox(spriteBatch, "Wall", wallLabel, wallHover ? UIColors.Text : UIColors.TextMuted, 0.95f, TextAlign.Left, 6, 2);
            if (wallHover && click)
            {
                destroyWall = !destroyWall;
                hitField = true;
                SoundEngine.PlaySound(SoundID.MenuTick);
            }

            // ---- Nút Confirm ----
            bool hasEnough = (StoredPlatformItem != null && !StoredPlatformItem.IsAir && StoredPlatformItem.stack >= requiredPlatforms && requiredPlatforms > 0 && parsedDist > 0);
            Rectangle confRect = new Rectangle(c.X, c.Bottom - 34, c.Width, 34);
            bool confHover = confRect.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawLabelButton(spriteBatch, confRect, "Confirm", confHover, hasEnough, hasEnough, 1.05f);

            if (click && !hitField && !confHover && !slotHover) activeField = 0;

            if (hasEnough && confHover && click)
            {
                int platformType = StoredPlatformItem.type;
                StoredPlatformItem.stack -= requiredPlatforms;
                if (StoredPlatformItem.stack <= 0) StoredPlatformItem.TurnToAir();

                CreateArenaSystem.SetArenaConfig(TargetTileX, TargetTileY, parsedLen, parsedCount, parsedDist, destroyWall, platformType);
                ReturnPlatformToPlayer();
                Visible = false;
                activeField = 0;
                SoundEngine.PlaySound(SoundID.Unlock);
            }
        }

        private void DrawInputRow(SpriteBatch sb, Rectangle row, string label, string value, int fieldId, Vector2 mouse, bool click, bool rClick, ref bool hitField)
        {
            bool hover = row.Contains((int)mouse.X, (int)mouse.Y);
            DrawHelper.DrawInset(sb, row, false);

            Rectangle labelBox = new Rectangle(row.X, row.Y, 84, row.Height);
            DrawHelper.DrawTextInBox(sb, label, labelBox, UIColors.Text, 0.95f, TextAlign.Left, 10, 3);

            Rectangle field = new Rectangle(labelBox.Right, row.Y + 5, row.Right - labelBox.Right - 6, row.Height - 10);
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
            if (id == 1) lengthInput = v;
            else if (id == 2) countInput = v;
            else if (id == 3) distanceInput = v;
        }

        private void HandleSlotInteraction(Rectangle slotRect, bool click, bool rClick)
        {
            Vector2 mouse = Main.MouseScreen;
            if (!slotRect.Contains((int)mouse.X, (int)mouse.Y)) return;

            Main.LocalPlayer.mouseInterface = true;
            Item mouseItem = Main.mouseItem;
            if (click)
            {
                if (mouseItem.IsAir && !StoredPlatformItem.IsAir)
                {
                    Main.mouseItem = StoredPlatformItem.Clone();
                    StoredPlatformItem.TurnToAir();
                    SoundEngine.PlaySound(SoundID.Grab);
                }
                else if (!mouseItem.IsAir && IsPlatformItem(mouseItem))
                {
                    if (StoredPlatformItem.IsAir)
                    {
                        StoredPlatformItem = mouseItem.Clone();
                        Main.mouseItem.TurnToAir();
                        SoundEngine.PlaySound(SoundID.Grab);
                    }
                    else if (StoredPlatformItem.type == mouseItem.type)
                    {
                        StoredPlatformItem.stack += mouseItem.stack;
                        Main.mouseItem.TurnToAir();
                        SoundEngine.PlaySound(SoundID.Grab);
                    }
                    else
                    {
                        Item temp = StoredPlatformItem.Clone();
                        StoredPlatformItem = mouseItem.Clone();
                        Main.mouseItem = temp;
                        SoundEngine.PlaySound(SoundID.Grab);
                    }
                }
            }
            else if (rClick && !StoredPlatformItem.IsAir)
            {
                if (mouseItem.IsAir)
                {
                    Main.mouseItem = StoredPlatformItem.Clone();
                    int take = Math.Max(1, StoredPlatformItem.stack / 2);
                    Main.mouseItem.stack = take;
                    StoredPlatformItem.stack -= take;
                    if (StoredPlatformItem.stack <= 0) StoredPlatformItem.TurnToAir();
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            }
        }

        private bool IsPlatformItem(Item item)
        {
            if (item == null || item.IsAir) return false;
            if (item.createTile < 0) return false;
            return TileID.Sets.Platforms[item.createTile] || item.Name.ToLower().Contains("platform");
        }

        private void ReturnPlatformToPlayer()
        {
            if (StoredPlatformItem != null && !StoredPlatformItem.IsAir)
            {
                FisherUtils.TryGiveItemToPlayerElseDropItem(Main.LocalPlayer, Main.LocalPlayer, StoredPlatformItem, true);
                StoredPlatformItem = new Item();
            }
        }

        private void HandleInput()
        {
            KeyboardState cur = Keyboard.GetState();
            if (activeField == 0) { prevKey = cur; return; }

            PlayerInput.WritingText = true;
            Main.instance.HandleIME();

            string current = activeField == 1 ? lengthInput : (activeField == 2 ? countInput : distanceInput);
            foreach (Keys k in cur.GetPressedKeys())
            {
                if (!prevKey.IsKeyDown(k))
                {
                    if (k >= Keys.D0 && k <= Keys.D9) current += (char)('0' + (k - Keys.D0));
                    else if (k >= Keys.NumPad0 && k <= Keys.NumPad9) current += (char)('0' + (k - Keys.NumPad0));
                    else if ((k == Keys.OemMinus || k == Keys.Subtract))
                    {
                        if (activeField == 1 && current.Length == 0) current += "-";
                    }
                    else if (k == Keys.Back && current.Length > 0)
                    {
                        current = current.Substring(0, current.Length - 1);
                    }
                }
            }

            if (activeField == 2 || activeField == 3) current = current.Replace("-", "");

            if (activeField == 1) lengthInput = current;
            else if (activeField == 2) countInput = current;
            else distanceInput = current;

            prevKey = cur;
        }
    }
}