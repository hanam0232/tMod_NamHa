using System;

namespace CustomWorldSize.Common
{
    // Lựa chọn trong menu Create World. Chỉ tồn tại trong phiên chơi hiện tại;
    // world đã tạo tự lưu kích thước và các mốc tầng trong file .wld của nó.
    public static class WorldSizeSettings
    {
        // Một "section" của game là 200x150 ô (dùng cho đồng bộ multiplayer),
        // nên kích thước luôn là bội số của hai giá trị này.
        public const int WidthStep = 200;
        public const int HeightStep = 150;
        public const int MinWidth = 4200, MaxWidth = 16800;
        public const int MinHeight = 1200, MaxHeight = 4800;

        public const int MinSurface = 20, MaxSurface = 40;
        public const int MinRockGap = 8, MaxRock = 60;

        public static bool CustomSelected;          // Nút Custom đang được chọn
        public static bool CustomTerrain;           // Tự đặt mốc Surface / Rock Layer
        public static int Width { get; private set; } = 8400;
        public static int Height { get; private set; } = 2400;
        public static int SurfacePercent { get; private set; } = 25;
        public static int RockPercent { get; private set; } = 40;

        // Có hiệu lực cho đúng lần sinh world đang chạy.
        public static bool PendingSize;
        public static bool TerrainActive;

        public static void SetWidth(int value) =>
            Width = Math.Clamp(value, MinWidth, MaxWidth) / WidthStep * WidthStep;

        public static void SetHeight(int value) =>
            Height = Math.Clamp(value, MinHeight, MaxHeight) / HeightStep * HeightStep;

        public static void SetSurface(int value)
        {
            SurfacePercent = Math.Clamp(value, MinSurface, MaxSurface);
            SetRock(RockPercent);
        }

        public static void SetRock(int value) =>
            RockPercent = Math.Clamp(value, SurfacePercent + MinRockGap, MaxRock);

        public static void ResetDefaults()
        {
            Width = 8400;
            Height = 2400;
            SurfacePercent = 25;
            RockPercent = 40;
            CustomTerrain = false;
        }

        public static bool ExceedsVanilla => Width > 8400 || Height > 2400;
    }
}
