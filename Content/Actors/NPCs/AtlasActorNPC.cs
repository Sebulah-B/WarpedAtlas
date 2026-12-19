using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Actors.AI;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.Systems;
using WarpedAtlas.Content.Actors.UI;
using WarpedAtlas.Content.Players;
using WarpedAtlas.Content.Systems.Loot;

namespace WarpedAtlas.Content.Actors.NPCs
{
    public struct ActorComputedStats
    {
        public int MaxLife;
        public int Defense;
        public int Damage;
        public int CritChance;
        public float AttackSpeedMultiplier;
        public float MoveSpeedMultiplier;
        public float DamageReduction;
        public int LifeRegen;
    }

    public struct TrackedSummonProjectile
    {
        public int Index;
        public int Identity;
    }

    public class AtlasActorNPC : ModNPC
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Guide;

        public AtlasActorPrefab ActivePrefab { get; private set; }
        public Player VisualDummy { get; private set; }
        public int OwnerPlayerIndex { get; set; } = -1;
        public Vector2 AimDirection { get; set; } = Vector2.UnitX;
        public readonly Queue<ActorCommand> CommandQueue = new();

        public readonly List<TrackedSummonProjectile> OwnedProjectiles = new();
        public readonly List<int> OwnedMinionNPCs = new();
        public int MaxActiveSummons => ActivePrefab != null ? Math.Clamp(2 + (ActivePrefab.Tier / 3), 2, 4) : 2;

        public int CritChanceBonus { get; private set; } = 5;
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public float DamageReduction { get; private set; } = 0f;
        public int PassiveLifeRegen { get; private set; } = 0;

        private int _activeCommandTicks;
        private int _attackCooldown;
        private int _utilityCooldown;
        private int _airJumpsRemaining;
        private int _stuckTicks;
        private int _regenDelayTicks;
        private int _regenCounter;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;
            NPCID.Sets.ActsLikeTownNPC[Type] = false;
            NPCID.Sets.NoTownNPCHappiness[Type] = true;
        }

        public override void SetDefaults()
        {
            NPC.width = 20;
            NPC.height = 42;
            NPC.aiStyle = -1;
            NPC.damage = 30;
            NPC.defense = 15;
            NPC.lifeMax = 400;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0.5f;
            NPC.friendly = true;
            NPC.dontTakeDamage = true;

            VisualDummy = new Player();
        }

        public void ApplyPrefab(AtlasActorPrefab prefab, int ownerPlayerIndex = -1)
        {
            ActivePrefab = prefab;
            OwnerPlayerIndex = ownerPlayerIndex;

            NPC.GivenName = prefab.DisplayName;
            NPC.lifeMax = prefab.BaseMaxLife;
            NPC.life = prefab.BaseMaxLife;
            NPC.defense = prefab.BaseDefense;
            NPC.damage = prefab.BaseDamage;

            bool isHostile = prefab.Role == ActorRole.HostileExile;
            NPC.friendly = !isHostile;
            NPC.dontTakeDamage = prefab.Role is ActorRole.StaticStory or ActorRole.Vendor;
            NPC.knockBackResist = isHostile ? 0.35f : 0.55f;

            RecalculateStatsFromGear();
            NPC.life = NPC.lifeMax;
            SyncVisualDummy();
        }

        public void TriggerWeaponSwing(int durationTicks, Vector2? aimVector = null)
        {
            VisualDummy ??= new Player();
            VisualDummy.itemAnimation = durationTicks;
            VisualDummy.itemAnimationMax = durationTicks;

            if (aimVector.HasValue && aimVector.Value.LengthSquared() > 0.001f)
            {
                AimDirection = Vector2.Normalize(aimVector.Value);
                NPC.direction = AimDirection.X >= 0f ? 1 : -1;
            }
            else
            {
                AimDirection = new Vector2(NPC.direction == 0 ? 1 : NPC.direction, 0f);
            }
        }

        public void PrepareDummyForItemUse(Vector2 aimVector)
        {
            VisualDummy ??= new Player();
            VisualDummy.active = true;
            VisualDummy.whoAmI = Main.myPlayer;
            VisualDummy.position = NPC.position + new Vector2(0f, NPC.height - VisualDummy.height);
            VisualDummy.direction = NPC.direction == 0 ? 1 : NPC.direction;
            VisualDummy.selectedItem = 0;
            VisualDummy.inventory[0] = ActivePrefab?.GearSlots?[AtlasActorPrefab.SlotWeapon] ?? new Item();

            if (aimVector.LengthSquared() > 0.001f)
            {
                AimDirection = Vector2.Normalize(aimVector);
                VisualDummy.itemRotation = AimDirection.ToRotation();
            }
        }

        public static DamageClass GetArchetypeDamageClass(ClassArchetype archetype)
        {
            return archetype switch
            {
                ClassArchetype.Warrior => DamageClass.Melee,
                ClassArchetype.Ranger => DamageClass.Ranged,
                ClassArchetype.Sorcerer => DamageClass.Magic,
                ClassArchetype.Summoner => DamageClass.Summon,
                _ => DamageClass.Generic
            };
        }

        /// <summary>
        /// Evaluates base stats plus all vanilla and modded gear affixes via ItemLoader & PlayerLoader.
        /// </summary>
        public static ActorComputedStats EvaluateGearStats(AtlasActorPrefab prefab, Item[] gearSlots, Player dummy)
        {
            dummy ??= new Player();
            dummy.ResetEffects();
            try
            {
                PlayerLoader.ResetEffects(dummy);
            }
            catch
            {
                // Safe guard for unspawned dummy players
            }

            int flatArmorDefense = 0;

            if (gearSlots != null)
            {
                // 1. Head, Body, Legs
                for (int i = 0; i < 3; i++)
                {
                    Item armor = gearSlots[i];
                    if (armor != null && !armor.IsAir)
                    {
                        flatArmorDefense += armor.defense;
                        try
                        {
                            ItemLoader.UpdateEquip(armor, dummy);
                        }
                        catch { }
                    }
                }

                // 2. Accessory / Relic
                Item acc = gearSlots[AtlasActorPrefab.SlotAccessory];
                if (acc != null && !acc.IsAir)
                {
                    flatArmorDefense += acc.defense;
                    try
                    {
                        ItemLoader.UpdateEquip(acc, dummy);
                        if (acc.accessory)
                        {
                            ItemLoader.UpdateAccessory(acc, dummy, hideVisual: false);
                        }
                    }
                    catch { }
                }

                // 3. Held Weapon
                Item weapon = gearSlots[AtlasActorPrefab.SlotWeapon];
                if (weapon != null && !weapon.IsAir)
                {
                    try
                    {
                        ItemLoader.HoldItem(weapon, dummy);
                    }
                    catch { }
                }
            }

            // Flush ModPlayer affix bonuses (e.g., AtlasProgressionPlayer) onto dummy fields
            try
            {
                PlayerLoader.PostUpdateEquips(dummy);
            }
            catch { }

            Item equippedWeapon = gearSlots?[AtlasActorPrefab.SlotWeapon];
            DamageClass dmgClass = (equippedWeapon != null && !equippedWeapon.IsAir)
                ? equippedWeapon.DamageType
                : GetArchetypeDamageClass(prefab.Archetype);

            int baseDamage = (equippedWeapon != null && !equippedWeapon.IsAir && equippedWeapon.damage > 0)
                ? Math.Max(prefab.BaseDamage, equippedWeapon.damage)
                : prefab.BaseDamage;

            StatModifier dmgMod = dummy.GetTotalDamage(dmgClass);
            if (equippedWeapon != null && !equippedWeapon.IsAir)
            {
                try
                {
                    ItemLoader.ModifyWeaponDamage(equippedWeapon, dummy, ref dmgMod);
                }
                catch { }
            }

            float totalCrit = dummy.GetTotalCritChance(dmgClass);
            if (equippedWeapon != null && !equippedWeapon.IsAir)
            {
                try
                {
                    ItemLoader.ModifyWeaponCrit(equippedWeapon, dummy, ref totalCrit);
                }
                catch { }
            }

            int bonusLife = Math.Max(0, dummy.statLifeMax2 - dummy.statLifeMax);

            return new ActorComputedStats
            {
                MaxLife = prefab.BaseMaxLife + bonusLife,
                Defense = Math.Max(0, prefab.BaseDefense + flatArmorDefense + dummy.statDefense),
                Damage = Math.Max(1, (int)Math.Round(dmgMod.ApplyTo(baseDamage))),
                CritChance = Math.Clamp((int)Math.Round(totalCrit), 0, 95),
                AttackSpeedMultiplier = Math.Clamp(dummy.GetTotalAttackSpeed(dmgClass), 0.5f, 3.0f),
                MoveSpeedMultiplier = Math.Clamp(dummy.moveSpeed, 0.75f, 2.25f),
                DamageReduction = Math.Clamp(dummy.endurance, 0f, 0.75f),
                LifeRegen = Math.Max(0, dummy.lifeRegen)
            };
        }

        public void RecalculateStatsFromGear()
        {
            if (ActivePrefab == null)
                return;

            VisualDummy ??= new Player();
            float lifeRatio = NPC.lifeMax > 0 ? Math.Clamp(NPC.life / (float)NPC.lifeMax, 0f, 1f) : 1f;

            ActorComputedStats stats = EvaluateGearStats(ActivePrefab, ActivePrefab.GearSlots, VisualDummy);

            NPC.lifeMax = stats.MaxLife;
            NPC.life = Math.Max(1, (int)Math.Round(NPC.lifeMax * lifeRatio));
            NPC.defense = stats.Defense;
            NPC.damage = stats.Damage;

            CritChanceBonus = stats.CritChance;
            AttackSpeedMultiplier = stats.AttackSpeedMultiplier;
            MoveSpeedMultiplier = stats.MoveSpeedMultiplier;
            DamageReduction = stats.DamageReduction;
            PassiveLifeRegen = stats.LifeRegen;

            SyncVisualDummy();
        }

        public void PruneInactiveSummons()
        {
            for (int i = OwnedProjectiles.Count - 1; i >= 0; i--)
            {
                TrackedSummonProjectile tracked = OwnedProjectiles[i];
                if (tracked.Index < 0 || tracked.Index >= Main.maxProjectiles)
                {
                    OwnedProjectiles.RemoveAt(i);
                    continue;
                }

                Projectile proj = Main.projectile[tracked.Index];
                if (!proj.active || proj.identity != tracked.Identity)
                {
                    OwnedProjectiles.RemoveAt(i);
                }
            }

            for (int i = OwnedMinionNPCs.Count - 1; i >= 0; i--)
            {
                int idx = OwnedMinionNPCs[i];
                if (idx < 0 || idx >= Main.maxNPCs || !Main.npc[idx].active)
                {
                    OwnedMinionNPCs.RemoveAt(i);
                }
            }
        }

        public void RegisterOwnedProjectile(Projectile proj)
        {
            if (proj == null || !proj.active)
                return;

            PruneInactiveSummons();

            while (OwnedProjectiles.Count >= MaxActiveSummons)
            {
                TrackedSummonProjectile oldest = OwnedProjectiles[0];
                OwnedProjectiles.RemoveAt(0);

                if (oldest.Index >= 0 && oldest.Index < Main.maxProjectiles)
                {
                    Projectile oldProj = Main.projectile[oldest.Index];
                    if (oldProj.active && oldProj.identity == oldest.Identity)
                    {
                        oldProj.timeLeft = 0;
                        oldProj.active = false;
                        oldProj.netUpdate = true;
                    }
                }
            }

            OwnedProjectiles.Add(new TrackedSummonProjectile
            {
                Index = proj.whoAmI,
                Identity = proj.identity
            });
        }

        public void RegisterOwnedMinionNPC(int npcIndex)
        {
            if (npcIndex < 0 || npcIndex >= Main.maxNPCs || !Main.npc[npcIndex].active)
                return;

            PruneInactiveSummons();

            while (OwnedMinionNPCs.Count >= MaxActiveSummons)
            {
                int oldestIdx = OwnedMinionNPCs[0];
                OwnedMinionNPCs.RemoveAt(0);

                if (oldestIdx >= 0 && oldestIdx < Main.maxNPCs && Main.npc[oldestIdx].active)
                {
                    Main.npc[oldestIdx].active = false;
                    Main.npc[oldestIdx].life = 0;
                    Main.npc[oldestIdx].netUpdate = true;
                }
            }

            OwnedMinionNPCs.Add(npcIndex);
        }

        public void DesummonAllOwnedMinions()
        {
            for (int i = 0; i < OwnedProjectiles.Count; i++)
            {
                TrackedSummonProjectile tracked = OwnedProjectiles[i];
                if (tracked.Index < 0 || tracked.Index >= Main.maxProjectiles)
                    continue;

                Projectile proj = Main.projectile[tracked.Index];
                if (proj.active && proj.identity == tracked.Identity)
                {
                    for (int d = 0; d < 8; d++)
                    {
                        Dust dust = Dust.NewDustDirect(proj.position, proj.width, proj.height, DustID.PurpleTorch, 0f, 0f, 100, default, 1.2f);
                        dust.noGravity = true;
                    }

                    proj.timeLeft = 0;
                    proj.active = false;
                    proj.netUpdate = true;
                }
            }
            OwnedProjectiles.Clear();

            for (int i = 0; i < OwnedMinionNPCs.Count; i++)
            {
                int idx = OwnedMinionNPCs[i];
                if (idx < 0 || idx >= Main.maxNPCs)
                    continue;

                NPC minion = Main.npc[idx];
                if (minion.active)
                {
                    for (int d = 0; d < 10; d++)
                    {
                        Dust dust = Dust.NewDustDirect(minion.position, minion.width, minion.height, DustID.PurpleTorch, 0f, 0f, 100, default, 1.2f);
                        dust.noGravity = true;
                    }

                    minion.active = false;
                    minion.life = 0;
                    minion.netUpdate = true;
                }
            }
            OwnedMinionNPCs.Clear();
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (DamageReduction > 0f)
            {
                modifiers.FinalDamage *= (1f - DamageReduction);
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            _regenDelayTicks = 180; // Pause passive life regen for 3 seconds after taking damage
        }

        public override bool CheckActive()
        {
            if (ActivePrefab != null && ActivePrefab.Role != ActorRole.HostileExile)
                return false;

            return base.CheckActive();
        }

        public override bool CheckDead()
        {
            DesummonAllOwnedMinions();
            return base.CheckDead();
        }

        public override void AI()
        {
            if (ActivePrefab == null)
            {
                NPC.active = false;
                return;
            }

            if (NPC.velocity.Y == 0f)
            {
                _airJumpsRemaining = 2;
            }

            // Tick weapon swing timer strictly once per game tick (60Hz)
            if (VisualDummy != null && VisualDummy.itemAnimation > 0)
            {
                VisualDummy.itemAnimation--;
            }

            // Apply passive life regeneration from gear affixes
            if (_regenDelayTicks > 0)
            {
                _regenDelayTicks--;
            }
            else if (PassiveLifeRegen > 0 && NPC.life < NPC.lifeMax)
            {
                _regenCounter += PassiveLifeRegen;
                if (_regenCounter >= 120)
                {
                    int heal = _regenCounter / 120;
                    _regenCounter %= 120;
                    NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
                }
            }

            // 1. Cutscene / Scripted Command Queue takes top priority
            if (CommandQueue.Count > 0)
            {
                ProcessCutsceneCommand();
                Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);
                return;
            }

            // 2. Role-based AI
            switch (ActivePrefab.Role)
            {
                case ActorRole.StaticStory:
                case ActorRole.Vendor:
                    RunStaticIdleAI();
                    break;

                case ActorRole.Companion:
                    RunCompanionAI();
                    break;

                case ActorRole.HostileExile:
                    RunHostileExileAI();
                    break;
            }

            Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);
        }

        public void PerformSmartJump(bool targetIsAbove)
        {
            if (NPC.velocity.Y == 0f)
            {
                NPC.velocity.Y = -8.4f;
                return;
            }

            if (_airJumpsRemaining > 0 && NPC.velocity.Y > -1.2f)
            {
                _airJumpsRemaining--;
                NPC.velocity.Y = -8.2f;
                SoundEngine.PlaySound(SoundID.DoubleJump, NPC.Center);

                for (int i = 0; i < 8; i++)
                {
                    Dust d = Dust.NewDustDirect(NPC.BottomLeft, NPC.width, 6, DustID.Cloud, 0f, 1.5f, 100, default, 1.2f);
                    d.noGravity = true;
                }
                return;
            }

            if (targetIsAbove && _stuckTicks > 25 && NPC.velocity.Y > -5.5f)
            {
                NPC.velocity.Y = -6.6f;
                Dust d = Dust.NewDustDirect(NPC.BottomLeft, NPC.width, 6, DustID.Torch, 0f, 2f, 100, default, 1.1f);
                d.noGravity = true;
            }
        }

        public override bool CanChat()
        {
            return false;
        }

        private void RunCompanionAI()
        {
            if (OwnerPlayerIndex < 0 || OwnerPlayerIndex >= Main.maxPlayers)
            {
                DesummonAllOwnedMinions();
                NPC.active = false;
                return;
            }

            Player owner = Main.player[OwnerPlayerIndex];
            if (!owner.active || owner.dead)
            {
                NPC.velocity.X *= 0.8f;
                return;
            }

            float distToOwner = Vector2.Distance(NPC.Center, owner.Center);
            float verticalGap = Math.Abs(NPC.Center.Y - owner.Center.Y);

            if (distToOwner > 960f || verticalGap > 300f || _stuckTicks > 95)
            {
                for (int i = 0; i < 12; i++)
                    Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.MagicMirror);

                NPC.Bottom = owner.Bottom;
                NPC.velocity = Vector2.Zero;
                _stuckTicks = 0;
                return;
            }

            if (distToOwner < 640f)
            {
                Entity target = ActorCombatAI.FindCombatTarget(this, maxRange: 640f);
                if (target != null)
                {
                    _stuckTicks = 0;
                    ActorCombatAI.ExecuteClassCombat(this, target, ref _attackCooldown, ref _utilityCooldown);
                    return;
                }
            }

            float dx = owner.Center.X - NPC.Center.X;
            float dy = owner.Center.Y - NPC.Center.Y;
            bool ownerAbove = dy < -48f;

            if (Math.Abs(dx) > 84f || ownerAbove)
            {
                NPC.direction = dx >= 0f ? 1 : -1;
                float moveSpeed = (Math.Abs(dx) > 260f ? 6.8f : 4.8f) * MoveSpeedMultiplier;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, NPC.direction * moveSpeed, 0.2f);

                if (NPC.collideX || ownerAbove)
                {
                    _stuckTicks++;
                    PerformSmartJump(ownerAbove);
                }
                else
                {
                    _stuckTicks = Math.Max(0, _stuckTicks - 1);
                }
            }
            else
            {
                NPC.velocity.X *= 0.82f;
                NPC.direction = owner.direction;
                _stuckTicks = 0;
            }
        }

        private void RunHostileExileAI()
        {
            if (YaototocacSpawner.IsBossActive() && NPC.life >= NPC.lifeMax * 0.95f)
            {
                DesummonAllOwnedMinions();
                for (int i = 0; i < 16; i++)
                {
                    Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Smoke);
                }
                NPC.active = false;
                return;
            }

            Entity target = ActorCombatAI.FindCombatTarget(this, maxRange: 1200f);
            if (target != null)
            {
                ActorCombatAI.ExecuteClassCombat(this, target, ref _attackCooldown, ref _utilityCooldown);
            }
            else
            {
                NPC.velocity.X *= 0.85f;
            }
        }

        public override void OnKill()
        {
            DesummonAllOwnedMinions();

            if (ActivePrefab == null)
                return;

            if (ActivePrefab.Role == ActorRole.Companion && OwnerPlayerIndex >= 0 && OwnerPlayerIndex < Main.maxPlayers)
            {
                Player owner = Main.player[OwnerPlayerIndex];
                if (owner.active)
                {
                    owner.GetModPlayer<AtlasCompanionPlayer>().OnCompanionDowned();
                    CombatText.NewText(NPC.Hitbox, new Color(255, 175, 90), $"{ActivePrefab.DisplayName} is recovering (15s)...", dramatic: true);
                }
                return;
            }

            if (ActivePrefab.Role == ActorRole.HostileExile)
            {
                var exileSource = new EntitySource_Misc("WarpedAtlasExileLoot");

                List<Item> equippedItems = ActivePrefab.GearSlots
                    .Where(item => item != null && !item.IsAir)
                    .ToList();

                int gearDrops = Math.Min(equippedItems.Count, Main.rand.Next(1, 3));
                for (int i = 0; i < gearDrops; i++)
                {
                    int pick = Main.rand.Next(equippedItems.Count);
                    Item droppedGear = equippedItems[pick].Clone();
                    equippedItems.RemoveAt(pick);

                    int idx = Item.NewItem(exileSource, NPC.Center, droppedGear.type);
                    if (idx >= 0 && idx < Main.maxItems)
                    {
                        Main.item[idx] = droppedGear;
                        Main.item[idx].position = NPC.Center;
                        Main.item[idx].velocity = new Vector2(Main.rand.NextFloat(-3f, 3f), -4.5f);
                    }
                }

                int orbRolls = ActivePrefab.Tier >= 5 ? 3 : 2;
                for (int i = 0; i < orbRolls; i++)
                {
                    string orbName = RollExileOrb(ActivePrefab.Tier);
                    if (ModContent.TryFind("WarpedAtlas", orbName, out ModItem orb))
                    {
                        Item.NewItem(exileSource, NPC.Center, orb.Type);
                    }
                }
            }
        }

        private static string RollExileOrb(int tier)
        {
            float roll = Main.rand.NextFloat();
            if (tier >= 5)
            {
                if (roll < 0.15f) return "DivineOrb";
                if (roll < 0.35f) return "ExaltedOrb";
                if (roll < 0.75f) return "ChaosOrb";
                return "RegalOrb";
            }

            if (roll < 0.45f) return "ChaosOrb";
            if (roll < 0.80f) return "RegalOrb";
            return "OrbOfAlchemy";
        }

        private void ProcessCutsceneCommand()
        {
            ActorCommand cmd = CommandQueue.Peek();

            switch (cmd.Type)
            {
                case ActorCommandType.MoveTo:
                    float dx = cmd.TargetPosition.X - NPC.Center.X;
                    if (Math.Abs(dx) <= 12f || _activeCommandTicks >= cmd.DurationTicks)
                    {
                        NPC.velocity.X *= 0.6f;
                        AdvanceCommand();
                    }
                    else
                    {
                        NPC.direction = dx > 0 ? 1 : -1;
                        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, NPC.direction * 3.4f, 0.2f);
                        if (NPC.collideX)
                            PerformSmartJump(cmd.TargetPosition.Y < NPC.Center.Y - 32f);
                        _activeCommandTicks++;
                    }
                    break;

                case ActorCommandType.Face:
                    NPC.direction = cmd.Direction;
                    AdvanceCommand();
                    break;

                case ActorCommandType.UseWeapon:
                    if (_activeCommandTicks == 0)
                        TriggerWeaponSwing(cmd.DurationTicks);
                    _activeCommandTicks++;
                    if (_activeCommandTicks >= cmd.DurationTicks)
                        AdvanceCommand();
                    break;

                case ActorCommandType.Say:
                    if (_activeCommandTicks == 0 && !string.IsNullOrEmpty(cmd.Text))
                    {
                        CombatText.NewText(NPC.Hitbox, new Color(255, 225, 130), cmd.Text, dramatic: true);
                    }
                    _activeCommandTicks++;
                    if (_activeCommandTicks >= cmd.DurationTicks)
                        AdvanceCommand();
                    break;

                case ActorCommandType.Wait:
                    NPC.velocity.X *= 0.8f;
                    _activeCommandTicks++;
                    if (_activeCommandTicks >= cmd.DurationTicks)
                        AdvanceCommand();
                    break;
            }
        }

        private void AdvanceCommand()
        {
            CommandQueue.Dequeue();
            _activeCommandTicks = 0;
        }

        private void RunStaticIdleAI()
        {
            NPC.velocity.X *= 0.8f;

            Player nearest = Main.player[Player.FindClosest(NPC.position, NPC.width, NPC.height)];
            if (nearest != null && nearest.active && Vector2.Distance(NPC.Center, nearest.Center) < 420f)
            {
                NPC.direction = nearest.Center.X >= NPC.Center.X ? 1 : -1;
            }
        }

        private void SyncVisualDummy()
        {
            VisualDummy ??= new Player();
            VisualDummy.active = true;
            VisualDummy.whoAmI = Main.myPlayer;
            VisualDummy.ResetEffects();
            VisualDummy.ResetVisibleAccessories();

            VisualDummy.hair = ActivePrefab.HairStyle;
            VisualDummy.hairColor = ActivePrefab.HairColor;
            VisualDummy.skinColor = ActivePrefab.SkinColor;
            VisualDummy.eyeColor = ActivePrefab.EyeColor;

            // Clear all armor, accessory, and dye slots before applying current gear
            for (int i = 0; i < VisualDummy.armor.Length; i++)
            {
                VisualDummy.armor[i] = new Item();
            }
            for (int i = 0; i < VisualDummy.dye.Length; i++)
            {
                VisualDummy.dye[i] = new Item();
            }

            VisualDummy.head = -1;
            VisualDummy.body = -1;
            VisualDummy.legs = -1;

            Item head = ActivePrefab.GearSlots[AtlasActorPrefab.SlotHead];
            if (head != null && !head.IsAir)
            {
                VisualDummy.armor[0] = head;
                VisualDummy.head = head.headSlot;
            }

            Item body = ActivePrefab.GearSlots[AtlasActorPrefab.SlotBody];
            if (body != null && !body.IsAir)
            {
                VisualDummy.armor[1] = body;
                VisualDummy.body = body.bodySlot;
            }

            Item legs = ActivePrefab.GearSlots[AtlasActorPrefab.SlotLegs];
            if (legs != null && !legs.IsAir)
            {
                VisualDummy.armor[2] = legs;
                VisualDummy.legs = legs.legSlot;
            }

            Item acc = ActivePrefab.GearSlots[AtlasActorPrefab.SlotAccessory];
            if (acc != null && !acc.IsAir)
            {
                VisualDummy.armor[3] = acc;
                VisualDummy.UpdateVisibleAccessory(3, acc, modded: true);
            }

            VisualDummy.selectedItem = 0;
            VisualDummy.inventory[0] = new Item();

            VisualDummy.position = NPC.position + new Vector2(0f, NPC.height - VisualDummy.height);
            VisualDummy.velocity = NPC.velocity;
            VisualDummy.direction = NPC.direction == 0 ? 1 : NPC.direction;
            VisualDummy.oldDirection = VisualDummy.direction;

            VisualDummy.PlayerFrame();

            Item weapon = ActivePrefab.GearSlots[AtlasActorPrefab.SlotWeapon];
            if (VisualDummy.itemAnimation > 0 && weapon != null && !weapon.IsAir)
            {
                float progress = 1f - (VisualDummy.itemAnimation / (float)Math.Max(1, VisualDummy.itemAnimationMax));
                if (weapon.useStyle == ItemUseStyleID.Swing)
                {
                    float armAngle = -VisualDummy.direction * MathHelper.Lerp(2.5f, 0.55f, progress);
                    VisualDummy.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armAngle);
                }
                else
                {
                    Vector2 aim = AimDirection.LengthSquared() > 0.001f ? AimDirection : new Vector2(VisualDummy.direction, 0f);
                    VisualDummy.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, aim.ToRotation() - MathHelper.PiOver2);
                }
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (ActivePrefab == null)
                return false;

            SyncVisualDummy();

            spriteBatch.End();

            Main.PlayerRenderer.DrawPlayer(
                Main.Camera,
                VisualDummy,
                VisualDummy.position,
                0f,
                VisualDummy.fullRotationOrigin,
                0f,
                1f
            );

            spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                Main.DefaultSamplerState,
                DepthStencilState.None,
                Main.Rasterizer,
                null,
                Main.GameViewMatrix.TransformationMatrix
            );

            return false;
        }

        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (ActivePrefab == null || VisualDummy == null || VisualDummy.itemAnimation <= 0)
                return;

            Item weapon = ActivePrefab.GearSlots[AtlasActorPrefab.SlotWeapon];
            if (weapon == null || weapon.IsAir || weapon.noUseGraphic)
                return;

            Main.instance.LoadItem(weapon.type);
            Texture2D tex = TextureAssets.Item[weapon.type].Value;
            if (tex == null)
                return;

            int dir = NPC.direction == 0 ? 1 : NPC.direction;
            float progress = 1f - (VisualDummy.itemAnimation / (float)Math.Max(1, VisualDummy.itemAnimationMax));
            Vector2 handPos = NPC.Center + new Vector2(dir * 2f, 2f) - screenPos;
            float scale = Math.Max(0.85f, weapon.scale);

            SpriteEffects effects = dir == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origin;
            float rotation;

            if (weapon.useStyle == ItemUseStyleID.Swing)
            {
                origin = dir == 1 ? new Vector2(0f, tex.Height) : new Vector2(tex.Width, tex.Height);
                rotation = dir == 1
                    ? MathHelper.Lerp(-MathHelper.PiOver2, MathHelper.ToRadians(110f), progress)
                    : MathHelper.Lerp(MathHelper.PiOver2, MathHelper.ToRadians(-110f), progress);
            }
            else if (weapon.useStyle == ItemUseStyleID.HoldUp)
            {
                handPos = NPC.Center + new Vector2(dir * 6f, -12f) - screenPos;
                origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
                rotation = 0f;
            }
            else
            {
                Vector2 aim = AimDirection.LengthSquared() > 0.001f ? Vector2.Normalize(AimDirection) : new Vector2(dir, 0f);
                float aimAngle = aim.ToRotation();

                if (Item.staff[weapon.type])
                {
                    origin = dir == 1 ? new Vector2(0f, tex.Height) : new Vector2(tex.Width, tex.Height);
                    rotation = dir == 1
                        ? aimAngle + MathHelper.PiOver4
                        : aimAngle + MathHelper.Pi - MathHelper.PiOver4;
                }
                else
                {
                    origin = dir == 1 ? new Vector2(4f, tex.Height * 0.5f) : new Vector2(tex.Width - 4f, tex.Height * 0.5f);
                    rotation = dir == 1 ? aimAngle : aimAngle + MathHelper.Pi;
                }
            }

            Main.EntitySpriteDraw(
                tex,
                handPos,
                null,
                weapon.GetAlpha(drawColor),
                rotation,
                origin,
                scale,
                effects,
                0
            );
        }
    }
}