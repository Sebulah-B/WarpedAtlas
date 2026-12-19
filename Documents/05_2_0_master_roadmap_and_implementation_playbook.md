# Warped Atlas — 05: 2.0 Master Roadmap & Implementation Playbook

**Lane:** Phased 2.0 Sequencing, Idea Status Ledger & Milestone Checklist  
**Status Baseline:** Post-Phase 0 Baseline Sync (`main` synced, Wiki live, Dual Wielding & Mighty Weapons implemented)  
**Cross-References:**
- Narrative, Hubs & Cutscenes: `01_narrative_and_thematic_guide.md`
- Class Balance & Balance Lab: `02_class_balance_and_progression_compendium.md`
- Blood-Forge, Ascendancies & Endgame: `03_systems_forge_and_ascendancy_blueprint.md`
- UI Overhaul & Sprite Production: `04_ui_overhaul_and_sprite_production_bible.md`
- Technical Guardrails & Subworlds: `06_architecture_and_subworld_engineering_spec.md`

---

## 1. Bird's-Eye Status Ledger (Current `main` Baseline)

| Pillar / System | Current Status | Notes & Lane Reference |
| :--- | :--- | :--- |
| **8-Act Campaign & Subworld Dungeon Loop** | `[Implemented]` | `BaseDungeonSubworld`, `ActLayoutGenerators`, `MapGridGraph`, `MapTraversability`, `MapAltarTile` exit cages (`Lane 01`, `Lane 06`) |
| **Dual Wielding & Mighty Weapons** | `[Implemented]` | *King of the Hill*, `AtlasMightyWeapon`, `MightyOffhandSlot`, `MightyoffhandDrawLayer` (`Lane 02`, `Lane 06`) |
| **~800-Node Cartesian Passive Tree** | `[Implemented]` | `PassiveTreeRegistry` + 8 class tree files (`MagicPixel` + `Atan2` lines) (`Lane 02`, `Lane 03`) |
| **Orb Economy, Smart Loot & Heart Stones** | `[Implemented]` | `AtlasLootFilter`, `AtlasSmartLootService`, crafting orbs, `HeartStones` (`Lane 03`) |
| **Post-Act 8 Endgame Pillars (Page 9)** | `[Implemented Core]` | Infinite Atlas Maps, 25-Rank Colosseum (`ColoseumCareerEngine`), Infinite Lihzahrd Temple (`LizhardTempleEngine`), Boss Rush, `CursedReliquaryEngine` (`Lane 03`) |
| **Companion / Actor System** | `[Implemented Core]` | `Content/Actors/` (`AtlasActorNPC`, `ActorCombatAI`, `YaototocacSpawner`, `CompanionGearUIState`) |
| **Itemized Ascendancies (Foundation)** | `[In Progress]` | 14 Ascendancy Jewels (`Content/Items/Ascendancies/`), `AscendancyRelic`, `AtlasAscendancyUI`, `AtlasAscendancySelectUI`; needs Passive Tree socket integration & Barbarian/Amazon/Druid coverage (`Lane 03`) |
| **Amazon & Druid Class Depth** | `[In Progress]` | `AmazonSpearArsenal`, `DruidShapeshiftSystem`, `DruidPassivePlayer` in place; needs weapon micro-trees & Balance Lab parity (`Lane 02`) |
| **.NET 8 Balance Lab (DuckDB)** | `[Implemented]` | `Tools/BalanceSchemaExporter.cs` + offline Monte Carlo simulator (`Lane 02`, `Lane 06`) |
| **UI Overhaul (Mesoamerican Kit)** | `[2.0 Priority — Phase 1]` | Shared `AtlasUITheme` / `MesoPanel` / `MesoButton` / `MesoBar` retiring generic blue screens globally (`Lane 04`) |
| **Internal Naming & IP Audit** | `[2.0 Priority — Phase 1B]` | Replace 1-to-1 borrowed PoE/D2 currency, Waystone, and Unique names with original Mictlán/Xibalba naming (`Lane 01`, `Lane 04`) |
| **Blood-Forge & Weapon Micro-Trees** | `[Planned — Phase 2]` | `BloodBrazierTile`, `TonalliForgeSystem`, Underworld Smithy subworld, The Obsidian Smith, and multi-class weapon micro-trees (`Lane 03`) |
| **Codebase Consolidation (`Common/` vs. `Content/`)** | `[Planned — Phase 2]` | Separate global hooks/UI into `Common/`, dissolve `Content/Endgame/` overlap, extract shared `Core/` math for Balance Lab |
| **Cutscene Director & Additional Hub Worlds** | `[2.0 Priority — Phase 3]` | Inter-Act narrative transitions + progressive multi-Act Hub Worlds + Sacred Vault (`Lane 01`) |
| **Boss, Weapon & Armor Set Sprites** | `[2.0 Priority — Phase 4]` | Full art pass via `warped-atlas-spriter` 1x/2x & 4-step armor pipeline (`Lane 04`) |
| **2.0 Archetypes (Jaguar/Eagle Warrior, Nahual) & Roguelike Side Modes** | `[2.0 Suggestion — Phase 5]` | Post-core 2.0 expansion once existing 8 archetypes, UI, and art are locked (`Lane 02`, `Lane 03`) |

---

## 2. 2.0 Phased Implementation Sequence

Each phase maps to a GitHub Milestone and is developed on feature branches merged into `main` via Pull Request.

### Phase 0: Repo Sync & Baseline Hygiene `[Complete]`
- Synced post-Dual-Wielding codebase to `Sebulah-B/WarpedAtlas` with `Documents/` as canonical design specs and `Tools/` / `ArtSource/` excluded from `.tmod` builds.
- Resolved namespace mismatches, cleaned `Content/Assets/` runtime textures, and initialized the player-facing GitHub Wiki.
- **Carry-Over Task:** Run a `.NET 8 Balance Lab` pass on *King of the Hill* alternating swings before tuning Phase 2 weapon micro-trees.

### Phase 1: Shared UI Overhaul & Naming Audit *(Milestone #1 — Current)*
- **1A — Shared Mesoamerican UI Kit (`Content/UI/Theme/`):**
  - Build `AtlasUITheme.cs`, `MesoPanel.cs` (procedural `MagicPixel` bevels ready for a 1-file 9-slice `.png` swap later), `MesoButton.cs`, `MesoTab.cs`, and `MesoBar.cs`.
  - Skin screens in priority order: `AtlasMapUI` & `AtlasEscalationUI` → `AtlasPassiveUI` & Ascendancy UIs → `AtlasBossBar` (damage-drain trail + Act 8 Twin-Boss stacking) & `AtlasResourceOverlay` → secondary screens (`AtlasCharacterSheetUI`, `AtlasStashUI`, `AtlasIntroUI`, `LizhardTempleUI`, `CompanionGearUIState`).
- **1B — Internal Naming & IP Audit:**
  - Audit `Localization/en-US_Mods.WarpedAtlas.hjson`, `Content/Items/Currencies/`, `Content/Items/Uniques/`, and `WaystoneBase.cs` to replace direct 1-to-1 PoE/D2 names (`ChaosOrb`, `NgamahusFlame`, `OniGoroshi`, `ImmortalKingBoulderBreaker`, `WaystoneBase`, etc.) with original Mesoamerican names (keeping mechanical homages intact).
  - Use `[LegacyName]` on any renamed C# classes to preserve existing saves, and sync updated names to the GitHub Wiki.

### Phase 2: Blood-Forge, Ascendancy Integration & Folder Consolidation *(Milestone #2)*
- **Codebase Hygiene Pass:** Consolidate UI/systems into `Common/` vs. `Content/` and extract shared `Core/` stat math for `WarpedAtlas.BalanceLab` before adding new 2.0 systems.
- **Blood-Forge & Weapon Micro-Trees:** Implement `BloodBrazierTile`, `TonalliForgeSystem`, the **Underworld Smithy** subworld, and **The Obsidian Smith** boss; wire weapon micro-trees for Mighty Weapons, Amazon Spears/Javelins, and Druid Shapeshifting Relics.
- **Itemized Ascendancies:** Connect the existing Ascendancy Jewels into Passive Tree jewel sockets, add two-stage unlock milestones (Act 4 + Post-Act 8), and round out Barbarian, Amazon, and Druid clusters.

### Phase 3: Campaign Presentation — Hub Worlds & Cutscene Director *(Milestone #3)*
- Build the **Cutscene Director** vertical slice (`ModSystem` camera lock, letterbox overlay, skippable dialogue/vignette, boss phase-transition hooks).
- Implement **2–3 progressive Campaign Hub Worlds** with Map Altar, Blood-Forge, and **Sacred Vault** access so campaign pacing feels episodic.
- Wire priority narrative beats (Campaign Opening, Post-Act 4 Blood-Sun Fracture, Post-Act 8 Endgame Unlock).

### Phase 4: Visual Polish — Boss, Weapon & Armor Set Sprite Sprint *(Milestone #4)*
- Execute batched sprite production via `warped-atlas-spriter` (`clean_terraria_sprite.py` + `armor_sheet_packer.py`):
  1. **Batch 1:** Mighty Weapons, Amazon/Druid core weapons, and rebranded Currency Idols/Ascendancy Jewels.
  2. **Batch 2:** Campaign Boss sheets (preserving Act 4's 3-Skeletron-Head Triad structure) + The Obsidian Smith.
  3. **Batch 3:** Tiered Archetype Armor Sets (`_Head`, `_Body`, `_Legs`) + `PlayerDrawLayer` animated plumes where needed.

### Phase 5: 2.0 Expansion & Endgame Deepening *(Stretch / Post-Core)*
- Evaluate new Mesoamerican archetypes (**Jaguar / Eagle Warrior**, **Nahual**—either as standalone classes or Ascendancy branches).
- Expand **Infinite Lihzahrd Temple** / Sanctum-style roguelike modifiers and run a full **Acts 1–8 + Page 9 Balance Lab** audit.

---

## 3. Open Design Calls to Lock Before Phase 2–3

- **Nahual Scope:** Decide whether *Nahual* is a standalone 9th archetype or Druid's signature Ascendancy branch (making it an Ascendancy cuts asset/set overhead significantly while delivering the same fantasy).
- **Hub World Count & Cutscene Slice:** Lock exact number of Campaign Hub Worlds (recommended: 2–3) and confirm the 2–3 priority Cutscenes for the Phase 3 vertical slice.
- **Roslyn Static Analyzer `[Deferred]`:** Keep the C# ID validator as an optional dev-experience side project rather than blocking 2.0 gameplay milestones.