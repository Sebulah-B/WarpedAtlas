# Warped Atlas — 03: Systems, Blood-Forge & Ascendancy Blueprint

**Lane:** Blood-Forge, Orb Economy, Itemized Ascendancies, Passive/Weapon Trees & Endgame Pillars  
**Status Baseline:** Grounded against latest code-dump architecture (post-Mighty Weapons & Dual Wielding)  
**Cross-References:**
- Narrative & boss context for Blood-Forge & Endgame: `01_Narrative_and_Thematic_Guide.md`
- Archetype scaling & Balance Lab validation: `02_Class_Balance_and_Progression_Compendium.md`
- Blood-Forge, Sacred Vault & Tree UI overhaul: `04_UI_Overhaul_and_Sprite_Production_Bible.md`
- 2.0 implementation sequencing: `05_2_0_Master_Roadmap_and_Implementation_Playbook.md`
- Subworld, tile, and persistence architecture: `06_Architecture_and_Subworld_Engineering_Spec.md`

---

## 1. The Blood-Forge / Tonalli Forge System

The **Blood-Forge** (`BloodBrazierTile.cs`, `TonalliForgeSystem.cs`) replaces earlier experimental crafting systems as the centerpiece weapon-progression mechanic `[Implemented Core / In Progress Endgame Depth]`.

### Core Gameplay Loop
1. **Triggering Purges:** Players interact with **Blood-Braziers** / sacrificial arenas in maps to trigger wave-based combat purges or empower nearby enemy packs.
2. **Harvesting Tonalli / Blood XP:** Clearing purges yields **Tonalli Energy** and feeds **Blood XP** directly into equipped weapons (especially `AtlasMightyWeapon` items).
3. **Weapon Micro-Trees:** Each eligible weapon carries an embedded passive micro-tree whose nodes unlock via equipped XP or Tonalli spending. Supported node categories include:
   - Base damage scaling and area-of-effect (AoE) expansion
   - Attack speed multipliers
   - On-hit Tonalli generation
   - Affix slot tempering and locking
4. **Tempering & Lock-In:** Once a weapon reaches its progression threshold, players execute a **Tempering** step at the Blood-Forge to lock in passive bonuses, affixes, or elemental transformations.
5. **Underworld Smithy & The Obsidian Smith `[In Progress / 2.0]`:** Accumulated Tonalli Energy launches the **Underworld Smithy** subworld, culminating in a multi-stage boss encounter against **The Obsidian Smith** that guards the highest tempering tiers.

---

## 2. Orb Crafting Economy & Loot Filter

`AtlasLootFilter` vaporizes standard vanilla drops (retaining only health, mana, coins, and potions) to enforce a strict Path of Exile-inspired crafting economy `[Implemented]`:

| Currency / Item | Function | Primary Progression Role |
| :--- | :--- | :--- |
| **Orb of Alteration** | Rerolls prefix/suffix modifiers on Magic items | Early/mid-campaign base tuning |
| **Orb of Alchemy** | Upgrades a Normal base item into a Rare with randomized affixes | Act-by-Act base upgrades |
| **Regal Orb** | Upgrades a Magic item to Rare while preserving existing affixes | Targeted mid-game crafting |
| **Chaos Orb** | Completely reforges all modifiers on a Rare item | Mid/late-game rare rolling |
| **Exalted Orb** | Adds a new affix to an existing Rare item | High-end endgame finishing |
| **Divine Orb** | Rerolls numerical modifier values within tier ranges | Min-maxing endgame gear & Uniques |
| **Targeted Essences** | Boss/Act-specific currency guaranteeing specific class or elemental affixes (e.g., Druid minion speed, Amazon projectile velocity) | Deterministic build crafting |

---

## 3. Itemized Ascendancy System

Rather than locking players into a rigid character-creation wheel, Warped Atlas uses **Itemized Ascendancies** `[2.0 Suggestion — Core 2.0 Pillar]`:

- **How They Drop / Unlock:** Ascendancy Jewels are physical items earned through endgame milestones, subworld trials, or Apex Boss clears.
- **Passive Tree Socketing:** Players socket an Ascendancy Jewel into dedicated jewel sockets on the ~800-node `PassiveTreeRegistry` grid.
- **Mechanical Impact:** Socketing dynamically reveals or activates a specialized sub-class cluster and keystone suite (e.g., Dual-Wield Fury Barbarian, Impale Mastery Amazon, Nahual Spirit-Shift Druid) without rewriting character save classes.
- **Respec Flexibility:** Swapping Ascendancy Jewels lets players pivot endgame builds cleanly while keeping trials meaningful.

**2.0 Design Suggestions `[2.0 Suggestion]`:**
- Tie the first Ascendancy Jewel unlock to clearing **Act 4 (Quetzal's High Priest)** or a dedicated mid-campaign trial, and unlock a second Ascendancy tier/upgrade after **Act 8 (Twin Lords of Xibalba)** to create two memorable power spikes.
- Add visual jewel-socket glows and thematic frames on the Passive Tree UI when an Ascendancy Jewel is slotted (see `04_UI_Overhaul_and_Sprite_Production_Bible.md`).

---

## 4. Passive Tree & Weapon Micro-Tree Integration

- **Main Passive Tree (`PassiveTreeRegistry`):** ~800 nodes arranged on a Cartesian grid using Cardinal and Diagonal templates (strictly avoiding trigonometric line intersections). Contains minor stat nodes, Notables, build-defining Keystones (*King of the Hill*), weapon clusters, defensive clusters, and Jewel/Ascendancy sockets.
- **Weapon Micro-Trees:** Nested per-item trees currently pioneered on Mighty Weapons; in 2.0, extend this pattern to **Amazon Spears/Javelins** and **Druid Shapeshifting Relics** so every flagship archetype benefits from the Blood-Forge loop `[2.0 Suggestion]`.

---

## 5. Post-Act 8 Endgame Pillars (Page 9)

Defeating the Twin Lords of Xibalba unlocks `AtlasMapUI` Page 9, branching into four interconnected endgame activities backed by `EndgameLootCatalogue.cs` (`iLvl` scaling, Activity Sets, Tradeoff Uniques):

| Endgame Pillar | Code Engine | Core Loop & Modifiers | Exclusive Rewards & Hooks |
| :--- | :--- | :--- | :--- |
| **Infinite Atlas / Tonalpohualli Maps** | `AtlasMappingEngine.cs`, `AtlasMapUI.cs` | Aztec calendar-inspired map progression with **Tonalpohualli lever toggles** adjusting difficulty, modifier density, and rewards | Escalating `iLvl` bases, Targeted Essences, Apex Boss map keys |
| **Blood & Glory Colosseum** | `ColosseumCareerEngine.cs`, `ColosseumEncounters.cs` | 25-rank career ladder with wave encounters and dynamic arena hazards (retracting floor tiles, spike traps, flooded shark pits) | Colosseum Activity Sets, gladiator Uniques, rank milestones |
| **Infinite Lihzahrd Temple** | `LizhardTempleEngine.cs`, `LihzahrdTempleUI.cs` | Infinitely scaling pyramid climb powered by socketable **Temple Tokens** that customize dungeon layout, difficulty, and rewards | Temple Activity Sets, high-tier orbs, Delve/Sanctum-inspired risk/reward loop |
| **War Golem's Boss Rush (The Crucible)** | `BossRushEngine.cs`, `RevampedApexBosses.cs` | Back-to-back gauntlet of revamped Apex Bosses in enhanced arenas | Pinnacle Tradeoff Uniques, Ascendancy/Forge pinnacle drops |

**2.0 Roguelike Side-Content Idea `[2.0 Suggestion]`:**
- Deepen the Infinite Lihzahrd Temple (or add a dedicated Blood-Forge Sanctum mode) with run-based persistence, escalating floor curses/boons, and choice-driven room nodes inspired by *Delve* and *Sanctum*.
