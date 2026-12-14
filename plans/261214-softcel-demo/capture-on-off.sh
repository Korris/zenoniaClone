#!/bin/sh
# Soft-cel demo capture: same spots, flag ON and OFF, own process only (DebugCapture --shots). Usage: sh capture-on-off.sh TAG
# s1 = R1 spot (Warrior + Hermits), s2 = shore / chairs / umbrellas / palms / sea, s3 = repainted rock + grass island,
# s4 = Warrior + the four Beach 1 monsters as frozen dummies (idle-down).
TAG=${1:-r2}
EXE=/e/zbuilds/sunshore-vivid3/Zenonia.exe
OUT=D:/zenoniaClone/docs/reference/art-direction/soft-cel-demo/ingame
mkdir -p "$OUT"
shot() { # scene tp extra...
  sc=$1; tp=$2; shift 2
  for mode in on off; do
    FLAG=""; [ "$mode" = on ] && FLAG="--soft-cel"
    "$EXE" $FLAG -screen-width 1280 -screen-height 720 -screen-fullscreen 0 --class warrior --map sunshoreBeach1 --tp "$tp" --face down \
      --freeze-monsters --god --time 12 --hair-dye 3 --shots 7,9 --shot-path "$OUT/$TAG-$sc-$mode" -logFile "$OUT/$TAG-$sc-$mode.log" "$@"
  done
}
shot s1 45,34
shot s2 32,35
shot s3 48,31
shot s4 45,34 --dummies 4 --dummy-types sunSandyPuffle,sunHermitBouncer,sunCoralHopper,sunTideJelly --dummy-dist 45
ls "$OUT" | grep "$TAG"
