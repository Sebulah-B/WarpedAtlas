using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.NPCs.Endgame
{
    public static class ColosseumEncounterHelper
    {
        public static void ApplyBoutScaling(NPC npc, int rank, int prestige, float lifeMult, float dmgMult, int bonusDef)
        {
            int effectiveTier = Math.Max(4, (26 - Math.Clamp(rank, 1, 25)) / 2 + 4 + (prestige * 6));
            float hpScale = EndgameScalingMath.GetHealthMultiplier(effectiveTier) * lifeMult;
            float dmgScale = EndgameScalingMath.GetDamageMultiplier(effectiveTier) * dmgMult;

            npc.lifeMax = Math.Clamp((int)(npc.lifeMax * hpScale), 400, 6000000);
            npc.life = npc.lifeMax;
            npc.damage = Math.Clamp((int)(npc.damage * dmgScale), 28, 850);
            npc.defense += EndgameScalingMath.GetDefenseBonus(effectiveTier) + bonusDef;
            npc.netUpdate = true;
        }

        public static int GetHostileProjectileDamage(NPC npc, float multiplier = 1f)
        {
            int divisor = Main.masterMode ? 4 : (Main.expertMode ? 3 : 2);
            return Math.Max(14, (int)((npc.damage * multiplier) / divisor));
        }

        public static Player GetClosestLivingPlayer(NPC npc)
        {
            npc.TargetClosest(true);
            if (npc.target >= 0 && npc.target < Main.maxPlayers)
            {
                Player p = Main.player[npc.target];
                if (p.active && !p.dead)
                    return p;
            }
            return null;
        }

       public static void DrawTelegraphLine(SpriteBatch sb, Vector2 worldStart, Vector2 worldEnd, Vector2 screenPos, Color color, float width)
        {
            Vector2 start = worldStart - screenPos;
            Vector2 end = worldEnd - screenPos;
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length < 1f) return;

            float rot = (float)Math.Atan2(delta.Y, delta.X);
            sb.Draw(
                TextureAssets.MagicPixel.Value,
                start,
                new Rectangle(0, 0, 1, 1),
                color,
                rot,
                new Vector2(0f, 0.5f),
                new Vector2(length, width),
                SpriteEffects.None,
                0f
            );
        }

        public static void DrawCircleRing(SpriteBatch sb, Vector2 worldCenter, float radius, Vector2 screenPos, Color color, float thickness = 2.5f, int segments = 28)
        {
            Vector2 prev = worldCenter + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = MathHelper.TwoPi * i / segments;
                Vector2 next = worldCenter + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
                DrawTelegraphLine(sb, prev, next, screenPos, color, thickness);
                prev = next;
            }
        }
    }

    #region Rank 15 Showcase: Arena Werewolf

    public class ArenaWerewolfNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Werewolf;

        private bool _howlTriggered;
        private int _leapCooldown;
        private int _lungeTimer;
        private int _howlAnimTimer;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Werewolf];
            NPCID.Sets.TrailCacheLength[Type] = 6;
            NPCID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            NPC.width = 34;
            NPC.height = 48;
            NPC.damage = 54;
            NPC.defense = 18;
            NPC.lifeMax = 3800;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0.25f;
            NPC.value = Item.buyPrice(gold: 4);
            NPC.boss = true;
            NPC.scale = 1.25f;
            NPC.aiStyle = -1;
            AnimationType = NPCID.Werewolf;
        }

        public override void AI()
        {
            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity.X *= 0.9f;
                return;
            }

            Vector2 toTarget = target.Center - NPC.Center;
            float dist = toTarget.Length();
            int dir = toTarget.X >= 0 ? 1 : -1;
            NPC.direction = dir;
            NPC.spriteDirection = dir;

            if (_leapCooldown > 0) _leapCooldown--;
            if (_lungeTimer > 0) _lungeTimer--;
            if (_howlAnimTimer > 0) _howlAnimTimer--;

            // Phase 2 Lunar Howl at 55% HP: summons pack wolves & increases aggression
            if (!_howlTriggered && NPC.life < NPC.lifeMax * 0.55f)
            {
                _howlTriggered = true;
                _howlAnimTimer = 50;
                NPC.velocity = new Vector2(0f, -2f);
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                CombatText.NewText(NPC.Hitbox, Color.Crimson, "BLOOD MOON HOWL!", dramatic: true);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        int wolfIdx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)(NPC.Center.X + i * 90f), (int)(NPC.Center.Y - 16f), NPCID.Wolf);
                        if (wolfIdx >= 0 && wolfIdx < Main.maxNPCs)
                        {
                            ColosseumEncounterHelper.ApplyBoutScaling(Main.npc[wolfIdx], 15, ColosseumDirectorSystem.ActivePrestige, 0.55f, 0.8f, 4);
                        }
                    }
                }
            }

            if (_howlAnimTimer > 0)
            {
                NPC.velocity.X *= 0.8f;
                if (Main.rand.NextBool(2))
                {
                    Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Blood, 0f, -2.5f, 90, default, 1.4f);
                    d.noGravity = true;
                }
                return;
            }

            float runSpeed = _howlTriggered ? 7.6f : 6.2f;

            // Feral pounce leap
            if (_leapCooldown <= 0 && dist > 110f && dist < 480f && NPC.velocity.Y == 0f)
            {
                _leapCooldown = _howlTriggered ? 85 : 120;
                _lungeTimer = 28;
                NPC.velocity = new Vector2(dir * (runSpeed + 4.2f), -9.2f);
                SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
            }
            else if (_lungeTimer <= 0)
            {
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * runSpeed, 0.16f);
                if ((NPC.collideX || target.Center.Y < NPC.Center.Y - 64f) && NPC.velocity.Y == 0f)
                {
                    NPC.velocity.Y = -8.4f;
                }
            }

            // Claw slash shockwave during mid-air pounce
            if (_lungeTimer == 12 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 aim = Vector2.Normalize(toTarget.LengthSquared() > 1f ? toTarget : new Vector2(dir, 0f));
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 0.9f);
                int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim * 10.5f, ProjectileID.BloodShot, projDmg, 2f, Main.myPlayer);
                if (p >= 0 && p < Main.maxProjectiles)
                {
                    Main.projectile[p].hostile = true;
                    Main.projectile[p].friendly = false;
                }
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            target.AddBuff(BuffID.Bleeding, 300);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D tex = TextureAssets.Npc[Type].Value;
            SpriteEffects flip = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origin = NPC.frame.Size() * 0.5f;

            // Crimson afterimage trail during feral leaps or Blood Moon phase
            if (_lungeTimer > 0 || _howlTriggered)
            {
                for (int i = 0; i < NPC.oldPos.Length; i++)
                {
                    Vector2 pos = NPC.oldPos[i] + NPC.Size * 0.5f - screenPos;
                    float alpha = (NPC.oldPos.Length - i) / (float)NPC.oldPos.Length * 0.45f;
                    spriteBatch.Draw(tex, pos, NPC.frame, Color.Crimson * alpha, NPC.rotation, origin, NPC.scale, flip, 0f);
                }
            }

            if (_howlAnimTimer > 0)
            {
                float pulseRadius = (50 - _howlAnimTimer) * 4.5f;
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, pulseRadius, screenPos, Color.Crimson * 0.7f, 3f);
            }

            return true;
        }
    }

    #endregion

    #region Rank 8 Showcase: Unbroken Super-Paladin

    public class SuperPaladinNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Paladin;

        private int _hammerCooldown = 90;
        private int _bashCooldown = 160;
        private int _bashTimer;
        private int _prayerTimer;
        private int _prayerCooldown = 420;
        private int _prayerInterruptDamage;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Paladin];
        }

        public override void SetDefaults()
        {
            NPC.width = 46;
            NPC.height = 66;
            NPC.damage = 68;
            NPC.defense = 42;
            NPC.lifeMax = 6500;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath6;
            NPC.knockBackResist = 0.05f;
            NPC.value = Item.buyPrice(gold: 8);
            NPC.boss = true;
            NPC.scale = 1.2f;
            NPC.aiStyle = -1;
            AnimationType = NPCID.Paladin;
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            if (_prayerTimer > 0) _prayerInterruptDamage += damageDone;
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (_prayerTimer > 0) _prayerInterruptDamage += damageDone;
        }

        public override void AI()
        {
            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity.X *= 0.85f;
                return;
            }

            Vector2 toTarget = target.Center - NPC.Center;
            float dist = toTarget.Length();
            int dir = toTarget.X >= 0 ? 1 : -1;
            NPC.direction = dir;
            NPC.spriteDirection = dir;

            if (_hammerCooldown > 0) _hammerCooldown--;
            if (_bashCooldown > 0) _bashCooldown--;
            if (_prayerCooldown > 0) _prayerCooldown--;

            // 1. Interruptible Healing Oath Channel (below 65% HP)
            if (_prayerTimer > 0)
            {
                NPC.velocity.X *= 0.7f;
                _prayerTimer--;

                int interruptThreshold = Math.Max(300, (int)(NPC.lifeMax * 0.06f));
                if (_prayerInterruptDamage >= interruptThreshold)
                {
                    _prayerTimer = 0;
                    _prayerInterruptDamage = 0;
                    CombatText.NewText(NPC.Hitbox, Color.Cyan, "OATH BROKEN!", dramatic: true);
                    SoundEngine.PlaySound(SoundID.Item27, NPC.Center);
                    return;
                }

                if (_prayerTimer == 0)
                {
                    int heal = (int)(NPC.lifeMax * 0.14f);
                    NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
                    NPC.HealEffect(heal);
                    CombatText.NewText(NPC.Hitbox, Color.Gold, "OATH FULFILLED!", dramatic: true);
                    SoundEngine.PlaySound(SoundID.Item29, NPC.Center);
                }
                return;
            }

            if (_prayerCooldown <= 0 && NPC.life < NPC.lifeMax * 0.65f && NPC.velocity.Y == 0f)
            {
                _prayerTimer = 150;
                _prayerCooldown = 600;
                _prayerInterruptDamage = 0;
                CombatText.NewText(NPC.Hitbox, Color.Gold, "CHANNELING OATH — INTERRUPT!", dramatic: true);
                SoundEngine.PlaySound(SoundID.Item28, NPC.Center);
                return;
            }

            // 2. Shield-Bash Knockback Charge (designed to punt players toward the shark pit!)
            if (_bashTimer > 0)
            {
                _bashTimer--;
                NPC.velocity.X = dir * 10.5f;
                if (Main.rand.NextBool(2))
                {
                    Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, -dir * 3f, 0f, 90, default, 1.4f);
                    d.noGravity = true;
                }
                return;
            }

            if (_bashCooldown <= 0 && dist < 340f && NPC.velocity.Y == 0f)
            {
                _bashCooldown = 210;
                _bashTimer = 28;
                SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
                CombatText.NewText(NPC.Hitbox, new Color(255, 225, 110), "SHIELD BASH!", dramatic: false);
                return;
            }

            // 3. Steady Armored March
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 3.4f, 0.12f);
            if ((NPC.collideX || target.Center.Y < NPC.Center.Y - 72f) && NPC.velocity.Y == 0f)
            {
                NPC.velocity.Y = -8.0f;
            }

            // 4. Hammer Volley
            if (_hammerCooldown <= 0 && dist < 680f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _hammerCooldown = 105;
                SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.05f);
                Vector2 baseAim = Vector2.Normalize(toTarget + new Vector2(0f, -dist * 0.14f)) * 12.5f;

                int count = NPC.life < NPC.lifeMax * 0.5f ? 3 : 2;
                for (int i = 0; i < count; i++)
                {
                    float spread = (i - (count - 1) * 0.5f) * 0.16f;
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, baseAim.RotatedBy(spread), ProjectileID.PaladinsHammerHostile, projDmg, 4f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                    }
                }
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            // Heavy shield-bash punt
            if (_bashTimer > 0)
            {
                target.velocity = new Vector2(NPC.direction * 14f, -6.5f);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // Radiant Oath Aura Ring
            float auraRadius = _prayerTimer > 0 ? 110f + (float)Math.Sin(Main.GameUpdateCount * 0.25f) * 14f : 72f;
            Color auraColor = _prayerTimer > 0 ? new Color(255, 225, 90, 220) : new Color(255, 200, 70, 95);
            ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, auraRadius, screenPos, auraColor, _prayerTimer > 0 ? 4f : 2f);

            if (_bashTimer > 0)
            {
                Vector2 end = NPC.Center + new Vector2(NPC.direction * 120f, 0f);
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, Color.Gold * 0.7f, 6f);
            }

            return true;
        }
    }

    #endregion

    #region Rank 4 Showcase: Lunar Wraith (Interruptible Conduit & Telegraphed Sweeps)

    public class LunarWraithNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Wraith;

        private int _boltCooldown = 85;
        private int _sphereCooldown = 185;
        private int _rayCooldown = 290;
        private int _conduitCooldown = 360;

        private int _rayState; // 0 = idle, 1 = telegraphing, 2 = firing sweep
        private int _rayTimer;
        private float _rayAngle;
        private float _raySweepDir = 1f;

        private int _conduitTimer;
        private int _conduitInterruptDamage;
        private int _staggerTimer;
        private bool _riftPhase2;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Wraith];
            NPCID.Sets.TrailCacheLength[Type] = 6;
            NPCID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            NPC.width = 38;
            NPC.height = 56;
            NPC.damage = 72;
            NPC.defense = 26;
            NPC.lifeMax = 7400;
            NPC.HitSound = SoundID.NPCHit54;
            NPC.DeathSound = SoundID.NPCDeath52;
            NPC.knockBackResist = 0.05f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.value = Item.buyPrice(gold: 12);
            NPC.boss = true;
            NPC.scale = 1.38f;
            NPC.aiStyle = -1;
            AnimationType = NPCID.Wraith;
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            if (_conduitTimer > 0) _conduitInterruptDamage += damageDone;
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (_conduitTimer > 0) _conduitInterruptDamage += damageDone;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (_staggerTimer > 0)
            {
                modifiers.FinalDamage *= 1.35f; // Reward breaking the Lunar Conduit
            }
        }

        public override void AI()
        {
            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity *= 0.92f;
                return;
            }

            Vector2 toTarget = target.Center - NPC.Center;
            NPC.direction = toTarget.X >= 0 ? 1 : -1;
            NPC.spriteDirection = NPC.direction;

            if (!_riftPhase2 && NPC.life < NPC.lifeMax * 0.50f)
            {
                _riftPhase2 = true;
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                CombatText.NewText(NPC.Hitbox, new Color(110, 255, 225), "LUNAR RIFT OPENED!", dramatic: true);
            }

            if (Main.rand.NextBool(_riftPhase2 ? 2 : 4))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Vortex, 0f, -0.8f, 100, default, 1.25f);
                d.noGravity = true;
            }

            // 0. Staggered Window after Player Breaks Lunar Conduit
            if (_staggerTimer > 0)
            {
                _staggerTimer--;
                NPC.velocity *= 0.82f;
                return;
            }

            // 1. Interruptible Lunar Conduit Channel (Super Paladin-style counterplay)
            if (_conduitTimer > 0)
            {
                NPC.velocity *= 0.78f;
                _conduitTimer--;

                int breakThreshold = Math.Max(320, (int)(NPC.lifeMax * 0.06f));
                if (_conduitInterruptDamage >= breakThreshold)
                {
                    _conduitTimer = 0;
                    _conduitInterruptDamage = 0;
                    _staggerTimer = 150; // 2.5s vulnerable stagger
                    SoundEngine.PlaySound(SoundID.Item27, NPC.Center);
                    CombatText.NewText(NPC.Hitbox, Color.Cyan, "CONDUIT SHATTERED! (+35% DMG)", dramatic: true);

                    var prog = target.GetModPlayer<AtlasProgressionPlayer>();
                    if (prog.MaxEnergyShield > 0)
                        prog.CurrentEnergyShield = Math.Min(prog.MaxEnergyShield, prog.CurrentEnergyShield + prog.MaxEnergyShield * 0.15f);
                    if (prog.MaxWard > 0)
                        prog.CurrentWard = Math.Min(prog.MaxWard, prog.CurrentWard + prog.MaxWard * 0.15f);
                    return;
                }

                if (_conduitTimer == 0)
                {
                    // Uninterrupted Conduit: radial Phantasmal Burst + minor heal
                    int heal = (int)(NPC.lifeMax * 0.10f);
                    NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
                    NPC.HealEffect(heal);
                    SoundEngine.PlaySound(SoundID.Item122, NPC.Center);
                    CombatText.NewText(NPC.Hitbox, new Color(110, 255, 225), "LUNAR NOVA!", dramatic: true);

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.0f);
                        int bolts = _riftPhase2 ? 12 : 8;
                        for (int i = 0; i < bolts; i++)
                        {
                            float a = MathHelper.TwoPi * i / bolts;
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, a.ToRotationVector2() * 9.5f, ProjectileID.PhantasmalBolt, projDmg, 2f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                        }
                    }
                }
                return;
            }

            // 2. Telegraphed Phantasmal Deathray Sweep
            if (_rayState == 1)
            {
                NPC.velocity *= 0.85f;
                _rayTimer--;
                if (_rayTimer > 24)
                {
                    float desired = (target.Center - NPC.Center).ToRotation();
                    _rayAngle = _rayAngle.AngleLerp(desired, 0.08f);
                }

                if (_rayTimer <= 0)
                {
                    _rayState = 2;
                    _rayTimer = _riftPhase2 ? 85 : 70;
                    SoundEngine.PlaySound(SoundID.Zombie104, NPC.Center);
                }
                return;
            }
            else if (_rayState == 2)
            {
                NPC.velocity *= 0.85f;
                _rayTimer--;
                _rayAngle += _raySweepDir * (_riftPhase2 ? 0.017f : 0.014f);

                Vector2 beamEnd = NPC.Center + _rayAngle.ToRotationVector2() * 980f;
                float collisionPoint = 0f;
                if (Collision.CheckAABBvLineCollision(target.Hitbox.TopLeft(), target.Hitbox.Size(), NPC.Center, beamEnd, 22f, ref collisionPoint))
                {
                    if (target.immuneTime <= 0)
                    {
                        var prog = target.GetModPlayer<AtlasProgressionPlayer>();
                        if (prog.CurrentEnergyShield > 0f)
                        {
                            float esDrain = Math.Max(22f, prog.MaxEnergyShield * 0.18f);
                            prog.CurrentEnergyShield = Math.Max(0f, prog.CurrentEnergyShield - esDrain);
                            CombatText.NewText(target.Hitbox, Color.Cyan, $"-{(int)esDrain} ES", dramatic: false);
                        }
                        target.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), (int)(NPC.damage * 1.12f), NPC.direction);
                    }
                }

                if (_rayTimer <= 0)
                {
                    _rayState = 0;
                    _rayCooldown = _riftPhase2 ? 260 : 320;
                }
                return;
            }

            // 3. Controlled Arena Hover (clamped inside Colosseum bounds so it stays cleanly readable)
            float orbitAngle = Main.GameUpdateCount * (_riftPhase2 ? 0.030f : 0.022f);
            Vector2 desiredPos = target.Center + new Vector2((float)Math.Cos(orbitAngle) * 240f, -145f + (float)Math.Sin(orbitAngle * 1.5f) * 48f);
            desiredPos.X = MathHelper.Clamp(desiredPos.X, (ColosseumArenaSubworld.ArenaLeftX + 16) * 16f, (ColosseumArenaSubworld.ArenaRightX - 16) * 16f);
            desiredPos.Y = MathHelper.Clamp(desiredPos.Y, (ColosseumArenaSubworld.FloorY - 24) * 16f, (ColosseumArenaSubworld.FloorY - 6) * 16f);

            Vector2 move = desiredPos - NPC.Center;
            if (move.Length() > 14f)
            {
                NPC.velocity = Vector2.Lerp(NPC.velocity, Vector2.Normalize(move) * (_riftPhase2 ? 6.8f : 5.6f), 0.07f);
            }

            if (_boltCooldown > 0) _boltCooldown--;
            if (_sphereCooldown > 0) _sphereCooldown--;
            if (_rayCooldown > 0) _rayCooldown--;
            if (_conduitCooldown > 0) _conduitCooldown--;

            if (_conduitCooldown <= 0 && NPC.life < NPC.lifeMax * 0.78f)
            {
                _conduitTimer = 150; // 2.5s interrupt window
                _conduitCooldown = 540;
                _conduitInterruptDamage = 0;
                CombatText.NewText(NPC.Hitbox, new Color(110, 255, 225), "LUNAR CONDUIT — BREAK SHIELD!", dramatic: true);
                SoundEngine.PlaySound(SoundID.Item28, NPC.Center);
                return;
            }

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // 4. Phantasmal Bolt Fan
            if (_boltCooldown <= 0)
            {
                _boltCooldown = _riftPhase2 ? 82 : 102;
                SoundEngine.PlaySound(SoundID.Item125, NPC.Center);
                Vector2 dir = Vector2.Normalize(toTarget.LengthSquared() > 1f ? toTarget : Vector2.UnitX);
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 0.90f);

                for (int i = -1; i <= 1; i++)
                {
                    Vector2 vel = dir.RotatedBy(i * 0.18f) * 10.5f;
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, vel, ProjectileID.PhantasmalBolt, projDmg, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                }
            }

            // 5. Phantasmal Sphere Triad
            if (_sphereCooldown <= 0)
            {
                _sphereCooldown = _riftPhase2 ? 190 : 230;
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.0f);
                for (int i = 0; i < 3; i++)
                {
                    float angle = MathHelper.TwoPi * i / 3f + Main.GameUpdateCount * 0.02f;
                    Vector2 spawnPos = NPC.Center + angle.ToRotationVector2() * 72f;
                    Vector2 vel = Vector2.Normalize(target.Center - spawnPos) * 7.2f;
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, vel, ProjectileID.PhantasmalSphere, projDmg, 3f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                }
            }

            // 6. Initiate Telegraphed Phantasmal Deathray Sweep
            if (_rayCooldown <= 0)
            {
                _rayState = 1;
                _rayTimer = 64;
                _raySweepDir = Main.rand.NextBool() ? 1f : -1f;
                _rayAngle = toTarget.ToRotation() - _raySweepDir * 0.48f;
                CombatText.NewText(NPC.Hitbox, new Color(110, 255, 225), "PHANTASMAL RAY!", dramatic: true);
                SoundEngine.PlaySound(SoundID.Item15, NPC.Center);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D tex = TextureAssets.Npc[Type].Value;
            SpriteEffects flip = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origin = NPC.frame.Size() * 0.5f;

            // Afterimages in Phase 2
            if (_riftPhase2)
            {
                for (int i = 0; i < NPC.oldPos.Length; i++)
                {
                    Vector2 pos = NPC.oldPos[i] + NPC.Size * 0.5f - screenPos;
                    float alpha = (NPC.oldPos.Length - i) / (float)NPC.oldPos.Length * 0.45f;
                    spriteBatch.Draw(tex, pos, NPC.frame, new Color(70, 255, 225) * alpha, 0f, origin, NPC.scale, flip, 0f);
                }
            }

            // Conduit shield / stagger aura
            if (_conduitTimer > 0)
            {
                float pulse = 92f + (float)Math.Sin(Main.GameUpdateCount * 0.3f) * 10f;
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, pulse, screenPos, new Color(100, 255, 235, 230), 4f);
            }
            else if (_staggerTimer > 0)
            {
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, 52f, screenPos, Color.Gold * 0.85f, 3f, 16);
            }
            else
            {
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, 44f, screenPos, new Color(80, 255, 220, 140), 2f, 20);
            }

            // Beam telegraph + charging core
            if (_rayState == 1)
            {
                Vector2 end = NPC.Center + _rayAngle.ToRotationVector2() * 980f;
                float flash = 0.45f + 0.45f * (float)Math.Sin(Main.GameUpdateCount * 0.5f);
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, new Color(120, 255, 230) * flash, 4.5f);
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, 14f + (64 - _rayTimer) * 0.35f, screenPos, Color.White * 0.8f, 3f, 16);
            }
            else if (_rayState == 2)
            {
                Vector2 end = NPC.Center + _rayAngle.ToRotationVector2() * 980f;
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, new Color(30, 220, 195, 220), 26f);
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, NPC.Center, end, screenPos, Color.White, 10f);
            }

            // Spectral cyan tint over wraith sprite
            Color lunarTint = _staggerTimer > 0
                ? Color.Lerp(drawColor, Color.Gold, 0.45f)
                : Color.Lerp(drawColor, new Color(90, 255, 230), 0.55f);
            spriteBatch.Draw(tex, NPC.Center - screenPos, NPC.frame, lunarTint, 0f, origin, NPC.scale, flip, 0f);
            return false;
        }
    }

    #endregion

    #region Rank 1 Throne Boss: The Gladiator King (Mounted Rogue Exile — Tuned Pace & Telegraphs)

    public class GladiatorKingExileNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Unicorn;

        public bool IsMounted { get; private set; } = true;

        private Player _riderDummy;
        private int _chargeCooldown = 135;
        private int _chargeTelegraph;
        private int _chargeTimer;
        private int _chargeDir = 1;
        private int _javelinCooldown = 90;
        private int _leapCooldown = 155;
        private int _swordSwingTimer;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Unicorn];
        }

        public override void SetDefaults()
        {
            NPC.width = 64;
            NPC.height = 56;
            NPC.damage = 82;
            NPC.defense = 34;
            NPC.lifeMax = 8600;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath6;
            NPC.knockBackResist = 0.0f;
            NPC.value = Item.buyPrice(gold: 25);
            NPC.boss = true;
            NPC.aiStyle = -1;
            AnimationType = NPCID.Unicorn;
        }

        private void EnsureRiderDummy()
        {
            if (Main.dedServ)
                return;

            if (_riderDummy == null)
            {
                _riderDummy = new Player();
                _riderDummy.skinVariant = 0;
                _riderDummy.hair = 15;
                _riderDummy.hairColor = new Color(35, 30, 35);
                _riderDummy.skinColor = new Color(215, 175, 140);
                _riderDummy.eyeColor = new Color(255, 195, 55);

                _riderDummy.armor[0] = new Item();
                _riderDummy.armor[0].SetDefaults(ItemID.GoldCrown);
                _riderDummy.armor[1] = new Item();
                _riderDummy.armor[1].SetDefaults(ItemID.GladiatorBreastplate);
                _riderDummy.armor[2] = new Item();
                _riderDummy.armor[2].SetDefaults(ItemID.GladiatorLeggings);
            }

            _riderDummy.active = true;
            _riderDummy.whoAmI = Main.myPlayer;
            _riderDummy.head = _riderDummy.armor[0].headSlot;
            _riderDummy.body = _riderDummy.armor[1].bodySlot;
            _riderDummy.legs = _riderDummy.armor[2].legSlot;
            _riderDummy.direction = NPC.direction == 0 ? 1 : NPC.direction;
            _riderDummy.oldDirection = _riderDummy.direction;
            _riderDummy.velocity = NPC.velocity;
            _riderDummy.PlayerFrame();
        }

        public override void AI()
        {
            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity.X *= 0.85f;
                return;
            }

            Vector2 toTarget = target.Center - NPC.Center;
            float dist = toTarget.Length();
            int dir = toTarget.X >= 0 ? 1 : -1;

            if (_chargeCooldown > 0) _chargeCooldown--;
            if (_javelinCooldown > 0) _javelinCooldown--;
            if (_leapCooldown > 0) _leapCooldown--;
            if (_swordSwingTimer > 0) _swordSwingTimer--;

            // Phase 2 Transition at 40% HP: Dismount Warhorse & open the central Shark Pit Grate
            if (IsMounted && NPC.life <= NPC.lifeMax * 0.40f)
            {
                IsMounted = false;
                NPC.width = 34;
                NPC.height = 48;
                NPC.damage = (int)(NPC.damage * 1.15f);
                _chargeTelegraph = 0;
                _chargeTimer = 0;

                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                CombatText.NewText(NPC.Hitbox, Color.Gold, "DISMOUNTED — RELEASE THE SHARKS!", dramatic: true);
                ColosseumArenaSubworld.SetSharkPitGrate(open: true);

                for (int i = 0; i < 28; i++)
                {
                    Dust d = Dust.NewDustDirect(NPC.position, 64, 56, DustID.GoldFlame, Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-6f, 2f), 90, default, 1.8f);
                    d.noGravity = true;
                }
            }

            if (IsMounted)
                RunMountedPhaseAI(target, toTarget, dist, dir);
            else
                RunDismountedPhaseAI(target, toTarget, dist, dir);

            if (ColosseumArenaSubworld.IsInsideSharkPit(NPC.Center) && NPC.velocity.Y >= -1f)
            {
                NPC.velocity = new Vector2(dir * 6.5f, -11.2f);
            }

            EnsureRiderDummy();
        }

        private void RunMountedPhaseAI(Player target, Vector2 toTarget, float dist, int dir)
        {
            // Readable 0.65s Royal Joust Wind-Up Telegraph
            if (_chargeTelegraph > 0)
            {
                _chargeTelegraph--;
                NPC.direction = _chargeDir;
                NPC.spriteDirection = _chargeDir;
                NPC.velocity.X *= 0.75f;

                if (_chargeTelegraph == 0)
                {
                    _chargeTimer = 50;
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
                }
                return;
            }

            // Controlled Warhorse Joust Charge
            if (_chargeTimer > 0)
            {
                _chargeTimer--;
                NPC.direction = _chargeDir;
                NPC.spriteDirection = _chargeDir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, _chargeDir * 9.2f, 0.18f);

                if (ColosseumArenaSubworld.IsNearSharkPitEdge(NPC.Center) && NPC.velocity.Y == 0f)
                {
                    NPC.velocity.Y = -9.2f;
                }

                if (Main.rand.NextBool(2))
                {
                    Dust d = Dust.NewDustDirect(NPC.BottomLeft, NPC.width, 8, DustID.GoldFlame, -_chargeDir * 3f, -1f, 100, default, 1.3f);
                    d.noGravity = true;
                }
                return;
            }

            NPC.direction = dir;
            NPC.spriteDirection = dir;

            if (_chargeCooldown <= 0 && dist > 170f && NPC.velocity.Y == 0f)
            {
                _chargeCooldown = 195;
                _chargeTelegraph = 38;
                _chargeDir = dir;
                CombatText.NewText(NPC.Hitbox, Color.Gold, "ROYAL JOUST!", dramatic: false);
                return;
            }

            // Measured canter & pressure
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 4.7f, 0.11f);
            if ((NPC.collideX || target.Center.Y < NPC.Center.Y - 70f) && NPC.velocity.Y == 0f)
            {
                NPC.velocity.Y = -8.6f;
            }

            if (_javelinCooldown <= 0 && dist < 760f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _javelinCooldown = 98;
                Vector2 aim = Vector2.Normalize(toTarget + new Vector2(0f, -dist * 0.08f)) * 12.5f;
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 0.95f);

                for (int i = -1; i <= 1; i++)
                {
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Top, aim.RotatedBy(i * 0.13f), ProjectileID.JavelinHostile, projDmg, 3f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                }
                SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
            }
        }

        private void RunDismountedPhaseAI(Player target, Vector2 toTarget, float dist, int dir)
        {
            NPC.direction = dir;
            NPC.spriteDirection = dir;

            if (_leapCooldown <= 0 && dist > 130f && NPC.velocity.Y == 0f)
            {
                _leapCooldown = 120;
                _swordSwingTimer = 24;
                NPC.velocity = new Vector2(dir * 8.2f, -9.2f);
                SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
            }
            else
            {
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 5.8f, 0.15f);
                if ((NPC.collideX || target.Center.Y < NPC.Center.Y - 56f) && NPC.velocity.Y == 0f)
                {
                    NPC.velocity.Y = -8.5f;
                }
            }

            if (_javelinCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _javelinCooldown = 78;
                _swordSwingTimer = 18;
                Vector2 aim = Vector2.Normalize(toTarget.LengthSquared() > 1f ? toTarget : new Vector2(dir, 0f));
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.05f);

                int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim * 11.5f, ProjectileID.EnchantedBeam, projDmg, 4f, Main.myPlayer);
                if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                SoundEngine.PlaySound(SoundID.Item60, NPC.Center);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            EnsureRiderDummy();

            if (IsMounted)
            {
                Texture2D horseTex = TextureAssets.Npc[Type].Value;
                SpriteEffects flip = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                Color warhorseColor = Color.Lerp(drawColor, new Color(255, 195, 70), 0.45f);
                Vector2 horsePos = NPC.Center - screenPos + new Vector2(0f, 4f);
                spriteBatch.Draw(horseTex, horsePos, NPC.frame, warhorseColor, 0f, NPC.frame.Size() * 0.5f, 1.08f, flip, 0f);

                if (_chargeTelegraph > 0)
                {
                    float flash = 0.5f + 0.5f * (float)Math.Sin(Main.GameUpdateCount * 0.6f);
                    Vector2 lanceStart = NPC.Center + new Vector2(_chargeDir * 16f, -14f);
                    Vector2 lanceEnd = lanceStart + new Vector2(_chargeDir * 280f, 0f);
                    ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, lanceStart, lanceEnd, screenPos, Color.OrangeRed * flash, 5f);
                }
                else if (_chargeTimer > 0)
                {
                    Vector2 lanceStart = NPC.Center + new Vector2(_chargeDir * 16f, -18f);
                    Vector2 lanceEnd = lanceStart + new Vector2(_chargeDir * 84f, 0f);
                    ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, lanceStart, lanceEnd, screenPos, Color.Gold, 6f);
                }

                if (_riderDummy != null)
                {
                    Vector2 riderWorldPos = NPC.Center - new Vector2(_riderDummy.width * 0.5f, _riderDummy.height + 6f);
                    Main.PlayerRenderer.DrawPlayer(Main.Camera, _riderDummy, riderWorldPos, 0f, _riderDummy.fullRotationOrigin, 0f, 1f);
                }
            }
            else
            {
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, 46f, screenPos, new Color(255, 190, 50, 170), 2.5f, 22);

                if (_riderDummy != null)
                {
                    Vector2 riderWorldPos = NPC.Bottom - new Vector2(_riderDummy.width * 0.5f, _riderDummy.height);
                    Main.PlayerRenderer.DrawPlayer(Main.Camera, _riderDummy, riderWorldPos, 0f, _riderDummy.fullRotationOrigin, 0f, 1.08f);
                }

                if (_swordSwingTimer > 0)
                {
                    Main.instance.LoadItem(ItemID.Excalibur);
                    Texture2D bladeTex = TextureAssets.Item[ItemID.Excalibur].Value;
                    float swingProgress = 1f - (_swordSwingTimer / 24f);
                    float rot = NPC.direction == 1
                        ? MathHelper.Lerp(-1.8f, 1.1f, swingProgress)
                        : MathHelper.Lerp(MathHelper.Pi + 1.8f, MathHelper.Pi - 1.1f, swingProgress);
                    spriteBatch.Draw(bladeTex, NPC.Center - screenPos, null, Color.White, rot, new Vector2(0f, bladeTex.Height), 1.25f, SpriteEffects.None, 0f);
                }
            }

            return false;
        }
    }

    #endregion

    #region Post-King Intervention Boss: The War Golem

    public class WarGolemBossNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Golem;

        public const int SurvivalTargetTicks = 3600; // 60 seconds
        public int SurvivalTicksElapsed { get; private set; }
        public bool IsInterventionMode { get; set; } = true;
        public bool TrialCompleted { get; private set; }

        private int _laserCooldown = 110;
        private int _slamCooldown = 210;
        private int _missileCooldown = 160;
        private int _telegraphTimer;
        private float _laserAngle;
        private int _slamJumpState; // 0 = ground, 1 = rising/hovering over target, 2 = slamming down

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Golem];
        }

        public override void SetDefaults()
        {
            NPC.width = 92;
            NPC.height = 104;
            NPC.damage = 98;
            NPC.defense = 54;
            NPC.lifeMax = 28000;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.knockBackResist = 0.0f;
            NPC.value = Item.buyPrice(gold: 50);
            NPC.boss = true;
            NPC.scale = 1.15f;
            NPC.aiStyle = -1;
        }

        public override void AI()
        {
            if (TrialCompleted)
            {
                NPC.dontTakeDamage = true;
                NPC.velocity *= 0.85f;
                return;
            }

            Player target = ColosseumEncounterHelper.GetClosestLivingPlayer(NPC);
            if (target == null)
            {
                NPC.velocity.X *= 0.85f;
                return;
            }

            // Intervention Survival / 25% HP Threshold Check
            if (IsInterventionMode)
            {
                SurvivalTicksElapsed++;
                if (SurvivalTicksElapsed >= SurvivalTargetTicks || NPC.life <= NPC.lifeMax * 0.25f)
                {
                    TrialCompleted = true;
                    ColosseumDirectorSystem.OnWarGolemTrialPassed(NPC, killedOutright: false);
                    NPC.active = false;
                    return;
                }
            }

            Vector2 toTarget = target.Center - NPC.Center;
            int dir = toTarget.X >= 0 ? 1 : -1;
            NPC.direction = dir;
            NPC.spriteDirection = dir;

            if (_laserCooldown > 0) _laserCooldown--;
            if (_slamCooldown > 0) _slamCooldown--;
            if (_missileCooldown > 0) _missileCooldown--;

            // 1. Seismic Leap Slam
            if (_slamJumpState == 1)
            {
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, MathHelper.Clamp(toTarget.X * 0.045f, -9f, 9f), 0.14f);
                if (NPC.velocity.Y > 0.5f)
                {
                    _slamJumpState = 2;
                    NPC.velocity.Y = 14.5f;
                }
                return;
            }
            else if (_slamJumpState == 2)
            {
                NPC.velocity.X *= 0.9f;
                if (NPC.velocity.Y == 0f || NPC.collideY)
                {
                    _slamJumpState = 0;
                    _slamCooldown = 260;
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);

                    // Radial ground shockwave fireballs
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.0f);
                        for (int i = -2; i <= 2; i++)
                        {
                            if (i == 0) continue;
                            Vector2 vel = new Vector2(i * 4.5f, -4.2f);
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom - new Vector2(0f, 16f), vel, ProjectileID.BallofFire, projDmg, 3f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles)
                            {
                                Main.projectile[p].hostile = true;
                                Main.projectile[p].friendly = false;
                            }
                        }
                    }

                    for (int i = 0; i < 24; i++)
                    {
                        Dust d = Dust.NewDustDirect(NPC.BottomLeft, NPC.width, 12, DustID.Torch, Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-5f, -1f), 80, default, 1.8f);
                        d.noGravity = true;
                    }
                }
                return;
            }

            // 2. Telegraphed Siege Laser Barrage
            if (_telegraphTimer > 0)
            {
                NPC.velocity.X *= 0.8f;
                _telegraphTimer--;
                if (_telegraphTimer > 15)
                {
                    _laserAngle = _laserAngle.AngleLerp((target.Center - NPC.Top).ToRotation(), 0.12f);
                }

                if (_telegraphTimer == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SoundEngine.PlaySound(SoundID.Item33, NPC.Top);
                    int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 1.05f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 vel = _laserAngle.ToRotationVector2().RotatedBy(i * 0.09f) * 14.5f;
                        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Top + new Vector2(0f, 22f), vel, ProjectileID.EyeBeam, projDmg, 2f, Main.myPlayer);
                        if (p >= 0 && p < Main.maxProjectiles)
                        {
                            Main.projectile[p].hostile = true;
                            Main.projectile[p].friendly = false;
                        }
                    }
                    _laserCooldown = 140;
                }
                return;
            }

            // Steady colossus stomp toward target
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 3.2f, 0.1f);
            if (ColosseumArenaSubworld.IsInsideSharkPit(NPC.Center))
            {
                NPC.velocity = new Vector2(dir * 6f, -12f);
            }

            // Trigger Seismic Leap Slam
            if (_slamCooldown <= 0 && NPC.velocity.Y == 0f)
            {
                _slamJumpState = 1;
                NPC.velocity = new Vector2(dir * 6f, -13.5f);
                CombatText.NewText(NPC.Hitbox, Color.OrangeRed, "SEISMIC SLAM!", dramatic: true);
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                return;
            }

            // Trigger Telegraphed Siege Laser
            if (_laserCooldown <= 0)
            {
                _telegraphTimer = 45;
                _laserAngle = (target.Center - NPC.Top).ToRotation();
                return;
            }

            // Armor-Shredding Missile Salvo
            if (_missileCooldown <= 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                _missileCooldown = 190;
                SoundEngine.PlaySound(SoundID.Item61, NPC.Center);
                int projDmg = ColosseumEncounterHelper.GetHostileProjectileDamage(NPC, 0.95f);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 vel = new Vector2(i * 5.5f, -7.5f);
                    int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Top + new Vector2(i * 34f, 16f), vel, ProjectileID.SaucerMissile, projDmg, 2f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                    }
                }
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            target.AddBuff(BuffID.BrokenArmor, 240);
        }

        public override void OnKill()
        {
            if (IsInterventionMode && !TrialCompleted)
            {
                TrialCompleted = true;
                ColosseumDirectorSystem.OnWarGolemTrialPassed(NPC, killedOutright: true);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // Draw siege laser telegraph sightline
            if (_telegraphTimer > 0)
            {
                Vector2 origin = NPC.Top + new Vector2(0f, 22f);
                Vector2 end = origin + _laserAngle.ToRotationVector2() * 920f;
                float flash = 0.5f + 0.5f * (float)Math.Sin(Main.GameUpdateCount * 0.6f);
                ColosseumEncounterHelper.DrawTelegraphLine(spriteBatch, origin, end, screenPos, Color.OrangeRed * flash, 5f);
            }

            // Draw landing shockwave warning ring during slam descent
            if (_slamJumpState == 2)
            {
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Bottom, 110f, screenPos, Color.OrangeRed * 0.75f, 3.5f);
            }

            // Molten core glow ring
            ColosseumEncounterHelper.DrawCircleRing(spriteBatch, NPC.Center, 68f, screenPos, new Color(255, 145, 40, 120), 2.5f);
            return true;
        }
    }

    #endregion
}