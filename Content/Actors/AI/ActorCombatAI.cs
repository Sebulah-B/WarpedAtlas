using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Loot;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.Actors.AI
{
    public static class ActorCombatAI
    {
        private static readonly int[] ZenithSwordVisualIds =
        {
            ItemID.Zenith,
            ItemID.TerraBlade,
            ItemID.Meowmere,
            ItemID.StarWrath,
            ItemID.InfluxWaver,
            ItemID.TheHorsemansBlade,
            ItemID.Seedler,
            ItemID.BeeKeeper,
            ItemID.EnchantedSword,
            ItemID.CopperShortsword
        };

        public static Entity FindCombatTarget(AtlasActorNPC actor, float maxRange)
        {
            NPC npc = actor.NPC;

            if (npc.friendly)
            {
                NPC bestTarget = null;
                float bestScore = maxRange;

                Vector2 anchor = (actor.OwnerPlayerIndex >= 0 && actor.OwnerPlayerIndex < Main.maxPlayers && Main.player[actor.OwnerPlayerIndex].active)
                    ? Main.player[actor.OwnerPlayerIndex].Center
                    : npc.Center;

                foreach (NPC candidate in Main.ActiveNPCs)
                {
                    if (!candidate.CanBeChasedBy() || candidate.friendly || candidate.lifeMax <= 5)
                        continue;

                    float distToActor = Vector2.Distance(npc.Center, candidate.Center);
                    float distToOwner = Vector2.Distance(anchor, candidate.Center);

                    if (distToActor > maxRange && distToOwner > maxRange)
                        continue;

                    if (distToActor > 260f && !Collision.CanHitLine(npc.position, npc.width, npc.height, candidate.position, candidate.width, candidate.height))
                        continue;

                    float score = (distToActor * 0.65f) + (distToOwner * 0.35f);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestTarget = candidate;
                    }
                }

                return bestTarget;
            }
            else
            {
                int closestPlayer = Player.FindClosest(npc.position, npc.width, npc.height);
                if (closestPlayer >= 0 && closestPlayer < Main.maxPlayers)
                {
                    Player target = Main.player[closestPlayer];
                    if (target.active && !target.dead && Vector2.Distance(npc.Center, target.Center) <= maxRange)
                    {
                        return target;
                    }
                }

                return null;
            }
        }

        public static void ExecuteClassCombat(
            AtlasActorNPC actor,
            Entity target,
            ref int attackCooldown,
            ref int utilityCooldown)
        {
            if (attackCooldown > 0) attackCooldown--;
            if (utilityCooldown > 0) utilityCooldown--;

            Item weapon = GetEquippedWeapon(actor);

            if (weapon != null && !weapon.IsAir)
            {
                if (IsCloseRangeMeleeWeapon(weapon))
                {
                    RunCloseMeleeCombat(actor, target, weapon, ref attackCooldown, ref utilityCooldown);
                    return;
                }

                if (IsWhipWeapon(weapon))
                {
                    RunWhipCombat(actor, target, weapon, ref attackCooldown, ref utilityCooldown);
                    return;
                }

                if (IsLongRangeWeapon(weapon))
                {
                    RunRangedOrCasterCombat(actor, target, weapon, ref attackCooldown, ref utilityCooldown);
                    return;
                }
            }

            switch (actor.ActivePrefab.Archetype)
            {
                case ClassArchetype.Warrior:
                    RunCloseMeleeCombat(actor, target, weapon, ref attackCooldown, ref utilityCooldown);
                    break;
                case ClassArchetype.Ranger:
                    RunRangedOrCasterCombat(actor, target, weapon, ref attackCooldown, ref utilityCooldown);
                    break;
                case ClassArchetype.Sorcerer:
                    RunRangedOrCasterCombat(actor, target, weapon, ref attackCooldown, ref utilityCooldown);
                    break;
                case ClassArchetype.Summoner:
                    RunWhipCombat(actor, target, weapon, ref attackCooldown, ref utilityCooldown);
                    break;
            }
        }

        private static bool IsWhipWeapon(Item weapon)
        {
            return weapon.shoot > ProjectileID.None && ProjectileID.Sets.IsAWhip[weapon.shoot];
        }

        private static bool IsEnergyArcSword(Item weapon)
        {
            if (weapon == null || weapon.IsAir || weapon.shoot <= ProjectileID.None)
                return false;

            if (ContentSamples.ProjectilesByType.TryGetValue(weapon.shoot, out Projectile proto)
                && proto.aiStyle == ProjAIStyleID.NightsEdge)
            {
                return true;
            }

            return weapon.shoot == ProjectileID.Excalibur
                || weapon.shoot == ProjectileID.TrueExcalibur
                || weapon.shoot == ProjectileID.NightsEdge
                || weapon.shoot == ProjectileID.TrueNightsEdge
                || weapon.shoot == ProjectileID.LightsBane
                || weapon.shoot == ProjectileID.BladeOfGrass
                || weapon.shoot == ProjectileID.Volcano
                || weapon.shoot == ProjectileID.Muramasa
                || weapon.shoot == ProjectileID.PiercingStarlight
                || weapon.shoot == ProjectileID.TerraBlade2
                || weapon.shoot == ProjectileID.TheHorsemansBlade;
        }

        private static bool IsCloseRangeMeleeWeapon(Item weapon)
        {
            if (IsEnergyArcSword(weapon))
                return true;

            if (weapon.useStyle == ItemUseStyleID.Swing && !weapon.noMelee && weapon.shoot <= ProjectileID.None)
                return true;

            return weapon.DamageType == DamageClass.Melee
                && !weapon.noMelee
                && weapon.shootSpeed <= 6f
                && weapon.shoot > ProjectileID.None;
        }

        private static bool IsLongRangeWeapon(Item weapon)
        {
            return weapon.noMelee
                || weapon.useAmmo != AmmoID.None
                || weapon.DamageType == DamageClass.Ranged
                || weapon.DamageType == DamageClass.Magic
                || (weapon.shoot > ProjectileID.None && !IsCloseRangeMeleeWeapon(weapon) && !IsWhipWeapon(weapon));
        }

        private static float GetEffectiveMeleeReach(Item weapon)
        {
            if (weapon == null || weapon.IsAir)
                return 104f;

            if (weapon.shoot == ProjectileID.TrueExcalibur || weapon.shoot == ProjectileID.TrueNightsEdge || weapon.shoot == ProjectileID.TerraBlade2)
                return 205f;

            if (IsEnergyArcSword(weapon))
                return 160f;

            Main.instance.LoadItem(weapon.type);
            var tex = TextureAssets.Item[weapon.type]?.Value;
            if (tex != null)
            {
                float diag = new Vector2(tex.Width, tex.Height).Length() * Math.Max(0.9f, weapon.scale);
                return Math.Clamp(diag * 1.45f, 96f, 215f);
            }

            return 115f;
        }

        private static void RunCloseMeleeCombat(AtlasActorNPC actor, Entity target, Item weapon, ref int attackCooldown, ref int utilityCooldown)
        {
            NPC npc = actor.NPC;
            Vector2 toTarget = target.Center - npc.Center;
            float dist = toTarget.Length();
            int dir = toTarget.X >= 0 ? 1 : -1;
            npc.direction = dir;

            TryUseArchetypeUtility(actor, target, dist, dir, ref utilityCooldown);

            float reach = GetEffectiveMeleeReach(weapon);
            float desiredStopDist = Math.Min(88f, reach * 0.52f);

            if (dist > desiredStopDist)
            {
                MoveHorizontally(actor, dir, 5.5f, 0.22f);
                JumpIfBlockedOrElevated(actor, target);
            }
            else
            {
                npc.velocity.X *= 0.78f;
            }

            if (dist <= reach && attackCooldown <= 0)
            {
                int swingTicks = GetScaledUseTime(actor, defaultTicks: 22, minTicks: 10);
                actor.TriggerWeaponSwing(swingTicks, toTarget);
                attackCooldown = swingTicks + 2;

                bool firedWeapon = UseEquippedWeapon(actor, weapon, toTarget, ProjectileID.None, extraProjectiles: 0, swingTicks: swingTicks);
                if (!firedWeapon && (weapon == null || weapon.IsAir))
                {
                    SoundEngine.PlaySound(SoundID.Item1, npc.Center);
                }

                bool hasDedicatedSlashProj = IsEnergyArcSword(weapon) || (weapon != null && !weapon.IsAir && weapon.noMelee);
                int bladeBoxWidth = (int)Math.Clamp(reach * 0.85f, 92f, 160f);

                if (!hasDedicatedSlashProj && dist <= bladeBoxWidth + 16f)
                {
                    Rectangle cleaveBox = new Rectangle(
                        (int)(npc.Center.X + (dir == 1 ? 0 : -bladeBoxWidth)),
                        (int)(npc.Center.Y - 48),
                        bladeBoxWidth,
                        96
                    );

                    DealAreaDamage(actor, cleaveBox, npc.damage, knockback: 5.5f);

                    if (weapon == null || weapon.IsAir)
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            Vector2 dustPos = new Vector2(
                                npc.Center.X + dir * Main.rand.NextFloat(16f, 84f),
                                npc.Center.Y + Main.rand.NextFloat(-36f, 36f)
                            );
                            Dust d = Dust.NewDustPerfect(dustPos, DustID.GoldFlame, new Vector2(dir * 2.5f, -0.5f), 100, default, 1.2f);
                            d.noGravity = true;
                        }
                    }
                }
            }
        }

        private static void RunWhipCombat(AtlasActorNPC actor, Entity target, Item weapon, ref int attackCooldown, ref int utilityCooldown)
        {
            NPC npc = actor.NPC;
            Vector2 toTarget = target.Center - npc.Center;
            float dist = toTarget.Length();
            int faceDir = toTarget.X >= 0 ? 1 : -1;
            npc.direction = faceDir;

            TryUseArchetypeUtility(actor, target, dist, faceDir, ref utilityCooldown);

            float whipRange = (weapon != null && !weapon.IsAir && weapon.shoot > ProjectileID.None) ? 310f : 165f;

            if (dist < 110f)
            {
                MoveHorizontally(actor, -faceDir, 4.2f, 0.18f);
            }
            else if (dist > whipRange * 0.85f)
            {
                MoveHorizontally(actor, faceDir, 4.9f, 0.2f);
                JumpIfBlockedOrElevated(actor, target);
            }
            else
            {
                npc.velocity.X *= 0.8f;
            }

            if (dist <= whipRange && attackCooldown <= 0)
            {
                int useTicks = GetScaledUseTime(actor, defaultTicks: 28, minTicks: 10);
                actor.TriggerWeaponSwing(useTicks, toTarget);
                attackCooldown = useTicks + 2;

                bool firedEquipped = UseEquippedWeapon(actor, weapon, toTarget, ProjectileID.None, extraProjectiles: 0, swingTicks: useTicks);

                if (!firedEquipped && dist <= 165f)
                {
                    SoundEngine.PlaySound(SoundID.Item1, npc.Center);
                    Rectangle whipBox = new Rectangle(
                        (int)(npc.Center.X + (faceDir == 1 ? 0 : -160)),
                        (int)(npc.Center.Y - 36),
                        160,
                        72
                    );
                    DealAreaDamage(actor, whipBox, (int)(npc.damage * 0.9f), knockback: 3.5f);

                    for (int i = 1; i <= 10; i++)
                    {
                        Vector2 pt = npc.Center + new Vector2(faceDir * i * 15f, (float)Math.Sin(i * 0.6f) * 10f);
                        Dust d = Dust.NewDustPerfect(pt, DustID.PurpleTorch, Vector2.Zero, 80, default, 1.15f);
                        d.noGravity = true;
                    }
                }
            }
        }

        private static void RunRangedOrCasterCombat(AtlasActorNPC actor, Entity target, Item weapon, ref int attackCooldown, ref int utilityCooldown)
        {
            NPC npc = actor.NPC;
            Vector2 toTarget = target.Center - npc.Center;
            float dist = toTarget.Length();
            int faceDir = toTarget.X >= 0 ? 1 : -1;
            npc.direction = faceDir;

            TryUseArchetypeUtility(actor, target, dist, faceDir, ref utilityCooldown);

            if (dist < 175f)
            {
                MoveHorizontally(actor, -faceDir, 4.5f, 0.19f);
                if (npc.collideX)
                    actor.PerformSmartJump(false);
            }
            else if (dist > 480f)
            {
                MoveHorizontally(actor, faceDir, 4.8f, 0.2f);
                JumpIfBlockedOrElevated(actor, target);
            }
            else
            {
                npc.velocity.X *= 0.8f;
            }

            bool isZenith = weapon != null && !weapon.IsAir && weapon.shoot == ProjectileID.FinalFractal;
            bool hasLineOfSight = isZenith || Collision.CanHitLine(npc.position, npc.width, npc.height, target.position, target.width, target.height);

            if (dist <= 800f && attackCooldown <= 0 && hasLineOfSight)
            {
                int useTicks = GetScaledUseTime(actor, defaultTicks: 32, minTicks: 8);
                actor.TriggerWeaponSwing(Math.Min(20, useTicks), toTarget);
                attackCooldown = useTicks;

                Vector2 aim = toTarget;
                if (weapon == null || weapon.IsAir || weapon.useAmmo == AmmoID.Arrow)
                {
                    aim.Y -= Math.Abs(aim.X) * 0.04f;
                }

                bool unarmed = weapon == null || weapon.IsAir;
                int fallbackProj = actor.ActivePrefab.Archetype == ClassArchetype.Sorcerer
                    ? (actor.ActivePrefab.Tier >= 5 ? ProjectileID.DiamondBolt : ProjectileID.SapphireBolt)
                    : ProjectileID.WoodenArrowFriendly;
                int bonusSpread = unarmed ? (actor.ActivePrefab.Tier >= 4 ? 1 : 0) : 0;

                UseEquippedWeapon(actor, weapon, aim, fallbackProj, extraProjectiles: bonusSpread, swingTicks: useTicks);
            }
        }

        private static void TryUseArchetypeUtility(AtlasActorNPC actor, Entity target, float dist, int dir, ref int utilityCooldown)
        {
            NPC npc = actor.NPC;

            switch (actor.ActivePrefab.Archetype)
            {
                case ClassArchetype.Warrior:
                    if (dist > 155f && dist < 440f && npc.velocity.Y == 0f && utilityCooldown <= 0)
                    {
                        npc.velocity = new Vector2(dir * 7.8f * actor.MoveSpeedMultiplier, -6.8f);
                        utilityCooldown = 150;
                        SpawnBurstDust(npc.Bottom, DustID.Torch, 10);
                    }
                    break;

                case ClassArchetype.Sorcerer:
                    if (dist < 130f && utilityCooldown <= 0)
                    {
                        Vector2 blinkDest = npc.position + new Vector2(-dir * 160f, -16f);
                        if (!Collision.SolidCollision(blinkDest, npc.width, npc.height))
                        {
                            SpawnBurstDust(npc.Center, DustID.MagicMirror, 14);
                            npc.position = blinkDest;
                            npc.velocity = Vector2.Zero;
                            SoundEngine.PlaySound(SoundID.Item8, npc.Center);
                            SpawnBurstDust(npc.Center, DustID.MagicMirror, 14);
                            utilityCooldown = 240;
                        }
                    }
                    break;

                case ClassArchetype.Summoner:
                    if (dist <= 720f && utilityCooldown <= 0)
                    {
                        int baseSpiritCd = Math.Max(32, 68 - actor.ActivePrefab.Tier * 4);
                        utilityCooldown = Math.Max(16, (int)Math.Round(baseSpiritCd / actor.AttackSpeedMultiplier));

                        Vector2 spiritOrigin = npc.Top + new Vector2(-dir * 14f, -18f);
                        SpawnBurstDust(spiritOrigin, DustID.PurpleTorch, 6);

                        Vector2 vel = Vector2.Normalize(target.Center - spiritOrigin) * 10.5f;
                        SpawnActorProjectile(actor, spiritOrigin, vel, ProjectileID.AmethystBolt, (int)(npc.damage * 0.75f), 1.5f);
                    }
                    break;
            }
        }

        private static int ResolveWeaponProjectileType(AtlasActorNPC actor, Item weapon, int fallbackProjType)
        {
            int projType = weapon.shoot;

            if (weapon.useAmmo == AmmoID.Bullet && (projType <= ProjectileID.None || projType == ProjectileID.PurificationPowder))
            {
                return actor.ActivePrefab.Tier >= 5 ? ProjectileID.BulletHighVelocity : ProjectileID.Bullet;
            }

            if (weapon.useAmmo == AmmoID.Arrow && projType <= ProjectileID.None)
            {
                return actor.ActivePrefab.Tier >= 5 ? ProjectileID.HolyArrow : ProjectileID.WoodenArrowFriendly;
            }

            if (weapon.useAmmo == AmmoID.Dart && projType <= ProjectileID.None)
                return ProjectileID.PoisonDartBlowgun;

            if (weapon.useAmmo == AmmoID.Rocket && projType <= ProjectileID.None)
                return ProjectileID.RocketI;

            if (weapon.useAmmo == AmmoID.Gel && projType <= ProjectileID.None)
                return ProjectileID.Flames;

            if (weapon.useAmmo == AmmoID.FallenStar && projType <= ProjectileID.None)
                return ProjectileID.StarCannonStar;

            return projType > ProjectileID.None ? projType : fallbackProjType;
        }

        private static bool IsPersistentSummonProjectile(Projectile proj)
        {
            return proj.minion || proj.sentry || Main.projPet[proj.type];
        }

        private static void ConfigureSpawnedActorProjectile(AtlasActorNPC actor, Item weapon, Projectile proj, int finalDamage, int swingTicks)
        {
            proj.friendly = actor.NPC.friendly;
            proj.hostile = !actor.NPC.friendly;
            proj.CritChance = actor.CritChanceBonus;

            if (!actor.NPC.friendly && proj.damage > finalDamage)
            {
                proj.damage = finalDamage;
            }

            if (proj.TryGetGlobalProjectile(out ActorOwnedProjectileGlobal ownedGlobal))
            {
                ownedGlobal.OwnerActorNpcIndex = actor.NPC.whoAmI;
            }

            // 1.4.4 Energy-arc swords (Excalibur, True Excalibur, Night's Edge, Terra Blade, Starlight)
            if (proj.aiStyle == ProjAIStyleID.NightsEdge)
            {
                int dir = actor.NPC.direction == 0 ? 1 : actor.NPC.direction;
                float scale = weapon != null && !weapon.IsAir ? Math.Max(1.1f, weapon.scale) : 1.2f;
                proj.hide = false;
                proj.ownerHitCheck = false;
                proj.direction = dir;
                proj.velocity = new Vector2(dir, 0f);
                proj.ai[0] = dir;
                proj.ai[1] = Math.Max(16, swingTicks);
                proj.ai[2] = scale;
                proj.Center = actor.NPC.Center;
            }
            
            // Zenith (FinalFractal, aiStyle 182)
            else if (proj.type == ProjectileID.FinalFractal || proj.aiStyle == 182)
            {
                int dir = actor.NPC.direction == 0 ? 1 : actor.NPC.direction;
                proj.hide = false;
                proj.ownerHitCheck = false;
                proj.direction = dir;
                proj.Center = actor.NPC.Center;
            }
            // Whips
            else if (proj.aiStyle == ProjAIStyleID.Whip || ProjectileID.Sets.IsAWhip[proj.type])
            {
                int dir = actor.NPC.direction == 0 ? 1 : actor.NPC.direction;
                proj.hide = false;
                proj.ownerHitCheck = false;
                proj.direction = dir;
                proj.ai[0] = 0f;
                proj.ai[1] = Math.Max(18, swingTicks);
                proj.Center = actor.NPC.Center;
            }

            if (IsPersistentSummonProjectile(proj))
            {
                proj.timeLeft = Math.Min(proj.timeLeft, 3600);
                actor.RegisterOwnedProjectile(proj);
            }

            proj.netUpdate = true;
        }

        private static bool UseEquippedWeapon(
            AtlasActorNPC actor,
            Item weapon,
            Vector2 aimVector,
            int fallbackProjType,
            int extraProjectiles,
            int swingTicks = 22)
        {
            NPC npc = actor.NPC;
            Vector2 dirVec = aimVector.LengthSquared() > 0.001f
                ? Vector2.Normalize(aimVector)
                : new Vector2(npc.direction == 0 ? 1 : npc.direction, 0f);

            int rawDamage = Math.Max(12, npc.damage);
            float knockback = weapon != null && !weapon.IsAir ? Math.Max(2f, weapon.knockBack) : 3.5f;

            if (weapon == null || weapon.IsAir)
            {
                if (fallbackProjType > ProjectileID.None)
                {
                    SoundEngine.PlaySound(SoundID.Item5, npc.Center);
                    SpawnSpreadProjectiles(actor, weapon, npc.Center, dirVec * 12f, fallbackProjType, rawDamage, knockback, 1 + extraProjectiles, swingTicks, aimVector);
                    return true;
                }
                return false;
            }

            actor.PrepareDummyForItemUse(dirVec);

            if (weapon.UseSound.HasValue)
            {
                SoundEngine.PlaySound(weapon.UseSound.Value, npc.Center);
            }
            else
            {
                SoundEngine.PlaySound(SoundID.Item1, npc.Center);
            }

            if (weapon.buffType > 0)
            {
                int buffTicks = weapon.buffTime > 0 ? weapon.buffTime : 360;
                actor.VisualDummy.AddBuff(weapon.buffType, buffTicks);

                if (npc.friendly && actor.OwnerPlayerIndex >= 0 && actor.OwnerPlayerIndex < Main.maxPlayers)
                {
                    Player owner = Main.player[actor.OwnerPlayerIndex];
                    if (owner.active && !owner.dead && Vector2.Distance(npc.Center, owner.Center) <= 720f)
                    {
                        owner.AddBuff(weapon.buffType, buffTicks);
                    }
                }
            }

            try
            {
                ItemLoader.UseItem(weapon, actor.VisualDummy);
            }
            catch { }

            int projType = ResolveWeaponProjectileType(actor, weapon, fallbackProjType);
            if (projType <= ProjectileID.None)
            {
                return weapon.buffType > 0;
            }

            if (Main.netMode == NetmodeID.MultiplayerClient)
                return true;

            float speed = weapon.shootSpeed > 0.5f ? weapon.shootSpeed : 12f;
            Vector2 baseVelocity = dirVec * speed;

            int finalDamage = npc.friendly
                ? rawDamage
                : Math.Max(12, rawDamage / (Main.masterMode ? 4 : (Main.expertMode ? 3 : 2)));

            var source = new EntitySource_ItemUse_WithAmmo(actor.VisualDummy, weapon, weapon.useAmmo);

            bool[] wasProjActive = new bool[Main.maxProjectiles];
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                wasProjActive[i] = Main.projectile[i].active;
            }

            bool[] wasNpcActive = new bool[Main.maxNPCs];
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                wasNpcActive[i] = Main.npc[i].active;
            }

            bool spawnDefault = true;
            try
            {
                spawnDefault = ItemLoader.Shoot(weapon, actor.VisualDummy, source, npc.Center, baseVelocity, projType, finalDamage, knockback);
            }
            catch
            {
                spawnDefault = true;
            }

            if (spawnDefault)
            {
                int totalCount = 1 + extraProjectiles;
                if (projType == ProjectileID.VampireKnife)
                    totalCount = Math.Max(totalCount, 5);
                else if (projType == ProjectileID.FinalFractal)
                    totalCount = Math.Max(totalCount, 3);

                SpawnSpreadProjectiles(actor, weapon, npc.Center, baseVelocity, projType, rawDamage, knockback, totalCount, swingTicks, aimVector);
            }

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                if (!wasProjActive[i] && Main.projectile[i].active)
                {
                    ConfigureSpawnedActorProjectile(actor, weapon, Main.projectile[i], finalDamage, swingTicks);
                }
            }

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (!wasNpcActive[i] && i != npc.whoAmI && Main.npc[i].active)
                {
                    NPC spawned = Main.npc[i];
                    if (!spawned.boss && !spawned.CountsAsACritter)
                    {
                        spawned.friendly = npc.friendly;
                        actor.RegisterOwnedMinionNPC(i);
                        spawned.netUpdate = true;
                    }
                }
            }

            return true;
        }

        private static void SpawnSpreadProjectiles(
            AtlasActorNPC actor,
            Item weapon,
            Vector2 origin,
            Vector2 baseVelocity,
            int projType,
            int rawDamage,
            float knockback,
            int count,
            int swingTicks,
            Vector2 targetOffset)
        {
            float spreadStep = projType == ProjectileID.VampireKnife ? 0.045f : 0.08f;

            for (int i = 0; i < count; i++)
            {
                float offset = count > 1 ? (i - (count - 1) * 0.5f) * spreadStep : 0f;
                Vector2 bladeTargetOffset = targetOffset + Main.rand.NextVector2Circular(40f, 40f);
                SpawnActorProjectile(actor, origin, baseVelocity.RotatedBy(offset), projType, rawDamage, knockback, weapon, swingTicks, bladeTargetOffset);
            }
        }

        private static void DealAreaDamage(AtlasActorNPC actor, Rectangle hitbox, int damage, float knockback)
        {
            Item weapon = GetEquippedWeapon(actor);
            DamageClass dmgClass = (weapon != null && !weapon.IsAir)
                ? weapon.DamageType
                : AtlasActorNPC.GetArchetypeDamageClass(actor.ActivePrefab.Archetype);

            if (actor.NPC.friendly)
            {
                foreach (NPC enemy in Main.ActiveNPCs)
                {
                    if (!enemy.CanBeChasedBy() || enemy.friendly)
                        continue;

                    if (enemy.Hitbox.Intersects(hitbox))
                    {
                        NPC.HitModifiers modifiers = enemy.GetIncomingStrikeModifiers(dmgClass, actor.NPC.direction);
                        if (weapon != null && !weapon.IsAir)
                        {
                            try
                            {
                                ItemLoader.ModifyHitNPC(weapon, actor.VisualDummy, enemy, ref modifiers);
                            }
                            catch { }
                        }

                        bool crit = Main.rand.Next(100) < actor.CritChanceBonus;
                        NPC.HitInfo hit = modifiers.ToHitInfo(damage, crit, knockback, damageVariation: true);
                        int dealt = enemy.StrikeNPC(hit);

                        if (weapon != null && !weapon.IsAir && dealt > 0)
                        {
                            try
                            {
                                ItemLoader.OnHitNPC(weapon, actor.VisualDummy, enemy, hit, dealt);
                            }
                            catch { }
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player p = Main.player[i];
                    if (p.active && !p.dead && p.Hitbox.Intersects(hitbox))
                    {
                        p.Hurt(PlayerDeathReason.ByNPC(actor.NPC.whoAmI), damage, actor.NPC.direction);
                    }
                }
            }
        }

        private static void SpawnActorProjectile(
            AtlasActorNPC actor,
            Vector2 position,
            Vector2 velocity,
            int projType,
            int rawDamage,
            float knockback,
            Item weapon = null,
            int swingTicks = 22,
            Vector2? targetOffset = null)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            bool isFriendly = actor.NPC.friendly;
            int finalDamage = isFriendly
                ? Math.Max(10, rawDamage)
                : Math.Max(12, rawDamage / (Main.masterMode ? 4 : (Main.expertMode ? 3 : 2)));

            int owner = isFriendly && actor.OwnerPlayerIndex >= 0 ? actor.OwnerPlayerIndex : Main.myPlayer;
            var source = new EntitySource_Misc("WarpedAtlasActorAttack");

            float ai0 = 0f;
            float ai1 = 0f;
            float ai2 = 0f;
            Vector2 spawnVel = velocity;

            Projectile sample = ContentSamples.ProjectilesByType.TryGetValue(projType, out Projectile proto) ? proto : null;
            if (sample != null && sample.aiStyle == ProjAIStyleID.NightsEdge)
            {
                int dir = actor.NPC.direction == 0 ? 1 : actor.NPC.direction;
                spawnVel = new Vector2(dir, 0f);
                ai0 = dir;
                ai1 = Math.Max(16, swingTicks);
                ai2 = weapon != null && !weapon.IsAir ? Math.Max(1.1f, weapon.scale) : 1.2f;
            }
            else if (projType == ProjectileID.FinalFractal || (sample != null && sample.aiStyle == 182))
            {
                Vector2 offset = targetOffset ?? new Vector2((actor.NPC.direction == 0 ? 1 : actor.NPC.direction) * 260f, 0f);
                if (offset.Length() > 640f)
                {
                    offset = Vector2.Normalize(offset) * 640f;
                }
                spawnVel = offset;
                ai0 = Main.rand.NextFloat(-90f, 90f);
                ai1 = ZenithSwordVisualIds[Main.rand.Next(ZenithSwordVisualIds.Length)];
            }
            
            else if ((sample != null && sample.aiStyle == ProjAIStyleID.Whip) || ProjectileID.Sets.IsAWhip[projType])
            {
                ai0 = 0f;
                ai1 = Math.Max(18, swingTicks);
            }

            int idx = Projectile.NewProjectile(source, position, spawnVel, projType, finalDamage, knockback, owner, ai0, ai1, ai2);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                ConfigureSpawnedActorProjectile(actor, weapon, Main.projectile[idx], finalDamage, swingTicks);
            }
        }

        private static Item GetEquippedWeapon(AtlasActorNPC actor)
        {
            return actor.ActivePrefab?.GearSlots?[AtlasActorPrefab.SlotWeapon];
        }

        private static int GetScaledUseTime(AtlasActorNPC actor, int defaultTicks, int minTicks)
        {
            Item weapon = GetEquippedWeapon(actor);
            int baseTicks = (weapon != null && !weapon.IsAir && weapon.useTime > 0)
                ? Math.Clamp(weapon.useTime, minTicks, 55)
                : defaultTicks;

            return Math.Max(minTicks, (int)Math.Round(baseTicks / actor.AttackSpeedMultiplier));
        }

        private static void MoveHorizontally(AtlasActorNPC actor, int direction, float baseMaxSpeed, float accel)
        {
            float scaledMax = baseMaxSpeed * actor.MoveSpeedMultiplier;
            actor.NPC.velocity.X = MathHelper.Lerp(actor.NPC.velocity.X, direction * scaledMax, accel);
        }

        private static void JumpIfBlockedOrElevated(AtlasActorNPC actor, Entity target)
        {
            NPC npc = actor.NPC;
            bool targetAbove = target.Center.Y < npc.Center.Y - 48f && Math.Abs(target.Center.X - npc.Center.X) < 220f;
            if (npc.collideX || targetAbove)
            {
                actor.PerformSmartJump(targetAbove);
            }
        }

        private static void SpawnBurstDust(Vector2 center, int dustType, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(3.2f, 3.2f);
                Dust d = Dust.NewDustPerfect(center, dustType, vel, 100, default, 1.15f);
                d.noGravity = true;
            }
        }
    }
}