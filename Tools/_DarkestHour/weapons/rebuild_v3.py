"""Rebuild faction gun RSI states from V3 drawings (splice into existing RSIs; keep attachment overlays).

Run from repo root:
  python3 Tools/_DarkestHour/weapons/rebuild_v3.py
"""
import json
import os
import shutil
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import build  # noqa: E402
import guns_factions as gf  # noqa: E402 — registers ONC/RMP into build.GUNS

ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
GUNS_DIR = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Objects/Weapons/Guns')
GUN_STATES = {'icon', 'base', 'bolt-open', 'mag-0'}

# Imp + Rep primaries + ONC Prodigy + rails
IDS = [
    'ir17', 'ir17r', 'img17l', 'img17t', 'imp17', 'imsh17', 'impsh17p',
    'rar_m11_1', 'rar_m11r', 'rar_m11_2', 'rar_m11_3',
    'ramg_m14_1', 'ramg_m14_2', 'raptor_m12_16', 'rmar_as_m15_18',
    'rmad_as_m15_17', 'rmad_in_m91_19', 'rpr_m9_02',
    'fs2a', 'fs2s', 'fs2r', 'fs2t', 'fs2e', 'ds3a', 'ds3r', 'abz9',
]


def splice(src_rsi, dst_rsi, only=None):
    meta_path = os.path.join(dst_rsi, 'meta.json')
    if not os.path.isdir(dst_rsi):
        shutil.copytree(src_rsi, dst_rsi)
        return
    meta = json.load(open(meta_path))
    have = {s['name'] for s in meta['states']}
    for st in json.load(open(os.path.join(src_rsi, 'meta.json')))['states']:
        name = st['name']
        if only is not None and name not in only:
            continue
        if name not in have:
            continue
        shutil.copy(os.path.join(src_rsi, name + '.png'), os.path.join(dst_rsi, name + '.png'))


def main():
    build.SLOTS.update(gf.SLOTS)
    tmp = tempfile.mkdtemp()
    body_s, body_n = build.body_mask(ROOT), build.body_mask(ROOT, 32, 0)
    done = []
    for gid in IDS:
        if gid not in build.GUNS:
            print('skip missing', gid)
            continue
        build.build_gun(build.GUNS[gid], tmp, body_s, body_n)
        splice(os.path.join(tmp, gid + '.rsi'), os.path.join(GUNS_DIR, gid + '.rsi'), GUN_STATES)
        inh = os.path.join(GUNS_DIR, gid + '_inhands.rsi')
        if os.path.isdir(inh):
            splice(os.path.join(tmp, gid + '_inhands.rsi'), inh)
        done.append(gid)
    shutil.rmtree(tmp)
    print('v3 rebuilt:', ', '.join(done))


if __name__ == '__main__':
    main()
