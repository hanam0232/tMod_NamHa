using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.SpawnShard
{
    // Nguyên liệu trung gian
    public class BlankShard : ModItem
    {
        public override string Texture => "NamHa_Mods/assets/Items/BlankShard";

        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(6, 96));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 36;
            Item.height = 36;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.White;
            Item.value = Item.sellPrice(silver: 1);
        }

        public override void AddRecipes()
        {
          CreateRecipe()
            .AddIngredient(ItemID.WaterBucket, 1)
            .AddIngredient(ItemID.LavaBucket, 1)
            .AddIngredient(ItemID.FallenStar, 3)
            .AddIngredient(ItemID.SandBlock, 10)
            .AddIngredient(ItemID.Glass, 13)
            .AddTile(TileID.Furnaces)
            .Register();
        }
    }
}