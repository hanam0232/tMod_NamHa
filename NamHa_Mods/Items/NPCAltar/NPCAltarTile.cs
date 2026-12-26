using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    /// <summary>Hàng Altar (3x1) nằm dưới cùng của khu 3x4. Phần Platform vô hình ở trên là NPCAltarPlatformTile.</summary>
    public class NPCAltarTile : ModTile
    {
        // Dùng chung ảnh với Item: 48x16, 3 ô ngang, mỗi ô 16x16
        public override string Texture => "NamHa_Mods/assets/Tiles/NPCAltar";

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = false;
            Main.tileLighted[Type] = true;

            TileObjectData.newTile.Width = 3;
            TileObjectData.newTile.Height = 1;
            TileObjectData.newTile.CoordinateHeights = new[] { 16 };
            TileObjectData.newTile.CoordinateWidth = 16;
            TileObjectData.newTile.CoordinatePadding = 0;
            TileObjectData.newTile.Origin = new Point16(1, 0);
            TileObjectData.newTile.UsesCustomCanPlace = true;
            TileObjectData.newTile.AnchorBottom = AnchorData.Empty;   // không cần khối đỡ, đặt lơ lửng được
            TileObjectData.addTile(Type);

            AddMapEntry(new Color(245, 195, 45), CreateMapEntryName());
            DustType = DustID.Gold;
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            if (Main.dayTime)
            {
                r = 0f;
                g = 0f;
                b = 0f;
                return;
            }

            r = 0.85f;
            g = 0.95f;
            b = 0.65f;
        }

        public override void PlaceInWorld(int i, int j, Item item)
        {
            // Tìm Altar vừa đặt rồi sinh 3 Platform vô hình cách 2 hàng phía trên
            for (int dx = -2; dx <= 2; dx++)
            {
                if (NPCAltarSystem.TryGetAltarOrigin(i + dx, j, out Point origin))
                {
                    NPCAltarSystem.PlacePlatforms(origin, true);
                    return;
                }
            }
        }

        public override void NearbyEffects(int i, int j, bool closer)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            Tile t = Main.tile[i, j];
            if ((t.TileFrameX / 16) % 3 != 0) return;   // chỉ xử lý ô trái ngoài cùng

            Point origin = new Point(i, j);
            if (NPCAltarSystem.NeedsPlatforms(origin))
                NPCAltarSystem.PlacePlatforms(origin, true);
        }

        public override void KillMultiTile(int i, int j, int frameX, int frameY)
        {
            Point origin = new Point(i - (frameX / 16) % 3, j);
            NPCAltarSystem.RemovePlatforms(origin);
            NPCAltarSystem.UnbindAltar(origin);
        }
    }
}