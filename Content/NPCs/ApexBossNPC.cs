using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SubworldLibrary;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Items.Uniques;
using WarpedAtlas.Content.Projectiles;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems.Endgame;

namespace WarpedAtlas.Content.NPCs
{
    #region Boss Custom Projectiles

    public class BloodRootHazard : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CursedFlameHostile;

        public override void SetDefaults() {
            Projectile.width = 32;
            Projectile.height = 32;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = true;
            Projectile.timeLeft = 540;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            if (Projectile.velocity.Y != 0f) {
                Projectile.velocity.Y = Math.Min(12f, Projectile.velocity.Y + 0.45f);
            }

            if (Projectile.timeLeft % 120 == 0) {
                SoundEngine.PlaySound(SoundID.Item20, Projectile.Center);
                for (int i = 0; i < 24; i++) {
                    Vector2 dustVel = Main.rand.NextVector2Circular(7f, 7f);
                    Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.CrimsonTorch, dustVel.X, dustVel.Y, 100, default, 2.2f);
                    d.noGravity = true;
                }
                if (Main.netMode != NetmodeID.MultiplayerClient) {
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, new Vector2(0, -7f), ProjectileID.GreekFire1, Projectile.damage, 0f, Main.myPlayer);
                }
            }

            if (Main.rand.NextBool(3)) {
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Blood, 0f, -2f, 100, default, 1.3f);
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity) {
            Projectile.velocity = Vector2.Zero;
            return false;
        }
    }

    /// <summary>
    /// Act 1 Phase 2 Imp's large falling Bone Boulder. Reports player hits back to its owner Imp
    /// so cleanly dodging 3 boulders triggers the extended melee rest/punish window.
    /// </summary>
    public class BoneBoulderDropProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Boulder;

        public override void SetDefaults() {
            Projectile.width = 48;
            Projectile.height = 48;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = true;
            Projectile.timeLeft = 180;
            Projectile.penetrate = 1;
        }

        public override void AI() {
            Projectile.velocity.Y = Math.Min(14.5f, Projectile.velocity.Y + 0.42f);
            Projectile.rotation += 0.16f;
            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Bone, 0f, -1f, 80, default, 1.4f);
                d.noGravity = true;
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            int ownerIdx = (int)Projectile.ai[0];
            if (ownerIdx >= 0 && ownerIdx < Main.maxNPCs && Main.npc[ownerIdx].active && Main.npc[ownerIdx].ModNPC is ApexSovereignNPC boss) {
                boss.NotifyBoulderHitPlayer();
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity) {
            SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
            for (int i = 0; i < 22; i++) {
                Vector2 v = Main.rand.NextVector2Circular(6f, 5f);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Bone, v, 80, default, 1.6f);
                d.noGravity = true;
            }
            return true;
        }

        public override bool PreDraw(ref Color lightColor) {
            Main.instance.LoadItem(ItemID.Skull);
            Main.instance.LoadItem(ItemID.Bone);
            Texture2D skull = TextureAssets.Item[ItemID.Skull].Value;
            Texture2D bone = TextureAssets.Item[ItemID.Bone].Value;
            Vector2 pos = Projectile.Center - Main.screenPosition;

            for (int i = 0; i < 6; i++) {
                float a = Projectile.rotation + MathHelper.TwoPi * i / 6f;
                Vector2 off = a.ToRotationVector2() * 14f;
                Main.EntitySpriteDraw(bone, pos + off, null, new Color(225, 220, 200), a + MathHelper.PiOver4, bone.Size() * 0.5f, 1.35f, SpriteEffects.None, 0);
            }
            Main.EntitySpriteDraw(skull, pos, null, new Color(240, 235, 215), Projectile.rotation * 0.5f, skull.Size() * 0.5f, 1.85f, SpriteEffects.None, 0);
            return false;
        }
    }

    public class TectonicShockwaveProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Boulder;

        public override void SetDefaults() {
            Projectile.width = 36;
            Projectile.height = 48;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 150;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            Projectile.rotation += Projectile.velocity.X * 0.05f;
            int dustId = Projectile.ai[0] == 1f ? DustID.Lava : (Projectile.ai[0] == 2f ? DustID.Granite : DustID.Lihzahrd);
            for (int i = 0; i < 3; i++) {
                Dust d = Dust.NewDustDirect(Projectile.Bottom - new Vector2(16, 12), 32, 12, dustId, 0f, -3f, 100, default, 1.8f);
                d.noGravity = true;
            }
        }
    }

    /// <summary>
    /// Act 3 Ehecatl's monumental floor-to-ceiling Sand Elemental tornado column
    /// rendered with Terraria's actual ProjectileID.SandnadoHostile texture.
    /// </summary>
    public class GalePillarTornadoProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.SandnadoHostile;

        public override void SetDefaults() {
            Projectile.width = 64;
            Projectile.height = 1280; // Full Boss Arena height (floor to ceiling!)
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 540;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            bool inRush = SubworldSystem.IsActive<BossRushArenaSubworld>();
            int desiredHeight = inRush
                ? (BossRushArenaSubworld.FloorY - BossRushArenaSubworld.CeilingY) * 16
                : Math.Max(640, (BossDomainSubworld.ArenaHalfHeight * 2) * 16);

            if (Projectile.height != desiredHeight) {
                Vector2 c = Projectile.Center;
                Projectile.height = desiredHeight;
                Projectile.Center = c;
            }

            float arenaMidY = inRush
                ? ((BossRushArenaSubworld.CeilingY + BossRushArenaSubworld.FloorY) * 0.5f) * 16f
                : BossDomainSubworld.ArenaCenterTileY * 16f;
            Projectile.Center = new Vector2(Projectile.Center.X, arenaMidY);

            float centerX = Projectile.ai[0] > 0f
                ? Projectile.ai[0]
                : (inRush ? BossRushArenaSubworld.ArenaCenterX * 16f : BossDomainSubworld.ArenaCenterTileX * 16f);

            // Creep steadily inward toward arena center
            float dir = Math.Sign(centerX - Projectile.Center.X);
            if (Math.Abs(centerX - Projectile.Center.X) > 130f) {
                Projectile.velocity.X = MathHelper.Lerp(Projectile.velocity.X, dir * 0.92f, 0.08f);
            } else {
                Projectile.velocity.X *= 0.9f;
            }
            Projectile.velocity.Y = 0f;

            // Ambient sandstorm vortex dust spanning the full floor-to-ceiling column
            if (!Main.dedServ) {
                float halfH = Projectile.height * 0.5f;
                for (int i = 0; i < 4; i++) {
                    float yOff = Main.rand.NextFloat(-halfH, halfH);
                    float tUp = 1f - ((yOff + halfH) / Math.Max(1f, Projectile.height));
                    float radius = MathHelper.Lerp(26f, 68f, tUp);
                    float xOff = (float)Math.Sin(Main.GameUpdateCount * 0.16f + yOff * 0.03f) * radius;
                    Dust d = Dust.NewDustPerfect(Projectile.Center + new Vector2(xOff, yOff), DustID.Sandnado, new Vector2(xOff * 0.06f, -3.2f), 110, default, 1.4f);
                    d.noGravity = true;
                }
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            float pushDir = target.Center.X >= Projectile.Center.X ? 1f : -1f;
            target.velocity.X = pushDir * 11.5f;
            target.velocity.Y = -7.5f;
        }

        public override bool PreDraw(ref Color lightColor) {
            Main.instance.LoadProjectile(ProjectileID.SandnadoHostile);
            Texture2D tex = TextureAssets.Projectile[ProjectileID.SandnadoHostile].Value;
            Vector2 origin = tex.Size() * 0.5f;

            float fadeInOut = MathHelper.Clamp(Math.Min((540 - Projectile.timeLeft) / 28f, Projectile.timeLeft / 30f), 0f, 1f);
            float bottomY = Projectile.Bottom.Y;
            float totalH = Projectile.height;
            const float sliceStep = 14f;
            int slices = (int)Math.Ceiling(totalH / sliceStep);
            float time = Main.GameUpdateCount * 0.14f;

            for (int i = 0; i <= slices; i++) {
                float progress = i / (float)Math.Max(1, slices); // 0 = floor, 1 = ceiling
                float worldY = bottomY - (i * sliceStep);
                float sway = (float)Math.Sin(time + progress * 11f) * MathHelper.Lerp(8f, 24f, progress);
                float scaleX = MathHelper.Lerp(1.10f, 2.35f, progress);
                float scaleY = 1.05f;
                float spinRot = (float)Math.Sin(time * 1.3f + i * 0.45f) * 0.12f;

                Vector2 drawPos = new Vector2(Projectile.Center.X + sway, worldY) - Main.screenPosition;
                SpriteEffects fx = ((i + (int)(Main.GameUpdateCount / 3)) % 2 == 0) ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

                // Natural Sand Elemental funnel coloring with subtle Ehecatl wind tint
                Color tint = Color.Lerp(new Color(225, 205, 165), new Color(175, 245, 225), 0.32f);
                float edgeFade = (i < 2 || i > slices - 2) ? 0.65f : 0.90f;
                Main.EntitySpriteDraw(tex, drawPos, null, tint * (fadeInOut * edgeFade), spinRot, origin, new Vector2(scaleX, scaleY), fx, 0);
            }
            return false;
        }
    }

    /// <summary>
    /// Act 3 Ehecatl's heavy-knockback wind crescent.
    /// COUNTERPLAY: Dashing, lunging, grappling, or high-speed lunging into the wave knocks it BACK
    /// into Ehecatl, staggering him and shattering his enclosing tornadoes!
    /// </summary>
    public class ReflectableGaleWaveProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.IceSickle;

        public bool IsReflected { get => Projectile.ai[1] == 1f; set => Projectile.ai[1] = value ? 1f : 0f; }

        public override void SetDefaults() {
            Projectile.width = 48;
            Projectile.height = 48;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 240;
            Projectile.penetrate = 1;
        }

        public override void AI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Color dustCol = IsReflected ? Color.Gold : new Color(110, 255, 215);
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.WhiteTorch, -Projectile.velocity.X * 0.2f, -Projectile.velocity.Y * 0.2f, 80, dustCol, 1.5f);
            d.noGravity = true;

            if (!IsReflected) {
                for (int i = 0; i < Main.maxPlayers; i++) {
                    Player p = Main.player[i];
                    if (p == null || !p.active || p.dead) continue;

                    Rectangle parryBox = p.Hitbox;
                    parryBox.Inflate(28, 22);
                    if (!parryBox.Intersects(Projectile.Hitbox)) continue;

                    bool isDashingOrLunging = p.dashDelay < 0
                        || p.grapCount > 0
                        || p.velocity.Length() >= 9.0f
                        || (p.itemAnimation > 0 && p.velocity.Length() >= 5.5f);

                    if (isDashingOrLunging) {
                        DeflectBackToBoss(p);
                        return;
                    }
                }
            }
            else {
                int bossIdx = (int)Projectile.ai[0];
                if (bossIdx >= 0 && bossIdx < Main.maxNPCs && Main.npc[bossIdx].active) {
                    NPC boss = Main.npc[bossIdx];
                    Vector2 toBoss = (boss.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, toBoss * 22f, 0.25f);
                }
            }
        }

        private void DeflectBackToBoss(Player deflector) {
            IsReflected = true;
            Projectile.hostile = false;
            Projectile.friendly = true;
            Projectile.timeLeft = 150;

            int bossIdx = (int)Projectile.ai[0];
            Vector2 dir = (bossIdx >= 0 && bossIdx < Main.maxNPCs && Main.npc[bossIdx].active)
                ? (Main.npc[bossIdx].Center - Projectile.Center).SafeNormalize(Vector2.UnitX)
                : -Projectile.velocity.SafeNormalize(Vector2.UnitX);

            Projectile.velocity = dir * 21f;
            Projectile.damage = Math.Max(180, Projectile.damage * 4);
            Projectile.owner = deflector.whoAmI;
            deflector.immuneTime = Math.Max(deflector.immuneTime, 24);
            deflector.immune = true;

            SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.35f }, Projectile.Center);
            CombatText.NewText(deflector.Hitbox, Color.Cyan, "GALE DEFLECTED!", dramatic: true);
            for (int k = 0; k < 20; k++) {
                Vector2 v = Main.rand.NextVector2Circular(7f, 7f);
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame, v, 80, default, 1.6f);
                d.noGravity = true;
            }
            Projectile.netUpdate = true;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            if (IsReflected) return;
            Vector2 push = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            target.velocity.X = push.X * 15.5f;
            target.velocity.Y = -6.5f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (IsReflected && target.ModNPC is ApexPharaohNPC windBoss) {
                windBoss.OnReflectedGaleHit(target);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Color outer = IsReflected ? Color.Gold : new Color(90, 245, 205);
            Color inner = Color.White;
            float rot = Projectile.rotation;
            Vector2 fwd = rot.ToRotationVector2();
            Vector2 perp = new Vector2(-fwd.Y, fwd.X);

            for (int i = -3; i <= 3; i++) {
                Vector2 p = pos + perp * (i * 8f) - fwd * (Math.Abs(i) * 4f);
                Main.spriteBatch.Draw(pixel, p, new Rectangle(0, 0, 1, 1), outer * 0.9f, rot, new Vector2(0.5f, 0.5f), new Vector2(14f, 11f), SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(pixel, p + fwd * 3f, new Rectangle(0, 0, 1, 1), inner, rot, new Vector2(0.5f, 0.5f), new Vector2(6f, 6f), SpriteEffects.None, 0f);
            }
            return false;
        }
    }

    public class GlacialShatterBoulderProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CultistBossIceMist;

        public override void SetDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = true;
            Projectile.timeLeft = 180;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            Projectile.rotation += 0.12f;
            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch, 0f, 0f, 100, Color.Cyan, 1.6f);
                d.noGravity = true;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity) {
            SoundEngine.PlaySound(SoundID.Item27, Projectile.Center);
            if (Main.netMode != NetmodeID.MultiplayerClient) {
                for (int i = 0; i < 8; i++) {
                    Vector2 shardVel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi / 8f * i) * 7.5f;
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, shardVel, ProjectileID.FrostShard, Projectile.damage, 0f, Main.myPlayer);
                }
            }
            return true;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            target.AddBuff(BuffID.Chilled, 180);
            target.AddBuff(BuffID.Frostburn, 180);
        }
    }

    public class RisingMagmaGeyserProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.DD2BetsyFlameBreath;

        public override void SetDefaults() {
            Projectile.width = 48;
            Projectile.height = 72;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 200;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            Projectile.velocity = Vector2.Zero;
            for (int i = 0; i < 4; i++) {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Lava, Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-7f, -2f), 100, default, 2.2f);
                d.noGravity = true;
            }
        }
    }

    /// <summary>
    /// Act 6 Molten Rancor's delayed ground aftershock fissure: telegraphs for 50 ticks, then erupts upward!
    /// </summary>
    public class MoltenAftershockProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Boulder;

        private bool IsErupting => Projectile.timeLeft <= 35;

        public override void SetDefaults() {
            Projectile.width = 52;
            Projectile.height = 140;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 85;
            Projectile.penetrate = -1;
        }

        public override bool CanHitPlayer(Player target) => IsErupting;

        public override void AI() {
            Projectile.velocity = Vector2.Zero;
            if (!IsErupting) {
                if (Main.rand.NextBool(2)) {
                    Dust d = Dust.NewDustPerfect(Projectile.Bottom + new Vector2(Main.rand.NextFloat(-24f, 24f), -4f), DustID.Torch, new Vector2(0f, -2.5f), 80, default, 1.4f);
                    d.noGravity = true;
                }
            } else {
                if (Projectile.timeLeft == 35) {
                    SoundEngine.PlaySound(SoundID.Item14, Projectile.Bottom);
                }
                for (int i = 0; i < 4; i++) {
                    Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Lava, Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-9f, -3f), 80, default, 2.1f);
                    d.noGravity = true;
                }
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 bottom = Projectile.Bottom - Main.screenPosition;
            if (!IsErupting) {
                float pulse = 0.45f + 0.45f * (float)Math.Sin(Main.GameUpdateCount * 0.6f);
                Main.spriteBatch.Draw(pixel, bottom + new Vector2(0f, -4f), new Rectangle(0, 0, 1, 1), Color.OrangeRed * pulse, 0f, new Vector2(0.5f, 0.5f), new Vector2(54f, 10f), SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(pixel, bottom + new Vector2(0f, -70f), new Rectangle(0, 0, 1, 1), Color.Orange * (pulse * 0.35f), 0f, new Vector2(0.5f, 0.5f), new Vector2(4f, 130f), SpriteEffects.None, 0f);
            } else {
                Main.spriteBatch.Draw(pixel, bottom + new Vector2(0f, -70f), new Rectangle(0, 0, 1, 1), new Color(255, 85, 20, 210), 0f, new Vector2(0.5f, 0.5f), new Vector2(44f, 140f), SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(pixel, bottom + new Vector2(0f, -70f), new Rectangle(0, 0, 1, 1), new Color(255, 225, 110, 240), 0f, new Vector2(0.5f, 0.5f), new Vector2(18f, 132f), SpriteEffects.None, 0f);
            }
            return false;
        }
    }

    /// <summary>
    /// Act 7 Ollin's wide obsidian-cyan greatsword wave following his Artorias somersault slam.
    /// </summary>
    public class BuriedWeaponWaveProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.TerraBlade2;

        public override void SetDefaults() {
            Projectile.width = 40;
            Projectile.height = 68;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 110;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Granite, -Projectile.velocity.X * 0.2f, 0f, 80, Color.Cyan, 1.4f);
            d.noGravity = true;
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            float rot = Projectile.rotation;
            Vector2 fwd = rot.ToRotationVector2();
            Vector2 perp = new Vector2(-fwd.Y, fwd.X);
            for (int i = -4; i <= 4; i++) {
                Vector2 p = pos + perp * (i * 8f) - fwd * (Math.Abs(i) * 3.5f);
                Main.spriteBatch.Draw(pixel, p, new Rectangle(0, 0, 1, 1), new Color(60, 185, 255, 210), rot, new Vector2(0.5f, 0.5f), new Vector2(14f, 10f), SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(pixel, p + fwd * 3f, new Rectangle(0, 0, 1, 1), Color.White, rot, new Vector2(0.5f, 0.5f), new Vector2(5f, 6f), SpriteEffects.None, 0f);
            }
            return false;
        }
    }

    public class ExpandingVoidCloudProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.SporeCloud;

        public override void SetDefaults() {
            Projectile.width = 48;
            Projectile.height = 48;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 360;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            Projectile.velocity *= 0.96f;
            Projectile.scale = Math.Min(3.2f, Projectile.scale + 0.0055f);
            Projectile.width = (int)(48 * Projectile.scale);
            Projectile.height = (int)(48 * Projectile.scale);

            if (Main.rand.NextBool(2)) {
                Vector2 offset = Main.rand.NextVector2Circular(Projectile.width * 0.5f, Projectile.height * 0.5f);
                Dust d = Dust.NewDustPerfect(Projectile.Center + offset, DustID.Shadowflame, Vector2.Zero, 150, Color.Purple, 1.8f);
                d.noGravity = true;
            }
        }
    }

    #endregion

    #region Boss Base Class (Universal Scaling & Act Boss Unique Drops)

    public abstract class ApexBossBase : ModNPC
    {
        public ref float AITimer => ref NPC.ai[0];
        public ref float AttackState => ref NPC.ai[1];
        public abstract int BossTier { get; }
        public virtual bool ShouldDropUniqueLoot() => !SubworldSystem.IsActive<BossRushArenaSubworld>();

        public override void SetStaticDefaults() {
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.CantTakeLunchMoney[Type] = true;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
            NPC.lifeMax = (int)(NPC.lifeMax * 0.75f * balance);
            NPC.damage = (int)(NPC.damage * 0.65f);
        }

        public override bool CheckActive() => false;

        protected Player GetTarget() {
            if (NPC.target < 0 || NPC.target == 255 || Main.player[NPC.target].dead || !Main.player[NPC.target].active) {
                NPC.TargetClosest();
            }
            return Main.player[NPC.target];
        }

        protected Vector2 GetArenaCenter() {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>()) {
                return new Vector2(
                    BossRushArenaSubworld.ArenaCenterX * 16f,
                    ((BossRushArenaSubworld.CeilingY + BossRushArenaSubworld.FloorY) * 0.5f) * 16f
                );
            }
            if (NPC.ai[2] > 0 && NPC.ai[3] > 0) {
                return new Vector2(NPC.ai[2] * 16f, (NPC.ai[3] - 18f) * 16f);
            }
            return new Vector2(BossDomainSubworld.ArenaCenterTileX * 16f, BossDomainSubworld.ArenaCenterTileY * 16f);
        }

        protected float GetArenaFloorY() {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>()) {
                return BossRushArenaSubworld.FloorY * 16f;
            }
            if (NPC.ai[3] > 0) return NPC.ai[3] * 16f;
            return (BossDomainSubworld.ArenaCenterTileY + BossDomainSubworld.ArenaHalfHeight) * 16f;
        }

        public float GetArenaHalfWidth() {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>()) {
                return ((BossRushArenaSubworld.ArenaRightX - BossRushArenaSubworld.ArenaLeftX) * 0.5f) * 16f;
            }
            return BossDomainSubworld.ArenaHalfWidth * 16f;
        }

        public float GetArenaHalfHeight() {
            if (SubworldSystem.IsActive<BossRushArenaSubworld>()) {
                return ((BossRushArenaSubworld.FloorY - BossRushArenaSubworld.CeilingY) * 0.5f) * 16f;
            }
            return BossDomainSubworld.ArenaHalfHeight * 16f;
        }

        public override void OnKill() {
            if (Main.netMode == NetmodeID.MultiplayerClient || !ShouldDropUniqueLoot())
                return;

            int wItem = BossTier switch {
                1 => ModContent.ItemType<TheLeviathan>(),
                2 => ModContent.ItemType<Faultline>(),
                3 => ModContent.ItemType<SunscorchedKhopesh>(),
                4 => ModContent.ItemType<PrismaticEdge>(),
                5 => ModContent.ItemType<Avalanche>(),
                6 => ModContent.ItemType<CruciblesWrath>(),
                7 => ModContent.ItemType<KineticCrusher>(),
                _ => ModContent.ItemType<Vesperbloom>()
            };
            int rItem = BossTier switch {
                1 => ModContent.ItemType<WindripperEcho>(),
                2 => ModContent.ItemType<RubbleMaker>(),
                3 => ModContent.ItemType<DuneShredder>(),
                4 => ModContent.ItemType<HeavensMandate>(),
                5 => ModContent.ItemType<Hailstorm>(),
                6 => ModContent.ItemType<BrimstoneSalvo>(),
                7 => ModContent.ItemType<RailgunCore>(),
                _ => ModContent.ItemType<ToxicProliferator>()
            };
            int mItem = BossTier switch {
                1 => ModContent.ItemType<AstralBattery>(),
                2 => ModContent.ItemType<GeomancersOmen>(),
                3 => ModContent.ItemType<MirageWeaver>(),
                4 => ModContent.ItemType<SeraphsGaze>(),
                5 => ModContent.ItemType<AbsoluteZero>(),
                6 => ModContent.ItemType<PyromancersBrand>(),
                7 => ModContent.ItemType<GeodeChanneler>(),
                _ => ModContent.ItemType<VoidBlight>()
            };
            int sItem = BossTier switch {
                1 => ModContent.ItemType<SovereignChain>(),
                2 => ModContent.ItemType<MonolithCore>(),
                3 => ModContent.ItemType<PharaohsCurse>(),
                4 => ModContent.ItemType<SeraphimChime>(),
                5 => ModContent.ItemType<CryoHeart>(),
                6 => ModContent.ItemType<AshenLash>(),
                7 => ModContent.ItemType<MatrixOverlord>(),
                _ => ModContent.ItemType<FungalSymbiote>()
            };
            int dItem = BossTier switch {
                1 => ModContent.ItemType<MoonboundClaw>(),
                2 => ModContent.ItemType<VenomfangPelt>(),
                3 => ModContent.ItemType<JackalsMuzzle>(),
                4 => ModContent.ItemType<SilvermoonCrescent>(),
                5 => ModContent.ItemType<FenrirsMaw>(),
                6 => ModContent.ItemType<FangOfTheBloodMoon>(),
                7 => ModContent.ItemType<TectonicHide>(),
                _ => ModContent.ItemType<AlphasEclipse>()
            };
            int aItem = BossTier switch {
                1 => ModContent.ItemType<BronzePilum>(),
                2 => ModContent.ItemType<StormTippedJavelin>(),
                3 => ModContent.ItemType<ObsidianAtlatl>(),
                4 => ModContent.ItemType<HallowedSkewer>(),
                5 => ModContent.ItemType<GlacialTrident>(),
                6 => ModContent.ItemType<SunPiercerJavelin>(),
                7 => ModContent.ItemType<TlalocsFury>(),
                _ => ModContent.ItemType<SpearOfTheFiveSuns>()
            };
            int bItem = BossTier switch {
                1 => ModContent.ItemType<BonecleaverHatchets>(),
                2 => ModContent.ItemType<StonebreakerMaul>(),
                3 => ModContent.ItemType<GaleSplitterAxe>(),
                4 => ModContent.ItemType<Oathkeeper>(),
                5 => ModContent.ItemType<GlacialTomahawk>(),
                6 => ModContent.ItemType<CataclysmGreatmaul>(),
                7 => ModContent.ItemType<AncestorsWaraxe>(),
                _ => ModContent.ItemType<XibalbaWorldbreaker>()
            };
            int sbItem = BossTier switch {
                1 => ModContent.ItemType<DawnbreakerSigil>(),
                2 => ModContent.ItemType<TectonicCenser>(),
                3 => ModContent.ItemType<MirageRapier>(),
                4 => ModContent.ItemType<SeraphicPartisan>(),
                5 => ModContent.ItemType<PermafrostOath>(),
                6 => ModContent.ItemType<CrucibleFlail>(),
                7 => ModContent.ItemType<AethericNeedle>(),
                _ => ModContent.ItemType<EclipseSovereignHalberd>()
            };

            Player killer = (NPC.lastInteraction >= 0 && NPC.lastInteraction < Main.maxPlayers && Main.player[NPC.lastInteraction].active)
                ? Main.player[NPC.lastInteraction]
                : Main.LocalPlayer;

            string chosenClass = killer != null && killer.active
                ? killer.GetModPlayer<AtlasProgressionPlayer>().ChosenClass
                : "";

            int[] allEight = { wItem, rItem, mItem, sItem, dItem, aItem, sbItem, bItem };
            int classMatched = chosenClass switch {
                "Warrior" => wItem,
                "Ranger" => rItem,
                "Sorcerer" => mItem,
                "Summoner" => sItem,
                "Druid" => dItem,
                "Amazon" => aItem,
                "Spellblade" => sbItem,
                "Barbarian" => bItem,
                _ => allEight[Main.rand.Next(allEight.Length)]
            };

            int droppedWeapon = Main.rand.NextFloat() < 0.75f ? classMatched : allEight[Main.rand.Next(allEight.Length)];
            Item.NewItem(NPC.GetSource_Loot(), NPC.Hitbox, droppedWeapon);

            if (BossTier == 5 && Main.rand.NextFloat() < 0.35f) {
                int accId = chosenClass switch {
                    "Druid" => ModContent.ItemType<HeartOfTheFeralPack>(),
                    "Amazon" => ModContent.ItemType<QuiverOfTheAtlatl>(),
                    "Spellblade" => ModContent.ItemType<AmuletOfTheUnbrokenOath>(),
                    _ => new[] { ModContent.ItemType<HeartOfTheFeralPack>(), ModContent.ItemType<QuiverOfTheAtlatl>(), ModContent.ItemType<AmuletOfTheUnbrokenOath>() }[Main.rand.Next(3)]
                };
                Item.NewItem(NPC.GetSource_Loot(), NPC.Hitbox, accId);
            } else if (BossTier == 6 && Main.rand.NextFloat() < (chosenClass == "Spellblade" ? 0.35f : 0.12f)) {
                Item.NewItem(NPC.GetSource_Loot(), NPC.Hitbox, ModContent.ItemType<SunDevourersSeal>());
            } else if (BossTier == 7 && Main.rand.NextFloat() < 0.35f) {
                int accId = chosenClass switch {
                    "Druid" => ModContent.ItemType<EclipseTotem>(),
                    "Amazon" => ModContent.ItemType<ValkyriesGaleMantle>(),
                    "Spellblade" => ModContent.ItemType<CatalystOfTheEmptyWell>(),
                    _ => new[] { ModContent.ItemType<EclipseTotem>(), ModContent.ItemType<ValkyriesGaleMantle>(), ModContent.ItemType<CatalystOfTheEmptyWell>() }[Main.rand.Next(3)]
                };
                Item.NewItem(NPC.GetSource_Loot(), NPC.Hitbox, accId);
            }
        }
    }

    #endregion

    // ==========================================
    // ACT 1: OSSUARY OF MICTLAN
    // Phase 1 (100%->50%): Grounded Gravelord-style Mass of Skeletons & Bones charging side-to-side.
    // Phase 2 (<=50%): Bones shatter away to reveal a flying/strafing Crypt Imp that gathers & drops
    //                  3 large Bone Boulders; dodging all 3 exhausts the Imp into a low melee punish window!
    // ==========================================
    public class ApexSovereignNPC : ApexBossBase
    {
        public override int BossTier => 1;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.SkeletronHead;

        private bool _isPhase2Imp;
        private int _chargeDir = 1;
        private int _chargeCount;
        private int _bouldersDropped;
        private int _bouldersHitPlayer;
        private int _impState; // 0 = strafe/gather, 1 = dropping, 2 = exhausted rest window
        private int _impTimer;

        public void NotifyBoulderHitPlayer() => _bouldersHitPlayer++;

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = 1;
        }

        public override void SetDefaults() {
            NPC.width = 116;
            NPC.height = 128;
            NPC.damage = 42;
            NPC.defense = 16;
            NPC.lifeMax = 4800;
            NPC.HitSound = SoundID.NPCHit2;
            NPC.DeathSound = SoundID.NPCDeath2;
            NPC.boss = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            NPC.aiStyle = -1;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            if (_isPhase2Imp && _impState == 2) {
                modifiers.FinalDamage *= 1.25f;
            }
        }

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) {
                NPC.velocity *= 0.9f;
                return;
            }

            if (!_isPhase2Imp && NPC.life <= NPC.lifeMax * 0.50f) {
                _isPhase2Imp = true;
                NPC.noGravity = true;
                NPC.noTileCollide = true;
                NPC.width = 48;
                NPC.height = 56;
                NPC.defense = 10;
                _impState = 0;
                _impTimer = 55;
                _bouldersDropped = 0;
                _bouldersHitPlayer = 0;

                SoundEngine.PlaySound(SoundID.NPCDeath2, NPC.Center);
                CombatText.NewText(NPC.Hitbox, Color.OrangeRed, "THE BONES SHATTER - CRYPT IMP REVEALED!", dramatic: true);
                Main.NewText("[c/ff8844:The mass of bones falls away, exposing a frantic Crypt Imp! Dodge 3 Bone Boulders to exhaust it!]", 255, 165, 95);

                for (int i = 0; i < 40; i++) {
                    Vector2 v = Main.rand.NextVector2Circular(8f, 8f);
                    Dust d = Dust.NewDustPerfect(NPC.Center, DustID.Bone, v, 80, default, 1.8f);
                    d.noGravity = true;
                }
                NPC.velocity = new Vector2(0f, -8f);
                NPC.netUpdate = true;
                return;
            }

            if (!_isPhase2Imp) {
                RunPhase1BoneMassAI(player);
            } else {
                RunPhase2CryptImpAI(player);
            }
        }

        private void RunPhase1BoneMassAI(Player player) {
            AITimer++;
            Vector2 arenaCenter = GetArenaCenter();
            float halfW = GetArenaHalfWidth() - 96f;

            if (AttackState == 0) {
                NPC.velocity.X *= 0.85f;
                _chargeDir = player.Center.X >= NPC.Center.X ? 1 : -1;
                NPC.spriteDirection = _chargeDir;

                if (Main.rand.NextBool(2)) {
                    Dust d = Dust.NewDustDirect(NPC.Bottom - new Vector2(40, 14), 80, 14, DustID.Bone, -_chargeDir * 3f, -2f, 80, default, 1.4f);
                    d.noGravity = true;
                }

                if (AITimer >= 50) {
                    AITimer = 0;
                    AttackState = 1;
                    _chargeCount++;
                    SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.3f }, NPC.Center);
                }
            }
            else if (AttackState == 1) {
                NPC.spriteDirection = _chargeDir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, _chargeDir * 10.2f, 0.14f);

                if (Main.rand.NextBool(2)) {
                    Dust.NewDust(NPC.Bottom - new Vector2(36, 10), 72, 10, DustID.Bone, -_chargeDir * 2f, -2f, 80, default, 1.3f);
                }

                bool hitEdge = (_chargeDir > 0 && NPC.Center.X >= arenaCenter.X + halfW - 40f)
                    || (_chargeDir < 0 && NPC.Center.X <= arenaCenter.X - halfW + 40f)
                    || NPC.collideX;

                if (hitEdge || AITimer >= 105) {
                    AITimer = 0;
                    AttackState = 2;
                    NPC.velocity.X = -_chargeDir * 2.5f;
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);

                    if (_chargeCount % 2 == 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                        for (int i = -1; i <= 1; i++) {
                            Vector2 v = new Vector2(i * 4.2f - _chargeDir * 2f, -8.5f);
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Top, v, ProjectileID.Skull, NPC.damage / 2, 2f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                        }
                    }
                }
            }
            else {
                NPC.velocity.X *= 0.88f;
                if (AITimer >= 55) {
                    AITimer = 0;
                    AttackState = 0;
                }
            }
        }

        private void RunPhase2CryptImpAI(Player player) {
            NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;
            _impTimer--;

            if (_impState == 0) {
                Vector2 aimAbove = new Vector2(player.Center.X + (float)Math.Sin(Main.GameUpdateCount * 0.08f) * 85f, player.Center.Y - 235f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (aimAbove - NPC.Center) * 0.11f, 0.16f);

                if (Main.rand.NextBool(2)) {
                    Vector2 orbPos = NPC.Top + new Vector2(0f, -26f) + Main.rand.NextVector2Circular(36f, 36f);
                    Dust d = Dust.NewDustPerfect(orbPos, DustID.Bone, (NPC.Top + new Vector2(0f, -26f) - orbPos) * 0.12f, 80, default, 1.35f);
                    d.noGravity = true;
                }

                if (_impTimer <= 0) {
                    SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
                    if (Main.netMode != NetmodeID.MultiplayerClient) {
                        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Top + new Vector2(0f, -20f), new Vector2(player.velocity.X * 0.25f, 3.5f), ModContent.ProjectileType<BoneBoulderDropProj>(), NPC.damage / 2, 3f, Main.myPlayer, ai0: NPC.whoAmI);
                        if (p >= 0 && p < Main.maxProjectiles) Main.projectile[p].netUpdate = true;
                    }

                    _bouldersDropped++;
                    if (_bouldersDropped >= 3) {
                        _impState = 2;
                        bool cleanDodge = _bouldersHitPlayer == 0;
                        _impTimer = cleanDodge ? 210 : 115;
                        CombatText.NewText(NPC.Hitbox, cleanDodge ? Color.Gold : Color.Yellow, cleanDodge ? "3 DODGED! IMP EXHAUSTED (+25% DMG)" : "IMP CATCHING BREATH!", dramatic: true);
                    } else {
                        _impState = 0;
                        _impTimer = 68;
                    }
                }
            }
            else if (_impState == 2) {
                float restY = GetArenaFloorY() - 56f;
                Vector2 restPos = new Vector2(NPC.Center.X, restY);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (restPos - NPC.Center) * 0.10f, 0.16f);

                if (Main.rand.NextBool(6)) {
                    Dust d = Dust.NewDustDirect(NPC.Top - new Vector2(10, 4), 20, 8, DustID.Smoke, 0f, -1.5f, 120, Color.LightGray, 1.2f);
                    d.noGravity = true;
                }

                if (_impTimer <= 0) {
                    _bouldersDropped = 0;
                    _bouldersHitPlayer = 0;
                    _impState = 0;
                    _impTimer = 65;
                    SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (!_isPhase2Imp) {
                Main.instance.LoadNPC(NPCID.SkeletronHead);
                Main.instance.LoadNPC(NPCID.ArmoredSkeleton);
                Main.instance.LoadItem(ItemID.Bone);
                Texture2D skullTex = TextureAssets.Npc[NPCID.SkeletronHead].Value;
                Texture2D skelTex = TextureAssets.Npc[NPCID.ArmoredSkeleton].Value;
                Texture2D boneTex = TextureAssets.Item[ItemID.Bone].Value;

                Vector2 basePos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY + 10f);
                int skelFrames = Math.Max(1, Main.npcFrameCount[NPCID.ArmoredSkeleton]);
                Rectangle skelRect = new Rectangle(0, 0, skelTex.Width, skelTex.Height / skelFrames);
                float rumble = AttackState == 1 ? (float)Math.Sin(Main.GameUpdateCount * 0.5f) * 4f : (float)Math.Sin(Main.GameUpdateCount * 0.12f) * 2f;

                spriteBatch.Draw(skelTex, basePos + new Vector2(-34f, 12f + rumble), skelRect, new Color(185, 195, 170), -0.25f, skelRect.Size() * 0.5f, 1.35f, SpriteEffects.FlipHorizontally, 0f);
                spriteBatch.Draw(skelTex, basePos + new Vector2(34f, 12f - rumble), skelRect, new Color(185, 195, 170), 0.25f, skelRect.Size() * 0.5f, 1.35f, SpriteEffects.None, 0f);

                for (int i = 0; i < 8; i++) {
                    float a = (MathHelper.TwoPi * i / 8f) + (AttackState == 1 ? Main.GameUpdateCount * 0.15f * _chargeDir : 0f);
                    Vector2 off = new Vector2((float)Math.Cos(a) * 46f, (float)Math.Sin(a) * 34f + 8f);
                    spriteBatch.Draw(boneTex, basePos + off, null, new Color(220, 215, 190), a, boneTex.Size() * 0.5f, 1.6f, SpriteEffects.None, 0f);
                }

                Color crownTint = AttackState == 0 ? Color.Lerp(drawColor, Color.Crimson, 0.35f) : new Color(215, 225, 195);
                spriteBatch.Draw(skullTex, basePos + new Vector2(0f, -18f + rumble), null, crownTint, NPC.velocity.X * 0.02f, skullTex.Size() * 0.5f, 1.38f, SpriteEffects.None, 0f);
                return false;
            }

            Main.instance.LoadNPC(NPCID.FireImp);
            Texture2D impTex = TextureAssets.Npc[NPCID.FireImp].Value;
            int impFrames = Math.Max(1, Main.npcFrameCount[NPCID.FireImp]);
            int impFrameH = impTex.Height / impFrames;
            int frameIdx = (_impState == 2) ? 0 : ((int)(Main.GameUpdateCount / 6) % Math.Min(4, impFrames));
            Rectangle impRect = new Rectangle(0, frameIdx * impFrameH, impTex.Width, impFrameH);

            Vector2 impPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Color impColor = _impState == 2 ? Color.Lerp(drawColor, Color.Gold, 0.45f) : new Color(255, 145, 95);
            spriteBatch.Draw(impTex, impPos, impRect, impColor, 0f, impRect.Size() * 0.5f, 1.45f, fx, 0f);

            if (_impState == 0) {
                Main.instance.LoadItem(ItemID.Skull);
                Texture2D skull = TextureAssets.Item[ItemID.Skull].Value;
                float gatherProgress = MathHelper.Clamp(1f - (_impTimer / 65f), 0.2f, 1f);
                spriteBatch.Draw(skull, impPos + new Vector2(0f, -34f), null, Color.White, Main.GameUpdateCount * 0.14f, skull.Size() * 0.5f, 1.8f * gatherProgress, SpriteEffects.None, 0f);
            }
            return false;
        }
    }

    // ==========================================
    // ACT 2: TEPEYOLLOTL, HEART OF STONE
    // ==========================================
    public class ApexColossusNPC : ApexBossBase
    {
        public override int BossTier => 2;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Golem;

        private float EscalationSpeed => 1f + (1f - MathHelper.Clamp(NPC.life / (float)Math.Max(1, NPC.lifeMax), 0f, 1f)) * 0.90f;
        private bool IsChargingBarrage => AttackState == 1 && AITimer >= 15 && AITimer < 48;
        private Vector2 GetHeadWorldCenter() => NPC.Center + new Vector2(0f, -66f * NPC.scale);

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Golem];
        }

        public override void SetDefaults() {
            NPC.width = 110;
            NPC.height = 148;
            NPC.damage = 58;
            NPC.defense = 28;
            NPC.lifeMax = 9200;
            NPC.HitSound = SoundID.NPCHit41;
            NPC.DeathSound = SoundID.NPCDeath43;
            NPC.boss = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            NPC.scale = 1.2f;
            AnimationType = NPCID.Golem;
        }

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) return;
            NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;

            float tempo = EscalationSpeed;
            AITimer += tempo;

            if (NPC.velocity.Y == 0f && AttackState != 1) {
                float speed = 3.6f * tempo;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, Math.Sign(player.Center.X - NPC.Center.X) * speed, 0.09f);
            }

            if (AttackState == 0) {
                if (AITimer >= 55f && NPC.velocity.Y == 0f) {
                    SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.25f }, NPC.Center);
                    NPC.velocity.Y = -15.2f;
                    NPC.velocity.X = MathHelper.Clamp((player.Center.X - NPC.Center.X) * 0.055f, -12.5f, 12.5f);
                    AttackState = 2;
                    AITimer = 0;
                }
            }
            else if (AttackState == 1) {
                NPC.velocity.X *= 0.85f;
                if (IsChargingBarrage && Main.rand.NextBool(2)) {
                    Vector2 headPos = GetHeadWorldCenter();
                    Dust d = Dust.NewDustPerfect(headPos + Main.rand.NextVector2Circular(20f, 14f), DustID.GoldFlame, Vector2.Zero, 80, default, 1.45f);
                    d.noGravity = true;
                }

                if (AITimer >= 48f && Main.netMode != NetmodeID.MultiplayerClient) {
                    Vector2 headPos = GetHeadWorldCenter();
                    SoundEngine.PlaySound(SoundID.Item33, headPos);
                    Vector2 eyeDir = (player.Center - headPos).SafeNormalize(Vector2.UnitX);
                    int fan = tempo > 1.45f ? 2 : 1;
                    for (int i = -fan; i <= fan; i++) {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), headPos, eyeDir.RotatedBy(i * 0.16f) * (8.5f + tempo * 1.4f), ProjectileID.EyeBeam, NPC.damage / 2, 0f, Main.myPlayer);
                    }

                    Vector2 leftFist = NPC.Center + new Vector2(-80f, -8f);
                    Vector2 rightFist = NPC.Center + new Vector2(80f, -8f);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), leftFist, (player.Center - leftFist).SafeNormalize(-Vector2.UnitX) * 8.5f, ProjectileID.Fireball, NPC.damage / 2, 2f, Main.myPlayer);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), rightFist, (player.Center - rightFist).SafeNormalize(Vector2.UnitX) * 8.5f, ProjectileID.Fireball, NPC.damage / 2, 2f, Main.myPlayer);

                    AITimer = 0;
                    AttackState = 0;
                }
            }
            else if (AttackState == 2) {
                if (NPC.velocity.Y == 0f && (NPC.oldVelocity.Y > 2.5f || AITimer > 85f)) {
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);
                    for (int i = 0; i < 32; i++) {
                        Dust.NewDust(NPC.Bottom - new Vector2(56, 8), 112, 16, DustID.Lihzahrd, Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-5f, 0f), 100, default, 2f);
                    }
                    if (Main.netMode != NetmodeID.MultiplayerClient) {
                        float waveSpeed = 8.2f + (tempo - 1f) * 3.5f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(0, -16), new Vector2(waveSpeed, 0f), ModContent.ProjectileType<TectonicShockwaveProj>(), NPC.damage / 2, 0f, Main.myPlayer);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(0, -16), new Vector2(-waveSpeed, 0f), ModContent.ProjectileType<TectonicShockwaveProj>(), NPC.damage / 2, 0f, Main.myPlayer);
                    }
                    AITimer = 0;
                    AttackState = 1;
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Main.instance.LoadNPC(NPCID.Golem);
            Main.instance.LoadNPC(NPCID.GolemHeadFree);
            Main.instance.LoadNPC(NPCID.GolemFistLeft);

            Texture2D bodyTex = TextureAssets.Npc[NPCID.Golem].Value;
            Texture2D headTex = TextureAssets.Npc[NPCID.GolemHeadFree].Value;
            Texture2D fistTex = TextureAssets.Npc[NPCID.GolemFistLeft].Value;

            Vector2 bodyDrawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY + 8f);
            Vector2 bodyOrigin = new Vector2(bodyTex.Width * 0.5f, (bodyTex.Height / Main.npcFrameCount[Type]) * 0.5f);

            float punchBoost = IsChargingBarrage ? 26f : (float)Math.Sin(Main.GameUpdateCount * 0.08f * EscalationSpeed) * 16f;
            Rectangle fistRect = new Rectangle(0, 0, fistTex.Width, fistTex.Height / Main.npcFrameCount[NPCID.GolemFistLeft]);
            spriteBatch.Draw(fistTex, bodyDrawPos + new Vector2(-74f * NPC.scale - punchBoost, -8f), fistRect, drawColor, 0f, fistRect.Size() * 0.5f, NPC.scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(fistTex, bodyDrawPos + new Vector2(74f * NPC.scale + punchBoost, -8f), fistRect, drawColor, 0f, fistRect.Size() * 0.5f, NPC.scale, SpriteEffects.FlipHorizontally, 0f);

            spriteBatch.Draw(bodyTex, bodyDrawPos, NPC.frame, drawColor, NPC.rotation, bodyOrigin, NPC.scale, SpriteEffects.None, 0f);

            int headFrames = Math.Max(1, Main.npcFrameCount[NPCID.GolemHeadFree]);
            int headFrameH = headTex.Height / headFrames;
            int headFrameIdx = (IsChargingBarrage || NPC.life < NPC.lifeMax * 0.5f) && headFrames > 1 ? 1 : 0;
            Rectangle headRect = new Rectangle(0, headFrameIdx * headFrameH, headTex.Width, headFrameH);
            Vector2 headDrawPos = GetHeadWorldCenter() - screenPos + new Vector2(0f, NPC.gfxOffY + (float)Math.Sin(Main.GameUpdateCount * 0.12f) * 2.5f);
            Color headColor = IsChargingBarrage ? Color.Lerp(drawColor, Color.Gold, 0.5f) : drawColor;

            spriteBatch.Draw(headTex, headDrawPos, headRect, headColor, 0f, headRect.Size() * 0.5f, NPC.scale, SpriteEffects.None, 0f);
            return false;
        }
    }

    // ==========================================
    // ACT 3: EHECATL, SOVEREIGN OF GALES (Wind Sorcerer)
    // ==========================================
    public class ApexPharaohNPC : ApexBossBase
    {
        public override int BossTier => 3;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.SandElemental;

        private int _staggerTimer;
        private int _tornadoCooldown = 120;
        private int _galeWaveCooldown = 95;
        private int _galeTelegraphTimer;
        private Vector2 _galeAimDir;

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.SandElemental];
        }

        public override void SetDefaults() {
            NPC.width = 70;
            NPC.height = 110;
            NPC.damage = 74;
            NPC.defense = 24;
            NPC.lifeMax = 13500;
            NPC.HitSound = SoundID.NPCHit23;
            NPC.DeathSound = SoundID.NPCDeath26;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            AnimationType = NPCID.SandElemental;
        }

        public void OnReflectedGaleHit(NPC self) {
            _staggerTimer = 140;
            int bonusRecoil = Math.Max(250, (int)(self.lifeMax * 0.05f));
            self.life = Math.Max(1, self.life - bonusRecoil);
            CombatText.NewText(self.Hitbox, Color.Cyan, $"WIND RECOIL! -{bonusRecoil} (STAGGERED)", dramatic: true);
            SoundEngine.PlaySound(SoundID.Item122, self.Center);

            int tornadoType = ModContent.ProjectileType<GalePillarTornadoProj>();
            for (int i = 0; i < Main.maxProjectiles; i++) {
                if (Main.projectile[i].active && Main.projectile[i].type == tornadoType) {
                    Main.projectile[i].Kill();
                }
            }
            self.netUpdate = true;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            if (_staggerTimer > 0) modifiers.FinalDamage *= 1.35f;
        }

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) return;
            NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;

            if (_staggerTimer > 0) {
                _staggerTimer--;
                NPC.velocity *= 0.85f;
                return;
            }

            Vector2 center = GetArenaCenter();
            float angle = Main.GameUpdateCount * 0.028f;
            Vector2 hover = center + new Vector2((float)Math.Cos(angle) * 260f, (float)Math.Sin(angle * 2f) * 110f - 60f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (hover - NPC.Center) * 0.06f, 0.12f);

            if (--_tornadoCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                _tornadoCooldown = 360;
                int tornadoType = ModContent.ProjectileType<GalePillarTornadoProj>();
                int existing = 0;
                for (int i = 0; i < Main.maxProjectiles; i++) {
                    if (Main.projectile[i].active && Main.projectile[i].type == tornadoType) existing++;
                }

                if (existing < 2) {
                    SoundEngine.PlaySound(SoundID.Item122, NPC.Center);
                    float edgeDist = GetArenaHalfWidth() - 160f;
                    float midArenaY = center.Y;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(center.X - edgeDist, midArenaY), Vector2.Zero, tornadoType, NPC.damage / 2, 4f, Main.myPlayer, ai0: center.X);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(center.X + edgeDist, midArenaY), Vector2.Zero, tornadoType, NPC.damage / 2, 4f, Main.myPlayer, ai0: center.X);
                    CombatText.NewText(NPC.Hitbox, new Color(130, 250, 220), "GALE WALLS CLOSING IN!", dramatic: false);
                }
            }

            if (_galeTelegraphTimer > 0) {
                _galeTelegraphTimer--;
                NPC.velocity *= 0.8f;
                if (_galeTelegraphTimer == 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                    SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, _galeAimDir * 11.5f, ModContent.ProjectileType<ReflectableGaleWaveProj>(), NPC.damage / 2, 6f, Main.myPlayer, ai0: NPC.whoAmI);
                }
            }
            else if (--_galeWaveCooldown <= 0) {
                _galeWaveCooldown = 135;
                _galeTelegraphTimer = 36;
                _galeAimDir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.25f }, NPC.Center);
                CombatText.NewText(NPC.Hitbox, Color.Cyan, "DASH TO DEFLECT GALE!", dramatic: false);
            }

            AITimer++;
            if (AITimer >= 180) {
                AITimer = 0;
                if (Vector2.Distance(player.Center, NPC.Center) < 220f && player.dashDelay >= 0) {
                    Vector2 push = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    player.velocity += push * 11f + new Vector2(0f, -4f);
                    SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.6f }, NPC.Center);
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Main.instance.LoadNPC(NPCID.SandElemental);
            Texture2D tex = TextureAssets.Npc[NPCID.SandElemental].Value;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 origin = new Vector2(tex.Width * 0.5f, (tex.Height / Main.npcFrameCount[Type]) * 0.5f);
            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0, NPC.gfxOffY);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            if (_galeTelegraphTimer > 0) {
                Vector2 end = drawPos + _galeAimDir * 360f;
                Vector2 d = end - drawPos;
                spriteBatch.Draw(pixel, drawPos, new Rectangle(0, 0, 1, 1), Color.Cyan * 0.65f, (float)Math.Atan2(d.Y, d.X), new Vector2(0f, 0.5f), new Vector2(d.Length(), 4f), SpriteEffects.None, 0f);
            }

            Color bodyCol = _staggerTimer > 0 ? Color.Gold : new Color(145, 250, 225);
            spriteBatch.Draw(tex, drawPos, NPC.frame, bodyCol, NPC.rotation, origin, NPC.scale * 1.08f, fx, 0f);
            return false;
        }
    }

    // ==========================================
    // TIER 4: QUETZAL'S TRIUMVIRATE (Lunar Cultist + 3 Damageable Skeletron Deity Heads)
    // ==========================================
    public class QuetzalDeityHeadNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.SkeletronHead;

        public int OwnerWhoAmI { get => (int)NPC.ai[0]; set => NPC.ai[0] = value; }
        public int SlotIndex { get => (int)NPC.ai[1]; set => NPC.ai[1] = value; }
        public bool IsSpectralPhase2 { get => NPC.ai[2] == 1f; set => NPC.ai[2] = value ? 1f : 0f; }

        public bool GridTelegraphActive;
        public bool GridFiringActive;
        public Vector2 GridBeamStart;
        public Vector2 GridBeamEnd;
        public float GridBeamAngle;

        private int _phase1AttackTimer;
        private int _phase1TelegraphTimer;
        private Vector2 _phase1AimDir;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.SkeletronHead];
            NPCID.Sets.CantTakeLunchMoney[Type] = true;
            NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = 76;
            NPC.height = 84;
            NPC.damage = 74;
            NPC.defense = 26;
            NPC.lifeMax = 4200;
            NPC.HitSound = SoundID.NPCHit2;
            NPC.DeathSound = SoundID.NPCDeath2;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.lavaImmune = true;
            NPC.trapImmune = true;
            NPC.boss = false;
            NPC.aiStyle = -1;
        }

        public override bool CheckActive() => false;

        private bool TryGetOwner(out NPC ownerNpc, out ApexSeraphNPC ownerBoss)
        {
            ownerNpc = null;
            ownerBoss = null;
            if (OwnerWhoAmI < 0 || OwnerWhoAmI >= Main.maxNPCs) return false;
            NPC candidate = Main.npc[OwnerWhoAmI];
            if (!candidate.active || candidate.ModNPC is not ApexSeraphNPC boss) return false;
            ownerNpc = candidate;
            ownerBoss = boss;
            return true;
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            MirrorDamageToPriest(damageDone);
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            MirrorDamageToPriest(damageDone);
        }

        private void MirrorDamageToPriest(int damageDone)
        {
            if (IsSpectralPhase2 || damageDone <= 0) return;
            if (!TryGetOwner(out NPC ownerNpc, out _)) return;

            int mirrored = Math.Max(1, (int)(damageDone * 0.85f));
            int phase2Floor = Math.Max(1, ownerNpc.lifeMax / 2);
            if (ownerNpc.life > phase2Floor)
            {
                ownerNpc.life = Math.Max(phase2Floor, ownerNpc.life - mirrored);
                ownerNpc.netUpdate = true;
            }
        }

        public override bool CheckDead()
        {
            if (!IsSpectralPhase2 && TryGetOwner(out NPC ownerNpc, out ApexSeraphNPC boss))
            {
                SoundEngine.PlaySound(SoundID.NPCDeath2, NPC.Center);
                for (int i = 0; i < 24; i++)
                {
                    Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * Main.rand.NextFloat(4f, 8f);
                    Dust d = Dust.NewDustPerfect(NPC.Center, DustID.PinkTorch, vel, 80, new Color(255, 45, 130), 1.8f);
                    d.noGravity = true;
                }
                CombatText.NewText(NPC.Hitbox, new Color(255, 80, 160), "MASK SHATTERED!", dramatic: true);

                IsSpectralPhase2 = true;
                NPC.life = NPC.lifeMax;
                NPC.dontTakeDamage = true;
                boss.OnDeityHeadShattered(SlotIndex);
                NPC.netUpdate = true;
                return false;
            }
            return base.CheckDead();
        }

        public override void AI()
        {
            if (!TryGetOwner(out NPC ownerNpc, out ApexSeraphNPC boss))
            {
                for (int i = 0; i < 16; i++)
                {
                    Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PinkTorch, Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-5f, 5f), 80, new Color(255, 45, 130), 1.6f);
                    d.noGravity = true;
                }
                NPC.active = false;
                return;
            }

            NPC.scale = SlotIndex == 0 ? 1.62f : 1.32f;
            Player target = boss.CurrentTargetPlayer;
            if (target == null || !target.active || target.dead)
            {
                NPC.velocity *= 0.85f;
                return;
            }

            if (boss.IsPhase2)
            {
                IsSpectralPhase2 = true;
                NPC.dontTakeDamage = true;
                NPC.damage = 0;
                RunSpectralGridAI(boss, target);
                return;
            }

            Vector2 triadOffset = SlotIndex switch
            {
                0 => new Vector2(0f, -170f),
                1 => new Vector2(-215f, -18f),
                _ => new Vector2(215f, -18f)
            };
            float bob = (float)Math.Sin(Main.GameUpdateCount * 0.055f + SlotIndex * 2.1f) * 14f;
            Vector2 desiredPos = ownerNpc.Center + triadOffset + new Vector2(0f, bob);

            NPC.velocity = Vector2.Lerp(NPC.velocity, (desiredPos - NPC.Center) * 0.12f, 0.18f);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, SlotIndex == 1 ? 0.14f : (SlotIndex == 2 ? -0.14f : 0f), 0.12f);

            if (IsSpectralPhase2)
            {
                NPC.dontTakeDamage = true;
                NPC.damage = 0;
                return;
            }

            NPC.dontTakeDamage = false;
            NPC.damage = 74;

            _phase1AttackTimer++;
            int fireCadence = 150 + SlotIndex * 25;

            if (_phase1TelegraphTimer > 0)
            {
                _phase1TelegraphTimer--;
                if (_phase1TelegraphTimer == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    FirePhase1HeadAttack(ownerNpc, target);
                }
                return;
            }

            if (_phase1AttackTimer >= fireCadence)
            {
                _phase1AttackTimer = 0;
                _phase1TelegraphTimer = 36;
                _phase1AimDir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.25f, Volume = 0.65f }, NPC.Center);
            }
        }

        private void FirePhase1HeadAttack(NPC ownerNpc, Player target)
        {
            int projDmg = Math.Max(22, ownerNpc.damage / 2);
            Vector2 aim = _phase1AimDir.LengthSquared() > 0.01f ? _phase1AimDir : (target.Center - NPC.Center).SafeNormalize(Vector2.UnitY);

            if (SlotIndex == 0)
            {
                SoundEngine.PlaySound(SoundID.Item12, NPC.Center);
                for (int i = -1; i <= 1; i++)
                {
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim.RotatedBy(i * 0.20f) * 10.5f, ProjectileID.PinkLaser, projDmg, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                }
            }
            else if (SlotIndex == 1)
            {
                SoundEngine.PlaySound(SoundID.Item125, NPC.Center);
                for (int i = -1; i <= 1; i += 2)
                {
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim.RotatedBy(i * 0.14f) * 9.5f, ProjectileID.PhantasmalBolt, projDmg, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                }
            }
            else
            {
                SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
                int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim * 8.5f, ProjectileID.Skull, projDmg, 2f, Main.myPlayer);
                if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
            }
        }

        private void RunSpectralGridAI(ApexSeraphNPC boss, Player target)
        {
            Vector2 arenaCenter = boss.GetArenaAnchorCenter();
            float halfW = boss.GetArenaHalfWidth() - 96f;
            float halfH = boss.GetArenaHalfHeight() - 96f;

            if (boss.StaggerTimer > 0)
            {
                GridTelegraphActive = false;
                GridFiringActive = false;
                NPC.velocity *= 0.85f;
                return;
            }

            if (!boss.GridLockedPosition)
            {
                float t = Main.GameUpdateCount * 0.025f;
                Vector2 railPos = SlotIndex switch
                {
                    0 => new Vector2(arenaCenter.X + (float)Math.Sin(t) * (halfW * 0.72f), arenaCenter.Y - halfH + 36f),
                    1 => new Vector2(arenaCenter.X - halfW + 40f, arenaCenter.Y + (float)Math.Cos(t * 1.1f) * (halfH * 0.58f)),
                    _ => new Vector2(arenaCenter.X + halfW - 40f, arenaCenter.Y - (float)Math.Cos(t * 1.1f) * (halfH * 0.58f))
                };

                NPC.velocity = Vector2.Lerp(NPC.velocity, (railPos - NPC.Center) * 0.08f, 0.14f);
            }
            else
            {
                NPC.velocity *= 0.72f;
            }

            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.15f);

            if (boss.GridPhaseState == 1)
            {
                GridTelegraphActive = true;
                GridFiringActive = false;
                UpdateGridBeamGeometry(arenaCenter, halfW, halfH);
            }
            else if (boss.GridPhaseState == 2)
            {
                GridTelegraphActive = false;
                GridFiringActive = true;

                float hitPt = 0f;
                if (Collision.CheckAABBvLineCollision(target.Hitbox.TopLeft(), target.Hitbox.Size(), GridBeamStart, GridBeamEnd, 20f, ref hitPt))
                {
                    if (target.immuneTime <= 0)
                    {
                        target.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(40, boss.NPC.damage), target.Center.X >= NPC.Center.X ? 1 : -1);
                    }
                }
            }
            else
            {
                GridTelegraphActive = false;
                GridFiringActive = false;
            }
        }

        public void UpdateGridBeamGeometry(Vector2 arenaCenter, float halfW, float halfH)
        {
            GridBeamStart = NPC.Center;
            if (SlotIndex == 0)
            {
                GridBeamAngle = MathHelper.PiOver2;
                GridBeamEnd = new Vector2(NPC.Center.X, arenaCenter.Y + halfH + 80f);
            }
            else if (SlotIndex == 1)
            {
                GridBeamAngle = 0f;
                GridBeamEnd = new Vector2(arenaCenter.X + halfW + 80f, NPC.Center.Y);
            }
            else
            {
                GridBeamAngle = MathHelper.Pi;
                GridBeamEnd = new Vector2(arenaCenter.X - halfW - 80f, NPC.Center.Y);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Main.instance.LoadNPC(NPCID.SkeletronHead);
            Texture2D tex = TextureAssets.Npc[NPCID.SkeletronHead].Value;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 origin = tex.Size() * 0.5f;
            Vector2 drawCenter = NPC.Center - screenPos;

            if (GridTelegraphActive)
            {
                float pulse = 0.45f + 0.45f * (float)Math.Sin(Main.GameUpdateCount * 0.55f);
                DrawLine(spriteBatch, pixel, GridBeamStart - screenPos, GridBeamEnd - screenPos, new Color(255, 55, 145) * pulse, 5f);
            }
            else if (GridFiringActive)
            {
                DrawLine(spriteBatch, pixel, GridBeamStart - screenPos, GridBeamEnd - screenPos, new Color(255, 30, 130, 235), 26f);
                DrawLine(spriteBatch, pixel, GridBeamStart - screenPos, GridBeamEnd - screenPos, new Color(255, 225, 245, 255), 10f);
            }
            else if (_phase1TelegraphTimer > 0 && !IsSpectralPhase2)
            {
                float flash = 0.4f + 0.5f * (float)Math.Sin(Main.GameUpdateCount * 0.5f);
                DrawLine(spriteBatch, pixel, drawCenter, drawCenter + _phase1AimDir * 360f, new Color(255, 65, 140) * flash, 3.5f);
            }

            Color haloColor = IsSpectralPhase2 ? new Color(255, 35, 135, 150) : new Color(255, 30, 120, 115);
            Color bodyTint = IsSpectralPhase2 ? new Color(195, 45, 125, 170) : new Color(46, 36, 52, 255);

            spriteBatch.Draw(tex, drawCenter, null, haloColor, NPC.rotation, origin, NPC.scale * 1.09f, SpriteEffects.None, 0f);
            spriteBatch.Draw(tex, drawCenter, null, bodyTint, NPC.rotation, origin, NPC.scale, SpriteEffects.None, 0f);

            float eyeX = 13f * NPC.scale;
            float eyeY = -6f * NPC.scale;
            Vector2 leftEye = drawCenter + new Vector2(-eyeX, eyeY).RotatedBy(NPC.rotation);
            Vector2 rightEye = drawCenter + new Vector2(eyeX, eyeY).RotatedBy(NPC.rotation);
            float eyeSize = (GridFiringActive || _phase1TelegraphTimer > 0) ? 14f * NPC.scale : 9f * NPC.scale;

            DrawGlowDot(spriteBatch, pixel, leftEye, eyeSize, new Color(255, 40, 125));
            DrawGlowDot(spriteBatch, pixel, rightEye, eyeSize, new Color(255, 40, 125));
            DrawGlowDot(spriteBatch, pixel, leftEye, eyeSize * 0.45f, Color.White);
            DrawGlowDot(spriteBatch, pixel, rightEye, eyeSize * 0.45f, Color.White);

            return false;
        }

        private static void DrawLine(SpriteBatch sb, Texture2D pixel, Vector2 start, Vector2 end, Color color, float thickness)
        {
            Vector2 delta = end - start;
            float len = delta.Length();
            if (len < 1f) return;
            sb.Draw(pixel, start, new Rectangle(0, 0, 1, 1), color, (float)Math.Atan2(delta.Y, delta.X), new Vector2(0f, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0f);
        }

        private static void DrawGlowDot(SpriteBatch sb, Texture2D pixel, Vector2 center, float size, Color color)
        {
            sb.Draw(pixel, center, new Rectangle(0, 0, 1, 1), color, MathHelper.PiOver4, new Vector2(0.5f, 0.5f), new Vector2(size, size), SpriteEffects.None, 0f);
        }
    }

    public class ApexSeraphNPC : ApexBossBase
    {
        public override int BossTier => 4;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.CultistBoss;

        public bool IsPhase2 { get; private set; }
        public int GridPhaseState { get; private set; }
        public bool GridLockedPosition => GridPhaseState == 1 || GridPhaseState == 2;
        public int StaggerTimer { get; private set; }
        public Player CurrentTargetPlayer { get; private set; }

        private readonly int[] _headIndices = { -1, -1, -1 };
        private bool _headsSpawned;
        private int _gridCycleTimer = 110;
        private int _ritualCooldown = 380;
        private int _ritualChannelTimer;
        private int _ritualInterruptDmg;
        private int _burstCooldown = 95;

        public Vector2 GetArenaAnchorCenter() => GetArenaCenter();

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.CultistBoss];
        }

        public override void SetDefaults() {
            NPC.width = 42;
            NPC.height = 60;
            NPC.damage = 92;
            NPC.defense = 34;
            NPC.lifeMax = 19500;
            NPC.HitSound = SoundID.NPCHit55;
            NPC.DeathSound = SoundID.NPCDeath59;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.scale = 1.25f;
            NPC.aiStyle = -1;
        }

        public override void FindFrame(int frameHeight) {
            NPC.frameCounter += 0.16;
            int frames = Math.Max(1, Main.npcFrameCount[Type]);
            NPC.frame.Y = ((int)NPC.frameCounter % frames) * frameHeight;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            if (!IsPhase2) {
                int aliveHeads = CountAliveDamageableHeads();
                if (aliveHeads > 0) {
                    modifiers.FinalDamage *= (1f - aliveHeads * 0.20f);
                }
            }
            else if (StaggerTimer > 0) {
                modifiers.FinalDamage *= 1.35f;
            }
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone) {
            if (_ritualChannelTimer > 0) _ritualInterruptDmg += damageDone;
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone) {
            if (_ritualChannelTimer > 0) _ritualInterruptDmg += damageDone;
        }

        public void OnDeityHeadShattered(int slotIndex) {
            if (!IsPhase2 && CountAliveDamageableHeads() <= 0) {
                EnterPhase2();
            }
        }

        private int CountAliveDamageableHeads() {
            int alive = 0;
            for (int i = 0; i < 3; i++) {
                int idx = _headIndices[i];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && Main.npc[idx].ModNPC is QuetzalDeityHeadNPC head && !head.IsSpectralPhase2) {
                    alive++;
                }
            }
            return alive;
        }

        private void EnsureDeityHeadsSpawned() {
            if (_headsSpawned || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            _headsSpawned = true;
            int headType = ModContent.NPCType<QuetzalDeityHeadNPC>();
            Vector2[] offsets = { new Vector2(0f, -170f), new Vector2(-215f, -18f), new Vector2(215f, -18f) };

            for (int i = 0; i < 3; i++) {
                Vector2 spawnPos = NPC.Center + offsets[i];
                int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)spawnPos.X, (int)spawnPos.Y, headType, ai0: NPC.whoAmI, ai1: i);
                if (idx >= 0 && idx < Main.maxNPCs) {
                    NPC headNpc = Main.npc[idx];
                    headNpc.Center = spawnPos;
                    headNpc.lifeMax = Math.Max(1800, (int)(NPC.lifeMax * 0.22f));
                    headNpc.life = headNpc.lifeMax;
                    if (headNpc.ModNPC is QuetzalDeityHeadNPC headMod) {
                        headMod.OwnerWhoAmI = NPC.whoAmI;
                        headMod.SlotIndex = i;
                    }
                    headNpc.netUpdate = true;
                    _headIndices[i] = idx;
                }
            }
        }

        private void EnterPhase2() {
            if (IsPhase2) return;
            IsPhase2 = true;
            GridPhaseState = 0;
            _gridCycleTimer = 75;

            SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            CombatText.NewText(NPC.Hitbox, new Color(255, 65, 155), "THE TRIAD ASCENDS - LASER GRID!", dramatic: true);
            Main.NewText("[c/ff4599:Quetzal's Triad ascends to the sky edges - watch the glowing eye sightlines!]", 255, 95, 175);

            for (int i = 0; i < 3; i++) {
                int idx = _headIndices[i];
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && Main.npc[idx].ModNPC is QuetzalDeityHeadNPC head) {
                    head.IsSpectralPhase2 = true;
                    Main.npc[idx].dontTakeDamage = true;
                    Main.npc[idx].netUpdate = true;
                }
            }
        }

        public override void AI() {
            Player player = GetTarget();
            CurrentTargetPlayer = player;
            if (player == null || player.dead) {
                NPC.velocity *= 0.9f;
                return;
            }

            EnsureDeityHeadsSpawned();
            NPC.direction = player.Center.X >= NPC.Center.X ? 1 : -1;
            NPC.spriteDirection = NPC.direction;

            if (!IsPhase2 && (NPC.life <= NPC.lifeMax * 0.50f || CountAliveDamageableHeads() <= 0)) {
                EnterPhase2();
            }

            if (Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PinkTorch, 0f, -1.2f, 90, new Color(255, 45, 135), 1.3f);
                d.noGravity = true;
            }

            if (StaggerTimer > 0) {
                StaggerTimer--;
                NPC.velocity *= 0.82f;
                return;
            }

            Vector2 center = GetArenaCenter();

            if (!IsPhase2) {
                float hoverX = (float)Math.Sin(Main.GameUpdateCount * 0.025f) * 110f;
                float hoverY = (float)Math.Cos(Main.GameUpdateCount * 0.04f) * 28f + 30f;
                Vector2 targetPos = center + new Vector2(hoverX, hoverY);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (targetPos - NPC.Center) * 0.06f, 0.12f);

                if (--_burstCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                    _burstCooldown = 105;
                    SoundEngine.PlaySound(SoundID.Item12, NPC.Center);
                    Vector2 aim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    for (int i = -1; i <= 1; i++) {
                        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim.RotatedBy(i * 0.18f) * 9.5f, ProjectileID.PinkLaser, NPC.damage / 2, 2f, Main.myPlayer);
                        if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                    }
                }
                return;
            }

            if (_ritualChannelTimer > 0) {
                _ritualChannelTimer--;
                NPC.velocity *= 0.78f;
                int breakThreshold = Math.Max(450, (int)(NPC.lifeMax * 0.06f));
                if (_ritualInterruptDmg >= breakThreshold) {
                    _ritualChannelTimer = 0;
                    _ritualInterruptDmg = 0;
                    StaggerTimer = 150;
                    GridPhaseState = 0;
                    SoundEngine.PlaySound(SoundID.Item27, NPC.Center);
                    CombatText.NewText(NPC.Hitbox, Color.Cyan, "RITUAL BROKEN! (+35% DMG)", dramatic: true);
                    return;
                }

                if (_ritualChannelTimer == 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                    SoundEngine.PlaySound(SoundID.Item163, NPC.Center);
                    for (int i = 0; i < 12; i++) {
                        Vector2 dir = Vector2.UnitY.RotatedBy(MathHelper.TwoPi * i / 12f);
                        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, dir * 8.5f, ProjectileID.PhantasmalBolt, NPC.damage / 2, 2f, Main.myPlayer);
                        if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                    }
                }
                return;
            }

            _gridCycleTimer--;
            if (GridPhaseState == 0 && _gridCycleTimer <= 0) {
                GridPhaseState = 1;
                _gridCycleTimer = 52;
                SoundEngine.PlaySound(SoundID.Item15, NPC.Center);
            }
            else if (GridPhaseState == 1 && _gridCycleTimer <= 0) {
                GridPhaseState = 2;
                _gridCycleTimer = 46;
                SoundEngine.PlaySound(SoundID.Item163, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient) {
                    for (int i = 0; i < 3; i++) {
                        int idx = _headIndices[i];
                        if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && Main.npc[idx].ModNPC is QuetzalDeityHeadNPC head) {
                            Vector2 vel = head.GridBeamAngle.ToRotationVector2() * 14f;
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), head.NPC.Center, vel, ProjectileID.FairyQueenLance, NPC.damage / 2, 0f, Main.myPlayer, head.GridBeamAngle, 0.88f);
                        }
                    }
                }
            }
            else if (GridPhaseState == 2 && _gridCycleTimer <= 0) {
                GridPhaseState = 0;
                _gridCycleTimer = 105;
            }

            float t = Main.GameUpdateCount * 0.036f;
            Vector2 hover = center + new Vector2((float)Math.Sin(t) * 240f, (float)Math.Cos(t * 1.6f) * 90f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (hover - NPC.Center) * 0.07f, 0.14f);

            if (--_ritualCooldown <= 0) {
                _ritualCooldown = 520;
                _ritualChannelTimer = 150;
                _ritualInterruptDmg = 0;
                CombatText.NewText(NPC.Hitbox, new Color(255, 80, 165), "BLOOD-SUN RITUAL - INTERRUPT!", dramatic: true);
                SoundEngine.PlaySound(SoundID.Item28, NPC.Center);
                return;
            }

            if (--_burstCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                _burstCooldown = 88;
                SoundEngine.PlaySound(SoundID.Item12, NPC.Center);
                int bolts = 8;
                float rot0 = Main.GameUpdateCount * 0.05f;
                for (int i = 0; i < bolts; i++) {
                    Vector2 dir = (rot0 + MathHelper.TwoPi * i / bolts).ToRotationVector2();
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, dir * 8.5f, ProjectileID.PinkLaser, NPC.damage / 2, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Main.instance.LoadNPC(NPCID.CultistBoss);
            Texture2D tex = TextureAssets.Npc[NPCID.CultistBoss].Value;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 origin = NPC.frame.Size() * 0.5f;
            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            if (!IsPhase2) {
                for (int i = 0; i < 3; i++) {
                    int idx = _headIndices[i];
                    if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active && Main.npc[idx].ModNPC is QuetzalDeityHeadNPC head && !head.IsSpectralPhase2) {
                        Vector2 start = head.NPC.Center - screenPos;
                        Vector2 delta = drawPos - start;
                        if (delta.LengthSquared() > 4f) {
                            spriteBatch.Draw(pixel, start, new Rectangle(0, 0, 1, 1), new Color(255, 45, 145, 130), (float)Math.Atan2(delta.Y, delta.X), new Vector2(0f, 0.5f), new Vector2(delta.Length(), 3.5f), SpriteEffects.None, 0f);
                        }
                    }
                }
            }

            float haloRadius = _ritualChannelTimer > 0 ? 94f + (float)Math.Sin(Main.GameUpdateCount * 0.35f) * 12f : 56f;
            Color ringColor = StaggerTimer > 0 ? Color.Gold : new Color(255, 35, 135, 200);
            DrawRing(spriteBatch, pixel, drawPos, haloRadius, ringColor, _ritualChannelTimer > 0 ? 4f : 2.5f);

            Color bodyColor = StaggerTimer > 0 ? Color.Lerp(drawColor, Color.Gold, 0.55f) : new Color(55, 38, 65, 255);
            spriteBatch.Draw(tex, drawPos, NPC.frame, new Color(255, 40, 145, 130), 0f, origin, NPC.scale * 1.08f, fx, 0f);
            spriteBatch.Draw(tex, drawPos, NPC.frame, bodyColor, 0f, origin, NPC.scale, fx, 0f);
            return false;
        }

        private static void DrawRing(SpriteBatch sb, Texture2D pixel, Vector2 center, float radius, Color color, float thickness) {
            const int segs = 24;
            Vector2 prev = center + new Vector2(radius, 0f);
            for (int i = 1; i <= segs; i++) {
                float a = MathHelper.TwoPi * i / segs;
                Vector2 next = center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * radius;
                Vector2 d = next - prev;
                sb.Draw(pixel, prev, new Rectangle(0, 0, 1, 1), color, (float)Math.Atan2(d.Y, d.X), new Vector2(0f, 0.5f), new Vector2(d.Length(), thickness), SpriteEffects.None, 0f);
                prev = next;
            }
        }
    }

  // ==========================================
    // ACT 5: TRI-CREST QUETZAL (Tri-Elemental Mesoamerican Bird)
    // ==========================================
    public class ApexCryoTitanNPC : ApexBossBase
    {
        private const int FrameCount = 5;

        private const string FireTexturePath = "WarpedAtlas/Content/Assets/FireBirdBoss";
        private const string IceTexturePath = "WarpedAtlas/Content/Assets/IceBirdBoss";
        private const string LightningTexturePath = "WarpedAtlas/Content/Assets/LightningBirdBoss";

        public override int BossTier => 5;
        public override string Texture => FireTexturePath;

        private int _crestElement; // 0 = Lightning, 1 = Fire, 2 = Ice
        private int _crestTimer = 420;
        private int _attackCooldown = 75;
        private int _diveTicks;

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = FrameCount;

            if (!Main.dedServ) {
                ModContent.Request<Texture2D>(FireTexturePath, AssetRequestMode.AsyncLoad);
                ModContent.Request<Texture2D>(IceTexturePath, AssetRequestMode.AsyncLoad);
                ModContent.Request<Texture2D>(LightningTexturePath, AssetRequestMode.AsyncLoad);
            }
        }

        public override void SetDefaults() {
            NPC.width = 136;
            NPC.height = 104;
            NPC.damage = 112;
            NPC.defense = 42;
            NPC.lifeMax = 27000;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.scale = 1.08f;
            NPC.aiStyle = -1;
        }

        public override void FindFrame(int frameHeight) {
            int safeHeight = Math.Max(1, frameHeight);
            NPC.frameCounter += _diveTicks > 0 ? 0.30 : 0.18;
            NPC.frame.Y = ((int)NPC.frameCounter % FrameCount) * safeHeight;
            NPC.frame.Height = safeHeight;
        }

        private Vector2 GetMouthOrigin(Vector2 aimTarget) {
            float facingSign = NPC.spriteDirection == -1 ? 1f : -1f;
            Vector2 mouthOffset = new Vector2(facingSign * 68f, 6f);
            Vector2 origin = NPC.Center + mouthOffset;

            Vector2 toTarget = aimTarget - origin;
            if (toTarget.LengthSquared() > 0.001f) {
                origin += Vector2.Normalize(toTarget) * 8f;
            }
            return origin;
        }

        private string GetActiveElementTexturePath() => _crestElement switch {
            0 => LightningTexturePath,
            1 => FireTexturePath,
            _ => IceTexturePath
        };

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) return;
            NPC.spriteDirection = player.Center.X > NPC.Center.X ? -1 : 1;

            if (--_crestTimer <= 0) {
                _crestTimer = 420;
                _crestElement = (_crestElement + 1) % 3;
                _attackCooldown = 45;
                _diveTicks = 0;

                (string callout, Color col, float pitch, int dustId) = _crestElement switch {
                    0 => ("STORM CREST - TLALOC'S SPARK!", Color.Yellow, 0.35f, DustID.Electric),
                    1 => ("PYRE CREST - XIUHCOATL'S FLAME!", Color.OrangeRed, 0.05f, DustID.SolarFlare),
                    _ => ("GLACIER CREST - ITZTLI'S FROST!", Color.Cyan, -0.25f, DustID.IceTorch)
                };

                SoundEngine.PlaySound(SoundID.Roar with { Pitch = pitch }, NPC.Center);
                CombatText.NewText(NPC.Hitbox, col, callout, dramatic: true);
                for (int i = 0; i < 32; i++) {
                    Dust d = Dust.NewDustPerfect(NPC.Center, dustId, Main.rand.NextVector2Circular(8f, 8f), 80, default, 1.8f);
                    d.noGravity = true;
                }
            }

            if (Main.rand.NextBool(2)) {
                int dustId = _crestElement == 0 ? DustID.Electric : (_crestElement == 1 ? DustID.SolarFlare : DustID.IceTorch);
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, dustId, -NPC.velocity.X * 0.25f, 0.5f, 80, default, 1.45f);
                d.noGravity = true;
            }

            if (_diveTicks > 0) {
                _diveTicks--;
                if (_crestElement == 1 && _diveTicks % 8 == 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                    Vector2 mouthOrigin = GetMouthOrigin(player.Center);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), mouthOrigin, new Vector2(0f, 5.5f), ProjectileID.GreekFire1, NPC.damage / 2, 2f, Main.myPlayer);
                }
                return;
            }

            float t = Main.GameUpdateCount * 0.036f;
            Vector2 desired = player.Center + new Vector2((float)Math.Cos(t) * 320f, -210f + (float)Math.Sin(t * 2f) * 75f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (desired - NPC.Center).SafeNormalize(Vector2.UnitX) * 9.0f, 0.08f);

            if (--_attackCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                Vector2 mouthOrigin = GetMouthOrigin(player.Center);

                if (_crestElement == 0) {
                    _attackCooldown = 105;
                    SoundEngine.PlaySound(SoundID.Item93, NPC.Center);

                    for (int k = -1; k <= 1; k++) {
                        // Extend telegraph slightly below player feet so the warning beam reaches the arena floor
                        Vector2 targetPt = player.Center + new Vector2(k * 165f, 100f);
                        Vector2 skyPt = new Vector2(targetPt.X, player.Center.Y - 720f); // Off-screen above viewport
                        float windUpTicks = 32f + Math.Abs(k) * 6f;                     // Center strikes first, outer lanes 0.1s later

                        Projectile.NewProjectile(
                            NPC.GetSource_FromAI(),
                            skyPt,
                            Vector2.Zero,
                            ModContent.ProjectileType<TlalocArcVisualProj>(),
                            NPC.damage / 2, // Forwarded to ProjectileID.CultistBossLightningOrbArc in OnKill
                            0f,
                            Main.myPlayer,
                            ai0: targetPt.X,
                            ai1: targetPt.Y,
                            ai2: windUpTicks
                        );
                    }

                    NPC.velocity = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 14f;
                    _diveTicks = 28;
                }
                else if (_crestElement == 1) {
                    _attackCooldown = 90;
                    SoundEngine.PlaySound(SoundID.DD2_BetsyFireballShot, mouthOrigin);
                    for (int i = 0; i < 8; i++) {
                        Vector2 dir = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 8.5f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), mouthOrigin, dir, ProjectileID.CultistBossFireBall, NPC.damage / 2, 2f, Main.myPlayer);
                    }
                    float dirX = player.Center.X >= NPC.Center.X ? 1f : -1f;
                    NPC.velocity = new Vector2(dirX * 13.5f, 1.5f);
                    _diveTicks = 36;
                }
                else {
                    _attackCooldown = 85;
                    SoundEngine.PlaySound(SoundID.Item28, mouthOrigin);
                    Vector2 aim = (player.Center - mouthOrigin).SafeNormalize(Vector2.UnitY);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), mouthOrigin, aim * 9.5f, ModContent.ProjectileType<GlacialShatterBoulderProj>(), NPC.damage / 2, 2f, Main.myPlayer);
                    for (int i = -2; i <= 2; i++) {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), mouthOrigin, aim.RotatedBy(i * 0.18f) * 11f, ProjectileID.FrostBeam, NPC.damage / 2, 2f, Main.myPlayer);
                    }
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Texture2D sheetTex = ModContent.Request<Texture2D>(GetActiveElementTexturePath(), AssetRequestMode.ImmediateLoad).Value;

            int frameH = Math.Max(1, sheetTex.Height / FrameCount);
            int currentFrame = Math.Clamp(NPC.frame.Y / frameH, 0, FrameCount - 1);
            Rectangle frameRect = new Rectangle(0, currentFrame * frameH, sheetTex.Width, frameH);
            Vector2 origin = frameRect.Size() * 0.5f;
            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);

            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            // Pure drawColor preserves your Fire, Ice, and Lightning pixel palettes without washing them out
            spriteBatch.Draw(sheetTex, drawPos, frameRect, drawColor, NPC.rotation, origin, NPC.scale, fx, 0f);
            return false;
        }
    }

    // ==========================================
    // ACT 6: XIUHTECUHTLI, MOLTEN RANCOR (Ogre-Based Molten Demon)
    // ==========================================
    public class ApexInfernalNPC : ApexBossBase
    {
        public override int BossTier => 6;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.DD2OgreT2;

        private int _actionState;
        private int _actionTimer;
        private int _ogreFrameRow;

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.DD2OgreT2];
        }

        public override void SetDefaults() {
            NPC.width = 112;
            NPC.height = 136;
            NPC.damage = 142;
            NPC.defense = 48;
            NPC.lifeMax = 36000;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.boss = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            NPC.scale = 1.28f;
            NPC.aiStyle = -1;
        }

        public override void FindFrame(int frameHeight) {
            int maxRows = Math.Max(1, Main.npcFrameCount[NPCID.DD2OgreT2]);
            int animRows = _actionState == 0 ? Math.Min(6, maxRows) : Math.Min(5, maxRows);
            double rate = _actionState == 0 ? (Math.Abs(NPC.velocity.X) > 0.5f ? 0.20 : 0.08) : 0.18;
            NPC.frameCounter += rate;
            _ogreFrameRow = (int)NPC.frameCounter % Math.Max(1, animRows);
            NPC.frame.Y = _ogreFrameRow * frameHeight;
        }

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) return;
            NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;

            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Lava, 0f, -1.5f, 90, default, 1.6f);
                d.noGravity = true;
            }

            _actionTimer++;
            float rage = NPC.life < NPC.lifeMax * 0.5f ? 1.3f : 1f;

            if (_actionState == 0) {
                float targetSpeed = Math.Sign(player.Center.X - NPC.Center.X) * (4.4f * rage);
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, targetSpeed, 0.10f);

                if (_actionTimer >= (int)(65 / rage)) {
                    _actionTimer = 0;
                    AttackState++;
                    int pick = (int)(AttackState % 3);
                    _actionState = pick == 0 ? 1 : (pick == 1 ? 2 : 3);
                }
            }
            else if (_actionState == 1) {
                NPC.velocity.X *= 0.8f;
                if (_actionTimer == 1) {
                    SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.35f }, NPC.Center);
                    CombatText.NewText(NPC.Hitbox, Color.OrangeRed, "SEISMIC SLAM!", dramatic: false);
                }
                if (_actionTimer >= 38) {
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);
                    if (Main.netMode != NetmodeID.MultiplayerClient) {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(0, -16), new Vector2(9.5f, 0f), ModContent.ProjectileType<TectonicShockwaveProj>(), NPC.damage / 2, 4f, Main.myPlayer, ai0: 1f);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(0, -16), new Vector2(-9.5f, 0f), ModContent.ProjectileType<TectonicShockwaveProj>(), NPC.damage / 2, 4f, Main.myPlayer, ai0: 1f);

                        float floorY = GetArenaFloorY();
                        for (int k = -1; k <= 1; k++) {
                            float ax = player.Center.X + k * 195f;
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(ax, floorY - 70f), Vector2.Zero, ModContent.ProjectileType<MoltenAftershockProj>(), NPC.damage / 2, 4f, Main.myPlayer);
                        }
                    }
                    _actionTimer = 0;
                    _actionState = 0;
                }
            }
            else if (_actionState == 2) {
                if (_actionTimer == 1 && NPC.velocity.Y == 0f) {
                    SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.45f }, NPC.Center);
                    NPC.velocity.Y = -15.5f;
                    NPC.velocity.X = MathHelper.Clamp((player.Center.X - NPC.Center.X) * 0.055f, -12f, 12f);
                }
                if (_actionTimer > 15 && (NPC.velocity.Y == 0f || _actionTimer > 95)) {
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);
                    if (Main.netMode != NetmodeID.MultiplayerClient) {
                        for (int i = -2; i <= 2; i++) {
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(0f, -20f), new Vector2(i * 3.8f, -8.5f), ProjectileID.GreekFire1, NPC.damage / 2, 2f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                        }
                    }
                    _actionTimer = 0;
                    _actionState = 0;
                }
            }
            else {
                NPC.velocity.X *= 0.8f;
                if (_actionTimer == 1) {
                    SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
                    CombatText.NewText(NPC.Hitbox, Color.Orange, "LAVAPLUME ERUPTION!", dramatic: true);
                }
                if (_actionTimer >= 42 && Main.netMode != NetmodeID.MultiplayerClient) {
                    float floorY = GetArenaFloorY();
                    float centerX = GetArenaCenter().X;
                    for (int xOff = -460; xOff <= 460; xOff += 184) {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(centerX + xOff, floorY - 36f), Vector2.Zero, ModContent.ProjectileType<RisingMagmaGeyserProj>(), NPC.damage / 2, 2f, Main.myPlayer);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(centerX + xOff, floorY - 36f), new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), -9.5f), ProjectileID.BallofFire, NPC.damage / 2, 2f, Main.myPlayer);
                    }
                    _actionTimer = 0;
                    _actionState = 0;
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Main.instance.LoadNPC(NPCID.DD2OgreT2);
            Texture2D tex = TextureAssets.Npc[NPCID.DD2OgreT2].Value;

            const int ogreColumns = 5;
            int colW = tex.Width / ogreColumns;
            int totalRows = Math.Max(1, Main.npcFrameCount[NPCID.DD2OgreT2]);
            int rowH = tex.Height / totalRows;

            int colIdx = _actionState switch {
                1 => 2,
                2 => 1,
                3 => 3,
                _ => 0
            };
            int rowIdx = Math.Clamp(_ogreFrameRow, 0, totalRows - 1);

            Rectangle srcRect = new Rectangle(colIdx * colW, rowIdx * rowH, colW, rowH);
            Vector2 origin = new Vector2(colW * 0.5f, rowH * 0.5f);
            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY - 10f);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            Color glow = (_actionState == 1 || _actionState == 3) ? new Color(255, 110, 20, 175) : new Color(220, 55, 15, 110);
            Color body = new Color(255, 130, 70);
            spriteBatch.Draw(tex, drawPos, srcRect, glow, 0f, origin, NPC.scale * 1.06f, fx, 0f);
            spriteBatch.Draw(tex, drawPos, srcRect, body, 0f, origin, NPC.scale, fx, 0f);
            return false;
        }
    }

    // ==========================================
    // ACT 7: OLLIN, THE BURIED BLADE (Artorias-Style Obsidian Weapon Master)
    // ==========================================
    public class ApexGraniteCoreNPC : ApexBossBase
    {
        public override int BossTier => 7;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Paladin;

        private int _weaponStance;
        private int _stanceAttacksLeft = 2;
        private int _comboPhase;
        private int _comboTimer;
        private int _somersaultCount;
        private int _spearThrustsLeft;
        private Vector2 _lockedAim;

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Paladin];
        }

        public override void SetDefaults() {
            NPC.width = 64;
            NPC.height = 92;
            NPC.damage = 165;
            NPC.defense = 58;
            NPC.lifeMax = 47000;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.boss = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            NPC.scale = 1.35f;
            NPC.aiStyle = -1;
        }

        public override void FindFrame(int frameHeight) {
            if (_comboPhase == 2 && _weaponStance == 0) {
                NPC.frame.Y = 0;
                return;
            }
            NPC.frameCounter += Math.Abs(NPC.velocity.X) > 0.6f ? 0.22 : 0.08;
            int frames = Math.Max(1, Math.Min(6, Main.npcFrameCount[Type]));
            NPC.frame.Y = ((int)NPC.frameCounter % frames) * frameHeight;
        }

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) return;
            NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;

            _comboTimer++;
            bool enraged = NPC.life < NPC.lifeMax * 0.5f;

            if (_comboPhase == 0) {
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.25f);
                NPC.noGravity = false;
                float moveSpeed = enraged ? 6.6f : 5.4f;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, Math.Sign(player.Center.X - NPC.Center.X) * moveSpeed, 0.12f);

                if (_comboTimer >= (enraged ? 38 : 52)) {
                    _comboPhase = 1;
                    _comboTimer = 0;
                    _lockedAim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    _somersaultCount = enraged ? 2 : 1;
                    _spearThrustsLeft = 3;
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.15f }, NPC.Center);
                }
            }
            else if (_comboPhase == 1) {
                NPC.velocity.X *= 0.78f;
                _lockedAim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);

                if (_comboTimer >= (enraged ? 26 : 34)) {
                    _comboPhase = 2;
                    _comboTimer = 0;
                    BeginWeaponAttack(player);
                }
            }
            else if (_comboPhase == 2) {
                if (_weaponStance == 0) {
                    NPC.rotation += NPC.spriteDirection * 0.38f;
                    if (_comboTimer > 12 && (NPC.velocity.Y == 0f || _comboTimer > 65)) {
                        NPC.rotation = 0f;
                        SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);
                        if (Main.netMode != NetmodeID.MultiplayerClient) {
                            int dir = player.Center.X >= NPC.Center.X ? 1 : -1;
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(dir * 13.5f, 0f), ModContent.ProjectileType<BuriedWeaponWaveProj>(), NPC.damage / 2, 4f, Main.myPlayer);
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(-dir * 10.5f, 0f), ModContent.ProjectileType<BuriedWeaponWaveProj>(), NPC.damage / 2, 4f, Main.myPlayer);
                        }
                        if (--_somersaultCount > 0) {
                            _comboTimer = 0;
                            LaunchArtoriasSomersault(player);
                        } else {
                            FinishAttackBeat();
                        }
                    }
                }
                else if (_weaponStance == 1) {
                    NPC.noGravity = true;
                    if (_comboTimer % 18 == 1) {
                        Vector2 dashDir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                        NPC.velocity = dashDir * 16.5f;
                        SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
                        if (Main.netMode != NetmodeID.MultiplayerClient) {
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, dashDir * 14f, ProjectileID.JavelinHostile, NPC.damage / 2, 3f, Main.myPlayer);
                        }
                        _spearThrustsLeft--;
                    } else {
                        NPC.velocity *= 0.92f;
                    }

                    if (_spearThrustsLeft <= 0 && _comboTimer >= 54) {
                        NPC.noGravity = false;
                        FinishAttackBeat();
                    }
                }
                else if (_weaponStance == 2) {
                    if (_comboTimer == 1 && Main.netMode != NetmodeID.MultiplayerClient) {
                        SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
                        Vector2 aim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim.RotatedBy(-0.12f) * 12f, ProjectileID.PaladinsHammerHostile, NPC.damage / 2, 4f, Main.myPlayer);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim.RotatedBy(0.12f) * 12f, ProjectileID.PaladinsHammerHostile, NPC.damage / 2, 4f, Main.myPlayer);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(0, -16), new Vector2(10f, 0f), ModContent.ProjectileType<TectonicShockwaveProj>(), NPC.damage / 2, 3f, Main.myPlayer, ai0: 2f);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(0, -16), new Vector2(-10f, 0f), ModContent.ProjectileType<TectonicShockwaveProj>(), NPC.damage / 2, 3f, Main.myPlayer, ai0: 2f);
                    }
                    if (_comboTimer >= 36) FinishAttackBeat();
                }
                else {
                    if (_comboTimer == 16 && Main.netMode != NetmodeID.MultiplayerClient) {
                        SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
                        Vector2 aim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                        for (int i = -2; i <= 2; i++) {
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim.RotatedBy(i * 0.16f) * 13f, ProjectileID.JavelinHostile, NPC.damage / 2, 2f, Main.myPlayer);
                        }
                    }
                    if (_comboTimer >= 44) FinishAttackBeat();
                }
            }
            else {
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.25f);
                NPC.velocity.X *= 0.85f;
                if (_comboTimer >= (enraged ? 38 : 54)) {
                    _comboPhase = 0;
                    _comboTimer = 0;
                    if (--_stanceAttacksLeft <= 0) {
                        _weaponStance = (_weaponStance + 1) % 4;
                        _stanceAttacksLeft = 2;
                        string label = _weaponStance switch {
                            0 => "STANCE: OBSIDIAN GREATSWORD",
                            1 => "STANCE: FAULTLINE SPEAR",
                            2 => "STANCE: TECTONIC HAMMER",
                            _ => "STANCE: WAR JAVELIN"
                        };
                        CombatText.NewText(NPC.Hitbox, Color.Cyan, label, dramatic: false);
                        SoundEngine.PlaySound(SoundID.Item37, NPC.Center);
                    }
                }
            }
        }

        private void BeginWeaponAttack(Player player) {
            if (_weaponStance == 0) {
                LaunchArtoriasSomersault(player);
            } else if (_weaponStance == 3) {
                NPC.velocity.Y = -12.5f;
                NPC.velocity.X = -Math.Sign(player.Center.X - NPC.Center.X) * 5.5f;
            }
        }

        private void LaunchArtoriasSomersault(Player player) {
            SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.2f }, NPC.Center);
            NPC.velocity.Y = -14.5f;
            NPC.velocity.X = MathHelper.Clamp((player.Center.X - NPC.Center.X) * 0.06f, -13.5f, 13.5f);
        }

        private void FinishAttackBeat() {
            _comboPhase = 3;
            _comboTimer = 0;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Main.instance.LoadNPC(NPCID.Paladin);
            Texture2D tex = TextureAssets.Npc[NPCID.Paladin].Value;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 origin = NPC.frame.Size() * 0.5f;
            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            if (_comboPhase == 1 && _weaponStance == 1) {
                Vector2 end = drawPos + _lockedAim * 420f;
                Vector2 d = end - drawPos;
                spriteBatch.Draw(pixel, drawPos, new Rectangle(0, 0, 1, 1), Color.Cyan * 0.75f, (float)Math.Atan2(d.Y, d.X), new Vector2(0f, 0.5f), new Vector2(d.Length(), 4f), SpriteEffects.None, 0f);
            }

            spriteBatch.Draw(tex, drawPos, NPC.frame, new Color(55, 195, 255, 130), NPC.rotation, origin, NPC.scale * 1.07f, fx, 0f);
            spriteBatch.Draw(tex, drawPos, NPC.frame, new Color(115, 130, 165), NPC.rotation, origin, NPC.scale, fx, 0f);

            int weaponItemId = _weaponStance switch {
                0 => ItemID.NightsEdge,
                1 => ItemID.Gungnir,
                2 => ItemID.PaladinsHammer,
                _ => ItemID.DayBreak
            };
            Main.instance.LoadItem(weaponItemId);
            Texture2D wTex = TextureAssets.Item[weaponItemId].Value;
            float wRot = _comboPhase == 2 ? (Main.GameUpdateCount * 0.35f * NPC.spriteDirection) : (-0.35f * NPC.spriteDirection);
            Vector2 handPos = drawPos + new Vector2(NPC.spriteDirection * 32f, -12f);
            spriteBatch.Draw(wTex, handPos, null, Color.Lerp(Color.White, Color.Cyan, 0.25f), wRot, wTex.Size() * 0.5f, 1.35f, SpriteEffects.None, 0f);
            return false;
        }
    }

    // ==========================================
    // ACT 8: TWIN LORDS OF XIBALBA (Ornstein & Smough Dual-Tempo Demon Lords!)
    // ==========================================
    public class XibalbaCrusherLordNPC : ApexBossBase
    {
        public override int BossTier => 8;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.MourningWood;

        public bool IsSoulEmpowered { get; private set; }
        public int TwinWhoAmI { get => (int)NPC.ai[0]; set => NPC.ai[0] = value; }

        private int _slamCooldown = 140;
        private int _orbCooldown = 110;
        private int _telegraphTimer;

        public override bool ShouldDropUniqueLoot() => base.ShouldDropUniqueLoot() && !IsTwinAlive();

        private bool IsTwinAlive() {
            int swiftType = ModContent.NPCType<ApexFungalLordNPC>();
            for (int i = 0; i < Main.maxNPCs; i++) {
                if (Main.npc[i].active && Main.npc[i].type == swiftType && i != NPC.whoAmI)
                    return true;
            }
            return false;
        }

        public void AbsorbFallenTwinSoul() {
            if (IsSoulEmpowered) return;
            IsSoulEmpowered = true;
            int heal = (int)(NPC.lifeMax * 0.30f);
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
            NPC.scale = 1.25f;
            NPC.damage = (int)(NPC.damage * 1.20f);
            SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.45f }, NPC.Center);
            CombatText.NewText(NPC.Hitbox, Color.MediumPurple, "VUCUB-CAME ABSORBS HUN-CAME'S SOUL!", dramatic: true);
            Main.NewText("[c/cc55ff:Vucub-Came devours his fallen brother's essence - Abyssal Dreadnought Awakened!]", 210, 100, 255);
            NPC.netUpdate = true;
        }

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.MourningWood];
        }

        public override void SetDefaults() {
            NPC.width = 124;
            NPC.height = 152;
            NPC.damage = 205;
            NPC.defense = 76;
            NPC.lifeMax = 42000;
            NPC.HitSound = SoundID.NPCHit14;
            NPC.DeathSound = SoundID.NPCDeath20;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.scale = 1.08f;
            AnimationType = NPCID.MourningWood;
        }

        public override void OnKill() {
            int swiftType = ModContent.NPCType<ApexFungalLordNPC>();
            for (int i = 0; i < Main.maxNPCs; i++) {
                if (Main.npc[i].active && Main.npc[i].type == swiftType && Main.npc[i].ModNPC is ApexFungalLordNPC swift) {
                    swift.AbsorbFallenTwinSoul();
                }
            }
            base.OnKill();
        }

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) return;
            NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;

            float speed = IsSoulEmpowered ? 5.2f : 3.4f;
            Vector2 desired = player.Center + new Vector2(player.Center.X >= NPC.Center.X ? -150f : 150f, -20f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (desired - NPC.Center).SafeNormalize(Vector2.UnitX) * speed, 0.05f);

            if (Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Shadowflame, 0f, -1.5f, 110, default, 1.6f);
                d.noGravity = true;
            }

            if (_telegraphTimer > 0) {
                _telegraphTimer--;
                NPC.velocity *= 0.8f;
                if (_telegraphTimer == 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
                    for (int i = -1; i <= 1; i += 2) {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(i * 4.5f, Main.rand.NextFloat(-2f, 2f)), ModContent.ProjectileType<ExpandingVoidCloudProj>(), NPC.damage / 2, 2f, Main.myPlayer);
                    }
                    if (IsSoulEmpowered) {
                        Vector2 aim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                        for (int i = -1; i <= 1; i++) {
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim.RotatedBy(i * 0.22f) * 12f, ProjectileID.UnholyTridentHostile, NPC.damage / 2, 3f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                        }
                    }
                }
            }
            else if (--_slamCooldown <= 0) {
                _slamCooldown = IsSoulEmpowered ? 135 : 185;
                _telegraphTimer = 42;
                SoundEngine.PlaySound(SoundID.Zombie20 with { Pitch = -0.35f }, NPC.Center);
            }

            if (--_orbCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient) {
                _orbCooldown = IsSoulEmpowered ? 105 : 150;
                SoundEngine.PlaySound(SoundID.Item125, NPC.Center);
                Vector2 aim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim * 6.5f, ProjectileID.PhantasmalSphere, NPC.damage / 2, 3f, Main.myPlayer);
                if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Main.instance.LoadNPC(NPCID.MourningWood);
            Texture2D tex = TextureAssets.Npc[NPCID.MourningWood].Value;
            Vector2 origin = new Vector2(tex.Width * 0.5f, (tex.Height / Main.npcFrameCount[Type]) * 0.5f);
            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            Color aura = IsSoulEmpowered ? new Color(255, 50, 140, 155) : new Color(120, 45, 220, 130);
            Color body = _telegraphTimer > 0 ? new Color(175, 70, 255) : new Color(45, 22, 72);
            spriteBatch.Draw(tex, drawPos, NPC.frame, aura, NPC.rotation, origin, NPC.scale * 1.07f, fx, 0f);
            spriteBatch.Draw(tex, drawPos, NPC.frame, body, NPC.rotation, origin, NPC.scale, fx, 0f);
            return false;
        }
    }

    public class ApexFungalLordNPC : ApexBossBase
    {
        public override int BossTier => 8;
        public override string Texture => "Terraria/Images/NPC_" + NPCID.RedDevil;

        public bool IsSoulEmpowered { get; private set; }
        private bool _twinSpawned;
        private int _dashTelegraphTimer;
        private int _dashCooldown = 105;
        private int _dashBeatsLeft;
        private Vector2 _dashAim;

        public override bool ShouldDropUniqueLoot() => base.ShouldDropUniqueLoot() && !IsTwinAlive();

        private bool IsTwinAlive() {
            int heavyType = ModContent.NPCType<XibalbaCrusherLordNPC>();
            for (int i = 0; i < Main.maxNPCs; i++) {
                if (Main.npc[i].active && Main.npc[i].type == heavyType && i != NPC.whoAmI)
                    return true;
            }
            return false;
        }

        public void AbsorbFallenTwinSoul() {
            if (IsSoulEmpowered) return;
            IsSoulEmpowered = true;
            int heal = (int)(NPC.lifeMax * 0.30f);
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
            NPC.scale = 1.68f;
            NPC.damage = (int)(NPC.damage * 1.22f);
            SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.25f }, NPC.Center);
            CombatText.NewText(NPC.Hitbox, Color.Crimson, "HUN-CAME ABSORBS VUCUB-CAME'S SOUL!", dramatic: true);
            Main.NewText("[c/ff4466:Hun-Came absorbs his brother's abyssal fury - Swift Lord Awakened!]", 255, 80, 110);
            NPC.netUpdate = true;
        }

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.RedDevil];
        }

        public override void SetDefaults() {
            NPC.width = 64;
            NPC.height = 84;
            NPC.damage = 185;
            NPC.defense = 62;
            NPC.lifeMax = 38000;
            NPC.HitSound = SoundID.NPCHit14;
            NPC.DeathSound = SoundID.NPCDeath20;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.scale = 1.42f;
            AnimationType = NPCID.RedDevil;
        }

        private void EnsureTwinSpawned() {
            if (_twinSpawned || Main.netMode == NetmodeID.MultiplayerClient) return;
            _twinSpawned = true;
            if (IsTwinAlive()) return;

            Vector2 spawnPos = GetArenaCenter() + new Vector2(260f, -20f);
            int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)spawnPos.X, (int)spawnPos.Y, ModContent.NPCType<XibalbaCrusherLordNPC>(), ai0: NPC.whoAmI);
            if (idx >= 0 && idx < Main.maxNPCs) {
                Main.npc[idx].ai[2] = NPC.ai[2];
                Main.npc[idx].ai[3] = NPC.ai[3];
                Main.npc[idx].netUpdate = true;
                if (SubworldSystem.IsActive<BossRushArenaSubworld>()) {
                    BossRushDirectorSystem.RegisterDynamicBoss(idx);
                }
            }
            Main.NewText("[c/dd55ff:The Twin Lords of Xibalba - Hun-Came & Vucub-Came - descend upon the Precipice!]", 225, 105, 255);
        }

        public override void OnKill() {
            int heavyType = ModContent.NPCType<XibalbaCrusherLordNPC>();
            for (int i = 0; i < Main.maxNPCs; i++) {
                if (Main.npc[i].active && Main.npc[i].type == heavyType && Main.npc[i].ModNPC is XibalbaCrusherLordNPC heavy) {
                    heavy.AbsorbFallenTwinSoul();
                }
            }
            base.OnKill();
        }

        public override void AI() {
            Player player = GetTarget();
            if (player == null || player.dead) return;
            EnsureTwinSpawned();
            NPC.spriteDirection = player.Center.X >= NPC.Center.X ? 1 : -1;

            if (_dashTelegraphTimer > 0) {
                _dashTelegraphTimer--;
                NPC.velocity *= 0.78f;
                _dashAim = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                if (_dashTelegraphTimer == 0) {
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.25f }, NPC.Center);
                    NPC.velocity = _dashAim * (IsSoulEmpowered ? 20.5f : 17.5f);
                    if (Main.netMode != NetmodeID.MultiplayerClient) {
                        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, _dashAim * 13f, ProjectileID.UnholyTridentHostile, NPC.damage / 2, 3f, Main.myPlayer);
                        if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                        if (IsSoulEmpowered) {
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ExpandingVoidCloudProj>(), NPC.damage / 2, 2f, Main.myPlayer);
                        }
                    }
                    _dashBeatsLeft--;
                    if (_dashBeatsLeft > 0) {
                        _dashTelegraphTimer = 26;
                    }
                }
                return;
            }

            float orbitSpeed = IsSoulEmpowered ? 0.065f : 0.048f;
            Vector2 flank = player.Center + new Vector2((float)Math.Cos(Main.GameUpdateCount * orbitSpeed) * 280f, -150f + (float)Math.Sin(Main.GameUpdateCount * orbitSpeed * 1.5f) * 85f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (flank - NPC.Center).SafeNormalize(Vector2.UnitX) * (IsSoulEmpowered ? 11.5f : 9.2f), 0.11f);

            if (--_dashCooldown <= 0) {
                _dashCooldown = IsSoulEmpowered ? 115 : 150;
                _dashBeatsLeft = IsSoulEmpowered ? 3 : 2;
                _dashTelegraphTimer = 32;
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.35f }, NPC.Center);
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            var prog = target.GetModPlayer<AtlasProgressionPlayer>();
            int drainAmount = hurtInfo.Damage * 2;
            if (prog.CurrentEnergyShield > 0) prog.CurrentEnergyShield = Math.Max(0, prog.CurrentEnergyShield - drainAmount);
            else if (prog.CurrentWard > 0) prog.CurrentWard = Math.Max(0, prog.CurrentWard - drainAmount);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Main.instance.LoadNPC(NPCID.RedDevil);
            Texture2D tex = TextureAssets.Npc[NPCID.RedDevil].Value;
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 origin = new Vector2(tex.Width * 0.5f, (tex.Height / Main.npcFrameCount[Type]) * 0.5f);
            Vector2 drawPos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            if (_dashTelegraphTimer > 0) {
                Vector2 end = drawPos + _dashAim * 460f;
                Vector2 d = end - drawPos;
                spriteBatch.Draw(pixel, drawPos, new Rectangle(0, 0, 1, 1), Color.Crimson * 0.78f, (float)Math.Atan2(d.Y, d.X), new Vector2(0f, 0.5f), new Vector2(d.Length(), 4f), SpriteEffects.None, 0f);
            }

            Color aura = IsSoulEmpowered ? new Color(200, 40, 255, 160) : new Color(255, 35, 95, 125);
            spriteBatch.Draw(tex, drawPos - NPC.velocity * 1.2f, NPC.frame, aura, NPC.rotation, origin, NPC.scale * 1.07f, fx, 0f);
            spriteBatch.Draw(tex, drawPos, NPC.frame, new Color(255, 105, 130), NPC.rotation, origin, NPC.scale, fx, 0f);
            return false;
        }
    }
}