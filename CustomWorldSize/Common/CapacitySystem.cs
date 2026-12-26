using System;
using System.Reflection;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Map;
using Terraria.ModLoader;

namespace CustomWorldSize.Common
{
    // Game chỉ cấp phát mảng tile, minimap... một lần cho tối đa 8400x2400.
    // clearWorld() luôn chạy sau khi đã biết kích thước world (khi tạo mới,
    // khi tải file và khi client vào server), nên nới các mảng ở đây.
    public class CapacitySystem : ModSystem
    {
        public override void Load() => On_WorldGen.clearWorld += ClearWorldHook;

        private static void ClearWorldHook(On_WorldGen.orig_clearWorld orig)
        {
            if (WorldSizeSettings.PendingSize)
            {
                // Vanilla vừa gán 4200/6400/8400; ghi đè trước khi sinh world.
                WorldSizeSettings.PendingSize = false;
                Main.maxTilesX = WorldSizeSettings.Width;
                Main.maxTilesY = WorldSizeSettings.Height;
                Main.ActiveWorldFileData.SetWorldSize(Main.maxTilesX, Main.maxTilesY);
            }

            EnsureCapacity(Main.maxTilesX, Main.maxTilesY);
            orig();
        }

        private static void EnsureCapacity(int width, int height)
        {
            if (width + 1 > Main.tile.Width || height + 1 > Main.tile.Height)
            {
                ushort w = (ushort)Math.Max(width + 1, Main.tile.Width);
                ushort h = (ushort)Math.Max(height + 1, Main.tile.Height);

                // Constructor của Tilemap là internal; nó cấp phát lại toàn bộ TileData.
                Main.tile = (Tilemap)Activator.CreateInstance(
                    typeof(Tilemap), BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new object[] { w, h }, null);
            }

            int sectionsX = (width - 1) / 200 + 1;
            int sectionsY = (height - 1) / 150 + 1;
            foreach (RemoteClient client in Netplay.Clients)
            {
                if (client != null && (client.TileSections.GetLength(0) < sectionsX ||
                                       client.TileSections.GetLength(1) < sectionsY))
                    client.TileSections = new bool[sectionsX, sectionsY];
            }

            if (Main.dedServ)
                return;

            if (Main.Map == null || width > Main.Map.MaxWidth || height > Main.Map.MaxHeight)
            {
                Main.Map = new WorldMap(
                    Math.Max(width + 1, Main.Map?.MaxWidth ?? 0),
                    Math.Max(height + 1, Main.Map?.MaxHeight ?? 0));
            }

            GrowMapTextures(width, height);
        }

        // Minimap được chia thành các texture 2000x1800. Texture cuối mỗi chiều
        // chỉ rộng 400 / cao 600, nên số texture phải tính theo đúng quy tắc đó.
        private static void GrowMapTextures(int width, int height)
        {
            int oldX = Main.mapTargetX;
            int oldY = Main.mapTargetY;
            int newX = Math.Max(oldX, (width - 400 + 1999) / 2000 + 1);
            int newY = Math.Max(oldY, (height - 600 + 1799) / 1800 + 1);
            if ((newX == oldX && newY == oldY) || Main.instance == null)
                return;

            var targets = new RenderTarget2D[newX, newY]; // null = game sẽ tự tạo
            Main.instance.mapTarget = targets;
            Main.initMap = new bool[newX, newY];
            Main.mapWasContentLost = new bool[newX, newY];
            Main.mapTargetX = newX;
            Main.mapTargetY = newY;
        }
    }
}
