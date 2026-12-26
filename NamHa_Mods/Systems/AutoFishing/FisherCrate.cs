using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.AutoFishing
{
    public class FisherCrate : ModItem
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Items/FisherCrate")
            ? "NamHa_Mods/assets/Items/FisherCrate"
            : $"Terraria/Images/Item_{ItemID.WoodenCrate}";

        public override void SetStaticDefaults() => ItemID.Sets.IsFishingCrate[Type] = true;

        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(TileID.Containers);
            Item.width = 34;
            Item.height = 34;
            Item.rare = ItemRarityID.Green;
            Item.maxStack = 9999;
            Item.value = Item.buyPrice(silver: 50);
        }

        public override bool CanRightClick() => true;

        public override void ModifyItemLoot(ItemLoot itemLoot)
        {
            itemLoot.Add(ItemDropRule.Common(ItemID.ApprenticeBait, 1, 30, 30));
            itemLoot.Add(ItemDropRule.Common(ItemID.AnglerHat, 1));
            itemLoot.Add(ItemDropRule.Common(ItemID.AnglerVest, 1));
            itemLoot.Add(ItemDropRule.Common(ItemID.AnglerPants, 1));
            itemLoot.Add(ItemDropRule.Common(ItemID.ReinforcedFishingPole, 1));
        }
    }
}