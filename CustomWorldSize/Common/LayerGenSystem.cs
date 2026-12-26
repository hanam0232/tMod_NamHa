using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace CustomWorldSize.Common
{
    // Chèn một bước ngay sau "Terrain": dời mặt đất và Rock Layer tới mốc đã chọn.
    // Các bước sinh world phía sau (hang, quặng, biome...) sẽ dùng mốc mới.
    public class LayerGenSystem : ModSystem
    {
        public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
        {
            if (!WorldSizeSettings.TerrainActive)
                return;

            int index = tasks.FindIndex(pass => pass.Name == "Terrain");
            if (index == -1)
            {
                Mod.Logger.Warn("Khong tim thay pass Terrain, bo qua chinh tang.");
                return;
            }

            tasks.Insert(index + 1, new LayerPass());
            totalWeight += 10;
        }

        private class LayerPass : GenPass
        {
            public LayerPass() : base("CustomWorldSize: Layers", 10) { }

            protected override void ApplyPass(GenerationProgress progress,
                Terraria.IO.GameConfiguration configuration)
            {
                progress.Message = "Adjusting world layers";

                // Seed "don't dig up" đảo ngược các tầng nên giữ nguyên.
                if (WorldGen.remixWorldGen)
                    return;

                int height = Main.maxTilesY;
                int surface = height * WorldSizeSettings.SurfacePercent / 100;
                int rock = height * WorldSizeSettings.RockPercent / 100;
                rock = surface + (rock - surface) / 6 * 6; // giống vanilla

                int surfaceShift = surface - (int)Main.worldSurface;
                int rockShift = rock - (int)Main.rockLayer;

                for (int x = 0; x < Main.maxTilesX; x++)
                {
                    progress.Set((double)x / Main.maxTilesX);
                    ShiftColumn(x, surfaceShift, rockShift);
                }

                Main.worldSurface = surface;
                Main.rockLayer = rock;
                GenVars.worldSurface += surfaceShift;
                GenVars.worldSurfaceHigh += surfaceShift;
                GenVars.worldSurfaceLow += surfaceShift;
                GenVars.rockLayer += rockShift;
                GenVars.rockLayerHigh += rockShift;
                GenVars.rockLayerLow += rockShift;
                GenVars.waterLine = (rock + height) / 2 + WorldGen.genRand.Next(-100, 20);
                GenVars.lavaLine = GenVars.waterLine + WorldGen.genRand.Next(50, 80);
            }

            private static void ShiftColumn(int x, int surfaceShift, int rockShift)
            {
                int height = Main.maxTilesY;
                int top = 0;
                while (top < height && !Main.tile[x, top].HasTile)
                    top++;
                int stone = top;
                while (stone < height && Main.tile[x, stone].TileType != TileID.Stone)
                    stone++;

                int newTop = Math.Clamp(top + surfaceShift, 50, height - 250);
                int newStone = Math.Clamp(stone + rockShift, newTop + 10, height - 200);

                for (int y = 0; y < height; y++)
                {
                    Tile tile = Main.tile[x, y];
                    tile.HasTile = y >= newTop;
                    if (y >= newTop)
                        tile.TileType = y < newStone ? TileID.Dirt : TileID.Stone;
                    tile.TileFrameX = -1;
                    tile.TileFrameY = -1;
                }
            }
        }
    }
}
