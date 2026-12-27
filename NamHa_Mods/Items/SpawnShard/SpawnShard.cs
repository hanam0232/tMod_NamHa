using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.SpawnShard
{
    [LegacyName("SpawnController")]
    public class SpawnShard : ModItem
    {
        private const string TexturePath = "NamHa_Mods/assets/Items/SpawnShard";

        public override string Texture => ModContent.HasAsset(TexturePath)
            ? TexturePath
            : $"Terraria/Images/Item_{ItemID.WaterCandle}";

        public override void SetStaticDefaults()
        {
            if (!ModContent.HasAsset(TexturePath))
                return;

            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(6, 96));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 36;
            Item.height = 36;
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
                .AddIngredient(ItemID.LargeSapphire, 1)
                .AddIngredient(ItemID.LargeEmerald, 1)
                .AddIngredient(ItemID.LargeTopaz, 1)
                .AddIngredient(ModContent.ItemType<BlankShard>(), 1)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}