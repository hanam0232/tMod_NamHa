using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.AutoFishing
{
    // Giữ nguyên quest của Angler (kể cả sau khi đã giao cá).
    // Quest chỉ đổi khi sang ngày mới (4:30) hoặc khi dùng Item Refresh Quest.
    public class AnglerQuestLock : ModSystem
    {
        private static bool tracking;
        private static bool wasDayTime;
        private static int lockedQuest;
        private static readonly List<string> lockedFinished = new();

        public override void OnWorldLoad() => tracking = false;

        public override void PostUpdateTime()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_AutoFisher)
            {
                tracking = false;
                return;
            }

            bool newDay = !wasDayTime && Main.dayTime;
            bool swapped = Main.anglerQuest != lockedQuest
                || Main.anglerWhoFinishedToday.Count < lockedFinished.Count;

            if (tracking && !newDay && swapped)
                Restore();
            else
                Snapshot();
        }

        public static void SwapNow()
        {
            Main.AnglerQuestSwap();
            Main.anglerQuestFinished = false;
            Snapshot();
        }

        private static void Snapshot()
        {
            tracking = true;
            wasDayTime = Main.dayTime;
            lockedQuest = Main.anglerQuest;
            lockedFinished.Clear();
            lockedFinished.AddRange(Main.anglerWhoFinishedToday);
        }

        private static void Restore()
        {
            wasDayTime = Main.dayTime;
            Main.anglerQuest = lockedQuest;
            Main.anglerWhoFinishedToday.Clear();
            Main.anglerWhoFinishedToday.AddRange(lockedFinished);

            if (Main.netMode == NetmodeID.Server)
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                    if (Main.player[i].active) NetMessage.SendAnglerQuest(i);
            }
            else
            {
                Main.anglerQuestFinished = lockedFinished.Contains(Main.LocalPlayer.name);
            }
        }
    }
}