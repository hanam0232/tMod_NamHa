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
    /// <summary>NPC đang ở Altar và cờ của NPC gắn ở Item (OnPlatform = false) hay Platform vô hình phía trên (true).</summary>
    public struct AltarBinding
    {
        public int NpcType;
        public bool OnPlatform;
    }

    public class NPCAltarSystem : ModSystem
    {
        /// <summary>Platform vô hình nằm cách Altar 3 hàng phía trên (giữa là 2 hàng trống) => khu 3x4.</summary>
        public const int PlatformRowOffset = 3;

        /// <summary>Khóa = ô trái ngoài cùng của hàng Altar. Mỗi Altar chỉ có tối đa 1 NPC.</summary>
        public static readonly Dictionary<Point, AltarBinding> BoundAltars = new();

        /// <summary>Chỉ bật khi chính mod đang gỡ Platform vô hình.</summary>
        public static bool AllowPlatformKill;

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

        public override void OnWorldLoad()
        {
            // Altar đặt từ bản cũ chưa có Platform vô hình thì bổ sung
            RepairAllPlatforms();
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
                    ["npcType"] = kv.Value.NpcType,
                    ["onPlatform"] = kv.Value.OnPlatform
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
                    NpcType = entry.GetInt("npcType"),
                    OnPlatform = entry.GetBool("onPlatform")
                };
            }
        }

        // ------------------------------------------------------------------
        // Nhận diện Altar / Platform
        // ------------------------------------------------------------------
        private static int AltarType => ModContent.TileType<NPCAltarTile>();
        private static int PlatformType => ModContent.TileType<NPCAltarPlatformTile>();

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

        public static bool IsPlatformTile(int x, int y)
        {
            if (!WorldGen.InWorld(x, y)) return false;
            Tile tile = Main.tile[x, y];
            return tile.HasTile && tile.TileType == PlatformType;
        }

        /// <summary>Ô (x, y) là Platform vô hình của Altar nào (Altar nằm dưới 3 hàng).</summary>
        public static bool TryGetPlatformOrigin(int x, int y, out Point origin)
        {
            origin = Point.Zero;
            if (!IsPlatformTile(x, y)) return false;

            for (int c = 0; c < 3; c++)
            {
                int left = x - c;
                if (TryGetAltarOrigin(left, y + PlatformRowOffset, out Point o) && o.X == left)
                {
                    origin = o;
                    return true;
                }
            }
            return false;
        }

        public static bool HasAltarBelowPlatform(int x, int y) => TryGetPlatformOrigin(x, y, out _);

        /// <summary>Ô (x, y) thuộc Item (onPlatform = false) hoặc Platform vô hình (true) của một Altar.</summary>
        public static bool TryResolveAltar(int x, int y, out Point origin, out bool onPlatform)
        {
            onPlatform = false;
            if (TryGetAltarOrigin(x, y, out origin)) return true;
            if (TryGetPlatformOrigin(x, y, out origin))
            {
                onPlatform = true;
                return true;
            }
            return false;
        }

        /// <summary>Như TryResolveAltar nhưng chấp nhận cả ô ngay phía trên (game kiểm tra nhà ở ô homeTileY - 1).</summary>
        public static bool TryResolveNear(int x, int y, out Point origin, out bool onPlatform)
        {
            if (TryResolveAltar(x, y, out origin, out onPlatform)) return true;
            return TryResolveAltar(x, y + 1, out origin, out onPlatform);
        }

        public static bool PlatformExists(Point origin) => IsPlatformTile(origin.X + 1, origin.Y - PlatformRowOffset);

        /// <summary>Hàng ô nơi cờ / NPC đứng: hàng Altar hoặc hàng Platform (nếu Platform còn tồn tại).</summary>
        public static int GetAnchorRow(Point origin, bool onPlatform)
        {
            return (onPlatform && PlatformExists(origin)) ? origin.Y - PlatformRowOffset : origin.Y;
        }

        public static Point GetHomeTile(Point origin, bool onPlatform) => new Point(origin.X + 1, GetAnchorRow(origin, onPlatform));

        /// <summary>Điểm chân NPC: giữa 3 ô ngang, trên mặt của ô gắn cờ.</summary>
        public static Vector2 GetStandPosition(Point origin, bool onPlatform)
        {
            return new Vector2((origin.X + 1.5f) * 16f, GetAnchorRow(origin, onPlatform) * 16f);
        }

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
        // Khu 3x4: Altar (dưới cùng) + 2 hàng trống + Platform vô hình (trên cùng)
        // ------------------------------------------------------------------
        /// <summary>3 hàng phía trên Altar (x3 cột) phải trống hoàn toàn để đặt được.</summary>
        public static bool IsPlacementAreaClear(int left, int row)
        {
            if (!WorldGen.InWorld(left, row - PlatformRowOffset, 10) || !WorldGen.InWorld(left + 2, row, 10)) return false;

            for (int x = left; x < left + 3; x++)
            {
                for (int y = row - PlatformRowOffset; y < row; y++)
                {
                    if (Main.tile[x, y].HasTile) return false;
                }
            }
            return true;
        }

        public static bool NeedsPlatforms(Point origin)
        {
            int y = origin.Y - PlatformRowOffset;
            for (int dx = 0; dx < 3; dx++)
            {
                int x = origin.X + dx;
                if (WorldGen.InWorld(x, y, 10) && !Main.tile[x, y].HasTile) return true;
            }
            return false;
        }

        public static void PlacePlatforms(Point origin, bool sync)
        {
            int y = origin.Y - PlatformRowOffset;
            int type = PlatformType;

            for (int dx = 0; dx < 3; dx++)
            {
                int x = origin.X + dx;
                if (!WorldGen.InWorld(x, y, 10)) continue;
                if (!Main.tile[x, y].HasTile)
                    WorldGen.PlaceTile(x, y, type, true, true);
            }

            if (sync && Main.netMode != NetmodeID.SinglePlayer)
                NetMessage.SendTileSquare(-1, origin.X, y, 3, 1);
        }

        public static void RemovePlatforms(Point origin)
        {
            int y = origin.Y - PlatformRowOffset;

            AllowPlatformKill = true;
            for (int dx = 0; dx < 3; dx++)
            {
                int x = origin.X + dx;
                if (IsPlatformTile(x, y))
                    WorldGen.KillTile(x, y, false, false, true);
            }
            AllowPlatformKill = false;

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendTileSquare(-1, origin.X, y, 3, 1);
        }

        private static void RepairAllPlatforms()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            int altarType = AltarType;
            for (int x = 0; x < Main.maxTilesX; x++)
            {
                for (int y = PlatformRowOffset + 10; y < Main.maxTilesY - 10; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t.HasTile && t.TileType == altarType && (t.TileFrameX / 16) % 3 == 0)
                    {
                        PlacePlatforms(new Point(x, y), false);
                    }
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
            // Altar (Item hoặc Platform vô hình) được tính là nhà hợp lệ.
            // Không ghi đè bestX/bestY/hiScore để không làm hỏng việc chấm điểm các căn nhà thường.
            if (TryResolveNear(x, y, out _, out _))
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

                if (TryResolveNear(x, y, out Point origin, out bool onPlatform))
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
                    BoundAltars[origin] = new AltarBinding { NpcType = npc.type, OnPlatform = onPlatform };

                    Point home = GetHomeTile(origin, onPlatform);
                    Vector2 stand = GetStandPosition(origin, onPlatform);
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
                    Point home = GetHomeTile(o, b.OnPlatform);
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

                // Cờ gắn đúng ô đã chọn: Item hoặc Platform vô hình phía trên
                int row = GetAnchorRow(origin, binding.OnPlatform);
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
                        SoundEngine.PlaySound(SoundID.MenuTick);
                    }
                }
            }

            if (shouldRemove)
                UnbindAltar(clickedToRemove);
        }
    }
}