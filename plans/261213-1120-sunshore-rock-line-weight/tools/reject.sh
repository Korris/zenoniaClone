#!/bin/sh
# usage: reject.sh J I tag
H=/d/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/v2/hires
mv $H/win-r$1c$2.png $H/raw/rejected-r$1c$2-$3.png 2>/dev/null
mv /c/Users/korri/Downloads/hires-win-r$1c$2.png /c/Users/korri/Downloads/hires-win-r$1c$2-rej-$3.png 2>/dev/null
echo rejected r$1c$2
