using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.SpawnShard
{
    public class SpawnShardPlayer : ModPlayer
    {
        public int spawnState = 0;

        public override void OnEnterWorld() => spawnState = 0;

        public override void ModifyStartingInventory(System.Collections.Generic.IReadOnlyDictionary<string, System.Collections.Generic.List<Item>> itemsByModName, bool mediumCoreDeath)
        {
            Item item = new Item();
            item.SetDefaults(ModContent.ItemType<SpawnShard>());
            item.stack = 1;
            itemsByModName["Terraria"].Add(item);
        }

        public void ShowStateNotification()
        {
            string text;
            Color color;

            switch (spawnState)
            {
                case -1:
                    text = "DISABLE MODE";
                    color = Color.Cyan;
                    break;
                case 1:
                    text = "ULTIMATE MODE";
                    color = Color.Red;
                    break;
                default:
                    text = "RESTORE NORMAL";
                    color = Color.White;
                    break;
            }

            CombatText.NewText(Player.getRect(), color, text, dramatic: true);
        }
    }
}