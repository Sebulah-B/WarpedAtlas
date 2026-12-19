# Warped Atlas — 04: UI Overhaul & Sprite Production Bible

**Lane:** Custom Mesoamerican UI System, HUD/Boss Bars & Boss/Weapon/Armor Sprite Pipelines  
**Status Baseline:** Grounded against latest code-dump architecture & `warped-atlas-spriter` standards  
**Cross-References:**
- Boss visual identities & arenas: `01_Narrative_and_Thematic_Guide.md`
- Class mechanics & resource meters: `02_Class_Balance_and_Progression_Compendium.md`
- Blood-Forge & Ascendancy UI workflows: `03_Systems_Forge_and_Ascendancy_Blueprint.md`
- 2.0 UI & art scheduling: `05_2_0_Master_Roadmap_and_Implementation_Playbook.md`
- UI rendering gotchas (`MagicPixel`, boss bars, affix stacking): `06_Architecture_and_Subworld_Engineering_Spec.md`

---

## 1. UI Overhaul: Moving Away from Generic Blue Screens

A primary 2.0 priority is retiring Terraria's default blue translucent panels across every Warped Atlas interface in favor of a **cohesive Mesoamerican stone-and-gold visual language** `[In Progress / 2.0 Priority]`.

### Visual Direction & Shared Panel System
- **Palette & Surfaces:** Dark obsidian/basalt canvas backdrops, carved stone bevel borders, burnished gold trim, jade/turquoise active accents, and crimson highlights for Blood-Forge and danger states.
- **Modular UI Components:** Build on the recent refactor that separated UI state into modular player components (preventing multiplayer/subworld desync) by introducing a reusable **9-slice stone-and-gold panel renderer** so all screens share consistent typography, padding, and borders `[2.0 Suggestion]`.

### Screen-by-Screen Overhaul Checklist

| UI Surface | Current / Planned Role | Overhaul Goals | Status |
| :--- | :--- | :--- | :--- |
| **Atlas Map UI (`AtlasMapUI.cs`)** | Paginated Campaign Acts 1–8 + Page 9 Endgame + Tonalpohualli lever toggles | Replace generic blue boxes with carved stone codex tabs, clear Act lock/clear states, and tactile Tonalpohualli calendar levers | `[In Progress]` |
| **Passive Skill Tree UI** | ~800-node Cartesian grid + jewel/Ascendancy sockets | Obsidian star-map/codex backdrop; crisp `MagicPixel` + `Atan2` connectors; distinct node frames (Minor, Notable, Keystone, Ascendancy Socket) | `[In Progress]` |
| **Dual-Wield & Equipment Overlay** | Dedicated **Mighty Off-Hand** slot unlocked by *King of the Hill* | Thematic gold-trimmed slot integrated cleanly next to player equipment with clear lock/unlock state | `[Implemented Core / UI Polish]` |
| **Blood-Forge / Weapon Micro-Tree UI** | Tonalli spending, weapon XP tracking, micro-tree node selection, Tempering lock-in | Volcanic obsidian-and-crimson smithy screen showing live weapon preview, Tonalli pool, and node path | `[2.0 Priority]` |
| **Sacred Vault (Stash System)** | Replaces standard chests with indexed category tabs, auto-sorting currency stacks, expanded grids | Stone vault UI with dedicated Currency/Orb tab, Ascendancy/Jewel tab, and Set Armor tab | `[2.0 Suggestion]` |
| **Class Resource HUD** | Real-time display for ES, Spirit Ward, Druid forms/spirit, Amazon momentum/impale, Barbarian Tonalli | Compact, readable Mesoamerican meter frames anchored cleanly away from hotbar clutter | `[In Progress / 2.0]` |
| **Unified Boss Health Bars** | Custom `ModifyInterfaceLayers` HUD bars (since custom `ModNPC` bosses lack `_Head_Boss.png`) | Top/bottom cinematic frame, **interpolated damage-drain trail**, phase threshold ticks, and **Twin-Boss stacking** (Act 8) | `[Implemented Core / Polish]` |
| **Cutscene & Dialogue Overlay** | Inter-Act narrative transitions & ritual telegraphs | Letterbox vignette, speaker portrait frame, skippable prompt | `[2.0 Priority]` |

---

## 2. Sprite Style Rules & Pipeline Guardrails

All sprites follow the established **WarpedAtlas Spriter** ruleset `[Implemented Standard]`:

1. **Zero Design Borrowing from Calamity:** Third-party mod sprites (including Calamity) may ONLY be used as technical references for pixel density, canvas dimensions, or sheet layout—never for character designs, silhouettes, palettes, or boss motifs.
2. **Lush Multi-Hue Shading:** Use hue-shifted color ramps (warm highlights into cool/deep shadows) instead of desaturated grey shading.
3. **Material-Matched Dark Outlines:** Never use pure `#000000`. Outline silhouettes in deep tinted material hues (deep teal-indigo for jade, midnight indigo for obsidian/amethyst, dark umber for wood/gold).
4. **Zero Checkerboard Dithering:** Render smooth, solid directional color clusters so sprites stay crisp in motion.
5. **Lighting & Orientation:** Primary specular highlights at top-right; swung melee weapons angled **45° bottom-left hilt to top-right tip**; ranged weapons pointing **horizontally right**.
6. **1x LibreSprite Base → 2x tModLoader PNG:** Clean alpha fringe (`alpha < 180` stripped), snap to an exact 1x logical grid via `clean_terraria_sprite.py`, and export 200% Nearest-Neighbor PNGs matching exact C# class names (`ClassName.cs` ↔ `ClassName.png`).

---

## 3. Asset Production Tracker: Bosses, Weapons & Armor Sets

### A. Boss Sprites
- **Target Scope:** Clean, silhouette-focused sheets for all 8 Act Bosses + **The Obsidian Smith**.
- **Explicit Art Locks:**
  - **Act 4 (Quetzal's High Priest):** Retain the three enlarged **Skeletron-style heads** + central sorcerer structure (do not replace with single-mesh AI effigies).
  - **Act 6 (The Molten Rancor):** High-contrast fiery horned magma bruiser.
  - **Act 8 (Twin Lords of Xibalba):** Distinct dual silhouettes (skeletal/scythe Hun-Came vs. abyssal/caster Vucub-Came) for instant readability in Twin-Boss combat.
- **Boss Head Icons (`_Head_Boss.png`):** Optional for map markers; primary combat readability is carried by custom HUD Boss Bars.

### B. Weapon & Currency Sprites
- **Currency Orbs & Essences:** 16×16 to 24×24 logical grid (32×32 to 48×48 2x PNG) — Alteration, Alchemy, Regal, Chaos, Exalted, Divine, Targeted Essences, Temple Tokens, Ascendancy Jewels.
- **Priority Weapon Batches `[2.0 Priority]`:**
  1. **Barbarian Mighty Weapons:** 24×24 to 34×34 logical grid (45° diagonal) + verification against `OffHandDrawLayer.cs` hip/back mounting offsets.
  2. **Amazon Spears, Javelins & Bows:** Horizontal ranged sprites + thrusting spear profiles.
  3. **Druid Shapeshifting Relics & Catalysts:** Compact ornate Mesoamerican totems/foci.
  4. **Apex Boss Signature Uniques (Tiers 1–8):** One iconic visual motif per Act Boss.

### C. Armor Set Sprites (Hybrid 4-Step Pipeline)
All equipped Terraria 1.4.4 armor sets use the 4-step workflow + `armor_sheet_packer.py`:
1. **Concept Lock:** Standing right-facing ~20×26 logical pixel player sprite locking palette and silhouette.
2. **`_Body.png`:** In-place repaint of a clean 9×4 composite template (`360×224`).
3. **`_Legs.png`:** In-place repaint of a 20-frame vertical template (`40×1120`).
4. **`_Head.png`:** Single 18×18 compact helmet master (or 4-frame `4:1` plume strip) stamped into `40×1120` via `armor_sheet_packer.py`. For wide feathered headdresses/plumes exceeding 20 logical px, render via a separate `PlayerDrawLayer` cycling on `Main.GameUpdateCount` so plumes never clip and animate while idle.

---

## 4. Open Art & UI Decisions for Tomorrow

- Pick the **first 2 UI screens** to convert off generic blue panels (recommended: **Atlas Map UI** + **Blood-Forge UI**).
- Prioritize the **first sprite batch**: Act 1–4 Bosses vs. Mighty Weapons + Amazon/Druid starter sets.
- Confirm whether **Sacred Vault** ships in early 2.0 or after the core UI skinning pass.
