using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.AutoFishing
{
    public class RefreshQuest : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/RefreshQuest")
            ? "NamHa_Mods/assets/Items/RefreshQuest"
            : $"Terraria/Images/Item_{ItemID.Sextant}";

        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 24;
            Item.rare = ItemRarityID.Green;
            Item.value = Item.buyPrice(silver: 20);
            Item.useAnimation = 18;
            Item.useTime = 18;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.consumable = false;
        }

        public override void UpdateInventory(Player player)
        {
            player.GetModPlayer<FisherPlayer>().hasRefreshQuestItem = true;
        }

        public override bool? UseItem(Player player)
        {
            if (Main.myPlayer == player.whoAmI)
            {
                AnglerQuestLock.SwapNow();
                SoundEngine.PlaySound(SoundID.Item4, player.Center);
            }
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddRecipeGroup(RecipeGroupID.IronBar, 1).Register();
        }
    }
}