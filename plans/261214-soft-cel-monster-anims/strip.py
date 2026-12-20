"""strip.py MID SHEETSUFFIX SOFTROOT OUT [scale]: rows = direction 0..3, each row old (top) / soft (bottom), on sand-ish bg."""
import sys
from PIL import Image
mid, suf, soft, out = sys.argv[1:5]; sc=float(sys.argv[5]) if len(sys.argv)>5 else 0.5
rel='Sprites/monsters/sunshore/%s/%s%s.png'%(mid,mid,suf)
a=Image.open('Assets/Resources/'+rel).convert('RGBA'); b=Image.open(soft+'/'+rel).convert('RGBA')
C=a.width//4
img=Image.new('RGBA',(a.width, a.height*2),(222,200,160,255))
for r in range(4):
    img.alpha_composite(a.crop((0,r*C,a.width,(r+1)*C)),(0,2*r*C))
    img.alpha_composite(b.crop((0,r*C,a.width,(r+1)*C)),(0,(2*r+1)*C))
img=img.resize((int(img.width*sc),int(img.height*sc)),Image.LANCZOS).convert('RGB'); img.save(out)
