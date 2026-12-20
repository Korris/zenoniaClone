"""A/B: old vs new warrior-lion idle at true in-game scale (1600x900 shot scale) on Sweet Citadel 2 V5.1 / Sunshore / Frost Hollow ground,
with sword layer + finger overlay as AstralKinWalkFigure draws it, and the rule-4 contact shadow."""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
R='D:/zenoniaClone/'
SHOT=R+'plans/reports/sweet-citadel2-v51-lion/'
OLD=R+'Assets/Resources/Sprites/astral-kin/warrior-lion.png'
OLD_HAND=R+'Assets/Resources/Sprites/astral-kin/walk/hand/warrior-hand-idle-lion.png'
SWORD=R+'Assets/Resources/Sprites/astral-kin/weapons/warrior-sword.png'
new_path, new_hand_path, hx, hy, out = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4]), sys.argv[5]
PIV=(37.5,148.58); ANG=235
def figure(fig, hand_overlay, hand):
    f=Image.open(fig).convert('RGBA'); W,H=f.size
    pad=200; c=Image.new('RGBA',(W+2*pad,H+2*pad),(0,0,0,0)); c.alpha_composite(f,(pad,pad))
    s=Image.open(SWORD).convert('RGBA')
    # rotate around pivot: put pivot at centre of a big canvas
    big=Image.new('RGBA',(400,400),(0,0,0,0)); big.alpha_composite(s,(int(200-PIV[0]),int(200-PIV[1])))
    big=big.rotate(-ANG, resample=Image.BICUBIC)  # PIL rotates counter-clockwise; screen clockwise = -angle
    c.alpha_composite(big,(int(round(pad+hand[0]-200)),int(round(pad+hand[1]-200))))
    if hand_overlay: c.alpha_composite(Image.open(hand_overlay).convert('RGBA'),(pad,pad))
    return c, (pad+W/2, pad+H)   # sole centre in canvas px
def place(bg, fig, sole, scale, at, shadow_rgb):
    bg=bg.copy().convert('RGBA')
    # contact shadow (rule 4): ~0.95 x foot width, 12 % height, alpha .38, soft edge
    fw=150*scale; sh=Image.new('RGBA',bg.size,(0,0,0,0)); d=ImageDraw.Draw(sh)
    ex,ey=at; d.ellipse([ex-fw/2,ey-fw*0.17,ex+fw/2,ey+fw*0.17],fill=shadow_rgb+(97,))
    # cast shadow down-right (rule 4): length .4 H, alpha .2
    Hh=401*scale; d2=Image.new('RGBA',bg.size,(0,0,0,0)); dd=ImageDraw.Draw(d2)
    dd.ellipse([ex-fw*0.3,ey-fw*0.12,ex+Hh*0.4,ey+fw*0.22],fill=shadow_rgb+(50,))
    bg.alpha_composite(d2.filter(ImageFilter.GaussianBlur(4))); bg.alpha_composite(sh.filter(ImageFilter.GaussianBlur(3)))
    t=fig.resize((round(fig.width*scale),round(fig.height*scale)),Image.BILINEAR)
    bg.alpha_composite(t,(round(at[0]-sole[0]*scale),round(at[1]-sole[1]*scale)))
    return bg
grounds=[ # (label, image, crop box, texture scale, hero scale, shadow colour)
 ('SC2 pink plaza', SHOT+'castle-front_1.png',(1080,420,1420,720),1.0,0.4025,(0x68,0x4B,0x58)),
 ('SC2 sand field', SHOT+'field-f5a-knight_1.png',(1060,500,1400,800),1.0,0.4025,(0x68,0x4B,0x58)),
 ('SC2 grass', SHOT+'west-entry_1.png',(1180,420,1520,720),1.0,0.4025,(0x68,0x4B,0x58)),
 ('Sunshore sand', R+'Assets/Resources/Sprites/village/tiles/sunshore-beach1-ground-r2c2.png',(250,250,628,583),0.9,0.4025,(0x94,0x74,0x54)),
 ('Frost Hollow snow', R+'Assets/Resources/Sprites/tiles/frost-hollow-large-ground-r1c1.png',(950,560,1276,848),1.042,0.372,(0x74,0x84,0x9B)),
]
import os
A=figure(os.environ.get('AB_A',OLD),os.environ.get('AB_A_HAND',OLD_HAND),tuple(float(v) for v in os.environ.get('AB_A_XY','133.7,273.0').split(','))); B=figure(new_path,new_hand_path if new_hand_path!='-' else None,(hx,hy))
rows=[]
for lab,p,box,ts,hs,sc in grounds:
    g=Image.open(p).convert('RGBA').crop(box); g=g.resize((round(g.width*ts),round(g.height*ts)),Image.BILINEAR).crop((0,0,340,300))
    at=(170,250)
    pa=place(g,A[0],A[1],hs,at,sc); pb=place(g,B[0],B[1],hs,at,sc)
    row=Image.new('RGBA',(700,320),(30,30,36,255)); row.alpha_composite(pa,(0,20)); row.alpha_composite(pb,(360,20))
    ImageDraw.Draw(row).text((4,3),lab+'   A = '+os.environ.get('AB_A_LABEL','current')+'  |  B = '+os.environ.get('AB_B_LABEL','V1.1'),fill=(255,255,255,255))
    rows.append(row)
sheet=Image.new('RGBA',(700,320*len(rows)),(30,30,36,255))
for i,r in enumerate(rows): sheet.alpha_composite(r,(0,i*320))
sheet.convert('RGB').save(out)
# 2x zoom of hero area for inspection
z=Image.new('RGB',(2*2*120,2*180*len(rows)))
for i,r in enumerate(rows):
    for j in (0,1):
        cut=r.crop((j*360+110,20+60,j*360+230,20+240)).resize((240,360),Image.NEAREST).convert('RGB'); z.paste(cut,(j*240,i*360))
z.save(out.replace('.png','-zoom2x.png'))
