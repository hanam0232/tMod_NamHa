using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.Minions
{
    /// <summary>Dòng thông tin hiển thị: "Minion: 0/14".</summary>
    public class MinionSlotsInfoDisplay : InfoDisplay
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/UI/Minion")
            ? "NamHa_Mods/assets/UI/Minion"
            : $"Terraria/Images/Item_{ItemID.BlandWhip}";

        public override bool Active()
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_Minions) return false;
            return HasSummonWeaponInStorage(Main.LocalPlayer);
        }

        internal static readonly Color ColorEmpty = new Color(255, 80, 80);
        internal static readonly Color ColorPartial = Color.White;
        internal static readonly Color ColorFull = new Color(90, 235, 90);

        public override string DisplayValue(ref Color displayColor, ref Color displayShadowColor)
        {
            Player p = Main.LocalPlayer;
            float curMinion = MinionPlayer.CountMinionSlots(p, false);

            string minionStr = (curMinion % 1f == 0f) ? ((int)curMinion).ToString() : curMinion.ToString("0.#");

            if (curMinion <= 0f)
                displayColor = ColorEmpty;
            else if (p.maxMinions > 0 && curMinion >= p.maxMinions)
                displayColor = ColorFull;
            else
                displayColor = ColorPartial;

            return $"Minion: {minionStr}/{p.maxMinions}";
        }

        private static bool HasSummonWeaponInStorage(Player player)
        {
            if (ContainsSummonWeapon(player.inventory)) return true;
            if (player.useVoidBag() && ContainsSummonWeapon(player.bank4.item)) return true;
            if (ContainsSummonWeapon(player.bank.item)) return true;
            if (ContainsSummonWeapon(player.bank2.item)) return true;
            if (ContainsSummonWeapon(player.bank3.item)) return true;
            return false;
        }

        private static bool ContainsSummonWeapon(Item[] items)
        {
            if (items == null) return false;
            for (int i = 0; i < items.Length; i++)
            {
                Item item = items[i];
                if (item == null || item.IsAir || item.shoot <= ProjectileID.None) continue;

                if (ProjectileID.Sets.IsAWhip[item.shoot]) return true;
                if (MinionPlayer.Classify(item) != SummonKind.None) return true;
            }
            return false;
        }
    }
}