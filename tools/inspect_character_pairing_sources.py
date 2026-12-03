"""Read the actual Word drawings and prepare inspection sheets and source metadata."""
from pathlib import Path
from hashlib import sha256
import json
from PIL import Image, ImageDraw, ImageFont
from docx import Document

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Export_Anh_Man_Choi'/'doi_chieu_ghep_dan'
OUT.mkdir(exist_ok=True)
NS={'a':'http://schemas.openxmlformats.org/drawingml/2006/main'}

def extract_drawing(doc,drawing,prefix):
    blip=drawing.xpath('.//a:blip')[0]
    rid=blip.get('{http://schemas.openxmlformats.org/officeDocument/2006/relationships}embed')
    blob=doc.part.related_parts[rid].blob
    name=f'{prefix}_{sha256(blob).hexdigest()[:16]}.png'
    path=OUT/name
    if not path.exists(): path.write_bytes(blob)
    rects=drawing.xpath('.//a:srcRect')
    return {'image':name,'crop':dict(rects[0].attrib) if rects else None}

def preview(record):
    im=Image.open(OUT/record['image']).convert('RGBA')
    if record.get('crop'):
        c=record['crop']; w,h=im.size
        im=im.crop((round(w*int(c.get('l',0))/100000),round(h*int(c.get('t',0))/100000),round(w*(1-int(c.get('r',0))/100000)),round(h*(1-int(c.get('b',0))/100000))))
    return im

characters=[]
doc=Document(ROOT/'Export_Anh_Man_Choi/ANH_NHAN_VAT.docx')
for table in doc.tables:
    for row in table.rows:
        for cell in row.cells:
            drawings=cell._tc.xpath('.//w:drawing')
            if not drawings: continue
            characters.append({'name':cell.paragraphs[0].text,'source':cell.paragraphs[-1].text,**extract_drawing(doc,drawings[0],'character')})
assert len(characters)==42
bullets=[]
doc=Document(ROOT/'Export_Dan_Web_Va_Sang_Tao/91_LOAI_DAN_MOI_LOAI_CO_HINH_NO_VO_RIENG.docx')
current=None
for p in doc.paragraphs:
    if p.style.name=='Heading 1':
        current={'id':len(bullets)+1,'name':p.text,'paragraphs':[],'pictures':[]}; bullets.append(current)
    elif current:
        if p.text: current['paragraphs'].append(p.text)
        for drawing in p._p.xpath('.//w:drawing'):
            current['pictures'].append(extract_drawing(doc,drawing,'bullet'))
assert len(bullets)==91
assert all(any(pic['crop'] is not None for pic in b['pictures']) for b in bullets)
(OUT/'word_sources.json').write_text(json.dumps({'characters':characters,'bullets':bullets},ensure_ascii=False,indent=2),encoding='utf-8')
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
for start in range(0,42,12):
    sheet=Image.new('RGB',(1080,1200),'#eeeeee')
    draw=ImageDraw.Draw(sheet)
    for j,record in enumerate(characters[start:start+12]):
        x=(j%3)*360; y=(j//3)*300
        draw.text((x+10,y+5),record['name'],font=font,fill='black')
        im=preview(record); im.thumbnail((330,260))
        sheet.paste(im,(x+(360-im.width)//2,y+32+(260-im.height)//2),im)
    sheet.save(OUT/f'characters_inspect_{start//12+1:02d}.png')
print(json.dumps({'characters':len(characters),'bullets':len(bullets),'inspection_sheets':4}))
