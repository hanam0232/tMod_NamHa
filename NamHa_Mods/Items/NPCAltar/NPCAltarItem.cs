using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    public class NPCAltarItem : ModItem
    {
        // Sheet 48x2160: 120 khung, mỗi khung 48x18 (2px đệm)
        public override string Texture => "NamHa_Mods/assets/Items/NPCAltarItem";

        public override void SetStaticDefaults()
        {
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(5, 120));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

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

            // Altar 3x1, phía trên là 3x2 ô không khí bị khóa, ngay dưới là bờ đỡ vô hình 3x1.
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
