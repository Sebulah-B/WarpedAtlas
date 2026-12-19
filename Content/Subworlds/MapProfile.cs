using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria.ID;

namespace WarpedAtlas.Content.Subworlds
{
    public enum GenerationAxis { Free, Vertical, Horizontal }
    public enum CorridorStyle { Solid, FloatingBridge, Chokepoint }

    public enum ActLayoutStyle
    {
        MesoamericanCrypt,         // Act 1: Stepped crypt descent + Zone 3 Corruption emergence
        JungleTemple,              // Act 2: Monumental Lihzahrd Temple + Grand Escalation Courtyards
        FloodedCenote,             // Act 3: Deep flooded subterranean Cenote basins + dry colonnade bridges
        CelestialArchipelago,      // Act 4: Open-sky Hanging Star-Observatory islands & sky bridges
        AlpinePeakAscent,          // Act 5 (Batch 2): Open mountainside ascent -> peak crater
        VolcanicFoundry,           // Act 6 (Batch 2): Low claustrophobic forge corridors + active hazards
        GraniteCavernAntechambers, // Act 7 (Batch 2): Giant organic Granite Caverns + carved Antechambers
        AbyssColonyDescent         // Act 8 (Batch 2): Dark ant-colony tunnel descent -> Abyss Precipice
    }

    public abstract class MapProfile
    {
        public abstract string DisplayName { get; }
        public abstract ushort TileId { get; }
        public abstract ushort WallId { get; }
        public abstract List<int> EnemyPool { get; }

        // --- ACT LEVEL DESIGN & ATMOSPHERE CONFIGURATION ---
        public virtual ActLayoutStyle LayoutStyle => ActLayoutStyle.MesoamericanCrypt;
        public virtual Point RoomSizeMinMax => new Point(32, 46);
        public virtual GenerationAxis Axis => GenerationAxis.Free;
        public virtual CorridorStyle Style => CorridorStyle.Solid;
        public virtual bool Submerged => false;
        public virtual bool SolidExteriorFill => false;
        public virtual bool OpenSky => false;

        /// <summary>
        /// Ambient viewport lighting color (RGB). Lower values create darker, moodier acts.
        /// </summary>
        public virtual Vector3 AmbientLight => new Vector3(0.42f, 0.42f, 0.44f);

        /// <summary>
        /// Localized lantern halo around the player so darker acts remain readable in close combat.
        /// </summary>
        public virtual Vector3 PlayerLanternLight => new Vector3(0.45f, 0.45f, 0.45f);

        /// <summary>
        /// Optional aquatic enemies spawned inside deep water basins (e.g., Act 3 Flooded Cenotes).
        /// </summary>
        public virtual List<int> AquaticEnemyPool => null;

        public virtual int TorchStyle => 0;

        public virtual Vector3 GetZoneAmbientLight(int zoneIndex) => AmbientLight;

        public virtual int PlatformStyle => TileId switch
        {
            TileID.BlueDungeonBrick => 2,
            TileID.LihzahrdBrick => 12,
            TileID.SandstoneBrick => 11,
            TileID.PearlstoneBrick => 33,
            TileID.IceBrick => 19,
            TileID.ObsidianBrick => 13,
            TileID.Granite => 28,
            TileID.MushroomBlock => 18,
            _ => 0
        };
    }

    // Act I: Mictlan Crypts (Mesoamerican Tomb Descent -> Zone 3 First Signs of Corruption)
    public class DungeonProfile : MapProfile
    {
        public override string DisplayName => "Mictlan Crypts";
        public override ushort TileId => TileID.BlueDungeonBrick;
        public override ushort WallId => WallID.BlueDungeonUnsafe;
        public override List<int> EnemyPool => new List<int> { 21, 32, 2 };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.MesoamericanCrypt;
        public override Vector3 AmbientLight => new Vector3(0.36f, 0.39f, 0.46f);
        public override Vector3 PlayerLanternLight => new Vector3(0.55f, 0.50f, 0.45f);
        public override int TorchStyle => 1; // Blue crypt flame

        public override Vector3 GetZoneAmbientLight(int zoneIndex) => zoneIndex switch
        {
            2 => new Vector3(0.30f, 0.33f, 0.42f),
            3 => new Vector3(0.27f, 0.22f, 0.38f), // Subtle violet corruption undertone in the oldest crypts
            _ => AmbientLight
        };
    }

    // Act II: Tepeyollotl's Heart (Monumental Jungle Temple + Grand Courtyards)
    public class LihzahrdProfile : MapProfile
    {
        public override string DisplayName => "Tepeyollotl's Heart";
        public override ushort TileId => TileID.LihzahrdBrick;
        public override ushort WallId => WallID.LihzahrdBrickUnsafe;
        public override List<int> EnemyPool => new List<int>
        {
            NPCID.Lihzahrd,
            NPCID.LihzahrdCrawler,
            NPCID.FlyingSnake
        };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.JungleTemple;
        public override bool SolidExteriorFill => true;
        public override Vector3 AmbientLight => new Vector3(0.44f, 0.38f, 0.30f);
        public override Vector3 PlayerLanternLight => new Vector3(0.58f, 0.48f, 0.32f);
        public override int TorchStyle => 0;
    }

    // Act III: Toltec Ruins (Deep Flooded Subterranean Cenotes)
    public class SandstoneProfile : MapProfile
    {
        public override string DisplayName => "Toltec Ruins";
        public override ushort TileId => TileID.SandstoneBrick;
        public override ushort WallId => WallID.SandstoneBrick;
        public override List<int> EnemyPool => new List<int> { 78, 533, 541 };
        public override List<int> AquaticEnemyPool => new List<int>
        {
            NPCID.Shark,
            NPCID.Piranha,
            NPCID.Arapaima
        };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.FloodedCenote;
        public override GenerationAxis Axis => GenerationAxis.Horizontal;
        public override Point RoomSizeMinMax => new Point(56, 72);
        public override Vector3 AmbientLight => new Vector3(0.46f, 0.44f, 0.38f);
        public override Vector3 PlayerLanternLight => new Vector3(0.52f, 0.56f, 0.52f);
        public override int TorchStyle => 19; // Desert torch
    }

    // Act IV: Quetzal's Domain (Open-Sky Hanging Star-Observatories)
    public class HallowedProfile : MapProfile
    {
        public override string DisplayName => "Quetzal's Domain";
        public override ushort TileId => TileID.PearlstoneBrick;
        public override ushort WallId => WallID.HallowUnsafe1;
        public override List<int> EnemyPool => new List<int> { 75, 79, 84 };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.CelestialArchipelago;
        public override GenerationAxis Axis => GenerationAxis.Horizontal;
        public override CorridorStyle Style => CorridorStyle.FloatingBridge;
        public override bool OpenSky => true;
        public override Vector3 AmbientLight => new Vector3(0.58f, 0.56f, 0.62f);
        public override Vector3 PlayerLanternLight => new Vector3(0.50f, 0.48f, 0.55f);
        public override int TorchStyle => 8; // Radiant white/diamond flame
    }

    // Act V: Itztli Frost Peaks (Open-Sky Alpine Mountain Ascent -> Summit Crater)
    public class CryoFrostProfile : MapProfile
    {
        public override string DisplayName => "Itztli Frost Peaks";
        public override ushort TileId => TileID.IceBrick;
        public override ushort WallId => WallID.IceUnsafe;
        public override List<int> EnemyPool => new List<int>
        {
            NPCID.IceGolem,
            NPCID.IceTortoise,
            NPCID.ArmoredViking,
            NPCID.IceSlime
        };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.AlpinePeakAscent;
        public override bool OpenSky => true;
        public override Vector3 AmbientLight => new Vector3(0.48f, 0.54f, 0.62f);
        public override Vector3 PlayerLanternLight => new Vector3(0.45f, 0.55f, 0.65f);
        public override int TorchStyle => 8;
    }

    // Act VI: Xiuhtecuhtli's Core (Hot, Sweaty, Claustrophobic Volcanic Foundry + Active Hazards)
    public class HellforgeProfile : MapProfile
    {
        public override string DisplayName => "Xiuhtecuhtli's Core";
        public override ushort TileId => TileID.ObsidianBrick;
        public override ushort WallId => WallID.HellstoneBrickUnsafe;
        public override List<int> EnemyPool => new List<int> { 59, 62, 273 };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.VolcanicFoundry;
        public override GenerationAxis Axis => GenerationAxis.Horizontal;
        public override Vector3 AmbientLight => new Vector3(0.38f, 0.20f, 0.14f);
        public override Vector3 PlayerLanternLight => new Vector3(0.65f, 0.38f, 0.20f);
        public override int TorchStyle => 0;
    }

    // Act VII: Ollin Tectonic Fault (Giant Organic Granite Caverns + Small Carved Antechambers)
    public class GraniteProfile : MapProfile
    {
        public override string DisplayName => "Ollin Tectonic Fault";
        public override ushort TileId => TileID.Granite;
        public override ushort WallId => WallID.GraniteUnsafe;
        public override List<int> EnemyPool => new List<int> { 410, 430, 164 };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.GraniteCavernAntechambers;
        public override Vector3 AmbientLight => new Vector3(0.18f, 0.22f, 0.34f);
        public override Vector3 PlayerLanternLight => new Vector3(0.48f, 0.64f, 0.90f);
        public override int TorchStyle => 1;
    }

    // Act VIII: Tzitzimitl Abyss (Darkest Ant-Colony Tunnel Descent -> Abyss Precipice)
    public class FungalProfile : MapProfile
    {
        public override string DisplayName => "Tzitzimitl Abyss";
        public override ushort TileId => TileID.MushroomBlock;
        public override ushort WallId => WallID.MushroomUnsafe;
        public override List<int> EnemyPool => new List<int> { 258, 260, 259 };
        public override ActLayoutStyle LayoutStyle => ActLayoutStyle.AbyssColonyDescent;
        public override Vector3 AmbientLight => new Vector3(0.04f, 0.05f, 0.10f);
        public override Vector3 PlayerLanternLight => new Vector3(0.38f, 0.50f, 0.80f);
        public override int TorchStyle => 1;

        public override Vector3 GetZoneAmbientLight(int zoneIndex) => zoneIndex switch
        {
            1 => new Vector3(0.06f, 0.08f, 0.14f),
            2 => new Vector3(0.04f, 0.05f, 0.10f),
            _ => new Vector3(0.025f, 0.03f, 0.07f) // Deepest darkness in Zone 3 & Abyss Precipice
        };
    }
}
