using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.CelestialConch
{
    /// <summary>
    /// Chuột phải: ngoài Underworld thì tới khu giữa Underworld; đang ở Underworld thì sang
    /// nửa bên kia của map. Chỉ cần có khối hoặc platform và đủ chỗ cho người chơi là dịch chuyển.
    /// </summary>
    public class CelestialConchSystem : ModSystem
    {
        // Khi đang ở Underworld: khoảng cách tới mép map (đơn vị: ô), nới dần nếu không có chỗ
        private const int MinEdgeDistance = 50;
        private const int MaxEdgeDistance = 200;
        private const int FallbackEdgeDistance = 600;

        // Chỗ người chơi cần: rộng 2 ô, cao 3 ô
        private const int BodyWidth = 2;
        private const int BodyHeight = 3;

        // Style hiệu ứng của Demon Conch
        private static readonly int DemonConchStyle =
            typeof(TeleportationStyleID).GetField("DemonConch", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() is int v ? v : 0;

        public static bool TryTeleportToUnderworld(Player player)
        {
            Point spot;
            bool found = player.ZoneUnderworldHeight
                ? TryFindOtherSide(player.Center.X / 16f < Main.maxTilesX / 2f, out spot)
                : TryFindCenter(out spot);

            if (!found) return false;

            SoundStyle? useSound = ContentSamples.ItemsByType[ItemID.DemonConch].UseSound;
            if (useSound.HasValue)
                SoundEngine.PlaySound(useSound.Value, player.Center);

            // spot = (cột trái, hàng mặt đất)
            Vector2 pos = new Vector2(
                (spot.X + BodyWidth / 2f) * 16f - player.width / 2f,
                spot.Y * 16f - player.height);

            player.Teleport(pos, DemonConchStyle);
            player.velocity = Vector2.Zero;
            player.fallStart = (int)(player.position.Y / 16f);

            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, player.whoAmI, pos.X, pos.Y, DemonConchStyle);

            return true;
        }

        private static bool TryFindCenter(out Point spot)
        {
            int center = Main.maxTilesX / 2;
            int limit = Main.maxTilesX / 2 - 45;

            // Tìm quanh giữa map trước, không có thì mở rộng dần ra cả Underworld
            for (int half = 100; ; half += 200)
            {
                int range = System.Math.Min(half, limit);
                if (TryPickSpot(center - range, center + range, out spot)) return true;
                if (range == limit) return false;
            }
        }

        private static bool TryFindOtherSide(bool toRightSide, out Point spot)
        {
            int near = MinEdgeDistance;

            for (int far = MaxEdgeDistance; far <= FallbackEdgeDistance; far += 200)
            {
                int from = toRightSide ? Main.maxTilesX - far : near;
                int to = toRightSide ? Main.maxTilesX - near : far;

                if (TryPickSpot(from, to - BodyWidth, out spot)) return true;
                near = far;
            }

            spot = Point.Zero;
            return false;
        }

        private static bool TryPickSpot(int fromX, int toX, out Point spot)
        {
            var spots = new List<Point>();
            var hotSpots = new List<Point>();   // nền gây bỏng (vd. Hellstone): chỉ dùng khi không còn chỗ khác

            for (int x = fromX; x <= toX; x++)
            {
                for (int floorY = Main.UnderworldLayer + BodyHeight; floorY < Main.maxTilesY - 12; floorY++)
                {
                    if (CanStand(x, floorY, out bool hot))
                        (hot ? hotSpots : spots).Add(new Point(x, floorY));
                }
            }

            List<Point> pool = spots.Count > 0 ? spots : hotSpots;
            spot = pool.Count > 0 ? pool[Main.rand.Next(pool.Count)] : Point.Zero;
            return pool.Count > 0;
        }

        /// <summary>
        /// Hàng floorY có khối hoặc platform dưới chân; vùng 2x3 phía trên không kẹt khối và không có dung nham.
        /// </summary>
        private static bool CanStand(int x, int floorY, out bool hot)
        {
            hot = false;
            bool hasFloor = false;

            for (int tx = x; tx < x + BodyWidth; tx++)
            {
                if (!WorldGen.InWorld(tx, floorY, 10)) return false;

                Tile floor = Main.tile[tx, floorY];
                // tileSolid đã bao gồm cả platform
                if (floor.HasUnactuatedTile && Main.tileSolid[floor.TileType])
                {
                    hasFloor = true;
                    hot |= IsHarmful(floor.TileType);
                }

                for (int ty = floorY - BodyHeight; ty < floorY; ty++)
                {
                    Tile tile = Main.tile[tx, ty];
                    if (tile.LiquidAmount > 0 && tile.LiquidType == LiquidID.Lava) return false;
                    if (tile.HasUnactuatedTile && Main.tileSolid[tile.TileType] && !TileID.Sets.Platforms[tile.TileType])
                        return false;
                }
            }
            return hasFloor;
        }

        private static bool IsHarmful(int type)
        {
            return TileID.Sets.TouchDamageHot[type] || TileID.Sets.TouchDamageImmediate[type] > 0;
        }
    }
}