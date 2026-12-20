"""board.py SOFTROOT OUTDIR TAG: per monster review board (old vs soft per anim/dir) + labels."""
import sys, os
from PIL import Image, ImageDraw, ImageFont
soft, outd, tag = sys.argv[1:4]
R='Assets/Resources/'; S='Sprites/monsters/sunshore/%s/%s%s.png'
DIRS=['DOWN','UP','LEFT','RIGHT']
try: font=ImageFont.truetype('arial.ttf',22)
except: font=ImageFont.load_default()
CW=200
def row(path, r, cellsrc):
    im=Image.open(path).convert('RGBA'); C=im.width//4
    out=Image.new('RGBA',(4*CW,CW),(0,0,0,0))
    for i in range(4):
        c=im.crop((i*C,r*C,(i+1)*C,(r+1)*C))
        if C==512: c=c.crop((64,64,448,448)) if False else c
        c=c.resize((CW,CW),Image.LANCZOS); out.alpha_composite(c,(i*CW,0))
    return out
for m in ['sunSandyPuffle','sunHermitBouncer','sunCoralHopper','sunTideJelly']:
    rows=[]
    rows.append(('IDLE DOWN  old', row(R+S%(m,m,'-idle'),0,0)))
    rows.append(('IDLE DOWN  approved soft repaint', row(R+'SoftCel/'+S%(m,m,'-idle'),0,0)))
    rows.append(('IDLE DOWN  NEW (graded)', row(soft+'/'+S%(m,m,'-idle'),0,0)))
    for suf,name,dirs in (('','WALK',(0,1,3)),('-attack','ATTACK',(0,1,3))):
        for d in dirs:
            rows.append(('%s %s  old'%(name,DIRS[d]), row(R+S%(m,m,suf),d,0)))
            rows.append(('%s %s  NEW'%(name,DIRS[d]), row(soft+'/'+S%(m,m,suf),d,0)))
    LW=330
    img=Image.new('RGB',(LW+4*CW,CW*len(rows)),(214,192,150))
    dr=ImageDraw.Draw(img)
    for k,(lab,r) in enumerate(rows):
        if k>=3 and (k-3)%2==1: dr.rectangle((0,k*CW,LW+4*CW,(k+1)*CW),fill=(226,206,166))
        img.paste(r,(LW,k*CW),r)
        dr.text((10,k*CW+CW//2-12),lab,fill=(40,30,30),font=font)
    img.save(os.path.join(outd,'%s-%s.png'%(m,tag)))
    print(img.size)
