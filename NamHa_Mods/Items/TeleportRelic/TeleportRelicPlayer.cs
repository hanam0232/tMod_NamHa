using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.Items.TeleportRelic
{
    public class TeleportRelicPlayer : ModPlayer
    {
        private const int HoldTicks = 30;

        public Vector2? MarkedPosition;

        private int leftTimer;
        private int rightTimer;
        private bool waitRelease;

        public override void OnEnterWorld()
        {
            MarkedPosition = null;
            leftTimer = rightTimer = 0;
            waitRelease = false;
        }

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            bool left = Main.mouseLeft;
            bool right = Main.mouseRight;

            if (!left && !right)
                waitRelease = false;

            bool blocked = Player.dead || Player.CCed || !Main.hasFocus || Main.mapFullscreen
                || Main.drawingPlayerChat || Player.mouseInterface || Player.lastMouseInterface
                || Player.HeldItem.type != ModContent.ItemType<TeleportRelic>();

            if (blocked && (left || right))
                waitRelease = true;

            if (blocked || waitRelease)
            {
                leftTimer = rightTimer = 0;
                return;
            }

            leftTimer = left && !right ? leftTimer + 1 : 0;
            rightTimer = right && !left && MarkedPosition.HasValue ? rightTimer + 1 : 0;

            if (leftTimer == HoldTicks)
            {
                MarkedPosition = Player.Bottom;
                waitRelease = true;
                SoundEngine.PlaySound(SoundID.Item4, Player.Center);
            }
            else if (rightTimer == HoldTicks)
            {
                MarkedPosition = null;
                waitRelease = true;
                SoundEngine.PlaySound(SoundID.Item8, Player.Center);
            }
        }

        public void TeleportToMark()
        {
            if (!MarkedPosition.HasValue || Player.dead)
                return;

            Vector2 target = MarkedPosition.Value - new Vector2(Player.width / 2f, Player.height);

            Player.Teleport(target, TeleportationStyleID.RodOfDiscord);
            Player.velocity = Vector2.Zero;
            Player.fallStart = (int)(Player.position.Y / 16f);

            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, Player.whoAmI,
                    target.X, target.Y, TeleportationStyleID.RodOfDiscord);

            waitRelease = true;
        }
    }
}