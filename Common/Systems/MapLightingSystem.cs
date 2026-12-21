using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using SubworldLibrary;
using WarpedAtlas.Content.Subworlds;

namespace WarpedAtlas.Common.Systems
{
    public class MapLightingSystem : ModSystem
    {
        public override void PostUpdateEverything()
        {
            bool inDungeon = SubworldSystem.IsActive<BaseDungeonSubworld>();
            bool inBossDomain = SubworldSystem.IsActive<BossDomainSubworld>();
            bool inHub = SubworldSystem.Current == null;
            bool inSmithy = SubworldSystem.IsActive<UnderworldSmithySubworld>();

            if (!inDungeon && !inBossDomain && !inHub && !inSmithy)
                return;

            Player player = Main.LocalPlayer;
            if (player == null || !player.active)
                return;

            Vector3 ambient = new Vector3(0.45f, 0.45f, 0.45f);
            Vector3 lantern = new Vector3(0.40f, 0.40f, 0.40f);
            ActLayoutStyle? activeStyle = null;
            int zone = 1;

            if ((inDungeon || inBossDomain) && BaseDungeonSubworld.ActiveProfile != null)
            {
                MapProfile profile = BaseDungeonSubworld.ActiveProfile;
                activeStyle = profile.LayoutStyle;
                zone = inBossDomain ? 4 : Math.Clamp(BaseDungeonSubworld.CurrentZoneIndex, 1, 4);
                ambient = profile.GetZoneAmbientLight(zone);
                lantern = profile.PlayerLanternLight;
            }
            else if (inSmithy)
            {
                ambient = new Vector3(0.76f, 0.42f, 0.38f);
                lantern = new Vector3(0.85f, 0.55f, 0.45f);
            }

            // Localized personal lantern glow around the player
            Lighting.AddLight(player.Center, lantern.X, lantern.Y, lantern.Z);

            // Viewport ambient pass
            if (ambient.X > 0.015f || ambient.Y > 0.015f || ambient.Z > 0.015f)
            {
                int startX = Math.Max(0, (int)(player.position.X / 16f) - 60);
                int endX = Math.Min(Main.maxTilesX, (int)(player.position.X / 16f) + 60);
                int startY = Math.Max(0, (int)(player.position.Y / 16f) - 45);
                int endY = Math.Min(Main.maxTilesY, (int)(player.position.Y / 16f) + 45);

                for (int x = startX; x < endX; x++)
                {
                    for (int y = startY; y < endY; y++)
                    {
                        Lighting.AddLight(x, y, ambient.X, ambient.Y, ambient.Z);
                    }
                }
            }

            if (Main.dedServ)
                return;

            if (inSmithy)
            {
                if (Main.rand.NextBool(2))
                {
                    Vector2 pos = player.Center + new Vector2(Main.rand.NextFloat(-480f, 480f), Main.rand.NextFloat(-120f, 260f));
                    Dust d = Dust.NewDustPerfect(pos, DustID.CrimsonTorch, new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), Main.rand.NextFloat(-2.2f, -0.8f)), 90, default, 1.35f);
                    d.noGravity = true;
                }
                return;
            }

            if (!activeStyle.HasValue)
                return;

            // Biome atmospheric particles
            if (activeStyle == ActLayoutStyle.MesoamericanCrypt && zone >= 3 && Main.rand.NextBool(4))
            {
                Vector2 pos = player.Center + new Vector2(Main.rand.NextFloat(-520f, 520f), Main.rand.NextFloat(-260f, 260f));
                Dust d = Dust.NewDustPerfect(pos, DustID.Shadowflame, new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -1.1f), 140, default, 1.15f);
                d.noGravity = true;
            }
            else if (activeStyle == ActLayoutStyle.AlpinePeakAscent && Main.rand.NextBool(2))
            {
                // Wind-swept alpine snow flurries
                Vector2 pos = player.Center + new Vector2(Main.rand.NextFloat(-560f, 560f), Main.rand.NextFloat(-340f, 180f));
                Dust d = Dust.NewDustPerfect(pos, DustID.Snow, new Vector2(-3.2f, 1.4f), 80, Color.White, 1.15f);
                d.noGravity = true;
            }
            else if (activeStyle == ActLayoutStyle.VolcanicFoundry && Main.rand.NextBool(2))
            {
                // Sweltering rising forge embers & ash
                Vector2 pos = player.Center + new Vector2(Main.rand.NextFloat(-480f, 480f), Main.rand.NextFloat(-120f, 260f));
                Dust d = Dust.NewDustPerfect(pos, DustID.Torch, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(-2.4f, -0.9f)), 90, default, 1.25f);
                d.noGravity = true;
            }
            else if (activeStyle == ActLayoutStyle.AbyssColonyDescent && Main.rand.NextBool(3))
            {
                // Faint bioluminescent abyssal spores drifting in the dark
                Vector2 pos = player.Center + new Vector2(Main.rand.NextFloat(-420f, 420f), Main.rand.NextFloat(-260f, 260f));
                int dustId = Main.rand.NextBool() ? DustID.BlueTorch : DustID.PurpleTorch;
                Dust d = Dust.NewDustPerfect(pos, dustId, new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -0.5f), 140, default, 1.0f);
                d.noGravity = true;
            }
        }
    }
}
