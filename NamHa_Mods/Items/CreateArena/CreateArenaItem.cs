using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.CreateArena
{
    public class CreateArenaItem : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/CreateArenaItem")
            ? "NamHa_Mods/assets/Items/CreateArenaItem"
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
            Item.createTile = ModContent.TileType<CreateArenaTile>();
            Item.value = Item.buyPrice(silver: 50);
            Item.rare = ItemRarityID.Green;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.WoodPlatform, 100)
                .AddRecipeGroup(RecipeGroupID.IronBar, 10)
                .AddIngredient(ItemID.Sapphire, 1)
                .AddIngredient(ItemID.FallenStar, 1)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}