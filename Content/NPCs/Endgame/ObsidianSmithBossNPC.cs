using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems;
using WarpedAtlas.Content.Classes;

namespace WarpedAtlas.Content.NPCs.Endgame
{
    public class ObsidianSmithBossNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Paladin;
        public override LocalizedText DisplayName => Language.GetOrRegister("Mods.WarpedAtlas.NPCs.ObsidianSmithBossNPC.DisplayName", () => "The Obsidian Smith");

        private enum SmithState
        {
            IdleChase = 0,
            AnvilSlamWindup = 1,
            MoltenSlagWindup = 2,
            ForgeChannel = 3,
            Staggered = 4
        }

        private SmithState State
        {
            get => (SmithState)(int)NPC.ai[0];
            set => NPC.ai[0] = (int)value;
        }

        private int StateTimer
        {
            get => (int)NPC.ai[1];
            set => NPC.ai[1] = value;
        }

        private int _attackCycle;
        private int _channelDamageTaken;
        private int _channelBreakThreshold;
        private Vector2 _slamTargetPos;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Paladin];
            NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = 56;
            NPC.height = 78;
            NPC.scale = 1.45f;
            NPC.damage = 78;
            NPC.defense = 38;
            NPC.lifeMax = 42000;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.knockBackResist = 0f;
            NPC.boss = true;
            NPC.BossBar = ModContent.GetInstance<global::WarpedAtlas.Common.UI.AtlasBossBar>();
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            NPC.aiStyle = -1;
            NPC.value = Item.buyPrice(gold: 25);
        }

        public override void AI()
        {
            NPC.TargetClosest(faceTarget: true);
            Player target = Main.player[NPC.target];
            if (target == null || !target.active || target.dead)
            {
                NPC.velocity.X *= 0.9f;
                return;
            }

            StateTimer++;

            // Ambient molten sparks
            if (Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.CrimsonTorch, 0f, -1.5f, 80, default, 1.35f);
                d.noGravity = true;
            }

            switch (State)
            {
                case SmithState.IdleChase:
                    RunIdleChase(target);
                    break;
                case SmithState.AnvilSlamWindup:
                    RunAnvilSlam(target);
                    break;
                case SmithState.MoltenSlagWindup:
                    RunMoltenSlag(target);
                    break;
                case SmithState.ForgeChannel:
                    RunForgeChannel();
                    break;
                case SmithState.Staggered:
                    RunStaggered();
                    break;
            }
        }

        private void RunIdleChase(Player target)
        {
            float dir = target.Center.X >= NPC.Center.X ? 1f : -1f;
            NPC.direction = dir >= 0f ? 1 : -1;
            NPC.spriteDirection = NPC.direction;

            float distX = Math.Abs(target.Center.X - NPC.Center.X);
            if (distX > 80f)
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 3.8f, 0.12f);
            else
                NPC.velocity.X *= 0.85f;

            // Step/jump up onto platforms if player is above
            if (NPC.velocity.Y == 0f && target.Bottom.Y < NPC.Top.Y - 32f && StateTimer % 45 == 0)
            {
                NPC.velocity.Y = -10.5f;
            }

            if (StateTimer >= 95)
            {
                _attackCycle++;
                StateTimer = 0;

                if (_attackCycle % 4 == 0)
                {
                    State = SmithState.ForgeChannel;
                    _channelDamageTaken = 0;
                    _channelBreakThreshold = Math.Max(1500, (int)(NPC.lifeMax * 0.06f));
                    SoundEngine.PlaySound(SoundID.Item37, NPC.Center);
                    Main.NewText("[c/ff5544:The Obsidian Smith begins tempering his armor! Deal heavy damage to shatter his channel!]", 255, 115, 95);
                }
                else if (_attackCycle % 2 == 1)
                {
                    State = SmithState.AnvilSlamWindup;
                    _slamTargetPos = target.Bottom;
                    SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.35f, Volume = 0.7f }, NPC.Center);
                }
                else
                {
                    State = SmithState.MoltenSlagWindup;
                    SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
                }
            }
        }

        private void RunAnvilSlam(Player target)
        {
            NPC.velocity.X *= 0.82f;

            // 50-tick readable windup, then leap & slam
            if (StateTimer == 40)
            {
                Vector2 toTarget = _slamTargetPos - NPC.Center;
                NPC.velocity = new Vector2(MathHelper.Clamp(toTarget.X * 0.035f, -11f, 11f), -10.5f);
            }
            else if (StateTimer > 50 && (NPC.velocity.Y == 0f || StateTimer >= 85))
            {
                SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int projDmg = Math.Max(24, NPC.damage / 2);
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        for (int wave = 0; wave < 3; wave++)
                        {
                            Vector2 vel = new Vector2(dir * (5.5f + wave * 2.4f), -2.2f - wave * 0.8f);
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom + new Vector2(dir * 20f, -12f), vel, ProjectileID.BallofFire, projDmg, 3f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles)
                            {
                                Main.projectile[p].hostile = true;
                                Main.projectile[p].friendly = false;
                                Main.projectile[p].netUpdate = true;
                            }
                        }
                    }
                }

                for (int i = 0; i < 28; i++)
                {
                    Dust d = Dust.NewDustPerfect(NPC.Bottom, DustID.CrimsonTorch, new Vector2(Main.rand.NextFloat(-9f, 9f), Main.rand.NextFloat(-5f, -1f)), 80, default, 1.8f);
                    d.noGravity = true;
                }

                State = SmithState.IdleChase;
                StateTimer = 0;
            }
        }

        private void RunMoltenSlag(Player target)
        {
            NPC.velocity.X *= 0.85f;

            if (StateTimer == 45)
            {
                SoundEngine.PlaySound(SoundID.Item73, NPC.Center);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int projDmg = Math.Max(22, NPC.damage / 2);
                    for (int i = -2; i <= 2; i++)
                    {
                        Vector2 spawn = new Vector2(target.Center.X + (i * 110f), target.Center.Y - 340f);
                        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), spawn, new Vector2(0f, 8.5f), ProjectileID.BallofFire, projDmg, 2f, Main.myPlayer);
                        if (p >= 0 && p < Main.maxProjectiles)
                        {
                            Main.projectile[p].hostile = true;
                            Main.projectile[p].friendly = false;
                            Main.projectile[p].netUpdate = true;
                        }
                    }
                }
            }

            if (StateTimer >= 75)
            {
                State = SmithState.IdleChase;
                StateTimer = 0;
            }
        }

        private void RunForgeChannel()
        {
            NPC.velocity.X *= 0.75f;

            if (StateTimer >= 240)
            {
                int heal = (int)(NPC.lifeMax * 0.06f);
                NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
                NPC.HealEffect(heal);
                SoundEngine.PlaySound(SoundID.Item4, NPC.Center);
                Main.NewText("[c/ff7755:The Obsidian Smith completed his Temper Channel and restored armor integrity!]", 255, 130, 100);

                State = SmithState.IdleChase;
                StateTimer = 0;
            }
        }

        private void RunStaggered()
        {
            NPC.velocity.X *= 0.7f;
            if (StateTimer >= 210)
            {
                State = SmithState.IdleChase;
                StateTimer = 0;
            }
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (State == SmithState.Staggered)
            {
                modifiers.FinalDamage *= 1.35f;
            }
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone) => TrackChannelDamage(damageDone);
        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone) => TrackChannelDamage(damageDone);

        private void TrackChannelDamage(int damageDone)
        {
            if (State != SmithState.ForgeChannel)
                return;

            _channelDamageTaken += damageDone;
            if (_channelDamageTaken >= _channelBreakThreshold)
            {
                State = SmithState.Staggered;
                StateTimer = 0;
                SoundEngine.PlaySound(SoundID.Shatter, NPC.Center);
                CombatText.NewText(NPC.Hitbox, Color.Gold, "STAGGERED! (+35% DMG)", dramatic: true);
            }
        }

        public override void OnKill()
        {
            foreach (Player p in Main.ActivePlayers)
            {
                var prog = p.GetModPlayer<AtlasProgressionPlayer>();
                prog.ObsidianSmithDefeated = true;
                prog.TonalliEnergy += 50;

                TonalliForgeSystem.TryFeedWeaponBloodExp(p.HeldItem, 600);
                var barb = p.GetModPlayer<BarbarianPassivePlayer>();
                if (barb.OffhandMightyItem != null && !barb.OffhandMightyItem.IsAir && barb.OffhandMightyItem != p.HeldItem)
                {
                    TonalliForgeSystem.TryFeedWeaponBloodExp(barb.OffhandMightyItem, 600);
                }
            }

            Main.NewText("[c/ffd700:THE OBSIDIAN SMITH HAS FALLEN!] Temper Tiers 6-10 unlocked | +50 Tonalli | +600 Weapon Blood XP. Use the Exit Altar to return.", 255, 215, 80);
        }

        public override void FindFrame(int frameHeight)
        {
            if (State == SmithState.ForgeChannel || State == SmithState.Staggered)
            {
                NPC.frame.Y = 0;
                return;
            }

            NPC.frameCounter += 0.2f;
            int total = Main.npcFrameCount[NPCID.Paladin];
            NPC.frame.Y = ((int)NPC.frameCounter % total) * frameHeight;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D tex = TextureAssets.Npc[Type].Value;
            Texture2D px = TextureAssets.MagicPixel.Value;
            Vector2 drawCenter = NPC.Center - screenPos;
            Vector2 origin = NPC.frame.Size() * 0.5f;
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            // Telegraph indicators
            if (State == SmithState.AnvilSlamWindup && StateTimer < 40)
            {
                float alpha = 0.35f + 0.35f * (StateTimer / 40f);
                Vector2 marker = _slamTargetPos - screenPos;
                spriteBatch.Draw(px, new Rectangle((int)marker.X - 60, (int)marker.Y - 6, 120, 10), new Color(255, 45, 45) * alpha);
            }
            else if (State == SmithState.ForgeChannel)
            {
                float pct = MathHelper.Clamp(_channelDamageTaken / (float)Math.Max(1, _channelBreakThreshold), 0f, 1f);
                int barW = 96;
                int bx = (int)drawCenter.X - barW / 2;
                int by = (int)(NPC.Top.Y - screenPos.Y - 26f);
                spriteBatch.Draw(px, new Rectangle(bx - 2, by - 2, barW + 4, 12), Color.Black * 0.85f);
                spriteBatch.Draw(px, new Rectangle(bx, by, (int)(barW * (1f - pct)), 8), new Color(235, 55, 55));
            }

            // Molten crimson silhouette glow
            Color auraColor = State == SmithState.Staggered ? new Color(255, 220, 80, 140) : new Color(230, 45, 45, 130);
            spriteBatch.Draw(tex, drawCenter + new Vector2(3, 0), NPC.frame, auraColor, NPC.rotation, origin, NPC.scale * 1.04f, fx, 0f);
            spriteBatch.Draw(tex, drawCenter + new Vector2(-3, 0), NPC.frame, auraColor, NPC.rotation, origin, NPC.scale * 1.04f, fx, 0f);

            Color bodyTint = State == SmithState.Staggered ? new Color(255, 240, 170) : new Color(210, 125, 120);
            spriteBatch.Draw(tex, drawCenter, NPC.frame, bodyTint, NPC.rotation, origin, NPC.scale, fx, 0f);
            return false;
        }
    }
}