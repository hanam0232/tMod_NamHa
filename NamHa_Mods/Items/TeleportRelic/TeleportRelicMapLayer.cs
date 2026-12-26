using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace NamHa_Mods.Items.TeleportRelic
{
    public class TeleportRelicMapLayer : ModMapLayer
    {
        public override void Draw(ref MapOverlayDrawContext context, ref string text)
        {
            Player player = Main.LocalPlayer;
            TeleportRelicPlayer relic = player.GetModPlayer<TeleportRelicPlayer>();

            if (!relic.MarkedPosition.HasValue)
                return;

            Texture2D texture = ModContent.Request<Texture2D>("NamHa_Mods/assets/Items/TeleportRelicMarker").Value;
            var frame = new SpriteFrame(1, 15) { CurrentRow = (byte)(Main.GameUpdateCount * 3 / 16 % 15) };
            Vector2 tilePosition = (relic.MarkedPosition.Value - new Vector2(0, player.height / 2f)) / 16f;

            var result = context.Draw(texture, tilePosition, Color.White, frame, 1f, 1.4f, Alignment.Center);

            if (result.IsMouseOver && Main.mapFullscreen && Main.mouseLeft && Main.mouseLeftRelease
                && player.HasItem(ModContent.ItemType<TeleportRelic>()))
            {
                Main.mouseLeftRelease = false;
                Main.mapFullscreen = false;
                relic.TeleportToMark();
            }
        }
    }
}