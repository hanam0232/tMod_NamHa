using Terraria;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.SpawnShard
{
    public class SpawnShardGlobalNPC : GlobalNPC
    {
        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            SpawnShardPlayer modPlayer = player.GetModPlayer<SpawnShardPlayer>();

            if (modPlayer.spawnState == 1)
            {
                spawnRate = 1;
                maxSpawns = 5000;
                return;
            }

            if (modPlayer.spawnState == -1)
            {
                spawnRate = int.MaxValue;
                maxSpawns = 0;
            }
        }
    }
}