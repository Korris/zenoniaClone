import sys,glob
from PIL import Image
d,pref,out=sys.argv[1],sys.argv[2],sys.argv[3]
crop=float(sys.argv[4]) if len(sys.argv)>4 else 0.7
fs=sorted(glob.glob(f'{d}/{pref}_*.png'),key=lambda f:int(f.split('_')[-1][:-4]))
ims=[Image.open(f).convert('RGB') for f in fs]
W,H=ims[0].size; cw,ch=int(W*crop),int(H*crop)
tiles=[im.crop(((W-cw)//2,(H-ch)//2,(W+cw)//2,(H+ch)//2)).resize((640,int(640*ch/cw))) for im in ims]
cols=3; rows=(len(tiles)+2)//3; th=tiles[0].height
s=Image.new('RGB',(640*cols,th*rows))
for i,t in enumerate(tiles): s.paste(t,((i%3)*640,(i//3)*th))
s.save(out); print(W,H,len(tiles))
