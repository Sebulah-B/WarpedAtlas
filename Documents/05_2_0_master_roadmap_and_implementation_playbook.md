# Warped Atlas — 05: 2.0 Master Roadmap & Implementation Playbook

**Lane:** Phased 2.0 Sequencing, Delivery Workflow, Idea Status Ledger & Milestone Checklist  
**Status Baseline:** Phase 1A (Mesoamerican UI Kit) & Act 4/5 Subworld + Boss Arena Rework merged to `main`  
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
| **8-Act Campaign & Subworld Dungeon Loop** | `[Implemented & Polished]` | `BaseDungeonSubworld`, `ActLayoutGenerators`, `MapGridGraph`, `MapTraversability`, `MapAltarTile` exit cages; Act 4 (Farum Azula disintegrating spires + open-sky Boss Domain) & Act 5 (Felwinter Peak continuous massif + Summit Iron-Temple Boss Domain) reworked; instance-to-instance warping blocked globally (`Lane 01`, `Lane 06`) |
| **Dual Wielding & Mighty Weapons** | `[Implemented]` | *King of the Hill*, `AtlasMightyWeapon`, `MightyOffhandSlot`, `MightyoffhandDrawLayer` (`Lane 02`, `Lane 06`) |
| **~800-Node Cartesian Passive Tree** | `[Implemented]` | `PassiveTreeRegistry` + 8 class tree files (`MagicPixel` + `Atan2` lines) + header XP bar (`CurrentExp` / `ExpToNextLevel`) (`Lane 02`, `Lane 03`) |
| **Orb Economy, Smart Loot & Heart Stones** | `[Implemented]` | `AtlasLootFilter`, `AtlasSmartLootService`, crafting orbs, `HeartStones` (`Lane 03`) |
| **Post-Act 8 Endgame Pillars (Page 9)** | `[Implemented Core]` | Infinite Atlas Maps, 25-Rank Colosseum (`ColoseumCareerEngine` + `ColosseumUI`), Infinite Lihzahrd Temple (`LizhardTempleEngine` + `LizhardTempleUI`), Boss Rush (`BossRushEngine` + `BossRushUI`), `CursedReliquaryEngine` (`Lane 03`) |
| **Companion / Actor System** | `[Implemented Core]` | `Content/Actors/` (`AtlasActorNPC`, `ActorCombatAI`, `YaototocacSpawner`, `CompanionGearUIState`) |
| **UI Overhaul (Mesoamerican Kit — Phase 1A)** | `[Complete — Pass 1]` | `Content/UI/Theme/` (`AtlasUITheme`, `MesoPanel`, `MesoButton`, `MesoBar`) rolled out across all campaign, endgame, HUD, and companion screens; `ColosseumUI.cs` & `BossRushUI.cs` extracted (`Lane 04`) |
| **Internal Naming & IP Audit (Phase 1B)** | `[2.0 Priority — Next]` | Replace remaining 1-to-1 borrowed PoE/D2 currency, Waystone, and Unique names with original Mictlán/Xibalba naming using `[LegacyName]` (`Lane 01`, `Lane 04`) |
| **Itemized Ascendancies (Foundation)** | `[In Progress]` | 14 Ascendancy Jewels (`Content/Items/Ascendancies/`), `AscendancyRelic`, `AtlasAscendancyUI`, `AtlasAscendancySelectUI`; needs Passive Tree socket integration & Barbarian/Amazon/Druid coverage (`Lane 03`) |
| **Amazon & Druid Class Depth** | `[In Progress]` | `AmazonSpearArsenal`, `DruidShapeshiftSystem`, `DruidPassivePlayer` in place; needs weapon micro-trees & Balance Lab parity (`Lane 02`) |
| **.NET 8 Balance Lab (DuckDB)** | `[Implemented]` | `Tools/BalanceSchemaExporter.cs` + offline Monte Carlo simulator (`Lane 02`, `Lane 06`) |
| **Blood-Forge & Weapon Micro-Trees** | `[Planned — Phase 2]` | `BloodBrazierTile`, `TonalliForgeSystem`, Underworld Smithy subworld, The Obsidian Smith, and multi-class weapon micro-trees (`Lane 03`) |
| **Codebase Consolidation (`Common/` vs. `Content/`)** | `[Planned — Phase 2]` | Separate global hooks/UI into `Common/`, dissolve `Content/Endgame/` overlap, extract shared `Core/` math for Balance Lab |
| **Cutscene Director & Additional Hub Worlds** | `[2.0 Priority — Phase 3]` | Inter-Act narrative transitions + progressive multi-Act Hub Worlds + Sacred Vault (`Lane 01`) |
| **Boss, Weapon & Armor Set Sprites** | `[2.0 Priority — Phase 4]` | Full art pass via `warped-atlas-spriter` 1x/2x & 4-step armor pipeline (`Lane 04`) |
| **2.0 Archetypes (Jaguar/Eagle Warrior, Nahual) & Roguelike Side Modes** | `[2.0 Suggestion — Phase 5]` | Post-core 2.0 expansion once existing 8 archetypes, UI, and art are locked (`Lane 02`, `Lane 03`) |

---

## 2. Standard Development & Delivery Process

All 2.0 work follows a disciplined feature-branch cycle to keep `main` always buildable and revertible:

1. **Cut a Scoped Branch off `main`:** Sync local `main` (`git checkout main && git pull origin main`) and open a dedicated branch (`git checkout -b feat/<milestone-scope>`). Keep each branch focused on one deliverable (e.g., `feat/phase1-ui-kit`, `feat/act4-act5-subworld-gen`).
2. **Design Lock Before Code:** Resolve architectural invariants up front (mobility assumptions, tile-margin safety, palette progression, save compatibility) before editing generators or player data.
3. **Iterative In-Game Verification:** Test changes through tModLoader **Build + Reload** with zero compiler errors/warnings. Validate worldgen visually (minimap + in-world traversal across Zones 1–3 and Boss Domains) and inspect `client.log` on any transition hang or exception.
4. **Clean Merge & Branch Hygiene:** Verify `git status` contains only intended files, commit with a descriptive summary, merge into `main`, push `origin/main`, and delete merged local/remote feature branches (`git branch -d`, `git push origin --delete`, `git fetch --prune`).
5. **Doc Sync at Milestone Boundaries:** Update `Documents/05_2_0_master_roadmap_and_implementation_playbook.md` (and `06_architecture_and_subworld_engineering_spec.md` when engine invariants change) after each merged milestone so specs stay aligned with `main`.

---

## 3. 2.0 Phased Implementation Sequence

### Phase 0: Repo Sync & Baseline Hygiene `[Complete]`
- Synced post-Dual-Wielding codebase to `Sebulah-B/WarpedAtlas` with `Documents/` as canonical design specs and `Tools/` / `ArtSource/` excluded from `.tmod` builds.
- Resolved namespace mismatches, cleaned `Content/Assets/` runtime textures, and initialized the player-facing GitHub Wiki.
- **Carry-Over Task:** Run a `.NET 8 Balance Lab` pass on *King of the Hill* alternating swings before tuning Phase 2 weapon micro-trees.

### Phase 1: Shared UI Overhaul, Subworld Polish & Naming Audit *(Milestone #1 — In Progress)*
- **1A — Shared Mesoamerican UI Kit (`Content/UI/Theme/`) `[Complete — Merged]`:**
  - Built `AtlasUITheme.cs`, `MesoPanel.cs` (procedural `MagicPixel` bevels ready for a 1-file 9-slice `.png` swap later), `MesoButton.cs`, and `MesoBar.cs`.
  - Skinned all primary and secondary screens (`AtlasMapUI`, `AtlasEscalationUI`, `AtlasPassiveUI`, `AtlasAscendancyUI`, `AtlasAscendancySelectUI`, `AtlasBossBar`, `AtlasResourceOverlay`, `AtlasCharacterSheetUI`, `AtlasStashUI`, `AtlasIntroUI`, `LizhardTempleUI`, `CompanionGearUIState`).
  - Extracted `ColosseumUI.cs` and `BossRushUI.cs` out of their engine files and added the `CurrentExp` / `ExpToNextLevel` XP bar to the `AtlasPassiveUI` HUD header.
- **1A+ — Act 4 & Act 5 Subworld Generation, Boss Arenas & Warp-Lock `[Complete — Merged]`:**
  - **Act 4 (Farum Azula):** Rebuilt `BuildCelestialArchipelago` with towering climbable disintegrating spires, floating broken-brick debris bridges (double-jump safe), weathered-to-bright epicenter palette scaling across Zones 1–3, actuated decorative rubble/pillars, and grounded `TileBounds` for reliable Escalation Anchor & mob spawning. Rebuilt the Act 4 `BossDomainSubworld` as an open-sky shattered floating sanctum flanked by twin 54-tile actuated spires.
  - **Act 5 (Felwinter Peak):** Rebuilt `BuildAlpinePeakAscent` with a continuous mountain massif, 120-tile sloping aprons, natural stratified bedrock, actuated StoneSlab interior thresholds, a continuous ascending interior hall in Zone 2, anchored staircases, and a stray-block cleanup pass. Rebuilt the Act 5 `BossDomainSubworld` as a grounded summit courtyard backed by an actuated Iron-Temple colonnade.
  - **Instance Warp-Lock:** Guarded `AtlasUISystem`, `AtlasMapUI`, `ColosseumUI`, `BossRushUI`, `LizhardTempleUI`, and `WaystoneBase` with `SubworldSystem.AnyActive()` so players must return to the Sky Hub (via Map Altar or **Settings → Return**) before deploying to a new realm, eliminating subworld-to-subworld transition state corruption. Added null-safe `BossDomainSubworld.OnEnter()` and clean `OnExit()`.
- **1B — Internal Naming & IP Audit `[Remaining]`:**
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

## 4. Open Design Calls to Lock Before Phase 2–3

- **Nahual Scope:** Decide whether *Nahual* is a standalone 9th archetype or Druid's signature Ascendancy branch (making it an Ascendancy cuts asset/set overhead significantly while delivering the same fantasy).
- **Hub World Count & Cutscene Slice:** Lock exact number of Campaign Hub Worlds (recommended: 2–3) and confirm the 2–3 priority Cutscenes for the Phase 3 vertical slice.
- **Roslyn Static Analyzer `[Deferred]`:** Keep the C# ID validator as an optional dev-experience side project rather than blocking 2.0 gameplay milestones.