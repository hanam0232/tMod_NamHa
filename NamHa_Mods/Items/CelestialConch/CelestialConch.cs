using System;
using System.Reflection;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.CelestialConch
{
    public class CelestialConch : ModItem
    {
        public override string Texture => "NamHa_Mods/assets/Items/CelestialConch";

        // Chuột trái dùng chính hàm của Magic Conch (gọi bằng reflection)
        private static readonly MethodInfo MagicConchMethod = typeof(Player).GetMethod(
            "MagicConch", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, System.Type.EmptyTypes, null);

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(5, 80));
            ItemID.Sets.AnimatesAsSoul[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 36;
            Item.height = 36;
            Item.maxStack = 1;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 5);

            // Thời gian cầm trên tay gần như bằng 0: dịch chuyển xong là hạ item xuống ngay
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useAnimation = 2;
            Item.useTime = 2;
            Item.autoReuse = false;
            Item.UseSound = null;   // âm thanh được phát thủ công trong UseItem (đúng âm của từng loại vỏ ốc)
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player)
        {
            // Chờ 2 giây giữa hai lần dịch chuyển
            return player.GetModPlayer<CelestialConchPlayer>().Cooldown <= 0;
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return true;

            bool right = player.altFunctionUse == 2;   // chuột phải = Underworld, chuột trái = bãi biển xa hơn
            bool success;

            if (!right)
            {
                success = InvokeVanilla(MagicConchMethod, ItemID.MagicConch, player);
            }
            else
            {
                success = CelestialConchSystem.TryTeleportToUnderworld(player);
                if (!success)
                    Main.NewText("Celestial Conch: no block or platform found to stand on.", 255, 200, 80);
            }

            // Ngừng cầm item ngay, không có thời gian khựng sau khi dịch chuyển
            player.itemAnimation = 0;
            player.itemTime = 0;

            if (success)
                player.GetModPlayer<CelestialConchPlayer>().Cooldown = 60;   // 2 giây (60 tick/giây)

            return true;
        }

        private static bool InvokeVanilla(MethodInfo method, int conchItemType, Player player)
        {
            if (method == null)
            {
                Main.NewText("Celestial Conch: cannot find the vanilla conch teleport method.", 255, 80, 80);
                return false;
            }

            // Âm thanh giống hệt vỏ ốc gốc tương ứng
            SoundStyle? useSound = ContentSamples.ItemsByType[conchItemType].UseSound;
            if (useSound.HasValue)
                SoundEngine.PlaySound(useSound.Value, player.Center);

            method.Invoke(player, null);
            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.MagicConch)
                .AddIngredient(ItemID.DemonConch)
                .AddTile(TileID.TinkerersWorkbench)
                .Register();
        }
    }
}