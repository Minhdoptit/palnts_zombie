"""Create a self-contained Word gallery from the exported character images."""
from pathlib import Path
import json
from PIL import Image
from docx import Document
from docx.shared import Inches, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from zipfile import ZipFile

root = Path(__file__).resolve().parents[1] / 'Export_Anh_Man_Choi'
entries = json.loads((root / 'manifest.json').read_text(encoding='utf-8'))['entries']
doc = Document()
section = doc.sections[0]
section.top_margin = section.bottom_margin = Inches(.65)
style = doc.styles['Normal']
style.font.name = 'Arial'
style.font.size = Pt(10)
doc.add_heading('Ảnh nhân vật trong màn chơi', 0)
doc.add_paragraph('Scene_Game • Ảnh được nhúng trực tiếp trong file Word.')
doc.add_paragraph('Gồm các ảnh cây và zombie được nạp qua Resources trong cấu hình gameplay hiện tại. Phụ lục chứa ảnh bộ phận và atlas Spine gốc; đây là tài nguyên hình ảnh, không phải ảnh chụp phiên chơi.')

count = 0
def gallery(title, items):
    global count
    doc.add_heading(title, level=1)
    for start in range(0, len(items), 2):
        table = doc.add_table(rows=1, cols=2)
        table.autofit = False
        for cell, item in zip(table.rows[0].cells, items[start:start+2]):
            name = Path(item['image']).stem
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER
            p.add_run(name).bold = True
            file = root / item['image']
            with Image.open(file) as im:
                w, h = im.size
            scale = min(2.65 / w, 2.15 / h)
            p = cell.add_paragraph()
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER
            p.add_run().add_picture(str(file), width=Inches(w * scale), height=Inches(h * scale))
            p = cell.add_paragraph(item['source'])
            for run in p.runs:
                run.font.size = Pt(7)
            count += 1
        props = table.rows[0]._tr.get_or_add_trPr()
        props.append(OxmlElement('w:cantSplit'))
        doc.add_paragraph()

plants = [e for e in entries if 'Nhân vật cây — ảnh Resources' in e['groups'] and not Path(e['image']).stem.endswith('_parts')]
zombies = [e for e in entries if 'Nhân vật zombie — ảnh Resources' in e['groups']]
parts = [e for e in entries if Path(e['image']).stem.endswith('_parts') or (any('tài nguyên prefab/Spine' in g for g in e['groups']) and Path(e['image']).stem != 'shadow')]
gallery(f'Cây ({len(plants)})', plants)
doc.add_page_break()
gallery(f'Zombie ({len(zombies)})', zombies)
doc.add_page_break()
doc.add_paragraph('Atlas bên dưới chứa các mảnh dùng để dựng nhân vật bằng Spine; ảnh chưa được ghép thành tư thế hoàn chỉnh.')
gallery(f'Phụ lục: bộ phận và atlas nhân vật ({len(parts)})', parts)
output = root / 'ANH_NHAN_VAT.docx'
doc.save(output)
with ZipFile(output) as archive:
    embedded = [n for n in archive.namelist() if n.startswith('word/media/')]
    assert len(embedded) == count, (len(embedded), count)
    assert archive.testzip() is None
check = Document(output)
assert len(check.inline_shapes) == count
print(f'Created {output}\nPlants: {len(plants)}, zombies: {len(zombies)}, appendix: {len(parts)}, embedded images: {count}')
