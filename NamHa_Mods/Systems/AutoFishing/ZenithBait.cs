using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.AutoFishing
{
    public class ZenithBait : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/ZenithBait")
            ? "NamHa_Mods/assets/Items/ZenithBait"
            : $"Terraria/Images/Item_{ItemID.MasterBait}";

        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.MasterBait);
            Item.bait = 200;
            Item.value = Item.sellPrice(gold: 1);
            Item.rare = ItemRarityID.Red;
            Item.maxStack = 9999;
        }

        public override void AddRecipes()
        {
            CreateRecipe(1)
                .AddIngredient(ModContent.ItemType<TerraBait>(), 1)
                .AddIngredient(ItemID.MasterBait, 1)
                .AddIngredient(ItemID.JourneymanBait, 1)
                .AddIngredient(ItemID.ApprenticeBait, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}