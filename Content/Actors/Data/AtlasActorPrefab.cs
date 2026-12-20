using Microsoft.Xna.Framework;
using Terraria;
using WarpedAtlas.Common.Loot;
using WarpedAtlas.Core;

namespace WarpedAtlas.Content.Actors.Data
{
    public enum ActorRole
    {
        StaticStory,
        Vendor,
        Companion,
        HostileExile
    }

    public enum ActorCommandType
    {
        MoveTo,
        Face,
        UseWeapon,
        Say,
        Wait
    }

    public struct ActorCommand
    {
        public ActorCommandType Type;
        public Vector2 TargetPosition;
        public int Direction;
        public string Text;
        public int DurationTicks;

        public static ActorCommand MoveTo(Vector2 worldPos, int maxTicks = 300) => new()
        {
            Type = ActorCommandType.MoveTo,
            TargetPosition = worldPos,
            DurationTicks = maxTicks
        };

        public static ActorCommand Face(int direction) => new()
        {
            Type = ActorCommandType.Face,
            Direction = direction >= 0 ? 1 : -1,
            DurationTicks = 1
        };

        public static ActorCommand UseWeapon(int swingTicks = 24) => new()
        {
            Type = ActorCommandType.UseWeapon,
            DurationTicks = swingTicks
        };

        public static ActorCommand Say(string text, int durationTicks = 180) => new()
        {
            Type = ActorCommandType.Say,
            Text = text,
            DurationTicks = durationTicks
        };

        public static ActorCommand Wait(int ticks) => new()
        {
            Type = ActorCommandType.Wait,
            DurationTicks = ticks
        };
    }

    public class AtlasActorPrefab
    {
        public const int SlotHead = 0;
        public const int SlotBody = 1;
        public const int SlotLegs = 2;
        public const int SlotAccessory = 3;
        public const int SlotWeapon = 4;
        public const int TotalGearSlots = 5;

        public string PrefabId { get; set; }
        public string DisplayName { get; set; }
        public ActorRole Role { get; set; }
        public ClassArchetype Archetype { get; set; }
        public int Tier { get; set; } = 1;
        public string DialogueGraphId { get; set; } = "";

        public int HairStyle { get; set; } = 0;
        public Color HairColor { get; set; } = new Color(35, 28, 24);
        public Color SkinColor { get; set; } = new Color(198, 146, 110);
        public Color EyeColor { get; set; } = new Color(45, 35, 30);

        public int BaseMaxLife { get; set; } = 400;
        public int BaseDefense { get; set; } = 12;
        public int BaseDamage { get; set; } = 35;

        public Item[] GearSlots { get; set; } = CreateEmptyGearArray();

        public static Item[] CreateEmptyGearArray()
        {
            Item[] slots = new Item[TotalGearSlots];
            for (int i = 0; i < TotalGearSlots; i++)
            {
                slots[i] = new Item();
            }
            return slots;
        }

        public void SetDefaultGear(int headId, int bodyId, int legsId, int accessoryId, int weaponId)
        {
            GearSlots = CreateEmptyGearArray();
            if (headId > 0) GearSlots[SlotHead].SetDefaults(headId);
            if (bodyId > 0) GearSlots[SlotBody].SetDefaults(bodyId);
            if (legsId > 0) GearSlots[SlotLegs].SetDefaults(legsId);
            if (accessoryId > 0) GearSlots[SlotAccessory].SetDefaults(accessoryId);
            if (weaponId > 0) GearSlots[SlotWeapon].SetDefaults(weaponId);
        }

        public AtlasActorPrefab Clone()
        {
            var copy = new AtlasActorPrefab
            {
                PrefabId = PrefabId,
                DisplayName = DisplayName,
                Role = Role,
                Archetype = Archetype,
                Tier = Tier,
                DialogueGraphId = DialogueGraphId,
                HairStyle = HairStyle,
                HairColor = HairColor,
                SkinColor = SkinColor,
                EyeColor = EyeColor,
                BaseMaxLife = BaseMaxLife,
                BaseDefense = BaseDefense,
                BaseDamage = BaseDamage,
                GearSlots = CreateEmptyGearArray()
            };

            for (int i = 0; i < TotalGearSlots; i++)
            {
                if (GearSlots[i] != null && !GearSlots[i].IsAir)
                {
                    copy.GearSlots[i] = GearSlots[i].Clone();
                }
            }

            return copy;
        }
    }
}