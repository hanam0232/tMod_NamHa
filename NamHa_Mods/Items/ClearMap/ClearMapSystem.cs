using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace NamHa_Mods.Items.ClearMap
{
    public class ClearMapRegion
    {
        public Point OriginTile;
        public Rectangle TileRect;
        public bool DestroyWall;
    }

    public class ClearMapSystem : ModSystem
    {
        public static UserInterface BoxInterface;
        public static ClearMapUI BoxUI;

        private static readonly Dictionary<Point, ClearMapRegion> Regions = new();

        public override void Load()
        {
            if (!Main.dedServ)
            {
                BoxInterface = new UserInterface();
                BoxUI = new ClearMapUI();
                BoxUI.Activate();
            }
        }

        public override void Unload()
        {
            BoxInterface = null;
            BoxUI = null;
            Regions.Clear();
        }

        public static void SetRegion(int originX, int originY, Rectangle tileRect, bool destroyWall)
        {
            Point pt = new Point(originX, originY);
            Regions[pt] = new ClearMapRegion { OriginTile = pt, TileRect = tileRect, DestroyWall = destroyWall };
        }

        public static bool HasRegion(int originX, int originY) => Regions.ContainsKey(new Point(originX, originY));
        public static void RemoveRegion(int originX, int originY) => Regions.Remove(new Point(originX, originY));

        public static void ExecuteClear(int originX, int originY)
        {
            Point pt = new Point(originX, originY);
            if (!Regions.TryGetValue(pt, out var reg)) return;

            Rectangle r = reg.TileRect;
            for (int x = r.Left; x <= r.Right; x++)
            {
                for (int y = r.Top; y <= r.Bottom; y++)
                {
                    if (WorldGen.InWorld(x, y))
                    {
                        if (x == originX && y == originY) continue;
                        WorldGen.KillTile(x, y, fail: false, effectOnly: false, noItem: false);
                        if (reg.DestroyWall) WorldGen.KillWall(x, y, fail: false);

                        if (Main.netMode == NetmodeID.MultiplayerClient)
                        {
                            NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, x, y, 0);
                        }
                    }
                }
            }

            if (WorldGen.InWorld(originX, originY))
            {
                WorldGen.KillTile(originX, originY, fail: false, effectOnly: false, noItem: true);
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, originX, originY, 0);
                }
            }

            Regions.Remove(pt);
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (BoxUI != null && BoxUI.Visible)
            {
                BoxInterface?.Update(gameTime);
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int rulerIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Ruler"));
            if (rulerIndex == -1) rulerIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Cursor"));

            if (rulerIndex != -1)
            {
                layers.Insert(rulerIndex, new LegacyGameInterfaceLayer(
                    "NamHa_Mods: ClearMap Preview",
                    delegate
                    {
                        DrawRegions(Main.spriteBatch);
                        return true;
                    },
                    InterfaceScaleType.Game));
            }

            int mouseTextIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "NamHa_Mods: ClearMap Window",
                    delegate
                    {
                        if (BoxUI != null && BoxUI.Visible)
                        {
                            BoxInterface.Draw(Main.spriteBatch, new GameTime());
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        private static void DrawRegions(SpriteBatch spriteBatch)
        {
            if (Regions.Count == 0) return;
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            foreach (var kv in Regions)
            {
                Rectangle r = kv.Value.TileRect;
                Vector2 screenPos = new Vector2(r.Left * 16, r.Top * 16) - Main.screenPosition;
                int screenW = (r.Width + 1) * 16;
                int screenH = (r.Height + 1) * 16;

                Rectangle screenRect = new Rectangle((int)screenPos.X, (int)screenPos.Y, screenW, screenH);
                spriteBatch.Draw(pixel, screenRect, new Color(75, 160, 85) * 0.08f);

                Color border = new Color(130, 210, 80) * 0.5f;
                spriteBatch.Draw(pixel, new Rectangle(screenRect.X, screenRect.Y, screenW, 1), border);
                spriteBatch.Draw(pixel, new Rectangle(screenRect.X, screenRect.Bottom - 1, screenW, 1), border);
                spriteBatch.Draw(pixel, new Rectangle(screenRect.X, screenRect.Y, 1, screenH), border);
                spriteBatch.Draw(pixel, new Rectangle(screenRect.Right - 1, screenRect.Y, 1, screenH), border);

                DrawGlow(spriteBatch, screenRect, new Color(80, 255, 140));
            }
        }

        private static void DrawGlow(SpriteBatch sb, Rectangle r, Color baseColor)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            float pulse = 0.75f + 0.25f * System.MathF.Sin(Main.GlobalTimeWrappedHourly * 3f);

            for (int k = 1; k <= 6; k++)   // 6 = độ rộng quầng sáng
            {
                Color c = baseColor * (0.35f * pulse * (1f - k / 7f));
                c.A = 0;                   // A = 0 tạo hiệu ứng cộng sáng
                sb.Draw(pixel, new Rectangle(r.X - k, r.Y - k, r.Width + 2 * k, 1), c);
                sb.Draw(pixel, new Rectangle(r.X - k, r.Bottom + k - 1, r.Width + 2 * k, 1), c);
                sb.Draw(pixel, new Rectangle(r.X - k, r.Y - k + 1, 1, r.Height + 2 * k - 2), c);
                sb.Draw(pixel, new Rectangle(r.Right + k - 1, r.Y - k + 1, 1, r.Height + 2 * k - 2), c);
            }
        }
    }
}