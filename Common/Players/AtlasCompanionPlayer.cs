using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using WarpedAtlas.Content.Actors.Data;
using WarpedAtlas.Content.Actors.NPCs;
using WarpedAtlas.Common.Loot;
using WarpedAtlas.Core;

namespace WarpedAtlas.Common.Players
{
    public class AtlasCompanionPlayer : ModPlayer
    {
        public const int RecoveryDurationTicks = 900; // 15 seconds

        public string ActiveCompanionId { get; private set; } = "";
        public int ActiveCompanionNpcIndex { get; private set; } = -1;
        public int RecoveryTicksRemaining { get; private set; } = 0;

        public readonly Dictionary<string, Item[]> CompanionGear = new();

        public ClassArchetype? ActiveClass
        {
            get
            {
                if (string.IsNullOrEmpty(ActiveCompanionId))
                    return null;

                var prefab = PrefabRegistry.Get(ActiveCompanionId);
                return prefab?.Archetype;
            }
        }

        public override void Initialize()
        {
            ActiveCompanionId = "";
            ActiveCompanionNpcIndex = -1;
            RecoveryTicksRemaining = 0;
            CompanionGear.Clear();

            foreach (string id in PrefabRegistry.PresetCompanionIds)
            {
                var prefab = PrefabRegistry.Get(id);
                if (prefab != null)
                {
                    CompanionGear[id] = prefab.GearSlots;
                }
            }
        }

        public Item[] GetGearForCompanion(string prefabId)
        {
            if (!CompanionGear.TryGetValue(prefabId, out Item[] slots))
            {
                var prefab = PrefabRegistry.Get(prefabId);
                slots = prefab != null ? prefab.GearSlots : AtlasActorPrefab.CreateEmptyGearArray();
                CompanionGear[prefabId] = slots;
            }
            return slots;
        }

        public void NotifyCompanionGearChanged(string prefabId)
        {
            if (ActiveCompanionId != prefabId)
                return;

            if (ActiveCompanionNpcIndex >= 0 && ActiveCompanionNpcIndex < Main.maxNPCs)
            {
                NPC npc = Main.npc[ActiveCompanionNpcIndex];
                if (npc.active && npc.ModNPC is AtlasActorNPC actor)
                {
                    actor.RecalculateStatsFromGear();
                }
            }
        }

        public void SummonCompanion(string prefabId)
        {
            if (!PrefabRegistry.Prefabs.ContainsKey(prefabId))
                return;

            DismissCompanion();
            ActiveCompanionId = prefabId;
            RecoveryTicksRemaining = 0;
            SpawnActiveCompanionEntity();
        }

        public void DismissCompanion()
        {
            if (ActiveCompanionNpcIndex >= 0 && ActiveCompanionNpcIndex < Main.maxNPCs)
            {
                NPC existing = Main.npc[ActiveCompanionNpcIndex];
                if (existing.active && existing.ModNPC is AtlasActorNPC)
                {
                    existing.active = false;
                }
            }

            ActiveCompanionNpcIndex = -1;
            ActiveCompanionId = "";
            RecoveryTicksRemaining = 0;
        }

        public void OnCompanionDowned()
        {
            ActiveCompanionNpcIndex = -1;
            RecoveryTicksRemaining = RecoveryDurationTicks;
        }

        public override void PostUpdate()
        {
            if (Player.whoAmI != Main.myPlayer || string.IsNullOrEmpty(ActiveCompanionId))
                return;

            if (RecoveryTicksRemaining > 0)
            {
                RecoveryTicksRemaining--;
                if (RecoveryTicksRemaining == 0)
                {
                    SpawnActiveCompanionEntity();
                    var prefab = PrefabRegistry.Get(ActiveCompanionId);
                    if (prefab != null)
                    {
                        CombatText.NewText(Player.Hitbox, new Color(120, 235, 140), $"{prefab.DisplayName} rejoined!");
                    }
                }
                return;
            }

            bool needsRespawn = ActiveCompanionNpcIndex < 0
                || ActiveCompanionNpcIndex >= Main.maxNPCs
                || !Main.npc[ActiveCompanionNpcIndex].active
                || Main.npc[ActiveCompanionNpcIndex].ModNPC is not AtlasActorNPC;

            if (needsRespawn)
            {
                SpawnActiveCompanionEntity();
            }
        }

        private void SpawnActiveCompanionEntity()
        {
            AtlasActorPrefab prefab = PrefabRegistry.Get(ActiveCompanionId);
            if (prefab == null)
                return;

            prefab.GearSlots = GetGearForCompanion(ActiveCompanionId);

            int npcType = ModContent.NPCType<AtlasActorNPC>();
            int idx = NPC.NewNPC(
                new EntitySource_Misc("WarpedAtlasCompanion"),
                (int)Player.Center.X,
                (int)Player.Bottom.Y,
                npcType
            );

            if (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].ModNPC is AtlasActorNPC actor)
            {
                actor.ApplyPrefab(prefab, Player.whoAmI);
                ActiveCompanionNpcIndex = idx;
            }
        }

        public override void SaveData(TagCompound tag)
        {
            tag["ActiveCompanionId"] = ActiveCompanionId;

            var list = new List<TagCompound>();
            foreach (var kvp in CompanionGear)
            {
                var itemTags = new List<TagCompound>();
                for (int i = 0; i < AtlasActorPrefab.TotalGearSlots; i++)
                {
                    Item item = kvp.Value[i] ?? new Item();
                    itemTags.Add(ItemIO.Save(item));
                }

                list.Add(new TagCompound
                {
                    ["Id"] = kvp.Key,
                    ["Slots"] = itemTags
                });
            }

            tag["CompanionGear"] = list;
        }

        public override void LoadData(TagCompound tag)
        {
            ActiveCompanionId = tag.GetString("ActiveCompanionId");

            if (tag.ContainsKey("CompanionGear"))
            {
                var list = tag.GetList<TagCompound>("CompanionGear");
                foreach (var entry in list)
                {
                    string id = entry.GetString("Id");
                    var itemTags = entry.GetList<TagCompound>("Slots");
                    Item[] slots = AtlasActorPrefab.CreateEmptyGearArray();

                    for (int i = 0; i < itemTags.Count && i < AtlasActorPrefab.TotalGearSlots; i++)
                    {
                        slots[i] = ItemIO.Load(itemTags[i]);
                    }

                    CompanionGear[id] = slots;
                }
            }
        }
    }
}