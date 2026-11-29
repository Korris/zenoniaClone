#!/usr/bin/env bash
# Willowbrook Village (V5 "Oakvale Crossing" since 27/11/2026): in-game shots of the avenue, plaza, Guild court + grand stairs, each district, NPC spots and the east gate from a test build.
#   bash Tools/capture-village-shots.sh <Zenonia.exe> <out dir> [--flat] [--solids] [name=x,y ...]
# Each spot: offline start map, hero teleported (--tp), 1280x720 window, 1 shot (<out>/<name>_1.png). --flat = flat 2D (--view25d off), --solids tints blocked tiles red.
EXE="$1"; OUT="$2"; shift 2
EXTRA=(); SUFFIX=""
if [ "$1" = "--flat" ]; then EXTRA+=(--view25d off); SUFFIX="$SUFFIX-2d"; shift; fi
if [ "$1" = "--solids" ]; then EXTRA+=(--solids); SUFFIX="$SUFFIX-solids"; shift; fi
SPOTS=("$@")
if [ ${#SPOTS[@]} -eq 0 ]; then
  SPOTS=(start=67,40 guild-court=80,18 guild-stairs=82,22 plaza-statue=62,51 fountain=97,52 card-orin=26,32 north-house=46,30 apothecary=10,30
         west-avenue=16,40 pet-lumi=27,59 inn-apron=64,72 south-lane=78,62 trade-apron=110,72 forge-bram=130,32 gate=146,40 gate-passage=155,39)
fi
mkdir -p "$OUT"
W="$(cygpath -w "$OUT")"   # the player wants Windows paths
for s in "${SPOTS[@]}"; do
  name="${s%%=*}"; tp="${s#*=}"
  name="$name$SUFFIX"
  rm -f "$OUT/$name"_*.png
  timeout 60 "$EXE" --map tauWillowbrookVillage --class warrior --god --tp "$tp" --shots 4 --shot-path "$W\\$name" "${EXTRA[@]}" \
    -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "$W\\$name.log" >/dev/null 2>&1
  rm -f "$OUT/$name.log"
  ls "$OUT/$name"_1.png >/dev/null 2>&1 && echo "$name ok" || echo "$name MISSING"
done
