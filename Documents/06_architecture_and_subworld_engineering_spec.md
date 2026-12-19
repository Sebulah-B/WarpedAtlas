# Warped Atlas — 06: Architecture & Subworld Engineering Spec

**Lane:** C# Module Map, tModLoader 1.4.4 Gotchas, SubworldLibrary Guardrails & Balance Lab  
**Status Baseline:** Grounded against latest code-dump architecture (post-Mighty Weapons & Dual Wielding)  
**Cross-References:**
- Boss arena & phase requirements: `01_Narrative_and_Thematic_Guide.md`
- Stat vectors & Balance Lab math: `02_Class_Balance_and_Progression_Compendium.md`
- Blood-Forge & Endgame engines: `03_Systems_Forge_and_Ascendancy_Blueprint.md`
- UI rendering & draw-layer rules: `04_UI_Overhaul_and_Sprite_Production_Bible.md`
- 2.0 implementation phases: `05_2_0_Master_Roadmap_and_Implementation_Playbook.md`

---

## 1. Core Codebase Architecture Map

| Domain | Key Classes / Files | Primary Responsibilities |
| :--- | :--- | :--- |
| **Player Progression & Stats** | `AtlasProgressionPlayer.cs`, `AtlasPlayer.cs` | Custom ARPG vectors (ES, Spirit Ward, Evasion, Armor Pen, Endurance), *King of the Hill* dual-wield flags, swing counters, off-hand item refs, passive tree totals |
| **Dual Wield & Mighty Weapons** | `AtlasMightyWeapon.cs`, `MightyWeaponSwingProjectile.cs`, `OffHandDrawLayer.cs` | Main/off-hand weapon inheritance, alternating swing arcs/hitboxes, Tonalli/blood scaling, idle hip/back weapon rendering |
| **Itemization & Economy** | `AtlasGlobalItem.cs`, `AtlasUniqueItem`, `AtlasLootFilter.cs`, `EndgameLootCatalogue.cs` | Aggressive stat conversions (`HoldItem` / `PostUpdateEquips`), vanilla drop vaporization, `iLvl` & Activity Set / Tradeoff Unique pools |
| **Campaign & Subworlds** | `BaseDungeonSubworld.cs`, `MapGridGraph.cs`, `MapTraversability.cs`, `AtlasNPCScaleSystem.cs` | Procedural Act 1–8 dungeon generation, traversability & bounds safety, Act-tiered NPC scaling |
| **Blood-Forge & Crafting** | `BloodBrazierTile.cs`, `TonalliForgeSystem.cs` | Sacrificial purge triggers, wave spawning, Tonalli Energy harvesting, weapon micro-tree progression & tempering |
| **Passive Tree & UI** | `PassiveTreeRegistry.cs`, `AtlasMapUI.cs`, `LihzahrdTempleUI.cs` | ~800-node Cartesian grid (Cardinal/Diagonal templates), paginated Act/Endgame UI, Tonalpohualli levers, modular player UI components |
| **Endgame Engines** | `EndgameRunManager.cs`, `AtlasMappingEngine.cs`, `ColosseumCareerEngine.cs`, `ColosseumEncounters.cs`, `LizhardTempleEngine.cs`, `BossRushEngine.cs`, `RevampedApexBosses.cs` | Cross-subworld run persistence and all four Page 9 Endgame Pillars |
| **Offline Balance Tooling** | `WarpedAtlas.BalanceLab` (.NET 8 + DuckDB) | JSON/CSV telemetry ingestion, Monte Carlo build simulations, DPS/TTK outlier detection |

---

## 2. Recent Code-Dump Refactors & Fixes `[Implemented — Latest]`

1. **Modular UI Player Components:** Separated map and passive tree UI logic out of monolithic UI managers into modular player components to eliminate state desync across multiplayer and subworld transitions.
2. **Namespace & Assembly Cleanup:** Standardized project namespaces across custom item classes and projectile scripts.
3. **Spatial Generation Guardrails:** Added explicit bounds-checking inside `MapTraversability.cs` to prevent out-of-bounds wall generation during subworld creation.
4. **Off-Hand Draw Layer Alignment:** Patched `OffHandDrawLayer.cs` visual anchor offsets so idle off-hand Mighty Weapons stay aligned during climbing, mounting, and running animations.

---

## 3. Mandatory tModLoader 1.4.4 & SubworldLibrary Guardrails

Keep these verified engineering rules enforced across all 2.0 feature branches (Hub Worlds, Cutscenes, UI Overhaul, Ascendancies):

### A. C# & tModLoader 1.4.4 Compiler Pitfalls
- **`Tile` Struct Mutation (`CS1612`):** `Main.tile[x, y]` returns a value-type `Tile` struct. Never mutate properties directly on the indexer (`Main.tile[x, y].RedWire = true;` fails). Always bind locally first: `Tile t = Main.tile[x, y]; t.RedWire = true;`.
- **`Player.statDefense` (`CS0029`):** `statDefense` is a `DefenseStat` struct, not `int`. Never assign `Player.statDefense = 0;`; use `Player.statDefense *= 0f;` (or `+=` / `-=`).
- **`NPCID` Arrays (`CS0029`):** `NPCID` constants are `short`. Type pools as `short[]` or explicitly declare `new int[]`.
- **Internal Vanilla IDs:** Always verify on `terraria.wiki.gg`—whips use `ItemID.RainbowWhip`, `ItemID.MaceWhip`, `ItemID.SwordWhip`, `ItemID.ThornWhip`; fire/flame trap projectiles use `ProjectileID.BallofFire` and `ProjectileID.FlamesTrap`.

### B. SubworldLibrary & Arena Stability
- **Preventing `Drawing map: 52%` Black Screens:**
  - Never override `Main.worldSurface` or `Main.rockLayer` on compact subworlds (can intersect `UnderworldLayer`).
  - Keep all placed/filled tiles strictly inside the 42-tile `Main.offLimitBorderTiles` margin (`[42, Width - 43]`, `[42, Height - 43]`).
  - Never reference non-static `Subworld.Width`/`Height` from `static` helper methods (`CS0120`).
- **Preserving Run State Across Unloads:** Keep `EndgameRunManager.ActiveRun` alive across overworld `OnWorldUnload()` with a `_preserveAcrossUnload` flag, because `SubworldSystem.AnyActive()` is still `false` during unload.
- **Common Subworld Exit Loop:** Every subworld arena and temple wing must exit via a `MapAltarTile` sealed inside an `ActiveStoneBlock` cage that shatters open on victory or defeat—never depend on chat commands for exits.
- **Non-Burning Arena Floors:** Never use `TileID.HellstoneBrick` or `TileID.MeteoriteBrick` as walkable arena floors (they inflict Burning). Use `TileID.StoneSlab`, `TileID.ObsidianBrick`, `TileID.GoldBrick`, or `TileID.SandstoneBrick`.
- **Containment & Corridor Clearance:** In solid-monolith subworlds (`BaseDungeonSubworld`, `TempleRoomSubworld`), enforce continuous `PostAI` containment rather than `OnSpawn` checks alone, and never place decorative center floor slabs where a vertical corridor shaft opens.

### C. Boss AI, UI Rendering & Sprite Technical Rules
- **Independent Boss AI:** Every boss requires its own `override AI()` and `override PreDraw()`—never route bosses through a unified AI loop.
- **UI Line Drawing:** Never call `Utils.DrawLine` in UI space (it subtracts `Main.screenPosition`). Render passive tree and map connectors with `TextureAssets.MagicPixel.Value` + `Math.Atan2`.
- **Custom Boss Bars:** Custom `ModNPC` bosses without `_Head_Boss.png` textures do not trigger vanilla boss bars; render custom HUD health bars (with Twin-Boss stacking) inside `ModifyInterfaceLayers`.
- **Affix Label Stacking:** Stagger floating `GlobalNPC.PostDraw` affix text vertically whenever Magic/Rare enemies overlap horizontally.

---

## 4. Engineering Hooks Needed for 2.0 Features

- **Additional Hub Worlds:** Reuse `BaseDungeonSubworld` margin/lighting guardrails with peaceful spawn suppression and persistent `MapAltarTile` + `SacredVault` tile entities.
- **Cutscene Director:** Build as a `ModSystem` overlay using `ModifyTransformMatrix` / `ModifyScreenPosition` for smooth camera locks and `ModifyInterfaceLayers` for skippable letterbox frames—never block `SubworldSystem` transition hooks.
- **Itemized Ascendancies:** Persist socketed `Item` instances in `AtlasProgressionPlayer.SaveData` / `LoadData` and evaluate their granted node IDs inside `PassiveTreeRegistry` recalculation passes so Balance Lab exports automatically include Ascendancy stats.
- **UI Overhaul Kit:** Centralize a 9-slice Mesoamerican panel helper class so `AtlasMapUI`, `PassiveTreeUI`, `BloodForgeUI`, and `SacredVaultUI` share one draw path and zero hardcoded blue colors.
