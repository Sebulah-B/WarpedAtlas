# Warped Atlas — 02: Class Balance & Progression Compendium

**Lane:** Archetypes, Act-by-Act Gear Access, Passive Tree Builds, Defenses & Balance Lab  
**Status Baseline:** Grounded against latest code-dump architecture (post-Mighty Weapons & Dual Wielding)  
**Cross-References:**
- Act boss mechanics & narrative gates: `01_Narrative_and_Thematic_Guide.md`
- Blood-Forge tempering & Itemized Ascendancies: `03_Systems_Forge_and_Ascendancy_Blueprint.md`
- Class HUD & weapon/armor sprite needs: `04_UI_Overhaul_and_Sprite_Production_Bible.md`
- 2.0 class & balance roadmap: `05_2_0_Master_Roadmap_and_Implementation_Playbook.md`
- Balance Lab & C# stat implementation: `06_Architecture_and_Subworld_Engineering_Spec.md`

---

## 1. Playable Archetypes & Class Matrix

Warped Atlas supports **eight core ARPG archetypes** `[Implemented / In Progress]` plus **two Mesoamerican 2.0 archetype proposals** `[2.0 Suggestion]`.

| Archetype | Status | Core Combat Identity | Signature Weapons & Gear | Primary Defensive Lean | Key Build-Defining Hooks |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Barbarian** | `[Implemented — Latest]` | Heavy physical melee, leap/slam, dual-wield pressure | **Mighty Weapons** (`AtlasMightyWeapon`), off-hand Mighty slot | Endurance (DR), High Life, Armor Pen | **King of the Hill** keystone (dual-wielding + alternating swings), crushing blow, Tonalli/blood weapon micro-trees |
| **Amazon** | `[In Progress]` | High-mobility ranged/thrust hybrid | Spears, javelins, bows | Flat Evasion (75% cap), mobility shifts | Zenith-style projectile arrays, **Impale stack ruptures** |
| **Druid** | `[In Progress]` | Shapeshifting & nature/elemental hybrid | **Shapeshifting Relics**, spirit catalysts | Hybrid Life / Spirit Ward / Evasion | Active transformation forms, elemental + minion synergy |
| **Spellblade** | `[Implemented / Core]` | Melee-caster hybrid | Elemental blades, hybrid catalysts | Energy Shield (ES) + Evasion / Endurance | Hit-triggered arcane/elemental spell procs |
| **Sorcerer** | `[Implemented / Core]` | Pure elemental/arcane caster | Staves, wands, spell foci | Energy Shield (ES) + Spirit Ward | Mana pool scaling, elemental ailments, high cast speed |
| **Summoner** | `[Implemented / Core]` | Minion commander | Summon weapons, whips (`RainbowWhip`, `MaceWhip`, `SwordWhip`, `ThornWhip` bases) | Spirit Ward + ES | Army cap scaling, aggressive targeting, set minion-slot bonuses |
| **Warrior** | `[Implemented / Core]` | Foundational physical melee | Swords, axes, shields/heavy armor | Endurance (DR) + Defense | Straightforward physical scaling & frontline mitigation |
| **Ranger** | `[Implemented / Core]` | Foundational projectile marksman | Bows, guns, quivers | Evasion (75% cap) | Crit/velocity projectile scaling |
| **Jaguar / Eagle Warrior** | `[2.0 Suggestion]` | Mesoamerican martial momentum fighter | Macuahuitl / war-clubs / momentum arms | Evasion + Endurance | Stance/momentum combat meter tied to custom Class HUD |
| **Nahual** | `[2.0 Suggestion]` | Spirit shapeshifting / transformative state engine | Spirit totems / transformation relics | Spirit Ward + Evasion | Deepened multi-form state engine (potential evolution or Ascendancy branch of Druid) |

---

## 2. Core ARPG Stat & Defensive Vectors

All encounter math and itemization route through `AtlasProgressionPlayer` / `AtlasPlayer` and five primary non-vanilla vectors:

1. **Energy Shield (ES):** Regenerating damage-absorption buffer layered over Max Life; recharges rapidly after avoiding hits.
2. **Spirit Ward:** Secondary magical warding layer tuned to absorb spell impacts, elemental boss hazards, and burst magic damage.
3. **Evasion Chance (Flat, 75% Hard Cap):** Direct probability roll to dodge incoming hits/projectiles completely.
4. **Endurance (Damage Reduction):** Flat and percentage physical/all-element mitigation applied prior to armor math.
5. **Armor Penetration:** Offensive vector scaling through boss mitigation; frequently paired with extreme Unique tradeoffs (e.g., converting ES & Mana into Armor Pen while disabling Life Regen).

---

## 3. Act-by-Act Player Access Map (Campaign → Endgame)

Vanilla Terraria drops (outside health, mana, coins, and potions) are vaporized by `AtlasLootFilter`, ensuring progression stays strictly inside Warped Atlas's tiered item and orb economy.

| Progression Band | Acts / Stage | Gear & Base Access | Crafting & Tree Access | Expected Build State |
| :--- | :--- | :--- | :--- | :--- |
| **Early Campaign** | **Acts 1–2** *(Mictlán → Tepeyollotl)* | Tier 1–2 base weapons/armor; starter Set pieces; early Act Apex Uniques | Core starting tree branches; basic Orbs (Alteration, Alchemy); initial weapon XP | Establishing primary archetype skill loop and first defensive layer (Life, ES, or Evasion) |
| **Mid Campaign** | **Acts 3–5** *(Ehecatl → High Priest → Itztli)* | Tier 3–5 bases; upgraded Set Armor tiers; Act 4 Triad & Act 5 elemental Uniques | First major **Keystone** paths (e.g., *King of the Hill*); Chaos Orbs, Regal Orbs, Targeted Essences; early Blood-Brazier Tonalli unlocks | Dual-wielding online for Barbarian; Impale rupture loops for Amazon; multi-element/Spirit Ward defense required for Itztli |
| **Late Campaign** | **Acts 6–8** *(Molten Rancor → Ollin → Twin Lords)* | Tier 6–8 bases; late-campaign Set bonuses; Ollin weapon-master & Xibalba finale Uniques | Deep Notable clusters; weapon micro-tree tempering at Blood-Forge; Exalted/Divine Orbs | Full dual-layer defense (e.g., ES + Spirit Ward or Endurance + Evasion); single-target DPS check for Twin Lords' Soul Absorption |
| **Post-Act 8 Endgame** | **Page 9 Pillars** *(Maps, Colosseum, Temple, Boss Rush)* | High `iLvl` bases, Activity-exclusive Sets (`EndgameLootCatalogue.cs`), Tradeoff Uniques | **Itemized Ascendancy Jewels** socketed into tree; full Blood-Forge Tempering & Obsidian Smith tier; Tonalpohualli map modifiers | Specialized Ascendancy endgame builds calibrated against 25-rank Colosseum, infinite Temple scaling, and Apex Boss Rush |

---

## 4. Viable Build Archetypes from the ~800-Node Passive Tree & Gear

The Cartesian passive tree (`PassiveTreeRegistry`, ~800 nodes using Cardinal & Diagonal templates) supports distinct build vectors through **Keystones**, **Weapon Clusters**, **Set Bonuses**, and **Tradeoff Uniques**:

- **Dual-Wield Mighty Barbarian (`[Implemented]`):** Paths to *King of the Hill* to unlock the Mighty Off-Hand slot and alternating swing engine (`AtlasMightyWeapon` + `MightyWeaponSwingProjectile`). Scales base damage, AoE, attack speed, and on-hit Tonalli generation through embedded weapon micro-trees.
- **Impale-Rupture Amazon (`[In Progress]`):** Combines spear/javelin clusters with high attack/projectile rate and Flat Evasion (targeting 75% cap), stacking Impale charges before triggering burst ruptures—ideal for interrupting Act 4's Blood-Sun Ritual and bursting one Xibalba Twin.
- **Shapeshift / Hybrid Druid (`[In Progress]`):** Pairs Shapeshifting Relics with transformation Set bonuses and nature/minion nodes, leveraging Spirit Ward to survive caster-heavy arenas (Itztli, Vucub-Came).
- **Tradeoff Unique Glass-Cannon / Conversion Builds (`[Implemented Framework]`):** Built around `AtlasUniqueItem` extremes—such as halving Max Life for Evasion + retaliatory bolts, or converting ES & Mana into Armor Penetration at the cost of zero Life Regen.
- **Ascendancy-Socketed Builds (`[2.0 Suggestion]`):** Socketing Itemized Ascendancy Jewels into dedicated passive tree sockets unlocks transformative sub-class clusters (e.g., dedicated dual-wield fury, impale mastery, or Nahual spirit-shift paths) without hard-locking players at character creation.

---

## 5. Balance Lab Calibration & Audit Workflow

Warped Atlas's standalone **.NET 8 Balance Lab** (`WarpedAtlas.BalanceLab`, backed by DuckDB) prevents balance drift across 800 nodes and 8 Acts:

1. **In-Game Telemetry Export:** Export weapon stats, item schemas, player DPS, hit frequencies, defense math, and mob TTK to structured JSON/CSV.
2. **Monte Carlo Simulation Passes:** Run automated simulations across thousands of passive-node and gear combinations per Act band.
3. **Outlier & Curve Checks:** Flag broken DPS spikes (especially newly added alternating dual-wield Mighty Weapon combos), dead passive clusters, and Act boss TTK anomalies before manual playtesting.

---

## 6. Balance Priorities & Suggestions for 2.0

- **Immediate Post-Dual-Wield Audit `[In Progress]`:** Run a Balance Lab pass on *King of the Hill* alternating swing speed + weapon micro-tree multipliers so dual-wield Barbarian does not trivialize Acts 4–8 relative to Amazon and Druid.
- **Act-Band Gear Audit `[2.0 Suggestion]`:** Verify that every one of the 8 archetypes has at least one viable Set Armor path and build-defining Unique drop across Early (1–2), Mid (3–5), and Late (6–8) campaign bands.
- **Ascendancy Power Budget `[2.0 Suggestion]`:** Reserve ~20–30% of endgame build power for Itemized Ascendancy Jewels so campaign balance stays intact while Page 9 Endgame Pillars feel meaningfully distinct.
