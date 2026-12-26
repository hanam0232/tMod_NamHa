using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.AutoFishing
{
    public class TerraBait : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/TerraBait")
            ? "NamHa_Mods/assets/Items/TerraBait"
            : $"Terraria/Images/Item_{ItemID.MasterBait}";

        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;

        public override void SetDefaults()
        {
            Item.CloneDefaults(ItemID.MasterBait);
            Item.bait = 100;
            Item.value = Item.sellPrice(silver: 25);
            Item.rare = ItemRarityID.Lime;
            Item.maxStack = 9999;
        }

        public override void AddRecipes()
        {
            CreateRecipe(1).AddIngredient(ItemID.MasterBait, 2).AddTile(TileID.WorkBenches).Register();
        }
    }
}