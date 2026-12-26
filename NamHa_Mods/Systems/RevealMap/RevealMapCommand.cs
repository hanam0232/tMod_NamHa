using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Systems.RevealMap
{
    public class RevealMapCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "revealmap";
        public override string Description => "Reveals the entire world map.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            ExecuteReveal();
        }

        public static void ExecuteReveal()
        {
            if (Main.netMode == NetmodeID.Server) return;

            for (int x = 0; x < Main.maxTilesX; x++)
            {
                for (int y = 0; y < Main.maxTilesY; y++)
                {
                    Main.Map.Update(x, y, 255);
                }
            }

            Main.refreshMap = true;
        }
    }

    public abstract class RevealAlias : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Description => "Shortcut for /revealmap.";
        public override void Action(CommandCaller caller, string input, string[] args)
        {
            RevealMapCommand.ExecuteReveal();
        }
    }

    public class CmdR   : RevealAlias { public override string Command => "r"; }
    public class CmdRvm : RevealAlias { public override string Command => "rvm"; }
    public class CmdRv  : RevealAlias { public override string Command => "rv"; }
    public class CmdRm  : RevealAlias { public override string Command => "rm"; }
}