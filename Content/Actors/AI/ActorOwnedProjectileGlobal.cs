using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;

namespace WarpedAtlas.Content.Actors.AI
{
    public class ActorOwnedProjectileGlobal : GlobalProjectile
    {
        public override bool InstancePerEntity => true;

        public int OwnerActorNpcIndex { get; set; } = -1;

        private struct SavedPlayerState
        {
            public bool Valid;
            public int PlayerIndex;
            public Vector2 Position;
            public Vector2 Velocity;
            public int Direction;
            public int ItemAnimation;
            public int ItemAnimationMax;
            public int ItemTime;
            public int ItemTimeMax;
            public float ItemRotation;
            public int SelectedItem;
            public Item HeldItem;
            public int HeldProj;
        }

        private SavedPlayerState _savedState;

        private static bool NeedsOwnerProxy(Projectile proj)
        {
            return proj.aiStyle == ProjAIStyleID.NightsEdge      // Excalibur, True Excalibur, Night's Edge, Terra Blade, Starlight
                || proj.type == ProjectileID.FinalFractal        // Zenith
                || proj.aiStyle == 182                           // FinalFractal aiStyle
                || proj.aiStyle == ProjAIStyleID.Whip            // All whips
                || proj.aiStyle == ProjAIStyleID.Spear           // Spears & lances
                || proj.aiStyle == ProjAIStyleID.ShortSword      // Rapiers & shortswords
                || proj.aiStyle == ProjAIStyleID.Yoyo            // Yoyos
                || proj.aiStyle == ProjAIStyleID.HeldProjectile  // Arkhalis, Terragrim, Last Prism, channeled beams
                || proj.aiStyle == ProjAIStyleID.Drill           // Drills & chainsaws
                || proj.aiStyle == ProjAIStyleID.Flail           // Flails
                || ProjectileID.Sets.IsAWhip[proj.type];
        }

        private bool TryGetOwnerActor(out AtlasActorNPC actor)
        {
            actor = null;
            if (OwnerActorNpcIndex < 0 || OwnerActorNpcIndex >= Main.maxNPCs)
                return false;

            NPC npc = Main.npc[OwnerActorNpcIndex];
            if (!npc.active || npc.ModNPC is not AtlasActorNPC atlasActor)
                return false;

            actor = atlasActor;
            return true;
        }

        private void ApplyActorProxy(Projectile projectile)
        {
            if (_savedState.Valid)
                return;

            if (!NeedsOwnerProxy(projectile) || !TryGetOwnerActor(out AtlasActorNPC actor))
                return;

            int ownerIdx = projectile.owner;
            if (ownerIdx < 0 || ownerIdx >= Main.maxPlayers)
                return;

            Player player = Main.player[ownerIdx];
            if (!player.active)
                return;

            _savedState = new SavedPlayerState
            {
                Valid = true,
                PlayerIndex = ownerIdx,
                Position = player.position,
                Velocity = player.velocity,
                Direction = player.direction,
                ItemAnimation = player.itemAnimation,
                ItemAnimationMax = player.itemAnimationMax,
                ItemTime = player.itemTime,
                ItemTimeMax = player.itemTimeMax,
                ItemRotation = player.itemRotation,
                SelectedItem = player.selectedItem,
                HeldItem = player.inventory[player.selectedItem],
                HeldProj = player.heldProj
            };

            Vector2 mountDelta = player.MountedCenter - player.Center;
            player.position = actor.NPC.Center - new Vector2(player.width * 0.5f, player.height * 0.5f) - mountDelta;
            player.velocity = actor.NPC.velocity;
            player.direction = actor.NPC.direction == 0 ? 1 : actor.NPC.direction;

            int animMax;
            int animCur;

            if (projectile.aiStyle == ProjAIStyleID.NightsEdge)
            {
                animMax = Math.Max(14, (int)projectile.ai[1]);
                animCur = Math.Max(1, animMax - (int)projectile.localAI[0]);
            }
            else if (projectile.type == ProjectileID.FinalFractal || projectile.aiStyle == 182)
            {
                animMax = 30;
                animCur = Math.Max(1, 30 - (int)projectile.localAI[0]);
            }
            else
            {
                animMax = actor.VisualDummy != null && actor.VisualDummy.itemAnimationMax > 0
                    ? actor.VisualDummy.itemAnimationMax
                    : Math.Max(12, (int)projectile.ai[1]);
                animCur = actor.VisualDummy != null && actor.VisualDummy.itemAnimation > 0
                    ? actor.VisualDummy.itemAnimation
                    : Math.Max(1, animMax - (int)projectile.localAI[0]);
            }

            player.itemAnimationMax = animMax;
            player.itemAnimation = animCur;
            player.itemTimeMax = animMax;
            player.itemTime = animCur;
            player.itemRotation = actor.AimDirection.ToRotation();

            Item weapon = actor.ActivePrefab?.GearSlots?[AtlasActorPrefab.SlotWeapon];
            if (weapon != null && !weapon.IsAir)
            {
                player.inventory[player.selectedItem] = weapon;
            }
            player.heldProj = projectile.whoAmI;
        }

        private void RestoreActorProxy()
        {
            if (!_savedState.Valid)
                return;

            Player player = Main.player[_savedState.PlayerIndex];
            player.position = _savedState.Position;
            player.velocity = _savedState.Velocity;
            player.direction = _savedState.Direction;
            player.itemAnimation = _savedState.ItemAnimation;
            player.itemAnimationMax = _savedState.ItemAnimationMax;
            player.itemTime = _savedState.ItemTime;
            player.itemTimeMax = _savedState.ItemTimeMax;
            player.itemRotation = _savedState.ItemRotation;
            player.inventory[_savedState.SelectedItem] = _savedState.HeldItem;
            player.heldProj = _savedState.HeldProj;

            _savedState.Valid = false;
        }

        public override bool PreAI(Projectile projectile)
        {
            ApplyActorProxy(projectile);
            return true;
        }

        public override void PostAI(Projectile projectile)
        {
            RestoreActorProxy();
        }

        public override bool PreDraw(Projectile projectile, ref Color lightColor)
        {
            ApplyActorProxy(projectile);
            return true;
        }

        public override void PostDraw(Projectile projectile, Color lightColor)
        {
            RestoreActorProxy();
        }
    }
}