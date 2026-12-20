import numpy as np, json, sys
from PIL import Image, ImageDraw
B='Assets/Resources/Sprites/astral-kin/walk/body/warrior-walk-%s.png'
J=json.load(open('Assets/Resources/Data/astral-kin/warrior-walk.json'))
d=sys.argv[1]; K=2
im=Image.open(B%d).convert('RGBA')
y0,y1,x0,x1=250,400,90,330
tiles=[]
for f in range(8):
    c=im.crop(((f%4)*420+x0,(f//4)*470+y0,(f%4)*420+x1,(f//4)*470+y1))
    bg=Image.new('RGBA',c.size,(230,230,230,255)); bg.alpha_composite(c); bg=bg.resize((bg.width*K,bg.height*K),Image.NEAREST)
    dr=ImageDraw.Draw(bg)
    for x in range(x0 - x0%20 + 20, x1, 20):
        X=(x-x0)*K; dr.line([(X,0),(X,bg.height)],fill=(255,0,0,90) if x%100 else (255,0,0,200)); dr.text((X+2,2),str(x),fill=(200,0,0))
    for y in range(y0 - y0%20 + 20, y1, 20):
        Y=(y-y0)*K; dr.line([(0,Y),(bg.width,Y)],fill=(0,0,255,90) if y%100 else (0,0,255,200)); dr.text((2,Y+2),str(y),fill=(0,0,200))
    dr.text((bg.width-30,bg.height-14),'F%d'%(f+1),fill=(0,0,0))
    tiles.append(bg)
o=Image.new('RGB',(tiles[0].width*4,tiles[0].height*2),'white')
for i,t in enumerate(tiles): o.paste(t.convert('RGB'),((i%4)*t.width,(i//4)*t.height))
o.save('plans/261214-astral-kin-sword/check/fists-%s.png'%d); print(o.size)
