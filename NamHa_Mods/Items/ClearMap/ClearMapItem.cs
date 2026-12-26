using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.ClearMap
{
    public class ClearMapItem : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/ClearMapItem")
            ? "NamHa_Mods/assets/Items/ClearMapItem"
            : $"Terraria/Images/Item_{ItemID.IronCrate}";

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.maxStack = 9999;
            Item.useTurn = true;
            Item.autoReuse = true;
            Item.useAnimation = 15;
            Item.useTime = 10;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.consumable = true;
            Item.createTile = ModContent.TileType<ClearMapTile>();
            Item.value = Item.buyPrice(silver: 50);
            Item.rare = ItemRarityID.Green;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Dynamite, 100)
                .AddRecipeGroup(RecipeGroupID.IronBar, 10)
                .AddIngredient(ItemID.Emerald, 1)
                .AddRecipeGroup(RecipeGroupID.Wood, 100)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}