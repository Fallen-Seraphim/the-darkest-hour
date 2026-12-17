# Siege / CMU / RMC mapping pack

Content for hermetic planetary (~5k) and carrier maps. Prefer in-repo `_RMC14` and `_CMU14` assets; this PR wires faction access + doors and documents what was already placeable.

## Newly wired (this PR)

### Access levels

| Faction | Levels | Groups |
| --- | --- | --- |
| Empire (ИМП) | `DHImperial`, `DHImperialCommand`*, `DHImperialSupply`*, `DHImperialCarrier`, `DHImperialTransport` | `DHImperialAccess`, `DHImperialCommandAccess` |
| Republic (КРА) | `DHRepublic`*, `DHRepublicCommand`*, `DHRepublicSupply`*, `DHRepublicCarrier`, `DHRepublicTransport` | `DHRepublicAccess`, `DHRepublicCommandAccess` |
| ONC / EK | `DHExpeditionCorps`*, `DHExpeditionCorpsCommand`*, `DHExpeditionCorpsSupply`, `DHExpeditionCorpsCarrier`, `DHExpeditionCorpsTransport` | `DHExpeditionCorpsAccess`, `DHExpeditionCorpsCommandAccess` |

\* Already existed; kept and extended.

Jobs: Imperial Marines/Carrier get `DHImperial` (+ `DHImperialCarrier` on carrier crew). EK pilot/QM/command get carrier/supply/transport as appropriate.

### Doors / airlocks (place these)

**Standard (vanilla parents + DH boards)** — `Assault/imperial_access.yml`, `Republic/access.yml`, `ExpeditionCorps/access.yml`:

- Imperial: `DHAirlockImperial{,Glass,Locked,GlassLocked}`, `DHAirlockImperialCommand{,Glass}Locked`, `DHAirlockImperialSupplyLocked`, `DHAirlockImperialCarrier{,Glass}Locked`, `DHAirlockImperialTransport{,Glass}Locked`
- Republic: existing `DHAirlockRepublic*` + new Supply/Carrier/Transport locked shuttle variants
- ONC: `DHAirlockExpeditionCorps{,Glass,Locked,GlassLocked}`, Command/Supply/Carrier/Transport locked variants

**RMC sprites + sounds** (`Structures/Doors/rmc_airlocks.yml`, audio `/Audio/_RMC14/Machines/`):

- Existing: `DHAirlockRMCColony*`, `Engineering*`, `CargoGlass`, `Security*`, `Republic*` (+ Locked/Command)
- New Empire: `DHAirlockRMCImperial{,Glass,Locked,GlassLocked,CommandLocked}`, Supply/Carrier/Transport locked
- New ONC: `DHAirlockRMCExpeditionCorps{,Glass,Locked,GlassLocked,CommandLocked}`, Supply/Carrier/Transport locked
- New Republic RMC: Supply/Carrier/Transport locked

Door electronics: `DHDoorElectronicsImperial*`, `DHDoorElectronicsExpeditionCorps*`, `DHDoorElectronicsRepublic{Supply,Carrier,Transport}`

## Already present (no new port required)

### `_RMC14` prototypes (auto-loaded)

Root: `Resources/Prototypes/_RMC14/` (~84 YAML, 1000+ entity IDs).

| Category | Examples |
| --- | --- |
| Walls | `RMCWallHybrisa`, `Reinforced`, `Hull`, Medical/Engi/Office/SpacePort/Research variants, `RMCWallHybrisaRock*`, `RMCWallEngineer` |
| Windows | Hybrisa window set |
| Tiles | `RMCFloorAsphalt*`, cement, Hybrisa color/wood sets, `RMCPlanet*` |
| Furniture | `CMChair*`, `RMCSofa*`, beds, benches, tables, sinks, toilets, planters, memorials, water coolers, … |
| Props / flora / storage / lighting / fences / signs / decals | under `Entities/Structures/` and `Decals/` |
| ID dogtags | `CMIDCardStandardDogtag`, `RMCInformationDogtag`, … |

Textures: `Resources/Textures/_RMC14/`. Port tooling: `Tools/_DarkestHour/rmc_port/`.

### `_CMU14` assets (already used by DH entities)

No separate `_CMU14` prototype tree — sprites/audio only. Already wired:

- Z ladders / hatches / manholes: `DHZUniversalLadder*`, `DHZUniversalHatchDown`, `DHZUniversalManhole*` (`Levels/zlevels.yml` → `_CMU14/Structures/{ladders,hatches}.rsi`)
- Midway / Mohawk dropship turf: `Shuttles/Midway/*` → `_CMU14/Dropships/Mohawk/...`
- Radio / clothing / weapons audio under `_CMU14`

### Walden stubs

`Resources/Maps/_DarkestHour/Walden/` + gameMaps `DHWaldenVal18E` / `DHWaldenVal7B` / `DHWaldenVal242F` — empty hermetic boxes only.
