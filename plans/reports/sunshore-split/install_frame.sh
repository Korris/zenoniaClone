#!/bin/sh
# install_frame.sh R C N : move Downloads/b2w-rRcC-N.png into hires/raw, install it, write a small guide-vs-result compare and the next guide (R2 C2 optional)
H=docs/reference/art-direction/vivid-chibi/sunshore-map/split/hires
cd /d/zenoniaClone
f="/c/Users/korri/Downloads/b2w-r$1c$2-$3.png"
[ -f "$f" ] || { echo "missing $f"; exit 1; }
mv "$f" $H/raw/; rm -f /c/Users/korri/Downloads/b2w-r$1c$2-$3\ \(*\).png
cp $H/canvas-80.png $H/canvas-80.bak.png
python Tools/build-sunshore-beach2-west.py install $1 $2 $H/raw/b2w-r$1c$2-$3.png
python -c "
from PIL import Image
a=Image.open('$H/guide-r$1c$2.png').resize((512,341)); b=Image.open('$H/raw/b2w-r$1c$2-$3.png').resize((512,341))
s=Image.new('RGB',(1024,341)); s.paste(a,(0,0)); s.paste(b,(512,0)); s.save('plans/reports/sunshore-split/cmp-r$1c$2.jpg',quality=78)"
[ -n "$4" ] && python Tools/build-sunshore-beach2-west.py guide $4 $5
