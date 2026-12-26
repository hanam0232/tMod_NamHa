using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.AutoFishing
{
    public class FisherPlayer : ModPlayer
    {
        public bool hasRefreshQuestItem = false;

        public override void ResetEffects() => hasRefreshQuestItem = false;

        public override void OnEnterWorld()
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null)
            {
                cfg.FisherOpenCrates = false;
                cfg.FisherOpenOysters = false;
            }
        }

        public override IEnumerable<Item> AddStartingItems(bool mediumCoreDeath)
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null && cfg.Mod_AutoFisher)
            {
                yield return new Item(ModContent.ItemType<FisherCrate>());
            }
        }

        public override void PostUpdate()
        {
            if (Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer) return;
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_AutoFisher || !cfg.AutoReel) return;

            if (Player.controlUseItem) return;

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile proj = Main.projectile[i];
                if (proj.active && proj.owner == Player.whoAmI && proj.bobber && proj.ai[1] < 0f && proj.localAI[1] > 0f)
                {
                    Item bait = FisherUtils.FindBait(Player);
                    if (bait == null) return;

                    int itemDrop = (int)proj.localAI[1];
                    if (itemDrop > 0)
                    {
                        Item caughtItem = new Item(itemDrop);
                        PlayerLoader.ModifyCaughtFish(Player, caughtItem);
                        ItemLoader.CaughtFishStack(caughtItem);

                        bool isOyster = (itemDrop == ItemID.Oyster);
                        bool isCrate = ItemID.Sets.IsFishingCrate[itemDrop] || ItemID.Sets.IsFishingCrateHardmode[itemDrop];

                        if (isCrate && cfg.FisherOpenCrates)
                        {
                            for (int c = 0; c < caughtItem.stack; c++) Player.OpenFishingCrate(itemDrop);
                        }
                        else if (isOyster && cfg.FisherOpenOysters)
                        {
                            for (int o = 0; o < caughtItem.stack; o++) OpenOyster();
                        }
                        else
                        {
                            FisherUtils.TryGiveItemToPlayerElseDropItem(proj, Player, caughtItem, true);
                        }

                        ConsumeBait(bait);
                    }

                    proj.localAI[1] = 0f;
                    proj.ai[1] = 0f;
                    proj.ai[0] = 0f;
                    proj.localAI[0] = 0f;
                    proj.netUpdate = true;
                }
            }
        }

        private void ConsumeBait(Item bait)
        {
            if (bait == null || bait.IsAir || bait.bait <= 0 || bait.stack >= 30) return;
            float chance = 1f + bait.bait / 6f + (Player.accTackleBox ? 1f : 0f);
            if (Main.rand.NextFloat() * 100f < (100f / chance))
            {
                bait.stack--;
                if (bait.stack <= 0) bait.TurnToAir();
            }
        }


        private void OpenOyster()
        {
            var src = Player.GetSource_OpenItem(ItemID.Oyster);
            Player.QuickSpawnItem(src, ItemID.ShuckedOyster);

            int r = Main.rand.Next(45);
            if (r == 0) Player.QuickSpawnItem(src, ItemID.PinkPearl);
            else if (r < 3) Player.QuickSpawnItem(src, ItemID.BlackPearl);
            else if (r < 9) Player.QuickSpawnItem(src, ItemID.WhitePearl);
        }
    }
}