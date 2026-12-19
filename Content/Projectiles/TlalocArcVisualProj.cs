using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Buffs;

namespace WarpedAtlas.Content.Projectiles
{
    public class TlalocArcVisualProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CultistBossLightningOrbArc;

        private bool _initialized;
        private int _maxWindUp = 36;

        public override void SetStaticDefaults() {
            // Keeps the telegraph drawing when Projectile.Center starts off-screen above the viewport
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;
        }

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.hostile = false; // Harmless during wind-up; Projectile.damage is forwarded to the bolt in OnKill
            Projectile.tileCollide = false;
            Projectile.timeLeft = 36;
            Projectile.penetrate = -1;
        }

        public override void AI() {
            if (!_initialized) {
                _initialized = true;
                _maxWindUp = Projectile.ai[2] > 0f ? (int)Projectile.ai[2] : 36;
                Projectile.timeLeft = _maxWindUp;
            }

            Vector2 targetPt = new Vector2(Projectile.ai[0], Projectile.ai[1]);
            if (Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustPerfect(
                    targetPt + Main.rand.NextVector2Circular(18f, 18f),
                    DustID.Electric,
                    new Vector2(0f, -2f),
                    100,
                    default,
                    0.95f
                );
                d.noGravity = true;
            }
        }

        public override void OnKill(int timeLeft) {
            if (Main.netMode != NetmodeID.MultiplayerClient) {
                int bolt = Projectile.NewProjectile(
                    Projectile.GetSource_FromThis(),
                    Projectile.Center, // Off-screen skyPt
                    new Vector2(0f, 14f),
                    ProjectileID.CultistBossLightningOrbArc,
                    Projectile.damage,
                    2f,
                    Main.myPlayer,
                    ai0: MathHelper.PiOver2,    // Straight down (radians)
                    ai1: Main.rand.Next(100)    // Vanilla lightning seed
                );
                if (bolt >= 0 && bolt < Main.maxProjectiles) {
                    Main.projectile[bolt].hostile = true;
                    Main.projectile[bolt].friendly = false;
                }
            }

            SoundEngine.PlaySound(SoundID.Item122, new Vector2(Projectile.ai[0], Projectile.ai[1]));
        }

        public override bool PreDraw(ref Color lightColor) {
            Vector2 start = Projectile.Center;
            Vector2 end = new Vector2(Projectile.ai[0], Projectile.ai[1]);
            float progress = 1f - (Projectile.timeLeft / (float)Math.Max(1, _maxWindUp));

            Vector2 diff = end - start;
            if (diff.LengthSquared() < 4f) return false;

            int segments = 12;
            Vector2 prev = start;
            Vector2 normal = Vector2.Normalize(diff).RotatedBy(MathHelper.PiOver2);
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            // Builds brightness and tightens jitter as the strike nears
            float alpha = MathHelper.Lerp(0.15f, 0.9f, progress);
            float jitterAmp = MathHelper.Lerp(14f, 4f, progress);
            float outerWidth = MathHelper.Lerp(2f, 5f, progress);
            float coreWidth = MathHelper.Lerp(0.8f, 2f, progress);

            for (int i = 1; i <= segments; i++) {
                float t = i / (float)segments;
                Vector2 next = Vector2.Lerp(start, end, t);
                if (i < segments) {
                    float jitter = (float)Math.Sin(Main.GameUpdateCount * 0.9f + i * 2.3f) * jitterAmp;
                    next += normal * jitter;
                }

                Vector2 segStart = prev - Main.screenPosition;
                Vector2 segEnd = next - Main.screenPosition;
                Vector2 segDelta = segEnd - segStart;
                float segLen = segDelta.Length();

                if (segLen >= 1f) {
                    float rot = (float)Math.Atan2(segDelta.Y, segDelta.X);
                    Main.spriteBatch.Draw(
                        pixel,
                        segStart,
                        new Rectangle(0, 0, 1, 1),
                        Color.Cyan * alpha,
                        rot,
                        new Vector2(0f, 0.5f),
                        new Vector2(segLen, outerWidth),
                        SpriteEffects.None,
                        0f
                    );
                    Main.spriteBatch.Draw(
                        pixel,
                        segStart,
                        new Rectangle(0, 0, 1, 1),
                        Color.White * alpha,
                        rot,
                        new Vector2(0f, 0.5f),
                        new Vector2(segLen, coreWidth),
                        SpriteEffects.None,
                        0f
                    );
                }

                prev = next;
            }

            return false;
        }
    }

    public class LivingLightningOrbProj : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.CultistBossLightningOrb;

        public override void SetDefaults() {
            Projectile.width = 28;
            Projectile.height = 28;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 180;
            Projectile.penetrate = 3;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 18;
        }

        public override void AI() {
            Projectile.rotation += 0.2f;
            for (int i = 0; i < 2; i++) {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Electric, 0f, 0f, 100, Color.Cyan, 1.1f);
                d.noGravity = true;
            }

            NPC target = null;
            float bestDist = 550f;
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC npc = Main.npc[i];
                if (npc.active && !npc.friendly && npc.lifeMax > 5 && !npc.dontTakeDamage) {
                    float d = Vector2.Distance(npc.Center, Projectile.Center);
                    if (d < bestDist) {
                        bestDist = d;
                        target = npc;
                    }
                }
            }

            if (target != null) {
                Vector2 desired = Vector2.Normalize(target.Center - Projectile.Center) * 12f;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.12f);
            }
        }
    }
}