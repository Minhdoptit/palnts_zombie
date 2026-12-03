"""Slice AI cutout atlases into real rig parts and build Unity assembly definitions.

The atlas is created by the built-in image tool. This script only extracts its
six cells; it never paints or reconstructs character artwork.
"""
from pathlib import Path
import json
import re
import shutil
import uuid

import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'ArtSource/PlantRigs'
OUT = ROOT / 'Assets/Resources/PlantRigs'
ROLES = ['body', 'action', 'support', 'leaf_left', 'leaf_right', 'accent']
STYLE = {
    'peashooter': ('shooter', 'Leaf comet', 2.7, 1.0, 2.8),
    'repeater': ('shooter', 'Double heartbeat', 3.5, 1.2, 2.2),
    'splitpea': ('shooter', 'Counterpoint', 2.4, .9, 3.0),
    'pea_vine': ('vine', 'Living spiral', 1.9, .7, 1.7),
    'snowpea': ('shooter', 'Crystal waltz', 1.65, .75, 1.5),
    'fireshooter': ('shooter', 'Flame breath', 3.9, 1.2, 3.4),
    'goo_peashooter': ('shooter', 'Jelly tide', 1.9, .8, 4.2),
    'cherry_peashooter': ('shooter', 'Cherry blossom', 2.5, 1.05, 2.7),
    'cherry_repeater': ('shooter', 'Crimson pulse', 3.3, 1.35, 2.0),
    'cherry_gatling': ('gatling', 'Scarlet rotor', 3.7, 1.1, 1.4),
    'fire_gatling': ('gatling', 'Ember turbine', 4.1, 1.25, 1.7),
    'ice_gatling': ('gatling', 'Glacier gyroscope', 2.1, .85, 1.0),
    'frostfire_pea': ('shooter', 'Solstice orbit', 2.3, 1.1, 2.6),
    'cabbage_pult': ('pult', 'Leaf slingshot', 2.4, 1.0, 3.0),
    'kernel_pult': ('pult', 'Popcorn spring', 3.1, 1.15, 2.5),
    'melon_pult': ('pult', 'Watermelon pendulum', 1.7, 1.4, 2.0),
    'wintermelon': ('pult', 'Frozen crescent', 1.4, 1.1, 1.5),
    'pepperpult': ('pult', 'Molten sling', 3.4, 1.3, 3.5),
}


def meta(path, kind='DefaultImporter', ppu=None, folder=False):
    target = Path(str(path) + '.meta')
    if ppu is not None:
        template = (ROOT / 'Assets/Resources/Projectiles/cherry_bullet.png.meta').read_text()
        old = target.read_text() if target.exists() else ''
        old_guid = re.search(r'guid: (\w+)', old)
        template = re.sub(r'guid: \w+', 'guid: ' + (old_guid[1] if old_guid else uuid.uuid4().hex), template, count=1)
        template = re.sub(r'spritePixelsToUnits: [\d.]+', f'spritePixelsToUnits: {ppu}', template)
        template = re.sub(r'maxTextureSize: \d+', 'maxTextureSize: 1024', template)
        target.write_text(template)
    elif not target.exists():
        target.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n'
                          + ('folderAsset: yes\n' if folder else '')
                          + kind + ':\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')


def vec(x, y):
    return {'x': x, 'y': y}


def config(name):
    kind, signature, tempo, recoil, sway = STYLE[name]
    path = 'PlantRigs/' + name + '/'
    def part(index, parent, order, anchor, center, size):
        return dict(name=ROLES[index], sprite=path + ROLES[index], parent=parent,
                    order=order, anchor=vec(*anchor), center=vec(*center), size=vec(*size))
    parts = [
        part(0, 2, 2, (0, .40), (0, .22), (1.0, .80)),
        part(1, 0, 3, (.43, .22), (.1, 0), (.43, .54)),
        part(2, -1, 0, (0, .16), (0, .24), (.23, .57)),
        part(3, -1, 1, (0, .16), (-.20, 0), (.58, .44)),
        part(4, -1, 1, (0, .16), (.20, 0), (.58, .44)),
    ]
    if name in ('repeater', 'snowpea', 'fireshooter', 'goo_peashooter', 'frostfire_pea'):
        parts[0]['size'] = vec(1.07, .82)
    if name in ('snowpea', 'frostfire_pea'):
        parts[0]['center'] = vec(-.04, .22)
    if name == 'cherry_peashooter':
        parts[0]['size'] = vec(1.08, .90)
        parts[1]['anchor'] = vec(.50, .22)
    if kind == 'gatling':
        parts[0]['size'] = vec(1.10, .92)
        parts[0]['anchor'] = vec(0, .46)
        parts[1]['anchor'] = vec(.45, .18)
        parts[1]['center'] = vec(.14, 0)
        parts[1]['size'] = vec(.52, .62)
    if kind == 'pult':
        parts = [
            part(0, -1, 2, (0, .18), (.12, .29), (.85, .77)),
            part(1, 0, 1, (.07, .32), (-.27, .31), (.95, .60)),
            part(2, 1, 2, (-.59, .45), (0, .04), (.46, .43)),
            part(3, -1, 3, (0, .12), (-.20, 0), (.55, .29)),
            part(4, -1, 3, (0, .12), (.20, 0), (.55, .29)),
        ]
        if name == 'cabbage_pult':
            parts[2]['size'] = vec(.36, .34)
            parts[2]['anchor'] = vec(-.53, .43)
        elif name == 'kernel_pult':
            parts[2]['size'] = vec(.28, .26)
            parts[2]['anchor'] = vec(-.53, .40)
        elif name in ('melon_pult', 'wintermelon'):
            parts[2]['size'] = vec(.68, .58)
            parts[2]['anchor'] = vec(-.52, .47)
        elif name == 'pepperpult':
            parts[2]['size'] = vec(.40, .38)
            parts[2]['anchor'] = vec(-.52, .44)
    if name == 'splitpea':
        parts[0]['size'] = vec(.94, .78)
        parts[3]['center'] = vec(0, 0)
        parts[3]['size'] = vec(1.0, .42)
        parts[4] = part(4, 0, 1, (-.32, .22), (-.18, .02), (.90, .70))
    if name == 'cherry_repeater':
        parts[0]['anchor'] = vec(0, .40)
        parts[0]['size'] = vec(1.10, .80)
        parts[1]['size'] = vec(.66, .65)
        parts[1]['anchor'] = vec(.56, .22)
        parts[2]['center'] = vec(0, .26)
        parts[2]['size'] = vec(.45, .70)
    if name == 'pea_vine':
        parts = [
            part(0, -1, 2, (0, .12), (0, .35), (1.0, .88)),
            part(1, 0, 3, (.34, .40), (.10, .0), (.35, .42)),
            part(2, 0, 0, (-.20, .38), (0, .05), (.7, .55)),
            part(3, -1, 1, (0, .18), (-.29, .02), (.36, .22)),
            part(4, -1, 1, (0, .18), (.29, .02), (.36, .22)),
        ]
    normalize_layout(name, parts)
    return dict(name=name, kind=kind, signature=signature, tempo=tempo, recoil=recoil,
                sway=sway, parts=parts, accent=path + 'accent')


def normalize_layout(name, parts, extent=1.35):
    """Match existing sprite PPU: longest edge 1.35, feet on floor, no stretching.

    Wide support plants and Splitpea must not be enlarged to a tall shooter's
    height; the original character importer also scales by the longest edge.
    """
    centers = world_pose(parts)
    bottoms, tops, lefts, rights = [], [], [], []
    for p, center in zip(parts, centers):
        im = Image.open(ROOT / 'Assets/Resources' / (p['sprite'] + '.png'))
        fit = min(p['size']['x'] / im.width, p['size']['y'] / im.height)
        bottoms.append(center[1] - im.height * fit / 2)
        tops.append(center[1] + im.height * fit / 2)
        lefts.append(center[0] - im.width * fit / 2)
        rights.append(center[0] + im.width * fit / 2)
    bottom = min(bottoms)
    factor = extent / max(max(tops) - bottom, max(rights) - min(lefts))
    for p in parts:
        for field in ('anchor', 'center', 'size'):
            for axis in ('x', 'y'):
                p[field][axis] = round(p[field][axis] * factor, 6)
        if p['parent'] < 0:
            p['anchor']['y'] = round(p['anchor']['y'] - bottom * factor, 6)


def slice_atlas(entry):
    name = entry['name']
    atlas_path = SOURCE / (name + '_atlas.png')
    if not atlas_path.exists():
        shutil.copy2(entry['path'], atlas_path)
    im = Image.open(atlas_path).convert('RGBA')
    w, h = im.size
    # Follow actual silhouettes, not assumed grid boundaries: a large crest can
    # extend into a neighboring cell. This keeps the full head and excludes it
    # from the nozzle crop without changing any of the generated artwork.
    alpha = np.array(im.getchannel('A'))
    count, _, stats, centers = cv2.connectedComponentsWithStats((alpha > 160).astype('uint8'), 8)
    boxes = []
    for row in range(2):
        candidates = [i for i in range(1, count) if (centers[i, 1] >= h / 2) == bool(row)]
        main = sorted(candidates, key=lambda i: stats[i, 4], reverse=True)[:3]
        assert len(main) == 3, (name, row, 'missing atlas parts')
        main.sort(key=lambda i: centers[i, 0])
        groups = [[i] for i in main]
        for i in candidates:
            if i in main or stats[i, 4] < 80:
                continue
            nearest = min(range(3), key=lambda j: np.linalg.norm(centers[i] - centers[main[j]]))
            groups[nearest].append(i)
        for group in groups:
            left = min(stats[i, 0] for i in group)
            top = min(stats[i, 1] for i in group)
            right = max(stats[i, 0] + stats[i, 2] for i in group)
            bottom = max(stats[i, 1] + stats[i, 3] for i in group)
            boxes.append((max(0, int(left) - 4), max(0, int(top) - 4),
                          min(w, int(right) + 4), min(h, int(bottom) + 4)))
    dest = OUT / name
    dest.mkdir(parents=True, exist_ok=True)
    meta(dest, folder=True)
    for index, role in enumerate(ROLES):
        piece = im.crop(boxes[index])
        p = dest / (role + '.png')
        piece.save(p)
        meta(p, ppu=100)
    data = config(name)
    p = dest / 'rig.json'
    p.write_text(json.dumps(data, indent=2), encoding='utf-8')
    meta(p, 'TextScriptImporter')
    return data


def world_pose(parts):
    cache = {}
    def pivot(i):
        if i not in cache:
            p = parts[i]
            own = np.array([p['anchor']['x'], p['anchor']['y']])
            cache[i] = own + (pivot(p['parent']) if p['parent'] >= 0 else 0)
        return cache[i]
    return [pivot(i) + np.array([p['center']['x'], p['center']['y']]) for i, p in enumerate(parts)]


def preview(configs):
    sheet = Image.new('RGB', (1440, ((len(configs) + 5) // 6) * 270), '#233844')
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 15)
    for j, c in enumerate(configs):
        x, y = j % 6 * 240, j // 6 * 270
        draw.text((x + 7, y + 6), c['name'], font=font, fill='white')
        draw.text((x + 7, y + 27), c['signature'], font=font, fill='#a8dcb4')
        centers = world_pose(c['parts'])
        for i in sorted(range(5), key=lambda i: c['parts'][i]['order']):
            p = c['parts'][i]
            im = Image.open(OUT / c['name'] / (ROLES[i] + '.png')).convert('RGBA')
            factor = min(p['size']['x'] / im.width, p['size']['y'] / im.height) * 138
            im = im.resize((max(1, round(im.width * factor)), max(1, round(im.height * factor))), Image.Resampling.LANCZOS)
            cx, cy = centers[i]
            sheet.paste(im, (round(x + 120 + cx * 138 - im.width / 2),
                             round(y + 245 - cy * 138 - im.height / 2)), im)
    sheet.save(SOURCE / 'assembled_review.png')


def main():
    SOURCE.mkdir(parents=True, exist_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    meta(OUT, folder=True)
    entries = json.loads((SOURCE / 'generation.json').read_text(encoding='utf-8-sig'))
    configs = [slice_atlas(e) for e in entries]
    preview(configs)
    template = (ROOT / 'tools/plant_rig_preview.template.html').read_text(encoding='utf-8')
    (SOURCE / 'preview.html').write_text(template.replace('/*RIG_DATA*/', json.dumps(configs)), encoding='utf-8')
    print(f'Built {len(configs)} articulated rigs / {len(configs) * 6} cutout sprites.')


if __name__ == '__main__':
    main()
