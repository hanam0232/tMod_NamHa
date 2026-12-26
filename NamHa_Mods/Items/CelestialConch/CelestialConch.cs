using System;
using System.Reflection;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.CelestialConch
{
    public class CelestialConch : ModItem
    {
        public override string Texture => "NamHa_Mods/assets/Items/CelestialConch";

        // Dùng chính hàm dịch chuyển của game để hiệu ứng giống hệt Magic Conch / Demon Conch.
        // Gọi bằng reflection để không phụ thuộc vào việc hàm là public hay private.
        private static readonly MethodInfo MagicConchMethod = FindPlayerMethod("MagicConch");
        private static readonly MethodInfo DemonConchMethod = FindPlayerMethod("DemonConch");

        private static MethodInfo FindPlayerMethod(string name)
        {
            return typeof(Player).GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null);
        }

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
        }

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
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
            bool success = true;

            if (!right)
            {
                // Magic Conch gốc: dịch chuyển tới vùng biển xa hơn
                success = InvokeVanilla(MagicConchMethod, ItemID.MagicConch, player);
            }
            else if (!player.ZoneUnderworldHeight)
            {
                // Ngoài Underworld: như Demon Conch gốc (trung tâm Underworld)
                success = InvokeVanilla(DemonConchMethod, ItemID.DemonConch, player);
            }
            else
            {
                // Đang ở Underworld: dịch chuyển ngẫu nhiên theo vùng (xem CelestialConchSystem)
                success = CelestialConchSystem.TryTeleportInUnderworld(player);
                if (!success)
                    Main.NewText("Celestial Conch: no safe spot found in the target Underworld zone.", 255, 200, 80);
            }

            // Ngừng cầm item ngay, không có thời gian khựng sau khi dịch chuyển
            player.itemAnimation = 0;
            player.itemTime = 0;

            if (success)
                player.GetModPlayer<CelestialConchPlayer>().Cooldown = 100;   // 2 giây (60 tick/giây)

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