#!/usr/bin/env bash
# Female trickster-baked idle skins in game (Wizard / Assassin / Cleric x 8 dirs x hairstyle), from a test build whose dev-start.json has
# "classTestSkin": "trickster-baked".
#   bash Tools/capture-female-baked-ingame.sh <Zenonia.exe> <out dir> [hairstyles "0 1 2"] [hair-dye N] [eye-color N]
# Each shot: 1280x720, --face8 DIR, --zoom 22 (hero ~2x), one frame at 4 s -> <out>/<class>-h<style>-<dir>_1.png
EXE="$1"; OUT="$2"; STYLES="${3:-0 1 2}"; DYE="$4"; EYE="$5"
mkdir -p "$OUT"
W="$(cygpath -w "$OUT")"
EXTRA=()
[ -n "$DYE" ] && EXTRA+=(--hair-dye "$DYE")
[ -n "$EYE" ] && EXTRA+=(--eye-color "$EYE")
for cls in wizard assassin cleric; do
  for s in $STYLES; do
    for d in down down-right right up-right up up-left left down-left; do
      name="$cls-h$s-$d${DYE:+-c$DYE}"
      rm -f "$OUT/$name"_*.png
      timeout 60 "$EXE" --class "$cls" --face8 "$d" --hairstyle "$s" "${EXTRA[@]}" --god --shots 4 --shot-path "$W\\$name" --zoom 22 \
        -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "$W\\$name.log" >/dev/null 2>&1
      rm -f "$OUT/$name.log"
      ls "$OUT/$name"_1.png >/dev/null 2>&1 || echo "$name MISSING"
    done
  done
done
