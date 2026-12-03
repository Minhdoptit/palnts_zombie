"""Export Scene_Game texture dependencies and dynamically loaded gameplay images."""
from pathlib import Path
from collections import defaultdict, deque
from urllib.parse import quote
import re
import shutil
import json
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Export_Anh_Man_Choi'
OUT.mkdir(exist_ok=True)
scene = Path('Assets/Game/Scenes/Scene_Game.unity')
guid_map = {}
for meta in (ROOT / 'Assets').rglob('*.meta'):
    match = re.search(r'^guid: ([a-f0-9]{32})', meta.read_text(encoding='utf-8', errors='ignore'), re.M)
    if match:
        guid_map[match[1]] = meta.with_suffix('').relative_to(ROOT)

images = {'.png', '.jpg', '.jpeg', '.tga', '.psd', '.bmp', '.gif', '.tif', '.tiff'}
text_types = {'.unity', '.prefab', '.asset', '.mat', '.controller', '.anim', '.overridecontroller', '.atlas', '.txt', '.json', '.shader'}
cache = {}
unresolved = defaultdict(set)
def dependencies(path):
    if path not in cache:
        file = ROOT / path
        content = file.read_text(encoding='utf-8', errors='ignore') if file.is_file() and path.suffix in text_types else ''
        refs = set(re.findall(r'guid: ([a-f0-9]{32})', content))
        for guid in refs:
            if guid not in guid_map and not guid.startswith('0000000000000000'):
                unresolved[path.as_posix()].add(guid)
        cache[path] = {guid_map[g] for g in refs if g in guid_map}
    return cache[path]

found = defaultdict(set)
def walk(seeds, category):
    queue = deque(seeds)
    seen = set()
    while queue:
        path = queue.popleft()
        if path in seen:
            continue
        seen.add(path)
        if path.suffix.lower() in images:
            found[path].add(category)
        else:
            queue.extend(dependencies(path) - seen)

walk([scene], 'Ảnh khác trong scene: nền, UI, vật phẩm và tài nguyên liên quan')
scene_text = (ROOT / scene).read_text(encoding='utf-8')
categories = {
    'projectileEntries': 'Đạn', 'splatEntries': 'Hiệu ứng đạn va chạm',
    'plantEntries': 'Nhân vật cây — tài nguyên prefab/Spine',
    'plantEffectEntries': 'Hiệu ứng nhân vật cây',
    'sunEntries': 'Vật phẩm mặt trời', 'zombieEntries': 'Nhân vật zombie — tài nguyên prefab/Spine',
    'vfxEntries': 'Hiệu ứng nhân vật zombie',
}
for field, category in categories.items():
    for block in re.finditer(r'^  ' + field + r':\s*\n(.*?)(?=^  [A-Za-z_]|^---|\Z)', scene_text, re.M | re.S):
        seeds = [guid_map[g] for g in re.findall(r'prefab:.*?guid: ([a-f0-9]{32})', block[1]) if g in guid_map]
        walk(seeds, category)

runtime = (ROOT / 'Assets/Game/Scripts/VFX/RuntimeVisualLibrary.cs').read_text(encoding='utf-8')
resource_names = set(re.findall(r'"((?:FusionSprites|Projectiles)/[^"\n]+)"', runtime))
resource_names.update('ZombiePreviews/' + n for n in re.findall(r'"(\d{4}_[^"]+)"', runtime))
resource_names.update(['FusionSprites/cherry_peashooter_parts', 'Projectiles/melon_particles'])
missing = []
for name in sorted(resource_names):
    matches = [p.relative_to(ROOT) for p in (ROOT / 'Assets/Resources').glob(name + '.*') if p.suffix.lower() in images]
    if not matches:
        missing.append(name)
    for path in matches:
        category = ('Nhân vật cây — ảnh Resources' if name.startswith('FusionSprites/') else
                    'Nhân vật zombie — ảnh Resources' if name.startswith('ZombiePreviews/') else
                    'Hiệu ứng đạn: mảnh dưa' if name.endswith('melon_particles') else 'Đạn — ảnh Resources')
        found[path].add(category)

entries = []
for path, groups in sorted(found.items(), key=lambda item: item[0].as_posix()):
    target = OUT / 'images' / path
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(ROOT / path, target)
    entries.append({'source': path.as_posix(), 'image': target.relative_to(OUT).as_posix(), 'groups': sorted(groups)})

# Export the procedural particle texture using the same formula as MakeDiamond.
diamond = Image.new('RGBA', (64, 64))
for y in range(64):
    for x in range(64):
        dx, dy = abs((x + .5) / 64 * 2 - 1), abs((y + .5) / 64 * 2 - 1)
        diamond.putpixel((x, 63-y), (255, 255, 255, round(max(0, min(1, (1-dx-dy)*32))*255)))
generated = OUT / 'images/runtime/diamond.png'
generated.parent.mkdir(parents=True, exist_ok=True)
diamond.save(generated)
entries.append({'source': 'Assets/Game/Scripts/VFX/CharacterEffects.cs: MakeDiamond', 'image': 'images/runtime/diamond.png', 'groups': ['Hiệu ứng tạo bằng code — texture xuất lại']})

lines = ['# Ảnh trong màn chơi Scene_Game', '',
         f'Tổng cộng **{len(found)} ảnh gốc** được sao chép nguyên bản và **1 texture hiệu ứng xuất từ công thức trong code**.', '',
         'Phạm vi: scene `Assets/Game/Scenes/Scene_Game.unity`, các dependency của prefab/pool và ảnh được nạp động qua Resources trong code gameplay. Đây là danh mục tài nguyên theo cấu hình hiện có; không phải ảnh chụp các đối tượng đang xuất hiện trong một phiên Play.', '',
         'Ảnh Spine là atlas chứa nhiều bộ phận/frame, không phải ảnh nhân vật đã ghép. Ảnh Resources được dùng để thay thế hình nhân vật khi chạy; atlas gốc vẫn được liệt kê để đối chiếu. Hiệu ứng nhấp nháy, đổi màu, rung, co giãn và chuyển động do code/animation không có ảnh riêng.', '',
         'Giữ file Markdown cùng thư mục `images` để xem được toàn bộ ảnh khi di chuyển bản xuất.', '']
grouped = defaultdict(list)
for entry in entries:
    groups = [g for g in entry['groups'] if not g.startswith('Ảnh khác')] or entry['groups']
    for group in groups:
        grouped[group].append(entry)
for group, items in sorted(grouped.items()):
    lines += [f'## {group} ({len(items)})', '']
    for item in items:
        title = Path(item['image']).stem
        lines += [f'### {title}', '', f"Nguồn: `{item['source']}`", '', f"![{title}]({quote(item['image'], safe='/')})", '']
lines += ['## Hiệu ứng và ảnh fallback tạo lúc chạy', '',
          '- `CharacterEffects.PlayBurst` và `PlayFusion`: dùng texture diamond ở trên, đổi màu và di chuyển hạt bằng code. Đạn cherry cũng gọi burst này.',
          '- `CharacterEffects.PlayMelonBurst`: cắt `melon_particles.png` thành 9 mảnh và tạo chuyển động văng.',
          '- `CherryPlantRig`: cắt `cherry_peashooter_parts.png` thành 4 bộ phận để ghép và animate.',
          '- `RuntimeVisualLibrary.CreateOrbSprite`: tự vẽ đạn tròn khi sprite bị thiếu; màu xanh lá, băng, lửa, độc hoặc cherry tùy loại. Đây là fallback, không phải file ảnh gốc.', '',
          '### Đường dẫn Resources chưa có file ảnh', '',
          *[f'- `{name}` — code chuyển sang sprite fallback khi không nạp được.' for name in missing], '']
lines += ['## Tham chiếu tài nguyên không có trong project', '',
          'Một số prefab vẫn tham chiếu GUID không tìm được trong Assets hiện tại. Các ảnh/atlas đứng sau những tham chiếu này không thể trích xuất; đặc biệt có prefab hiệu ứng va chạm đạn. Bảng dưới ghi nguồn để đối chiếu, không suy đoán ảnh còn thiếu.', '',
          '| Tài nguyên nguồn | GUID không tìm thấy |', '|---|---|']
for source, guids in sorted(unresolved.items()):
    lines.append(f"| `{source}` | " + ', '.join(f'`{g}`' for g in sorted(guids)) + ' |')
lines.append('')
(OUT / 'ANH_MAN_CHOI.md').write_text('\n'.join(lines), encoding='utf-8')
(OUT / 'manifest.json').write_text(json.dumps({'scene': scene.as_posix(), 'original_count': len(found), 'entries': entries, 'missing_resources': missing}, ensure_ascii=False, indent=2), encoding='utf-8')
for entry in entries:
    assert (OUT / entry['image']).is_file(), entry
print(json.dumps({'original_images': len(found), 'exported_textures': 1, 'unresolved_sources': len(unresolved), 'missing_resources': missing}, ensure_ascii=True, indent=2))
