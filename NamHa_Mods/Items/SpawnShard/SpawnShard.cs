using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.SpawnShard
{
    [LegacyName("SpawnController")]
    public class SpawnShard : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/SpawnShard")
            ? "NamHa_Mods/assets/Items/SpawnShard"
            : $"Terraria/Images/Item_{ItemID.WaterCandle}";

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.useAnimation = 15;
            Item.useTime = 15;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.buyPrice(gold: 1);
            Item.autoReuse = false;
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return true;

            var sp = player.GetModPlayer<SpawnShardPlayer>();
            bool isRightClick = player.altFunctionUse == 2;

            if (isRightClick)
            {
                if (sp.spawnState == 1) sp.spawnState = 0;
                else if (sp.spawnState == 0) sp.spawnState = -1;
            }
            else
            {
                if (sp.spawnState == -1) sp.spawnState = 0;
                else if (sp.spawnState == 0) sp.spawnState = 1;
            }

            sp.ShowStateNotification();
            SoundEngine.PlaySound(SoundID.Item4, player.Center);
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.BattlePotion, 3)
                .AddIngredient(ItemID.CalmingPotion, 3)
                .AddIngredient(ItemID.Sapphire, 5)
                .AddIngredient(ItemID.Emerald, 5)
                .AddIngredient(ItemID.Topaz, 5)
                .AddIngredient(ModContent.ItemType<BlankShard>(), 1)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}