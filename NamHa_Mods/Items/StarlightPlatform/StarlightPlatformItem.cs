using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.StarlightPlatform
{
    public class StarlightPlatformItem : ModItem
    {
        public override string Texture => "NamHa_Mods/assets/Items/StarlightPlatformItem";

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 200;
            ItemID.Sets.ShimmerTransformToItem[Type] = ItemID.GlassPlatform;
        }

        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(ModContent.TileType<StarlightPlatformTile>());
            Item.width = 8;
            Item.height = 10;
            Item.maxStack = 9999;
            Item.value = Item.sellPrice(copper: 20);
        }

        public override void AddRecipes()
        {
            CreateRecipe(100)
                .AddIngredient(ItemID.GlassPlatform, 100)
                .AddIngredient(ItemID.UltrabrightTorch, 1)
                .AddIngredient(ItemID.FallenStar, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}