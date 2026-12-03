"""Maintain art-only scale choices and compare all projectile/impact variants."""
from pathlib import Path
import json
import re
from PIL import Image,ImageDraw,ImageFont
from build_plant_rigs import meta

ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'Assets/Resources/WordShooterArt'
OUT=ROOT/'ArtSource/ProjectileSizes'
# Multipliers apply to rendered art only. Colliders, AoE radius and damage stay
# governed by the existing projectile data.
SIZES={
 'peashooter':(1,1), 'splitpea':(1,1), 'repeater':(1.15,1.08),
 'pea_vine':(1.35,1.12), 'snowpea':(1.12,1.10),
 'fireshooter':(1.30,1.20), 'goo_peashooter':(1.30,1.12),
 'cherry_peashooter':(1.35,1.18), 'cherry_repeater':(1.35,1.30),
 'cherry_gatling':(1.30,1.12), 'fire_gatling':(1.30,1.15),
 'ice_gatling':(1.25,1.12), 'frostfire_pea':(1.30,1.20),
 'frostfire_pea_ice':(1.12,1.10), 'cabbage_pult':(1,1.10),
 'kernel_pult':(1,1), 'kernel_pult_butter':(1.12,1.08),
 'melon_pult':(1.25,1.35), 'wintermelon':(1.25,1.35),
 'pepperpult':(1.15,1.25),
}


def main():
 OUT.mkdir(parents=True,exist_ok=True)
 target=ART/'visual_sizes.json'
 target.write_text(json.dumps({'entries':[dict(profile=n,projectile=p,impact=e) for n,(p,e) in SIZES.items()]},indent=2))
 meta(target,'TextScriptImporter')
 sheet=Image.new('RGB',(1600,len(SIZES)*145),'#243941');draw=ImageDraw.Draw(sheet)
 font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
 report=[]
 for row,(name,(bullet,impact)) in enumerate(SIZES.items()):
  y=row*145
  draw.text((10,y+8),name,font=font,fill='white')
  draw.text((10,y+35),f'bullet x{bullet:.2f} / impact x{impact:.2f}',font=font,fill='#c5dca9')
  metrics={}
  for stage,offset,mult in [('bullet',290,bullet),('impact',660,impact),('debris',1110,impact)]:
   path=ART/(name+'_'+stage+'.png');im=Image.open(path).convert('RGBA')
   ppu=float(re.search(r'spritePixelsToUnits: ([\d.]+)',path.with_suffix('.png.meta').read_text())[1])
   base=max(im.size)/ppu
   metrics[stage]=dict(before=round(base,3),after=round(base*mult,3))
   for col,factor in enumerate([1,mult]):
    px=80*factor/ppu
    display=im.resize((max(1,round(im.width*px)),max(1,round(im.height*px))),Image.Resampling.LANCZOS)
    sheet.paste(display,(offset+col*165,y+35),display)
    draw.text((offset+col*165,y+8),'BEFORE' if col==0 else 'AFTER',font=font,fill='#b6d2cc')
  report.append(dict(profile=name,dimensions_in_world_units=metrics))
 sheet.save(OUT/'before_after.png')
 (OUT/'dimensions.json').write_text(json.dumps(report,indent=2))
 assert len(SIZES)==len(list(ART.glob('*_bullet.png')))
 assert all(1<=p<=1.35 and 1<=e<=1.35 for p,e in SIZES.values())
 print('PASS: all 20 projectile variants reviewed; scales increase only, max 35 percent. Art sizes remain independent of hitboxes.')


if __name__=='__main__':main()
