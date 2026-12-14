# Offline check of the two Sunshore halves: ground chunks as the game lays them out + solid tiles + camps + portal lane + start/arrival/boss.
import re, sys
from PIL import Image, ImageDraw
T=16
def rows(n):
    s=open('Assets/Scripts/Maps/SunshoreBeach%dMap.cs'%n,encoding='utf8').read()
    a=s.index('BEGIN PAINTED ROWS'); b=s.index('END PAINTED ROWS'); return re.findall(r'"([A-Za-z]+)"', s[a:b])
def zones(n):
    s=open('Assets/Scripts/MapSpawnTable.cs',encoding='utf8').read(); a=s.index('Zone[] SunshoreBeach%d ='%n); b=s.index('};',a)
    return re.findall(r'Zone\("(\w+)", (\d+), (\d+), (\d+), (\d+), (\d+),', s[a:b])
for n,cols in ((1,5),(2,6)):
    R=rows(n); W=len(R[0]); im=Image.new('RGB',(W*T,96*T))
    for r in range(8):
        for c in range(cols):
            ch=Image.open('Assets/Resources/Sprites/village/tiles/sunshore-beach%d-ground-r%dc%d.png'%(n,r,c)).convert('RGB').resize((18*T,12*T))
            im.paste(ch,(c*18*T,r*12*T))
    d=ImageDraw.Draw(im,'RGBA')
    for y,l in enumerate(R):
        for x,ch in enumerate(l):
            if ch=='R': d.rectangle([x*T,y*T,x*T+T-1,y*T+T-1],fill=(120,30,200,70))
    for z in zones(n):
        _,cnt,x,y,w,h=z; x,y,w,h=map(int,(x,y,w,h)); d.rectangle([x*T,y*T,(x+w)*T,(y+h)*T],outline=(255,40,40),width=2); d.text((x*T+3,y*T+2),z[0][3:]+' x'+cnt,fill=(255,255,255))
    ex=89 if n==1 else 0
    d.rectangle([ex*T,73*T,ex*T+T,78*T],fill=(80,200,255,200))
    pts={1:[('START',20,7),('ARRIVE',86,75)],2:[('START/ARRIVE',3,75),('BOSS',90,12)]}[n]
    for name,x,y in pts:
        d.ellipse([x*T-6,y*T-6,x*T+T+6,y*T+T+6],fill=(255,220,0)); d.text((x*T+T+8,y*T),name,fill=(255,255,0))
    im.save('plans/reports/sunshore-split/split-beach%d-preview.jpg'%n,quality=85); print(n, im.size)
