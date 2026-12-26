using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using NamHa_Mods.Core.Config;

namespace NamHa_Mods.Systems.Minions
{
    public enum SummonKind
    {
        None = 0,
        Minion = 1,
        Sentry = 2
    }

    /// <summary>
    /// Đánh dấu minion/sentry do VŨ KHÍ triệu hồi (để không đụng tới thú cưỡi, lính từ giáp/phụ kiện...).
    /// </summary>
    public class MinionProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public bool FromWeapon;
        public int SourceBuff;

        public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
        {
            return lateInstantiation && (entity.minion || entity.sentry);
        }

        public override void OnSpawn(Projectile projectile, IEntitySource source)
        {
            if (source is EntitySource_ItemUse itemUse && itemUse.Item != null && !itemUse.Item.IsAir)
            {
                FromWeapon = true;
                SourceBuff = itemUse.Item.buffType;
            }
        }
    }

    public class MinionPlayer : ModPlayer
    {
        private static readonly Dictionary<int, int> ShootKindCache = new Dictionary<int, int>();
        private bool _prevRightDown;
        private static readonly FieldInfo TileInteractField = typeof(Player).GetField("tileInteractionHappened", BindingFlags.Public | BindingFlags.Instance);

        // ------------------------------------------------------------------
        // Phân loại vũ khí / đếm
        // ------------------------------------------------------------------
        /// <summary>Phân loại item: vũ khí triệu hồi minion, sentry hay không phải.</summary>
        public static SummonKind Classify(Item item)
        {
            if (item == null || item.IsAir || item.shoot <= ProjectileID.None) return SummonKind.None;

            if (!ShootKindCache.TryGetValue(item.shoot, out int kind))
            {
                Projectile sample = new Projectile();
                sample.SetDefaults(item.shoot);

                if (sample.sentry) kind = (int)SummonKind.Sentry;
                else if (sample.minion && sample.minionSlots > 0f) kind = (int)SummonKind.Minion;
                else kind = (int)SummonKind.None;

                ShootKindCache[item.shoot] = kind;
            }

            SummonKind result = (SummonKind)kind;
            if (result == SummonKind.Sentry && !(item.sentry || item.DamageType.CountsAsClass(DamageClass.Summon))) return SummonKind.None;
            if (result == SummonKind.Minion && !item.DamageType.CountsAsClass(DamageClass.Summon)) return SummonKind.None;
            return result;
        }

        /// <summary>Tổng slot minion đang dùng. weaponOnly = chỉ tính minion do vũ khí triệu hồi.</summary>
        public static float CountMinionSlots(Player p, bool weaponOnly)
        {
            float count = 0f;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile proj = Main.projectile[i];
                if (!proj.active || proj.owner != p.whoAmI || !proj.minion || proj.minionSlots <= 0f) continue;
                if (weaponOnly && !IsFromWeapon(proj)) continue;
                count += proj.minionSlots;
            }
            return count;
        }

        /// <summary>Số sentry đang đứng. weaponOnly = chỉ tính sentry do vũ khí triệu hồi.</summary>
        public static int CountSentries(Player p, bool weaponOnly)
        {
            int count = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile proj = Main.projectile[i];
                if (!proj.active || proj.owner != p.whoAmI || !proj.sentry) continue;
                if (weaponOnly && !IsFromWeapon(proj)) continue;
                count++;
            }
            return count;
        }

        private static bool IsFromWeapon(Projectile proj)
        {
            return proj.TryGetGlobalProjectile(out MinionProjectile mp) && mp.FromWeapon;
        }

        // ------------------------------------------------------------------
        // Chuột phải khi đang cầm vũ khí triệu hồi
        // ------------------------------------------------------------------
        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer) return;

            // Chỉ phản ứng đúng lúc vừa nhấn chuột phải (tự theo dõi cạnh nhấn, tránh kích hoạt 2 lần khi rớt khung hình)
            bool pressed = Main.mouseRight && !_prevRightDown;
            _prevRightDown = Main.mouseRight;
            if (!pressed) return;

            var cfg = ModContent.GetInstance<ModConfigs>();
            if (cfg == null || !cfg.Mod_Minions || !cfg.EnableMinionRightClick) return;

            if (Main.gameMenu || !Main.hasFocus || Main.playerInventory || Main.mapFullscreen || Main.drawingPlayerChat) return;
            if (Player.dead || Player.CCed || Player.noItems || Player.mouseInterface) return;
            if (Player.chest != -1 || Player.talkNPC != -1 || Player.sign != -1) return;
            if (!Main.mouseItem.IsAir) return;

            // Chuột phải đang dùng để tương tác với khối (mở rương, cửa...) thì bỏ qua
            if (TileInteractField != null && TileInteractField.GetValue(Player) is bool interacted && interacted) return;

            Item held = Player.HeldItem;
            SummonKind kind = Classify(held);
            if (kind == SummonKind.None) return;

            // Vũ khí đã có chức năng chuột phải riêng thì không can thiệp
            if (ItemLoader.AltFunctionUse(held, Player)) return;

            if (kind == SummonKind.Minion)
            {
                if (CountMinionSlots(Player, true) > 0f) DismissMinions();
                else SummonMaxMinions(held);
            }
            else
            {
                if (CountSentries(Player, true) > 0) DismissSentries();
                else SummonMaxSentries(held);
            }
        }

        // ------------------------------------------------------------------
        // Minion
        // ------------------------------------------------------------------
        private void DismissMinions()
        {
            HashSet<int> buffs = new HashSet<int>();

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile proj = Main.projectile[i];
                if (!proj.active || proj.owner != Player.whoAmI || !proj.minion) continue;
                if (!proj.TryGetGlobalProjectile(out MinionProjectile mp) || !mp.FromWeapon) continue;

                if (mp.SourceBuff > 0) buffs.Add(mp.SourceBuff);
                proj.Kill();
            }

            foreach (int buff in buffs)
            {
                Player.ClearBuff(buff);
            }

            SoundEngine.PlaySound(SoundID.MenuClose);
        }

        private void SummonMaxMinions(Item held)
        {
            Projectile sample = new Projectile();
            sample.SetDefaults(held.shoot);
            if (sample.minionSlots <= 0f) return;

            // Phần slot còn trống (trừ slot đang bị lính khác như giáp/phụ kiện chiếm)
            float room = Player.maxMinions - CountMinionSlots(Player, false);
            int count = (int)Math.Floor((room + 0.001f) / sample.minionSlots);
            if (count <= 0)
            {
                SoundEngine.PlaySound(SoundID.MenuTick);
                return;
            }

            IEntitySource source = Player.GetSource_ItemUse(held);
            int damage = Player.GetWeaponDamage(held);
            float knockback = Player.GetWeaponKnockback(held);

            for (int i = 0; i < count; i++)
            {
                int idx = Projectile.NewProjectile(source, Player.Center, Vector2.Zero, held.shoot, damage, knockback, Player.whoAmI);
                if (idx >= 0 && idx < Main.maxProjectiles)
                {
                    Main.projectile[idx].originalDamage = held.damage;
                }
            }

            if (held.buffType > 0)
            {
                Player.AddBuff(held.buffType, 3600);
            }

            SoundEngine.PlaySound(held.UseSound ?? SoundID.Item44, Player.Center);
        }

        // ------------------------------------------------------------------
        // Sentry
        // ------------------------------------------------------------------
        private void DismissSentries()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile proj = Main.projectile[i];
                if (!proj.active || proj.owner != Player.whoAmI || !proj.sentry) continue;
                if (!proj.TryGetGlobalProjectile(out MinionProjectile mp) || !mp.FromWeapon) continue;

                proj.Kill();
            }

            SoundEngine.PlaySound(SoundID.MenuClose);
        }

        private void SummonMaxSentries(Item held)
        {
            Projectile sample = new Projectile();
            sample.SetDefaults(held.shoot);

            int count = Player.maxTurrets - CountSentries(Player, false);
            if (count <= 0)
            {
                SoundEngine.PlaySound(SoundID.MenuTick);
                return;
            }

            IEntitySource source = Player.GetSource_ItemUse(held);
            int damage = Player.GetWeaponDamage(held);
            float knockback = Player.GetWeaponKnockback(held);

            for (int i = 0; i < count; i++)
            {
                // Rải sentry quanh người chơi: 0, +1, -1, +2, -2 ...
                int step = (i + 1) / 2;
                int side = (i % 2 == 1) ? 1 : -1;
                float offsetX = (i == 0) ? 0f : step * side * 72f;

                Vector2 pos = FindSentrySpot(Player.Center.X + offsetX, sample.height);
                int idx = Projectile.NewProjectile(source, pos, Vector2.Zero, held.shoot, damage, knockback, Player.whoAmI);
                if (idx >= 0 && idx < Main.maxProjectiles)
                {
                    Main.projectile[idx].originalDamage = held.damage;
                }
            }

            SoundEngine.PlaySound(held.UseSound ?? SoundID.Item44, Player.Center);
        }

        /// <summary>Tìm mặt đất gần chân người chơi tại cột x để đặt sentry (tâm sentry cao hơn mặt đất nửa chiều cao).</summary>
        private Vector2 FindSentrySpot(float worldX, int projHeight)
        {
            int tx = (int)(worldX / 16f);
            int startY = (int)(Player.Bottom.Y / 16f) - 2;

            for (int y = startY; y < startY + 40; y++)
            {
                if (!WorldGen.InWorld(tx, y, 10)) break;

                Tile t = Main.tile[tx, y];
                if (t.HasUnactuatedTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]))
                {
                    return new Vector2(tx * 16f + 8f, y * 16f - projHeight * 0.5f);
                }
            }

            return new Vector2(worldX, Player.Bottom.Y - projHeight * 0.5f);
        }
    }
}