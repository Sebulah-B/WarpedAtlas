using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SubworldLibrary;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Common.Systems.Endgame;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.Subworlds
{
    /// <summary>
    /// Enforces clean, themed playspace boundaries for Open-Sky Acts (Act 4, Act 5), Open-Sky Boss Arenas,
    /// and the Act 8 Abyss Precipice Boss Arena so players can never clip into world borders or fall endlessly.
    /// </summary>
    public class OpenSkyBoundaryPlayer : ModPlayer
    {
        private Vector2 _lastSafeGroundPos;
        private bool _hasSafeGround;
        private int _warningCooldown;
        private int _rescueCooldown;

        public override void OnEnterWorld()
        {
            _hasSafeGround = false;
            _warningCooldown = 0;
            _rescueCooldown = 0;
        }

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer || Player.dead)
                return;

            if (_warningCooldown > 0) _warningCooldown--;
            if (_rescueCooldown > 0) _rescueCooldown--;

            if (!TryGetActiveOpenBounds(out Rectangle tileBounds, out ActLayoutStyle style))
            {
                _hasSafeGround = false;
                return;
            }

            if (Player.velocity.Y == 0f && IsStandingOnSupport(Player))
            {
                _lastSafeGroundPos = Player.Bottom;
                _hasSafeGround = true;
            }

            float minX = tileBounds.Left * 16f;
            float maxX = tileBounds.Right * 16f;
            float minY = tileBounds.Top * 16f;
            float voidY = tileBounds.Bottom * 16f;

            (int dustId, Color dustColor, string barrierTitle, string barrierMsg) = style switch
            {
                ActLayoutStyle.CelestialArchipelago => (DustID.GoldFlame, new Color(255, 225, 130), "CELESTIAL BARRIER", "Celestial currents turn you back toward Quetzal's sanctuaries."),
                ActLayoutStyle.AbyssColonyDescent => (DustID.BlueTorch, new Color(110, 175, 255), "ABYSSAL UPDRAFT", "Dark currents surge up from the precipice!"),
                _ => (DustID.IceTorch, Color.Cyan, "ALPINE GALE", "Howling alpine gales force you back toward the mountain ridge.")
            };

            // 1. Visible shimmering boundary curtain when player approaches Left, Right, or Ceiling edge
            const float warnMargin = 96f;
            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                if (Player.Center.X < minX + warnMargin)
                    SpawnBoundaryDust(new Vector2(minX, Player.Center.Y + Main.rand.NextFloat(-110f, 110f)), new Vector2(2.4f, 0f), dustId, dustColor);
                else if (Player.Center.X > maxX - warnMargin)
                    SpawnBoundaryDust(new Vector2(maxX, Player.Center.Y + Main.rand.NextFloat(-110f, 110f)), new Vector2(-2.4f, 0f), dustId, dustColor);

                if (Player.Center.Y < minY + warnMargin)
                    SpawnBoundaryDust(new Vector2(Player.Center.X + Main.rand.NextFloat(-140f, 140f), minY), new Vector2(0f, 2.2f), dustId, dustColor);
            }

            // 2. Soft Pushback on Left, Right, and Sky Ceiling
            bool pushed = false;
            if (Player.position.X < minX)
            {
                Player.position.X = minX;
                Player.velocity.X = Math.Max(4.5f, Math.Abs(Player.velocity.X) * 0.5f);
                pushed = true;
            }
            else if (Player.position.X + Player.width > maxX)
            {
                Player.position.X = maxX - Player.width;
                Player.velocity.X = -Math.Max(4.5f, Math.Abs(Player.velocity.X) * 0.5f);
                pushed = true;
            }

            if (Player.position.Y < minY)
            {
                Player.position.Y = minY;
                Player.velocity.Y = Math.Max(3.5f, Math.Abs(Player.velocity.Y) * 0.4f);
                pushed = true;
            }

            if (pushed && _warningCooldown <= 0)
            {
                _warningCooldown = 120;
                SoundEngine.PlaySound(SoundID.Item43 with { Pitch = 0.2f, Volume = 0.65f }, Player.Center);
                CombatText.NewText(Player.Hitbox, dustColor, barrierTitle, dramatic: false);
                Main.NewText(barrierMsg, dustColor);
            }

            // 3. Void-Fall Rescue if the player drops below the lowest island/ridge/precipice floor
            if (Player.position.Y > voidY && _rescueCooldown <= 0)
            {
                _rescueCooldown = 45;
                Vector2 rescueBottom = _hasSafeGround
                    ? _lastSafeGroundPos
                    : (SubworldSystem.IsActive<BaseDungeonSubworld>()
                        ? BaseDungeonSubworld.FindNearestSafeRoomFloor(Player.Center)
                        : new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f));

                Player.Bottom = rescueBottom - new Vector2(0f, 8f);
                Player.velocity = new Vector2(0f, -5.5f);
                Player.fallStart = (int)(Player.position.Y / 16f);

                int slipDmg = Math.Max(0, Math.Min((int)(Player.statLife * 0.10f), Player.statLife - 15));
                if (slipDmg > 0)
                {
                    Player.statLife -= slipDmg;
                    CombatText.NewText(Player.Hitbox, Color.OrangeRed, $"-{slipDmg} (Void Slip)", dramatic: false);
                }

                SoundEngine.PlaySound(SoundID.Item8, Player.Center);
                CombatText.NewText(Player.Hitbox, dustColor, "UPDRAFT RESCUE!", dramatic: true);
                for (int i = 0; i < 20; i++)
                {
                    Vector2 vel = Main.rand.NextVector2Circular(5f, 5f);
                    Dust d = Dust.NewDustPerfect(Player.Center, dustId, vel, 80, dustColor, 1.5f);
                    d.noGravity = true;
                }
            }
        }

        private static bool TryGetActiveOpenBounds(out Rectangle tileBounds, out ActLayoutStyle style)
        {
            tileBounds = Rectangle.Empty;
            MapProfile profile = BaseDungeonSubworld.ActiveProfile;
            style = profile?.LayoutStyle ?? ActLayoutStyle.AlpinePeakAscent;

            if (SubworldSystem.IsActive<BaseDungeonSubworld>() && profile != null && profile.OpenSky && !BaseDungeonSubworld.OpenSkyPlayBounds.IsEmpty)
            {
                tileBounds = BaseDungeonSubworld.OpenSkyPlayBounds;
                return true;
            }

            if (SubworldSystem.IsActive<BossDomainSubworld>() && !BossDomainSubworld.OpenArenaBounds.IsEmpty)
            {
                tileBounds = BossDomainSubworld.OpenArenaBounds;
                return true;
            }

            return false;
        }

        private static bool IsStandingOnSupport(Player player)
        {
            int tx = (int)(player.Center.X / 16f);
            int ty = (int)((player.Bottom.Y + 2f) / 16f);
            if (tx < 5 || tx >= Main.maxTilesX - 5 || ty < 5 || ty >= Main.maxTilesY - 5)
                return false;

            Tile t = Main.tile[tx, ty];
            return t.HasTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]);
        }

        private static void SpawnBoundaryDust(Vector2 pos, Vector2 vel, int dustId, Color color)
        {
            Dust d = Dust.NewDustPerfect(pos, dustId, vel, 90, color, 1.35f);
            d.noGravity = true;
        }
    }

    /// <summary>
    /// Drives active Volcanic Foundry Floor Vents in Act 6 (Xiuhtecuhtli's Core) and Act 6's Boss Arena:
    /// telegraphs with rising lava steam before erupting ProjectileID.GeyserTrap jets!
    /// </summary>
    public class VolcanicFoundryHazardSystem : ModSystem
    {
        public static readonly List<Point> ActiveFloorVents = new();

        public static void ClearVents() => ActiveFloorVents.Clear();

        public override void OnWorldUnload() => ActiveFloorVents.Clear();

        public override void PostUpdateWorld()
        {
            if (ActiveFloorVents.Count == 0)
                return;

            if (!SubworldSystem.IsActive<BaseDungeonSubworld>() && !SubworldSystem.IsActive<BossDomainSubworld>())
            {
                ActiveFloorVents.Clear();
                return;
            }

            Player local = Main.LocalPlayer;
            if (local == null || !local.active)
                return;

            const int cycle = 210; // 3.5s cadence per vent (staggered by index)
            int trapDmg = EndgameScalingMath.GetTrapDamage(Math.Max(6, BaseDungeonSubworld.CurrentMapTier));

            for (int i = 0; i < ActiveFloorVents.Count; i++)
            {
                Point tile = ActiveFloorVents[i];
                Vector2 worldPos = new Vector2(tile.X * 16f + 8f, tile.Y * 16f);

                if (Vector2.DistanceSquared(local.Center, worldPos) > 950f * 950f)
                    continue;

                int phase = (int)((Main.GameUpdateCount + i * 47) % cycle);

                // 50-tick telegraph: hissing orange embers & smoke rising from the floor grate
                if (phase >= cycle - 50 && phase < cycle - 1)
                {
                    if (!Main.dedServ && Main.rand.NextBool(2))
                    {
                        Dust d = Dust.NewDustPerfect(worldPos + new Vector2(Main.rand.NextFloat(-12f, 12f), -4f), DustID.Lava, new Vector2(0f, Main.rand.NextFloat(-4f, -1.5f)), 80, default, 1.4f);
                        d.noGravity = true;
                    }
                }
                else if (phase == cycle - 1 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SoundEngine.PlaySound(SoundID.Item20 with { Volume = 0.7f }, worldPos);
                    int p = Projectile.NewProjectile(new EntitySource_Misc("WarpedAtlasVolcanicVent"), worldPos + new Vector2(0f, -8f), new Vector2(0f, -8.5f), ProjectileID.GeyserTrap, trapDmg / 2, 3f, Main.myPlayer);
                    if (p >= 0 && p < Main.maxProjectiles)
                    {
                        Main.projectile[p].hostile = true;
                        Main.projectile[p].friendly = false;
                        Main.projectile[p].netUpdate = true;
                    }
                }
            }
        }
    }
}
