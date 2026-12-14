#!/bin/sh
# usage: take_window.sh J I   (copies ~/Downloads/hires-win-rJcI.png, installs, checks, writes an A/B jpg)
cd /d/zenoniaClone
H=docs/reference/art-direction/vivid-chibi/sunshore-map/v2/hires
J=$1; I=$2
cp /c/Users/korri/Downloads/hires-win-r${J}c${I}.png $H/raw/ || exit 1
python Tools/build-sunshore-hires-ground.py install $J $I $H/raw/hires-win-r${J}c${I}.png >/dev/null
python Tools/build-sunshore-hires-ground.py check $J $I
python -c "
from PIL import Image
a=Image.open('$H/guide-r${J}c${I}.png'); b=Image.open('$H/win-r${J}c${I}.png')
s=Image.new('RGB',(1536*2+10,1024)); s.paste(a,(0,0)); s.paste(b,(1546,0)); s.resize((1546,512)).save('plans/261213-1120-sunshore-rock-line-weight/review/hires-ab-r${J}c${I}.jpg',quality=88)"
