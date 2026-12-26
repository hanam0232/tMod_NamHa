using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;
using NamHa_Mods.Core.UI;

namespace NamHa_Mods.Systems.PlayerControls
{
    public class QuickDropPlayer : ModPlayer
    {
        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (MenuSystem.ToggleMenuKeybind != null && MenuSystem.ToggleMenuKeybind.JustPressed)
            {
                MenuSystem.ToggleMenu();
            }
        }

        public override void PostUpdateRunSpeeds()
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_PlayerControls || !cfg.EnableQuickDrop) return;

            if (Player.controlDown && Player.velocity.Y > 0f && !Player.mount.Active)
            {
                Player.maxFallSpeed *= cfg.FallSpeedMult;
                Player.velocity.Y += 0.35f * cfg.FallSpeedMult;
                if (Player.velocity.Y > Player.maxFallSpeed) Player.velocity.Y = Player.maxFallSpeed;
            }

            if (Player.controlDown && !Player.mount.Active)
            {
                int x1 = (int)(Player.position.X / 16f);
                int x2 = (int)((Player.position.X + Player.width - 1f) / 16f);
                int y = (int)((Player.position.Y + Player.height + 1f) / 16f);

                bool onPlatform = false;
                for (int x = x1; x <= x2; x++)
                {
                    if (WorldGen.InWorld(x, y))
                    {
                        Tile t = Main.tile[x, y];
                        if (t.HasTile && (TileID.Sets.Platforms[t.TileType] || Main.tileSolidTop[t.TileType]))
                        {
                            onPlatform = true;
                            break;
                        }
                    }
                }

                if (onPlatform) Player.position.Y += 2f;
            }
        }
    }
}