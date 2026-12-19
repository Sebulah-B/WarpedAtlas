# Warped Atlas — 05: 2.0 Master Roadmap & Implementation Playbook

**Lane:** Phased 2.0 Sequencing, Idea Status Ledger & Tomorrow's Planning Agenda  
**Status Baseline:** Immediately following **Mighty Weapons** & **Dual Wielding (*King of the Hill*)**  
**Cross-References:**
- Narrative, Hubs & Cutscenes: `01_Narrative_and_Thematic_Guide.md`
- Class Balance & Balance Lab: `02_Class_Balance_and_Progression_Compendium.md`
- Blood-Forge, Ascendancies & Endgame: `03_Systems_Forge_and_Ascendancy_Blueprint.md`
- UI Overhaul & Sprite Production: `04_UI_Overhaul_and_Sprite_Production_Bible.md`
- Technical Guardrails & Subworlds: `06_Architecture_and_Subworld_Engineering_Spec.md`

---

## 1. Bird's-Eye Status Ledger (Where We Stand Today)

| Pillar / System | Current Status | Notes & Lane Reference |
| :--- | :--- | :--- |
| **8-Act Campaign & Subworld Dungeon Loop** | `[Implemented]` | `BaseDungeonSubworld`, `MapGridGraph`, `MapTraversability`, `MapAltarTile` exit cages (`Lane 01`, `Lane 06`) |
| **Dual Wielding & Mighty Weapons** | `[Implemented — Latest]` | *King of the Hill*, `AtlasMightyWeapon`, `MightyWeaponSwingProjectile`, `OffHandDrawLayer` (`Lane 02`, `Lane 06`) |
| **~800-Node Cartesian Passive Tree** | `[Implemented]` | `PassiveTreeRegistry` (Cardinal/Diagonal templates, `MagicPixel` lines) (`Lane 02`, `Lane 03`) |
| **Orb Economy & Loot Filter** | `[Implemented]` | `AtlasLootFilter`, PoE-style orbs & Targeted Essences (`Lane 03`) |
| **Post-Act 8 Endgame Pillars (Page 9)** | `[Implemented Core]` | Infinite Atlas Maps, 25-Rank Colosseum, Infinite Lihzahrd Temple, Boss Rush (`Lane 03`) |
| **.NET 8 Balance Lab (DuckDB)** | `[Implemented]` | Telemetry exporter + Monte Carlo simulations (`Lane 02`, `Lane 06`) |
| **Blood-Forge & Weapon Micro-Trees** | `[In Progress]` | `BloodBrazierTile` / `TonalliForgeSystem` active for Mighty Weapons; needs Underworld Smithy + Obsidian Smith + multi-class expansion (`Lane 03`) |
| **Amazon & Druid Class Depth** | `[In Progress]` | Impale ruptures & Shapeshifting Relics underway; needs weapon micro-trees & Balance Lab parity (`Lane 02`) |
| **UI Overhaul (Retiring Generic Blue Screens)** | `[2.0 Priority]` | Mesoamerican stone-and-gold 9-slice panels, Blood-Forge UI, Sacred Vault, Class HUD polish (`Lane 04`) |
| **Itemized Ascendancies** | `[2.0 Priority]` | Socketable Ascendancy Jewels + trial unlocks (`Lane 03`) |
| **Cutscene Director & Additional Hub Worlds** | `[2.0 Priority]` | Inter-Act narrative transitions + multi-Act Hub progression (`Lane 01`) |
| **Boss, Weapon & Armor Set Sprites** | `[2.0 Priority]` | Full art pass using `warped-atlas-spriter` 1x/2x & 4-step armor pipeline (`Lane 04`) |
| **2.0 Archetypes (Jaguar/Eagle Warrior, Nahual) & Roguelike Side Modes** | `[2.0 Suggestion]` | Post-core 2.0 expansion once existing 8 archetypes and UI/art are locked (`Lane 02`, `Lane 03`) |

---

## 2. Recommended 2.0 Phased Implementation Sequence

To avoid rework and keep builds playable at every milestone, sequence 2.0 work in **five dependency-ordered phases** starting right after tomorrow's GitHub push:

### Phase 0: Repo Sync & Dual-Wield Stabilization *(Day 1)*
- Push latest code dump (Mighty Weapons, Dual Wielding, modular UI player components) to `Sebulah-B/WarpedAtlas` and commit this 6-lane documentation suite into `docs/`.
- Run a **.NET 8 Balance Lab** pass on *King of the Hill* alternating swings and Mighty Weapon micro-trees to lock baseline DPS curves.

### Phase 1: Shared UI Overhaul Foundation *(High Leverage First)*
- Build the reusable **Mesoamerican stone-and-gold 9-slice panel system** to eliminate generic blue screens globally.
- Skin **Atlas Map UI**, **Passive Tree UI**, and the **Blood-Forge UI** first—every subsequent feature (Ascendancies, Hubs, Cutscenes) inherits this visual standard instead of building throwaway blue screens.
- Finalize **Unified Boss Health Bars** (interpolated damage-drain trail + Twin-Boss stacking) and **Class Resource HUD** frames.

### Phase 2: Blood-Forge Completion & Itemized Ascendancies *(Core 2.0 Gameplay Hooks)*
- Complete the **Underworld Smithy** subworld and **The Obsidian Smith** boss encounter.
- Extend Weapon Micro-Trees beyond Mighty Weapons to **Amazon Spears/Javelins** and **Druid Shapeshifting Relics**.
- Implement **Itemized Ascendancy Jewels** (tree socket support + initial Ascendancy clusters for Barbarian, Amazon, and Druid, then remaining 5 archetypes).

### Phase 3: Campaign Presentation — Additional Hub Worlds & Cutscene Director
- Build the **Cutscene Director** vertical slice (camera lock, letterbox overlay, skippable dialogue/vignette, phase-transition hooks).
- Implement **2–3 progressive Campaign Hub Worlds** with Map Altar, Blood-Forge, and **Sacred Vault** access so campaign pacing feels genuinely episodic.
- Wire key narrative beats (Campaign Intro, Post-Act 4 Blood-Sun Fracture, Post-Act 8 Endgame Unlock).

### Phase 4: Visual Polish — Boss, Weapon & Armor Set Sprite Sprint
- Execute batched sprite production via `warped-atlas-spriter` (`clean_terraria_sprite.py` + `armor_sheet_packer.py`):
  1. **Batch 1:** Mighty Weapons, Amazon/Druid core weapons, and Currency Orbs/Ascendancy Jewels.
  2. **Batch 2:** Campaign Boss sheets (preserving Act 4's 3-Skeletron-Head Triad structure) + The Obsidian Smith.
  3. **Batch 3:** Tiered Archetype Armor Sets (`_Head`, `_Body`, `_Legs`) + `PlayerDrawLayer` animated plumes where needed.

### Phase 5: 2.0 Expansion & Endgame Deepening *(Stretch / Post-Core)*
- Evaluate new Mesoamerican archetypes (**Jaguar / Eagle Warrior**, **Nahual**—either as standalone classes or Ascendancy branches).
- Expand **Infinite Lihzahrd Temple** / Sanctum-style roguelike modifiers and run a full **Acts 1–8 + Page 9 Balance Lab** audit.

---

## 3. Consolidated Suggestions from Your Past Ideas

- **Unify UI Before Building New Screens `[2.0 Suggestion]`:** Building the 9-slice stone-and-gold UI kit in Phase 1 saves rewriting Blood-Forge, Ascendancy, and Sacred Vault screens later.
- **Two-Stage Ascendancy Unlocks `[2.0 Suggestion]`:** Grant the first Ascendancy Jewel socket milestone at mid-campaign (Act 4) and an upgraded/second tier at Endgame (Post-Act 8) so Ascendancies elevate both campaign replayability and Page 9 builds.
- **Nahual as Druid Ascendancy vs. Standalone Class `[2.0 Suggestion]`:** Decide tomorrow whether *Nahual* is a 9th class or Druid's signature Ascendancy—making it an Ascendancy cuts asset/set overhead dramatically while delivering the exact fantasy.
- **Roslyn Static Analyzer `[Deferred Idea]`:** Keep the previously explored Roslyn C# ID validator as an optional developer-experience side project rather than blocking 2.0 gameplay milestones.

---

## 4. Tomorrow's Planning Session Agenda

When you return tomorrow, we can lock decisions in 15 minutes using this checklist:
1. **Sync GitHub** with the latest code dump and verify any uncommitted file names against Lanes 01–06.
2. **Pick Phase 1 Starting Target:** Confirm whether to lead with the **UI Overhaul Kit** or **Itemized Ascendancies / Blood-Forge**.
3. **Lock Scope for 2.0 Vertical Slice:** Choose exact Hub World count, first 2–3 Cutscene beats, and first 3 Ascendancy Jewels.
4. **Kick Off Sprite Batch 1:** Pick the first boss or weapon/armor set to run through `warped-atlas-spriter`.
