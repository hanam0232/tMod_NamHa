using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.AutoFishing
{
    public class BaitRecipes : ModSystem
    {
        public override void AddRecipes()
        {
            Recipe.Create(ItemID.JourneymanBait, 1)
                .AddIngredient(ItemID.ApprenticeBait, 3)
                .AddTile(TileID.WorkBenches)
                .Register();

            Recipe.Create(ItemID.MasterBait, 1)
                .AddIngredient(ItemID.JourneymanBait, 3)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}