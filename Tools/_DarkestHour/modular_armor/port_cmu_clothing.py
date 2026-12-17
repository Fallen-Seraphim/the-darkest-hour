#!/usr/bin/env python3
"""Port CMU/RMC belts, webbing, pouches for Empire + Republic + ONC Prodigy.

Empire (Ve-Yu / ИТМ): RMC PMC + Royal Marine belts/backpacks.
Republic (USMC / CBRN): RMC marine jungle belts/packs + CMU USCMC webbing.
ONC (Prodigy): CMU PRODIGY_REDUX belts/backpacks/webbing into Factions RSI.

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
RMC = os.path.join(ROOT, 'Resources/Textures/_RMC14')
OUT_CMU = os.path.join(ROOT, 'Resources/Textures/_CMU14/Clothing')
OUT_DH = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Clothing')
PRODIGY = f'{CMU}/Clothing/PRODIGY_REDUX'

PORTS = [
    # Emp Ve-Yu / ИТМ
    (f'{RMC}/Objects/Clothing/Belt/pmc.rsi',
     f'{OUT_DH}/Belt/Factions/imp_webbing.rsi'),
    (f'{RMC}/Objects/Clothing/Belt/medicbag_pmc.rsi',
     f'{OUT_DH}/Belt/Factions/imp_medic_belt.rsi'),
    (f'{RMC}/Objects/Clothing/Belt/rcm_general.rsi',
     f'{OUT_DH}/Belt/Factions/imp_rcm_belt.rsi'),
    (f'{RMC}/Objects/Clothing/Belt/rcm_medical.rsi',
     f'{OUT_DH}/Belt/Factions/imp_rcm_medic_belt.rsi'),
    (f'{RMC}/Objects/Clothing/Back/Backpacks/PMC/standard.rsi',
     f'{OUT_DH}/Back/Backpacks/Factions/imp_field_pack.rsi'),
    (f'{RMC}/Objects/Clothing/Back/Backpacks/PMC/commando.rsi',
     f'{OUT_DH}/Back/Backpacks/Factions/imp_medic_pack.rsi'),
    (f'{RMC}/Objects/Clothing/Back/Backpacks/RCM/medium.rsi',
     f'{OUT_DH}/Back/Backpacks/Factions/imp_rcm_pack.rsi'),
    (f'{RMC}/Objects/Clothing/Back/Backpacks/RCM/medic.rsi',
     f'{OUT_DH}/Back/Backpacks/Factions/imp_rcm_medic_pack.rsi'),
    # Rep USMC
    (f'{RMC}/Objects/Clothing/Belt/marine/jungle-classic.rsi',
     f'{OUT_DH}/Belt/Factions/rep_webbing.rsi'),
    (f'{RMC}/Objects/Clothing/Belt/medicbag/jungle-classic.rsi',
     f'{OUT_DH}/Belt/Factions/rep_medic_belt.rsi'),
    # USCMC garb webbing (pouches) for Rep
    (f'{CMU}/Clothing/USCMC/Garb/magazinewebbing.rsi',
     f'{OUT_CMU}/USCMC/magazinewebbing.rsi'),
    (f'{CMU}/Clothing/USCMC/Garb/corpsmanwebbing.rsi',
     f'{OUT_CMU}/USCMC/corpsmanwebbing.rsi'),
    (f'{CMU}/Clothing/USCMC/Garb/grenadewebbing.rsi',
     f'{OUT_CMU}/USCMC/grenadewebbing.rsi'),
    (f'{CMU}/Clothing/USCMC/Garb/shellwebbing.rsi',
     f'{OUT_CMU}/USCMC/shellwebbing.rsi'),
    (f'{CMU}/Clothing/USCMC/Mask/cbrn.rsi',
     f'{OUT_CMU}/USCMC/cbrn_mask.rsi'),
    # ONC Prodigy → Factions loadout RSI (were drawn V4; now real CMU ports)
    (f'{PRODIGY}/FORALL/belts/standardbelt.rsi',
     f'{OUT_DH}/Belt/Factions/onk_webbing.rsi'),
    (f'{PRODIGY}/FORALL/belts/medicalbelt.rsi',
     f'{OUT_DH}/Belt/Factions/onk_medic_belt.rsi'),
    (f'{PRODIGY}/FORALL/backpacks/backpack.rsi',
     f'{OUT_DH}/Back/Backpacks/Factions/onk_field_pack.rsi'),
    (f'{PRODIGY}/FORALL/backpacks/medicalsatchel.rsi',
     f'{OUT_DH}/Back/Backpacks/Factions/onk_medic_pack.rsi'),
    (f'{PRODIGY}/FORALL/general outerclothing/prodigyexternalwebbing.rsi',
     f'{OUT_CMU}/PRODIGY_REDUX/external_webbing.rsi'),
    (f'{PRODIGY}/FORALL/belts/generalbelt.rsi',
     f'{OUT_CMU}/PRODIGY_REDUX/general_belt.rsi'),
    (f'{PRODIGY}/FORALL/belts/standardbelt.rsi',
     f'{OUT_CMU}/PRODIGY_REDUX/standard_belt.rsi'),
    (f'{PRODIGY}/FORALL/backpacks/backpack.rsi',
     f'{OUT_CMU}/PRODIGY_REDUX/backpack.rsi'),
    (f'{PRODIGY}/FORALL/backpacks/medicalsatchel.rsi',
     f'{OUT_CMU}/PRODIGY_REDUX/medical_satchel.rsi'),
]


def pick_marine_pack(kind):
    d = os.path.join(RMC, 'Objects/Clothing/Back/Backpacks/Marines', kind)
    if not os.path.isdir(d):
        return None
    kids = sorted(os.listdir(d))
    for c in kids:
        if 'jungle' in c.lower():
            return os.path.join(d, c)
    return os.path.join(d, kids[0]) if kids else None


def copy_rsi(src, dst):
    if not os.path.isdir(src):
        print('missing', src)
        return False
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    if os.path.isdir(dst):
        shutil.rmtree(dst)
    shutil.copytree(src, dst)
    print('ported', os.path.relpath(dst, ROOT), '←', os.path.basename(src))
    return True


def main():
    n = 0
    for src, dst in PORTS:
        if copy_rsi(src, dst):
            n += 1
    for kind, name in [('standard', 'rep_field_pack'), ('medic', 'rep_medic_pack')]:
        src = pick_marine_pack(kind)
        if src:
            if copy_rsi(src, f'{OUT_DH}/Back/Backpacks/Factions/{name}.rsi'):
                n += 1
    print(f'done {n} ports (Emp+Rep+ONC Prodigy Factions)')

if __name__ == '__main__':
    main()
