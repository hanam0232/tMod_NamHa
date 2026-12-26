using System.ComponentModel;
using Newtonsoft.Json;
using Terraria.ModLoader.Config;

namespace NamHa_Mods.Core.Config
{
    [DisplayName("NamHa Mod Settings")]
    public class ModConfigs : Terraria.ModLoader.Config.ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ServerSide;

        // --- NHÓM CÓ CẤU HÌNH (Config Switches) ---
        [DefaultValue(true)] public bool Mod_PlayerControls = true;
        [DefaultValue(true)] public bool Mod_AutoFisher = true;
        [DefaultValue(true)] public bool Mod_Minions = true;
        [DefaultValue(true)] public bool Mod_TimeWeather = true;

        // Chi tiết Player Controls (Protections & Movement)
        [DefaultValue(true)] public bool EnableNPCProtection = true;
        [DefaultValue(true)] public bool AutoManaFlower = true;

        [DefaultValue(true)] public bool EnableHook = true;
        [DefaultValue(true)] public bool HookCling = true;
        [Range(0.5f, 10.0f)] [Increment(0.1f)] [DefaultValue(2.0f)] public float HookShootMult = 2.0f;
        [Range(0.5f, 10.0f)] [Increment(0.1f)] [DefaultValue(2.0f)] public float HookRetractMult = 2.0f;
        [Range(0.5f, 10.0f)] [Increment(0.1f)] [DefaultValue(2.0f)] public float HookPullMult = 2.0f;

        [DefaultValue(true)] public bool EnableQuickDrop = true;
        [Range(0.1f, 5.0f)] [Increment(0.1f)] [DefaultValue(1.4f)] public float FallSpeedMult = 1.4f;

        // Chi tiết Minions
        [DefaultValue(true)] public bool EnableMinionRightClick = true;

        // Chi tiết Auto Fisher
        [DefaultValue(true)] public bool AutoReel = true;
        [JsonIgnore] public bool FisherOpenCrates = false;
        [JsonIgnore] public bool FisherOpenOysters = false;

        // Chi tiết Audio / TimeWeather
        [DefaultValue(true)] public bool BiomeMusic = true;
        [DefaultValue(true)] public bool WeatherMusic = true;
        [DefaultValue(true)] public bool BossMusic = true;
    }
}