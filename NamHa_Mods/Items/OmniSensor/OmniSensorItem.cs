using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.OmniSensor
{
    [LegacyName("GPSK3000Item")] // giữ lại để item cũ trong save không bị mất
    public class OmniSensorItem : ModItem
    {
        private const string TexturePath = "NamHa_Mods/assets/Items/OmniSensor";

        public override string Texture => ModContent.HasAsset(TexturePath)
            ? TexturePath
            : $"Terraria/Images/Item_{ItemID.GPS}";

        public override void SetStaticDefaults()
        {
            // Chỉ chạy animation khi có sheet, tránh cắt nhỏ icon GPS dự phòng
            if (!ModContent.HasAsset(TexturePath))
                return;

            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(6, 10));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 36;
            Item.height = 36;
            Item.accessory = false;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.buyPrice(gold: 5);
        }

        public override void UpdateInventory(Player player)
        {
            player.GetModPlayer<OmniSensorPlayer>().ActivateSensors();
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.GPS)
                .AddIngredient(ItemID.DPSMeter)
                .AddIngredient(ItemID.LifeformAnalyzer)
                .AddIngredient(ItemID.Radar)
                .AddTile(TileID.TinkerersWorkbench)
                .Register();
        }
    }
}