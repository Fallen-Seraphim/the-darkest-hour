#!/usr/bin/env python3
"""Port CMU/RuCM human body parts.rsi into DH (marine base appearance).

Keeps DH eyelid-* states for EyeBlinking. Source: RussianCM
Resources/Textures/Mobs/Species/Human/parts.rsi (cmss13 r_human).

Usage (repo root):
  python3 Tools/_DarkestHour/human_sprites/port_cmu_parts.py [path/to/RussianCM]
"""
from __future__ import annotations

import json
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
DST = ROOT / "Resources/Textures/Mobs/Species/Human/parts.rsi"
PARTS = [
    "full.png", "head_f.png", "head_m.png",
    "l_arm.png", "l_foot.png", "l_hand.png", "l_leg.png",
    "r_arm.png", "r_foot.png", "r_hand.png", "r_leg.png",
    "torso_f.png", "torso_m.png",
]
COPYRIGHT = (
    "Body parts from cmss13 via RussianCM/CMU "
    "(https://github.com/cmss13-devs/cmss13/blob/36e026fb4be5f449340e35f79edff5e952092918/"
    "icons/mob/humans/species/r_human.dmi), modified by Orion; ported to The Darkest Hour. "
    "eyelid* by qrwas (GitHub), retained from prior SS14 human parts."
)


def main() -> int:
    src_root = Path(sys.argv[1] if len(sys.argv) > 1 else "/tmp/russiancm-sparse/RussianCM")
    src = src_root / "Resources/Textures/Mobs/Species/Human/parts.rsi"
    if not src.is_dir():
        print(f"missing source RSI: {src}", file=sys.stderr)
        return 1
    DST.mkdir(parents=True, exist_ok=True)
    for name in PARTS:
        shutil.copy2(src / name, DST / name)
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": COPYRIGHT,
        "size": {"x": 32, "y": 32},
        "states": (
            [{"name": "full"}]
            + [{"name": n, "directions": 4} for n in [
                "head_f", "head_m", "l_arm", "l_foot", "l_hand", "l_leg",
                "r_arm", "r_foot", "r_hand", "r_leg", "torso_f", "torso_m",
                "eyelid-left", "eyelid-right",
            ]]
        ),
    }
    (DST / "meta.json").write_text(json.dumps(meta, indent=4) + "\n", encoding="utf-8")
    print(f"ported {len(PARTS)} body states from {src} -> {DST} (eyelids kept)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
