using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    /// <summary>Hàng Altar 3x1. Phía trên là NPCAltarAirTile (khóa 3x2), phía dưới là NPCAltarPlatformTile (bờ đỡ).</summary>
    public class NPCAltarTile : ModTile
    {
        // Sheet 48x1920: 120 khung xếp dọc, mỗi khung 48x16
        public override string Texture => "NamHa_Mods/assets/Tiles/NPCAltarTile";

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

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Texture2D texture = Terraria.GameContent.TextureAssets.Tile[Type].Value;
            Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange, Main.offScreenRange);
            Vector2 position = new Vector2(i * 16, j * 16) - Main.screenPosition + zero;

            int frame = (int)(Main.GameUpdateCount / 5 % 120);
            Rectangle source = new Rectangle(Main.tile[i, j].TileFrameX, frame * 16, 16, 16);

            spriteBatch.Draw(texture, position, source, Lighting.GetColor(i, j));
            return false;
        }

        public override void PlaceInWorld(int i, int j, Item item)
        {
            // Tìm Altar vừa đặt rồi sinh ô khóa phía trên và bờ đỡ phía dưới
            for (int dx = -2; dx <= 2; dx++)
            {
                if (NPCAltarSystem.TryGetAltarOrigin(i + dx, j, out Point origin))
                {
                    NPCAltarSystem.PlaceSupport(origin, true);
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
            if (NPCAltarSystem.NeedsSupport(origin))
                NPCAltarSystem.PlaceSupport(origin, true);
        }

        public override void KillMultiTile(int i, int j, int frameX, int frameY)
        {
            Point origin = new Point(i - (frameX / 16) % 3, j);
            NPCAltarSystem.RemoveSupport(origin);
            NPCAltarSystem.UnbindAltar(origin);
        }
    }
}
