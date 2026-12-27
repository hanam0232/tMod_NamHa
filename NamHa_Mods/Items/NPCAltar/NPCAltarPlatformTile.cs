using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    /// <summary>Bờ đỡ vô hình ngay dưới Altar: mặt trên trùng đáy Altar nên người chơi đứng được như trên mặt đất.</summary>
    public class NPCAltarPlatformTile : ModTile
    {
        // Không vẽ gì, chỉ cần một đường dẫn ảnh hợp lệ
        public override string Texture => "NamHa_Mods/assets/Tiles/NPCAltarTile";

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

        // Chỉ bị phá khi Altar bị phá (hoặc khi không còn Altar bên trên)
        public override bool CanKillTile(int i, int j, ref bool blockDamaged)
        {
            return NPCAltarSystem.AllowSupportKill || !NPCAltarSystem.HasAltarAbove(i, j);
        }

        public override bool CanExplode(int i, int j) => false;

        public override bool CanDrop(int i, int j) => false;

        // Tự dọn ô mồ côi (ví dụ platform trên đỉnh của bản cũ)
        public override void NearbyEffects(int i, int j, bool closer)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient && !NPCAltarSystem.HasAltarAbove(i, j))
                WorldGen.KillTile(i, j, false, false, true);
        }
    }
}
