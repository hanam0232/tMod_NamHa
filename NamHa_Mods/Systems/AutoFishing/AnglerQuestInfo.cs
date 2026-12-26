using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.AutoFishing
{
    public class AnglerQuestInfoDisplay : InfoDisplay
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/UI/QuestFish")
            ? "NamHa_Mods/assets/UI/QuestFish"
            : $"Terraria/Images/Item_{ItemID.Sextant}";

        public override bool Active()
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_AutoFisher) return false;
            return Main.LocalPlayer.GetModPlayer<FisherPlayer>().hasRefreshQuestItem;
        }

        public override string DisplayValue(ref Color displayColor, ref Color displayShadowColor)
        {
            if (Main.anglerQuestItemNetIDs == null || Main.anglerQuest < 0 || Main.anglerQuest >= Main.anglerQuestItemNetIDs.Length)
                return "Angler: No active quest";

            int questType = Main.anglerQuestItemNetIDs[Main.anglerQuest];
            Item questFish = new(questType);
            string fishName = questFish.Name;

            string chat = ItemLoader.AnglerChat(questType) ?? Language.GetTextValueWith("AnglerQuestText.Quest_" + ItemID.Search.GetName(questType), Lang.CreateDialogSubstitutionObject(null));
            string location = "";
            if (!string.IsNullOrEmpty(chat))
            {
                var split = chat.Split("\n\n");
                if (split != null && split.Length > 0)
                {
                    location = split[^1].Replace("\r", "").Replace("\n", " ").Trim();
                    while (location.StartsWith("(") && location.EndsWith(")") && location.Length >= 2)
                        location = location.Substring(1, location.Length - 2).Trim();
                }
            }

            string status = Main.anglerQuestFinished ? " (Completed)" : "";
            displayColor = Main.anglerQuestFinished ? Color.LimeGreen : Color.Gold;

            return string.IsNullOrEmpty(location) ? $"{fishName}{status}" : $"{fishName} ({location}){status}";
        }
    }
}