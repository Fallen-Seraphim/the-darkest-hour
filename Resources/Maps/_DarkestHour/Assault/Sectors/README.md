# Siege planet sectors (ops zone 3×3)

Playable sector maps for the multi-sector Siege planet. Every **surface** is chunk-aligned **256×256**.
Military Base sits at ops-cell center `(1,1)`. Tunnel/road graph is **sparse** (not every border).

Generators:

```bash
python3 Tools/_DarkestHour/planet_map/military_base_sector_build.py
python3 Tools/_DarkestHour/planet_map/spaceport_build.py
python3 Tools/_DarkestHour/planet_map/remaining_sectors_build.py
python3 Tools/_DarkestHour/planet_map/remaining_sectors_build.py --only Mountains --preview /tmp/sectors
python3 Tools/_DarkestHour/planet_map/ops_zone_overview.py --out /tmp/ops-zone
```

Shared helpers: `Tools/_DarkestHour/planet_map/sector_common.py`  
Prototypes: `Resources/Prototypes/_DarkestHour/Assault/Sectors/{military_base,spaceport,remaining_sectors,_shared}.yml`  
(`dhPlanetSector` + `gameMap` + station + warp/sector markers; **not** added to `DHAssaultMapPool` — sector graph wires load.)

## Locked ops grid (0…2)

```
(0,2) Mountains  | (1,2) FoothillsPko | (2,2) DesertRls
(0,1) Forest     | (1,1) MilitaryBase | (2,1) Spaceport
(0,0) OilRig     | (1,0) CoastDam     | (2,0) FieldVillage
```

## Z levels (canonical)

| Sector | Ops cell | Z count | Z indices | Notes |
| --- | --- | ---: | --- | --- |
| Mountains | (0,2) | 5 | −2…+2 | trails only; caves + observation |
| FoothillsPko | (1,2) | 3 | −1…+1 | bunker / battery / deck |
| DesertRls | (2,2) | 2 | 0…+1 | RLS + upper deck |
| Forest | (0,1) | 1+2 | 0; mine −1/−2 | **no roads**; abandoned mine |
| MilitaryBase | (1,1) | 4 | −2…+1 | hub |
| Spaceport | (2,1) | 5 | −1…+3 | fuel … tower cupola |
| OilRig | (0,0) | 4 | −1…+2 | plant / deck / bridge / helideck |
| CoastDam | (1,0) | 1 | 0 | coast + dam |
| FieldVillage | (2,0) | 3 | 0…+2 | country roads; roofs always |

## Map paths

| Sector id | Z | Path |
| --- | --- | --- |
| OilRig | 0 | `/Maps/_DarkestHour/Assault/Sectors/OilRig/oil_rig.yml` |
| OilRig | −1 | `/Maps/_DarkestHour/Assault/Sectors/OilRig/oil_rig_m1.yml` |
| OilRig | +1 | `/Maps/_DarkestHour/Assault/Sectors/OilRig/oil_rig_p1.yml` |
| OilRig | +2 | `/Maps/_DarkestHour/Assault/Sectors/OilRig/oil_rig_p2.yml` |
| CoastDam | 0 | `/Maps/_DarkestHour/Assault/Sectors/CoastDam/coast_dam.yml` |
| FieldVillage | 0 | `/Maps/_DarkestHour/Assault/Sectors/FieldVillage/field_village.yml` |
| FieldVillage | +1 | `/Maps/_DarkestHour/Assault/Sectors/FieldVillage/field_village_p1.yml` |
| FieldVillage | +2 | `/Maps/_DarkestHour/Assault/Sectors/FieldVillage/field_village_p2.yml` |
| Forest | 0 | `/Maps/_DarkestHour/Assault/Sectors/Forest/forest.yml` |
| Forest | −1 | `/Maps/_DarkestHour/Assault/Sectors/Forest/forest_m1.yml` |
| Forest | −2 | `/Maps/_DarkestHour/Assault/Sectors/Forest/forest_m2.yml` |
| DesertRls | 0 | `/Maps/_DarkestHour/Assault/Sectors/DesertRls/desert_rls.yml` |
| DesertRls | +1 | `/Maps/_DarkestHour/Assault/Sectors/DesertRls/desert_rls_p1.yml` |
| FoothillsPko | 0 | `/Maps/_DarkestHour/Assault/Sectors/FoothillsPko/foothills_pko.yml` |
| FoothillsPko | −1 | `/Maps/_DarkestHour/Assault/Sectors/FoothillsPko/foothills_pko_m1.yml` |
| FoothillsPko | +1 | `/Maps/_DarkestHour/Assault/Sectors/FoothillsPko/foothills_pko_p1.yml` |
| Mountains | 0 | `/Maps/_DarkestHour/Assault/Sectors/Mountains/mountains.yml` |
| Mountains | −2 | `/Maps/_DarkestHour/Assault/Sectors/Mountains/mountains_m2.yml` |
| Mountains | −1 | `/Maps/_DarkestHour/Assault/Sectors/Mountains/mountains_m1.yml` |
| Mountains | +1 | `/Maps/_DarkestHour/Assault/Sectors/Mountains/mountains_p1.yml` |
| Mountains | +2 | `/Maps/_DarkestHour/Assault/Sectors/Mountains/mountains_p2.yml` |
| MilitaryBase | 0… | `/Maps/_DarkestHour/Assault/Sectors/MilitaryBase/military_base*.yml` |
| Spaceport | 0… | `/Maps/_DarkestHour/Assault/Sectors/spaceport*.yml` (+ `spaceport_p3.yml`) |

## Neighbors (sparse 10-tile tunnel mouths)

| Sector | Edges → neighbors |
| --- | --- |
| OilRig | E CoastDam, N Forest |
| CoastDam | W OilRig, E FieldVillage, N MilitaryBase |
| FieldVillage | W CoastDam, N Spaceport |
| Forest | E MilitaryBase, N Mountains, S OilRig |
| MilitaryBase | S CoastDam, W Forest, E Spaceport, N FoothillsPko |
| Spaceport | W MilitaryBase, S FieldVillage, N DesertRls |
| DesertRls | W FoothillsPko, S Spaceport |
| FoothillsPko | S MilitaryBase, E DesertRls, W Mountains |
| Mountains | E FoothillsPko, S Forest |

Markers: `DHSectorTunnelStub` / `DHSectorTunnelConnector` with MetaData `tunnel:<Sector>:<Neighbor>:<Edge>:10[:approach]`.

## Contents (short)

- **OilRig** — platform/tanker **ЗП-2**, under-plant −1, bridge +1, helideck +2  
- **CoastDam** — water + dam crest (КП Dam), coastal outpost, LZ  
- **FieldVillage** — fields, country roads, village roofs +1/+2  
- **Forest** — no roads; abandoned outpost + mine −1/−2 (RuCM clutter)  
- **DesertRls** — RLS post (КП Radar), live `DHCommsRelayRepublic`, mast pad, +1 deck  
- **FoothillsPko** — PKO battery (КП AntiOrbital), ammo bunker −1, observation +1  
- **Mountains** — mountain trails only, **ЗП-1** plateau, observation +1/+2, caves −1/−2  
- **MilitaryBase** — Republic hub, bunker −1, vault −2, towers +1  
- **Spaceport** — **ЗП-3** apron, fuel −1, mezzanine +1, tower +2, cupola +3  

## Map editor

Load a surface YAML under `Resources/Maps/_DarkestHour/Assault/Sectors/<Folder>/`, then `dhzload` other Z grids as for Military Base / Terminus. Keep tunnel corridors **10 tiles** wide. Prefer plain `savemap` for all Z (project prefs).
