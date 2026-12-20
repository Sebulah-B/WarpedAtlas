using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Content.Subworlds;
using WarpedAtlas.Common.Loot;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.UI.Actors;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.Commands
{
    public class CompanionCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "companion";
        public override string Usage => "/companion <warrior|ranger|sorcerer|summoner|off>";
        public override string Description => "Summons or dismisses a preset WarpedAtlas companion.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0)
            {
                caller.Reply(Usage);
                return;
            }

            var compPlayer = caller.Player.GetModPlayer<AtlasCompanionPlayer>();
            string arg = args[0].ToLowerInvariant();

            switch (arg)
            {
                case "warrior":
                    compPlayer.SummonCompanion("Companion_Itzcoatl");
                    caller.Reply("Summoned Itzcoatl (Warrior).");
                    break;
                case "ranger":
                    compPlayer.SummonCompanion("Companion_Citlali");
                    caller.Reply("Summoned Citlali (Ranger).");
                    break;
                case "sorcerer":
                    compPlayer.SummonCompanion("Companion_Tezcacoatl");
                    caller.Reply("Summoned Tezcacoatl (Sorcerer).");
                    break;
                case "summoner":
                    compPlayer.SummonCompanion("Companion_Xochipilli");
                    caller.Reply("Summoned Xochipilli (Summoner).");
                    break;
                case "off":
                case "dismiss":
                    compPlayer.DismissCompanion();
                    caller.Reply("Companion dismissed.");
                    break;
                default:
                    caller.Reply(Usage);
                    break;
            }
        }
    }

    public class SpawnStoryActorCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "spawnstory";
        public override string Usage => "/spawnstory";
        public override string Description => "Spawns Tlacaelel wearing Golden Knight armor and tests the cutscene queue.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var prefab = PrefabRegistry.Get("Story_SovereignHerald");
            if (prefab == null)
                return;

            Vector2 spawnPos = Collision.SolidCollision(Main.MouseWorld - new Vector2(10, 42), 20, 42)
                ? caller.Player.Center
                : Main.MouseWorld;

            int idx = NPC.NewNPC(
                new EntitySource_Misc("WarpedAtlasStoryTest"),
                (int)spawnPos.X,
                (int)spawnPos.Y,
                ModContent.NPCType<AtlasActorNPC>()
            );

            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].ModNPC is AtlasActorNPC actor)
            {
                actor.ApplyPrefab(prefab);
                actor.CommandQueue.Enqueue(ActorCommand.Say("The Fifth Sun weakens, Champion.", 120));
                actor.CommandQueue.Enqueue(ActorCommand.UseWeapon(30));
            }
        }
    }

    public class CompanionGearCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "gear";
        public override string Usage => "/gear";
        public override string Description => "Opens the Companion Roster & Gear UI.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            string activeId = caller.Player.GetModPlayer<AtlasCompanionPlayer>().ActiveCompanionId;
            ModContent.GetInstance<global::WarpedAtlas.Common.UI.Actors.CompanionGearUISystem>().OpenUI(activeId);
        }
    }

    public class SpawnExileCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "spawnexile";
        public override string Usage => "/spawnexile [tier 1-8] [warrior|ranger|sorcerer|summoner]";
        public override string Description => "Spawns a procedural Yaototocac (Rogue Exile) at the cursor.";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            int tier = BaseDungeonSubworld.ActiveProfile != null
                ? PrefabRegistry.GetTierForProfile(BaseDungeonSubworld.ActiveProfile)
                : 3;
            ClassArchetype? forcedClass = null;

            foreach (string rawArg in args)
            {
                if (int.TryParse(rawArg, out int parsedTier))
                {
                    tier = parsedTier;
                    continue;
                }

                forcedClass = rawArg.ToLowerInvariant() switch
                {
                    "warrior" => ClassArchetype.Warrior,
                    "ranger" => ClassArchetype.Ranger,
                    "sorcerer" => ClassArchetype.Sorcerer,
                    "summoner" => ClassArchetype.Summoner,
                    _ => forcedClass
                };
            }

            var exilePrefab = PrefabRegistry.GenerateExile(tier, BaseDungeonSubworld.ActiveProfile, forcedClass);
            Vector2 spawnPos = Collision.SolidCollision(Main.MouseWorld - new Vector2(10, 42), 20, 42)
                ? caller.Player.Center + new Vector2(caller.Player.direction * 96f, 0f)
                : Main.MouseWorld;

            int idx = NPC.NewNPC(
                new EntitySource_Misc("WarpedAtlasExileTest"),
                (int)spawnPos.X,
                (int)spawnPos.Y,
                ModContent.NPCType<AtlasActorNPC>()
            );

            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].ModNPC is AtlasActorNPC actor)
            {
                actor.ApplyPrefab(exilePrefab);
                caller.Reply($"Spawned Tier {exilePrefab.Tier} {exilePrefab.Archetype}: {exilePrefab.DisplayName}");
            }
        }
    }
}
