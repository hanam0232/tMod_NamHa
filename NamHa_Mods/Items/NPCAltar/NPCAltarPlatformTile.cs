using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    /// <summary>Platform vô hình ở hàng trên cùng của khu 3x4: đứng được, đặt khối lên được, gắn cờ NPC được.</summary>
    public class NPCAltarPlatformTile : ModTile
    {
        // Không vẽ gì, chỉ cần một đường dẫn ảnh hợp lệ
        public override string Texture => "NamHa_Mods/assets/Tiles/NPCAltar";

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileSolidTop[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileTable[Type] = true;
            Main.tileLavaDeath[Type] = false;
            Main.tileBlockLight[Type] = false;

            TileID.Sets.Platforms[Type] = true;
            TileID.Sets.DisableSmartCursor[Type] = true;
        }

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) => false;

        public override bool CreateDust(int i, int j, ref int type) => false;

        // Chỉ bị phá khi Altar bị phá (hoặc khi không còn Altar bên dưới)
        public override bool CanKillTile(int i, int j, ref bool blockDamaged)
        {
            return NPCAltarSystem.AllowPlatformKill || !NPCAltarSystem.HasAltarBelowPlatform(i, j);
        }
    }
}