using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace NamHa_Mods.NonConfigMods.NPCAltar
{
    /// <summary>NPC đang ở Altar.</summary>
    public struct AltarBinding
    {
        public int NpcType;
    }

    public class NPCAltarSystem : ModSystem
    {
        /// <summary>Số hàng không khí bị khóa phía trên Altar.</summary>
        public const int AirRows = 2;

        /// <summary>Khóa = ô trái ngoài cùng của hàng Altar. Mỗi Altar chỉ có tối đa 1 NPC.</summary>
        public static readonly Dictionary<Point, AltarBinding> BoundAltars = new();

        /// <summary>Chỉ bật khi chính mod đang gỡ các ô vô hình.</summary>
        public static bool AllowSupportKill;

        public override void Load()
        {
            On_WorldGen.StartRoomCheck += Hook_StartRoomCheck;
            On_WorldGen.MoveTownNPC += Hook_MoveTownNPC;
            On_Main.DrawNPCHousesInWorld += Hook_DrawNPCHousesInWorld;
        }

        public override void Unload()
        {
            On_WorldGen.StartRoomCheck -= Hook_StartRoomCheck;
            On_WorldGen.MoveTownNPC -= Hook_MoveTownNPC;
            On_Main.DrawNPCHousesInWorld -= Hook_DrawNPCHousesInWorld;
            BoundAltars.Clear();
        }

        public override void OnWorldUnload() => BoundAltars.Clear();

        public override void PostWorldLoad()
        {
            // Altar đặt từ bản cũ: gỡ platform trên đỉnh, bổ sung ô khóa và bờ đỡ
            RepairAllAltars();
        }

        public override void SaveWorldData(TagCompound tag)
        {
            var list = new List<TagCompound>();
            foreach (var kv in BoundAltars)
            {
                list.Add(new TagCompound
                {
                    ["x"] = kv.Key.X,
                    ["y"] = kv.Key.Y,
                    ["npcType"] = kv.Value.NpcType
                });
            }
            tag["BoundAltars"] = list;
        }

        public override void LoadWorldData(TagCompound tag)
        {
            BoundAltars.Clear();
            if (!tag.ContainsKey("BoundAltars")) return;

            foreach (var entry in tag.GetList<TagCompound>("BoundAltars"))
            {
                BoundAltars[new Point(entry.GetInt("x"), entry.GetInt("y"))] = new AltarBinding
                {
                    NpcType = entry.GetInt("npcType")
                };
            }
        }

        // ------------------------------------------------------------------
        // Nhận diện Altar / Platform
        // ------------------------------------------------------------------
        private static int AltarType => ModContent.TileType<NPCAltarTile>();
        private static int PlatformType => ModContent.TileType<NPCAltarPlatformTile>();
        private static int AirType => ModContent.TileType<NPCAltarAirTile>();

        /// <summary>Ô (x, y) có đúng là một phần của hàng Altar không; origin = ô trái ngoài cùng.</summary>
        public static bool TryGetAltarOrigin(int x, int y, out Point origin)
        {
            origin = Point.Zero;
            if (!WorldGen.InWorld(x, y)) return false;

            Tile tile = Main.tile[x, y];
            if (!tile.HasTile || tile.TileType != AltarType) return false;

            int col = (tile.TileFrameX / 16) % 3;
            origin = new Point(x - col, y);
            return true;
        }

        private static bool IsTile(int x, int y, int type)
        {
            if (!WorldGen.InWorld(x, y)) return false;
            Tile tile = Main.tile[x, y];
            return tile.HasTile && tile.TileType == type;
        }

        /// <summary>Bờ đỡ tại (x, y) có Altar ngay phía trên không.</summary>
        public static bool HasAltarAbove(int x, int y) => TryGetAltarOrigin(x, y - 1, out _);

        /// <summary>Ô khóa tại (x, y) có Altar ở phía dưới không.</summary>
        public static bool HasAltarBelow(int x, int y)
        {
            for (int d = 1; d <= AirRows; d++)
            {
                if (TryGetAltarOrigin(x, y + d, out _)) return true;
            }
            return false;
        }

        /// <summary>Nhận ô Altar hoặc ô ngay phía trên (game kiểm tra nhà ở ô homeTileY - 1).</summary>
        public static bool TryResolveNear(int x, int y, out Point origin)
        {
            return TryGetAltarOrigin(x, y, out origin) || TryGetAltarOrigin(x, y + 1, out origin);
        }

        public static Point GetHomeTile(Point origin) => new Point(origin.X + 1, origin.Y);

        /// <summary>Điểm chân NPC: giữa 3 ô ngang, trên mặt Altar.</summary>
        public static Vector2 GetStandPosition(Point origin) => new Vector2((origin.X + 1.5f) * 16f, origin.Y * 16f);

        public static bool TryGetBoundAltar(int npcType, out Point origin, out AltarBinding binding)
        {
            foreach (var kv in BoundAltars)
            {
                if (kv.Value.NpcType == npcType)
                {
                    origin = kv.Key;
                    binding = kv.Value;
                    return true;
                }
            }
            origin = Point.Zero;
            binding = default;
            return false;
        }

        private static bool NpcTypeIsActive(int npcType)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && Main.npc[i].type == npcType) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Khu vực: 2 hàng khóa (trên) + Altar + bờ đỡ (dưới)
        // ------------------------------------------------------------------
        /// <summary>3x2 ô phía trên phải trống để đặt được.</summary>
        public static bool IsPlacementAreaClear(int left, int row)
        {
            if (!WorldGen.InWorld(left, row - AirRows, 10) || !WorldGen.InWorld(left + 2, row + 1, 10)) return false;

            for (int x = left; x < left + 3; x++)
            {
                for (int y = row - AirRows; y < row; y++)
                {
                    if (Main.tile[x, y].HasTile) return false;
                }
            }
            return true;
        }

        public static bool NeedsSupport(Point origin)
        {
            for (int x = origin.X; x < origin.X + 3; x++)
            {
                for (int y = origin.Y - AirRows; y <= origin.Y + 1; y++)
                {
                    if (y != origin.Y && WorldGen.InWorld(x, y, 10) && !Main.tile[x, y].HasTile) return true;
                }
            }
            return false;
        }

        public static void PlaceSupport(Point origin, bool sync)
        {
            for (int x = origin.X; x < origin.X + 3; x++)
            {
                for (int y = origin.Y - AirRows; y <= origin.Y + 1; y++)
                {
                    if (y == origin.Y || !WorldGen.InWorld(x, y, 10) || Main.tile[x, y].HasTile) continue;
                    WorldGen.PlaceTile(x, y, y > origin.Y ? PlatformType : AirType, true, true);
                }
            }

            if (sync && Main.netMode != NetmodeID.SinglePlayer)
                NetMessage.SendTileSquare(-1, origin.X, origin.Y - AirRows, 3, AirRows + 2);
        }

        public static void RemoveSupport(Point origin)
        {
            AllowSupportKill = true;
            for (int x = origin.X; x < origin.X + 3; x++)
            {
                for (int y = origin.Y - AirRows; y <= origin.Y + 1; y++)
                {
                    if (IsTile(x, y, y > origin.Y ? PlatformType : AirType))
                        WorldGen.KillTile(x, y, false, false, true);
                }
            }
            AllowSupportKill = false;

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendTileSquare(-1, origin.X, origin.Y - AirRows, 3, AirRows + 2);
        }

        private static void RepairAllAltars()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            int altarType = AltarType;
            int platformType = PlatformType;
            for (int x = 10; x < Main.maxTilesX - 10; x++)
            {
                for (int y = 10; y < Main.maxTilesY - 10; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (!t.HasTile) continue;

                    if (t.TileType == platformType && !HasAltarAbove(x, y))
                        WorldGen.KillTile(x, y, false, false, true);
                    else if (t.TileType == altarType && (t.TileFrameX / 16) % 3 == 0)
                        PlaceSupport(new Point(x, y), false);
                }
            }
        }

        // ------------------------------------------------------------------
        // Gán / gỡ NPC
        // ------------------------------------------------------------------
        public static void UnbindAltar(Point origin)
        {
            if (BoundAltars.TryGetValue(origin, out AltarBinding binding))
            {
                BoundAltars.Remove(origin);
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n.active && n.type == binding.NpcType)
                    {
                        n.homeless = true;
                        n.netUpdate = true;
                    }
                }
            }
        }

        public static void UnbindNPCType(int npcType)
        {
            Point toRemove = Point.Zero;
            bool found = false;
            foreach (var kv in BoundAltars)
            {
                if (kv.Value.NpcType == npcType)
                {
                    toRemove = kv.Key;
                    found = true;
                    break;
                }
            }
            if (found) BoundAltars.Remove(toRemove);
        }

        private static void Notify(string text)
        {
            Color c = new Color(255, 240, 20);
            if (Main.netMode == NetmodeID.SinglePlayer)
                Main.NewText(text, c.R, c.G, c.B);
            else if (Main.netMode == NetmodeID.Server)
                ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(text), c);
        }

        // ------------------------------------------------------------------
        // Hook
        // ------------------------------------------------------------------
        private static bool Hook_StartRoomCheck(On_WorldGen.orig_StartRoomCheck orig, int x, int y)
        {
            // Altar được tính là nhà hợp lệ.
            // Không ghi đè bestX/bestY/hiScore để không làm hỏng việc chấm điểm các căn nhà thường.
            if (TryResolveNear(x, y, out _))
            {
                WorldGen.canSpawn = true;
                return true;
            }
            return orig(x, y);
        }

        private static bool Hook_MoveTownNPC(On_WorldGen.orig_MoveTownNPC orig, int x, int y, int n)
        {
            if (n >= 0 && n < Main.maxNPCs && Main.npc[n].active)
            {
                NPC npc = Main.npc[n];

                if (TryResolveNear(x, y, out Point origin))
                {
                    // Mỗi Altar chỉ cho 1 NPC (trừ khi NPC cũ đã biến mất)
                    if (BoundAltars.TryGetValue(origin, out AltarBinding existing) && existing.NpcType != npc.type)
                    {
                        if (NpcTypeIsActive(existing.NpcType))
                        {
                            Notify("This NPC Altar already has a resident.");
                            return false;
                        }
                        BoundAltars.Remove(origin);
                    }

                    UnbindNPCType(npc.type);
                    BoundAltars[origin] = new AltarBinding { NpcType = npc.type };

                    Point home = GetHomeTile(origin);
                    Vector2 stand = GetStandPosition(origin);
                    npc.homeless = false;
                    npc.homeTileX = home.X;
                    npc.homeTileY = home.Y;
                    npc.position = new Vector2(stand.X - npc.width * 0.5f, stand.Y - npc.height);
                    npc.velocity = Vector2.Zero;
                    npc.netUpdate = true;

                    if (Main.netMode != NetmodeID.Server)
                        SoundEngine.PlaySound(SoundID.MenuTick);
                    return true;
                }

                // Nhà thường: để game xử lý hoàn toàn; chỉ nhả NPC khỏi Altar nếu chuyển nhà thành công
                bool moved = orig(x, y, n);
                if (moved) UnbindNPCType(npc.type);
                return moved;
            }

            return orig(x, y, n);
        }

        private static void Hook_DrawNPCHousesInWorld(On_Main.orig_DrawNPCHousesInWorld orig, Main self)
        {
            // Ẩn cờ gốc của NPC đang ở Altar để chỉ còn đúng 1 cờ (cờ viền vàng do mod vẽ)
            var savedHomes = new Dictionary<int, Point>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && npc.townNPC && TryGetBoundAltar(npc.type, out Point o, out AltarBinding b))
                {
                    Point home = GetHomeTile(o);
                    if (npc.homeTileX == home.X && npc.homeTileY == home.Y)
                    {
                        savedHomes[i] = new Point(npc.homeTileX, npc.homeTileY);
                        npc.homeTileX = -1;
                        npc.homeTileY = -1;
                    }
                }
            }

            orig(self);

            foreach (var kv in savedHomes)
            {
                NPC npc = Main.npc[kv.Key];
                if (npc.active)
                {
                    npc.homeTileX = kv.Value.X;
                    npc.homeTileY = kv.Value.Y;
                }
            }

            if (!Main.playerInventory || BoundAltars.Count == 0) return;

            Point clickedToRemove = Point.Zero;
            bool shouldRemove = false;

            foreach (var kv in BoundAltars)
            {
                Point origin = kv.Key;
                AltarBinding binding = kv.Value;

                if (!TryGetAltarOrigin(origin.X, origin.Y, out _))
                {
                    clickedToRemove = origin;
                    shouldRemove = true;
                    continue;
                }

                NPC boundNPC = null;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    if (Main.npc[i].active && Main.npc[i].type == binding.NpcType)
                    {
                        boundNPC = Main.npc[i];
                        break;
                    }
                }
                if (boundNPC == null) continue;

                int headIndex = NPC.TypeToDefaultHeadIndex(binding.NpcType);
                if (headIndex < 0 || headIndex >= TextureAssets.NpcHead.Length) continue;

                // Cờ gắn trên hàng Altar
                int row = origin.Y;
                Vector2 bannerWorldPos = new Vector2((origin.X + 1.5f) * 16f, row * 16f + 8f);
                Vector2 bannerScreenPos = bannerWorldPos - Main.screenPosition;

                Texture2D bannerTex = TextureAssets.HouseBanner.Value;
                Rectangle bannerFrame = bannerTex.Frame(2, 2, 1, 0);   // cờ viền vàng
                Vector2 bannerOrigin = bannerFrame.Size() / 2f;

                Main.spriteBatch.Draw(bannerTex, bannerScreenPos, bannerFrame, Color.White, 0f, bannerOrigin, 1f, SpriteEffects.None, 0f);

                Texture2D headTex = TextureAssets.NpcHead[headIndex].Value;
                Main.spriteBatch.Draw(headTex, bannerScreenPos + new Vector2(0f, -2f), null, Color.White, 0f, headTex.Size() / 2f, 1f, SpriteEffects.None, 0f);

                Rectangle hitBox = new Rectangle(
                    (int)(bannerScreenPos.X - bannerOrigin.X),
                    (int)(bannerScreenPos.Y - bannerOrigin.Y),
                    bannerFrame.Width,
                    bannerFrame.Height
                );

                if (hitBox.Contains(Main.mouseX, Main.mouseY))
                {
                    Main.LocalPlayer.mouseInterface = true;
                    Main.hoverItemName = boundNPC.FullName;

                    if (Main.mouseRight && Main.mouseRightRelease)
                    {
                        clickedToRemove = origin;
                        shouldRemove = true;
                        // "Tiêu thụ" cú chuột phải để game không hủy cờ NPC đang cầm trên con trỏ
                        Main.mouseRightRelease = false;
                        SoundEngine.PlaySound(SoundID.MenuTick);
                    }
                }
            }

            if (shouldRemove)
                UnbindAltar(clickedToRemove);
        }
    }
}
