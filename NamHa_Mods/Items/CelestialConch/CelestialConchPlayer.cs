using Terraria.ModLoader;

namespace NamHa_Mods.Items.CelestialConch
{
    public class CelestialConchPlayer : ModPlayer
    {
        /// <summary>Số tick còn lại trước khi được dịch chuyển tiếp (120 tick = 2 giây).</summary>
        public int Cooldown;

        public override void PostUpdate()
        {
            if (Cooldown > 0) Cooldown--;
        }
    }
}