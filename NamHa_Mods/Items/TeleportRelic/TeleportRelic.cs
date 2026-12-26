using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.TeleportRelic
{
    [LegacyName("TeleportRelicBlue", "TeleportRelicGreen")]
    public class TeleportRelic : ModItem
    {
        public override string Texture => "NamHa_Mods/assets/Items/TeleportRelic";

        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(5, 60));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.holdStyle = ItemHoldStyleID.HoldUp;
            Item.value = Item.sellPrice(gold: 2);
            Item.rare = ItemRarityID.LightRed;
        }

        public override void AddRecipes()
        {
            foreach (int bar in new[] { ItemID.GoldBar, ItemID.PlatinumBar })
            {
                CreateRecipe()
                    .AddIngredient(bar, 10)
                    .AddIngredient(ItemID.PotionOfReturn, 5)
                    .AddIngredient(ItemID.WormholePotion, 5)
                    .AddIngredient(ItemID.RecallPotion, 5)
                    .AddIngredient(ItemID.LifeCrystal)
                    .AddIngredient(ItemID.SandBlock, 20)
                    .AddIngredient(ItemID.Glass, 50)
                    .AddIngredient(ItemID.Wood, 5)
                    .AddTile(TileID.Anvils)
                    .Register();
            }
        }
    }
}