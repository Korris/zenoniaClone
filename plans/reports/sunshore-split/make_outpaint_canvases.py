# Builds the two layout canvases for ChatGPT: old Sunshore art (20 px / tile) + flat grey where new land is painted.
from PIL import Image, ImageDraw
SRC='docs/reference/art-direction/vivid-chibi/sunshore-map/v2/hires/overview-hires.jpg'
OUT='docs/reference/art-direction/vivid-chibi/sunshore-map/split/'
T=20
ov=Image.open(SRC).convert('RGB')
GREY=(128,128,128)
# Beach 1: old x 0-89 + new x 90-125, padded to 144 wide (x 126-143 = outside, sea)
c1=Image.new('RGB',(144*T,96*T),GREY)
c1.paste(ov.crop((0,0,90*T,96*T)),(0,0))
d=ImageDraw.Draw(c1); d.rectangle([126*T,0,144*T,96*T],fill=(40,120,190))
c1.save(OUT+'beach1-outpaint-canvas.png')
# Beach 2: new x 0-53 + old x 90-143 at x 54-107, padded to 108 rows (rows 96-107 = outside, sea)
c2=Image.new('RGB',(108*T,108*T),GREY)
c2.paste(ov.crop((90*T,0,144*T,96*T)),(54*T,0))
d=ImageDraw.Draw(c2); d.rectangle([0,96*T,108*T,108*T],fill=(40,120,190))
c2.save(OUT+'beach2-outpaint-canvas.png')
for n,c in (('beach1',c1),('beach2',c2)): c.resize((c.size[0]//2,c.size[1]//2)).save(OUT+n+'-outpaint-canvas-small.jpg',quality=85)
print('ok')
