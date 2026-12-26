using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.NoBuff
{
    public class BuffTogglePlayer : ModPlayer
    {
        public bool ShowAllBuffs = false;

        public override void OnEnterWorld()
        {
            EnsureAllBuffsFirst();
        }

        public override void PreUpdateBuffs()
        {
            EnsureAllBuffsFirst();
        }

        public void ToggleShowBuffs() => ShowAllBuffs = !ShowAllBuffs;

        private void EnsureAllBuffsFirst()
        {
            int allBuffsType = ModContent.BuffType<AllBuffs>();
            int foundIdx = -1;

            for (int i = 0; i < Player.MaxBuffs; i++)
            {
                if (Player.buffType[i] == allBuffsType)
                {
                    foundIdx = i;
                    break;
                }
            }

            if (foundIdx == -1)
            {
                for (int i = Player.MaxBuffs - 1; i > 0; i--)
                {
                    Player.buffType[i] = Player.buffType[i - 1];
                    Player.buffTime[i] = Player.buffTime[i - 1];
                }
                Player.buffType[0] = allBuffsType;
                Player.buffTime[0] = 18000;
            }
            else if (foundIdx > 0)
            {
                int bType = Player.buffType[foundIdx];
                int bTime = Player.buffTime[foundIdx];

                for (int i = foundIdx; i > 0; i--)
                {
                    Player.buffType[i] = Player.buffType[i - 1];
                    Player.buffTime[i] = Player.buffTime[i - 1];
                }

                Player.buffType[0] = bType;
                Player.buffTime[0] = bTime;
            }
        }
    }

    public class BuffDrawHook : GlobalBuff
    {
        // Các buff đã bị tạm tắt hiển thị thời gian trong khung hình hiện tại
        internal static readonly List<int> TimeHiddenTypes = new List<int>();

        public override bool PreDraw(SpriteBatch spriteBatch, int type, int buffIndex, ref BuffDrawParams drawParams)
        {
            if (type == ModContent.BuffType<AllBuffs>()) return true;

            var buffPlayer = Main.LocalPlayer.GetModPlayer<BuffTogglePlayer>();
            if (buffPlayer.ShowAllBuffs) return true;

            // Đang ẩn: ẩn luôn số giây đếm ngược (game chỉ vẽ thời gian khi buffNoTimeDisplay = false)
            if (type > 0 && type < Main.buffNoTimeDisplay.Length && !Main.buffNoTimeDisplay[type])
            {
                Main.buffNoTimeDisplay[type] = true;
                TimeHiddenTypes.Add(type);
            }
            return false;
        }
    }

    /// <summary>Trả lại cờ hiển thị thời gian của buff sau khi vẽ xong giao diện (để không ảnh hưởng khi hiện lại).</summary>
    public class BuffTimeRestoreSystem : ModSystem
    {
        public override void PostDrawInterface(SpriteBatch spriteBatch)
        {
            Restore();
        }

        public override void Unload()
        {
            Restore();
        }

        internal static void Restore()
        {
            var list = BuffDrawHook.TimeHiddenTypes;
            for (int i = 0; i < list.Count; i++)
            {
                int type = list[i];
                if (type > 0 && type < Main.buffNoTimeDisplay.Length)
                    Main.buffNoTimeDisplay[type] = false;
            }
            list.Clear();
        }
    }
}