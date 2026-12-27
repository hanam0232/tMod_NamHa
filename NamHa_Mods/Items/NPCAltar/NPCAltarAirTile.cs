using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    /// <summary>Ô không khí bị khóa phía trên Altar: đi xuyên qua được nhưng không đặt khối khác vào được.</summary>
    public class NPCAltarAirTile : ModTile
    {
        public override string Texture => "NamHa_Mods/assets/Tiles/NPCAltarTile";

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = false;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = false;
            Main.tileWaterDeath[Type] = false;
            TileID.Sets.DisableSmartCursor[Type] = true;
            HitSound = null;
        }

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch) => false;

        public override bool CreateDust(int i, int j, ref int type) => false;

        public override bool CanKillTile(int i, int j, ref bool blockDamaged)
        {
            return NPCAltarSystem.AllowSupportKill || !NPCAltarSystem.HasAltarBelow(i, j);
        }

        public override bool CanExplode(int i, int j) => false;

        public override bool CanDrop(int i, int j) => false;

        public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => false;
    }
}
