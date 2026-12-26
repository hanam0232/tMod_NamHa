using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.PlayerControls
{
    public class HookProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public override bool PreAI(Projectile projectile)
        {
            if (projectile.aiStyle == 7 && projectile.ai[0] == 0f)
            {
                var cfg = ModContent.GetInstance<ModConfigs>();
                if (cfg != null && cfg.Mod_PlayerControls && cfg.EnableHook && cfg.HookShootMult > 1f)
                {
                    Vector2 vel = projectile.velocity;
                    float speed = vel.Length();

                    if (speed > 0f)
                    {
                        float extraDistance = speed * (cfg.HookShootMult - 1f);
                        int steps = (int)Math.Ceiling(extraDistance / 10f);
                        Vector2 stepVel = vel * ((cfg.HookShootMult - 1f) / Math.Max(1, steps));

                        for (int i = 0; i < steps; i++)
                        {
                            Point tileCoord = (projectile.Center + stepVel).ToTileCoordinates();
                            if (WorldGen.InWorld(tileCoord.X, tileCoord.Y))
                            {
                                Tile tile = Main.tile[tileCoord.X, tileCoord.Y];
                                if (tile.HasTile && (Main.tileSolid[tile.TileType] || TileID.Sets.Platforms[tile.TileType]))
                                    break;
                            }
                            projectile.position += stepVel;
                        }
                    }
                }
            }
            return base.PreAI(projectile);
        }

        public override void AI(Projectile projectile)
        {
            if (projectile.aiStyle == 7 && projectile.ai[0] == 1f)
            {
                var cfg = ModContent.GetInstance<ModConfigs>();
                if (cfg != null && cfg.Mod_PlayerControls && cfg.EnableHook)
                {
                    projectile.velocity *= cfg.HookRetractMult;
                }
            }
        }

        public override void GrapplePullSpeed(Projectile projectile, Player player, ref float speed)
        {
            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg != null && cfg.Mod_PlayerControls && cfg.EnableHook)
            {
                speed *= cfg.HookPullMult;
            }
        }
    }

    // Hook Cling = OFF: móc chỉ kéo, không bám (kiểu súng cao su)
    public class HookSlingshotPlayer : ModPlayer
    {
        private const float MinPullSpeed = 11f;     // tốc độ kéo gốc của Grappling Hook
        private const float MaxLaunchSpeed = 32f;   // chặn trên để không lao xuyên block
        private const int PassPlatformTicks = 12;   // thời gian xuyên platform sau khi văng
        private const int SlideDurationMs = 400;    // thời gian giảm dần vận tốc ngang khi chạm đất

        private Vector2 pullVelocity;
        private int passTimer;
        private bool flying;    // đang bay theo quán tính

        private int slideTimer;
        private int slideDurationTicks;
        private float slideStartVelX;

        public override void PostUpdateRunSpeeds()
        {
            if (flying)
            {
                Player.runSlowdown = 0f;   // không hãm ngang khi đang bay
                Player.maxFallSpeed = Math.Max(Player.maxFallSpeed, Player.velocity.Y * Player.gravDir);
            }

            if (slideTimer > 0)
            {
                if (Player.controlLeft || Player.controlRight)
                {
                    slideTimer = 0; // giữ A/D thì hủy trượt để điều khiển ngay, không khựng
                }
                else
                {
                    slideTimer--;
                    float t = slideTimer / (float)slideDurationTicks;
                    Player.velocity.X = slideStartVelX * t;
                    Player.runSlowdown = 0f;
                }
            }
        }

        public override void PreUpdateMovement()
        {
            if (Player.whoAmI != Main.myPlayer) return;

            UpdateFlight();

            var cfg = ModContent.GetInstance<ModConfigs>();
            bool slingshot = cfg != null && cfg.Mod_PlayerControls && !cfg.HookCling;

            if (!slingshot || Player.grapCount <= 0 || Player.grappling[0] < 0)
            {
                pullVelocity = Vector2.Zero;
                return;
            }

            flying = false;     // đang được móc kéo
            slideTimer = 0;

            Vector2 target = Vector2.Zero;
            bool allPassable = true;
            bool touchingSolid = false;
            Rectangle body = Player.Hitbox;
            body.Inflate(2, 2);

            for (int i = 0; i < Player.grapCount; i++)
            {
                Projectile hook = Main.projectile[Player.grappling[i]];
                target += hook.Center;

                Point p = hook.Center.ToTileCoordinates();
                if (!IsSolidBlock(p)) continue;

                allPassable = false;
                if (body.Intersects(new Rectangle(p.X * 16, p.Y * 16, 16, 16)))
                    touchingSolid = true;
            }
            target /= Player.grapCount;

            Vector2 toTarget = target - Player.Center;
            float speed = Math.Max(MinPullSpeed, pullVelocity.Length());
            bool reached = toTarget.Length() <= speed;

            // Khối đặc: đập vào đầu móc thì mất móc, dừng lại (trên cao thì rơi)
            if (touchingSolid)
            {
                Player.RemoveAllGrapplingHooks();
                Player.velocity = Vector2.Zero;
                Player.fallStart = (int)(Player.position.Y / 16f);
                return;
            }

            // Platform / vật xuyên được (hoặc điểm giữa của nhiều móc): văng qua theo quán tính
            if (reached && (allPassable || Player.grapCount > 1))
            {
                Vector2 dir = pullVelocity != Vector2.Zero ? pullVelocity : toTarget;
                dir = dir.SafeNormalize(-Vector2.UnitY);

                Player.RemoveAllGrapplingHooks();
                Player.velocity = dir * Math.Min(speed, MaxLaunchSpeed);
                passTimer = PassPlatformTicks;
                flying = true;
                Player.GoingDownWithGrapple = true;
                return;
            }

            // Chưa tới nơi (kể cả bị kẹt ở khe hẹp): giữ móc, chỉ Space mới ngắt
            if (!reached) pullVelocity = Player.velocity;
            if (Player.velocity.Y > 0f) Player.GoingDownWithGrapple = true;
        }

        private void UpdateFlight()
        {
            if (passTimer > 0)
            {
                passTimer--;
                Player.GoingDownWithGrapple = passTimer > 0;
            }

            if (!flying) return;

            Player.fallStart = (int)(Player.position.Y / 16f);   // không tính sát thương rơi khi đang văng

            if (Player.wet || Player.mount.Active || Player.dead)
                flying = false;
        }

        // Kiểm tra tiếp đất SAU khi game đã xử lý va chạm
        // (ở PreUpdateMovement trọng lực đã cộng vào nên velocity.Y không bao giờ bằng 0)
        public override void PostUpdate()
        {
            if (!flying || passTimer > 0 || Player.velocity.Y != 0f) return;

            float feetY = Player.gravDir == 1f ? Player.position.Y + Player.height : Player.position.Y - 2f;
            Vector2 feet = new Vector2(Player.position.X, feetY);
            if (!Collision.SolidCollision(feet, Player.width, 2, true)) return;

            flying = false;
            Player.fallStart = (int)(Player.position.Y / 16f);

            if (!Player.controlLeft && !Player.controlRight && Math.Abs(Player.velocity.X) > 0.01f)
            {
                slideDurationTicks = Math.Max(1, (int)Math.Round(SlideDurationMs / 1000f * 60f));
                slideTimer = slideDurationTicks;
                slideStartVelX = Player.velocity.X;
            }
        }

        private static bool IsSolidBlock(Point p)
        {
            if (!WorldGen.InWorld(p.X, p.Y)) return false;

            Tile tile = Main.tile[p.X, p.Y];
            return tile.HasUnactuatedTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType];
        }
    }
}
