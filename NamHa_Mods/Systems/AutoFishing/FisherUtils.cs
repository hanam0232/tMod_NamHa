using Terraria;
using Terraria.DataStructures;

namespace NamHa_Mods.Systems.AutoFishing
{
    public static class FisherUtils
    {
        public static void TryGiveItemToPlayerElseDropItem(Entity source, Player player, Item item, bool newAndShiny = true)
        {
            item.newAndShiny = newAndShiny;
            Item overflow = player.GetItem(player.whoAmI, item, default);
            if (overflow.stack > 0)
            {
                player.QuickSpawnItem(new EntitySource_OverfullInventory(player, "NamHa_AutoFisher"), overflow.type, overflow.stack);
            }
            else
            {
                item.position = source.Center;
                item.active = true;
                PopupText.NewText(PopupTextContext.RegularItemPickup, item, 0);
            }
        }

        public static Item FindBait(Player player)
        {
            foreach (var item in player.inventory) if (item.bait > 0) return item;
            if (player.useVoidBag())
            {
                foreach (var item in player.bank4.item) if (item.bait > 0) return item;
            }
            foreach (var item in player.bank.item) if (item.bait > 0) return item;
            foreach (var item in player.bank2.item) if (item.bait > 0) return item;
            foreach (var item in player.bank3.item) if (item.bait > 0) return item;
            return null;
        }
    }
}