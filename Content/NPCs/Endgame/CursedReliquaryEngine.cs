using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SubworldLibrary;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using WarpedAtlas.Content.Items.Crafting;
using WarpedAtlas.Content.Projectiles;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.NPCs.Endgame
{
    public struct TrappedHeartStoneEntry
    {
        public HeartStoneAspect Aspect;
        public HeartStoneTier Tier;
    }

    public class CursedReliquaryNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Mimic;

        private const int StateDormant = 0;
        private const int StateAwakening = 1;
        private const int StateActive = 2;

        public int State
        {
            get => (int)NPC.ai[0];
            set => NPC.ai[0] = value;
        }

        public readonly List<TrappedHeartStoneEntry> TrappedStones = new();

        private int _effectiveTier = 1;
        private int _visualMimicNpcId = NPCID.Mimic;
        private bool _isGiantMimic;
        private int _stateTimer;

        // Combat Timers & Shield State
        private float _aegisMaxShield;
        private float _aegisCurrentShield;
        private int _aegisRechargeDelay;
        private int _leapCooldown = 80;
        private int _abilityCooldown = 120;
        private int _lightningTelegraphTimer;
        private Vector2 _lightningTargetPos;
        private bool _bloodNovaTriggered;
        private int _regenCounter;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Mimic];
            NPCID.Sets.CantTakeLunchMoney[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = 36;
            NPC.height = 36;
            NPC.aiStyle = -1;
            NPC.damage = 0;
            NPC.defense = 16;
            NPC.lifeMax = 1200;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath6;
            NPC.knockBackResist = 0.25f;
            NPC.friendly = true;
            NPC.chaseable = false;
            NPC.dontTakeDamage = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
        }

        public override bool CheckActive() => false;

        public void ConfigureReliquary(int effectiveTier, int stoneCount, UnifiedRandom rng = null)
        {
            rng ??= Main.rand;
            _effectiveTier = Math.Max(1, effectiveTier);
            TrappedStones.Clear();

            int count = Math.Clamp(stoneCount, 1, 4);
            List<HeartStoneAspect> pool = Enum.GetValues<HeartStoneAspect>().ToList();

            HeartStoneTier baseTier = _effectiveTier >= 9
                ? HeartStoneTier.Sovereign
                : (_effectiveTier >= 4 ? HeartStoneTier.Awakened : HeartStoneTier.Dormant);

            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int pick = rng.Next(pool.Count);
                HeartStoneAspect aspect = pool[pick];
                pool.RemoveAt(pick);

                HeartStoneTier tier = baseTier;
                if (count >= 3 && tier < HeartStoneTier.Sovereign && rng.NextBool(3))
                {
                    tier = (HeartStoneTier)((int)tier + 1);
                }

                TrappedStones.Add(new TrappedHeartStoneEntry { Aspect = aspect, Tier = tier });
            }

            _isGiantMimic = _effectiveTier >= 4 || TrappedStones.Count >= 3;
            if (_isGiantMimic)
            {
                int[] giantTypes = { NPCID.BigMimicHallow, NPCID.BigMimicCrimson, NPCID.BigMimicCorruption, NPCID.BigMimicJungle };
                _visualMimicNpcId = giantTypes[rng.Next(giantTypes.Length)];
            }
            else
            {
                _visualMimicNpcId = rng.NextBool() ? NPCID.Mimic : NPCID.IceMimic;
            }

            NPC.GivenName = _isGiantMimic ? "Teotl-Devourer Reliquary" : "Cursed Reliquary";
            State = StateDormant;
            NPC.friendly = true;
            NPC.chaseable = false;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.netUpdate = true;
        }

        public void TriggerAwakening()
        {
            if (State != StateDormant)
                return;

            State = StateAwakening;
            _stateTimer = 40; // ~0.66s rattling telegraph before leaping into combat
            NPC.friendly = false;
            NPC.chaseable = true;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;

            SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.15f }, NPC.Center);
            CombatText.NewText(NPC.Hitbox, Color.Gold, "CURSED RELIQUARY AWAKENS!", dramatic: true);
            NPC.netUpdate = true;
        }

        private void FinalizeAwakenedCombatStats()
        {
            State = StateActive;
            NPC.friendly = false;
            NPC.chaseable = true;
            NPC.dontTakeDamage = false;

            if (_isGiantMimic)
            {
                NPC.width = 56;
                NPC.height = 56;
                NPC.knockBackResist = 0.08f;
            }
            else
            {
                NPC.width = 36;
                NPC.height = 36;
                NPC.knockBackResist = 0.25f;
            }

            float hpMult = EndgameScalingMath.GetHealthMultiplier(_effectiveTier) * (1f + TrappedStones.Count * 0.28f);
            float dmgMult = EndgameScalingMath.GetDamageMultiplier(_effectiveTier) * (1f + TrappedStones.Count * 0.10f);

            int baseHp = _isGiantMimic ? 2400 : 950;
            int baseDmg = _isGiantMimic ? 54 : 34;

            NPC.lifeMax = Math.Clamp((int)(baseHp * hpMult), 600, 6500000);
            NPC.life = NPC.lifeMax;
            NPC.damage = Math.Clamp((int)(baseDmg * dmgMult), 28, 880);
            NPC.defense = (_isGiantMimic ? 24 : 14) + EndgameScalingMath.GetDefenseBonus(_effectiveTier);

            if (HasAspect(HeartStoneAspect.Aegis))
            {
                _aegisMaxShield = NPC.lifeMax * 0.35f;
                _aegisCurrentShield = _aegisMaxShield;
            }

            BaseDungeonSubworld.TotalMonstersSpawned++;
            NPC.velocity = new Vector2(0f, -7.5f);
            NPC.netUpdate = true;
        }

        private bool HasAspect(HeartStoneAspect aspect)
        {
            for (int i = 0; i < TrappedStones.Count; i++)
            {
                if (TrappedStones[i].Aspect == aspect)
                    return true;
            }
            return false;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (_aegisCurrentShield > 0f)
            {
                modifiers.FinalDamage *= 0.25f; // 75% damage absorbed by Aegis shell until broken
            }
        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone) => AbsorbAegisDamage(damageDone * 3);
        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone) => AbsorbAegisDamage(damageDone * 3);

        private void AbsorbAegisDamage(int shieldLoss)
        {
            if (_aegisCurrentShield <= 0f)
                return;

            _aegisRechargeDelay = 240;
            _aegisCurrentShield = Math.Max(0f, _aegisCurrentShield - shieldLoss);
            if (_aegisCurrentShield <= 0f)
            {
                SoundEngine.PlaySound(SoundID.Item27, NPC.Center);
                CombatText.NewText(NPC.Hitbox, Color.Cyan, "AEGIS SHELL SHATTERED!", dramatic: true);
            }
        }

        public override void AI()
        {
            if (TrappedStones.Count == 0)
            {
                ConfigureReliquary(EndgameRunManager.CurrentEffectiveTier, 1);
            }

            if (State == StateDormant)
            {
                NPC.velocity.X = 0f;
                SnapToFloor();

                if (!Main.dedServ && Main.rand.NextBool(6))
                {
                    TrappedHeartStoneEntry sample = TrappedStones[Main.rand.Next(TrappedStones.Count)];
                    Color col = HeartStoneRegistry.GetSpec(sample.Aspect).AccentColor;
                    Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.WhiteTorch, 0f, -1.1f, 90, col, 1.15f);
                    d.noGravity = true;
                }

                Player local = Main.LocalPlayer;
                if (local != null && local.active && !local.dead && Vector2.Distance(local.Center, NPC.Center) <= 165f)
                {
                    Rectangle hoverBox = NPC.Hitbox;
                    hoverBox.Inflate(18, 18);
                    if (hoverBox.Contains(Main.MouseWorld.ToPoint()))
                    {
                        local.cursorItemIconEnabled = true;
                        local.cursorItemIconID = TrappedStones.Count >= 3 ? ItemID.ShadowChest : ItemID.GoldChest;
                        local.noThrow = 2;

                        if (Main.mouseRight && Main.mouseRightRelease)
                        {
                            TriggerAwakening();
                        }
                    }
                }
                return;
            }

            if (State == StateAwakening)
            {
                NPC.velocity.X = 0f;
                _stateTimer--;

                if (!Main.dedServ && Main.rand.NextBool(2))
                {
                    Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-4f, -1f), 80, default, 1.5f);
                    d.noGravity = true;
                }

                if (_stateTimer <= 0)
                {
                    FinalizeAwakenedCombatStats();
                }
                return;
            }

            // StateActive: Awakened Mictlan Mimic / Teotl-Devourer Combat AI
            NPC.TargetClosest(true);
            Player target = (NPC.target >= 0 && NPC.target < Main.maxPlayers) ? Main.player[NPC.target] : null;
            if (target == null || !target.active || target.dead)
            {
                NPC.velocity.X *= 0.85f;
                return;
            }

            Vector2 toTarget = target.Center - NPC.Center;
            int dir = toTarget.X >= 0f ? 1 : -1;
            NPC.direction = dir;
            NPC.spriteDirection = dir;

            // Aegis Recharge (Itztli)
            if (_aegisMaxShield > 0f)
            {
                if (_aegisRechargeDelay > 0) _aegisRechargeDelay--;
                else if (_aegisCurrentShield < _aegisMaxShield)
                    _aegisCurrentShield = Math.Min(_aegisMaxShield, _aegisCurrentShield + _aegisMaxShield * 0.004f);
            }

            // Blood Regeneration & 50% HP Nova (Mictlantecuhtli)
            if (HasAspect(HeartStoneAspect.Blood) && NPC.life < NPC.lifeMax)
            {
                _regenCounter++;
                if (_regenCounter >= 40)
                {
                    _regenCounter = 0;
                    int heal = Math.Max(8, (int)(NPC.lifeMax * 0.01f));
                    NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
                }

                if (!_bloodNovaTriggered && NPC.life <= NPC.lifeMax * 0.50f)
                {
                    _bloodNovaTriggered = true;
                    SoundEngine.PlaySound(SoundID.Item14, NPC.Center);
                    CombatText.NewText(NPC.Hitbox, Color.Crimson, "MICTLAN BLOOD SURGE!", dramatic: true);
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int projDmg = Math.Max(16, NPC.damage / 3);
                        for (int i = 0; i < 8; i++)
                        {
                            Vector2 vel = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 8.5f;
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, vel, ProjectileID.BloodShot, projDmg, 2f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                        }
                    }
                }
            }

            // Movement & Mimic Leaps
            bool hasted = HasAspect(HeartStoneAspect.Fury) || HasAspect(HeartStoneAspect.Gales);
            float runSpeed = (_isGiantMimic ? 5.2f : 4.4f) * (hasted ? 1.28f : 1f);

            if (_leapCooldown > 0) _leapCooldown--;

            if (NPC.velocity.Y == 0f)
            {
                // Landing triggers Fury / Pyre impact bursts
                if (NPC.oldVelocity.Y > 4.5f && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int projDmg = Math.Max(14, NPC.damage / 3);
                    if (HasAspect(HeartStoneAspect.Fury))
                    {
                        for (int i = -1; i <= 1; i += 2)
                        {
                            int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom - new Vector2(0, 12f), new Vector2(i * 5.5f, -4.5f), ProjectileID.BallofFire, projDmg, 2f, Main.myPlayer);
                            if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                        }
                    }
                    if (HasAspect(HeartStoneAspect.Pyre))
                    {
                        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Bottom - new Vector2(0, 12f), new Vector2(0f, -3f), ProjectileID.GreekFire1, projDmg, 1f, Main.myPlayer);
                        if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
                    }
                }

                if (_leapCooldown <= 0 && toTarget.Length() < 460f)
                {
                    _leapCooldown = hasted ? 75 : 105;
                    float jumpY = toTarget.Y < -60f ? -11.5f : -8.8f;
                    float lungeX = HasAspect(HeartStoneAspect.Precision) ? dir * (runSpeed + 4.5f) : dir * (runSpeed + 2.2f);
                    NPC.velocity = new Vector2(lungeX, jumpY);
                    SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
                }
                else
                {
                    NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * runSpeed, 0.14f);
                    if (NPC.collideX || toTarget.Y < -72f)
                    {
                        NPC.velocity.Y = -9.2f;
                    }
                }
            }

            // Telegraphed Thunder Strike (Tlaloc)
            if (_lightningTelegraphTimer > 0)
            {
                _lightningTelegraphTimer--;
                if (_lightningTelegraphTimer == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 sky = _lightningTargetPos + new Vector2(0f, -260f);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), sky, Vector2.Zero, ModContent.ProjectileType<TlalocArcVisualProj>(), 0, 0f, Main.myPlayer, _lightningTargetPos.X, _lightningTargetPos.Y);
                    int bolt = Projectile.NewProjectile(NPC.GetSource_FromAI(), sky, new Vector2(0f, 14f), ProjectileID.CultistBossLightningOrbArc, Math.Max(16, NPC.damage / 3), 2f, Main.myPlayer);
                    if (bolt >= 0 && bolt < Main.maxProjectiles) { Main.projectile[bolt].hostile = true; Main.projectile[bolt].friendly = false; }
                    SoundEngine.PlaySound(SoundID.Item93, _lightningTargetPos);
                }
            }

            // Periodic Deity Aspect Abilities
            if (_abilityCooldown > 0)
            {
                _abilityCooldown--;
            }
            else
            {
                _abilityCooldown = 165;
                TriggerAspectAbilities(target, toTarget);
            }
        }

        private void TriggerAspectAbilities(Player target, Vector2 toTarget)
        {
            int projDmg = Math.Max(14, NPC.damage / 3);

            if (HasAspect(HeartStoneAspect.Aegis) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 aim = toTarget.SafeNormalize(Vector2.UnitX) * 9.5f;
                int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, aim, ProjectileID.FrostBeam, projDmg, 2f, Main.myPlayer);
                if (p >= 0 && p < Main.maxProjectiles) { Main.projectile[p].hostile = true; Main.projectile[p].friendly = false; }
            }

            if (HasAspect(HeartStoneAspect.Gales) && Vector2.Distance(NPC.Center, target.Center) <= 220f)
            {
                Vector2 push = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                target.velocity += push * 10.5f + new Vector2(0f, -4.5f);
                SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.65f }, NPC.Center);
            }

            if (HasAspect(HeartStoneAspect.Thunder) && _lightningTelegraphTimer <= 0)
            {
                _lightningTelegraphTimer = 42;
                _lightningTargetPos = target.Center;
            }

            if (HasAspect(HeartStoneAspect.Swarm) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    int wisp = NPC.NewNPC(NPC.GetSource_FromAI(), (int)(NPC.Center.X + i * 36f), (int)(NPC.Center.Y - 24f), NPCID.BeeSmall);
                    if (wisp >= 0 && wisp < Main.maxNPCs)
                    {
                        Main.npc[wisp].lifeMax = Math.Max(60, NPC.lifeMax / 14);
                        Main.npc[wisp].life = Main.npc[wisp].lifeMax;
                        Main.npc[wisp].damage = Math.Max(16, NPC.damage / 2);
                        Main.npc[wisp].netUpdate = true;
                    }
                }
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            if (HasAspect(HeartStoneAspect.Precision))
            {
                target.AddBuff(BuffID.Bleeding, 240);
                target.AddBuff(BuffID.Ichor, 180);
            }

            if (HasAspect(HeartStoneAspect.Swarm))
            {
                var prog = target.GetModPlayer<AtlasProgressionPlayer>();
                if (prog.CurrentWard > 0f)
                {
                    float drain = Math.Max(12f, prog.MaxWard * 0.20f);
                    prog.CurrentWard = Math.Max(0f, prog.CurrentWard - drain);
                    CombatText.NewText(target.Hitbox, Color.MediumPurple, $"-{(int)drain} Ward", dramatic: false);
                }
            }
        }

        public override void OnKill()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            var source = NPC.GetSource_Loot();

            // 1. 100% Guaranteed Drops of every Heart-Stone trapped inside this Reliquary
            foreach (TrappedHeartStoneEntry entry in TrappedStones)
            {
                int itemType = HeartStoneRegistry.ResolveItemType(entry.Aspect, entry.Tier);
                if (itemType > 0)
                {
                    Item.NewItem(source, NPC.Hitbox, itemType);
                }
            }

            // 2. Bonus Currency Orbs
            int orbRolls = Math.Max(1, TrappedStones.Count / 2);
            for (int i = 0; i < orbRolls; i++)
            {
                string orbName = EndgameTrapAndEncounterInjector.RollEndgameOrb(_effectiveTier, MonsterRarity.Rare, Main.rand);
                if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                {
                    Item.NewItem(source, NPC.Hitbox, orb.Type);
                }
            }
        }

        private void SnapToFloor()
        {
            int tx = (int)(NPC.Center.X / 16f);
            int ty = (int)(NPC.Center.Y / 16f);
            for (int y = ty; y < ty + 20; y++)
            {
                if (WorldGen.InWorld(tx, y))
                {
                    Tile t = Main.tile[tx, y];
                    if (t.HasUnactuatedTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
                    {
                        NPC.Bottom = new Vector2(NPC.Center.X, y * 16f);
                        break;
                    }
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Color primaryColor = TrappedStones.Count > 0
                ? HeartStoneRegistry.GetSpec(TrappedStones[0].Aspect).AccentColor
                : Color.Gold;

            if (State == StateDormant || State == StateAwakening)
            {
                int chestItemId = TrappedStones.Count >= 3 ? ItemID.ShadowChest : ItemID.GoldChest;
                Main.instance.LoadItem(chestItemId);
                Texture2D chestTex = TextureAssets.Item[chestItemId].Value;

                float shakeX = State == StateAwakening ? (float)Math.Sin(Main.GameUpdateCount * 1.4f) * 4f : 0f;
                Vector2 drawPos = NPC.Bottom - screenPos + new Vector2(shakeX, 2f);
                Vector2 origin = new Vector2(chestTex.Width * 0.5f, chestTex.Height);

                float pulse = 0.55f + 0.35f * (float)Math.Sin(Main.GameUpdateCount * 0.08f);
                spriteBatch.Draw(chestTex, drawPos, null, primaryColor * pulse, 0f, origin, 1.18f, SpriteEffects.None, 0f);
                spriteBatch.Draw(chestTex, drawPos, null, drawColor, 0f, origin, 1.06f, SpriteEffects.None, 0f);
                return false;
            }

            Main.instance.LoadNPC(_visualMimicNpcId);
            Texture2D mimicTex = TextureAssets.Npc[_visualMimicNpcId].Value;
            int totalFrames = Math.Max(1, Main.npcFrameCount[_visualMimicNpcId]);
            int frameH = mimicTex.Height / totalFrames;
            int frameIdx = NPC.velocity.Y != 0f
                ? Math.Min(3, totalFrames - 1)
                : ((int)(Main.GameUpdateCount / 6) % Math.Min(4, totalFrames));

            Rectangle srcRect = new Rectangle(0, frameIdx * frameH, mimicTex.Width, frameH);
            Vector2 mimicOrigin = new Vector2(srcRect.Width * 0.5f, srcRect.Height);
            Vector2 mimicPos = NPC.Bottom - screenPos + new Vector2(0f, 2f);
            SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            spriteBatch.Draw(mimicTex, mimicPos, srcRect, primaryColor * 0.55f, 0f, mimicOrigin, 1.08f, fx, 0f);
            spriteBatch.Draw(mimicTex, mimicPos, srcRect, drawColor, 0f, mimicOrigin, 1.0f, fx, 0f);
            return false;
        }

        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (TrappedStones.Count == 0)
                return;

            Player local = Main.LocalPlayer;
            if (local == null || !local.active || Vector2.Distance(local.Center, NPC.Center) > 540f)
                return;

            var font = FontAssets.MouseText.Value;
            Vector2 basePos = NPC.Top - screenPos - new Vector2(0f, 18f);

            string title = State == StateDormant
                ? $"Cursed Reliquary ({TrappedStones.Count} Heart-Stone{(TrappedStones.Count > 1 ? "s" : "")}) [Right-Click]"
                : (_isGiantMimic ? "Teotl-Devourer Mimic" : "Mictlan Mimic");

            Color headerColor = State == StateDormant ? new Color(255, 220, 110) : new Color(255, 115, 95);
            Vector2 titleSize = font.MeasureString(title) * 0.72f;
            Utils.DrawBorderStringFourWay(spriteBatch, font, title, basePos.X, basePos.Y - 18f, headerColor, Color.Black, new Vector2(titleSize.X * 0.5f / 0.72f, titleSize.Y / 0.72f), 0.72f);

            List<string> tags = new(TrappedStones.Count);
            foreach (TrappedHeartStoneEntry entry in TrappedStones)
            {
                HeartStoneSpec spec = HeartStoneRegistry.GetSpec(entry.Aspect);
                tags.Add($"{HeartStoneRegistry.GetTierPrefix(entry.Tier)} {spec.AspectTitle} ({spec.DeityName})");
            }

            string subLine = string.Join(" · ", tags);
            Color subColor = HeartStoneRegistry.GetSpec(TrappedStones[0].Aspect).AccentColor;
            Vector2 subSize = font.MeasureString(subLine) * 0.66f;
            Utils.DrawBorderStringFourWay(spriteBatch, font, subLine, basePos.X, basePos.Y, subColor, Color.Black, new Vector2(subSize.X * 0.5f / 0.66f, subSize.Y / 0.66f), 0.66f);

            if (_lightningTelegraphTimer > 0)
            {
                ColosseumEncounterHelper.DrawCircleRing(spriteBatch, _lightningTargetPos, 48f, screenPos, Color.Cyan * 0.85f, 3f, 20);
            }
        }
    }

    public static class CursedReliquarySpawnerHelper
    {
        public static void PopulateDungeonReliquaries(List<RoomNode> nodes, MapRunContext run, UnifiedRandom rng)
        {
            if (nodes == null || nodes.Count == 0 || Main.netMode == NetmodeID.MultiplayerClient)
                return;

            List<RoomNode> candidates = nodes
                .Where(n => n.Type != RoomType.Entrance && n.Type != RoomType.BossArena)
                .ToList();

            if (candidates.Count == 0)
                return;

            // Prioritize dead-end branches first so exploration is rewarded
            candidates = candidates
                .OrderByDescending(n => n.IsDeadEnd)
                .ThenBy(_ => rng.Next())
                .ToList();

            int baseCount = run.Activity == EndgameActivityType.EndgameMap ? 2 : 1;
            int bonusFromMods = run.Modifiers.Any(m => m.Id == MapModifierId.CursedReliquaries) ? 2 : 0;
            int targetCount = Math.Clamp(baseCount + bonusFromMods, 1, candidates.Count);

            var source = new EntitySource_WorldGen();
            int npcType = ModContent.NPCType<CursedReliquaryNPC>();

            for (int i = 0; i < targetCount; i++)
            {
                RoomNode room = candidates[i];
                Rectangle dryBounds = room.WaterSurfaceY > 0
                    ? new Rectangle(room.TileBounds.X, room.TileBounds.Y, room.TileBounds.Width, Math.Max(8, room.WaterSurfaceY - room.TileBounds.Y - 1))
                    : room.TileBounds;

                Vector2 floorPos = BaseDungeonSubworld.FindOpenFloorInRoom(dryBounds, rng);
                int idx = NPC.NewNPC(source, (int)floorPos.X, (int)floorPos.Y, npcType);
                if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].ModNPC is CursedReliquaryNPC reliquary)
                {
                    int maxStones = run.MapTier >= 9 ? 4 : (run.MapTier >= 4 ? 3 : 2);
                    int stoneCount = room.IsDeadEnd ? maxStones : rng.Next(1, maxStones + 1);
                    reliquary.ConfigureReliquary(run.MapTier, stoneCount, rng);
                    Main.npc[idx].Bottom = floorPos;
                    Main.npc[idx].netUpdate = true;
                }
            }
        }
    }

    public class CursedReliquaryCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "reliquary";
        public override string Usage => "/reliquary [1-4 | stones]";
        public override string Description => "Spawns a Cursed Reliquary (1-4 Heart-Stones) at your cursor, or grants test Heart-Stones.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length > 0 && args[0].Equals("stones", StringComparison.OrdinalIgnoreCase))
            {
                var src = caller.Player.GetSource_Misc("HeartStonesTest");
                foreach (HeartStoneAspect aspect in Enum.GetValues<HeartStoneAspect>())
                {
                    int type = HeartStoneRegistry.ResolveItemType(aspect, HeartStoneTier.Awakened);
                    if (type > 0) caller.Player.QuickSpawnItem(src, type, 3);
                }
                caller.Reply("Granted 3 of each Awakened Heart-Stone!", Color.Gold);
                return;
            }

            int count = 2;
            if (args.Length > 0 && int.TryParse(args[0], out int parsed))
            {
                count = Math.Clamp(parsed, 1, 4);
            }

            Vector2 spawnPos = Collision.SolidCollision(Main.MouseWorld - new Vector2(18, 36), 36, 36)
                ? caller.Player.Bottom + new Vector2(caller.Player.direction * 64f, 0f)
                : Main.MouseWorld;

            int idx = NPC.NewNPC(new EntitySource_Misc("TestReliquary"), (int)spawnPos.X, (int)spawnPos.Y, ModContent.NPCType<CursedReliquaryNPC>());
            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].ModNPC is CursedReliquaryNPC reliquary)
            {
                int tier = Math.Max(1, EndgameRunManager.CurrentEffectiveTier);
                reliquary.ConfigureReliquary(tier, count, Main.rand);
                Main.npc[idx].Bottom = spawnPos;
                caller.Reply($"Spawned Cursed Reliquary with {count} Heart-Stone(s)! Right-click it to awaken.", Color.Gold);
            }
        }
    }
}