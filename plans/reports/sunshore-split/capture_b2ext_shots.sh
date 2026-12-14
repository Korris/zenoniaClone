#!/bin/sh
# Beach 2 west-extension in-game shots (own capture process only; --class skips character select, never for the user's launches).
EXE="${EXE:-/e/zbuilds/sunshore-vivid3/Zenonia.exe}"
OUT="D:/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame-b2ext"
mkdir -p "/d/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame-b2ext"
shot() { "$EXE" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 --class warrior --map "$2" --tp "$3" --god --time 12 --shots 6 --shot-path "$OUT/$1" $4 >/dev/null 2>&1; }
shot b2-arrival sunshoreBeach2 3,75
shot b2-terrace sunshoreBeach2 30,12
shot b2-west-stairs sunshoreBeach2 13,22
shot b2-mirror-bridge sunshoreBeach2 15,36
shot b2-courtyard sunshoreBeach2 39,49
shot b2-behind-pillar sunshoreBeach2 30,44
shot b2-seam-x54 sunshoreBeach2 54,34
shot b2-south-beach sunshoreBeach2 26,80
shot b2-old-pier sunshoreBeach2 82,74
shot b2-boss-court sunshoreBeach2 86,14
shot b1-exit-lane sunshoreBeach1 86,75
"$EXE" -screen-width 2766 -screen-height 1118 -screen-fullscreen 0 --class warrior --map sunshoreBeach1 --tp 45,48 --god --time 12 --zoom 324 --shots 6 --shot-path "$OUT/b1-zoomout-outskirts" >/dev/null 2>&1
ls "/d/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame-b2ext"
