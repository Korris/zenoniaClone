# Draws a tile grid, camps, start and boss over the Sunshore overview (20 px / tile) for the split brief.
import sys; sys.path.insert(0,'plans/reports/sunshore-split')
from PIL import Image, ImageDraw, ImageFont
from rows_tools import rows
im=Image.open('docs/reference/art-direction/vivid-chibi/sunshore-map/v2/hires/overview-hires.jpg').convert('RGB')
S=im.size[0]/144
d=ImageDraw.Draw(im,'RGBA')
try: f=ImageFont.truetype('arialbd.ttf',22); fs=ImageFont.truetype('arial.ttf',18)
except: f=fs=ImageFont.load_default()
for x in range(0,145,6):
    d.line([(x*S,0),(x*S,im.size[1])],fill=(255,255,255,70 if x%18 else 160),width=1 if x%18 else 2)
    if x%18==0: d.text((x*S+3,3),str(x),fill=(255,255,255),font=f,stroke_width=2,stroke_fill=(0,0,0))
for y in range(0,97,6):
    d.line([(0,y*S),(im.size[0],y*S)],fill=(255,255,255,70 if y%12 else 160),width=1 if y%12 else 2)
    if y%12==0: d.text((3,y*S+3),str(y),fill=(255,255,255),font=f,stroke_width=2,stroke_fill=(0,0,0))
camps=[("Puffle18",40,36,16,9),("Puffle18",38,22,16,8),("Hermit19",24,17,12,6),("Hermit19",66,71,14,6),("Coral20",40,56,14,8),("Jelly21",44,66,12,7),("Jelly21",81,61,12,10),("Mango22",93,61,12,10),("Mango22",94,44,11,12),("Bruiser24",105,44,11,12),("Shaman23",81,25,26,10),("Bruiser24",96,8,16,8)]
for n,x,y,w,h in camps:
    d.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],outline=(255,40,40,255),width=3)
    d.text((x*S+4,y*S+2),n,fill=(255,230,230),font=fs,stroke_width=2,stroke_fill=(0,0,0))
for n,x,y,c in [("START",32,50,(40,160,255)),("BOSS",126,12,(255,200,0))]:
    d.ellipse([(x-1.5)*S,(y-1.5)*S,(x+1.5)*S,(y+1.5)*S],fill=c+(255,),outline=(0,0,0))
    d.text(((x+2)*S,(y-1)*S),n,fill=c,font=f,stroke_width=2,stroke_fill=(0,0,0))
d.rectangle([0,93*S,im.size[0],96*S],fill=(0,0,0,120))
out='plans/reports/sunshore-split/overview-annotated.jpg'
im.save(out,quality=88); print(out, im.size)
# walkable mask image
R=rows(); m=Image.new('RGB',(144*6,96*6))
md=ImageDraw.Draw(m)
for y,r in enumerate(R):
    for x,c in enumerate(r):
        md.rectangle([x*6,y*6,x*6+5,y*6+5],fill={'g':(230,210,150),'w':(60,120,200),'R':(110,80,70)}[c])
m.save('plans/reports/sunshore-split/rows-mask.png')
