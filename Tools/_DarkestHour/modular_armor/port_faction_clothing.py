#!/usr/bin/env python3
"""Port / remap faction soft clothing: vests, uniforms, officer, helmets, boots.

Empire (Ve-Yu / ИТМ): OD + black + sparse ochre — kill white/yellow field gamma.
Republic (USMC / CBRN): CMU JungleArmor/Hats/boots + RMC jungle uniforms.
ONC (Prodigy): PRODIGY_REDUX uniforms/helmets/boots/officer.

Does NOT touch modular MB-4, IR-7, or Emp/Rep Factions belts/packs.

Run from repo root:
  CMU_ROOT=/tmp/RussianCM/Content.CMU/Resources/Textures/CMU14 \\
    python3 Tools/_DarkestHour/modular_armor/port_faction_clothing.py
"""
from __future__ import annotations

import json
import os
import shutil

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
CMU = os.environ.get(
    'CMU_ROOT',
    '/tmp/RussianCM/Content.CMU/Resources/Textures/CMU14',
)
RMC = os.path.join(ROOT, 'Resources/Textures/_RMC14')
OUT_CMU = os.path.join(ROOT, 'Resources/Textures/_CMU14/Clothing')
OUT_DH = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Clothing')
OUT_DH_RMC = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/_RMC14/Objects/Clothing')

# Ve-Yu OD ramp (dark → light) + black + ochre accent — matches mb4_sprites Imp palette.
OD = [
    (0x0A, 0x0A, 0x0C),
    (0x16, 0x16, 0x1A),
    (0x26, 0x26, 0x2C),
    (0x34, 0x3A, 0x2C),
    (0x45, 0x4C, 0x3A),
    (0x56, 0x5E, 0x48),
    (0x68, 0x70, 0x58),
    (0x7A, 0x84, 0x68),
]
OCHRE = (0xE8, 0xA8, 0x20)
OCHRE_DIM = (0xC8, 0x88, 0x18)


def copy_rsi(src: str, dst: str) -> bool:
    if not os.path.isdir(src):
        print('missing', src)
        return False
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    if os.path.isdir(dst):
        shutil.rmtree(dst)
    shutil.copytree(src, dst)
    print('ported', os.path.relpath(dst, ROOT), '←', src.replace(ROOT + '/', '').replace(CMU + '/', 'CMU/'))
    return True


def _lum(r: int, g: int, b: int) -> float:
    return (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255.0


def _sat(r: int, g: int, b: int) -> float:
    mx, mn = max(r, g, b), min(r, g, b)
    if mx == 0:
        return 0.0
    return (mx - mn) / mx


def remap_od(im: Image.Image, keep_ochre: bool = True) -> Image.Image:
    """Map any clothing sprite onto Ve-Yu OD/black; optional sparse ochre accents."""
    im = im.convert('RGBA')
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 16:
                continue
            L = _lum(r, g, b)
            S = _sat(r, g, b)
            # Preserve / compress yellow→ochre accents (sparse trim only).
            if keep_ochre and S > 0.35 and r > 140 and g > 90 and b < 110 and r >= g:
                px[x, y] = (*OCHRE, a) if L > 0.55 else (*OCHRE_DIM, a)
                continue
            # Near-black stays black.
            if L < 0.12:
                px[x, y] = (*OD[0], a)
                continue
            if L < 0.22:
                px[x, y] = (*OD[1], a)
                continue
            # Everything else → OD ramp by luminance (kills white/ivory field gamma).
            idx = min(len(OD) - 1, max(2, int(round(L * (len(OD) - 1)))))
            px[x, y] = (*OD[idx], a)
    return im


def remap_rsi(path: str, keep_ochre: bool = True) -> int:
    n = 0
    for name in os.listdir(path):
        if not name.endswith('.png'):
            continue
        p = os.path.join(path, name)
        remap_od(Image.open(p), keep_ochre=keep_ochre).save(p)
        n += 1
    return n


def stamp_meta(path: str, copyright: str) -> None:
    meta_path = os.path.join(path, 'meta.json')
    if not os.path.isfile(meta_path):
        return
    with open(meta_path, encoding='utf-8') as f:
        meta = json.load(f)
    meta['copyright'] = copyright
    meta['license'] = 'CC-BY-SA-3.0'
    with open(meta_path, 'w', encoding='utf-8') as f:
        json.dump(meta, f, indent=4)
        f.write('\n')


def port_and_od(src: str, dst: str, copyright: str) -> bool:
    if not copy_rsi(src, dst):
        return False
    remap_rsi(dst, keep_ochre=True)
    stamp_meta(dst, copyright)
    return True


def main() -> None:
    n = 0
    # --- Empire soft vests (3): PMC corporate / pmc / heavy → OD ---
    emp_vests = [
        (f'{RMC}/Objects/Clothing/OuterClothing/PMC/corporate.rsi',
         f'{OUT_DH}/OuterClothing/Vests/imperial_flak.rsi',
         'RMC PMC corporate remapped OD for Imperial flak (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/OuterClothing/PMC/pmc.rsi',
         f'{OUT_DH}/OuterClothing/Vests/imperial_vest.rsi',
         'RMC PMC vest remapped OD for Imperial plate vest (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/OuterClothing/PMC/heavy.rsi',
         f'{OUT_DH}/OuterClothing/Vests/imperial_plated.rsi',
         'RMC PMC heavy remapped OD for Imperial plated vest (Ve-Yu / ИТМ)'),
    ]
    for src, dst, copy in emp_vests:
        if port_and_od(src, dst, copy):
            n += 1

    # --- Empire field fatigues: RMC jungle → OD (replace white/black/yellow) ---
    if port_and_od(
        f'{RMC}/Objects/Clothing/Uniforms/Marine/standard/jungle.rsi',
        f'{OUT_DH}/Uniforms/Imperial/field.rsi',
        'RMC Marine jungle remapped OD for Imperial field fatigues (Ve-Yu / ИТМ)',
    ):
        n += 1

    # --- Empire PMC officer + manager cap (OD) ---
    if port_and_od(
        f'{RMC}/Objects/Clothing/Uniforms/PMC/officer.rsi',
        f'{OUT_DH}/Uniforms/Imperial/officer.rsi',
        'RMC PMC officer remapped OD for Imperial officer fatigues (Ve-Yu / ИТМ)',
    ):
        n += 1
    if port_and_od(
        f'{RMC}/Objects/Clothing/Head/PMC/manager.rsi',
        f'{OUT_DH}/Head/Imperial/manager_cap.rsi',
        'RMC PMC manager cap remapped OD for Imperial officer headwear (Ve-Yu / ИТМ)',
    ):
        n += 1

    # --- Empire existing white RCM/ASO/TSE trees → OD in place ---
    emp_white = [
        f'{OUT_DH_RMC}/Uniforms/TSE/RCM/standard.rsi',
        f'{OUT_DH_RMC}/Uniforms/TSE/RCM/team_lead.rsi',
        f'{OUT_DH_RMC}/Uniforms/Command/ASO/aso_formal.rsi',
        f'{OUT_DH_RMC}/OuterClothing/Coats/aso/black.rsi',
        f'{OUT_DH_RMC}/Head/Hats/ASO/cap_peaked_aso.rsi',
        f'{OUT_DH_RMC}/Head/TSE/tsepa_cap_peaked_rank_3.rsi',
        f'{OUT_DH_RMC}/OuterClothing/Royal/padded.rsi',
        f'{OUT_DH_RMC}/OuterClothing/Royal/light.rsi',
    ]
    for path in emp_white:
        if os.path.isdir(path):
            c = remap_rsi(path, keep_ochre=True)
            stamp_meta(path, 'RMC remapped OD for Empire Ve-Yu / ИТМ (was white/ivory gamma)')
            print(f'remapped OD {os.path.relpath(path, ROOT)} ({c} png)')
            n += 1

    # --- Republic soft vests (3): CMU JungleArmor ---
    rep_vests = [
        (f'{CMU}/Clothing/JungleArmor/uscmarmorone.rsi',
         f'{OUT_CMU}/USCMC/jungle_armor_one.rsi'),
        (f'{CMU}/Clothing/JungleArmor/uscmarmortwo.rsi',
         f'{OUT_CMU}/USCMC/jungle_armor_two.rsi'),
        (f'{CMU}/Clothing/JungleArmor/uscmarmorthree.rsi',
         f'{OUT_CMU}/USCMC/jungle_armor_three.rsi'),
    ]
    for src, dst in rep_vests:
        if copy_rsi(src, dst):
            stamp_meta(dst, 'CMU USCMC JungleArmor port for Republic (USMC / CBRN)')
            n += 1

    # --- Empire uniform variants + soft helmet + boots (OD) ---
    emp_more = [
        (f'{RMC}/Objects/Clothing/Uniforms/PMC/standard.rsi',
         f'{OUT_DH}/Uniforms/Imperial/pmc_standard.rsi',
         'RMC PMC standard remapped OD (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/Uniforms/PMC/corporate.rsi',
         f'{OUT_DH}/Uniforms/Imperial/pmc_corporate.rsi',
         'RMC PMC corporate remapped OD (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/Uniforms/Marine/medic/jungle.rsi',
         f'{OUT_DH}/Uniforms/Imperial/medic.rsi',
         'RMC Marine medic remapped OD (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/Uniforms/Marine/engineer/jungle.rsi',
         f'{OUT_DH}/Uniforms/Imperial/engineer.rsi',
         'RMC Marine engineer remapped OD (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/Head/PMC/helmet.rsi',
         f'{OUT_DH}/Head/Imperial/pmc_helmet.rsi',
         'RMC PMC helmet remapped OD (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/Head/PMC/heavy.rsi',
         f'{OUT_DH}/Head/Imperial/pmc_helmet_heavy.rsi',
         'RMC PMC heavy helmet remapped OD (Ve-Yu / ИТМ)'),
        (f'{RMC}/Objects/Clothing/Shoes/Boots/black.rsi',
         f'{OUT_DH}/Shoes/Imperial/boots.rsi',
         'RMC black boots remapped OD (Ve-Yu / ИТМ)'),
    ]
    for src, dst, copy in emp_more:
        if port_and_od(src, dst, copy):
            n += 1

    # --- Republic: CMU JungleHats helmets + boots + Dress Blues (no gamma clash) ---
    rep_more = [
        (f'{CMU}/Clothing/JungleHats/m10helmet.rsi',
         f'{OUT_CMU}/USCMC/m10_helmet.rsi'),
        (f'{CMU}/Clothing/JungleHats/m10corpsmanhelmet.rsi',
         f'{OUT_CMU}/USCMC/m10_corpsman_helmet.rsi'),
        (f'{CMU}/Clothing/JungleHats/m11helmet.rsi',
         f'{OUT_CMU}/USCMC/m11_helmet.rsi'),
        (f'{CMU}/Clothing/JungleHats/booniehat.rsi',
         f'{OUT_CMU}/USCMC/boonie.rsi'),
        (f'{CMU}/Clothing/JungleHats/m30pilothelmet.rsi',
         f'{OUT_CMU}/USCMC/m30_pilot_helmet.rsi'),
        (f'{CMU}/Clothing/Shoes/jungleboots.rsi',
         f'{OUT_CMU}/USCMC/jungle_boots.rsi'),
        (f'{CMU}/Clothing/USCMC/Uniform/DressBlues/d_enlisted.rsi',
         f'{OUT_CMU}/USCMC/dress_blues_enlisted.rsi'),
        (f'{CMU}/Clothing/USCMC/Uniform/DressBlues/d_senior.rsi',
         f'{OUT_CMU}/USCMC/dress_blues_senior.rsi'),
    ]
    for src, dst in rep_more:
        if copy_rsi(src, dst):
            stamp_meta(dst, 'CMU USCMC/JungleHats port for Republic (USMC / CBRN)')
            n += 1

    # --- ONC Prodigy soft vests + officer + uniforms + helmets + boots ---
    onc_ports = [
        (f'{CMU}/Clothing/PRODIGY_REDUX/FORALL/general outerclothing/prodigyvest.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/soft_vest.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/NONCAMO/armor/armorvest.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/armor_vest.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/support personal/outerclothing/prodigyengineervest.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/engineer_vest.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/officers/formaluniform.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/officer_formal.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/officers/CO/fancycoat.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/officer_coat.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/officers/officerberet.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/officer_beret.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/NONCAMO/hats/greencap.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/green_cap.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/NONCAMO/hats/blackcap.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/black_cap.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/officers/CO/fancyclothes.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/officer_clothes.rsi'),
        # Uniform variants
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/urban/standarduniform.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/urban_uniform.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/desert/standarduniform.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/desert_uniform.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/jungle-woods/standarduniform.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/jungle_uniform.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/snow/standarduniform.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/snow_uniform.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/support personal/uniforms/khaki.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/khaki_uniform.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/support personal/uniforms/greyuniform.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/grey_jumpsuit.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/MPs/MPuniform.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/mp_uniform.rsi'),
        # Soft / role helmets
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/NONCAMO/armor/helmet.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/helmet.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/NONCAMO/armor/medichelmet.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/medic_helmet.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/NONCAMO/armor/SLhelmet.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/sl_helmet.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/infantry/NONCAMO/armor/CThelmet.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/ct_helmet.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/pilots/blackpilothelmet.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/pilot_helmet.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/MPs/MPhelmet.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/mp_helmet.rsi'),
        # Boots + gloves
        (f'{CMU}/Clothing/PRODIGY_REDUX/FORALL/boot-gloves/shortboots.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/short_boots.rsi'),
        (f'{CMU}/Clothing/PRODIGY_REDUX/FORALL/boot-gloves/tacticalgloves.rsi',
         f'{OUT_CMU}/PRODIGY_REDUX/tactical_gloves.rsi'),
    ]
    for src, dst in onc_ports:
        if copy_rsi(src, dst):
            stamp_meta(dst, 'CMU PRODIGY_REDUX port for ONC')
            n += 1

    print(f'done {n} clothing ports/remaps (modular/IR-7/Factions belts untouched)')


if __name__ == '__main__':
    main()
