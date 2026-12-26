using System;
using CustomWorldSize.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;

namespace CustomWorldSize.UI
{
    // Thanh ngang minh họa tỷ lệ các tầng, trái = đỉnh world, phải = đáy.
    public class LayerPreview : UIElement
    {
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            CalculatedStyle d = GetDimensions();
            float surface = WorldSizeSettings.SurfacePercent / 100f;
            float rock = WorldSizeSettings.RockPercent / 100f;
            float hell = 1f - 200f / WorldSizeSettings.Height;
            float[] edges = { 0f, surface * 0.35f, surface, rock, hell, 1f };
            string[] names = { "Space", "Surface", "Underground", "Cavern", "Hell" };
            Color[] colors =
            {
                new Color(22, 90, 150), new Color(53, 148, 93), new Color(125, 80, 45),
                new Color(100, 100, 110), new Color(190, 50, 45)
            };

            for (int i = 0; i < names.Length; i++)
            {
                int left = (int)(d.X + d.Width * edges[i]);
                int right = (int)(d.X + d.Width * edges[i + 1]);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                    new Rectangle(left, (int)d.Y, Math.Max(1, right - left), (int)d.Height), colors[i]);

                Vector2 size = FontAssets.MouseText.Value.MeasureString(names[i]) * 0.65f;
                if (size.X + 4 <= right - left)
                    Utils.DrawBorderString(spriteBatch, names[i],
                        new Vector2((left + right - size.X) / 2f, d.Y + 4), Color.White, 0.65f);
            }
        }
    }
}
