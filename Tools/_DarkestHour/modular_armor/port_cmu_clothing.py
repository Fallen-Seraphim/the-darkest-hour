#!/usr/bin/env python3
"""Port CMU Prodigy / USCM / TWE clothing RSI into TDH textures.

Sources (RussianCM checkout, override with CMU_ROOT):
  ONC  ← PRODIGY_REDUX (helmet, gasmask, urban uniform, backpack, belts)
  Emp  ← TWE black fatigues + HAZOPS M40 (Ve-Yu / ИТМ lean)
  Rep  ← already on _RMC14 USCM jungle; also copy USCMC CBRN mask if present

Run from repo root:
  CMU_ROOT=/tmp/RussianCM/Content.CMU/Resources/Textures/CMU14 \\
    python3 Tools/_DarkestHour/modular_armor/port_cmu_clothing.py
"""
import os
import shutil

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
CMU = os.environ.get(
    'CMU_ROOT',
    '/tmp/RussianCM/Content.CMU/Resources/Textures/CMU14',
)
OUT_CMU = os.path.join(ROOT, 'Resources/Textures/_CMU14/Clothing')
OUT_DH = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Clothing')

# (src relative under CMU, dest under OUT_CMU or absolute under ROOT)
PORTS = [
    # ONC / Prodigy
    ('Clothing/PRODIGY_REDUX/infantry/NONCAMO/armor/helmet.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/helmet.rsi')),
    ('Clothing/PRODIGY_REDUX/FORALL/masks/gasmask.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/gasmask.rsi')),
    ('Clothing/PRODIGY_REDUX/infantry/urban/standarduniform.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/urban_uniform.rsi')),
    ('Clothing/PRODIGY_REDUX/FORALL/backpacks/backpack.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/backpack.rsi')),
    ('Clothing/PRODIGY_REDUX/FORALL/backpacks/medicalsatchel.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/medical_satchel.rsi')),
    ('Clothing/PRODIGY_REDUX/FORALL/belts/standardbelt.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/standard_belt.rsi')),
    ('Clothing/PRODIGY_REDUX/FORALL/belts/medicalbelt.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/medical_belt.rsi')),
    ('Clothing/PRODIGY_REDUX/FORALL/general outerclothing/prodigyexternalwebbing.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/external_webbing.rsi')),
    ('Objects/Clothing/Prodigy/greyjumpsuit.rsi',
     os.path.join(OUT_CMU, 'PRODIGY_REDUX/grey_jumpsuit.rsi')),
    # Emp lean — TWE black fatigues already partially present; ensure copy
    ('Clothing/TWE/blackjumpsuit.rsi',
     os.path.join(OUT_CMU, 'TWE/blackjumpsuit.rsi')),
    # Rep CBRN mask from USCMC if available
    ('Clothing/USCMC/Mask/cbrn.rsi',
     os.path.join(OUT_CMU, 'USCMC/cbrn_mask.rsi')),
    ('Clothing/HAZOPS/cbrnarmor.rsi',
     os.path.join(OUT_CMU, 'HAZOPS/cbrnarmor.rsi')),
]


def copy_rsi(src, dst):
    if not os.path.isdir(src):
        print('missing', src)
        return False
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    if os.path.isdir(dst):
        shutil.rmtree(dst)
    shutil.copytree(src, dst)
    print('ported', os.path.relpath(dst, ROOT))
    return True


def main():
    if not os.path.isdir(CMU):
        raise SystemExit(f'CMU_ROOT not found: {CMU}')
    n = 0
    for rel, dst in PORTS:
        src = os.path.join(CMU, rel) if not rel.startswith('/') else rel
        # CMU paths in PORTS already include Clothing/… under CMU14 root
        # Fix: CMU env points at …/Textures/CMU14, but some entries start with Clothing/
        if rel.startswith('Clothing/') or rel.startswith('Objects/'):
            src = os.path.join(CMU, rel)
        if copy_rsi(src, dst):
            n += 1
    print(f'done {n}/{len(PORTS)}')


if __name__ == '__main__':
    main()
