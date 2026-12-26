using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    public class NPCAltarGlobalNPC : GlobalNPC
    {
        public override bool PreAI(NPC npc)
        {
            if (!npc.townNPC || !NPCAltarSystem.TryGetBoundAltar(npc.type, out Point origin, out AltarBinding binding))
                return base.PreAI(npc);

            if (!NPCAltarSystem.TryGetAltarOrigin(origin.X, origin.Y, out _))
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPCAltarSystem.UnbindAltar(origin);
                return base.PreAI(npc);
            }

            // Giữ "nhà" của NPC luôn trỏ vào đúng vị trí cờ (Item hoặc Platform)
            Point home = NPCAltarSystem.GetHomeTile(origin, binding.OnPlatform);
            if (Main.netMode != NetmodeID.MultiplayerClient && (npc.homeless || npc.homeTileX != home.X || npc.homeTileY != home.Y))
            {
                npc.homeless = false;
                npc.homeTileX = home.X;
                npc.homeTileY = home.Y;
                npc.netUpdate = true;
            }

            // Đứng thẳng, bất động trên bề mặt nơi gắn cờ (tâm 3 ô ngang, chân chạm mặt trên)
            Vector2 standPos = NPCAltarSystem.GetStandPosition(origin, binding.OnPlatform);
            npc.position.X = standPos.X - npc.width * 0.5f;
            npc.position.Y = standPos.Y - npc.height;
            npc.oldPosition = npc.position;
            npc.velocity = Vector2.Zero;
            npc.oldVelocity = Vector2.Zero;

            // Luôn quay mặt sang trái
            npc.direction = -1;
            npc.oldDirection = -1;
            npc.spriteDirection = -1;

            npc.ai[0] = 0f;
            npc.ai[1] = 0f;
            npc.ai[2] = 0f;
            npc.ai[3] = 0f;
            npc.localAI[0] = 0f;
            npc.localAI[1] = 0f;

            // Bỏ qua AI gốc: NPC không đi lại, nhưng vẫn nói chuyện / mở shop bình thường
            return false;
        }

        public override void FindFrame(NPC npc, int frameHeight)
        {
            if (!npc.townNPC || !NPCAltarSystem.TryGetBoundAltar(npc.type, out Point origin, out _))
                return;

            if (!NPCAltarSystem.TryGetAltarOrigin(origin.X, origin.Y, out _))
                return;

            npc.direction = -1;
            npc.spriteDirection = -1;
            npc.frameCounter = 0.0;
            // Frame 0 là tư thế đứng yên; nếu NPC mod dùng frame khác thì đổi chỉ số tại đây
            npc.frame.Y = 0;
        }
    }
}