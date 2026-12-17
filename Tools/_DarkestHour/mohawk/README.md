# Перенос «Мохока» (CMU Omaha) из CMU-14

В RuCM класс **Mohawk** включает два основных корпуса: **Midway** (уже в DH) и **Omaha**.
В DH второй корпус называется **Mohawk** (выбор Mohawk vs Midway по плану осады).

Источник: `Content.CMU/Resources/Maps/CMU14/Dropships/Mohawk/omaha.yml` (+ `_lower` / `_upper`),
прототипы `.../Prototypes/CMU14/Vehicles/Dropships/Mohawk/`.

```bash
# Нужен чекаут RuCM с картами/прототипами/текстурами Mohawk:
python3 Tools/_DarkestHour/mohawk/port.py /path/to/RussianCM
```

Пишет:

- `Resources/Prototypes/_DarkestHour/Shuttles/Mohawk/` — base / parts / tiles / decks
- `Resources/Maps/_DarkestHour/Shuttles/mohawk.yml` (+ `_underside` / `_roof`)
- текстуры `Resources/Textures/_CMU14/Dropships/Mohawk/{turf,obj/...}/omaha/`
- `Tools/_DarkestHour/mohawk/footprint.json` и превью кабины

Консоль выбора: `DHComputerDropshipPick` (меняет `DHDropshipHangar.map` и перезагружает челнок в ангаре).
