# Walden hermetic map stubs

Empty sealed ~71×71 grids (~5041 tiles) for the siege overhaul planetary maps:

| Map file | gameMap id | Lore body |
| --- | --- | --- |
| `val18e_hermetic.yml` | `DHWaldenVal18E` | VAL-18-E |
| `val7b_hermetic.yml` | `DHWaldenVal7B` | VAL-7-B |
| `val242f_hermetic.yml` | `DHWaldenVal242F` | VAL-24-2f |

Regenerate:

```bash
python3 Tools/_DarkestHour/planet_map/walden_hermetic_build.py
```

Not in `DHAssaultMapPool` — open in the map editor and replace contents. Perimeter uses `RMCWallHybrisaHull` with a south-edge `DHAirlockRMCColony` gap.

Mapping pack (walls / tiles / doors / access): see `Resources/Prototypes/_DarkestHour/Mapping/README.md`.
