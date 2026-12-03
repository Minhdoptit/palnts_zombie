"""Check actual cutout joints at rest, gait extremes, bite and hit poses."""
import json
import math
from pathlib import Path

import cv2
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import build_zombie_rigs as build

PPU=220
SIZE=800


def render(c,stride=0,bite=0,hit=0):
    parts=c['parts'];nodes=[dict(x=p['anchor']['x'],y=p['anchor']['y'],r=0) for p in parts]
    nodes[2]['y']+=abs(stride)*.008*c['height']
    nodes[2]['r']=stride*(.6 if c['heavy'] else 1.2)+bite*2
    nodes[0]['r']=-stride*1.2+hit*2
    nodes[0]['x']-=bite*.012*c['height']
    nodes[1]['r']=bite*7
    swing=9 if c['heavy'] else 20 if c['name']=='imp' else 15
    knee=max(0,-stride)*swing*1.1
    nodes[3]['r']=-stride*swing+bite*3
    nodes[4]['r']=stride*swing*.45-bite*6
    nodes[5]['r']=stride*swing
    nodes[6]['r']=stride*swing
    nodes[7]['r']=knee
    nodes[8]['r']=-stride*swing
    nodes[11]['r']=-stride*swing-knee
    nodes[12]['r']=stride*swing
    if c['name']=='basic':nodes[9]['r']=-stride*7
    if c['name']=='cone':nodes[9]['r']=-stride*2+hit*5
    if c['name']=='bucket':nodes[9]['r']=stride*1.2+hit*3
    if c['name']=='ironcone':nodes[9]['r']=-stride*.7+hit*1.5
    if c['heavy']:
        nodes[4]['r']=stride*2+bite*12;nodes[9]['r']=-stride*1.2;nodes[10]['r']=-stride*2.5
    if c['name']=='imp':
        nodes[3]['r']=-stride*swing+bite*4;nodes[5]['r']=stride*swing;nodes[9]['r']=stride*3
    cache={}
    def joint(i):
        if i not in cache:
            n=nodes[i];r=math.radians(n['r']);m=np.array([[math.cos(r),-math.sin(r),n['x']],
                [math.sin(r),math.cos(r),n['y']],[0,0,1]])
            cache[i]=joint(parts[i]['parent'])@m if parts[i]['parent']>=0 else m
        return cache[i]
    image=Image.new('RGBA',(SIZE,SIZE));masks=[None]*len(parts)
    for i in sorted(range(len(parts)),key=lambda i:parts[i]['order']):
        p=parts[i];im=np.array(Image.open(build.ROOT/'Assets/Resources'/(p['sprite']+'.png')).convert('RGBA'))
        h,w=im.shape[:2];fit=min(p['size']['x']/w,p['size']['y']/h)
        uv=np.array([[fit,0,p['center']['x']-w*fit/2],[0,-fit,p['center']['y']+h*fit/2],[0,0,1]])
        camera=np.array([[PPU,0,SIZE/2],[0,-PPU,SIZE-40],[0,0,1]])
        m=camera@joint(i)@uv
        warp=cv2.warpAffine(im,m[:2],(SIZE,SIZE));masks[i]=warp[:,:,3]>160
        if p['visible']:image.alpha_composite(Image.fromarray(warp))
    return image,masks


def main():
    cs=[json.loads((build.OUT/n/'rig.json').read_text()) for n in build.SOURCES]
    poses=[('rest',0,0,0),('walk_left',-1,0,0),('walk_right',1,0,0),('bite',0,1,0),('hit',0,0,1)]
    poses += [('cycle_'+str(i),math.sin(i*math.pi/12),0,0) for i in range(24)]
    sheet=Image.new('RGB',(1500,len(cs)*300),'#26363f');draw=ImageDraw.Draw(sheet)
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16)
    report={};issues=[]
    for row,c in enumerate(cs):
        result={}
        for col,(name,stride,bite,hit) in enumerate(poses):
            image,masks=render(c,stride,bite,hit)
            image.thumbnail((290,290));sheet.paste(image,(col*300+5,row*300+5),image)
            draw.text((col*300+10,row*300+5),c['name']+' / '+name,font=font,fill='white')
            checks=[]
            for i,p in enumerate(c['parts']):
                j=p['parent']
                if j<0 or not p['visible']:continue
                # The club is held by its shaft, not by its far-away crossbars.
                # Check the assembled weapon against the palm and adjacent shaft pieces.
                own=masks[i]
                if c['heavy'] and i==9:own=masks[9]|masks[13]|masks[14]
                if c['heavy'] and i==14:j=13
                dist=cv2.distanceTransform((~masks[j]).astype('uint8'),cv2.DIST_L2,cv2.DIST_MASK_PRECISE)
                gap=float(dist[own].min())/PPU
                check=dict(part=p['name'],parent=c['parts'][j]['name'],gap=round(gap,4))
                checks.append(check)
                if gap>.025*c['height']:issues.append(dict(zombie=c['name'],pose=name,**check))
            result[name]=checks
        bounds=[]
        centers=build.world_pose(c['parts'])
        for p,center in zip(c['parts'],centers):
            if not p['visible']:continue
            im=Image.open(build.ROOT/'Assets/Resources'/(p['sprite']+'.png'));fit=min(p['size']['x']/im.width,p['size']['y']/im.height)
            bounds.append([center[0]-im.width*fit/2,center[1]-im.height*fit/2,center[0]+im.width*fit/2,center[1]+im.height*fit/2])
        height=max(b[3] for b in bounds)-min(b[1] for b in bounds)
        assert abs(height-c['height'])<1e-5,(c['name'],height,c['height'])
        assert abs(min(b[1] for b in bounds))<1e-5
        result['dimensions']=dict(source_height=c['height'],height=height,
            width=max(b[2] for b in bounds)-min(b[0] for b in bounds),source_width=c['sourceWidth'])
        report[c['name']]=result
    sheet.save(build.SOURCE/'joint_poses.png')
    (build.SOURCE/'joint_audit.json').write_text(json.dumps(report,indent=2))
    print(json.dumps(dict(zombies=len(cs),poses=len(poses),joint_gaps=issues),indent=2))
    if issues:raise SystemExit(1)


if __name__=='__main__':main()
