using Terraria;
using Terraria.ModLoader;
using SubworldLibrary;
using WarpedAtlas.Content.Subworlds;
using Microsoft.Xna.Framework;

namespace WarpedAtlas.Content.Subworlds
{
	public class DungeonAggroControl : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		private static Vector2 spawnPosition = Vector2.Zero;
		private static bool hasMovedOrAttacked = false;

		public static void ResetGraceState() {
			spawnPosition = Vector2.Zero;
			hasMovedOrAttacked = false;
		}

		public override bool PreAI(NPC npc) {
			// Only apply this logic while inside our custom dungeon run instances
			if (!SubworldSystem.IsActive<BaseDungeonSubworld>()) {
				return true;
			}

			Player player = Main.LocalPlayer;

			// Monitor player actions if loading shroud window is processing
			if (BaseDungeonSubworld.GracePeriodTimer > 0 && !hasMovedOrAttacked) {
				if (spawnPosition == Vector2.Zero) {
					spawnPosition = player.position;
				}

				// Break shroud cover if player runs away, swings a weapon, or uses an item
				if (Vector2.Distance(player.position, spawnPosition) > 16f || 
					player.itemAnimation > 0 || player.controlUseItem || player.controlUseTile) {
					hasMovedOrAttacked = true;
					BaseDungeonSubworld.GracePeriodTimer = 0;
					Main.NewText("⚔️ Spatial Shroud broken! Combat engaged.", 255, 100, 100);
				}
			}

			// Active Shroud Lock: Freeze everything while timer counts down
			if (BaseDungeonSubworld.GracePeriodTimer > 0 && !hasMovedOrAttacked) {
				FreezeNPC(npc);
				return false;
			}

			if (BaseDungeonSubworld.GracePeriodTimer <= 0 && !hasMovedOrAttacked) {
				hasMovedOrAttacked = true; 
			}

			// 2D Room Proximity Activation (supports vertical descents, Grand Courtyards, and Cenotes)
			float blockDistance = Vector2.Distance(npc.Center, player.Center) / 16f;

			if (blockDistance > 68f) {
				FreezeNPC(npc);
				return false;
			}

			// Player is inside their room trigger threshold! Wake up and attack!
			if (npc.target == -1 || Main.player[npc.target].dead) {
				npc.TargetClosest(true);
			}
			return true;
		}

		private void FreezeNPC(NPC npc) {
			npc.target = -1; // Clear aggro target completely
			npc.velocity = Vector2.Zero; // Freeze all movement vectors completely
		}
	}
}