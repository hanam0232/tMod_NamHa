using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.TimeWeather
{
    /// <summary>Chỉ gồm các loại thời tiết thật (sự kiện như Blood Moon, Eclipse không phải thời tiết).</summary>
    public enum WeatherPresetType
    {
        Sunny = 0,
        Rain = 1,
        Thunder = 2,
        Windy = 3,
        Sandstorm = 4,
        Blizzard = 5
    }

    public class TimeWeatherSceneEffect : ModSceneEffect
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BossHigh;

        public override bool IsSceneEffectActive(Player player)
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_TimeWeather) return false;

            bool hasBoss = false;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && (npc.boss || npc.type == NPCID.EaterofWorldsHead || npc.type == NPCID.EaterofWorldsBody || npc.type == NPCID.EaterofWorldsTail))
                {
                    hasBoss = true;
                    break;
                }
            }

            int m = Main.curMusic;
            bool isBossMusic = hasBoss || m == MusicID.Boss1 || m == MusicID.Boss2 || m == MusicID.Boss3 || m == MusicID.Boss4 || m == MusicID.Boss5 || m == MusicID.Plantera;
            if (isBossMusic) return !cfg.BossMusic;

            bool isWeatherOrEvent = Main.raining || Main.bloodMoon || Main.eclipse || Main.invasionType > 0 || m == MusicID.Rain || m == MusicID.Sandstorm || m == MusicID.GoblinInvasion;
            if (isWeatherOrEvent) return !cfg.WeatherMusic;

            return !cfg.BiomeMusic;
        }

        public override int Music => 0;
    }

    public class TimeWeatherSystem : ModSystem
    {
        public static bool FreezeTime = false;
        public static bool FreezeWeather = false;

        /// <summary>Thời tiết người chơi chọn gần nhất (để UI tô sáng nút); null = chưa chọn.</summary>
        public static WeatherPresetType? SelectedPreset = null;

        // Giờ trong game (đồng hồ Watch): ban ngày 4:30 -> 19:30, ban đêm 19:30 -> 4:30
        private const double DayStartHour = 4.5;
        private const double NightStartHour = 19.5;

        private static double lockedTime;
        private static bool lockedDayTime;

        private static WeatherPresetType lockedWeatherPreset = WeatherPresetType.Sunny;
        private static bool lockedRaining;
        private static float lockedCloudAlpha;
        private static int lockedMaxRain;
        private static float lockedWind;

        private UserInterface _timeWeatherInterface;
        private TimeWeatherUI _timeWeatherUI;

        public override void Load()
        {
            if (!Main.dedServ)
            {
                _timeWeatherInterface = new UserInterface();
                _timeWeatherUI = new TimeWeatherUI();
                _timeWeatherUI.Activate();
                _timeWeatherInterface.SetState(_timeWeatherUI);
            }
        }

        public override void Unload()
        {
            _timeWeatherInterface = null;
            _timeWeatherUI = null;
            SelectedPreset = null;
        }

        public override void OnWorldLoad()
        {
            FreezeTime = false;
            FreezeWeather = false;
            SelectedPreset = null;
            _timeWeatherUI?.ResetOnEnterWorld();
        }

        /// <summary>Giờ hiện tại theo đồng hồ game, 0 &lt;= giờ &lt; 24 (có phần thập phân).</summary>
        public static float GetCurrentHour()
        {
            double hour = Main.dayTime
                ? DayStartHour + Main.time / 3600.0
                : NightStartHour + Main.time / 3600.0;
            return (float)(((hour % 24.0) + 24.0) % 24.0);
        }

        /// <summary>Đặt thời gian đúng bằng giờ chỉ định (0..24), khớp với đồng hồ Watch trong game.</summary>
        public static void SetTimeByHour(float hour24)
        {
            double h = ((hour24 % 24.0) + 24.0) % 24.0;

            if (h >= DayStartHour && h < NightStartHour)
            {
                Main.dayTime = true;
                Main.time = (h - DayStartHour) * 3600.0;
            }
            else
            {
                Main.dayTime = false;
                double sinceNight = h >= NightStartHour ? (h - NightStartHour) : (h + 24.0 - NightStartHour);
                Main.time = sinceNight * 3600.0;
            }

            lockedTime = Main.time;
            lockedDayTime = Main.dayTime;
        }

        public static void ApplyWeatherPreset(WeatherPresetType preset)
        {
            lockedWeatherPreset = preset;
            SelectedPreset = preset;

            switch (preset)
            {
                case WeatherPresetType.Sunny:
                    Main.raining = false;
                    Main.rainTime = 0;
                    Main.cloudAlpha = 0f;
                    Main.maxRain = 0;
                    Main.windSpeedTarget = 0.25f;
                    Main.windSpeedCurrent = 0.25f;
                    StopSandstorm();
                    break;

                case WeatherPresetType.Rain:
                    Main.raining = true;
                    Main.rainTime = 86400;
                    Main.cloudAlpha = 0.55f;
                    Main.maxRain = 40;
                    Main.windSpeedTarget = 0.45f;
                    Main.windSpeedCurrent = 0.45f;
                    StopSandstorm();
                    break;

                case WeatherPresetType.Thunder:
                    Main.raining = true;
                    Main.rainTime = 86400;
                    Main.cloudAlpha = 0.85f;
                    Main.maxRain = 80;
                    Main.windSpeedTarget = 0.85f;
                    Main.windSpeedCurrent = 0.85f;
                    StopSandstorm();
                    break;

                case WeatherPresetType.Windy:
                    Main.raining = false;
                    Main.rainTime = 0;
                    Main.cloudAlpha = 0.1f;
                    Main.maxRain = 0;
                    Main.windSpeedTarget = 1.0f;
                    Main.windSpeedCurrent = 1.0f;
                    StopSandstorm();
                    break;

                case WeatherPresetType.Sandstorm:
                    StartSandstorm();
                    Main.raining = false;
                    Main.rainTime = 0;
                    Main.cloudAlpha = 0.35f;
                    Main.maxRain = 0;
                    break;

                case WeatherPresetType.Blizzard:
                    Main.raining = true;
                    Main.rainTime = 86400;
                    Main.cloudAlpha = 0.8f;
                    Main.maxRain = 75;
                    Main.windSpeedTarget = 0.9f;
                    Main.windSpeedCurrent = 0.9f;
                    StopSandstorm();
                    break;
            }

            CaptureWeatherSnapshot();
        }

        private static void StartSandstorm()
        {
            Sandstorm.Happening = true;
            Sandstorm.TimeLeft = 86400f;
            Sandstorm.IntendedSeverity = 1f;
            Sandstorm.Severity = 1f;
            Main.windSpeedTarget = 0.8f;
            Main.windSpeedCurrent = 0.8f;
        }

        private static void StopSandstorm()
        {
            Sandstorm.Happening = false;
            Sandstorm.TimeLeft = 0f;
            Sandstorm.IntendedSeverity = 0f;
            Sandstorm.Severity = 0f;
        }

        public static void CaptureWeatherSnapshot()
        {
            lockedRaining = Main.raining;
            lockedCloudAlpha = Main.cloudAlpha;
            lockedMaxRain = Main.maxRain;
            lockedWind = Main.windSpeedCurrent;
        }

        public static void SyncTime()
        {
            lockedTime = Main.time;
            lockedDayTime = Main.dayTime;
        }

        public override void PostUpdateEverything()
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_TimeWeather) return;

            if (FreezeTime)
            {
                bool dayChanged = (Main.dayTime != lockedDayTime);
                bool jumped = Math.Abs(Main.time - lockedTime) > 15.0;

                if (dayChanged || jumped)
                {
                    lockedTime = Main.time;
                    lockedDayTime = Main.dayTime;
                }
                else
                {
                    Main.time = lockedTime;
                    Main.dayTime = lockedDayTime;
                }
            }
            else
            {
                lockedTime = Main.time;
                lockedDayTime = Main.dayTime;
            }

            if (FreezeWeather)
            {
                if (lockedWeatherPreset == WeatherPresetType.Sandstorm)
                {
                    Sandstorm.Happening = true;
                    Sandstorm.TimeLeft = Math.Max(Sandstorm.TimeLeft, 3600f);
                    Sandstorm.IntendedSeverity = 1f;
                }
                else
                {
                    StopSandstorm();
                }

                if (lockedRaining)
                {
                    Main.rainTime = Math.Max(Main.rainTime, 3600);
                }
                else
                {
                    Main.rainTime = 0;
                }

                Main.raining = lockedRaining;
                Main.cloudAlpha = lockedCloudAlpha;
                Main.maxRain = lockedMaxRain;
                Main.windSpeedTarget = lockedWind;
                Main.windSpeedCurrent = lockedWind;
            }
            else
            {
                CaptureWeatherSnapshot();
            }
        }

        public override void UpdateUI(GameTime gameTime)
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null && cfg.Mod_TimeWeather)
            {
                _timeWeatherInterface?.Update(gameTime);
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (index != -1)
            {
                layers.Insert(index, new LegacyGameInterfaceLayer(
                    "NamHa_Mods: TimeWeather Controls",
                    delegate
                    {
                        var cfg = ModContent.GetInstance<ModConfigs>();
                        if (cfg != null && cfg.Mod_TimeWeather)
                        {
                            _timeWeatherInterface?.Draw(Main.spriteBatch, new GameTime());
                        }
                        return true;
                    },
                    InterfaceScaleType.UI));
            }
        }
    }
}