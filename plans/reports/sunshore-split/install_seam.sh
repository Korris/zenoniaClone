#!/bin/sh
# install_seam.sh R N [NEXT] : install Downloads/b2w-seam-rR-N.png, then make the next seam guide
H=docs/reference/art-direction/vivid-chibi/sunshore-map/split/hires
cd /d/zenoniaClone
f="/c/Users/korri/Downloads/b2w-seam-r$1-$2.png"
[ -f "$f" ] || { echo "missing $f"; exit 1; }
mv "$f" $H/raw/; cp $H/canvas-80.png $H/canvas-80.bak.png
python Tools/build-sunshore-beach2-west.py seam-install $1 $H/raw/b2w-seam-r$1-$2.png
if [ -n "$3" ]; then python Tools/build-sunshore-beach2-west.py seam-guide $3; fi
true
