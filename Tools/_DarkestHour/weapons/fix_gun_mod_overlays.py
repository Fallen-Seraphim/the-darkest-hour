#!/usr/bin/env python3
"""Fix faction gun mag/attachment RSI overlays after CMU V4 bake.

V4 remapped base/icon/bolt from RMC but:
  - replaced mag-0 with a crude solid rect sitting on the slide/receiver
  - left muzzle/optic/under overlays at old V3 offsets (floating grey chunks)
  - left many attachment PNGs unregistered in meta.json (yellow missing-state)

This script:
  1. Detects muzzle / rail / under anchors from the current base.png
  2. Rebuilds crude / V4-MAP mag-0 from RMC reference mag (faction-remapped)
  3. Regenerates attachment overlays that are missing, empty, or misaligned
  4. Syncs meta.json so every on-disk / mapper-required state is listed

Run from repo root:
  RMC_GUNS=/path/to/RMC Guns  python3 Tools/_DarkestHour/weapons/fix_gun_mod_overlays.py
"""
from __future__ import annotations

import json
import os
import re
import sys
from typing import Dict, List, Optional, Set, Tuple

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
sys.path.insert(0, HERE)

import build  # noqa: E402
import guns  # noqa: E402
import guns_cmu_v4 as v4  # noqa: E402
import guns_factions as gf  # noqa: E402
from guns import box_mag  # noqa: E402
from pixart import Art, PAL, render  # noqa: E402

GUNS_DIR = os.path.join(ROOT, 'Resources/Textures/_DarkestHour/Objects/Weapons/Guns')
PROTO_YMLS = [
    os.path.join(ROOT, 'Resources/Prototypes/_DarkestHour/Entities/Objects/Weapons/Guns/weapons.yml'),
    os.path.join(ROOT, 'Resources/Prototypes/_DarkestHour/Entities/Objects/Weapons/Guns/Uprising/weapons.yml'),
    os.path.join(ROOT, 'Resources/Prototypes/_DarkestHour/Entities/Objects/Weapons/Guns/faction_rails.yml'),
]

RMC = os.environ.setdefault(
    'RMC_GUNS',
    '/tmp/rmc14-src/Resources/Textures/_RMC14/Objects/Weapons/Guns',
)
v4.RMC = RMC

EXTRA_KINDS = (
    'muzzlebrake', 'longbarrel', 'bipod', 'handstop',
    'opticholo', 'optic3x', 'laser', 'light',
)
MUZZLE_KINDS = {
    'suppressed', 'flashhider', 'compensator', 'ext_barrel', 'muzzlebrake', 'longbarrel',
}
OPTIC_KINDS = {'optic2x', 'optic3x', 'optic4x', 'optic8x', 'opticholo'}
UNDER_KINDS = {'vgrip', 'agrip', 'gyro', 'bipod', 'handstop', 'laser', 'light'}
KNOWN = MUZZLE_KINDS | OPTIC_KINDS | UNDER_KINDS | {'stock'}
CORE = {'icon', 'base', 'bolt-open', 'mag-0'}

# Only touch these guns' pixels (V4 MAP + pistols that share the bug surface).
# Meta sync still runs for any mapper RSI.
PIXEL_TARGETS = set(v4.MAP.keys()) | {'mk58'}


def stamp_extra(kind: str, g) -> Art:
    a = Art()
    if kind == 'muzzlebrake':
        mx, my = g.muzzle
        a.bevel(mx - 1, my - 1, mx + 4, my + 2, '1234', right=True)
        a.vline(mx + 1, my - 1, my - 1, '0')
        a.vline(mx + 3, my - 1, my - 1, '0')
        a.vline(mx + 1, my + 2, my + 2, '0')
        a.vline(mx + 3, my + 2, my + 2, '0')
    elif kind == 'longbarrel':
        mx, my = g.muzzle
        a.bevel(mx, my, mx + 7, my + 1, '1234')
        a.bevel(mx + 7, my - 1, mx + 8, my + 2, '0123', right=True)
    elif kind == 'bipod':
        ux, uy = g.under
        a.hline(ux - 2, ux + 3, uy, '1')
        a.vline(ux - 2, uy + 1, uy + 5, '2')
        a.vline(ux + 3, uy + 1, uy + 5, '2')
        a.dot(ux - 2, uy + 5, '0').dot(ux + 3, uy + 5, '0')
    elif kind == 'handstop':
        ux, uy = g.under
        a.bevel(ux - 1, uy, ux + 3, uy + 2, 'abcd', left=True, right=True)
        a.hline(ux - 1, ux + 3, uy + 2, 'a')
    elif kind == 'opticholo':
        x0, x1, ry = g.rail
        c = (x0 + x1) // 2
        a.bevel(c - 2, ry - 4, c + 2, ry - 1, '1234', left=True, right=True)
        a.dot(c, ry - 3, 'R').dot(c, ry - 2, 'r')
        a.hline(c - 3, c + 3, ry, '1')
    elif kind == 'optic3x':
        x0, x1, ry = g.rail
        c = (x0 + x1) // 2
        a.bevel(c - 4, ry - 3, c + 3, ry - 1, '1234')
        a.bevel(c + 3, ry - 4, c + 5, ry - 1, '1234', right=True)
        a.bevel(c - 6, ry - 4, c - 5, ry - 1, '1234', left=True)
        a.dot(c + 5, ry - 3, 'B').dot(c - 2, ry - 2, '1').dot(c + 1, ry - 2, '1')
    elif kind == 'laser':
        ux, uy = g.under
        a.bevel(ux + 2, uy - 1, ux + 7, uy, '1234')
        a.dot(ux + 7, uy - 1, 'R')
    elif kind == 'light':
        ux, uy = g.under
        a.bevel(ux + 1, uy - 1, ux + 7, uy + 1, '1234', right=True)
        a.dot(ux + 6, uy, 'Y').dot(ux + 7, uy, '4')
    return a


def draw_kind(kind: str, anchors) -> Image.Image:
    art = stamp_extra(kind, anchors) if kind in EXTRA_KINDS else build.stamp(kind, anchors)
    return render(art, PAL['att'], size=anchors.size)


def detect_anchors(base: Image.Image) -> object:
    w, h = base.size
    px = base.load()
    xs, ys = [], []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 0:
                xs.append(x)
                ys.append(y)
    if not xs:
        raise RuntimeError('empty base')
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)

    tip_ys = [y for y in range(h) if px[x1, y][3] > 0]
    if not tip_ys:
        tip_ys = [y for x in range(max(x0, x1 - 2), x1 + 1) for y in range(h) if px[x, y][3] > 0]
    tip_y = sum(tip_ys) / len(tip_ys)
    my = max(y0, min(y1 - 1, int(round(tip_y - 0.5))))
    mx = x1 + 1

    mid0 = x0 + (x1 - x0) // 4
    mid1 = x0 + 3 * (x1 - x0) // 4
    top_ys = []
    for x in range(mid0, mid1 + 1):
        for y in range(y0, y1 + 1):
            if px[x, y][3] > 0:
                top_ys.append(y)
                break
    ry = int(round(sum(top_ys) / len(top_ys))) if top_ys else y0 + 1

    ux = mid0 + (mid1 - mid0) // 2 + 2
    under_y = None
    for y in range(y1, ry, -1):
        if 0 <= ux < w and px[ux, y][3] > 0:
            under_y = y + 1
            break
    uy = under_y if under_y is not None else (ry + 6)

    anchors = type('A', (), {})()
    anchors.muzzle = (mx, my)
    anchors.rail = (mid0, mid1, ry)
    anchors.under = (ux, uy)
    anchors.stock_at = (x0 + 2, (y0 + y1) // 2 + 2)
    anchors.size = (w, h)
    anchors.bbox = (x0, y0, x1, y1)
    anchors.tip = (x1, tip_y)
    return anchors


def place_rmc_like_v4(src: Image.Image, size: Tuple[int, int]) -> Image.Image:
    W, H = size
    if W >= 48 and src.width == 32:
        canvas = Image.new('RGBA', size, (0, 0, 0, 0))
        x0 = 4 if W == 48 else 8
        canvas.alpha_composite(src, (x0, (H - src.height) // 2))
        if W == 64:
            front = src.crop((src.width - 6, 0, src.width, src.height))
            canvas.alpha_composite(front, (x0 + src.width - 1, (H - src.height) // 2))
            canvas.alpha_composite(front, (x0 + src.width + 5, (H - src.height) // 2))
        return canvas
    return v4.fit_to_canvas(src, size)


def mag_nont(im: Image.Image) -> int:
    return sum(1 for p in im.getdata() if p[3] > 0)


def is_bad_mag_overlay(im: Image.Image, tip_x: Optional[int] = None) -> bool:
    """Reject RMC/V4 mag overlays that are full-gun silhouettes or bars to the muzzle.

    Those read in-game as an orange/grey 'muzzle flash' tip on floor guns with MagVisuals.
    """
    bb = im.getbbox()
    if not bb:
        return True
    w, h = bb[2] - bb[0], bb[3] - bb[1]
    nont = mag_nont(im)
    # Solid crude V4 rect
    if w <= 5 and h <= 10 and nont <= 40:
        cols = {p[:3] for p in im.getdata() if p[3] > 0}
        if len(cols) <= 1:
            return True
    # Full-gun / huge underlay (e.g. RMC m46c mag-0 is the whole rifle)
    if nont >= 100:
        return True
    if tip_x is not None and bb[2] >= tip_x - 3:
        # Horizontal strip reaching the muzzle (e.g. RMC type64)
        return True
    # Very wide relative to height — side-plate / underbarrel strip, not a box mag
    if w >= 14 and h <= 7 and nont >= 40:
        return True
    return False


def is_crude_mag(path: str, tip_x: Optional[int] = None) -> bool:
    if not os.path.exists(path):
        return True
    return is_bad_mag_overlay(Image.open(path).convert('RGBA'), tip_x=tip_x)


def procedural_mag(faction: str, size: Tuple[int, int], anchors) -> Image.Image:
    x0, y0, x1, y1 = anchors.bbox
    # Hang under mid-receiver (grip-forward), not toward the muzzle
    mx = x0 + max(2, (x1 - x0) // 3)
    my = (y0 + y1) // 2 + 1
    mw = 3 if size[0] <= 48 else 4
    mh = 7 if (y1 - my) > 8 else max(4, y1 - my)
    return render(box_mag(mx, my, mw, mh, curve=1), PAL.get(faction, PAL['onk']), size=size)


def rebuild_mag0(gid: str, faction: str, size: Tuple[int, int], anchors) -> Image.Image:
    tip_x = anchors.tip[0]
    rel = v4.MAP.get(gid, (None, None))[0]
    if rel:
        src_dir = v4.rsi_dir_for(rel)
        mag_path = os.path.join(src_dir, 'mag-0.png')
        if os.path.exists(mag_path):
            rem = v4.remap(Image.open(mag_path).convert('RGBA'), faction, yellow_trim=False)
            placed = place_rmc_like_v4(rem, size)
            if not is_bad_mag_overlay(placed, tip_x=tip_x):
                return placed
    return procedural_mag(faction, size, anchors)


def attachment_needs_redraw(path: str, kind: str, anchors) -> bool:
    if not os.path.exists(path):
        return True
    im = Image.open(path).convert('RGBA')
    bb = im.getbbox()
    if not bb:
        return True
    tip_x = anchors.tip[0]
    if kind in MUZZLE_KINDS:
        gap = bb[0] - tip_x
        # Floating off muzzle (V3 overlays after shorter V4 silhouette) or buried too deep
        if gap > 2 or gap < -10:
            return True
    if kind in OPTIC_KINDS:
        x0, x1, ry = anchors.rail
        # Optic sits on/above rail. Redraw only if horizontally off the rail span
        # or sunk into the receiver (bottom well below rail).
        if bb[2] < x0 - 2 or bb[0] > x1 + 2:
            return True
        if bb[1] > ry + 1:
            return True
    if kind in UNDER_KINDS:
        ux, uy = anchors.under
        cx = (bb[0] + bb[2]) / 2
        # Vertical under-grips hang down; lasers/lights sit near bore — only X matters much
        if abs(cx - ux) > 12:
            return True
    return False


def parse_mapper_states() -> Dict[str, Set[str]]:
    out: Dict[str, Set[str]] = {}
    for yml in PROTO_YMLS:
        text = open(yml).read()
        parts = re.split(r'(?m)^- type: entity\n', text)[1:]
        for part in parts:
            sp = re.search(r'sprite:\s*_DarkestHour/Objects/Weapons/Guns/([^\s]+)', part)
            if not sp:
                continue
            rsi = sp.group(1)
            if not rsi.endswith('.rsi'):
                rsi += '.rsi'
            mapper = re.search(r'- type: ESItemMapper\n((?:^\s{2,}.*\n)+)', part, re.M)
            if not mapper:
                continue
            states = set(re.findall(r'state:\s*(\S+)', mapper.group(1)))
            out.setdefault(rsi, set()).update(states)
    return out


def faction_for(gid: str) -> str:
    if gid in v4.MAP:
        return v4.MAP[gid][1]
    if gid in guns.GUNS:
        return guns.GUNS[gid].faction
    if gid.startswith(('fs', 'ds', 'abz')):
        return 'onk'
    if gid.startswith(('rar', 'ramg', 'raptor', 'rmar', 'rmad', 'rpr')):
        return 'rep'
    if gid.startswith(('ir', 'im')):
        return 'emp'
    return 'onk'


def sync_meta(rsi_path: str, ensure: Set[str]) -> List[str]:
    meta_path = os.path.join(rsi_path, 'meta.json')
    meta = json.load(open(meta_path))
    have = {s['name'] for s in meta['states']}
    pngs = {f[:-4] for f in os.listdir(rsi_path) if f.endswith('.png')}
    added = []
    for name in sorted((ensure | pngs) - have):
        if not os.path.exists(os.path.join(rsi_path, name + '.png')):
            continue
        meta['states'].append({'name': name})
        have.add(name)
        added.append(name)
    meta['states'] = [s for s in meta['states'] if os.path.exists(os.path.join(rsi_path, s['name'] + '.png'))]
    with open(meta_path, 'w') as fh:
        json.dump(meta, fh, indent=2)
        fh.write('\n')
    return added


def process_gun(gid: str, required: Set[str], touch_pixels: bool) -> List[str]:
    rsi = os.path.join(GUNS_DIR, gid + '.rsi')
    if not os.path.isdir(rsi):
        return [f'skip missing rsi {gid}']

    notes: List[str] = []
    meta = json.load(open(os.path.join(rsi, 'meta.json')))
    size = (meta['size']['x'], meta['size']['y'])
    base_path = os.path.join(rsi, 'base.png')
    if not os.path.exists(base_path):
        added = sync_meta(rsi, required | CORE)
        return [f'meta+{a}' for a in added] if added else ['skip no base']

    if touch_pixels:
        base = Image.open(base_path).convert('RGBA')
        anchors = detect_anchors(base)
        fac = faction_for(gid)

        mag_path = os.path.join(rsi, 'mag-0.png')
        tip_x = anchors.tip[0]
        # Only touch mag-0 when the RSI already uses one (don't invent for tube guns).
        if os.path.exists(mag_path) and (gid in v4.MAP or is_crude_mag(mag_path, tip_x=tip_x)):
            rebuild_mag0(gid, fac, size, anchors).save(mag_path)
            notes.append('mag-0')

        existing = {f[:-4] for f in os.listdir(rsi) if f.endswith('.png')}
        kinds = (required | (existing - CORE)) & KNOWN
        for kind in sorted(kinds):
            path = os.path.join(rsi, kind + '.png')
            if not attachment_needs_redraw(path, kind, anchors) and os.path.exists(path):
                continue
            # Skip kinds that need anchors we cannot satisfy
            if kind in MUZZLE_KINDS and not anchors.muzzle:
                continue
            if kind in OPTIC_KINDS and not anchors.rail:
                continue
            if kind in UNDER_KINDS and not anchors.under:
                continue
            if kind == 'stock' and not anchors.stock_at:
                continue
            try:
                draw_kind(kind, anchors).save(path)
                notes.append(kind)
            except Exception as e:  # noqa: BLE001
                notes.append(f'{kind}:FAIL:{e}')

    added = sync_meta(rsi, required | CORE)
    notes.extend(f'meta+{a}' for a in added)
    return notes


def main() -> None:
    build.SLOTS.update(gf.SLOTS)
    mapper = parse_mapper_states()

    # Meta-sync every mapper gun; pixel rebuild only V4 MAP (+ mk58)
    targets = set(PIXEL_TARGETS)
    for rsi_name in mapper:
        targets.add(rsi_name.replace('.rsi', ''))

    done = 0
    for gid in sorted(targets):
        req = mapper.get(gid + '.rsi', set())
        touch = gid in PIXEL_TARGETS
        notes = process_gun(gid, req, touch_pixels=touch)
        if not notes:
            continue
        if notes[0].startswith('skip'):
            print(notes[0])
            continue
        print(f'{"pixels" if touch else "meta  "} {gid}: {", ".join(notes)}')
        done += 1
    print(f'done {done}; RMC={"ok" if os.path.isdir(RMC) else "MISSING"}')


if __name__ == '__main__':
    main()
