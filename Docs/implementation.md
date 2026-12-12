# The Leviathan — Implementation and Testing

## Project Overview

The Leviathan is a local incremental game prototype developed for GAM 3.0–3.3.

The player gathers resources, builds a breathable dome, repairs a workshop, unlocks robotic mining, and purchases upgrades.

- Unity version: 6000.6.7f1
- Platform: Windows PC
- Main scene: LeviathanPrototype
- Resources: Biomass, Ore, Energy

The prototype combines resource management, active and passive production, persistent progression, local JSON analytics, and an A/B experiment.

No backend, network connection, or PostgreSQL integration is required.

## Core Gameplay and Economy

### Resource Sources

| Resource | Active source | Automated source |
|---|---|---|
| Biomass | Clicking parasites | Biomass collector robot |
| Ore | Clicking the scrap pile after dome construction | Robotic mining |
| Energy | Clicking the energy source after dome construction | Workshop production |

Active and automated sources are visually represented by 3D objects in the game world. These source objects dynamically evolve as the player progresses, replacing their 3D models to reflect upgrades.

Resource balances are displayed in the UI.

Purchases check affordability before deducting resources. Unaffordable purchases do not change resource balances or progression.

### Progression Milestones

| Milestone | Requirements | Effect |
|---|---|---|
| Breathable dome | 10 Biomass | Enables access to the next progression stage and manual Ore and Energy collection |
| Workshop repair | Dome built, 5 Ore, 5 Energy | Starts automatic Energy production and unlocks the mining activation action |
| Robotic mining | Workshop repaired, 5 Ore, 5 Energy | Starts automatic Ore production |

The corresponding milestone identifiers are:

- `breathable_dome`
- `workshop_repaired`
- `robotic_mining_started`

Loading an existing save restores these states without recording them as newly completed milestones.

### Building Visual Evolution
- The game features visual upgrades for resource sources and robots. The 3D models swap automatically when reaching specific levels:
- Energy Source: Barrel (Level 1) → Generator (Level 2) → Organism/Mechanism hybrid (Level 3).
- Ore Source: Initial ship wreckage → Mining shaft when robotic mining is activated → Machine at mining level 10 → Advanced machine at mining level 20.
- Biomass Collector: Base model (Level 1) → Additional visual parts (Level 2) → Further cumulative parts (Level 3).

### Biomass Collector

The collector costs 10 Biomass.

It searches for available parasites, flies to them, collects them, returns to its spawn position after reaching its collection capacity, and recharges.

Biomass is credited immediately when a parasite is collected. Returning to base does not award the same resources again.

| Collector level | Parasites per trip | Upgrade cost |
|---|---:|---:|
| 1 | 5 | Initial purchase: 10 Biomass |
| 2 | 10 | 20 Biomass |
| 3 | 15 | 40 Biomass |

Visual parts are added cumulatively when the collector is upgraded. Its saved level determines both its capacity and visible upgrade parts after loading.

Parasites initially spawn and respawn within a configurable circle centred on the dome area. Assigned obstacle colliders, including the Ore and Energy sources, exclude positions within their horizontal bounds plus a safety margin.

If no valid spawn position is found, the parasite remains hidden and retries.

### Biomass Implant

The implant is a one-time purchase costing 5 Biomass.

It increases the amount awarded per parasite collection from 1 to 2 Biomass. In the implemented prototype, this applies to both manual and automated collection.

The purchase cannot be repeated after it has been completed.

### Robotic Mining

Mining starts at level 1 with a base production of 2 Ore per second.

At level `L`:

```text
Ore production = 2 + (L - 1)
```

Each upgrade increases production by 1 Ore per second.

The next upgrade cost is:

```text
Upgrade cost = ceil(20 × multiplier^(L - 1))
```

The multiplier is selected by the player's A/B group.

Mining has a maximum level of 100.

Robotic mining is visually represented by a Mining Hauler robot. When mining is activated, a mining shaft spawns (replacing the initial ship wreckage model), and the hauler travels between a base point and the shaft. The robot waits at the shaft for a set duration, returns to the base, and carries a visible cargo model during the return trip.

Note: The robot's movement is purely cosmetic. Ore production continues to be calculated by the automated game-time timers described in the Production Timing section.

### Energy Production

Repairing the workshop enables automatic production at 1 Energy per second.

| Energy level | Production | Upgrade cost |
|---|---:|---:|
| 1 | 1 Energy/s | Unlocked by workshop repair |
| 2 | 2 Energy/s | 20 Ore |
| 3 | 3 Energy/s | 40 Ore |

No further Energy upgrades are available after level 3.

### Production Timing

Automated Ore and Energy production use game-time timers. Whole-second production is added to the relevant balance, while fractional timer remainders are retained.

Production and robot movement pause when the game is paused.

Offline production is not implemented.

## User Interface and Feedback

The quest panel contains progression actions and upgrade purchases.

The interface provides:

- Current resource balances.
- Purchase and upgrade actions.
- Short descriptions of upgrade costs and effects.
- Completion or purchase status where implemented.
- Disabled purchase buttons when requirements are not met, except where failed attempts are intentionally supported.

The dome action remains clickable before construction so that both successful and unsuccessful construction attempts can be recorded.

A separate pointer handler on the mining upgrade button detects attempts made with insufficient Ore. Such attempts display:

```text
Need X more Ore
Cost: Y Ore
```

The message is shown temporarily before the normal mining upgrade description returns.

Quest guidance points to the resource currently needed for the selected supported quest. Guidance updates independently of workshop repair.

## Persistent Progression

Gameplay progression is stored locally using Unity PlayerPrefs.

Saved data includes:

- Biomass, Ore, and Energy balances.
- Dome construction state.
- Workshop repair state.
- Mining activation state and level.
- Biomass collector purchase state and level.
- Implant purchase state.
- Energy upgrade level.
- Ore and Energy production timer remainders.

When a save is loaded, the game restores production settings, robot availability, collector upgrade visuals, and UI state.

The collector is recreated from its prefab using its saved level. The previous collector instance is disabled and removed before replacement.

Loading a save does not record new purchase or milestone events.

## Player Identification and A/B Assignment

A stable player identifier is generated for a new profile and stored locally.

The implemented experiment identifier is:

```text
mining_upgrade_cost_v1
```

A player's experiment assignment is generated using SHA-256 with the experiment identifier and stable Player ID. The first bit determines Group A or Group B.

The assignment is persisted and reused in later sessions. It is not randomized on every launch.

In this implementation, assignment occurs during profile initialization, before mining is unlocked.

### Runtime Configuration

| Parameter | Group A | Group B |
|---|---:|---:|
| Mining upgrade cost multiplier | 1.25 | 1.15 |
| Initial mining production | 2 Ore/s | 2 Ore/s |
| Production increase per level | +1 Ore/s | +1 Ore/s |
| First mining upgrade cost | 20 Ore | 20 Ore |
| Maximum mining level | 100 | 100 |

For example, the level 2 → 3 upgrade costs:

- Group A: 25 Ore.
- Group B: 23 Ore.

The assigned multiplier is used by the actual purchase calculation and the displayed mining upgrade price.

### Experiment Metrics

The primary metric is the percentage of first-time mining activators who purchase the level 2 → 3 upgrade during their activation session.

The secondary metric is the percentage who reach mining level 10 during that same session.

The design's pilot decision rule considers adopting Group B if:

- Its primary conversion rate is at least 5 percentage points higher.
- Its mining level 10 rate is no more than 10 percentage points higher.

These are evaluation criteria, not demonstrated results. Development test sessions do not provide a sufficient independent player sample to conclude that either variant is better.

## Local Analytics

AnalyticsManager constructs events from actual gameplay and profile operations.

Events are serialized with JsonUtility and appended to a JSONL file. Each line contains one JSON object.

The file is stored at:

```text
Application.persistentDataPath/analytics.jsonl
```

On the development computer, the location is:

```text
C:\Users\voven\AppData\LocalLow\DefaultCompany\Leviathan\analytics.jsonl
```

### Common Event Properties

Events include:

- `event_name`
- `player_id`
- `session_id`
- `timestamp`
- `experiment_id`
- `experiment_group`

Timestamps use UTC ISO 8601 format. Each game session receives a new Session ID, while Player ID and experiment assignment persist.

Event-specific properties use a flat JSON structure. Because events share one serializable class, unrelated properties may contain empty strings or zero values.

### Implemented Events

| Event | Trigger |
|---|---|
| `player_created` | A new player profile is initialized |
| `experiment_started` | A new experiment assignment is established |
| `session_started` | A game session starts |
| `currency_earned` | Aggregated resource earnings are written |
| `upgrade_purchased` | A purchase succeeds |
| `milestone_completed` | A progression milestone is completed |
| `dome_build_attempted` | A dome construction attempt is accepted or rejected |
| `mining_activated` | Robotic mining becomes operational through gameplay |
| `mining_upgrade_blocked` | A mining upgrade attempt is rejected due to insufficient Ore |
| `session_ended` | The application session closes normally |

A normal session end flushes remaining earnings before recording `session_ended`. Crashes or forced termination may leave a session without an end event.

### Earnings Aggregation

Resource earnings are aggregated over a nominal 10-second interval, grouped by currency and source.

Sources include:

- `active_clicking`
- `biomass_collector`
- `robotic_mining`
- `workshop_production`

Each earnings event records the currency, total amount, source, and aggregation interval.

Pending earnings are also flushed at relevant purchases, dome attempts, application pause, and normal session end. Consequently, some intervals are shorter than 10 seconds.

Analytics intervals use real elapsed time. Production uses game time, so pauses can reduce the amount earned during a real-time interval.

### Purchase Identifiers

| Purchase | `upgrade_id` |
|---|---|
| Collector unlock | `biomass_collector_unlock` |
| Collector capacity | `biomass_collector_capacity` |
| Implant | `biomass_implant` |
| Mining production | `ore_production` |
| Energy production | `energy_production` |

Upgrade events record their cost, currency, source identifier, and old and new levels where applicable.

## Funnel Integration

### First Session → Dome

1. A newly created player starts their first session.
2. The player earns Biomass.
3. The player attempts dome construction.
4. The player completes `breathable_dome`.

The construction attempt is recorded before the completion milestone. Pending earnings are flushed before the attempt to preserve event order.

### Mining Activation → Second Upgrade

1. The player first activates robotic mining.
2. The player receives automated Ore from `robotic_mining`.
3. The player purchases mining level 1 → 2.
4. The player purchases mining level 2 → 3.

Pending earnings are flushed before upgrade purchases so that automated income is recorded before the corresponding purchase.

For analysis, use each player's first activation session, require steps in order, and count each player once per step.

Final KPI rates include only sessions with `session_ended`.

Both funnel sequences have been demonstrated in development testing.

## Development Debug Controls

Debug controls are accessed through component context menus in the Unity Editor.

### Reset Gameplay

Stop Play Mode, select Canvas, and open the ResourceManager component menu:

```text
Debug → Reset gameplay progress
```

This removes saved gameplay progression, including resource balances and upgrade levels.

It preserves Player ID, experiment assignment, and the analytics file.

### Reset Profile and Test A/B Variants

Use the ExperimentManager component context menu to:

- Reset the player profile and assignment for a new-player test.
- Reset the experiment assignment.
- Force Group A or Group B for the next launch.
- Inspect the assigned group and whether it is new or loaded.

Stop Play Mode before changing saved test configuration, then restart the game.

Resetting an assignment with the same stable ID may reproduce the same group because assignment is deterministic. Use the force-group controls to test both variants.

For a clean new-player test, reset both gameplay progression and the player profile.

These controls are development tools, not normal player-facing features.

### Inspect Analytics

AnalyticsManager provides component context-menu actions to print recorded events and the analytics file path.

The JSONL file can also be opened directly outside Unity.

Gameplay resets do not erase the file. Repeated development runs can therefore contain multiple progression restarts for the same Player ID. Such runs must not be treated as independent new players.

## Verification

The following functionality was verified during development:

- Manual and automated resource earnings.
- Dome construction, workshop repair, and mining activation.
- Mining upgrades and their Group A price progression.
- Collector purchases and both capacity upgrades.
- Implant purchase events.
- Both Energy upgrades and 3 Energy/s production.
- Gameplay restoration through Save → Load.
- Restoration of collector level and visual parts.
- Separation of active and automated earnings.
- Both funnel sequences.
- JSON serialization and completed-session events.
- Parasite spawning outside assigned resource-source obstacle areas.
- Persistence after stopping and restarting Play Mode or closing and reopening the game: resource balances, progression, upgrade levels, and collector visuals restore correctly.

### Restart Test Procedure

1. Save a progressed game.
2. Close the game completely.
3. Restart it.
4. Confirm restored balances, milestones, upgrades, and collector visuals.
5. Confirm the same Player ID and experiment group.
6. Confirm that loading does not create new purchase or milestone events.

### A/B Reproduction Check

1. Select Group A using the development controls.
2. Reset gameplay and restart.
3. Activate mining and reach level 2.
4. Confirm that the next upgrade costs 25 Ore.
5. Repeat with Group B.
6. Confirm that the same upgrade costs 23 Ore.
7. Restart without resetting the assignment and confirm that the group persists.

## Deviations from GAM 3.1 and GAM 3.2

### Simplified Energy System

The original concept included a biological organism developed using Biomass, with both passive Energy output and active Energy clicks.

The prototype uses workshop-based passive Energy production and a separate manually clickable Energy source. This reduces implementation scope while retaining active and passive resource generation.

### Enhanced 3D Visual Progression
The prototype implements visual model changes for resource sources and robots as progression advances.
The mining hauler's movement and cargo are cosmetic: Ore production is calculated independently by ResourceManager timers.
The biomass collector actively searches for and collects parasites. Its travel, attack, capacity, and recharge cycle affect Biomass income.

Visual model changes do not modify the mining upgrade cost formulas or A/B configuration.

### Deferred Concept Features

Extraction-driven tremors, newly revealed deposits, organism growth, and the seismic scanner are not implemented.

These features belong to the broader design scope. The prototype focuses on the required resource loop, automation, upgrades, milestones, persistence, and experiment.

### Shorter Progression

The original design described a longer progression with target milestones extending to approximately 28 minutes.

The prototype uses a shorter sequence suitable for demonstrating its functional systems. Original milestone timings are design targets, not verified prototype timings.

### Additional Upgrade Balance

Collector capacity upgrades use fixed costs of 20 and 40 Biomass and capacities of 5, 10, and 15 parasites per trip.

Energy upgrades use fixed costs of 20 and 40 Ore and production rates of 1, 2, and 3 Energy per second.

These values extend the simplified prototype balance. The mining cost-growth experiment remains unchanged.

### Simulation versus Gameplay

The spreadsheet simulation models mining in isolation:

- Starts at level 1 with zero Ore.
- Produces resources once per second.
- Automatically purchases at most one affordable upgrade per tick.
- Applies the increased production from the next tick.
- Excludes manual income and competing resource sinks.

The game uses manual purchase actions, allows active income, and includes other purchases competing for resources.

The simulated 30-minute outcomes are model results, not guaranteed gameplay outcomes.

### Experiment Identifier and Assignment Timing

The analytics design uses:

```text
mining_upgrade_cost_growth_v1
```

The implementation uses:

```text
mining_upgrade_cost_v1
```

The implemented identifier is retained for consistency with existing development records.

Assignment occurs at profile initialization rather than first mining activation. The assigned configuration is therefore available before prices are displayed or purchases are processed.

### Analytics Schema

The original design uses common fields and a nested `Params` object. The prototype uses a flat JSON structure.

Equivalent properties are mapped as follows:

| Design property | Implementation |
|---|---|
| `EventName` | `event_name` |
| `PlayerID` | `player_id` |
| `SessionID` | `session_id` |
| `EventDate` | `timestamp` |
| `resource_id` | `currency_type` |
| `variant` | `experiment_group` |
| `starting_level` | `level` on `mining_activated` |
| `missing_resources.biomass` | `missing_biomass` |
| `current_level` | `level` on `mining_upgrade_blocked` |
| `target_level` | Derived as `level + 1` |
| `upgrade_cost` | `cost` |
| `available_ore` | `balance` |

App ID, operating system, game version, and a separate cost-multiplier property are not currently serialized.

The cost multiplier is defined by the recorded experiment group: A uses 1.25 and B uses 1.15.

The mining upgrade button uses a separate pointer handler for rejected attempts while the purchase action itself remains unavailable when unaffordable.

### Reset Semantics

A gameplay reset preserves the player profile. It can therefore produce repeated activation events across development runs for the same Player ID.

Funnel analysis uses the first activation. Clean new-player demonstrations require a profile reset as well as a gameplay reset.