using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace NamHa_Mods.Items.OmniSensor
{
    [LegacyName("GPSK3000Player")] // giữ lại để đọc được dữ liệu đã lưu từ bản cũ
    public class OmniSensorPlayer : ModPlayer
    {
        public bool hasOmniSensor;

        public bool showWatch = true;
        public bool showDepthMeter = true;
        public bool showCompass = true;
        public bool showDPS = true;
        public bool showLifeform = true;
        public bool showRadar = true;

        public override void ResetEffects()
        {
            hasOmniSensor = false;
        }

        public void ActivateSensors()
        {
            hasOmniSensor = true;

            if (showWatch) Player.accWatch = 3;
            if (showDepthMeter) Player.accDepthMeter = 1;
            if (showCompass) Player.accCompass = 1;
            if (showDPS) Player.accDreamCatcher = true;
            if (showLifeform) Player.accCritterGuide = true;
            if (showRadar) Player.accThirdEye = true;
        }

        // Máy vẫn hoạt động khi cất trong Void Bag, Piggy Bank, Safe, Defender's Forge
        public override void UpdateEquips()
        {
            int type = ModContent.ItemType<OmniSensorItem>();

            if ((Player.useVoidBag() && Contains(Player.bank4.item, type))
                || Contains(Player.bank.item, type)
                || Contains(Player.bank2.item, type)
                || Contains(Player.bank3.item, type))
            {
                ActivateSensors();
            }
        }

        private static bool Contains(Item[] items, int type)
        {
            foreach (var item in items)
                if (!item.IsAir && item.type == type) return true;
            return false;
        }

        public override void SaveData(TagCompound tag)
        {
            tag["OmniSensor_Watch"] = showWatch;
            tag["OmniSensor_Depth"] = showDepthMeter;
            tag["OmniSensor_Compass"] = showCompass;
            tag["OmniSensor_DPS"] = showDPS;
            tag["OmniSensor_Lifeform"] = showLifeform;
            tag["OmniSensor_Radar"] = showRadar;
        }

        public override void LoadData(TagCompound tag)
        {
            showWatch = Load(tag, "Watch");
            showDepthMeter = Load(tag, "Depth");
            showCompass = Load(tag, "Compass");
            showDPS = Load(tag, "DPS");
            showLifeform = Load(tag, "Lifeform");
            showRadar = Load(tag, "Radar");
        }

        // Ưu tiên khóa mới, sau đó khóa GPSK_ cũ, mặc định là bật
        private static bool Load(TagCompound tag, string name)
        {
            if (tag.ContainsKey("OmniSensor_" + name)) return tag.GetBool("OmniSensor_" + name);
            if (tag.ContainsKey("GPSK_" + name)) return tag.GetBool("GPSK_" + name);
            return true;
        }
    }
}