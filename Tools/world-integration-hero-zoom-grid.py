import sys
from PIL import Image, ImageDraw
ims=[Image.open(p).convert('RGBA') for p in sys.argv[2].split(';')]
x0,y0,x1,y1=[int(v) for v in sys.argv[3].split(',')]; S=int(sys.argv[4])
W,H=(x1-x0)*S,(y1-y0)*S
c=Image.new('RGBA',(W,(H+10)*len(ims)),(150,160,150,255)); d=ImageDraw.Draw(c)
for k,im in enumerate(ims):
    c.alpha_composite(im.crop((x0,y0,x1,y1)).resize((W,H),Image.NEAREST),(0,k*(H+10)))
    for x in range(x0,x1):
        if x%5==0: d.line([(( x-x0)*S,k*(H+10)),((x-x0)*S,k*(H+10)+H)],fill=(255,0,0,110) if x%10==0 else (0,0,0,50))
        if x%10==0: d.text(((x-x0)*S+2,k*(H+10)+2),str(x),fill=(255,255,255,255))
    for y in range(y0,y1):
        if y%5==0: d.line([(0,k*(H+10)+(y-y0)*S),(W,k*(H+10)+(y-y0)*S)],fill=(255,0,0,110) if y%10==0 else (0,0,0,50))
        if y%10==0: d.text((2,k*(H+10)+(y-y0)*S+2),str(y),fill=(255,255,0,255))
c.save(sys.argv[1])
