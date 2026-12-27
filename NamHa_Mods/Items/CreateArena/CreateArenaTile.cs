using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace NamHa_Mods.Items.CreateArena
{
    public class CreateArenaTile : ModTile
    {
        public override string Texture => ModContent.HasAsset("NamHa_Mods/assets/Tiles/CreateArenaTile")
            ? "NamHa_Mods/assets/Tiles/CreateArenaTile"
            : $"Terraria/Images/Tiles_{TileID.MetalBars}";

        public override void SetStaticDefaults()
        {
            Main.tileLighted[Type] = true;
            Main.tileSolid[Type] = true;
            Main.tileSolidTop[Type] = false;
            Main.tileFrameImportant[Type] = true;
            DustType = DustID.WoodFurniture;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
            TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
            TileObjectData.addTile(Type);

            AddMapEntry(new Color(255, 205, 40));
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = 0.2f; g = 0.5f; b = 1.0f; 
        }

        // Sheet 18x144: 8 khung, mỗi khung cao 18px
        public override void AnimateTile(ref int frame, ref int frameCounter)
        {
            if (++frameCounter >= 7)
            {
                frameCounter = 0;
                frame = (frame + 1) % 8;
            }
        }

        public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
        {
            Texture2D texture = ModContent.Request<Texture2D>(Texture, AssetRequestMode.ImmediateLoad).Value;
            Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange, Main.offScreenRange);
            Vector2 drawPos = new Vector2(i * 16, j * 16) - Main.screenPosition + zero;
            Rectangle source = new Rectangle(0, Main.tileFrame[Type] * 18, 16, 16);
            // Color color = Lighting.GetColor(i, j);
            Color color = Color.White;

            spriteBatch.Draw(texture, drawPos, source, color, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
            return false;
        }

        public override bool RightClick(int i, int j)
        {
            bool isAltHeld = Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.LeftAlt) ||
                             Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.RightAlt);

            if (isAltHeld)
            {
                CreateArenaUI.TargetTileX = i;
                CreateArenaUI.TargetTileY = j;
                CreateArenaSystem.ArenaUI.Open(i, j);
                return true;
            }

            if (CreateArenaSystem.HasArenaConfig(i, j))
            {
                CreateArenaSystem.ExecuteBuildArena(i, j);
                return true;
            }

            return false;
        }

        public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
        {
            if (!fail && !effectOnly)
            {
                CreateArenaSystem.RemoveArenaConfig(i, j, dropItems: true);
            }
        }

        public override void MouseOver(int i, int j)
        {
            Player player = Main.LocalPlayer;
            player.cursorItemIconEnabled = true;
            player.cursorItemIconID = ModContent.ItemType<CreateArenaItem>();

            if (CreateArenaSystem.HasArenaConfig(i, j))
                player.cursorItemIconText = "Right-click: Build Arena | Alt + Right-click: Config";
            else
                player.cursorItemIconText = "Alt + Right-click: Open Config";
        }
    }
}