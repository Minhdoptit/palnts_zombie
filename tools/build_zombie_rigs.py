"""Slice zombie cutout atlases and assemble them using original-image landmarks.

All anatomical anchors are reference UVs. Imported cutouts use uniform scaling;
source texture PPU determines final world dimensions. Artwork is never repainted.
"""
from pathlib import Path
import json
import re
import shutil
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from build_plant_rigs import meta, vec, world_pose

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'ArtSource/ZombieRigs'
OUT=ROOT/'Assets/Resources/ZombieRigs'
ROLES=['head','jaw','torso','upper_arm','forearm','back_arm','thigh','shin','back_leg','accessory','secondary','accent']
SOURCES={'basic':'0000_NormalZombie','cone':'0002_ConeZombie','bucket':'0004_BucketZombie',
         'ironcone':'0087_IronConeZombie','gargantuar':'0035_Gargantuar','imp':'0037_ImpZombie'}
SIGNATURES={'basic':'Ragtime shuffle','cone':'Traffic wobble','bucket':'Tin-can rhythm',
            'ironcone':'Steel metronome','gargantuar':'Earthshaker','imp':'Mischief skitter'}


def landmarks(name):
    # parent / articulation point / visible center / original UV bounding size / depth
    data=[
        [2,(.46,.34),(.32,.195),(.61,.37),4],
        [0,(.42,.30),(.29,.33),(.37,.13),5],
        [-1,(.63,.63),(.59,.46),(.60,.46),1],
        [2,(.70,.36),(.66,.49),(.32,.34),3],
        [3,(.61,.62),(.54,.72),(.32,.23),4],
        [2,(.43,.35),(.37,.53),(.28,.43),0],
        [2,(.70,.64),(.76,.70),(.30,.27),2],
        [6,(.80,.78),(.75,.88),(.50,.26),3],
        [2,(.55,.64),(.55,.80),(.40,.36),0],
        [2,(.47,.34),(.40,.46),(.20,.28),2],
        [2,(.63,.63),(.63,.63),(.10,.10),0],
    ]
    if name in ('cone','bucket','ironcone'):
        top=.20 if name!='bucket' else .13
        for p in data:
            p[1]=(p[1][0],top+p[1][1]*(1-top))
            p[2]=(p[2][0],top+p[2][1]*(1-top))
            p[3]=(p[3][0],p[3][1]*(1-top))
        gear={'cone':((.38,.15),(.62,.31)), 'bucket':((.35,.19),(.70,.39)),
              'ironcone':((.33,.20),(.57,.40))}
        center,size=gear[name]
        data[9]=[0,data[0][1],center,size,6]
    if name=='imp':
        data=[
            [2,(.52,.45),(.43,.235),(.77,.47),4],
            [0,(.50,.38),(.33,.415),(.50,.16),5],
            [-1,(.59,.76),(.55,.60),(.76,.46),1],
            [2,(.66,.49),(.48,.58),(.38,.24),3],
            [3,(.38,.65),(.23,.71),(.35,.23),4],
            [2,(.40,.48),(.24,.59),(.34,.30),0],
            [2,(.67,.76),(.69,.83),(.28,.23),2],
            [6,(.72,.88),(.71,.94),(.37,.16),3],
            [2,(.47,.76),(.46,.875),(.32,.25),0],
            [0,(.43,.10),(.42,.055),(.60,.13),5],
            [2,(.59,.76),(.59,.76),(.10,.10),0],
        ]
    if name=='gargantuar':
        data=[
            [2,(.30,.41),(.20,.285),(.38,.32),4],
            [0,(.28,.39),(.19,.425),(.28,.115),5],
            [-1,(.52,.65),(.49,.405),(.59,.52),1],
            [2,(.65,.29),(.66,.40),(.31,.36),3],
            [3,(.67,.49),(.59,.60),(.32,.35),5],
            [2,(.28,.44),(.22,.55),(.24,.29),0],
            [2,(.60,.65),(.60,.735),(.31,.27),2],
            [6,(.61,.82),(.58,.89),(.41,.24),3],
            [2,(.40,.65),(.38,.80),(.33,.36),0],
            [4,(.59,.70),(.49,.76),(.98,.30),4],
            [2,(.68,.31),(.71,.22),(.34,.43),0],
        ]
    # Shoes/feet have their own cutouts: scaling an entire shin to shoe width
    # lengthens the leg and changes the original zombie's proportions.
    if name not in ('imp','gargantuar'):
        top=.20 if name in ('cone','ironcone') else .13 if name=='bucket' else 0
        def uv(x,y):return (x,top+y*(1-top))
        def size(x,y):return (x,y*(1-top))
        data[7][2]=uv(.80,.835);data[7][3]=size(.24,.20)
        data[8][2]=uv(.55,.765);data[8][3]=size(.27,.31)
        data += [[7,uv(.79,.91),uv(.75,.94),size(.50,.13),1],
                 [8,uv(.52,.91),uv(.53,.925),size(.43,.13),0]]
        for i,order in {0:5,1:6,2:4,3:3,4:2,5:0,6:1,7:0,8:0,9:7 if name!='basic' else 5}.items():
            data[i][4]=order
        data[3][2]=(data[3][2][0]-.025,data[3][2][1]+.02*(1-top))
    elif name=='imp':
        data[0][3]=(1.04,.54)
        data[2][3]=(.68,.40)
        data[7][2]=(.70,.91);data[7][3]=(.16,.13)
        data[8][2]=(.47,.83);data[8][3]=(.25,.21)
        data += [[7,(.70,.96),(.68,.975),(.40,.09),1],
                 [8,(.46,.95),(.45,.975),(.36,.09),0]]
        for i,order in {0:5,1:6,2:4,3:3,4:2,5:0,6:1,7:0,8:0,9:6}.items():data[i][4]=order
    else:
        data[7][2]=(.61,.85);data[7][3]=(.26,.20)
        data[8][2]=(.40,.77);data[8][3]=(.28,.27)
        data += [[7,(.60,.92),(.59,.94),(.42,.14),2],
                 [8,(.39,.89),(.38,.915),(.35,.14),0]]
        data[3][4]=4;data[4][4]=3
        data[4][2]=(.635,.62)
        data[9][2]=(.15,.76);data[9][3]=(.30,.30)
    # Reuse two intact wooden shaft cutouts to restore the original long club
    # without stretching its nails, crossbars or wood grain.
    if name=='gargantuar':
        data += [[9,(.59,.70),(.45,.76),(.50,.10),3],
                 [9,(.59,.70),(.78,.76),(.50,.10),3]]
    else:
        data += [[2,data[2][1],data[2][1],(.01,.01),0],
                 [2,data[2][1],data[2][1],(.01,.01),0]]
    return data


def config(name):
    ref=ROOT/'Assets/Resources/ZombiePreviews'/(SOURCES[name]+'.png')
    w,h=Image.open(ref).size
    ppu=float(re.search(r'spritePixelsToUnits: ([\d.]+)',ref.with_suffix('.png.meta').read_text())[1])
    data=landmarks(name)
    def point(uv): return np.array([(uv[0]-.5)*w/ppu,(1-uv[1])*h/ppu])
    parts=[]
    roles=ROLES[:11]+['front_foot','back_foot','weapon_mid','weapon_tip']
    for i,(parent,anchor,center,size,order) in enumerate(data):
        anchor_point=point(anchor)
        parent_point=point(data[parent][1]) if parent>=0 else np.zeros(2)
        resource='weapon_tail' if i>=13 and name=='gargantuar' else 'secondary' if i>=13 else roles[i]
        parts.append(dict(name=roles[i],sprite=f'ZombieRigs/{name}/{resource}',parent=parent,order=order,
            anchor=vec(*(anchor_point-parent_point)),center=vec(*(point(center)-anchor_point)),
            size=vec(size[0]*w/ppu,size[1]*h/ppu),visible=(i not in (10,13,14) or name=='gargantuar')))
    centers=world_pose(parts)
    bounds=[]
    for p,center in zip(parts,centers):
        if not p['visible']: continue
        im=Image.open(ROOT/'Assets/Resources'/(p['sprite']+'.png'))
        fit=min(p['size']['x']/im.width,p['size']['y']/im.height)
        bounds.append([center[0]-im.width*fit/2,center[1]-im.height*fit/2,
                       center[0]+im.width*fit/2,center[1]+im.height*fit/2])
    floor=min(b[1] for b in bounds)
    scale=(h/ppu)/(max(b[3] for b in bounds)-floor)
    for p in parts:
        for field in ('anchor','center','size'):
            p[field]={axis:round(float(value)*scale,6) for axis,value in p[field].items()}
        if p['parent']<0: p['anchor']['y']=round(p['anchor']['y']-floor*scale,6)
    calibrate_limb_pivots(parts)
    centers=world_pose(parts)
    bounds=[]
    for p,center in zip(parts,centers):
        if not p['visible']:continue
        im=Image.open(ROOT/'Assets/Resources'/(p['sprite']+'.png'))
        fit=min(p['size']['x']/im.width,p['size']['y']/im.height)
        bounds.append((center[1]-im.height*fit/2,center[1]+im.height*fit/2))
    floor=min(b[0] for b in bounds)
    factor=(h/ppu)/(max(b[1] for b in bounds)-floor)
    for p in parts:
        for field in ('anchor','center','size'):
            p[field]={axis:float(value)*factor for axis,value in p[field].items()}
        if p['parent']<0:p['anchor']['y']-=floor*factor
    return dict(name=name,signature=SIGNATURES[name],source=SOURCES[name],sourceWidth=w/ppu,
        height=h/ppu,armored=name in ('cone','bucket','ironcone'),heavy=name=='gargantuar',
        tempo=1.4 if name=='gargantuar' else 5.2 if name=='imp' else 2.5,
        parts=parts,accent=f'ZombieRigs/{name}/accent')


def calibrate_limb_pivots(parts):
    """Put rotation centers inside actual painted limb ends, not guessed UVs.

    Preserve every resting sprite center and uniform size. Child translations
    are recomputed after moving a pivot, so changing the elbow cannot pull the
    hand away from its sleeve.
    """
    centers=world_pose(parts)
    pivots=[]
    for i,p in enumerate(parts):
        pivots.append(centers[i]-np.array([p['center']['x'],p['center']['y']]))
    def endpoint(i,bottom=False):
        p=parts[i];im=Image.open(ROOT/'Assets/Resources'/(p['sprite']+'.png'))
        a=np.array(im.getchannel('A'));yy,xx=np.nonzero(a>160)
        target=np.quantile(yy,.88 if bottom else .12)
        band=(yy>=target) if bottom else (yy<=target)
        px=float(np.median(xx[band]));py=float(np.median(yy[band]))
        fit=min(p['size']['x']/im.width,p['size']['y']/im.height)
        return centers[i]+np.array([(px-im.width/2)*fit,(im.height/2-py)*fit])
    for i in (3,5,6,8):pivots[i]=endpoint(i)
    # Match hinge endpoints on both sprites and translate only the downstream
    # limb; the artwork itself is never stretched.
    for parent,child in ((3,4),(6,7),(7,11),(8,12)):
        attach=endpoint(parent,True)
        delta=attach-endpoint(child)
        centers[child]+=delta
        pivots[child]=attach
        if child==7:
            centers[11]+=delta;pivots[11]+=delta
    for i,p in enumerate(parts):
        parent=p['parent']
        anchor=pivots[i]-(pivots[parent] if parent>=0 else np.zeros(2))
        center=centers[i]-pivots[i]
        p['anchor']=vec(*map(float,anchor));p['center']=vec(*map(float,center))


def slice_atlas(entry):
    name=entry['name']
    atlas=SOURCE/(name+'_atlas.png')
    if not atlas.exists(): shutil.copy2(entry['path'],atlas)
    im=Image.open(atlas).convert('RGBA')
    a=np.array(im.getchannel('A'))
    h,w=a.shape
    count,labels,stats,centers=cv2.connectedComponentsWithStats((a>160).astype('uint8'),8)
    boxes=[]
    for row in range(4):
        ids=[i for i in range(1,count) if row*h/4<=centers[i,1]<(row+1)*h/4]
        main=sorted(ids,key=lambda i:stats[i,4],reverse=True)[:3]
        assert len(main)==3,(name,row,'missing parts')
        main.sort(key=lambda i:centers[i,0])
        groups=[[i] for i in main]
        for i in ids:
            if i in main or stats[i,4]<60: continue
            nearest=min(range(3),key=lambda j:np.linalg.norm(centers[i]-centers[main[j]]))
            groups[nearest].append(i)
        for group in groups:
            boxes.append((max(0,int(min(stats[i,0] for i in group))-4),
                max(0,int(min(stats[i,1] for i in group))-4),
                min(w,int(max(stats[i,0]+stats[i,2] for i in group))+4),
                min(h,int(max(stats[i,1]+stats[i,3] for i in group))+4)))
    dest=OUT/name
    dest.mkdir(parents=True,exist_ok=True)
    meta(dest,folder=True)
    for role,box in zip(ROLES,boxes):
        p=dest/(role+'.png');im.crop(box).save(p);meta(p,ppu=100)
    for role,foot,split in [('shin','front_foot',.72 if name!='imp' else .78),
                            ('back_leg','back_foot',.78 if name!='imp' else .80)]:
        p=dest/(role+'.png');piece=Image.open(p)
        cut=round(piece.height*split)
        # Extract intact shoe/foot pixels and rounded shin overlap from the atlas.
        piece.crop((0,max(0,cut-6),piece.width,piece.height)).save(dest/(foot+'.png'))
        piece.crop((0,0,piece.width,min(piece.height,cut+6))).save(p)
        meta(dest/(foot+'.png'),ppu=100)
    if name=='gargantuar':
        p=dest/'accessory.png';club=Image.open(p)
        tail=club.crop((round(club.width*.36),0,club.width,club.height))
        a=np.array(tail.getchannel('A'));yy,xx=np.nonzero(a>160)
        tail=tail.crop((xx.min(),yy.min(),xx.max()+1,yy.max()+1))
        tail.save(dest/'weapon_tail.png');meta(dest/'weapon_tail.png',ppu=100)
        club.crop((0,0,round(club.width*.40),club.height)).save(p)
    c=config(name)
    p=dest/'rig.json';p.write_text(json.dumps(c,indent=2));meta(p,'TextScriptImporter')
    return c


def preview(configs):
    sheet=Image.new('RGB',(1800,650),'#26363f')
    d=ImageDraw.Draw(sheet)
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
    for index,c in enumerate(configs):
        x=index%3*600;y=index//3*325
        d.text((x+10,y+5),c['name']+' / '+c['signature'],font=font,fill='white')
        d.text((x+40,y+32),'SOURCE',font=font,fill='#bddbbd')
        d.text((x+330,y+32),'ARTICULATED',font=font,fill='#bddbbd')
        ref=Image.open(ROOT/'Assets/Resources/ZombiePreviews'/(c['source']+'.png')).convert('RGBA')
        ref.thumbnail((260,250));sheet.paste(ref,(x+150-ref.width//2,y+310-ref.height),ref)
        canvas=Image.new('RGBA',(700,700));centers=world_pose(c['parts'])
        for i in sorted(range(len(c['parts'])),key=lambda i:c['parts'][i]['order']):
            p=c['parts'][i]
            if not p['visible']:continue
            im=Image.open(ROOT/'Assets/Resources'/(p['sprite']+'.png'))
            factor=min(p['size']['x']/im.width,p['size']['y']/im.height)*200
            im=im.resize((max(1,round(im.width*factor)),max(1,round(im.height*factor))),Image.Resampling.LANCZOS)
            cx,cy=centers[i];canvas.alpha_composite(im,(round(350+cx*200-im.width/2),round(650-cy*200-im.height/2)))
        alpha=np.array(canvas.getchannel('A'));yy,xx=np.nonzero(alpha>160)
        canvas=canvas.crop((xx.min(),yy.min(),xx.max()+1,yy.max()+1));canvas.thumbnail((260,250))
        sheet.paste(canvas,(x+445-canvas.width//2,y+310-canvas.height),canvas)
    sheet.save(SOURCE/'proportion_review.png')


def main():
    SOURCE.mkdir(parents=True,exist_ok=True);OUT.mkdir(parents=True,exist_ok=True);meta(OUT,folder=True)
    entries=json.loads((SOURCE/'generation.json').read_text(encoding='utf-8-sig'))
    configs=[slice_atlas(entry) for entry in entries]
    preview(configs)
    template=ROOT/'tools/zombie_rig_preview.template.html'
    if template.exists():
        (SOURCE/'preview.html').write_text(template.read_text(encoding='utf-8').replace('/*RIG_DATA*/',json.dumps(configs)),encoding='utf-8')
    print(f'Built {len(configs)} zombie rigs / {len(list(OUT.glob("*/*.png")))} extracted parts.')


if __name__=='__main__':main()
