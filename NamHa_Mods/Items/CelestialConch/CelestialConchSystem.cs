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
    /// Dùng khi chuột phải trong Underworld: dịch chuyển sang nửa bên kia của map,
    /// cách mép map ngẫu nhiên 50 -> 200 ô, chỉ tới chỗ đứng an toàn.
    /// </summary>
    public class CelestialConchSystem : ModSystem
    {
        // Khoảng cách tới mép map (đơn vị: ô)
        private const int MinEdgeDistance = 50;
        private const int MaxEdgeDistance = 200;

        // Nếu 50-200 toàn dung nham thì nới dần vào trong, mỗi lần thêm 200 ô
        private const int FallbackEdgeDistance = 600;

        // Vùng trống bắt buộc quanh người chơi (người chơi 2x3, vùng an toàn 4x5)
        private const int SafeWidth = 4;
        private const int SafeHeight = 5;

        // Style hiệu ứng của Demon Conch
        private static readonly int DemonConchStyle =
            typeof(TeleportationStyleID).GetField("DemonConch", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() is int v ? v : 0;

        public static bool TryTeleportInUnderworld(Player player)
        {
            bool onLeftHalf = player.Center.X / 16f < Main.maxTilesX / 2f;

            if (!TryFindSpot(onLeftHalf, out Point spot)) return false;

            SoundStyle? useSound = ContentSamples.ItemsByType[ItemID.DemonConch].UseSound;
            if (useSound.HasValue)
                SoundEngine.PlaySound(useSound.Value, player.Center);

            // spot = (cột trái của vùng an toàn, hàng mặt đất); người chơi đứng ở giữa vùng
            Vector2 pos = new Vector2(
                (spot.X + SafeWidth / 2f) * 16f - player.width / 2f,
                spot.Y * 16f - player.height);

            player.Teleport(pos, DemonConchStyle);
            player.velocity = Vector2.Zero;
            player.fallStart = (int)(player.position.Y / 16f);
            return true;
        }

        private static bool TryFindSpot(bool toRightSide, out Point spot)
        {
            int near = MinEdgeDistance;

            // Ưu tiên 50-200, sau đó 200-400, 400-600
            for (int far = MaxEdgeDistance; far <= FallbackEdgeDistance; far += 200)
            {
                List<Point> spots = CollectSpots(toRightSide, near, far);
                if (spots.Count > 0)
                {
                    spot = spots[Main.rand.Next(spots.Count)];
                    return true;
                }
                near = far;
            }

            spot = Point.Zero;
            return false;
        }

        private static List<Point> CollectSpots(bool toRightSide, int near, int far)
        {
            var spots = new List<Point>();
            int yMin = Main.UnderworldLayer + SafeHeight;
            int yMax = Main.maxTilesY - 45;

            // distance = khoảng cách từ mép map tới cạnh gần nhất của vùng an toàn
            for (int distance = near; distance <= far - SafeWidth; distance++)
            {
                int x = toRightSide ? Main.maxTilesX - distance - SafeWidth : distance;

                for (int floorY = yMin; floorY < yMax; floorY++)
                {
                    if (IsSafeSpot(x, floorY))
                        spots.Add(new Point(x, floorY));
                }
            }
            return spots;
        }

        /// <summary>
        /// Hàng floorY phải đứng được trên cả 4 cột; vùng 4x5 phía trên không có khối đặc và chất lỏng.
        /// </summary>
        private static bool IsSafeSpot(int x, int floorY)
        {
            for (int tx = x; tx < x + SafeWidth; tx++)
            {
                if (!WorldGen.InWorld(tx, floorY, 10)) return false;
                if (!IsSafeFloor(tx, floorY)) return false;

                for (int ty = floorY - SafeHeight; ty < floorY; ty++)
                {
                    Tile tile = Main.tile[tx, ty];
                    if (tile.LiquidAmount > 0) return false;
                    if (tile.HasUnactuatedTile && (Main.tileSolid[tile.TileType] || IsHarmful(tile.TileType))) return false;
                }
            }
            return true;
        }

        private static bool IsSafeFloor(int x, int y)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasUnactuatedTile || IsHarmful(tile.TileType)) return false;
            if (WorldGen.SolidTile(x, y)) return true;

            // Cầu Platform cũng đứng được
            return TileID.Sets.Platforms[tile.TileType] && !tile.IsHalfBlock && tile.Slope == SlopeType.Solid;
        }

        private static bool IsHarmful(int type)
        {
            return TileID.Sets.TouchDamageHot[type] || TileID.Sets.TouchDamageImmediate[type] > 0;
        }
    }
}