#!/bin/sh
# (own capture process only: --class skips the character select; never add it when launching for the user)
# In-game shots of both Sunshore halves with the game's own --shots capture (own process, windowed 1280x720, no desktop capture).
EXE="${EXE:-/e/zbuilds/sunshore-vivid3/Zenonia.exe}"
OUT="D:/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame"
mkdir -p "/d/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame"
shot() { # name map tx,ty [extra]
  "$EXE" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 --class warrior --map "$2" --tp "$3" --god --time 12 --shots 6 --shot-path "$OUT/$1" $4 >/dev/null 2>&1
}
shot b1-start sunshoreBeach1 20,7
shot b1-exit-lane sunshoreBeach1 85,75
shot b1-east-bank sunshoreBeach1 80,28
shot b1-bridge sunshoreBeach1 69,46
shot b2-arrival sunshoreBeach2 4,75
shot b2-stairs sunshoreBeach2 18,24
shot b2-boss-court sunshoreBeach2 32,14
shot b2-lagoon sunshoreBeach2 20,40
shot b2-pier sunshoreBeach2 27,73
shot b1-camp-puffle sunshoreBeach1 46,40
shot b2-camp-mango sunshoreBeach2 9,52
shot b1-walk-east-into-portal sunshoreBeach1 86,75 "--bot walk"
shot b2-tp-onto-portal sunshoreBeach2 0,75
shot b1-exit-solids sunshoreBeach1 85,75 --solids
shot b2-arrival-solids sunshoreBeach2 4,75 --solids
ls -la "/d/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/split/ingame"
