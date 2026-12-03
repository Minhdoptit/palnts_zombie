"""Render real rig hierarchies and measure opaque cutout joint gaps across poses."""
from pathlib import Path
import argparse
import json
import math
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

import build_plant_rigs as build

OUT = build.SOURCE
PPU = 200
CANVAS = 600


def pose(c, wave=0, kick=0, charge=0, rear=False, bounce=0):
    parts = c['parts']
    nodes = [dict(x=p['anchor']['x'], y=p['anchor']['y'], r=0, sx=1, sy=1) for p in parts]
    if c['kind'] == 'pult':
        nodes[0].update(sx=1+kick*.075, sy=1-kick*.06)
        nodes[1]['r'] = wave*c['sway'] + charge*(14+c['recoil']*2) - kick*(28+c['recoil']*7)
        nodes[2]['r'] = wave*-5
    else:
        nodes[0]['x'] -= kick*.055*c['recoil']
        nodes[0]['y'] += wave*.018
        nodes[0]['r'] = wave*c['sway'] + bounce*5*c['recoil']
        nodes[1]['x'] -= kick*.06*c['recoil']
        nodes[1].update(sx=1-kick*.22, sy=1+kick*.12)
        if c['kind'] == 'gatling':
            nodes[1]['r'] = kick*3 + wave*.6
            nodes[1]['y'] += kick*.012
        if c['name'] == 'goo_peashooter':
            nodes[0].update(sx=1+wave*.035+kick*.05, sy=1-wave*.025-kick*.05)
        if c['name'] in ('repeater', 'cherry_repeater'):
            nodes[1]['x'] -= abs(bounce)*.035
        if c['name'] == 'splitpea':
            nodes[4]['r'] = -wave*3-(kick*9 if rear else 0)
        if c['name'] == 'pea_vine':
            nodes[0].update(sx=1+kick*.07, sy=1-kick*.06)
        nodes[2]['r'] = wave*1.8+kick*2
    nodes[3]['r'] = wave*3-kick*5
    if c['name'] != 'splitpea':
        nodes[4]['r'] = -wave*3.8+kick*5
    matrices = {}
    def matrix(i):
        if i in matrices:
            return matrices[i]
        n = nodes[i]
        r = math.radians(n['r'])
        m = np.array([[math.cos(r)*n['sx'], -math.sin(r)*n['sy'], n['x']],
                      [math.sin(r)*n['sx'], math.cos(r)*n['sy'], n['y']], [0, 0, 1]])
        if parts[i]['parent'] >= 0:
            m = matrix(parts[i]['parent']) @ m
        matrices[i] = m
        return m
    return [matrix(i) for i in range(5)]


def render(c, wave=0, kick=0, charge=0, rear=False, bounce=0):
    transforms = pose(c, wave, kick, charge, rear, bounce)
    image = Image.new('RGBA', (CANVAS, CANVAS))
    masks = [None]*5
    for i in sorted(range(5), key=lambda i:c['parts'][i]['order']):
        p = c['parts'][i]
        source = np.array(Image.open(build.ROOT/'Assets/Resources'/(p['sprite']+'.png')).convert('RGBA'))
        h,w = source.shape[:2]
        fit = min(p['size']['x']/w, p['size']['y']/h)
        local = np.array([[fit,0,p['center']['x']-w*fit/2],
                          [0,-fit,p['center']['y']+h*fit/2], [0,0,1]])
        view = np.array([[PPU,0,CANVAS/2],[0,-PPU,CANVAS-50],[0,0,1]])
        m = view @ transforms[i] @ local
        warped = cv2.warpAffine(source, m[:2], (CANVAS,CANVAS), flags=cv2.INTER_LINEAR)
        masks[i] = warped[:,:,3] > 160
        if not (c['kind']=='pult' and kick>0):
            image.alpha_composite(Image.fromarray(warped))
        elif i != 2:
            image.alpha_composite(Image.fromarray(warped))
    return image, masks


def gaps(c, masks, loaded=True):
    pairs = [(0,2),(1,0)]
    # The stem can attach through either overlapping leaf, as in the reference.
    # Test connection of the whole foot, not a false requirement for the stem
    # to intersect both leaves separately.
    if c['name']!='splitpea' and c['kind'] not in ('pult','vine'):
        masks = masks + [masks[3]|masks[4], masks[2]|masks[4], masks[2]|masks[3]]
        pairs += [(2,5),(3,6),(4,7)]
    if c['name']=='splitpea': pairs=[(0,2),(1,0),(2,3),(4,0)]
    if c['kind']=='pult': pairs=[(1,0),(3,0),(4,0)]+([(2,1)] if loaded else [])
    if c['kind']=='vine': pairs=[(1,0),(2,0),(3,0),(4,0)]
    results=[]
    for a,b in pairs:
        distance=cv2.distanceTransform((~masks[a]).astype('uint8'),cv2.DIST_L2,cv2.DIST_MASK_PRECISE)
        gap=float(distance[masks[b]].min())/PPU
        results.append(dict(parts=[a,b],gap=round(gap,4)))
    return results


def comparison(configs, label):
    sheet=Image.new('RGB',(1500,6*310),'#263e47')
    draw=ImageDraw.Draw(sheet)
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
    def crop_opaque(im):
        alpha=np.array(im.getchannel('A'))
        yy,xx=np.nonzero(alpha>160)
        return im.crop((xx.min(),yy.min(),xx.max()+1,yy.max()+1))
    for n,c in enumerate(configs):
        x,y=n%3*500,n//3*310
        draw.text((x+8,y+5),c['name'],font=font,fill='white')
        draw.text((x+60,y+32),'SOURCE',font=font,fill='#cdddbd')
        draw.text((x+305,y+32),'CALIBRATED',font=font,fill='#cdddbd')
        original=Image.open(build.ROOT/'Assets/Resources/WordShooterArt'/(c['name']+'_plant.png')).convert('RGBA')
        assembled,_=render(c)
        for im,cx in ((original,120),(assembled,365)):
            im=crop_opaque(im)
            im.thumbnail((230,230))
            sheet.paste(im,(x+cx-im.width//2,y+290-im.height),im)
    sheet.save(OUT/f'proportion_audit_{label}.png')


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--label',default='after')
    args=parser.parse_args()
    configs=[json.loads(p.read_text()) for p in build.OUT.glob('*/rig.json')]
    configs.sort(key=lambda c:list(build.STYLE).index(c['name']))
    poses=[('rest',0,0,0,0),('idle_left',-1,0,0,0),('idle_right',1,0,0,0),
           ('fire_left',-1,1,0,0),('fire_right',1,1,0,0),('windup',0,0,1,0),
           ('recoil_spring',1,.45,0,.45),('recoil_return',-1,.15,0,-.15)]
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',15)
    sheet=Image.new('RGB',(len(poses)*250,len(configs)*220),'#263e47')
    draw=ImageDraw.Draw(sheet)
    results={}
    for row,c in enumerate(configs):
        record={}
        for col,(name,wave,kick,charge,bounce) in enumerate(poses):
            image,masks=render(c,wave,kick,charge,rear=True,bounce=bounce)
            image.thumbnail((220,220))
            sheet.paste(image,(col*250+15,row*220+12),image)
            draw.text((col*250+8,row*220+3),c['name']+' / '+name,font=font,fill='white')
            record[name]=gaps(c,masks,loaded=not kick)
        results[c['name']]=record
    (OUT/f'joint_audit_{args.label}.json').write_text(json.dumps(results,indent=2))
    sheet.save(OUT/f'joint_poses_{args.label}.png')
    issues=[]
    for name,poses in results.items():
        for p,checks in poses.items():
            for check in checks:
                if check['gap']>.025: issues.append((name,p,check))
    comparison(configs,args.label)
    print(json.dumps({'label':args.label,'rigs':len(configs),'poses':len(poses),'gaps_over_0.025_units':issues},indent=2))
    if issues:
        sys.exit(1)


if __name__=='__main__': main()
