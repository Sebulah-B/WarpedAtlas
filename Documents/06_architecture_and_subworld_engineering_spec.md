# Warped Atlas — 06: Architecture & Subworld Engineering Spec

**Lane:** C# Module Map, tModLoader 1.4.4 Gotchas, SubworldLibrary Guardrails & Balance Lab  
**Status Baseline:** Post-Phase 1A UI Kit, Act 4/5 Subworld & Boss Domain Rework, and Instance Warp-Lock (`main`)  
**Cross-References:**
- Boss arena & phase requirements: `01_narrative_and_thematic_guide.md`
- Stat vectors & Balance Lab math: `02_class_balance_and_progression_compendium.md`
- Blood-Forge & Endgame engines: `03_systems_forge_and_ascendancy_blueprint.md`
- UI rendering & draw-layer rules: `04_ui_overhaul_and_sprite_production_bible.md`
- 2.0 implementation phases & Git workflow: `05_2_0_master_roadmap_and_implementation_playbook.md`

---

## 1. Core Codebase Architecture Map

| Domain | Key Classes / Files | Primary Responsibilities |
| :--- | :--- | :--- |
| **Player Progression & Stats** | `AtlasProgressionPlayer.cs`, `AtlasSetPlayer.cs`, `AtlasCompanionPlayer.cs` | Custom ARPG vectors (ES, Spirit Ward, Evasion, Armor Pen, Endurance), XP/Leveling (`CurrentExp` / `ExpToNextLevel`), campaign unlock state, passive & ascendancy totals |
| **Dual Wield & Mighty Weapons** | `AtlasMightyWeapon.cs`, `MightyOffhandSlot.cs`, `MightyoffhandDrawLayer.cs` | Main/off-hand weapon inheritance, alternating swing behavior, idle hip/back weapon rendering |
| **Itemization & Economy** | `AtlasGlobalItem.cs`, `AtlasUniqueItem.cs`, `AtlasLootFilter.cs`, `AtlasSmartLootService.cs`, `EndgameLootCatalogue.cs`, `WaystoneBase.cs` | Stat conversions (`HoldItem` / `PostUpdateEquips`), vanilla drop vaporization, `iLvl` & Activity Set / Tradeoff Unique pools, Codex Slab deployment |
| **Campaign & Subworlds** | `BaseDungeonSubworld.cs`, `BossDomainSubworld.cs`, `ActLayoutGenerators.cs`, `MapGridGraph.cs`, `MapTraversability.cs`, `OpenSkyBoundarySystem.cs`, `AtlasNPCScaleSystem.cs` | Procedural Act 1–8 dungeon & Boss Domain generation, open-sky boundaries, traversability/bounds safety, Act-tiered NPC scaling |
| **Shared Mesoamerican UI Kit** | `Content/UI/Theme/AtlasUITheme.cs`, `MesoPanel.cs`, `MesoButton.cs`, `MesoBar.cs` | Centralized Mesoamerican palette, procedural bevel/corner-accent frames (ready for 9-slice `.png` swap), `MagicPixel` line drawing, standardized buttons & bars |
| **Passive Tree & Core UI** | `PassiveTreeRegistry.cs`, `AtlasUISystem.cs`, `AtlasMapUI.cs`, `AtlasPassiveUI.cs`, `AtlasBossBar.cs`, `AtlasCharacterSheetUI.cs`, `AtlasStashUI.cs` | ~800-node Cartesian grid (Cardinal/Diagonal templates), header XP bar, paginated Act/Endgame UI, custom HUD & keybind routing |
| **Endgame Engines & UI** | `AtlasMappingEngine.cs`, `ColoseumCareerEngine.cs`, `ColoseumEncounters.cs`, `ColosseumUI.cs`, `LizhardTempleEngine.cs`, `LizhardTempleUI.cs`, `BossRushEngine.cs`, `BossRushUI.cs`, `RevampedApexBosses.cs`, `CursedReliquaryEngine.cs` | `EndgameRunManager` cross-subworld persistence and all four Page 9 Endgame Pillars with standalone UI states |
| **Blood-Forge & Crafting `[Planned — Phase 2]`** | `BloodBrazierTile.cs`, `TonalliForgeSystem.cs` | Sacrificial purge triggers, wave spawning, Tonalli Energy harvesting, weapon micro-tree progression & tempering |
| **Offline Balance Tooling** | `Tools/BalanceSchemaExporter.cs`, `WarpedAtlas.BalanceLab` (.NET 8 + DuckDB) | JSON/CSV telemetry export, Monte Carlo build simulations, DPS/TTK outlier detection |

---

## 2. Recent Refactors & Architectural Upgrades `[Implemented on main]`

1. **Shared UI Theme & Decoupled Endgame UIs (Phase 1A):** Introduced `Content/UI/Theme/` (`AtlasUITheme`, `MesoPanel`, `MesoButton`, `MesoBar`), skinned all campaign, endgame, HUD, and companion screens, extracted `ColosseumUI.cs` and `BossRushUI.cs` from their engine files, and wired `CurrentExp` / `ExpToNextLevel` into the `AtlasPassiveUI` HUD header.
2. **Act 4 (Farum Azula) Generator & Open-Sky Boss Domain:**
   - Kept `node.TileBounds` grounded to the playable lower envelope (`rh = 20` / `24`) while soaring 44–58 tile disintegrating spires draw above `b.Top` with explicit full-height framing—preventing Escalation Anchors and mob spawns from stranding on upper crowns or pillars.
   - Connected islands via double-jump-safe floating debris slabs (3–5 tile chunks, 3–4 tile gaps), converted decorative pillars and rubble flecks to **actuated blocks** (`IsActuated = true`), and opened climbable rift breaches into sheared upper tower halves.
   - Rebuilt the Act 4 `BossDomainSubworld` as an open-sky shattered floating dais flanked by twin 54-tile actuated cathedral spires and 3 clean laser-dodge platform tiers (`floorY - 13 / -26 / -39`).
3. **Act 5 (Felwinter Peak) Generator & Summit Boss Domain:**
   - Replaced disconnected floating ice steps with a continuous heightmap mountain massif, 120-tile sloping edge aprons, natural stratified bedrock, and Zone 1–3 exterior → interior ascending hall → exterior ridge progression.
   - Framed interior mountain portals with **actuated `StoneSlab` thresholds** (eliminating jutting exterior walls), anchored stair columns solidly into the mountain, and added a 2-pass `CleanupStrayFloatingTiles` pass to strip isolated 1–2 tile floating snow/ice flecks.
   - Rebuilt the Act 5 `BossDomainSubworld` as a grounded summit courtyard (150-tile descending flanks) backed by a recessed actuated Iron-Temple colonnade and 3 aligned aerial platform tiers.
4. **Global Instance Warp-Lock & Safe Boss Domain Lifecycle:**
   - Blocked direct subworld-to-subworld warping across `AtlasUISystem` (`[` keybind + `UpdateUI` auto-close), `AtlasMapUI`, `ColosseumUI`, `BossRushUI`, `LizhardTempleUI`, and `WaystoneBase` using `SubworldSystem.AnyActive()`. Players must exit via the `MapAltarTile` or **Settings → Return** to the Sky Hub before launching a new realm.
   - Hardened `BossDomainSubworld.OnEnter()` with null-safe profile resolution (`ActiveProfile?.DisplayName ?? "Boss Domain"`) and explicit state cleanup in `OnExit()`, preventing worker-thread `NullReferenceException` hangs on `Clearing map data:`.
5. **Spatial & Draw-Layer Fixes (Baseline):** Explicit bounds-checking in `MapTraversability.cs`, standardized namespaces across items/projectiles, and corrected `MightyoffhandDrawLayer.cs` visual anchor offsets across movement states.

---

## 3. Mandatory tModLoader 1.4.4 & SubworldLibrary Guardrails

Keep these verified engineering rules enforced across all 2.0 feature branches:

### A. C# & tModLoader 1.4.4 Compiler Pitfalls
- **`Tile` Struct Mutation (`CS1612`):** `Main.tile[x, y]` returns a value-type `Tile` struct. Never mutate properties directly on the indexer (`Main.tile[x, y].WallType = ...;` fails). Always bind locally first: `Tile t = Main.tile[x, y]; t.WallType = ...;`.
- **`Player.statDefense` (`CS0029`):** `statDefense` is a `DefenseStat` struct, not `int`. Never assign `Player.statDefense = 0;`; use `Player.statDefense *= 0f;` (or `+=` / `-=`).
- **`NPCID` Arrays (`CS0029`):** `NPCID` constants are `short`. Type pools as `short[]` or explicitly declare `new int[]`.
- **Internal Vanilla IDs:** Always verify on `terraria.wiki.gg`—whips use `ItemID.RainbowWhip`, `ItemID.MaceWhip`, `ItemID.SwordWhip`, `ItemID.ThornWhip`; fire/flame trap projectiles use `ProjectileID.BallofFire` and `ProjectileID.FlamesTrap`.
- **No Accidental Duplicate `.cs` Files:** tModLoader compiles every `.cs` file in the mod directory tree; never leave backup copies or pasted classes inside `Content/` (triggers `CS0101` / `CS0229` cascade).

### B. SubworldLibrary, Worldgen & Arena Stability
- **Preventing `Drawing map: 52%` & `Clearing map data:` Hangs:**
  - Never override `Main.worldSurface` / `Main.rockLayer` on compact subworlds where it could intersect `UnderworldLayer` (`Height - 200`). Open-sky overrides are only safe when strictly above `UnderworldLayer` (e.g., `BaseDungeonSubworld`: `Height = 1200`, `worldSurface = 880 / rockLayer = 940`; `BossDomainSubworld`: `Height = 800`, `worldSurface = 500 / rockLayer = 550`).
  - Keep all placed/filled tiles strictly inside the 42-tile `Main.offLimitBorderTiles` margin (`[42, Width - 43]`, `[42, Height - 43]`).
  - Never reference non-static `Subworld.Width`/`Height` from `static` helper methods (`CS0120`).
  - Never dereference `BaseDungeonSubworld.ActiveProfile` without a null check inside `OnEnter()`—worker-thread exceptions inside `ExitWorldCallBack` permanently hang the transition screen.
- **No Instance-to-Instance Warping:** Every player-facing launch path (UIs, keybinds, items) must reject deployment when `SubworldSystem.AnyActive()` is true and route through the Sky Hub. Preserve `EndgameRunManager.ActiveRun` across overworld `OnWorldUnload()` with `_preserveAcrossUnload` since `SubworldSystem.AnyActive()` is still `false` during unload.
- **Common Subworld Exit Loop:** Every subworld arena and temple wing must exit via a `MapAltarTile` sealed inside an `ActiveStoneBlock` cage that shatters open on victory or defeat (with vanilla **Settings → Return** as the intentional forfeit bailout).
- **Actuated Backdrops & Spawn Hygiene:**
  - Use **actuated blocks** (`t.IsActuated = true`) for tall ruin backdrops, decorative pillars, rubble flecks, and mountain doorway thresholds so players never snag and mobs/Escalation Anchors never spawn stranded on decorative ledges.
  - Always reset `t.IsActuated = false` during world-clear loops and clear the 3×4 footprint above `altarBaseY` before placing `ApexAltarTile` or `MapAltarTile`.
  - Keep `RoomNode.TileBounds` scoped to the playable floor envelope even when visual architecture extends higher, and expand `SquareTileFrame` loops to cover full visual extents.
- **Non-Burning Arena Floors:** Never use `TileID.HellstoneBrick` or `TileID.MeteoriteBrick` as walkable arena floors (they inflict Burning). Use `TileID.StoneSlab`, `TileID.ObsidianBrick`, `TileID.GoldBrick`, or `TileID.SandstoneBrick`.
- **Containment & Corridor Clearance:** In solid-monolith subworlds (`BaseDungeonSubworld`, `TempleRoomSubworld`), enforce continuous `PostAI` containment rather than `OnSpawn` checks alone, and never place decorative center floor slabs where a vertical corridor shaft opens.

### C. Boss AI, UI Rendering & Sprite Technical Rules
- **Independent Boss AI:** Every boss requires its own `override AI()` and `override PreDraw()`—never route bosses through a unified AI loop.
- **UI Line Drawing:** Never call `Utils.DrawLine` in UI space (it subtracts `Main.screenPosition`). Use `AtlasUITheme.DrawUILine` (`TextureAssets.MagicPixel.Value` + `Math.Atan2`).
- **Custom Boss Bars:** Custom `ModNPC` bosses without `_Head_Boss.png` textures do not trigger vanilla boss bars; render custom HUD health bars (with Twin-Boss stacking) inside `ModifyInterfaceLayers`.
- **Affix Label Stacking:** Stagger floating `GlobalNPC.PostDraw` affix text vertically whenever Magic/Rare enemies overlap horizontally.

---

## 4. Engineering Hooks Needed for Upcoming 2.0 Features

- **Phase 1B Naming & IP Audit:** Apply `[LegacyName("OldClassName")]` to any renamed `ModItem` / `ModNPC` / `ModTile` classes so existing character saves and stashes deserialize without turning into unloaded items.
- **Additional Hub Worlds:** Reuse `BaseDungeonSubworld` margin/lighting guardrails with peaceful spawn suppression and persistent `MapAltarTile` + `SacredVault` tile entities.
- **Cutscene Director:** Build as a `ModSystem` overlay using `ModifyTransformMatrix` / `ModifyScreenPosition` for smooth camera locks and `ModifyInterfaceLayers` for skippable letterbox frames—never block `SubworldSystem` transition hooks.
- **Itemized Ascendancies:** Persist socketed `Item` instances in `AtlasProgressionPlayer.SaveData` / `LoadData` and evaluate their granted node IDs inside `PassiveTreeRegistry` recalculation passes so Balance Lab exports automatically include Ascendancy stats.