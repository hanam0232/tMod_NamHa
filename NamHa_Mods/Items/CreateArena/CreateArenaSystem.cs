using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace NamHa_Mods.Items.CreateArena
{
    public class ArenaConfigData
    {
        public Point OriginTile;
        public int Length;
        public int Count;
        public int Distance;
        public bool DestroyWall;
        public int PlatformItemType;
    }

    public class CreateArenaSystem : ModSystem
    {
        public static UserInterface ArenaInterface;
        public static CreateArenaUI ArenaUI;

        private static readonly Dictionary<Point, ArenaConfigData> ArenaConfigs = new();

        public override void Load()
        {
            if (!Main.dedServ)
            {
                ArenaInterface = new UserInterface();
                ArenaUI = new CreateArenaUI();
                ArenaUI.Activate();
            }
        }

        public override void Unload()
        {
            ArenaInterface = null;
            ArenaUI = null;
            ArenaConfigs.Clear();
        }

        public static void SetArenaConfig(int originX, int originY, int length, int count, int distance, bool destroyWall, int platformItemType)
        {
            Point pt = new Point(originX, originY);
            ArenaConfigs[pt] = new ArenaConfigData
            {
                OriginTile = pt,
                Length = length,
                Count = count,
                Distance = distance,
                DestroyWall = destroyWall,
                PlatformItemType = platformItemType
            };
        }

        public static bool HasArenaConfig(int originX, int originY) => ArenaConfigs.ContainsKey(new Point(originX, originY));
        public static ArenaConfigData GetArenaConfig(int originX, int originY) => ArenaConfigs.TryGetValue(new Point(originX, originY), out var data) ? data : null;

        public static void RemoveArenaConfig(int originX, int originY, bool dropItems = false)
        {
            Point pt = new Point(originX, originY);
            if (ArenaConfigs.TryGetValue(pt, out var cfg))
            {
                if (dropItems && cfg.PlatformItemType > 0)
                {
                    int totalPlatforms = Math.Abs(cfg.Length) * cfg.Count;
                    if (totalPlatforms > 0 && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Item.NewItem(new EntitySource_TileBreak(originX, originY), originX * 16, originY * 16, 16, 16, cfg.PlatformItemType, totalPlatforms);
                    }
                }
                ArenaConfigs.Remove(pt);
            }
        }

        public static void ExecuteBuildArena(int originX, int originY)
        {
            Point pt = new Point(originX, originY);
            if (!ArenaConfigs.TryGetValue(pt, out var cfg)) return;

            int length = cfg.Length;
            int count = cfg.Count;
            int distance = cfg.Distance;
            bool destroyWall = cfg.DestroyWall;
            int platformItemType = cfg.PlatformItemType;

            int startX = length >= 0 ? originX : originX + length + 1;
            int endX = length >= 0 ? originX + length - 1 : originX;

            Item sampleItem = new Item();
            sampleItem.SetDefaults(platformItemType);
            int tileTypeToPlace = sampleItem.createTile;
            int tileStyleToPlace = sampleItem.placeStyle;

            if (tileTypeToPlace < 0) tileTypeToPlace = TileID.Platforms;

            int clearTopY = count > 0 ? originY - (distance - 1) - (count - 1) * distance : originY;
            int clearBottomY = originY;

            for (int x = startX; x <= endX; x++)
            {
                for (int y = clearTopY; y <= clearBottomY; y++)
                {
                    if (WorldGen.InWorld(x, y))
                    {
                        if (x == originX && y == originY) continue;

                        WorldGen.KillTile(x, y, fail: false, effectOnly: false, noItem: false);
                        if (destroyWall) WorldGen.KillWall(x, y, fail: false);

                        if (Main.netMode == NetmodeID.MultiplayerClient)
                        {
                            NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, x, y, 0);
                        }
                    }
                }
            }

            for (int r = 0; r < count; r++)
            {
                int rowY = originY - (distance - 1) - (r * distance);
                for (int x = startX; x <= endX; x++)
                {
                    if (WorldGen.InWorld(x, rowY))
                    {
                        WorldGen.PlaceTile(x, rowY, tileTypeToPlace, mute: true, forced: true, style: tileStyleToPlace);

                        if (Main.netMode == NetmodeID.MultiplayerClient)
                        {
                            NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 1, x, rowY, tileTypeToPlace, tileStyleToPlace);
                        }
                    }
                }
            }

            ArenaConfigs.Remove(pt);

            if (WorldGen.InWorld(originX, originY))
            {
                WorldGen.KillTile(originX, originY, fail: false, effectOnly: false, noItem: true);
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, originX, originY, 0);
                }
            }

            SoundEngine.PlaySound(SoundID.Dig, new Vector2(originX * 16, originY * 16));
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (ArenaUI != null && ArenaUI.Visible)
            {
                ArenaInterface?.Update(gameTime);
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int rulerIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Ruler"));
            if (rulerIndex == -1) rulerIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Cursor"));

            if (rulerIndex != -1)
            {
                layers.Insert(rulerIndex, new LegacyGameInterfaceLayer(
                    "NamHa_Mods: CreateArena Preview",
                    delegate
                    {
                        DrawArenaPreviews(Main.spriteBatch);
                        return true;
                    },
                    InterfaceScaleType.Game));
            }

            int mouseTextIndex = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (mouseTextIndex != -1)
            {
                layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
                    "NamHa_Mods: CreateArena Window",
                    delegate
                    {
                        if (ArenaUI != null && ArenaUI.Visible)
                        {
                            ArenaInterface.Draw(Main.spriteBatch, new GameTime());
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }

        private static void DrawArenaPreviews(SpriteBatch spriteBatch)
        {
            if (ArenaConfigs.Count == 0) return;
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            foreach (var kv in ArenaConfigs)
            {
                var cfg = kv.Value;
                int startX = cfg.Length >= 0 ? cfg.OriginTile.X : cfg.OriginTile.X + cfg.Length + 1;
                int topY = cfg.Count > 0 ? cfg.OriginTile.Y - (cfg.Distance - 1) - (cfg.Count - 1) * cfg.Distance : cfg.OriginTile.Y;

                Vector2 boxScreen = new Vector2(startX * 16, topY * 16) - Main.screenPosition;
                int boxW = Math.Abs(cfg.Length) * 16;
                int boxH = (cfg.OriginTile.Y - topY + 1) * 16;

                Rectangle fullArea = new Rectangle((int)boxScreen.X, (int)boxScreen.Y, boxW, boxH);
                spriteBatch.Draw(pixel, fullArea, new Color(40, 90, 200) * 0.08f);

                Color boxBorder = new Color(70, 140, 255) * 0.5f;
                spriteBatch.Draw(pixel, new Rectangle(fullArea.X, fullArea.Y, fullArea.Width, 1), boxBorder);
                spriteBatch.Draw(pixel, new Rectangle(fullArea.X, fullArea.Bottom - 1, fullArea.Width, 1), boxBorder);
                spriteBatch.Draw(pixel, new Rectangle(fullArea.X, fullArea.Y, 1, fullArea.Height), boxBorder);
                spriteBatch.Draw(pixel, new Rectangle(fullArea.Right - 1, fullArea.Y, 1, fullArea.Height), boxBorder);

                Color platformCol = new Color(255, 230, 80) * 0.45f;
                for (int r = 0; r < cfg.Count; r++)
                {
                    int rowY = cfg.OriginTile.Y - (cfg.Distance - 1) - (r * cfg.Distance);
                    Vector2 pScreen = new Vector2(startX * 16, rowY * 16) - Main.screenPosition;
                    spriteBatch.Draw(pixel, new Rectangle((int)pScreen.X, (int)pScreen.Y, boxW, 4), platformCol);
                }

                DrawGlow(spriteBatch, fullArea, new Color(80, 160, 255));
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