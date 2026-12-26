using Terraria;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.PlayerControls
{
    public class UtilityPlayer : ModPlayer
    {
        public override void PostUpdateEquips()
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null && cfg.Mod_PlayerControls && cfg.AutoManaFlower && HasManaPotion())
            {
                Player.manaFlower = true;
            }
        }

        private bool HasManaPotion()
        {
            Item[][] banks = { Player.inventory, Player.bank.item, Player.bank2.item, Player.bank3.item, Player.bank4.item };
            foreach (var b in banks)
            {
                if (b == null) continue;
                for (int i = 0; i < b.Length; i++)
                {
                    if (b[i] != null && !b[i].IsAir && b[i].healMana > 0) return true;
                }
            }
            return false;
        }
    }

    public class ImmortalNPCGlobal : GlobalNPC
    {
        public override bool CanBeHitByNPC(NPC npc, NPC attacker)
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null && cfg.Mod_PlayerControls && cfg.EnableNPCProtection && (npc.townNPC || npc.friendly)) return false;
            return base.CanBeHitByNPC(npc, attacker);
        }

        public override bool? CanBeHitByProjectile(NPC npc, Projectile projectile)
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null && cfg.Mod_PlayerControls && cfg.EnableNPCProtection && (npc.townNPC || npc.friendly)) return false;
            return base.CanBeHitByProjectile(npc, projectile);
        }

        public override bool CheckDead(NPC npc)
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null && cfg.Mod_PlayerControls && cfg.EnableNPCProtection && (npc.townNPC || npc.friendly))
            {
                npc.life = npc.lifeMax;
                return false;
            }
            return base.CheckDead(npc);
        }
    }
}