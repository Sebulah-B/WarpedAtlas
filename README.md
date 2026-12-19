# Warped Atlas

A total-conversion Action-RPG overhaul mod for **Terraria (tModLoader 1.4.4)** inspired by *Diablo II* and *Path of Exile*, set in a Mesoamerican-inspired cosmology of the dying Fifth Sun, Mictlán, and Xibalba.

## Core Features

### 8-Act Subworld Campaign
* **Structured Dungeon Loop:** Stage from the Map Altar hub into bespoke procedural subworlds (`BaseDungeonSubworld`, `MapGridGraph`, `MapTraversability`), defeating eight custom Apex Bosses with independent AI, telegraphed mechanics, and custom HUD health bars (including Act 8's Twin-Boss climax).
* **Acts 1–8 Boss Roster:** Lord of Mictlán → Tepeyollotl → Ehecatl → Quetzal's High Priest (The Divine Triad) → Itztli → The Molten Rancor → Ollin → Twin Lords of Xibalba (Hun-Came & Vucub-Came).

### Classes, Combat & Passive Tree
* **8 Playable Archetypes:** Barbarian, Amazon, Druid, Spellblade, Sorcerer, Summoner, Warrior, and Ranger.
* **Dual Wielding & Mighty Weapons:** Unlock the off-hand Mighty slot via the *King of the Hill* keystone for alternating swing arcs (`AtlasMightyWeapon`, `MightyWeaponSwingProjectile`, `OffHandDrawLayer`).
* **~800-Node Passive Tree:** Cartesian passive grid (`PassiveTreeRegistry`) with minor nodes, Notables, build-defining Keystones, and weapon clusters.
* **Custom ARPG Defense & Offense Vectors:** Energy Shield (ES), Spirit Ward, Flat Evasion (75% cap), Endurance (DR), and Armor Penetration.

### Itemization, Blood-Forge & Crafting
* **PoE-Style Orb Economy:** Vanilla drops are filtered out (`AtlasLootFilter`) in favor of tiered bases, Smart Loot (`AtlasSmartLootService`), Activity Sets, Tradeoff Uniques, Heart Stones (`HeartStones`), and crafting orbs (Alteration, Alchemy, Regal, Chaos, Exalted, Divine, and Targeted Essences).
* **Blood-Forge / Tonalli System:** Trigger Blood-Brazier purges to harvest Tonalli Energy, level weapon micro-trees, and temper gear (`BloodBrazierTile`, `TonalliForgeSystem`).

### Post-Act 8 Endgame Pillars (Page 9)
Clearing Act 8 unlocks four interconnected endgame systems backed by `EndgameLootCatalogue`:
* **Infinite Atlas / Tonalpohualli Maps:** Calendar-based map progression with difficulty/reward lever toggles (`AtlasMappingEngine`).
* **Blood & Glory Colosseum:** 25-rank career ladder with dynamic arena hazards (`ColoseumCareerEngine`).
* **Infinite Lihzahrd Temple:** Scaling pyramid climb powered by socketable Temple Tokens (`LizhardTempleEngine`).
* **War Golem's Boss Rush & Cursed Reliquary:** Revamped Apex Boss gauntlets (`BossRushEngine`, `CursedReliquaryEngine`).

### Offline `.NET 8` Balance Lab
* Companion simulation suite (`WarpedAtlas.BalanceLab`, backed by **DuckDB**) that ingests exported telemetry to run Monte Carlo DPS/TTK simulations across passive tree and gear combinations.

---

## Project Structure

```text
WarpedAtlas/
├── Content/          # tModLoader items, NPCs, actors, classes, subworlds, UI, endgame
├── Documents/        # Canonical design & engineering Compendium (Lanes 01–09)
├── Tools/            # Companion scripts & .NET 8 Balance Lab (excluded from .tmod build)
└── ArtSource/        # 1x LibreSprite sources & sprite post-processing (excluded from build)