using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.SpawnShard
{
    // Nguyên liệu trung gian, chỉ dùng để chế tạo Spawn Shard
    public class BlankShard : ModItem
    {
        public override string Texture => "NamHa_Mods/assets/Items/BlankShard";

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.White;
            Item.value = Item.sellPrice(silver: 1);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Glass, 10)
                .AddIngredient(ItemID.Gel, 13)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}