#!/bin/sh
# Ultra-wide zoomed-out shots of the Sunshore outskirts (own capture process only; --class skips character select, never for the user's launches).
EXE="${EXE:-/e/zbuilds/sunshore-vivid3/Zenonia.exe}"
OUT="D:/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame-outskirts"
mkdir -p "/d/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame-outskirts"
shot() { "$EXE" -screen-width 2766 -screen-height 1118 -screen-fullscreen 0 --class warrior --map "$2" --tp "$3" --god --time 12 --zoom "$4" --shots 6 --shot-path "$OUT/$1" >/dev/null 2>&1; }
shot b2-mid-z300 sunshoreBeach2 50,48 300
shot b2-left-bottom-z300 sunshoreBeach2 3,75 300
shot b2-right-z300 sunshoreBeach2 100,40 300
shot b2-top-z300 sunshoreBeach2 90,14 300
shot b1-bottom-right-z300 sunshoreBeach1 86,75 300
shot b1-mid-z324 sunshoreBeach1 45,48 324
ls "/d/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame-outskirts"
