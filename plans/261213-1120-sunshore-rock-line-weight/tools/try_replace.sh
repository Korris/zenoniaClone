#!/bin/sh
# usage: try_replace.sh J I suffix  -> installs ~/Downloads/hires-win-rJcI-suffix.png if its trust beats the current win
cd /d/zenoniaClone; H=docs/reference/art-direction/vivid-chibi/sunshore-map/v2/hires; J=$1; I=$2
old=$(python Tools/build-sunshore-hires-ground.py check $J $I | sed -n 's/.*trust \([0-9.]*\).*/\1/p')
cp $H/win-r${J}c${I}.png /tmp/old-r${J}c${I}.png
cp /c/Users/korri/Downloads/hires-win-r${J}c${I}-$3.png $H/raw/
python Tools/build-sunshore-hires-ground.py install $J $I $H/raw/hires-win-r${J}c${I}-$3.png >/dev/null
out=$(python Tools/build-sunshore-hires-ground.py check $J $I); echo "old trust $old | new: $out"
new=$(echo "$out" | sed -n 's/.*trust \([0-9.]*\).*/\1/p')
if python -c "import sys; sys.exit(0 if float('$new') > float('$old') and 'OK' in '''$out''' else 1)"; then echo KEEP NEW; else cp /tmp/old-r${J}c${I}.png $H/win-r${J}c${I}.png; echo KEEP OLD; fi
