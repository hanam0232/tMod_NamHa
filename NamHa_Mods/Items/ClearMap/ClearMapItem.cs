using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.ClearMap
{
    public class ClearMapItem : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/ClearMapItem")
            ? "NamHa_Mods/assets/Items/ClearMapItem"
            : $"Terraria/Images/Item_{ItemID.IronCrate}";

        public override void SetStaticDefaults()
        {
            // Sheet 32x272: 8 khung, mỗi khung 32x34 (2px đệm), đổi khung mỗi 7 tick
            if (ModContent.HasAsset("NamHa_Mods/assets/Items/ClearMapItem"))
            {
                Main.RegisterItemAnimation(Type, new DrawAnimationVertical(7, 8));
                ItemID.Sets.AnimatesAsSoul[Type] = true; // động cả khi rơi ngoài thế giới
            }
        }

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