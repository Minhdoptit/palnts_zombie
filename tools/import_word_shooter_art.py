"""Extract shooter artwork from the drawings (including Word crops) in ANH_NHAN_VAT.

No catalog or generated replacement artwork is used. Run from any directory.
"""
from pathlib import Path
from io import BytesIO
from collections import deque
import hashlib
import json
import re
import uuid

import numpy as np
from PIL import Image
from docx import Document

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'Export_Anh_Man_Choi/ANH_NHAN_VAT.docx'
OUT = ROOT / 'Assets/Resources/WordShooterArt'
PROFILES = {
    'Peashooter': 'peashooter', 'Repeater': 'repeater', 'Splitpea': 'splitpea',
    'PeaVine': 'pea_vine', 'Snowpea': 'snowpea', 'Fireshooter': 'fireshooter',
    'GooPeashooter': 'goo_peashooter', 'CherryPeashooter': 'cherry_peashooter',
    'CherryRepeater': 'cherry_repeater', 'CherryGatling': 'cherry_gatling',
    'FireGatling': 'fire_gatling', 'IceGatling': 'ice_gatling',
    'FrostfirePea': 'frostfire_pea', 'CabbagePult': 'cabbage_pult',
    'KernelPult': 'kernel_pult', 'MelonPult': 'melon_pult',
    'WinterMelon': 'wintermelon', 'PepperPult': 'pepperpult',
}


def drawing_image(doc, drawing):
    rid = drawing.xpath('.//a:blip')[0].get(
        '{http://schemas.openxmlformats.org/officeDocument/2006/relationships}embed')
    im = Image.open(BytesIO(doc.part.related_parts[rid].blob)).convert('RGBA')
    rect = drawing.xpath('.//a:srcRect')
    if rect:
        c = rect[0].attrib
        w, h = im.size
        im = im.crop((round(w * int(c.get('l', 0)) / 100000),
                      round(h * int(c.get('t', 0)) / 100000),
                      round(w * (1 - int(c.get('r', 0)) / 100000)),
                      round(h * (1 - int(c.get('b', 0)) / 100000))))
    return im


def extract_background(im):
    """Remove only edge-connected cream paper from extracted reference panels."""
    a = np.array(im)
    rgb = a[:, :, :3].astype(float)
    # Pale warm paper, including its subtle gradient. Flood fill preserves enclosed highlights.
    candidate = ((rgb[:, :, 0] > 200) & (rgb[:, :, 1] > 185)
                 & (rgb[:, :, 2] > 145) & ((rgb.max(2) - rgb.min(2)) < 85))
    h, w = candidate.shape
    seen = np.zeros((h, w), dtype=bool)
    q = deque([(x, 0) for x in range(w)] + [(x, h - 1) for x in range(w)]
              + [(0, y) for y in range(h)] + [(w - 1, y) for y in range(h)])
    while q:
        x, y = q.popleft()
        if x < 0 or y < 0 or x >= w or y >= h or seen[y, x] or not candidate[y, x]:
            continue
        seen[y, x] = True
        q.extend(((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)))
    a[seen, 3] = 0
    result = Image.fromarray(a)
    box = result.getbbox()
    return result.crop(box) if box else result


def isolate_projectile(im):
    """Keep the main connected silhouette; exclude fragments from the next panel."""
    a = np.array(im)
    mask = a[:, :, 3] > 0
    h, w = mask.shape
    visited = np.zeros((h, w), dtype=bool)
    largest = []
    for y, x in zip(*np.nonzero(mask)):
        if visited[y, x]:
            continue
        component = []
        q = [(x, y)]
        visited[y, x] = True
        while q:
            cx, cy = q.pop()
            component.append((cy, cx))
            for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                if 0 <= nx < w and 0 <= ny < h and mask[ny, nx] and not visited[ny, nx]:
                    visited[ny, nx] = True
                    q.append((nx, ny))
        if len(component) > len(largest):
            largest = component
    a[:, :, 3] = 0
    if largest:
        yy, xx = zip(*largest)
        a[yy, xx, 3] = 255
    result = Image.fromarray(a)
    assert result.getbbox(), 'Empty projectile silhouette'
    return result.crop(result.getbbox())


def save(im, name, world_size, pivot=0.5):
    path = OUT / (name + '.png')
    im.save(path)
    meta = path.with_suffix('.png.meta')
    old = meta.read_text() if meta.exists() else ''
    guid = re.search(r'guid: (\w+)', old)
    template = (ROOT / 'Assets/Resources/Projectiles/cherry_bullet.png.meta').read_text()
    template = re.sub(r'guid: \w+', 'guid: ' + (guid[1] if guid else uuid.uuid4().hex), template, count=1)
    template = re.sub(r'spritePixelsToUnits: [\d.]+',
                      f'spritePixelsToUnits: {max(im.size) / world_size:.5f}', template)
    template = template.replace('spritePivot: {x: 0.5, y: 0.5}',
                                f'spritePivot: {{x: 0.5, y: {pivot}}}')
    if pivot != 0.5:
        template = template.replace('alignment: 0', 'alignment: 9')
    meta.write_text(template)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    doc = Document(SOURCE)
    sections = {}
    current = None
    for element in doc.element.body:
        if element.tag.endswith('}p'):
            text = ''.join(element.xpath('.//w:t/text()'))
            match = re.fullmatch(r'\d+\. (\w+)', text)
            if match:
                current = match[1]
                sections[current] = {'hero': [], 'panels': []}
            elif current:
                sections[current]['panels'].extend(element.xpath('.//w:drawing'))
        elif element.tag.endswith('}tbl') and current:
            cells = element.xpath('./w:tr/w:tc')
            if cells and 'Ảnh nhân vật gốc' in ''.join(cells[0].xpath('.//w:t/text()')):
                sections[current]['hero'] = [c.xpath('.//w:drawing') for c in cells]
            else:
                sections[current]['panels'].extend(element.xpath('.//w:drawing'))
    manifest = {'source': str(SOURCE.relative_to(ROOT)),
                'sha256': hashlib.sha256(SOURCE.read_bytes()).hexdigest(), 'profiles': {}}
    for plant, name in PROFILES.items():
        section = sections[name]
        save(drawing_image(doc, section['hero'][0][0]), name + '_plant', 1.35, 0.15)
        panels = section['panels']
        bullets = section['hero'][1]
        assert panels and len(panels) == len(bullets), name
        for i, (bullet, panel) in enumerate(zip(bullets, panels)):
            suffix = name + ('_butter' if plant == 'KernelPult' and i == 1 else
                             '_ice' if plant == 'FrostfirePea' and i == 1 else '')
            # Use the illustrated flight moment, not the source thumbnail (some of
            # those thumbnails are complete screenshots with zombies and HUD).
            flight_panel = panel
            # The document explicitly asks to replace strawberry/pomegranate silhouettes
            # with cherry. Its red-bullet reference supplies the matching round silhouette.
            if plant in ('CherryPeashooter', 'CherryRepeater'):
                flight_panel = sections['cherry_gatling']['panels'][0]
            full_panel = drawing_image(doc, flight_panel)
            w, h = full_panel.size
            incoming = extract_background(full_panel.crop((round(w * .015), round(h * .25),
                                                           round(w * .34), round(h * .91))))
            save(isolate_projectile(incoming), suffix + '_bullet',
                 0.5 if 'Pult' not in plant and 'Melon' not in plant else 0.7)
            panel_im = drawing_image(doc, panel)
            w, h = panel_im.size
            # Three illustrated moments run left to right. Exclude the label in the top left.
            for stage, left, right in [('impact', .345, .715), ('debris', .715, .995)]:
                im = panel_im.crop((round(w * left), round(h * .07), round(w * right), round(h * .97)))
                save(extract_background(im), suffix + '_' + stage, 1.15)
        manifest['profiles'][plant] = {'art': name, 'variants': len(panels)}
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    print(f'Imported {len(PROFILES)} shooters, {len(list(OUT.glob("*.png")))} sprites from Word.')


if __name__ == '__main__':
    main()
