using Terraria;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.NoBuff
{
    public class AllBuffs : ModBuff
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/UI/AllBuffs")
            ? "NamHa_Mods/assets/UI/AllBuffs"
            : "Terraria/Images/Buff_1";

        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
            Main.persistentBuff[Type] = true;
            Main.debuff[Type] = false;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.buffTime[buffIndex] = 18000;
        }

        public override bool RightClick(int buffIndex)
        {
            var buffPlayer = Main.LocalPlayer.GetModPlayer<BuffTogglePlayer>();
            buffPlayer.ToggleShowBuffs();
            return false;
        }
    }
}