using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    public class NPCAltarItem : ModItem
    {
        // Tile dùng chung ảnh với Item (48x16 = 3 ô x 1 ô)
        public override string Texture => "NamHa_Mods/assets/Tiles/NPCAltar";

        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(ModContent.TileType<NPCAltarTile>());
            Item.width = 48;
            Item.height = 16;
            Item.maxStack = 9999;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.buyPrice(gold: 1);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return true;

            // Altar chiếm khu 3x4: hàng dưới cùng là Altar, 2 hàng trống, hàng trên cùng là Platform vô hình.
            // Con trỏ nằm ở ô giữa của hàng Altar (Origin = 1,0).
            return NPCAltarSystem.IsPlacementAreaClear(Player.tileTargetX - 1, Player.tileTargetY);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddRecipeGroup(RecipeGroupID.IronBar, 6)
                .AddIngredient(ItemID.Glass, 10)
                .AddIngredient(ItemID.Emerald, 3)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}